V v(A i)
{
    V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float3 w = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(w); o.ws = UE(w); o.fog = ComputeFogFactor(o.cs.z); o.lm = i.b * unity_LightmapST.xy + unity_LightmapST.zw;
    float3 n = TransformObjectToWorldNormal(i.n), t = TransformObjectToWorldDir(i.t.xyz); o.nm = float4(UEn(n), -i.t.w * GetOddNegativeScale()); o.tg = UEn(t);
    float2 a = float2(i.a.x, 1 - i.a.y), b = float2(i.b.x, 1 - i.b.y), c = float2(i.c.x, 1 - i.c.y), d = float2(i.d.x, 1 - i.d.y);
    GameUV(o.ws, o.nm, float4(o.tg, 0), float4(a, b), float4(c, d), UE(GetCameraPositionWS()), _Time.y, o); return o;
}
