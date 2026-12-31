// MI_ForcefieldEdge_ZDrift: the game's own compiled shader, translated instruction by instruction by tools/gamemat.py. Do not edit; run that instead.
Shader "Station/Game/MI_ForcefieldEdge_ZDrift"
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
        [NoScaleOffset] _S2("Picture 2", 2D) = "black" {}
        [NoScaleOffset] _S3("Picture 3", 2D) = "black" {}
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
        TEXTURE2D(_S2); SAMPLER(sampler_S2); float4 S2A(float2 u) { return SAMPLE_TEXTURE2D(_S2, sampler_S2, float2(u.x, 1 - u.y)); } float4 S2(float2 u, float l) { return SAMPLE_TEXTURE2D_LOD(_S2, sampler_S2, float2(u.x, 1 - u.y), l); } float4 S2G(float2 u, float2 a, float2 b) { return SAMPLE_TEXTURE2D_GRAD(_S2, sampler_S2, float2(u.x, 1 - u.y), a * float2(1, -1), b * float2(1, -1)); }
        TEXTURE2D(_S3); SAMPLER(sampler_S3); float4 S3A(float2 u) { return SAMPLE_TEXTURE2D(_S3, sampler_S3, float2(u.x, 1 - u.y)); } float4 S3(float2 u, float l) { return SAMPLE_TEXTURE2D_LOD(_S3, sampler_S3, float2(u.x, 1 - u.y), l); } float4 S3G(float2 u, float2 a, float2 b) { return SAMPLE_TEXTURE2D_GRAD(_S3, sampler_S3, float2(u.x, 1 - u.y), a * float2(1, -1), b * float2(1, -1)); }
        void GameUV(float3 P, float4 NM, float4 TG, float4 UA, float4 UB, float3 Cam, float T, inout V z)
        {
             uint4 r0 = 0; uint4 r1 = 0; uint4 r2 = 0; uint4 r3 = 0; uint4 r4 = 0; uint4 r5 = 0; uint4 r6 = 0; float4 o2 = 0; float4 o3 = 0;
            r0.x = uint1(((0u) < asuint(0.0) ? 0xffffffffu : 0u));
            r0.y = uint1((r0.x & 0u));
            r0.z = uint1((r0.y & (1u)));
            r0.w = uint1((0u >> ((1u) & 31u)));
            r0.x = uint1((r0.x != 0u ? r0.w : 0u));
            r0.w = uint1((asuint(0.0) * (3u)));
            r0.w = uint1((r0.x * (3u) + r0.w));
            float4 q0 = Row(r0.w); r1.xyzw = uint4(asuint(q0.x), asuint(q0.y), asuint(q0.z), asuint(q0.w));
            r2.xy = uint2((r0.w + (1u)), (r0.w + (2u)));
            float4 q1 = Row(r2.x); r3.xyzw = uint4(asuint(q1.y), asuint(q1.x), asuint(q1.z), asuint(q1.w));
            float4 q2 = Row(r2.y); r2.xyzw = uint4(asuint(q2.x), asuint(q2.y), asuint(q2.w), asuint(q2.z));
            r4.x = uint1(r1.z);
            r4.y = uint1(r3.z);
            r4.z = uint1(r2.w);
            r5.xyz = uint3(asuint((asfloat(r4.x) * P.z)), asuint((asfloat(r4.y) * P.z)), asuint((asfloat(r4.z) * P.z)));
            r6.x = uint1(r1.y);
            r6.y = uint1(r3.x);
            r6.z = uint1(r2.y);
            r5.xyz = uint3(asuint((P.y * asfloat(r6.x) + asfloat(r5.x))), asuint((P.y * asfloat(r6.y) + asfloat(r5.y))), asuint((P.y * asfloat(r6.z) + asfloat(r5.z))));
            r3.x = uint1(r1.x);
            r3.z = uint1(r2.x);
            r1.xyz = uint3(asuint((P.x * asfloat(r3.x) + asfloat(r5.x))), asuint((P.x * asfloat(r3.y) + asfloat(r5.y))), asuint((P.x * asfloat(r3.z) + asfloat(r5.z))));
            r5.xyz = uint3(asuint(((-Cam.x) + 0.0)), asuint(((-Cam.y) + 0.0)), asuint(((-Cam.z) + 0.0)));
            r2.x = uint1(r1.w);
            r2.y = uint1(r3.w);
            r2.xyz = uint3(asuint((asfloat(r2.x) + asfloat(r5.x))), asuint((asfloat(r2.y) + asfloat(r5.y))), asuint((asfloat(r2.z) + asfloat(r5.z))));
            r1.xyz = uint3(asuint((asfloat(r1.x) + asfloat(r2.x))), asuint((asfloat(r1.y) + asfloat(r2.y))), asuint((asfloat(r1.z) + asfloat(r2.z))));
            r2.xyz = uint3(asuint((asfloat(r1.x) + (-(-Cam.x)))), asuint((asfloat(r1.y) + (-(-Cam.y)))), asuint((asfloat(r1.z) + (-(-Cam.z)))));
            r0.y = uint1(asuint((T * (0.0625))));
            r0.w = uint1((asfloat(r0.y) >= (-asfloat(r0.y)) ? 0xffffffffu : 0u));
            r0.y = uint1(asuint(frac(abs(asfloat(r0.y)))));
            r0.y = uint1(asuint((r0.w != 0u ? asfloat(r0.y) : (-asfloat(r0.y)))));
            r0.y = uint1(asuint((asfloat(r0.y) * (16.0))));
            o2.zw = float2((asfloat(r0.y) * _M6.z + UA.x), (asfloat(r0.y) * _M6.w + UA.y));
            r0.y = uint1(asuint((T / _M7.x)));
            r0.w = uint1((asfloat(r0.y) >= (-asfloat(r0.y)) ? 0xffffffffu : 0u));
            r0.y = uint1(asuint(frac(abs(asfloat(r0.y)))));
            r0.y = uint1(asuint((r0.w != 0u ? asfloat(r0.y) : (-asfloat(r0.y)))));
            r0.y = uint1(asuint((asfloat(r0.y) * _M7.x)));
            r0.yw = uint2(asuint((asfloat(r0.y) * _M7.y + UA.x)), asuint((asfloat(r0.y) * _M7.z + UA.y)));
            o3.xy = float2((asfloat(r0.y) * _M7.w), (asfloat(r0.w) * _M7.w));
            r2.xyz = uint3(asuint((asfloat(r2.x) + (-Cam.x))), asuint((asfloat(r2.y) + (-Cam.y))), asuint((asfloat(r2.z) + (-Cam.z))));
            r0.y = uint1(asuint((asfloat(r2.x) * asfloat(r2.x) + asfloat(r2.y) * asfloat(r2.y) + asfloat(r2.z) * asfloat(r2.z))));
            r0.y = uint1(asuint(sqrt(asfloat(r0.y))));
            r0.w = uint1(asuint((asfloat(r0.y) + (-_M0.y))));
            r0.w = uint1(asuint((asfloat(r0.w) * _M0.z)));
            r1.w = uint1(((0.00001) < asfloat(r0.y) ? 0xffffffffu : 0u));
            r0.y = uint1(((0.0) >= asfloat(r0.y) ? 0xffffffffu : 0u));
            r0.y = uint1((r0.y != 0u ? (asuint(1.0)) : r0.w));
            o3.z = float1(asfloat((r1.w != 0u ? r0.y : r0.w)));
            o2.xy = float2(asfloat(asuint(UA.x)), asfloat(asuint(UA.y)));
            o3.w = float1(asfloat((0u)));
            z.u0 = o2; z.u1 = o3;
        }
        #include "../GameVertex.hlsl"
        float4 Done(V i, float4 c) { return float4(max(0, c.rgb) * Fog(i), 1); }
        float4 f(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float T = _Time.y; float3 Cam = UE(GetCameraPositionWS()); float Dist = i.cs.w * 100, W_ = 0; Screen = i.cs.xy / _ScaledScreenParams.xy; uint Face = IS_FRONT_VFACE(face, 0xffffffffu, 0u); float3 Sun = UEn(_MainLightPosition.xyz), Fwd = UEn(-UNITY_MATRIX_V[2].xyz); const float4 DepthZ = float4(0, 0, 1, 0); 
                float4 v0 = float4(i.tg, 0); float4 v1 = float4(i.nm.xyz, i.nm.w); float4 v2 = i.u0; float4 v3 = i.u1; float4 v4 = (float4)0; float4 v5 = (float4)0; float4 v6 = float4(0, 0, 0, 1); float4 v7 = float4(i.ws - Cam, 0); float4 v8 = float4(i.cs.xy, i.cs.z, Dist); float4 v99 = float4(i.ws - Cam, 1), o0 = 0; uint4 r0 = 0; uint4 r1 = 0; uint4 r2 = 0; uint4 r3 = 0; uint4 r4 = 0; uint4 r5 = 0; uint4 r6 = 0; uint4 r7 = 0;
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
                r1.xyz = uint3(asuint((asfloat(r1.y) + (-asfloat(r3.x)))), asuint((asfloat(r1.z) + (-asfloat(r3.y)))), asuint((asfloat(r1.w) + (-asfloat(r3.z)))));
                r3.xyz = uint3(asuint(((-_M1.x) + _M2.x)), asuint(((-_M1.y) + _M2.y)), asuint(((-_M1.z) + _M2.z)));
                r3.xyz = uint3(asuint((_M1.w * asfloat(r3.x) + _M1.x)), asuint((_M1.w * asfloat(r3.y) + _M1.y)), asuint((_M1.w * asfloat(r3.z) + _M1.z)));
                r1.w = uint1(((0.00000002980233) >= v2.y ? 0xffffffffu : 0u));
                r2.w = uint1(asuint(log2(v2.y)));
                r2.w = uint1(asuint((asfloat(r2.w) * _M2.w)));
                r2.w = uint1(asuint(exp2(asfloat(r2.w))));
                r1.w = uint1((r1.w != 0u ? (0u) : r2.w));
                r4.xy = uint2(asuint((v2.z * _M3.x)), asuint((v2.w * _M3.y)));
                r4.xy = uint2(asuint((asfloat(r4.x) + _M3.z)), asuint((asfloat(r4.y) + _M3.w)));
                float4 q0 = S2A(float2(asfloat(r4.x), asfloat(r4.y))); r2.w = uint1(asuint(q0.x));
                float4 q1 = S3A(float2(v3.x, v3.y)); r3.w = uint1(asuint(q1.x));
                r2.w = uint1(asuint((asfloat(r2.w) * asfloat(r3.w))));
                r3.w = uint1(asuint(((-_M4.y) + _M4.x)));
                r2.w = uint1(asuint((asfloat(r2.w) * asfloat(r3.w))));
                r2.w = uint1(asuint(saturate((asfloat(r2.w) + _M4.y))));
                r2.w = uint1(asuint(max(asfloat(r2.w), _M4.z)));
                r2.w = uint1(asuint(min(asfloat(r2.w), _M4.w)));
                r2.w = uint1(asuint((asfloat(r2.w) * _M5.x)));
                r1.w = uint1(asuint((asfloat(r1.w) + (-asfloat(r2.w)))));
                r1.w = uint1(asuint((asfloat(r1.w) * _M5.y)));
                r2.w = uint1(((0.00000002980233) >= asfloat(r1.w) ? 0xffffffffu : 0u));
                r1.w = uint1(asuint(log2(asfloat(r1.w))));
                r1.w = uint1(asuint((asfloat(r1.w) * _M5.z)));
                r1.w = uint1(asuint(exp2(asfloat(r1.w))));
                r1.w = uint1(asuint((asfloat(r1.w) * v3.z)));
                r1.w = uint1((r2.w != 0u ? (0u) : r1.w));
                r2.w = uint1(asuint((asfloat(r1.w) + (-_M5.w))));
                r2.w = uint1((asfloat(r2.w) < (0.0) ? 0xffffffffu : 0u));
                if (r2.w != 0u) discard;
                r4.w = uint1(asuint(saturate((asfloat(r1.w) * _M6.x))));
                r1.w = uint1(((0.0) < 0.0 ? 0xffffffffu : 0u));
                if (r1.w != 0u) {
                r1.w = uint1((0.0 == (0.0) ? 0xffffffffu : 0u));
                r2.w = uint1((asuint(0.0) & (32u)));
                r2.w = uint1(((0u) >= r2.w ? 0xffffffffu : 0u));
                r1.w = uint1((r1.w & r2.w));
                if (r1.w == 0u) {
                r5.xyz = uint3(asuint((asfloat(r2.x) + (-0.0))), asuint((asfloat(r2.y) + (-0.0))), asuint((asfloat(r2.z) + (-0.0))));
                r6.xyz = uint3(asuint(((-asfloat(r2.x)) + asfloat(r5.x))), asuint(((-asfloat(r2.y)) + asfloat(r5.y))), asuint(((-asfloat(r2.z)) + asfloat(r5.z))));
                r7.xyz = uint3(asuint((asfloat(r5.x) + (-asfloat(r6.x)))), asuint((asfloat(r5.y) + (-asfloat(r6.y)))), asuint((asfloat(r5.z) + (-asfloat(r6.z)))));
                r7.xyz = uint3(asuint((asfloat(r2.x) + (-asfloat(r7.x)))), asuint((asfloat(r2.y) + (-asfloat(r7.y)))), asuint((asfloat(r2.z) + (-asfloat(r7.z)))));
                r6.xyz = uint3(asuint(((-asfloat(r6.x)) + (-0.0))), asuint(((-asfloat(r6.y)) + (-0.0))), asuint(((-asfloat(r6.z)) + (-0.0))));
                r6.xyz = uint3(asuint((asfloat(r6.x) + asfloat(r7.x))), asuint((asfloat(r6.y) + asfloat(r7.y))), asuint((asfloat(r6.z) + asfloat(r7.z))));
                r6.xyz = uint3(asuint((asfloat(r1.x) + asfloat(r6.x))), asuint((asfloat(r1.y) + asfloat(r6.y))), asuint((asfloat(r1.z) + asfloat(r6.z))));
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
                r0.x = uint1(asuint(0.0));
                r1.w = uint1(asuint(0.0));
                } else {
                r0.x = uint1(asuint(0.0));
                r1.w = uint1(asuint(0.0));
                }
                r1.w = uint1(asuint(((-asfloat(r1.w)) + v8.w)));
                r1.w = uint1(asuint(saturate((asfloat(r1.w) * (100000000.0)))));
                r0.x = uint1(asuint((asfloat(r0.x) + (-1.0))));
                r0.x = uint1(asuint((asfloat(r1.w) * asfloat(r0.x) + (1.0))));
                r0.x = uint1(asuint((asfloat(r0.x) * v6.w)));
                } else {
                r0.x = uint1((asuint(1.0)));
                }
                } else {
                r0.x = uint1(asuint(v6.w));
                }
                r4.xyz = uint3(asuint(max(asfloat(r3.x), (0.0))), asuint(max(asfloat(r3.y), (0.0))), asuint(max(asfloat(r3.z), (0.0))));
                r1.w = uint1(((0.0) < 0.0 ? 0xffffffffu : 0u));
                if (r1.w != 0u) {
                r3.xyz = uint3(asuint((0.0 * (2097152.0))), asuint((0.0 * (2097152.0))), asuint((0.0 * (2097152.0))));
                r5.xyz = uint3(asuint((asfloat(r3.x) + 0.0)), asuint((asfloat(r3.y) + 0.0)), asuint((asfloat(r3.z) + 0.0)));
                r3.xyz = uint3(asuint(((-asfloat(r3.x)) + asfloat(r5.x))), asuint(((-asfloat(r3.y)) + asfloat(r5.y))), asuint(((-asfloat(r3.z)) + asfloat(r5.z))));
                r3.xyz = uint3(asuint(((-asfloat(r3.x)) + 0.0)), asuint(((-asfloat(r3.y)) + 0.0)), asuint(((-asfloat(r3.z)) + 0.0)));
                r5.xyz = uint3(asuint((asfloat(r2.x) + (-asfloat(r5.x)))), asuint((asfloat(r2.y) + (-asfloat(r5.y)))), asuint((asfloat(r2.z) + (-asfloat(r5.z)))));
                r3.xyz = uint3(asuint((asfloat(r1.x) + (-asfloat(r3.x)))), asuint((asfloat(r1.y) + (-asfloat(r3.y)))), asuint((asfloat(r1.z) + (-asfloat(r3.z)))));
                r3.xyz = uint3(asuint((asfloat(r3.x) + asfloat(r5.x))), asuint((asfloat(r3.y) + asfloat(r5.y))), asuint((asfloat(r3.z) + asfloat(r5.z))));
                r5.x = uint1(asuint((0.0 + (1.0))));
                r5.y = uint1(asuint((0.0 + (1.0))));
                r5.z = uint1(asuint((0.0 + (1.0))));
                r3.xyz = uint3((asfloat(r5.x) < abs(asfloat(r3.x)) ? 0xffffffffu : 0u), (asfloat(r5.y) < abs(asfloat(r3.y)) ? 0xffffffffu : 0u), (asfloat(r5.z) < abs(asfloat(r3.z)) ? 0xffffffffu : 0u));
                r1.w = uint1((r3.y | r3.x));
                r1.w = uint1((r3.z | r1.w));
                if (r1.w != 0u) {
                r2.xyz = uint3(asuint((asfloat(r2.x) * (0.000015258789))), asuint((asfloat(r2.y) * (0.000015258789))), asuint((asfloat(r2.z) * (0.000015258789))));
                r1.xyz = uint3(asuint((asfloat(r1.x) * (0.000015258789))), asuint((asfloat(r1.y) * (0.000015258789))), asuint((asfloat(r1.z) * (0.000015258789))));
                r2.xyz = uint3(asuint(frac(asfloat(r2.x))), asuint(frac(asfloat(r2.y))), asuint(frac(asfloat(r2.z))));
                r1.xyz = uint3(asuint(frac(asfloat(r1.x))), asuint(frac(asfloat(r1.y))), asuint(frac(asfloat(r1.z))));
                r1.xyz = uint3(asuint((asfloat(r1.x) + asfloat(r2.x))), asuint((asfloat(r1.y) + asfloat(r2.y))), asuint((asfloat(r1.z) + asfloat(r2.z))));
                r1.xyz = uint3(asuint(frac(asfloat(r1.x))), asuint(frac(asfloat(r1.y))), asuint(frac(asfloat(r1.z))));
                r1.xyz = uint3(asuint((asfloat(r1.x) * (65536.0))), asuint((asfloat(r1.y) * (65536.0))), asuint((asfloat(r1.z) * (65536.0))));
                r1.x = uint1(asuint((asfloat(r1.x) * (0.001154) + asfloat(r1.y) * (0.001154) + asfloat(r1.z) * (0.001154))));
                r1.x = uint1(asuint(frac(asfloat(r1.x))));
                r1.x = uint1(((0.5) < asfloat(r1.x) ? 0xffffffffu : 0u));
                r4.xyz = uint3((r1.x != 0u ? (0u) : (asuint(1.0))), (r1.x != 0u ? (asuint(1.0)) : (asuint(1.0))), (r1.x != 0u ? (asuint(1.0)) : (0u)));
                r4.w = uint1((asuint(1.0)));
                } else {
                r1.x = uint1(((0.0) < 0.0 ? 0xffffffffu : 0u));
                r0.yzw = uint3(asuint((asfloat(r0.y) + (-v7.x))), asuint((asfloat(r0.z) + (-v7.y))), asuint((asfloat(r0.w) + (-v7.z))));
                r0.z = uint1(asuint(max(abs(asfloat(r0.w)), abs(asfloat(r0.z)))));
                r0.y = uint1(asuint(max(asfloat(r0.z), abs(asfloat(r0.y)))));
                r0.y = uint1(asuint((asfloat(r0.y) + (-0.0))));
                r0.y = uint1(asuint((abs(asfloat(r0.y)) * (20.0))));
                r0.y = uint1(asuint(min(asfloat(r0.y), (1.0))));
                r0.y = uint1(asuint(((-asfloat(r0.y)) + (1.0))));
                r2.yzw = uint3(asuint((asfloat(r0.y) * (1.0))), asuint((asfloat(r0.y) * (0.0))), asuint((asfloat(r0.y) * (1.0))));
                r0.y = uint1(((0.0) < asfloat(r0.y) ? 0xffffffffu : 0u));
                r2.x = uint1(asuint(float(asint((0u-r0.y)))));
                r4.xyzw = uint4((r1.x != 0u ? r2.y : r4.x), (r1.x != 0u ? r2.z : r4.y), (r1.x != 0u ? r2.w : r4.z), (r1.x != 0u ? r2.x : r4.w));
                }
                }
                r0.xyz = uint3(asuint((asfloat(r0.x) * asfloat(r4.x))), asuint((asfloat(r0.x) * asfloat(r4.y))), asuint((asfloat(r0.x) * asfloat(r4.z))));
                r0.xyz = uint3(asuint((asfloat(r4.w) * asfloat(r0.x))), asuint((asfloat(r4.w) * asfloat(r0.y))), asuint((asfloat(r4.w) * asfloat(r0.z))));
                r0.xyz = uint3(asuint((asfloat(r0.x) * 1.0)), asuint((asfloat(r0.y) * 1.0)), asuint((asfloat(r0.z) * 1.0)));
                o0.xyz = float3(min(asfloat(r0.x), 65504.0), min(asfloat(r0.y), 65504.0), min(asfloat(r0.z), 65504.0));
                o0.w = float1(asfloat((0u)));
                return Done(i, o0);
            }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Cull [_Cull] ZWrite Off Blend One One
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            ENDHLSL
        }
    }
}
