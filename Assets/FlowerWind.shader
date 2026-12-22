Shader "SevenFlowers/FlowerWind"
{
    Properties
    {
        _WindStrength ("Wind Strength", Range(0, 0.5)) = 0.08
        _WindSpeed ("Wind Speed", Range(0, 5)) = 1.4
        _BendHeight ("Bend Height (flower height)", Float) = 1.75
        _Variation ("Per-Flower Variation", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Cull Off

        Pass
        {
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float _WindStrength;
            float _WindSpeed;
            float _BendHeight;
            float _Variation;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                float4 color      : COLOR;
            };

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                float3 posOS = IN.positionOS.xyz;
                float3 posWS = TransformObjectToWorld(posOS);

                // --- per-flower randomness ---
                // quantize local XZ so all vertices of one stem share
                // the same random values, but neighbouring stems in a
                // cluster each get their own direction / rhythm / speed.
                // world position is mixed in so two copies of the same
                // patch placed apart also differ.
                float2 cell = floor(posWS.xz / 0.12);
                float2 seed = cell + floor(posWS.xz * 0.37);
                float r1 = hash21(seed);              // phase
                float r2 = hash21(seed + 17.17);      // direction angle
                float r3 = hash21(seed + 39.39);      // speed
                float r4 = hash21(seed + 71.71);      // strength

                float phase = r1 * 6.2831 * _Variation
                            + (posWS.x * 1.7 + posWS.z * 2.3) * (1.0 - _Variation * 0.5);
                float angle = (r2 - 0.5) * 2.4 * _Variation;   // sway direction varies
                float speed = _WindSpeed * lerp(1.0, 0.65 + r3 * 0.9, _Variation);
                float strength = _WindStrength * lerp(1.0, 0.9 + r4 * 0.7, _Variation);

                // height above the object's origin in WORLD space
                // (FBX models are rotated -90 on X, so local Y is not up)
                float originY = unity_ObjectToWorld._m13;
                float h = saturate((posWS.y - originY) / _BendHeight);
                float bend = h * h;

                float t = _Time.y * speed;
                // irregular rhythm: two sine waves at unrelated rates
                float sway = sin(t + phase) + 0.45 * sin(t * 2.37 + phase * 1.71);
                float swaySide = cos(t * 0.83 + phase * 1.31) + 0.35 * cos(t * 1.93 + phase);

                float2 dir = float2(cos(angle), sin(angle));
                float2 perp = float2(-dir.y, dir.x);
                float2 offset = dir * sway + perp * swaySide * 0.55;

                posWS.x += offset.x * strength * bend;
                posWS.z += offset.y * strength * bend;
                posWS.y -= abs(sway) * strength * 0.25 * bend;

                OUT.positionCS = mul(UNITY_MATRIX_VP, float4(posWS, 1.0));
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                Light mainLight = GetMainLight();
                float3 N = normalize(IN.normalWS);
                float ndotl = saturate(dot(N, mainLight.direction)) * 0.5 + 0.5;
                float3 col = IN.color.rgb * (0.55 + 0.45 * ndotl) * mainLight.color;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
