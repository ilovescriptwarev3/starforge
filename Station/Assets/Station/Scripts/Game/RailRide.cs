using System; using System.Collections.Generic; using UnityEngine;
/// The game's moving rails (AGrabConveyor). Hold one and it takes you along, the way you were already going: at its own speed, or at yours when you are faster.
/// Pushing off adds up to 3 m/s to that, every time, so hitting along a rail keeps making you faster. Grey rails have no speed of their own: you keep yours, and slopes change it.
[DefaultExecutionOrder(-55)] public class RailRide : MonoBehaviour
{
    [Serializable] public class Rail
    {
        public string id, level; public float speed; public bool grind, closed; public float[] pts; [NonSerialized] public Vector3[] p; [NonSerialized] public float[] at; [NonSerialized] public Bounds box; public float Length => at[at.Length - 1];
        public void Ready() { p = new Vector3[pts.Length / 3]; at = new float[p.Length]; for (int i = 0; i < p.Length; i++) { p[i] = new Vector3(pts[i * 3], pts[i * 3 + 1], pts[i * 3 + 2]); if (i == 0) box = new Bounds(p[0], Vector3.zero); else { box.Encapsulate(p[i]); at[i] = at[i - 1] + (p[i] - p[i - 1]).magnitude; } } }
        /// How far along the rail the nearest point is, and how far away that is.
        public float Nearest(Vector3 q, out float away) { float best = 1e30f, s = 0; for (int i = 1; i < p.Length; i++) { var d = p[i] - p[i - 1]; float t = Mathf.Clamp01(Vector3.Dot(q - p[i - 1], d) / Mathf.Max(1e-9f, d.sqrMagnitude)), m = (p[i - 1] + d * t - q).sqrMagnitude; if (m < best) { best = m; s = at[i - 1] + d.magnitude * t; } } away = Mathf.Sqrt(best); return s; }
        int Seg(float s) { int a = 1, b = p.Length - 1; while (a < b) { int m = (a + b) / 2; if (at[m] < s) a = m + 1; else b = m; } return a; }
        public Vector3 Point(float s) { int i = Seg(s); return Vector3.LerpUnclamped(p[i - 1], p[i], Mathf.Clamp01((s - at[i - 1]) / Mathf.Max(1e-6f, at[i] - at[i - 1]))); } public Vector3 Way(float s) { int i = Seg(s); return (p[i] - p[i - 1]).normalized; }
    }
    [Serializable] class File_ { public Rail[] rails; }
    public static RailRide I; public Rail[] rails = new Rail[0]; public Rail On { get; private set; } public int Hand { get; private set; } = -1; public Vector3 Speed { get; private set; } public int Rides { get; private set; }
    Vector3 last; int held = -1; float stuck, free; int freeHand = -1; Rail freeRail; float lastAt; Vector3 eye0, v0; public int Slips { get; private set; } public int Bumps { get; private set; } static StationGame G => StationGame.I;
    /// Is this hand on a rail, and is it one of the grey ones?
    public static bool With(int hand, out bool grind) { grind = false; if (!I || I.On == null || I.Hand != hand) return false; grind = I.On.grind; return true; }
    void Awake() { I = this; var t = Resources.Load<TextAsset>("Rails"); if (t) { rails = JsonUtility.FromJson<File_>(t.text).rails; foreach (var r in rails) r.Ready(); } }
    public void Add(Rail r) { Array.Resize(ref rails, rails.Length + 1); rails[rails.Length - 1] = r; } public void Remove(Rail r) { int i = Array.IndexOf(rails, r); if (i < 0) return; rails[i] = rails[rails.Length - 1]; Array.Resize(ref rails, rails.Length - 1); if (On == r && G && G.player) { G.player.LetGo(); Drop(G.player); held = -1; } }
    void OnDestroy() { if (I == this) I = null; }
    public Rail Find(Vector3 q, float reach) { Rail best = null; foreach (var r in rails) { if (r.box.SqrDistance(q) > reach * reach) continue; r.Nearest(q, out float d); if (d < reach) { reach = d; best = r; } } return best; }
    void Drop(DriftPlayer pl) { if (On != null) StationTouch.Stop(Hand); On = null; Hand = -1; Speed = Vector3.zero; pl.carried = Vector3.zero; }

    void Update()
    {
        var pl = G ? G.player : null; if (!pl) return; if (pl.Flying || !pl.enabled || pl.Sim == null || GameFlow.I && GameFlow.I.At != "Orion") { if (On != null) Drop(pl); held = -1; last = Vector3.zero; return; }
        float dt = Mathf.Clamp(Time.deltaTime, .002f, .1f); int h = pl.ClimbHand;
        if (h < 0) { if (On != null) { var v = Speed; var pull = pl.Velocity - pl.carried; freeHand = Hand; freeRail = On; free = .25f; Drop(pl); pl.SetVelocity(PushOff(v, pull)); } held = -1; v0 = pl.Velocity; eye0 = pl.HeadPosition; if (v0.magnitude >= last.magnitude || Time.time - lastAt > .15f) { last = v0; lastAt = Time.time; } /* touching the rail a moment before gripping it slows you: what counts is how fast you came */ return; }
        free = 0; if (h != held)
        {   // a new hold: this rail, another one, or something that is not a rail
            held = h; var was = On != null ? Speed : last; Drop(pl); var r = Find(pl.HandPosition(h), .35f); if (r == null) return; On = r; Hand = h; Speed = was; Rides++; StationTouch.Play("Grind", h, 1, true);
        }
        if (On == null) return;
        float s = On.Nearest(pl.HandPosition(h), out _), mine = Speed.magnitude; var way = On.Way(s); float dot = mine > 1e-4f ? Vector3.Dot(Speed / mine, way) : 0; float turn = dot < 0 ? -1 : 1; float go = On.grind || On.speed <= mine ? mine * Mathf.Abs(dot) : On.speed;
        if (On.grind && go > 0 && pl.ringGravity) { var up = pl.ringGravity.Up(pl.Eye, out float g); go += Vector3.Dot(-up, way * turn) * g * .01f * dt; }
        float to = s + turn * go * dt; bool end = false; if (On.closed) to = Mathf.Repeat(to, On.Length); else if (to <= 0 || to >= On.Length) { to = Mathf.Clamp(to, 0, On.Length); end = true; }
        var move = On.Point(to) - On.Point(s); float far = move.magnitude; if (far > 1e-4f) { float room = pl.FloorBelow(pl.Eye, move / far, far + .25f) - .2f; if (room < far) { move *= Mathf.Max(0, room) / far; stuck += dt; Bumps++; } else stuck = 0; } if (stuck > .25f) { Drop(pl); held = -1; stuck = 0; pl.LetGo(); pl.SetVelocity(Vector3.zero); last = Vector3.zero; pl.noGrabUntil = Time.time + .3f; return; } // something solid in front of your head: a moment of it costs nothing, more and you lose your grip
        pl.Carry(move); Speed = On.Way(to) * (turn * go); pl.carried = Speed; if (end) { var v = Speed; Drop(pl); held = -1; pl.LetGo(); pl.SetVelocity(v); last = v; pl.noGrabUntil = Time.time + .3f; }
    }
    /// The game switches the hand's own collision off while it is on a rail. Ours cannot, so for a quarter of a second after letting go, the hand may brush the rail it left without that slowing you down.
    void LateUpdate()
    {
        if (free <= 0) return; free -= Time.deltaTime; var pl = G ? G.player : null; if (!pl || pl.Flying || pl.Sim == null || pl.ClimbHand >= 0) { free = 0; return; } if (!pl.Touching(freeHand)) return; freeRail.Nearest(pl.HandPosition(freeHand), out float d); if (d > .4f) return;
        float dt = Mathf.Clamp(Time.deltaTime, .002f, .1f); if (pl.ringGravity) { var up = pl.ringGravity.Up(eye0, out float g); v0 -= up * g * .01f * dt; } var go = v0 * dt; float far = go.magnitude; if (far > 1e-4f) { float room = pl.FloorBelow(eye0, go / far, far + .25f) - .2f; if (room < far) return; } var by = go - (pl.HeadPosition - eye0); if (by.sqrMagnitude > 4) return; pl.Carry(by); if (pl.leftHand) pl.leftHand.position += by; if (pl.rightHand) pl.rightHand.position += by; pl.SetVelocity(v0); Slips++;
    }
    /// AVRPawn::ComputePushOffVelocity: the way you go on is the rail's speed and your own push together, but one push never adds more than 3 m/s (more only while you are slow).
    public static Vector3 PushOff(Vector3 v, Vector3 pull)
    {
        var d = v + pull; float m = v.magnitude, want = d.magnitude; if (want < 1e-4f) return d; float speed = Mathf.Min(m + 3, want); if (speed < 5) speed = Mathf.Min(5, want); return d * (speed / want);
    }
}
