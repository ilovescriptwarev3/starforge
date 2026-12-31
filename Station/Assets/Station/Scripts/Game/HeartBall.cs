using System; using System.Collections.Generic; using System.IO; using System.Threading.Tasks; using UnityEngine;
/// The heart in your chest (UA2HeartCoreComponent): put a hand on it, grip, wait for the beat, and pull it out. It is a small ball you hold and throw; at its first bounce it grows to full size and can only be hit from then on (BP_HeartBall_small). Pulling again takes the old one back.
[DefaultExecutionOrder(75)] public class HeartCore : MonoBehaviour
{
    // the game's own numbers, in metres
    const float HandSize = .055f, Outer = .09f, ConeLong = .2f, ConeBack = -.1f, ConeAngle = 30, PalmAngle = 60, Delay = .2f, PulseMost = 3;
    static readonly AnimationCurve Beat = Lines((0, 0), (.145351f, 1.228879f), (.253109f, .482373f), (.351015f, .864243f), (.5f, 0), (1, 0));
    static AnimationCurve Lines(params (float t, float v)[] k) { var c = new AnimationCurve(); for (int i = 0; i < k.Length; i++) { float a = i > 0 ? (k[i].v - k[i - 1].v) / (k[i].t - k[i - 1].t) : 0, b = i < k.Length - 1 ? (k[i + 1].v - k[i].v) / (k[i + 1].t - k[i].t) : 0; c.AddKey(new Keyframe(k[i].t, k[i].v, a, b)); } return c; }
    public enum State { InChest, Gripped, Beating, Pulled } public State state { get; private set; } public static HeartCore I; int hand = -1; float timer = -1, pulseAt = -1; bool engaged, shut; string map = "";
    readonly bool[] outer = new bool[2], inner = new bool[2], grip = new bool[2], ping = new bool[2]; readonly List<(float at, string what)> later = new List<(float, string)>(); readonly List<StationSounds.Playing> on = new List<StationSounds.Playing>();
    /// Only for the test without a headset: where a hand is, how it is turned, and whether it grips.
    public static Func<int, (Vector3 at, Quaternion turn, bool grip)?> Pretend;
    void Awake() => I = this; void OnDestroy() { Quiet(); if (I == this) I = null; }
    static StationGame G => StationGame.I;
    /// While a match you are in is running, the heart stays where it is.
    static bool Shut { get { if (G.team < 0) return false; var a = G.arena; if (a) return a.state != 0 && a.state != ArenaMatch.State.WaitingToStart && a.state != ArenaMatch.State.BeginPlay; return Scraprun.I && Scraprun.I.Inside && Scraprun.I.state == Scraprun.State.Running; } }
    /// Where the heart sits, levelled: x to the side, y out of the chest, z up; it moves along when you lean.
    public static bool Frame(out Vector3 at, out Vector3 side, out Vector3 front, out Vector3 up)
    {
        at = side = front = up = default; var b = DrifterBody.I; if (!b || !b.HeartAt) return false; var chest = b.HeartAt.parent; up = b.SentTurn * Vector3.up; Vector3 f = chest.up, s = chest.forward; float fu = Vector3.Dot(f, up), su = Vector3.Dot(s, up); front = (f - up * fu).normalized; side = (s - up * su).normalized;
        float lean = Mathf.Clamp01(Mathf.Max(0, Mathf.Asin(Mathf.Clamp(-fu, -1, 1)) * Mathf.Rad2Deg) / 45), tilt = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(su, -1, 1)) * Mathf.Rad2Deg / 45, -1, 1); var off = new Vector2(0, .1f * lean); off += (new Vector2(.2f, 0) - off) * tilt; at = b.HeartAt.position - side * off.x + front * off.y; return true;
    }
    static bool Within(Vector3 a, Vector3 b, float deg) => Mathf.Acos(Mathf.Clamp(Vector3.Dot(a, b), -1, 1)) * Mathf.Rad2Deg <= deg;
    static bool InCone(Vector3 p, Vector3 tip, Vector3 axis, Vector3 plane)
    {
        var o = p - tip; float d = o.magnitude; if (d > HandSize + ConeLong) return false; var dir = Vector3.ProjectOnPlane(o, plane).normalized; if (Within(axis, dir, ConeAngle)) return true; float wide = Mathf.Asin(Mathf.Clamp(HandSize / Mathf.Max(d, 1e-5f), -1, 1)) * Mathf.Rad2Deg;
        return Within(axis, Quaternion.AngleAxis(wide, plane) * dir, ConeAngle) || Within(axis, Quaternion.AngleAxis(-wide, plane) * dir, ConeAngle);
    }
    void LateUpdate()
    {
        var b = DrifterBody.I; if (!G || !G.player || !b) return; var p = G.player; string here = GameFlow.I ? GameFlow.I.At : ""; if (here != map) { map = here; if (HeartBall.Mine) HeartBall.Mine.Home(); Let(); }
        if (Pretend == null && p.Flying || Spectator.Client || !p.enabled || !Frame(out var at, out var side, out var front, out var up)) { if (state != State.InChest) Let(); return; }
        bool closed = Shut; if (closed && !shut) { if (HeartBall.Mine && HeartBall.Mine.Out) { HeartBall.Mine.Home(); Play("Play_PledgeCore_6_Reset"); } if (state == State.Gripped || state == State.Beating) Let(); } shut = closed; bool worn = Outfit.Worn(Outfit.Heart) != null;
        for (int i = 0; i < 2; i++)
        {
            Vector3 h; Quaternion q; bool g; if (Pretend?.Invoke(i) is var (ph, pq, pg)) { h = ph; q = pq; g = pg; } else if (p.HandTracked(i)) { h = p.HandPosition(i); q = p.HandRotation(i); g = p.Grip(i); } else { h = at + Vector3.one * 9; q = Quaternion.identity; g = false; }
            bool wasOuter = outer[i], wasInner = inner[i], wasGrip = grip[i]; outer[i] = (h - at).magnitude <= Outer + HandSize; grip[i] = g; if (wasOuter && !outer[i]) Left(i, h);
            bool palm = Within(front, q * (i == 0 ? Vector3.left : Vector3.right), PalmAngle); var tip = at + front * (ConeBack + ConeLong); inner[i] = worn && palm && InCone(h, tip, -front, up) && InCone(h, tip, -front, -side);
            if (inner[i] && !wasInner && !closed) { ping[i] = true; StationTouch.Play("CoreOnTouchPing", i, 1, true); } else if (!inner[i] && wasInner) { if (i == hand && state != State.Beating) timer = -1; if (ping[i]) { ping[i] = false; StationTouch.Stop(i); } }
            if (g && !wasGrip && inner[i] && p.ClimbHand != i) Gripped(i, closed); else if (!g && wasGrip && i == hand && (state == State.Gripped || state == State.Beating)) Let();
        }
        if (state == State.Gripped && timer > 0 && (timer -= Time.deltaTime) <= 0) Ready(closed);
        for (int k = later.Count - 1; k >= 0; k--) if (Time.time >= later[k].at) { var w = later[k].what; later.RemoveAt(k); if (w == "beat") { pulseAt = Time.time; Play("Play_PledgeCore_2_ReadyPing"); later.Add((Time.time + .2f, "loop")); } else if (w == "loop") { Play("Play_PledgeCore_3_ReadyLoop", true); if (hand >= 0) StationTouch.Play("Heartbeat", hand, 1, true); } else Play(w); }
        foreach (var s in on) foreach (var (a, c) in s.on) if (a && a.clip == c) a.transform.position = b.HeartAt.position; b.HeartAt.localScale = Vector3.one * (pulseAt < 0 ? 1 : 1 + (PulseMost - 1) * Beat.Evaluate((Time.time - pulseAt) % 1));
    }
    void Play(string what, bool loop = false) { var b = DrifterBody.I; if (b && b.HeartAt) on.Add(StationSounds.Play(what, b.HeartAt.position, loop)); if (on.Count > 12) on.RemoveAt(0); }
    void Quiet() { foreach (var s in on) s.Stop(); on.Clear(); later.Clear(); }
    void Gripped(int i, bool closed)
    {
        state = State.Gripped; hand = i; if (closed) { Play("Play_Error"); return; } engaged = true; ping[i] = false; StationTouch.Play("CoreOnTouch", i); Quiet(); timer = Delay; later.Add((Time.time + .1f, "Play_PledgeCore_4_OnGrab")); later.Add((Time.time + .2f, "Play_PledgeCore_1_InitialBuildup"));
    }
    void Ready(bool closed)
    {
        if (closed) return; Quiet(); if (HeartBall.Mine && HeartBall.Mine.Out) { HeartBall.Mine.Home(); Play("Play_PledgeCore_6_Reset"); } state = State.Beating; engaged = true; later.Add((Time.time + .1f, "beat"));
    }
    void Left(int i, Vector3 h)
    {
        if (i == hand && state == State.Beating) { engaged = false; pulseAt = -1; Quiet(); StationTouch.Stop(i); if (shut) { Let(); return; } state = State.Pulled; HeartBall.Get(0).Pull(h, i); hand = -1; Play("Play_PledgeCore_5_OnPull"); Play("Play_PledgeCore_5_OnPull"); /* the game plays both of its pull events */ return; }
        if (state == State.Gripped && (i == hand || !outer[1 - i])) Let();
    }
    void Let() { state = State.InChest; timer = pulseAt = -1; Quiet(); if (hand >= 0) StationTouch.Stop(hand); hand = -1; for (int i = 0; i < 2; i++) ping[i] = false; if (engaged) { engaged = false; Play("Play_PledgeCore_7_Disengage"); } if (DrifterBody.I && DrifterBody.I.HeartAt) DrifterBody.I.HeartAt.localScale = Vector3.one; }
}
/// Somebody's heart outside their chest. Like the match balls it is looked after by whoever touched it last.
public class HeartBall : MonoBehaviour
{
    public const float Small = .0658f, Big = .1825f; static readonly Dictionary<int, HeartBall> all = new Dictionary<int, HeartBall>(); public static HeartBall Mine => all.TryGetValue(0, out var b) && b ? b : null;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { all.Clear(); pieces.Clear(); piecesOf = -1; counting = false; }
    int who; /* 0 = me */ public DriftBall Ball { get; private set; } GameObject go; public bool Out => go && go.activeSelf; public bool Grown { get; private set; } int owner; public int Owner => owner; Keeper keep; float netAt; bool wasStill;
    int Whose => who == 0 ? StationNet.Me : who; bool Here => !StationNet.In || owner == StationNet.Me; float size = 1;
    public static HeartBall Get(int who)
    {
        if (all.TryGetValue(who, out var b) && b) return b; var o = new GameObject(who == 0 ? "My heart ball" : "Heart ball " + who); DontDestroyOnLoad(o); b = o.AddComponent<HeartBall>(); b.who = who; all[who] = b; var d = DrifterBody.I;
        b.go = new GameObject("Ball"); b.go.SetActive(false); b.go.transform.SetParent(o.transform, false); b.go.AddComponent<MeshFilter>().sharedMesh = d.heart; b.go.AddComponent<MeshRenderer>().sharedMaterial = d.heartMaterial; var e = d.heart.bounds.extents; b.size = Mathf.Max(e.x, Mathf.Max(e.y, e.z));
        var l = b.Ball = b.go.AddComponent<DriftBall>(); l.maxSpeed = 0; l.gravity = .7f; l.restitution = .5f; l.drag = .1244f; l.maxDrag = 1.26f; l.rolling = .12f; l.friction = .5f; l.small = true; l.wait = true; l.ring = StationGame.I.player.ringGravity; l.onTaken = b.Take; l.onStruck = _ => b.Take(); l.touched = _ => { if (b.Here && !b.Grown && !l.Held) b.Grow(true); }; b.Grow(false); return b;
    }
    void Grow(bool big) { Grown = big; Ball.radius = big ? Big : Small; Ball.canHold = !big; go.transform.localScale = Vector3.one * (Ball.radius / size); keep.changed = true; }
    public void Pull(Vector3 at, int hand) { Grow(false); Ball.frozen = false; Ball.Put(at); go.SetActive(true); Take(); keep.turn++; Ball.Hold(hand); floorAt = Vector3.one * 1e9f; keep.changed = true; }
    /// Back in the chest.
    public void Home() { if (!Out) return; Take(); keep.turn++; /* so that a late message from before does not bring it back */ go.SetActive(false); Ball.Put(Vector3.zero); keep.changed = true; if (StationNet.In) Tell(); }
    void Take() { if (!StationNet.In || owner == StationNet.Me) return; keep.turn++; owner = StationNet.Me; keep.changed = true; }
    void OnDestroy() { if (all.TryGetValue(who, out var b) && b == this) all.Remove(who); }
    void LateUpdate()
    {
        var g = StationGame.I; if (!g) return; var o = who != 0 ? StationNet.Find(who) : null; if (who != 0 && (!StationNet.In || o == null)) { Destroy(gameObject); return; } var body = who == 0 ? DrifterBody.I : o.body; if (body) body.heartOut = Out;
        if (!StationNet.In) owner = 0; else if (Out && (owner == 0 || owner != StationNet.Me && StationNet.Find(owner) == null)) { keep.idle += Time.deltaTime; if (who == 0 && (owner == 0 || keep.idle > 1.5f)) Take(); } if (!Out) return;
        var at = go.transform.position; Ball.ring = g.player.ringGravity; float far = (at - g.Now).magnitude; if (who == 0 && far > 600) { Home(); return; } if (!making && far < 150 && (at - floorAt).sqrMagnitude > 12 * 12) Floor(at); Ball.wait = far > 160 || !made || (at - floorAt).sqrMagnitude > 23 * 23; if (Here && StationNet.In) Tell();
    }
    // ---- the station's walls and floors round the ball: made as it goes, a few in each frame
    static readonly List<(StationPiece p, Bounds b)> pieces = new List<(StationPiece, Bounds)>(); static int piecesOf = -1; static bool counting; Vector3 floorAt = Vector3.one * 1e9f; bool making, made;
    static async Task Count()
    {
        while (counting) await Task.Yield(); if (piecesOf == StationPiece.Version) return; counting = true; int v = StationPiece.Version; pieces.Clear(); var l = StationPiece.All.ToArray(); for (int i = 0; i < l.Length; i++) { if (i % 300 == 299) await Task.Yield(); var p = l[i]; if (p && !p.moves && (p.solid || p.ballOnly) && p.TryGetComponent<Renderer>(out var r)) pieces.Add((p, r.bounds)); } piecesOf = v; counting = false;
    }
    async void Floor(Vector3 at)
    {
        making = true; try
        {
            await Count(); Physics.queriesHitBackfaces = true; var box = new Bounds(at, Vector3.one * 48); var use = new List<MeshFilter>(); foreach (var (p, b) in pieces) if (p && b.Intersects(box) && (p.solid || p.ballOnly) && !p.GetComponent<MeshCollider>()) { var f = p.GetComponent<MeshFilter>(); if (f && f.sharedMesh) use.Add(f); }
            var ids = new List<int>(); foreach (var f in use) { int i = f.sharedMesh.GetInstanceID(); if (!ids.Contains(i)) ids.Add(i); } if (ids.Count > 0) await Task.Run(() => { foreach (var i in ids) Physics.BakeMesh(i, false); });
            int n = 0; foreach (var f in use) { if (!f || f.GetComponent<MeshCollider>()) continue; f.gameObject.layer = DriftBall.Layer; f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; if (++n % 20 == 0) await Task.Yield(); } if (!this) return; floorAt = at; made = true;
        }
        finally { making = false; }
    }
    // ---- for the others
    void Tell() { bool still = Ball.velocity.sqrMagnitude < .01f && !Ball.Held, sure = keep.changed || still != wasStill; if (!sure && Time.unscaledTime < netAt) return; netAt = Time.unscaledTime + (still ? .5f : 1 / 15f); if (!sure && !StationNet.Seen(go.transform.position, 120)) return; wasStill = still; keep.changed = false; StationNet.Send(13, sure, Write); }
    void Write(BinaryWriter w) { w.Write(Whose); w.Write(keep.turn); w.Write(StationNet.Time_); w.Write((byte)((Out ? 1 : 0) | (Grown ? 2 : 0) | (Ball.Held ? 4 : 0))); StationNet.Put(w, go.transform.position); StationNet.Half(w, Ball.velocity); StationNet.Half(w, Ball.spin); }
    public static void Heard(int from, BinaryReader r)
    {
        int id = r.ReadInt32(); if (!DrifterBody.I || !StationGame.I) return; bool me = id == StationNet.Me; if (!me && StationNet.Find(id) == null) return; var b = Get(me ? 0 : id); ushort t = r.ReadUInt16(); float age = Mathf.Clamp((StationNet.Time_ - r.ReadInt32()) * .001f, 0, .3f); int f = r.ReadByte(); var at = StationNet.Vec(r); var v = StationNet.Half(r); var s = StationNet.Half(r);
        if (me && !b.Out) return; /* it is in my chest already */ if (!b.keep.Accept(t, from, ref b.owner)) return; bool shown = (f & 1) != 0, held = (f & 4) != 0; if (!shown) { if (from == id) b.go.SetActive(false); return; } if ((f & 2) != 0 != b.Grown) b.Grow((f & 2) != 0); if (!b.go.activeSelf) { b.go.SetActive(true); b.Ball.Put(at); } b.Ball.Follow(held ? at : at + v * age, v, s, held); b.keep.changed = false;
    }
}
