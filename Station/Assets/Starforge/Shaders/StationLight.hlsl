// The game's light for things without baked light: its own volumetric lightmaps (tools/lightbox.py). A close box and, for what lies outside it, a second one; outside both the nearest edge counts, as in the game.
#ifndef STATION_LIGHT
#define STATION_LIGHT
TEXTURE3D(_LightM0); TEXTURE3D(_LightM1); TEXTURE3D(_LightA0); TEXTURE3D(_LightB0); TEXTURE3D(_LightA1); TEXTURE3D(_LightB1); float _StationGrid; float4 _LightLo0, _LightSize0, _LightLo1, _LightSize1, _LightCells0, _LightCells1;   // sizes: w = rows of blocks
// Scraprun's course is lit almost evenly in the game. How is not in this build's files; these two numbers are matched by eye to a recording of the real game (top faces, undersides).
float4x4 _CourseBox; float4 _CourseUp, _CourseLight;
float3 LightBox(TEXTURE3D(M), TEXTURE3D_PARAM(A, sA), TEXTURE3D(B), float3 u, float3 cells, float rows, float3 n)
{
    // the map says which block of 5 x 5 x 5 lights belongs here and how many 8 metre cells it spans
    float3 v = clamp(u * cells, 0, cells - .001); float4 m = LOAD_TEXTURE3D_LOD(M, int3(v), 0) * 255; float id = round(m.r) + round(m.g) * 256; float3 f = frac(v / max(1, round(m.a))) * 4 + .5; float2 xy = (float2(fmod(id, 64), floor(id / 64)) * 5 + f.xy) / float2(320, rows * 5);
    // average light, and for each colour eight numbers for the direction, in the order the game keeps them
    float3 a = SAMPLE_TEXTURE3D_LOD(A, sA, float3(xy, f.z / 5), 0).rgb; float4 p = float4(-n.y, n.z, -n.x, n.x * n.y) * float4(.564189, .564189, .564189, 1.057855), q = float4(-n.y * n.z, 3 * n.z * n.z - 1, -n.x * n.z, n.x * n.x - n.y * n.y) * float4(1.057855, .352618, 1.057855, .528927); float3 l;
    #define LB(i) (SAMPLE_TEXTURE3D_LOD(B, sA, float3(xy, (f.z + 5 * i) / 30), 0) * 2 - 1)
    l.r = dot(LB(0), p) + dot(LB(1), q); l.g = dot(LB(2), p) + dot(LB(3), q); l.b = dot(LB(4), p) + dot(LB(5), q);
    #undef LB
    return max(0, a * (.282095 + l));
}
float3 StationLight(float3 ws, float3 n)
{
    if (_CourseLight.x > 0) { float3 c = abs(mul(_CourseBox, float4(ws, 1)).xyz); if (max(c.x, max(c.y, c.z)) < 1) return lerp(_CourseLight.y, _CourseLight.x, saturate(dot(n, _CourseUp.xyz) * .5 + .5)); }
    float3 w = float3(-ws.x, ws.z, ws.y) * 100, m = float3(-n.x, n.z, n.y), u = (w - _LightLo0.xyz) / _LightSize0.xyz, e = min(u, 1 - u) * _LightSize0.xyz; float in0 = _StationGrid > 1.5 ? saturate(min(e.x, min(e.y, e.z)) / 800) : 1; float3 l = 0;   // eight metres to go from one box to the other
    [branch] if (in0 > 0) l = LightBox(_LightM0, TEXTURE3D_ARGS(_LightA0, sampler_LinearClamp), _LightB0, u, _LightCells0.xyz, _LightSize0.w, m) * in0;
    [branch] if (in0 < 1) l += LightBox(_LightM1, TEXTURE3D_ARGS(_LightA1, sampler_LinearClamp), _LightB1, (w - _LightLo1.xyz) / _LightSize1.xyz, _LightCells1.xyz, _LightSize1.w, m) * (1 - in0);
    return l;
}
#endif
