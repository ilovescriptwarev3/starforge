// M_GrabBubbleWithOutlineDepthTest: the game's own compiled shader, translated instruction by instruction by tools/gamemat.py. Do not edit; run that instead.
Shader "Station/Game/M_GrabBubbleWithOutlineDepthTest"
{
    Properties
    {
        _M0("Value 0", Vector) = (0,0,0,0)
        _M1("Value 1", Vector) = (0,0,0,0)
        _M2("Value 2", Vector) = (0,0,0,0)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        HLSLINCLUDE
        #pragma target 4.5
        #include "../GameCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _M0; float4 _M1; float4 _M2; float _Cull;
        CBUFFER_END
        
        void GameUV(float3 P, float4 NM, float4 TG, float4 UA, float4 UB, float3 Cam, float T, inout V z)
        {
            
            
            
        }
        #include "../GameVertex.hlsl"
        float4 Done(V i, float4 c) { return float4(max(0, c.rgb) * Fog(i), 1); }
        float4 f(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float T = _Time.y; float3 Cam = UE(GetCameraPositionWS()); float Dist = i.cs.w * 100, W_ = 0; Screen = i.cs.xy / _ScaledScreenParams.xy; uint Face = IS_FRONT_VFACE(face, 0xffffffffu, 0u); float3 Sun = UEn(_MainLightPosition.xyz), Fwd = UEn(-UNITY_MATRIX_V[2].xyz); const float4 DepthZ = float4(0, 0, 1, 0); 
                float4 v0 = float4(i.tg, 0); float4 v1 = float4(i.nm.xyz, i.nm.w); float4 v2 = (float4)0; float4 v3 = (float4)0; float4 v4 = float4(0, 0, 0, 1); float4 v5 = float4(i.ws - Cam, 0); float4 v6 = float4(i.cs.xy, i.cs.z, Dist); float4 v99 = float4(i.ws - Cam, 1), o0 = 0; uint4 r0 = 0; uint4 r1 = 0; uint4 r2 = 0; uint4 r3 = 0; uint4 r4 = 0; uint4 r5 = 0; uint4 r6 = 0; uint4 r7 = 0;
                r0.x = uint1((asuint(v2.x) << ((2u) & 31u)));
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
                r1.w = uint1(asuint(v2.x));
                r2.xyz = uint3(asuint((asfloat(r1.x) + (-(-Cam.x)))), asuint((asfloat(r1.y) + (-(-Cam.y)))), asuint((asfloat(r1.z) + (-(-Cam.z)))));
                r3.xyz = uint3(asuint((0.0 * (2097152.0) + asfloat(r2.x))), asuint((0.0 * (2097152.0) + asfloat(r2.y))), asuint((0.0 * (2097152.0) + asfloat(r2.z))));
                r4.xyz = uint3(asuint(((-0.0) * (2097152.0) + asfloat(r3.x))), asuint(((-0.0) * (2097152.0) + asfloat(r3.y))), asuint(((-0.0) * (2097152.0) + asfloat(r3.z))));
                r2.xyz = uint3(asuint((asfloat(r2.x) + (-asfloat(r4.x)))), asuint((asfloat(r2.y) + (-asfloat(r4.y)))), asuint((asfloat(r2.z) + (-asfloat(r4.z)))));
                r2.w = uint1((0.0 >= (1.0) ? 0xffffffffu : 0u));
                r3.w = uint1(asuint(((-asfloat(r1.x)) * (-asfloat(r1.x)) + (-asfloat(r1.y)) * (-asfloat(r1.y)) + (-asfloat(r1.z)) * (-asfloat(r1.z)))));
                r3.w = uint1(asuint(rsqrt(asfloat(r3.w))));
                r4.xyz = uint3(asuint(((-asfloat(r1.x)) * asfloat(r3.w))), asuint(((-asfloat(r1.y)) * asfloat(r3.w))), asuint(((-asfloat(r1.z)) * asfloat(r3.w))));
                r4.xyz = uint3(asuint((r2.w != 0u ? (-Fwd.x) : asfloat(r4.x))), asuint((r2.w != 0u ? (-Fwd.y) : asfloat(r4.y))), asuint((r2.w != 0u ? (-Fwd.z) : asfloat(r4.z))));
                r5.xyz = uint3(asuint(((0.0) * 1.0 + 0.0)), asuint(((0.0) * 1.0 + 0.0)), asuint(((1.0) * 1.0 + 0.0)));
                r2.w = uint1(asuint((asfloat(r5.x) * asfloat(r5.x) + asfloat(r5.y) * asfloat(r5.y) + asfloat(r5.z) * asfloat(r5.z))));
                r2.w = uint1(asuint(rsqrt(asfloat(r2.w))));
                r5.xyz = uint3(asuint((asfloat(r2.w) * asfloat(r5.x))), asuint((asfloat(r2.w) * asfloat(r5.y))), asuint((asfloat(r2.w) * asfloat(r5.z))));
                r0.yzw = uint3(asuint((asfloat(r0.y) * asfloat(r5.y))), asuint((asfloat(r0.z) * asfloat(r5.y))), asuint((asfloat(r0.w) * asfloat(r5.y))));
                r0.yzw = uint3(asuint((asfloat(r5.x) * v0.x + asfloat(r0.y))), asuint((asfloat(r5.x) * v0.y + asfloat(r0.z))), asuint((asfloat(r5.x) * v0.z + asfloat(r0.w))));
                r0.yzw = uint3(asuint((asfloat(r5.z) * v1.x + asfloat(r0.y))), asuint((asfloat(r5.z) * v1.y + asfloat(r0.z))), asuint((asfloat(r5.z) * v1.z + asfloat(r0.w))));
                r2.w = uint1(asuint((asfloat(r0.y) * asfloat(r0.y) + asfloat(r0.z) * asfloat(r0.z) + asfloat(r0.w) * asfloat(r0.w))));
                r2.w = uint1(asuint(rsqrt(asfloat(r2.w))));
                r0.yzw = uint3(asuint((asfloat(r0.y) * asfloat(r2.w))), asuint((asfloat(r0.z) * asfloat(r2.w))), asuint((asfloat(r0.w) * asfloat(r2.w))));
                r5.xyz = uint3(asuint(((-_M0.x) + _M1.x)), asuint(((-_M0.y) + _M1.y)), asuint(((-_M0.z) + _M1.z)));
                r5.xyz = uint3(asuint((_M0.w * asfloat(r5.x) + _M0.x)), asuint((_M0.w * asfloat(r5.y) + _M0.y)), asuint((_M0.w * asfloat(r5.z) + _M0.z)));
                r0.y = uint1(asuint((asfloat(r0.y) * asfloat(r4.x) + asfloat(r0.z) * asfloat(r4.y) + asfloat(r0.w) * asfloat(r4.z))));
                r0.y = uint1(asuint(max(asfloat(r0.y), (0.0))));
                r0.y = uint1(asuint(((-asfloat(r0.y)) + (1.0))));
                r4.xyz = uint3(asuint(((-0.0) + 0.0)), asuint(((-0.0) + 0.0)), asuint(((-0.0) + 0.0)));
                r6.xyz = uint3(asuint(((-0.0) + Cam.x)), asuint(((-0.0) + Cam.y)), asuint(((-0.0) + Cam.z)));
                r4.xyz = uint3(asuint((asfloat(r4.x) * (2097152.0) + asfloat(r6.x))), asuint((asfloat(r4.y) * (2097152.0) + asfloat(r6.y))), asuint((asfloat(r4.z) * (2097152.0) + asfloat(r6.z))));
                r0.z = uint1(asuint((asfloat(r4.x) * asfloat(r4.x) + asfloat(r4.y) * asfloat(r4.y) + asfloat(r4.z) * asfloat(r4.z))));
                r0.z = uint1(asuint(sqrt(asfloat(r0.z))));
                r0.z = uint1(asuint((asfloat(r0.z) + _M1.w)));
                r0.z = uint1(asuint(saturate((asfloat(r0.z) * _M2.x))));
                r0.w = uint1(asuint((asfloat(r0.z) * (0.7))));
                r0.y = uint1(asuint(max(abs(asfloat(r0.y)), (0.0001))));
                r0.y = uint1(asuint(log2(asfloat(r0.y))));
                r0.y = uint1(asuint((asfloat(r0.y) * asfloat(r0.w))));
                r0.y = uint1(asuint(exp2(asfloat(r0.y))));
                r0.y = uint1(asuint((asfloat(r0.y) * (3.251116) + (-2.251116))));
                r0.w = uint1(asuint(((-_M2.z) + _M2.y)));
                r0.z = uint1(asuint((asfloat(r0.z) * asfloat(r0.w) + _M2.z)));
                r4.w = uint1(asuint(saturate((asfloat(r0.z) * asfloat(r0.y)))));
                r0.y = uint1(((0.0) < 0.0 ? 0xffffffffu : 0u));
                if (r0.y != 0u) {
                r0.y = uint1((0.0 == (0.0) ? 0xffffffffu : 0u));
                r0.z = uint1((asuint(0.0) & (32u)));
                r0.z = uint1(((0u) >= r0.z ? 0xffffffffu : 0u));
                r0.y = uint1((r0.z & r0.y));
                if (r0.y == 0u) {
                r0.yzw = uint3(asuint((asfloat(r3.x) + (-0.0))), asuint((asfloat(r3.y) + (-0.0))), asuint((asfloat(r3.z) + (-0.0))));
                r6.xyz = uint3(asuint(((-asfloat(r3.x)) + asfloat(r0.y))), asuint(((-asfloat(r3.y)) + asfloat(r0.z))), asuint(((-asfloat(r3.z)) + asfloat(r0.w))));
                r7.xyz = uint3(asuint((asfloat(r0.y) + (-asfloat(r6.x)))), asuint((asfloat(r0.z) + (-asfloat(r6.y)))), asuint((asfloat(r0.w) + (-asfloat(r6.z)))));
                r7.xyz = uint3(asuint((asfloat(r3.x) + (-asfloat(r7.x)))), asuint((asfloat(r3.y) + (-asfloat(r7.y)))), asuint((asfloat(r3.z) + (-asfloat(r7.z)))));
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
                if (asuint(v2.x) == 0u) {
                r0.x = uint1(asuint(0.0));
                r0.y = uint1(asuint(0.0));
                } else {
                r0.x = uint1(asuint(0.0));
                r0.y = uint1(asuint(0.0));
                }
                r0.y = uint1(asuint(((-asfloat(r0.y)) + v6.w)));
                r0.y = uint1(asuint(saturate((asfloat(r0.y) * (100000000.0)))));
                r0.x = uint1(asuint((asfloat(r0.x) + (-1.0))));
                r0.x = uint1(asuint((asfloat(r0.y) * asfloat(r0.x) + (1.0))));
                r0.x = uint1(asuint((asfloat(r0.x) * v4.w)));
                } else {
                r0.x = uint1((asuint(1.0)));
                }
                } else {
                r0.x = uint1(asuint(v4.w));
                }
                r4.xyz = uint3(asuint(max(asfloat(r5.x), (0.0))), asuint(max(asfloat(r5.y), (0.0))), asuint(max(asfloat(r5.z), (0.0))));
                r0.y = uint1(((0.0) < 0.0 ? 0xffffffffu : 0u));
                if (r0.y != 0u) {
                r0.yzw = uint3(asuint((0.0 * (2097152.0))), asuint((0.0 * (2097152.0))), asuint((0.0 * (2097152.0))));
                r5.xyz = uint3(asuint((asfloat(r0.y) + 0.0)), asuint((asfloat(r0.z) + 0.0)), asuint((asfloat(r0.w) + 0.0)));
                r0.yzw = uint3(asuint(((-asfloat(r0.y)) + asfloat(r5.x))), asuint(((-asfloat(r0.z)) + asfloat(r5.y))), asuint(((-asfloat(r0.w)) + asfloat(r5.z))));
                r0.yzw = uint3(asuint(((-asfloat(r0.y)) + 0.0)), asuint(((-asfloat(r0.z)) + 0.0)), asuint(((-asfloat(r0.w)) + 0.0)));
                r5.xyz = uint3(asuint((asfloat(r3.x) + (-asfloat(r5.x)))), asuint((asfloat(r3.y) + (-asfloat(r5.y)))), asuint((asfloat(r3.z) + (-asfloat(r5.z)))));
                r0.yzw = uint3(asuint(((-asfloat(r0.y)) + asfloat(r2.x))), asuint(((-asfloat(r0.z)) + asfloat(r2.y))), asuint(((-asfloat(r0.w)) + asfloat(r2.z))));
                r0.yzw = uint3(asuint((asfloat(r0.y) + asfloat(r5.x))), asuint((asfloat(r0.z) + asfloat(r5.y))), asuint((asfloat(r0.w) + asfloat(r5.z))));
                r5.x = uint1(asuint((0.0 + (1.0))));
                r5.y = uint1(asuint((0.0 + (1.0))));
                r5.z = uint1(asuint((0.0 + (1.0))));
                r0.yzw = uint3((asfloat(r5.x) < abs(asfloat(r0.y)) ? 0xffffffffu : 0u), (asfloat(r5.y) < abs(asfloat(r0.z)) ? 0xffffffffu : 0u), (asfloat(r5.z) < abs(asfloat(r0.w)) ? 0xffffffffu : 0u));
                r0.y = uint1((r0.z | r0.y));
                r0.y = uint1((r0.w | r0.y));
                if (r0.y != 0u) {
                r0.yzw = uint3(asuint((asfloat(r3.x) * (0.000015258789))), asuint((asfloat(r3.y) * (0.000015258789))), asuint((asfloat(r3.z) * (0.000015258789))));
                r2.xyz = uint3(asuint((asfloat(r2.x) * (0.000015258789))), asuint((asfloat(r2.y) * (0.000015258789))), asuint((asfloat(r2.z) * (0.000015258789))));
                r0.yzw = uint3(asuint(frac(asfloat(r0.y))), asuint(frac(asfloat(r0.z))), asuint(frac(asfloat(r0.w))));
                r2.xyz = uint3(asuint(frac(asfloat(r2.x))), asuint(frac(asfloat(r2.y))), asuint(frac(asfloat(r2.z))));
                r0.yzw = uint3(asuint((asfloat(r0.y) + asfloat(r2.x))), asuint((asfloat(r0.z) + asfloat(r2.y))), asuint((asfloat(r0.w) + asfloat(r2.z))));
                r0.yzw = uint3(asuint(frac(asfloat(r0.y))), asuint(frac(asfloat(r0.z))), asuint(frac(asfloat(r0.w))));
                r0.yzw = uint3(asuint((asfloat(r0.y) * (65536.0))), asuint((asfloat(r0.z) * (65536.0))), asuint((asfloat(r0.w) * (65536.0))));
                r0.y = uint1(asuint((asfloat(r0.y) * (0.001154) + asfloat(r0.z) * (0.001154) + asfloat(r0.w) * (0.001154))));
                r0.y = uint1(asuint(frac(asfloat(r0.y))));
                r0.y = uint1(((0.5) < asfloat(r0.y) ? 0xffffffffu : 0u));
                r4.xyz = uint3((r0.y != 0u ? (0u) : (asuint(1.0))), (r0.y != 0u ? (asuint(1.0)) : (asuint(1.0))), (r0.y != 0u ? (asuint(1.0)) : (0u)));
                r4.w = uint1((asuint(1.0)));
                } else {
                r0.y = uint1(((0.0) < 0.0 ? 0xffffffffu : 0u));
                r1.xyz = uint3(asuint((asfloat(r1.x) + (-v5.x))), asuint((asfloat(r1.y) + (-v5.y))), asuint((asfloat(r1.z) + (-v5.z))));
                r0.z = uint1(asuint(max(abs(asfloat(r1.z)), abs(asfloat(r1.y)))));
                r0.z = uint1(asuint(max(asfloat(r0.z), abs(asfloat(r1.x)))));
                r0.z = uint1(asuint((asfloat(r0.z) + (-0.0))));
                r0.z = uint1(asuint((abs(asfloat(r0.z)) * (20.0))));
                r0.z = uint1(asuint(min(asfloat(r0.z), (1.0))));
                r0.z = uint1(asuint(((-asfloat(r0.z)) + (1.0))));
                r1.yzw = uint3(asuint((asfloat(r0.z) * (1.0))), asuint((asfloat(r0.z) * (0.0))), asuint((asfloat(r0.z) * (1.0))));
                r0.z = uint1(((0.0) < asfloat(r0.z) ? 0xffffffffu : 0u));
                r1.x = uint1(asuint(float(asint((0u-r0.z)))));
                r4.xyzw = uint4((r0.y != 0u ? r1.y : r4.x), (r0.y != 0u ? r1.z : r4.y), (r0.y != 0u ? r1.w : r4.z), (r0.y != 0u ? r1.x : r4.w));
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
