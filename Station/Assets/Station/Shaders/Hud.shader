// The HUD's parts. They are drawn over everything, as in the game. _Kind: 0 plain (Widget3DPassThrough_NoDepth), 1 letters, 2 the ball arrow (M_HUDBallIndicator)
Shader "Station/HUD"
{
    Properties { _MainTex("Picture", 2D) = "white" {} [HDR] _Color("Colour (linear)", Vector) = (1,1,1,1) _Kind("Kind", Float) = 0 _Turn("Turn", Float) = 0 [Enum(UnityEngine.Rendering.BlendMode)] _To("Blend to", Float) = 10 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Overlay" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha [_To] ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float3 p : POSITION; float2 u : TEXCOORD0; float4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 cs : SV_POSITION; float2 u : TEXCOORD0; float4 c : COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); CBUFFER_START(UnityPerMaterial) float4 _MainTex_ST, _Color; float _Kind, _Turn, _To; CBUFFER_END
            V v(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.cs = TransformObjectToHClip(i.p); o.u = i.u; o.c = i.c; return o; }
            float4 f(V i) : SV_Target
            {
                if (_Kind < .5) return _Color; if (_Kind < 1.5) return float4(_Color.rgb, _Color.a * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.u).a);
                float2 q = i.u - .5; float s, c; sincos(_Turn, s, c); q = saturate(float2(dot(q, float2(c, s)), dot(q, float2(-s, c))) + .5); float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, q); return float4(t.rgb * _Color.rgb, saturate(t.a * _Color.a));
            }
            ENDHLSL
        }
    }
}
