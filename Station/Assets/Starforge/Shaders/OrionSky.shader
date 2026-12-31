Shader "Starforge/Sky"
{
    Properties
    {
        [NoScaleOffset] _Tex("Sky", Cube) = "black" {}
        _Rotation("Rotation (quaternion)", Vector) = (0,0,0,1)
        _Brightness("Brightness", Range(0,4)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURECUBE(_Tex); SAMPLER(sampler_Tex);
            CBUFFER_START(UnityPerMaterial) float4 _Rotation; half _Brightness; CBUFFER_END
            struct A { float4 p:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs:SV_POSITION; float3 d:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            // inverse rotation: world direction -> direction in the sky picture
            float3 Unrotate(float3 v) { float4 q = float4(-_Rotation.xyz, _Rotation.w); return v + 2 * cross(q.xyz, cross(q.xyz, v) + q.w * v); }
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.cs = TransformObjectToHClip(i.p.xyz); o.d = Unrotate(i.p.xyz); return o; }
            half4 frag(V i) : SV_Target { return half4(SAMPLE_TEXTURECUBE_LOD(_Tex, sampler_Tex, i.d, 0).rgb * _Brightness, 1); }
            ENDHLSL
        }
    }
}
