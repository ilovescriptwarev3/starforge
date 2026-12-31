using System.Collections.Generic; using UnityEngine;
/// The game's own scoreboard screens (WBP_TKB_ActiveScoreboard, _PregameBoard, _EmptyArena, _Sideboard): same font, sizes and places, in the widget's 700 x 250 pixels.
[ExecuteAlways] public class StationBoard : MonoBehaviour
{
    public enum Screen { Score, Waiting, Empty, Side } public bool side; public string arenaName; public Font font; public Texture2D logo; public Shader shader;
    static readonly Color Home = new Color32(0x9D, 0, 0xEE, 255), Away = new Color32(0, 0xE5, 0x0C, 255);
    class Label { public TextMesh[] t; public Renderer[] r; public void Set(string s) { if (t[0].text != s) foreach (var x in t) x.text = s; } public void Show(bool on) { foreach (var x in r) x.enabled = on; } }
    readonly Dictionary<Screen, GameObject> page = new Dictionary<Screen, GameObject>(); readonly List<Object> made = new List<Object>(); readonly Dictionary<Color, Material> inks = new Dictionary<Color, Material>(); Material logoMat; Transform ui; Label roundText, wonHome, wonAway, home, away, count, info, clock, waitCount, sideHome, sideAway, rounds; public Screen Now { get; private set; }
    void OnEnable() { Build(); Font.textureRebuilt += Refont; } void OnDisable() { Font.textureRebuilt -= Refont; Clear(); }
    void Refont(Font f) { if (f == font) foreach (var m in inks.Values) m.mainTexture = font.material.mainTexture; }
    void Clear() { if (ui) Kill(ui.gameObject); foreach (var o in made) if (o) Kill(o); made.Clear(); inks.Clear(); page.Clear(); } static void Kill(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
    Material Mat(Texture t, Color c) { var m = new Material(shader) { hideFlags = HideFlags.DontSave, mainTexture = t }; m.SetColor("_Color", c); made.Add(m); return m; }
    Material Ink(Color c) { if (!inks.TryGetValue(c, out var m)) inks[c] = m = Mat(font.material.mainTexture, c); return m; }
    GameObject Node(string n, Transform p) { var g = new GameObject(n) { hideFlags = HideFlags.DontSave }; g.transform.SetParent(p, false); return g; }
    static Vector3 Px(float x, float y, float z) => new Vector3(x * .01f, -y * .01f, -z);
    // Text: Unreal's point sizes are at 96 dpi, so one em is size * 4/3 pixels. The black outline is OutlineSize pixels.
    Label Text(Transform p, string s, float x, float y, float em, Color c, float outline, TextAnchor a = TextAnchor.MiddleCenter, float line = 1)
    {
        var l = new Label { t = new TextMesh[outline > 0 ? 5 : 1] }; l.r = new Renderer[l.t.Length];
        for (int i = 0; i < l.t.Length; i++) { var t = Node("Text", p).AddComponent<TextMesh>(); bool top = i == l.t.Length - 1; float o = top ? 0 : outline; t.transform.localPosition = Px(x + (i == 0 ? o : i == 1 ? -o : 0), y + (i == 2 ? o : i == 3 ? -o : 0), top ? .006f : .004f); t.font = font; t.fontSize = 96; t.characterSize = em * .01f * 10 / 96; t.anchor = a; t.alignment = a == TextAnchor.UpperLeft ? TextAlignment.Left : a == TextAnchor.UpperRight ? TextAlignment.Right : TextAlignment.Center; t.lineSpacing = line; t.text = s; var r = t.GetComponent<Renderer>(); r.sharedMaterial = Ink(top ? c : Color.black); r.sortingOrder = top ? 3 : 2; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.t[i] = t; l.r[i] = r; }
        return l;
    }
    void Shape(Transform p, List<Vector2> q, bool uv, Material m, int order, float z)
    {
        var me = new Mesh { hideFlags = HideFlags.DontSave }; made.Add(me); var v = new Vector3[q.Count]; var u = new Vector2[q.Count]; var c = new Color[q.Count]; for (int i = 0; i < v.Length; i++) { v[i] = Px(q[i].x, q[i].y, z); c[i] = Color.white; u[i] = uv ? new Vector2(i == 1 || i == 2 ? 1 : 0, i > 1 ? 0 : 1) : Vector2.one * .5f; }
        var t = new List<int>(); for (int i = 2; i < v.Length; i++) { t.Add(0); t.Add(i - 1); t.Add(i); } me.vertices = v; me.uv = u; me.colors = c; me.SetTriangles(t, 0); if (v.Length > 2 && Vector3.Cross(v[1] - v[0], v[2] - v[0]).z > 0) { t.Reverse(); me.SetTriangles(t, 0); } me.RecalculateBounds(); var g = Node("Shape", p); g.AddComponent<MeshFilter>().sharedMesh = me; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.sortingOrder = order; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    // A 350 px square, scaled 1.1 x 1.5 and turned, cut off at the edge of the screen.
    void Panel(Transform p, float x, float y, float turn, Color c)
    {
        float a = turn * Mathf.Deg2Rad, w = 192.5f, h = 262.5f; var q = new List<Vector2>(); foreach (var (i, j) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) q.Add(new Vector2(x + i * w * Mathf.Cos(a) - j * h * Mathf.Sin(a), y + i * w * Mathf.Sin(a) + j * h * Mathf.Cos(a)));
        for (int e = 0; e < 4; e++) { var o = new List<Vector2>(); float D(Vector2 k) => e == 0 ? k.x + 350 : e == 1 ? 350 - k.x : e == 2 ? k.y + 125 : 125 - k.y; for (int i = 0; i < q.Count; i++) { var b = q[(i + 1) % q.Count]; float d0 = D(q[i]), d1 = D(b); if (d0 >= 0) o.Add(q[i]); if (d0 >= 0 != d1 >= 0) o.Add(Vector2.Lerp(q[i], b, d0 / (d0 - d1))); } q = o; if (q.Count < 3) return; }
        Shape(p, q, false, White(c), p.childCount == 0 ? -1 : 0, 0);
    }
    readonly Dictionary<Color, Material> flat = new Dictionary<Color, Material>(); Material White(Color c) { if (!flat.TryGetValue(c, out var m) || !m) flat[c] = m = Mat(Texture2D.whiteTexture, c); return m; }
    void Logo(Transform p, float x, float y, float s) { s /= 2; Shape(p, new List<Vector2> { new Vector2(x - s, y - s), new Vector2(x + s, y - s), new Vector2(x + s, y + s), new Vector2(x - s, y + s) }, true, logoMat, 1, .002f); }
    void Build()
    {
        Clear(); if (!font || !shader || !logo) return; ui = Node("Screen", transform).transform; ui.localPosition = new Vector3(0, -.47715f, .05f); ui.localRotation = Quaternion.Euler(0, 180, 0); logoMat = Mat(logo, Color.white); var W = Color.white; Transform P(Screen s) { var g = Node(s.ToString(), ui); page[s] = g; return g.transform; }
        if (side)
        {
            var s = P(Screen.Side); Panel(s, -320, 60, 60, Away); Panel(s, 320, 60, -60, Home); Logo(s, -241, -62, 130); Logo(s, 241, -62, 130); Text(s, "empty", -345, 0, 26.7f, W, 2, TextAnchor.UpperLeft, .75f); Text(s, "empty", 345, 0, 26.7f, W, 2, TextAnchor.UpperRight, .75f);
            sideAway = Text(s, "0", -58, -67, 80, Away, 2); Text(s, "v", 0, -67, 26.7f, W, 2); sideHome = Text(s, "0", 58, -67, 80, Home, 2); roundText = Text(s, "Rounds: 1", 0, 5, 40, W, 2); wonAway = Text(s, "0", -48, 65, 60, Away, 2); Text(s, "-", 0, 65, 26.7f, W, 2); wonHome = Text(s, "0", 48, 65, 60, Home, 2); Show(Screen.Side); return;
        }
        var a = P(Screen.Score); Panel(a, -300, 60, 60, Home); Panel(a, 300, 60, -60, Away); Logo(a, -238, -50, 145); Logo(a, 237, -50, 145); home = Text(a, "0", -140, 86, 106.7f, W, 2); away = Text(a, "0", 140, 86, 106.7f, W, 2); count = Text(a, "", 0, -86, 56, W, 2); info = Text(a, "", 0, 0, 24, W, 2);
        var b = P(Screen.Waiting); Panel(b, -320, 60, 60, Home); Panel(b, 320, 60, -60, Away); Logo(b, -241, 0, 125); Logo(b, 241, 0, 125); Text(b, "Waiting to\nstart!", 0, 0, 46.7f, W, 2, TextAnchor.MiddleCenter, .75f);
        var c = P(Screen.Empty); Text(c, arenaName, 0, 0, 66.7f, W, 2, TextAnchor.MiddleCenter, .9f); clock = Text(ui, "05:00.00", 0, -150.3f, 50, W, 0); Show(Screen.Empty);
    }
    public void Show(Screen s) { if (side) s = Screen.Side; Now = s; foreach (var p in page) if (p.Value) p.Value.SetActive(p.Key == s); }
    /// The clock is minutes:seconds.hundredths, exactly like the game's.
    public void Tell(int h, int a, float seconds, float countdown, string goal, int homeHere, int awayHere)
    {
        if (!ui) return; if (side) { sideHome.Set(homeHere.ToString()); sideAway.Set(awayHere.ToString()); return; } int cs = Mathf.Max(0, Mathf.FloorToInt(seconds * 100)); clock.Set($"{cs / 6000:00}:{cs / 100 % 60:00}.{cs % 100:00}"); home.Set(h.ToString()); away.Set(a.ToString()); count.Set(countdown > 0 ? Mathf.CeilToInt(countdown).ToString() : ""); info.Set(goal);
    }
    public void Rounds(int of, int h, int a) { if (!ui || !side) return; roundText.Set("Rounds: " + of); wonHome.Set(h.ToString()); wonAway.Set(a.ToString()); }
    public string Reads => side ? $"side {sideHome.t[0].text} v {sideAway.t[0].text}" : $"{Now} {clock.t[0].text} | {home.t[0].text}-{away.t[0].text} | {count.t[0].text} | {info.t[0].text.Replace('\n', ' ')}";
}
