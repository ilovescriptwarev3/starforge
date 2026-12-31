using System; using System.Collections; using System.Collections.Generic; using System.Linq; using UnityEngine; using UnityEngine.InputSystem;
/// Scraprun. The round follows the game's own script (Scraprun3 gamemode.luau) and every trap its own trap script; the numbers come from Data/scraprun.json.
[DefaultExecutionOrder(-60)] public partial class Scraprun : MonoBehaviour
{
    [Serializable] public class Box { public float[] pos, rot, half; [NonSerialized] public bool was; Quaternion q; Vector3 c, h; bool ok; void Get() { if (ok) return; ok = true; q = Quaternion.Inverse(Q(rot)); c = V(pos); h = V(half); } public bool In(Vector3 p, float grow = 0) { Get(); var l = q * (p - c); return Mathf.Abs(l.x) <= h.x + grow && Mathf.Abs(l.y) <= h.y + grow && Mathf.Abs(l.z) <= h.z + grow; } public bool Cross(Vector3 a, Vector3 b, float grow = .2f) { Get(); return StationGame.Crosses(q * (a - c), q * (b - c), h + Vector3.one * grow); } public bool Enter(Vector3 a, Vector3 b) { bool now = Cross(a, b), e = now && !was; was = now && In(b, .2f); return e; } public Vector3 Clamp(Vector3 p) { Get(); var l = q * (p - c); return c + Q(rot) * new Vector3(Mathf.Clamp(l.x, -h.x, h.x), l.y, Mathf.Clamp(l.z, -h.z, h.z)); } }
    [Serializable] public class Zone : Box { public string trap, kind, name, piece, catcher, target, beam; public int team, clear; public Box back; public float[] up; }
    [Serializable] public class Trap { public string name; public int slot; public float seconds; public string[] pieces; [NonSerialized] public List<StationPiece> p = new List<StationPiece>(); [NonSerialized] public bool broken; [NonSerialized] public Coroutine breaking; }
    [Serializable] public class Mover { public string trap, name, kind; public string[] pieces; public float[] pos, rot, scale, up; public Box zone; public float fall; }
    [Serializable] public class Btn { public string trap, action, piece, text; public bool push; public float cooldown, em; public float[] textPos, textFwd, textUp; [NonSerialized] public HandButton b; [NonSerialized] public float ready; }
    [Serializable] public class Ball { public float[] pos; public string piece, trap, kind, name; public float radius, bounce, mass, push; public float[] shove; [NonSerialized] public ScrapBall b; }
    [Serializable] public class Lever { public string trap, action, lever; public float[] pos, rot; [NonSerialized] public Transform t; [NonSerialized] public Quaternion off; [NonSerialized] public bool on; [NonSerialized] public float since; }
    [Serializable] public class Stick { public string trap, drives, piece; public float cone; public float[] pos, rot; [NonSerialized] public Transform t; [NonSerialized] public Quaternion rest; [NonSerialized] public int hand = -1; [NonSerialized] public Vector3 grab; [NonSerialized] public Vector2 tilt; [NonSerialized] public bool edge; }
    [Serializable] public class Gun { public string trap, piece; public int ammo; public float speed; public float[] grab, pos, rot; [NonSerialized] public Transform t; [NonSerialized] public Quaternion rest; [NonSerialized] public int left, hand = -1; [NonSerialized] public float refill; [NonSerialized] public bool fired; }
    [Serializable] public class Bucket { public int live; public float[] pos, rot; [NonSerialized] public float ready; }
    [Serializable] public class Sign { public int gate; public string piece, text; public float[] textPos, fwd, up; [NonSerialized] public GameObject words; }
    [Serializable] public class Gate { public int index; public string door, wall; public float[] ping; [NonSerialized] public int state; [NonSerialized] public float until, nextPing; }
    [Serializable] public class Warn { public string last, over; } [Serializable] public class Text { public string trap, name, color; public float[] pos, fwd, up; public float em; }
    [Serializable] public class Plate { public int team; public string piece; public float[] pos, rot; [NonSerialized] public Vector3 rest, down; [NonSerialized] public float gone; } [Serializable] public class Grip { public string id; public float grip; }
    [Serializable] public class Killer { public string[] pieces; } [Serializable] public class Fall { public Box floor, bounds; public Box[] areas; } [Serializable] public class Pipe : Box { public float[] up; public float strength; }
    [Serializable] public class File_ { public Trap[] traps; public Mover[] movers; public Btn[] buttons; public Ball[] balls; public Zone[] zones; public Lever[] switches; public Stick[] sticks; public Gun[] guns; public Bucket[] buckets; public Sign[] signs; public Gate[] gates; public Warn[] warnings; public Text[] texts; public Plate[] plates; public Grip[] grip; public string[] props; public Killer killer; public Fall fall; public Pipe[] pipes; public string shot, grenade; }
    [Serializable] class Spots { public Spot[] spots; } [Serializable] class Spot { public float[] p; }
    static Vector3 V(float[] a) => a == null || a.Length < 3 ? Vector3.zero : new Vector3(a[0], a[1], a[2]); static Quaternion Q(float[] a) => new Quaternion(a[0], a[1], a[2], a[3]);

    public TextAsset data; public Vector3[] spots; public StationBoard board; public Font font; public Material ink; public static Scraprun I; public File_ D { get; private set; }
    public enum State { WaitingToStart = 1, Countdown = 4, Running = 5, Exit = 10, BeginPlay = 14 } public State state { get; private set; } = State.BeginPlay; public float clock { get; private set; } public float countdown { get; private set; } = -1; public int winner { get; private set; } = -1; public bool Open { get; private set; }
    public int Runners => (S && S.team == 0 && inside ? 1 : 0) + Others(0); public int Scrappers => (S && S.team == 1 && inside ? 1 : 0) + Others(1); static int Others(int team) { int n = 0; if (StationNet.In) foreach (var o in StationNet.Others) if (StationNet.Here(o.id, 1) && o.now.team == team) n++; return n; } public float RoundSeconds => D.traps.Sum(t => t.seconds); public bool Ready { get; private set; }
    readonly Dictionary<string, StationPiece> by = new Dictionary<string, StationPiece>(); StationGame S => StationGame.I; bool inside, mayEnd, trapsOn, requested, nearEnd, invited, finished; float stateTimer = -1; StationSounds.Playing music, voice; static MaterialPropertyBlock block;
    readonly List<Move> moves = new List<Move>(); readonly List<Zone> teams = new List<Zone>(); Zone field1, field2, end, near, entrance, launch, catcher; TextMesh endText;
    StationPiece P(string id) => id != null && by.TryGetValue(id, out var p) ? p : null; Transform Tr(string id) { var p = P(id); return p ? p.transform : null; }

    void Awake()
    {
        I = this; D = JsonUtility.FromJson<File_>(data.text); foreach (var r in gameObject.scene.GetRootGameObjects()) foreach (var p in r.GetComponentsInChildren<StationPiece>(true)) if (p.id != null && p.id.StartsWith("SCRAPRUN|") && !by.ContainsKey(p.id)) by[p.id] = p;
        foreach (var p in by.Values) if (p.TryGetComponent<Renderer>(out var pr) && !pr.enabled) unseen.Add(p);   // the course's invisible walls and floors stay invisible
        foreach (var t in D.traps) foreach (var id in t.pieces) if (P(id)) { t.p.Add(P(id)); P(id).moves = true; } foreach (var g in D.grip) if (P(g.id)) P(g.id).grip = g.grip; foreach (var id in D.props) if (P(id)) { P(id).solid = false; P(id).ballOnly = true; }
        foreach (var m in D.movers) { foreach (var id in m.pieces) if (P(id)) P(id).moves = true; moves.Add(new Move(this, m)); } foreach (var z in D.zones) { if (z.kind == "Team") teams.Add(z); else if (z.kind == "Field1") field1 = z; else if (z.kind == "Field2") field2 = z; else if (z.kind == "End") end = z; else if (z.kind == "NearEnd") near = z; else if (z.kind == "Entrance") entrance = z; else if (z.kind == "Launch") launch = z; else if (z.kind == "Catcher") catcher = z; }
        foreach (var id in new[] { field1.piece, field2.piece, D.gates[0].wall, D.gates[1].wall, D.gates[0].door, D.gates[1].door }.Concat(D.killer.pieces).Concat(D.plates.Select(p => p.piece))) if (P(id)) P(id).moves = true;
        foreach (var g in D.gates) if (P(g.wall)) P(g.wall).solid = true;
        foreach (var b in D.balls) { var p = P(b.piece); if (!p) continue; p.solid = false; b.b = p.gameObject.AddComponent<ScrapBall>(); b.b.radius = b.radius; b.b.bounce = b.bounce; b.b.push = b.push; b.b.home = p.transform.position; b.b.wallSound = b.kind == "Big" || b.kind == "Remote" ? "Play_Scraprun_Large_Ball_Hit" : null; if (b.kind == "Bomb") { b.b.hit = (x, at) => Blast(at); Show(p, false); } }
        foreach (var id in new[] { D.shot, D.grenade }) if (P(id)) { P(id).solid = false; Show(P(id), false); }
        foreach (var x in D.buttons) x.b = Tr(x.piece) ? new HandButton(Tr(x.piece)) : null; foreach (var l in D.switches) { l.t = Tr(l.lever); if (l.t) l.off = l.t.localRotation; } foreach (var s in D.sticks) { s.t = Tr(s.piece); if (s.t) s.rest = s.t.rotation; } foreach (var g in D.guns) { g.t = Tr(g.piece); g.left = g.ammo; if (g.t) g.rest = g.t.rotation; }
        foreach (var p in D.plates) { var t = Tr(p.piece); if (!t) continue; p.rest = t.position; p.down = t.position - Q(p.rot) * Vector3.up; } foreach (var w in D.warnings) { Show(P(w.last), false); Show(P(w.over), false); }
        foreach (var b in D.buttons) if (!string.IsNullOrEmpty(b.text)) Words(b.text, b.textPos, b.textFwd, b.textUp, b.em, Color.white); foreach (var s in D.signs) s.words = Words(s.text, s.textPos, s.fwd, s.up, .25f, Color.white).gameObject; foreach (var t in D.texts) if (t.name == "Congrats") endText = Words("CONGRATULATIONS!", t.pos, t.fwd, t.up, t.em, new Color32(0x2B, 0x81, 0, 255));
        foreach (var g in D.gates) SetGate(g, 0); foreach (var p in D.pipes) DriftRingGravity.Extra.Add(pipe(p)); Switch(State.WaitingToStart); Glow(true);
    }
    [Tooltip("Light on the course's pieces: top faces and undersides. Matched by eye to a recording of the real game.")] public Vector2 courseLight = new Vector2(1.2f, .8f); void OnValidate() { if (Application.isPlaying && D != null) Glow(true); }
    void Glow(bool on) { var b = D.fall.bounds; Shader.SetGlobalVector("_CourseLight", on ? new Vector4(courseLight.x, courseLight.y, 0, 0) : Vector4.zero); Shader.SetGlobalVector("_CourseUp", Q(b.rot) * Vector3.up); Shader.SetGlobalMatrix("_CourseBox", Matrix4x4.TRS(V(b.pos), Q(b.rot), V(b.half) + Vector3.one * 12).inverse); }
    readonly List<DriftRingGravity.Volume> mine = new List<DriftRingGravity.Volume>(); DriftRingGravity.Volume pipe(Pipe p) { var v = new DriftRingGravity.Volume { centre = V(p.pos), half = V(p.half), turn = Q(p.rot), up = V(p.up).normalized, strength = p.strength }; mine.Add(v); return v; }
    void OnDestroy() { if (D != null) Glow(false); foreach (var v in mine) DriftRingGravity.Extra.Remove(v); foreach (var v in loops.Values) v.Stop(); music?.Stop(); if (I == this) I = null; }
    TextMesh Words(string s, float[] pos, float[] fwd, float[] up, float em, Color c)
    {
        var o = new GameObject("Text").AddComponent<TextMesh>(); o.transform.SetParent(transform, false); o.transform.SetPositionAndRotation(V(pos) + V(fwd) * .004f, Quaternion.LookRotation(-V(fwd), V(up))); o.font = font; o.fontSize = 96; o.characterSize = em * 10 / 96; o.anchor = TextAnchor.MiddleCenter; o.alignment = TextAlignment.Center; o.lineSpacing = .945f; o.color = c; o.text = s; var r = o.GetComponent<Renderer>(); r.sharedMaterial = ink; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return o;
    }

    // ---- small helpers
    static void Show(StationPiece p, bool on) { if (p && p.TryGetComponent<Renderer>(out var r)) r.enabled = on; } readonly HashSet<StationPiece> unseen = new HashSet<StationPiece>();
    void Solid(string id, bool on) { var p = P(id); if (p) MovingSolids.Set(p, on); }
    void Field(Zone z, bool on) { Show(P(z.piece), on); Solid(z.piece, on); }
    static void Fade(StationPiece p, float f) { if (!p || !p.TryGetComponent<Renderer>(out var r)) return; if (f >= 1) { r.SetPropertyBlock(null); return; } block ??= new MaterialPropertyBlock(); block.Clear(); block.SetFloat("_Fade", f); r.SetPropertyBlock(block); }
    readonly Dictionary<string, StationSounds.Playing> loops = new Dictionary<string, StationSounds.Playing>(); void Loop(string name, string key, Vector3 at) { Unloop(name); loops[name] = StationSounds.Play(key, at, true); } void Unloop(string name) { if (loops.TryGetValue(name, out var l)) { l.Stop(); loops.Remove(name); } }
    static readonly string[] Lines = { "CheckpointOpened", "NeedMorePlayersAmbient_Flux", "Multiscrap", "RunnerScrapped", "LevelsWillVanishReminder_Flux", "LevelVanished_EarlyMid_Flux", "LevelVanished_Late_Flux", "RunnerDeathGoToCheckpoint", "RunnerDeathPermanent", "LeadRunners_Flux", "LeadScrappers_Flux", "FirstRunnerFinished_Flux" };
    /// The loudspeaker nearest to you.
    Vector3 Speaker() { var at = transform.position; float d = 1e9f; foreach (var t in D.texts) if (t.name == "Speaker") { float q = (V(t.pos) - S.Now).sqrMagnitude; if (q < d) { d = q; at = V(t.pos); } } return at; }
    void Say(int line) => Say(Lines[line]); void Say(string line) { if (!S) return; voice?.Stop(); voice = StationSounds.Play("Play_GameAnnouncer_" + line, Speaker()); }
    void Music(string key, bool loop = false) { music?.Stop(); music = key == null || !S ? null : StationSounds.Play(key, Speaker(), loop); }

    // ---- the round
    void Switch(State s)
    {
        state = s; stateTimer = -1; runSince = Time.time;
        switch (s)
        {
            case State.BeginPlay: clock = 270; stateTimer = 5; break;
            case State.WaitingToStart: requested = false; Field(field1, true); Field(field2, false); winner = -1; ResetRound(); Open = true; clock = 270; break;
            case State.Countdown: InitTraps(); clock = RoundSeconds; countdown = 11; mayEnd = false; StartCoroutine(After(15, () => mayEnd = true)); Say("GetReadyRunners_Flux"); break;
            case State.Running: Field(field1, false); Field(field2, true); Music("Play_Scraprun_GameplayMusic_Loop", true); if (endText) endText.text = "Good Job! You've completed a\npractice round. \n\nFinish a PRIZE MATCH to \nwin rewards!"; StartCoroutine(Vanishing()); break;
            case State.Exit: foreach (var g in D.gates) SetGate(g, 0); clock = RoundSeconds; mayEnd = false; Music("Play_Scraprun_EndStinger"); StartCoroutine(Ending()); Open = false; stateTimer = 25; StartCoroutine(KickOut()); break;
        }
    }
    static IEnumerator After(float t, Action a) { yield return new WaitForSeconds(t); a(); }
    void ResetRound() { foreach (var g in D.gates) SetGate(g, 0); nearEnd = finished = false; foreach (var w in D.warnings) { Show(P(w.last), false); Show(P(w.over), false); } foreach (var l in D.switches) if (l.action != "Cannon") Flip(l, false, false); }
    /// A plate went all the way down (or a test asks).
    public void Begin() { if (state != State.WaitingToStart || !Open) return; if (!echo) Tell(2, 0); Switch(State.Countdown); }
    int gone; IEnumerator Vanishing()
    {
        gone = 0; float past = runFrom; runFrom = 0; for (int i = 0; i < D.traps.Length; i++) { if (past >= D.traps[i].seconds) { past -= D.traps[i].seconds; Break(D.traps[i]); gone++; continue; } yield return new WaitForSeconds(D.traps[i].seconds - past); past = 0; if (state != State.Running) yield break; Break(D.traps[i]); if (i == 1) Say(4); else if (i == 10) Say(5); else if (i == 20) Say(6); gone++; }
    }
    IEnumerator Ending() { foreach (var id in D.killer.pieces) StartCoroutine(FadeOut(P(id))); foreach (var t in D.traps) if (!t.broken) Break(t); yield return new WaitForSeconds(15); foreach (var t in D.traps) Mend(t); foreach (var id in D.killer.pieces) { Fade(P(id), 1); Show(P(id), true); Solid(id, true); } Field(field1, true); trapsOn = false; }
    // 8 s after the end everyone still in the round loses thrusters for 10 s, and is then taken out (BP_ScraprunTeleporterSystem).
    IEnumerator KickOut() { yield return new WaitForSeconds(8); if (!S || S.team < 0 || !inside) yield break; S.noBoost = true; S.player.noGrab = true; float t = 10; while (t > 0 && S.team >= 0) { t -= Time.deltaTime; yield return null; } S.noBoost = false; S.player.noGrab = false; if (S.team >= 0 && inside) Teleport(); }
    void Break(Trap t) { if (t.broken) return; t.broken = true; t.breaking = StartCoroutine(Breaking(t)); }
    const float FadeSeconds = 8; IEnumerator Breaking(Trap t)
    {
        var at = t.p.Count > 0 ? t.p[0].GetComponent<Renderer>().bounds.center : transform.position; Loop("cold " + t.name, "Play_ColdDamage_Loop", at); StationSounds.Play("Play_Scraprun_Trap_Breaking", at); for (float s = 0; s < FadeSeconds; s += Time.deltaTime) { foreach (var p in t.p) if (p) Fade(p, 1 - s / FadeSeconds); yield return null; }
        Unloop("cold " + t.name); foreach (var p in t.p) if (p) { Show(p, false); MovingSolids.Set(p, false); } foreach (var x in loose) if (x.trap == t.name) x.go.SetActive(false); foreach (var b in D.balls) if (b.trap == t.name && b.b) { b.b.frozen = true; Show(P(b.piece), false); }
    }
    IEnumerator FadeOut(StationPiece p) { if (!p) yield break; for (float s = 0; s < FadeSeconds; s += Time.deltaTime) { Fade(p, 1 - s / FadeSeconds); yield return null; } Show(p, false); MovingSolids.Set(p, false); }
    readonly List<(string trap, GameObject go)> loose = new List<(string, GameObject)>();
    void Mend(Trap t)
    {
        t.broken = false; if (t.breaking != null) StopCoroutine(t.breaking); Unloop("cold " + t.name); foreach (var p in t.p) if (p) { Fade(p, 1); if (!unseen.Contains(p)) Show(p, true); MovingSolids.Set(p, true); } foreach (var x in loose) if (x.trap == t.name) x.go.SetActive(true); foreach (var m in moves) if (m.d.trap == t.name) m.Home();
        foreach (var b in D.balls) if (b.trap == t.name && b.b) { b.b.Home(b.kind != "Remote"); Show(P(b.piece), b.kind != "Bomb"); }
    }
    void InitTraps() { trapsOn = true; foreach (var t in D.traps) Mend(t); foreach (var b in D.balls) if (b.b && b.kind == "Plinko") b.b.Home(false); doors.Clear(); nextDoor = 0; }
    void Win(int team) { if (state != State.Running) return; if (!echo) Tell(3, team); winner = team; Switch(State.Exit); }

    void SetGate(Gate g, int s)
    {
        g.state = s; var d = P(g.door); if (d) { var r = d.GetComponent<Renderer>(); block ??= new MaterialPropertyBlock(); for (int i = 0; i < r.sharedMaterials.Length; i++) { var m = r.sharedMaterials[i]; if (!m || !m.HasProperty("_M5")) continue; var v = m.GetVector("_M5"); v.w = s == 1 ? -1 : s == 2 ? 1 : 0; block.Clear(); block.SetVector("_M5", v); r.SetPropertyBlock(block, i); } }
        Solid(g.wall, s != 1); foreach (var x in D.signs) if (x.gate == g.index) { Show(P(x.piece), s == 1); if (x.words) x.words.SetActive(s == 1); } g.until = s == 1 ? Time.time + 15 : 0; g.nextPing = Time.time;
    }
    /// A runner threw a checkpoint lever: that gate stands open for 15 seconds, once a round.
    public void Checkpoint(int i) { var g = D.gates.First(x => x.index == i); if (g.state != 0) return; SetGate(g, 1); Say(0); }

    void Leave(int to)
    {
        int was = S.team; if (was == to) return; S.team = to; if (state != State.Running || was < 0) return; if (was == 0) { if (scrapped++ == 0) StartCoroutine(After(2, () => { Say(scrapped > 3 ? 2 : Runners < 3 ? 10 : 3); scrapped = 0; })); Win(1); } else if (Runners == 0) Win(1);
    }
    int scrapped;
    /// Falling: you lose your team and come out at the spot that belongs to the part you fell from.
    public void Teleport()
    {
        var p = S.Now; int best = -1; for (int i = 0; i < D.fall.areas.Length; i++) if (D.fall.areas[i].In(p, .3f)) best = i; if (best < 0) { float d = 1e18f; for (int i = 0; i < D.fall.areas.Length; i++) { float q = (V(D.fall.areas[i].pos) - p).sqrMagnitude; if (q < d) { d = q; best = i; } } } best = Mathf.Min(best, spots.Length - 1);
        StationSounds.Play("Play_Scraprun_Teleport", p); var at = spots[best]; var pl = S.player; Vector3 up = pl.ringGravity ? pl.ringGravity.Up(at, out _) : Vector3.up; var look = Vector3.ProjectOnPlane(V(D.fall.bounds.pos) - at, up); pl.MoveTo(at, Quaternion.LookRotation(look.sqrMagnitude > .01f ? look : Vector3.ProjectOnPlane(Vector3.forward, up), up)); StationSounds.Play("Play_Scraprun_Teleport", at); Leave(-1); foreach (var z in teams) z.was = z.back.was = false;
    }

    bool preparing; async void Prepare()
    {   // the balls need Unity colliders round them
        preparing = true; int n = 0; foreach (var b in D.balls.Select(b => b.trap).Distinct()) { var t = D.traps.First(x => x.name == b); if (t.p.Count == 0) continue; var box = t.p[0].GetComponent<Renderer>().bounds; foreach (var p in t.p) box.Encapsulate(p.GetComponent<Renderer>().bounds); box.Expand(12); n += await ArenaMatch.Prepare(box); if (!this) return; }
        foreach (var p in by.Values) if (p && MovingSolids.Get(p) is MovingSolids.Solid s && !s.on && p.TryGetComponent<MeshCollider>(out var c)) c.enabled = false; Ready = true; Debug.Log($"Scraprun ready: {by.Count} pieces, {moves.Count} moving, {n} for the balls");
    }

    void Update()
    {
        if (!S || !S.player) return; Vector3 a = S.Last, b = S.Now; float dt = Time.deltaTime; float far = V(D.fall.bounds.pos) == default ? 0 : S.Near(V(D.fall.bounds.pos)); if (!Ready) { if (!preparing && far < 160 && S.player.enabled) Prepare(); }
        bool wasIn = inside; inside = D.fall.bounds.In(b, 45); if (wasIn && !inside && (S.team == 0 || S.team == 1) && !S.arena) { inside = true; Leave(-1); inside = false; }
        if (far < 200) { Tick(dt, a, b); Traps(dt); Hands(dt); Online(); } MovingSolids.Step(S.player, dt); Boards();
    }
    int lastCount = -1, lastClock = -1; float flash;
    void Tick(float dt, Vector3 a, Vector3 b)
    {
        if (stateTimer > 0 && (stateTimer -= dt) <= 0) { Switch(state == State.Exit ? State.BeginPlay : State.WaitingToStart); return; }
        if (countdown > 0) { countdown -= dt; int c = Mathf.CeilToInt(countdown); if (c != lastCount) { lastCount = c; if (c == 10) { StationSounds.Play("Play_10sec_Countdown_SFX_GameStart_Scraprun", Speaker()); Music("Play_Scraprun_10secCountdownMusic"); } } if (countdown <= 0) { countdown = -1; Switch(State.Running); } }
        if (state == State.Running) { clock = Mathf.Max(0, clock - dt); int c = Mathf.CeilToInt(clock); if (c != lastClock) { lastClock = c; if (c == 10) StationSounds.Play("Play_10sec_Countdown_SFX_GameEnd_Scraprun", Speaker()); } if (clock <= 0 && mayEnd) { Win(1); return; } }
        if ((a - b).sqrMagnitude < 100)
        {
            foreach (var z in teams) { if (z.Enter(a, b)) Leave(z.team); else if (S.team == z.team && z.back.Enter(a, b)) Leave(z.clear); else z.back.was = z.back.In(b, .2f); }
            if (D.fall.floor.Cross(a, b)) { Teleport(); return; } if (entrance.Enter(a, b) && !Open && state != State.Running && !invited) { invited = true; Say(1); StartCoroutine(After(120, () => invited = false)); }
            if (state == State.Running && S.team == 0) { if (near.Enter(a, b) && !nearEnd) { nearEnd = true; Say(9); StartCoroutine(Flash(false)); } if (end.Cross(a, b) && !finished) { finished = true; Say(11); StartCoroutine(Flash(true)); Win(0); } }
        }
        foreach (var p in D.plates)
        {   // a plate sinks one metre under the players on it; the fewer there are, the slower
            var t = Tr(p.piece); if (!t) continue; bool on = D.zones.Any(z => z.kind == (p.team == 0 ? "RunnerPlate" : "ScrapperPlate") && (z.In(b, .1f) || StationNet.Heads.Any(h => z.In(h, .1f)))), full = requested || state == State.Countdown || state == State.Running; float speed = p.team == 0 ? on && !full ? .05f : .5f : on && !full ? .125f : .25f; p.gone = Mathf.MoveTowards(p.gone, full || on && state == State.WaitingToStart ? 1 : 0, speed * dt); t.position = Vector3.Lerp(p.rest, p.down, p.gone); if (p.gone >= 1 && !full && state == State.WaitingToStart) { requested = true; Begin(); }
        }
        foreach (var g in D.gates) if (g.state == 1) { if (Time.time >= g.nextPing) { g.nextPing = Time.time + 3; StationSounds.Play("Play_PledgeCore_2_ReadyPing", V(g.ping)); } if (Time.time >= g.until) SetGate(g, 2); }
    }
    IEnumerator Flash(bool over) { for (float t = 0; t < 3; t += 1.5f) { foreach (var w in D.warnings) { Show(P(w.last), !over); Show(P(w.over), over); } yield return new WaitForSeconds(1); foreach (var w in D.warnings) { Show(P(w.last), false); Show(P(w.over), false); } yield return new WaitForSeconds(.5f); } }
    void Boards()
    {
        if (!board) return; bool play = state == State.Running || state == State.Exit; board.Show(play ? StationBoard.Screen.Score : inside ? StationBoard.Screen.Waiting : StationBoard.Screen.Empty); board.Tell(winner == 0 ? 1 : 0, winner == 1 ? 1 : 0, clock, countdown, "", Runners, Scrappers);
    }
}
