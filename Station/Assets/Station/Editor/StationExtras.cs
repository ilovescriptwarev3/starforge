using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.SceneManagement;
/// Puts the Drifter body on the player and makes the picture boards editable. The builder calls this; Install does the same to the scenes as they are.
public static class StationExtras
{
    const string B = "Assets/Station/Body/", D = "Assets/Station/Boards/"; [Serializable] class Skin { public string name; public float[] pos, nrm, tan, uv0, uv1, uv2, uv3, weights, bind; public int[] bones, tri; }

    // ---- the Drifter
    static Mesh Model(string n)
    {
        var path = B + n + ".asset"; var have = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (have && File.GetLastWriteTime(path) > File.GetLastWriteTime("Data/" + n + ".json")) return have; var s = JsonUtility.FromJson<Skin>(File.ReadAllText("Data/" + n + ".json")); int c = s.pos.Length / 3; Vector3 V(float[] a, int i) => new Vector3(a[i * 3], a[i * 3 + 1], a[i * 3 + 2]); Vector2[] U(float[] a) => Enumerable.Range(0, c).Select(i => new Vector2(a[i * 2], a[i * 2 + 1])).ToArray();
        var m = new Mesh { name = n }; m.vertices = Enumerable.Range(0, c).Select(i => V(s.pos, i)).ToArray(); m.normals = Enumerable.Range(0, c).Select(i => V(s.nrm, i)).ToArray(); m.tangents = Enumerable.Range(0, c).Select(i => new Vector4(s.tan[i * 4], s.tan[i * 4 + 1], s.tan[i * 4 + 2], s.tan[i * 4 + 3])).ToArray(); m.uv = U(s.uv0); m.uv2 = U(s.uv1); m.uv3 = U(s.uv2); m.uv4 = U(s.uv3); m.triangles = s.tri;
        if (s.weights != null && s.weights.Length > 0) { m.boneWeights = Enumerable.Range(0, c).Select(i => new BoneWeight { boneIndex0 = s.bones[i * 2], boneIndex1 = s.bones[i * 2 + 1], weight0 = s.weights[i * 2], weight1 = s.weights[i * 2 + 1] }).ToArray();
        m.bindposes = Enumerable.Range(0, s.bind.Length / 12).Select(i => { var a = s.bind.Skip(i * 12).Take(12).ToArray(); DrifterBody.Read(DrifterPose.Rows(new System.Numerics.Vector3(a[0], a[1], a[2]), new System.Numerics.Vector3(a[3], a[4], a[5]), new System.Numerics.Vector3(a[6], a[7], a[8]), new System.Numerics.Vector3(a[9], a[10], a[11])), out var p, out var q); return Matrix4x4.TRS(p, q, Vector3.one).inverse; }).ToArray(); } m.RecalculateBounds();
        if (have) { EditorUtility.CopySerialized(m, have); EditorUtility.SetDirty(have); return have; } AssetDatabase.CreateAsset(m, path); return m;
    }
    static Material Paint()
    {
        var from = AssetDatabase.LoadAssetAtPath<Material>("Assets/Station/Materials/Game/MI_A2RobotD.mat"); var sh = Shader.Find("Station/Drifter"); if (!sh || ShaderUtil.ShaderHasError(sh)) { Debug.LogError("KITB Drifter shader error: " + (sh ? string.Join(" | ", ShaderUtil.GetShaderMessages(sh).Take(4).Select(m => m.message + " @" + m.line)) : "missing")); return from; }
        var m = AssetDatabase.LoadAssetAtPath<Material>(B + "Drifter.mat"); if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, B + "Drifter.mat"); } m.shader = sh; m.CopyPropertiesFromMaterial(from); m.shader = sh; EditorUtility.SetDirty(m); return m;
    }
    const string Q = "Assets/Station/Spectator/";
    /// The spectator mode: its fonts, pictures, camera places and bot.
    public static Spectator Spectate()
    {
        foreach (var n in new[] { "ProggyClean", "FontAwesome" }) if (AssetImporter.GetAtPath(Q + n + ".ttf") is TrueTypeFontImporter i && (i.fontRenderingMode != FontRenderingMode.HintedRaster && n == "ProggyClean")) { i.fontRenderingMode = FontRenderingMode.HintedRaster; i.SaveAndReimport(); }
        if (AssetImporter.GetAtPath(Q + "Face.png") is TextureImporter t && (t.mipmapEnabled || t.npotScale != TextureImporterNPOTScale.None)) { t.mipmapEnabled = false; t.npotScale = TextureImporterNPOTScale.None; t.alphaIsTransparency = true; t.SaveAndReimport(); }
        var s = UnityEngine.Object.FindAnyObjectByType<Spectator>(FindObjectsInactive.Include); if (!s) s = new GameObject("Spectator").AddComponent<Spectator>(); T A<T>(string p) where T : UnityEngine.Object { var a = AssetDatabase.LoadAssetAtPath<T>(p); if (!a) Debug.LogError("KITB spectator: missing " + p); return a; }
        s.panelFont = A<Font>(Q + "ProggyClean.ttf"); s.iconFont = A<Font>(Q + "FontAwesome.ttf"); s.overlayFont = A<Font>(Q + "Excluded.ttf"); s.nameFont = A<Font>(Q + "WorkSans.ttf"); s.tagFont = A<Font>("Assets/Station/UI/MagistralMedium.otf"); s.face = A<Texture2D>(Q + "Face.png"); s.stationPlaces = A<TextAsset>(Q + "places.json"); s.looks = A<TextAsset>(Q + "looks.json");
        if (File.Exists("Data/SM_SpectaterBot_Av02.json")) { s.bot = Model("SM_SpectaterBot_Av02"); var m = AssetDatabase.LoadAssetAtPath<Material>(Q + "Bot.mat"); if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, Q + "Bot.mat"); } m.SetTexture("_BaseMap", A<Texture2D>(Q + "T_SpectatorBotAv01_Alb_e.png")); m.SetTexture("_EmissionMap", A<Texture2D>(Q + "T_SpectatorBotAv01_E.png")); m.SetColor("_EmissionColor", Color.white); m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; m.SetFloat("_Smoothness", .3f); EditorUtility.SetDirty(m); s.botMaterials = new[] { m }; }
        var dot = AssetDatabase.LoadAssetAtPath<Material>(Q + "Dot.mat"); if (!dot) { dot = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(dot, Q + "Dot.mat"); } s.dotMaterial = dot;
        EditorUtility.SetDirty(s); Debug.Log($"KITB spectator: fonts {(bool)s.panelFont} {(bool)s.iconFont} {(bool)s.overlayFont} {(bool)s.nameFont}, places {(bool)s.stationPlaces}, bot {(s.bot ? s.bot.vertexCount : 0)}"); return s;
    }
    [Serializable] class DBox { public string name; public bool include; public float[] centre, fwd, up, half; public string[] levels, vista; } [Serializable] class DFile { public string[] ids; public float[] metres; public DBox[] boxes; }
    static DFile draw; static DFile Draw => draw ??= JsonUtility.FromJson<DFile>(File.ReadAllText("Data/draw.json")); static Dictionary<string, float> metres;
    /// How far away the game still draws a piece, in metres; 0 = always.
    public static float Seen(string id) { if (metres == null) { metres = new Dictionary<string, float>(); for (int i = 0; i < Draw.ids.Length; i++) metres[Draw.ids[i]] = Draw.metres[i]; } return metres.TryGetValue(id, out var v) ? v : 0; }
    /// The game's draw distances and hiding boxes.
    public static void Detail()
    {
        Vector3 V(float[] a) => new Vector3(a[0], a[1], a[2]); draw = null; metres = null; var lo = UnityEngine.Object.FindAnyObjectByType<StationLoader>(); var d = UnityEngine.Object.FindAnyObjectByType<StationDetail>(FindObjectsInactive.Include); if (!d) d = new GameObject("Station detail").AddComponent<StationDetail>(); d.loader = lo; d.player = lo.player;
        d.boxes = Draw.boxes.Select(b => new StationDetail.Box { name = b.name, include = b.include, centre = V(b.centre), half = V(b.half), turn = Quaternion.LookRotation(V(b.fwd), V(b.up)), levels = b.levels, vista = b.vista }).ToArray(); EditorUtility.SetDirty(d); Debug.Log($"KITB detail: {Draw.ids.Length} draw distances, {d.boxes.Length} boxes");
    }
    [Serializable] class PLook { public string key; public string[] mats; public int mesh, uv; } [Serializable] class PPart { public string name, folder, variant; public int id, mesh, icon; public string[] mats; public PLook[] variants; public float[] centre, half; } [Serializable] class PMat { public string name, texture; public float[] color; } [Serializable] class PFile { public int columns, rows, meshes; public PPart[] parts; public PMat[] materials; }
    const string E = "Assets/Station/Level/";
    /// The level editor: the catalogue of parts, the plot and the editor itself.
    public static void Parts()
    {
        if (!File.Exists("Data/parts.json")) return; var f = JsonUtility.FromJson<PFile>(File.ReadAllText("Data/parts.json")); var path = E + "Parts.asset"; var cat = AssetDatabase.LoadAssetAtPath<LevelParts>(path); bool fresh = cat && File.GetLastWriteTime(path) > File.GetLastWriteTime("Data/parts.json") && File.GetLastWriteTime(path) > File.GetLastWriteTime("Data/parts.bin");
        if (!fresh)
        {
            if (AssetImporter.GetAtPath(E + "Icons.png") is TextureImporter t) { t.mipmapEnabled = false; t.maxTextureSize = 4096; t.npotScale = TextureImporterNPOTScale.None; t.textureCompression = TextureImporterCompression.Compressed; t.SaveAndReimport(); }
            var mats = new Dictionary<string, Material>(); foreach (var m in f.materials) { var q = AssetDatabase.LoadAssetAtPath<Material>(E + m.name + ".mat"); if (!q) { q = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(q, E + m.name + ".mat"); } var tex = m.texture != "" ? AssetDatabase.LoadAssetAtPath<Texture2D>(E + m.texture + ".png") : null; q.SetTexture("_BaseMap", tex); q.SetColor("_BaseColor", tex ? Color.white : new Color(m.color[0], m.color[1], m.color[2]).gamma); q.SetFloat("_Smoothness", .2f); EditorUtility.SetDirty(q); mats[m.name] = q; }
            int bad = 0; Material Mat(string n) { if (!mats.TryGetValue(n, out var m)) { m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Station/Materials/Game/" + n + ".mat"); if (!m) bad++; mats[n] = m; } return m; }
            if (cat) AssetDatabase.DeleteAsset(path); cat = ScriptableObject.CreateInstance<LevelParts>(); AssetDatabase.CreateAsset(cat, path); var meshes = new Mesh[f.meshes];
            using (var b = new BinaryReader(File.OpenRead("Data/parts.bin"))) for (int i = 0; i < f.meshes; i++)
            {
                var m = new Mesh { name = System.Text.Encoding.UTF8.GetString(b.ReadBytes(b.ReadUInt16())) }; int c = b.ReadInt32(), subs = b.ReadInt32(); T[] Get<T>(int size) where T : struct { var raw = b.ReadBytes(c * size); return System.Runtime.InteropServices.MemoryMarshal.Cast<byte, T>(raw).ToArray(); }
                if (c > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.vertices = Get<Vector3>(12); m.normals = Get<Vector3>(12); m.tangents = Get<Vector4>(16); m.uv = Get<Vector2>(8); m.uv2 = Get<Vector2>(8); m.uv3 = Get<Vector2>(8); m.uv4 = Get<Vector2>(8); m.subMeshCount = subs; for (int k = 0; k < subs; k++) { var ix = new int[b.ReadInt32()]; for (int q = 0; q < ix.Length; q++) ix[q] = b.ReadInt32(); m.SetTriangles(ix, k); } m.RecalculateBounds(); AssetDatabase.AddObjectToAsset(m, cat); meshes[i] = m;
            }
            Vector3 P(float[] a) => new Vector3(-a[0], a[2], a[1]) * .01f; Vector3 H(float[] a) => new Vector3(Mathf.Abs(a[0]), Mathf.Abs(a[2]), Mathf.Abs(a[1])) * .01f;
            cat.parts = f.parts.Select(p => new LevelParts.Part { name = p.name, folder = p.folder, variant = p.variant, id = p.id, icon = p.icon, mesh = meshes[p.mesh], mats = p.mats.Select(Mat).ToArray(), looks = p.variants.Select(v => new LevelParts.Look { key = v.key, mats = v.mats.Select(Mat).ToArray(), mesh = v.mesh >= 0 ? meshes[v.mesh] : null, uv = v.uv }).ToArray(), centre = P(p.centre), half = H(p.half) }).ToArray();
            cat.icons = AssetDatabase.LoadAssetAtPath<Texture2D>(E + "Icons.png"); cat.colours = AssetDatabase.LoadAssetAtPath<TextAsset>(E + "Colours.bytes"); cat.columns = f.columns; cat.rows = f.rows; EditorUtility.SetDirty(cat); AssetDatabase.SaveAssets(); Debug.Log($"KITB parts: {cat.parts.Length}, models {meshes.Length}, colours {cat.parts.Sum(p => p.looks.Length)}, materials missing {bad}, icons {(bool)cat.icons}");
        }
        var h = UnityEngine.Object.FindAnyObjectByType<LevelHost>(FindObjectsInactive.Include); if (!h) { h = new GameObject("Level plot").AddComponent<LevelHost>(); h.transform.SetPositionAndRotation(new Vector3(0, 286.2f, 120), Quaternion.LookRotation(Vector3.forward, Vector3.down)); h.plot = h.transform; } h.parts = cat; h.loader = UnityEngine.Object.FindAnyObjectByType<StationLoader>();
        var ed = UnityEngine.Object.FindAnyObjectByType<LevelEditor>(FindObjectsInactive.Include); if (!ed) ed = new GameObject("Level editor").AddComponent<LevelEditor>(); ed.host = h; ed.eyes = UnityEngine.Object.FindAnyObjectByType<Spectator>(FindObjectsInactive.Include); EditorUtility.SetDirty(h); EditorUtility.SetDirty(ed); if (!UnityEngine.Object.FindAnyObjectByType<StationLink>(FindObjectsInactive.Include)) new GameObject("Dashboard link").AddComponent<StationLink>();
    }
    public static void InstallEditor() { Import(); var st = EditorSceneManager.OpenScene("Assets/Station/Station.unity", OpenSceneMode.Single); Spectate(); Detail(); Parts(); EditorSceneManager.SaveScene(st); AssetDatabase.SaveAssets(); Debug.Log("KITB level editor installed"); }
    /// Only the spectator, into the scene as it is.
    public static void InstallSpectator() { Import(); var st = EditorSceneManager.OpenScene("Assets/Station/Station.unity", OpenSceneMode.Single); Spectate(); EditorSceneManager.SaveScene(st); AssetDatabase.SaveAssets(); Debug.Log("KITB spectator installed"); }
    public static DrifterBody Body(DriftPlayer pl)
    {
        foreach (var h in new[] { pl.leftHand, pl.rightHand }) foreach (var r in h.GetComponentsInChildren<MeshRenderer>(true)) if (r.name == "Sphere") UnityEngine.Object.DestroyImmediate(r.gameObject);
        var b = UnityEngine.Object.FindAnyObjectByType<DrifterBody>(FindObjectsInactive.Include); if (!b) b = new GameObject("Drifter body").AddComponent<DrifterBody>(); b.player = pl; b.data = AssetDatabase.LoadAssetAtPath<TextAsset>(B + "drifter.json"); b.whole = Model("SK_A2RobotD"); b.firstPerson = Model("SK_A2RobotD_FP"); b.material = Paint(); b.heart = Model("SM_A2HeartBallA01"); b.pad = Model("SM_A2RobotD_ShoulderPadA"); b.padOwn = Model("SM_A2RobotD_ShoulderPadA_FP"); b.heartMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Station/Materials/Game/MI_A2HeartBall_A01.mat"); EditorUtility.SetDirty(b);
        Debug.Log($"KITB body: data {(bool)b.data}, whole {b.whole.vertexCount}, own {b.firstPerson.vertexCount}, material {(b.material ? b.material.shader.name : "MISSING")}"); Spectate(); Detail(); Parts(); return b;
    }

    [Serializable] class LG { public int rows; public int[] size; public float[] lo, extent; }
    /// One light box from Data/light_<name>.bin.
    public static StationLoader.LightBox Box(string name)
    {
        var d = "Data/light_" + name; if (!File.Exists(d + ".bin")) return null; Directory.CreateDirectory("Assets/Station/LightGrid"); var j = JsonUtility.FromJson<LG>(File.ReadAllText(d + ".json")); var b = File.ReadAllBytes(d + ".bin"); int at = 0;
        Texture3D Make(string s, int w, int h, int z, TextureFormat f, FilterMode fm) { var p = "Assets/Station/LightGrid/" + name + s + ".asset"; var t = new Texture3D(w, h, z, f, false) { wrapMode = TextureWrapMode.Clamp, filterMode = fm, name = name + s }; var q = new byte[w * h * z * 4]; Buffer.BlockCopy(b, at, q, 0, q.Length); at += q.Length; t.SetPixelData(q, 0); t.Apply(false, false); AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(t, p); return t; }
        return new StationLoader.LightBox { map = Make(" map", j.size[0], j.size[1], j.size[2], TextureFormat.RGBA32, FilterMode.Point), average = Make(" average", 320, j.rows * 5, 5, TextureFormat.RGB9e5Float, FilterMode.Bilinear), direction = Make(" direction", 320, j.rows * 5, 30, TextureFormat.RGBA32, FilterMode.Bilinear), low = new Vector3(j.lo[0], j.lo[1], j.lo[2]), size = new Vector3(j.extent[0], j.extent[1], j.extent[2]), cells = new Vector3(j.size[0], j.size[1], j.size[2]), rows = j.rows };
    }
    /// The shuttle and the Ares have light of their own.
    public static void MapLight(GameFlow f)
    {
        foreach (var m in f.maps) { if (m.name == "Orion") continue; /* the station has its own two; making them again would delete the ones in use */ var b = Box(m.name); if (b != null) { m.light = new[] { b }; Debug.Log("KITB light " + m.name); } }
        EditorUtility.SetDirty(f);
    }

    // ---- the boards
    static readonly Dictionary<string, (EditableBoard.Look look, string blank, string title, string text)> Known = new Dictionary<string, (EditableBoard.Look, string, string, string)> {
        ["MI_Screen_Notice"] = (EditableBoard.Look.Notice, "Blank_Notice", "WELCOME TO EARLY ACCESS", "*WELCOME NEW AND RETURNING DRIFTERS,\n*TO ORION DRIFT\u2019s OPEN EARLY ACCESS!\n\n*PLEASE NOTE THAT GAME DEVELOPMENT IS\n*IS STILL ONGOING."),
        ["MI_Screen_EA_CoC"] = (EditableBoard.Look.Conduct, "Blank_EA_CoC", "DRIFTER CODE OF CONDUCT", "- NO RACISM, SEXISM, HOMOPHOBIA, TRANSPHOBIA,\nOR OTHER BIGOTRY\n- NO CHEATS OR MODS\n- DO NOT HARASS OTHER DRIFTERS OR INTENTIONALLY\nMAKE THEM UNCOMFORTABLE\n- DO NOT TROLL OR GRIEF IN GAME\nTRY TO MAKE SURE EVERYONE IS HAVING FUN\n\n*IF SOMEONE IS BREAKING THIS CODE,\n*PLEASE REPORT THEM\n\n*BE NICE DRIFTERS AND HAVE A GOOD TIME"),
        ["MI_Screen_StationProtocols"] = (EditableBoard.Look.Protocols, "Blank_StationProtocols", "STATION PROTOCOLS", "- *COMPETE WITH VIGOR, WIN WITH GRACE.\nPLAY LIKE EARTH IS WATCHING!\n- *BE THE BOT YOU\u2019D WANT AS A TEAMMATE.\nWE\u2019RE ALL WE\u2019VE GOT OUT HERE!\n- *PROTECT OUR COSMIC OASIS.\nIT\u2019S OUR ONLY HOME AMONG THE STARS!") };
    static readonly HashSet<string> Kinds = new HashSet<string> { "MI_Ad_VRMLCon_01", "MI_Monitor_AC_ArenaEast", "M_ShopMessage", "MI_SHP_Monitor_DriftiumA", "MI_DoorInfoScreen_CornRoom02", "MI_DoorInfoScreen_01b" };
    static Dictionary<string, GameMat> boards; static Dictionary<string, GameMat> Boards => boards ??= GameMats.File_.materials.Where(m => Kinds.Contains(m.shader.Substring(m.shader.LastIndexOf('/') + 1)) && !m.name.StartsWith("MI_ButtonHex") && !m.name.StartsWith("MI_Trim_") && m.name != "MI_Screen_ServerKiosk_BG" && m.tex.Length > 0).ToDictionary(m => m.name);
    public static void Import()
    {
        AssetDatabase.Refresh(); foreach (var f in Directory.GetFiles(D, "*.png")) { var t = (TextureImporter)AssetImporter.GetAtPath(f.Replace('\\', '/')); if (t.mipmapEnabled || t.npotScale != TextureImporterNPOTScale.None || t.wrapMode != TextureWrapMode.Clamp) { t.mipmapEnabled = false; t.npotScale = TextureImporterNPOTScale.None; t.wrapMode = TextureWrapMode.Clamp; t.textureCompression = TextureImporterCompression.CompressedHQ; t.SaveAndReimport(); } }
    }
    public static int Add(Transform root)
    {
        int n = 0; Texture2D Blank(string b) => AssetDatabase.LoadAssetAtPath<Texture2D>(D + b + ".png"); var bold = AssetDatabase.LoadAssetAtPath<Font>("Assets/Station/UI/MagistralBold.otf"); var medium = AssetDatabase.LoadAssetAtPath<Font>("Assets/Station/UI/MagistralMedium.otf");
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (!r.GetComponent<StationPiece>()) continue; if (r.TryGetComponent<EditableBoard>(out var old)) { if (old.Edited) continue; UnityEngine.Object.DestroyImmediate(old); } var ms = r.sharedMaterials; List<EditableBoard.Screen_> list = null; Mesh mesh = null;
            for (int i = 0; i < ms.Length; i++)
            {
                if (!ms[i] || !Boards.TryGetValue(ms[i].name, out var g)) continue; mesh = r.GetComponent<MeshFilter>().sharedMesh; if (i >= mesh.subMeshCount) continue; var main = g.tex[0].tex; var s = new EditableBoard.Screen_ { name = ms[i].name.Replace("MI_", "").Replace('_', ' '), slot = i, inputs = g.tex.Where(t => t.tex == main).Select(t => t.slot).ToArray(), original = ms[i].GetTexture(g.tex[0].slot), title = "", text = "", area = new Rect(0, 0, 1, 1), blank = Blank("Blank_StationProtocols") };
                if (Known.TryGetValue(ms[i].name, out var k)) { s.look = k.look; s.blank = Blank(k.blank); s.title = k.title; s.text = k.text; }
                else { var uv = mesh.uv; Vector2 a = Vector2.one * 9, z = -a; foreach (var q in mesh.GetIndices(i)) { a = Vector2.Min(a, uv[q]); z = Vector2.Max(z, uv[q]); } if (a.x > -.02f && a.y > -.02f && z.x < 1.02f && z.y < 1.02f && z.x - a.x > .05f && z.y - a.y > .05f) s.area = Rect.MinMaxRect(Mathf.Clamp01(a.x), Mathf.Clamp01(a.y), Mathf.Clamp01(z.x), Mathf.Clamp01(z.y)); }
                s.madeTitle = s.title; s.madeText = s.text; (list ??= new List<EditableBoard.Screen_>()).Add(s);
            }
            if (list == null) continue; var e = r.gameObject.AddComponent<EditableBoard>(); e.bold = bold; e.medium = medium; e.screens = list.ToArray(); n += list.Count;
        }
        return n;
    }
    /// What you changed on the boards, by piece, so a rebuild can put it back.
    public static Dictionary<string, EditableBoard.Screen_[]> Changes(IEnumerable<StationPiece> all) { var d = new Dictionary<string, EditableBoard.Screen_[]>(); foreach (var p in all) if (p.TryGetComponent<EditableBoard>(out var b) && b.Edited) d[p.id] = b.screens; return d; }
    public static void Restore(Dictionary<string, EditableBoard.Screen_[]> d, Dictionary<string, GameObject> by) { foreach (var e in d) if (by.TryGetValue(e.Key, out var g) && g && g.TryGetComponent<EditableBoard>(out var b)) { foreach (var o in e.Value) foreach (var s in b.screens) if (s.name == o.name) { s.title = o.title; s.text = o.text; s.picture = o.picture; } b.Show(); } }

    /// Adds both to the scenes as they are, without a rebuild.
    public static void Install()
    {
        Import(); var st = EditorSceneManager.OpenScene("Assets/Station/Station.unity", OpenSceneMode.Single); Body(UnityEngine.Object.FindAnyObjectByType<DriftPlayer>()); StationGameplay.Grid(UnityEngine.Object.FindAnyObjectByType<StationLoader>()); MapLight(UnityEngine.Object.FindAnyObjectByType<GameFlow>()); EditorSceneManager.SaveScene(st); AssetDatabase.SaveAssets(); int all = 0;
        foreach (var f in Directory.GetFiles("Assets/Station/Scenes", "*.unity")) { StationDistrict.ForgetAll(); var s = EditorSceneManager.OpenScene(f.Replace('\\', '/'), OpenSceneMode.Single); int n = s.GetRootGameObjects().Sum(g => Add(g.transform)); if (n > 0) EditorSceneManager.SaveScene(s); Debug.Log($"KITB {s.name}: {n} boards"); all += n; }
        AssetDatabase.SaveAssets(); Debug.Log($"KITB done, {all} boards"); 
    }
}
