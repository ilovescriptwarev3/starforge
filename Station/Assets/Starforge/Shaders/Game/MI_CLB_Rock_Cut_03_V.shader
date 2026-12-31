// MI_CLB_Rock_Cut_03_V: the game's own compiled shader, translated instruction by instruction by tools/gamemat.py. Do not edit; run that instead.
Shader "Station/Game/MI_CLB_Rock_Cut_03_V"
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
             uint4 r0 = 0; uint4 r1 = 0; uint4 r2 = 0; uint4 r3 = 0; float4 o3 = 0; float4 o4 = 0;
            r3.xy = uint2(asuint((UA.x * _M9.x + _M9.z)), asuint((UA.y * _M9.y + _M9.w)));
            r1.w = uint1(asuint(((-Axis(0).x) * (-Axis(0).x) + (-Axis(0).y) * (-Axis(0).y) + (-Axis(0).z) * (-Axis(0).z))));
            r3.z = uint1(asuint(sqrt(asfloat(r1.w))));
            r1.w = uint1(asuint(((-Axis(1).x) * (-Axis(1).x) + (-Axis(1).y) * (-Axis(1).y) + (-Axis(1).z) * (-Axis(1).z))));
            r3.w = uint1(asuint(sqrt(asfloat(r1.w))));
            o3.xy = float2((asfloat(r3.z) * asfloat(r3.x)), (asfloat(r3.w) * asfloat(r3.y)));
            r3.xy = uint2(asuint((UA.x * _M10.x + _M10.z)), asuint((UA.y * _M10.y + _M10.w)));
            o3.zw = float2((asfloat(r3.z) * asfloat(r3.x)), (asfloat(r3.w) * asfloat(r3.y)));
            o4.zw = float2((UA.x * _M11.x), (UA.y * _M11.x));
            o4.xy = float2(asfloat(asuint(UB.x)), asfloat(asuint(UB.y)));
            z.u0 = o3; z.u1 = o4;
        }
        #include "../GameVertex.hlsl"
        #include "../GameLit.hlsl"
        float4 f(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float T = _Time.y; float3 Cam = UE(GetCameraPositionWS()); float Dist = i.cs.w * 100, W_ = 0; Screen = i.cs.xy / _ScaledScreenParams.xy; uint Face = IS_FRONT_VFACE(face, 0xffffffffu, 0u); float3 Sun = UEn(_MainLightPosition.xyz), Fwd = UEn(-UNITY_MATRIX_V[2].xyz); const float4 DepthZ = float4(0, 0, 1, 0); 
                float4 v0 = (float4)0; float4 v1 = i.u0; float4 v2 = i.u1; float4 v3 = (float4)0; float4 v4 = float4(0, 0, 0, 1); float4 v5 = float4(i.ws - Cam, 0); float4 v6 = float4(i.cs.xy, i.cs.z, Dist); float4 v99 = float4(i.ws - Cam, 1), o0 = 0; uint4 r0 = 0; uint4 r1 = 0; uint4 r2 = 0; uint4 r3 = 0; uint4 r4 = 0; uint4 r5 = 0; uint4 r6 = 0; uint4 r7 = 0; uint4 r8 = 0; uint4 r9 = 0; uint4 r10 = 0; uint4 r11 = 0; uint4 r12 = 0; uint4 r13 = 0;
                r0.x = uint1((asuint(v3.x) << ((2u) & 31u)));
                r0.y = uint1(asuint(v3.x));
                r0.zw = uint2(asuint((v6.x + (-0.0))), asuint((v6.y + (-0.0))));
                r1.xy = uint2(asuint((asfloat(r0.z) * (1.0/_ScreenParams.x))), asuint((asfloat(r0.w) * (1.0/_ScreenParams.y))));
                r1.xy = uint2(asuint((asfloat(r1.x) + (-0.5))), asuint((asfloat(r1.y) + (-0.5))));
                r1.xy = uint2(asuint((asfloat(r1.x) * (2.0))), asuint((asfloat(r1.y) * (-2.0))));
                r1.z = uint1(asuint(v6.z));
                r1.w = uint1((asuint(1.0)));
                r2.xyzw = uint4(asuint((asfloat(r1.x) * v6.w)), asuint((asfloat(r1.y) * v6.w)), asuint((asfloat(r1.z) * v6.w)), asuint((asfloat(r1.w) * v6.w)));
                r3.xyzw = uint4(asuint((v99.x * 1.0)), asuint((v99.x * 0.0)), asuint((v99.x * 0.0)), asuint((v99.x * 0.0)));
                r4.xyzw = uint4(asuint((v99.y * 0.0)), asuint((v99.y * 1.0)), asuint((v99.y * 0.0)), asuint((v99.y * 0.0)));
                r3.xyzw = uint4(asuint((asfloat(r3.x) + asfloat(r4.x))), asuint((asfloat(r3.y) + asfloat(r4.y))), asuint((asfloat(r3.z) + asfloat(r4.z))), asuint((asfloat(r3.w) + asfloat(r4.w))));
                r4.xyzw = uint4(asuint((v99.z * 0.0)), asuint((v99.z * 0.0)), asuint((v99.z * 1.0)), asuint((v99.z * 0.0)));
                r3.xyzw = uint4(asuint((asfloat(r3.x) + asfloat(r4.x))), asuint((asfloat(r3.y) + asfloat(r4.y))), asuint((asfloat(r3.z) + asfloat(r4.z))), asuint((asfloat(r3.w) + asfloat(r4.w))));
                r3.xyzw = uint4(asuint((asfloat(r3.x) + 0.0)), asuint((asfloat(r3.y) + 0.0)), asuint((asfloat(r3.z) + 0.0)), asuint((asfloat(r3.w) + 1.0)));
                r1.xyz = uint3(asuint((asfloat(r3.x) / asfloat(r3.w))), asuint((asfloat(r3.y) / asfloat(r3.w))), asuint((asfloat(r3.z) / asfloat(r3.w))));
                r3.xyz = uint3(asuint((asfloat(r1.x) + (-(-Cam.x)))), asuint((asfloat(r1.y) + (-(-Cam.y)))), asuint((asfloat(r1.z) + (-(-Cam.z)))));
                r4.xyz = uint3(asuint((0.0 * (2097152.0) + asfloat(r3.x))), asuint((0.0 * (2097152.0) + asfloat(r3.y))), asuint((0.0 * (2097152.0) + asfloat(r3.z))));
                r5.xyz = uint3(asuint(((-0.0) * (2097152.0) + asfloat(r4.x))), asuint(((-0.0) * (2097152.0) + asfloat(r4.y))), asuint(((-0.0) * (2097152.0) + asfloat(r4.z))));
                r5.xyz = uint3(asuint((asfloat(r3.x) + (-asfloat(r5.x)))), asuint((asfloat(r3.y) + (-asfloat(r5.y)))), asuint((asfloat(r3.z) + (-asfloat(r5.z)))));
                r6.xyz = uint3(asuint((_M0.w * _M1.x)), asuint((_M0.w * _M1.y)), asuint((_M0.w * _M1.z)));
                float4 q0 = S13A(float2(v1.x, v1.y)); r7.xyz = uint3(asuint(q0.x), asuint(q0.y), asuint(q0.w));
                r8.xyz = uint3(asuint((asfloat(r7.x) * _M2.x)), asuint((asfloat(r7.x) * _M2.y)), asuint((asfloat(r7.x) * _M2.z)));
                r9.xyz = uint3(asuint((asfloat(r7.z) * _M3.x)), asuint((asfloat(r7.z) * _M3.y)), asuint((asfloat(r7.z) * _M3.z)));
                r10.xyz = uint3(asuint((asfloat(r7.y) * _M4.x)), asuint((asfloat(r7.y) * _M4.y)), asuint((asfloat(r7.y) * _M4.z)));
                float4 q1 = S14A(float2(v1.z, v1.w)); r11.xyz = uint3(asuint(q1.x), asuint(q1.y), asuint(q1.z));
                r11.xyz = uint3(asuint((asfloat(r11.x) + (-0.5))), asuint((asfloat(r11.y) + (-0.5))), asuint((asfloat(r11.z) + (-0.5))));
                r11.xyz = uint3(asuint((_M4.w * asfloat(r11.x) + (1.0))), asuint((_M4.w * asfloat(r11.y) + (1.0))), asuint((_M4.w * asfloat(r11.z) + (1.0))));
                float4 q2 = S15A(float2(v1.x, v1.y)); r12.xyz = uint3(asuint(q2.x), asuint(q2.y), asuint(q2.z));
                r12.xyz = uint3(asuint((asfloat(r12.x) + (-0.5))), asuint((asfloat(r12.y) + (-0.5))), asuint((asfloat(r12.z) + (-0.5))));
                r12.xyz = uint3(asuint((_M5.x * asfloat(r12.x) + (1.0))), asuint((_M5.x * asfloat(r12.y) + (1.0))), asuint((_M5.x * asfloat(r12.z) + (1.0))));
                r13.xyz = uint3(asuint((asfloat(r11.x) * asfloat(r12.x))), asuint((asfloat(r11.y) * asfloat(r12.y))), asuint((asfloat(r11.z) * asfloat(r12.z))));
                r3.w = uint1((0.0 >= (1.0) ? 0xffffffffu : 0u));
                r4.w = uint1(asuint((asfloat(r2.z) * DepthZ.x + DepthZ.y)));
                r2.z = uint1(asuint((asfloat(r2.z) * DepthZ.z + (-DepthZ.w))));
                r2.z = uint1(asuint(((1.0) / asfloat(r2.z))));
                r2.z = uint1(asuint((asfloat(r2.z) + asfloat(r4.w))));
                r2.z = uint1((r3.w != 0u ? r2.z : r2.w));
                r2.z = uint1(asuint((asfloat(r2.z) + _M5.y)));
                r2.z = uint1(asuint(saturate((asfloat(r2.z) * _M5.z))));
                r11.xyz = uint3(asuint(((-asfloat(r11.x)) * asfloat(r12.x) + asfloat(r12.x))), asuint(((-asfloat(r11.y)) * asfloat(r12.y) + asfloat(r12.y))), asuint(((-asfloat(r11.z)) * asfloat(r12.z) + asfloat(r12.z))));
                r11.xyz = uint3(asuint((asfloat(r2.z) * asfloat(r11.x) + asfloat(r13.x))), asuint((asfloat(r2.z) * asfloat(r11.y) + asfloat(r13.y))), asuint((asfloat(r2.z) * asfloat(r11.z) + asfloat(r13.z))));
                r11.xyz = uint3(asuint(saturate((asfloat(r11.x) * _M6.x))), asuint(saturate((asfloat(r11.y) * _M6.y))), asuint(saturate((asfloat(r11.z) * _M6.z))));
                float4 q3 = S16A(float2(v2.z, v2.w)); r12.xyz = uint3(asuint(q3.x), asuint(q3.y), asuint(q3.z));
                float4 q4 = S17A(float2(v2.x, v2.y)); r13.xyz = uint3(asuint(q4.x), asuint(q4.y), asuint(q4.z));
                r12.xyz = uint3(asuint((asfloat(r12.x) * _M7.x + (-asfloat(r11.x)))), asuint((asfloat(r12.y) * _M7.y + (-asfloat(r11.y)))), asuint((asfloat(r12.z) * _M7.z + (-asfloat(r11.z)))));
                r11.xyz = uint3(asuint((asfloat(r13.x) * asfloat(r12.x) + asfloat(r11.x))), asuint((asfloat(r13.y) * asfloat(r12.y) + asfloat(r11.y))), asuint((asfloat(r13.z) * asfloat(r12.z) + asfloat(r11.z))));
                r12.xy = uint2(asuint(((-v0.y) + (1.0))), asuint(((-v0.x) + (1.0))));
                r12.zw = uint2(asuint((asfloat(r7.y) + asfloat(r12.x))), asuint((asfloat(r7.x) + asfloat(r12.y))));
                r12.xy = uint2(asuint((asfloat(r12.x) * asfloat(r12.z))), asuint((asfloat(r12.y) * asfloat(r12.w))));
                r2.z = uint1(asuint((_M7.w + (-_M8.x))));
                r12.xy = uint2(asuint(saturate((asfloat(r12.x) * asfloat(r2.z) + _M8.x))), asuint(saturate((asfloat(r12.y) * asfloat(r2.z) + _M8.x))));
                r11.xyz = uint3(asuint(((-_M4.x) * asfloat(r7.y) + asfloat(r11.x))), asuint(((-_M4.y) * asfloat(r7.y) + asfloat(r11.y))), asuint(((-_M4.z) * asfloat(r7.y) + asfloat(r11.z))));
                r10.xyz = uint3(asuint((asfloat(r12.x) * asfloat(r11.x) + asfloat(r10.x))), asuint((asfloat(r12.x) * asfloat(r11.y) + asfloat(r10.y))), asuint((asfloat(r12.x) * asfloat(r11.z) + asfloat(r10.z))));
                r3.w = uint1(asuint(((-asfloat(r7.z)) * v0.z + (1.0))));
                r4.w = uint1(asuint((asfloat(r7.y) + asfloat(r3.w))));
                r3.w = uint1(asuint((asfloat(r3.w) * asfloat(r4.w))));
                r2.z = uint1(asuint(saturate((asfloat(r3.w) * asfloat(r2.z) + _M8.x))));
                r7.yzw = uint3(asuint(((-asfloat(r7.z)) * _M3.x + asfloat(r10.x))), asuint(((-asfloat(r7.z)) * _M3.y + asfloat(r10.y))), asuint(((-asfloat(r7.z)) * _M3.z + asfloat(r10.z))));
                r7.yzw = uint3(asuint((asfloat(r2.z) * asfloat(r7.y) + asfloat(r9.x))), asuint((asfloat(r2.z) * asfloat(r7.z) + asfloat(r9.y))), asuint((asfloat(r2.z) * asfloat(r7.w) + asfloat(r9.z))));
                r7.xyz = uint3(asuint(((-asfloat(r7.x)) * _M2.x + asfloat(r7.y))), asuint(((-asfloat(r7.x)) * _M2.y + asfloat(r7.z))), asuint(((-asfloat(r7.x)) * _M2.z + asfloat(r7.w))));
                r7.xyz = uint3(asuint(saturate((asfloat(r12.y) * asfloat(r7.x) + asfloat(r8.x)))), asuint(saturate((asfloat(r12.y) * asfloat(r7.y) + asfloat(r8.y)))), asuint(saturate((asfloat(r12.y) * asfloat(r7.z) + asfloat(r8.z)))));
                r8.xy = uint2(asuint(saturate(_M8.y)), asuint(saturate(_M8.z)));
                r2.z = uint1((asuint(v3.y) * (43u)));
                r2.z = uint1(asuint(0.0));
                r9.xyzw = uint4((r2.z & (4u)), (r2.z & (2048u)), (r2.z & (4096u)), (r2.z & (8192u)));
                if (r9.x != 0u) {
                r3.xyz = uint3(asuint((0.0 * (2097152.0) + asfloat(r3.x))), asuint((0.0 * (2097152.0) + asfloat(r3.y))), asuint((0.0 * (2097152.0) + asfloat(r3.z))));
                r3.xyz = uint3(asuint((asfloat(r3.x) * 0.0 + 0.0)), asuint((asfloat(r3.y) * 0.0 + 0.0)), asuint((asfloat(r3.z) * 0.0 + 0.0)));
                r3.xyz = uint3(asuint(max(asfloat(r3.x), (0.0))), asuint(max(asfloat(r3.y), (0.0))), asuint(max(asfloat(r3.z), (0.0))));
                r3.xyz = uint3(asuint(min(asfloat(r3.x), (0.99))), asuint(min(asfloat(r3.y), (0.99))), asuint(min(asfloat(r3.z), (0.99))));
                r3.xyz = uint3(asuint((asfloat(r3.x) * 0.0)), asuint((asfloat(r3.y) * 0.0)), asuint((asfloat(r3.z) * 0.0)));
                r10.xyz = uint3(asuint(int(asfloat(r3.x))), asuint(int(asfloat(r3.y))), asuint(int(asfloat(r3.z))));
                r10.w = uint1((0u));
                r10.xyzw = uint4(asuint(0.0), asuint(0.0), asuint(0.0), asuint(0.0));
                r10.xyzw = uint4(asuint(float(r10.x)), asuint(float(r10.y)), asuint(float(r10.z)), asuint(float(r10.w)));
                r2.z = uint1(asuint((0.0 + (1.0))));
                r3.xyz = uint3(asuint((asfloat(r3.x) / asfloat(r10.w))), asuint((asfloat(r3.y) / asfloat(r10.w))), asuint((asfloat(r3.z) / asfloat(r10.w))));
                r3.xyz = uint3(asuint(frac(asfloat(r3.x))), asuint(frac(asfloat(r3.y))), asuint(frac(asfloat(r3.z))));
                r3.xyz = uint3(asuint((asfloat(r3.x) * 0.0)), asuint((asfloat(r3.y) * 0.0)), asuint((asfloat(r3.z) * 0.0)));
                r3.xyz = uint3(asuint((asfloat(r10.x) * asfloat(r2.z) + asfloat(r3.x))), asuint((asfloat(r10.y) * asfloat(r2.z) + asfloat(r3.y))), asuint((asfloat(r10.z) * asfloat(r2.z) + asfloat(r3.z))));
                r3.xyz = uint3(asuint((asfloat(r3.x) + (0.5))), asuint((asfloat(r3.y) + (0.5))), asuint((asfloat(r3.z) + (0.5))));
                r3.xyz = uint3(asuint((asfloat(r3.x) * 0.0)), asuint((asfloat(r3.y) * 0.0)), asuint((asfloat(r3.z) * 0.0)));
                r3.x = uint1(asuint(0.0));
                } else {
                r3.x = uint1((asuint(1.0)));
                }
                r2.z = uint1(asuint((asfloat(r8.y) * (0.08))));
                r8.yzw = uint3(asuint(((-asfloat(r8.y)) * (0.08) + asfloat(r7.x))), asuint(((-asfloat(r8.y)) * (0.08) + asfloat(r7.y))), asuint(((-asfloat(r8.y)) * (0.08) + asfloat(r7.z))));
                r8.yzw = uint3(asuint((asfloat(r8.x) * asfloat(r8.y) + asfloat(r2.z))), asuint((asfloat(r8.x) * asfloat(r8.z) + asfloat(r2.z))), asuint((asfloat(r8.x) * asfloat(r8.w) + asfloat(r2.z))));
                r7.xyz = uint3(asuint(((-asfloat(r7.x)) * asfloat(r8.x) + asfloat(r7.x))), asuint(((-asfloat(r7.y)) * asfloat(r8.x) + asfloat(r7.y))), asuint(((-asfloat(r7.z)) * asfloat(r8.x) + asfloat(r7.z))));
                return Lit(i, saturate(float3(asfloat(r7.x), asfloat(r7.y), asfloat(r7.z))), max(0.0, float3(asfloat(r6.x), asfloat(r6.y), asfloat(r6.z))));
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
