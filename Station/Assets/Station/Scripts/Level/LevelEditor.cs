using System; using System.Collections.Generic; using System.Linq; using UnityEngine; using UnityEngine.InputSystem; using IN = SpectatorInput;
/// Flying in the editor: hold the right mouse button to look and move. Let go and the same keys pick tools.
public class EditorCam : SpectatorCamera
{
    public float speed = 800; Vector3 euler; Quaternion basis = Quaternion.identity; public override void Gui(SpectatorPanel g) { }
    public void Put(Vector3 p, Vector3 look, Vector3 up) { basis = Quaternion.FromToRotation(UE.Z, up); position = p; euler = UE.Euler(Quaternion.Inverse(basis) * UE.FromXZ(look - p, up)); euler.x = 0; rotation = basis * UE.Turn(euler); fieldOfView = 90; positionSmoothing = .04f; rotationSmoothing = .02f; Snap(); }
    public Vector3 Up => basis * UE.Z;
    /// Down is where it is for the players there: fly into another district and the picture turns with it.
    void Level_(float dt) { var up = UE.Dir(LevelEditor.UpAt(UE.ToUnity(position), UE.Dir(Up))); if (Vector3.Angle(Up, up) < .01f) return; basis = (Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(Up, up), 200 * dt) * basis).normalized; rotation = basis * UE.Turn(euler); }
    public override void Tick(float dt)
    {
        Level_(dt); if (!IN.Button(1)) return; if (IN.Wheel != 0) speed = Mathf.Clamp(speed * (IN.Wheel > 0 ? 1.25f : .8f), 50, 25000); var m = IN.Mouse_; euler.z += m.x * 3.6f; euler.y = Mathf.Clamp(euler.y + m.y * 3.6f, -89.9f, 89.9f); rotation = basis * UE.Turn(euler);
        var v = Vector3.zero; if (IN.Key(Key.W)) v += Forward; if (IN.Key(Key.S)) v -= Forward; if (IN.Key(Key.D)) v += Right; if (IN.Key(Key.A)) v -= Right; if (IN.Key(Key.E)) v += basis * UE.Z; if (IN.Key(Key.Q)) v -= basis * UE.Z; position += v * speed * (IN.Key(Key.LeftShift) ? 3 : 1) * dt;
    }
}
/// Building levels with the game's parts. The parts, icons, colours, keys and file layout are the game's; its editor window was not in the files, so the panels here are our own (EditorUi).
/// What you build is on the station at once and stays there: it is saved by itself and shown to everybody (LevelNet), headsets included.
[DefaultExecutionOrder(90)] public class LevelEditor : MonoBehaviour
{
    public static LevelEditor I; public LevelHost host; public Spectator eyes; public bool On { get; private set; } public LevelData level = new LevelData(); public bool Changed { get; private set; } public readonly List<LevelObject> picked = new List<LevelObject>(); public enum Tool { Move, Rotate, Scale } public Tool tool; public bool local; public float grid = .5f, angle = 15, step = .25f;
    readonly EditorCam cam = new EditorCam { id = "anotheraxiom.leveleditor" }; EditorUi ui; public EditorUi Ui => ui; bool panels = true; float shareAt; LevelData kept; string folder = "Boosts", search = "", note = ""; string[] names = new string[0]; bool wasOn, wasPanels; SpectatorCamera before; readonly List<string> undo = new List<string>(), redo = new List<string>(); LevelObject hand; string handLook; float handTurn; string[] folders;
    int axis = -1; bool dragging; float from; Vector2 dragMouse; readonly List<(Vector3 p, Quaternion q, Vector3 s)> held = new List<(Vector3, Quaternion, Vector3)>(); Vector3 pivot; Quaternion frame; float moved; string beforeDrag; Material line;
    static readonly Color[] tint = { new Color(1, .15f, .15f), new Color(.2f, 1, .2f), new Color(.25f, .45f, 1), Color.white }; static readonly Color hot = new Color(1, .9f, .1f);
    void Awake() => I = this;

    /// Which way is up for somebody standing there. Close to the middle of the ring there is no telling: then it stays as it is.
    public static Vector3 UpAt(Vector3 at, Vector3 now) { var g = StationGame.I && StationGame.I.player ? StationGame.I.player.ringGravity : null; if (!g || new Vector2(at.x, at.y).magnitude < 15) return now; var u = g.Up(at, out _); return u == Vector3.zero ? now : u; }
    /// How a part stands when it stands straight there: on the plot as the plot is, in the other districts turned round the ring to their ground.
    public Quaternion Straight(Vector3 at) => Quaternion.AngleAxis(Vector3.SignedAngle(host.plot.up, UpAt(at, host.plot.up), Vector3.forward), Vector3.forward) * host.plot.rotation;
    // ---- in and out
    void Update()
    {
        var k = Keyboard.current; if (k == null) return; if (!On) { if (k.lKey.wasPressedThisFrame && !eyes.Panel.Typing && host.loader.Ready && (!GameFlow.I || !GameFlow.I.Busy && GameFlow.I.At == "Orion")) Enter(); return; } if (leave) { leave = false; Leave(); return; } if (Changed && !dragging && Time.unscaledTime >= shareAt && ui.Typing == null) Save(); if (ui.Typing != null) return; bool ctrl = k.leftCtrlKey.isPressed || k.rightCtrlKey.isPressed;
        if (k.lKey.wasPressedThisFrame) { Leave(); return; } if (k.escapeKey.wasPressedThisFrame) { if (hand) Drop(); else picked.Clear(); } if (k.f2Key.wasPressedThisFrame) { panels = !panels; }
        if (IN.Button(1) || dragging) return; if (ctrl) { if (k.zKey.wasPressedThisFrame) Undo(); else if (k.yKey.wasPressedThisFrame) Redo(); else if (k.dKey.wasPressedThisFrame) Copy(); else if (k.sKey.wasPressedThisFrame) Save(); return; }
        if (k.wKey.wasPressedThisFrame) tool = Tool.Move; if (k.eKey.wasPressedThisFrame) tool = Tool.Rotate; if (k.rKey.wasPressedThisFrame) { if (hand) handTurn += angle > 0 ? angle * (angle < 45 ? 45 / angle : 1) : 45; else tool = Tool.Scale; } if (k.cKey.wasPressedThisFrame || k.deleteKey.wasPressedThisFrame) Delete();
    }
    public void Enter()
    {
        if (On) return; wasOn = eyes.On; if (!wasOn) eyes.Enter(); if (!eyes.On) return; On = true; before = eyes.Active; wasPanels = eyes.showPanels; if (ui == null) { var b = KioskBook.I; ui = new EditorUi(b.bold, b.medium, eyes.iconFont); folders = host.parts.All.Select(q => q.folder).Distinct().OrderBy(q => Array.IndexOf(first, q) is var at && at >= 0 ? at - 100 : q.StartsWith("Legacy") ? 1 : 0).ThenBy(q => q, StringComparer.Ordinal).ToArray(); } panels = true; ui.Listen(true); shareAt = 0;
        eyes.Begin(cam, new SpectatorPanel.Window[0], Draw_); var up = UE.Dir(host.plot.up); var mid = UE.FromUnity(host.plot.position); cam.Put(mid + up * 1300 + UE.Dir(host.plot.forward) * -2600, mid + up * 100, up); names = LevelHost.Names(); picked.Clear(); undo.Clear(); redo.Clear(); Changed = false; note = ""; kept = host.Now == null ? null : JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(host.Now)); if (host.Now != null) { level = host.Now; if (level.name == "") level.name = Fresh_(); } else NewLevel(); title = level.name; if (!LevelNet.MayBuild) note = "Only admins can change this station";
    }
    public void Leave() { if (!On) return; Drop(); picked.Clear(); On = false; dragging = false; ui.Listen(false); if (Changed) Save(); if (!LevelNet.MayBuild) host.Sync(kept ?? new LevelData()); host.SolidSoon(.05f); eyes.End(before, wasPanels); if (!wasOn && !Spectator.Client) eyes.Leave(); }

    // ---- the level
    string Fresh_() { int n = 1; var have = LevelHost.Names(); while (have.Contains("Level " + n)) n++; return "Level " + n; } string title = "";
    public void NewLevel() { level = new LevelData { name = Fresh_() }; title = level.name; undo.Clear(); redo.Clear(); picked.Clear(); Changed = false; host.Show(level); note = ""; }
    public bool Open(string n) { var d = LevelHost.Read(n); if (d == null) { note = "Could not open " + n; return false; } level = d; level.name = title = n; undo.Clear(); redo.Clear(); picked.Clear(); host.Show(level); note = ""; Changed = true; /* it is the one on the station from now on */ return true; }
    /// Somebody else changed it while you are building.
    public void Took(LevelData d) { Drop(); dragging = false; if (d.name != "") title = d.name; else d.name = title; level = d; host.Sync(d); picked.RemoveAll(o => !o); undo.Clear(); redo.Clear(); Changed = false; kept = d; names = LevelHost.Names(); }
    public void Rename(string to) { to = LevelHost.Clean(to); if (to == "" || to.ToLower() == "active" || to == level.name) { title = level.name; return; } if (LevelHost.Names().Any(q => q.Equals(to, StringComparison.OrdinalIgnoreCase) && !q.Equals(level.name, StringComparison.OrdinalIgnoreCase))) { title = level.name; note = "There already is a " + to; return; } try { LevelHost.Move(level.name, to); } catch (System.IO.IOException) { } level.name = title = to; Changed = true; shareAt = 0; }
    /// Keeps it and shows it to everybody. Happens by itself after every change.
    public void Save()
    {
        Collect(); level.name = LevelHost.Clean(level.name); if (level.name == "" || level.name.ToLower() == "active") level.name = "Level"; if (!LevelNet.MayBuild) { note = "Only admins can change this station"; Changed = false; return; }
        try { if (!StationNet.In || !StationAdmin.Station) { if (level.prefabs.Count > 0 || names.Contains(level.name)) { LevelHost.Write(level); LevelHost.Active = level.name; } else LevelHost.Active = ""; } /* else the dashboard writes it down */ Changed = false; note = ""; } catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException) { note = "Not saved: " + e.Message; shareAt = Time.unscaledTime + 5; return; }
        host.Is(level); host.SolidSoon(.05f); shareAt = Time.unscaledTime + LevelNet.Share(level); names = LevelHost.Names();
    }
    void Collect() { level.prefabs = host.Objects.Where(o => o && o != hand).Select(o => o.data).ToList(); } string State() { Collect(); return JsonUtility.ToJson(level); }
    void Mark(string state = null) { undo.Add(state ?? State()); if (undo.Count > 60) undo.RemoveAt(0); redo.Clear(); Changed = true; }
    void Back(List<string> a, List<string> b) { if (a.Count == 0) return; Drop(); b.Add(State()); var keep = picked.Where(o => o).Select(o => o.data.idx).ToList(); var n = level.name; level = JsonUtility.FromJson<LevelData>(a[a.Count - 1]); level.name = n; a.RemoveAt(a.Count - 1); host.Show(level); picked.Clear(); picked.AddRange(host.Objects.Where(o => keep.Contains(o.data.idx))); Changed = true; }
    public void Undo() => Back(undo, redo); public void Redo() => Back(redo, undo);
    public void Delete() { if (picked.Count == 0) return; Mark(); foreach (var o in picked) host.Remove(o); picked.Clear(); }
    public void Copy() { if (picked.Count == 0) return; Mark(); var made = new List<LevelObject>(); foreach (var o in picked) { var d = JsonUtility.FromJson<LevelData.Prefab>(JsonUtility.ToJson(o.data)); d.idx = Guid.NewGuid().ToString("N").Substring(0, 12); var c = host.Add(d); if (c) made.Add(c); } picked.Clear(); picked.AddRange(made); }
    /// Takes a part in the hand; the next click puts it down.
    public void Take(LevelParts.Part p, string look = null) { Drop(); picked.Clear(); handLook = look; hand = host.Add(host.New(p, look, Ahead(), Straight(Ahead())), true); if (!hand) { note = "That piece could not be loaded"; return; } if (!hand.kit) { hand.GetComponent<Collider>().enabled = false; hand.GetComponent<StationPiece>().solid = false; } handTurn = 0; }
    void Drop() { if (hand) host.Remove(hand); hand = null; }
    public LevelObject PutDown(LevelParts.Part p, Vector3 at, Quaternion turn, string look = null) { Mark(); var o = host.Add(host.New(p, look, at, turn)); return o; }
    Vector3 Ahead() => eyes.Eye.transform.position + eyes.Eye.transform.forward * 8;

    // ---- the mouse
    float Snap(float v, float s) => s > 0 ? Mathf.Round(v / s) * s : v;
    Ray Mouse_ => eyes.Eye.ScreenPointToRay(test ?? (Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(Screen.width, Screen.height) / 2)); [NonSerialized] public Vector2? test;
    bool Surface(Ray r, out Vector3 at, out Vector3 up) { at = r.origin + r.direction * 12; up = host.plot.up; float far = 400; bool hit = false; if (Physics.Raycast(r, out var h, far, 1 << DriftBall.Layer) && h.collider.GetComponentInParent<LevelObject>()) { at = h.point; up = h.normal; far = h.distance; hit = true; } var a = UE.FromUnity(r.origin); if (eyes.Cast(a, a + UE.Dir(r.direction) * far * 100, out var s, out var n)) { at = UE.ToUnity(s); up = UE.Dir(n); hit = true; } return hit; }
    void LateUpdate()
    {
        if (!On) return; picked.RemoveAll(o => !o); bool free = !IN.mouseTaken && !IN.Button(1);
        if (hand)
        {
            Surface(Mouse_, out var at, out _); var stand = Straight(at); var p = Quaternion.Inverse(stand) * (at - host.plot.position); p = new Vector3(Snap(p.x, grid), grid > 0 ? Snap(p.y, Mathf.Min(grid, .25f)) : p.y, Snap(p.z, grid)); hand.transform.SetPositionAndRotation(host.plot.position + stand * p, stand * Quaternion.Euler(0, handTurn, 0)); hand.Show(free);
            if (free && IN.ButtonDown(0)) { var o = PutDown(hand.part, hand.transform.position, hand.transform.rotation, hand.data.variant); if (!IN.Key(Key.LeftShift)) { Drop(); picked.Clear(); picked.Add(o); } }
            return;
        }
        if (dragging) { if (!IN.Button(0) && test == null) End_(); else Drag(); return; }
        if (free && IN.ButtonDown(0)) { if (axis >= 0 && picked.Count > 0) { Begin_(); return; } bool add = IN.Key(Key.LeftShift) || IN.Key(Key.LeftCtrl); var o = Under(Mouse_); if (!add) picked.Clear(); if (o) { if (add && picked.Contains(o)) picked.Remove(o); else if (!picked.Contains(o)) picked.Add(o); } }
    }
    public LevelObject Under(Ray r)
    {
        LevelObject best = null; float far = 500; if (Physics.Raycast(r, out var h, 500, 1 << DriftBall.Layer)) { best = h.collider.GetComponentInParent<LevelObject>(); far = h.distance; }
        foreach (var o in host.Objects) { if (!o || !o.kit || o == hand || o == best) continue; foreach (var m in o.kit.GetComponentsInChildren<MeshRenderer>()) { if (!m.enabled || o.kit.match && m.bounds.size.magnitude > 40) continue; /* not the hull of an arena: you would pick it from everywhere inside */ var l = new Ray(m.transform.InverseTransformPoint(r.origin), m.transform.InverseTransformDirection(r.direction)); var b = m.localBounds; if (!b.IntersectRay(l, out _)) continue; float d = Vector3.Dot(m.bounds.center - r.origin, r.direction); if (d > .1f && d < far) { far = d; best = o; } } }
        return best;
    }
    static Vector3 Axis(int i) => i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;
    /// How far along an axis the mouse points.
    static float Along(Ray r, Vector3 o, Vector3 d) { var w = o - r.origin; float b = Vector3.Dot(d, r.direction), k = 1 - b * b; return k < 1e-4f ? 0 : (b * Vector3.Dot(r.direction, w) - Vector3.Dot(d, w)) / k; }
    float Dial(Vector2 m) { var c = eyes.Eye.WorldToScreenPoint(pivot); return Mathf.Atan2(m.y - c.y, m.x - c.x) * Mathf.Rad2Deg; } Vector2 At => test ?? Mouse.current.position.ReadValue();
    public void Grab(int a) { axis = a; Begin_(); }
    void Begin_() { beforeDrag = State(); dragging = true; moved = 0; Frame(); held.Clear(); foreach (var o in picked) held.Add((o.transform.position, o.transform.rotation, o.transform.localScale)); dragMouse = At; from = tool == Tool.Rotate ? Dial(dragMouse) : axis == 3 ? 0 : Along(Mouse_, pivot, frame * Axis(axis)); }
    void Frame() { var o = picked[picked.Count - 1]; pivot = o.transform.position; frame = local || tool == Tool.Scale ? o.transform.rotation : Straight(pivot); }
    void Drag()
    {
        var a = axis < 3 ? frame * Axis(axis) : Vector3.zero; if (tool == Tool.Move) { moved = Snap(Along(Mouse_, pivot, a) - from, grid); for (int i = 0; i < picked.Count; i++) picked[i].transform.position = held[i].p + a * moved; }
        else if (tool == Tool.Rotate) { float d = Mathf.DeltaAngle(from, Dial(At)); from += d; moved += d * (Vector3.Dot(a, eyes.Eye.transform.forward) > 0 ? 1 : -1); var q = Quaternion.AngleAxis(Snap(moved, angle), a); for (int i = 0; i < picked.Count; i++) { picked[i].transform.position = pivot + q * (held[i].p - pivot); picked[i].transform.rotation = q * held[i].q; } }
        else { float size = Size(pivot), t = axis == 3 ? (At.x - dragMouse.x) / 150 : (Along(Mouse_, pivot, a) - from) / size; for (int i = 0; i < picked.Count; i++) { var s = held[i].s; for (int k = 0; k < 3; k++) if (axis == 3 || axis == k) s[k] = Mathf.Max(.05f, Snap(held[i].s[k] * (1 + t), step)); picked[i].transform.localScale = s; } }
    }
    public void End_() { dragging = false; bool any = false; for (int i = 0; i < picked.Count && i < held.Count; i++) { var t = picked[i].transform; if (t.position != held[i].p || t.rotation != held[i].q || t.localScale != held[i].s) any = true; host.Note(picked[i], any); } if (any) Mark(beforeDrag); axis = -1; }

    // ---- the handles, drawn over the picture
    float Size(Vector3 p) => Mathf.Max(.2f, Vector3.Dot(p - eyes.Eye.transform.position, eyes.Eye.transform.forward) * .16f); bool Flat(Vector3 w, out Vector2 s) { var p = eyes.Eye.WorldToScreenPoint(w); s = new Vector2(p.x, Screen.height - p.y); return p.z > .05f; }
    static float Away(Vector2 p, Vector2 a, Vector2 b) { var d = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(1e-4f, d.sqrMagnitude)); return (a + d * t - p).magnitude; }
    void Stroke(Vector2 a, Vector2 b, Color c, float w) { var d = b - a; if (d.sqrMagnitude < .01f) return; var m = GUI.matrix; GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a); GUI.DrawTexture(new Rect(a.x, a.y - w / 2, d.magnitude, w), Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0, c, 0, 0); GUI.matrix = m; }
    void Draw_() { Gizmos_(); ui.Begin(); if (panels) Panels(); else Hint("F2 shows the panels again"); ui.End(); }
    void Gizmos_()
    {
        if (!eyes.Eye) return; foreach (var o in picked) if (o) Bounds_(o); if (picked.Count == 0 || hand || !picked[picked.Count - 1]) { if (!dragging) axis = -1; return; } if (!dragging) Frame(); else if (tool != Tool.Scale) pivot = tool == Tool.Move ? picked[picked.Count - 1].transform.position : pivot; var q = dragging && tool == Tool.Rotate ? frame : local || tool == Tool.Scale ? picked[picked.Count - 1].transform.rotation : Straight(picked[picked.Count - 1].transform.position); var here = dragging && tool == Tool.Move ? picked[picked.Count - 1].transform.position : pivot; float size = Size(here); var m = At; m.y = Screen.height - m.y; float best = 9; int over = -1; if (!Flat(here, out var c)) return;
        for (int i = 0; i < 3; i++)
        {
            var a = q * Axis(i); var col = dragging ? axis == i ? hot : tint[i] * new Color(1, 1, 1, .4f) : axis == i ? hot : tint[i];
            if (tool == Tool.Rotate) { var u = q * Axis((i + 1) % 3) * size; var v = q * Axis((i + 2) % 3) * size; Vector2 p0 = default; bool ok0 = false; for (int k = 0; k <= 40; k++) { float t = k * Mathf.PI / 20; bool ok = Flat(here + u * Mathf.Cos(t) + v * Mathf.Sin(t), out var p1); if (k > 0 && ok && ok0) { Stroke(p0, p1, col, 3); float w = Away(m, p0, p1); if (w < best) { best = w; over = i; } } p0 = p1; ok0 = ok; } }
            else if (Flat(here + a * size, out var e)) { Stroke(c, e, col, 4); if (tool == Tool.Move) for (int k = 0; k < 7; k++) { var d = (e - c).normalized; var n = new Vector2(-d.y, d.x); Stroke(e + d * k * 2 - n * (7 - k), e + d * k * 2 + n * (7 - k), col, 2.4f); } else GUI.DrawTexture(new Rect(e.x - 7, e.y - 7, 14, 14), Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0, col, 0, 0); float w = Away(m, c + (e - c) * .2f, e); if (w < best) { best = w; over = i; } }
        }
        if (tool == Tool.Scale) { if ((m - c).magnitude < 12) over = 3; GUI.DrawTexture(new Rect(c.x - 8, c.y - 8, 16, 16), Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0, axis == 3 ? hot : tint[3], 0, 0); } if (!dragging) axis = IN.mouseTaken ? -1 : over;
    }
    void Bounds_(LevelObject o) { var b = o.Box; var v = new Vector2[8]; var ok = new bool[8]; for (int i = 0; i < 8; i++) ok[i] = Flat(o.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))), out v[i]); for (int i = 0; i < 8; i++) for (int k = 1; k < 8; k <<= 1) if ((i & k) == 0 && ok[i] && ok[i | k]) Stroke(v[i], v[i | k], new Color(1, .9f, .1f, .8f), 1.5f); }

    // ---- the panels
    const float M = 16, Bar_ = 60; string shown = ""; List<LevelParts.Part> found = new List<LevelParts.Part>();
    void Panels() { Top_(); Parts_(new Rect(M, M + Bar_ + 12, 372, ui.H - M * 2 - Bar_ - 12 - 46)); float x = ui.W - M - 340; float tall = ui.H - M * 2 - Bar_ - 12 - 46, sel = picked.Count > 0 && picked[picked.Count - 1] ? 452 : 0; if (sel > 0) Picked_(new Rect(x, M + Bar_ + 12, 340, sel)); Level_(new Rect(x, M + Bar_ + 12 + (sel > 0 ? sel + 12 : 0), 340, tall - (sel > 0 ? sel + 12 : 0))); Hint(hand ? "Click: put it down     Shift + click: put down more     R: turn     Esc: stop" : "Hold right mouse: look around and fly with W A S D, E up, Q down     Click a part to pick it     Ctrl + D: copy     C: delete     F2: hide panels     L: done"); }
    void Hint(string s) { float w = ui.Wide(s, 15) + 40; var r = new Rect((ui.W - w) / 2, ui.H - M - 34, w, 34); ui.Panel(r, 17); ui.Text(r, s, 15, EditorUi.Dim, false, TextAnchor.MiddleCenter); }
    void Head(Rect r, string s, string right = "") { ui.Text(new Rect(r.x + 18, r.y + 8, 200, 32), s, 19, EditorUi.White, true); if (right != "") ui.Text(new Rect(r.x, r.y + 8, r.width - 18, 32), right, 14, EditorUi.Dim, false, TextAnchor.MiddleRight); }
    void Top_()
    {
        var r = new Rect(M, M, ui.W - M * 2, Bar_); ui.Panel(r); ui.Text(new Rect(r.x + 20, r.y, 200, Bar_), "LEVEL EDITOR", 23, EditorUi.White, true); float x = r.x + 20 + ui.Wide("LEVEL EDITOR", 23, true) + 28;
        bool Tool_(string n, string pic, string key, bool on) { float w = ui.Wide(n, 15) + 56; var b = new Rect(x, r.y + 11, w, 38); x += w + 8; bool c = ui.Button(b, n, pic, on); ui.Tip(b, n + "\nKey: " + key); return c; } if (Tool_("Move", "\uf0b2", "W", tool == Tool.Move)) tool = Tool.Move; if (Tool_("Rotate", "\uf2f1", "E", tool == Tool.Rotate)) tool = Tool.Rotate; if (Tool_("Scale", "\uf065", "R", tool == Tool.Scale)) tool = Tool.Scale;
        x += 10; EditorUi.Fill(new Rect(x, r.y + 14, 1, 32), EditorUi.Edge); x += 18; float Pick(string label, float[] of, float now, string unit) { ui.Text(new Rect(x, r.y, 60, Bar_), label, 15, EditorUi.Dim); x += ui.Wide(label, 15) + 12; foreach (var v in of) { var t = v == 0 ? "Off" : v.ToString(System.Globalization.CultureInfo.InvariantCulture) + unit; float w = ui.Wide(t, 14) + 20; if (ui.Button(new Rect(x, r.y + 14, w, 32), t, null, v == now, null, 14)) now = v; x += w + 4; } return now; }
        if (tool == Tool.Move) grid = Pick("Snap", grids, grid, " m"); else if (tool == Tool.Rotate) angle = Pick("Snap", angles, angle, "\u00b0"); else step = Pick("Snap", steps, step, "x");
        x += 10; { var b = new Rect(x, r.y + 14, 128, 32); if (tool != Tool.Scale && ui.Button(b, local ? "Its own way" : "Straight", local ? "\uf1b2" : "\uf0ac", local, null, 14)) local = !local; ui.Tip(b, "Which way the arrows point\nStraight: along the plot. Its own way: the way the part is turned"); }
        x = r.xMax - 14 - 38; if (ui.Button(new Rect(x, r.y + 11, 38, 38), "", "\uf00d", false, EditorUi.Red)) { leave = true; } ui.Tip(new Rect(x, r.y + 11, 38, 38), "Done\nKey: L. What you built stays"); x -= 46; if (ui.Button(new Rect(x, r.y + 11, 38, 38), "", "\uf01e", false, null, 15, redo.Count > 0)) Redo(); ui.Tip(new Rect(x, r.y + 11, 38, 38), "Redo\nCtrl + Y"); x -= 46; if (ui.Button(new Rect(x, r.y + 11, 38, 38), "", "\uf0e2", false, null, 15, undo.Count > 0)) Undo(); ui.Tip(new Rect(x, r.y + 11, 38, 38), "Undo\nCtrl + Z");
        var say = note != "" ? note : Changed ? "Saving..." : !StationNet.In ? "Saved" : "Saved, everyone here sees it"; var ink = note != "" ? EditorUi.Red : Changed ? EditorUi.Dim : EditorUi.Green; float q = ui.Wide(say, 14); if (x - q - 24 > 0) ui.Text(new Rect(x - q - 20, r.y, q, Bar_), say, 14, ink);
    }
    bool leave; string Nice(string f) { int i = f.LastIndexOf('/'); var n = i < 0 ? f : f.Substring(i + 1); return n == "BasicShapes" ? "Basic shapes" : n == "SkatePark" ? "Skate park" : n == "SlotBoundaries" ? "Slot boundaries" : f == "Legacy" ? "Older parts" : f.StartsWith("Legacy/") ? n + " (older)" : n; }
    static bool Name_(string n, string[] want) { foreach (var w in want) if (n.IndexOf(w, StringComparison.OrdinalIgnoreCase) < 0) return false; return true; }
    void Parts_(Rect r)
    {
        ui.Panel(r); var ask = folder + "\n" + search; if (ask != shown) { shown = ask; var want = search.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); found = host.parts.All.Where(p => want.Length > 0 ? Name_(p.Title, want) || Name_(p.folder, want) : p.folder == folder).ToList(); ui.Top("parts"); } Head(r, "PARTS", found.Count + (search.Trim() != "" ? " found" : "")); search = ui.Input("search", new Rect(r.x + 14, r.y + 48, r.width - 28, 40), search, "Search all parts", "\uf002");
        var c = new Rect(r.x + 14, r.y + 96, r.width - 28, 40); if (ui.Button(c, "", null, false)) { var at = new Rect(c.x, c.yMax + 4, c.width, Mathf.Min(560, folders.Length * 34 + 12)); ui.Popup("folders", at, () => { float s = ui.Scroll("folders", new Rect(at.x + 6, at.y + 6, at.width - 12, at.height - 12), folders.Length * 34); for (int i = 0; i < folders.Length; i++) { var f = folders[i]; var b = new Rect(at.x + 6, at.y + 6 + i * 34 - s, at.width - 22, 32); if (!ui.Seen(b)) continue; bool on = f == folder; if (on || ui.Hot(b)) EditorUi.Fill(b, on ? EditorUi.Purple : EditorUi.CardHot, 7); ui.Text(new Rect(b.x + 12, b.y, 10, b.height), Nice(f), 15, EditorUi.White); ui.Text(new Rect(b.x, b.y, b.width - 12, b.height), host.parts.All.Count(p => p.folder == f) + "", 14, EditorUi.Dim, false, TextAnchor.MiddleRight); if (ui.Click(b)) { folder = f; search = ""; ui.Shut(); } } ui.EndScroll(); }); }
        ui.Text(new Rect(c.x + 14, c.y, 20, c.height), "\uf07b", 15, EditorUi.Cyan); ui.Text(new Rect(c.x + 42, c.y, 10, c.height), search.Trim() != "" ? "All folders" : Nice(folder), 16, EditorUi.White); ui.Text(new Rect(c.x, c.y, c.width - 14, c.height), "\uf0d7", 15, EditorUi.Dim, false, TextAnchor.MiddleRight);
        const float cw = 111, ch = 134; var box = new Rect(r.x + 14, r.y + 148, r.width - 22, r.height - 160); float y = ui.Scroll("parts", box, (found.Count + 2) / 3 * ch); for (int i = 0; i < found.Count; i++)
        {
            var p = found[i]; var b = new Rect(box.x + i % 3 * (cw + 4), box.y + i / 3 * ch - y, cw, ch - 6); if (!ui.Seen(b)) continue; bool on = hand && hand.part == p, h = ui.Hot(b); EditorUi.Fill(b, on ? new Color(.616f, .3f, 1, .45f) : h ? EditorUi.CardHot : EditorUi.Card, 9); if (on || h) EditorUi.Line(b, on ? EditorUi.Purple : EditorUi.Cyan, 9, 1.5f); var pic = new Rect(b.x + 11, b.y + 5, cw - 22, cw - 22); Icon(pic, p);
            ui.Text(new Rect(b.x + 4, b.yMax - 28, cw - 8, 22), ui.Fit(p.Title, 13, cw - 12), 13, h || on ? EditorUi.White : EditorUi.Dim, false, TextAnchor.MiddleCenter); ui.Tip(b, p.Title + $"\n{p.half.x * 2:0.#} x {p.half.z * 2:0.#} x {p.half.y * 2:0.#} m" + (p.looks.Length > 1 ? $", {p.looks.Length} colours" : "")); if (ui.Click(b)) Take(p);
        }
        if (found.Count == 0) ui.Text(new Rect(box.x, box.y + 20, box.width, 30), "Nothing found", 16, EditorUi.Dim, false, TextAnchor.MiddleCenter); ui.EndScroll();
    }
    bool files; void Level_(Rect r)
    {
        ui.Panel(r); int n = 0; foreach (var o in host.Objects) if (o && o != hand) n++; Head(r, "LEVEL", n == 1 ? "1 part" : n + " parts"); title = ui.Input("title", new Rect(r.x + 14, r.y + 48, r.width - 28, 40), title, "Name"); if (ui.Done == "title") { ui.Done = null; Rename(title); }
        float w = (r.width - 36) / 2; if (ui.Button(new Rect(r.x + 14, r.y + 98, w, 34), "In this level", null, !files, null, 14)) files = false; if (ui.Button(new Rect(r.x + 22 + w, r.y + 98, w, 34), "Saved levels", null, files, null, 14)) { files = true; names = LevelHost.Names(); }
        var box = new Rect(r.x + 14, r.y + 142, r.width - 22, r.height - 156); if (files) { if (ui.Button(new Rect(box.x, box.y, r.width - 28, 36), "New level", "\uf067", false, EditorUi.Cyan)) { if (Changed) Save(); NewLevel(); Changed = true; } box.yMin += 44; }
        const float t = 34; int count = files ? names.Length : n; float y = ui.Scroll(files ? "files" : "objects", box, count * t); int k = 0; if (files) foreach (var f in names) { var b = new Rect(box.x, box.y + k++ * t - y, r.width - 40, t - 3); if (!ui.Seen(b)) continue; bool on = f == level.name; if (on || ui.Hot(b)) EditorUi.Fill(b, on ? new Color(.616f, .3f, 1, .4f) : EditorUi.CardHot, 7); ui.Text(new Rect(b.x + 12, b.y, 10, b.height), ui.Fit(f, 15, b.width - 110), 15, EditorUi.White); if (on) ui.Text(new Rect(b.x, b.y, b.width - 12, b.height), "On the station", 13, EditorUi.Cyan, false, TextAnchor.MiddleRight); if (ui.Click(b) && !on) { if (Changed) Save(); Open(f); break; } }
        else foreach (var o in host.Objects) { if (!o || o == hand) continue; var b = new Rect(box.x, box.y + k++ * t - y, r.width - 40, t - 3); if (!ui.Seen(b)) continue; bool on = picked.Contains(o); if (on || ui.Hot(b)) EditorUi.Fill(b, on ? new Color(.616f, .3f, 1, .4f) : EditorUi.CardHot, 7); Icon(new Rect(b.x + 5, b.y + 3, 25, 25), o.part, 15); ui.Text(new Rect(b.x + 38, b.y, 10, b.height), ui.Fit(o.data.name, 15, b.width - 48), 15, EditorUi.White); if (ui.Click(b)) { bool more = Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.leftCtrlKey.isPressed); if (!more) picked.Clear(); if (on && more) picked.Remove(o); else if (!picked.Contains(o)) picked.Add(o); break; } }
        if (count == 0) ui.Text(new Rect(box.x, box.y + 14, box.width, 30), files ? "No saved levels yet" : "Pick a part on the left to start", 15, EditorUi.Dim, false, TextAnchor.MiddleCenter); ui.EndScroll();
    }
    string editing; void Picked_(Rect r)
    {
        var o = picked[picked.Count - 1]; ui.Panel(r); Head(r, picked.Count > 1 ? picked.Count + " PARTS PICKED" : "PICKED"); Icon(new Rect(r.x + 14, r.y + 48, 60, 60), o.part); var was = o.data.name; o.data.name = ui.Input("name", new Rect(r.x + 82, r.y + 58, r.width - 96, 40), o.data.name, "Name", null, 15); if (o.data.name != was) Changed = true; if (ui.Done == "name") ui.Done = null;
        float y = r.y + 122; bool busy = false; Vector3 Three(string label, string id, Vector3 v, float by) { ui.Text(new Rect(r.x + 16, y, 70, 34), label, 14, EditorUi.Dim); float w = (r.width - 98 - 12) / 3; for (int i = 0; i < 3; i++) { v[i] = ui.Number(id + i, new Rect(r.x + 84 + i * (w + 6), y, w, 34), v[i], by, tint[i], out bool t); busy |= t; } y += 42; return v; }
        var p = o.data.position.V / 100; var q = new Vector3(o.data.rotation.pitch, o.data.rotation.yaw, o.data.rotation.roll); var s = o.data.scale.V; var p2 = Three("Place", "p", p, grid > 0 ? grid : .05f); var q2 = Three("Turn", "q", q, angle > 0 ? angle : 1); var s2 = Three("Size", "s", s, step > 0 ? step : .05f); for (int i = 0; i < 3; i++) { p2[i] = Mathf.Clamp(p2[i], -1500, 1500); s2[i] = Mathf.Clamp(s2[i], .05f, 100); }
        if (!dragging && (p2 != p || q2 != q || s2 != s)) { if (editing != o.data.idx || !busy) { Mark(); editing = o.data.idx; } o.data.position = new LevelData.Vec(p2 * 100); o.data.rotation = new LevelData.Rot { pitch = q2.x, yaw = q2.y, roll = q2.z }; o.data.scale = new LevelData.Vec(s2); host.Place(o); Changed = true; } if (!busy) editing = null;
        ui.Text(new Rect(r.x + 16, y + 2, 100, 24), "Colour", 14, EditorUi.Dim); y += 28; var box = new Rect(r.x + 14, y, r.width - 22, 104); if (o.part.looks.Length > 1) { const float cw = 58, ch = 32; float at = ui.Scroll("looks", box, (o.part.looks.Length + 4) / 5 * (ch + 4)); for (int i = 0; i < o.part.looks.Length; i++) { var l = o.part.looks[i]; if (ui.Button(new Rect(box.x + i % 5 * (cw + 3), box.y + i / 5 * (ch + 4) - at, cw, ch), l.key.Replace('_', ' '), null, l.key == o.data.variant, null, 13)) { Mark(); foreach (var z in picked) if (z && z.part.looks.Any(x => x.key == l.key)) { z.data.variant = l.key; host.Paint(z); } } } ui.EndScroll(); } else ui.Text(new Rect(box.x + 2, box.y, 100, 30), o.part.fixedSize ? "An arena keeps its own size and colour" : "This part has one colour", 14, new Color(1, 1, 1, .4f));
        float b = r.yMax - 48, bw = (r.width - 44) / 3; if (ui.Button(new Rect(r.x + 14, b, bw, 36), "Copy", "\uf24d", false, null, 14)) Copy(); ui.Tip(new Rect(r.x + 14, b, bw, 36), "Copy\nCtrl + D"); if (ui.Button(new Rect(r.x + 22 + bw, b, bw, 36), "Go to", "\uf05b", false, null, 14)) GoTo(o); if (ui.Button(new Rect(r.x + 30 + bw * 2, b, bw, 36), "Delete", "\uf1f8", false, EditorUi.Red, 14)) Delete(); ui.Tip(new Rect(r.x + 30 + bw * 2, b, bw, 36), "Delete\nC");
    }
    /// Looks at a part from a little above, as far back as it needs.
    public void GoTo(LevelObject o) { var w = o.World; var stand = Straight(w.center); var up = UE.Dir(stand * Vector3.up); float far = 300 + w.extents.magnitude * 170; var c = UE.FromUnity(w.center); cam.Put(c + up * far * .45f - UE.Dir(stand * Vector3.forward) * far * .9f, c, up); }
    static readonly string[] first = { "Boosts", "Arenas", "Traps", "Rails and doors", "Screens" };
    void Icon(Rect r, LevelParts.Part p, int size = 34) { if (p.pic) ui.Picture(r, p.pic, new Rect(0, 0, 1, 1)); else if (p.icon >= 0) ui.Picture(r, host.parts.icons, host.parts.Uv(p)); else ui.Text(r, "\uf1b2", size, EditorUi.Dim, false, TextAnchor.MiddleCenter); }
    static readonly float[] grids = { 0, .1f, .25f, .5f, 1, 2, 4 }, angles = { 0, 5, 15, 22.5f, 45, 90 }, steps = { 0, .1f, .25f, .5f, 1 };
}
