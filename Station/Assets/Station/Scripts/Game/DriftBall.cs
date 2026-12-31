using UnityEngine;
/// The Driftball ball. Bounce, spin, drag and rolling follow the game's own ball maths (its "Daish" bounce); BP_JakeBall's numbers, in metres.
public class DriftBall : MonoBehaviour
{
    public float radius = .1775f, maxSpeed = 19, gravity = .7f, restitution = .55f, drag = .01f, maxDrag = .63f, rolling = .2f, friction = .5f;
    public Vector3 velocity, spin; public bool frozen; public int lastTeam = -1; public System.Action<DriftBall> onHit; [HideInInspector] public Vector3 hitFrom = new Vector3(float.NaN, 0, 0); [HideInInspector] public DriftRingGravity ring; public const int Layer = 30; public int Bounces { get; private set; }
    bool isRolling; Vector3 rollNormal; int held = -1; float bounceAt;
    static readonly AnimationCurve bySpeed = new AnimationCurve(new Keyframe(0, 1, 0, 0), new Keyframe(4, 1, 0, -.031891555f), new Keyframe(20, .6375f, -.028815018f, -.028815018f));
    Vector3 G(Vector3 p) { if (!ring) return Vector3.down * 5.5f * gravity; var u = ring.Up(p, out float g); return -u * (g * .01f * gravity); }
    public void Put(Vector3 p) { off = Vector3.zero; transform.position = p; velocity = spin = Vector3.zero; isRolling = false; held = -1; }
    void Update() { Hands(); if (!frozen && held < 0 && !wait) Step(Mathf.Min(Time.deltaTime, .1f)); if (off != Vector3.zero) { var by = off * (1 - Mathf.Exp(-14 * Time.deltaTime)); if (held >= 0 || off.sqrMagnitude < 1e-7f) off = Vector3.zero; else { transform.position += by; off -= by; } } Whoosh(); }
    /// Someone else looks after this ball: go where they say, without a jump. Between two messages it flies on by itself.
    [System.NonSerialized] public bool wait; /* the floor under it is not there yet */ public void Hold(int hand) { held = hand; isRolling = false; StationTouch.Grab(hand); } public void Throw(Vector3 v) { held = -1; velocity = v; }
    Vector3 off; public bool Held => held >= 0; public System.Action onTaken; public void Follow(Vector3 at, Vector3 v, Vector3 s, bool still) { held = -1; off = at - transform.position; if (off.sqrMagnitude > 4) { transform.position = at; off = Vector3.zero; } velocity = v; spin = s; frozen = still; isRolling = false; }
    // The ball's own sound in flight; louder the faster it goes (the game drives it with RTPC_Ball_Speed).
    StationSounds.Playing air; void Whoosh()
    {
        float v = frozen || held >= 0 ? 0 : Mathf.Clamp01(velocity.magnitude / 19); bool near = StationGame.I && StationGame.I.Near(transform.position) < 50; if (v < .05f || !near) { air?.Stop(); air = null; return; }
        if (air == null || air.on.Count == 0) air = StationSounds.Play("Play_Ball_Movement_Loop", transform.position, true); foreach (var (s, c) in air.on) if (s && s.clip == c) { s.transform.position = transform.position; s.volume = v * v * .5f * StationSounds.Sfx; }
    }
    void OnDisable() { air?.Stop(); air = null; }
    public void Step(float dt)
    {
        int n = Mathf.Max(1, Mathf.CeilToInt(dt * 120)); float h = dt / n;
        for (int i = 0; i < n; i++)
        {
            var p = transform.position; var acc = G(p); float sp = velocity.magnitude; if (sp > .003f && drag > 0) acc -= velocity / sp * Mathf.Min(sp * drag, maxDrag);
            var v1 = Limit(velocity + acc * h); var move = (velocity + v1) * (.5f * h); velocity = v1; float left = 1; bool touched = false;
            for (int k = 0; k < 4 && left > 1e-4f; k++)
            {
                float d = move.magnitude * left; if (d < 1e-7f) break; if (!Physics.SphereCast(p, radius, move.normalized, out var hit, d + .002f, 1 << Layer, QueryTriggerInteraction.Ignore)) { p += move.normalized * d; break; }
                float go = Mathf.Max(0, hit.distance - .002f); p += move.normalized * Mathf.Min(go, d); left *= 1 - Mathf.Clamp01(go / d); touched = true; this.touched?.Invoke(hit.collider); Bounce(hit.normal); move = velocity * h; if (isRolling) { velocity = Roll(velocity, hit.normal, acc, h * left); move = velocity * h; }
            }
            // Sweeps ignore what they already touch, so push the ball out of anything it is in, and never let its centre cross a surface.
            for (int k = 0; k < 4; k++) { int m = Physics.OverlapSphereNonAlloc(p, radius, near, 1 << Layer); bool out_ = true; for (int j = 0; j < m; j++) if (Physics.ComputePenetration(Shape, p, Quaternion.identity, near[j], near[j].transform.position, near[j].transform.rotation, out var dir, out float deep) && deep > 1e-5f) { this.touched?.Invoke(near[j]); p += dir * (deep + .0005f); out_ = false; if (Vector3.Dot(velocity, dir) < -.01f) { touched = true; Bounce(dir); } } if (out_) break; }
            var was = transform.position; if (Physics.Linecast(was, p, out var wall, 1 << Layer)) { p = was; touched = true; Bounce(wall.normal); }
            if (!touched && isRolling && !Physics.Raycast(p, -rollNormal, radius + .05f, 1 << Layer)) isRolling = false; foreach (var pad in StationGame.pads) if (pad.kind == StationPad.Kind.BoostPad || pad.kind == StationPad.Kind.ZDriftBoost) pad.Ball(transform.position, p, radius, ref velocity);
            transform.position = p; float w = spin.magnitude; if (w > 1e-4f) { transform.rotation = Quaternion.AngleAxis(w * Mathf.Rad2Deg * h, spin / w) * transform.rotation; spin *= Mathf.Max(0, 1 - .01f * h); }
        }
    }
    static readonly Collider[] near = new Collider[24]; SphereCollider shape; SphereCollider Shape { get { if (!shape) { var g = new GameObject("Ball shape") { hideFlags = HideFlags.HideAndDontSave }; g.layer = 2; g.transform.position = Vector3.up * 1e4f; shape = g.AddComponent<SphereCollider>(); shape.isTrigger = true; } shape.radius = radius; return shape; } }
    void OnDestroy() { if (shape) Destroy(shape.gameObject); }
    Vector3 Limit(Vector3 v) => maxSpeed > 0 ? Vector3.ClampMagnitude(v, maxSpeed) : v;
    Vector3 Roll(Vector3 v, Vector3 n, Vector3 g, float h) { float s = v.magnitude, loss = Mathf.Max(0, -Vector3.Dot(g, n)) * rolling * h; return s <= loss ? Vector3.zero : v * (1 - loss / s); }
    void Bounce(Vector3 n)
    {
        float dot = Vector3.Dot(n, velocity); if (dot > 0) { n = -n; dot = -dot; } Bounces++; if (-dot > .15f && Time.time - bounceAt > .06f) { bounceAt = Time.time; float cm = -dot * 100; StationSounds.Play("Play_Ball_Collision@" + (small ? "Z" : "") + (cm < 171 ? 0 : cm < 380 ? 1 : cm < 580 ? 2 : cm < 782 ? 3 : 4), transform.position); } var vt = velocity - n * dot; float e = restitution * bySpeed.Evaluate(Mathf.Min(20, -dot)); var up = n * (-dot * e);
        isRolling = isRolling && Vector3.Dot(n, rollNormal) > .9848f || up.magnitude < .5f; if (isRolling) { rollNormal = n; up = Vector3.zero; }
        float impact = up.magnitude - dot; var ns = n * Vector3.Dot(spin, n); var st = spin - ns; float decay = .011f * impact * 100; ns = decay <= ns.magnitude ? ns - ns.normalized * decay : Vector3.zero;
        var sv = Vector3.Cross(st, n); var rel = vt - sv * radius;
        if (friction * impact >= rel.magnitude * 2 / 7) { vt = sv * (radius * 2 / 7) + vt * (5f / 7); spin = Vector3.Cross(n, vt).normalized * (vt.magnitude / radius); }
        else { var rd = rel.normalized; vt -= rd * (friction * impact); spin = st + Vector3.Cross(n, rd).normalized * (2.5f / radius * friction * impact); }
        spin += ns; velocity = Limit(up + vt);
    }
    [Tooltip("ZDrift's ball can be held and thrown. The Driftball and soccer balls can only be hit, as in the game.")] public bool canHold; [Tooltip("How much faster a throw leaves your hand.")] public float throwBoost = 1; [Tooltip("Uses the small ball's sounds")] public bool small;
    // C_PropHitHandSpeedRestitutionCurve: up to 10% extra for fast hands (metres per second of the hand against the body).
    static readonly AnimationCurve handBoost = Lines((0, 1), (1, 1), (2, 1.0016f), (3, 1.006f), (4, 1.0163f), (5, 1.037f), (6, 1.07f), (7, 1.1f), (12, 1.1f));
    static AnimationCurve Lines(params (float t, float v)[] k) { var c = new AnimationCurve(); for (int i = 0; i < k.Length; i++) { float a = i > 0 ? (k[i].v - k[i - 1].v) / (k[i].t - k[i - 1].t) : 0, b = i < k.Length - 1 ? (k[i + 1].v - k[i].v) / (k[i + 1].t - k[i].t) : 0; c.AddKey(new Keyframe(k[i].t, k[i].v, a, b)); } return c; }
    // Contact boxes from the game: a hand is a flat paddle 21 x 12 cm, the head an 16 cm cube, the body 22 x 38 x 24 cm. Unity axes: x = palm, y = up, z = fingers.
    static readonly Vector3 HandBox = new Vector3(.001f, .06f, .105f), HeadBox = Vector3.one * .08f, BodyBox = new Vector3(.19f, .12f, .11f);
    struct Contact { public Vector3 p; public Quaternion q; public bool on, touching; } readonly Contact[] was = new Contact[4]; float soundAt;
    float struck, pushed;
    void Hands()
    {
        var s = StationGame.I; if (!s) return; var pl = s.player; float dt = Mathf.Max(.0001f, Time.deltaTime); var body = pl.Flying ? (s.Now - s.Last) / dt : pl.Velocity;
        for (int i = 0; i < 2 && !pl.Flying; i++)
        {
            if (!pl.HandTracked(i)) { was[i].on = false; continue; } var h = pl.HandPosition(i); if (canHold && held == i) { if (pl.Grip(i) && !frozen) { DrifterBody.Holding(i, 2); transform.position = h + (transform.position - h).normalized * radius * .9f; velocity = pl.HandVelocity(i); } else { held = -1; hitFrom = transform.position; velocity = Limit(pl.HandVelocity(i) * throwBoost); spin = Vector3.zero; } lastTeam = s.team; continue; }
            if (canHold && held < 0 && !frozen && !ArenaMatch.Locked && pl.Grip(i) && (transform.position - h).magnitude < radius + .085f) { held = i; onTaken?.Invoke(); StationTouch.Grab(i); isRolling = false; onHit?.Invoke(this); continue; }
            struck = pushed = 0; Touch(i, h, pl.HandRotation(i), HandBox, pl.HandVelocity(i) - body, body, s, i); StationTouch.Ball(i, was[i].touching, struck, pushed / dt);
        }
        Touch(2, s.Now, pl.head.rotation, HeadBox, Vector3.zero, body, s, -1); var up = pl.head.up; Touch(3, s.Now - up * .35f, Quaternion.LookRotation(Vector3.ProjectOnPlane(pl.head.forward, up).sqrMagnitude > .01f ? Vector3.ProjectOnPlane(pl.head.forward, up) : pl.head.right, up), BodyBox, Vector3.zero, body, s, -1);
    }
    void Touch(int k, Vector3 p, Quaternion q, Vector3 box, Vector3 hand, Vector3 pawn, StationGame s, int side)
    {
        var o = was[k]; was[k] = new Contact { p = p, q = q, on = true }; if (!o.on || (p - o.p).sqrMagnitude > 9 || held >= 0 || ArenaMatch.Locked) return; if ((transform.position - p).sqrMagnitude > 9) return;
        // sweep the box against the ball over this frame
        for (int i = 0; i <= 8; i++)
        {
            float t = i / 8f; var bp = Vector3.Lerp(o.p, p, t); var bq = Quaternion.Slerp(o.q, q, t); var l = Quaternion.Inverse(bq) * (transform.position - bp); var c = new Vector3(Mathf.Clamp(l.x, -box.x, box.x), Mathf.Clamp(l.y, -box.y, box.y), Mathf.Clamp(l.z, -box.z, box.z)); if ((l - c).sqrMagnitude > radius * radius) continue;
            was[k].touching = true; var n = (l - c).sqrMagnitude > 1e-10f ? l - c : l; Vector3 a = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z)); n = a.x > a.y && a.x > a.z ? new Vector3(Mathf.Sign(n.x), 0, 0) : a.y > a.z ? new Vector3(0, Mathf.Sign(n.y), 0) : new Vector3(0, 0, Mathf.Sign(n.z)); if (frozen) return; bool hit = Hit(bq * -n, hand, pawn, transform.position - p, out var rel);
            if (hit) { if (s.team >= 0 || k < 2) lastTeam = s.team; if (!o.touching && Time.time - soundAt > .25f) { soundAt = Time.time; float v = Mathf.Clamp01(rel.magnitude / 9.6f) * .96f + .04f; StationSounds.Play("Play_Ball_Player_Hand_Hit@" + (small ? "Z" : "") + (v < .17f ? 0 : v < .33f ? 1 : v < .52f ? 2 : v < .75f ? 3 : 4), transform.position); } struck = rel.magnitude * 100; }
            var np = bp + (transform.position - bp); float gap = radius - (l - c).magnitude; if (gap > 0 && !Physics.SphereCast(transform.position, radius * .95f, bq * n, out _, gap, 1 << Layer) && !Physics.Linecast(transform.position, transform.position + bq * n * (gap + radius * .9f), 1 << Layer) /* a cast that starts in a wall does not see it: a hand must not press the ball through */) { transform.position = np + bq * n * gap; pushed = gap * 100; } return;
        }
    }
    /// ABallSimManager::SolveContact. n points from the ball to the paddle; hand is the hand's speed against the body, pawn the body's own.
    public bool Hit(Vector3 n, Vector3 hand, Vector3 pawn, Vector3 fromHand, out Vector3 rel)
    {
        var with = hand + pawn; float hs = hand.magnitude, ws = with.magnitude, shared = Mathf.Min(ws, hs); var paddle = with.normalized * (ws - shared + shared * handBoost.Evaluate(hs)); if (Vector3.Dot(paddle, fromHand) < 0) paddle = with;
        var r = paddle - velocity; float ns = Vector3.Dot(n, r); rel = Vector3.zero; if (ns >= 0) return false; var np = n * ns; var tan = r - np; float ts = Mathf.Max(1e-5f, tan.magnitude); var v = velocity + np + tan * (Mathf.Clamp(-ns / ts, .4f, 1) * .5f); v = Vector3.ClampMagnitude(v, 18); rel = v - velocity;
        var arm = -fromHand.normalized * radius; var ad = arm.normalized; var slide = with - velocity; slide -= ad * Vector3.Dot(ad, slide); var axis = Vector3.Cross(arm, slide).normalized; float want = slide.magnitude / radius; if (want <= spin.magnitude) spin += axis * ((want - Vector3.Dot(spin, axis)) * .525f); else spin = axis * want; spin = Vector3.ClampMagnitude(spin, 12.566f);
        hitFrom = transform.position; velocity = Limit(v); isRolling = false; off = Vector3.zero; onHit?.Invoke(this); onStruck?.Invoke(this); return true;
    }
    public System.Action<DriftBall> onStruck; public System.Action<Collider> touched;
}
