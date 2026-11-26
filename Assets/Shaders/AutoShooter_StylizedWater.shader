Shader "Custom/AutoShooter Water"
{
    Properties
    {
        _DeepColor("Deep Water Color", Color) = (0.04, 0.44, 0.76, 1)
        _ShallowColor("Shallow Turquoise", Color) = (0.14, 0.78, 0.92, 1)
        _FoamColor("Foam & Sparkle", Color) = (0.94, 0.99, 1.0, 1)
        _WaveSpeed("Wave Speed", Float) = 1.6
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
                float w = sin(posWS.x * 1.1 + _Time.y * _WaveSpeed) * cos(posWS.z * 0.7 - _Time.y * (_WaveSpeed * 0.8));
                posWS.y += w * 0.05;

                output.positionWS = posWS;
                output.positionCS = TransformWorldToHClip(posWS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;
                float2 p = input.positionWS.xz;

                float r1 = sin(p.x * 0.85 + p.y * 0.35 + t);
                float r2 = cos(p.x * 1.35 - p.y * 0.65 - t * 1.2);
                half crest = saturate((half)((r1 + r2) * 0.25 + 0.5));

                half shoreBand = saturate(1.0h - (abs(p.x) - 13.8h) * 0.14h);
                half3 waterCol = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate(crest * 0.65h + shoreBand * 0.55h));

                // Белая пена и солнечные блики на гребнях волн
                half foam = smoothstep(0.84h, 0.96h, crest);
                half3 col = lerp(waterCol, _FoamColor.rgb, foam * 0.75h);
                col = MixFog(col, input.fogFactor);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
}
