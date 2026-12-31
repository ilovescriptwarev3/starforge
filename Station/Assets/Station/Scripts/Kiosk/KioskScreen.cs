using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.UI;
/// One live screen in the station. It is only built while you are near, as in the game. Press it with a fingertip, or with the left mouse button without a headset.
public class KioskScreen : MonoBehaviour
{
    [Tooltip("Which of the game's menus it shows.")] public string menu; public float w = 800, h = 380; [Tooltip("Metres per pixel.")] public float px = .0012f; [Tooltip("Metres from which it switches on.")] public float see = 8;
    /// The spectator's giant one: the mouse reaches it from far away.
    [System.NonSerialized] public bool far;
    public KioskPart root { get; private set; } KioskPage page; Canvas canvas; float look; bool dirty; readonly bool[] down = new bool[3], armed = new bool[2]; readonly KioskPart[] grab = new KioskPart[3]; readonly float[] from = new float[3];
    public bool Open => root != null; public KioskPage Page => page; public static KioskScreen Make(Transform at, string menu, float w, float h, float px, float see) { var s = new GameObject("Screen").AddComponent<KioskScreen>(); s.transform.SetParent(at, false); s.menu = menu; s.w = w; s.h = h; s.px = px; s.see = see; return s; }
    public void Dirty() => dirty = true; public void ForceOpen() { if (root == null) On(); page?.Tick(); Layout(); }
    void On()
    {
        if (!KioskBook.I) return; var g = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)) { layer = 5, hideFlags = HideFlags.DontSave }; g.transform.SetParent(transform, false); g.transform.localScale = Vector3.one * px; canvas = g.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.sortingOrder = 1; g.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 3; ((RectTransform)g.transform).sizeDelta = new Vector2(w, h);
        root = KioskPart.Make(KioskBook.I, menu == "ARENA" ? "WBP_SettingsAndSafety" : menu, null, g.transform); page = KioskPage.For(this); page?.Fill(); dirty = true;
    }
    void Off() { page?.Gone(); page = null; root = null; if (canvas) { if (Application.isPlaying) Destroy(canvas.gameObject); else DestroyImmediate(canvas.gameObject); } canvas = null; }
    void OnDisable() => Off();
    public void Layout() { dirty = false; if (root == null) return; root.Measure(w); root.Place(0, 0, w, h); }
    void Update()
    {
        var g = StationGame.I; if (!g) return; if ((look -= Time.deltaTime) <= 0) { look = .2f + Random.value * .1f; float d = g.Near(transform.position); if (root == null ? d < see : d > see * 1.15f) { if (root == null) On(); else Off(); } }
        if (root == null) return; page?.Tick(); for (int i = 0; i < 2; i++) Finger(i, g.player); Mouse_(g.player); if (dirty) Layout();
    }
    void Finger(int i, DriftPlayer p)
    {
        if (!p.HandTracked(i)) { Up(i); return; } Touch(i, p.HandPosition(i) + p.HandRotation(i) * Vector3.forward * .09f, p);
    }
    /// A fingertip at a point; going through the screen presses it.
    public void Touch(int i, Vector3 tip, DriftPlayer p)
    {
        var q = transform.InverseTransformPoint(tip); bool over = Mathf.Abs(q.x) < w * px / 2 + .02f && Mathf.Abs(q.y) < h * px / 2 + .02f; var on = transform.TransformPoint(new Vector3(q.x, q.y, 0));
        if (!over || q.z < -.02f || q.z > .12f) { armed[i] = over && q.z < -.02f; Up(i); return; } if (!down[i]) { if (q.z > -.004f) { if (!armed[i]) return; armed[i] = false; StationTouch.Tap(i, Down(i, on) ? 1 : .1f); } } else Drag(i, on);
    }
    void Mouse_(DriftPlayer p)
    {
        var m = Mouse.current; var c = Camera.main; if (!p.Flying && !far || m == null || !c) return; if (!m.leftButton.isPressed) { Up(2); return; } var r = c.ScreenPointToRay(m.position.ReadValue()); if (!new Plane(-transform.forward, transform.position).Raycast(r, out float d) || d > (far ? 100 : 6) || Vector3.Dot(r.direction, transform.forward) < 0) return; var on = r.GetPoint(d); if (m.leftButton.wasPressedThisFrame) Down(2, on); else if (down[2]) Drag(2, on);
    }
    bool Down(int i, Vector3 on) { down[i] = true; if (root == null) return false; var hit = root.Hit(on);
        if (hit != null && hit.pressRow != null) { var box = root.Hit(on, true); grab[i] = box ?? hit; row[i] = hit; from[i] = transform.InverseTransformPoint(on).y / px - (box == null ? 0 : box.scroll); start[i] = box == null ? 0 : box.scroll; return true; }   // rows of a list: you can drag the list, and letting go presses the row
        if (hit != null) { grab[i] = hit; Press(hit, on); return true; } grab[i] = root.Hit(on, true); from[i] = grab[i] == null ? 0 : transform.InverseTransformPoint(on).y / px + -grab[i].scroll * 1; return false; }
    /// What a press does; tests use it too.
    public void Press(KioskPart hit, Vector3 on)
    {
        if (hit.pressRow != null) hit.pressRow(); else if (hit.IsButton) { hit.hot = true; hit.click?.Invoke(); } else if (hit.d.type == "CheckBox") { hit.on = !hit.on; hit.toggled?.Invoke(hit.on); } else if (hit.d.type == "Slider") Slide(hit, on); dirty = true;
    }
    void Slide(KioskPart s, Vector3 on) { s.value = Mathf.Lerp(s.d.min, s.d.max, s.Along(on)); s.slid?.Invoke(s.value); dirty = true; }
    void Drag(int i, Vector3 on) { var g = grab[i]; if (g == null) return; if (g.d.type == "Slider") Slide(g, on); else if (g.d.type == "ScrollBox") { float to = Mathf.Clamp(transform.InverseTransformPoint(on).y / px - from[i], 0, Mathf.Max(0, g.content - g.size.y)); if (Mathf.Abs(to - g.scroll) > .5f) { g.scroll = to; dirty = true; } } }
    readonly KioskPart[] row = new KioskPart[3]; readonly float[] start = new float[3];
    void Up(int i) { if (!down[i]) return; down[i] = false; StationTouch.Tap(i, grab[i] != null ? .2f : .1f); if (row[i] != null) { var r = row[i]; row[i] = null; if (grab[i] == null || Mathf.Abs(grab[i].scroll - start[i]) < 8) Press(r, r.t.position); grab[i] = null; dirty = true; return; } if (grab[i] != null) { grab[i].hot = false; grab[i] = null; dirty = true; } }
    void OnDrawGizmosSelected() { Gizmos.matrix = transform.localToWorldMatrix; Gizmos.color = Color.cyan; Gizmos.DrawWireCube(Vector3.zero, new Vector3(w * px, h * px, .005f)); }
}
