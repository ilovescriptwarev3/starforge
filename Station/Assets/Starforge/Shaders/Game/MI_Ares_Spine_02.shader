// MI_Ares_Spine_02: the game's own compiled shader, translated instruction by instruction by tools/gamemat.py. Do not edit; run that instead.
Shader "Station/Game/MI_Ares_Spine_02"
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
        [NoScaleOffset] _S5("Picture 5", 2D) = "black" {}
        [NoScaleOffset] _S6("Picture 6", 2D) = "black" {}
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        HLSLINCLUDE
        #pragma target 4.5
        #include "../GameCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _M0; float4 _M1; float4 _M2; float4 _M3; float4 _M4; float4 _M5; float4 _M6; float _Cull;
        CBUFFER_END
        TEXTURE2D(_S5); SAMPLER(sampler_S5); float4 S5A(float2 u) { return SAMPLE_TEXTURE2D(_S5, sampler_S5, float2(u.x, 1 - u.y)); } float4 S5(float2 u, float l) { return SAMPLE_TEXTURE2D_LOD(_S5, sampler_S5, float2(u.x, 1 - u.y), l); } float4 S5G(float2 u, float2 a, float2 b) { return SAMPLE_TEXTURE2D_GRAD(_S5, sampler_S5, float2(u.x, 1 - u.y), a * float2(1, -1), b * float2(1, -1)); }
        TEXTURE2D(_S6); SAMPLER(sampler_S6); float4 S6A(float2 u) { return SAMPLE_TEXTURE2D(_S6, sampler_S6, float2(u.x, 1 - u.y)); } float4 S6(float2 u, float l) { return SAMPLE_TEXTURE2D_LOD(_S6, sampler_S6, float2(u.x, 1 - u.y), l); } float4 S6G(float2 u, float2 a, float2 b) { return SAMPLE_TEXTURE2D_GRAD(_S6, sampler_S6, float2(u.x, 1 - u.y), a * float2(1, -1), b * float2(1, -1)); }
        void GameUV(float3 P, float4 NM, float4 TG, float4 UA, float4 UB, float3 Cam, float T, inout V z)
        {
             uint4 r0 = 0; float4 o2 = 0; float4 o3 = 0;
            r0.yw = uint2(asuint((UA.x * _M1.z)), asuint((UA.y * _M1.z)));
            o2.zw = float2((T * _M1.x + asfloat(r0.y)), (T * _M1.y + asfloat(r0.w)));
            r0.y = uint1(asuint((T * (0.025))));
            r0.w = uint1((asfloat(r0.y) >= (-asfloat(r0.y)) ? 0xffffffffu : 0u));
            r0.y = uint1(asuint(frac(abs(asfloat(r0.y)))));
            r0.y = uint1(asuint((r0.w != 0u ? asfloat(r0.y) : (-asfloat(r0.y)))));
            r0.y = uint1(asuint((asfloat(r0.y) * _M1.w)));
            r0.yw = uint2(asuint((asfloat(r0.y) * (125.66371))), asuint((asfloat(r0.y) * (251.32742))));
            r0.yw = uint2(asuint(sin(asfloat(r0.y))), asuint(sin(asfloat(r0.w))));
            r0.y = uint1(asuint((abs(asfloat(r0.w)) * abs(asfloat(r0.y)))));
            r0.y = uint1(asuint(max(asfloat(r0.y), _M2.x)));
            o3.x = float1(min(asfloat(r0.y), _M2.y));
            o2.xy = float2(asfloat(asuint(UA.x)), asfloat(asuint(UA.y)));
            o3.y = float1(asfloat((0u)));
            z.u0 = o2; z.u1 = o3;
        }
        #include "../GameVertex.hlsl"
        float4 Done(V i, float4 c) { return float4(MixFog(max(0, c.rgb), i.fog), 1); }
        float4 f(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float T = _Time.y; float3 Cam = UE(GetCameraPositionWS()); float Dist = i.cs.w * 100, W_ = 0; Screen = i.cs.xy / _ScaledScreenParams.xy; uint Face = IS_FRONT_VFACE(face, 0xffffffffu, 0u); float3 Sun = UEn(_MainLightPosition.xyz), Fwd = UEn(-UNITY_MATRIX_V[2].xyz); const float4 DepthZ = float4(0, 0, 1, 0); 
                float4 v0 = float4(i.tg, 0); float4 v1 = float4(i.nm.xyz, i.nm.w); float4 v2 = i.u0; float4 v3 = i.u1; float4 v4 = (float4)0; float4 v5 = (float4)0; float4 v6 = float4(0, 0, 0, 1); float4 v7 = float4(i.ws - Cam, 0); float4 v8 = float4(i.cs.xy, i.cs.z, Dist); float4 v99 = float4(i.ws - Cam, 1), o0 = 0; uint4 r0 = 0; uint4 r1 = 0; uint4 r2 = 0; uint4 r3 = 0; uint4 r4 = 0; uint4 r5 = 0; uint4 r6 = 0; uint4 r7 = 0; uint4 r8 = 0; uint4 r9 = 0; uint4 r10 = 0; uint4 r11 = 0; uint4 r12 = 0; uint4 r13 = 0; uint4 r14 = 0; uint4 r15 = 0; uint4 r16 = 0; uint4 r17 = 0; uint4 r18 = 0;
                r0.x = uint1((asuint(v4.x) << ((2u) & 31u)));
                r0.yzw = uint3(asuint((v0.y * v1.z)), asuint((v0.z * v1.x)), asuint((v0.x * v1.y)));
                r0.yzw = uint3(asuint((v1.y * v0.z + (-asfloat(r0.y)))), asuint((v1.z * v0.x + (-asfloat(r0.z)))), asuint((v1.x * v0.y + (-asfloat(r0.w)))));
                r0.yzw = uint3(asuint((asfloat(r0.y) * v1.w)), asuint((asfloat(r0.z) * v1.w)), asuint((asfloat(r0.w) * v1.w)));
                r1.xyzw = uint4(asuint((v99.x * 1.0)), asuint((v99.x * 0.0)), asuint((v99.x * 0.0)), asuint((v99.x * 0.0)));
                r2.xyzw = uint4(asuint((v99.y * 0.0)), asuint((v99.y * 1.0)), asuint((v99.y * 0.0)), asuint((v99.y * 0.0)));
                r1.xyzw = uint4(asuint((asfloat(r1.x) + asfloat(r2.x))), asuint((asfloat(r1.y) + asfloat(r2.y))), asuint((asfloat(r1.z) + asfloat(r2.z))), asuint((asfloat(r1.w) + asfloat(r2.w))));
                r2.xyzw = uint4(asuint((v99.z * 0.0)), asuint((v99.z * 0.0)), asuint((v99.z * 1.0)), asuint((v99.z * 0.0)));
                r1.xyzw = uint4(asuint((asfloat(r1.x) + asfloat(r2.x))), asuint((asfloat(r1.y) + asfloat(r2.y))), asuint((asfloat(r1.z) + asfloat(r2.z))), asuint((asfloat(r1.w) + asfloat(r2.w))));
                r1.xyzw = uint4(asuint((asfloat(r1.x) + 0.0)), asuint((asfloat(r1.y) + 0.0)), asuint((asfloat(r1.z) + 0.0)), asuint((asfloat(r1.w) + 1.0)));
                r1.xyz = uint3(asuint((asfloat(r1.x) / asfloat(r1.w))), asuint((asfloat(r1.y) / asfloat(r1.w))), asuint((asfloat(r1.z) / asfloat(r1.w))));
                r1.w = uint1(asuint(v4.x));
                r2.xyz = uint3(asuint((asfloat(r1.x) + (-(-Cam.x)))), asuint((asfloat(r1.y) + (-(-Cam.y)))), asuint((asfloat(r1.z) + (-(-Cam.z)))));
                r3.xyz = uint3(asuint((v7.x + (-(-Cam.x)))), asuint((v7.y + (-(-Cam.y)))), asuint((v7.z + (-(-Cam.z)))));
                r4.xyz = uint3(asuint((0.0 * (2097152.0) + asfloat(r2.x))), asuint((0.0 * (2097152.0) + asfloat(r2.y))), asuint((0.0 * (2097152.0) + asfloat(r2.z))));
                r5.xyz = uint3(asuint(((-0.0) * (2097152.0) + asfloat(r4.x))), asuint(((-0.0) * (2097152.0) + asfloat(r4.y))), asuint(((-0.0) * (2097152.0) + asfloat(r4.z))));
                r2.xyz = uint3(asuint((asfloat(r2.x) + (-asfloat(r5.x)))), asuint((asfloat(r2.y) + (-asfloat(r5.y)))), asuint((asfloat(r2.z) + (-asfloat(r5.z)))));
                r2.w = uint1((0.0 >= (1.0) ? 0xffffffffu : 0u));
                r3.w = uint1(asuint(((-asfloat(r1.x)) * (-asfloat(r1.x)) + (-asfloat(r1.y)) * (-asfloat(r1.y)) + (-asfloat(r1.z)) * (-asfloat(r1.z)))));
                r3.w = uint1(asuint(rsqrt(asfloat(r3.w))));
                r5.xyz = uint3(asuint(((-asfloat(r1.x)) * asfloat(r3.w))), asuint(((-asfloat(r1.y)) * asfloat(r3.w))), asuint(((-asfloat(r1.z)) * asfloat(r3.w))));
                r5.xyz = uint3(asuint((r2.w != 0u ? (-Fwd.x) : asfloat(r5.x))), asuint((r2.w != 0u ? (-Fwd.y) : asfloat(r5.y))), asuint((r2.w != 0u ? (-Fwd.z) : asfloat(r5.z))));
                r6.xyz = uint3(asuint(((0.0) * 1.0 + 0.0)), asuint(((0.0) * 1.0 + 0.0)), asuint(((1.0) * 1.0 + 0.0)));
                r2.w = uint1(asuint((asfloat(r6.x) * asfloat(r6.x) + asfloat(r6.y) * asfloat(r6.y) + asfloat(r6.z) * asfloat(r6.z))));
                r2.w = uint1(asuint(rsqrt(asfloat(r2.w))));
                r6.xyz = uint3(asuint((asfloat(r2.w) * asfloat(r6.x))), asuint((asfloat(r2.w) * asfloat(r6.y))), asuint((asfloat(r2.w) * asfloat(r6.z))));
                r7.xyz = uint3(asuint((asfloat(r0.y) * asfloat(r6.y))), asuint((asfloat(r0.z) * asfloat(r6.y))), asuint((asfloat(r0.w) * asfloat(r6.y))));
                r6.xyw = uint3(asuint((asfloat(r6.x) * v0.x + asfloat(r7.x))), asuint((asfloat(r6.x) * v0.y + asfloat(r7.y))), asuint((asfloat(r6.x) * v0.z + asfloat(r7.z))));
                r6.xyz = uint3(asuint((asfloat(r6.z) * v1.x + asfloat(r6.x))), asuint((asfloat(r6.z) * v1.y + asfloat(r6.y))), asuint((asfloat(r6.z) * v1.z + asfloat(r6.w))));
                r2.w = uint1(asuint((asfloat(r6.x) * asfloat(r6.x) + asfloat(r6.y) * asfloat(r6.y) + asfloat(r6.z) * asfloat(r6.z))));
                r2.w = uint1(asuint(rsqrt(asfloat(r2.w))));
                r6.xyz = uint3(asuint((asfloat(r2.w) * asfloat(r6.x))), asuint((asfloat(r2.w) * asfloat(r6.y))), asuint((asfloat(r2.w) * asfloat(r6.z))));
                r7.xy = uint2(asuint((v2.x * _M0.x)), asuint((v2.y * _M0.x)));
                float4 q0 = S5A(float2(asfloat(r7.x), asfloat(r7.y))); r7.xy = uint2(asuint(q0.x), asuint(q0.y));
                r7.xy = uint2(asuint((asfloat(r7.x) * (2.0) + (-1.0))), asuint((asfloat(r7.y) * (2.0) + (-1.0))));
                r7.xy = uint2(asuint((asfloat(r7.x) * _M0.y)), asuint((asfloat(r7.y) * _M0.y)));
                r2.w = uint1(asuint((T * _M0.z)));
                r2.w = uint1(asuint(frac(asfloat(r2.w))));
                r7.zw = uint2(asuint((asfloat(r7.x) * asfloat(r2.w) + v2.x)), asuint((asfloat(r7.y) * asfloat(r2.w) + v2.y)));
                r3.xyz = uint3(asuint(((-asfloat(r3.x)) + Cam.x)), asuint(((-asfloat(r3.y)) + Cam.y)), asuint(((-asfloat(r3.z)) + Cam.z)));
                r3.w = uint1(asuint((asfloat(r3.x) * asfloat(r3.x) + asfloat(r3.y) * asfloat(r3.y) + asfloat(r3.z) * asfloat(r3.z))));
                r3.w = uint1(asuint(rsqrt(asfloat(r3.w))));
                r3.xyz = uint3(asuint((asfloat(r3.w) * asfloat(r3.x))), asuint((asfloat(r3.w) * asfloat(r3.y))), asuint((asfloat(r3.w) * asfloat(r3.z))));
                r8.x = uint1(asuint((v0.x * asfloat(r3.x) + v0.y * asfloat(r3.y) + v0.z * asfloat(r3.z))));
                r8.y = uint1(asuint((asfloat(r0.y) * asfloat(r3.x) + asfloat(r0.z) * asfloat(r3.y) + asfloat(r0.w) * asfloat(r3.z))));
                r0.yz = uint2(asuint((asfloat(r8.x) * _M2.w)), asuint((asfloat(r8.y) * _M2.w)));
                r3.xy = uint2(asuint((asfloat(r7.z) * _M2.z + (-asfloat(r0.y)))), asuint((asfloat(r7.w) * _M2.z + (-asfloat(r0.z)))));
                float4 q1 = S6A(float2(asfloat(r3.x), asfloat(r3.y))); r0.w = uint1(asuint(q1.x));
                r3.x = uint1(asuint((T * _M0.z + (0.5))));
                r3.x = uint1(asuint(frac(asfloat(r3.x))));
                r3.xy = uint2(asuint((asfloat(r7.x) * asfloat(r3.x) + v2.x)), asuint((asfloat(r7.y) * asfloat(r3.x) + v2.y)));
                r0.yz = uint2(asuint((asfloat(r3.x) * _M2.z + (-asfloat(r0.y)))), asuint((asfloat(r3.y) * _M2.z + (-asfloat(r0.z)))));
                float4 q2 = S6A(float2(asfloat(r0.y), asfloat(r0.z))); r0.y = uint1(asuint(q2.x));
                r0.z = uint1(asuint((asfloat(r2.w) * (2.0) + (-1.0))));
                r0.y = uint1(asuint(((-asfloat(r0.w)) + asfloat(r0.y))));
                r0.y = uint1(asuint((abs(asfloat(r0.z)) * asfloat(r0.y) + asfloat(r0.w))));
                r0.y = uint1(asuint(((-asfloat(r0.y)) + (1.0))));
                float4 q3 = S6A(float2(v2.z, v2.w)); r0.w = uint1(asuint(q3.z));
                r2.w = uint1(asuint(((-asfloat(r0.y)) + (1.0))));
                r0.y = uint1(asuint((asfloat(r0.w) * asfloat(r2.w) + asfloat(r0.y))));
                r3.zw = uint2(asuint((asfloat(r7.z) * _M0.w)), asuint((asfloat(r7.w) * _M0.w)));
                float4 q4 = S6A(float2(asfloat(r3.z), asfloat(r3.w))); r0.w = uint1(asuint(q4.y));
                r0.w = uint1(asuint((asfloat(r0.w) + (-0.5))));
                r0.w = uint1(asuint((_M3.x * asfloat(r0.w) + (1.0))));
                r0.w = uint1(asuint(saturate((asfloat(r0.w) * asfloat(r0.y)))));
                r3.xy = uint2(asuint((asfloat(r3.x) * _M0.w)), asuint((asfloat(r3.y) * _M0.w)));
                float4 q5 = S6A(float2(asfloat(r3.x), asfloat(r3.y))); r2.w = uint1(asuint(q5.y));
                r2.w = uint1(asuint((asfloat(r2.w) + (-0.5))));
                r2.w = uint1(asuint((_M3.x * asfloat(r2.w) + (1.0))));
                r2.w = uint1(asuint(saturate((asfloat(r0.y) * asfloat(r2.w)))));
                r2.w = uint1(asuint(((-asfloat(r0.w)) + asfloat(r2.w))));
                r0.z = uint1(asuint((abs(asfloat(r0.z)) * asfloat(r2.w) + asfloat(r0.w))));
                r0.y = uint1(asuint((asfloat(r0.y) * asfloat(r0.z))));
                r3.xyz = uint3(asuint((asfloat(r0.y) * _M3.y)), asuint((asfloat(r0.y) * _M3.z)), asuint((asfloat(r0.y) * _M3.w)));
                r0.z = uint1(asuint((asfloat(r6.x) * asfloat(r5.x) + asfloat(r6.y) * asfloat(r5.y) + asfloat(r6.z) * asfloat(r5.z))));
                r0.z = uint1(asuint(max(asfloat(r0.z), (0.0))));
                r0.z = uint1(asuint(((-asfloat(r0.z)) + (1.0))));
                r0.z = uint1(asuint(max(abs(asfloat(r0.z)), (0.0001))));
                r0.z = uint1(asuint(log2(asfloat(r0.z))));
                r0.z = uint1(asuint((asfloat(r0.z) * _M4.x)));
                r0.z = uint1(asuint(exp2(asfloat(r0.z))));
                r0.z = uint1(asuint((asfloat(r0.z) * (0.96) + (0.04))));
                r5.xyz = uint3(asuint(((-_M3.y) * asfloat(r0.y) + _M4.y)), asuint(((-_M3.z) * asfloat(r0.y) + _M4.z)), asuint(((-_M3.w) * asfloat(r0.y) + _M4.w)));
                r0.yzw = uint3(asuint((asfloat(r0.z) * asfloat(r5.x) + asfloat(r3.x))), asuint((asfloat(r0.z) * asfloat(r5.y) + asfloat(r3.y))), asuint((asfloat(r0.z) * asfloat(r5.z) + asfloat(r3.z))));
                r0.yzw = uint3(asuint((asfloat(r0.y) * v3.x)), asuint((asfloat(r0.z) * v3.x)), asuint((asfloat(r0.w) * v3.x)));
                r0.yzw = uint3(asuint(saturate((asfloat(r0.y) * _M5.x))), asuint(saturate((asfloat(r0.z) * _M5.x))), asuint(saturate((asfloat(r0.w) * _M5.x))));
                r3.xyz = uint3(asuint(((-asfloat(r0.y)) + _M6.x)), asuint(((-asfloat(r0.z)) + _M6.y)), asuint(((-asfloat(r0.w)) + _M6.z)));
                r0.yzw = uint3(asuint((_M5.y * asfloat(r3.x) + asfloat(r0.y))), asuint((_M5.y * asfloat(r3.y) + asfloat(r0.z))), asuint((_M5.y * asfloat(r3.z) + asfloat(r0.w))));
                r2.w = uint1(((0.0) < 0.0 ? 0xffffffffu : 0u));
                if (r2.w != 0u) {
                r2.w = uint1(asuint(float(asuint(0.0))));
                r3.xy = uint2(asuint((v8.x / asfloat(r2.w))), asuint((v8.y / asfloat(r2.w))));
                r3.xy = uint2(uint(max(0.0, asfloat(r3.x))), uint(max(0.0, asfloat(r3.y))));
                r3.zw = uint2((asuint(0.0) + (asuint(-1))), (asuint(0.0) + (asuint(-1))));
                r3.yz = uint2(min(r3.z, r3.x), min(r3.w, r3.y));
                r5.xyz = uint3(asuint((asfloat(r1.x) + (-0.0))), asuint((asfloat(r1.y) + (-0.0))), asuint((asfloat(r1.z) + (-0.0))));
                r2.w = uint1(asuint((asfloat(r5.x) * asfloat(r5.x) + asfloat(r5.y) * asfloat(r5.y) + asfloat(r5.z) * asfloat(r5.z))));
                r2.w = uint1(asuint(rsqrt(asfloat(r2.w))));
                r5.xyz = uint3(asuint((asfloat(r2.w) * asfloat(r5.x))), asuint((asfloat(r2.w) * asfloat(r5.y))), asuint((asfloat(r2.w) * asfloat(r5.z))));
                r3.w = uint1((0u));
                r2.w = uint1(asuint(0.0));
                r4.w = uint1(asuint((asfloat(r5.x) * 0.0 + asfloat(r5.y) * 0.0 + asfloat(r5.z) * 0.0)));
                r5.w = uint1(((0.0001) < asfloat(r4.w) ? 0xffffffffu : 0u));
                r4.w = uint1(asuint(rcp(asfloat(r4.w))));
                r4.w = uint1((r4.w & r5.w));
                r4.w = uint1(asuint((asfloat(r4.w) * 0.0)));
                r5.w = uint1(asuint((asfloat(r5.x) * 0.0 + asfloat(r5.y) * 0.0 + asfloat(r5.z) * 0.0)));
                r6.x = uint1(((0.0) < 0.0 ? 0xffffffffu : 0u));
                r7.xyzw = uint4(asuint(0.0), asuint(0.0), asuint(0.0), asuint(0.0));
                r8.xyzw = uint4(asuint(0.0), asuint(0.0), asuint(0.0), asuint(0.0));
                r9.xyzw = uint4(asuint(0.0), asuint(0.0), asuint(0.0), asuint(0.0));
                r10.w = uint1((asuint(1.0)));
                r6.yzw = uint3((0u), (0u), (0u));
                r11.x = uint1(asuint(0.0));
                r11.y = uint1((asuint(1.0)));
                r3.x = uint1((0u));
                [loop] for (int guard = 0; guard < 256; guard++) {
                r11.z = uint1((r3.x >= r2.w ? 0xffffffffu : 0u));
                if (r11.z != 0u) break;
                r3.x = uint1((r3.x + (1u)));
                r11.z = uint1(asuint(0.0));
                r11.w = uint1((r11.z * (3u)));
                r12.xyzw = uint4(asuint(0.0), asuint(0.0), asuint(0.0), asuint(0.0));
                r11.w = uint1((r11.z * (3u) + (1u)));
                r13.xyz = uint3(asuint(0.0), asuint(0.0), asuint(0.0));
                r11.w = uint1(asuint(((1.0) / asfloat(r12.w))));
                r14.xyz = uint3((r13.x >> ((16u) & 31u)), (r13.y >> ((16u) & 31u)), (r13.z >> ((16u) & 31u)));
                r13.xyz = uint3(asuint(f16tof32(r13.x)), asuint(f16tof32(r13.y)), asuint(f16tof32(r13.z)));
                r14.xyz = uint3(asuint(f16tof32(r14.x)), asuint(f16tof32(r14.y)), asuint(f16tof32(r14.z)));
                r13.w = uint1(r14.x);
                r14.w = uint1(r13.z);
                r15.xyz = uint3(asuint((asfloat(r13.w) * asfloat(r14.z))), asuint((asfloat(r13.y) * asfloat(r14.y))), asuint((asfloat(r13.x) * asfloat(r14.w))));
                r16.xyz = uint3(asuint((asfloat(r13.y) * asfloat(r14.w))), asuint((asfloat(r13.x) * asfloat(r14.z))), asuint((asfloat(r13.w) * asfloat(r14.y))));
                r15.xyz = uint3(asuint((asfloat(r15.x) + (-asfloat(r16.x)))), asuint((asfloat(r15.y) + (-asfloat(r16.y)))), asuint((asfloat(r15.z) + (-asfloat(r16.z)))));
                r13.xyz = uint3(asuint((asfloat(r11.w) * asfloat(r13.x))), asuint((asfloat(r11.w) * asfloat(r13.w))), asuint((asfloat(r11.w) * asfloat(r13.y))));
                r14.xyz = uint3(asuint((asfloat(r11.w) * asfloat(r14.y))), asuint((asfloat(r11.w) * asfloat(r14.w))), asuint((asfloat(r11.w) * asfloat(r14.z))));
                r15.xyz = uint3(asuint((asfloat(r11.w) * asfloat(r15.x))), asuint((asfloat(r11.w) * asfloat(r15.y))), asuint((asfloat(r11.w) * asfloat(r15.z))));
                r16.xyz = uint3(asuint((asfloat(r1.x) + (-asfloat(r12.x)))), asuint((asfloat(r1.y) + (-asfloat(r12.y)))), asuint((asfloat(r1.z) + (-asfloat(r12.z)))));
                r17.xyz = uint3(asuint((asfloat(r13.x) * asfloat(r16.x))), asuint((asfloat(r13.y) * asfloat(r16.x))), asuint((asfloat(r13.z) * asfloat(r16.x))));
                r16.xyw = uint3(asuint((asfloat(r14.x) * asfloat(r16.y))), asuint((asfloat(r14.y) * asfloat(r16.y))), asuint((asfloat(r14.z) * asfloat(r16.y))));
                r16.xyw = uint3(asuint((asfloat(r16.x) + asfloat(r17.x))), asuint((asfloat(r16.y) + asfloat(r17.y))), asuint((asfloat(r16.w) + asfloat(r17.z))));
                r17.xyz = uint3(asuint((asfloat(r15.x) * asfloat(r16.z))), asuint((asfloat(r15.y) * asfloat(r16.z))), asuint((asfloat(r15.z) * asfloat(r16.z))));
                r16.xyz = uint3(asuint((asfloat(r16.x) + asfloat(r17.x))), asuint((asfloat(r16.y) + asfloat(r17.y))), asuint((asfloat(r16.w) + asfloat(r17.z))));
                r12.xyz = uint3(asuint(((-asfloat(r12.x)) + 0.0)), asuint(((-asfloat(r12.y)) + 0.0)), asuint(((-asfloat(r12.z)) + 0.0)));
                r17.xyz = uint3(asuint((asfloat(r13.x) * asfloat(r12.x))), asuint((asfloat(r13.y) * asfloat(r12.x))), asuint((asfloat(r13.z) * asfloat(r12.x))));
                r18.xyz = uint3(asuint((asfloat(r14.x) * asfloat(r12.y))), asuint((asfloat(r14.y) * asfloat(r12.y))), asuint((asfloat(r14.z) * asfloat(r12.y))));
                r17.xyz = uint3(asuint((asfloat(r17.x) + asfloat(r18.x))), asuint((asfloat(r17.y) + asfloat(r18.y))), asuint((asfloat(r17.z) + asfloat(r18.z))));
                r12.xyz = uint3(asuint((asfloat(r15.x) * asfloat(r12.z))), asuint((asfloat(r15.y) * asfloat(r12.z))), asuint((asfloat(r15.z) * asfloat(r12.z))));
                r12.xyz = uint3(asuint((asfloat(r12.x) + asfloat(r17.x))), asuint((asfloat(r12.y) + asfloat(r17.y))), asuint((asfloat(r12.z) + asfloat(r17.z))));
                r13.xyz = uint3(asuint((asfloat(r5.x) * asfloat(r13.x))), asuint((asfloat(r5.x) * asfloat(r13.y))), asuint((asfloat(r5.x) * asfloat(r13.z))));
                r14.xyz = uint3(asuint((asfloat(r5.y) * asfloat(r14.x))), asuint((asfloat(r5.y) * asfloat(r14.y))), asuint((asfloat(r5.y) * asfloat(r14.z))));
                r13.xyz = uint3(asuint((asfloat(r13.x) + asfloat(r14.x))), asuint((asfloat(r13.y) + asfloat(r14.y))), asuint((asfloat(r13.z) + asfloat(r14.z))));
                r14.xyz = uint3(asuint((asfloat(r5.z) * asfloat(r15.x))), asuint((asfloat(r5.z) * asfloat(r15.y))), asuint((asfloat(r5.z) * asfloat(r15.z))));
                r13.xyz = uint3(asuint((asfloat(r13.x) + asfloat(r14.x))), asuint((asfloat(r13.y) + asfloat(r14.y))), asuint((asfloat(r13.z) + asfloat(r14.z))));
                r13.w = uint1(asuint((asfloat(r13.x) * asfloat(r13.x) + asfloat(r13.y) * asfloat(r13.y) + asfloat(r13.z) * asfloat(r13.z))));
                r13.w = uint1(asuint(rsqrt(asfloat(r13.w))));
                r13.xyz = uint3(asuint((asfloat(r13.w) * asfloat(r13.x))), asuint((asfloat(r13.w) * asfloat(r13.y))), asuint((asfloat(r13.w) * asfloat(r13.z))));
                r13.w = uint1(asuint((asfloat(r12.x) * asfloat(r12.x) + asfloat(r12.y) * asfloat(r12.y) + asfloat(r12.z) * asfloat(r12.z))));
                r14.x = uint1(asuint((asfloat(r13.x) * asfloat(r13.x) + asfloat(r13.y) * asfloat(r13.y) + asfloat(r13.z) * asfloat(r13.z))));
                r14.y = uint1(asuint((asfloat(r13.x) * asfloat(r12.x) + asfloat(r13.y) * asfloat(r12.y) + asfloat(r13.z) * asfloat(r12.z))));
                r14.xyw = uint3(asuint((asfloat(r14.x) * (4.0))), asuint((asfloat(r14.y) * (2.0))), asuint((asfloat(r14.x) * (2.0))));
                r13.w = uint1(asuint((asfloat(r13.w) + (-1.0))));
                r14.z = uint1(asuint((asfloat(r14.y) * asfloat(r14.y))));
                r13.w = uint1(asuint((asfloat(r13.w) * asfloat(r14.x))));
                r13.w = uint1(asuint(((-asfloat(r13.w)) + asfloat(r14.z))));
                r14.x = uint1((asfloat(r13.w) >= (0.0) ? 0xffffffffu : 0u));
                r13.w = uint1(asuint(sqrt(asfloat(r13.w))));
                r15.xy = uint2(asuint((asfloat(r13.w) * (-1.0))), asuint((asfloat(r13.w) * (1.0))));
                r14.yz = uint2(asuint(((-asfloat(r14.y)) + asfloat(r15.x))), asuint(((-asfloat(r14.y)) + asfloat(r15.y))));
                r14.yz = uint2(asuint((asfloat(r14.y) / asfloat(r14.w))), asuint((asfloat(r14.z) / asfloat(r14.w))));
                r14.xy = uint2((r14.x != 0u ? r14.y : (asuint(-1.0))), (r14.x != 0u ? r14.z : (asuint(-1.0))));
                r13.w = uint1(asuint((asfloat(r11.w) * 0.0)));
                r14.xy = uint2(asuint(max(asfloat(r14.x), asfloat(r13.w))), asuint(max(asfloat(r14.y), asfloat(r13.w))));
                r15.xyz = uint3(asuint(((-asfloat(r12.x)) + asfloat(r16.x))), asuint(((-asfloat(r12.y)) + asfloat(r16.y))), asuint(((-asfloat(r12.z)) + asfloat(r16.z))));
                r13.w = uint1(asuint((asfloat(r15.x) * asfloat(r15.x) + asfloat(r15.y) * asfloat(r15.y) + asfloat(r15.z) * asfloat(r15.z))));
                r13.w = uint1(asuint(sqrt(asfloat(r13.w))));
                r14.xy = uint2(asuint(min(asfloat(r13.w), asfloat(r14.x))), asuint(min(asfloat(r13.w), asfloat(r14.y))));
                r14.zw = uint2(((0.0) < asfloat(r14.x) ? 0xffffffffu : 0u), ((0.0) < asfloat(r14.y) ? 0xffffffffu : 0u));
                r13.w = uint1((r14.w | r14.z));
                if (r13.w != 0u) {
                r11.w = uint1(asuint((asfloat(r4.w) * asfloat(r11.w))));
                r14.zw = uint2(asuint(max(asfloat(r11.w), asfloat(r14.x))), asuint(max(asfloat(r11.w), asfloat(r14.y))));
                r14.xy = uint2((r11.x != 0u ? r14.z : r14.x), (r11.x != 0u ? r14.w : r14.y));
                r11.w = uint1(asuint(((-asfloat(r14.x)) + asfloat(r14.y))));
                r13.w = uint1(((0.0) < abs(asfloat(r11.w)) ? 0xffffffffu : 0u));
                if (r13.w != 0u) {
                r11.z = uint1((r11.z * (3u) + (2u)));
                r15.xyzw = uint4(asuint(0.0), asuint(0.0), asuint(0.0), asuint(0.0));
                r16.xyzw = uint4((r15.x >> ((17u) & 31u)), (r15.x >> ((6u) & 31u)), (r15.y >> ((17u) & 31u)), (r15.y >> ((6u) & 31u)));
                r16.xyzw = uint4((r16.x & (0x00007ff0u)), (r16.y & (0x00007ff0u)), (r16.z & (0x00007ff0u)), (r16.w & (0x00007ff0u)));
                r14.yz = uint2((((r15.x & ((1u << (10u)) - 1u)) << (5u)) | ((0u) & ~(((1u << (10u)) - 1u) << (5u)))), (((r15.y & ((1u << (10u)) - 1u)) << (5u)) | ((0u) & ~(((1u << (10u)) - 1u) << (5u)))));
                r11.z = uint1(((0u) < r15.y ? 0xffffffffu : 0u));
                r16.xyzw = uint4(asuint(f16tof32(r16.x)), asuint(f16tof32(r16.y)), asuint(f16tof32(r16.z)), asuint(f16tof32(r16.w)));
                r17.xy = uint2(asuint(f16tof32(r14.y)), asuint(f16tof32(r14.z)));
                r17.zw = uint2(r16.z, r16.w);
                r14.yzw = uint3((r11.z & r17.z), (r11.z & r17.w), (r11.z & r17.y));
                r11.z = uint1((r15.z & (255u)));
                r11.z = uint1(asuint(float(r11.z)));
                r18.x = uint1(asuint((asfloat(r11.z) * (0.003921569))));
                r15.xy = uint2(((r15.z >> (8u)) & ((1u << (8u)) - 1u)), ((r15.z >> (16u)) & ((1u << (8u)) - 1u)));
                r15.xy = uint2(asuint(float(r15.x)), asuint(float(r15.y)));
                r18.yz = uint2(asuint((asfloat(r15.x) * (0.003921569))), asuint((asfloat(r15.y) * (0.003921569))));
                r11.z = uint1((r15.z >> ((24u) & 31u)));
                r11.z = uint1(asuint(float(r11.z)));
                r12.xyz = uint3(asuint((asfloat(r13.x) * asfloat(r14.x) + asfloat(r12.x))), asuint((asfloat(r13.y) * asfloat(r14.x) + asfloat(r12.y))), asuint((asfloat(r13.z) * asfloat(r14.x) + asfloat(r12.z))));
                r15.xy = uint2(((0.0) < asfloat(r16.x) ? 0xffffffffu : 0u), ((0.0) < asfloat(r16.y) ? 0xffffffffu : 0u));
                r13.x = uint1(asuint((asfloat(r13.x) * asfloat(r12.x) + asfloat(r13.y) * asfloat(r12.y) + asfloat(r13.z) * asfloat(r12.z))));
                r12.x = uint1(asuint((asfloat(r12.x) * asfloat(r12.x) + asfloat(r12.y) * asfloat(r12.y) + asfloat(r12.z) * asfloat(r12.z))));
                r12.x = uint1(asuint((asfloat(r12.x) + (-1.0))));
                r12.y = uint1(asuint((asfloat(r13.x) * asfloat(r13.x) + (-asfloat(r12.x)))));
                r13.y = uint1((asfloat(r12.y) >= (0.0) ? 0xffffffffu : 0u));
                r12.y = uint1(asuint(sqrt(asfloat(r12.y))));
                r13.w = uint1(asuint(((-asfloat(r12.y)) + (-asfloat(r13.x)))));
                r12.y = uint1(asuint((asfloat(r12.y) + (-asfloat(r13.x)))));
                r13.w = uint1(asuint(max(asfloat(r13.w), (0.0))));
                r12.y = uint1(asuint(max(asfloat(r12.y), (0.0))));
                r12.y = uint1(asuint(min(abs(asfloat(r11.w)), asfloat(r12.y))));
                r14.x = uint1(asuint((asfloat(r13.w) * asfloat(r13.w))));
                r15.z = uint1(asuint((asfloat(r12.y) * asfloat(r12.y))));
                r16.z = uint1(asuint((asfloat(r13.x) * asfloat(r14.x))));
                r16.z = uint1(asuint((asfloat(r12.x) * asfloat(r13.w) + asfloat(r16.z))));
                r13.w = uint1(asuint((asfloat(r13.w) * asfloat(r14.x))));
                r13.w = uint1(asuint((asfloat(r13.w) * (0.33333334) + asfloat(r16.z))));
                r13.x = uint1(asuint((asfloat(r13.x) * asfloat(r15.z))));
                r12.x = uint1(asuint((asfloat(r12.x) * asfloat(r12.y) + asfloat(r13.x))));
                r12.y = uint1(asuint((asfloat(r12.y) * asfloat(r15.z))));
                r12.x = uint1(asuint((asfloat(r12.y) * (0.33333334) + asfloat(r12.x))));
                r12.x = uint1(asuint((asfloat(r13.w) + (-asfloat(r12.x)))));
                r12.x = uint1(asuint((asfloat(r12.x) * asfloat(r16.x))));
                r12.x = uint1(asuint((asfloat(r12.x) * (0.75))));
                r12.x = uint1(asuint(max(asfloat(r12.x), (0.0))));
                r12.x = uint1((r12.x & r13.y));
                r12.x = uint1((r12.x & r15.x));
                r12.y = uint1(asuint(((-asfloat(r15.w)) + asfloat(r12.z))));
                r12.z = uint1((asfloat(r13.z) >= (0.0) ? 0xffffffffu : 0u));
                r13.x = uint1((abs(asfloat(r13.z)) < (0.0001) ? 0xffffffffu : 0u));
                r12.z = uint1((r12.z != 0u ? (asuint(0.0001)) : (asuint(-0.0001))));
                r12.z = uint1((r13.x != 0u ? r12.z : r13.z));
                r12.y = uint1(asuint((asfloat(r17.x) * asfloat(r12.y))));
                r11.w = uint1(asuint((abs(asfloat(r11.w)) * asfloat(r12.z))));
                r12.y = uint1(asuint(max(asfloat(r12.y), (-80.0))));
                r12.z = uint1(asuint((asfloat(r12.z) * asfloat(r17.x))));
                r12.z = uint1(asuint((asfloat(r16.y) / asfloat(r12.z))));
                r13.x = uint1(asuint((asfloat(r12.y) * (-1.442695))));
                r13.x = uint1(asuint(exp2(asfloat(r13.x))));
                r11.w = uint1(asuint((asfloat(r11.w) * asfloat(r17.x) + asfloat(r12.y))));
                r11.zw = uint2(asuint((asfloat(r11.z) * (0.003921569))), asuint((asfloat(r11.w) * (-1.442695))));
                r11.w = uint1(asuint(exp2(asfloat(r11.w))));
                r11.w = uint1(asuint(((-asfloat(r11.w)) + asfloat(r13.x))));
                r11.w = uint1(asuint((asfloat(r11.w) * asfloat(r12.z))));
                r11.w = uint1((r11.w & r15.y));
                r12.x = uint1(asuint((asfloat(r12.x) * (-1.442695))));
                r12.x = uint1(asuint(exp2(asfloat(r12.x))));
                r11.w = uint1(asuint((asfloat(r11.w) * (-1.442695))));
                r11.w = uint1(asuint(exp2(asfloat(r11.w))));
                r12.x = uint1(asuint(((-asfloat(r12.x)) + (1.0))));
                r11.w = uint1(asuint(((-asfloat(r11.w)) + (1.0))));
                r11.w = uint1(asuint(((-asfloat(r12.x)) * asfloat(r11.w) + (1.0))));
                r11.w = uint1(asuint(log2(asfloat(r11.w))));
                r11.w = uint1(asuint((asfloat(r11.w) * (0.6931472))));
                r11.w = uint1(asuint((asfloat(r12.w) * asfloat(r11.w))));
                r11.w = uint1(asuint((asfloat(r11.w) * (0.01442695))));
                r11.w = uint1(asuint(exp2(asfloat(r11.w))));
                r11.w = uint1(asuint(((-asfloat(r11.w)) + (1.0))));
                r12.x = uint1(asuint(((-asfloat(r11.z)) * asfloat(r11.z) + (1.0))));
                r12.y = uint1(asuint((asfloat(r11.z) * asfloat(r11.z) + (1.0))));
                r12.z = uint1(asuint(((-asfloat(r11.z)) * (2.0))));
                r12.y = uint1(asuint((asfloat(r12.z) * asfloat(r5.w) + asfloat(r12.y))));
                r12.z = uint1(asuint((asfloat(r12.y) * (12.566371))));
                r12.y = uint1(asuint(sqrt(asfloat(r12.y))));
                r12.y = uint1(asuint((asfloat(r12.y) * asfloat(r12.z))));
                r12.x = uint1(asuint((asfloat(r12.x) / asfloat(r12.y))));
                r12.xyz = uint3(asuint((asfloat(r12.x) * 0.0)), asuint((asfloat(r12.x) * 0.0)), asuint((asfloat(r12.x) * 0.0)));
                r10.xyz = uint3(asuint((asfloat(r5.x) * (-asfloat(r11.z)))), asuint((asfloat(r5.y) * (-asfloat(r11.z)))), asuint((asfloat(r5.z) * (-asfloat(r11.z)))));
                r13.x = uint1(asuint((asfloat(r7.x) * asfloat(r10.x) + asfloat(r7.y) * asfloat(r10.y) + asfloat(r7.z) * asfloat(r10.z) + asfloat(r7.w) * asfloat(r10.w))));
                r13.y = uint1(asuint((asfloat(r8.x) * asfloat(r10.x) + asfloat(r8.y) * asfloat(r10.y) + asfloat(r8.z) * asfloat(r10.z) + asfloat(r8.w) * asfloat(r10.w))));
                r13.z = uint1(asuint((asfloat(r9.x) * asfloat(r10.x) + asfloat(r9.y) * asfloat(r10.y) + asfloat(r9.z) * asfloat(r10.z) + asfloat(r9.w) * asfloat(r10.w))));
                r10.xyz = uint3(asuint(max(asfloat(r13.x), (0.0))), asuint(max(asfloat(r13.y), (0.0))), asuint(max(asfloat(r13.z), (0.0))));
                r10.xyz = uint3(asuint((asfloat(r10.x) * 0.0)), asuint((asfloat(r10.y) * 0.0)), asuint((asfloat(r10.z) * 0.0)));
                r10.xyz = uint3(asuint((0.0 * asfloat(r10.x) + asfloat(r12.x))), asuint((0.0 * asfloat(r10.y) + asfloat(r12.y))), asuint((0.0 * asfloat(r10.z) + asfloat(r12.z))));
                r10.xyz = uint3((r6.x != 0u ? r10.x : r12.x), (r6.x != 0u ? r10.y : r12.y), (r6.x != 0u ? r10.z : r12.z));
                r10.xyz = uint3(asuint((asfloat(r10.x) * asfloat(r18.x) + asfloat(r14.y))), asuint((asfloat(r10.y) * asfloat(r18.y) + asfloat(r14.z))), asuint((asfloat(r10.z) * asfloat(r18.z) + asfloat(r14.w))));
                r10.xyz = uint3(asuint((asfloat(r11.w) * asfloat(r10.x))), asuint((asfloat(r11.w) * asfloat(r10.y))), asuint((asfloat(r11.w) * asfloat(r10.z))));
                r11.z = uint1(asuint(((-asfloat(r11.w)) + (1.0))));
                } else {
                r10.xyz = uint3((0u), (0u), (0u));
                r11.z = uint1((asuint(1.0)));
                }
                } else {
                r10.xyz = uint3((0u), (0u), (0u));
                r11.z = uint1((asuint(1.0)));
                }
                r6.yzw = uint3(asuint((asfloat(r6.y) * asfloat(r11.z) + asfloat(r10.x))), asuint((asfloat(r6.z) * asfloat(r11.z) + asfloat(r10.y))), asuint((asfloat(r6.w) * asfloat(r11.z) + asfloat(r10.z))));
                r11.y = uint1(asuint((asfloat(r11.z) * asfloat(r11.y))));
                }
                r1.w = uint1((0.0 == (0.0) ? 0xffffffffu : 0u));
                r2.w = uint1((asuint(0.0) & (32u)));
                r2.w = uint1(((0u) >= r2.w ? 0xffffffffu : 0u));
                r1.w = uint1((r1.w & r2.w));
                if (r1.w == 0u) {
                r1.w = uint1(asuint((asfloat(r11.y) * v6.w)));
                r3.xyz = uint3(asuint((v6.x * asfloat(r11.y) + asfloat(r6.y))), asuint((v6.y * asfloat(r11.y) + asfloat(r6.z))), asuint((v6.z * asfloat(r11.y) + asfloat(r6.w))));
                r5.xyz = uint3(asuint((asfloat(r4.x) + (-0.0))), asuint((asfloat(r4.y) + (-0.0))), asuint((asfloat(r4.z) + (-0.0))));
                r6.xyz = uint3(asuint(((-asfloat(r4.x)) + asfloat(r5.x))), asuint(((-asfloat(r4.y)) + asfloat(r5.y))), asuint(((-asfloat(r4.z)) + asfloat(r5.z))));
                r7.xyz = uint3(asuint((asfloat(r5.x) + (-asfloat(r6.x)))), asuint((asfloat(r5.y) + (-asfloat(r6.y)))), asuint((asfloat(r5.z) + (-asfloat(r6.z)))));
                r7.xyz = uint3(asuint((asfloat(r4.x) + (-asfloat(r7.x)))), asuint((asfloat(r4.y) + (-asfloat(r7.y)))), asuint((asfloat(r4.z) + (-asfloat(r7.z)))));
                r6.xyz = uint3(asuint(((-asfloat(r6.x)) + (-0.0))), asuint(((-asfloat(r6.y)) + (-0.0))), asuint(((-asfloat(r6.z)) + (-0.0))));
                r6.xyz = uint3(asuint((asfloat(r6.x) + asfloat(r7.x))), asuint((asfloat(r6.y) + asfloat(r7.y))), asuint((asfloat(r6.z) + asfloat(r7.z))));
                r6.xyz = uint3(asuint((asfloat(r2.x) + asfloat(r6.x))), asuint((asfloat(r2.y) + asfloat(r6.y))), asuint((asfloat(r2.z) + asfloat(r6.z))));
                r5.xyz = uint3(asuint((asfloat(r5.x) + asfloat(r6.x))), asuint((asfloat(r5.y) + asfloat(r6.y))), asuint((asfloat(r5.z) + asfloat(r6.z))));
                r6.xyz = uint3(asuint((asfloat(r5.y) * 0.0)), asuint((asfloat(r5.y) * 0.0)), asuint((asfloat(r5.y) * 0.0)));
                r5.xyw = uint3(asuint((asfloat(r5.x) * 0.0 + asfloat(r6.x))), asuint((asfloat(r5.x) * 0.0 + asfloat(r6.y))), asuint((asfloat(r5.x) * 0.0 + asfloat(r6.z))));
                r5.xyz = uint3(asuint((asfloat(r5.z) * 0.0 + asfloat(r5.x))), asuint((asfloat(r5.z) * 0.0 + asfloat(r5.y))), asuint((asfloat(r5.z) * 0.0 + asfloat(r5.w))));
                r5.xyz = uint3(asuint((asfloat(r5.x) + 0.0)), asuint((asfloat(r5.y) + 0.0)), asuint((asfloat(r5.z) + 0.0)));
                r5.xy = uint2(asuint((asfloat(r5.x) / asfloat(r5.z))), asuint((asfloat(r5.y) / asfloat(r5.z))));
                r5.xy = uint2(asuint((asfloat(r5.x) * (0.5) + (0.5))), asuint((asfloat(r5.y) * (-0.5) + (0.5))));
                r0.x = uint1(asuint((asfloat(r5.z) * 0.0 + 0.0)));
                r0.x = uint1(asuint(log2(asfloat(r0.x))));
                r0.x = uint1(asuint((asfloat(r0.x) * 0.0)));
                r0.x = uint1(asuint((asfloat(r0.x) * 0.0)));
                r5.xy = uint2(asuint((asfloat(r5.x) * 0.0)), asuint((asfloat(r5.y) * 0.0)));
                r5.xy = uint2(asuint(min(asfloat(r5.x), 0.0)), asuint(min(asfloat(r5.y), 0.0)));
                r5.z = uint1(asuint(min(asfloat(r0.x), (1.0))));
                if (asuint(v4.x) == 0u) {
                r6.xyzw = uint4(asuint(0.0), asuint(0.0), asuint(0.0), asuint(0.0));
                r0.x = uint1(asuint(0.0));
                } else {
                r6.xyzw = uint4(asuint(0.0), asuint(0.0), asuint(0.0), asuint(0.0));
                r0.x = uint1(asuint(0.0));
                }
                r6.xyz = uint3(asuint((asfloat(r6.x) * 0.0)), asuint((asfloat(r6.y) * 0.0)), asuint((asfloat(r6.z) * 0.0)));
                r0.x = uint1(asuint(((-asfloat(r0.x)) + v8.w)));
                r0.x = uint1(asuint(saturate((asfloat(r0.x) * (100000000.0)))));
                r5.xyzw = uint4(asuint((asfloat(r6.x) + (-0.0))), asuint((asfloat(r6.y) + (-0.0))), asuint((asfloat(r6.z) + (-0.0))), asuint((asfloat(r6.w) + (-1.0))));
                r5.xyzw = uint4(asuint((asfloat(r0.x) * asfloat(r5.x) + (0.0))), asuint((asfloat(r0.x) * asfloat(r5.y) + (0.0))), asuint((asfloat(r0.x) * asfloat(r5.z) + (0.0))), asuint((asfloat(r0.x) * asfloat(r5.w) + (1.0))));
                r3.xyz = uint3(asuint((asfloat(r3.x) * asfloat(r5.w) + asfloat(r5.x))), asuint((asfloat(r3.y) * asfloat(r5.w) + asfloat(r5.y))), asuint((asfloat(r3.z) * asfloat(r5.w) + asfloat(r5.z))));
                r0.x = uint1(asuint((asfloat(r1.w) * asfloat(r5.w))));
                } else {
                r3.xyz = uint3((0u), (0u), (0u));
                r0.x = uint1((asuint(1.0)));
                }
                } else {
                r3.xyz = uint3(asuint(v6.x), asuint(v6.y), asuint(v6.z));
                r0.x = uint1(asuint(v6.w));
                }
                r0.yzw = uint3(asuint(max(asfloat(r0.y), (0.0))), asuint(max(asfloat(r0.z), (0.0))), asuint(max(asfloat(r0.w), (0.0))));
                r1.w = uint1(((0.0) < 0.0 ? 0xffffffffu : 0u));
                if (r1.w != 0u) {
                r5.xyz = uint3(asuint((0.0 * (2097152.0))), asuint((0.0 * (2097152.0))), asuint((0.0 * (2097152.0))));
                r6.xyz = uint3(asuint((asfloat(r5.x) + 0.0)), asuint((asfloat(r5.y) + 0.0)), asuint((asfloat(r5.z) + 0.0)));
                r5.xyz = uint3(asuint(((-asfloat(r5.x)) + asfloat(r6.x))), asuint(((-asfloat(r5.y)) + asfloat(r6.y))), asuint(((-asfloat(r5.z)) + asfloat(r6.z))));
                r5.xyz = uint3(asuint(((-asfloat(r5.x)) + 0.0)), asuint(((-asfloat(r5.y)) + 0.0)), asuint(((-asfloat(r5.z)) + 0.0)));
                r6.xyz = uint3(asuint((asfloat(r4.x) + (-asfloat(r6.x)))), asuint((asfloat(r4.y) + (-asfloat(r6.y)))), asuint((asfloat(r4.z) + (-asfloat(r6.z)))));
                r5.xyz = uint3(asuint((asfloat(r2.x) + (-asfloat(r5.x)))), asuint((asfloat(r2.y) + (-asfloat(r5.y)))), asuint((asfloat(r2.z) + (-asfloat(r5.z)))));
                r5.xyz = uint3(asuint((asfloat(r5.x) + asfloat(r6.x))), asuint((asfloat(r5.y) + asfloat(r6.y))), asuint((asfloat(r5.z) + asfloat(r6.z))));
                r6.x = uint1(asuint((0.0 + (1.0))));
                r6.y = uint1(asuint((0.0 + (1.0))));
                r6.z = uint1(asuint((0.0 + (1.0))));
                r5.xyz = uint3((asfloat(r6.x) < abs(asfloat(r5.x)) ? 0xffffffffu : 0u), (asfloat(r6.y) < abs(asfloat(r5.y)) ? 0xffffffffu : 0u), (asfloat(r6.z) < abs(asfloat(r5.z)) ? 0xffffffffu : 0u));
                r1.w = uint1((r5.y | r5.x));
                r1.w = uint1((r5.z | r1.w));
                if (r1.w != 0u) {
                r4.xyz = uint3(asuint((asfloat(r4.x) * (0.000015258789))), asuint((asfloat(r4.y) * (0.000015258789))), asuint((asfloat(r4.z) * (0.000015258789))));
                r2.xyz = uint3(asuint((asfloat(r2.x) * (0.000015258789))), asuint((asfloat(r2.y) * (0.000015258789))), asuint((asfloat(r2.z) * (0.000015258789))));
                r4.xyz = uint3(asuint(frac(asfloat(r4.x))), asuint(frac(asfloat(r4.y))), asuint(frac(asfloat(r4.z))));
                r2.xyz = uint3(asuint(frac(asfloat(r2.x))), asuint(frac(asfloat(r2.y))), asuint(frac(asfloat(r2.z))));
                r2.xyz = uint3(asuint((asfloat(r2.x) + asfloat(r4.x))), asuint((asfloat(r2.y) + asfloat(r4.y))), asuint((asfloat(r2.z) + asfloat(r4.z))));
                r2.xyz = uint3(asuint(frac(asfloat(r2.x))), asuint(frac(asfloat(r2.y))), asuint(frac(asfloat(r2.z))));
                r2.xyz = uint3(asuint((asfloat(r2.x) * (65536.0))), asuint((asfloat(r2.y) * (65536.0))), asuint((asfloat(r2.z) * (65536.0))));
                r1.w = uint1(asuint((asfloat(r2.x) * (0.001154) + asfloat(r2.y) * (0.001154) + asfloat(r2.z) * (0.001154))));
                r1.w = uint1(asuint(frac(asfloat(r1.w))));
                r1.w = uint1(((0.5) < asfloat(r1.w) ? 0xffffffffu : 0u));
                r0.yzw = uint3((r1.w != 0u ? (0u) : (asuint(1.0))), (r1.w != 0u ? (asuint(1.0)) : (asuint(1.0))), (r1.w != 0u ? (asuint(1.0)) : (0u)));
                } else {
                r1.w = uint1(((0.0) < 0.0 ? 0xffffffffu : 0u));
                r1.xyz = uint3(asuint((asfloat(r1.x) + (-v7.x))), asuint((asfloat(r1.y) + (-v7.y))), asuint((asfloat(r1.z) + (-v7.z))));
                r1.y = uint1(asuint(max(abs(asfloat(r1.z)), abs(asfloat(r1.y)))));
                r1.x = uint1(asuint(max(asfloat(r1.y), abs(asfloat(r1.x)))));
                r1.x = uint1(asuint((asfloat(r1.x) + (-0.0))));
                r1.x = uint1(asuint((abs(asfloat(r1.x)) * (20.0))));
                r1.x = uint1(asuint(min(asfloat(r1.x), (1.0))));
                r1.x = uint1(asuint(((-asfloat(r1.x)) + (1.0))));
                r1.xyz = uint3(asuint((asfloat(r1.x) * (1.0))), asuint((asfloat(r1.x) * (0.0))), asuint((asfloat(r1.x) * (1.0))));
                r0.yzw = uint3((r1.w != 0u ? r1.x : r0.y), (r1.w != 0u ? r1.y : r0.z), (r1.w != 0u ? r1.z : r0.w));
                }
                }
                r0.xyz = uint3(asuint((asfloat(r0.y) * asfloat(r0.x) + asfloat(r3.x))), asuint((asfloat(r0.z) * asfloat(r0.x) + asfloat(r3.y))), asuint((asfloat(r0.w) * asfloat(r0.x) + asfloat(r3.z))));
                r0.xyz = uint3(asuint((asfloat(r0.x) * 1.0)), asuint((asfloat(r0.y) * 1.0)), asuint((asfloat(r0.z) * 1.0)));
                o0.w = float1(asfloat((0u)));
                o0.xyz = float3(min(asfloat(r0.x), 65504.0), min(asfloat(r0.y), 65504.0), min(asfloat(r0.z), 65504.0));
                return Done(i, o0);
            }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Cull [_Cull] ZWrite On Blend One Zero
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } Cull [_Cull] ColorMask R
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment z
            #pragma multi_compile_instancing
            float4 z(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target { f(i, face); return i.cs.z; }
            ENDHLSL
        }
    }
}
