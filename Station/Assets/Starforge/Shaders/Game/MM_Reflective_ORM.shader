// MM_Reflective_ORM: the game's own compiled shader, translated instruction by instruction by tools/gamemat.py. Do not edit; run that instead.
Shader "Station/Game/MM_Reflective_ORM"
{
    Properties
    {
        _M0("Value 0", Vector) = (0,0,0,0)
        _M1("Value 1", Vector) = (0,0,0,0)
        _M2("Value 2", Vector) = (0,0,0,0)
        [NoScaleOffset] _S15("Picture 15", 2D) = "black" {}
        [NoScaleOffset] _S16("Picture 16", 2D) = "black" {}
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        HLSLINCLUDE
        #pragma target 4.5
        #include "../GameCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _M0; float4 _M1; float4 _M2; float _Cull;
        CBUFFER_END
        TEXTURE2D(_S15); SAMPLER(sampler_S15); float4 S15A(float2 u) { return SAMPLE_TEXTURE2D(_S15, sampler_S15, float2(u.x, 1 - u.y)); } float4 S15(float2 u, float l) { return SAMPLE_TEXTURE2D_LOD(_S15, sampler_S15, float2(u.x, 1 - u.y), l); } float4 S15G(float2 u, float2 a, float2 b) { return SAMPLE_TEXTURE2D_GRAD(_S15, sampler_S15, float2(u.x, 1 - u.y), a * float2(1, -1), b * float2(1, -1)); }
        TEXTURE2D(_S16); SAMPLER(sampler_S16); float4 S16A(float2 u) { return SAMPLE_TEXTURE2D(_S16, sampler_S16, float2(u.x, 1 - u.y)); } float4 S16(float2 u, float l) { return SAMPLE_TEXTURE2D_LOD(_S16, sampler_S16, float2(u.x, 1 - u.y), l); } float4 S16G(float2 u, float2 a, float2 b) { return SAMPLE_TEXTURE2D_GRAD(_S16, sampler_S16, float2(u.x, 1 - u.y), a * float2(1, -1), b * float2(1, -1)); }
        void GameUV(float3 P, float4 NM, float4 TG, float4 UA, float4 UB, float3 Cam, float T, inout V z)
        {
             uint4 r0 = 0; float4 o2 = 0;
            o2.xy = float2(asfloat(asuint(UA.x)), asfloat(asuint(UA.y)));
            z.u0 = o2;
        }
        #include "../GameVertex.hlsl"
        #include "../GameLit.hlsl"
        float4 f(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float T = _Time.y; float3 Cam = UE(GetCameraPositionWS()); float Dist = i.cs.w * 100, W_ = 0; Screen = i.cs.xy / _ScaledScreenParams.xy; uint Face = IS_FRONT_VFACE(face, 0xffffffffu, 0u); float3 Sun = UEn(_MainLightPosition.xyz), Fwd = UEn(-UNITY_MATRIX_V[2].xyz); const float4 DepthZ = float4(0, 0, 1, 0); 
                float4 v0 = i.u0; float4 v1 = (float4)0; float4 v2 = float4(0, 0, 0, 1); float4 v3 = float4(i.ws - Cam, 0); float4 v4 = float4(i.cs.xy, i.cs.z, Dist); float4 v99 = float4(i.ws - Cam, 1), o0 = 0; uint4 r0 = 0; uint4 r1 = 0; uint4 r2 = 0; uint4 r3 = 0; uint4 r4 = 0; uint4 r5 = 0; uint4 r6 = 0; uint4 r7 = 0; uint4 r8 = 0; uint4 r9 = 0; uint4 r10 = 0;
                r0.x = uint1((asuint(v1.x) << ((2u) & 31u)));
                r0.y = uint1(asuint(v1.x));
                r0.zw = uint2(asuint((v4.x + (-0.0))), asuint((v4.y + (-0.0))));
                r1.xy = uint2(asuint((asfloat(r0.z) * (1.0/_ScreenParams.x))), asuint((asfloat(r0.w) * (1.0/_ScreenParams.y))));
                r1.xy = uint2(asuint((asfloat(r1.x) + (-0.5))), asuint((asfloat(r1.y) + (-0.5))));
                r1.xy = uint2(asuint((asfloat(r1.x) * (2.0))), asuint((asfloat(r1.y) * (-2.0))));
                r1.z = uint1((asuint(1.0)));
                r1.xyw = uint3(asuint((asfloat(r1.x) * v4.w)), asuint((asfloat(r1.y) * v4.w)), asuint((asfloat(r1.z) * v4.w)));
                r2.xyzw = uint4(asuint((v99.x * 1.0)), asuint((v99.x * 0.0)), asuint((v99.x * 0.0)), asuint((v99.x * 0.0)));
                r3.xyzw = uint4(asuint((v99.y * 0.0)), asuint((v99.y * 1.0)), asuint((v99.y * 0.0)), asuint((v99.y * 0.0)));
                r2.xyzw = uint4(asuint((asfloat(r2.x) + asfloat(r3.x))), asuint((asfloat(r2.y) + asfloat(r3.y))), asuint((asfloat(r2.z) + asfloat(r3.z))), asuint((asfloat(r2.w) + asfloat(r3.w))));
                r3.xyzw = uint4(asuint((v99.z * 0.0)), asuint((v99.z * 0.0)), asuint((v99.z * 1.0)), asuint((v99.z * 0.0)));
                r2.xyzw = uint4(asuint((asfloat(r2.x) + asfloat(r3.x))), asuint((asfloat(r2.y) + asfloat(r3.y))), asuint((asfloat(r2.z) + asfloat(r3.z))), asuint((asfloat(r2.w) + asfloat(r3.w))));
                r2.xyzw = uint4(asuint((asfloat(r2.x) + 0.0)), asuint((asfloat(r2.y) + 0.0)), asuint((asfloat(r2.z) + 0.0)), asuint((asfloat(r2.w) + 1.0)));
                r2.xyz = uint3(asuint((asfloat(r2.x) / asfloat(r2.w))), asuint((asfloat(r2.y) / asfloat(r2.w))), asuint((asfloat(r2.z) / asfloat(r2.w))));
                r3.xyz = uint3(asuint((asfloat(r2.x) + (-(-Cam.x)))), asuint((asfloat(r2.y) + (-(-Cam.y)))), asuint((asfloat(r2.z) + (-(-Cam.z)))));
                r4.xyz = uint3(asuint((0.0 * (2097152.0) + asfloat(r3.x))), asuint((0.0 * (2097152.0) + asfloat(r3.y))), asuint((0.0 * (2097152.0) + asfloat(r3.z))));
                r5.xyz = uint3(asuint(((-0.0) * (2097152.0) + asfloat(r4.x))), asuint(((-0.0) * (2097152.0) + asfloat(r4.y))), asuint(((-0.0) * (2097152.0) + asfloat(r4.z))));
                r5.xyz = uint3(asuint((asfloat(r3.x) + (-asfloat(r5.x)))), asuint((asfloat(r3.y) + (-asfloat(r5.y)))), asuint((asfloat(r3.z) + (-asfloat(r5.z)))));
                r2.w = uint1((0.0 >= (1.0) ? 0xffffffffu : 0u));
                r3.w = uint1(asuint(((-asfloat(r2.x)) * (-asfloat(r2.x)) + (-asfloat(r2.y)) * (-asfloat(r2.y)) + (-asfloat(r2.z)) * (-asfloat(r2.z)))));
                r3.w = uint1(asuint(rsqrt(asfloat(r3.w))));
                r6.xyz = uint3(asuint(((-asfloat(r2.x)) * asfloat(r3.w))), asuint(((-asfloat(r2.y)) * asfloat(r3.w))), asuint(((-asfloat(r2.z)) * asfloat(r3.w))));
                r6.xyz = uint3(asuint((r2.w != 0u ? (-Fwd.x) : asfloat(r6.x))), asuint((r2.w != 0u ? (-Fwd.y) : asfloat(r6.y))), asuint((r2.w != 0u ? (-Fwd.z) : asfloat(r6.z))));
                r7.xyz = uint3(asuint((_M0.y * _M0.x)), asuint((_M0.z * _M0.x)), asuint((_M0.w * _M0.x)));
                float4 q0 = S15A(float2(v0.x, v0.y)); r8.xyz = uint3(asuint(q0.x), asuint(q0.y), asuint(q0.z));
                float4 q1 = S16A(float2(v0.x, v0.y)); r9.xyz = uint3(asuint(q1.x), asuint(q1.y), asuint(q1.z));
                r8.xyz = uint3(asuint((asfloat(r8.x) * asfloat(r9.x))), asuint((asfloat(r8.y) * asfloat(r9.x))), asuint((asfloat(r8.z) * asfloat(r9.x))));
                r8.xyz = uint3(asuint(saturate((asfloat(r8.x) * _M1.x))), asuint(saturate((asfloat(r8.y) * _M1.y))), asuint(saturate((asfloat(r8.z) * _M1.z))));
                r2.w = uint1(asuint(saturate((asfloat(r9.z) * _M1.w))));
                r9.xy = uint2(asuint(saturate((asfloat(r9.y) * _M2.x))), asuint(saturate((asfloat(r9.x) * _M2.y))));
                r3.w = uint1(asuint((asfloat(r9.x) * 0.0 + 0.0)));
                r4.w = uint1((asuint(v1.y) * (43u)));
                float4 q2 = Obj(r4.w); r5.w = uint1(asuint(q2.x));
                r10.xyzw = uint4((r5.w & (256u)), (r5.w & (512u)), (r5.w & (4u)), (r5.w & (2048u)));
                r9.xzw = uint3((r10.y != 0u ? (asuint(1.0)) : (0u)), (r10.x != 0u ? (asuint(2.0)) : (0u)), (r10.w != 0u ? (1u) : (0u)));
                r6.w = uint1(asuint((asfloat(r9.x) + asfloat(r9.z))));
                if (r10.z != 0u) {
                r3.xyz = uint3(asuint((0.0 * (2097152.0) + asfloat(r3.x))), asuint((0.0 * (2097152.0) + asfloat(r3.y))), asuint((0.0 * (2097152.0) + asfloat(r3.z))));
                r3.xyz = uint3(asuint((asfloat(r3.x) * 0.0 + 0.0)), asuint((asfloat(r3.y) * 0.0 + 0.0)), asuint((asfloat(r3.z) * 0.0 + 0.0)));
                r3.xyz = uint3(asuint(max(asfloat(r3.x), (0.0))), asuint(max(asfloat(r3.y), (0.0))), asuint(max(asfloat(r3.z), (0.0))));
                r3.xyz = uint3(asuint(min(asfloat(r3.x), (0.99))), asuint(min(asfloat(r3.y), (0.99))), asuint(min(asfloat(r3.z), (0.99))));
                r3.xyz = uint3(asuint((asfloat(r3.x) * 0.0)), asuint((asfloat(r3.y) * 0.0)), asuint((asfloat(r3.z) * 0.0)));
                r10.xyz = uint3(asuint(int(asfloat(r3.x))), asuint(int(asfloat(r3.y))), asuint(int(asfloat(r3.z))));
                r10.w = uint1((0u));
                r10.xyzw = uint4(asuint(0.0), asuint(0.0), asuint(0.0), asuint(0.0));
                r10.xyzw = uint4(asuint(float(r10.x)), asuint(float(r10.y)), asuint(float(r10.z)), asuint(float(r10.w)));
                r7.w = uint1(asuint((0.0 + (1.0))));
                r3.xyz = uint3(asuint((asfloat(r3.x) / asfloat(r10.w))), asuint((asfloat(r3.y) / asfloat(r10.w))), asuint((asfloat(r3.z) / asfloat(r10.w))));
                r3.xyz = uint3(asuint(frac(asfloat(r3.x))), asuint(frac(asfloat(r3.y))), asuint(frac(asfloat(r3.z))));
                r3.xyz = uint3(asuint((asfloat(r3.x) * 0.0)), asuint((asfloat(r3.y) * 0.0)), asuint((asfloat(r3.z) * 0.0)));
                r3.xyz = uint3(asuint((asfloat(r10.x) * asfloat(r7.w) + asfloat(r3.x))), asuint((asfloat(r10.y) * asfloat(r7.w) + asfloat(r3.y))), asuint((asfloat(r10.z) * asfloat(r7.w) + asfloat(r3.z))));
                r3.xyz = uint3(asuint((asfloat(r3.x) + (0.5))), asuint((asfloat(r3.y) + (0.5))), asuint((asfloat(r3.z) + (0.5))));
                r3.xyz = uint3(asuint((asfloat(r3.x) * 0.0)), asuint((asfloat(r3.y) * 0.0)), asuint((asfloat(r3.z) * 0.0)));
                r3.x = uint1(asuint(0.0));
                } else {
                r3.x = uint1((asuint(1.0)));
                }
                r10.xyz = uint3(asuint((asfloat(r8.x) * asfloat(r2.w))), asuint((asfloat(r8.y) * asfloat(r2.w))), asuint((asfloat(r8.z) * asfloat(r2.w))));
                r8.xyz = uint3(asuint(((-asfloat(r2.w)) * asfloat(r8.x) + asfloat(r8.x))), asuint(((-asfloat(r2.w)) * asfloat(r8.y) + asfloat(r8.y))), asuint(((-asfloat(r2.w)) * asfloat(r8.z) + asfloat(r8.z))));
                return Lit(i, saturate(float3(asfloat(r8.x) + asfloat(r10.x), asfloat(r8.y) + asfloat(r10.y), asfloat(r8.z) + asfloat(r10.z)) /*metal*/), max(0.0, float3(asfloat(r7.x), asfloat(r7.y), asfloat(r7.z))));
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
