
Shader "PEEK/PortalRoomTextured"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1,1,1,1)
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

            // Keep the original portal stencil settings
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

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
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
                float3 normalWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;

                o.positionCS =
                    TransformObjectToHClip(v.positionOS.xyz);

                o.normalWS =
                    TransformObjectToWorldNormal(v.normalOS);

                o.uv = v.uv * _BaseMap_ST.xy
                     + _BaseMap_ST.zw;

                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 texColor = SAMPLE_TEXTURE2D(
                    _BaseMap,
                    sampler_BaseMap,
                    i.uv
                );

                half shading = 0.65h + 0.35h *
                    saturate(
                        dot(
                            normalize(i.normalWS),
                            normalize(float3(0.4, 0.8, 0.3))
                        )
                    );

                half3 finalColor =
                    texColor.rgb *
                    _BaseColor.rgb *
                    shading;

                return half4(finalColor, 1.0h);
            }

            ENDHLSL
        }
    }
}
