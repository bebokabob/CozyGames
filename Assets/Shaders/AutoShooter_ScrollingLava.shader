Shader "Custom/AutoShooter Lava"
{
    Properties
    {
        _CrustColor("Crust Color", Color) = (0.11, 0.04, 0.05, 1)
        _LavaColor("Mid Lava Color", Color) = (0.86, 0.16, 0.02, 1)
        [HDR] _HotColor("Hot Magma HDR", Color) = (1.65, 0.48, 0.05, 1)
        _Scale("Noise Scale", Float) = 0.45
        _Speed("Flow Speed", Float) = 0.65
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "LavaForward"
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
                half4 _CrustColor;
                half4 _LavaColor;
                half4 _HotColor;
                float _Scale;
                float _Speed;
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

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float t = _Time.y * _Speed;
                float2 uv1 = input.positionWS.xz * _Scale + float2(0.15 * sin(t), -t);
                float2 uv2 = input.positionWS.xz * (_Scale * 2.1) + float2(-t * 0.45, -t * 0.7);

                float n1 = ValueNoise(uv1);
                float n2 = ValueNoise(uv2 + float2(n1 * 1.4, n1 * 0.9));
                float heat = saturate(n1 * 0.55 + n2 * 0.55);

                half veins = smoothstep(0.46h, 0.72h, (half)heat);
                half core = smoothstep(0.70h, 0.92h, (half)heat);

                half3 col = lerp(_CrustColor.rgb, _LavaColor.rgb, veins);
                col = lerp(col, _HotColor.rgb, core * (0.85h + 0.20h * sin(t * 3.0h + n1 * 6.28h)));
                col = MixFog(col, input.fogFactor);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
}
