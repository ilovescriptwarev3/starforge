// The goal celebration's two materials: a 9 x 9 film recoloured per channel (MM_Flipbook), and arrows moving along a strip (MM_Environment with an opacity mask).
Shader "Station/Goal"
{
    Properties { _MainTex("Picture", 2D) = "black" {} _Film("Film", Float) = 1 _Phase("Phase", Float) = 0 _Opacity("Opacity", Float) = 0 _Color("Colour", Color) = (1,1,1,1) _R("Red becomes", Color) = (1,0,.98,1) _G("Green becomes", Color) = (0,.467,.886,1) _B("Blue becomes", Color) = (.318,.376,.459,1) _Scroll("Scroll", Float) = -.25 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" } Cull Off ZWrite Off Blend SrcAlpha One
        Pass
        {
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); float _Film, _Phase, _Opacity, _Scroll; half4 _Color, _R, _G, _B;
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V v(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; return o; }
            half4 f(V i) : SV_Target
            {
                if (_Film > .5) { float n = floor(saturate(_Phase) * 80.99); float2 q = (floor(frac(i.uv) * float2(100, 50)) + .5) / float2(100, 50); q = (q + float2(fmod(n, 9), 8 - floor(n / 9))) / 9; half3 c = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, q, 0).rgb; return half4((c.r * _R.rgb + c.g * _G.rgb + c.b * _B.rgb) * 2, _Opacity); }
                half m = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + float2(0, frac(_Scroll * _Time.y))).r; return half4(_Color.rgb, m * _Opacity);
            }
            ENDHLSL
        }
    }
}
