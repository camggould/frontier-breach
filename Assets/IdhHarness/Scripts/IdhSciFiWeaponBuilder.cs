using System.Collections.Generic;
using UnityEngine;

namespace IdhHarness
{
    /// <summary>
    /// High-Fidelity Multi-Part PBR Sci-Fi Pulse Rifle (v8 — Physical Upgrade Attachments!):
    /// - Instead of turning bright pink on upgrade, upgrades physically bolt on tactical hardware:
    ///   1. Rapid Plasma: Twin-linked side accelerator coils + extended fluted compensator barrels!
    ///   2. Shockwave AoE: Heavy under-barrel Kinetic Shockwave Launcher tube + electric cyan-indigo pulse rings!
    ///   3. Apex 2x Relic: Gold-titanium overclock cooling fins + forward thermal emitter shroud!
    /// - Precision Holographic Reflex Sight aligned dead-center for smooth RMB ADS
    /// - Diegetic 6-LED Rear Ammo Gauge + Animated Detachable Plasma Magazine on [R] reload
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

        public const float SightCenterLocalY = 0.112f;

        public static IdhSciFiRifleRig Build(Transform parentCamera, Material metalBodyMat, Material darkGripMat)
        {
            var root = new GameObject("SciFiPulseRifle");
            root.transform.SetParent(parentCamera, false);
            var rig = root.AddComponent<IdhSciFiRifleRig>();

            Material glowCyan = IdhProceduralPbr.CreateCrystalEnergyMaterial(new Color(0.12f, 0.92f, 1.0f));
            Material holoRed = IdhProceduralPbr.CreateCrystalEnergyMaterial(new Color(1.0f, 0.20f, 0.25f));
            Material goldMetal = IdhProceduralPbr.CreateSciFiMetalPbrMaterial(new Color(0.95f, 0.78f, 0.28f), 0.90f, 0.80f);
            Material sightGlass = IdhProceduralPbr.CreateTranslucentEnergyMaterial(new Color(0.16f, 0.85f, 1.0f), 0.14f);
            Material gunMetalBright = new Material(metalBodyMat) { color = new Color(0.70f, 0.75f, 0.82f) };
            Material darkTitanium = new Material(darkGripMat) { color = new Color(0.16f, 0.19f, 0.24f) };

            // 1. Sculpted Upper Receiver + Beveled Side Cheek Plates
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.022f, 0.08f), new Vector3(0.068f, 0.074f, 0.44f), Vector3.zero, gunMetalBright);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(-0.036f, 0.024f, 0.12f), new Vector3(0.014f, 0.052f, 0.36f), new Vector3(0f, 0f, 16f), darkTitanium);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0.036f, 0.024f, 0.12f), new Vector3(0.014f, 0.052f, 0.36f), new Vector3(0f, 0f, -16f), darkTitanium);

            // Sloped Forward Handguard Shroud & Top Picatinny Rail
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.036f, 0.29f), new Vector3(0.056f, 0.048f, 0.28f), new Vector3(4f, 0f, 0f), gunMetalBright);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.064f, 0.09f), new Vector3(0.034f, 0.010f, 0.42f), Vector3.zero, darkTitanium);

            // Lower Receiver, Pistol Grip, Foregrip & Stock
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, -0.038f, 0.05f), new Vector3(0.048f, 0.044f, 0.36f), Vector3.zero, darkTitanium);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, -0.105f, -0.09f), new Vector3(0.040f, 0.135f, 0.054f), new Vector3(-22f, 0f, 0f), darkTitanium);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, -0.068f, 0.24f), new Vector3(0.038f, 0.065f, 0.12f), new Vector3(16f, 0f, 0f), darkTitanium);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, -0.008f, -0.20f), new Vector3(0.046f, 0.088f, 0.19f), Vector3.zero, darkTitanium);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.036f, -0.18f), new Vector3(0.050f, 0.018f, 0.14f), Vector3.zero, gunMetalBright);

            // 2. Precision Fluted Twin-Tube Plasma Barrel + Compensator
            AddPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.038f, 0.46f), new Vector3(0.025f, 0.16f, 0.025f), new Vector3(90f, 0f, 0f), darkTitanium);
            AddPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.004f, 0.41f), new Vector3(0.020f, 0.12f, 0.020f), new Vector3(90f, 0f, 0f), gunMetalBright);
            AddPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.038f, 0.59f), new Vector3(0.038f, 0.032f, 0.038f), new Vector3(90f, 0f, 0f), darkTitanium);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(-0.020f, 0.038f, 0.59f), new Vector3(0.008f, 0.044f, 0.052f), Vector3.zero, gunMetalBright);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0.020f, 0.038f, 0.59f), new Vector3(0.008f, 0.044f, 0.052f), Vector3.zero, gunMetalBright);

            // 3. Twin Glowing Side Plasma Rails + Induction Coil
            var leftRail = AddPart(root.transform, PrimitiveType.Cube, new Vector3(-0.042f, 0.030f, 0.25f), new Vector3(0.009f, 0.014f, 0.36f), Vector3.zero, glowCyan);
            var rightRail = AddPart(root.transform, PrimitiveType.Cube, new Vector3(0.042f, 0.030f, 0.25f), new Vector3(0.009f, 0.014f, 0.36f), Vector3.zero, glowCyan);
            var coreCoil = AddPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.018f, 0.33f), new Vector3(0.038f, 0.095f, 0.038f), new Vector3(90f, 0f, 0f), glowCyan);
            rig.EnergyRenderers.Add(leftRail.GetComponent<Renderer>());
            rig.EnergyRenderers.Add(rightRail.GetComponent<Renderer>());
            rig.EnergyRenderers.Add(coreCoil.GetComponent<Renderer>());

            // 4. Machined Heat-Sink Vent Ribs
            for (int i = 0; i < 5; i++)
            {
                AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.062f, 0.17f + i * 0.042f), new Vector3(0.064f, 0.010f, 0.014f), Vector3.zero, darkTitanium);
            }

            // 5. Precision Holographic Reflex Sight (aligned for RMB ADS)
            float sy = SightCenterLocalY;
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.073f, 0.03f), new Vector3(0.054f, 0.014f, 0.095f), Vector3.zero, darkTitanium);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(-0.028f, sy - 0.004f, 0.03f), new Vector3(0.006f, 0.062f, 0.058f), new Vector3(0f, 0f, -8f), darkTitanium);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0.028f, sy - 0.004f, 0.03f), new Vector3(0.006f, 0.062f, 0.058f), new Vector3(0f, 0f, 8f), darkTitanium);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, sy + 0.029f, 0.03f), new Vector3(0.048f, 0.006f, 0.058f), Vector3.zero, darkTitanium);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0f, sy, 0.03f), new Vector3(0.048f, 0.050f, 0.002f), Vector3.zero, sightGlass);
            AddPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, sy, 0.036f), Vector3.one * 0.0038f, Vector3.zero, holoRed);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(-0.011f, sy, 0.036f), new Vector3(0.006f, 0.0016f, 0.0016f), Vector3.zero, holoRed);
            AddPart(root.transform, PrimitiveType.Cube, new Vector3(0.011f, sy, 0.036f), new Vector3(0.006f, 0.0016f, 0.0016f), Vector3.zero, holoRed);

            // 6. Diegetic Rear Ammo Counter LEDs
            for (int i = 0; i < 6; i++)
            {
                float lx = -0.020f + i * 0.008f;
                var led = AddPart(root.transform, PrimitiveType.Cube, new Vector3(lx, 0.044f, -0.141f), new Vector3(0.0055f, 0.012f, 0.004f), Vector3.zero, glowCyan);
                rig.AmmoLedRenderers.Add(led.GetComponent<Renderer>());
            }

            // 7. Physical Weapon Upgrade Attachments (toggled cleanly when perks are claimed!)
            rig._attRapidPlasma = new GameObject("Attachment_RapidPlasma");
            rig._attRapidPlasma.transform.SetParent(root.transform, false);
            AddPart(rig._attRapidPlasma.transform, PrimitiveType.Cylinder, new Vector3(-0.028f, 0.038f, 0.56f), new Vector3(0.018f, 0.14f, 0.018f), new Vector3(90f, 0f, 0f), gunMetalBright);
            AddPart(rig._attRapidPlasma.transform, PrimitiveType.Cylinder, new Vector3(0.028f, 0.038f, 0.56f), new Vector3(0.018f, 0.14f, 0.018f), new Vector3(90f, 0f, 0f), gunMetalBright);
            AddPart(rig._attRapidPlasma.transform, PrimitiveType.Cylinder, new Vector3(-0.052f, 0.008f, 0.18f), new Vector3(0.024f, 0.075f, 0.024f), new Vector3(90f, 0f, 0f), darkTitanium);
            AddPart(rig._attRapidPlasma.transform, PrimitiveType.Cylinder, new Vector3(0.052f, 0.008f, 0.18f), new Vector3(0.024f, 0.075f, 0.024f), new Vector3(90f, 0f, 0f), darkTitanium);
            rig._attRapidPlasma.SetActive(false);

            rig._attShockwaveLauncher = new GameObject("Attachment_ShockwaveLauncher");
            rig._attShockwaveLauncher.transform.SetParent(root.transform, false);
            AddPart(rig._attShockwaveLauncher.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.044f, 0.42f), new Vector3(0.048f, 0.16f, 0.048f), new Vector3(90f, 0f, 0f), darkTitanium);
            var swRing1 = AddPart(rig._attShockwaveLauncher.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.044f, 0.52f), new Vector3(0.054f, 0.012f, 0.054f), new Vector3(90f, 0f, 0f), glowCyan);
            var swRing2 = AddPart(rig._attShockwaveLauncher.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.044f, 0.46f), new Vector3(0.054f, 0.012f, 0.054f), new Vector3(90f, 0f, 0f), glowCyan);
            rig.EnergyRenderers.Add(swRing1.GetComponent<Renderer>());
            rig.EnergyRenderers.Add(swRing2.GetComponent<Renderer>());
            rig._attShockwaveLauncher.SetActive(false);

            rig._attApexOverclock = new GameObject("Attachment_ApexOverclock");
            rig._attApexOverclock.transform.SetParent(root.transform, false);
            AddPart(rig._attApexOverclock.transform, PrimitiveType.Cube, new Vector3(-0.046f, 0.046f, 0.34f), new Vector3(0.012f, 0.022f, 0.24f), new Vector3(0f, 0f, -24f), goldMetal);
            AddPart(rig._attApexOverclock.transform, PrimitiveType.Cube, new Vector3(0.046f, 0.046f, 0.34f), new Vector3(0.012f, 0.022f, 0.24f), new Vector3(0f, 0f, 24f), goldMetal);
            AddPart(rig._attApexOverclock.transform, PrimitiveType.Cube, new Vector3(0f, 0.072f, 0.36f), new Vector3(0.036f, 0.012f, 0.16f), Vector3.zero, goldMetal);
            rig._attApexOverclock.SetActive(false);

            // 8. Animated Detachable Glowing Plasma Magazine
            var magRoot = new GameObject("PlasmaMagazine");
            magRoot.transform.SetParent(root.transform, false);
            rig._magRestPos = new Vector3(0f, -0.092f, 0.11f);
            magRoot.transform.localPosition = rig._magRestPos;
            AddPart(magRoot.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.040f, 0.115f, 0.060f), new Vector3(10f, 0f, 0f), darkTitanium);
            var magCell = AddPart(magRoot.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.044f, 0.078f, 0.022f), new Vector3(10f, 0f, 0f), glowCyan);
            rig.EnergyRenderers.Add(magCell.GetComponent<Renderer>());
            rig.MagazineTransform = magRoot.transform;

            // 9. Muzzle Tip, Flash Burst & Point Light
            var muzzleGo = new GameObject("MuzzleTip");
            muzzleGo.transform.SetParent(root.transform, false);
            muzzleGo.transform.localPosition = new Vector3(0f, 0.038f, 0.65f);
            rig.MuzzleTip = muzzleGo.transform;

            var burst = AddPart(muzzleGo.transform, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.08f, 0.08f, 0.24f), Vector3.zero, glowCyan);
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
                r.material.SetColor("_EmissionColor", c * 1.15f);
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
                r.material.SetColor("_EmissionColor", on ? activeCol * 1.2f : Color.black);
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
