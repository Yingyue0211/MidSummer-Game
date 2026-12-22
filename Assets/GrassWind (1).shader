Shader "SevenFlowers/GrassWind"
{
    Properties
    {
        _WindStrength ("Wind Strength", Range(0, 0.5)) = 0.12
        _WindSpeed ("Wind Speed", Range(0, 5)) = 1.8
        _BendHeight ("Bend Height (grass height)", Float) = 0.9
        _GustScale ("Gust Wave Size", Range(0.02, 0.5)) = 0.12
        _TipLighten ("Tip Lighten", Range(0, 1)) = 0.35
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
            float _GustScale;
            float _TipLighten;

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

                float originY = unity_ObjectToWorld._m13;
                float h = saturate((posWS.y - originY) / _BendHeight);
                float bend = h * h;

                float t = _Time.y * _WindSpeed;

                // travelling gust: a wave of wind sweeping across the
                // meadow, so patches bend in sequence like real grass
                float gust = sin((posWS.x + posWS.z * 0.6) * _GustScale * 6.2831 - t * 1.6);
                gust = gust * 0.5 + 0.5;               // 0..1
                gust = gust * gust;                    // sharpen the wave

                // per-blade jitter so neighbours don't move as one
                float2 cell = floor(posWS.xz / 0.12);
                float r = hash21(cell + floor(posWS.xz * 0.37));
                float jitter = sin(t * (2.0 + r * 2.0) + r * 6.2831) * 0.25;

                float sway = (gust * 1.4 + jitter + 0.25) * _WindStrength;

                // main wind direction diagonal, slight side flutter
                posWS.x += sway * bend;
                posWS.z += sway * 0.45 * bend
                         + sin(t * 3.1 + r * 12.0) * _WindStrength * 0.18 * bend;
                posWS.y -= abs(sway) * 0.35 * bend;

                OUT.positionCS = mul(UNITY_MATRIX_VP, float4(posWS, 1.0));
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);

                // lighten toward the tip for a sunlit meadow feel
                float3 col = IN.color.rgb;
                col = lerp(col, col * 1.35 + float3(0.06, 0.08, 0.0), h * _TipLighten);
                OUT.color = float4(col, IN.color.a);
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
