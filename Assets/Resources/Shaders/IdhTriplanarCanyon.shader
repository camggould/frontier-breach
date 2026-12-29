Shader "IdhHarness/TriplanarCanyonPbr"
{
    Properties
    {
        _GroundAlbedo ("Ground Albedo", 2D) = "white" {}
        _GroundNormal ("Ground Normal", 2D) = "bump" {}
        _CliffAlbedo ("Cliff Vertical Albedo", 2D) = "white" {}
        _CliffNormal ("Cliff Vertical Normal", 2D) = "bump" {}
        _GroundTint ("Ground Tint", Color) = (0.76, 0.66, 0.58, 1)
        _CliffTint ("Cliff Tint", Color) = (0.48, 0.40, 0.38, 1)
        _GroundScale ("Ground Tile Scale", Float) = 0.085
        _CliffScale ("Cliff Tile Scale", Float) = 0.075
        _BumpStrength ("Normal Strength", Range(0.5, 3.0)) = 1.85
        _SlopeThreshold ("Cliff Slope Start", Range(0.4, 0.95)) = 0.78
        _SlopeBlend ("Cliff Slope Smooth", Range(0.05, 0.4)) = 0.18
        _Glossiness ("Smoothness", Range(0, 1)) = 0.14
        _Metallic ("Metallic", Range(0, 1)) = 0.03
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _GroundAlbedo;
        sampler2D _GroundNormal;
        sampler2D _CliffAlbedo;
        sampler2D _CliffNormal;

        fixed4 _GroundTint;
        fixed4 _CliffTint;
        float _GroundScale;
        float _CliffScale;
        float _BumpStrength;
        float _SlopeThreshold;
        float _SlopeBlend;
        half _Glossiness;
        half _Metallic;

        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
        };

        // Fast procedural world-space hash & value noise for macro anti-tiling entropy!
        float hash21(float2 p)
        {
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }

        float valueNoise(float2 p)
        {
            float2 i = floor(p);
            float2 f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            float a = hash21(i);
            float b = hash21(i + float2(1.0, 0.0));
            float c = hash21(i + float2(0.0, 1.0));
            float d = hash21(i + float2(1.0, 1.0));
            return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 wp = IN.worldPos;
            float3 wn = WorldNormalVector(IN, float3(0, 0, 1));
            float3 absN = abs(wn);

            // Macro-entropy noise eliminates visible repeating ground/cliff tiling across the entire 300m canyon!
            float macroA = valueNoise(wp.xz * 0.032 + float2(4.2, 9.1));
            float macroB = valueNoise(wp.xz * 0.115 + float2(19.7, 3.4));
            float entropy = macroA * 0.65 + macroB * 0.35;

            // 1. Dual-Scale Anti-Tiled Ground Sample (rotated second octave breaks up grid repetition!)
            float2 gUv1 = wp.xz * _GroundScale;
            float2 gUv2 = float2(wp.x * 0.78 - wp.z * 0.62, wp.x * 0.62 + wp.z * 0.78) * (_GroundScale * 0.52);
            fixed3 gAlb1 = tex2D(_GroundAlbedo, gUv1).rgb;
            fixed3 gAlb2 = tex2D(_GroundAlbedo, gUv2).rgb;
            fixed3 groundCol = lerp(gAlb1, gAlb2, smoothstep(0.28, 0.72, macroA)) * _GroundTint.rgb;
            // Macro rocky dust/basalt color variation + subtle crevice darkening
            groundCol *= lerp(0.76, 1.18, entropy);

            // Micro-gravel + macro ground normal for tactile 3D ground depth!
            float3 gNorm1 = UnpackNormal(tex2D(_GroundNormal, gUv1));
            float3 gNorm2 = UnpackNormal(tex2D(_GroundNormal, wp.xz * (_GroundScale * 3.2)));
            float3 groundNorm = normalize(float3(
                (gNorm1.x + gNorm2.x * 0.55) * _BumpStrength,
                (gNorm1.y + gNorm2.y * 0.55) * _BumpStrength,
                gNorm1.z));

            // 2. Triplanar Vertical Sedimentary Cliff Sample (ZERO stretched UVs on sloped canyon walls!)
            float2 cUvX = wp.zy * float2(_CliffScale, _CliffScale * 1.15);
            float2 cUvZ = wp.xy * float2(_CliffScale, _CliffScale * 1.15);
            float sideBlend = absN.x / max(absN.x + absN.z, 0.0001);

            fixed3 cliffCol = lerp(tex2D(_CliffAlbedo, cUvZ).rgb, tex2D(_CliffAlbedo, cUvX).rgb, sideBlend) * _CliffTint.rgb;
            // Horizontal geological sedimentary canyon strata bands along world Y!
            float strata = 0.82 + 0.24 * sin(wp.y * 1.65 + macroB * 3.2);
            cliffCol *= strata * lerp(0.80, 1.14, macroB);

            float3 cNormX = UnpackNormal(tex2D(_CliffNormal, cUvX));
            float3 cNormZ = UnpackNormal(tex2D(_CliffNormal, cUvZ));
            float3 cliffNorm = normalize(lerp(cNormZ, cNormX, sideBlend));
            cliffNorm.xy *= (_BumpStrength * 1.15);
            cliffNorm = normalize(cliffNorm);

            // 3. Natural Slope Blend (flat floor -> vertical cliff rock, jittered by entropy noise for jagged edges!)
            float upMask = smoothstep(_SlopeThreshold - _SlopeBlend, _SlopeThreshold + _SlopeBlend, wn.y + (macroB - 0.5) * 0.14);

            o.Albedo = lerp(cliffCol, groundCol, upMask);
            o.Normal = normalize(lerp(cliffNorm, groundNorm, upMask));
            o.Metallic = _Metallic;
            o.Smoothness = lerp(_Glossiness * 0.65, _Glossiness * (0.75 + 0.5 * macroA), upMask);
            o.Alpha = 1.0;
        }
        ENDCG
    }
    FallBack "Standard"
}
