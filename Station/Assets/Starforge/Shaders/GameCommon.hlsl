// Shared by the translated game shaders. They work in the game's own units and axes: centimetres, z up.
#ifndef GAME_COMMON
#define GAME_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
#ifdef SHADER_API_MOBILE   // standalone headset: reading the depth back would mean drawing the eyes twice, so nothing is behind these effects there
#define SampleSceneDepth(uv) UNITY_RAW_FAR_CLIP_VALUE
#endif
#pragma warning (disable : 3571 4008 4000 3556)
struct A { float4 p : POSITION; float3 n : NORMAL; float4 t : TANGENT; float2 a : TEXCOORD0; float2 b : TEXCOORD1; float2 c : TEXCOORD2; float2 d : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct V { float4 cs : SV_POSITION; float4 u0 : TEXCOORD0; float4 u1 : TEXCOORD1; float4 u2 : TEXCOORD2; float3 ws : TEXCOORD3; float3 tg : TEXCOORD4; float4 nm : TEXCOORD5; float fog : TEXCOORD6; float2 lm : TEXCOORD7; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
static float2 Screen;
float _StationExposureBias;
float3 UEn(float3 v) { return float3(-v.x, v.z, v.y); }
float3 UE(float3 v) { return UEn(v) * 100; }
float4 Row(uint i) { return i % 3 == 0 ? float4(1, 0, 0, 0) : i % 3 == 1 ? float4(0, 1, 0, 0) : float4(0, 0, 1, 0); }
// rows 2-4 of the game's per-object data: how this object is turned and scaled
float4 Obj(uint i) { float4x4 m = GetObjectToWorldMatrix(); float3 x = UEn(m._m00_m10_m20) * -1, y = UEn(m._m02_m12_m22), z = UEn(m._m01_m11_m21); return i == 2 ? float4(x.x, y.x, z.x, 0) : i == 3 ? float4(x.y, y.y, z.y, 0) : i == 4 ? float4(x.z, y.z, z.z, 0) : i == 7 ? float4(normalize(z), 0) /* the way the object calls up */ : 0; }
// one of the object's own axes, with its size
float3 Axis(uint k) { float4x4 m = GetObjectToWorldMatrix(); return k == 0 ? -UEn(m._m00_m10_m20) : k == 1 ? UEn(m._m02_m12_m22) : UEn(m._m01_m11_m21); }
// Unity answers 0 when a scene has no fog at all, which made everything that glows invisible there.
float Fog(V i)
{
    #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
    return ComputeFogIntensity(i.fog);
    #else
    return 1;
    #endif
}
#endif
