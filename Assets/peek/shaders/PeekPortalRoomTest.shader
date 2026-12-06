Shader "PEEK/PortalRoomTest"
{
    Properties { _BaseColor("Color", Color) = (0.7,0.7,0.7,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-99" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            ZTest LEqual
            ZWrite On
            Blend One Zero
            Stencil { Ref 1 ReadMask 1 WriteMask 0 Comp Equal Pass Keep }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                // Fixed shading for checking room shape; not final scene lighting.
                half shading = 0.65h + 0.35h * saturate(dot(normalize(i.normalWS), normalize(float3(0.4,0.8,0.3))));
                return half4(_BaseColor.rgb * shading, 1);
            }
            ENDHLSL
        }
    }
}
