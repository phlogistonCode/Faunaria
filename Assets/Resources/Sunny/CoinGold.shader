Shader "Collectorria/Coin Gold"
{
    Properties
    {
        [MainColor] _BaseColor ("Gold", Color) = (0.94, 0.73, 0.35, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normalVS : TEXCOORD0;
                float3 positionVS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalVS = TransformWorldToViewDir(TransformObjectToWorldNormal(input.normalOS), true);
                output.positionVS = TransformWorldToView(TransformObjectToWorld(input.positionOS.xyz));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalVS);
                half3 key = normalize(float3(-2.6, 3.3, -.3) - input.positionVS);
                half3 fill = normalize(float3(3.2, -1.1, -1.25) - input.positionVS);
                const half3 view = half3(0, 0, 1);
                half direct = saturate(dot(normal, key));
                half bounce = saturate(dot(normal, fill));
                half fresnel = pow(1 - saturate(dot(normal, view)), 2.4);
                half broad = pow(saturate(dot(normal, normalize(key + view))), 8);
                half strip = pow(saturate(dot(normal, normalize(fill + view))), 36);
                half light = .39 + .55 * direct + .16 * bounce;
                half3 gold = _BaseColor.rgb * light;
                gold += half3(1, .78, .42) * (.23 * broad + .29 * strip);
                gold += half3(.86, .56, .27) * fresnel * (.09 + direct * .15);
                return half4(gold, 1);
            }
            ENDHLSL
        }
    }
}
