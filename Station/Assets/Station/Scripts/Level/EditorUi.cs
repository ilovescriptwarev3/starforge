using System; using System.Collections.Generic; using UnityEngine; using UnityEngine.InputSystem;
/// Draws the level editor's panels: rounded, in Starforge's colours and lettering. Everything is measured on a picture 1080 high and grows with the window.
public class EditorUi
{
    public static readonly Color Back = new Color(.045f, .05f, .085f, .93f), Card = new Color(1, 1, 1, .055f), CardHot = new Color(1, 1, 1, .12f), Edge = new Color(1, 1, 1, .1f), Purple = new Color(.616f, .3f, 1), Cyan = new Color(.3f, .84f, 1), White = new Color(1, 1, 1, .95f), Dim = new Color(.75f, .78f, .9f, .72f), Red = new Color(1, .33f, .38f), Green = new Color(.3f, .95f, .55f);
    readonly GUIStyle bold, medium, icon; readonly StringBuilder_ typed = new StringBuilder_(); class StringBuilder_ { public string s = ""; }
    float k = 1; Vector2 off; public float W => Screen.width / k; public float H => Screen.height / k; public Vector2 Mouse { get; private set; } bool pressed, down, released; float wheel; public bool Busy { get; private set; } public string Typing { get; private set; } string active, tip; bool over, listening; readonly Dictionary<string, float> scrolls = new Dictionary<string, float>(); Rect clip; bool clipped; float grabAt, grabValue; string numberText; Action popup; Rect popupAt; string popupId; bool popupHot;
    /// For tests: a press at a place on the picture instead of the mouse's.
    public Vector2? testClick;
    public EditorUi(Font b, Font m, Font i) { GUIStyle S(Font f) => new GUIStyle { font = f, wordWrap = false, clipping = TextClipping.Overflow, richText = false }; bold = S(b); medium = S(m); icon = S(i); }
    public void Listen(bool on) { if (on == listening || Keyboard.current == null) return; listening = on; if (on) Keyboard.current.onTextInput += Typed; else { Keyboard.current.onTextInput -= Typed; Typing = null; Busy = false; popup = null; active = null; } }
    void Typed(char c) { if (Typing != null) typed.s += c; }
    public void Begin()
    {
        k = Mathf.Max(.45f, Mathf.Min(Screen.height / 1080f, Screen.width / 1500f)); var m = UnityEngine.InputSystem.Mouse.current; Mouse = testClick ?? (m == null ? -Vector2.one : new Vector2(m.position.ReadValue().x, Screen.height - m.position.ReadValue().y) / k); pressed = testClick != null || m != null && m.leftButton.wasPressedThisFrame; down = m != null && m.leftButton.isPressed; released = testClick == null && m != null && m.leftButton.wasReleasedThisFrame; wheel = m == null ? 0 : Mathf.Clamp(m.scroll.ReadValue().y, -1, 1);
        over = false; tip = null; popupHot = popup != null && popupAt.Contains(Mouse); GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); if (pressed && Typing != null) { left = Typing; Typing = null; } else left = null;
    }
    string left;
    public void End()
    {
        clipped = false; if (popup != null) { bool shut = pressed && !popupAt.Contains(Mouse) && popupId != opened; opened = null; popupHot = false; Fill(popupAt, new Color(.07f, .075f, .12f, .99f), 10); Line(popupAt, Edge, 10); over |= popupAt.Contains(Mouse); popup(); if (shut) popup = null; }
        if (tip != null) { float w = 0; var l = tip.Split('\n'); foreach (var t in l) w = Mathf.Max(w, Wide(t, 14)); var r = new Rect(Mouse.x + 16, Mouse.y + 14, w + 24, l.Length * 19 + 14); r.x = Mathf.Min(r.x, W - r.width - 6); r.y = Mathf.Min(r.y, H - r.height - 6); Fill(r, new Color(.02f, .02f, .04f, .97f), 8); Line(r, Edge, 8); for (int i = 0; i < l.Length; i++) Text(new Rect(r.x + 12, r.y + 7 + i * 19, w, 19), l[i], 14, i == 0 ? White : Dim); }
        if (released || !down) active = null; Busy = over || active != null; testClick = null; typed.s = ""; GUI.matrix = Matrix4x4.identity;
    }
    string opened;
    // ---- pieces
    public static void Fill(Rect r, Color c, float round = 0) { if (c.a > 0) GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, round); } public static void Line(Rect r, Color c, float round = 0, float w = 1) => GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, w, round);
    public void Panel(Rect r, float round = 14) { over |= r.Contains(Mouse); Fill(r, Back, round); Line(r, Edge, round); }
    GUIStyle Style(string s, bool heavy) => s.Length > 0 && s[0] >= 0xE005 && s[0] < 0xF900 ? icon : heavy ? bold : medium; static readonly GUIContent one = new GUIContent();
    public float Wide(string s, int size, bool heavy = false) { var st = Style(s, heavy); st.fontSize = size; one.text = s; return st.CalcSize(one).x; }
    public void Text(Rect r, string s, int size, Color c, bool heavy = false, TextAnchor at = TextAnchor.MiddleLeft) { if (clipped && !clip.Overlaps(r)) return; var st = Style(s, heavy); st.fontSize = size; st.normal.textColor = c; st.alignment = at; st.Draw(r, s, false, false, false, false); }
    /// Cuts off what does not fit.
    public string Fit(string s, int size, float w, bool heavy = false) { if (Wide(s, size, heavy) <= w) return s; int a = 0, b = s.Length; while (a < b) { int m = (a + b + 1) / 2; if (Wide(s.Substring(0, m) + "...", size, heavy) <= w) a = m; else b = m - 1; } return s.Substring(0, a) + "..."; }
    public bool Hot(Rect r) => r.Contains(Mouse) && (!clipped || clip.Contains(Mouse)) && !popupHot && (active == null || pressed); public bool Click(Rect r) => Hot(r) && pressed; public void Tip(Rect r, string s) { if (Hot(r) && active == null) tip = s; }
    public bool Button(Rect r, string s, string pic = null, bool on = false, Color? tint = null, int size = 15, bool can = true)
    {
        bool h = can && Hot(r); var c = tint ?? Purple; Fill(r, on ? new Color(c.r, c.g, c.b, h ? 1 : .85f) : tint != null ? new Color(c.r, c.g, c.b, h ? .5f : .22f) : h ? CardHot : Card, 8); if (!on) Line(r, tint != null ? new Color(c.r, c.g, c.b, .5f) : Edge, 8); var ink = can ? White : new Color(1, 1, 1, .28f);
        if (pic != null && s != "") { float w = Wide(s, size), all = w + 24; float x = r.x + (r.width - all) / 2; Text(new Rect(x, r.y, 18, r.height), pic, size - 1, ink, false, TextAnchor.MiddleCenter); Text(new Rect(x + 24, r.y, w, r.height), s, size, ink); } else Text(r, pic ?? s, size, ink, false, TextAnchor.MiddleCenter); if (h && pressed) { active = "press"; return true; } return false;
    }
    /// A box to type in. Esc or Enter leaves it.
    public string Input(string id, Rect r, string v, string hint, string pic = null, int size = 16)
    {
        bool on = Typing == id; if (Click(r)) { Typing = id; on = true; } if (on) foreach (char c in typed.s) { if (c == '\b') { if (v.Length > 0) v = v.Substring(0, v.Length - 1); } else if (c == '\r' || c == '\n' || c == 27) { Typing = null; Done = id; } else if (c >= ' ' && v.Length < 60) v += c; } if (left == id) { Done = id; left = null; }
        Fill(r, on ? CardHot : Card, 8); Line(r, on ? Purple : Edge, 8); float x = r.x + 12; if (pic != null) { Text(new Rect(x, r.y, 18, r.height), pic, 14, Dim, false, TextAnchor.MiddleCenter); x += 26; } var t = v; while (t.Length > 0 && Wide(t, size) > r.xMax - x - 12) t = t.Substring(1); Text(new Rect(x, r.y, 10, r.height), v == "" && !on ? hint : t, size, v == "" && !on ? new Color(1, 1, 1, .35f) : White); if (on && Time.unscaledTime % 1 < .6f) Fill(new Rect(x + Wide(t, size) + 1, r.y + r.height * .25f, 2, r.height * .5f), Cyan); return v;
    }
    /// The box that was just finished, once.
    public string Done;
    /// A number: drag it sideways, or click it and type.
    public float Number(string id, Rect r, float v, float step, Color mark, out bool touching)
    {
        bool on = active == id, type = Typing == id; if (Click(r)) { active = id; grabAt = Mouse.x; grabValue = v; on = true; moved = false; } if (on && Mathf.Abs(Mouse.x - grabAt) > 3) moved = true; if (on && moved && down) v = grabValue + Mathf.Round((Mouse.x - grabAt) / 2) * step; if (on && released && !moved) { Typing = id; type = true; numberText = ""; }
        if (type) { foreach (char c in typed.s) { if (c == '\b') { if (numberText.Length > 0) numberText = numberText.Substring(0, numberText.Length - 1); } else if (c == '\r' || c == '\n') { left = id; Typing = null; } else if (c == 27) { Typing = null; type = false; } else if (char.IsDigit(c) || c == '-' || c == '.' || c == ',') numberText += c == ',' ? '.' : c; } }
        if (left == id) { left = null; if (float.TryParse(numberText, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var n)) v = n; type = false; }
        touching = on && moved; Fill(r, type || on ? CardHot : Hot(r) ? CardHot : Card, 7); Line(r, type ? Purple : Edge, 7); Fill(new Rect(r.x + 5, r.y + 7, 3, r.height - 14), mark, 1.5f); Text(new Rect(r.x + 8, r.y, r.width - 8, r.height), type ? numberText + (Time.unscaledTime % 1 < .6f ? "|" : " ") : v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture), 15, White, false, TextAnchor.MiddleCenter); return v;
    }
    bool moved;
    /// A list longer than its box. Draw everything at y minus what this gives back, then call EndScroll.
    public float Scroll(string id, Rect r, float all)
    {
        scrolls.TryGetValue(id, out var s); float most = Mathf.Max(0, all - r.height); if (r.Contains(Mouse) && !popupHot || popup != null && id == popupId) if (wheel != 0) s -= wheel * 90; if (most > 0) { var bar = new Rect(r.xMax - 6, r.y, 6, r.height); float h = Mathf.Max(36, r.height * r.height / all); var g = new Rect(bar.x, bar.y + (r.height - h) * Mathf.Clamp01(s / most), 6, h); if (Hot(new Rect(g.x - 5, g.y, 16, g.height)) && pressed) { active = id; grabAt = Mouse.y - g.y; } if (active == id) s = (Mouse.y - grabAt - r.y) / Mathf.Max(1, r.height - h) * most; Fill(bar, new Color(1, 1, 1, .05f), 3); Fill(g, active == id ? Purple : new Color(1, 1, 1, .25f), 3); }
        s = Mathf.Clamp(s, 0, most); scrolls[id] = s; GUI.BeginClip(r, -r.position, Vector2.zero, false); clip = r; clipped = true; return s;
    }
    public void EndScroll() { GUI.EndClip(); clipped = false; } public void Top(string id) => scrolls[id] = 0;
    /// Something that opens over the rest until you click elsewhere.
    public void Popup(string id, Rect at, Action draw) { if (popup != null && popupId == id) { popup = null; return; } popup = draw; popupAt = at; popupId = id; opened = id; } public void Shut() => popup = null; public bool Open(string id) => popup != null && popupId == id;
    public void Picture(Rect r, Texture t, Rect uv) { if (t && (!clipped || clip.Overlaps(r))) GUI.DrawTextureWithTexCoords(r, t, uv); } public bool Seen(Rect r) => !clipped || clip.Overlaps(r);
}
