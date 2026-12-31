// M_BallOutline, the game's glow round a ball: bright at the edge, thicker the further away, and seen through walls.
Shader "Station/Ball glow"
{
    Properties { _Color("Colour (linear)", Vector) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+400" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha One ZTest Always ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float3 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 cs : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            CBUFFER_START(UnityPerMaterial) float4 _Color; CBUFFER_END
            V v(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.w = TransformObjectToWorld(i.p); o.n = TransformObjectToWorldNormal(i.n); o.cs = TransformWorldToHClip(o.w); return o; }
            float4 f(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float3 eye = GetCameraPositionWS(); float edge = 1 - max(0, dot(normalize(i.n), normalize(eye - i.w))); float far = length(TransformObjectToWorld(float3(0, 0, 0)) - eye) * 100; float e = 1 - .6 * saturate((far - 1000) * .001);
                return float4(_Color.rgb, saturate(pow(max(edge, .0001), e) * 3.251116 - 2.251116) * _Color.a);
            }
            ENDHLSL
        }
    }
}
