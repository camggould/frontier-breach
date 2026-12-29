using System.Collections.Generic;
using UnityEngine;

namespace IdhHarness
{
    /// <summary>
    /// High-Fidelity 3D Sci-Fi Energy Rifle Rig (Frontier Breach v21).
    ///
    /// Loads the Blender-cleaned 3,673-vertex CC0 `Weapons/SciFiEnergyRifle` FBX model with
    /// full PBR brushed gunmetal, aerospace titanium, tactical grip wrap, and HDR glowing optic
    /// lenses, plus aligned RMB ADS reflex reticle, diegetic rear ammo LEDs, muzzle flash light,
    /// reload animation, and physical bolt-on upgrade attachments (Rapid Plasma, Shockwave, Apex).
    /// </summary>
    public class IdhSciFiRifleRig : MonoBehaviour
    {
        public Transform MagazineTransform;
        public Transform MuzzleTip;
        public Light MuzzleLight;
        public GameObject MuzzleBurstMesh;
        public List<Renderer> EnergyRenderers = new List<Renderer>();
        public List<Renderer> AmmoLedRenderers = new List<Renderer>();

        private Transform _modelRoot;
        private GameObject _attRapidPlasma;
        private GameObject _attShockwaveLauncher;
        private GameObject _attApexOverclock;

        private Vector3 _magRestPos;
        private Vector3 _modelRestPos;
        private Quaternion _modelRestRot = Quaternion.identity;
        private Color _lastEnergyColor = Color.clear;
        private int _lastAmmoLit = -1;

        public const float SightCenterLocalY = 0.093f;

        public static IdhSciFiRifleRig Build(Transform parentCamera, Material metalBodyMat, Material darkGripMat)
        {
            var root = new GameObject("SciFiPulseCarbine");
            root.transform.SetParent(parentCamera, false);
            var rig = root.AddComponent<IdhSciFiRifleRig>();

            Material glowCyan = IdhProceduralPbr.CreateCrystalEnergyMaterial(new Color(0.14f, 0.94f, 1.0f));
            Material glowGreen = IdhProceduralPbr.CreateCrystalEnergyMaterial(new Color(0.16f, 0.98f, 0.56f));
            Material holoRed = IdhProceduralPbr.CreateCrystalEnergyMaterial(new Color(1.0f, 0.22f, 0.28f));
            Material goldMetal = IdhProceduralPbr.CreateSciFiMetalPbrMaterial(new Color(0.95f, 0.78f, 0.28f), 0.90f, 0.82f);
            Material gunMetalTactical = IdhProceduralPbr.CreateSciFiMetalPbrMaterial(new Color(0.32f, 0.36f, 0.42f), 0.82f, 0.68f);
            Material gunMetalBronze = IdhProceduralPbr.CreateSciFiMetalPbrMaterial(new Color(0.56f, 0.44f, 0.24f), 0.80f, 0.66f);
            Material gunMetalSilver = IdhProceduralPbr.CreateSciFiMetalPbrMaterial(new Color(0.70f, 0.75f, 0.82f), 0.80f, 0.72f);
            Material darkTitanium = IdhProceduralPbr.CreateSciFiMetalPbrMaterial(new Color(0.14f, 0.16f, 0.21f), 0.75f, 0.54f);
            Material tacticalWrap = new Material(Shader.Find("Standard"))
            {
                color = new Color(0.24f, 0.18f, 0.14f)
            };
            tacticalWrap.SetFloat("_Metallic", 0.08f);
            tacticalWrap.SetFloat("_Glossiness", 0.24f);

            var modelPivot = new GameObject("RifleModelPivot");
            modelPivot.transform.SetParent(root.transform, false);
            rig._modelRoot = modelPivot.transform;
            rig._modelRestPos = Vector3.zero;
            rig._modelRestRot = Quaternion.identity;

            // 1. Load real 3,673-vertex Blender-prepped CC0 Sci-Fi Energy Rifle FBX!
            GameObject fbxPrefab = Resources.Load<GameObject>("Weapons/SciFiEnergyRifle");
            float muzzleZ = 0.59f;
            float muzzleY = 0.012f;

            if (fbxPrefab != null)
            {
                var inst = Instantiate(fbxPrefab, modelPivot.transform, false);
                inst.name = "SciFiEnergyRifle_Mesh";

                // Remove any imported colliders & disable shadow casting on first-person viewmodel
                foreach (var col in inst.GetComponentsInChildren<Collider>())
                    DestroyImmediate(col);

                // Auto-verify barrel forward axis from mesh bounds (+Z = muzzle forward!)
                MeshFilter mf = inst.GetComponentInChildren<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    Bounds b = mf.sharedMesh.bounds;
                    if (b.min.z < -b.max.z)
                        inst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    muzzleZ = Mathf.Max(Mathf.Abs(b.min.z), Mathf.Abs(b.max.z)) + 0.02f;
                }

                // Upgrade all 8 imported material slots to crisp Linear-HDR Unity PBR metallic/emissive shaders!
                foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>())
                {
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    Material[] orig = mr.sharedMaterials;
                    Material[] upgraded = new Material[orig.Length];
                    for (int i = 0; i < orig.Length; i++)
                    {
                        string mName = (orig[i] != null ? orig[i].name : "").ToLowerInvariant();
                        if (mName.Contains("lens_blue"))
                        {
                            upgraded[i] = new Material(glowCyan);
                            rig.EnergyRenderers.Add(mr);
                        }
                        else if (mName.Contains("lens_green"))
                        {
                            upgraded[i] = new Material(glowGreen);
                        }
                        else if (mName.Contains("yellow"))
                        {
                            upgraded[i] = gunMetalBronze;
                        }
                        else if (mName.Contains("white"))
                        {
                            upgraded[i] = gunMetalSilver;
                        }
                        else if (mName.Contains("bandage"))
                        {
                            upgraded[i] = tacticalWrap;
                        }
                        else
                        {
                            upgraded[i] = darkTitanium;
                        }
                    }
                    mr.sharedMaterials = upgraded;
                }

                // Crisp red holographic reticle centered inside the rifle's top optic for RMB ADS!
                AddPart(modelPivot.transform, PrimitiveType.Sphere, new Vector3(0f, SightCenterLocalY, 0.14f), Vector3.one * 0.0032f, Vector3.zero, holoRed);
                AddPart(modelPivot.transform, PrimitiveType.Cube, new Vector3(-0.009f, SightCenterLocalY, 0.14f), new Vector3(0.005f, 0.0014f, 0.0014f), Vector3.zero, holoRed);
                AddPart(modelPivot.transform, PrimitiveType.Cube, new Vector3( 0.009f, SightCenterLocalY, 0.14f), new Vector3(0.005f, 0.0014f, 0.0014f), Vector3.zero, holoRed);

                // Subtle glowing plasma rail strips embedded along the rifle receiver flanks
                var stripL = AddPart(modelPivot.transform, PrimitiveType.Cylinder, new Vector3(-0.036f, 0.006f, 0.25f), new Vector3(0.006f, 0.16f, 0.006f), new Vector3(90f, 0f, 0f), glowCyan);
                var stripR = AddPart(modelPivot.transform, PrimitiveType.Cylinder, new Vector3( 0.036f, 0.006f, 0.25f), new Vector3(0.006f, 0.16f, 0.006f), new Vector3(90f, 0f, 0f), glowCyan);
                rig.EnergyRenderers.Add(stripL.GetComponent<Renderer>());
                rig.EnergyRenderers.Add(stripR.GetComponent<Renderer>());

                // Diegetic Rear Ammo Counter LEDs cleanly tucked behind the scope rail
                for (int i = 0; i < 6; i++)
                {
                    float lx = -0.0175f + i * 0.007f;
                    var led = AddPart(modelPivot.transform, PrimitiveType.Sphere, new Vector3(lx, 0.044f, -0.045f), new Vector3(0.0046f, 0.0072f, 0.004f), Vector3.zero, glowCyan);
                    rig.AmmoLedRenderers.Add(led.GetComponent<Renderer>());
                }
            }
            else
            {
                // Graceful sculpted fallback if FBX ever missing
                Mesh fuselage = IdhHighFidelityMeshes.GetCurvedFuselageMesh();
                AddCustom(modelPivot.transform, fuselage, new Vector3(0f, 0.01f, 0.14f), new Vector3(0.085f, 0.095f, 0.42f), Vector3.zero, gunMetalTactical);
                AddPart(modelPivot.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0.46f), new Vector3(0.024f, 0.18f, 0.024f), new Vector3(90f, 0f, 0f), darkTitanium);
            }

            // 2. Physical Bolt-On Upgrade Hardware (aligned cleanly to the real SciFiEnergyRifle chassis!)
            Mesh canister = IdhHighFidelityMeshes.GetAmmoCanisterMesh();
            rig._attRapidPlasma = new GameObject("Attachment_RapidPlasma");
            rig._attRapidPlasma.transform.SetParent(modelPivot.transform, false);
            AddPart(rig._attRapidPlasma.transform, PrimitiveType.Cylinder, new Vector3(-0.024f, 0.014f, 0.50f), new Vector3(0.014f, 0.12f, 0.014f), new Vector3(90f, 0f, 0f), gunMetalSilver);
            AddPart(rig._attRapidPlasma.transform, PrimitiveType.Cylinder, new Vector3( 0.024f, 0.014f, 0.50f), new Vector3(0.014f, 0.12f, 0.014f), new Vector3(90f, 0f, 0f), gunMetalSilver);
            AddCustom(rig._attRapidPlasma.transform, canister, new Vector3(-0.048f, -0.008f, 0.18f), new Vector3(0.048f, 0.095f, 0.048f), new Vector3(90f, 0f, 0f), darkTitanium);
            AddCustom(rig._attRapidPlasma.transform, canister, new Vector3( 0.048f, -0.008f, 0.18f), new Vector3(0.048f, 0.095f, 0.048f), new Vector3(90f, 0f, 0f), darkTitanium);
            rig._attRapidPlasma.SetActive(false);

            rig._attShockwaveLauncher = new GameObject("Attachment_ShockwaveLauncher");
            rig._attShockwaveLauncher.transform.SetParent(modelPivot.transform, false);
            AddPart(rig._attShockwaveLauncher.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.048f, 0.38f), new Vector3(0.040f, 0.15f, 0.040f), new Vector3(90f, 0f, 0f), darkTitanium);
            var swRing1 = AddPart(rig._attShockwaveLauncher.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.048f, 0.48f), new Vector3(0.045f, 0.009f, 0.045f), new Vector3(90f, 0f, 0f), glowCyan);
            var swRing2 = AddPart(rig._attShockwaveLauncher.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.048f, 0.42f), new Vector3(0.045f, 0.009f, 0.045f), new Vector3(90f, 0f, 0f), glowCyan);
            rig.EnergyRenderers.Add(swRing1.GetComponent<Renderer>());
            rig.EnergyRenderers.Add(swRing2.GetComponent<Renderer>());
            rig._attShockwaveLauncher.SetActive(false);

            rig._attApexOverclock = new GameObject("Attachment_ApexOverclock");
            rig._attApexOverclock.transform.SetParent(modelPivot.transform, false);
            Mesh wing = IdhHighFidelityMeshes.GetDeltaWingMesh();
            AddCustom(rig._attApexOverclock.transform, wing, new Vector3( 0.038f, 0.028f, 0.36f), new Vector3(0.022f, 0.044f, 0.15f), new Vector3(0f, 0f, 22f), goldMetal);
            AddCustom(rig._attApexOverclock.transform, wing, new Vector3(-0.038f, 0.028f, 0.36f), new Vector3(-0.022f, 0.044f, 0.15f), new Vector3(0f, 0f, -22f), goldMetal);
            rig._attApexOverclock.SetActive(false);

            // 3. Underslung Plasma Energy Cell (detaches cleanly during [R] reload!)
            var magRoot = new GameObject("PlasmaMagazine");
            magRoot.transform.SetParent(modelPivot.transform, false);
            rig._magRestPos = new Vector3(0f, -0.068f, 0.16f);
            magRoot.transform.localPosition = rig._magRestPos;
            AddCustom(magRoot.transform, canister, Vector3.zero, new Vector3(0.056f, 0.095f, 0.068f), new Vector3(12f, 0f, 0f), darkTitanium);
            var magCell = AddPart(magRoot.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.032f, 0.036f, 0.032f), new Vector3(12f, 0f, 0f), glowCyan);
            rig.EnergyRenderers.Add(magCell.GetComponent<Renderer>());
            rig.MagazineTransform = magRoot.transform;

            // 4. Muzzle Tip, Flash Burst & Point Light right at the rifle barrel exit!
            var muzzleGo = new GameObject("MuzzleTip");
            muzzleGo.transform.SetParent(modelPivot.transform, false);
            muzzleGo.transform.localPosition = new Vector3(0f, muzzleY, muzzleZ);
            rig.MuzzleTip = muzzleGo.transform;

            var burst = AddPart(muzzleGo.transform, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.068f, 0.068f, 0.22f), Vector3.zero, glowCyan);
            burst.SetActive(false);
            rig.MuzzleBurstMesh = burst;
            rig.EnergyRenderers.Add(burst.GetComponent<Renderer>());

            var lightGo = new GameObject("MuzzleLight");
            lightGo.transform.SetParent(muzzleGo.transform, false);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.2f, 0.92f, 1f);
            light.range = 10f;
            light.intensity = 5.5f;
            light.enabled = false;
            rig.MuzzleLight = light;

            return rig;
        }

        public void SetUpgradeAttachments(bool rapidPlasma, bool shockwaveAoE, bool apexOverclock)
        {
            if (_attRapidPlasma != null && _attRapidPlasma.activeSelf != rapidPlasma)
                _attRapidPlasma.SetActive(rapidPlasma);
            if (_attShockwaveLauncher != null && _attShockwaveLauncher.activeSelf != shockwaveAoE)
                _attShockwaveLauncher.SetActive(shockwaveAoE);
            if (_attApexOverclock != null && _attApexOverclock.activeSelf != apexOverclock)
                _attApexOverclock.SetActive(apexOverclock);
        }

        public void SetEnergyColor(Color c)
        {
            if (_lastEnergyColor == c) return;
            _lastEnergyColor = c;
            foreach (var r in EnergyRenderers)
            {
                if (r == null) continue;
                // Only tint pure emissive energy parts (preserve multi-material gun chassis!)
                if (r.sharedMaterials != null && r.sharedMaterials.Length > 1)
                {
                    var mats = r.materials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] != null && mats[i].IsKeywordEnabled("_EMISSION"))
                        {
                            mats[i].color = c;
                            mats[i].SetColor("_EmissionColor", c * 1.45f);
                        }
                    }
                    r.materials = mats;
                }
                else
                {
                    r.material.color = c;
                    r.material.EnableKeyword("_EMISSION");
                    r.material.SetColor("_EmissionColor", c * 1.45f);
                }
            }
            if (MuzzleLight != null) MuzzleLight.color = c;
        }

        public void UpdateAmmoLeds(int ammo, int maxAmmo)
        {
            int lit = maxAmmo > 0 ? Mathf.CeilToInt((ammo / (float)maxAmmo) * AmmoLedRenderers.Count) : 0;
            if (lit == _lastAmmoLit) return;
            _lastAmmoLit = lit;

            Color activeCol = lit <= 1 ? new Color(1f, 0.2f, 0.2f) : new Color(0.15f, 0.95f, 1f);
            Color offCol = new Color(0.08f, 0.10f, 0.12f);

            for (int i = 0; i < AmmoLedRenderers.Count; i++)
            {
                var r = AmmoLedRenderers[i];
                if (r == null) continue;
                bool on = i < lit;
                r.material.color = on ? activeCol : offCol;
                r.material.EnableKeyword("_EMISSION");
                r.material.SetColor("_EmissionColor", on ? activeCol * 1.4f : Color.black);
            }
        }

        public void AnimateReload(bool reloading, float progress01)
        {
            if (MagazineTransform != null)
            {
                if (!reloading)
                {
                    MagazineTransform.localPosition = Vector3.Lerp(MagazineTransform.localPosition, _magRestPos, 16f * Time.deltaTime);
                }
                else
                {
                    float drop = progress01 < 0.5f ? (progress01 * 2f) : ((1f - progress01) * 2f);
                    MagazineTransform.localPosition = _magRestPos + new Vector3(0f, -0.14f * drop, 0f);
                }
            }

            if (_modelRoot != null)
            {
                if (!reloading)
                {
                    _modelRoot.localRotation = Quaternion.Slerp(_modelRoot.localRotation, _modelRestRot, 14f * Time.deltaTime);
                }
                else
                {
                    float tilt = Mathf.Sin(progress01 * Mathf.PI);
                    Quaternion targetRot = Quaternion.Euler(14f * tilt, 0f, -24f * tilt);
                    _modelRoot.localRotation = Quaternion.Slerp(_modelRoot.localRotation, targetRot, 14f * Time.deltaTime);
                }
            }
        }

        private static GameObject AddCustom(Transform parent, Mesh mesh, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        private static GameObject AddPart(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
}
