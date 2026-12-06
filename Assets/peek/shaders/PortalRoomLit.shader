
Shader "PEEK/PortalRoomLit"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1,1,1,1)

        _RoughnessMap("Roughness Map", 2D) = "white" {}
        _RoughnessStrength("Roughness Strength", Range(0,1)) = 1
        _SpecularStrength("Specular Strength", Range(0,1)) = 0.15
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
            Tags { "LightMode"="SRPDefaultUnlit" }

            Cull Back
            ZTest LEqual
            ZWrite On
            Blend One Zero

            // Keep PEEK portal visibility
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

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            TEXTURE2D(_RoughnessMap);
            SAMPLER(sampler_RoughnessMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                half _RoughnessStrength;
                half _SpecularStrength;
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
            };

            Varyings vert(Attributes v)
            {
                Varyings o;

                o.positionWS = TransformObjectToWorld(
                    v.positionOS.xyz
                );

                o.positionCS = TransformWorldToHClip(
                    o.positionWS
                );

                o.normalWS = TransformObjectToWorldNormal(
                    v.normalOS
                );

                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);

                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 baseColor = SAMPLE_TEXTURE2D(
                    _BaseMap,
                    sampler_BaseMap,
                    i.uv
                ) * _BaseColor;

                half roughness = SAMPLE_TEXTURE2D(
                    _RoughnessMap,
                    sampler_RoughnessMap,
                    i.uv
                ).r;

                roughness = saturate(
                    roughness * _RoughnessStrength
                );

                half3 N = normalize(i.normalWS);

                Light mainLight = GetMainLight();

                half3 L = normalize(mainLight.direction);

                half3 V = normalize(
                    _WorldSpaceCameraPos.xyz - i.positionWS
                );

                half3 H = normalize(L + V);

                half NdotL = saturate(dot(N, L));
                half NdotH = saturate(dot(N, H));

                // Ambient and directional diffuse
                half3 ambient = SampleSH(N);

                half3 diffuse = baseColor.rgb *
                    (ambient + mainLight.color * NdotL);

                // Roughness-based specular approximation
                half smoothness = 1.0h - roughness;

                half specPower = lerp(
                    4.0h,
                    128.0h,
                    smoothness * smoothness
                );

                half specular = pow(NdotH, specPower)
                    * NdotL
                    * _SpecularStrength
                    * smoothness;

                half3 finalColor = diffuse +
                    mainLight.color * specular;

                return half4(finalColor, 1);
            }

            ENDHLSL
        }
    }
}
