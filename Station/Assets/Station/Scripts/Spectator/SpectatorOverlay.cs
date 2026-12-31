using System.Collections.Generic; using System.Linq; using UnityEngine;
/// The game's match overlay: its web page (Content/UI/Spectator/HTML), redrawn with the same sizes, colours, fonts and movements. One pixel here is one pixel there.
public class SpectatorOverlay
{
    // the two sides' colours: the boards' own; the second colour is the game's when a side has no team
    static readonly Color Home = new Color32(0x9D, 0, 0xEE, 255), Away = new Color32(0, 0xE5, 0x0C, 255); static readonly Color Second = new Color32(5, 5, 6, 255), Stroke = new Color32(0x88, 0x88, 0x88, 255);
    bool on; float next, since; ArenaMatch match; int[] score = new int[2], won = new int[2]; float clock; int rounds; List<string>[] sides = { new List<string>(), new List<string>() }; List<(string name, bool watcher, Color a, Color b)> roster = new List<(string, bool, Color, Color)>(); GUIStyle big, names; readonly Dictionary<Color, Texture2D[]> fades = new Dictionary<Color, Texture2D[]>();
    public bool On => on; public ArenaMatch Match => match; public void Toggle() { on = !on; next = 0; since = Time.time; match = null; } public void Hide() => on = false;
    /// Once a second, as the page asks: the closest arena with a clock within 44.7 m, or else everybody by distance.
    public void Think(Spectator s, Vector3 at)
    {
        if (!on || (next -= Time.deltaTime) > 0) return; next = 1; ArenaMatch best = null; float near = 2e7f; foreach (var a in s.arenas) if (a) { float d = (UE.FromUnity(a.transform.position) - at).sqrMagnitude; if (d < near) { near = d; best = a; } } if (best != match) { match = best; since = Time.time; }
        if (match) { score = (int[])match.score.Clone(); won = (int[])match.rounds.Clone(); clock = match.clock; rounds = match.bestOf / 2; var g = StationGame.I; for (int i = 0; i < 2; i++) { sides[i].Clear(); if (g && g.arena == match && g.team == i) sides[i].Add(g.playerName); } }
        roster = s.players.Select(p => (p.name, false, p.first, p.second, p.head)).Concat(s.watchers.Select(w => (w.name, true, Color.clear, Color.clear, w.at))).OrderBy(p => (p.Item5 - at).sqrMagnitude).Select(p => (p.Item1, p.Item2, p.Item3, p.Item4)).ToList();
    }
    static float Out(float t) { t = Mathf.Clamp01(t) - 1; return t * t * t + 1; }
    static void Fill(Rect r, Color c, float round = 0) => GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, round); static Color Fade(Color c, float a) { c.a *= a; return c; }
    void Outlined(Rect r, string t, int size, float line, float a) { big.fontSize = size; big.normal.textColor = Fade(Stroke, a); for (int i = 0; i < 8; i++) { float q = i * Mathf.PI / 4; big.Draw(new Rect(r.x + Mathf.Cos(q) * line, r.y + Mathf.Sin(q) * line, r.width, r.height), t, false, false, false, false); } big.normal.textColor = Fade(Color.white, a); big.Draw(r, t, false, false, false, false); }
    Texture2D Slope(Color c, bool right) { if (!fades.TryGetValue(c, out var p) || !p[0]) { p = new Texture2D[2]; for (int k = 0; k < 2; k++) { var t = p[k] = new Texture2D(64, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp }; for (int i = 0; i < 64; i++) { float a = 1 - (i + .5f) / 64; t.SetPixel(k == 0 ? i : 63 - i, 0, new Color(c.r, c.g, c.b, a)); } t.Apply(); } fades[c] = p; } return p[right ? 1 : 0]; }
    public void Draw(Spectator s)
    {
        if (!on) return; if (big == null) { big = new GUIStyle { font = s.overlayFont, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow }; names = new GUIStyle { font = s.nameFont, fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow, alignment = TextAnchor.MiddleLeft }; } float t = Time.time - since; Color[] c = { Home, Away };
        if (match)
        {
            float a = Out(t / .5f), x = Screen.width / 2 - 161, y = 20 - 50 * (1 - a); for (int i = 0; i < 2; i++)
            {
                var bar = new Rect(i == 0 ? x : x + 301, y, 21, 137); Fill(bar, Fade(Second, a)); if (rounds > 0) { float h = (137 - 7f * (rounds - 1) - 14 * rounds) / rounds; for (int k = 0; k < rounds; k++) Fill(new Rect(bar.x + 7, bar.y + 7 + k * (h + 21), 7, h), Fade(Color.white, a * (k < won[i] ? 1 : .5f))); }
                var box = new Rect(x + 21 + i * 140, y, 140, 94); Fill(box, Fade(c[i], a)); Outlined(box, score[i].ToString("00"), 80, 1, a);
                names.fontSize = 20; names.normal.textColor = Fade(Color.white, a); float w = 245; for (int k = 0; k < sides[i].Count; k++) { var r = new Rect(i == 0 ? 20 : Screen.width - 20 - w, 20 + k * 48 - 10 * (1 - Out(t)), w, 43); GUI.color = new Color(1, 1, 1, a); GUI.DrawTexture(new Rect(r.x + (i == 0 ? 5 : 0), r.y, w - 5, r.height), Slope(c[i], i == 1)); GUI.color = Color.white; Fill(new Rect(i == 0 ? r.x : r.xMax - 5, r.y, 5, r.height), Fade(Second, a)); names.alignment = i == 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight; names.Draw(new Rect(r.x + 25, r.y, w - 50, r.height), sides[i][k], false, false, false, false); }
            }
            float drop = Out(t / .5f); var cl = new Rect(x + 21, y + 94 - 80 * (1 - drop), 280, 43); Fill(cl, Fade(new Color32(0x22, 0x22, 0x22, 255), drop)); cl.height = 38; Outlined(cl, $"{(int)clock / 60:00}:{(int)clock % 60:00}", 40, .5f, drop); return;
        }
        names.fontSize = 16; names.alignment = TextAnchor.MiddleLeft; float wide = 0; foreach (var p in roster) wide = Mathf.Max(wide, names.CalcSize(new GUIContent(p.name)).x); wide += 4 + 28 + 20; float o = Out(t), left = Screen.width - 16 - wide + 200 * (1 - o); float top = 16;
        foreach (var p in roster) { var r = new Rect(left, top, wide, 43); Fill(r, Fade(new Color32(0x55, 0x55, 0x55, 255), o), 10); Fill(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), Fade(p.watcher ? new Color32(0x2b, 0x2b, 0x2b, 255) : Color.black, o), 8); var i = new Rect(r.x + 10, r.y + 11.5f, 20, 20); if (p.watcher) { GUI.color = new Color(1, 1, 1, o); GUI.DrawTexture(i, s.face); GUI.color = Color.white; } else { i = new Rect(r.x + 10, r.y + 9.5f, 24, 24); Fill(i, Fade(p.b, o), 12); Fill(new Rect(i.x + 2, i.y + 2, 20, 20), Fade(p.a, o), 10); } names.normal.textColor = Fade(Color.white, o); names.Draw(new Rect(r.x + 40, r.y, wide, 43), p.name, false, false, false, false); top += 53; }
    }
}
