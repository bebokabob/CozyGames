Shader "Custom/AutoShooter EnergyShield"
{
    Properties
    {
        [HDR] _ShieldColor("Shield Color", Color) = (0.2, 1.1, 1.4, 1)
        _RimPower("Fresnel Power", Range(0.5, 6.0)) = 2.1
        _ScanSpeed("Scanline Speed", Float) = 2.6
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderPipeline" = "UniversalPipeline"
        }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            Name "EnergyShield"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShieldColor;
                half _RimPower;
                half _ScanSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                half3 normalWS    : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float pulse = 1.0 + sin(_Time.y * 4.0 + input.positionOS.y * 6.0) * 0.015;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz * pulse);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.positionOS = input.positionOS.xyz;
                output.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 N = normalize(input.normalWS);
                half3 V = normalize(GetWorldSpaceNormalizeViewDir(input.positionWS));
                half fresnel = pow(1.0h - saturate(dot(N, V)), _RimPower);

                half scan = sin(input.positionOS.y * 32.0h - _Time.y * (_ScanSpeed * 4.0h)) * 0.5h + 0.5h;
                half grid = sin((input.positionOS.x + input.positionOS.z) * 24.0h + _Time.y * 2.0h) * 0.5h + 0.5h;
                half pattern = smoothstep(0.65h, 0.98h, scan * 0.65h + grid * 0.35h);

                half alpha = saturate(fresnel * 0.85h + pattern * 0.22h + 0.08h);
                half3 rgb = _ShieldColor.rgb * (0.75h + fresnel * 1.15h + pattern * 0.5h);
                return half4(rgb, alpha * 0.72h);
            }
            ENDHLSL
        }
    }
}
