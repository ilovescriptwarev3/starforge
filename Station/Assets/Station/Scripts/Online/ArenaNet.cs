using System; using System.Collections.Generic; using System.IO; using UnityEngine;
/// One ball and what belongs to it is looked after by one person at a time: whoever touched it last. They work out where it goes, the score and the clock, and tell the others; the others' balls follow. Touching the ball takes it over at once, so your own hits never wait for the network.
public struct Keeper
{
    public ushort turn; public float idle, next; public bool changed;
    /// Is this newer than what I know? With two at the same moment the one who came into the room first wins.
    public bool Accept(ushort t, int from, ref int owner) { short d = (short)(t - turn); if (d < 0 || d == 0 && owner != 0 && owner != from && owner < from) return false; turn = t; owner = from; idle = 0; return true; }
}
public partial class ArenaMatch
{
    public static readonly List<ArenaMatch> All = new List<ArenaMatch>(); int id; public int Id => id != 0 ? id : id = StationNet.IdOf(transform.position); /// An arena out of the level editor: its number comes from its name in the level, the same on every machine.
    public void Called(string key) { unchecked { int h = 23; foreach (char c in key) h = h * 31 + c; id = h is 0 or 1 ? 2 : h; } } [NonSerialized] public int owner; Keeper keep; int rules; State told; int toldScore; float netAt; Vector3 toldAt;
    public bool Mine => !StationNet.In || owner == StationNet.Me; public void Owner(int who) { owner = who; keep.idle = 0; if (who == 0 && !StationNet.In) keep.turn = 0; }
    void OnEnable() { if (!All.Contains(this)) All.Add(this); } void OnDisable() { Quiet(); All.Remove(this); }
    int Rules => HashCode.Combine(matchSeconds, bestOf, mercy);
    /// The ball is mine now.
    public void Take() { if (!StationNet.In || !ready || owner == StationNet.Me) return; keep.turn++; owner = StationNet.Me; keep.changed = true; rules = Rules; }
    void Online(float dt)
    {
        if (!StationNet.In) { owner = 0; return; } if (rules == 0) rules = Rules; else if (rules != Rules) { rules = Rules; Take(); keep.changed = true; }
        if (owner == 0 || !StationNet.Here(owner, Id)) { keep.idle += dt; if (keep.idle > 1.5f && owner != StationNet.Me && StationNet.First(Id)) Take(); } else keep.idle = 0; if (owner != StationNet.Me) return;
        bool sure = keep.changed || told != state || toldScore != score[0] * 100 + score[1] || ball.frozen && glide < 0 && (ball.transform.position - toldAt).sqrMagnitude > .0025f /* a ball that lies still was put somewhere else */; bool quick = ball.velocity.sqrMagnitude > .01f && !ball.frozen || glide >= 0 || ball.Held; if (!sure && Time.unscaledTime < netAt) return; netAt = Time.unscaledTime + (quick ? 1 / 15f : .5f); if (!sure && !StationNet.Seen(transform.position, 120)) return; told = state; toldScore = score[0] * 100 + score[1]; toldAt = ball.transform.position; keep.changed = false; StationNet.Send(3, sure, Write);
    }
    void Write(BinaryWriter w)
    {
        w.Write(Id); w.Write(keep.turn); w.Write(StationNet.Time_); w.Write((byte)state); w.Write((byte)next); w.Write((byte)score[0]); w.Write((byte)score[1]); w.Write((byte)rounds[0]); w.Write((byte)rounds[1]); w.Write((byte)bestOf); w.Write((byte)Mathf.Clamp(mercy, 0, 255)); w.Write(matchSeconds); w.Write(clock); w.Write(wait); w.Write(countdown); w.Write((sbyte)ball.lastTeam);
        w.Write((byte)((ball.frozen ? 1 : 0) | (ball.Held ? 2 : 0) | (waitForGround ? 4 : 0) | (forceOvertime ? 8 : 0) | (fresh ? 16 : 0) | (startedOnce ? 32 : 0))); StationNet.Put(w, ball.transform.position); StationNet.Half(w, ball.velocity); StationNet.Half(w, ball.spin); StationNet.Put(w, float.IsNaN(ball.hitFrom.x) ? ball.transform.position : ball.hitFrom);
    }
    public void Read(int from, BinaryReader r)
    {
        ushort t = r.ReadUInt16(); if (!ready || !keep.Accept(t, from, ref owner)) return; float age = Mathf.Clamp((StationNet.Time_ - r.ReadInt32()) * .001f, 0, .3f); var s = (State)r.ReadByte(); next = (State)r.ReadByte(); int a = r.ReadByte(), b = r.ReadByte(); rounds[0] = r.ReadByte(); rounds[1] = r.ReadByte(); bestOf = Mathf.Max(1, (int)r.ReadByte()); mercy = r.ReadByte(); matchSeconds = r.ReadSingle(); rules = Rules; float c = r.ReadSingle(); wait = r.ReadSingle(); float down = r.ReadSingle(); ball.lastTeam = r.ReadSByte(); int f = r.ReadByte(); var at = StationNet.Vec(r); var v = StationNet.Half(r); var spin = StationNet.Half(r); ball.hitFrom = StationNet.Vec(r);
        waitForGround = (f & 4) != 0; forceOvertime = (f & 8) != 0; fresh = (f & 16) != 0; if (s != State.Running && s != State.OvertimeRunning) startedOnce = (f & 32) != 0; seenBounces = ball.Bounces; glide = -1; clock = c; countdown = down; bool still = (f & 3) != 0; ball.Follow(still ? at : at + v * age, v, spin, still);
        int team = a > score[0] ? 0 : b > score[1] ? 1 : -1; bool goal = team >= 0 && a + b == score[0] + score[1] + 1 && (state == State.Running || state == State.OvertimeRunning); score[0] = a; score[1] = b;
        if (goal) { GoalBy?.Invoke(this, team); news = Info(team); Wall(team, true); if (show) show.Play(team); StationSounds.Play(mode == "Soccer" ? "Play_Goal_Score@Soccer" : "Play_Goal_Score", ball.transform.position); Say("GoalScored", 1); }
        if (locked < 0 && !floatsBack && s is State.TeamScoredEnter or State.TeamScored or State.NextPointCountdown) { float z = transform.InverseTransformPoint(at).z; if (locked < 0 && Mathf.Abs(z) > midfield) foreach (var q in goals) if (q.pos.z * z > 0) { Wall(1 - q.owner, true); break; } }   // came in after the goal: the ball still lies on that side
        if (s == state) return; state = s; StateSounds(s); if (S && S.arena == this) S.Refuel(1); if (s == State.BeginPlay || s == State.GameBeginEnter) news = ""; if (s == State.Running || s == State.OvertimeRunning || s == State.GameExit) { if (s != State.GameExit) news = ""; Wall(-1, false); } if (s == State.GameExit && fresh) Finished?.Invoke(this, score[0] > score[1] ? 0 : 1);
    }
    /// Between two messages the clocks run on by themselves.
    void Shadow(float dt) { if (state == State.Running) clock = Mathf.Max(0, clock - dt); if (countdown > 0) countdown = Mathf.Max(.01f, countdown - dt); lastBall = transform.InverseTransformPoint(ball.transform.position); }
}
public partial class Volleyball
{
    public static readonly List<Volleyball> All = new List<Volleyball>(); int id; public int Id => id != 0 ? id : id = StationNet.IdOf(transform.position); [NonSerialized] public int owner; Keeper keep; float netAt; public bool Mine => !StationNet.In || owner == StationNet.Me; public void Owner(int who) { owner = who; keep.idle = 0; if (who == 0 && !StationNet.In) keep.turn = 0; }
    void OnEnable() { if (!All.Contains(this)) All.Add(this); } void OnDisable() => All.Remove(this);
    void Take(bool left) { if (!StationNet.In || owner == StationNet.Me) return; keep.turn++; owner = StationNet.Me; keep.changed = true; if (left && Ball.frozen) StartCoroutine(Place(onTee >= 0 ? onTee : 0)); }
    int toldTiles = -1; void Online(float dt)
    {
        if (!StationNet.In) { owner = 0; return; } if (owner == 0 || !StationNet.Here(owner, Id)) { keep.idle += dt; if (keep.idle > 1.5f && owner != StationNet.Me && StationNet.First(Id)) Take(true); } else keep.idle = 0; if (owner != StationNet.Me) return;
        int n = Broken * 8 + onTee; bool sure = keep.changed || n != toldTiles; if (!sure && Time.unscaledTime < netAt) return; netAt = Time.unscaledTime + (Ball.frozen ? .5f : 1 / 15f); if (!sure && !StationNet.Seen(transform.position, 80)) return; toldTiles = n; keep.changed = false; StationNet.Send(4, sure, Write);
    }
    void Write(BinaryWriter w) { w.Write(Id); w.Write(keep.turn); w.Write(StationNet.Time_); w.Write((byte)(Ball.frozen ? 1 : 0)); w.Write((sbyte)onTee); StationNet.Put(w, Ball.transform.position); StationNet.Half(w, Ball.velocity); StationNet.Half(w, Ball.spin); w.Write((byte)tiles.Length); for (int i = 0; i < tiles.Length; i += 8) { int b = 0; for (int k = 0; k < 8 && i + k < tiles.Length; k++) if (tiles[i + k] && tiles[i + k].GetComponent<Renderer>().enabled) b |= 1 << k; w.Write((byte)b); } }
    public void Read(int from, BinaryReader r)
    {
        ushort t = r.ReadUInt16(); if (!Ready || !Ball || !keep.Accept(t, from, ref owner)) return; if (busy >= 0) { StopAllCoroutines(); busy = -1; } float age = Mathf.Clamp((StationNet.Time_ - r.ReadInt32()) * .001f, 0, .3f); bool still = r.ReadByte() == 1; int tee = r.ReadSByte(); var at = StationNet.Vec(r); var v = StationNet.Half(r); var spin = StationNet.Half(r); Ball.Follow(still ? at : at + v * age, v, spin, still); if (tee != onTee) { for (int s = 0; s < 2; s++) Tee(s, s == tee); onTee = tee; }
        int n = r.ReadByte(); bool back = false; for (int i = 0; i < n; i += 8) { int b = r.ReadByte(); for (int k = 0; k < 8 && i + k < Mathf.Min(n, tiles.Length); k++) { var x = tiles[i + k]; if (!x) continue; bool on = (b >> k & 1) == 1; if (x.GetComponent<Renderer>().enabled == on) continue; Tile(i + k, on); if (on) back = true; else { breaks[i + k] = -1; StationSounds.Play("Play_Ball_Collision_VolleyballTile", x.GetComponent<Renderer>().bounds.center); } } } if (back) StationSounds.Play("Play_goal_sound", Ball.transform.position);
    }
}
public partial class Scraprun
{
    public bool Inside => inside; float tellAt, runSince = -1;
    /// Buttons, levers, shots and the end of a round happen for everyone.
    static void Tell(int what, int which, Vector3 a = default, Vector3 b = default) => StationNet.Send(5, true, w => { w.Write((byte)what); w.Write((byte)which); StationNet.Put(w, a); StationNet.Put(w, b); });
    bool echo; public void Heard(BinaryReader r)
    {
        int what = r.ReadByte(), i = r.ReadByte(); var a = StationNet.Vec(r); var b = StationNet.Vec(r); echo = true; try
        {
            switch (what)
            {
                case 0: if (i < D.buttons.Length && Tr(D.buttons[i].piece)) Press(D.buttons[i]); break; case 1: if (i < D.switches.Length && D.switches[i].t) { Flip(D.switches[i], true); Act(D.switches[i].action); } break; case 2: Begin(); break; case 3: Win(i); break;
                case 4: if (i < D.guns.Length && D.guns[i].t && b != Vector3.zero) { Turn(D.guns[i], V(D.guns[i].pos) - V(D.guns[i].grab), b); Shoot(D.guns[i]); } break;
                case 5: { var from = P(D.grenade); if (!from) break; var o = Instantiate(from.gameObject, transform); DestroyImmediate(o.GetComponent<StationPiece>()); o.GetComponent<Renderer>().enabled = true; o.transform.position = a; var n = new Nade { t = o.transform, v = b }; nades.Add(n); Throw(n); break; }
            }
        }
        finally { echo = false; }
    }
    void Online() { if (!StationNet.In || Time.unscaledTime < tellAt) return; tellAt = Time.unscaledTime + 3; if (StationNet.First(1)) StationNet.Send(6, true, w => { w.Write((byte)state); w.Write(clock); w.Write(countdown); w.Write(stateTimer); w.Write((sbyte)winner); }); }
    /// Someone who walks in halfway gets the round as it is.
    public void Follow(BinaryReader r)
    {
        var s = (State)r.ReadByte(); float c = r.ReadSingle(), down = r.ReadSingle(), timer = r.ReadSingle(); int won = r.ReadSByte(); if (StationNet.First(1)) return; if (s == state) { if (s == State.Running && Mathf.Abs(c - clock) > 2) clock = c; return; } if (Time.time - runSince < 4) return;   // a change that is still on its way
        echo = true; if (s == State.Running) { if (!trapsOn) InitTraps(); runFrom = RoundSeconds - c; mayEnd = true; countdown = -1; Switch(s); } else { winner = won; Switch(s); countdown = down; stateTimer = timer; } clock = c; echo = false;
    }
    float runFrom;
}
