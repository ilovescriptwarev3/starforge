using System; using System.Collections.Generic; using UnityEngine; using UnityEngine.InputSystem;
/// The spectator's windows, drawn the way the game's own panels are (ImGui, with the colours and spacing the game sets for spectators).
public class SpectatorPanel
{
    public class Window { public string title; public Rect at; public bool open, folded; public float scroll, tall; public Action<SpectatorPanel> draw; }
    static Color C(float r, float g, float b, float a = 1) => new Color(r, g, b, a);
    static readonly Color Back = C(.08f, .08f, .09f), Edge = C(.43f, .43f, .5f, .5f), Frame = C(.18f, .18f, .18f), FrameHot = C(.33f, .33f, .39f, .4f), FrameOn = C(.5f, .5f, .59f, .67f), Title = C(.08f, .08f, .09f), TitleOn = C(.28f, .27f, .37f), Mark = C(.55f, .51f, 1), GrabOn = C(.6f, .59f, .81f), Btn = C(.51f, .5f, .69f, .41f), BtnHot = C(.51f, .5f, .69f), Head = C(.51f, .5f, .69f, .29f), HeadHot = C(.51f, .5f, .69f, .8f), HeadOn = C(.33f, .33f, .39f, .53f), Line = C(.59f, .59f, .69f, .5f), Dim = C(.5f, .5f, .5f), BarBack = C(.02f, .02f, .02f, .53f), Bar = C(.31f, .31f, .31f), BarHot = C(.41f, .41f, .41f), Popup = C(.08f, .08f, .08f, .94f);
    const float FH = 25, TH = 13, SX = 12, SY = 7, PX = 10, PY = 13, IN = 11;   // frame height (13 + 2 x 6), text height, spacing, padding
    readonly GUIStyle text, icon; public readonly List<Window> windows = new List<Window>(); Window w, front; Rect inner; float x, y, left, lineTop, lineH, lastX, lastTop, lastH, indent; bool same, disabled; string active, typing, tip; float grabAt, grabValue; string openCombo; readonly Dictionary<string, bool> folds = new Dictionary<string, bool>(); readonly Stack<string> ids = new Stack<string>(); string scope = ""; Rect lastItem; bool listOpen; Rect list; float listScroll; readonly Dictionary<string, float> scrolls = new Dictionary<string, float>(); string listId; float listY;
    Vector2 mouse; bool down, pressed, released; float wheel; public bool Busy { get; private set; } public bool Typing => typing != null; readonly System.Text.StringBuilder typed = new System.Text.StringBuilder(); bool listening;
    /// For tests: a press at a place instead of the mouse's.
    public Vector2? testClick;

    public SpectatorPanel(Font font, Font icons) { text = new GUIStyle { font = font, fontSize = 13, alignment = TextAnchor.MiddleLeft, wordWrap = false, clipping = TextClipping.Overflow, richText = false }; icon = new GUIStyle(text) { font = icons, alignment = TextAnchor.MiddleCenter }; }
    public Window Add(string title, Rect at, Action<SpectatorPanel> draw) { var n = new Window { title = title, at = at, draw = draw }; windows.Add(n); return n; }
    public void Listen(bool on) { if (on == listening || Keyboard.current == null) return; listening = on; if (on) Keyboard.current.onTextInput += Typed; else Keyboard.current.onTextInput -= Typed; if (!on) typing = null; }
    void Typed(char c) { if (typing != null) typed.Append(c); }
    /// Call from OnGUI while drawing.
    public void Draw(bool shown)
    {
        var m = Mouse.current; mouse = testClick ?? (m == null ? -Vector2.one : new Vector2(m.position.ReadValue().x, Screen.height - m.position.ReadValue().y)); pressed = testClick != null || m != null && m.leftButton.wasPressedThisFrame; down = m != null && m.leftButton.isPressed; released = testClick == null && m != null && m.leftButton.wasReleasedThisFrame; wheel = m == null ? 0 : Mathf.Clamp(m.scroll.ReadValue().y, -1, 1);
        if (!shown) { Busy = false; active = null; typing = null; return; }
        Window over = null; foreach (var v in windows) if (v.open && Area(v).Contains(mouse)) over = v; if (pressed && over != null) { front = over; windows.Remove(over); windows.Add(over); } if (pressed) typing = null; Busy = over != null || active != null; tip = null;
        foreach (var v in windows.ToArray()) if (v.open) { hot = v == over; One(v); }
        if (tip != null) { float ww = 0; var ls = tip.Split('\n'); foreach (var l in ls) ww = Mathf.Max(ww, Wide(l)); var r = new Rect(mouse.x + 16, mouse.y + 10, ww + PX * 2, ls.Length * TH + PY * 2 - 6); r.x = Mathf.Min(r.x, Screen.width - r.width); Fill(r, Popup); Box(r, Edge); for (int i = 0; i < ls.Length; i++) Put(new Rect(r.x + PX, r.y + PY - 3 + i * TH, ww, TH), ls[i], Color.white); }
        if (released || !down) active = null; testClick = null; typed.Clear();
    }
    bool hot; static Rect Area(Window v) => v.folded ? new Rect(v.at.x, v.at.y, v.at.width, FH) : v.at;
    static void Fill(Rect r, Color c, float round = 0) { if (c.a > 0) GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, round); }
    static void Box(Rect r, Color c) => GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 1, 0);
    static bool Icon(string s) => s.Length > 0 && s[0] >= 0xE005; float Wide(string s) => Icon(s) ? 13 : s.Length * 7;
    void Put(Rect r, string s, Color c, bool middle = false) { var st = Icon(s) ? icon : text; st.normal.textColor = disabled ? new Color(c.r, c.g, c.b, c.a * .6f) : c; if (middle && st == text) { float ww = Wide(s); r = new Rect(Mathf.Round(r.center.x - ww / 2), r.y, ww, r.height); } st.Draw(r, s, false, false, false, false); }
    void One(Window v)
    {
        w = v; var a = v.at; scope = v.title; string id = v.title; var bar = new Rect(a.x, a.y, a.width, FH); var fold = new Rect(a.x + 4, a.y, 20, FH); var shut = new Rect(a.xMax - 24, a.y, 20, FH);
        if (hot && pressed) { if (shut.Contains(mouse)) { v.open = false; return; } if (fold.Contains(mouse)) v.folded = !v.folded; else if (bar.Contains(mouse)) { active = id + "#move"; grab = mouse - a.position; } else if (!v.folded && new Rect(a.xMax - 16, a.yMax - 16, 16, 16).Contains(mouse)) { active = id + "#size"; grab = a.max - mouse; } }
        if (active == id + "#move") v.at.position = new Vector2(Mathf.Clamp(mouse.x - grab.x, 40 - a.width, Screen.width - 40), Mathf.Clamp(mouse.y - grab.y, 0, Screen.height - FH)); if (active == id + "#size") v.at.size = Vector2.Max(new Vector2(240, 120), mouse + grab - v.at.position);
        if (active != id + "#move" && active != id + "#size") { v.at.height = Mathf.Min(v.at.height, Screen.height - 20); v.at.width = Mathf.Min(v.at.width, Screen.width - 20); v.at.x = Mathf.Min(v.at.x, Screen.width - v.at.width - 10); v.at.y = Mathf.Min(v.at.y, Screen.height - v.at.height - 10); }
        a = v.at; bar = new Rect(a.x, a.y, a.width, FH); if (!v.folded) Fill(a, Back); Fill(bar, front == v ? TitleOn : Title); Put(new Rect(a.x + 9, a.y, 13, FH), v.folded ? "\uf0da" : "\uf0d7", Color.white); Put(new Rect(a.x + 28, a.y, a.width, FH), v.title, Color.white); Put(new Rect(a.xMax - 21, a.y, 13, FH), "\uf00d", Color.white); Box(v.folded ? bar : a, Edge); if (v.folded) return;
        float room = a.height - FH - 2; bool bars = v.tall > room; if (hot && wheel != 0 && !(listOver && listWas == v.title)) v.scroll -= wheel * 50; v.scroll = Mathf.Clamp(v.scroll, 0, Mathf.Max(0, v.tall - room)); listOver = false;
        inner = new Rect(a.x + 1, a.y + FH, a.width - 2 - (bars ? 14 : 0), room); if (!inner.Contains(mouse)) hot = false; GUI.BeginClip(inner, -inner.position, Vector2.zero, false);
        left = inner.x + PX - 1; indent = 0; x = left; y = inner.y + PY - v.scroll; float top = y; lineH = 0; same = false; disabled = false; ids.Clear(); v.draw(this); if (lineH > 0) y = lineTop + lineH + SY; v.tall = y - top + PY * 2 - SY; GUI.EndClip();
        if (bars) { var t = new Rect(a.xMax - 15, a.y + FH, 14, room); float h = Mathf.Max(20, room * room / v.tall), at = t.y + (room - h) * v.scroll / Mathf.Max(1, v.tall - room); var g = new Rect(t.x + 2, at, 10, h); bool over = g.Contains(mouse); if (over && pressed) { active = id + "#bar"; grab = mouse - g.position; } if (active == id + "#bar") v.scroll = (mouse.y - grab.y - t.y) / Mathf.Max(1, room - h) * (v.tall - room); Fill(t, BarBack); Fill(g, over || active == id + "#bar" ? BarHot : Bar, 5); }
        Fill(new Rect(a.xMax - 9, a.yMax - 9, 8, 8), new Color(.26f, .59f, .98f, .2f));
    }
    Vector2 grab; bool listOver; string listWas;

    // ---- laying out: the next thing goes on a new line, or beside the last one after SameLine
    Rect Next(float ww, float h)
    {
        if (listOpen) { var q = new Rect(list.x + 4, listY, list.width - 8, h); listY += h + 4; lastItem = q; return q; }
        if (same) { x = lastX + SX; same = false; } else { if (lineH > 0) y = lineTop + lineH + SY; x = left + indent; lineTop = y; lineH = 0; }
        lineH = Mathf.Max(lineH, h); var r = new Rect(x, lineTop + (h < lineH ? (lineH - h) / 2 : 0), ww, h); lastX = x + ww; lastItem = r; return r;
    }
    float Room => inner.xMax - PX - (same ? lastX + SX : left + indent); float Half => Mathf.Round((inner.width - PX * 2) * .55f);
    bool Seen(Rect r) => r.yMax > inner.y && r.y < inner.yMax && (!listOpen || r.y >= list.y && r.yMax <= list.yMax + 1); bool Over(Rect r) => hot && !disabled && Seen(r) && r.Contains(mouse) && (active == null || pressed);
    public void SameLine() => same = true; public void Indent() => indent += 20; public void Unindent() => indent -= 20; public void NewLine() => Next(1, TH); public void Disabled(bool on) => disabled = on;
    public void Push(string id) { ids.Push(scope); scope += "/" + id; } public void Pop() => scope = ids.Pop();
    public void Text(string s) { foreach (var l in s.Split('\n')) { var r = Next(Wide(l), TH); if (Seen(r)) Put(r, l, Color.white); } }
    public void Tooltip(string s) { if (hot && lastItem.Contains(mouse) && Seen(lastItem)) tip = s; }
    static string Shown(string label) { int i = label.IndexOf("##"); return i < 0 ? label : label.Substring(0, i); }
    /// A picture you can press.
    public bool Picture(string id, Texture tex, Rect uv, float size, bool on) { var r = Next(size, size); bool o = Over(r); if (Seen(r)) { Fill(r, on ? BtnHot : o ? HeadHot : Frame, 3); if (tex) GUI.DrawTextureWithTexCoords(new Rect(r.x + 3, r.y + 3, size - 6, size - 6), tex, uv); else Put(r, id.Length > 9 ? id.Substring(3, Mathf.Min(8, id.Length - 3)) : id, Color.white, true); if (on) Box(r, Mark); } if (o && pressed) { active = scope + id; return true; } return false; }
    public bool Button(string label, bool small = false, bool on = false)
    {
        var s = Shown(label); var r = Next(Wide(s) + PX * 2, small ? TH : FH); bool o = Over(r); if (Seen(r)) { Fill(r, o || on ? BtnHot : Btn, 2); if (on) Box(r, Mark); Put(r, s, Color.white, true); } if (o && pressed) { active = scope + label; return true; } return false;
    }
    public bool Checkbox(string label, bool v) { var s = Shown(label); var r = Next(FH + IN + Wide(s), FH); bool o = Over(r); if (Seen(r)) { var b = new Rect(r.x, r.y, FH, FH); Fill(b, o ? FrameHot : Frame, 2); if (v) Put(b, "\uf00c", Mark); Put(new Rect(r.x + FH + IN, r.y, r.width, FH), s, Color.white); } if (o && pressed) { active = scope + label; return !v; } return v; }
    static string Num(float v, string f) => v.ToString(f, System.Globalization.CultureInfo.InvariantCulture);
    public float Slider(string label, float v, float lo, float hi, string f = "0.000", float wide = 0)
    {
        var s = Shown(label); float ww = wide > 0 ? wide : Half; var r = Next(ww + (s == "" ? 0 : IN + Wide(s)), FH); var b = new Rect(r.x, r.y, ww, FH); lastItem = b; bool o = Over(b); string id = scope + label; if (o && pressed) active = id; bool on = active == id;
        if (on) v = Mathf.Lerp(lo, hi, Mathf.InverseLerp(b.x + 7, b.xMax - 7, mouse.x)); if (Seen(r)) { Fill(b, on ? FrameOn : o ? FrameHot : Frame, 2); float g = Mathf.Lerp(b.x + 2, b.xMax - 12, Mathf.InverseLerp(lo, hi, v)); Fill(new Rect(g, b.y + 2, 10, FH - 4), on ? GrabOn : Mark); Put(b, Num(v, f), Color.white, true); Put(new Rect(b.xMax + IN, r.y, 10, FH), s, Color.white); } return v;
    }
    public float Drag(string label, float v, float step, float lo, float hi, string f = "0.000", float wide = 0)
    {
        var s = Shown(label); float ww = wide > 0 ? wide : Half; var r = Next(ww + (s == "" ? 0 : IN + Wide(s)), FH); var b = new Rect(r.x, r.y, ww, FH); lastItem = b; bool o = Over(b); string id = scope + label; if (o && pressed) { active = id; grabAt = mouse.x; grabValue = v; } bool on = active == id;
        if (on) { v = grabValue + (mouse.x - grabAt) * step; if (hi > lo) v = Mathf.Clamp(v, lo, hi); } if (Seen(r)) { Fill(b, on ? FrameOn : o ? FrameHot : Frame, 2); Put(b, Num(v, f), Color.white, true); Put(new Rect(b.xMax + IN, r.y, 10, FH), s, Color.white); } return v;
    }
    Vector3 Three(string label, Vector3 v, Func<string, float, float, float> one) { float ww = Mathf.Floor((Half - IN * 2) / 3); for (int i = 0; i < 3; i++) { if (i > 0) { SameLine(); lastX -= SX - IN; } v[i] = one("##" + label + i, v[i], ww); } SameLine(); Text(label); return v; }
    public Vector3 Slider3(string label, Vector3 v, float lo, float hi) => Three(label, v, (l, a, ww) => Slider(l, a, lo, hi, "0.000", ww)); public Vector3 Drag3(string label, Vector3 v, float step, float lo, float hi) => Three(label, v, (l, a, ww) => Drag(l, a, step, lo, hi, "0.000", ww)); public bool Dragging(string label) => active != null && active.StartsWith(scope + "##" + label);
    public bool Dragging2(string label) => active == scope + label;
    public bool Selectable(string s, bool on) { var r = Next(listOpen ? 0 : Mathf.Max(10, Room), listOpen ? TH + 2 : TH); bool o = Over(r); if (Seen(r)) { if (o || on) Fill(new Rect(r.x - 3, r.y - 1, r.width + 6, r.height + 2), o ? HeadHot : Head); Put(r, Shown(s), Color.white); } if (o && pressed) { active = scope + s; return true; } return false; }
    /// Draws the box; true while its choices are to be listed.
    public bool Combo(string label, string now) { var r = Next(Half + IN + Wide(label), FH); var b = new Rect(r.x, r.y, Half, FH); bool o = Over(b); string id = scope + label; if (o && pressed) { active = id; openCombo = openCombo == id ? null : id; } if (Seen(r)) { Fill(b, o ? FrameHot : Frame, 2); Fill(new Rect(b.xMax - FH, b.y, FH, FH), o ? BtnHot : Btn, 2); Put(new Rect(b.xMax - FH, b.y, FH, FH), "\uf0d7", Color.white); Put(new Rect(b.x + PX, b.y, 10, FH), now, Color.white); Put(new Rect(b.xMax + IN, r.y, 10, FH), label, Color.white); } if (openCombo == id) { Indent(); return true; } return false; }
    public void EndCombo(bool picked) { Unindent(); if (picked) openCombo = null; }
    public bool Header(string label, bool open = false) { string id = scope + label; if (!folds.TryGetValue(id, out var f)) f = open; var r = Next(Mathf.Max(10, Room), FH); bool o = Over(r); if (o && pressed) { active = id; f = !f; } folds[id] = f; if (Seen(r)) { Fill(r, o ? HeadHot : Head, 2); Put(new Rect(r.x + PX - 4, r.y, 13, FH), f ? "\uf0d7" : "\uf0da", Color.white); Put(new Rect(r.x + PX + 16, r.y, 10, FH), Shown(label), Color.white); } return f; }
    /// A header with a cross that closes it.
    public bool Header(string label, bool open, out bool shut) { bool f = Header(label, open); var c = new Rect(lastItem.xMax - 22, lastItem.y, 18, FH); shut = Over(c) && pressed; if (shut) folds.Remove(scope + label); if (Seen(c)) Put(c, "\uf00d", Color.white); return f && !shut; }
    public void Open(string label, bool on) => folds[label] = on;
    public void SeparatorText(string s) { var r = Next(Mathf.Max(10, Room), TH + 10); if (!Seen(r)) return; float m = r.center.y - 1.5f; Fill(new Rect(r.x, m, 20, 3), Line); Put(new Rect(r.x + 28, r.y, 10, r.height), s, Color.white); Fill(new Rect(r.x + 36 + Wide(s), m, Mathf.Max(0, r.width - 36 - Wide(s)), 3), Line); }
    public void BeginList(string label, float height = 160) { var r = Next(Half + IN + Wide(label), height); list = new Rect(r.x, r.y, Half, height); listId = scope + label; if (Seen(r)) { Fill(list, Frame, 2); Put(new Rect(list.xMax + IN, r.y, 10, FH), label, Color.white); } scrolls.TryGetValue(listId, out listScroll); if (hot && list.Contains(mouse)) { listOver = true; listWas = w.title; listScroll -= wheel * 34; } listScroll = Mathf.Max(0, listScroll); listY = list.y + 6 - listScroll; listOpen = true; }
    public void EndList() { listOpen = false; float all = listY + listScroll - list.y; scrolls[listId] = Mathf.Min(listScroll, Mathf.Max(0, all - list.height)); if (all > list.height) { float h = list.height * list.height / all; Fill(new Rect(list.xMax - 8, list.y + listScroll / all * list.height, 6, h), Bar, 3); } lastItem = list; }
    public string Input(string label, string v)
    {
        var s = Shown(label); var r = Next(Half + IN + Wide(s), FH); var b = new Rect(r.x, r.y, Half, FH); lastItem = b; bool o = Over(b); string id = scope + label; if (o && pressed) typing = id; bool on = typing == id;
        if (on) foreach (var c in typed.ToString()) { if (c == '\b') { if (v.Length > 0) v = v.Substring(0, v.Length - 1); } else if (c == '\r' || c == '\n' || c == 27) typing = null; else if (c >= ' ') v += c; }
        if (Seen(r)) { Fill(b, o ? FrameHot : Frame, 2); int fit = Mathf.Max(1, (int)((Half - PX * 2) / 7)); var t = v.Length > fit ? v.Substring(v.Length - fit) : v; Put(new Rect(b.x + PX, b.y, 10, FH), t, Color.white); if (on && Time.unscaledTime % 1 < .6f) Fill(new Rect(b.x + PX + t.Length * 7, b.y + 5, 1, 15), Color.white); Put(new Rect(b.xMax + IN, r.y, 10, FH), s, Color.white); } return v;
    }
    /// Four cells of a table row: marks the row's background and says where each cell starts.
    public void Row(int n, bool head) { var r = Next(Mathf.Max(10, Room), head ? TH + 4 : TH + 4); if (Seen(r)) Fill(r, head ? new Color(.19f, .19f, .2f) : n % 2 == 1 ? new Color(1, 1, 1, .06f) : Color.clear); lastX = r.x - SX; lineTop = r.y; row = r; } Rect row;
    public void Cell(float share) { lastX = row.x + row.width * share + 4 - SX; same = true; }
}
