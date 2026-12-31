// Lit ones: the material's colour and glow come from the game's shader, the light is the game's baked light like everything else here.
#include "StationLight.hlsl"
float _GameDebug;   // 1 colour, 2 light, 3 glow (test pictures only)
float4 Lit(V i, float3 albedo, float3 glow)
{
    #ifdef LIGHTMAP_ON
    float3 l = SAMPLE_TEXTURE2D(unity_Lightmap, samplerunity_Lightmap, i.lm).rgb * (1 + _StationExposureBias);
    #else
    float3 n = normalize(i.nm.xyz), w = i.ws * .01; n = float3(-n.x, n.z, n.y); w = float3(-w.x, w.z, w.y); InputData d = (InputData)0; d.positionWS = w; d.positionCS = i.cs; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(w); d.shadowCoord = TransformWorldToShadowCoord(w); d.bakedGI = SampleSH(n); d.shadowMask = 1; d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
    if (_StationGrid > .5) { float3 g = StationLight(w, n) * (1 + _StationExposureBias); return float4(_GameDebug > 2.5 ? glow : _GameDebug > 1.5 ? g : _GameDebug > .5 ? albedo : MixFog(albedo * g + glow, i.fog), 1); }
    SurfaceData s = (SurfaceData)0; s.albedo = albedo; s.smoothness = .4; s.occlusion = 1; s.alpha = 1; if (_GameDebug < .5) return float4(MixFog(UniversalFragmentPBR(d, s).rgb + glow, i.fog), 1); float3 l = d.bakedGI;
    #endif
    if (_GameDebug > 0) return float4(_GameDebug > 2.5 ? glow : _GameDebug > 1.5 ? l : albedo, 1);
    return float4(MixFog(albedo * l + glow, i.fog), 1);
}
