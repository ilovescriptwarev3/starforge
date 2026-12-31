Shader "Hidden/StationBake"
{
    Properties { _MainTex("Main", 2D) = "black" {} }   // Graphics.Blit only passes the picture on if this is declared
    SubShader { Cull Off ZTest Always ZWrite Off
        Pass { HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Raw; float4 _St, _S0, _A0, _S1, _A1, _N0, _N1, _N2;
            struct A { float4 p:POSITION; float3 n:NORMAL; float2 lm:TEXCOORD1; }; struct V { float4 cs:SV_POSITION; float2 lm:TEXCOORD0; float3 n:TEXCOORD1; };
            V vert(A i) { V o; o.lm = i.lm * _St.xy + _St.zw; o.cs = float4(o.lm * 2 - 1, .5, 1);
                #if UNITY_UV_STARTS_AT_TOP
                o.cs.y = -o.cs.y;
                #endif
                o.n = float3(dot(_N0.xyz, i.n), dot(_N1.xyz, i.n), dot(_N2.xyz, i.n)); return o; }
            // Unreal's high quality lightmap decode: colour and log brightness on top, direction below.
            float4 frag(V i) : SV_Target { float2 uv = float2(i.lm.x, (1 - i.lm.y) * .5); float4 a = tex2Dlod(_Raw, float4(uv, 0, 0)), b = tex2Dlod(_Raw, float4(uv + float2(0, .5), 0, 0)); float3 n = normalize(i.n);
                float l = (a.w + b.w * (1.0 / 255) - .5 / 255) * _S0.w + _A0.w; float L = exp2(l) - 0.01858136; float3 uvw = a.rgb * a.rgb * _S0.rgb + _A0.rgb;
                float d = max(0, dot(float4(b.rgb * _S1.rgb + _A1.rgb, _A1.w), float4(n.yzx, 1))); return float4(max(0, L * d * uvw), 1); }
            ENDHLSL }
        Pass { HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_TexelSize;
            float4 frag(v2f_img i) : SV_Target { float4 c = tex2Dlod(_MainTex, float4(i.uv, 0, 0)); if (c.a > .5) return c; float4 s = 0; for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) { float4 q = tex2Dlod(_MainTex, float4(i.uv + float2(x, y) * _MainTex_TexelSize.xy, 0, 0)); if (q.a > .5) s += q; } return s.a > 0 ? s / s.a : 0; }
            ENDHLSL }
    }
}
