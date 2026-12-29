using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace IdhHarness
{
    /// <summary>
    /// AAA Cinematic Lighting, Shading & Post-Processing Rig (Frontier Breach v9).
    ///
    /// Upgrades Built-in RP + Linear Color Space to realistic modern-FPS fidelity:
    /// - ACES Filmic Tone Mapping (Academy Color Encoding System — zero blown-out highlights!)
    /// - Multi-Scale Volumetric Ambient Occlusion (SSAO contact shadows in rock crevices & structures)
    /// - Selective HDR Bloom (only high-intensity plasma, crystal cores, visors & muzzle flashes glow)
    /// - Temporal Anti-Aliasing (TAA) + subtle lens Vignette & organic Film Grain
    /// - 4-Cascade VeryHigh Soft Directional Shadows + 16x Anisotropic Filtering
    /// - Dramatic 22-deg Golden-Dusk Sun + Cool Sky Bounce + Exponential-Squared Atmospheric Fog
    /// </summary>
    public static class IdhCinematicLighting
    {
        public static void ApplyAaaLightingAndPostFx(Camera fpsCamera)
        {
            // 1. Hardware Shadow & Texture Filtering Quality
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.shadowCascades = 4;
            QualitySettings.shadowDistance = 175f;
            QualitySettings.shadowProjection = ShadowProjection.StableFit;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.antiAliasing = 0; // Handled cleanly by TAA in PostProcessLayer

            // 2. Dramatic Golden-Dusk Sun (calibrated for Linear Color Space — zero overexposure!)
            Light sun = Object.FindObjectOfType<Light>();
            if (sun == null) sun = new GameObject("FrontierGoldenDuskSun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.28f;
            sun.color = new Color(1.00f, 0.80f, 0.60f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.84f;
            sun.shadowBias = 0.035f;
            sun.shadowNormalBias = 0.35f;
            sun.transform.rotation = Quaternion.Euler(22f, -38f, 0f);
            RenderSettings.sun = sun;

            // Cool Twilight Atmospheric Rim/Bounce Fill (NOTE: never use C# `??` on UnityEngine.Object!)
            var fillGo = GameObject.Find("SkyBounceFillLight");
            if (fillGo == null) fillGo = new GameObject("SkyBounceFillLight");
            var fill = fillGo.GetComponent<Light>();
            if (fill == null) fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 0.24f;
            fill.color = new Color(0.36f, 0.56f, 0.88f);
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(18f, 142f, 0f);

            // 3. Linear-Calibrated Alien-Twilight Ambient Environment & Rich Atmospheric Depth Fog!
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.18f, 0.26f, 0.44f);
            RenderSettings.ambientEquatorColor = new Color(0.28f, 0.22f, 0.26f);
            RenderSettings.ambientGroundColor = new Color(0.12f, 0.10f, 0.12f);
            RenderSettings.ambientIntensity = 0.82f;
            RenderSettings.reflectionIntensity = 0.72f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.14f, 0.13f, 0.20f);
            RenderSettings.fogDensity = 0.0082f;

            // 4. Camera HDR + Unity Post-Processing Stack v2 (ACES + SSAO + HDR Bloom + TAA)
            if (fpsCamera == null) return;
            fpsCamera.allowHDR = true;
            fpsCamera.allowMSAA = false;
            fpsCamera.depthTextureMode |= DepthTextureMode.Depth | DepthTextureMode.DepthNormals | DepthTextureMode.MotionVectors;

            try
            {
                var ppLayer = fpsCamera.GetComponent<PostProcessLayer>();
                if (ppLayer == null) ppLayer = fpsCamera.gameObject.AddComponent<PostProcessLayer>();
                ppLayer.volumeTrigger = fpsCamera.transform;
                ppLayer.volumeLayer = ~0;
                ppLayer.antialiasingMode = PostProcessLayer.Antialiasing.TemporalAntialiasing;
                ppLayer.stopNaNPropagation = true;

                PostProcessResources resources = Resources.Load<PostProcessResources>("PostProcessResources");
#if UNITY_EDITOR
                if (resources == null)
                {
                    string[] guids = UnityEditor.AssetDatabase.FindAssets("t:PostProcessResources");
                    if (guids != null && guids.Length > 0)
                    {
                        string assetPath = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
                        resources = UnityEditor.AssetDatabase.LoadAssetAtPath<PostProcessResources>(assetPath);
                    }
                }
#endif
                if (resources != null)
                {
                    ppLayer.Init(resources);
                }

                var volGo = GameObject.Find("FrontierPostProcessVolume");
                if (volGo == null) volGo = new GameObject("FrontierPostProcessVolume");
                var vol = volGo.GetComponent<PostProcessVolume>();
                if (vol == null) vol = volGo.AddComponent<PostProcessVolume>();
                vol.isGlobal = true;
                vol.priority = 10f;

                var profile = ScriptableObject.CreateInstance<PostProcessProfile>();

                var grading = profile.AddSettings<ColorGrading>();
                grading.enabled.Override(true);
                grading.gradingMode.Override(GradingMode.HighDefinitionRange);
                grading.tonemapper.Override(Tonemapper.ACES);
                grading.postExposure.Override(-0.22f);
                grading.contrast.Override(16f);
                grading.saturation.Override(8f);
                grading.temperature.Override(-3f);

                var ao = profile.AddSettings<AmbientOcclusion>();
                ao.enabled.Override(true);
                ao.mode.Override(AmbientOcclusionMode.MultiScaleVolumetricObscurance);
                ao.intensity.Override(0.95f);
                ao.thicknessModifier.Override(1.65f);
                ao.color.Override(new Color(0.04f, 0.04f, 0.07f));

                var bloom = profile.AddSettings<Bloom>();
                bloom.enabled.Override(true);
                bloom.threshold.Override(1.18f);
                bloom.intensity.Override(2.6f);
                bloom.diffusion.Override(6.6f);
                bloom.softKnee.Override(0.55f);
                bloom.clamp.Override(6.0f);

                var vig = profile.AddSettings<Vignette>();
                vig.enabled.Override(true);
                vig.intensity.Override(0.24f);
                vig.smoothness.Override(0.45f);

                var grain = profile.AddSettings<Grain>();
                grain.enabled.Override(true);
                grain.intensity.Override(0.06f);
                grain.size.Override(1.1f);
                grain.colored.Override(false);

                vol.profile = profile;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[IDH] Post-Processing Stack init skipped: " + ex.Message);
            }
        }
    }
}
