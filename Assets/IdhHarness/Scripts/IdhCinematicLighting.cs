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

            // 2. Crisp Well-Lit Alien Sun (bright enough for crystal-clear visibility, angled for rich 3D shadows!)
            Light sun = Object.FindObjectOfType<Light>();
            if (sun == null) sun = new GameObject("FrontierGoldenDuskSun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 2.05f;
            sun.color = new Color(1.00f, 0.92f, 0.80f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.70f;
            sun.shadowBias = 0.035f;
            sun.shadowNormalBias = 0.35f;
            sun.transform.rotation = Quaternion.Euler(34f, -38f, 0f);
            RenderSettings.sun = sun;

            // Cool Twilight Atmospheric Rim/Bounce Fill (NOTE: never use C# `??` on UnityEngine.Object!)
            var fillGo = GameObject.Find("SkyBounceFillLight");
            if (fillGo == null) fillGo = new GameObject("SkyBounceFillLight");
            var fill = fillGo.GetComponent<Light>();
            if (fill == null) fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 0.62f;
            fill.color = new Color(0.54f, 0.72f, 1.00f);
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(26f, 142f, 0f);

            // 3. Bright Readable Linear Ambient Environment & Clean Atmospheric Depth Fog!
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.46f, 0.56f, 0.76f);
            RenderSettings.ambientEquatorColor = new Color(0.50f, 0.44f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.24f, 0.24f);
            RenderSettings.ambientIntensity = 1.15f;
            RenderSettings.reflectionIntensity = 0.85f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.36f, 0.42f, 0.54f);
            RenderSettings.fogDensity = 0.0044f;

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
                grading.postExposure.Override(0.35f);
                grading.contrast.Override(12f);
                grading.saturation.Override(10f);
                grading.temperature.Override(-2f);

                var ao = profile.AddSettings<AmbientOcclusion>();
                ao.enabled.Override(true);
                ao.mode.Override(AmbientOcclusionMode.MultiScaleVolumetricObscurance);
                ao.intensity.Override(0.68f);
                ao.thicknessModifier.Override(1.35f);
                ao.color.Override(new Color(0.06f, 0.07f, 0.11f));

                var bloom = profile.AddSettings<Bloom>();
                bloom.enabled.Override(true);
                bloom.threshold.Override(1.25f);
                bloom.intensity.Override(2.1f);
                bloom.diffusion.Override(6.2f);
                bloom.softKnee.Override(0.55f);
                bloom.clamp.Override(5.5f);

                var vig = profile.AddSettings<Vignette>();
                vig.enabled.Override(true);
                vig.intensity.Override(0.16f);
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
