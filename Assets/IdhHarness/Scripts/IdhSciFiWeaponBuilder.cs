using System.Collections.Generic;
using UnityEngine;

namespace IdhHarness
{
    /// <summary>
    /// Sculpted Curved Non-Blocky Sci-Fi Pulse Carbine (Frontier Breach v17).
    ///
    /// Replaces boxy primitive bricks with lathe-turned curved receiver shells, beveled octagonal
    /// armored shrouds, fluted twin-tube barrel + perforated cooling jacket, sculpted ergonomic
    /// grips, precision beveled holographic reflex optic, diegetic rear ammo LEDs, and physical
    /// bolt-on upgrade hardware (Rapid Plasma, Shockwave Launcher, Apex Gold Fins).
    /// </summary>
    public class IdhSciFiRifleRig : MonoBehaviour
    {
        public Transform MagazineTransform;
        public Transform MuzzleTip;
        public Light MuzzleLight;
        public GameObject MuzzleBurstMesh;
        public List<Renderer> EnergyRenderers = new List<Renderer>();
        public List<Renderer> AmmoLedRenderers = new List<Renderer>();

        private GameObject _attRapidPlasma;
        private GameObject _attShockwaveLauncher;
        private GameObject _attApexOverclock;

        private Vector3 _magRestPos;
        private Color _lastEnergyColor = Color.clear;
        private int _lastAmmoLit = -1;

        public const float SightCenterLocalY = 0.114f;

        public static IdhSciFiRifleRig Build(Transform parentCamera, Material metalBodyMat, Material darkGripMat)
        {
            var root = new GameObject("SciFiPulseCarbine");
            root.transform.SetParent(parentCamera, false);
            var rig = root.AddComponent<IdhSciFiRifleRig>();

            Material glowCyan = IdhProceduralPbr.CreateCrystalEnergyMaterial(new Color(0.14f, 0.94f, 1.0f));
            Material holoRed = IdhProceduralPbr.CreateCrystalEnergyMaterial(new Color(1.0f, 0.22f, 0.28f));
            Material goldMetal = IdhProceduralPbr.CreateSciFiMetalPbrMaterial(new Color(0.95f, 0.78f, 0.28f), 0.90f, 0.82f);
            Material sightGlass = IdhProceduralPbr.CreateTranslucentEnergyMaterial(new Color(0.16f, 0.85f, 1.0f), 0.12f);
            Material gunMetalBright = new Material(metalBodyMat) { color = new Color(0.68f, 0.74f, 0.82f) };
            Material darkTitanium = new Material(darkGripMat) { color = new Color(0.15f, 0.18f, 0.23f) };

            Mesh fuselage = IdhHighFidelityMeshes.GetCurvedFuselageMesh();
            Mesh pod = IdhHighFidelityMeshes.GetArmoredPodMesh();
            Mesh limb = IdhHighFidelityMeshes.GetTaperedLimbMesh();
            Mesh canister = IdhHighFidelityMeshes.GetAmmoCanisterMesh();

            // 1. Curved Lathed Ergonomic Receiver Chassis + Tapered Forward Shroud (NO brick cubes!)
            AddCustom(root.transform, fuselage, new Vector3(0f, 0.018f, 0.10f), new Vector3(0.088f, 0.105f, 0.34f), Vector3.zero, gunMetalBright);
            AddCustom(root.transform, fuselage, new Vector3(0f, 0.028f, 0.28f), new Vector3(0.072f, 0.078f, 0.24f), new Vector3(2f, 0f, 0f), darkTitanium);
            AddCustom(root.transform, pod, new Vector3(0f, -0.024f, 0.06f), new Vector3(0.058f, 0.055f, 0.32f), Vector3.zero, darkTitanium);

            // Sculpted Cheek-Rest Buttstock & Tapered Ergonomic Pistol Grip / Angled Foregrip
            AddCustom(root.transform, fuselage, new Vector3(0f, 0.002f, -0.18f), new Vector3(0.062f, 0.085f, 0.16f), Vector3.zero, darkTitanium);
            AddCustom(root.transform, limb, new Vector3(0f, -0.032f, -0.07f), new Vector3(0.14f, 0.15f, 0.18f), new Vector3(22f, 0f, 0f), darkTitanium);
            AddCustom(root.transform, limb, new Vector3(0f, -0.036f, 0.24f), new Vector3(0.11f, 0.095f, 0.14f), new Vector3(-24f, 0f, 0f), darkTitanium);

            // 2. Precision Fluted Plasma Barrel + Cylindrical Perforated Cooling Shroud + Tapered Muzzle Brake
            AddPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.036f, 0.48f), new Vector3(0.024f, 0.17f, 0.024f), new Vector3(90f, 0f, 0f), darkTitanium);
            AddPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.002f, 0.42f), new Vector3(0.018f, 0.13f, 0.018f), new Vector3(90f, 0f, 0f), gunMetalBright);
            AddCustom(root.transform, canister, new Vector3(0f, 0.036f, 0.60f), new Vector3(0.068f, 0.072f, 0.068f), new Vector3(90f, 0f, 0f), darkTitanium);
            for (int r = 0; r < 4; r++)
            {
                AddPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.036f, 0.36f + r * 0.048f), new Vector3(0.042f, 0.008f, 0.042f), new Vector3(90f, 0f, 0f), gunMetalBright);
            }

            // 3. Sleek Cylindrical Side Plasma Energy Conduits & Magnetic Accelerator Core
            var leftTube = AddPart(root.transform, PrimitiveType.Cylinder, new Vector3(-0.042f, 0.026f, 0.24f), new Vector3(0.011f, 0.17f, 0.011f), new Vector3(90f, 0f, 0f), glowCyan);
            var rightTube = AddPart(root.transform, PrimitiveType.Cylinder, new Vector3(0.042f, 0.026f, 0.24f), new Vector3(0.011f, 0.17f, 0.011f), new Vector3(90f, 0f, 0f), glowCyan);
            var coreCoil = AddPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.022f, 0.34f), new Vector3(0.034f, 0.088f, 0.034f), new Vector3(90f, 0f, 0f), glowCyan);
            rig.EnergyRenderers.Add(leftTube.GetComponent<Renderer>());
            rig.EnergyRenderers.Add(rightTube.GetComponent<Renderer>());
            rig.EnergyRenderers.Add(coreCoil.GetComponent<Renderer>());

            // 4. Precision Curved Holographic Reflex Optic (clean circular/beveled shroud for RMB ADS!)
            float sy = SightCenterLocalY;
            AddCustom(root.transform, pod, new Vector3(0f, 0.070f, 0.03f), new Vector3(0.062f, 0.022f, 0.11f), Vector3.zero, darkTitanium);
            AddPart(root.transform, PrimitiveType.Cylinder, new Vector3(-0.028f, sy - 0.004f, 0.03f), new Vector3(0.008f, 0.032f, 0.048f), new Vector3(0f, 0f, -10f), darkTitanium);
            AddPart(root.transform, PrimitiveType.Cylinder, new Vector3( 0.028f, sy - 0.004f, 0.03f), new Vector3(0.008f, 0.032f, 0.048f), new Vector3(0f, 0f,  10f), darkTitanium);
            AddCustom(root.transform, fuselage, new Vector3(0f, sy + 0.030f, 0.03f), new Vector3(0.056f, 0.014f, 0.046f), Vector3.zero, gunMetalBright);
            AddPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, sy, 0.03f), new Vector3(0.052f, 0.0012f, 0.052f), new Vector3(90f, 0f, 0f), sightGlass);
            AddPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, sy, 0.036f), Vector3.one * 0.0036f, Vector3.zero, holoRed);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(-0.011f, sy, 0.036f), new Vector3(0.006f, 0.0015f, 0.0015f), Vector3.zero, holoRed);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3( 0.011f, sy, 0.036f), new Vector3(0.006f, 0.0015f, 0.0015f), Vector3.zero, holoRed);

            // 5. Diegetic Rear Curved Ammo Counter LEDs
            for (int i = 0; i < 6; i++)
            {
                float lx = -0.020f + i * 0.008f;
                var led = AddPart(root.transform, PrimitiveType.Sphere, new Vector3(lx, 0.048f, -0.105f), new Vector3(0.0055f, 0.009f, 0.005f), Vector3.zero, glowCyan);
                rig.AmmoLedRenderers.Add(led.GetComponent<Renderer>());
            }

            // 6. Physical Bolt-On Upgrade Hardware (curved & aerodynamic!)
            rig._attRapidPlasma = new GameObject("Attachment_RapidPlasma");
            rig._attRapidPlasma.transform.SetParent(root.transform, false);
            AddPart(rig._attRapidPlasma.transform, PrimitiveType.Cylinder, new Vector3(-0.026f, 0.036f, 0.56f), new Vector3(0.016f, 0.14f, 0.016f), new Vector3(90f, 0f, 0f), gunMetalBright);
            AddPart(rig._attRapidPlasma.transform, PrimitiveType.Cylinder, new Vector3( 0.026f, 0.036f, 0.56f), new Vector3(0.016f, 0.14f, 0.016f), new Vector3(90f, 0f, 0f), gunMetalBright);
            AddCustom(rig._attRapidPlasma.transform, canister, new Vector3(-0.052f, 0.006f, 0.18f), new Vector3(0.055f, 0.11f, 0.055f), new Vector3(90f, 0f, 0f), darkTitanium);
            AddCustom(rig._attRapidPlasma.transform, canister, new Vector3( 0.052f, 0.006f, 0.18f), new Vector3(0.055f, 0.11f, 0.055f), new Vector3(90f, 0f, 0f), darkTitanium);
            rig._attRapidPlasma.SetActive(false);

            rig._attShockwaveLauncher = new GameObject("Attachment_ShockwaveLauncher");
            rig._attShockwaveLauncher.transform.SetParent(root.transform, false);
            AddPart(rig._attShockwaveLauncher.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.044f, 0.42f), new Vector3(0.046f, 0.16f, 0.046f), new Vector3(90f, 0f, 0f), darkTitanium);
            var swRing1 = AddPart(rig._attShockwaveLauncher.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.044f, 0.52f), new Vector3(0.052f, 0.011f, 0.052f), new Vector3(90f, 0f, 0f), glowCyan);
            var swRing2 = AddPart(rig._attShockwaveLauncher.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.044f, 0.46f), new Vector3(0.052f, 0.011f, 0.052f), new Vector3(90f, 0f, 0f), glowCyan);
            rig.EnergyRenderers.Add(swRing1.GetComponent<Renderer>());
            rig.EnergyRenderers.Add(swRing2.GetComponent<Renderer>());
            rig._attShockwaveLauncher.SetActive(false);

            rig._attApexOverclock = new GameObject("Attachment_ApexOverclock");
            rig._attApexOverclock.transform.SetParent(root.transform, false);
            Mesh wing = IdhHighFidelityMeshes.GetDeltaWingMesh();
            AddCustom(rig._attApexOverclock.transform, wing, new Vector3( 0.036f, 0.044f, 0.36f), new Vector3(0.022f, 0.045f, 0.16f), new Vector3(0f, 0f, 22f), goldMetal);
            AddCustom(rig._attApexOverclock.transform, wing, new Vector3(-0.036f, 0.044f, 0.36f), new Vector3(-0.022f, 0.045f, 0.16f), new Vector3(0f, 0f, -22f), goldMetal);
            rig._attApexOverclock.SetActive(false);

            // 7. Cylindrical Glowing Plasma Cell Magazine (detaches cleanly on [R] reload!)
            var magRoot = new GameObject("PlasmaMagazine");
            magRoot.transform.SetParent(root.transform, false);
            rig._magRestPos = new Vector3(0f, -0.088f, 0.11f);
            magRoot.transform.localPosition = rig._magRestPos;
            AddCustom(magRoot.transform, canister, Vector3.zero, new Vector3(0.078f, 0.135f, 0.095f), new Vector3(12f, 0f, 0f), darkTitanium);
            var magCell = AddPart(magRoot.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.042f, 0.045f, 0.042f), new Vector3(12f, 0f, 0f), glowCyan);
            rig.EnergyRenderers.Add(magCell.GetComponent<Renderer>());
            rig.MagazineTransform = magRoot.transform;

            // 8. Muzzle Tip, Flash Burst & Point Light
            var muzzleGo = new GameObject("MuzzleTip");
            muzzleGo.transform.SetParent(root.transform, false);
            muzzleGo.transform.localPosition = new Vector3(0f, 0.036f, 0.65f);
            rig.MuzzleTip = muzzleGo.transform;

            var burst = AddPart(muzzleGo.transform, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.075f, 0.075f, 0.24f), Vector3.zero, glowCyan);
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
                r.material.color = c;
                r.material.EnableKeyword("_EMISSION");
                r.material.SetColor("_EmissionColor", c * 1.45f);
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
            if (MagazineTransform == null) return;
            if (!reloading)
            {
                MagazineTransform.localPosition = Vector3.Lerp(MagazineTransform.localPosition, _magRestPos, 16f * Time.deltaTime);
                return;
            }
            float drop = progress01 < 0.5f ? (progress01 * 2f) : ((1f - progress01) * 2f);
            MagazineTransform.localPosition = _magRestPos + new Vector3(0f, -0.14f * drop, 0f);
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
