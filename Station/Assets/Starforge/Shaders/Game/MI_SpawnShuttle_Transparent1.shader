// MI_SpawnShuttle_Transparent1: the game's own compiled shader, translated instruction by instruction by tools/gamemat.py. Do not edit; run that instead.
Shader "Station/Game/MI_SpawnShuttle_Transparent1"
{
    Properties
    {
        _M0("Value 0", Vector) = (0,0,0,0)
        _M1("Value 1", Vector) = (0,0,0,0)
        _M2("Value 2", Vector) = (0,0,0,0)
        _M3("Value 3", Vector) = (0,0,0,0)
        _M4("Value 4", Vector) = (0,0,0,0)
        _M5("Value 5", Vector) = (0,0,0,0)
        _M6("Value 6", Vector) = (0,0,0,0)
        _M7("Value 7", Vector) = (0,0,0,0)
        [NoScaleOffset] _S12("Picture 12", 2D) = "black" {}
        [NoScaleOffset] _S13("Picture 13", 2D) = "black" {}
        [NoScaleOffset] _S14("Picture 14", 2D) = "black" {}
        [NoScaleOffset] _S15("Picture 15", 2D) = "black" {}
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        HLSLINCLUDE
        #pragma target 4.5
        #include "../GameCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _M0; float4 _M1; float4 _M2; float4 _M3; float4 _M4; float4 _M5; float4 _M6; float4 _M7; float _Cull;
        CBUFFER_END
        TEXTURE2D(_S12); SAMPLER(sampler_S12); float4 S12A(float2 u) { return SAMPLE_TEXTURE2D(_S12, sampler_S12, float2(u.x, 1 - u.y)); } float4 S12(float2 u, float l) { return SAMPLE_TEXTURE2D_LOD(_S12, sampler_S12, float2(u.x, 1 - u.y), l); } float4 S12G(float2 u, float2 a, float2 b) { return SAMPLE_TEXTURE2D_GRAD(_S12, sampler_S12, float2(u.x, 1 - u.y), a * float2(1, -1), b * float2(1, -1)); }
        TEXTURE2D(_S13); SAMPLER(sampler_S13); float4 S13A(float2 u) { return SAMPLE_TEXTURE2D(_S13, sampler_S13, float2(u.x, 1 - u.y)); } float4 S13(float2 u, float l) { return SAMPLE_TEXTURE2D_LOD(_S13, sampler_S13, float2(u.x, 1 - u.y), l); } float4 S13G(float2 u, float2 a, float2 b) { return SAMPLE_TEXTURE2D_GRAD(_S13, sampler_S13, float2(u.x, 1 - u.y), a * float2(1, -1), b * float2(1, -1)); }
        TEXTURE2D(_S14); SAMPLER(sampler_S14); float4 S14A(float2 u) { return SAMPLE_TEXTURE2D(_S14, sampler_S14, float2(u.x, 1 - u.y)); } float4 S14(float2 u, float l) { return SAMPLE_TEXTURE2D_LOD(_S14, sampler_S14, float2(u.x, 1 - u.y), l); } float4 S14G(float2 u, float2 a, float2 b) { return SAMPLE_TEXTURE2D_GRAD(_S14, sampler_S14, float2(u.x, 1 - u.y), a * float2(1, -1), b * float2(1, -1)); }
        TEXTURE2D(_S15); SAMPLER(sampler_S15); float4 S15A(float2 u) { return SAMPLE_TEXTURE2D(_S15, sampler_S15, float2(u.x, 1 - u.y)); } float4 S15(float2 u, float l) { return SAMPLE_TEXTURE2D_LOD(_S15, sampler_S15, float2(u.x, 1 - u.y), l); } float4 S15G(float2 u, float2 a, float2 b) { return SAMPLE_TEXTURE2D_GRAD(_S15, sampler_S15, float2(u.x, 1 - u.y), a * float2(1, -1), b * float2(1, -1)); }
        void GameUV(float3 P, float4 NM, float4 TG, float4 UA, float4 UB, float3 Cam, float T, inout V z)
        {
             uint4 r0 = 0; float4 o2 = 0; float4 o3 = 0;
            o2.xy = float2((UA.x * _M1.x + _M1.z), (UA.y * _M1.y + _M1.w));
            o3.xy = float2((UA.x * _M6.x + _M6.z), (UA.y * _M6.y + _M6.w));
            o3.zw = float2((UA.x * _M7.x + _M7.z), (UA.y * _M7.y + _M7.w));
            o2.zw = float2(asfloat(asuint(UA.z)), asfloat(asuint(UA.w)));
            z.u0 = o2; z.u1 = o3;
        }
        #include "../GameVertex.hlsl"
        #include "../GameLit.hlsl"
        float4 f(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float T = _Time.y; float3 Cam = UE(GetCameraPositionWS()); float Dist = i.cs.w * 100, W_ = 0; Screen = i.cs.xy / _ScaledScreenParams.xy; uint Face = IS_FRONT_VFACE(face, 0xffffffffu, 0u); float3 Sun = UEn(_MainLightPosition.xyz), Fwd = UEn(-UNITY_MATRIX_V[2].xyz); const float4 DepthZ = float4(0, 0, 1, 0); 
                float4 v0 = float4(i.tg, 0); float4 v1 = float4(i.nm.xyz, i.nm.w); float4 v2 = i.u0; float4 v3 = i.u1; float4 v4 = (float4)0; float4 v5 = float4(0, 0, 0, 1); float4 v6 = float4(i.ws - Cam, 0); float4 v7 = float4(i.cs.xy, i.cs.z, Dist); float4 v99 = float4(i.ws - Cam, 1), o0 = 0; uint4 r0 = 0; uint4 r1 = 0; uint4 r2 = 0; uint4 r3 = 0; uint4 r4 = 0; uint4 r5 = 0; uint4 r6 = 0; uint4 r7 = 0; uint4 r8 = 0;
                r0.x = uint1((asuint(v4.x) << ((2u) & 31u)));
                r1.xyzw = uint4(asuint((v99.x * 1.0)), asuint((v99.x * 0.0)), asuint((v99.x * 0.0)), asuint((v99.x * 0.0)));
                r2.xyzw = uint4(asuint((v99.y * 0.0)), asuint((v99.y * 1.0)), asuint((v99.y * 0.0)), asuint((v99.y * 0.0)));
                r1.xyzw = uint4(asuint((asfloat(r1.x) + asfloat(r2.x))), asuint((asfloat(r1.y) + asfloat(r2.y))), asuint((asfloat(r1.z) + asfloat(r2.z))), asuint((asfloat(r1.w) + asfloat(r2.w))));
                r2.xyzw = uint4(asuint((v99.z * 0.0)), asuint((v99.z * 0.0)), asuint((v99.z * 1.0)), asuint((v99.z * 0.0)));
                r1.xyzw = uint4(asuint((asfloat(r1.x) + asfloat(r2.x))), asuint((asfloat(r1.y) + asfloat(r2.y))), asuint((asfloat(r1.z) + asfloat(r2.z))), asuint((asfloat(r1.w) + asfloat(r2.w))));
                r1.xyzw = uint4(asuint((asfloat(r1.x) + 0.0)), asuint((asfloat(r1.y) + 0.0)), asuint((asfloat(r1.z) + 0.0)), asuint((asfloat(r1.w) + 1.0)));
                r0.yzw = uint3(asuint((asfloat(r1.x) / asfloat(r1.w))), asuint((asfloat(r1.y) / asfloat(r1.w))), asuint((asfloat(r1.z) / asfloat(r1.w))));
                r1.x = uint1(asuint(v4.x));
                r1.yzw = uint3(asuint((asfloat(r0.y) + (-(-Cam.x)))), asuint((asfloat(r0.z) + (-(-Cam.y)))), asuint((asfloat(r0.w) + (-(-Cam.z)))));
                r2.xyz = uint3(asuint((0.0 * (2097152.0) + asfloat(r1.y))), asuint((0.0 * (2097152.0) + asfloat(r1.z))), asuint((0.0 * (2097152.0) + asfloat(r1.w))));
                r3.xyz = uint3(asuint(((-0.0) * (2097152.0) + asfloat(r2.x))), asuint(((-0.0) * (2097152.0) + asfloat(r2.y))), asuint(((-0.0) * (2097152.0) + asfloat(r2.z))));
                r3.xyz = uint3(asuint((asfloat(r1.y) + (-asfloat(r3.x)))), asuint((asfloat(r1.z) + (-asfloat(r3.y)))), asuint((asfloat(r1.w) + (-asfloat(r3.z)))));
                r4.xy = uint2(asuint((v2.x * _M1.x + _M1.z)), asuint((v2.y * _M1.y + _M1.w)));
                float4 q0 = S12A(float2(asfloat(r4.x), asfloat(r4.y))); r5.xyz = uint3(asuint(q0.x), asuint(q0.y), asuint(q0.z));
                r5.xyz = uint3(asuint((asfloat(r5.x) * _M2.x)), asuint((asfloat(r5.y) * _M2.y)), asuint((asfloat(r5.z) * _M2.z)));
                r5.xyz = uint3(asuint(saturate((asfloat(r5.x) * _M2.w))), asuint(saturate((asfloat(r5.y) * _M2.w))), asuint(saturate((asfloat(r5.z) * _M2.w))));
                r4.zw = uint2(asuint((v3.x * (0.25))), asuint((v3.y * (0.25))));
                float4 q1 = S13A(float2(asfloat(r4.z), asfloat(r4.w))); r6.xyz = uint3(asuint(q1.x), asuint(q1.y), asuint(q1.z));
                r6.yzw = uint3(asuint((asfloat(r6.x) * _M3.x)), asuint((asfloat(r6.y) * _M3.x)), asuint((asfloat(r6.z) * _M3.x)));
                r5.xyz = uint3(asuint((asfloat(r6.y) * _M3.y + asfloat(r5.x))), asuint((asfloat(r6.z) * _M3.z + asfloat(r5.y))), asuint((asfloat(r6.w) * _M3.w + asfloat(r5.z))));
                r7.xyz = uint3(asuint(((-asfloat(r5.x)) + _M4.y)), asuint(((-asfloat(r5.y)) + _M4.z)), asuint(((-asfloat(r5.z)) + _M4.w)));
                r5.xyz = uint3(asuint((_M4.x * asfloat(r7.x) + asfloat(r5.x))), asuint((_M4.x * asfloat(r7.y) + asfloat(r5.y))), asuint((_M4.x * asfloat(r7.z) + asfloat(r5.z))));
                r2.w = uint1(asuint((0.0 + (-1.0))));
                float4 q2 = S14A(float2(asfloat(r4.x), asfloat(r4.y))); r4.xyz = uint3(asuint(q2.x), asuint(q2.y), asuint(q2.z));
                float4 q3 = S15A(float2(v3.z, v3.w)); r2.w = uint1(asuint(q3.x));
                r2.w = uint1(asuint((_M5.x * asfloat(r2.w) + asfloat(r6.y))));
                r3.w = uint1(asuint((_M3.x * asfloat(r6.x) + (-asfloat(r2.w)))));
                r6.w = uint1(asuint(saturate((_M5.y * asfloat(r3.w) + asfloat(r2.w)))));
                r4.xyz = uint3(asuint(saturate(asfloat(r4.x))), asuint(saturate(asfloat(r4.y))), asuint(saturate(asfloat(r4.z))));
                r2.w = uint1((asuint(v4.y) * (43u)));
                r2.w = uint1(asuint(0.0));
                r7.xyzw = uint4((r2.w & (4u)), (r2.w & (2048u)), (r2.w & (4096u)), (r2.w & (8192u)));
                if (r7.x != 0u) {
                r1.yzw = uint3(asuint((0.0 * (2097152.0) + asfloat(r1.y))), asuint((0.0 * (2097152.0) + asfloat(r1.z))), asuint((0.0 * (2097152.0) + asfloat(r1.w))));
                r1.yzw = uint3(asuint((asfloat(r1.y) * 0.0 + 0.0)), asuint((asfloat(r1.z) * 0.0 + 0.0)), asuint((asfloat(r1.w) * 0.0 + 0.0)));
                r1.yzw = uint3(asuint(max(asfloat(r1.y), (0.0))), asuint(max(asfloat(r1.z), (0.0))), asuint(max(asfloat(r1.w), (0.0))));
                r1.yzw = uint3(asuint(min(asfloat(r1.y), (0.99))), asuint(min(asfloat(r1.z), (0.99))), asuint(min(asfloat(r1.w), (0.99))));
                r1.yzw = uint3(asuint((asfloat(r1.y) * 0.0)), asuint((asfloat(r1.z) * 0.0)), asuint((asfloat(r1.w) * 0.0)));
                r8.xyz = uint3(asuint(int(asfloat(r1.y))), asuint(int(asfloat(r1.z))), asuint(int(asfloat(r1.w))));
                r8.w = uint1((0u));
                r8.xyzw = uint4(asuint(0.0), asuint(0.0), asuint(0.0), asuint(0.0));
                r8.xyzw = uint4(asuint(float(r8.x)), asuint(float(r8.y)), asuint(float(r8.z)), asuint(float(r8.w)));
                r2.w = uint1(asuint((0.0 + (1.0))));
                r1.yzw = uint3(asuint((asfloat(r1.y) / asfloat(r8.w))), asuint((asfloat(r1.z) / asfloat(r8.w))), asuint((asfloat(r1.w) / asfloat(r8.w))));
                r1.yzw = uint3(asuint(frac(asfloat(r1.y))), asuint(frac(asfloat(r1.z))), asuint(frac(asfloat(r1.w))));
                r1.yzw = uint3(asuint((asfloat(r1.y) * 0.0)), asuint((asfloat(r1.z) * 0.0)), asuint((asfloat(r1.w) * 0.0)));
                r1.yzw = uint3(asuint((asfloat(r8.x) * asfloat(r2.w) + asfloat(r1.y))), asuint((asfloat(r8.y) * asfloat(r2.w) + asfloat(r1.z))), asuint((asfloat(r8.z) * asfloat(r2.w) + asfloat(r1.w))));
                r1.yzw = uint3(asuint((asfloat(r1.y) + (0.5))), asuint((asfloat(r1.z) + (0.5))), asuint((asfloat(r1.w) + (0.5))));
                r1.yzw = uint3(asuint((asfloat(r1.y) * 0.0)), asuint((asfloat(r1.z) * 0.0)), asuint((asfloat(r1.w) * 0.0)));
                r1.y = uint1(asuint(0.0));
                } else {
                r1.y = uint1((asuint(1.0)));
                }
                float4 lit = Lit(i, saturate(float3(asfloat(r4.x), asfloat(r4.y), asfloat(r4.z))), max(0.0, float3(asfloat(r5.x), asfloat(r5.y), asfloat(r5.z)))); return float4(lit.rgb, saturate(asfloat(r6.w)));
            }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Cull [_Cull] ZWrite Off Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            ENDHLSL
        }
    }
}
