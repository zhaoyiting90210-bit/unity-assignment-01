
Shader "PEEK/PortalRoomLitSpot"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1,1,1,1)

        _RoughnessMap("Roughness Map", 2D) = "white" {}
        _RoughnessStrength("Roughness Strength", Range(0,1)) = 1
        _SpecularStrength("Specular Strength", Range(0,1)) = 0.15

        _AdditionalLightStrength(
            "Additional Light Strength", Range(0,4)
        ) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalPipeline"
            "Queue"="Transparent-99"
            "RenderType"="Transparent"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            Cull Back
            ZTest LEqual
            ZWrite On
            Blend One Zero

            // Preserve original PEEK Stencil Mask
            Stencil
            {
                Ref 1
                ReadMask 1
                WriteMask 0
                Comp Equal
                Pass Keep
            }

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            TEXTURE2D(_RoughnessMap);
            SAMPLER(sampler_RoughnessMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                float4 _RoughnessMap_ST;
                half _RoughnessStrength;
                half _SpecularStrength;
                half _AdditionalLightStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float2 roughUV : TEXCOORD3;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;

                o.positionWS =
                    TransformObjectToWorld(v.positionOS.xyz);

                o.positionCS =
                    TransformWorldToHClip(o.positionWS);

                o.normalWS =
                    TransformObjectToWorldNormal(v.normalOS);

                o.uv = v.uv * _BaseMap_ST.xy +
                    _BaseMap_ST.zw;

                o.roughUV = v.uv * _RoughnessMap_ST.xy +
                    _RoughnessMap_ST.zw;

                return o;
            }

            half3 CalculateLight(
                half3 normalWS,
                half3 viewDir,
                half roughness,
                Light lightData)
            {
                half3 L = normalize(lightData.direction);

                half NdotL = saturate(
                    dot(normalWS, L)
                );

                half3 H = normalize(L + viewDir);

                half smoothness = 1.0h - roughness;

                half specPower = lerp(
                    4.0h, 128.0h,
                    smoothness * smoothness
                );

                half specular =
                    pow(saturate(dot(normalWS, H)), specPower)
                    * smoothness
                    * _SpecularStrength
                    * NdotL;

                half attenuation =
                    lightData.distanceAttenuation *
                    lightData.shadowAttenuation;

                return lightData.color *
                    attenuation *
                    (NdotL + specular);
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 baseColor = SAMPLE_TEXTURE2D(
                    _BaseMap, sampler_BaseMap, i.uv
                ) * _BaseColor;

                half roughness = SAMPLE_TEXTURE2D(
                    _RoughnessMap,
                    sampler_RoughnessMap,
                    i.roughUV
                ).r;

                roughness = saturate(
                    roughness * _RoughnessStrength
                );

                half3 N = normalize(i.normalWS);

                half3 V = normalize(
                    _WorldSpaceCameraPos.xyz - i.positionWS
                );

                // Ambient lighting
                half3 lighting = SampleSH(N);

                // Main directional light
                Light mainLight = GetMainLight();

                lighting += CalculateLight(
                    N, V, roughness, mainLight
                );

                // Required by URP Forward+ light loop
                InputData inputData = (InputData)0;

                inputData.positionWS = i.positionWS;
                inputData.normalWS = N;
                inputData.viewDirectionWS = V;
                inputData.normalizedScreenSpaceUV =
                    GetNormalizedScreenSpaceUV(i.positionCS);

                // Additional lights: Spot and Point lights
                #if defined(_ADDITIONAL_LIGHTS)

                    #if USE_CLUSTER_LIGHT_LOOP
                    UNITY_LOOP for (
                        uint lightIndex = 0;
                        lightIndex < min(
                            URP_FP_DIRECTIONAL_LIGHTS_COUNT,
                            MAX_VISIBLE_LIGHTS
                        );
                        lightIndex++
                    )
                    {
                        Light extraLight = GetAdditionalLight(
                            lightIndex,
                            i.positionWS,
                            half4(1,1,1,1)
                        );

                        lighting += CalculateLight(
                            N, V, roughness, extraLight
                        ) * _AdditionalLightStrength;
                    }
                    #endif

                    uint pixelLightCount =
                        GetAdditionalLightsCount();

                    LIGHT_LOOP_BEGIN(pixelLightCount)

                        Light extraLight = GetAdditionalLight(
                            lightIndex,
                            i.positionWS,
                            half4(1,1,1,1)
                        );

                        lighting += CalculateLight(
                            N, V, roughness, extraLight
                        ) * _AdditionalLightStrength;

                    LIGHT_LOOP_END

                #endif

                half3 finalColor =
                    baseColor.rgb * lighting;

                return half4(finalColor, 1);
            }

            ENDHLSL
        }
    }
}
