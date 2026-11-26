Shader "Custom/AutoShooter SkyDome"
{
    Properties
    {
        _SkyTopColor("Sky Top Color", Color) = (0.34, 0.66, 0.95, 1)
        _HorizonColor("Horizon Color", Color) = (0.86, 0.92, 0.99, 1)
        _SunColor("Sun Glow Color", Color) = (1.0, 0.92, 0.72, 1)
        _SunDir("Sun Direction", Vector) = (0.25, 0.22, 0.94, 0)
        _CloudTint("Cloud Color", Color) = (1.0, 0.99, 0.97, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background+5"
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
        }
        Cull Front
        ZWrite Off

        Pass
        {
            Name "SkyDome"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _SkyTopColor;
                half4 _HorizonColor;
                half4 _SunColor;
                float4 _SunDir;
                half4 _CloudTint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirOS      : TEXCOORD0;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise2D(float2 p)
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
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.dirOS = normalize(input.positionOS.xyz);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.dirOS);
                half h = saturate((half)dir.y * 1.45h + 0.08h);
                half3 sky = lerp(_HorizonColor.rgb, _SkyTopColor.rgb, smoothstep(0.0h, 0.85h, h));

                // Мягкое тёплое солнце на горизонте
                float3 sDir = normalize(_SunDir.xyz);
                half sunDot = saturate((half)dot(dir, sDir));
                half sunGlow = pow(sunDot, 10.0h) * 0.45h + smoothstep(0.992h, 0.998h, sunDot) * 0.75h;
                sky += _SunColor.rgb * sunGlow;

                // Мягкие стилизованные облака выше горизонта
                if (dir.y > 0.03)
                {
                    float2 cloudUV = dir.xz / max(0.18, dir.y + 0.15) * 1.6 + float2(_Time.y * 0.035, _Time.y * 0.015);
                    float c1 = Noise2D(cloudUV);
                    float c2 = Noise2D(cloudUV * 2.1 + float2(3.4, 1.7));
                    half cloudMask = smoothstep(0.56h, 0.78h, (half)(c1 * 0.65 + c2 * 0.35));
                    half horizonFade = saturate((half)(dir.y * 4.5));
                    sky = lerp(sky, _CloudTint.rgb, cloudMask * horizonFade * 0.55h);
                }

                return half4(sky, 1.0h);
            }
            ENDHLSL
        }
    }
}
