Shader "Custom/AutoShooter Water"
{
    Properties
    {
        _DeepColor("Deep Water Color", Color) = (0.04, 0.40, 0.70, 1)
        _ShallowColor("Shallow Turquoise", Color) = (0.12, 0.72, 0.84, 1)
        _FoamColor("Foam & Sparkle", Color) = (0.88, 0.96, 0.99, 1)
        _WaveSpeed("Wave Speed", Float) = 1.45
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "WaterForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ShallowColor;
                half4 _FoamColor;
                float _WaveSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half fogFactor    : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float w = sin(posWS.x * 0.9 + _Time.y * _WaveSpeed) * cos(posWS.z * 0.55 - _Time.y * (_WaveSpeed * 0.75));
                posWS.y += w * 0.04;

                output.positionWS = posWS;
                output.positionCS = TransformWorldToHClip(posWS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;
                float2 p = input.positionWS.xz;

                // Вытянутые вдоль берега волны (без крупных «горошин») + мягкий анимированный прибой
                float r1 = sin(p.x * 1.45 + p.y * 0.22 + sin(p.y * 0.35) * 0.7 - t * 1.15);
                float r2 = cos(p.x * 2.15 - p.y * 0.38 + t * 0.85);
                half crest = saturate((half)((r1 * 0.65 + r2 * 0.35) * 0.5 + 0.5));

                float shoreDist = max(0.0, abs(p.x) - 13.75);
                float shoreRipple = sin(p.y * 0.55 + t * 1.2) * 0.28 + cos(p.y * 1.15 - t * 0.8) * 0.14;
                half shoreBand = saturate(1.0h - (half)((shoreDist + shoreRipple) * 0.18));

                half3 waterCol = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate(crest * 0.42h + shoreBand * 0.72h));

                // Прибойная пена у самой кромки пляжа + тонкие блики по гребням волн
                half surfFoam = smoothstep(0.76h, 0.95h, shoreBand) * (0.65h + 0.35h * crest);
                half rippleGlint = smoothstep(0.90h, 0.99h, crest) * saturate(1.0h - shoreBand * 0.5h);
                half3 col = lerp(waterCol, _FoamColor.rgb, saturate(surfFoam * 0.78h + rippleGlint * 0.28h));
                col = MixFog(col, input.fogFactor);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
}
