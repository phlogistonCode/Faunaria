Shader "Hidden/Faunaria/FoilPeel"
{
    Properties { _MainTex ("Wrapper", 2D) = "white" {} }
    SubShader
    {
        Pass
        {
            Cull Off ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Peel;
            struct Surface { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; float3 sheet : TEXCOORD1; float2 fold : TEXCOORD2; };

            Surface vert(appdata_base v)
            {
                Surface o;
                float t = _Peel;
                // Game artwork coordinates, with y increasing towards the base of the egg.
                float2 p = float2(0.175, 0.067) + v.vertex.xy * float2(0.65, 0.825);
                float2 axis = normalize(float2(1, lerp(-0.54, 0.38, t)));
                float2 tangent = float2(-axis.y, axis.x);
                float2 local = p - float2(0.5, 0.48);
                float across = dot(local, axis);
                float along = dot(local, tangent);
                float seam = lerp(-0.46, 0.59, t) + 0.045 * sin(along * 10 + t * 4)
                    + 0.012 * sin(along * 31 - t * 2);
                float loose = max(0, seam - across);
                float radius = 0.032 + 0.019 * smoothstep(-0.3, 0.3, along);
                float angle = min(2.84, loose / radius);
                float tail = max(0, loose - 2.84 * radius);
                float gather = smoothstep(0, 0.10, tail);
                float pleat = sin(tail * 78 + along * 15 + 1.1 * sin(along * 24))
                    + 0.48 * sin(tail * 113 - along * 32 + 0.7 * sin(tail * 41));
                float x = radius * sin(angle) + tail * cos(angle) * 0.48;
                float lift = radius * (1 - cos(angle)) + 0.14 * tail + 0.013 * gather * pleat;
                p += axis * (loose - x);
                p += tangent * gather * (0.015 * pleat + 0.12 * tail - along * saturate(tail * 2) * 0.67);
                p.y -= lift * 0.24;
                // The freed sheet collapses onto the crumpled wrapper beside the shell.
                float land = smoothstep(0.65, 1.0, t);
                p = lerp(p, float2(0.76, 0.852) + (p - float2(0.91, 0.48)) * 0.15, land);
                float spill = max(0, p.x - 0.86);
                p.x = min(p.x, 0.86) + spill / (1 + 7.4 * spill);
                o.sheet = float3(p, lift);
                o.vertex = float4(p.x * 2 - 1, 1 - p.y * 2, 0.70 - lift, 1);
                #if UNITY_UV_STARTS_AT_TOP
                o.vertex.y = -o.vertex.y;
                #endif
                #if defined(UNITY_REVERSED_Z)
                o.vertex.z = 1 - o.vertex.z;
                #endif
                o.fold = float2(angle, gather);
                o.uv = v.texcoord;
                return o;
            }

            half4 frag(Surface i) : SV_Target
            {
                half4 print = tex2D(_MainTex, i.uv);
                clip(print.a - 0.10);
                float3 normal = normalize(cross(ddx(i.sheet), ddy(i.sheet)));
                if (normal.z < 0) normal = -normal;
                float turn = i.fold.x;
                float2 grainUV = float2(0.32, 0.24) + 0.12 * abs(frac(i.uv * float2(3.8, 5.1)) * 2 - 1);
                float3 fineColor = tex2D(_MainTex, grainUV).rgb;
                float grain = dot(fineColor, float3(0.25, 0.55, 0.20));
                float2 microFold = float2(ddx(grain), ddy(grain));
                normal = normalize(normal + float3(microFold * 1.4 * i.fold.y, 0));
                float3 light = normalize(float3(-0.55, -0.64, 0.52));
                float3 halfway = normalize(light + float3(0, 0, 1));
                float diffuse = saturate(dot(normal, light));
                float glint = pow(saturate(dot(normal, halfway)), 12);
                float bent = smoothstep(0, 0.92, turn);
                float3 front = print.rgb * lerp(1, 0.96 + diffuse * 0.15, bent) + glint * 0.14 * bent;
                // Sample an unprinted patch for fine wrinkles on the silver side of the foil.
                float3 metal = lerp(float3(0.32, 0.32, 0.32), float3(0.90, 0.88, 0.82),
                    saturate(diffuse * 0.68 + grain * 0.35)) + glint * float3(0.51, 0.52, 0.54);
                return half4(lerp(front, metal, smoothstep(1.35, 1.76, turn)), print.a);
            }
            ENDCG
        }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma vertex shadowVert
            #pragma fragment shadowFrag
            #include "UnityCG.cginc"

            float _Peel;
            struct Shadow { float4 vertex : SV_POSITION; float2 canvasUV : TEXCOORD0; };
            Shadow shadowVert(appdata_base v)
            {
                Shadow o;
                o.canvasUV = v.vertex.xy;
                o.vertex = float4(o.canvasUV.x * 2 - 1, 1 - o.canvasUV.y * 2, 0.5, 1);
                #if UNITY_UV_STARTS_AT_TOP
                o.vertex.y = -o.vertex.y;
                #endif
                return o;
            }
            fixed4 shadowFrag(Shadow i) : SV_Target
            {
                float2 groundUV = (i.canvasUV - float2(0.50, 0.86)) / float2(0.19, 0.028);
                float ground = 0.25 * exp(-2 * dot(groundUV, groundUV)) * (1 - smoothstep(0.04, 0.32, _Peel));
                float2 axis = normalize(float2(1, lerp(-0.54, 0.38, _Peel)));
                float2 local = i.canvasUV - float2(0.5, 0.48);
                float along = dot(local, float2(-axis.y, axis.x));
                float seam = lerp(-0.46, 0.59, _Peel) + 0.045 * sin(along * 10 + _Peel * 4)
                    + 0.012 * sin(along * 31 - _Peel * 2);
                float distance = dot(local, axis) - seam + 0.025;
                float2 egg = (i.canvasUV - float2(0.5, 0.515)) / float2(0.25, 0.38);
                float shell = 1 - smoothstep(0.70, 0.98, dot(egg, egg));
                float contact = 0.35 * exp(-distance * distance * 3700) * shell;
                return fixed4(0.095, 0.049, 0.027, saturate(ground + contact));
            }
            ENDCG
        }
    }
    Fallback Off
}
