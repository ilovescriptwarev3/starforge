using System.Collections.Generic; using UnityEngine;

/// One per district scene: which pieces are solid, and the game's baked light for each piece.
[ExecuteAlways] public class StationDistrict : MonoBehaviour
{
    public string district;
    public Texture2D[] lightTextures; public Renderer[] lit; public int[] litTexture; public Vector4[] litScale;
    static readonly List<Texture2D> shared = new List<Texture2D>();
    public static void ForgetAll() { shared.Clear(); LightmapSettings.lightmaps = new LightmapData[0]; }
    void OnEnable() { live.Add(this); look = Time.frameCount + 5; ApplyLight(); }
    void OnDisable() { live.Remove(this); look = Time.frameCount + 5; }
    static readonly List<StationDistrict> live = new List<StationDistrict>(); static int look; public static int Mended;
    // In a built game Unity adds a scene's own saved light list after OnEnable and moves every index along; when one unloads it can shift them again. So look once more for a few frames after either.
    void Update() { if (Application.isPlaying && Time.frameCount <= look && live.Count > 0 && live[0] == this) Mend(); }
    static void Mend()
    {
        var maps = LightmapSettings.lightmaps; bool same = maps.Length == shared.Count; for (int i = 0; same && i < maps.Length; i++) same = maps[i].lightmapColor == shared[i]; if (!same) { var all = new LightmapData[shared.Count]; for (int i = 0; i < all.Length; i++) all[i] = new LightmapData { lightmapColor = shared[i] }; LightmapSettings.lightmaps = all; }
        foreach (var d in live) { if (d.lightTextures == null || d.lit == null) continue; bool wrong = !same; for (int i = 0; i < d.lit.Length && !wrong; i++) if (d.lit[i]) wrong = d.lit[i].lightmapIndex != shared.IndexOf(d.lightTextures[d.litTexture[i]]); if (wrong) { d.ApplyLight(); Mended++; } }
    }
    public void ApplyLight()
    {
        if (lightTextures == null) return; var maps = new List<LightmapData>(LightmapSettings.lightmaps); if (maps.Count < shared.Count || maps.Count == 0) { maps.Clear(); foreach (var t in shared) maps.Add(new LightmapData { lightmapColor = t }); }
        var map = new int[lightTextures.Length]; for (int i = 0; i < map.Length; i++) { int k = shared.IndexOf(lightTextures[i]); if (k < 0) { k = shared.Count; shared.Add(lightTextures[i]); maps.Add(new LightmapData { lightmapColor = lightTextures[i] }); } map[i] = k; }
        LightmapSettings.lightmapsMode = LightmapsMode.NonDirectional; LightmapSettings.lightmaps = maps.ToArray();
        for (int i = 0; i < lit.Length; i++) if (lit[i]) { lit[i].lightmapIndex = map[litTexture[i]]; lit[i].lightmapScaleOffset = litScale[i]; }
    }
}
