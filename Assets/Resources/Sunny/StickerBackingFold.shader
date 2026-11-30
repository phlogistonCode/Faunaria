Shader "Collectorria/Sticker Backing Fold"
{
    Properties
    {
        _MainTex ("Backing", 2D) = "white" {}
        _Fold ("Fold", Vector) = (0.5, 0, 0, 0)
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment Fragment
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Fold;

            half4 Over(half4 below, half4 above)
            {
                half opacity = above.a + below.a * (1 - above.a);
                half3 paper = above.rgb * above.a + below.rgb * below.a * (1 - above.a);
                return half4(paper / max(opacity, .001), opacity);
            }

            half4 Fragment(v2f_img input) : SV_Target
            {
                float2 uv = input.uv;
                float fold = _Fold.x + 1 - uv.y - (_Fold.x + 1.02) * _Fold.y;
                float width = max(fwidth(uv.x - fold), .003);
                half4 paper = tex2D(_MainTex, uv);
                half4 glue = half4(paper.rgb * half3(.81, .69, .52), paper.a);
                paper.a *= 1 - smoothstep(fold - width, fold + width, uv.x);
                half4 flat = Over(glue, paper);
                if (_Fold.y > .965) return flat;

                float bend = fold - uv.x;
                float lifted = saturate(bend / .22);
                float curl = sin(lifted * UNITY_PI) * .018;
                float sourceX = fold + bend / .78 - .012;
                float sourceY = uv.y + .029 - curl;
                float crease = smoothstep(-width, width, bend);
                float far = 1 - smoothstep(.208 - width, .216 + width, bend);
                float inside = step(0, sourceX) * step(sourceX, 1) * step(0, sourceY) * step(sourceY, 1);
                half4 flap = tex2D(_MainTex, float2(sourceX, sourceY));
                flap.a *= crease * far * inside;
                if (flap.a > .005)
                    flat.rgb *= 1 - .20 * flap.a * exp(-bend * 16);
                half light = .76 + .20 * sin(lifted * UNITY_PI) + .07 * lifted;
                flap.rgb *= half3(1.0, .95, .83) * light;
                return Over(flat, flap);
            }
            ENDHLSL
        }
    }
}
