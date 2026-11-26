Shader "Custom/AutoShooter ToonLit"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _ShadowTint("Shadow Tint", Color) = (0.58, 0.58, 0.68, 1)
        _WarmSunTint("Warm Sun Tint", Color) = (1.01, 0.98, 0.93, 1)
        _RimColor("Rim Color", Color) = (0.82, 0.92, 1.0, 1)
        _RimPower("Rim Power", Range(1.0, 8.0)) = 3.8
        _RimStrength("Rim Strength", Range(0.0, 2.0)) = 0.20
        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.20
        _Metallic("Metallic", Range(0.0, 1.0)) = 0.0
        _DetailStrength("World Grain", Range(0.0, 0.15)) = 0.045
        [HDR] _EmissionColor("Emission Color", Color) = (0, 0, 0, 1)
        _HitFlash("Hit Flash", Range(0.0, 1.0)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
        }
        LOD 200

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _ShadowTint;
            half4 _WarmSunTint;
            half4 _RimColor;
            half _RimPower;
            half _RimStrength;
            half _Smoothness;
            half _Metallic;
            half _DetailStrength;
            half4 _EmissionColor;
            half _HitFlash;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS    : TEXCOORD2;
                half fogFactor    : TEXCOORD3;
                float4 shadowCoord : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            half HashGrain(float2 p)
            {
                float2 f = floor(p);
                return frac(sin(dot(f, float2(127.1, 311.7))) * 43758.5453);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);

                #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                    output.shadowCoord = GetShadowCoord(posInputs);
                #else
                    output.shadowCoord = float4(0, 0, 0, 0);
                #endif

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 albedo = tex.rgb * _BaseColor.rgb;

                // Органичная микро-фактура в мировом пространстве (убирает «пластмассовость» плоских стен и земли)
                half grain = (HashGrain(input.positionWS.xz * 7.5 + input.positionWS.y * 3.0) - 0.5h) * _DetailStrength;
                albedo = saturate(albedo * (1.0h + grain));

                half3 N = normalize(input.normalWS);
                half3 V = normalize(GetWorldSpaceNormalizeViewDir(input.positionWS));

                #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                    Light mainLight = GetMainLight(input.shadowCoord);
                #else
                    Light mainLight = GetMainLight();
                #endif

                half3 L = normalize(mainLight.direction);
                half NdotL = dot(N, L);
                half halfLambert = NdotL * 0.5h + 0.5h;

                // Мягкий S-образный Subsurface Wrap Toon без грубых пластиковых ступенек
                half wrapRamp = smoothstep(0.16h, 0.78h, halfLambert);
                half shadowTerm = lerp(0.54h, 1.0h, mainLight.shadowAttenuation);
                half diffuseMask = saturate(wrapRamp * shadowTerm);

                // Полусферический отскок неба и земли + контактное приземление у основания объектов
                half skyBounce = N.y * 0.5h + 0.5h;
                half3 hemiAmbient = lerp(unity_AmbientGround.rgb * 0.72h, unity_AmbientSky.rgb * 0.52h, skyBounce);
                half groundAO = saturate(0.78h + input.positionWS.y * 0.22h);

                half3 shadowCol = albedo * (_ShadowTint.rgb * 0.72h + hemiAmbient * 0.70h);
                half3 litCol = albedo * (mainLight.color * _WarmSunTint.rgb * 0.88h + hemiAmbient * 0.24h);
                half3 diffuse = lerp(shadowCol, litCol, diffuseMask) * groundAO;

                // Дополнительные точечные/заполняющие источники света (FillLight)
                #ifdef _ADDITIONAL_LIGHTS
                    uint lightCount = GetAdditionalLightsCount();
                    for (uint li = 0u; li < lightCount; li++)
                    {
                        Light addL = GetAdditionalLight(li, input.positionWS);
                        half addNdotL = saturate(dot(N, addL.direction) * 0.5h + 0.5h);
                        diffuse += albedo * addL.color * (addNdotL * addL.distanceAttenuation * 0.42h);
                    }
                #endif

                // Мягкое сжатие верхней яркости, чтобы светлые камни, песок и белые стены не уходили в пересвет
                diffuse = diffuse / (1.0h + diffuse * 0.14h);

                // Деликатный спекуляр только на гладких/металлических материалах (никакого воска на скалах и кронах деревьев!)
                half3 H = normalize(L + V);
                half specPow = lerp(16.0h, 58.0h, _Smoothness);
                half specRaw = pow(saturate(dot(N, H)), specPow);
                half specStrength = lerp(0.0h, 0.46h, saturate((_Smoothness - 0.14h) * 0.95h + _Metallic * 0.55h));
                half specToon = smoothstep(0.38h, 0.72h, specRaw) * specStrength * mainLight.shadowAttenuation;
                half3 specCol = lerp(half3(1.0h, 0.97h, 0.90h), albedo, _Metallic) * mainLight.color * specToon;

                // Мягкий контурный Rim Fresnel
                half fresnel = pow(1.0h - saturate(dot(N, V)), _RimPower);
                half rimMask = saturate(halfLambert * 0.5h + 0.5h) * skyBounce;
                half3 rimGlow = _RimColor.rgb * (fresnel * _RimStrength * rimMask);

                half3 finalRgb = diffuse + specCol + rimGlow + _EmissionColor.rgb;
                finalRgb = lerp(finalRgb, half3(1.45h, 1.32h, 1.12h), _HitFlash);
                finalRgb = MixFog(finalRgb, input.fogFactor);
                return half4(finalRgb, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct ShadowAttr
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct ShadowVary
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            ShadowVary ShadowVert(ShadowAttr input)
            {
                ShadowVary output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(input.normalOS);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirWS = normalize(_LightPosition - posWS);
                #else
                    float3 lightDirWS = _LightDirection;
                #endif

                float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, lightDirWS));
                output.positionCS = ApplyShadowClamping(posCS);
                return output;
            }

            half4 ShadowFrag(ShadowVary input) : SV_TARGET
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
