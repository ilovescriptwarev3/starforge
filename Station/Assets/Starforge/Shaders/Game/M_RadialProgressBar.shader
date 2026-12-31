// M_RadialProgressBar: the game's own compiled shader, translated instruction by instruction by tools/gamemat.py. Do not edit; run that instead.
Shader "Station/Game/M_RadialProgressBar"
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
             uint4 r0 = 0; float4 o4 = 0;
            o4 = float4(UA.xy, 0, 0);
            z.u0 = o4;
        }
        #include "../GameVertex.hlsl"
        float4 Done(V i, float4 c) { return float4(max(0, c.rgb) * Fog(i), 1); }
        float4 f(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float T = _Time.y; float3 Cam = UE(GetCameraPositionWS()); float Dist = i.cs.w * 100, W_ = 0; Screen = i.cs.xy / _ScaledScreenParams.xy; uint Face = IS_FRONT_VFACE(face, 0xffffffffu, 0u); float3 Sun = UEn(_MainLightPosition.xyz), Fwd = UEn(-UNITY_MATRIX_V[2].xyz); const float4 DepthZ = float4(0, 0, 1, 0); 
                float4 v0 = float4(i.tg, 0); float4 v1 = float4(i.nm.xyz, i.nm.w); float4 v2 = i.u0; float4 v3 = (float4)0; float4 v4 = float4(0, 0, 0, 1); float4 v5 = float4(i.ws - Cam, 0); float4 v6 = float4(i.cs.xy, i.cs.z, Dist); float4 v99 = float4(i.ws - Cam, 1), o0 = 0; uint4 r0 = 0; uint4 r1 = 0; uint4 r2 = 0; uint4 r3 = 0; uint4 r4 = 0; uint4 r5 = 0; uint4 r6 = 0; uint4 r7 = 0;
                r0.x = uint1((asuint(v3.x) << ((2u) & 31u)));
                r1.xyzw = uint4(asuint((v99.x * 1.0)), asuint((v99.x * 0.0)), asuint((v99.x * 0.0)), asuint((v99.x * 0.0)));
                r2.xyzw = uint4(asuint((v99.y * 0.0)), asuint((v99.y * 1.0)), asuint((v99.y * 0.0)), asuint((v99.y * 0.0)));
                r1.xyzw = uint4(asuint((asfloat(r1.x) + asfloat(r2.x))), asuint((asfloat(r1.y) + asfloat(r2.y))), asuint((asfloat(r1.z) + asfloat(r2.z))), asuint((asfloat(r1.w) + asfloat(r2.w))));
                r2.xyzw = uint4(asuint((v99.z * 0.0)), asuint((v99.z * 0.0)), asuint((v99.z * 1.0)), asuint((v99.z * 0.0)));
                r1.xyzw = uint4(asuint((asfloat(r1.x) + asfloat(r2.x))), asuint((asfloat(r1.y) + asfloat(r2.y))), asuint((asfloat(r1.z) + asfloat(r2.z))), asuint((asfloat(r1.w) + asfloat(r2.w))));
                r1.xyzw = uint4(asuint((asfloat(r1.x) + 0.0)), asuint((asfloat(r1.y) + 0.0)), asuint((asfloat(r1.z) + 0.0)), asuint((asfloat(r1.w) + 1.0)));
                r0.yzw = uint3(asuint((asfloat(r1.x) / asfloat(r1.w))), asuint((asfloat(r1.y) / asfloat(r1.w))), asuint((asfloat(r1.z) / asfloat(r1.w))));
                r1.x = uint1(asuint(v3.x));
                r1.yzw = uint3(asuint((asfloat(r0.y) + (-(-Cam.x)))), asuint((asfloat(r0.z) + (-(-Cam.y)))), asuint((asfloat(r0.w) + (-(-Cam.z)))));
                r2.xyz = uint3(asuint((0.0 * (2097152.0) + asfloat(r1.y))), asuint((0.0 * (2097152.0) + asfloat(r1.z))), asuint((0.0 * (2097152.0) + asfloat(r1.w))));
                r3.xyz = uint3(asuint(((-0.0) * (2097152.0) + asfloat(r2.x))), asuint(((-0.0) * (2097152.0) + asfloat(r2.y))), asuint(((-0.0) * (2097152.0) + asfloat(r2.z))));
                r1.xyz = uint3(asuint((asfloat(r1.y) + (-asfloat(r3.x)))), asuint((asfloat(r1.z) + (-asfloat(r3.y)))), asuint((asfloat(r1.w) + (-asfloat(r3.z)))));
                r3.xyz = uint3(asuint(((-_M0.x) + _M1.x)), asuint(((-_M0.y) + _M1.y)), asuint(((-_M0.z) + _M1.z)));
                r3.xyz = uint3(asuint((_M0.w * asfloat(r3.x) + _M0.x)), asuint((_M0.w * asfloat(r3.y) + _M0.y)), asuint((_M0.w * asfloat(r3.z) + _M0.z)));
                r4.xy = uint2(asuint((v2.x + (-0.5))), asuint((v2.y + (-0.5))));
                r5.y = uint1(asuint((asfloat(r4.x) * (-0.0000000432051) + asfloat(r4.y) * (-1.0))));
                r5.x = uint1(asuint((asfloat(r4.x) * (1.0) + asfloat(r4.y) * (-0.0000000432051))));
                r4.zw = uint2(asuint((asfloat(r5.x) * (-1.0))), asuint((asfloat(r5.y) * (1.0))));
                r1.w = uint1(asuint(min(abs(asfloat(r4.w)), abs(asfloat(r4.z)))));
                r2.w = uint1(asuint(max(abs(asfloat(r4.w)), abs(asfloat(r4.z)))));
                r2.w = uint1(asuint(((1.0) / asfloat(r2.w))));
                r1.w = uint1(asuint((asfloat(r1.w) * asfloat(r2.w))));
                r2.w = uint1(asuint((asfloat(r1.w) * asfloat(r1.w))));
                r3.w = uint1(asuint((asfloat(r2.w) * (0.0208351) + (-0.085133))));
                r3.w = uint1(asuint((asfloat(r2.w) * asfloat(r3.w) + (0.180141))));
                r3.w = uint1(asuint((asfloat(r2.w) * asfloat(r3.w) + (-0.3302995))));
                r2.w = uint1(asuint((asfloat(r2.w) * asfloat(r3.w) + (0.999866))));
                r3.w = uint1(asuint((asfloat(r1.w) * asfloat(r2.w))));
                r5.x = uint1((abs(asfloat(r4.w)) < abs(asfloat(r4.z)) ? 0xffffffffu : 0u));
                r3.w = uint1(asuint((asfloat(r3.w) * (-2.0) + (1.5707964))));
                r3.w = uint1((r5.x & r3.w));
                r1.w = uint1(asuint((asfloat(r1.w) * asfloat(r2.w) + asfloat(r3.w))));
                r2.w = uint1((asfloat(r4.w) < (-asfloat(r4.w)) ? 0xffffffffu : 0u));
                r2.w = uint1((r2.w & (0xc0490fdbu)));
                r1.w = uint1(asuint((asfloat(r1.w) + asfloat(r2.w))));
                r2.w = uint1(asuint(min(asfloat(r4.w), asfloat(r4.z))));
                r3.w = uint1(asuint(max(asfloat(r4.w), asfloat(r4.z))));
                r2.w = uint1((asfloat(r2.w) < (-asfloat(r2.w)) ? 0xffffffffu : 0u));
                r3.w = uint1((asfloat(r3.w) >= (-asfloat(r3.w)) ? 0xffffffffu : 0u));
                r2.w = uint1((r2.w & r3.w));
                r1.w = uint1(asuint((r2.w != 0u ? (-asfloat(r1.w)) : asfloat(r1.w))));
                r1.w = uint1(asuint((asfloat(r1.w) * (0.15915495))));
                r1.w = uint1(asuint(frac(asfloat(r1.w))));
                r1.w = uint1(asuint((asfloat(r1.w) + _M1.w)));
                r1.w = uint1(asuint(floor(asfloat(r1.w))));
                r2.w = uint1(asuint((asfloat(r4.x) * asfloat(r4.x) + asfloat(r4.y) * asfloat(r4.y))));
                r2.w = uint1(asuint(sqrt(asfloat(r2.w))));
                r3.w = uint1(asuint(((-asfloat(r2.w)) * (2.0) + (1.0))));
                r4.x = uint1(asuint((asfloat(r3.w) * (60.0))));
                r4.x = uint1(asuint((asfloat(r4.x) * asfloat(r4.x))));
                r4.x = uint1(asuint((asfloat(r4.x) * (1.4426951))));
                r4.x = uint1(asuint(exp2(asfloat(r4.x))));
                r4.x = uint1(asuint(((1.0) / asfloat(r4.x))));
                r4.y = uint1(((0.00001) < abs(asfloat(r3.w)) ? 0xffffffffu : 0u));
                r3.w = uint1((asfloat(r3.w) >= (0.0) ? 0xffffffffu : 0u));
                r4.x = uint1(asuint(((-asfloat(r4.x)) + (1.0))));
                r3.w = uint1((r3.w & r4.x));
                r3.w = uint1((r3.w & r4.y));
                r2.w = uint1(asuint(((-asfloat(r2.w)) * _M2.x + (1.0))));
                r4.x = uint1(asuint((asfloat(r2.w) * (60.0))));
                r4.x = uint1(asuint((asfloat(r4.x) * asfloat(r4.x))));
                r4.x = uint1(asuint((asfloat(r4.x) * (1.4426951))));
                r4.x = uint1(asuint(exp2(asfloat(r4.x))));
                r4.x = uint1(asuint(((1.0) / asfloat(r4.x))));
                r4.y = uint1(((0.00001) < abs(asfloat(r2.w)) ? 0xffffffffu : 0u));
                r2.w = uint1((asfloat(r2.w) >= (0.0) ? 0xffffffffu : 0u));
                r4.x = uint1(asuint(((-asfloat(r4.x)) + (1.0))));
                r2.w = uint1(asuint((r2.w != 0u ? (-asfloat(r4.x)) : (-0.0))));
                r2.w = uint1((r4.y != 0u ? r2.w : (asuint(-0.0))));
                r2.w = uint1(asuint((asfloat(r2.w) + asfloat(r3.w))));
                r4.w = uint1(asuint(saturate((asfloat(r1.w) * asfloat(r2.w)))));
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
                if (asuint(v3.x) == 0u) {
                r0.x = uint1(asuint(0.0));
                r1.w = uint1(asuint(0.0));
                } else {
                r0.x = uint1(asuint(0.0));
                r1.w = uint1(asuint(0.0));
                }
                r1.w = uint1(asuint(((-asfloat(r1.w)) + v6.w)));
                r1.w = uint1(asuint(saturate((asfloat(r1.w) * (100000000.0)))));
                r0.x = uint1(asuint((asfloat(r0.x) + (-1.0))));
                r0.x = uint1(asuint((asfloat(r1.w) * asfloat(r0.x) + (1.0))));
                r0.x = uint1(asuint((asfloat(r0.x) * v4.w)));
                } else {
                r0.x = uint1((asuint(1.0)));
                }
                } else {
                r0.x = uint1(asuint(v4.w));
                }
                r4.xyz = uint3(asuint(max(asfloat(r3.x), (0.0))), asuint(max(asfloat(r3.y), (0.0))), asuint(max(asfloat(r3.z), (0.0))));
                r1.w = uint1(((0.0) < 0.0 ? 0xffffffffu : 0u));
                if (r1.w != 0u) {
                r3.xyzw = uint4((asuint(v3.y) * (43u) + (18u)), (asuint(v3.y) * (43u) + (19u)), (asuint(v3.y) * (43u) + (17u)), (asuint(v3.y) * (43u) + (26u)));
                r5.xyz = uint3(asuint(0.0), asuint(0.0), asuint(0.0));
                r6.xyz = uint3(asuint(0.0), asuint(0.0), asuint(0.0));
                r3.x = uint1(asuint(0.0));
                r5.xyz = uint3(asuint((asfloat(r5.x) * (2097152.0))), asuint((asfloat(r5.y) * (2097152.0))), asuint((asfloat(r5.z) * (2097152.0))));
                r7.xyz = uint3(asuint((asfloat(r6.x) + asfloat(r5.x))), asuint((asfloat(r6.y) + asfloat(r5.y))), asuint((asfloat(r6.z) + asfloat(r5.z))));
                r5.xyz = uint3(asuint(((-asfloat(r5.x)) + asfloat(r7.x))), asuint(((-asfloat(r5.y)) + asfloat(r7.y))), asuint(((-asfloat(r5.z)) + asfloat(r7.z))));
                r5.xyz = uint3(asuint(((-asfloat(r5.x)) + asfloat(r6.x))), asuint(((-asfloat(r5.y)) + asfloat(r6.y))), asuint(((-asfloat(r5.z)) + asfloat(r6.z))));
                r3.y = uint1(asuint(0.0));
                r6.xy = uint2((asuint(v3.y) * (43u) + (27u)), (asuint(v3.y) * (43u) + (32u)));
                r3.z = uint1(asuint(0.0));
                r1.w = uint1(asuint(0.0));
                r6.xyz = uint3(asuint((asfloat(r2.x) + (-asfloat(r7.x)))), asuint((asfloat(r2.y) + (-asfloat(r7.y)))), asuint((asfloat(r2.z) + (-asfloat(r7.z)))));
                r5.xyz = uint3(asuint((asfloat(r1.x) + (-asfloat(r5.x)))), asuint((asfloat(r1.y) + (-asfloat(r5.y)))), asuint((asfloat(r1.z) + (-asfloat(r5.z)))));
                r5.xyz = uint3(asuint((asfloat(r5.x) + asfloat(r6.x))), asuint((asfloat(r5.y) + asfloat(r6.y))), asuint((asfloat(r5.z) + asfloat(r6.z))));
                r3.xyz = uint3(asuint((asfloat(r3.x) + (1.0))), asuint((asfloat(r3.y) + (1.0))), asuint((asfloat(r3.z) + (1.0))));
                r3.xyz = uint3((asfloat(r3.x) < abs(asfloat(r5.x)) ? 0xffffffffu : 0u), (asfloat(r3.y) < abs(asfloat(r5.y)) ? 0xffffffffu : 0u), (asfloat(r3.z) < abs(asfloat(r5.z)) ? 0xffffffffu : 0u));
                r2.w = uint1((r3.y | r3.x));
                r2.w = uint1((r3.z | r2.w));
                if (r2.w != 0u) {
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
                r1.x = uint1(((0.0) < asfloat(r1.w) ? 0xffffffffu : 0u));
                r0.yzw = uint3(asuint((asfloat(r0.y) + (-v5.x))), asuint((asfloat(r0.z) + (-v5.y))), asuint((asfloat(r0.w) + (-v5.z))));
                r0.z = uint1(asuint(max(abs(asfloat(r0.w)), abs(asfloat(r0.z)))));
                r0.y = uint1(asuint(max(asfloat(r0.z), abs(asfloat(r0.y)))));
                r0.y = uint1(asuint(((-asfloat(r1.w)) + asfloat(r0.y))));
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
