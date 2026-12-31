using System.Collections.Generic; using UnityEngine; using UnityEngine.InputSystem;
/// A collection quest: press the beacon's button, then collect every chip before the time runs out. Thrusters are off meanwhile, as in the game.
public class QuestBeacon : MonoBehaviour
{
    public string id; public Transform button, cone; public Mesh chipMesh; public Material chipMaterial; public float chipSize = 1; [Tooltip("How close a hand or your head must come to a chip.")] public float reach = .45f;
    [System.NonSerialized] KioskBook.Beacon info; public KioskBook.Beacon Info { get { if (info == null && KioskBook.I) info = System.Array.Find(KioskBook.I.Book.beacons, b => b.id == id); return info; } }
    readonly List<Transform> chips = new List<Transform>(); float left, tick, press; bool armed = true; Vector3 rest; public bool Running { get; private set; } public float Left => left; public int Total { get; private set; } public int Got => Total - chips.Count; public static QuestBeacon Now;
    static readonly string[] glyphs = { "HandOpen", "Nut", "PKRClimb", "Jump", "Gap", "Run", "Slide", "TKBTraining", "TKBPlayer", "CLBIntro", "CLBPro", "DribbleGolf", "bouldering", "calibration_drills", "carving", "climbing", "dribble_golf", "driftball", "driftball_dribble_training", "driftball_training", "golf", "parkour", "parkour_pro", "pkr_onboarding", "racing", "skate_park", "weekly_bouldering", "weekly_dribble_challenge", "weekly_parkour" };
    /// The symbol of this beacon's quest line, by the game's own table.
    public string Glyph { get { if (Info == null) return "HandOpen"; foreach (var l in KioskBook.I.Book.lines) if (l.name == Info.line && System.Array.IndexOf(glyphs, l.glyph) >= 0) return l.glyph; return Info.location == "Parkour" ? "parkour" : "HandOpen"; } }
    void Start() { if (button) rest = button.localPosition; if (cone) { var b = new MaterialPropertyBlock(); b.SetFloat("_Glyph", System.Array.IndexOf(glyphs, Glyph)); cone.GetComponent<Renderer>().SetPropertyBlock(b); } }
    public void Begin()
    {
        if (Info == null || Running) return; if (Now) Now.Stop(false); Now = this; Running = true; left = Info.duration; tick = 0; var c = Info.chips; Total = c.Length / 3;
        for (int i = 0; i < Total; i++) { var g = new GameObject("Chip") { hideFlags = HideFlags.DontSave }; g.transform.position = new Vector3(c[i * 3], c[i * 3 + 1], c[i * 3 + 2]); g.transform.localScale = Vector3.one * chipSize; g.AddComponent<MeshFilter>().sharedMesh = chipMesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = chipMaterial; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; chips.Add(g.transform); }
        StationSounds.Play("Play_Challenge_Start", transform.position); if (StationGame.I) StationGame.I.noBoost = true;
    }
    public void Stop(bool won)
    {
        if (!Running) return; Running = false; if (Now == this) Now = null; foreach (var c in chips) if (c) Destroy(c.gameObject); chips.Clear(); if (StationGame.I) StationGame.I.noBoost = false;
        if (won) { StationSounds.Play("Play_Quest_RedCoinTimed_Complete", StationGame.I ? StationGame.I.Now : transform.position); QuestLog.Finish(Info, Info.duration - left, KioskPage.You); }
    }
    void OnDisable() => Stop(false);
    void Update()
    {
        var g = StationGame.I; if (!g) return; var p = g.player; Button(p); if (cone) cone.Rotate(0, 40 * Time.deltaTime, 0, Space.Self); if (!Running) return;
        left -= Time.deltaTime; tick -= Time.deltaTime; bool fast = Info.duration - left >= Info.fast; if (tick <= 0) { tick = fast ? .5f : 1; StationSounds.Play("Play_Quest_RedCoinTimed_TickTock", g.Now); }
        for (int i = chips.Count - 1; i >= 0; i--)
        {
            var c = chips[i]; c.Rotate(0, (fast ? 180 : 90) * Time.deltaTime, 0, Space.Self); bool hit = Near(c.position, g.Last, g.Now); for (int h = 0; h < 2 && !hit; h++) hit = p.HandTracked(h) && (p.HandPosition(h) - c.position).sqrMagnitude < reach * reach; if (!hit) continue;
            StationSounds.Play("Play_Quest_RedCoinTimed_Collected", c.position); Destroy(c.gameObject); chips.RemoveAt(i);
        }
        if (chips.Count == 0) Stop(true); else if (left <= 0) Stop(false);
    }
    bool Near(Vector3 c, Vector3 a, Vector3 b) { var d = b - a; float t = d.sqrMagnitude < 1e-8f ? 0 : Mathf.Clamp01(Vector3.Dot(c - a, d) / d.sqrMagnitude); float r = reach + .25f; return (a + d * t - c).sqrMagnitude < r * r; }
    void Button(DriftPlayer p)
    {
        if (!button) return; bool on = false; for (int i = 0; i < 2; i++) if (p.HandTracked(i)) { var q = button.InverseTransformPoint(p.HandPosition(i) + p.HandRotation(i) * Vector3.forward * .06f); on |= q.magnitude < .13f; }
        var m = Mouse.current; var c = Camera.main; if (p.Flying && m != null && c && m.leftButton.wasPressedThisFrame) { var r = c.ScreenPointToRay(m.position.ReadValue()); var d = button.position - r.origin; if (d.magnitude < 5 && Vector3.Cross(r.direction, d).magnitude < .12f) on = true; }
        press = Mathf.MoveTowards(press, on ? 1 : 0, Time.deltaTime * 8); button.localPosition = rest - button.localRotation * Vector3.up * press * .02f; if (on && armed) { armed = false; if (Running) Stop(false); else Begin(); } else if (!on) armed = true;
    }
}
