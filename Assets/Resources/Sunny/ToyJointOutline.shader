Shader "Collectorria/Toy Joint Outline"
{
    Properties { _Color ("Color", Color) = (0.2, 1, 0.44, 1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+42" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite Off
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 outlineNormal : TEXCOORD1;
            };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS);
                float3 normal = TransformObjectToWorldNormal(input.outlineNormal.w > 1.5 ? input.outlineNormal.xyz : input.normalOS);
                output.positionCS = TransformWorldToHClip(world + normal * 0.020);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                return _Color;
            }
            ENDHLSL
        }
    }
}

