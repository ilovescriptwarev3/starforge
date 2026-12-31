using System; using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
/// A board in the station you can change. Click it in the Scene view, then in the Inspector type new words or drop in your own picture; it changes straight away.
/// While nothing is changed the board shows the game's own picture. Rebuilding the station keeps your changes.
[ExecuteAlways, DisallowMultipleComponent] public class EditableBoard : MonoBehaviour
{
    public enum Look { Plain, Notice, Conduct, Protocols }
    [Serializable] public class Screen_
    {
        [HideInInspector] public string name; [Tooltip("The big words at the top.")] public string title;
        [TextArea(4, 14), Tooltip("Start a line with * for orange and bold, or with - for a bullet point. An empty line leaves a gap. Long lines wrap by themselves.")] public string text;
        [Tooltip("Your own picture instead of the words. Leave empty to use the words.")] public Texture2D picture;
        [HideInInspector] public int slot; [HideInInspector] public string[] inputs; [HideInInspector] public Texture original; [HideInInspector] public Texture2D blank; [HideInInspector] public Rect area; [HideInInspector] public Look look; [HideInInspector] public string madeTitle, madeText;
        [NonSerialized] public Texture2D drawn; [NonSerialized] public string drawnFor;
        public bool Edited => picture || (title ?? "") != (madeTitle ?? "") || (text ?? "") != (madeText ?? "");
    }
    [Tooltip("The screens on this board.")] public Screen_[] screens = new Screen_[0]; [HideInInspector] public Font bold, medium;
    public bool Edited { get { foreach (var s in screens) if (s.Edited) return true; return false; } }
    bool shown;

    void OnEnable() => Show();
    void OnDisable() { foreach (var s in screens) Drop(s); }
#if UNITY_EDITOR
    void OnValidate() { UnityEditor.EditorApplication.delayCall += () => { if (this && isActiveAndEnabled) Show(); }; }
#endif
    static void Drop(Screen_ s) { if (s.drawn) { if (Application.isPlaying) Destroy(s.drawn); else DestroyImmediate(s.drawn); } s.drawn = null; s.drawnFor = null; }
    /// Puts new words on a screen of this board, also while playing.
    public void Write(int screen, string title, string text) { screens[screen].title = title; screens[screen].text = text; Show(); }
    public void Show()
    {
        if (!TryGetComponent<Renderer>(out var r)) return; if (!shown && !Edited) return; shown = true;
        foreach (var s in screens)
        {
            if (!s.Edited) { Drop(s); r.SetPropertyBlock(null, s.slot); continue; }
            Texture t = s.picture; if (!t) { var key = s.title + "\n" + s.text; if (s.drawnFor != key || !s.drawn) { Drop(s); s.drawn = Draw(s); s.drawnFor = key; } t = s.drawn; }
            var b = new MaterialPropertyBlock(); foreach (var i in s.inputs) b.SetTexture(i, t); r.SetPropertyBlock(b, s.slot);
        }
    }

    // ---- drawing the words, laid out as on the game's own boards (all measured on them, 1744 x 1024)
    struct Style { public float titleX, titleY, titleSize, x, y, bold, plain, step, boldStep, item, gap, wideGap; public bool rule; public Color32 orange, white; }
    static readonly Color32 Head = new Color32(222, 222, 222, 255), White = new Color32(206, 206, 206, 255);
    static Style Of(Look l) => l == Look.Notice ? new Style { titleX = 201, titleY = 147, titleSize = 83.6f, x = 203, y = 255, bold = 46.8f, plain = 43.4f, step = 55, item = 70, gap = 48, wideGap = 48, rule = true, orange = new Color32(238, 158, 2, 255), white = White }
        : l == Look.Conduct ? new Style { titleX = 194, titleY = 193, titleSize = 85.5f, x = 196, y = 319, bold = 52, plain = 43.4f, step = 46, boldStep = 52, item = 70.5f, gap = 21, wideGap = 51, orange = new Color32(243, 162, 1, 255), white = White }
        : new Style { titleX = 194, titleY = 193, titleSize = 85.5f, x = 196, y = 320, bold = 52, plain = 43.4f, step = 51, item = 88, gap = 21, wideGap = 51, orange = new Color32(243, 162, 1, 255), white = White };
    struct Line { public string s; public float x, y, size; public bool bold; public Color32 c; }

    Texture2D Draw(Screen_ s)
    {
        const float W = 1744, H = 1024; int w = s.original ? s.original.width : (int)W, h = s.original ? s.original.height : (int)H; while (w > 2048 || h > 2048) { w /= 2; h /= 2; } w = Mathf.Max(4, w / 4 * 4); h = Mathf.Max(4, h / 4 * 4); var st = Of(s.look); var lines = new List<Line>(); var boxes = new List<(Rect r, Color32 c, float round)>();
        float k = Mathf.Min(s.area.width * w / W, s.area.height * h / H), ox = s.area.x * w + (s.area.width * w - W * k) / 2, oy = (1 - s.area.yMax) * h + (s.area.height * h - H * k) / 2;   // the part of the picture this board shows
        float fit = 1; for (int tries = 0; tries < 12; tries++, fit *= .92f)
        {
            lines.Clear(); boxes.Clear(); bool head = !string.IsNullOrEmpty(s.title); float ts = st.titleSize, tw = head ? Width(bold, s.title, ts) : 0; if (tw > 1390) ts *= 1390 / tw; if (head) { float top = st.titleX - 72; var tab = new Color32(247, 164, 0, 255); boxes.Add((new Rect(top, st.titleY - 76, 46.5f, 100), tab, 19)); boxes.Add((new Rect(top + 30, st.titleY + 16, 1613 - top - 30, 8), tab, 0)); } if (head) lines.Add(new Line { s = s.title, x = st.titleX, y = st.titleY, size = ts, bold = true, c = Head }); float y = head ? st.y : st.titleY - 60; bool first = true, blank = false, wasBold = false;
            foreach (var raw in (s.text ?? "").Replace("\r", "").Split('\n'))
            {
                var t = raw.Trim(); if (t.Length == 0) { blank = true; continue; } bool dot = t.StartsWith("-"), b = false; if (dot) t = t.Substring(1).Trim(); if (t.StartsWith("*")) { b = true; t = t.Substring(1).Trim(); } float size = (b ? st.bold : st.plain) * fit; var f = b ? bold : medium; bool start = true;
                foreach (var part in Wrap(f, t, size, 1600 - st.x)) { if (!first) y += (dot && start ? st.item : b ? Mathf.Max(st.step, st.boldStep) : st.step) * fit + (blank ? (b && wasBold ? st.gap : st.wideGap) * fit : 0); blank = false; wasBold = b; first = false; if (dot && start) boxes.Add((new Rect(st.x - 38, y - size * .36f - 7, 14, 14), st.orange, 0)); lines.Add(new Line { s = part, x = st.x, y = y, size = size, bold = b, c = b ? st.orange : st.white }); start = false; }
            }
            if (st.rule && lines.Count > (head ? 1 : 0)) boxes.Add((new Rect(179, y + 44 * fit, 1330, 5), st.orange, 0)); if (y < 985) break;
        }
        var srgb = QualitySettings.activeColorSpace == ColorSpace.Linear ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Default; var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, srgb); var was = RenderTexture.active;
        if (s.blank) Graphics.Blit(s.blank, rt); var cb = new CommandBuffer { name = "Board words" }; cb.SetRenderTarget(rt); if (!s.blank) cb.ClearRenderTarget(false, true, new Color32(24, 28, 38, 255)); cb.SetViewProjectionMatrices(Matrix4x4.identity, Matrix4x4.Ortho(0, w, 0, h, -1, 1)); var made = new List<Mesh>();
        foreach (bool b in new[] { true, false }) { var m = Words(b ? bold : medium, lines, b, k, ox, oy, h); if (m) { made.Add(m); cb.DrawMesh(m, Matrix4x4.identity, (b ? bold : medium).material, 0, 0); } }
        Graphics.ExecuteCommandBuffer(cb); cb.Release(); RenderTexture.active = rt; var o = new Texture2D(w, h, TextureFormat.RGB24, true) { name = "Board words", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, anisoLevel = 8 }; o.ReadPixels(new Rect(0, 0, w, h), 0, 0); RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt); foreach (var m in made) DestroyImmediate(m);
        foreach (var (r, c, round) in boxes) { int x0 = Mathf.RoundToInt(ox + r.x * k), x1 = Mathf.RoundToInt(ox + r.xMax * k), y1 = Mathf.RoundToInt(h - oy - r.y * k), y0 = Mathf.RoundToInt(h - oy - r.yMax * k); for (int yy = Mathf.Max(0, y0); yy < Mathf.Min(h, y1); yy++) for (int xx = Mathf.Max(0, x0); xx < Mathf.Min(w, x1); xx++) { if (round > 0) { float R = round * k, dx = 0, dy = 0; if (xx > x1 - R && yy > y1 - R) { dx = xx + .5f - (x1 - R); dy = yy + .5f - (y1 - R); } else if (xx < x0 + R && yy < y0 + R) { dx = x0 + R - xx - .5f; dy = y0 + R - yy - .5f; } if (dx > 0 && dy > 0) { float cover = Mathf.Clamp01(R + .5f - Mathf.Sqrt(dx * dx + dy * dy)); if (cover < 1) { o.SetPixel(xx, yy, Color.Lerp(o.GetPixel(xx, yy), c, cover)); continue; } } } o.SetPixel(xx, yy, c); } }
        o.Apply(true);
#if !UNITY_ANDROID   // the headset's format only takes sizes that stay a multiple of 4 all the way down
        o.Compress(true);
#endif
        o.Apply(false, true); return o;
    }
    const int Ask = 96;
    static float Width(Font f, string t, float size) { f.RequestCharactersInTexture(t, Ask); float w = 0; foreach (var c in t) if (f.GetCharacterInfo(c, out var i, Ask)) w += i.advance; return w * size / Ask; }
    static IEnumerable<string> Wrap(Font f, string t, float size, float max) { var now = ""; foreach (var word in t.Split(' ')) { var next = now.Length == 0 ? word : now + " " + word; if (now.Length > 0 && Width(f, next, size) > max) { yield return now; now = word; } else now = next; } yield return now; }
    static Mesh Words(Font f, List<Line> lines, bool b, float k, float ox, float oy, float h)
    {
        var all = ""; foreach (var l in lines) if (l.bold == b) all += l.s; if (all.Length == 0) return null; f.RequestCharactersInTexture(all, Ask); var v = new List<Vector3>(); var u = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>();
        foreach (var l in lines)
        {
            if (l.bold != b) continue; float x = ox + l.x * k, y = h - (oy + l.y * k), e = l.size * k / Ask;
            foreach (var ch in l.s) { if (!f.GetCharacterInfo(ch, out var i, Ask)) continue; int n = v.Count; v.Add(new Vector3(x + i.minX * e, y + i.minY * e)); v.Add(new Vector3(x + i.minX * e, y + i.maxY * e)); v.Add(new Vector3(x + i.maxX * e, y + i.maxY * e)); v.Add(new Vector3(x + i.maxX * e, y + i.minY * e)); u.Add(i.uvBottomLeft); u.Add(i.uvTopLeft); u.Add(i.uvTopRight); u.Add(i.uvBottomRight); for (int q = 0; q < 4; q++) c.Add(((Color)l.c).linear); t.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 }); x += i.advance * e; }
        }
        var m = new Mesh { hideFlags = HideFlags.HideAndDontSave }; m.SetVertices(v); m.SetUVs(0, u); m.SetColors(c); m.SetTriangles(t, 0); return m;
    }
}
