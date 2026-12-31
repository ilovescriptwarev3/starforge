using System; using System.Collections.Generic; using System.IO; using UnityEngine;
/// Holding on to another player, as in the game (AVRPawn::BeginClimb, UpdateClimbing, EndClimb, ResolveClimbOnPlayer): somebody else's head and body are holds like a grab bar. You hang on them and fly along; the one you hold is slowed to 12 m/s; coming in fast on the other team is a tackle.
[DefaultExecutionOrder(80)] public class PlayerGrab : MonoBehaviour
{
    // the game's own settings (A2ConfigSchema, BP_VRPawn)
    const float Reach = .085f, SpeedWhenHeld = 12, TackleSpeed = 2, TackleDrop = 4, TacklePerHand = 2, NoGrabFor = .25f, Apart = .5f;
    static readonly Vector3 HeadBox = new Vector3(.12f, .07f, .14f), BodyAt = new Vector3(0, -.38f, 0), BodyBox = new Vector3(.2f, .25f, .14f);   // the head is the game's box; where its body boxes sit is not in its files, so this one follows the Drifter's chest
    public static PlayerGrab I; public int Held { get; private set; } int hand = -1, lastTackled; Vector3 offset; float blocked; readonly bool[] was = new bool[2]; readonly Queue<(float t, Vector3 v)> moves = new Queue<(float, Vector3)>();
    /// Only for the test without a headset: where a hand is, and whether it grips.
    public static Func<int, (Vector3 at, bool grip)?> Pretend; public static int Tackles, Splits;
    static DriftPlayer P => StationGame.I ? StationGame.I.player : null;
    void Awake() => I = this; void OnDestroy() { if (I == this) I = null; }
    bool HandNow(int i, out Vector3 at, out bool grip) { at = default; grip = false; if (Pretend?.Invoke(i) is var (a, g)) { at = a; grip = g; return true; } if (!P.HandTracked(i)) return false; at = P.HandPosition(i); grip = P.Grip(i); return true; }
    static bool Can(StationNet.Other o) => o != null && o.here && !o.now.Has(StationNet.Watching) && o.body && o.body.gameObject.activeInHierarchy;
    static float Far(Vector3 l, Vector3 c, Vector3 box) { l -= c; return (l - new Vector3(Mathf.Clamp(l.x, -box.x, box.x), Mathf.Clamp(l.y, -box.y, box.y), Mathf.Clamp(l.z, -box.z, box.z))).magnitude; }
    void Update()
    {
        var p = P; if (!p || !StationNet.In || Spectator.Client) { Drop(false); return; }
        for (int i = 0; i < 2; i++)
        {
            bool seen = HandNow(i, out var at, out bool grip), fresh = grip && !was[i]; was[i] = seen && grip; if (Held != 0 && hand == i && !(seen && grip)) { Drop(true); continue; }
            if (!fresh || Time.time < blocked || Pretend == null && (p.ClimbHand == i || p.Touching(i))) continue;
            StationNet.Other best = null; float near = Reach; foreach (var o in StationNet.Others) { if (!Can(o)) continue; var l = Quaternion.Inverse(o.now.turn) * (at - o.now.eye); float d = Mathf.Min(Far(l, Vector3.zero, HeadBox), Far(l, BodyAt, BodyBox)); if (d <= near) { near = d; best = o; } } if (best != null) Begin(best, i, at);
        }
        if (Held != 0) Hang();
    }
    void Begin(StationNet.Other o, int i, Vector3 at)
    {
        if (o.now.team >= 0 && o.now.team != StationGame.I.team && ArenaMatch.NoEnemyGrab) return; if (Held != 0) Drop(false);
        // they hold me already, or somebody who holds me: that would be a ring, so both are pushed apart
        var link = o; for (int k = 0; k < 99 && link != null; k++) { if (link.holds == StationNet.Me) { var away = (P.Eye - o.now.eye).normalized; Split(away); Tell(o.id, 2, -away); return; } link = StationNet.Find(link.holds); }
        Vector3 mine = P.Velocity, theirs = o.now.speed; float speed = (theirs - mine).magnitude, need = TackleSpeed + (o.holds != 0 ? TacklePerHand : 0); bool enemy = StationGame.I.team != o.now.team, tackle = enemy && speed >= need && lastTackled != o.id;
        if (tackle) { bool drop = speed >= need - TackleSpeed + TackleDrop; blocked = Time.time + NoGrabFor; lastTackled = o.id; Tackles++; Tell(o.id, drop ? 4 : 3, (theirs + mine) * .5f - theirs); }
        P.LetGo(); Held = o.id; hand = i; offset = Quaternion.Inverse(o.now.turn) * (at - o.now.eye); moves.Clear(); Tell(0, 1, Vector3.zero, o.id); StationTouch.Grab(i);
    }
    void Hang()
    {
        var o = StationNet.Find(Held); if (!Can(o)) { Drop(false); return; } HandNow(hand, out var at, out _); var go = o.now.eye + o.now.turn * offset - at; float far = go.magnitude; if (far > 3) { Drop(false); return; }   // they were put somewhere else
        if (!P.Flying) { moves.Enqueue((Time.time, P.HandVelocity(hand) - P.Velocity)); while (moves.Count > 1 && Time.time - moves.Peek().t > .05f) moves.Dequeue(); }
        if (far > .0005f) { float free = P.Flying ? far : Mathf.Min(far, Mathf.Max(0, P.FloorBelow(P.Eye, go / far, far + .25f) - .2f)); P.Carry(go / far * free); if (far - free > .6f) { Drop(false); return; } } P.SetVelocity(o.now.speed);   // a wall in between breaks the hold
    }
    /// Letting go keeps their speed and adds the push of your own arm.
    void Drop(bool fling)
    {
        if (Held == 0) return; if (fling && P && !P.Flying && moves.Count > 0) { var v = Vector3.zero; foreach (var m in moves) v -= m.v / moves.Count; P.SetVelocity(P.Velocity + Vector3.ClampMagnitude(v, SpeedWhenHeld)); } Held = 0; hand = -1; lastTackled = 0; if (StationNet.In) Tell(0, 1, Vector3.zero, 0);
    }
    void Split(Vector3 away) { Drop(false); Splits++; blocked = Time.time + NoGrabFor; if (P) P.AddVelocity(away * Apart); }
    static void Tell(int to, int what, Vector3 v, int whom = 0) => StationNet.Send(8, true, w => { w.Write((byte)what); w.Write(whom); StationNet.Put(w, v); }, to);
    public void Heard(StationNet.Other o, BinaryReader r)
    {
        int what = r.ReadByte(), whom = r.ReadInt32(); var v = Vector3.ClampMagnitude(StationNet.Vec(r), 30); if (!P) return; switch (what)
        {
            case 1: o.holds = whom; if (whom == StationNet.Me && P.Velocity.magnitude > SpeedWhenHeld) P.SetVelocity(P.Velocity.normalized * SpeedWhenHeld); break;
            case 2: Split(v); break; case 3: P.AddVelocity(v); break; case 4: P.LetGo(); Drop(false); blocked = Time.time + NoGrabFor; P.AddVelocity(v); break;
        }
    }
}
