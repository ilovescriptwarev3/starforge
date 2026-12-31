// Force fields, holograms, crystals, energy columns: two moving pictures, a colour and a glow at the edges.
Shader "Starforge/Effect"
{
    Properties
    {
        _MainTex("Picture A", 2D) = "white" {}
        _TexB("Picture B", 2D) = "white" {}
        _CutMap("Cut-out mask", 2D) = "white" {}
        [HDR] _BaseColor("Colour", Color) = (1,1,1,1)
        _Dark("Deep colour (solid effects)", Color) = (0,0,0,1)
        _Speed("Scroll A.xy B.xy", Vector) = (0,0,0,0)
        _Edge("Edge glow", Range(0,2)) = .5
        _Solid("Solid", Float) = 0
        _Noise("Wavy pattern", Float) = 0
        [HideInInspector] _SrcBlend("Src", Float) = 5
        [HideInInspector] _DstBlend("Dst", Float) = 1
        [HideInInspector] _ZWrite("ZWrite", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" } Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend [_SrcBlend] [_DstBlend] ZWrite [_ZWrite]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_TexB); SAMPLER(sampler_TexB); TEXTURE2D(_CutMap);
            CBUFFER_START(UnityPerMaterial) float4 _MainTex_ST, _TexB_ST, _CutMap_ST, _Speed; half4 _BaseColor, _Dark; half _Edge, _Solid, _Noise, _SrcBlend, _DstBlend, _ZWrite; CBUFFER_END
            struct A { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs:SV_POSITION; float2 uv:TEXCOORD0; float3 ws:TEXCOORD1; half3 n:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float t = _Time.y;
                half4 a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv * _MainTex_ST.xy + frac(_Speed.xy * t)); half3 b = SAMPLE_TEXTURE2D(_TexB, sampler_TexB, i.uv * _TexB_ST.xy + frac(_Speed.zw * t)).rgb; half cut = SAMPLE_TEXTURE2D(_CutMap, sampler_MainTex, i.uv).r;
                half wave = .72 + .28 * sin(dot(i.ws, float3(.23, .31, .17)) + t * .7) * sin(dot(i.ws, float3(-.19, .27, .29)) - t * (.5 + _Speed.y)); half3 pic = a.rgb * lerp(half3(1,1,1), b, .6) * lerp(1, wave, _Noise);
                half f = pow(1 - saturate(abs(dot(normalize(i.n), GetWorldSpaceNormalizeViewDir(i.ws)))), 3) * _Edge;
                half3 solid = lerp(_Dark.rgb, _BaseColor.rgb, saturate(dot(pic, .4))) + _BaseColor.rgb * f * .5; half k = saturate(dot(pic, .333) + f);
                return _Solid > .5 ? half4(solid, 1) : half4(_BaseColor.rgb * (pic + f), _BaseColor.a * k * cut);
            }
            ENDHLSL
        }
    }
}
