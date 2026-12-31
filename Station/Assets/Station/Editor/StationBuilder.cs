using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Experimental.Rendering; using UnityEngine.Rendering; using UnityEngine.SceneManagement;
[Serializable] public class PLight { public int mesh, tex; public float[] st, s0, a0, s1, a1, n; }
[Serializable] public class PTex { public string name; public int w, h; }
[Serializable] public class PStart { public string name; public float[] pos, fwd; }
[Serializable] public class Placed { public int mesh, light; public string id, group, level, name; public bool far, solid, hidden; public float[] pos, rot, scale; public string[] mats; }
[Serializable] public class PFile { public string[] meshes; public Placed[] place; public PLight[] lights; public PTex[] lightTex; public PStart[] starts; }
public static class StationBuilder
{
    const string S = "Assets/Station/"; static PFile Load() => JsonUtility.FromJson<PFile>(File.ReadAllText("Data/place.json")); static string Safe(string n) => string.Concat(n.Select(c => char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_'));
    static string MeshPath(PFile f, int i) => S + "Meshes/" + i.ToString("D4") + "_" + Safe(f.meshes[i]) + ".asset";
    public static void All() { StarforgeSetup.Materials(); Meshes(); Light(); Scenes(); }
    /// Only makes meshes that are not there yet, then the scenes.
    public static void Update() { AssetDatabase.Refresh(); onlyNew = true; try { Meshes(); } finally { onlyNew = false; } StarforgeSetup.Materials(); Scenes(); }
    /// Update, and unpack any baked light that is missing.
    public static void UpdateLit() { AssetDatabase.Refresh(); onlyNew = true; try { Meshes(); } finally { onlyNew = false; } Light(); StarforgeSetup.Materials(); Scenes(); }
    static bool onlyNew;
    /// The districts exactly as the game has them, dropping every edit.
    public static void Fresh() { StationGameplay.forget = true; Update(); StationGameplay.forget = false; }
    public static void MaterialsOnly() { AssetDatabase.Refresh(); StarforgeSetup.Materials(); Scenes(); }
    public static void Resume() { Light(); Scenes(); }
    public static void Refresh() { AssetDatabase.DeleteAsset("Assets/Starforge/Materials"); Directory.CreateDirectory("Assets/Starforge/Materials"); AssetDatabase.DeleteAsset("Assets/Station/Light"); AssetDatabase.Refresh(); StarforgeSetup.Materials(); Meshes(); Light(); Scenes(); }
    public static void Meshes()
    {
        var f = Load(); Directory.CreateDirectory(S + "Meshes"); var slots = new List<string[]>(); AssetDatabase.StartAssetEditing();
        try { using var r = new BinaryReader(File.OpenRead("Data/meshes.bin")); string Str() => System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadUInt16())); T[] Arr<T>(int n, int size) where T : struct { var b = r.ReadBytes(n * size); var a = new T[n]; var h = System.Runtime.InteropServices.GCHandle.Alloc(a, System.Runtime.InteropServices.GCHandleType.Pinned); System.Runtime.InteropServices.Marshal.Copy(b, 0, h.AddrOfPinnedObject(), b.Length); h.Free(); return a; }
            for (int i = 0; i < f.meshes.Length; i++) { var m = new Mesh { name = Str() }; int n = r.ReadInt32(); bool pc = r.ReadByte() != 0; bool u1 = r.ReadByte() != 0, u2 = r.ReadByte() != 0, u3 = r.ReadByte() != 0; if (n > 65000) m.indexFormat = IndexFormat.UInt32; m.vertices = Arr<Vector3>(n, 12); m.normals = Arr<Vector3>(n, 12); m.uv = Arr<Vector2>(n, 8); if (u1) m.uv2 = Arr<Vector2>(n, 8); if (u2) m.uv3 = Arr<Vector2>(n, 8); if (u3) m.uv4 = Arr<Vector2>(n, 8); if (pc) m.colors32 = Arr<Color32>(n, 4);
                m.subMeshCount = r.ReadInt32(); for (int k = 0; k < m.subMeshCount; k++) m.SetTriangles(Arr<int>(r.ReadInt32(), 4), k); m.RecalculateBounds(); if (onlyNew && File.Exists(MeshPath(f, i))) { UnityEngine.Object.DestroyImmediate(m); continue; } AssetDatabase.CreateAsset(m, MeshPath(f, i)); } }
        finally { AssetDatabase.StopAssetEditing(); } AssetDatabase.SaveAssets(); Debug.Log("KITS meshes " + f.meshes.Length);
    }
    public static void RelightAll() { force = true; Light(); Scenes(); }
    /// Some props have all their light coordinates on one point: they take a single spot of their light patch, so the whole patch is unpacked for them.
    public static bool OnePoint(Mesh m) { var u = m.uv2; if (u.Length == 0) return false; int same = 0; for (int i = 0; i < u.Length; i++) if ((u[i] - u[0]).sqrMagnitude < 1e-5f) same++; return same > u.Length * .9f; }
    static Mesh patch; static Mesh Patch { get { if (!patch) { patch = new Mesh { vertices = new[] { Vector3.zero, Vector3.right, Vector3.up, Vector3.one }, normals = Enumerable.Repeat(Vector3.up, 4).ToArray(), uv = new Vector2[4], uv2 = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) } }; patch.triangles = new[] { 0, 1, 2, 2, 1, 3, 0, 2, 1, 2, 3, 1 }; } return patch; } }
    static bool force; public static void Relight() { force = true; Light(); }
    public static void Light()
    {
        var f = Load(); Directory.CreateDirectory(S + "Light"); var mat = new Material(Shader.Find("Hidden/StationBake")) { hideFlags = HideFlags.HideAndDontSave }; int done = 0, flat = 0; float lo = 1e9f, hi = 0, sum = 0; var t0 = DateTime.Now; const int Cap = 2048;
        for (int k = 0; k < f.lightTex.Length; k++)
        {
            var t = f.lightTex[k]; var path = S + "Light/" + Safe(t.name) + ".exr"; if (!force && File.Exists(path)) continue; var raw = new Texture2D(t.w, t.h, TextureFormat.DXT5, false, true) { wrapMode = TextureWrapMode.Clamp }; raw.LoadRawTextureData(File.ReadAllBytes("../raw/lightmaps/" + t.name + ".dxt")); raw.Apply(false, true);
            int w = Mathf.Min(Cap, t.w), h = Mathf.Max(4, w * t.h / t.w / 2); var a = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear); var b = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear); a.filterMode = b.filterMode = FilterMode.Point;
            var cb = new CommandBuffer(); cb.SetRenderTarget(a); cb.ClearRenderTarget(false, true, Color.clear); cb.SetGlobalTexture("_Raw", raw);
            foreach (var l in f.lights) { if (l.tex != k) continue; var m = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath(f, l.mesh)); var p = new MaterialPropertyBlock(); Vector4 V(float[] q) => new Vector4(q[0], q[1], q[2], q[3]); p.SetVector("_St", V(l.st)); p.SetVector("_S0", V(l.s0)); p.SetVector("_A0", V(l.a0)); p.SetVector("_S1", V(l.s1)); p.SetVector("_A1", V(l.a1)); for (int j = 0; j < 3; j++) p.SetVector("_N" + j, new Vector4(l.n[j * 3], l.n[j * 3 + 1], l.n[j * 3 + 2])); if (OnePoint(m)) { cb.DrawMesh(Patch, Matrix4x4.identity, mat, 0, 0, p); continue; } for (int j = 0; j < m.subMeshCount; j++) cb.DrawMesh(m, Matrix4x4.identity, mat, j, 0, p); }
            Graphics.ExecuteCommandBuffer(cb); cb.Release(); for (int j = 0; j < 4; j++) { Graphics.Blit(a, b, mat, 1); (a, b) = (b, a); }
            RenderTexture.active = a; var o = new Texture2D(w, h, TextureFormat.RGBAHalf, false, true) { wrapMode = TextureWrapMode.Clamp, name = t.name }; o.ReadPixels(new Rect(0, 0, w, h), 0, 0); o.Apply(); RenderTexture.active = null; RenderTexture.ReleaseTemporary(a); RenderTexture.ReleaseTemporary(b); UnityEngine.Object.DestroyImmediate(raw);
            { var px = o.GetPixels(); float mean = 0; int cov = 0; for (int q = 0; q < px.Length; q += 7) if (px[q].a > .5f) { mean += px[q].maxColorComponent; cov++; } if (cov > 0) { lo = Mathf.Min(lo, mean / cov); hi = Mathf.Max(hi, mean / cov); sum += mean / cov; } else flat++; }
            File.WriteAllBytes(path, o.EncodeToEXR(Texture2D.EXRFlags.CompressZIP)); UnityEngine.Object.DestroyImmediate(o); if (++done % 40 == 0) EditorUtility.UnloadUnusedAssetsImmediate();
        }
        AssetDatabase.Refresh(); Debug.Log($"KITS light brightness mean {sum / Mathf.Max(1, done):F3} lowest {lo:F3} highest {hi:F2}"); Debug.Log($"KITS light textures {done} blank {flat} in {(DateTime.Now - t0).TotalSeconds:F0}s");
    }
    static readonly string[] Groups = { "Structure", "TackleBall", "Club", "Parkour", "Central", "Scraprun", "ZDrift", "Transit", "LevelEditor" };
    public static void Scenes()
    {
        var f = Load(); StationExtras.Import(); Directory.CreateDirectory(S + "Scenes"); var meshes = f.meshes.Select((_, i) => AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath(f, i))).ToArray(); var mats = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Starforge/Materials" }).Select(g => AssetDatabase.GUIDToAssetPath(g)).Where(q => !GameMats.Replaced.Contains(Path.GetFileNameWithoutExtension(q))).Select(q => AssetDatabase.LoadAssetAtPath<Material>(q)).ToDictionary(m => m.name);
        if (mats.ContainsKey("M_PlaceBallSign")) mats["M_PlaceBallSign"] = StationGameplay.SignMat(); GameMats.Use(mats); { var need = new HashSet<string>(GameMats.File_.materials.Where(g => g.tangent).Select(g => g.name)); GameMats.Tangents(f.place.Where(p => p.mats.Any(m => m != null && need.Contains(m))).Select(p => meshes[p.mesh])); } var grey = mats["MI_BasicColor_GrayMedium"]; { var ch = f.place.First(p => p.name == "SM_Quest_ChipCube_01a"); StationKiosks.Chip = (meshes[ch.mesh], mats[ch.mats[0]]); } var bounds = new Dictionary<string, Bounds>(); int nomat = 0; Vector3 V3(float[] a) => new Vector3(a[0], a[1], a[2]);
        Renderer Make(Placed p, Transform parent) { var g = new GameObject(p.name) { isStatic = false }; g.transform.SetParent(parent, false); g.transform.SetPositionAndRotation(V3(p.pos), new Quaternion(p.rot[0], p.rot[1], p.rot[2], p.rot[3])); g.transform.localScale = V3(p.scale); g.AddComponent<MeshFilter>().sharedMesh = meshes[p.mesh]; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = p.mats.Select(n => { if (n != null && mats.TryGetValue(n, out var m)) return m; nomat++; return grey; }).ToArray(); r.shadowCastingMode = p.far ? ShadowCastingMode.Off : ShadowCastingMode.On; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return r; }
        foreach (var gname in Groups.Concat(StationMaps.Names))
        {
            var kept = StationGameplay.Read(S + "Scenes/" + gname + ".unity"); var by = new Dictionary<string, GameObject>();
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var root = new GameObject(gname); var d = root.AddComponent<StationDistrict>(); d.enabled = false; d.district = gname; var solid = new List<MeshFilter>(); var lit = new List<Renderer>(); var lt = new List<int>(); var ls = new List<Vector4>(); var tex = new List<Texture2D>(); var levels = new Dictionary<string, Transform>(); bool any = false; Bounds b = default;
            foreach (var p in f.place) { if (p.group != gname || p.far) continue; if (!levels.TryGetValue(p.level, out var par)) { par = new GameObject("Area " + p.level).transform; par.SetParent(root.transform, false); levels[p.level] = par; } var r = Make(p, par); if (p.hidden) r.enabled = false; var pc = r.gameObject.AddComponent<StationPiece>(); pc.Remember(p.id); pc.seen = StationExtras.Seen(p.id); by[p.id] = r.gameObject; if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                if (p.solid && StationPiece.OnlyBalls(p.name)) pc.ballOnly = true; else if (p.solid) { pc.solid = true; solid.Add(r.GetComponent<MeshFilter>()); pc.climb = (System.Text.RegularExpressions.Regex.IsMatch(p.name, "GrabBar|GrabConveyor|Handle|Ladder|ClimbHold")); }
                if (p.light >= 0) { var l = f.lights[p.light]; var t = AssetDatabase.LoadAssetAtPath<Texture2D>(S + "Light/" + Safe(f.lightTex[l.tex].name) + ".exr"); if (t) { int k = tex.IndexOf(t); if (k < 0) { k = tex.Count; tex.Add(t); } lit.Add(r); lt.Add(k); ls.Add(new Vector4(l.st[0], l.st[1], l.st[2], l.st[3])); } } }
            d.lightTextures = tex.ToArray(); d.lit = lit.ToArray(); d.litTexture = lt.ToArray(); d.litScale = ls.ToArray(); d.enabled = true; bounds[gname] = b; StationGameplay.Add(gname, root.transform, by); StationKiosks.Add(gname, root.transform, by); StationMaps.Add(gname, root.transform, by); StationExtras.Add(root.transform); StationGameplay.Apply(kept, gname, root.transform, by); EditorSceneManager.SaveScene(sc, S + "Scenes/" + gname + ".unity"); Debug.Log($"KITS {gname}: {levels.Count} areas, solid {solid.Count}, lit {lit.Count}, bounds {b.center} {b.size}");
        }
        var main = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single); OrionLighting.Apply("Summer 26"); Color Soft(Color c, float g) => Color.Lerp(c * 1.6f, new Color(g, g, g * 1.08f), .7f); RenderSettings.ambientSkyColor = Soft(RenderSettings.ambientSkyColor, .62f); RenderSettings.ambientEquatorColor = Soft(RenderSettings.ambientEquatorColor, .5f); RenderSettings.ambientGroundColor = Soft(RenderSettings.ambientGroundColor, .4f); var cam = Camera.main; cam.farClipPlane = 1500; cam.nearClipPlane = .05f;
        var ring = new GameObject("Ring gravity").AddComponent<DriftRingGravity>(); var lo = new GameObject("Station loader").AddComponent<StationLoader>(); var far = new GameObject("Far copies").transform; var list = new List<StationLoader.District>();
        foreach (var g in Groups) { var fr = new GameObject(g + " (far)"); fr.transform.SetParent(far, false); int n = 0; foreach (var p in f.place) if (p.group == g && p.far) { Make(p, fr.transform); n++; } if (n == 0) { UnityEngine.Object.DestroyImmediate(fr); fr = null; } list.Add(new StationLoader.District { name = g, scene = S + "Scenes/" + g + ".unity", bounds = bounds[g], far = fr, alwaysLoaded = g == "Structure" }); }
        StationGameplay.Grid(lo); lo.districts = list.ToArray(); var pl = new GameObject("DriftPlayer").AddComponent<DriftPlayer>(); pl.externalWorld = true; pl.ringGravity = ring; cam.transform.SetParent(pl.transform, false); cam.transform.localPosition = new Vector3(0, 1.6f, 0); cam.transform.localRotation = Quaternion.identity; pl.head = cam.transform; lo.player = pl;
        foreach (var x in new[] { -1, 1 }) { var h = new GameObject(x < 0 ? "Left hand" : "Right hand").transform; h.SetParent(pl.transform, false); h.localPosition = new Vector3(x * .25f, 1.1f, .35f); if (x < 0) pl.leftHand = h; else pl.rightHand = h; } StationExtras.Body(pl);
        var sr = new GameObject("Starts").transform; var st = new List<Transform>(); foreach (var g in Enum.GetNames(typeof(StationLoader.Start_)))
        {   // the game's own spawn point nearest the middle of the district, on its outer ring
            var c = bounds[g].center; var up0 = ring.Up(c, out _); var best = f.starts.Where(q => { var v = V3(q.pos); return g == "Central" ? new Vector2(v.x, v.y).magnitude < 95 : new Vector2(v.x, v.y).magnitude > 210 && Vector3.Angle(ring.Up(v, out _), up0) < 5; }).OrderBy(q => (V3(q.pos) - c).sqrMagnitude).FirstOrDefault(); if (g == "Club") best = f.starts.Where(q => q.name == "CLB_LowerLevel_01").OrderBy(q => (V3(q.pos) - new Vector3(-234.1f, 172.7f, 77.5f)).sqrMagnitude).FirstOrDefault() ?? best; /* its entrance; the others are in the air */ var tr = new GameObject(g).transform; tr.SetParent(sr); var pos = best != null ? V3(best.pos) : c; var up = ring.Up(pos, out _); var fw = best != null ? Vector3.ProjectOnPlane(V3(best.fwd), up) : Vector3.forward; tr.SetPositionAndRotation(pos, Quaternion.LookRotation(fw.sqrMagnitude > .01f ? fw : Vector3.forward, up)); st.Add(tr); Debug.Log($"KITS start {g}: {(best != null ? best.name : "none, using centre")} {pos}"); }
        var game = new GameObject("Station game").AddComponent<StationGame>(); game.player = pl; game.sounds = StationGameplay.Sounds(); game.kiosks = StationKiosks.Book(); lo.starts = st.ToArray(); StationMaps.Main(lo, pl, ring, f.starts, bounds, () => { RenderSettings.ambientSkyColor = Soft(RenderSettings.ambientSkyColor, .62f); RenderSettings.ambientEquatorColor = Soft(RenderSettings.ambientEquatorColor, .5f); RenderSettings.ambientGroundColor = Soft(RenderSettings.ambientGroundColor, .4f); }); StationExtras.MapLight(UnityEngine.Object.FindAnyObjectByType<GameFlow>()); pl.transform.SetPositionAndRotation(st[0].position, st[0].rotation); EditorSceneManager.SaveScene(main, S + "Station.unity"); EditorBuildSettings.scenes = new[] { S + "Station.unity" }.Concat(Groups.Concat(StationMaps.Names).Select(g => S + "Scenes/" + g + ".unity")).Select(x => new EditorBuildSettingsScene(x, true)).ToArray(); PlayerSettings.productName = "Station (private)"; AssetDatabase.SaveAssets(); Debug.Log($"KITS scenes done, pieces {f.place.Length}, slots without material {nomat}");
    }
    public static void OpenMain() { EditorSceneManager.OpenScene(S + "Station.unity"); }
    [MenuItem("Station/Open every district for editing")] public static void OpenAll() { EditorSceneManager.OpenScene(S + "Station.unity"); foreach (var g in Groups) EditorSceneManager.OpenScene(S + "Scenes/" + g + ".unity", OpenSceneMode.Additive); foreach (var d in UnityEngine.Object.FindAnyObjectByType<StationLoader>().districts) if (d.far) d.far.SetActive(false); }

    // Same pictures as Check, but only one district in memory at a time.
    public static void CheckLight()
    {
        ShaderUtil.allowAsyncCompilation = false; const int W = 720, H = 420; var names = Enum.GetNames(typeof(StationLoader.Start_)); Directory.CreateDirectory("../pictures");
        foreach (var n in names)
        {
            StationDistrict.ForgetAll(); EditorSceneManager.OpenScene(S + "Station.unity"); foreach (var g in new[] { "Structure", n }) EditorSceneManager.OpenScene(S + "Scenes/" + g + ".unity", OpenSceneMode.Additive); EditorUtility.UnloadUnusedAssetsImmediate();
            var lo = UnityEngine.Object.FindAnyObjectByType<StationLoader>(); foreach (var d in lo.districts) if (d.far) d.far.SetActive(d.name != n && d.name != "Structure"); foreach (var d in UnityEngine.Object.FindObjectsByType<StationDistrict>(FindObjectsSortMode.None)) d.ApplyLight();
            var c = lo.player.head.GetComponent<Camera>(); c.transform.SetParent(null); var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; c.targetTexture = rt; c.fieldOfView = 80; var s = lo.starts.First(t => t.name == n); var o = new Texture2D(W * 2, H * 2);
            for (int k = 0; k < 4; k++) { float up = k == 0 ? .8f : k == 1 ? 14 : 30; c.transform.SetPositionAndRotation(s.position + s.up * up, s.rotation * Quaternion.Euler(k == 0 ? 0 : k == 1 ? 18 : 30, k == 0 ? 0 : k == 1 ? 180 : k == 2 ? 60 : -60, 0)); c.Render(); c.Render(); RenderTexture.active = rt; o.ReadPixels(new Rect(0, 0, W, H), k % 2 * W, (1 - k / 2) * H); }
            RenderTexture.active = null; File.WriteAllBytes("../pictures/" + n + ".png", o.EncodeToPNG()); c.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(o); Debug.Log("KITS picture " + n);
        }
    }
    public static void Check()
    {
        OpenAll(); ShaderUtil.allowAsyncCompilation = false; foreach (var d in UnityEngine.Object.FindObjectsByType<StationDistrict>(FindObjectsSortMode.None)) d.ApplyLight(); var lo = UnityEngine.Object.FindAnyObjectByType<StationLoader>(); var ring = lo.player.ringGravity;
        var t = System.Diagnostics.Stopwatch.StartNew(); var parts = StationLoader.Gather(); double g0 = t.Elapsed.TotalSeconds; var sim = DriftPlayer.BuildFrom(parts, DriftPlayer.Kinds); Debug.Log($"KITS collision {sim.Triangles} triangles, gather {g0:F1}s build {t.Elapsed.TotalSeconds - g0:F1}s");
        const int W = 720, H = 420; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; var c = lo.player.head.GetComponent<Camera>(); c.targetTexture = rt; c.fieldOfView = 80; var sheet = new Texture2D(W * 2, H * lo.starts.Length); int row = lo.starts.Length - 1; c.transform.SetParent(null);
        foreach (var s in lo.starts) { for (int k = 0; k < 2; k++) { c.transform.SetPositionAndRotation(s.position + s.up * (k == 0 ? .8f : 14), s.rotation * Quaternion.Euler(k == 0 ? 0 : 18, k == 0 ? 0 : 180, 0)); c.Render(); c.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), k * W, row * H); } row--; }
        sheet.Apply(); File.WriteAllBytes("../station_check.png", sheet.EncodeToPNG()); c.fieldOfView = 60; c.transform.SetPositionAndRotation(new Vector3(150, 330, -620), Quaternion.LookRotation(new Vector3(-150, -330, 790))); c.farClipPlane = 4000; c.Render(); c.Render(); RenderTexture.active = rt; var o = new Texture2D(W, H); o.ReadPixels(new Rect(0, 0, W, H), 0, 0); File.WriteAllBytes("../station_outside.png", o.EncodeToPNG()); sim.Dispose();
    }
}
public static class StationDebug
{
    // Drop a player at every start for 4 seconds under the ring's gravity and see that they land and stay.
    public static unsafe void Drop()
    {
        StationBuilder.OpenAll(); var lo = UnityEngine.Object.FindAnyObjectByType<StationLoader>(); var ring = lo.player.ringGravity; var parts = StationLoader.Gather();
        var mem = System.Diagnostics.Process.GetCurrentProcess(); long m0 = mem.PrivateMemorySize64; var bt = System.Diagnostics.Stopwatch.StartNew(); var world = DriftPlayer.BuildFrom(parts, DriftPlayer.Kinds); mem.Refresh(); Debug.Log($"KITD collision {world.Triangles} triangles in {bt.Elapsed.TotalSeconds:F1}s, memory {m0 >> 20} -> {mem.PrivateMemorySize64 >> 20} MB, peak {mem.PeakPagedMemorySize64 >> 20} MB");
        foreach (var s in lo.starts)
        {
            var sim = new DriftSim(new[] { 1.0 }, new[] { true }); sim.TakeWorldFrom(world); world = sim; new DriftConfig().Write(sim.Config); var a = s.position + s.up * 1.1f; sim.Reset(a.z * 100, a.x * 100, a.y * 100, 0); var q = s.rotation; double* o = (double*)(sim.Player + 0x18); o[0] = q.z; o[1] = q.x; o[2] = q.y; o[3] = q.w;
            Vector3 H() => new Vector3((float)(sim.P(8) * .01), (float)(sim.P(16) * .01), (float)(sim.P(0) * .01)); double worst = 0; var w = new System.Diagnostics.Stopwatch();
            for (int i = 0; i < 288; i++) { var up = ring.Up(H(), out float g); *(double*)sim.Config = g; double* u = (double*)(sim.Player + 0x3c8); u[0] = up.z; u[1] = up.x; u[2] = up.y; w.Restart(); sim.Step(1 / 72.0); if (i > 20) worst = Math.Max(worst, w.Elapsed.TotalMilliseconds); }
            var d = H() - a; var U = ring.Up(H(), out float gg); var v = new Vector3((float)sim.P(0x40), (float)sim.P(0x48), (float)sim.P(0x38)) * .01f; Debug.Log($"KITD drop {s.name}: fell {-Vector3.Dot(d, U):F2} m, sideways {Vector3.ProjectOnPlane(d, U).magnitude:F2} m, speed at end {v.magnitude:F2} m/s, gravity {gg}, slowest step {worst:F2} ms");
        }
    }
    // Tries every one of the game's spawn points in the Club and lists how far you fall and how much open space is in front.
    public static unsafe void ClubStarts()
    {
        StationBuilder.OpenAll(); var ring = UnityEngine.Object.FindAnyObjectByType<StationLoader>().player.ringGravity; var parts = StationLoader.Gather(); var world = DriftPlayer.BuildFrom(parts, DriftPlayer.Kinds);
        foreach (var l in File.ReadAllLines("../raw/club_starts.txt"))
        {
            var f = l.Split('|'); var n = f[1].Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); var p = new Vector3(n[0], n[1], n[2]); var up = ring.Up(p, out _); var sim = new DriftSim(new[] { 1.0 }, new[] { true }); sim.TakeWorldFrom(world); world = sim; new DriftConfig().Write(sim.Config);
            var a = p + up * 1.1f; sim.Reset(a.z * 100, a.x * 100, a.y * 100, 0); double* o = (double*)(sim.Player + 0x18); var q = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward, up), up); o[0] = q.z; o[1] = q.x; o[2] = q.y; o[3] = q.w; Vector3 H() => new Vector3((float)(sim.P(8) * .01), (float)(sim.P(16) * .01), (float)(sim.P(0) * .01));
            for (int i = 0; i < 288; i++) { var u0 = ring.Up(H(), out float g); *(double*)sim.Config = g; double* u = (double*)(sim.Player + 0x3c8); u[0] = u0.z; u[1] = u0.x; u[2] = u0.y; sim.Step(1 / 72.0); }
            Debug.Log($"KITD club {f[0]} {p} fell {Vector3.Dot(a - H(), up):F2} sideways {Vector3.ProjectOnPlane(a - H(), up).magnitude:F2}");
        }
        world.Dispose();
    }
    public static void Play() { EditorSceneManager.OpenScene("Assets/Station/Station.unity"); SessionState.SetBool("KITP", true); EditorApplication.EnterPlaymode(); }
    [InitializeOnLoadMethod] static void Watch()
    {
        if (!SessionState.GetBool("KITP", false)) return; double t0 = -1; float worst = 0;
        EditorApplication.update += () => { if (!EditorApplication.isPlaying) return; var l = UnityEngine.Object.FindAnyObjectByType<StationLoader>(); if (!l) return; if (t0 < 0) t0 = EditorApplication.timeSinceStartup; double t = EditorApplication.timeSinceStartup - t0; if (l.Ready) worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            if ((l.Ready && t > 40) || t > 150) { SessionState.SetBool("KITP", false); Debug.Log($"KITP ready {l.Ready} after start, districts loaded {l.districts.Count(d => d.loaded)} of {l.districts.Length}, triangles {(l.player.Sim != null ? l.player.Sim.Triangles : 0)}, lightmaps {LightmapSettings.lightmaps.Length}"); EditorApplication.Exit(0); } };
    }
    public static void Light()
    {
        StationBuilder.OpenAll(); ShaderUtil.allowAsyncCompilation = false; foreach (var d in UnityEngine.Object.FindObjectsByType<StationDistrict>(FindObjectsSortMode.None)) d.ApplyLight();
        var L = LightmapSettings.lightmaps; Debug.Log($"KITD maps {L.Length} null {L.Count(x => x.lightmapColor == null)} mode {LightmapSettings.lightmapsMode} active {SceneManager.GetActiveScene().name}");
        var s = UnityEngine.Object.FindObjectsByType<StationDistrict>(FindObjectsSortMode.None).First(x => x.district == "Central"); for (int i = 0; i < 3; i++) { var r = s.lit[i * 50]; var m = r.GetComponent<MeshFilter>().sharedMesh; var u = m.uv2; Debug.Log($"KITD {r.name} index {r.lightmapIndex} st {r.lightmapScaleOffset} tex {(r.lightmapIndex >= 0 && r.lightmapIndex < L.Length ? L[r.lightmapIndex].lightmapColor.name + " " + L[r.lightmapIndex].lightmapColor.format : "?")} uv2 {u.Length} {(u.Length > 5 ? u[0] + " " + u[5] : "")}"); }
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GetAssetPath(s.lightTextures[0])); var rt = RenderTexture.GetTemporary(256, 128, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear); Graphics.Blit(t, rt); RenderTexture.active = rt; var o = new Texture2D(256, 128, TextureFormat.RGBAFloat, false, true); o.ReadPixels(new Rect(0, 0, 256, 128), 0, 0); var px = o.GetPixels(); Debug.Log($"KITD {t.name} mean {px.Average(p => p.r):F3} {px.Average(p => p.g):F3} {px.Average(p => p.b):F3} max {px.Max(p => p.maxColorComponent):F2}");
        var sh = Shader.Find("Starforge/Lit"); Debug.Log("KITD keywords " + string.Join(" ", sh.keywordSpace.keywordNames));
    }
}

public class StationLightImport : AssetPostprocessor
{
    void OnPreprocessTexture() { if (!assetPath.StartsWith("Assets/Station/Light/")) return; var t = (TextureImporter)assetImporter; t.sRGBTexture = false; t.mipmapEnabled = false; t.wrapMode = TextureWrapMode.Clamp; t.maxTextureSize = 2048; t.npotScale = TextureImporterNPOTScale.None; t.alphaSource = TextureImporterAlphaSource.None;
        t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = 2048, format = TextureImporterFormat.BC6H }); t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 1024, format = TextureImporterFormat.ASTC_HDR_6x6 }); }
}
