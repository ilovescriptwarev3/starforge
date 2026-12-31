using System; using System.IO; using System.Linq; using System.Reflection; using System.Collections.Generic; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
/// Takes the same pictures everywhere, for the PC look and for the headset look, so tools/look.py can compare them. tools/questlook.sh runs it.
public static class StationLook
{
    const int W = 640, H = 400;
    public static void Pictures()
    {
        string kind = Environment.GetEnvironmentVariable("LOOK") ?? "pc", dir = "../pictures/look/" + kind; Directory.CreateDirectory(dir); ShaderUtil.allowAsyncCompilation = false; var only = Environment.GetEnvironmentVariable("LOOK_ONLY"); int errors = 0; Application.logMessageReceived += (m, s, t) => { if (t is LogType.Error or LogType.Exception) errors++; };
        Debug.Log($"KITL {kind}: {EditorUserBuildSettings.activeBuildTarget}, {SystemInfo.graphicsDeviceName}");
        int full = QualitySettings.globalTextureMipmapLimit; QualitySettings.globalTextureMipmapLimit = 1;   // half size: a PC has to unpack the headset textures, and at full size they do not fit in memory
        foreach (var n in new[] { "TackleBall", "Club", "ZDrift", "Central", "Parkour", "Transit", "Scraprun", "Structure", "Shuttle", "Ares", "Ares2" }) { if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains(n)) continue; try { One(n, dir); } catch (Exception e) { Debug.LogError($"KITL {n}: {e}"); } EditorSceneManager.NewScene(NewSceneSetup.EmptyScene); EditorUtility.UnloadUnusedAssetsImmediate(); GC.Collect(); }
        QualitySettings.globalTextureMipmapLimit = full;
        Debug.Log($"KITL done, errors {errors}"); EditorApplication.Exit(0);
    }
    static void One(string n, string dir)
    {
        bool own = n is "Shuttle" or "Ares" or "Ares2"; StationDistrict.ForgetAll(); EditorSceneManager.OpenScene("Assets/Station/Station.unity"); foreach (var g in own || n == "Structure" ? new[] { n } : new[] { "Structure", n }) EditorSceneManager.OpenScene("Assets/Station/Scenes/" + g + ".unity", OpenSceneMode.Additive);
        var lo = UnityEngine.Object.FindAnyObjectByType<StationLoader>(); var flow = UnityEngine.Object.FindAnyObjectByType<GameFlow>(); foreach (var d in UnityEngine.Object.FindObjectsByType<StationDistrict>(FindObjectsSortMode.None)) d.ApplyLight(); foreach (var d in lo.districts) if (d.far) d.far.SetActive(!own && d.name != n && d.name != "Structure");
        Shader.SetGlobalFloat("_StationExposureBias", lo.bakedBrightness - 1); var c = lo.player.head.GetComponent<Camera>(); var f = BindingFlags.Instance | BindingFlags.NonPublic; typeof(GameFlow).GetField("cam", f).SetValue(flow, c); var map = flow.maps.First(m => m.name == (own ? n : "Orion")); typeof(GameFlow).GetMethod("Look", f).Invoke(flow, new object[] { map });
        c.transform.SetParent(null); var ring = map.gravity ? map.gravity : lo.player.ringGravity; Physics.SyncTransforms();
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByName(n); var rs = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<MeshRenderer>()).Where(r => r.bounds.size.magnitude is > 1 and < 80).ToArray(); Vector3 mid = Vector3.zero; foreach (var r in rs) mid += r.bounds.center / rs.Length;
        // places spread over the whole map where a person can stand: something under the feet, nothing around the head
        Vector3 Up(Vector3 p) { var u = ring ? ring.Up(p, out float g) : Vector3.up; return u == Vector3.zero ? Vector3.up : u; }
        var stand = new List<Vector3>(); foreach (var r in rs.OrderBy(r => Animator.StringToHash(r.name + r.bounds.center.ToString("0.0"))).Take(4000)) { var p = r.bounds.center; var u = Up(p); if (Physics.Raycast(p + u * 3, -u, out var hit, 12)) { var e = hit.point + Up(hit.point) * 1.7f; if (!Physics.CheckSphere(e, .7f)) stand.Add(e); } }
        if (stand.Count == 0) foreach (var r in rs.Where((_, i) => i % 97 == 0)) stand.Add(r.bounds.center + Up(r.bounds.center) * (r.bounds.extents.magnitude + 1.7f));
        var pick = new List<Vector3> { stand[0] }; while (pick.Count < Mathf.Min(12, stand.Count)) pick.Add(stand.OrderByDescending(s => pick.Min(q => (q - s).sqrMagnitude)).First());
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; var o2 = new Texture2D(W, H, TextureFormat.RGB24, false); c.targetTexture = rt; c.fieldOfView = 85; int k = 0;
        foreach (var e in pick) for (int side = 0; side < 2; side++) { var u = Up(e); var way = Vector3.ProjectOnPlane(mid - e, u); if (way.sqrMagnitude < .1f) way = Vector3.Cross(u, Vector3.right); if (side == 1) way = Vector3.Cross(u, way); c.transform.SetPositionAndRotation(e, Quaternion.LookRotation(way, u)); c.Render(); c.Render(); RenderTexture.active = rt; o2.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = null; File.WriteAllBytes($"{dir}/{n}_{k++:00}.png", o2.EncodeToPNG()); }
        c.targetTexture = null; rt.Release(); var kinds = new Dictionary<string, int>(); foreach (var r in rs) foreach (var m in r.sharedMaterials) if (m) foreach (var id in m.GetTexturePropertyNameIDs()) { var t = m.GetTexture(id); if (t) { var s = t.graphicsFormat.ToString(); kinds[s] = kinds.TryGetValue(s, out int q) ? q + 1 : 1; } } var lm = LightmapSettings.lightmaps.Where(l => l.lightmapColor).Select(l => l.lightmapColor).ToArray();
        Debug.Log($"KITL {n}: {k} pictures, {stand.Count} places, light {lm.Length} x {(lm.Length > 0 ? lm[0].graphicsFormat + " " + lm[0].width : "-")}, textures {string.Join(" ", kinds.Select(q => q.Key + ":" + q.Value))}, broken materials {rs.Count(r => r.sharedMaterials.Any(m => !m || m.shader.name.Contains("Error")))}");
    }
}
