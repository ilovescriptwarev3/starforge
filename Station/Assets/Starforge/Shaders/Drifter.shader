// MI_A2RobotD: the game's own compiled shader, as tools/gamemat.py translated it, with the per player values put back by tools/body.py. Do not edit; run that instead.
Shader "Station/Drifter"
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
        [NoScaleOffset] _S13("Picture 13", 2D) = "black" {}
        [NoScaleOffset] _S14("Picture 14", 2DArray) = "" {}
        [NoScaleOffset] _S15("Picture 15", 2DArray) = "" {}
        [NoScaleOffset] _S16("Picture 16", 2DArray) = "" {}
        [NoScaleOffset] _S17("Picture 17", 2DArray) = "" {}
        _Color1("Primary", Color) = (.3,.3,.3,1)
        _Color2("Secondary", Color) = (.7,.7,.7,1)
        _Color3("Tertiary", Color) = (.5,.5,.5,1)
        [HDR] _Glow("Lights", Color) = (1,1,1,0)
        _Pick("Pattern, eyes, badge, base", Vector) = (0,0,0,0)
        _Number("Number, two digits", Vector) = (0,0,0,0)
        _Blink("Blink", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        HLSLINCLUDE
        #pragma target 4.5
        #include "GameCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _M0; float4 _M1; float4 _M2; float4 _M3; float4 _M4; float4 _M5; float4 _M6; float4 _M7; float4 _M8; float _Cull; float4 _Color1; float4 _Color2; float4 _Color3; float4 _Glow; float4 _Pick; float4 _Number; float _Blink;
        CBUFFER_END
        TEXTURE2D(_S13); SAMPLER(sampler_S13); float4 S13A(float2 u) { return SAMPLE_TEXTURE2D(_S13, sampler_S13, float2(u.x, 1 - u.y)); } float4 S13(float2 u, float l) { return SAMPLE_TEXTURE2D_LOD(_S13, sampler_S13, float2(u.x, 1 - u.y), l); } float4 S13G(float2 u, float2 a, float2 b) { return SAMPLE_TEXTURE2D_GRAD(_S13, sampler_S13, float2(u.x, 1 - u.y), a * float2(1, -1), b * float2(1, -1)); }
        TEXTURE2D_ARRAY(_S14); SAMPLER(sampler_S14); float4 S14A(float3 u) { return SAMPLE_TEXTURE2D_ARRAY(_S14, sampler_S14, u.xy, u.z); }
        TEXTURE2D_ARRAY(_S15); SAMPLER(sampler_S15); float4 S15A(float3 u) { return SAMPLE_TEXTURE2D_ARRAY(_S15, sampler_S15, u.xy, u.z); }
        TEXTURE2D_ARRAY(_S16); SAMPLER(sampler_S16); float4 S16A(float3 u) { return SAMPLE_TEXTURE2D_ARRAY(_S16, sampler_S16, u.xy, u.z); }
        TEXTURE2D_ARRAY(_S17); SAMPLER(sampler_S17); float4 S17A(float3 u) { return SAMPLE_TEXTURE2D_ARRAY(_S17, sampler_S17, u.xy, u.z); }
        void GameUV(float3 P, float4 NM, float4 TG, float4 UA, float4 UB, float3 Cam, float T, inout V z)
        {
             uint4 r0 = 0; uint4 r1 = 0; uint4 r2 = 0; uint4 r3 = 0; uint4 r4 = 0; uint4 r5 = 0; uint4 r6 = 0; float4 o2 = 0; float4 o3 = 0;
            r1.x = uint1((0u + asuint(0.0)));
            o2.xy = float2((UA.x * _M5.z + _M6.x), (UA.y * _M5.w + _M6.y));
            r2.w = uint1(asuint(((1.0) / _M0.w)));
            r1.x = uint1((r1.x << ((3u) & 31u)));
            r1.x = uint1(asuint(float(r1.x)));
            r3.x = uint1(asuint((asfloat(r1.x) / _M0.w)));
            r3.x = uint1(asuint(floor(asfloat(r3.x))));
            r3.y = uint1(asuint(((1.0) / _M1.x)));
            r3.z = uint1(asuint((asfloat(r3.y) * asfloat(r3.x))));
            r3.w = uint1(asuint((asfloat(r1.x) * _M0.w)));
            r3.w = uint1((asfloat(r3.w) >= (-asfloat(r3.w)) ? 0xffffffffu : 0u));
            r3.w = uint1(asuint((r3.w != 0u ? _M0.w : (-_M0.w))));
            r4.w = uint1(asuint(((1.0) / asfloat(r3.w))));
            r1.x = uint1(asuint((asfloat(r1.x) * asfloat(r4.w))));
            r1.x = uint1(asuint(frac(asfloat(r1.x))));
            r1.x = uint1(asuint((asfloat(r1.x) * asfloat(r3.w))));
            r1.x = uint1(asuint((asfloat(r2.w) * asfloat(r1.x))));
            r3.y = uint1(asuint((asfloat(r2.w) * (5.5) + asfloat(r1.x))));
            r6.xy = uint2(asuint(_Number.x), asuint(_Number.y));
            r6.xy = uint2(asuint((UB.x * _M7.z + asfloat(r6.x))), asuint((UB.y * _M7.w + asfloat(r6.y))));
            o3.xy = float2((asfloat(r6.x) * _M8.x), (asfloat(r6.y) * _M8.x));
            o3.zw = float2((UB.z * _M8.y), (UB.w * _M8.z));
            r3.x = uint1(asuint((asfloat(r2.w) + asfloat(r3.y))));
            r1.x = uint1(asuint(_Blink));
            r1.x = uint1(asuint(frac(asfloat(r1.x))));
            r3.xy = uint2(asuint((asfloat(r1.x) * _M1.y)), asuint((asfloat(r1.x) * _M1.z)));
            r3.xy = uint2(asuint(floor(asfloat(r3.x))), asuint(floor(asfloat(r3.y))));
            r3.xy = uint2(asuint((asfloat(r3.x) * _M0.x)), asuint((asfloat(r3.y) * _M0.y)));
            o2.zw = float2((UA.z * _M0.x + asfloat(r3.x)), (UA.w * _M0.y + asfloat(r3.y)));
            z.u0 = o2; z.u1 = o3;
        }
        #include "GameVertex.hlsl"
        #include "GameLit.hlsl"
        float4 f(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float T = _Time.y; float3 Cam = UE(GetCameraPositionWS()); float Dist = i.cs.w * 100, W_ = 0; Screen = i.cs.xy / _ScaledScreenParams.xy; uint Face = IS_FRONT_VFACE(face, 0xffffffffu, 0u); float3 Sun = UEn(_MainLightPosition.xyz), Fwd = UEn(-UNITY_MATRIX_V[2].xyz); const float4 DepthZ = float4(0, 0, 1, 0); 
                float4 v0 = i.u0; float4 v1 = i.u1; float4 v2 = (float4)0; float4 v3 = float4(0, 0, 0, 1); float4 v4 = float4(i.ws - Cam, 0); float4 v5 = float4(i.cs.xy, i.cs.z, Dist); float4 v99 = float4(i.ws - Cam, 1), o0 = 0; uint4 r0 = 0; uint4 r1 = 0; uint4 r2 = 0; uint4 r3 = 0; uint4 r4 = 0; uint4 r5 = 0; uint4 r6 = 0; uint4 r7 = 0; uint4 r8 = 0; uint4 r9 = 0; uint4 r10 = 0; uint4 r11 = 0; uint4 r12 = 0;
                r0.x = uint1((asuint(v2.x) << ((2u) & 31u)));
                r0.y = uint1(asuint(v2.x));
                r0.zw = uint2(asuint((v5.x + (-0.0))), asuint((v5.y + (-0.0))));
                r1.xy = uint2(asuint((asfloat(r0.z) * (1.0/_ScreenParams.x))), asuint((asfloat(r0.w) * (1.0/_ScreenParams.y))));
                r1.xy = uint2(asuint((asfloat(r1.x) + (-0.5))), asuint((asfloat(r1.y) + (-0.5))));
                r1.xy = uint2(asuint((asfloat(r1.x) * (2.0))), asuint((asfloat(r1.y) * (-2.0))));
                r1.z = uint1((asuint(1.0)));
                r1.xyw = uint3(asuint((asfloat(r1.x) * v5.w)), asuint((asfloat(r1.y) * v5.w)), asuint((asfloat(r1.z) * v5.w)));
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
                r6.xy = uint2(asuint(v0.x), asuint(v0.y));
                r6.z = uint1(asuint(_Pick.x));
                float4 q0 = S14A(float3(asfloat(r6.x), asfloat(r6.y), asfloat(r6.z))); r6.xyzw = uint4(asuint(q0.x), asuint(q0.y), asuint(q0.z), asuint(q0.w));
                r7.xy = uint2(asuint(v0.z), asuint(v0.w));
                r7.z = uint1(asuint(_Pick.y));
                float4 q1 = S15A(float3(asfloat(r7.x), asfloat(r7.y), asfloat(r7.z))); r7.xyz = uint3(asuint(q1.x), asuint(q1.y), asuint(q1.z));
                { float3 e = lerp(_Glow.rgb, _M3.xyz, _Glow.a) * (asfloat(r6.w) + asfloat(r7.xyz)); r7.xyz = asuint(e); }
                r7.xyz = uint3(asuint(saturate((asfloat(r7.x) * _M3.w))), asuint(saturate((asfloat(r7.y) * _M3.w))), asuint(saturate((asfloat(r7.z) * _M3.w))));
                r8.xyz = uint3(asuint(((-asfloat(r7.x)) + _M4.y)), asuint(((-asfloat(r7.y)) + _M4.z)), asuint(((-asfloat(r7.z)) + _M4.w)));
                r7.xyz = uint3(asuint((_M4.x * asfloat(r8.x) + asfloat(r7.x))), asuint((_M4.x * asfloat(r8.y) + asfloat(r7.y))), asuint((_M4.x * asfloat(r8.z) + asfloat(r7.z))));
                r8.xy = uint2(asuint((v1.z * _M5.x + _M5.y)), asuint((v1.w * _M5.x + _M5.y)));
                r8.z = uint1(asuint(_Pick.z));
                float4 q2 = S16A(float3(asfloat(r8.x), asfloat(r8.y), asfloat(r8.z))); r8.xyzw = uint4(asuint(q2.x), asuint(q2.y), asuint(q2.z), asuint(q2.w));
                float4 q3 = S13A(float2(v1.x, v1.y)); r9.xyzw = uint4(asuint(q3.x), asuint(q3.y), asuint(q3.z), asuint(q3.w));
                r10.xy = uint2(asuint((v0.x * _M5.z + _M6.x)), asuint((v0.y * _M5.w + _M6.y)));
                r10.z = uint1(asuint(_Pick.w));
                float4 q4 = S17A(float3(asfloat(r10.x), asfloat(r10.y), asfloat(r10.z))); r10.xyz = uint3(asuint(q4.x), asuint(q4.y), asuint(q4.z));
                r11.xyz = uint3(asuint((asfloat(r6.x) * asfloat(r10.x))), asuint((asfloat(r6.x) * asfloat(r10.y))), asuint((asfloat(r6.x) * asfloat(r10.z))));
                r11.xyz = uint3(asuint((asfloat(r11.x) * (_Color1.x - 1) + asfloat(r10.x))), asuint((asfloat(r11.y) * (_Color1.y - 1) + asfloat(r10.y))), asuint((asfloat(r11.z) * (_Color1.z - 1) + asfloat(r10.z))));
                r12.xyz = uint3(asuint((asfloat(r10.x) * _Color2.x + (-asfloat(r11.x)))), asuint((asfloat(r10.y) * _Color2.y + (-asfloat(r11.y)))), asuint((asfloat(r10.z) * _Color2.z + (-asfloat(r11.z)))));
                r6.xyw = uint3(asuint((asfloat(r6.y) * asfloat(r12.x) + asfloat(r11.x))), asuint((asfloat(r6.y) * asfloat(r12.y) + asfloat(r11.y))), asuint((asfloat(r6.y) * asfloat(r12.z) + asfloat(r11.z))));
                r10.xyz = uint3(asuint((asfloat(r10.x) * _Color3.x + (-asfloat(r6.x)))), asuint((asfloat(r10.y) * _Color3.y + (-asfloat(r6.y)))), asuint((asfloat(r10.z) * _Color3.z + (-asfloat(r6.w)))));
                r6.xyz = uint3(asuint((asfloat(r6.z) * asfloat(r10.x) + asfloat(r6.x))), asuint((asfloat(r6.z) * asfloat(r10.y) + asfloat(r6.y))), asuint((asfloat(r6.z) * asfloat(r10.z) + asfloat(r6.w))));
                r2.w = uint1(asuint(((-asfloat(r9.w)) + (1.0))));
                r6.xyz = uint3(asuint(((-asfloat(r9.x)) + asfloat(r6.x))), asuint(((-asfloat(r9.y)) + asfloat(r6.y))), asuint(((-asfloat(r9.z)) + asfloat(r6.z))));
                r6.xyz = uint3(asuint((asfloat(r2.w) * asfloat(r6.x) + asfloat(r9.x))), asuint((asfloat(r2.w) * asfloat(r6.y) + asfloat(r9.y))), asuint((asfloat(r2.w) * asfloat(r6.z) + asfloat(r9.z))));
                r2.w = uint1(asuint(((-asfloat(r8.w)) + (1.0))));
                r6.xyz = uint3(asuint(((-asfloat(r8.x)) + asfloat(r6.x))), asuint(((-asfloat(r8.y)) + asfloat(r6.y))), asuint(((-asfloat(r8.z)) + asfloat(r6.z))));
                r6.xyz = uint3(asuint(saturate((asfloat(r2.w) * asfloat(r6.x) + asfloat(r8.x)))), asuint(saturate((asfloat(r2.w) * asfloat(r6.y) + asfloat(r8.y)))), asuint(saturate((asfloat(r2.w) * asfloat(r6.z) + asfloat(r8.z)))));
                r2.w = uint1((asuint(v2.y) * (43u)));
                r2.w = uint1(asuint(0.0));
                r8.xyzw = uint4((r2.w & (4u)), (r2.w & (2048u)), (r2.w & (4096u)), (r2.w & (8192u)));
                if (r8.x != 0u) {
                r3.xyz = uint3(asuint((0.0 * (2097152.0) + asfloat(r3.x))), asuint((0.0 * (2097152.0) + asfloat(r3.y))), asuint((0.0 * (2097152.0) + asfloat(r3.z))));
                r3.xyz = uint3(asuint((asfloat(r3.x) * 0.0 + 0.0)), asuint((asfloat(r3.y) * 0.0 + 0.0)), asuint((asfloat(r3.z) * 0.0 + 0.0)));
                r3.xyz = uint3(asuint(max(asfloat(r3.x), (0.0))), asuint(max(asfloat(r3.y), (0.0))), asuint(max(asfloat(r3.z), (0.0))));
                r3.xyz = uint3(asuint(min(asfloat(r3.x), (0.99))), asuint(min(asfloat(r3.y), (0.99))), asuint(min(asfloat(r3.z), (0.99))));
                r3.xyz = uint3(asuint((asfloat(r3.x) * 0.0)), asuint((asfloat(r3.y) * 0.0)), asuint((asfloat(r3.z) * 0.0)));
                r9.xyz = uint3(asuint(int(asfloat(r3.x))), asuint(int(asfloat(r3.y))), asuint(int(asfloat(r3.z))));
                r9.w = uint1((0u));
                r9.xyzw = uint4(asuint(0.0), asuint(0.0), asuint(0.0), asuint(0.0));
                r9.xyzw = uint4(asuint(float(r9.x)), asuint(float(r9.y)), asuint(float(r9.z)), asuint(float(r9.w)));
                r2.w = uint1(asuint((0.0 + (1.0))));
                r3.xyz = uint3(asuint((asfloat(r3.x) / asfloat(r9.w))), asuint((asfloat(r3.y) / asfloat(r9.w))), asuint((asfloat(r3.z) / asfloat(r9.w))));
                r3.xyz = uint3(asuint(frac(asfloat(r3.x))), asuint(frac(asfloat(r3.y))), asuint(frac(asfloat(r3.z))));
                r3.xyz = uint3(asuint((asfloat(r3.x) * 0.0)), asuint((asfloat(r3.y) * 0.0)), asuint((asfloat(r3.z) * 0.0)));
                r3.xyz = uint3(asuint((asfloat(r9.x) * asfloat(r2.w) + asfloat(r3.x))), asuint((asfloat(r9.y) * asfloat(r2.w) + asfloat(r3.y))), asuint((asfloat(r9.z) * asfloat(r2.w) + asfloat(r3.z))));
                r3.xyz = uint3(asuint((asfloat(r3.x) + (0.5))), asuint((asfloat(r3.y) + (0.5))), asuint((asfloat(r3.z) + (0.5))));
                r3.xyz = uint3(asuint((asfloat(r3.x) * 0.0)), asuint((asfloat(r3.y) * 0.0)), asuint((asfloat(r3.z) * 0.0)));
                r3.x = uint1(asuint(0.0));
                } else {
                r3.x = uint1((asuint(1.0)));
                }
                return Lit(i, saturate(float3(asfloat(r6.x), asfloat(r6.y), asfloat(r6.z))), max(0.0, float3(asfloat(r7.x), asfloat(r7.y), asfloat(r7.z))));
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
