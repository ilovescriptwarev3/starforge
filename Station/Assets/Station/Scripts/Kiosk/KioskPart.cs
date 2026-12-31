using System; using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
/// One part of a menu on screen. Sizes and places itself the way the game's own menus do (Unreal's box, overlay and border rules).
public class KioskPart
{
    public readonly KioskBook.Node d; public readonly List<KioskPart> kids = new List<KioskPart>(); public KioskPart parent; public readonly RectTransform t; readonly RawImage back, mark; readonly Text label; readonly KioskBook book;
    public string text; public Color color = Color.white, tint = Color.white; public string picture; public int show, active; public bool on, dim, hot; public float value; public Action click, pressRow; public Action<bool> toggled; public Action<float> slid; public Vector2 want; public float scroll, content; public Vector2 size;
    const float Pt = 4f / 3; static Color C(float[] c) => c == null || c.Length < 4 ? Color.white : new Color(c[0], c[1], c[2], c[3]).gamma; static float At(float[] a, int i, float d = 0) => a != null && a.Length > i ? a[i] : d;
    public bool IsButton => d.type == "Button" || d.type == "A2Button"; public bool Pressable => show == 0 && !dim && (IsButton && click != null || pressRow != null || d.type == "CheckBox" || d.type == "Slider");
    static KioskBook.Node Blank(string name, string type) => new KioskBook.Node { name = name, type = type, parent = -1 };
    public KioskPart(KioskBook b, KioskBook.Node n, KioskPart up, Transform root)
    {
        book = b; d = n; parent = up; var g = new GameObject(n.name, typeof(RectTransform)) { layer = 5, hideFlags = HideFlags.DontSave }; t = (RectTransform)g.transform; t.SetParent(up != null ? up.t : root, false); t.anchorMin = t.anchorMax = new Vector2(0, 1); up?.kids.Add(this);
        text = n.text; show = n.vis; active = n.active; on = n.on; value = n.value; dim = n.off; color = C(n.color); tint = C(n.btint); picture = n.bpic; bool txt = n.type.EndsWith("TextBlock");
        if (n.type == "Image" || n.type == "Border" || IsButton || n.type == "CheckBox" || n.type == "Slider" || n.type == "ProgressBar") { back = g.AddComponent<RawImage>(); back.raycastTarget = false; }
        if (n.type == "CheckBox") { back.enabled = false; mark = Extra("Box"); } if (n.type == "Slider") mark = Extra("Thumb"); if (n.type == "ProgressBar") mark = Extra("Fill");
        if (txt) { label = g.AddComponent<Text>(); label.raycastTarget = false; label.font = b.Face(n.font); label.fontSize = Mathf.Max(1, Mathf.RoundToInt(n.size * Pt)); label.supportRichText = true; label.lineSpacing = n.lineh <= 0 ? 1 : n.lineh; label.verticalOverflow = VerticalWrapMode.Overflow; label.horizontalOverflow = n.wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow; label.alignment = n.just == 1 ? TextAnchor.UpperCenter : n.just == 2 ? TextAnchor.UpperRight : TextAnchor.UpperLeft; }
        if (n.type == "ScrollBox") g.AddComponent<RectMask2D>();
    }
    RawImage Extra(string n) { var g = new GameObject(n, typeof(RectTransform)) { layer = 5, hideFlags = HideFlags.DontSave }; g.transform.SetParent(t, false); var r = (RectTransform)g.transform; r.anchorMin = r.anchorMax = new Vector2(0, 1); var i = g.AddComponent<RawImage>(); i.raycastTarget = false; return i; }

    /// Builds a menu, menus inside it included.
    public static KioskPart Make(KioskBook b, string menu, KioskPart up, Transform root = null)
    {
        var m = b.Find(menu); if (m == null) return new KioskPart(b, Blank(menu, "Overlay"), up, root); KioskPart first = null; var all = new KioskPart[m.nodes.Length];
        for (int i = 0; i < m.nodes.Length; i++) { var n = m.nodes[i]; var p = all[i] = new KioskPart(b, n, n.parent < 0 ? up : all[n.parent], n.parent < 0 ? root : null); if (n.parent < 0) first = p; if (n.type.StartsWith("WBP_") || n.type.StartsWith("W_Common")) Make(b, n.cls, p); }
        return first;
    }
    /// An empty box to put things in.
    public static KioskPart Box(string name, string type, KioskPart up) => new KioskPart(up.book, Blank(name, type), up, null);
    public KioskPart Find(string name) { if (d.name == name) return this; foreach (var k in kids) { var f = k.Find(name); if (f != null) return f; } return null; }
    public void Clear() { foreach (var k in kids) if (k.t) UnityEngine.Object.Destroy(k.t.gameObject); kids.Clear(); }
    public KioskPart Say(string s) { text = s; return this; } public KioskPart Show(bool yes) { show = yes ? 0 : 2; return this; } public KioskPart Do(Action a) { click = a; return this; }

    Vector2 Slot => new Vector2(At(d.pad, 0) + At(d.pad, 2), At(d.pad, 1) + At(d.pad, 3)); Vector2 Inner => new Vector2(At(d.inner, 0) + At(d.inner, 2), At(d.inner, 1) + At(d.inner, 3));
    Vector2 Out => show == 2 ? Vector2.zero : want + Slot; bool Boxy => d.type == "HorizontalBox" || d.type == "ListView" && d.across || d.type == "InvalidationBox" && false; bool Stack => d.type == "VerticalBox" || d.type == "ScrollBox" || d.type == "ListView" && !d.across;
    IEnumerable<KioskPart> Shown { get { if (d.type == "WidgetSwitcher") { if (active >= 0 && active < kids.Count) yield return kids[active]; } else foreach (var k in kids) if (k.show != 2) yield return k; } }
    /// How big it wants to be. room = the width it may use, for text that wraps.
    public Vector2 Measure(float room)
    {
        if (show == 2) return want = Vector2.zero; room = Mathf.Max(1, room); float inner = room - Inner.x; Vector2 r = Vector2.zero;
        if (label) { var s = text ?? ""; label.text = d.upper ? s.ToUpperInvariant() : s; var g = label.GetGenerationSettings(new Vector2(d.wrap ? room : 0, 0)); g.scaleFactor = 1; float w = label.cachedTextGeneratorForLayout.GetPreferredWidth(s == "" ? " " : label.text, g); if (d.wrap) w = Mathf.Min(w, room); if (s == "") w = 0; float h = label.cachedTextGeneratorForLayout.GetPreferredHeight(s == "" ? " " : label.text, g); return want = new Vector2(Mathf.Max(d.minw, w + .5f), h); }
        bool first = true;
        foreach (var k in Shown)
        {
            var o = k.Measure(inner - k.Slot.x) + k.Slot;
            if (Boxy) { r.x += o.x + (first ? 0 : d.gap); r.y = Mathf.Max(r.y, o.y); } else if (Stack) { r.y += o.y + (first ? 0 : d.gap); r.x = Mathf.Max(r.x, o.x); } else r = Vector2.Max(r, o); first = false;
        }
        switch (d.type)
        {
            case "Image": r = new Vector2(At(d.bsize, 0, 32), At(d.bsize, 1, 32)); break; case "Spacer": r = new Vector2(d.w, d.hh); break;
            case "SizeBox": if (d.w > 0) r.x = d.w; if (d.hh > 0) r.y = d.hh; break; case "Border": r += Inner; break; case "Slider": r = new Vector2(Mathf.Max(16, At(d.dsize, 0, 16)), Mathf.Max(16, At(d.dsize, 1, 16))); break;
            case "Button": case "A2Button": r = kids.Count == 0 ? new Vector2(At(d.bsize, 0), At(d.bsize, 1)) : r + Inner; r.x = Mathf.Max(r.x, d.minw); break;
            case "CheckBox": r = new Vector2(r.x + At(d.bsize, 0, 16) + Inner.x, Mathf.Max(r.y, At(d.bsize, 1, 16))); break;
            case "UniformGridPanel": case "GridPanel": { int c = 1, l = 1; foreach (var k in kids) { c = Mathf.Max(c, k.d.column + 1); l = Mathf.Max(l, k.d.row + 1); } cell = Vector2.Max(r + Inner, new Vector2(d.w, d.hh) ); r = new Vector2(cell.x * c, cell.y * l); break; }
            case "ScrollBox": content = r.y; break;
        }
        return want = r;
    }
    Vector2 cell;
    /// Puts it at x, y (from its parent's top left corner) and lays out what is inside.
    public void Place(float x, float y, float w, float h, float zoom = 1)
    {
        bool draw = show == 0; if (t.gameObject.activeSelf != draw) t.gameObject.SetActive(draw); size = new Vector2(w, h); var pv = new Vector2(At(d.pivot, 0, .5f), 1 - At(d.pivot, 1, .5f)); t.pivot = pv; t.sizeDelta = size; float sx = At(d.scale, 0, 1) * zoom, sy = At(d.scale, 1, 1) * zoom;
        t.anchoredPosition = new Vector2(x + pv.x * w + At(d.move, 0), -(y + (1 - pv.y) * h + At(d.move, 1))); if (zoom != 1) t.anchoredPosition = new Vector2(x + pv.x * w * zoom, -(y + (1 - pv.y) * h * zoom)); t.localScale = new Vector3(sx, sy, 1); t.localRotation = Quaternion.Euler(0, 0, -d.angle); if (!draw) return; Paint();
        float l = At(d.inner, 0), u = At(d.inner, 1), W = w - Inner.x, H = h - Inner.y; if (d.type == "CheckBox") { l += At(d.bsize, 0, 16); W = w - l; } else if (d.type == "UniformGridPanel" || d.type == "GridPanel") { l = u = 0; W = w; H = h; }
        foreach (var k in kids) if (k.show == 2 && k.t.gameObject.activeSelf) k.t.gameObject.SetActive(false);
        if (d.type == "WidgetSwitcher") for (int i = 0; i < kids.Count; i++) if (i != active && kids[i].t.gameObject.activeSelf) kids[i].t.gameObject.SetActive(false);
        if (Boxy || Stack)
        {
            bool across = Boxy; float used = 0, parts = 0; int n = 0; foreach (var k in Shown) { n++; if (k.d.fill > 0 && d.type != "ScrollBox" && d.type != "ListView") { parts += k.d.fill; used += across ? k.Slot.x : k.Slot.y; } else used += across ? k.Out.x : k.Out.y; }
            used += Mathf.Max(0, n - 1) * d.gap; float free = Mathf.Max(0, (across ? W : H) - used), at = d.type == "ScrollBox" ? -scroll : 0;
            foreach (var k in Shown) { bool f = k.d.fill > 0 && parts > 0; float take = f ? free * k.d.fill / parts + (across ? k.Slot.x : k.Slot.y) : across ? k.Out.x : k.Out.y; if (across) k.Fit(l + at, u, take, H, k.d.h == 0 || f ? k.d.h : 0, k.d.v); else k.Fit(l, u + at, W, take, k.d.h, k.d.v); at += take + d.gap; }
        }
        else if (d.type == "UniformGridPanel" || d.type == "GridPanel") { var c = new Vector2(Mathf.Max(cell.x, 1), Mathf.Max(cell.y, 1)); if (d.even) { int cs = 1, ls = 1; foreach (var k in kids) { cs = Mathf.Max(cs, k.d.column + 1); ls = Mathf.Max(ls, k.d.row + 1); } c = new Vector2(W / cs, H / ls); } /* the item pages share out the whole panel */ foreach (var k in Shown) k.Fit(k.d.column * c.x + At(d.inner, 0), k.d.row * c.y + At(d.inner, 1), c.x - Inner.x, c.y - Inner.y, k.d.h, k.d.v); }
        else if (d.type == "ScaleBox") { foreach (var k in Shown) { var o = k.want; if (o.x < .5f || o.y < .5f) { k.Fit(l, u, W, H, 0, 0); continue; } float aw = W - k.Slot.x, ah = H - k.Slot.y, s = Mathf.Max(.01f, Mathf.Min(aw / o.x, ah / o.y)); if (d.down) s = Mathf.Min(1, s); float ox = k.d.h == 1 ? 0 : k.d.h == 3 ? aw - o.x * s : (aw - o.x * s) / 2, oy = k.d.v == 1 ? 0 : k.d.v == 3 ? ah - o.y * s : (ah - o.y * s) / 2; k.Place(l + At(k.d.pad, 0) + ox, u + At(k.d.pad, 1) + oy, o.x, o.y, s); } }
        else foreach (var k in Shown) k.Fit(l, u, W, H, k.d.h, k.d.v);
    }
    void Fit(float x, float y, float w, float h, int ha, int va)
    {
        x += At(d.pad, 0); y += At(d.pad, 1); w = Mathf.Max(0, w - Slot.x); h = Mathf.Max(0, h - Slot.y); float a = ha == 0 ? w : want.x, b = va == 0 ? h : want.y; bool cut = parent != null && parent.d.type == "Overlay"; if (!cut) { a = Mathf.Min(a, Mathf.Max(w, 0)); if (label) a = Mathf.Max(a, want.x); b = Mathf.Min(b, Mathf.Max(h, 0)); if (label) b = Mathf.Max(b, want.y); }
        Place(x + (ha == 2 ? (w - a) / 2 : ha == 3 ? w - a : 0), y + (va == 2 ? (h - b) / 2 : va == 3 ? h - b : 0), a, b);
    }
    public void Paint()
    {
        if (label) { label.text = d.upper ? (text ?? "").ToUpperInvariant() : text ?? ""; label.color = Fade(color); return; }
        if (d.type == "CheckBox") { var r = mark.rectTransform; float a = At(d.bsize, 0, 16), b = At(d.bsize, 1, 16); r.pivot = new Vector2(0, 1); r.sizeDelta = new Vector2(a, b); r.anchoredPosition = new Vector2(0, -(size.y - b) / 2); mark.texture = book.Pic(on ? d.dpic : d.bpic); mark.color = Fade(C(on ? d.dtint : d.btint)); return; }
        if (d.type == "ProgressBar") { back.texture = null; back.color = Fade(C(d.btint)); var r = mark.rectTransform; r.pivot = new Vector2(0, 1); r.sizeDelta = new Vector2(size.x * Mathf.Clamp01(value), size.y); r.anchoredPosition = Vector2.zero; mark.color = Fade(C(d.color)); return; }
        if (d.type == "Slider") { back.texture = null; back.color = Color.clear; Bar(); return; }
        if (!back) return; string p = picture; var c = tint; bool none = d.bnone; if (IsButton && hot) { p = d.dpic; c = C(d.dtint); none = d.dnone; }
        back.texture = book.Pic(p); back.enabled = !none && c.a > 0; back.color = Fade(c);
    }
    Color Fade(Color c) { c.a *= d.op; if (dim) c.a *= .35f; return c; }
    RawImage bar; void Bar()
    {
        if (!bar) { bar = Extra("Bar"); bar.transform.SetAsFirstSibling(); } float k = Mathf.InverseLerp(d.min, d.max, value), a = At(d.dsize, 0, 16), b = At(d.dsize, 1, 16), th = Mathf.Max(2, d.thick); var r = bar.rectTransform; r.pivot = new Vector2(0, 1); r.sizeDelta = new Vector2(size.x, th); r.anchoredPosition = new Vector2(0, -(size.y - th) / 2); bar.color = Fade(tint);
        r = mark.rectTransform; r.pivot = new Vector2(0, 1); r.sizeDelta = new Vector2(a, b); r.anchoredPosition = new Vector2(k * (size.x - a), -(size.y - b) / 2); mark.texture = book.Pic(d.dpic); mark.color = Fade(C(d.dtint));
    }
    /// The topmost thing that can be pressed at a point (in world space, on the screen's surface).
    public KioskPart Hit(Vector3 world, bool scrollers = false)
    {
        if (show != 0 || !t || !t.gameObject.activeInHierarchy) return null; var q = t.InverseTransformPoint(world); bool inside = t.rect.Contains(q); if (d.type == "ScrollBox" && !inside) return null;
        for (int i = kids.Count - 1; i >= 0; i--) { if (d.type == "WidgetSwitcher" && i != active) continue; var h = kids[i].Hit(world, scrollers); if (h != null) return h; }
        return inside && (scrollers ? d.type == "ScrollBox" && content > size.y : Pressable) ? this : null;
    }
    public float Along(Vector3 world) { var q = t.InverseTransformPoint(world); return Mathf.Clamp01((q.x - t.rect.xMin) / Mathf.Max(1, t.rect.width)); }
}
