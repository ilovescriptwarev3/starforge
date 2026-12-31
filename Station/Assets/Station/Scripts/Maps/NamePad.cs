using System; using System.Collections; using System.Collections.Generic; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.UI; using UnityEngine.XR; using CommonUsages = UnityEngine.XR.CommonUsages;
/// The keyboard on the starting screen where you pick your name. Point at a key and pull the trigger, or push it with a finger; without a headset, type or click.
/// The first time it waits for you. After that your name is already there and the game goes on by itself after a few seconds, unless you touch something.
public class NamePad : MonoBehaviour
{
    public const string Chosen = "station.chosen"; public const int Most = 16; public static NamePad I; public string Typed { get; private set; } = ""; public bool Done { get; private set; } public float Left { get; private set; } = -1;
    class Key_ { public string id; public Rect at; public RawImage back; public Text label; public float lit; } class Hand_ { public bool pressed, inside; public RectTransform dot, beam; public Key_ over; }
    readonly List<Key_> keys = new List<Key_>(); readonly Hand_[] hands = { new Hand_(), new Hand_() }; RectTransform board; Text shown, note; Camera cam; Transform rig; bool upper = true, placed; float since; const int W = 1040, H = 640; const float Px = .00078f; static readonly Color Back = new Color(.035f, .04f, .075f, .96f), Key0 = new Color(.13f, .14f, .22f), Hot = new Color(.3f, .3f, .48f), Purple = new Color(.55f, .25f, .95f), Cyan = new Color(.3f, .84f, 1);
    /// Six signs of the number this headset or PC has. It is the same after another name and after installing again; the dashboard shows it next to the name.
    public static string ShortId => StationBan.Id.Substring(0, 6).ToUpperInvariant();
    /// Tests go straight on, except the one for this screen.
    static bool Skip { get { var a = Environment.GetCommandLineArgs(); return Spectator.Client || Array.IndexOf(a, "-nametest") < 0 && (StationNet.World != "" || Array.Exists(a, x => x is "-nettest" or "-admintest" or "-bantest")) || Application.isBatchMode; } }
    public static IEnumerator Ask(Camera eyes, Transform body, bool always = false) { if (Skip && !always) yield break; var p = new GameObject("Name keyboard") { hideFlags = HideFlags.DontSave }.AddComponent<NamePad>(); p.cam = eyes; p.rig = body; p.Make(); while (p && !p.Done) yield return null; if (p) Destroy(p.gameObject); }

    void Awake() => I = this; void OnDestroy() { if (I == this) I = null; if (Keyboard.current != null) Keyboard.current.onTextInput -= Type; }
    static Font F(bool bold) { var b = KioskBook.I; var f = b ? bold ? b.bold : b.medium : null; return f ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
    RawImage Box(Transform up, Rect r, Color c) { var g = new GameObject("Box", typeof(RectTransform)); g.transform.SetParent(up, false); var t = (RectTransform)g.transform; t.anchorMin = t.anchorMax = t.pivot = new Vector2(0, 1); t.anchoredPosition = new Vector2(r.x, -r.y); t.sizeDelta = r.size; var i = g.AddComponent<RawImage>(); i.color = c; i.raycastTarget = false; return i; }
    Text Say(Transform up, Rect r, string s, int size, Color c, bool bold, TextAnchor at) { var g = new GameObject("Text", typeof(RectTransform)); g.transform.SetParent(up, false); var t = (RectTransform)g.transform; t.anchorMin = t.anchorMax = t.pivot = new Vector2(0, 1); t.anchoredPosition = new Vector2(r.x, -r.y); t.sizeDelta = r.size; var x = g.AddComponent<Text>(); x.font = F(bold); x.fontSize = size; x.color = c; x.alignment = at; x.text = s; x.horizontalOverflow = HorizontalWrapMode.Overflow; x.verticalOverflow = VerticalWrapMode.Overflow; x.raycastTarget = false; return x; }
    void Make()
    {
        var g = new GameObject("Board", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)); g.transform.SetParent(transform, false); board = (RectTransform)g.transform; board.sizeDelta = new Vector2(W, H); board.localScale = Vector3.one * Px; var c = g.GetComponent<Canvas>(); c.renderMode = RenderMode.WorldSpace; c.sortingOrder = 5; g.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 2;
        Box(board, new Rect(0, 0, W, H), Back); Box(board, new Rect(0, 0, W, 6), Purple); Say(board, new Rect(40, 26, 600, 44), "PICK YOUR NAME", 34, Color.white, true, TextAnchor.MiddleLeft); Say(board, new Rect(W - 440, 26, 400, 44), "Your ID: #" + ShortId, 24, Cyan, false, TextAnchor.MiddleRight);
        Box(board, new Rect(40, 86, W - 80, 78), new Color(.09f, .1f, .17f)); shown = Say(board, new Rect(64, 86, W - 128, 78), "", 44, Color.white, true, TextAnchor.MiddleLeft); note = Say(board, new Rect(40, 172, W - 80, 32), "", 21, new Color(.75f, .78f, .9f), false, TextAnchor.MiddleLeft);
        string[] rows = { "1234567890", "QWERTYUIOP", "ASDFGHJKL-", "ZXCVBNM_" }; const float w = 87, h = 72, gap = 10; for (int r = 0; r < rows.Length; r++) for (int i = 0; i < rows[r].Length; i++) Add(rows[r][i].ToString(), new Rect(40 + i * (w + gap), 216 + r * (h + gap), w, h), Key0, rows[r][i].ToString(), 32);
        Add("DELETE", new Rect(40 + 8 * (w + gap), 216 + 3 * (h + gap), w * 2 + gap, h), Key0, "DELETE", 24); float y = 216 + 4 * (h + gap); Add("SHIFT", new Rect(40, y, w * 2 + gap, h), Key0, "Aa", 28); Add("SPACE", new Rect(40 + 2 * (w + gap), y, w * 5 + gap * 4, h), Key0, "SPACE", 24); Add("PLAY", new Rect(40 + 7 * (w + gap), y, w * 3 + gap * 2, h), Purple, "PLAY", 32);
        for (int i = 0; i < 2; i++) { hands[i].beam = Free("Beam", new Vector2(3, 100), new Color(.3f, .84f, 1, .55f)); hands[i].dot = Free("Dot", new Vector2(14, 14), Cyan); }
        Typed = PlayerPrefs.GetString(Chosen, ""); if (Typed != "") { Left = 6; upper = false; } if (Keyboard.current != null) Keyboard.current.onTextInput += Type; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; Draw(); Debug.Log("FLOW name keyboard");
    }
    RectTransform Free(string n, Vector2 size, Color c) { var g = new GameObject(n, typeof(RectTransform), typeof(Canvas)); g.transform.SetParent(transform, false); var v = g.GetComponent<Canvas>(); v.renderMode = RenderMode.WorldSpace; v.sortingOrder = 6; var t = (RectTransform)g.transform; t.sizeDelta = size; t.localScale = Vector3.one * .001f; g.AddComponent<RawImage>().color = c; g.SetActive(false); return t; }
    void Add(string id, Rect at, Color c, string label, int size) { var b = Box(board, at, c); keys.Add(new Key_ { id = id, at = at, back = b, label = Say(board, at, label, size, Color.white, true, TextAnchor.MiddleCenter) }); }

    /// What a key does.
    public void Press(string id)
    {
        if (Done) return; if (id == "PLAY") { Finish(); return; } Left = -1; if (id == "DELETE") { if (Typed.Length > 0) Typed = Typed.Substring(0, Typed.Length - 1); if (Typed == "") upper = true; } else if (id == "SHIFT") upper = !upper; else if (Typed.Length < Most) { if (id == "SPACE") { if (Typed.Length > 0 && !Typed.EndsWith(" ")) { Typed += " "; upper = true; } } else { Typed += upper ? id.ToUpperInvariant() : id.ToLowerInvariant(); upper = false; } } Draw();
    }
    void Type(char c) { if (Done) return; if (c == '\r' || c == '\n') Press("PLAY"); else if (c == '\b') Press("DELETE"); else if (c == ' ') Press("SPACE"); else if (c < 128 && (char.IsLetterOrDigit(c) || c == '-' || c == '_') && Typed.Length < Most) { Left = -1; Typed += c; upper = false; Draw(); } }
    void Finish() { var n = StationNet.Clean(Typed, Most); if (n.Length < 2) { note.text = "A name needs at least two letters."; Left = -1; return; } PlayerPrefs.SetString(Chosen, n); PlayerPrefs.Save(); if (StationGame.I) StationGame.I.playerName = StationNet.MyName; Done = true; Debug.Log("FLOW name picked"); }
    void Draw() { shown.text = Typed + (Time.unscaledTime % 1 < .6f ? "|" : ""); foreach (var k in keys) if (k.id.Length == 1) k.label.text = upper ? k.id : k.id.ToLowerInvariant(); note.text = Left > 0 ? $"Going on in {Mathf.CeilToInt(Left)}. Press a key to change your name." : "This is what other players see. Your ID stays the same when you change it."; }

    void Place() { if (!InputDevices.GetDeviceAtXRNode(XRNode.Head).isValid) { var c = cam.transform; board.SetPositionAndRotation(c.position + c.forward * (H * Px * .56f / Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2)), c.rotation); return; } /* on a screen: all of it in view */ var f = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up); if (f.sqrMagnitude < .01f) f = Vector3.ProjectOnPlane(rig.forward, Vector3.up); f.Normalize(); board.SetPositionAndRotation(cam.transform.position + f * .72f + Vector3.down * .2f, Quaternion.LookRotation(f, Vector3.up) * Quaternion.Euler(16, 0, 0)); }
    Vector2 On(Vector3 world) { var q = board.InverseTransformPoint(world); return new Vector2(q.x + W / 2f, H / 2f - q.y); }
    Key_ Under(Vector2 p) { foreach (var k in keys) if (new Rect(k.at.x - 5, k.at.y - 5, k.at.width + 10, k.at.height + 10).Contains(p)) return k; return null; }
    /// Where a key is, for tests.
    public Vector3 Where(string id) { var k = keys.Find(q => q.id == id).at; return board.TransformPoint(new Vector3(k.center.x - W / 2f, H / 2f - k.center.y)); } public Vector3 Forward => board.forward;
    void Hit(Key_ k) { k.lit = 1; Press(k.id); if (board) StationSounds.Play("Play_LightSwitch", board.position); }
    void Update()
    {
        since += Time.unscaledDeltaTime; var head = InputDevices.GetDeviceAtXRNode(XRNode.Head); if (!placed && (since > .4f || !head.isValid)) { placed = head.isValid || since > .4f; Place(); } if (placed && head.isValid && (cam.transform.position - board.position).magnitude > 1.5f) Place(); /* you walked off */
        foreach (var h in hands) h.over = null; for (int i = 0; i < 2; i++) Hand(i, hands[i]); Key_ mouse = null; if (!head.isValid && Mouse.current != null) { var r = cam.ScreenPointToRay(Mouse.current.position.ReadValue()); if (Cross(r, out var at)) { mouse = Under(On(at)); if (mouse != null && Mouse.current.leftButton.wasPressedThisFrame) Hit(mouse); } }
        if (Done) return; foreach (var k in keys) { k.lit = Mathf.MoveTowards(k.lit, 0, Time.unscaledDeltaTime * 5); bool on = k == mouse || k == hands[0].over || k == hands[1].over || k.id == "SHIFT" && upper; var c = k.id == "PLAY" ? Purple : Key0; k.back.color = Color.Lerp(on ? k.id == "PLAY" ? Purple * 1.35f : Hot : c, Color.white, k.lit * .6f); }
        if (Left > 0 && (Left -= Time.unscaledDeltaTime) <= 0) { Finish(); return; } Draw();
    }
    bool Cross(Ray r, out Vector3 at) { at = default; if (!new Plane(board.forward, board.position).Raycast(r, out float d) || d > 6) return false; at = r.GetPoint(d); var p = On(at); return p.x >= 0 && p.x <= W && p.y >= 0 && p.y <= H; }
    static readonly InputFeatureUsage<Vector3> PointerAt = new InputFeatureUsage<Vector3>("PointerPosition"); static readonly InputFeatureUsage<Quaternion> PointerTurn = new InputFeatureUsage<Quaternion>("PointerRotation");
    void Hand(int i, Hand_ h)
    {
        var d = InputDevices.GetDeviceAtXRNode(i == 0 ? XRNode.LeftHand : XRNode.RightHand); if (!d.isValid || !d.TryGetFeatureValue(CommonUsages.devicePosition, out var p) || !d.TryGetFeatureValue(CommonUsages.deviceRotation, out var q)) { h.dot.gameObject.SetActive(false); h.beam.gameObject.SetActive(false); return; }
        var fingers = q * Quaternion.Euler(60, 0, 0); if (!d.TryGetFeatureValue(PointerAt, out var from)) from = p; if (!d.TryGetFeatureValue(PointerTurn, out var aim) || aim == default) aim = fingers; Vector3 hand = rig.TransformPoint(p), start = rig.TransformPoint(from), way = rig.rotation * aim * Vector3.forward, tip = hand + rig.rotation * fingers * Vector3.forward * .09f;
        // a finger going through the board
        float deep = board.InverseTransformPoint(tip).z * Px; bool near = deep > -.12f && deep < .06f; var on = On(tip); bool inside = near && deep > 0; if (inside && !h.inside) { var k = Under(on); if (k != null) { Hit(k); d.SendHapticImpulse(0, .6f, .03f); } } h.inside = near && (h.inside ? deep > -.012f : inside); if (Done) return;
        // pointing from further away
        bool aims = Cross(new Ray(start, way), out var at); h.over = near ? Under(on) : aims ? Under(On(at)) : null; h.dot.gameObject.SetActive(aims && !near); h.beam.gameObject.SetActive(!near); float far = aims ? (at - start).magnitude : .5f; if (aims) h.dot.SetPositionAndRotation(at - board.forward * .002f, board.rotation); var side = Vector3.Cross(way, cam.transform.position - start); if (side.sqrMagnitude > 1e-6f) h.beam.SetPositionAndRotation(start + way * far / 2, Quaternion.LookRotation(Vector3.Cross(side, way), way)); h.beam.sizeDelta = new Vector2(3, far * 1000);
        d.TryGetFeatureValue(CommonUsages.trigger, out float pull); d.TryGetFeatureValue(CommonUsages.primaryButton, out bool a); bool down = a || (h.pressed ? pull > .35f : pull > .6f); if (down && !h.pressed && !near && h.over != null) { Hit(h.over); d.SendHapticImpulse(0, .5f, .025f); } h.pressed = down;
    }
}
