Shader "Hidden/Faunaria/WrapperHue"
{
    Properties { _MainTex ("Wrapper", 2D) = "white" {} }
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Hue;

            fixed4 frag(v2f_img i) : SV_Target
            {
                fixed4 wrapper = tex2D(_MainTex, i.uv);
                float light = max(wrapper.r, max(wrapper.g, wrapper.b));
                float shadow = min(wrapper.r, min(wrapper.g, wrapper.b));
                float3 hue = saturate(abs(frac(_Hue + float3(0, .6667, .3333)) * 6.0 - 3.0) - 1.0);
                float purple = min(wrapper.r * 1.6, wrapper.b) - wrapper.g;
                float mask = smoothstep(.025, .14, purple);
                return fixed4(lerp(wrapper.rgb, shadow + hue * (light - shadow), mask), wrapper.a);
            }
            ENDCG
        }
    }
}
