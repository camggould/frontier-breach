Shader "IdhHarness/SkyPlanetNoFog"
{
    Properties
    {
        _MainTex ("4K Planet Map", 2D) = "white" {}
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _RimColor ("Atmosphere Rim Color", Color) = (0.32, 0.62, 1.0, 1)
        _RimPower ("Rim Sharpness", Range(1.0, 8.0)) = 3.2
        _RimIntensity ("Rim Intensity", Range(0.0, 1.5)) = 0.55
        _SunDir ("Sun Direction", Vector) = (-0.65, 0.42, -0.63, 0)
        _AmbientMin ("Night Side Ambient", Range(0.0, 0.35)) = 0.06
    }
    SubShader
    {
        Tags { "Queue"="Geometry-10" "RenderType"="Opaque" }
        LOD 100
        Fog { Mode Off }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 worldViewDir : TEXCOORD2;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Tint;
            fixed4 _RimColor;
            float _RimPower;
            float _RimIntensity;
            float4 _SunDir;
            float _AmbientMin;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldViewDir = normalize(_WorldSpaceCameraPos - wp);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 N = normalize(i.worldNormal);
                float3 V = normalize(i.worldViewDir);
                float3 L = normalize(_SunDir.xyz);

                fixed4 texCol = tex2D(_MainTex, i.uv) * _Tint;
                float ndotl = dot(N, L);
                float day = smoothstep(-0.16, 0.45, ndotl);
                float lit = lerp(_AmbientMin, 1.15, day);

                // Atmospheric Fresnel crescent rim scattering on the sunlit limb
                float fresnel = pow(saturate(1.0 - dot(N, V)), _RimPower);
                float sunlitLimb = smoothstep(-0.25, 0.55, ndotl);
                fixed3 rim = _RimColor.rgb * fresnel * _RimIntensity * (0.20 + 0.80 * sunlitLimb);

                return fixed4(texCol.rgb * lit + rim, 1.0);
            }
            ENDCG
        }
    }
}
