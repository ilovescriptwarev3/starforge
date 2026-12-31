// M_PlaceBallSign, from the game's own compiled shader: additive, unlit. The band repeats 7 times and slides 0.1 a second.
Shader "Station/PlaceBall"
{
    Properties { [NoScaleOffset] _MainTex("T_PlaceBallSign", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" } Cull Back ZWrite Off Blend One One
        Pass
        {
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V v(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformObjectToHClip(i.p.xyz); o.uv = float2(frac(_Time.y * .1) + i.uv.x * 7, i.uv.y); return o; }
            half4 f(V i) : SV_Target { half2 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rg; half g = t.g * t.g; half2 c = g * half2(.489383, .858) + half2(.067664, .142); return half4(half3(0, c * t.r * 10) * clamp(t.g, .1, 1), 1); }
            ENDHLSL
        }
    }
}
