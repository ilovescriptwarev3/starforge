using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.SceneManagement;
/// Puts the doors, pads and arenas from Data/game.json into the district scenes, and carries your own edits over a rebuild.
public static class StationGameplay
{
    [Serializable] public class Prt { public string id; public float[] move, axis; public float angle, start, time; }
    [Serializable] public class Ob { public string type, group, name; public float[] pos, rot, scale, boxPos, boxRot, boxSize, dir; public Prt[] parts; public float strength, cooldown, delay; public bool powered, power; public string sound; }
    [Serializable] public class Gl { public float[] pos, rot, size; public int team; } [Serializable] public class Bd { public float[] pos, rot; public float scale; public bool side; } [Serializable] public class Pk { public float[] p; }
    [Serializable] public class Ar { public string name, group, label, title; public string[] parts; public float[] startPos, startHalf; public float[] pos, rot, ball, mid; public float seconds, radius, maxSpeed, gravity, restitution, drag, maxDrag, roll, friction; public int mercy; public Gl[] goals; public Bd[] boards; public Pk[] small, large; public Gl[] gates, boosts; public string[] hide; }
    [Serializable] public class Rm { public string group; public float[] pos, rot; public string[] parts; } [Serializable] public class Tx { public string name, text; public float[] pos, fwd, up; public float em; public bool centre; } [Serializable] public class MBox { public float[] pos, rot, half; public float strength; } [Serializable] public class MRing { public float z, half, sides, radius, inner; } [Serializable] public class MNode { public float[] p; public int[] to; } [Serializable] public class MCall { public string id; public int to; } [Serializable] public class MMap { public string name; public MBox[] boxes; public MRing[] rings; public MNode[] nodes; public MCall[] tow; }
    [Serializable] public class Fl { public MMap[] maps; public Ob[] objects; public Ar[] arenas; public Rm[] rooms; public Tx[] texts; }
    [Serializable] class SA { public string wav; public float db, cents, delay; } [Serializable] class SL { public SA[] alts; } [Serializable] class SE { public string key; public float far; public SL[] layers; } [Serializable] class SF { public SE[] events; }
    /// The sound table, from Data/sounds.json.
    public static StationSounds Sounds()
    {
        const string P = "Assets/Station/Sounds.asset"; var t = AssetDatabase.LoadAssetAtPath<StationSounds>(P); if (!File.Exists("Data/sounds.json")) return t; bool isNew = !t; if (isNew) t = ScriptableObject.CreateInstance<StationSounds>(); int none = 0;
        t.events = JsonUtility.FromJson<SF>(File.ReadAllText("Data/sounds.json")).events.Select(e => new StationSounds.Event { key = e.key, far = e.far, layers = e.layers.Select(l => new StationSounds.Layer { alts = l.alts.Select(a => { var c = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Station/Sound/" + a.wav + ".ogg"); if (!c) none++; return new StationSounds.Alt { clip = c, db = a.db, cents = a.cents, delay = a.delay }; }).ToArray() }).ToArray() }).ToArray();
        if (isNew) AssetDatabase.CreateAsset(t, P); else EditorUtility.SetDirty(t); AssetDatabase.SaveAssets(); Debug.Log($"KITG sounds {t.events.Length}, missing files {none}"); return t;
    }
    static Fl file; public static Fl F => file ??= JsonUtility.FromJson<Fl>(File.ReadAllText("Data/game.json"));
    public static Vector3 V(float[] a) => new Vector3(a[0], a[1], a[2]); public static Quaternion Q(float[] a) => new Quaternion(a[0], a[1], a[2], a[3]);
    static Material Mat(string name, Color c, float glow)
    {
        var p = "Assets/Station/Materials/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m) return m; Directory.CreateDirectory("Assets/Station/Materials"); m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", c); m.SetColor("_EmissionColor", c * glow); m.EnableKeyword("_EMISSION"); AssetDatabase.CreateAsset(m, p); return m;
    }
    // The font's own picture changes as letters are added, so this material points at the font's live texture.
    public static Material Mat3D() { var p = "Assets/Station/Materials/Text.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { Directory.CreateDirectory("Assets/Station/Materials"); m = new Material(Shader.Find("Station/Text")); AssetDatabase.CreateAsset(m, p); } m.mainTexture = AssetDatabase.LoadAssetAtPath<Font>("Assets/Station/UI/MagistralBold.otf").material.mainTexture; return m; }
    /// The real M_PlaceBallSign.
    public static Material SignMat() { const string P = "Assets/Station/Materials/PlaceBall.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(P); if (!m) { Directory.CreateDirectory("Assets/Station/Materials"); m = new Material(Shader.Find("Station/PlaceBall")); AssetDatabase.CreateAsset(m, P); } m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Station/UI/PlaceBallSign.png"); return m; }
    static Material DoorMat(Material from, int team)
    {
        if (!from || from.name != "MI_TKB_Arena_DoorA") return from; var p = $"Assets/Station/Materials/{from.name}_{(team == 0 ? "Home" : "Away")}.mat"; Directory.CreateDirectory("Assets/Station/Materials"); var m = AssetDatabase.LoadAssetAtPath<Material>(p); bool isNew = !m; if (isNew) m = new Material(from); else { m.shader = from.shader; m.CopyPropertiesFromMaterial(from); }
        var c = ((Color)(team == 0 ? new Color32(0x9D, 0, 0xEE, 255) : new Color32(0, 0xE5, 0x0C, 255))).linear; var v = m.GetVector("_M4"); m.SetVector("_M4", new Vector4(c.r, c.g, c.b, v.w)); /* "Emissive Color", with the material's own strength */ m.enableInstancing = true; if (isNew) AssetDatabase.CreateAsset(m, p); else EditorUtility.SetDirty(m); return m;
    }
    [Serializable] class SB { public string menu; public float w, h, px, see; public float[] pos, rot; } [Serializable] class SS { public SB[] boards; }
    /// Scraprun: the round's script, its boards and the data it reads (Data/scraprun.json).
    static void Scrap(Transform root)
    {
        if (!File.Exists("Data/scraprun.json")) return; var s = File.ReadAllText("Data/scraprun.json"); const string P = "Assets/Station/Scraprun.json"; if (!File.Exists(P) || File.ReadAllText(P) != s) { File.WriteAllText(P, s); AssetDatabase.ImportAsset(P); }
        var g = new GameObject("Made by the builder"); g.transform.SetParent(root, false); var c = g.AddComponent<Scraprun>(); c.data = AssetDatabase.LoadAssetAtPath<TextAsset>(P); c.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Station/UI/MagistralBold.otf"); c.ink = Mat3D(); var m = System.Text.RegularExpressions.Regex.Match(s, "\"spots\":\\s*\\[(.*?)\\]\\s*\\]", System.Text.RegularExpressions.RegexOptions.Singleline).Groups[1].Value; var n = System.Text.RegularExpressions.Regex.Matches(m, @"-?\d+(\.\d+)?").Select(x => float.Parse(x.Value, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); c.spots = Enumerable.Range(0, n.Length / 3).Select(i => new Vector3(n[i * 3], n[i * 3 + 1], n[i * 3 + 2])).ToArray();
        int screens = 0; foreach (var b in JsonUtility.FromJson<SS>(s).boards)
        {
            // the game's screens look along their own forward (red) axis, which is our -x
            var turn = Q(b.rot); var face = Quaternion.LookRotation(turn * Vector3.right, turn * Vector3.up); if (b.menu != "Scoreboard") { var k = KioskScreen.Make(g.transform, b.menu, b.w, b.h, b.px, b.see); k.name = "Screen " + b.menu.Replace("WBP_", ""); k.transform.SetPositionAndRotation(V(b.pos), face); screens++; continue; }
            var o = new GameObject("Scoreboard screen"); o.SetActive(false); o.transform.SetParent(g.transform, false); o.transform.SetPositionAndRotation(V(b.pos), face); o.transform.localScale = Vector3.one * b.px; var t = o.AddComponent<StationBoard>(); t.arenaName = "Scraprun"; t.font = c.font; t.logo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Station/UI/Logo_Default.png"); t.shader = Shader.Find("Station/Text"); o.SetActive(true); c.board = t; screens++;
        }
        Debug.Log($"KITG Scraprun: spots {c.spots.Length}, boards {screens}");
    }
    /// The station's own light (tools/lightbox.py): the current one round the Driftball district, the older one for the rest.
    public static void Grid(StationLoader lo) { lo.light = new[] { StationExtras.Box("Orion"), StationExtras.Box("OrionFar") }; lo.Light(true); Debug.Log("KITG light boxes ready"); }
    [Serializable] class LG { public int[] size; public float[] lo, extent; }
    static void Volley(Transform root)
    {
        if (!File.Exists("Data/volley.json")) return; var s = File.ReadAllText("Data/volley.json"); const string P = "Assets/Station/Volley.json"; if (!File.Exists(P) || File.ReadAllText(P) != s) { File.WriteAllText(P, s); AssetDatabase.ImportAsset(P); } var data = AssetDatabase.LoadAssetAtPath<TextAsset>(P); var f = JsonUtility.FromJson<VF>(s); var box = new GameObject("Made by the builder"); box.transform.SetParent(root, false);
        for (int i = 0; i < f.courts.Length; i++) { var g = new GameObject("Volleyball " + (i + 1)); g.transform.SetParent(box.transform, false); g.transform.SetPositionAndRotation(V(f.courts[i].pos), Q(f.courts[i].rot)); var v = g.AddComponent<Volleyball>(); v.data = data; v.index = i; v.spawns = new[] { V(f.courts[i].blue), V(f.courts[i].red) }; } Debug.Log($"KITG volleyball courts {f.courts.Length}");
    }
    [Serializable] class VC { public float[] pos, rot, blue, red; } [Serializable] class VF { public VC[] courts; }
    public static void Add(string group, Transform root, Dictionary<string, GameObject> by)
    {
        if (group == "Scraprun") Scrap(root); if (group == "Club") Volley(root);
        int pads = 0, doors = 0, arenas = 0;
        foreach (var o in F.objects) if (o.group == group)
        {
            var ps = o.parts.Where(p => by.ContainsKey(p.id)).ToArray(); if (ps.Length == 0) continue; var first = by[ps[0].id].transform;
            if (o.type == "Door")
            {
                var g = new GameObject("Door " + o.name); g.transform.SetParent(first.parent, false); g.transform.SetPositionAndRotation(V(o.pos), Q(o.rot)); var d = g.AddComponent<StationDoor>(); d.sound = o.sound ?? ""; d.delay = o.delay; d.needsPower = o.power; d.boxCentre = Quaternion.Inverse(g.transform.rotation) * (V(o.boxPos) - g.transform.position); d.boxTurn = Quaternion.Inverse(g.transform.rotation) * Q(o.boxRot); d.boxHalf = V(o.boxSize) / 2; d.endSlope = o.powered ? 1.415f : 0;
                d.parts = ps.Select(p => { var t = by[p.id].transform; t.SetParent(g.transform, true); by[p.id].GetComponent<StationPiece>().solid = false; return new StationDoor.Part { piece = t, move = V(p.move), axis = V(p.axis), angle = p.angle, start = p.start, time = p.time }; }).ToArray(); doors++; continue;
            }
            var pad = first.gameObject.AddComponent<StationPad>(); pad.kind = (StationPad.Kind)Enum.Parse(typeof(StationPad.Kind), o.type); pad.strength = o.strength; pad.cooldown = o.cooldown > 0 ? o.cooldown : o.type == "LaunchPad" ? .3f : 1.5f; var inv = Quaternion.Inverse(first.rotation); pad.boxCentre = inv * (V(o.boxPos) - first.position); pad.boxTurn = inv * Q(o.boxRot); pad.boxHalf = V(o.boxSize) / 2;
            if (o.dir != null && o.dir.Length == 3) pad.direction = inv * V(o.dir); if (o.type == "BoostTank") first.GetComponent<StationPiece>().solid = false;
            if (o.type == "LaunchPad" && by.TryGetValue(ps[0].id.Replace("SM_0G_LaunchPad", "SM_0G_LaunchPadHolograms"), out var holo)) { holo.transform.SetParent(first, true); var hp = holo.GetComponent<StationPiece>(); hp.Remember(hp.id); } pads++;
        }
        foreach (var a in F.arenas) if (a.group == group)
        {
            var g = new GameObject($"{a.name} arena {++arenas}"); g.transform.SetParent(root, false); g.transform.SetPositionAndRotation(V(a.pos), Q(a.rot)); var m = g.AddComponent<ArenaMatch>(); m.mode = a.name; m.matchSeconds = a.seconds; m.mercy = a.mercy; m.ballStart = V(a.ball); m.midfield = a.mid != null && a.mid.Length > 0 ? a.mid[0] : 8;
            m.goals = a.goals.Select(q => new ArenaMatch.Goal { pos = V(q.pos), turn = Q(q.rot), half = V(q.size) / 2, owner = q.team }).ToArray(); float z = m.goals.Max(q => Mathf.Abs(q.pos.z)); m.size = new Vector3(z * 1.6f, 28, z * 2 + 14);
            GameObject Part(string n) { foreach (var id in a.parts) if (id.Contains("|" + n) && (id.EndsWith("|" + n) || id.Contains("|" + n + "#")) && by.TryGetValue(id, out var found)) return found; return null; }
            var b = Part("BALL"); b.transform.SetParent(g.transform, true); var d = b.AddComponent<DriftBall>(); d.radius = a.radius; d.maxSpeed = a.maxSpeed; d.gravity = a.gravity; d.restitution = a.restitution; d.drag = a.drag; d.maxDrag = a.maxDrag; d.rolling = a.roll; d.friction = a.friction; m.ball = d; var sg = Part("SIGN"); if (sg) { m.sign = sg.GetComponent<Renderer>(); m.sign.sharedMaterial = SignMat(); m.sign.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            m.shields = new[] { "GOAL0", "GOAL1" }.Select(Part).Where(q => q).Select(q => q.GetComponent<Renderer>()).ToArray(); { string at = a.parts[0].Substring(0, a.parts[0].LastIndexOf('|') + 1); m.banners = by.Where(q => q.Key.StartsWith(at)).Select(q => q.Value.GetComponent<Renderer>()).Where(r => r && r.sharedMaterials.Any(x => x && x.name.Contains("ScrollingText"))).ToArray(); }
            if (a.name == "Driftball 4v4") m.beginWait = group == "TackleBall" ? 3 : 5; else { m.launchSpread = Mathf.Tan(15 * Mathf.Deg2Rad); m.launchSpeed = 35; } if (a.name == "Soccer") { m.startCount = m.overCount = 15; m.scoredWait = 6; m.floatsBack = true; m.lower = 1.5f; } if (a.name == "ZDrift") { m.startCount = m.pointCount = m.overCount = 15; m.scoredWait = 4; }
            for (int team = 0; team < 2; team++) if (Part("GOAL" + team))   // the shield in the goal mouth: the game sets its Color to the goal's team
            {
                var gr = Part("GOAL" + team).GetComponent<Renderer>(); gr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var from = gr.sharedMaterial; var gp = $"Assets/Station/Materials/GoalShield_{(team == 0 ? "Home" : "Away")}.mat"; Directory.CreateDirectory("Assets/Station/Materials"); var gm = AssetDatabase.LoadAssetAtPath<Material>(gp); bool made = !gm; if (made) gm = new Material(from); else { gm.shader = from.shader; gm.CopyPropertiesFromMaterial(from); }
                gm.enableInstancing = true; var tc = ((Color)(team == 0 ? new Color32(0x9D, 0, 0xEE, 255) : new Color32(0, 0xE5, 0x0C, 255))).linear; var v = gm.GetVector("_M1"); gm.SetVector("_M1", new Vector4(tc.r, tc.g, tc.b, v.w)); if (made) AssetDatabase.CreateAsset(gm, gp); else EditorUtility.SetDirty(gm); gr.sharedMaterial = gm;
            }
            m.announcer = a.title.Contains("Fieldhouse") ? "SirDimWatt" : a.title.Contains("Bunker") ? "HowardCosine" : "CrankshaftAndSpark"; d.canHold = a.name == "ZDrift"; d.throwBoost = a.name == "ZDrift" ? 1.05f : 1; d.small = a.name == "ZDrift"; m.startCentre = V(a.startPos); m.startHalf = V(a.startHalf);
            m.gates = a.gates.Select((q, i) => new ArenaMatch.Gate { door = Part("GATE" + i) ? Part("GATE" + i).transform : null, team = q.team }).ToArray(); m.midfields = Enumerable.Range(0, 2).Select(i => Part("MID" + i)).Where(q => q).Select(q => { q.GetComponent<Renderer>().enabled = false; return new ArenaMatch.Midfield { wall = q.GetComponent<Renderer>() }; }).ToArray();
            // Door lights take the colour of the team the door puts you on, at the material's strength of 2 (BP module slots do this in code).
            string pre = a.parts[0].Substring(0, a.parts[0].LastIndexOf('|') + 1), post = a.parts[0].Contains("#") ? a.parts[0].Substring(a.parts[0].IndexOf('#')) : ""; foreach (var kv in by) if (kv.Key.StartsWith(pre) && (post == "" ? !kv.Key.Contains("#") : kv.Key.EndsWith(post)) && kv.Value.name.StartsWith("SM_TKB_Arena_Door_") && !kv.Value.name.Contains("Shield")) { var near = m.gates.Where(q => q.door).OrderBy(q => (q.door.position - kv.Value.transform.position).sqrMagnitude).FirstOrDefault(); if (near != null) { var r = kv.Value.GetComponent<Renderer>(); near.frame = r; r.sharedMaterials = r.sharedMaterials.Select(x => DoorMat(x, near.team)).ToArray(); } }
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Station/UI/MagistralBold.otf"); var logo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Station/UI/Logo_Default.png");
            m.boards = a.boards.Select((q, i) => { var o = new GameObject(q.side ? "Side screen" : "Scoreboard screen"); o.SetActive(false); o.transform.SetParent(g.transform, false); o.transform.localPosition = V(q.pos); o.transform.localRotation = Q(q.rot); o.transform.localScale = Vector3.one * q.scale; var t = o.AddComponent<StationBoard>(); t.side = q.side; t.arenaName = a.title; t.font = font; t.logo = logo; t.shader = Shader.Find("Station/Text"); o.SetActive(true); return t; }).ToArray();
            void Pick(Pk[] list, bool big) { if (list != null) foreach (var q in list) { var s = GameObject.CreatePrimitive(PrimitiveType.Sphere); UnityEngine.Object.DestroyImmediate(s.GetComponent<Collider>()); s.name = big ? "Large boost" : "Small boost"; s.transform.SetParent(g.transform, false); s.transform.localPosition = V(q.p) + Vector3.up * (big ? .6f : .16f); s.transform.localScale = Vector3.one * (big ? .8f : .35f); s.GetComponent<Renderer>().sharedMaterial = Mat("Boost", new Color(.2f, .9f, 1), 2); var p = s.AddComponent<StationPad>(); p.kind = big ? StationPad.Kind.LargePickup : StationPad.Kind.SmallPickup; p.strength = big ? 1 : .225f; p.cooldown = big ? 10 : 6; p.boxHalf = big ? new Vector3(.55f, .65f, .55f) : new Vector3(.32f, .2f, .32f); } }
            Pick(a.small, false); Pick(a.large, true);
            if (a.boosts != null) foreach (var q in a.boosts) { var zone = new GameObject("ZDrift boost"); zone.transform.SetParent(g.transform, false); zone.transform.localPosition = V(q.pos); var p = zone.AddComponent<StationPad>(); p.kind = StationPad.Kind.ZDriftBoost; p.strength = 2.5f; p.topSpeed = 13; p.cooldown = .25f; p.boxHalf = V(q.size) / 2; }
            if (Part("FX_SCREEN")) { var fx = new GameObject("Goal celebration"); fx.transform.SetParent(g.transform, false); m.show = fx.AddComponent<GoalShow>(); Renderer Fx(string n, string pic, bool film, float scroll) { var o = Part(n); o.transform.SetParent(fx.transform, true); var mp = $"Assets/Station/Materials/{n}.mat"; var mt = AssetDatabase.LoadAssetAtPath<Material>(mp); if (!mt) { mt = new Material(Shader.Find("Station/Goal")); AssetDatabase.CreateAsset(mt, mp); } mt.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Station/UI/" + pic + ".png"); mt.SetFloat("_Film", film ? 1 : 0); mt.SetFloat("_Scroll", scroll); var r = o.GetComponent<Renderer>(); r.sharedMaterial = mt; r.enabled = false; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return r; } m.show.screen = Fx("FX_SCREEN", "GoalFlipbook", true, 0); m.show.text = Fx("FX_TEXT", "GoalArrows", false, -.25f); m.show.pulse = Fx("FX_PULSE", "GoalArrows", false, .5f); }
            // Team doors and goal lines let you through, like the game's do once an arena is open.
            foreach (var h in a.hide) if (by.TryGetValue(h, out var door)) { var dp = door.GetComponent<StationPiece>(); dp.solid = false; dp.ballOnly = !h.Contains("GoalLine"); if (h.Contains("ugout")) door.GetComponent<Renderer>().enabled = false; }
        }
        int rooms = 0; var ink = Mat3D(); foreach (var q in F.rooms) if (q.group == group)
        {
            var g = new GameObject($"Training room {++rooms}"); g.transform.SetParent(root, false); g.transform.SetPositionAndRotation(V(q.pos), Q(q.rot)); var t = g.AddComponent<TrainingRoom>(); Transform P(string n) { foreach (var id in q.parts) if (id.Contains("|T_" + n) && (id.EndsWith("|T_" + n) || id.Contains("|T_" + n + "#")) && by.TryGetValue(id, out var o)) return o.transform; Debug.LogError("KITG no " + n); return null; }
            t.goalieButton = P("GoaliePracticeButton"); t.goalieMinus = P("GoalieDifficultyMinusButton"); t.goaliePlus = P("GoalieDifficultyPlusButton"); t.shootButton = P("ShootingPracticeButton"); t.shootMinus = P("ShootingDifficultyMinusButton"); t.shootPlus = P("ShootingDifficultyPlusButton"); t.gate = P("GATE"); t.gate.GetComponent<StationPiece>().ballOnly = true; var b = P("BALL"); b.SetParent(g.transform, true); t.ballModel = b.gameObject.AddComponent<DriftBall>(); b.gameObject.SetActive(false);
            t.texts = F.texts.Select(x => { var o = new GameObject(x.name).AddComponent<TextMesh>(); o.transform.SetParent(g.transform, false); o.transform.localPosition = V(x.pos) + V(x.fwd) * .004f; o.transform.localRotation = Quaternion.LookRotation(-V(x.fwd), V(x.up)); o.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Station/UI/MagistralBold.otf"); o.fontSize = 96; o.characterSize = x.em * 10 / 96; o.anchor = x.centre ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft; o.alignment = x.centre ? TextAlignment.Center : TextAlignment.Left; o.lineSpacing = .85f; o.text = x.text.Replace("\r", ""); var r = o.GetComponent<Renderer>(); r.sharedMaterial = ink; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return new TrainingRoom.Text { name = x.name, mesh = o, rend = r }; }).ToArray();
        }
        if (rooms > 0) Debug.Log($"KITG {group}: training rooms {rooms}");
        if (pads + doors + arenas > 0) Debug.Log($"KITG {group}: pads {pads}, doors {doors}, arenas {arenas}");
    }

    // ---- your edits
    public class Edit { public Vector3 pos, scale; public Quaternion rot; } public class Kept { internal Dictionary<string, Edit> moved = new Dictionary<string, Edit>(); internal HashSet<string> gone = new HashSet<string>(); internal List<string> prefabs = new List<string>(), names = new List<string>(); internal Dictionary<string, EditableBoard.Screen_[]> boards = new Dictionary<string, EditableBoard.Screen_[]>(); public int Count => moved.Count + gone.Count + prefabs.Count + boards.Count; }
    /// Set to rebuild exactly as the game has it, dropping every edit.
    public static bool forget;
    const string Tmp = "Assets/Station/Kept";
    /// Reads what you moved, deleted, copied or added in a district before it is rebuilt.
    public static Kept Read(string scenePath)
    {
        var k = new Kept(); if (forget || !File.Exists(scenePath)) return k; var s = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single); var all = s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<StationPiece>(true)).ToArray(); if (all.Length == 0) return k; Directory.CreateDirectory("../backups"); File.Copy(scenePath, "../backups/" + Path.GetFileNameWithoutExtension(scenePath) + DateTime.Now.ToString("_MMdd_HHmm") + ".unity", true);
        var list = new HashSet<string>(File.Exists("Data/made_" + s.name + ".txt") ? File.ReadAllLines("Data/made_" + s.name + ".txt") : new string[0]); var extra = new List<GameObject>();
        foreach (var same in all.GroupBy(p => p.id)) { var o = same.OrderBy(p => p.Moved ? 1 : 0).First(); foreach (var c in same) if (c != o) extra.Add(c.gameObject); if (o.Moved) k.moved[o.id] = new Edit { pos = o.transform.position, rot = o.transform.rotation, scale = o.transform.localScale }; list.Remove(o.id); }
        k.boards = StationExtras.Changes(all); k.gone = list; void Look(Transform t) { if (t.name == "Made by the builder") return; if (!t.GetComponent<StationPiece>() && !t.GetComponent<StationDoor>() && !t.GetComponent<ArenaMatch>() && !t.GetComponent<TrainingRoom>() && !t.GetComponent<StationDistrict>() && !t.name.StartsWith("Area ")) { extra.Add(t.gameObject); return; } if (extra.Contains(t.gameObject) || t.GetComponent<ArenaMatch>() || t.GetComponent<TrainingRoom>()) return; foreach (Transform c in t) Look(c); }
        foreach (var r in s.GetRootGameObjects()) Look(r.transform); Directory.CreateDirectory(Tmp); int n = 0; foreach (var e in extra.Distinct()) { e.transform.SetParent(null, true); var p = $"{Tmp}/{s.name}_{n++}.prefab"; PrefabUtility.SaveAsPrefabAsset(e, p); k.prefabs.Add(p); k.names.Add(e.name); }
        return k;
    }
    public static void Apply(Kept k, string name, Transform root, Dictionary<string, GameObject> by)
    {
        File.WriteAllLines("Data/made_" + name + ".txt", by.Keys); foreach (var m in k.moved) if (by.TryGetValue(m.Key, out var g)) { g.transform.SetPositionAndRotation(m.Value.pos, m.Value.rot); g.transform.localScale = m.Value.scale; } foreach (var x in k.gone) if (by.TryGetValue(x, out var g) && g) UnityEngine.Object.DestroyImmediate(g);
        for (int i = 0; i < k.prefabs.Count; i++) { var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(k.prefabs[i])); PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); SceneManager.MoveGameObjectToScene(g, root.gameObject.scene); g.name = k.names[i]; g.transform.SetParent(root, true); }
        StationExtras.Restore(k.boards, by); if (k.Count > 0) Debug.Log($"KITG {name}: kept your edits - {k.moved.Count} moved, {k.gone.Count} deleted, {k.prefabs.Count} added, {k.boards.Count} boards");
    }
}
