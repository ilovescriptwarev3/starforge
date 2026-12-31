using System; using System.Collections; using System.Collections.Generic; using System.Linq; using UnityEngine; using UnityEngine.InputSystem;
/// The traps, their buttons and levers, and the things you can hold.
public partial class Scraprun
{
    /// Something a trap moves: turns and slides round the point the game has as its origin, wherever you drag the piece.
    public class Move
    {
        public readonly Mover d; public readonly StationPiece[] p; readonly Vector3[] at; readonly Quaternion[] rot; public Vector3 pivot, slide; public Quaternion frame; public Vector3 axis = Vector3.up; public float angle, speed, turnTo; public float until, begin; public int phase; public bool busy;
        public Move(Scraprun s, Mover m) { d = m; p = m.pieces.Select(s.P).ToArray(); at = p.Select(x => x ? x.transform.position : default).ToArray(); rot = p.Select(x => x ? x.transform.rotation : default).ToArray(); pivot = V(m.pos); frame = Q(m.rot); if (p[0]) { var undo = p[0].transform.rotation * Quaternion.Inverse(p[0].madeRot); pivot = p[0].transform.position + undo * (V(m.pos) - p[0].madePos); frame = undo * frame; } axis = frame * (m.kind == "Door" || m.kind == "Roll" ? Vector3.forward : Vector3.up); }
        public Vector3 Up => frame * Vector3.up;
        public void Draw() { var q = Quaternion.AngleAxis(angle * Mathf.Rad2Deg, axis); for (int i = 0; i < p.Length; i++) if (p[i]) p[i].transform.SetPositionAndRotation(pivot + slide + q * (at[i] - pivot), q * rot[i]); }
        public void Home() { angle = speed = turnTo = 0; slide = default; until = begin = 0; phase = 0; busy = false; Draw(); if (d.kind == "Slime") { Show(p[1], false); Show(p[2], false); if (p[1]) p[1].solid = false; if (p[2]) p[2].solid = false; } }
        public Vector3 Rest(int i) => at[i];
    }
    float spin = 1, spinFast, roll = 1, rollFast, nextDoor, fanUntil, cannonUntil, cannonReady; readonly List<Move> doors = new List<Move>(); bool Broken(string trap) { foreach (var t in D.traps) if (t.name == trap) return t.broken; return false; }
    Move Named(string kind) => moves.First(m => m.d.kind == kind); Vector3 At(string kind) => Named(kind).pivot;

    void Traps(float dt)
    {
        float now = Time.time; foreach (var m in moves)
        {
            if (!m.p[0]) continue; bool broken = Broken(m.d.trap);
            switch (m.d.kind)
            {
                case "Roll": if (trapsOn && !broken) { m.angle += 1.5f * roll * (now < rollFast ? 3 : 1) * dt; m.Draw(); } break;
                case "Spin": if (trapsOn && !broken) { m.angle += 2 * spin * (now < spinFast ? 4 : 1) * dt; m.Draw(); } break;
                case "Fan": if (now < fanUntil) { m.angle -= 250 * Mathf.Deg2Rad * dt; m.Draw(); Blow(m.d.zone, m.Up, 22.5f, dt); } else Unloop("fan"); break;
                case "Axe": if (m.busy && now >= m.begin) { if (now < m.until) { m.angle += 4 * dt; m.Draw(); } else m.busy = false; } break;
                case "Door": m.angle = Mathf.MoveTowards(m.angle, m.turnTo, 1.25f * dt); if (m.busy) { m.Draw(); if (now >= m.begin && m.turnTo != 0) m.turnTo = 0; if (now >= m.until) { m.busy = false; doors.Remove(m); } } break;
                case "Block": if (m.busy) { float want = now < m.begin ? 3 : 0; float y = Mathf.MoveTowards(-Vector3.Dot(m.slide, m.Up), want, 1.75f * dt); m.slide = -m.Up * y; m.Draw(); if (want == 0 && y == 0) m.busy = false; } break;
                case "Hop": Hop(m, broken, now); break; case "Slime": Slime(m, broken, now); break;
            }
        }
        if (trapsOn && !Broken("04 TrapDoor") && now >= nextDoor && state != State.Exit)
        {   // one door at random every second and a half
            var all = moves.Where(m => m.d.kind == "Door" && m.p[0]).ToList(); /* the same door for everyone: picked from the time on the server */ int turn = StationNet.In ? StationNet.Time_ / 1500 : 0; var m = all[StationNet.In ? (int)(((uint)(turn * 2654435761L) >> 7) % (uint)all.Count) : UnityEngine.Random.Range(0, all.Count)]; float step = StationNet.In ? 1.5f - (StationNet.Time_ - turn * 1500) * .001f + .02f : 1.5f; if (doors.Contains(m)) nextDoor = now + (StationNet.In ? step : 1); else { nextDoor = now + step; doors.Add(m); m.busy = true; m.begin = now + 2.25f; m.until = now + 4.5f; var mid = m.Rest(0) - m.pivot; var c = m.p[0].GetComponent<Renderer>().bounds.center - m.pivot; float down = Vector3.Dot(Quaternion.AngleAxis(20, m.axis) * c - c, m.Up); m.turnTo = down <= 0 ? Mathf.PI / 2 : -Mathf.PI / 2; }
        }
        if (now < cannonUntil) Blow(launch, V(launch.up), 135, dt); foreach (var b in D.balls) if (b.b && !b.b.frozen && D.fall.floor.In(b.b.transform.position, b.radius)) { if (b.kind == "Bomb") { b.b.frozen = true; Show(P(b.piece), false); } else b.b.Home(b.kind == "Big"); }
    }
    // The fan and the cannon replace gravity inside their box.
    void Blow(Box z, Vector3 dir, float a, float dt) { var pl = S.player; if (!z.In(S.Now, .1f) || pl.Flying) return; var g = Vector3.zero; if (pl.ringGravity) { var u = pl.ringGravity.Up(S.Now, out float s); g = u * s * .01f; } pl.AddVelocity((dir.normalized * a + g) * dt); }
    bool OnTop(StationPiece p) { var s = MovingSolids.Get(p); if (s == null || !s.on) return false; var pl = S.player; if (pl.Flying) return false; for (int i = 0; i < 2; i++) if (pl.HandTracked(i) && s.Near(pl.HandPosition(i), .13f, out _) < .13f) return true; return s.Near(S.Now - pl.head.up * .5f, .35f, out _) < .35f; }
    static readonly int Fade_ = Shader.PropertyToID("_Fade");
    /// Bunny hop: fades for a second once touched, is gone, and comes back two and a half seconds later.
    void Hop(Move m, bool broken, float now)
    {
        if (broken) { m.phase = 0; return; } var p = m.p[0]; if (m.phase == 0) { if (OnTop(p)) { m.phase = 1; m.begin = now; } return; } float t = now - m.begin; if (m.phase == 1) { Fade(p, Mathf.Lerp(1, .3f, t)); if (t >= 1) { m.phase = 2; Show(p, false); MovingSolids.Set(p, false); } } else if (t >= 3.5f) { m.phase = 0; Fade(p, 1); Show(p, true); MovingSolids.Set(p, true); }
    }
    /// Slime: a blob flies down, spreads over the platform and makes it slippery for three seconds, then the platform is gone for four.
    void Slime(Move m, bool broken, float now)
    {
        if (m.phase == 0 || !m.p[1] || !m.p[2]) return; if (broken) { m.phase = 0; Show(m.p[1], false); Show(m.p[2], false); return; } float t = now - m.begin; var ball = m.p[1].transform; var coat = m.p[2]; var full = coat.madeScale;
        if (m.phase == 1) { ball.position = Vector3.Lerp(V(m.d.up), m.Rest(2), t / .45f); if (t >= .45f) { m.phase = 2; Show(m.p[1], false); Show(coat, true); StationSounds.Play("Play_SlimeSplat", m.Rest(2)); SetGrip(m.p[0], 0); } }
        else if (m.phase == 2) { coat.transform.localScale = full * Mathf.Clamp01((t - .45f) / .075f); if (t >= 3.45f) { m.phase = 3; Show(coat, false); SetGrip(m.p[0], .7f); Show(m.p[0], false); MovingSolids.Set(m.p[0], false); } }
        else if (t >= 7.45f) { m.phase = 0; Show(m.p[0], true); MovingSolids.Set(m.p[0], true); }
    }
    void SetGrip(StationPiece p, float g) { var s = MovingSolids.Get(p); if (s != null) MovingSolids.Grip(S.player.Sim, s, DriftPlayer.SurfaceKind(g, false)); }

    /// What a button, lever or test sets off.
    public void Act(string action)
    {
        float now = Time.time; switch (action)
        {
            case "Axes": { int i = 0; foreach (var m in moves.Where(m => m.d.kind == "Axe").OrderBy(m => m.d.name)) { m.busy = true; m.begin = now + .5f * i; m.until = m.begin + 3; i++; } StationSounds.Play("Play_Scraprun_Spinning_Arms_Fast", At("Axe")); break; }
            case "CloseDoors": foreach (var m in moves) if (m.d.kind == "Block" && m.d.trap == "04 TrapDoor") { m.busy = true; m.begin = now + 5; StationSounds.Play("Play_Scraprun_Panel_Medium_Raise_Loop", m.pivot); } break;
            case "Bomb": Drop(); break; case "Fan": fanUntil = now + 5; Loop("fan", "Play_FanWhirrLoop", At("Fan")); break;
            case "Reverse": break; case "Slime": foreach (var m in moves) if (m.d.kind == "Slime" && m.phase == 0) { m.phase = 1; m.begin = now; Show(m.p[1], true); StationSounds.Play("Play_SlimeShoot", V(m.d.up)); } break;
            case "Plinko": foreach (var b in D.balls) if (b.kind == "Plinko" && b.b && !Broken(b.trap)) b.b.Home(false); break;
            case "BigBall": foreach (var b in D.balls) if (b.kind == "Big" && b.b && !Broken(b.trap)) { b.b.Home(false); b.b.velocity = V(b.shove); } break;
            case "Checkpoint1": Checkpoint(1); break; case "Checkpoint2": Checkpoint(2); break;
            case "Cannon": if (now >= cannonReady) { cannonUntil = now + 1; cannonReady = now + 14; StationSounds.Play("Play_Scraprun_Cannon_Fire", V(launch.pos)); } break;
        }
    }
    public void Press(Btn b)
    {
        b.ready = Time.time + b.cooldown; StationSounds.Play("Play_ChunkySwitch", Tr(b.piece).position); bool rolls = b.trap.StartsWith("07");
        if (b.action == "Faster") { if (rolls) { rollFast = Time.time + 5; StationSounds.Play("Play_Scraprun_Rotisserie_Fast", At("Roll")); } else { spinFast = Time.time + 5; StationSounds.Play("Play_Scraprun_Spinning_Arms_Fast", At("Spin")); } } else if (b.action == "Reverse") { if (rolls) roll = -roll; else { spin = -spin; StationSounds.Play("Play_Scraprun_Spinning_Arms_Reverse", At("Spin")); } } else Act(b.action);
    }
    static readonly Quaternion Thrown = Quaternion.AngleAxis(45, Vector3.right);
    void Flip(Lever l, bool on, bool loud = true) { if (!l.t || l.on == on) return; l.on = on; l.since = Time.time; l.t.localRotation = on ? l.off * Thrown : l.off; if (loud) StationSounds.Play("Play_LightSwitch", l.t.position); }

    // ---- hands (or the mouse without a headset)
    bool Click(Vector3 at, float reach) { var m = Mouse.current; var c = Camera.main; if (!S.player.Flying || m == null || !c || !m.leftButton.wasPressedThisFrame) return false; var r = c.ScreenPointToRay(m.position.ReadValue()); var d = at - r.origin; return d.magnitude < 6 && Vector3.Dot(d, r.direction) > 0 && Vector3.Cross(r.direction, d).magnitude < reach; }
    bool Reach(int i, Vector3 at, float r) => S.player.HandTracked(i) && (S.player.HandPosition(i) - at).sqrMagnitude < r * r;
    void Hands(float dt)
    {
        var pl = S.player; foreach (var b in D.buttons) if (b.b != null && !Broken(b.trap) && b.b.Pressed(pl) && Time.time >= b.ready) { Tell(0, Array.IndexOf(D.buttons, b)); Press(b); }
        foreach (var l in D.switches)
        {
            if (!l.t || Broken(l.trap)) continue; if (l.action == "Cannon" && l.on && Time.time >= cannonReady) Flip(l, false); if (l.on || Time.time - l.since < 1.5f) continue; if (Reach(0, l.t.position, .16f) || Reach(1, l.t.position, .16f) || Click(l.t.position, .3f)) { if (l.action != "Cannon" && (state != State.Running || S.team != 0)) continue; Tell(1, Array.IndexOf(D.switches, l)); Flip(l, true); Act(l.action); }
        }
        foreach (var s in D.sticks) if (s.t) Steer(s, dt); foreach (var g in D.guns) if (g.t) Aim(g, dt); foreach (var b in D.buckets) Refill(b); Grenades(dt);
    }
    void Steer(Stick s, float dt)
    {
        var pl = S.player; var up = s.rest * Vector3.up; var top = s.t.position + s.t.rotation * Vector3.up * .15f; bool broken = Broken(s.trap); if (s.hand < 0 && !broken) { for (int i = 0; i < 2; i++) if (pl.Grip(i) && Reach(i, top, .2f)) { s.hand = i; StationTouch.Grab(i); s.grab = pl.HandPosition(i) - s.t.rotation * Vector3.up * .25f; } if (Click(top, .3f)) s.hand = 2; if (s.hand >= 0) StationSounds.Play("Play_Scraprun_Joystick_Grab", s.t.position); }
        var m = Mouse.current; if (s.hand >= 0 && (broken || s.hand < 2 && (!pl.Grip(s.hand) || !Reach(s.hand, top, .7f)) || s.hand == 2 && (m == null || !m.leftButton.isPressed || !pl.Flying))) s.hand = -1; DrifterBody.Holding(s.hand, 3); var tilt = Vector2.zero; float sin = Mathf.Sin(s.cone * Mathf.Deg2Rad);
        if (s.hand == 2) { var d = m.delta.ReadValue() * .012f; var w = pl.head.right * d.x + Vector3.ProjectOnPlane(pl.head.forward + pl.head.up, up).normalized * d.y; var l = Quaternion.Inverse(s.rest) * w; tilt = s.tilt + new Vector2(l.x, l.z); } else if (s.hand >= 0) { var l = Quaternion.Inverse(s.rest) * (pl.HandPosition(s.hand) - s.grab) / .25f; tilt = new Vector2(l.x, l.z) / sin; }
        tilt = Vector2.ClampMagnitude(tilt, 1); s.tilt = s.hand >= 0 ? tilt : Vector2.MoveTowards(s.tilt, Vector2.zero, 6 * dt); bool edge = s.tilt.magnitude > .97f; if (edge && !s.edge) { StationSounds.Play("Play_Scraprun_Joystick_EdgeHit", s.t.position); if (s.hand < 2) StationTouch.Play("Haptic_KeyRelease1", s.hand); } s.edge = edge;
        var way = new Vector3(s.tilt.x, 0, s.tilt.y); s.t.rotation = s.rest * Quaternion.FromToRotation(Vector3.up, way * sin + Vector3.up * Mathf.Sqrt(1 - Mathf.Min(1, way.sqrMagnitude) * sin * sin)); var world = s.rest * way;
        if (s.drives == "Bomb") { var c = Tr(catcher.catcher); if (c && s.tilt != Vector2.zero) { var by = catcher.Clamp(c.position + world * 4.5f * dt) - c.position; foreach (var id in new[] { catcher.catcher, catcher.target, catcher.beam }) if (Tr(id)) Tr(id).position += by; var bomb = D.balls.First(b => b.kind == "Bomb"); if (bomb.b && bomb.b.frozen) bomb.b.home += by; } }
        else { var b = D.balls.FirstOrDefault(x => x.name == s.drives); if (b?.b) { var u = pl.ringGravity ? pl.ringGravity.Up(b.b.transform.position, out _) : Vector3.up; b.b.drive = Vector3.ProjectOnPlane(world, u) * RemotePull; } }
    }
    [Tooltip("How hard the remote-controlled balls pull, m/s2. The game's own number is not in the files; this is an estimate.")] public float RemotePull = 6;
    void Drop() { var b = D.balls.First(x => x.kind == "Bomb"); if (!b.b || !b.b.frozen || Broken(b.trap)) return; b.b.Home(false); Show(P(b.piece), true); var u = S.player.ringGravity ? S.player.ringGravity.Up(b.b.home, out _) : Vector3.up; b.b.velocity = -u * 7; StationSounds.Play("Play_Scraprun_Bomb_ReleaseAndFall", b.b.home); }
    void Blast(Vector3 at) { var b = D.balls.First(x => x.kind == "Bomb"); if (b.b.frozen) return; b.b.frozen = true; Show(P(b.piece), false); StationSounds.Play("Play_Scraprun_Bomb_Explode", at); Push(at, 0, 7, 10, 10); }
    void Push(Vector3 at, float near, float far, float fast, float slow) { var pl = S.player; if (pl.Flying) return; var d = S.Now - at; float m = d.magnitude; if (m > far || m < 1e-3f) return; pl.AddVelocity(d / m * Mathf.Lerp(fast, slow, Mathf.InverseLerp(near, far, m))); }

    // The guns turn on their stand and shoot three balls before they reload.
    readonly List<ScrapBall> shots = new List<ScrapBall>(); void Aim(Gun g, float dt)
    {
        var pl = S.player; var grip = g.t.position + g.t.rotation * Quaternion.Inverse(g.rest) * (V(g.grab) - V(g.pos)); bool fire = false; if (Broken(g.trap)) { g.hand = -1; return; } if (g.hand < 0) { for (int i = 0; i < 2; i++) if (g.hand < 0 && pl.Grip(i) && Reach(i, grip, .2f)) { g.hand = i; StationTouch.Grab(i); } } else if (!pl.Grip(g.hand) || !Reach(g.hand, grip, .7f)) g.hand = -1; DrifterBody.Holding(g.hand, 3);
        var rest = V(g.pos) - V(g.grab); if (g.hand >= 0) { var to = g.t.position - pl.HandPosition(g.hand); Turn(g, rest, to); fire = pl.Trigger(g.hand) > .6f; } else if (Click(grip, .35f)) { Turn(g, rest, Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue()).direction); fire = true; g.fired = false; }
        if (g.left == 0 && Time.time >= g.refill) g.left = g.ammo; if (fire && !g.fired) { if (g.left > 0) { if (--g.left == 0) g.refill = Time.time + 3; Shoot(g); Tell(4, Array.IndexOf(D.guns, g), default, g.t.rotation * Quaternion.Inverse(g.rest) * (V(g.pos) - V(g.grab))); if (g.hand >= 0) StationTouch.Play("Tether_PullOut", g.hand); } else { StationSounds.Play("Play_LightSwitch", g.t.position); if (g.hand >= 0) StationTouch.Play("LightSwitch3", g.hand); } } g.fired = fire && g.hand >= 0;
    }
    static void Turn(Gun g, Vector3 rest, Vector3 to) { var q = Quaternion.FromToRotation(rest, to); q.ToAngleAxis(out float a, out var ax); if (a > 180) a -= 360; g.t.rotation = Quaternion.AngleAxis(Mathf.Clamp(a, -60, 60), ax) * g.rest; }
    public void Shoot(Gun g)
    {
        var from = P(D.shot); if (!from) return; shots.RemoveAll(x => !x); ScrapBall b = shots.Count < 12 ? null : shots[0]; if (b == null) { var o = Instantiate(from.gameObject, transform); DestroyImmediate(o.GetComponent<StationPiece>()); o.GetComponent<Renderer>().enabled = true; b = o.AddComponent<ScrapBall>(); } else shots.RemoveAt(0);
        shots.Add(b); b.radius = .25f; b.bounce = .5f; b.push = 1; var way = (g.t.rotation * Quaternion.Inverse(g.rest) * (V(g.pos) - V(g.grab))).normalized; b.home = g.t.position + way * .6f; b.Home(false); b.velocity = way * g.speed; b.gameObject.SetActive(true); StationSounds.Play("Play_Scraprun_Cannon_Fire", g.t.position); StartCoroutine(After(6, () => { if (b) b.gameObject.SetActive(false); }));
    }

    // ---- impulse grenades
    class Nade { public Transform t; public Vector3 v; public int hand = -1; public bool thrown; public float born; public Bucket from; } readonly List<Nade> nades = new List<Nade>();
    void Refill(Bucket b)
    {
        if (Broken("23 EndTrap") || nades.Any(n => n.from == b && !n.thrown && n.hand < 0) || nades.Count >= b.live || Time.time < b.ready) return; var from = P(D.grenade); if (!from) return; var o = Instantiate(from.gameObject, transform); DestroyImmediate(o.GetComponent<StationPiece>()); o.GetComponent<Renderer>().enabled = true; o.transform.SetPositionAndRotation(V(b.pos) + Q(b.rot) * Vector3.up * .25f, Q(b.rot)); nades.Add(new Nade { t = o.transform, from = b, born = Time.time });
    }
    void Grenades(float dt)
    {
        var pl = S.player; for (int k = nades.Count - 1; k >= 0; k--)
        {
            var n = nades[k]; if (!n.t) { nades.RemoveAt(k); continue; } if (Broken("23 EndTrap") && !n.thrown && n.hand < 0) { Destroy(n.t.gameObject); nades.RemoveAt(k); continue; }
            if (n.hand >= 0) { if (pl.Grip(n.hand)) { n.t.position = pl.HandPosition(n.hand) + pl.HandRotation(n.hand) * new Vector3(0, -.05f, .08f); continue; } n.v = pl.HandVelocity(n.hand); StationTouch.Play("Grenade_Throw", n.hand); Throw(n); Tell(5, 0, n.t.position, n.v); }
            else if (!n.thrown) { DrifterBody.Holding(n.hand, 3); for (int i = 0; i < 2; i++) if (pl.Grip(i) && Reach(i, n.t.position, .2f)) { n.hand = i; n.from.ready = Time.time + 5; StationTouch.Grab(i); } if (Click(n.t.position, .3f)) { n.from.ready = Time.time + 5; n.t.position = pl.Eye + pl.head.forward * .5f; n.v = pl.head.forward * 12; Throw(n); Tell(5, 0, n.t.position, n.v); } continue; }
            var at = n.t.position; if (pl.ringGravity) { var u = pl.ringGravity.Up(at, out float g); n.v -= u * g * .01f * .8f * dt; } var by = n.v * dt; bool boom = Time.time - n.born > 10; if (Physics.SphereCast(at, .1f, by.normalized, out var w, by.magnitude, 1 << DriftBall.Layer)) { at = w.point; boom = true; } else at += by; n.t.position = at; if (!boom) continue; StationSounds.Play("Play_Grenade_Impulse_Explosion", at); StationTouch.PlayAt("Grenade_Impulse_Explosion", at, 1, 4, 1, .2f); Push(at, 1, 4, 8, 1); Destroy(n.t.gameObject); nades.RemoveAt(k);
        }
    }
    static void Throw(Nade n) { n.hand = -1; n.thrown = true; n.born = Time.time; StationSounds.Play("Play_Grenade_Throw", n.t.position); }
}
