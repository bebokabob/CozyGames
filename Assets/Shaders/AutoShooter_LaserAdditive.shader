Shader "Custom/AutoShooter Laser"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [HDR] _EmissionColor("Emission Color", Color) = (1, 0.3, 0.1, 1)
        _ScrollSpeed("Pulse Speed", Float) = 28.0
        _Intensity("Intensity", Range(0.5, 5.0)) = 2.2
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
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "LaserAdditive"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _EmissionColor;
                half _ScrollSpeed;
                half _Intensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                half4 color       : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                half4 color       : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half pulse = 0.85h + 0.25h * sin(input.uv.x * 26.0h - _Time.y * _ScrollSpeed);
                // Поперечное мягкое свечение от центра полосы к краям (uv.y = 0.5 центр для LineRenderer)
                half edge = 1.0h - abs(input.uv.y * 2.0h - 1.0h);
                half radial = saturate(edge * 1.4h);
                half3 tint = input.color.rgb * (_BaseColor.rgb + _EmissionColor.rgb * 0.55h);
                half alpha = input.color.a * _BaseColor.a * lerp(0.55h, 1.1h, radial);
                return half4(tint * (_Intensity * pulse), saturate(alpha));
            }
            ENDHLSL
        }
    }
}
