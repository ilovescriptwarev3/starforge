// MI_CLB_FloatingIslands_01: the game's own compiled shader, translated instruction by instruction by tools/gamemat.py. Do not edit; run that instead.
Shader "Station/Game/MI_CLB_FloatingIslands_01"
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
        [NoScaleOffset] _S13("Picture 13", 2D) = "black" {}
        [NoScaleOffset] _S14("Picture 14", 2D) = "black" {}
        [NoScaleOffset] _S15("Picture 15", 2D) = "black" {}
        [NoScaleOffset] _S16("Picture 16", 2D) = "black" {}
        [NoScaleOffset] _S17("Picture 17", 2D) = "black" {}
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
        TEXTURE2D(_S13); SAMPLER(sampler_S13); float4 S13A(float2 u) { return SAMPLE_TEXTURE2D(_S13, sampler_S13, float2(u.x, 1 - u.y)); } float4 S13(float2 u, float l) { return SAMPLE_TEXTURE2D_LOD(_S13, sampler_S13, float2(u.x, 1 - u.y), l); } float4 S13G(float2 u, float2 a, float2 b) { return SAMPLE_TEXTURE2D_GRAD(_S13, sampler_S13, float2(u.x, 1 - u.y), a * float2(1, -1), b * float2(1, -1)); }
        TEXTURE2D(_S14); SAMPLER(sampler_S14); float4 S14A(float2 u) { return SAMPLE_TEXTURE2D(_S14, sampler_S14, float2(u.x, 1 - u.y)); } float4 S14(float2 u, float l) { return SAMPLE_TEXTURE2D_LOD(_S14, sampler_S14, float2(u.x, 1 - u.y), l); } float4 S14G(float2 u, float2 a, float2 b) { return SAMPLE_TEXTURE2D_GRAD(_S14, sampler_S14, float2(u.x, 1 - u.y), a * float2(1, -1), b * float2(1, -1)); }
        TEXTURE2D(_S15); SAMPLER(sampler_S15); float4 S15A(float2 u) { return SAMPLE_TEXTURE2D(_S15, sampler_S15, float2(u.x, 1 - u.y)); } float4 S15(float2 u, float l) { return SAMPLE_TEXTURE2D_LOD(_S15, sampler_S15, float2(u.x, 1 - u.y), l); } float4 S15G(float2 u, float2 a, float2 b) { return SAMPLE_TEXTURE2D_GRAD(_S15, sampler_S15, float2(u.x, 1 - u.y), a * float2(1, -1), b * float2(1, -1)); }
        TEXTURE2D(_S16); SAMPLER(sampler_S16); float4 S16A(float2 u) { return SAMPLE_TEXTURE2D(_S16, sampler_S16, float2(u.x, 1 - u.y)); } float4 S16(float2 u, float l) { return SAMPLE_TEXTURE2D_LOD(_S16, sampler_S16, float2(u.x, 1 - u.y), l); } float4 S16G(float2 u, float2 a, float2 b) { return SAMPLE_TEXTURE2D_GRAD(_S16, sampler_S16, float2(u.x, 1 - u.y), a * float2(1, -1), b * float2(1, -1)); }
        TEXTURE2D(_S17); SAMPLER(sampler_S17); float4 S17A(float2 u) { return SAMPLE_TEXTURE2D(_S17, sampler_S17, float2(u.x, 1 - u.y)); } float4 S17(float2 u, float l) { return SAMPLE_TEXTURE2D_LOD(_S17, sampler_S17, float2(u.x, 1 - u.y), l); } float4 S17G(float2 u, float2 a, float2 b) { return SAMPLE_TEXTURE2D_GRAD(_S17, sampler_S17, float2(u.x, 1 - u.y), a * float2(1, -1), b * float2(1, -1)); }
        void GameUV(float3 P, float4 NM, float4 TG, float4 UA, float4 UB, float3 Cam, float T, inout V z)
        {
             uint4 r0 = 0; float4 o3 = 0;
            o3.xy = float2((UA.x * _M3.x + _M3.z), (UA.y * _M3.y + _M3.w));
            o3.zw = float2((UA.x * _M0.x), (UA.y * _M0.x));
            z.u0 = o3;
        }
        #include "../GameVertex.hlsl"
        #include "../GameLit.hlsl"
        float4 f(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float T = _Time.y; float3 Cam = UE(GetCameraPositionWS()); float Dist = i.cs.w * 100, W_ = 0; Screen = i.cs.xy / _ScaledScreenParams.xy; uint Face = IS_FRONT_VFACE(face, 0xffffffffu, 0u); float3 Sun = UEn(_MainLightPosition.xyz), Fwd = UEn(-UNITY_MATRIX_V[2].xyz); const float4 DepthZ = float4(0, 0, 1, 0); 
                float4 v0 = float4(i.tg, 0); float4 v1 = float4(i.nm.xyz, i.nm.w); float4 v2 = (float4)0; float4 v3 = i.u0; float4 v4 = (float4)0; float4 v5 = float4(0, 0, 0, 1); float4 v6 = float4(i.ws - Cam, 0); float4 v7 = float4(i.cs.xy, i.cs.z, Dist); float4 v99 = float4(i.ws - Cam, 1), o0 = 0; uint4 r0 = 0; uint4 r1 = 0; uint4 r2 = 0; uint4 r3 = 0; uint4 r4 = 0; uint4 r5 = 0; uint4 r6 = 0; uint4 r7 = 0; uint4 r8 = 0; uint4 r9 = 0; uint4 r10 = 0; uint4 r11 = 0; uint4 r12 = 0; uint4 r13 = 0; uint4 r14 = 0; uint4 r15 = 0;
                r0.x = uint1((asuint(v4.x) << ((2u) & 31u)));
                r0.yzw = uint3(asuint((v0.y * v1.z)), asuint((v0.z * v1.x)), asuint((v0.x * v1.y)));
                r0.yzw = uint3(asuint((v1.y * v0.z + (-asfloat(r0.y)))), asuint((v1.z * v0.x + (-asfloat(r0.z)))), asuint((v1.x * v0.y + (-asfloat(r0.w)))));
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
                r1.w = uint1((asuint(v4.y) * (43u)));
                r3.w = uint1((asuint(v4.y) * (43u) + (7u)));
                float4 q0 = Obj(7); r5.xyz = uint3(asuint(q0.x), asuint(q0.y), asuint(q0.z));
                r6.xyz = uint3(asuint((0.0 * (2097152.0) + asfloat(r4.x))), asuint((0.0 * (2097152.0) + asfloat(r4.y))), asuint((0.0 * (2097152.0) + asfloat(r4.z))));
                r7.xyz = uint3(asuint(((-0.0) * (2097152.0) + asfloat(r6.x))), asuint(((-0.0) * (2097152.0) + asfloat(r6.y))), asuint(((-0.0) * (2097152.0) + asfloat(r6.z))));
                r7.xyz = uint3(asuint((asfloat(r4.x) + (-asfloat(r7.x)))), asuint((asfloat(r4.y) + (-asfloat(r7.y)))), asuint((asfloat(r4.z) + (-asfloat(r7.z)))));
                r8.xyz = uint3(asuint(((0.0) * 1.0 + 0.0)), asuint(((0.0) * 1.0 + 0.0)), asuint(((1.0) * 1.0 + 0.0)));
                r3.w = uint1(asuint((asfloat(r8.x) * asfloat(r8.x) + asfloat(r8.y) * asfloat(r8.y) + asfloat(r8.z) * asfloat(r8.z))));
                r3.w = uint1(asuint(rsqrt(asfloat(r3.w))));
                r8.xyz = uint3(asuint((asfloat(r3.w) * asfloat(r8.x))), asuint((asfloat(r3.w) * asfloat(r8.y))), asuint((asfloat(r3.w) * asfloat(r8.z))));
                r0.yzw = uint3(asuint((asfloat(r0.y) * asfloat(r8.y))), asuint((asfloat(r0.z) * asfloat(r8.y))), asuint((asfloat(r0.w) * asfloat(r8.y))));
                r0.yzw = uint3(asuint((asfloat(r8.x) * v0.x + asfloat(r0.y))), asuint((asfloat(r8.x) * v0.y + asfloat(r0.z))), asuint((asfloat(r8.x) * v0.z + asfloat(r0.w))));
                r0.yzw = uint3(asuint((asfloat(r8.z) * v1.x + asfloat(r0.y))), asuint((asfloat(r8.z) * v1.y + asfloat(r0.z))), asuint((asfloat(r8.z) * v1.z + asfloat(r0.w))));
                r3.w = uint1(asuint((asfloat(r0.y) * asfloat(r0.y) + asfloat(r0.z) * asfloat(r0.z) + asfloat(r0.w) * asfloat(r0.w))));
                r3.w = uint1(asuint(rsqrt(asfloat(r3.w))));
                r0.yzw = uint3(asuint((asfloat(r0.y) * asfloat(r3.w))), asuint((asfloat(r0.z) * asfloat(r3.w))), asuint((asfloat(r0.w) * asfloat(r3.w))));
                r8.xyz = uint3(asuint((_M0.w * _M1.x)), asuint((_M0.w * _M1.y)), asuint((_M0.w * _M1.z)));
                float4 q1 = S13A(float2(v3.x, v3.y)); r9.xyz = uint3(asuint(q1.x), asuint(q1.y), asuint(q1.z));
                r10.xyz = uint3(asuint((asfloat(r9.x) * _M2.x)), asuint((asfloat(r9.y) * _M2.y)), asuint((asfloat(r9.z) * _M2.z)));
                r11.xy = uint2(asuint((v3.x * _M3.x + _M3.z)), asuint((v3.y * _M3.y + _M3.w)));
                float4 q2 = S14A(float2(asfloat(r11.x), asfloat(r11.y))); r11.xyz = uint3(asuint(q2.x), asuint(q2.y), asuint(q2.z));
                r12.xyz = uint3(asuint((asfloat(r11.x) * _M4.x)), asuint((asfloat(r11.y) * _M4.y)), asuint((asfloat(r11.z) * _M4.z)));
                r13.xy = uint2(asuint((v3.x * _M6.x)), asuint((v3.y * _M6.y)));
                float4 q3 = S15A(float2(asfloat(r13.x), asfloat(r13.y))); r3.w = uint1(asuint(q3.x));
                r14.xyzw = uint4(asuint((asfloat(r3.w) + v2.x)), asuint((asfloat(r3.w) + v2.y)), asuint((asfloat(r3.w) + v2.z)), asuint((asfloat(r3.w) + v2.w)));
                r14.xyzw = uint4(asuint((asfloat(r14.x) * v2.x)), asuint((asfloat(r14.y) * v2.y)), asuint((asfloat(r14.z) * v2.z)), asuint((asfloat(r14.w) * v2.w)));
                r3.w = uint1(asuint(((-_M6.w) + _M6.z)));
                r14.xyzw = uint4(asuint(saturate((asfloat(r14.x) * asfloat(r3.w) + _M6.w))), asuint(saturate((asfloat(r14.y) * asfloat(r3.w) + _M6.w))), asuint(saturate((asfloat(r14.z) * asfloat(r3.w) + _M6.w))), asuint(saturate((asfloat(r14.w) * asfloat(r3.w) + _M6.w))));
                r15.xyz = uint3(asuint((asfloat(r11.x) * _M5.x + (-asfloat(r12.x)))), asuint((asfloat(r11.y) * _M5.y + (-asfloat(r12.y)))), asuint((asfloat(r11.z) * _M5.z + (-asfloat(r12.z)))));
                r12.xyz = uint3(asuint((asfloat(r14.x) * asfloat(r15.x) + asfloat(r12.x))), asuint((asfloat(r14.x) * asfloat(r15.y) + asfloat(r12.y))), asuint((asfloat(r14.x) * asfloat(r15.z) + asfloat(r12.z))));
                r15.xyz = uint3(asuint((asfloat(r11.x) * _M7.x + (-asfloat(r12.x)))), asuint((asfloat(r11.y) * _M7.y + (-asfloat(r12.y)))), asuint((asfloat(r11.z) * _M7.z + (-asfloat(r12.z)))));
                r12.xyz = uint3(asuint((asfloat(r14.y) * asfloat(r15.x) + asfloat(r12.x))), asuint((asfloat(r14.y) * asfloat(r15.y) + asfloat(r12.y))), asuint((asfloat(r14.y) * asfloat(r15.z) + asfloat(r12.z))));
                r15.xyz = uint3(asuint((asfloat(r11.x) * _M8.x + (-asfloat(r12.x)))), asuint((asfloat(r11.y) * _M8.y + (-asfloat(r12.y)))), asuint((asfloat(r11.z) * _M8.z + (-asfloat(r12.z)))));
                r12.xyz = uint3(asuint((asfloat(r14.z) * asfloat(r15.x) + asfloat(r12.x))), asuint((asfloat(r14.z) * asfloat(r15.y) + asfloat(r12.y))), asuint((asfloat(r14.z) * asfloat(r15.z) + asfloat(r12.z))));
                r11.xyz = uint3(asuint((asfloat(r11.x) * _M9.x + (-asfloat(r12.x)))), asuint((asfloat(r11.y) * _M9.y + (-asfloat(r12.y)))), asuint((asfloat(r11.z) * _M9.z + (-asfloat(r12.z)))));
                r11.xyz = uint3(asuint((asfloat(r14.w) * asfloat(r11.x) + asfloat(r12.x))), asuint((asfloat(r14.w) * asfloat(r11.y) + asfloat(r12.y))), asuint((asfloat(r14.w) * asfloat(r11.z) + asfloat(r12.z))));
                r3.w = uint1(asuint((v1.x * asfloat(r5.x) + v1.y * asfloat(r5.y) + v1.z * asfloat(r5.z))));
                r3.w = uint1(asuint((asfloat(r3.w) * _M9.w)));
                r4.w = uint1(((0.00000002980233) >= asfloat(r3.w) ? 0xffffffffu : 0u));
                r3.w = uint1(asuint(log2(asfloat(r3.w))));
                r3.w = uint1(asuint((asfloat(r3.w) * _M10.x)));
                r3.w = uint1(asuint(exp2(asfloat(r3.w))));
                r3.w = uint1((r4.w != 0u ? (0u) : r3.w));
                r3.w = uint1(asuint(saturate((asfloat(r3.w) + _M10.y))));
                float4 q4 = S15A(float2(asfloat(r13.x), asfloat(r13.y))); r4.w = uint1(asuint(q4.x));
                r4.w = uint1(asuint((asfloat(r3.w) + asfloat(r4.w))));
                r3.w = uint1(asuint((asfloat(r3.w) * asfloat(r4.w))));
                r4.w = uint1(asuint(((-_M10.w) + _M10.z)));
                r3.w = uint1(asuint(saturate((asfloat(r3.w) * asfloat(r4.w) + _M10.w))));
                r5.xyz = uint3(asuint(((-_M2.x) * asfloat(r9.x) + asfloat(r11.x))), asuint(((-_M2.y) * asfloat(r9.y) + asfloat(r11.y))), asuint(((-_M2.z) * asfloat(r9.z) + asfloat(r11.z))));
                r5.xyz = uint3(asuint((asfloat(r3.w) * asfloat(r5.x))), asuint((asfloat(r3.w) * asfloat(r5.y))), asuint((asfloat(r3.w) * asfloat(r5.z))));
                r3.w = uint1(asuint(((-v2.x) + (1.0))));
                float4 q5 = S16A(float2(v3.x, v3.y)); r5.w = uint1(asuint(q5.x));
                r5.w = uint1(asuint((asfloat(r3.w) + asfloat(r5.w))));
                r3.w = uint1(asuint((asfloat(r3.w) * asfloat(r5.w))));
                r3.w = uint1(asuint(saturate((asfloat(r3.w) * asfloat(r4.w) + _M10.w))));
                r5.xyz = uint3(asuint((asfloat(r3.w) * asfloat(r5.x) + asfloat(r10.x))), asuint((asfloat(r3.w) * asfloat(r5.y) + asfloat(r10.y))), asuint((asfloat(r3.w) * asfloat(r5.z) + asfloat(r10.z))));
                float4 q6 = S17A(float2(v3.z, v3.w)); r9.xyz = uint3(asuint(q6.x), asuint(q6.y), asuint(q6.z));
                r9.xyz = uint3(asuint((asfloat(r9.x) + (-0.5))), asuint((asfloat(r9.y) + (-0.5))), asuint((asfloat(r9.z) + (-0.5))));
                r9.xyz = uint3(asuint((_M11.x * asfloat(r9.x) + (1.0))), asuint((_M11.x * asfloat(r9.y) + (1.0))), asuint((_M11.x * asfloat(r9.z) + (1.0))));
                r5.xyz = uint3(asuint(saturate((asfloat(r5.x) * asfloat(r9.x)))), asuint(saturate((asfloat(r5.y) * asfloat(r9.y)))), asuint(saturate((asfloat(r5.z) * asfloat(r9.z)))));
                r1.w = uint1(asuint(0.0));
                r9.xyzw = uint4((r1.w & (4u)), (r1.w & (2048u)), (r1.w & (4096u)), (r1.w & (8192u)));
                if (r9.x != 0u) {
                r4.xyz = uint3(asuint((0.0 * (2097152.0) + asfloat(r4.x))), asuint((0.0 * (2097152.0) + asfloat(r4.y))), asuint((0.0 * (2097152.0) + asfloat(r4.z))));
                r4.xyz = uint3(asuint((asfloat(r4.x) * 0.0 + 0.0)), asuint((asfloat(r4.y) * 0.0 + 0.0)), asuint((asfloat(r4.z) * 0.0 + 0.0)));
                r4.xyz = uint3(asuint(max(asfloat(r4.x), (0.0))), asuint(max(asfloat(r4.y), (0.0))), asuint(max(asfloat(r4.z), (0.0))));
                r4.xyz = uint3(asuint(min(asfloat(r4.x), (0.99))), asuint(min(asfloat(r4.y), (0.99))), asuint(min(asfloat(r4.z), (0.99))));
                r4.xyz = uint3(asuint((asfloat(r4.x) * 0.0)), asuint((asfloat(r4.y) * 0.0)), asuint((asfloat(r4.z) * 0.0)));
                r10.xyz = uint3(asuint(int(asfloat(r4.x))), asuint(int(asfloat(r4.y))), asuint(int(asfloat(r4.z))));
                r10.w = uint1((0u));
                r10.xyzw = uint4(asuint(0.0), asuint(0.0), asuint(0.0), asuint(0.0));
                r10.xyzw = uint4(asuint(float(r10.x)), asuint(float(r10.y)), asuint(float(r10.z)), asuint(float(r10.w)));
                r1.w = uint1(asuint((0.0 + (1.0))));
                r4.xyz = uint3(asuint((asfloat(r4.x) / asfloat(r10.w))), asuint((asfloat(r4.y) / asfloat(r10.w))), asuint((asfloat(r4.z) / asfloat(r10.w))));
                r4.xyz = uint3(asuint(frac(asfloat(r4.x))), asuint(frac(asfloat(r4.y))), asuint(frac(asfloat(r4.z))));
                r4.xyz = uint3(asuint((asfloat(r4.x) * 0.0)), asuint((asfloat(r4.y) * 0.0)), asuint((asfloat(r4.z) * 0.0)));
                r4.xyz = uint3(asuint((asfloat(r10.x) * asfloat(r1.w) + asfloat(r4.x))), asuint((asfloat(r10.y) * asfloat(r1.w) + asfloat(r4.y))), asuint((asfloat(r10.z) * asfloat(r1.w) + asfloat(r4.z))));
                r4.xyz = uint3(asuint((asfloat(r4.x) + (0.5))), asuint((asfloat(r4.y) + (0.5))), asuint((asfloat(r4.z) + (0.5))));
                r4.xyz = uint3(asuint((asfloat(r4.x) * 0.0)), asuint((asfloat(r4.y) * 0.0)), asuint((asfloat(r4.z) * 0.0)));
                r4.x = uint1(asuint(0.0));
                } else {
                r4.x = uint1((asuint(1.0)));
                }
                return Lit(i, saturate(float3(asfloat(r5.x), asfloat(r5.y), asfloat(r5.z))), max(0.0, float3(asfloat(r8.x), asfloat(r8.y), asfloat(r8.z))));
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
