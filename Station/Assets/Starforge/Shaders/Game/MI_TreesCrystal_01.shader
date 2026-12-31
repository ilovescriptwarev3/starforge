// MI_TreesCrystal_01: the game's own compiled shader, translated instruction by instruction by tools/gamemat.py. Do not edit; run that instead.
Shader "Station/Game/MI_TreesCrystal_01"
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
        _M8("Value 8", Vector) = (0,0,0,0)
        _M9("Value 9", Vector) = (0,0,0,0)
        _M10("Value 10", Vector) = (0,0,0,0)
        _M11("Value 11", Vector) = (0,0,0,0)
        [NoScaleOffset] _S15("Picture 15", 2D) = "black" {}
        [NoScaleOffset] _S16("Picture 16", 2D) = "black" {}
        [NoScaleOffset] _S17("Picture 17", 2D) = "black" {}
        [NoScaleOffset] _S18("Picture 18", Cube) = "black" {}
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        HLSLINCLUDE
        #pragma target 4.5
        #include "../GameCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _M0; float4 _M1; float4 _M2; float4 _M3; float4 _M4; float4 _M5; float4 _M6; float4 _M7; float4 _M8; float4 _M9; float4 _M10; float4 _M11; float _Cull;
        CBUFFER_END
        TEXTURE2D(_S15); SAMPLER(sampler_S15); float4 S15A(float2 u) { return SAMPLE_TEXTURE2D(_S15, sampler_S15, float2(u.x, 1 - u.y)); } float4 S15(float2 u, float l) { return SAMPLE_TEXTURE2D_LOD(_S15, sampler_S15, float2(u.x, 1 - u.y), l); } float4 S15G(float2 u, float2 a, float2 b) { return SAMPLE_TEXTURE2D_GRAD(_S15, sampler_S15, float2(u.x, 1 - u.y), a * float2(1, -1), b * float2(1, -1)); }
        TEXTURE2D(_S16); SAMPLER(sampler_S16); float4 S16A(float2 u) { return SAMPLE_TEXTURE2D(_S16, sampler_S16, float2(u.x, 1 - u.y)); } float4 S16(float2 u, float l) { return SAMPLE_TEXTURE2D_LOD(_S16, sampler_S16, float2(u.x, 1 - u.y), l); } float4 S16G(float2 u, float2 a, float2 b) { return SAMPLE_TEXTURE2D_GRAD(_S16, sampler_S16, float2(u.x, 1 - u.y), a * float2(1, -1), b * float2(1, -1)); }
        TEXTURE2D(_S17); SAMPLER(sampler_S17); float4 S17A(float2 u) { return SAMPLE_TEXTURE2D(_S17, sampler_S17, float2(u.x, 1 - u.y)); } float4 S17(float2 u, float l) { return SAMPLE_TEXTURE2D_LOD(_S17, sampler_S17, float2(u.x, 1 - u.y), l); } float4 S17G(float2 u, float2 a, float2 b) { return SAMPLE_TEXTURE2D_GRAD(_S17, sampler_S17, float2(u.x, 1 - u.y), a * float2(1, -1), b * float2(1, -1)); }
        TEXTURECUBE(_S18); SAMPLER(sampler_S18); float4 S18A(float3 u) { return SAMPLE_TEXTURECUBE(_S18, sampler_S18, u); }
        void GameUV(float3 P, float4 NM, float4 TG, float4 UA, float4 UB, float3 Cam, float T, inout V z)
        {
             uint4 r0 = 0; uint4 r1 = 0; uint4 r2 = 0; uint4 r3 = 0; float4 o2 = 0; float4 o3 = 0;
            r3.xyzw = uint4(asuint((UA.x * _M0.x)), asuint((UA.y * _M0.x)), asuint((UA.x * _M0.y)), asuint((UA.y * _M0.y)));
            r3.xy = uint2(asuint((asfloat(r3.x) * (20.0))), asuint((asfloat(r3.y) * (20.0))));
            r1.w = uint1(asuint(((-Axis(0).x) * (-Axis(0).x) + (-Axis(0).y) * (-Axis(0).y) + (-Axis(0).z) * (-Axis(0).z))));
            r1.w = uint1(asuint(sqrt(asfloat(r1.w))));
            o2.z = float1((asfloat(r1.w) * asfloat(r3.x)));
            r2.w = uint1(asuint(((-Axis(1).x) * (-Axis(1).x) + (-Axis(1).y) * (-Axis(1).y) + (-Axis(1).z) * (-Axis(1).z))));
            r2.w = uint1(asuint(sqrt(asfloat(r2.w))));
            o2.w = float1((asfloat(r2.w) * asfloat(r3.y)));
            r1.w = uint1(asuint((asfloat(r1.w) * asfloat(r3.z))));
            o3.z = float1((asfloat(r1.w) * (-80.0)));
            r1.w = uint1(asuint((asfloat(r2.w) * asfloat(r3.w))));
            o3.w = float1((asfloat(r1.w) * (-80.0)));
            o2.xy = float2(asfloat(asuint(UA.x)), asfloat(asuint(UA.y)));
            o3.xy = float2(asfloat(asuint(UB.x)), asfloat(asuint(UB.y)));
            z.u0 = o2; z.u1 = o3;
        }
        #include "../GameVertex.hlsl"
        #include "../GameLit.hlsl"
        float4 f(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float T = _Time.y; float3 Cam = UE(GetCameraPositionWS()); float Dist = i.cs.w * 100, W_ = 0; Screen = i.cs.xy / _ScaledScreenParams.xy; uint Face = IS_FRONT_VFACE(face, 0xffffffffu, 0u); float3 Sun = UEn(_MainLightPosition.xyz), Fwd = UEn(-UNITY_MATRIX_V[2].xyz); const float4 DepthZ = float4(0, 0, 1, 0); 
                float4 v0 = float4(i.tg, 0); float4 v1 = float4(i.nm.xyz, i.nm.w); float4 v2 = i.u0; float4 v3 = i.u1; float4 v4 = (float4)0; float4 v5 = float4(0, 0, 0, 1); float4 v6 = float4(i.ws - Cam, 0); float4 v7 = float4(i.cs.xy, i.cs.z, Dist); float4 v99 = float4(i.ws - Cam, 1), o0 = 0; uint4 r0 = 0; uint4 r1 = 0; uint4 r2 = 0; uint4 r3 = 0; uint4 r4 = 0; uint4 r5 = 0; uint4 r6 = 0; uint4 r7 = 0; uint4 r8 = 0; uint4 r9 = 0; uint4 r10 = 0; uint4 r11 = 0; uint4 r12 = 0; uint4 r13 = 0; uint4 r14 = 0;
                r0.x = uint1((asuint(v4.x) << ((2u) & 31u)));
                r0.yzw = uint3(asuint((v0.z * v1.y)), asuint((v0.x * v1.z)), asuint((v0.y * v1.x)));
                r1.xyz = uint3(asuint((v0.y * v1.z)), asuint((v0.z * v1.x)), asuint((v0.x * v1.y)));
                r0.yzw = uint3(asuint((asfloat(r0.y) + (-asfloat(r1.x)))), asuint((asfloat(r0.z) + (-asfloat(r1.y)))), asuint((asfloat(r0.w) + (-asfloat(r1.z)))));
                r0.yzw = uint3(asuint((asfloat(r0.y) * v1.w)), asuint((asfloat(r0.z) * v1.w)), asuint((asfloat(r0.w) * v1.w)));
                r1.x = uint1(asuint(v4.x));
                r1.yz = uint2(asuint((v7.x + (-0.0))), asuint((v7.y + (-0.0))));
                r2.xy = uint2(asuint((asfloat(r1.y) * (1.0/_ScreenParams.x))), asuint((asfloat(r1.z) * (1.0/_ScreenParams.y))));
                r2.xy = uint2(asuint((asfloat(r2.x) + (-0.5))), asuint((asfloat(r2.y) + (-0.5))));
                r2.xy = uint2(asuint((asfloat(r2.x) * (2.0))), asuint((asfloat(r2.y) * (-2.0))));
                r2.z = uint1((asuint(1.0)));
                r2.xyw = uint3(asuint((asfloat(r2.x) * v7.w)), asuint((asfloat(r2.y) * v7.w)), asuint((asfloat(r2.z) * v7.w)));
                r3.xyzw = uint4(asuint((v99.x * 1.0)), asuint((v99.x * 0.0)), asuint((v99.x * 0.0)), asuint((v99.x * 0.0)));
                r4.xyzw = uint4(asuint((v99.y * 0.0)), asuint((v99.y * 1.0)), asuint((v99.y * 0.0)), asuint((v99.y * 0.0)));
                r3.xyzw = uint4(asuint((asfloat(r3.x) + asfloat(r4.x))), asuint((asfloat(r3.y) + asfloat(r4.y))), asuint((asfloat(r3.z) + asfloat(r4.z))), asuint((asfloat(r3.w) + asfloat(r4.w))));
                r4.xyzw = uint4(asuint((v99.z * 0.0)), asuint((v99.z * 0.0)), asuint((v99.z * 1.0)), asuint((v99.z * 0.0)));
                r3.xyzw = uint4(asuint((asfloat(r3.x) + asfloat(r4.x))), asuint((asfloat(r3.y) + asfloat(r4.y))), asuint((asfloat(r3.z) + asfloat(r4.z))), asuint((asfloat(r3.w) + asfloat(r4.w))));
                r3.xyzw = uint4(asuint((asfloat(r3.x) + 0.0)), asuint((asfloat(r3.y) + 0.0)), asuint((asfloat(r3.z) + 0.0)), asuint((asfloat(r3.w) + 1.0)));
                r3.xyz = uint3(asuint((asfloat(r3.x) / asfloat(r3.w))), asuint((asfloat(r3.y) / asfloat(r3.w))), asuint((asfloat(r3.z) / asfloat(r3.w))));
                r4.xyz = uint3(asuint((asfloat(r3.x) + (-(-Cam.x)))), asuint((asfloat(r3.y) + (-(-Cam.y)))), asuint((asfloat(r3.z) + (-(-Cam.z)))));
                r5.xyz = uint3(asuint((v6.x + (-(-Cam.x)))), asuint((v6.y + (-(-Cam.y)))), asuint((v6.z + (-(-Cam.z)))));
                r1.w = uint1((asuint(v4.y) * (43u)));
                r6.xyz = uint3((asuint(v4.y) * (43u) + (2u)), (asuint(v4.y) * (43u) + (3u)), (asuint(v4.y) * (43u) + (4u)));
                float4 q0 = Obj(r6.x); r7.xy = uint2(asuint(q0.x), asuint(q0.y));
                float4 q1 = Obj(r6.y); r8.xy = uint2(asuint(q1.x), asuint(q1.y));
                float4 q2 = Obj(r6.z); r6.xy = uint2(asuint(q2.x), asuint(q2.y));
                r9.xyz = uint3(asuint((0.0 * (2097152.0) + asfloat(r4.x))), asuint((0.0 * (2097152.0) + asfloat(r4.y))), asuint((0.0 * (2097152.0) + asfloat(r4.z))));
                r10.xyz = uint3(asuint(((-0.0) * (2097152.0) + asfloat(r9.x))), asuint(((-0.0) * (2097152.0) + asfloat(r9.y))), asuint(((-0.0) * (2097152.0) + asfloat(r9.z))));
                r10.xyz = uint3(asuint((asfloat(r4.x) + (-asfloat(r10.x)))), asuint((asfloat(r4.y) + (-asfloat(r10.y)))), asuint((asfloat(r4.z) + (-asfloat(r10.z)))));
                r3.w = uint1((0.0 >= (1.0) ? 0xffffffffu : 0u));
                r4.w = uint1(asuint(((-asfloat(r3.x)) * (-asfloat(r3.x)) + (-asfloat(r3.y)) * (-asfloat(r3.y)) + (-asfloat(r3.z)) * (-asfloat(r3.z)))));
                r4.w = uint1(asuint(rsqrt(asfloat(r4.w))));
                r11.xyz = uint3(asuint(((-asfloat(r3.x)) * asfloat(r4.w))), asuint(((-asfloat(r3.y)) * asfloat(r4.w))), asuint(((-asfloat(r3.z)) * asfloat(r4.w))));
                r11.xyz = uint3(asuint((r3.w != 0u ? (-Fwd.x) : asfloat(r11.x))), asuint((r3.w != 0u ? (-Fwd.y) : asfloat(r11.y))), asuint((r3.w != 0u ? (-Fwd.z) : asfloat(r11.z))));
                r12.xyz = uint3(asuint(((0.0) * 1.0 + 0.0)), asuint(((0.0) * 1.0 + 0.0)), asuint(((1.0) * 1.0 + 0.0)));
                r3.w = uint1(asuint((asfloat(r12.x) * asfloat(r12.x) + asfloat(r12.y) * asfloat(r12.y) + asfloat(r12.z) * asfloat(r12.z))));
                r3.w = uint1(asuint(rsqrt(asfloat(r3.w))));
                r12.xyz = uint3(asuint((asfloat(r3.w) * asfloat(r12.x))), asuint((asfloat(r3.w) * asfloat(r12.y))), asuint((asfloat(r3.w) * asfloat(r12.z))));
                r13.xyz = uint3(asuint((asfloat(r0.y) * asfloat(r12.y))), asuint((asfloat(r0.z) * asfloat(r12.y))), asuint((asfloat(r0.w) * asfloat(r12.y))));
                r12.xyw = uint3(asuint((asfloat(r12.x) * v0.x + asfloat(r13.x))), asuint((asfloat(r12.x) * v0.y + asfloat(r13.y))), asuint((asfloat(r12.x) * v0.z + asfloat(r13.z))));
                r12.xyz = uint3(asuint((asfloat(r12.z) * v1.x + asfloat(r12.x))), asuint((asfloat(r12.z) * v1.y + asfloat(r12.y))), asuint((asfloat(r12.z) * v1.z + asfloat(r12.w))));
                r3.w = uint1(asuint((asfloat(r12.x) * asfloat(r12.x) + asfloat(r12.y) * asfloat(r12.y) + asfloat(r12.z) * asfloat(r12.z))));
                r3.w = uint1(asuint(rsqrt(asfloat(r3.w))));
                r12.xyz = uint3(asuint((asfloat(r3.w) * asfloat(r12.x))), asuint((asfloat(r3.w) * asfloat(r12.y))), asuint((asfloat(r3.w) * asfloat(r12.z))));
                r3.w = uint1(asuint((asfloat(r12.x) * asfloat(r11.x) + asfloat(r12.y) * asfloat(r11.y) + asfloat(r12.z) * asfloat(r11.z))));
                r13.xyz = uint3(asuint((asfloat(r3.w) * asfloat(r12.x))), asuint((asfloat(r3.w) * asfloat(r12.y))), asuint((asfloat(r3.w) * asfloat(r12.z))));
                r13.xyz = uint3(asuint((asfloat(r13.x) * (2.0) + (-asfloat(r11.x)))), asuint((asfloat(r13.y) * (2.0) + (-asfloat(r11.y)))), asuint((asfloat(r13.z) * (2.0) + (-asfloat(r11.z)))));
                r6.zw = uint2(asuint((v2.x * _M0.z)), asuint((v2.y * _M0.w)));
                r7.z = uint1(r8.x);
                r7.w = uint1(r6.x);
                r4.w = uint1(asuint(((-asfloat(r7.x)) * (-asfloat(r7.x)) + (-asfloat(r7.z)) * (-asfloat(r7.z)) + (-asfloat(r7.w)) * (-asfloat(r7.w)))));
                r14.x = uint1(asuint(sqrt(asfloat(r4.w))));
                r8.z = uint1(r7.y);
                r8.w = uint1(r6.y);
                r4.w = uint1(asuint(((-asfloat(r8.z)) * (-asfloat(r8.z)) + (-asfloat(r8.y)) * (-asfloat(r8.y)) + (-asfloat(r8.w)) * (-asfloat(r8.w)))));
                r14.y = uint1(asuint(sqrt(asfloat(r4.w))));
                r6.xy = uint2(asuint((asfloat(r6.z) * asfloat(r14.x))), asuint((asfloat(r6.w) * asfloat(r14.y))));
                r7.xyz = uint3(asuint(((-0.0) + 0.0)), asuint(((-0.0) + 0.0)), asuint(((-0.0) + 0.0)));
                r5.xyz = uint3(asuint(((-asfloat(r5.x)) + Cam.x)), asuint(((-asfloat(r5.y)) + Cam.y)), asuint(((-asfloat(r5.z)) + Cam.z)));
                r7.xyz = uint3(asuint((asfloat(r7.x) * (2097152.0))), asuint((asfloat(r7.y) * (2097152.0))), asuint((asfloat(r7.z) * (2097152.0))));
                r5.xyz = uint3(asuint((asfloat(r5.x) + asfloat(r7.x))), asuint((asfloat(r5.y) + asfloat(r7.y))), asuint((asfloat(r5.z) + asfloat(r7.z))));
                r4.w = uint1(asuint((asfloat(r5.x) * asfloat(r5.x) + asfloat(r5.y) * asfloat(r5.y) + asfloat(r5.z) * asfloat(r5.z))));
                r4.w = uint1(asuint(rsqrt(asfloat(r4.w))));
                r5.xyz = uint3(asuint((asfloat(r4.w) * asfloat(r5.x))), asuint((asfloat(r4.w) * asfloat(r5.y))), asuint((asfloat(r4.w) * asfloat(r5.z))));
                r8.x = uint1(asuint((v0.x * asfloat(r5.x) + v0.y * asfloat(r5.y) + v0.z * asfloat(r5.z))));
                r8.y = uint1(asuint((asfloat(r0.y) * asfloat(r5.x) + asfloat(r0.z) * asfloat(r5.y) + asfloat(r0.w) * asfloat(r5.z))));
                r0.yz = uint2(asuint((asfloat(r8.x) * _M1.x)), asuint((asfloat(r8.y) * _M1.x)));
                r0.yz = uint2(asuint(((-asfloat(r0.y)) + asfloat(r6.x))), asuint(((-asfloat(r0.z)) + asfloat(r6.y))));
                float4 q3 = S15A(float2(asfloat(r0.y), asfloat(r0.z))); r0.y = uint1(asuint(q3.y));
                r0.z = uint1(((0.00000002980233) >= asfloat(r0.y) ? 0xffffffffu : 0u));
                r0.y = uint1(asuint(log2(asfloat(r0.y))));
                r0.y = uint1(asuint((asfloat(r0.y) * _M1.y)));
                r0.y = uint1(asuint(exp2(asfloat(r0.y))));
                r5.xyz = uint3(asuint((asfloat(r0.y) * _M2.x)), asuint((asfloat(r0.y) * _M2.y)), asuint((asfloat(r0.y) * _M2.z)));
                r5.xyz = uint3(asuint((asfloat(r5.x) * _M2.w)), asuint((asfloat(r5.y) * _M2.w)), asuint((asfloat(r5.z) * _M2.w)));
                r6.xyz = uint3(asuint(((-asfloat(r4.x)) + Cam.x)), asuint(((-asfloat(r4.y)) + Cam.y)), asuint(((-asfloat(r4.z)) + Cam.z)));
                r6.xyz = uint3(asuint((asfloat(r6.x) + asfloat(r7.x))), asuint((asfloat(r6.y) + asfloat(r7.y))), asuint((asfloat(r6.z) + asfloat(r7.z))));
                r0.y = uint1(asuint((asfloat(r6.x) * asfloat(r6.x) + asfloat(r6.y) * asfloat(r6.y) + asfloat(r6.z) * asfloat(r6.z))));
                r0.y = uint1(asuint(sqrt(asfloat(r0.y))));
                r6.xy = uint2(asuint((asfloat(r0.y) * (0.00390625))), asuint((asfloat(r0.y) * (0.00048828125))));
                r0.y = uint1(((0.000007629396) >= asfloat(r0.y) ? 0xffffffffu : 0u));
                r0.w = uint1(asuint((asfloat(r6.x) * asfloat(r6.x))));
                r0.w = uint1(asuint(max(asfloat(r0.w), (0.7))));
                r0.w = uint1(asuint(min(asfloat(r0.w), (1.0))));
                r0.y = uint1((r0.y != 0u ? (asuint(0.7)) : r0.w));
                r5.xyz = uint3(asuint((asfloat(r5.x) * asfloat(r0.y))), asuint((asfloat(r5.y) * asfloat(r0.y))), asuint((asfloat(r5.z) * asfloat(r0.y))));
                r5.xyz = uint3((r0.z != 0u ? (0u) : r5.x), (r0.z != 0u ? (0u) : r5.y), (r0.z != 0u ? (0u) : r5.z));
                r0.zw = uint2(asuint((v2.x * _M3.x)), asuint((v2.y * _M3.y)));
                r6.xz = uint2(asuint((asfloat(r8.x) * _M3.z)), asuint((asfloat(r8.y) * _M3.z)));
                r0.zw = uint2(asuint((asfloat(r0.z) * asfloat(r14.x) + (-asfloat(r6.x)))), asuint((asfloat(r0.w) * asfloat(r14.y) + (-asfloat(r6.z)))));
                float4 q4 = S15A(float2(asfloat(r0.z), asfloat(r0.w))); r0.z = uint1(asuint(q4.x));
                r6.xzw = uint3(asuint((_M4.x + (-_M5.x))), asuint((_M4.y + (-_M5.y))), asuint((_M4.z + (-_M5.z))));
                r6.xzw = uint3(asuint((asfloat(r0.z) * asfloat(r6.x) + _M5.x)), asuint((asfloat(r0.z) * asfloat(r6.z) + _M5.y)), asuint((asfloat(r0.z) * asfloat(r6.w) + _M5.z)));
                r7.xyz = uint3(asuint((Sun.x * (-1.0))), asuint((Sun.y * (-1.0))), asuint((Sun.z * (-1.0))));
                r0.z = uint1(asuint((asfloat(r7.x) * v1.x + asfloat(r7.y) * v1.y + asfloat(r7.z) * v1.z)));
                r0.w = uint1(((0.00000002980233) >= asfloat(r0.z) ? 0xffffffffu : 0u));
                r0.z = uint1(asuint(log2(asfloat(r0.z))));
                r0.z = uint1(asuint((asfloat(r0.z) * _M6.w)));
                r0.z = uint1(asuint(exp2(asfloat(r0.z))));
                r0.z = uint1(asuint((asfloat(r0.z) * _M7.x)));
                r0.z = uint1((r0.w != 0u ? (0u) : r0.z));
                r7.xyz = uint3(asuint((asfloat(r6.x) * _M6.x + (-asfloat(r5.x)))), asuint((asfloat(r6.z) * _M6.y + (-asfloat(r5.y)))), asuint((asfloat(r6.w) * _M6.z + (-asfloat(r5.z)))));
                r5.xyz = uint3(asuint((asfloat(r0.z) * asfloat(r7.x) + asfloat(r5.x))), asuint((asfloat(r0.z) * asfloat(r7.y) + asfloat(r5.y))), asuint((asfloat(r0.z) * asfloat(r7.z) + asfloat(r5.z))));
                r7.xyz = uint3(asuint(((-asfloat(r5.x)) + _M8.x)), asuint(((-asfloat(r5.y)) + _M8.y)), asuint(((-asfloat(r5.z)) + _M8.z)));
                r5.xyz = uint3(asuint((_M7.y * asfloat(r7.x) + asfloat(r5.x))), asuint((_M7.y * asfloat(r7.y) + asfloat(r5.y))), asuint((_M7.y * asfloat(r7.z) + asfloat(r5.z))));
                r0.zw = uint2(asuint(((-asfloat(r8.x)) * _M8.w + v2.z)), asuint(((-asfloat(r8.y)) * _M8.w + v2.w)));
                float4 q5 = S16A(float2(asfloat(r0.z), asfloat(r0.w))); r0.z = uint1(asuint(q5.z));
                r7.xy = uint2(asuint(((-asfloat(r8.x)) * _M9.x + v3.z)), asuint(((-asfloat(r8.y)) * _M9.x + v3.w)));
                float4 q6 = S15A(float2(asfloat(r7.x), asfloat(r7.y))); r0.w = uint1(asuint(q6.z));
                r0.z = uint1(asuint((asfloat(r0.w) * asfloat(r0.z))));
                r7.xyz = uint3(asuint((_M9.y + (-_M10.x))), asuint((_M9.z + (-_M10.y))), asuint((_M9.w + (-_M10.z))));
                r7.xyz = uint3(asuint((asfloat(r0.z) * asfloat(r7.x) + _M10.x)), asuint((asfloat(r0.z) * asfloat(r7.y) + _M10.y)), asuint((asfloat(r0.z) * asfloat(r7.z) + _M10.z)));
                float4 q7 = S18A(float3(asfloat(r13.x), asfloat(r13.y), asfloat(r13.z))); r8.xyz = uint3(asuint(q7.x), asuint(q7.y), asuint(q7.z));
                r8.xyz = uint3(asuint((asfloat(r6.y) * asfloat(r8.x) + (-asfloat(r6.x)))), asuint((asfloat(r6.y) * asfloat(r8.y) + (-asfloat(r6.z)))), asuint((asfloat(r6.y) * asfloat(r8.z) + (-asfloat(r6.w)))));
                r6.xyz = uint3(asuint((_M10.w * asfloat(r8.x) + asfloat(r6.x))), asuint((_M10.w * asfloat(r8.y) + asfloat(r6.z))), asuint((_M10.w * asfloat(r8.z) + asfloat(r6.w))));
                float4 q8 = S17A(float2(v3.x, v3.y)); r8.xyz = uint3(asuint(q8.x), asuint(q8.y), asuint(q8.z));
                r8.xyz = uint3(asuint(((-asfloat(r8.x)) + (1.0))), asuint(((-asfloat(r8.y)) + (1.0))), asuint(((-asfloat(r8.z)) + (1.0))));
                r6.xyz = uint3(asuint((asfloat(r6.x) + (-_M11.x))), asuint((asfloat(r6.y) + (-_M11.y))), asuint((asfloat(r6.z) + (-_M11.z))));
                r6.xyz = uint3(asuint((asfloat(r8.x) * asfloat(r6.x) + _M11.x)), asuint((asfloat(r8.y) * asfloat(r6.y) + _M11.y)), asuint((asfloat(r8.z) * asfloat(r6.z) + _M11.z)));
                r6.xyz = uint3(asuint(((-asfloat(r7.x)) + asfloat(r6.x))), asuint(((-asfloat(r7.y)) + asfloat(r6.y))), asuint(((-asfloat(r7.z)) + asfloat(r6.z))));
                r0.yzw = uint3(asuint(saturate((asfloat(r0.y) * asfloat(r6.x) + asfloat(r7.x)))), asuint(saturate((asfloat(r0.y) * asfloat(r6.y) + asfloat(r7.y)))), asuint(saturate((asfloat(r0.y) * asfloat(r6.z) + asfloat(r7.z)))));
                r4.w = uint1(asuint(((0.5) * 0.0 + 0.0)));
                float4 q9 = Obj(r1.w); r5.w = uint1(asuint(q9.x));
                r6.xyzw = uint4((r5.w & (256u)), (r5.w & (512u)), (r5.w & (4u)), (r5.w & (2048u)));
                r6.xyw = uint3((r6.y != 0u ? (asuint(1.0)) : (0u)), (r6.x != 0u ? (asuint(2.0)) : (0u)), (r6.w != 0u ? (1u) : (0u)));
                r6.x = uint1(asuint((asfloat(r6.x) + asfloat(r6.y))));
                if (r6.z != 0u) {
                r4.xyz = uint3(asuint((0.0 * (2097152.0) + asfloat(r4.x))), asuint((0.0 * (2097152.0) + asfloat(r4.y))), asuint((0.0 * (2097152.0) + asfloat(r4.z))));
                r4.xyz = uint3(asuint((asfloat(r4.x) * 0.0 + 0.0)), asuint((asfloat(r4.y) * 0.0 + 0.0)), asuint((asfloat(r4.z) * 0.0 + 0.0)));
                r4.xyz = uint3(asuint(max(asfloat(r4.x), (0.0))), asuint(max(asfloat(r4.y), (0.0))), asuint(max(asfloat(r4.z), (0.0))));
                r4.xyz = uint3(asuint(min(asfloat(r4.x), (0.99))), asuint(min(asfloat(r4.y), (0.99))), asuint(min(asfloat(r4.z), (0.99))));
                r4.xyz = uint3(asuint((asfloat(r4.x) * 0.0)), asuint((asfloat(r4.y) * 0.0)), asuint((asfloat(r4.z) * 0.0)));
                r7.xyz = uint3(asuint(int(asfloat(r4.x))), asuint(int(asfloat(r4.y))), asuint(int(asfloat(r4.z))));
                r7.w = uint1((0u));
                r7.xyzw = uint4(asuint(0.0), asuint(0.0), asuint(0.0), asuint(0.0));
                r7.xyzw = uint4(asuint(float(r7.x)), asuint(float(r7.y)), asuint(float(r7.z)), asuint(float(r7.w)));
                r6.y = uint1(asuint((0.0 + (1.0))));
                r4.xyz = uint3(asuint((asfloat(r4.x) / asfloat(r7.w))), asuint((asfloat(r4.y) / asfloat(r7.w))), asuint((asfloat(r4.z) / asfloat(r7.w))));
                r4.xyz = uint3(asuint(frac(asfloat(r4.x))), asuint(frac(asfloat(r4.y))), asuint(frac(asfloat(r4.z))));
                r4.xyz = uint3(asuint((asfloat(r4.x) * 0.0)), asuint((asfloat(r4.y) * 0.0)), asuint((asfloat(r4.z) * 0.0)));
                r4.xyz = uint3(asuint((asfloat(r7.x) * asfloat(r6.y) + asfloat(r4.x))), asuint((asfloat(r7.y) * asfloat(r6.y) + asfloat(r4.y))), asuint((asfloat(r7.z) * asfloat(r6.y) + asfloat(r4.z))));
                r4.xyz = uint3(asuint((asfloat(r4.x) + (0.5))), asuint((asfloat(r4.y) + (0.5))), asuint((asfloat(r4.z) + (0.5))));
                r4.xyz = uint3(asuint((asfloat(r4.x) * 0.0)), asuint((asfloat(r4.y) * 0.0)), asuint((asfloat(r4.z) * 0.0)));
                r4.x = uint1(asuint(0.0));
                } else {
                r4.x = uint1((asuint(1.0)));
                }
                return Lit(i, saturate(float3(asfloat(r0.y), asfloat(r0.z), asfloat(r0.w))), max(0.0, float3(asfloat(r5.x), asfloat(r5.y), asfloat(r5.z))));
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
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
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
