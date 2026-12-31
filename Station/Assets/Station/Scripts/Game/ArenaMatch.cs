using System; using System.Collections.Generic; using System.Threading.Tasks; using UnityEngine;
/// One arena. The match follows the game's own Driftball script (driftballcomp gamemode.luau): same states, waits, overtime, mercy rule and launch.
[DefaultExecutionOrder(-20)] public partial class ArenaMatch : MonoBehaviour
{
    public enum State { WaitingToStart = 1, GameBeginEnter = 2, GameBegin = 3, StartCountdown = 4, Running = 5, TeamScoredEnter = 6, TeamScored = 7, NextPointCountdown = 8, GameExit = 10, OvertimeEnter = 11, OvertimeCountdown = 12, OvertimeRunning = 13, BeginPlay = 14 }
    [Serializable] public class Goal { public Vector3 pos, half; public Quaternion turn = Quaternion.identity; [Tooltip("Whose goal it is; the other team scores in it.")] public int owner; }
    [Serializable] public class Gate { public Transform door; public int team; [Tooltip("The frame round this door: its lights count the players on the team.")] public Renderer frame; [NonSerialized] public int shown; }
    // How each mode's own script differs (driftballcomp, driftballtestmode, arena_jakeball, soccer_big and zdrift gamemode.luau)
    [Header("Round")] public float startCount = 10; public float pointCount = 10, overCount = 10, scoredWait = 3, beginWait = 5, lower = .9f, launchSpread = 1, launchSpeed = 30; [Tooltip("Soccer: after a goal the ball floats back to the middle. In the other modes it stays in the goal and the team that was scored on brings it out.")] public bool floatsBack; [Tooltip("The shields in the goal mouths; the game only shows them while play is on.")] public Renderer[] shields = new Renderer[0]; [Tooltip("The scrolling signs round the arena.")] public Renderer[] banners = new Renderer[0];
    public string mode = "Driftball"; public float matchSeconds = 300; public int mercy = 6; public Goal[] goals; public Gate[] gates; public Vector3 ballStart; public float midfield = 8; public DriftBall ball; public StationBoard[] boards; [Tooltip("The game's 'place ball here' sign; the match starts when the ball comes into its box.")] public Renderer sign; public Vector3 startCentre, startHalf = new Vector3(1.02f, 1.63f, 1.02f);
    [Serializable] public class Midfield
    {
        public Renderer wall; [NonSerialized] public bool on; [NonSerialized] public float progress; static MaterialPropertyBlock block;
        /// The game grows the wall from nothing to 0.95 in a second and shrinks it away again (BP_DiscTriggerC); the shader takes four times that value.
        public void Draw(float p) { progress = p; if (!wall) return; wall.enabled = p > 0; block ??= new MaterialPropertyBlock(); block.SetVector("_M3", new Vector4(1, 4 * p, 0, 0)); wall.SetPropertyBlock(block); }
    }
     [Tooltip("Shown to the side that just scored until play restarts.")] public Midfield[] midfields = new Midfield[0]; public GoalShow show; public Vector3 size = new Vector3(60, 30, 90);
    public int[] score = new int[2]; public State state { get; private set; } public float clock { get; private set; }
    float wait = -1, countdown = -1; State next; bool waitForGround, forceOvertime, ready, loading; int seenBounces; DriftRingGravity ring; Vector3 lastBall; string news = "";
    // Shield door: walking through it puts you on that team, walking out past the box behind it takes you off (BP_TeamChangeActor).
    // (the door's x goes through it, z across: the box is the game's own PropBlocker, which also keeps the balls in)
    static readonly Bounds doorBox = new Bounds(new Vector3(0, .868f, 0), new Vector3(.4f, 2.366f, 3.16f)); static readonly Vector3 ClearAt = new Vector3(-5.22f, .92f, .012f), ClearHalf = new Vector3(.213f, 1.73f, 2.18f);
    [Tooltip("CrankshaftAndSpark, SirDimWatt or HowardCosine: the game gives each arena its own announcer.")] public string announcer = "CrankshaftAndSpark"; StationSounds.Playing board, voice, wallHum; bool startedOnce; int lastSec = 999, lastCount = 999;
    // BP_GameSoundManager: what the scoreboards and the announcer say, and when.
    Vector3 BoardAt() { var at = transform.position; float d = 1e9f; foreach (var b in boards) if (b && !b.side) { float q = S.Near(b.transform.position); if (q < d) { d = q; at = b.transform.position; } } return at; }
    void Board(string e) { if (mode == "Soccer" && StationSounds.I && StationSounds.I.Has(e + "@Soccer")) e += "@Soccer"; board = StationSounds.Play(e, BoardAt()); }
    void Say(string line, float after = 0) { if (after > 0) { StartCoroutine(Later(line, after)); return; } voice?.Stop(); voice = StationSounds.Play("Play_GameAnnouncer_" + line + "@" + announcer, BoardAt()); }
    System.Collections.IEnumerator Later(string line, float t) { yield return new WaitForSeconds(t); Say(line); }
    // The first player in starts the waiting music, and 1.5 s later the announcer says hello; the last one out stops it (BP_GameSoundManager).
    StationSounds.Playing music; bool visited; void Quiet() { music?.Stop(); music = null; }
    void Visit(bool here) { if (here == visited) return; visited = here; Quiet(); if (!here) return; if (state <= State.WaitingToStart || state == State.BeginPlay) music = StationSounds.Play("Play_Sports_PreGame_Music_Loop", BoardAt(), true); Say("FirstPlayerEnters", 1.5f); }
    void At(string e) => StationSounds.Play(e, sign ? sign.transform.position : transform.position);
    void StateSounds(State s)
    {
        switch (s)
        {
            case State.GameBeginEnter: At("Play_Tackleball_CenterRing_Ball_Enter"); Say("BallPlacedInGameStartRing", .5f); break;
            case State.StartCountdown: Quiet(); Say("GetReady"); lastCount = 999; break;
            case State.Running: if (startedOnce) Say("PlayResumesAfterGoal"); else { startedOnce = true; At("Play_Tackleball_CenterRing_Ball_Launch"); Say("GameStart"); } break;
            case State.NextPointCountdown: case State.OvertimeCountdown: Say("WaitingForPlayersAfterScore"); lastCount = 999; break;
            case State.GameExit: Quiet(); board?.Stop(); Board("Play_end_game"); Say("GameEnds"); startedOnce = false; break;
            case State.OvertimeEnter: Say("GameEnds"); break; case State.OvertimeRunning: Say("Overtime"); break;
            case State.BeginPlay: lastSec = 999; break; case State.GameBegin: At("Play_Tackleball_CenterRing_Ball_Lock"); break;
        }
    }
    void ClockSounds()
    {
        int c = countdown > 0 ? Mathf.CeilToInt(countdown) : 999; if (c != lastCount) { if (c == 10) { Board(startedOnce ? "Play_10sec_Countdown_SFX_AfterGoal" : "Play_10sec_Countdown_SFX_GameStart"); if (!startedOnce) { At("Play_Tackleball_CenterRing_CountdownCharge"); music = StationSounds.Play("Play_OrionDrift_Sports_10sCountdown_Music", BoardAt()); Say("TenSecondsUntilGameStart"); } } lastCount = c; }
        if (state != State.Running) return; int t = Mathf.CeilToInt(clock); if (t == lastSec) return; lastSec = t; if (t == 61) { Quiet(); music = StationSounds.Play("Play_Sports_LastMinute_Music", BoardAt()); } if (t == 30) Say("ThirtySecondsUntilGameEnds"); else if (t == 17) Say("FifteenSecondsUntilGameEnds"); else if (t == 10) { Board("Play_10sec_Countdown_SFX_GameEnd"); Say("TenSecondsUntilGameEnds"); }
    }
    // The script's own rules for a shot, a clear and a save (gamemode.luau, CheckIfHitIs...).
    float quietUntil; void Struck(DriftBall b)
    {
        if (state != State.Running && state != State.OvertimeRunning || Time.time < quietUntil || S.team < 0) return; int team = S.team; Goal theirs = null, ours = null; foreach (var g in goals) if (g.owner == team) ours = g; else theirs = g; if (theirs == null || ours == null) return;
        Vector3 at = b.transform.position, v = b.velocity; var og = transform.TransformPoint(ours.pos); if (lastSide >= 0 && lastSide != team && (og - at).magnitude < 15 && (og - S.Now).magnitude < 15 && Vector3.Dot(beforeHit.normalized, (og - at).normalized) > .835f) { quietUntil = Time.time + 2; Say("GoalieSave"); } lastSide = team; StartCoroutine(Judge(theirs, S.Now));
    }
    int lastSide = -1; Vector3 beforeHit; System.Collections.IEnumerator Judge(Goal g, Vector3 from)
    {
        yield return new WaitForSeconds(.5f); if (Time.time < quietUntil) yield break; var at = ball.transform.position; var v = ball.velocity; var gp = transform.TransformPoint(g.pos); float far = (at - from).magnitude, toGoal = (gp - at).magnitude; if (v.magnitude <= 4.5f) yield break; float aim = Vector3.Dot(v.normalized, (gp - at).normalized); bool towards = Vector3.Dot(v, gp - transform.position) > 0;
        if (far >= 3 && toGoal <= 30 && aim >= .825f) { quietUntil = Time.time + 2; Say(v.magnitude > 14 ? "EspeciallyGoodShot" : "ShotTakenAtTheGoal"); } else if (far >= 5 && toGoal >= 30 && towards) { quietUntil = Time.time + 2; Say("ALongHitToOtherSide"); }
    }
    StationGame S => StationGame.I; public bool Ready => ready;
    void Start() { ring = S.player.ringGravity; ball.ring = ring; ball.onStruck = b => { Take(); Struck(b); }; ball.onTaken = Take; ball.gameObject.SetActive(false); clock = matchSeconds; Show(); }
    public bool Inside(Vector3 p) { var l = transform.InverseTransformPoint(p); return Mathf.Abs(l.x) < size.x / 2 && Mathf.Abs(l.z) < size.z / 2 && l.y > -6 && l.y < size.y; }
    async void Load()
    {   // The ball needs Unity colliders; only the arena you are near gets them, prepared off the main thread.
        loading = true; var b = new Bounds(transform.position, Vector3.zero); for (int i = 0; i < 8; i++) b.Encapsulate(transform.TransformPoint(new Vector3((i & 1) == 0 ? -size.x / 2 : size.x / 2, (i & 2) == 0 ? -4 : size.y, (i & 4) == 0 ? -size.z / 2 : size.z / 2)));
        int n = await Prepare(b); if (!this) return;
        foreach (var q in gates) if (q.door) { var stop = new GameObject("Ball stop") { layer = DriftBall.Layer }; stop.transform.SetParent(q.door, false); var c = stop.AddComponent<BoxCollider>(); c.center = doorBox.center; c.size = new Vector3(.16f, doorBox.size.y, doorBox.size.z); }
        ball.gameObject.SetActive(true); ready = true; Switch(State.BeginPlay); Debug.Log($"Arena ready: {mode} at {transform.position}, {n} pieces");
    }
    /// Gives the solid pieces in a box Unity colliders for the ball to hit.
    public static async Task<int> Prepare(Bounds b)
    {
        Physics.queriesHitBackfaces = true;
        var use = new List<MeshFilter>(); foreach (var p in FindObjectsByType<StationPiece>(FindObjectsSortMode.None)) if ((p.solid || p.ballOnly) && !p.GetComponent<MeshCollider>() && p.TryGetComponent<Renderer>(out var r) && r.bounds.Intersects(b)) use.Add(p.GetComponent<MeshFilter>());
        var ids = new List<int>(); foreach (var f in use) if (!ids.Contains(f.sharedMesh.GetInstanceID())) ids.Add(f.sharedMesh.GetInstanceID());
        await Task.Run(() => { foreach (var i in ids) Physics.BakeMesh(i, false); });
        foreach (var f in use) if (f && !f.GetComponent<MeshCollider>()) { f.gameObject.layer = DriftBall.Layer; f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; }
        return use.Count;
    }
    void Update()
    {
        if (!S) return; float far = S.Near(transform.position); if (!ready) { if (!loading && far < Mathf.Max(size.x, size.z) * .75f) Load(); return; }
        bool inHere = Inside(S.Now); Visit(inHere); if (inHere) S.arena = this; else if (S.arena == this) S.arena = null;
        foreach (var g in gates) if (g.door) { Vector3 a = g.door.InverseTransformPoint(S.Last), b = g.door.InverseTransformPoint(S.Now); if (StationGame.Crosses(a - doorBox.center, b - doorBox.center, doorBox.extents)) { S.team = g.team; S.teamFrom = this; } else if (S.team == g.team && StationGame.Crosses(a - ClearAt, b - ClearAt, ClearHalf)) { S.team = -1; S.teamFrom = null; } }
        if (S.teamFrom == this && (S.Now - transform.position).magnitude > Mathf.Max(size.x, size.z)) { S.teamFrom = null; if (!Scraprun.I || !Scraprun.I.Inside) S.team = -1; }   // gone without using the door
        if (far > 250 && state == State.WaitingToStart) { ball.frozen = true; return; } if (state == State.WaitingToStart && Mine) ball.frozen = false; beforeHit = ball.velocity; if (Mine) Tick(Time.deltaTime); else Shadow(Time.deltaTime); Online(Time.deltaTime); ClockSounds(); Show();
    }
    public void Tick(float dt)
    {
        if (state == State.Running) { clock = Mathf.Max(0, clock - dt); if (clock <= 0 && !waitForGround) TimerFinished(); }
        if (countdown > 0) { countdown -= dt; if (countdown <= 0) { countdown = -1; CountdownDone(); } } else if (wait > 0) { wait -= dt; if (wait <= 0) { wait = -1; Switch(next); } }
        Float(dt); Vector3 a = lastBall, b = transform.InverseTransformPoint(ball.transform.position); lastBall = b;
        if (state == State.WaitingToStart && !In(a) && In(b)) { Switch(State.GameBeginEnter); return; }
        if ((state == State.NextPointCountdown || state == State.OvertimeCountdown) && (floatsBack ? new Vector2(b.x, b.z).magnitude > 4 : (Mathf.Abs(a.z) > midfield) != (Mathf.Abs(b.z) > midfield)) && !ball.frozen) { countdown = -1; CountdownDone(); }   // crossing midfield skips the wait
        if (waitForGround && ball.Bounces != seenBounces) { waitForGround = false; TimerFinished(true); }
        if ((a - b).sqrMagnitude < 25) foreach (var g in goals) { var q = Quaternion.Inverse(g.turn); if (Into(g, a, b, q)) { Scored(1 - g.owner); break; } }
        if (!ball.frozen && (Mathf.Abs(b.x) > size.x * .6f || Mathf.Abs(b.z) > size.z * .6f || b.y < -8 || b.y > size.y * 1.5f)) { ball.Put(transform.TransformPoint(ballStart)); lastBall = ballStart; }
    }
    // Only a ball flying into the goal counts, not one lying in it or rolling back out.
    static bool Into(Goal g, Vector3 a, Vector3 b, Quaternion q) { Vector3 l = q * (a - g.pos), m = q * (b - g.pos); bool was = Mathf.Abs(l.x) <= g.half.x && Mathf.Abs(l.y) <= g.half.y && Mathf.Abs(l.z) <= g.half.z; return !was && Mathf.Abs(b.z) > Mathf.Abs(a.z) && StationGame.Crosses(l, m, g.half); }
    bool In(Vector3 p) { p -= startCentre; return Mathf.Abs(p.x) < startHalf.x + ball.radius && Mathf.Abs(p.y) < startHalf.y + ball.radius && Mathf.Abs(p.z) < startHalf.z + ball.radius; }
    void Then(State s, float after) { next = s; wait = after; }
    void Switch(State s)
    {
        state = s; wait = -1; StateSounds(s); if (S) if (S.arena == this) S.Refuel(1);   // every change of state hands out the boost refill
        switch (s)
        {
            case State.BeginPlay: glide = -1; score[0] = score[1] = 0; clock = matchSeconds; ball.frozen = false; ball.lastTeam = -1; ball.Put(transform.TransformPoint(ballStart)); lastBall = ballStart; Then(State.WaitingToStart, beginWait); break;
            case State.WaitingToStart: ball.frozen = false; break;
            case State.GameBeginEnter: score[0] = score[1] = 0; clock = matchSeconds; news = ""; Glide(ballStart, 2); Then(State.GameBegin, 3); break;
            case State.GameBegin: Glide(ballStart + Vector3.down * lower, 1); Then(State.StartCountdown, 1); break;
            case State.StartCountdown: ball.frozen = true; ball.velocity = Vector3.zero; countdown = startCount; break;
            case State.Running: news = ""; Wall(-1, false); ball.frozen = false; break;
            case State.TeamScoredEnter: if (floatsBack) Glide(ballStart, 5); Then(State.TeamScored, scoredWait); break;
            case State.TeamScored: if (!floatsBack) ball.frozen = false; Then(State.NextPointCountdown, 1); break;
            case State.NextPointCountdown: ball.frozen = false; countdown = pointCount; break;
            case State.OvertimeEnter: Then(State.OvertimeCountdown, 4); break;
            case State.OvertimeCountdown: ball.frozen = false; countdown = overCount; break;
            case State.OvertimeRunning: news = ""; Wall(-1, false); ball.frozen = false; break;
            case State.GameExit: { int won = score[0] > score[1] ? 0 : score[1] > score[0] ? 1 : -1; if (won >= 0 && ++rounds[won] >= bestOf / 2 + 1) { Finished?.Invoke(this, won); fresh = true; } } waitForGround = forceOvertime = false; ball.frozen = false; countdown = -1; Wall(-1, false); Then(State.BeginPlay, 2); break;
        }
    }
    /// "12 m/s 1pt / from 20m", the scoreboard's own line about the goal.
    string Info(int team) { float far = float.IsNaN(ball.hitFrom.x) ? 0 : (ball.hitFrom - ball.transform.position).magnitude; return $"{Mathf.RoundToInt(ball.velocity.magnitude)}m/s 1pt\nfrom {Mathf.RoundToInt(far)}m"; }
    /// The side that just scored may not touch the ball until it has crossed midfield or the wait is over (the game's Team0/Team1CooldownVolume: canHold off, enemies cannot be grabbed).
    int locked = -1; public static bool Locked => StationGame.I && StationGame.I.arena is var a && a && a.locked >= 0 && a.locked == StationGame.I.team; public static bool NoEnemyGrab { get { if (!Locked) return false; var a = StationGame.I.arena; float z = a.transform.InverseTransformPoint(StationGame.I.Now).z; foreach (var g in a.goals) if (g.owner != a.locked) return g.pos.z * z > 0; return false; } }
    public static readonly Color[] TeamColour = { new Color32(0x9D, 0, 0xEE, 255), new Color32(0, 0xE5, 0x0C, 255) }; public static readonly Color TeamSecond = new Color32(5, 5, 6, 255);
    void Wall(int team, bool on) { locked = on ? team : -1; bool hum = on && midfields.Length > 0; if (hum && wallHum == null) wallHum = StationSounds.Play("Play_Tackleball_MidfieldBarrier_Loop", transform.position, true); else if (!hum && wallHum != null) { wallHum.Stop(); wallHum = null; StationSounds.Play("Stop_Tackleball_MidfieldBarrier_Loop", transform.position); } if (!on && show) show.Stop(); for (int i = 0; i < midfields.Length; i++) midfields[i].on = on && i == team; }
    // The ball drifts to a place while nobody can hit it, and spins up during the countdown (smoothResetBall, addSmoothOffset, addSmoothSpinOverTime).
    Vector3 glideFrom, glideTo; float glide = -1, glideFor = 1; void Glide(Vector3 to, float seconds) { ball.frozen = true; ball.velocity = ball.spin = Vector3.zero; glideFrom = transform.InverseTransformPoint(ball.transform.position); glideTo = to; glide = 0; glideFor = seconds; }
    void Float(float dt)
    {
        if (glide >= 0) { glide = Mathf.Min(1, glide + dt / glideFor); ball.transform.position = transform.TransformPoint(Vector3.Lerp(glideFrom, glideTo, Mathf.SmoothStep(0, 1, glide))); lastBall = transform.InverseTransformPoint(ball.transform.position); if (glide >= 1) glide = -1; }
        if (state == State.StartCountdown && countdown > 0) ball.transform.rotation = Quaternion.AngleAxis(1000 * Mathf.Clamp01(1 - countdown / startCount) * dt, transform.up) * ball.transform.rotation;
    }
    void Hold() { ball.frozen = true; ball.Put(transform.TransformPoint(ballStart)); lastBall = ballStart; }
    void CountdownDone()
    {
        if (state == State.StartCountdown) { ball.frozen = false; Launch(); }
        if (forceOvertime) { forceOvertime = false; Switch(State.OvertimeRunning); return; }
        Switch(state == State.OvertimeCountdown ? State.OvertimeRunning : State.Running);
    }
    void Launch() { float a = UnityEngine.Random.Range(0, 7), b = UnityEngine.Random.Range(0, 7); ball.velocity = Vector3.ClampMagnitude(transform.TransformDirection(new Vector3(-Mathf.Cos(a) * launchSpread, 1, Mathf.Sin(b) * launchSpread)) * launchSpeed, ball.maxSpeed > 0 ? ball.maxSpeed : launchSpeed); }
    void TimerFinished(bool grounded = false)
    {
        if (state == State.Running || state == State.TeamScored || state == State.TeamScoredEnter || state == State.NextPointCountdown)
        {
            if (score[0] == score[1]) { if (state == State.NextPointCountdown) { forceOvertime = true; return; } Switch(state == State.Running ? State.OvertimeRunning : State.OvertimeCountdown); return; }
            if (!grounded) { waitForGround = true; seenBounces = ball.Bounces; return; }   // "keep the ball up": the leaders win once it lands
        }
        Switch(State.GameExit);
    }
    bool fresh; void Scored(int team)
    {
        if (state != State.Running && state != State.OvertimeRunning) return; if (fresh) { fresh = false; rounds[0] = rounds[1] = 0; } score[team]++; GoalBy?.Invoke(this, team); news = Info(team); Wall(team, true); if (show) show.Play(team); StationSounds.Play(mode == "Soccer" ? "Play_Goal_Score@Soccer" : "Play_Goal_Score", ball.transform.position); Say("GoalScored", 1); ball.frozen = true; ball.velocity = Vector3.zero;
        if (state == State.OvertimeRunning || Mathf.Abs(score[0] - score[1]) >= mercy) { Switch(State.GameExit); return; }
        if (waitForGround) { waitForGround = false; Switch(score[0] == score[1] ? State.OvertimeEnter : State.GameExit); return; }
        Switch(State.TeamScoredEnter);
    }
    [NonSerialized] public int showCount = -1; [Tooltip("Players per team, for the door lights.")] public int teamSize = 4, awaySize = 4; [Tooltip("Best of 1, 3 or 5 rounds.")] public int bestOf = 1; [NonSerialized] public int[] rounds = new int[2]; public static event Action<ArenaMatch, int> Finished, GoalBy; public string Name { get { foreach (var b in boards) if (b && !b.side && !string.IsNullOrEmpty(b.arenaName)) return b.arenaName; return mode; } } MaterialPropertyBlock lights;
    // The signs' eight messages, in the picture's own order: THIS IS DRIFTBALL, GOAL!, RETURN TO YOUR SIDE, GAME OVER, OVERTIME, GAME START, PLACE BALL IN CENTER, GO!
    int message = -1; void Signs()
    {
        int n = state switch { State.StartCountdown => 5, State.Running => 7, State.TeamScoredEnter or State.TeamScored => 1, State.NextPointCountdown => 2, State.GameExit => 3, State.OvertimeEnter or State.OvertimeCountdown or State.OvertimeRunning => 4, _ => 0 }; bool play = state == State.Running || state == State.OvertimeRunning; foreach (var s in shields) if (s && s.enabled != play) s.enabled = play; if (n == message) return; message = n;
        foreach (var r in banners) if (r) for (int i = 0; i < r.sharedMaterials.Length; i++) { var m = r.sharedMaterials[i]; if (!m || !m.name.Contains("ScrollingText")) continue; var v = m.GetVector("_M3"); v.y = n * .125f; var b = new MaterialPropertyBlock(); b.SetVector("_M3", v); r.SetPropertyBlock(b, i); }
    }
    // The strip of light slides 0.2 / team size per player; with nobody in, the door is dark.
    void Doors() { foreach (var g in gates) if (g.frame) { int n = showCount >= 0 ? showCount : StationNet.Count(Id, g.team); if (n == g.shown && lights != null) continue; g.shown = n; lights ??= new MaterialPropertyBlock(); lights.SetVector("_M3", new Vector4(1, 1, 0, n * .2f / Mathf.Max(1, g.team == 0 ? teamSize : awaySize))); g.frame.SetPropertyBlock(lights); } }
    void Show()
    {
        Doors(); Signs();
        bool here = S && (Inside(S.Now) || StationGame.watch is Vector3 eye && Inside(eye)); foreach (var m in midfields) { float want = m.on ? .95f : 0; if (m.progress != want || m.wall && m.wall.enabled != want > 0) m.Draw(Mathf.MoveTowards(m.progress, want, .95f * Time.deltaTime)); } if (sign) sign.enabled = state == State.WaitingToStart;
        foreach (var b in boards) if (b) { if (state == State.WaitingToStart || state == State.BeginPlay || state == 0) b.Show(here ? StationBoard.Screen.Waiting : StationBoard.Screen.Empty); else if (state == State.GameBeginEnter || state == State.Running || state == State.GameExit || state == State.OvertimeRunning) b.Show(StationBoard.Screen.Score); b.Tell(score[0], score[1], clock, countdown, news, StationNet.Count(Id, 0), StationNet.Count(Id, 1)); if (b && b.side) b.Rounds(bestOf, rounds[0], rounds[1]); }
    }
    void OnDrawGizmosSelected() { Gizmos.matrix = transform.localToWorldMatrix; Gizmos.color = Color.green; Gizmos.DrawWireCube(Vector3.up * size.y / 2, size); Gizmos.color = Color.red; if (goals != null) foreach (var g in goals) { Gizmos.matrix = transform.localToWorldMatrix * Matrix4x4.TRS(g.pos, g.turn, Vector3.one); Gizmos.DrawWireCube(Vector3.zero, g.half * 2); } }
}
