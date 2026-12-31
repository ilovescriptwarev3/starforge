// MI_VFX_Midfield01a: the game's own compiled shader, translated instruction by instruction by tools/gamemat.py. Do not edit; run that instead.
Shader "Station/Game/MI_VFX_Midfield01a"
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
        [NoScaleOffset] _S3("Picture 3", 2D) = "black" {}
        [NoScaleOffset] _S4("Picture 4", 2D) = "black" {}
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
        float4 S2(float2 u, float l) { float e = LinearEyeDepth(SampleSceneDepth(Screen), _ZBufferParams) * 100; return 1 / e; }
        TEXTURE2D(_S3); SAMPLER(sampler_S3); float4 S3A(float2 u) { return SAMPLE_TEXTURE2D(_S3, sampler_S3, float2(u.x, 1 - u.y)); } float4 S3(float2 u, float l) { return SAMPLE_TEXTURE2D_LOD(_S3, sampler_S3, float2(u.x, 1 - u.y), l); } float4 S3G(float2 u, float2 a, float2 b) { return SAMPLE_TEXTURE2D_GRAD(_S3, sampler_S3, float2(u.x, 1 - u.y), a * float2(1, -1), b * float2(1, -1)); }
        TEXTURE2D(_S4); SAMPLER(sampler_S4); float4 S4A(float2 u) { return SAMPLE_TEXTURE2D(_S4, sampler_S4, float2(u.x, 1 - u.y)); } float4 S4(float2 u, float l) { return SAMPLE_TEXTURE2D_LOD(_S4, sampler_S4, float2(u.x, 1 - u.y), l); } float4 S4G(float2 u, float2 a, float2 b) { return SAMPLE_TEXTURE2D_GRAD(_S4, sampler_S4, float2(u.x, 1 - u.y), a * float2(1, -1), b * float2(1, -1)); }
        void GameUV(float3 P, float4 NM, float4 TG, float4 UA, float4 UB, float3 Cam, float T, inout V z)
        {
             uint4 r0 = 0; float4 o2 = 0;
            o2.xy = float2(asfloat(asuint(UA.x)), asfloat(asuint(UA.y)));
            z.u0 = o2;
        }
        #include "../GameVertex.hlsl"
        float4 Done(V i, float4 c) { return float4(MixFog(max(0, c.rgb), i.fog), saturate(c.a)); }
        float4 f(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float T = _Time.y; float3 Cam = UE(GetCameraPositionWS()); float Dist = i.cs.w * 100, W_ = 0; Screen = i.cs.xy / _ScaledScreenParams.xy; uint Face = IS_FRONT_VFACE(face, 0xffffffffu, 0u); float3 Sun = UEn(_MainLightPosition.xyz), Fwd = UEn(-UNITY_MATRIX_V[2].xyz); const float4 DepthZ = float4(0, 0, 1, 0); 
                float4 v0 = float4(i.tg, 0); float4 v1 = float4(i.nm.xyz, i.nm.w); float4 v2 = i.u0; float4 v3 = (float4)0; float4 v4 = (float4)0; float4 v5 = float4(0, 0, 0, 1); float4 v6 = float4(i.ws - Cam, 0); float4 v7 = float4(i.cs.xy, i.cs.z, Dist); float4 v99 = float4(i.ws - Cam, 1), o0 = 0; uint4 r0 = 0; uint4 r1 = 0; uint4 r2 = 0; uint4 r3 = 0; uint4 r4 = 0; uint4 r5 = 0; uint4 r6 = 0; uint4 r7 = 0;
                r0.x = uint1((asuint(v3.x) << ((2u) & 31u)));
                r0.y = uint1(asuint(v3.x));
                r0.zw = uint2(asuint((v7.x + (-0.0))), asuint((v7.y + (-0.0))));
                r0.zw = uint2(asuint((asfloat(r0.z) * (1.0/_ScreenParams.x) + (-0.5))), asuint((asfloat(r0.w) * (1.0/_ScreenParams.y) + (-0.5))));
                r1.xy = uint2(asuint((asfloat(r0.z) * v7.w)), asuint((asfloat(r0.w) * v7.w)));
                r1.zw = uint2(asuint(v7.z), asuint(v7.w));
                r2.xyw = uint3((asuint(2.0)), (asuint(-2.0)), (asuint(1.0)));
                r2.z = uint1(asuint(v7.w));
                r3.xyzw = uint4(asuint((asfloat(r1.x) * asfloat(r2.x))), asuint((asfloat(r1.y) * asfloat(r2.y))), asuint((asfloat(r1.z) * asfloat(r2.z))), asuint((asfloat(r1.w) * asfloat(r2.w))));
                r4.xyzw = uint4(asuint((v99.x * 1.0)), asuint((v99.x * 0.0)), asuint((v99.x * 0.0)), asuint((v99.x * 0.0)));
                r5.xyzw = uint4(asuint((v99.y * 0.0)), asuint((v99.y * 1.0)), asuint((v99.y * 0.0)), asuint((v99.y * 0.0)));
                r4.xyzw = uint4(asuint((asfloat(r4.x) + asfloat(r5.x))), asuint((asfloat(r4.y) + asfloat(r5.y))), asuint((asfloat(r4.z) + asfloat(r5.z))), asuint((asfloat(r4.w) + asfloat(r5.w))));
                r5.xyzw = uint4(asuint((v99.z * 0.0)), asuint((v99.z * 0.0)), asuint((v99.z * 1.0)), asuint((v99.z * 0.0)));
                r4.xyzw = uint4(asuint((asfloat(r4.x) + asfloat(r5.x))), asuint((asfloat(r4.y) + asfloat(r5.y))), asuint((asfloat(r4.z) + asfloat(r5.z))), asuint((asfloat(r4.w) + asfloat(r5.w))));
                r4.xyzw = uint4(asuint((asfloat(r4.x) + 0.0)), asuint((asfloat(r4.y) + 0.0)), asuint((asfloat(r4.z) + 0.0)), asuint((asfloat(r4.w) + 1.0)));
                r1.xyz = uint3(asuint((asfloat(r4.x) / asfloat(r4.w))), asuint((asfloat(r4.y) / asfloat(r4.w))), asuint((asfloat(r4.z) / asfloat(r4.w))));
                r2.xyz = uint3(asuint((asfloat(r1.x) + (-(-Cam.x)))), asuint((asfloat(r1.y) + (-(-Cam.y)))), asuint((asfloat(r1.z) + (-(-Cam.z)))));
                r4.xyz = uint3(asuint((0.0 * (2097152.0) + asfloat(r2.x))), asuint((0.0 * (2097152.0) + asfloat(r2.y))), asuint((0.0 * (2097152.0) + asfloat(r2.z))));
                r5.xyz = uint3(asuint(((-0.0) * (2097152.0) + asfloat(r4.x))), asuint(((-0.0) * (2097152.0) + asfloat(r4.y))), asuint(((-0.0) * (2097152.0) + asfloat(r4.z))));
                r2.xyz = uint3(asuint((asfloat(r2.x) + (-asfloat(r5.x)))), asuint((asfloat(r2.y) + (-asfloat(r5.y)))), asuint((asfloat(r2.z) + (-asfloat(r5.z)))));
                r5.xyzw = uint4(asuint((v2.x * (1.0))), asuint((v2.y * (3.0))), asuint((v2.x * (7.0))), asuint((v2.y * (4.5))));
                float4 q0 = S3A(float2(asfloat(r5.x), asfloat(r5.y))); r0.z = uint1(asuint(q0.z));
                float4 q1 = S3A(float2(asfloat(r5.z), asfloat(r5.w))); r0.w = uint1(asuint(q1.x));
                r5.xy = uint2(asuint((v2.x * _M1.w + _M2.x)), asuint((v2.y * _M1.w + _M2.x)));
                float4 q2 = S4A(float2(asfloat(r5.x), asfloat(r5.y))); r4.w = uint1(asuint(q2.y));
                r6.xyz = uint3(asuint((asfloat(r4.w) * _M2.y)), asuint((asfloat(r4.w) * _M2.z)), asuint((asfloat(r4.w) * _M2.w)));
                r6.xyz = uint3(asuint((asfloat(r0.w) * _M1.x + asfloat(r6.x))), asuint((asfloat(r0.w) * _M1.y + asfloat(r6.y))), asuint((asfloat(r0.w) * _M1.z + asfloat(r6.z))));
                r6.xyz = uint3(asuint((asfloat(r0.z) * _M0.x + asfloat(r6.x))), asuint((asfloat(r0.z) * _M0.y + asfloat(r6.y))), asuint((asfloat(r0.z) * _M0.z + asfloat(r6.z))));
                r0.zw = uint2(asuint((asfloat(r5.z) * _M3.x)), asuint((asfloat(r5.w) * _M3.x)));
                float4 q3 = S3A(float2(asfloat(r0.z), asfloat(r0.w))); r0.z = uint1(asuint(q3.x));
                r0.z = uint1(asuint(((-asfloat(r0.z)) + _M3.y)));
                r0.z = uint1(asuint(saturate((asfloat(r0.z) + (-1.0)))));
                r0.w = uint1(asuint(frac(asfloat(r0.z))));
                r0.w = uint1(asuint((asfloat(r0.w) + (-0.6))));
                r4.w = uint1(((0.0) < asfloat(r0.w) ? 0xffffffffu : 0u));
                r0.w = uint1((asfloat(r0.w) < (0.0) ? 0xffffffffu : 0u));
                r0.w = uint1(((0u-r4.w) + r0.w));
                r0.w = uint1(asuint(float(asint(r0.w))));
                r5.xyz = uint3(asuint((asfloat(r0.w) * _M4.x + asfloat(r6.x))), asuint((asfloat(r0.w) * _M4.y + asfloat(r6.y))), asuint((asfloat(r0.w) * _M4.z + asfloat(r6.z))));
                r0.w = uint1((0.0 >= (1.0) ? 0xffffffffu : 0u));
                r4.w = uint1(asuint((asfloat(r3.z) * DepthZ.x + DepthZ.y)));
                r3.z = uint1(asuint((asfloat(r3.z) * DepthZ.z + (-DepthZ.w))));
                r3.z = uint1(asuint(((1.0) / asfloat(r3.z))));
                r3.z = uint1(asuint((asfloat(r3.z) + asfloat(r4.w))));
                r0.w = uint1((r0.w != 0u ? r3.z : r3.w));
                r3.xy = uint2(asuint((asfloat(r3.x) / asfloat(r3.w))), asuint((asfloat(r3.y) / asfloat(r3.w))));
                r3.xy = uint2(asuint((asfloat(r3.x) * 0.5 + 0.5)), asuint((asfloat(r3.y) * -0.5 + 0.5)));
                float4 q4 = S2(float2(asfloat(r3.x), asfloat(r3.y)), (0.0)); r0.y = uint1(asuint(q4.x));
                r3.x = uint1(asuint((asfloat(r0.y) * DepthZ.x + DepthZ.y)));
                r0.y = uint1(asuint((asfloat(r0.y) * DepthZ.z + (-DepthZ.w))));
                r0.y = uint1(asuint(((1.0) / asfloat(r0.y))));
                r0.y = uint1(asuint((asfloat(r0.y) + asfloat(r3.x))));
                r0.y = uint1(asuint(((-asfloat(r0.w)) + asfloat(r0.y))));
                r0.y = uint1(asuint(saturate((asfloat(r0.y) * _M4.w))));
                r0.y = uint1(asuint((asfloat(r0.y) * _M5.x)));
                r3.xyz = uint3(asuint((_M5.y + (-_M6.x))), asuint((_M5.z + (-_M6.y))), asuint((_M5.w + (-_M6.z))));
                r3.xyz = uint3(asuint((asfloat(r0.y) * asfloat(r3.x) + _M6.x)), asuint((asfloat(r0.y) * asfloat(r3.y) + _M6.y)), asuint((asfloat(r0.y) * asfloat(r3.z) + _M6.z)));
                r3.xyz = uint3(asuint((asfloat(r3.x) + asfloat(r5.x))), asuint((asfloat(r3.y) + asfloat(r5.y))), asuint((asfloat(r3.z) + asfloat(r5.z))));
                r5.xyz = uint3(asuint(((-asfloat(r3.x)) + _M7.x)), asuint(((-asfloat(r3.y)) + _M7.y)), asuint(((-asfloat(r3.z)) + _M7.z)));
                r3.xyz = uint3(asuint((_M6.w * asfloat(r5.x) + asfloat(r3.x))), asuint((_M6.w * asfloat(r5.y) + asfloat(r3.y))), asuint((_M6.w * asfloat(r5.z) + asfloat(r3.z))));
                r5.w = uint1(asuint(saturate((asfloat(r0.z) * _M7.w))));
                r0.y = uint1(((0.0) < 0.0 ? 0xffffffffu : 0u));
                if (r0.y != 0u) {
                r0.y = uint1((0.0 == (0.0) ? 0xffffffffu : 0u));
                r0.z = uint1((asuint(0.0) & (32u)));
                r0.z = uint1(((0u) >= r0.z ? 0xffffffffu : 0u));
                r0.y = uint1((r0.z & r0.y));
                if (r0.y == 0u) {
                r0.yzw = uint3(asuint((asfloat(r4.x) + (-0.0))), asuint((asfloat(r4.y) + (-0.0))), asuint((asfloat(r4.z) + (-0.0))));
                r6.xyz = uint3(asuint(((-asfloat(r4.x)) + asfloat(r0.y))), asuint(((-asfloat(r4.y)) + asfloat(r0.z))), asuint(((-asfloat(r4.z)) + asfloat(r0.w))));
                r7.xyz = uint3(asuint((asfloat(r0.y) + (-asfloat(r6.x)))), asuint((asfloat(r0.z) + (-asfloat(r6.y)))), asuint((asfloat(r0.w) + (-asfloat(r6.z)))));
                r7.xyz = uint3(asuint((asfloat(r4.x) + (-asfloat(r7.x)))), asuint((asfloat(r4.y) + (-asfloat(r7.y)))), asuint((asfloat(r4.z) + (-asfloat(r7.z)))));
                r6.xyz = uint3(asuint(((-asfloat(r6.x)) + (-0.0))), asuint(((-asfloat(r6.y)) + (-0.0))), asuint(((-asfloat(r6.z)) + (-0.0))));
                r6.xyz = uint3(asuint((asfloat(r6.x) + asfloat(r7.x))), asuint((asfloat(r6.y) + asfloat(r7.y))), asuint((asfloat(r6.z) + asfloat(r7.z))));
                r6.xyz = uint3(asuint((asfloat(r2.x) + asfloat(r6.x))), asuint((asfloat(r2.y) + asfloat(r6.y))), asuint((asfloat(r2.z) + asfloat(r6.z))));
                r0.yzw = uint3(asuint((asfloat(r0.y) + asfloat(r6.x))), asuint((asfloat(r0.z) + asfloat(r6.y))), asuint((asfloat(r0.w) + asfloat(r6.z))));
                r6.xyz = uint3(asuint((asfloat(r0.z) * 0.0)), asuint((asfloat(r0.z) * 0.0)), asuint((asfloat(r0.z) * 0.0)));
                r6.xyz = uint3(asuint((asfloat(r0.y) * 0.0 + asfloat(r6.x))), asuint((asfloat(r0.y) * 0.0 + asfloat(r6.y))), asuint((asfloat(r0.y) * 0.0 + asfloat(r6.z))));
                r0.yzw = uint3(asuint((asfloat(r0.w) * 0.0 + asfloat(r6.x))), asuint((asfloat(r0.w) * 0.0 + asfloat(r6.y))), asuint((asfloat(r0.w) * 0.0 + asfloat(r6.z))));
                r0.xyz = uint3(asuint((asfloat(r0.y) + 0.0)), asuint((asfloat(r0.z) + 0.0)), asuint((asfloat(r0.w) + 0.0)));
                r0.xy = uint2(asuint((asfloat(r0.x) / asfloat(r0.z))), asuint((asfloat(r0.y) / asfloat(r0.z))));
                r0.xy = uint2(asuint((asfloat(r0.x) * (0.5) + (0.5))), asuint((asfloat(r0.y) * (-0.5) + (0.5))));
                r0.z = uint1(asuint((asfloat(r0.z) * 0.0 + 0.0)));
                r0.z = uint1(asuint(log2(asfloat(r0.z))));
                r0.z = uint1(asuint((asfloat(r0.z) * 0.0)));
                r0.z = uint1(asuint((asfloat(r0.z) * 0.0)));
                r0.xy = uint2(asuint((asfloat(r0.x) * 0.0)), asuint((asfloat(r0.y) * 0.0)));
                r6.xy = uint2(asuint(min(asfloat(r0.x), 0.0)), asuint(min(asfloat(r0.y), 0.0)));
                r6.z = uint1(asuint(min(asfloat(r0.z), (1.0))));
                if (asuint(v3.x) == 0u) {
                r0.xyzw = uint4(asuint(0.0), asuint(0.0), asuint(0.0), asuint(0.0));
                r3.w = uint1(asuint(0.0));
                } else {
                r0.xyzw = uint4(asuint(0.0), asuint(0.0), asuint(0.0), asuint(0.0));
                r3.w = uint1(asuint(0.0));
                }
                r0.xyz = uint3(asuint((asfloat(r0.x) * 0.0)), asuint((asfloat(r0.y) * 0.0)), asuint((asfloat(r0.z) * 0.0)));
                r1.w = uint1(asuint((asfloat(r1.w) * asfloat(r2.w) + (-asfloat(r3.w)))));
                r1.w = uint1(asuint(saturate((asfloat(r1.w) * (100000000.0)))));
                r0.xyzw = uint4(asuint((asfloat(r0.x) + (-0.0))), asuint((asfloat(r0.y) + (-0.0))), asuint((asfloat(r0.z) + (-0.0))), asuint((asfloat(r0.w) + (-1.0))));
                r0.xyzw = uint4(asuint((asfloat(r1.w) * asfloat(r0.x) + (0.0))), asuint((asfloat(r1.w) * asfloat(r0.y) + (0.0))), asuint((asfloat(r1.w) * asfloat(r0.z) + (0.0))), asuint((asfloat(r1.w) * asfloat(r0.w) + (1.0))));
                r6.x = uint1(asuint((asfloat(r0.w) * v5.w)));
                r0.xyz = uint3(asuint((v5.x * asfloat(r0.w) + asfloat(r0.x))), asuint((v5.y * asfloat(r0.w) + asfloat(r0.y))), asuint((v5.z * asfloat(r0.w) + asfloat(r0.z))));
                } else {
                r0.xyz = uint3((0u), (0u), (0u));
                r6.x = uint1((asuint(1.0)));
                }
                } else {
                r0.xyz = uint3(asuint(v5.x), asuint(v5.y), asuint(v5.z));
                r6.x = uint1(asuint(v5.w));
                }
                r5.xyz = uint3(asuint(max(asfloat(r3.x), (0.0))), asuint(max(asfloat(r3.y), (0.0))), asuint(max(asfloat(r3.z), (0.0))));
                r0.w = uint1(((0.0) < 0.0 ? 0xffffffffu : 0u));
                if (r0.w != 0u) {
                r3.xyz = uint3(asuint((0.0 * (2097152.0))), asuint((0.0 * (2097152.0))), asuint((0.0 * (2097152.0))));
                r6.yzw = uint3(asuint((asfloat(r3.x) + 0.0)), asuint((asfloat(r3.y) + 0.0)), asuint((asfloat(r3.z) + 0.0)));
                r3.xyz = uint3(asuint(((-asfloat(r3.x)) + asfloat(r6.y))), asuint(((-asfloat(r3.y)) + asfloat(r6.z))), asuint(((-asfloat(r3.z)) + asfloat(r6.w))));
                r3.xyz = uint3(asuint(((-asfloat(r3.x)) + 0.0)), asuint(((-asfloat(r3.y)) + 0.0)), asuint(((-asfloat(r3.z)) + 0.0)));
                r6.yzw = uint3(asuint((asfloat(r4.x) + (-asfloat(r6.y)))), asuint((asfloat(r4.y) + (-asfloat(r6.z)))), asuint((asfloat(r4.z) + (-asfloat(r6.w)))));
                r3.xyz = uint3(asuint((asfloat(r2.x) + (-asfloat(r3.x)))), asuint((asfloat(r2.y) + (-asfloat(r3.y)))), asuint((asfloat(r2.z) + (-asfloat(r3.z)))));
                r3.xyz = uint3(asuint((asfloat(r3.x) + asfloat(r6.y))), asuint((asfloat(r3.y) + asfloat(r6.z))), asuint((asfloat(r3.z) + asfloat(r6.w))));
                r7.x = uint1(asuint((0.0 + (1.0))));
                r7.y = uint1(asuint((0.0 + (1.0))));
                r7.z = uint1(asuint((0.0 + (1.0))));
                r3.xyz = uint3((asfloat(r7.x) < abs(asfloat(r3.x)) ? 0xffffffffu : 0u), (asfloat(r7.y) < abs(asfloat(r3.y)) ? 0xffffffffu : 0u), (asfloat(r7.z) < abs(asfloat(r3.z)) ? 0xffffffffu : 0u));
                r0.w = uint1((r3.y | r3.x));
                r0.w = uint1((r3.z | r0.w));
                if (r0.w != 0u) {
                r3.xyz = uint3(asuint((asfloat(r4.x) * (0.000015258789))), asuint((asfloat(r4.y) * (0.000015258789))), asuint((asfloat(r4.z) * (0.000015258789))));
                r2.xyz = uint3(asuint((asfloat(r2.x) * (0.000015258789))), asuint((asfloat(r2.y) * (0.000015258789))), asuint((asfloat(r2.z) * (0.000015258789))));
                r3.xyz = uint3(asuint(frac(asfloat(r3.x))), asuint(frac(asfloat(r3.y))), asuint(frac(asfloat(r3.z))));
                r2.xyz = uint3(asuint(frac(asfloat(r2.x))), asuint(frac(asfloat(r2.y))), asuint(frac(asfloat(r2.z))));
                r2.xyz = uint3(asuint((asfloat(r2.x) + asfloat(r3.x))), asuint((asfloat(r2.y) + asfloat(r3.y))), asuint((asfloat(r2.z) + asfloat(r3.z))));
                r2.xyz = uint3(asuint(frac(asfloat(r2.x))), asuint(frac(asfloat(r2.y))), asuint(frac(asfloat(r2.z))));
                r2.xyz = uint3(asuint((asfloat(r2.x) * (65536.0))), asuint((asfloat(r2.y) * (65536.0))), asuint((asfloat(r2.z) * (65536.0))));
                r0.w = uint1(asuint((asfloat(r2.x) * (0.001154) + asfloat(r2.y) * (0.001154) + asfloat(r2.z) * (0.001154))));
                r0.w = uint1(asuint(frac(asfloat(r0.w))));
                r0.w = uint1(((0.5) < asfloat(r0.w) ? 0xffffffffu : 0u));
                r5.xyz = uint3((r0.w != 0u ? (0u) : (asuint(1.0))), (r0.w != 0u ? (asuint(1.0)) : (asuint(1.0))), (r0.w != 0u ? (asuint(1.0)) : (0u)));
                o0.w = float1(asfloat((asuint(1.0))));
                } else {
                r0.w = uint1(((0.0) < 0.0 ? 0xffffffffu : 0u));
                r1.xyz = uint3(asuint((asfloat(r1.x) + (-v6.x))), asuint((asfloat(r1.y) + (-v6.y))), asuint((asfloat(r1.z) + (-v6.z))));
                r1.y = uint1(asuint(max(abs(asfloat(r1.z)), abs(asfloat(r1.y)))));
                r1.x = uint1(asuint(max(asfloat(r1.y), abs(asfloat(r1.x)))));
                r1.x = uint1(asuint((asfloat(r1.x) + (-0.0))));
                r1.x = uint1(asuint((abs(asfloat(r1.x)) * (20.0))));
                r1.x = uint1(asuint(min(asfloat(r1.x), (1.0))));
                r1.x = uint1(asuint(((-asfloat(r1.x)) + (1.0))));
                r2.yzw = uint3(asuint((asfloat(r1.x) * (1.0))), asuint((asfloat(r1.x) * (0.0))), asuint((asfloat(r1.x) * (1.0))));
                r1.x = uint1(((0.0) < asfloat(r1.x) ? 0xffffffffu : 0u));
                r2.x = uint1(asuint(float(asint((0u-r1.x)))));
                r5.xyzw = uint4((r0.w != 0u ? r2.y : r5.x), (r0.w != 0u ? r2.z : r5.y), (r0.w != 0u ? r2.w : r5.z), (r0.w != 0u ? r2.x : r5.w));
                o0.w = float1(asfloat(r5.w));
                }
                } else {
                o0.w = float1(asfloat(r5.w));
                }
                r0.xyz = uint3(asuint((asfloat(r5.x) * asfloat(r6.x) + asfloat(r0.x))), asuint((asfloat(r5.y) * asfloat(r6.x) + asfloat(r0.y))), asuint((asfloat(r5.z) * asfloat(r6.x) + asfloat(r0.z))));
                r0.xyz = uint3(asuint((asfloat(r0.x) * 1.0)), asuint((asfloat(r0.y) * 1.0)), asuint((asfloat(r0.z) * 1.0)));
                o0.xyz = float3(min(asfloat(r0.x), 65504.0), min(asfloat(r0.y), 65504.0), min(asfloat(r0.z), 65504.0));
                return Done(i, o0);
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
            ENDHLSL
        }
    }
}
