using System.Collections.Generic;
using UnityEngine;

namespace IdhHarness
{
    /// <summary>
    /// High-Fidelity 3D Sci-Fi Energy Rifle Rig (Frontier Breach v22).
    ///
    /// - Blender-prepped CC0 `Weapons/SciFiEnergyRifle` FBX with a true HOLLOW SEE-THROUGH
    ///   holographic reflex scope centered dead-on X=0 (`SightCenterLocalY = 0.0963f`)!
    /// - Unmistakable Overclock MK1..MK5+ visual chassis & energy halo transformations
    ///   plus bold physical bolt-on Rapid Plasma, Shockwave Launcher & Apex Gold hardware!
    /// - Tactile 4-Stage FPS Reload Choreography (Cant & Eject -> Fresh Cell Slap -> Charge Rack -> Return).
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
        private MeshRenderer _mainRifleRenderer;
        private readonly List<int> _chassisMatSlots = new List<int>();
        private GameObject _attRapidPlasma;
        private GameObject _attShockwaveLauncher;
        private GameObject _attApexOverclock;
        private GameObject _attOverclockTier2;
        private GameObject _attOverclockTier3;
        private GameObject _attOverclockTier4;

        private Vector3 _magRestPos;
        private Color _lastEnergyColor = Color.clear;
        private int _lastAmmoLit = -1;
        private int _lastMkLevel = -1;

        // Exact Blender-verified hollow optical centerline (X = 0.0000, Y = 0.0963, Z = 0.1000)
        public const float SightCenterLocalY = 0.0963f;

        public static IdhSciFiRifleRig Build(Transform parentCamera, Material metalBodyMat, Material darkGripMat)
        {
            var root = new GameObject("SciFiPulseCarbine");
            root.transform.SetParent(parentCamera, false);
            var rig = root.AddComponent<IdhSciFiRifleRig>();

            Material glowCyan = IdhProceduralPbr.CreateCrystalEnergyMaterial(new Color(0.14f, 0.94f, 1.0f));
            Material holoRed = IdhProceduralPbr.CreateCrystalEnergyMaterial(new Color(1.0f, 0.22f, 0.28f));
            Material goldMetal = IdhProceduralPbr.CreateSciFiMetalPbrMaterial(new Color(0.95f, 0.78f, 0.28f), 0.90f, 0.82f);
            Material gunMetalBronze = IdhProceduralPbr.CreateSciFiMetalPbrMaterial(new Color(0.54f, 0.44f, 0.26f), 0.82f, 0.68f);
            Material gunMetalSilver = IdhProceduralPbr.CreateSciFiMetalPbrMaterial(new Color(0.72f, 0.77f, 0.84f), 0.82f, 0.74f);
            Material darkTitanium = IdhProceduralPbr.CreateSciFiMetalPbrMaterial(new Color(0.14f, 0.16f, 0.21f), 0.76f, 0.54f);
            Material tacticalWrap = new Material(Shader.Find("Standard")) { color = new Color(0.24f, 0.18f, 0.14f) };
            tacticalWrap.SetFloat("_Metallic", 0.08f);
            tacticalWrap.SetFloat("_Glossiness", 0.24f);

            var modelPivot = new GameObject("RifleModelPivot");
            modelPivot.transform.SetParent(root.transform, false);
            rig._modelRoot = modelPivot.transform;

            GameObject fbxPrefab = Resources.Load<GameObject>("Weapons/SciFiEnergyRifle");
            float muzzleZ = 0.59f;
            float muzzleY = 0.012f;

            if (fbxPrefab != null)
            {
                var inst = Instantiate(fbxPrefab, modelPivot.transform, false);
                inst.name = "SciFiEnergyRifle_Mesh";

                foreach (var col in inst.GetComponentsInChildren<Collider>())
                    DestroyImmediate(col);

                MeshFilter mf = inst.GetComponentInChildren<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    Bounds b = mf.sharedMesh.bounds;
                    if (b.min.z < -b.max.z)
                        inst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    muzzleZ = Mathf.Max(Mathf.Abs(b.min.z), Mathf.Abs(b.max.z)) + 0.02f;
                }

                foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>())
                {
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    rig._mainRifleRenderer = mr;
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
                        else if (mName.Contains("yellow"))
                        {
                            upgraded[i] = new Material(gunMetalBronze);
                            rig._chassisMatSlots.Add(i);
                        }
                        else if (mName.Contains("white") || mName.Contains("accent"))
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

                // Crisp illuminated holographic cross/dot reticle centered DEAD-ON inside the hollow see-through scope!
                const float reticleZ = 0.10f;
                AddPart(modelPivot.transform, PrimitiveType.Sphere, new Vector3(0f, SightCenterLocalY, reticleZ), Vector3.one * 0.0024f, Vector3.zero, holoRed);
                AddPart(modelPivot.transform, PrimitiveType.Cube, new Vector3(-0.0085f, SightCenterLocalY, reticleZ), new Vector3(0.0055f, 0.0010f, 0.0010f), Vector3.zero, holoRed);
                AddPart(modelPivot.transform, PrimitiveType.Cube, new Vector3( 0.0085f, SightCenterLocalY, reticleZ), new Vector3(0.0055f, 0.0010f, 0.0010f), Vector3.zero, holoRed);
                AddPart(modelPivot.transform, PrimitiveType.Cube, new Vector3(0f, SightCenterLocalY - 0.0085f, reticleZ), new Vector3(0.0010f, 0.0055f, 0.0010f), Vector3.zero, holoRed);

                // Glowing flank plasma rails
                var stripL = AddPart(modelPivot.transform, PrimitiveType.Cylinder, new Vector3(-0.036f, 0.008f, 0.27f), new Vector3(0.007f, 0.17f, 0.007f), new Vector3(90f, 0f, 0f), glowCyan);
                var stripR = AddPart(modelPivot.transform, PrimitiveType.Cylinder, new Vector3( 0.036f, 0.008f, 0.27f), new Vector3(0.007f, 0.17f, 0.007f), new Vector3(90f, 0f, 0f), glowCyan);
                rig.EnergyRenderers.Add(stripL.GetComponent<Renderer>());
                rig.EnergyRenderers.Add(stripR.GetComponent<Renderer>());

                // Diegetic Rear Ammo Counter LEDs cleanly visible behind the scope rail
                for (int i = 0; i < 6; i++)
                {
                    float lx = -0.0175f + i * 0.007f;
                    var led = AddPart(modelPivot.transform, PrimitiveType.Sphere, new Vector3(lx, 0.052f, -0.045f), new Vector3(0.0046f, 0.0072f, 0.004f), Vector3.zero, glowCyan);
                    rig.AmmoLedRenderers.Add(led.GetComponent<Renderer>());
                }
            }

            // 2. Unmistakable Overclock MK2 / MK3 / MK4+ Visual Energy Hardware!
            Mesh canister = IdhHighFidelityMeshes.GetAmmoCanisterMesh();
            rig._attOverclockTier2 = new GameObject("Overclock_MK2_Coils");
            rig._attOverclockTier2.transform.SetParent(modelPivot.transform, false);
            for (int r = 0; r < 3; r++)
            {
                var ring = AddPart(rig._attOverclockTier2.transform, PrimitiveType.Cylinder,
                    new Vector3(0f, 0.016f, 0.34f + r * 0.075f), new Vector3(0.068f, 0.006f, 0.068f), new Vector3(90f, 0f, 0f), glowCyan);
                rig.EnergyRenderers.Add(ring.GetComponent<Renderer>());
            }
            rig._attOverclockTier2.SetActive(false);

            rig._attOverclockTier3 = new GameObject("Overclock_MK3_ReactorShroud");
            rig._attOverclockTier3.transform.SetParent(modelPivot.transform, false);
            var cellL = AddCustom(rig._attOverclockTier3.transform, canister, new Vector3(-0.054f, 0.022f, 0.22f), new Vector3(0.044f, 0.12f, 0.044f), new Vector3(90f, 0f, 0f), glowCyan);
            var cellR = AddCustom(rig._attOverclockTier3.transform, canister, new Vector3( 0.054f, 0.022f, 0.22f), new Vector3(0.044f, 0.12f, 0.044f), new Vector3(90f, 0f, 0f), glowCyan);
            rig.EnergyRenderers.Add(cellL.GetComponent<Renderer>());
            rig.EnergyRenderers.Add(cellR.GetComponent<Renderer>());
            rig._attOverclockTier3.SetActive(false);

            rig._attOverclockTier4 = new GameObject("Overclock_MK4_HaloWings");
            rig._attOverclockTier4.transform.SetParent(modelPivot.transform, false);
            Mesh wing = IdhHighFidelityMeshes.GetDeltaWingMesh();
            var finL = AddCustom(rig._attOverclockTier4.transform, wing, new Vector3(-0.046f, 0.036f, 0.42f), new Vector3(-0.026f, 0.050f, 0.18f), new Vector3(0f, 0f, -28f), glowCyan);
            var finR = AddCustom(rig._attOverclockTier4.transform, wing, new Vector3( 0.046f, 0.036f, 0.42f), new Vector3( 0.026f, 0.050f, 0.18f), new Vector3(0f, 0f,  28f), glowCyan);
            rig.EnergyRenderers.Add(finL.GetComponent<Renderer>());
            rig.EnergyRenderers.Add(finR.GetComponent<Renderer>());
            rig._attOverclockTier4.SetActive(false);

            // 3. Bold Perk Bolt-On Hardware (Rapid Plasma, Shockwave Launcher, Apex Overclock Relic!)
            rig._attRapidPlasma = new GameObject("Attachment_RapidPlasma");
            rig._attRapidPlasma.transform.SetParent(modelPivot.transform, false);
            AddPart(rig._attRapidPlasma.transform, PrimitiveType.Cylinder, new Vector3(-0.028f, 0.014f, 0.56f), new Vector3(0.018f, 0.16f, 0.018f), new Vector3(90f, 0f, 0f), gunMetalSilver);
            AddPart(rig._attRapidPlasma.transform, PrimitiveType.Cylinder, new Vector3( 0.028f, 0.014f, 0.56f), new Vector3(0.018f, 0.16f, 0.018f), new Vector3(90f, 0f, 0f), gunMetalSilver);
            var rpGlowL = AddPart(rig._attRapidPlasma.transform, PrimitiveType.Cylinder, new Vector3(-0.028f, 0.014f, 0.65f), new Vector3(0.022f, 0.012f, 0.022f), new Vector3(90f, 0f, 0f), glowCyan);
            var rpGlowR = AddPart(rig._attRapidPlasma.transform, PrimitiveType.Cylinder, new Vector3( 0.028f, 0.014f, 0.65f), new Vector3(0.022f, 0.012f, 0.022f), new Vector3(90f, 0f, 0f), glowCyan);
            rig.EnergyRenderers.Add(rpGlowL.GetComponent<Renderer>());
            rig.EnergyRenderers.Add(rpGlowR.GetComponent<Renderer>());
            rig._attRapidPlasma.SetActive(false);

            rig._attShockwaveLauncher = new GameObject("Attachment_ShockwaveLauncher");
            rig._attShockwaveLauncher.transform.SetParent(modelPivot.transform, false);
            AddPart(rig._attShockwaveLauncher.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.052f, 0.40f), new Vector3(0.048f, 0.17f, 0.048f), new Vector3(90f, 0f, 0f), darkTitanium);
            var swRing1 = AddPart(rig._attShockwaveLauncher.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.052f, 0.51f), new Vector3(0.054f, 0.011f, 0.054f), new Vector3(90f, 0f, 0f), glowCyan);
            var swRing2 = AddPart(rig._attShockwaveLauncher.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.052f, 0.44f), new Vector3(0.054f, 0.011f, 0.054f), new Vector3(90f, 0f, 0f), glowCyan);
            rig.EnergyRenderers.Add(swRing1.GetComponent<Renderer>());
            rig.EnergyRenderers.Add(swRing2.GetComponent<Renderer>());
            rig._attShockwaveLauncher.SetActive(false);

            rig._attApexOverclock = new GameObject("Attachment_ApexOverclock");
            rig._attApexOverclock.transform.SetParent(modelPivot.transform, false);
            AddCustom(rig._attApexOverclock.transform, wing, new Vector3( 0.042f, 0.042f, 0.34f), new Vector3(0.028f, 0.058f, 0.20f), new Vector3(0f, 0f, 24f), goldMetal);
            AddCustom(rig._attApexOverclock.transform, wing, new Vector3(-0.042f, 0.042f, 0.34f), new Vector3(-0.028f, 0.058f, 0.20f), new Vector3(0f, 0f, -24f), goldMetal);
            rig._attApexOverclock.SetActive(false);

            // 4. Underslung Glowing Plasma Cell Magazine (animated smoothly during 4-stage [R] reload!)
            var magRoot = new GameObject("PlasmaMagazine");
            magRoot.transform.SetParent(modelPivot.transform, false);
            rig._magRestPos = new Vector3(0f, -0.072f, 0.16f);
            magRoot.transform.localPosition = rig._magRestPos;
            AddCustom(magRoot.transform, canister, Vector3.zero, new Vector3(0.058f, 0.105f, 0.072f), new Vector3(12f, 0f, 0f), darkTitanium);
            var magCell = AddPart(magRoot.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.036f, 0.042f, 0.036f), new Vector3(12f, 0f, 0f), glowCyan);
            rig.EnergyRenderers.Add(magCell.GetComponent<Renderer>());
            rig.MagazineTransform = magRoot.transform;

            // 5. Muzzle Tip, Flash Burst & Dynamic Point Light
            var muzzleGo = new GameObject("MuzzleTip");
            muzzleGo.transform.SetParent(modelPivot.transform, false);
            muzzleGo.transform.localPosition = new Vector3(0f, muzzleY, muzzleZ);
            rig.MuzzleTip = muzzleGo.transform;

            var burst = AddPart(muzzleGo.transform, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.068f, 0.068f, 0.24f), Vector3.zero, glowCyan);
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

        /// <summary>
        /// Visually evolves the rifle chassis finish + bolt-on energy accelerator hardware for MK 1 -> MK 5+!
        /// </summary>
        public void SetWeaponOverclockTier(int mkLevel)
        {
            if (_lastMkLevel == mkLevel) return;
            _lastMkLevel = mkLevel;

            if (_attOverclockTier2 != null) _attOverclockTier2.SetActive(mkLevel >= 2);
            if (_attOverclockTier3 != null) _attOverclockTier3.SetActive(mkLevel >= 3);
            if (_attOverclockTier4 != null) _attOverclockTier4.SetActive(mkLevel >= 4);

            if (_mainRifleRenderer != null && _chassisMatSlots.Count > 0)
            {
                Color chassisCol;
                float smooth;
                if (mkLevel >= 5) { chassisCol = new Color(0.95f, 0.78f, 0.28f); smooth = 0.88f; }       // Masterwork Gold
                else if (mkLevel == 4) { chassisCol = new Color(0.42f, 0.20f, 0.68f); smooth = 0.82f; }  // Void Violet
                else if (mkLevel == 3) { chassisCol = new Color(0.76f, 0.22f, 0.18f); smooth = 0.78f; }  // Crimson Forge
                else if (mkLevel == 2) { chassisCol = new Color(0.22f, 0.48f, 0.82f); smooth = 0.74f; }  // Cobalt Alloy
                else { chassisCol = new Color(0.54f, 0.44f, 0.26f); smooth = 0.66f; }                    // Frontier Bronze

                var mats = _mainRifleRenderer.materials;
                for (int i = 0; i < _chassisMatSlots.Count; i++)
                {
                    int slot = _chassisMatSlots[i];
                    if (slot >= 0 && slot < mats.Length && mats[slot] != null)
                    {
                        mats[slot].color = chassisCol;
                        mats[slot].SetFloat("_Glossiness", smooth);
                    }
                }
                _mainRifleRenderer.materials = mats;
            }
        }

        public void SetEnergyColor(Color c)
        {
            if (_lastEnergyColor == c) return;
            _lastEnergyColor = c;
            foreach (var r in EnergyRenderers)
            {
                if (r == null) continue;
                if (r.sharedMaterials != null && r.sharedMaterials.Length > 1)
                {
                    var mats = r.materials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] != null && mats[i].IsKeywordEnabled("_EMISSION"))
                        {
                            mats[i].color = c;
                            mats[i].SetColor("_EmissionColor", c * 1.65f);
                        }
                    }
                    r.materials = mats;
                }
                else
                {
                    r.material.color = c;
                    r.material.EnableKeyword("_EMISSION");
                    r.material.SetColor("_EmissionColor", c * 1.65f);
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

        /// <summary>
        /// Tactile 4-Stage FPS Tactical Reload Choreography:
        ///  0.00-0.24: Sideways cant + snap plasma cell eject downward
        ///  0.24-0.58: Dip & slide fresh glowing plasma cell up into mag well + upward bump impulse
        ///  0.58-0.84: Bolt/charge rack backward kick & sequential LED sweep
        ///  0.84-1.00: Crisp damped snap back on target
        /// </summary>
        public void AnimateReload(bool reloading, float p)
        {
            if (_modelRoot == null) return;
            if (!reloading)
            {
                _modelRoot.localPosition = Vector3.Lerp(_modelRoot.localPosition, Vector3.zero, 16f * Time.deltaTime);
                _modelRoot.localRotation = Quaternion.Slerp(_modelRoot.localRotation, Quaternion.identity, 16f * Time.deltaTime);
                if (MagazineTransform != null)
                {
                    MagazineTransform.localPosition = Vector3.Lerp(MagazineTransform.localPosition, _magRestPos, 18f * Time.deltaTime);
                    MagazineTransform.localRotation = Quaternion.Slerp(MagazineTransform.localRotation, Quaternion.identity, 18f * Time.deltaTime);
                }
                return;
            }

            Vector3 bodyPos;
            Vector3 bodyEuler;
            Vector3 magOff = Vector3.zero;
            float magPitch = 0f;

            if (p < 0.24f)
            {
                // Stage 1: Cant rifle sideways & pop spent cell out
                float u = Smooth01(p / 0.24f);
                bodyPos = Vector3.Lerp(Vector3.zero, new Vector3(-0.055f, -0.045f, -0.06f), u);
                bodyEuler = Vector3.Lerp(Vector3.zero, new Vector3(16f, -12f, -38f), u);
                float ejectU = Mathf.Clamp01((p - 0.08f) / 0.16f);
                magOff = new Vector3(0f, -0.26f * ejectU * ejectU, -0.04f * ejectU);
                magPitch = 28f * ejectU;
            }
            else if (p < 0.58f)
            {
                // Stage 2: Bring fresh cell cleanly up into receiver with tactile slap bump at 0.52..0.58
                float u = Smooth01((p - 0.24f) / 0.34f);
                float slapBump = p > 0.50f ? Mathf.Sin(((p - 0.50f) / 0.08f) * Mathf.PI) * 0.022f : 0f;
                bodyPos = new Vector3(-0.055f, -0.045f + slapBump, -0.06f);
                bodyEuler = new Vector3(16f - slapBump * 220f, -12f, -38f);
                float ins = Smooth01(Mathf.Clamp01((p - 0.30f) / 0.22f));
                magOff = Vector3.Lerp(new Vector3(0f, -0.28f, -0.02f), Vector3.zero, ins);
                magPitch = Mathf.Lerp(22f, 0f, ins);
            }
            else if (p < 0.84f)
            {
                // Stage 3: Charge bolt / magnetic rail rack (crisp backward kick & roll settle!)
                float u = (p - 0.58f) / 0.26f;
                float rackKick = Mathf.Sin(u * Mathf.PI);
                bodyPos = Vector3.Lerp(new Vector3(-0.055f, -0.045f, -0.06f), new Vector3(-0.015f, -0.01f, -0.02f), Smooth01(u))
                        + new Vector3(0f, 0.008f * rackKick, -0.055f * rackKick);
                bodyEuler = Vector3.Lerp(new Vector3(16f, -12f, -38f), new Vector3(4f, -3f, -10f), Smooth01(u))
                          + new Vector3(-9f * rackKick, 0f, 12f * rackKick);
                // Sweep rear LEDs back on sequentially as the coil charges!
                int sweepLit = Mathf.Clamp(Mathf.CeilToInt(u * AmmoLedRenderers.Count), 1, AmmoLedRenderers.Count);
                _lastAmmoLit = -1;
                UpdateAmmoLeds(sweepLit, AmmoLedRenderers.Count);
            }
            else
            {
                // Stage 4: Snap crisply back to ready stance
                float u = Smooth01((p - 0.84f) / 0.16f);
                bodyPos = Vector3.Lerp(new Vector3(-0.015f, -0.01f, -0.02f), Vector3.zero, u);
                bodyEuler = Vector3.Lerp(new Vector3(4f, -3f, -10f), Vector3.zero, u);
            }

            _modelRoot.localPosition = bodyPos;
            _modelRoot.localRotation = Quaternion.Euler(bodyEuler);
            if (MagazineTransform != null)
            {
                MagazineTransform.localPosition = _magRestPos + magOff;
                MagazineTransform.localRotation = Quaternion.Euler(magPitch, 0f, 0f);
            }
        }

        private static float Smooth01(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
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
