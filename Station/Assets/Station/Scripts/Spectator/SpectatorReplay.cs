using System; using System.Collections.Generic; using System.IO; using System.Text; using UnityEngine; using NV = System.Numerics.Vector3; using NQ = System.Numerics.Quaternion;
/// One of the game's recordings (.a2replay, versions 12 and 13) being played back: who is in it, where their head and hands are, and what they wear.
public class SpectatorReplay
{
    public class Player { public int id; public string name; public Vector3 root, head, left, right, velocity; public Quaternion rootTurn, headTurn, leftTurn, rightTurn; public int leftPose, rightPose; public string[] wears; }
    public class Other { public string name; public Vector3 at; public Quaternion turn; } public class Ball { public Vector3 at; public Quaternion turn; public float size; }
    public class Frame { public long time; public readonly List<Player> players = new List<Player>(); public readonly List<Other> spectators = new List<Other>(); public readonly List<Ball> balls = new List<Ball>(); }
    public string file, error; byte[] data; readonly List<int> starts = new List<int>(); readonly List<long> times = new List<long>(); public double time; public bool playing = true, showSpectators = true, showBalls = true, interpolate = true; public float speed = 1; public string hidden = "";
    public double Length => times.Count == 0 ? 0 : (times[times.Count - 1] - times[0]) * 1e-7; public int Count => starts.Count; public Frame now; public readonly List<DrifterBody> bodies = new List<DrifterBody>(); public readonly List<GameObject> balls = new List<GameObject>(), others = new List<GameObject>();
    public SpectatorReplay(string path)
    {
        file = path; try { data = File.ReadAllBytes(path); } catch (Exception e) { error = e.Message; return; }
        for (int p = 0; p + 20 <= data.Length;) { int v = data[p + 2]; if (v != 12 && v != 13) { error = "recording version " + v + " cannot be read"; break; } int size = BitConverter.ToInt32(data, p + 3); if (size <= 0 || p + size > data.Length) break; starts.Add(p); times.Add(BitConverter.ToInt64(data, p + 7)); p += size; }
        if (starts.Count == 0 && error == null) error = "nothing in it"; if (error == null) try { Read(0); } catch (Exception e) { error = e.Message; }
    }
    public void Step(float dt)
    {
        if (playing) { time += dt * speed; if (time > Length) { time = Length; playing = false; } else if (time < 0) { time = 0; playing = false; } }
        long t = times[0] + (long)(time * 1e7); int lo = 0, hi = times.Count - 1; while (hi - lo > 1) { int m = (lo + hi) / 2; if (times[m] > t) hi = m; else lo = m; }
        now = Read(hi); if (interpolate && lo != hi && times[hi] > times[lo]) now = Mix(now, Read(lo), Mathf.Clamp01((float)(times[hi] - t) / (times[hi] - times[lo])));
    }
    int kept = -1, kept2 = -1; Frame a, b; Frame Read(int i) { if (i == kept) return Copy(a); if (i == kept2) return Copy(b); var f = Decode(i); b = a; kept2 = kept; a = f; kept = i; return Copy(f); }
    static Frame Copy(Frame f) { var c = new Frame { time = f.time }; foreach (var p in f.players) c.players.Add(new Player { id = p.id, name = p.name, root = p.root, head = p.head, left = p.left, right = p.right, velocity = p.velocity, rootTurn = p.rootTurn, headTurn = p.headTurn, leftTurn = p.leftTurn, rightTurn = p.rightTurn, leftPose = p.leftPose, rightPose = p.rightPose, wears = p.wears }); foreach (var s in f.spectators) c.spectators.Add(new Other { name = s.name, at = s.at, turn = s.turn }); foreach (var q in f.balls) c.balls.Add(new Ball { at = q.at, turn = q.turn, size = q.size }); return c; }
    static Frame Mix(Frame x, Frame y, float k)
    {
        for (int i = 0; i < x.players.Count && i < y.players.Count; i++) { var p = x.players[i]; var q = y.players[i]; p.root = Vector3.Lerp(p.root, q.root, k); p.head = Vector3.Lerp(p.head, q.head, k); p.left = Vector3.Lerp(p.left, q.left, k); p.right = Vector3.Lerp(p.right, q.right, k); p.velocity = Vector3.Lerp(p.velocity, q.velocity, k); p.rootTurn = Quaternion.Slerp(p.rootTurn, q.rootTurn, k); p.headTurn = Quaternion.Slerp(p.headTurn, q.headTurn, k); p.leftTurn = Quaternion.Slerp(p.leftTurn, q.leftTurn, k); p.rightTurn = Quaternion.Slerp(p.rightTurn, q.rightTurn, k); }
        for (int i = 0; i < x.spectators.Count && i < y.spectators.Count; i++) { x.spectators[i].at = Vector3.Lerp(x.spectators[i].at, y.spectators[i].at, k); x.spectators[i].turn = Quaternion.Slerp(x.spectators[i].turn, y.spectators[i].turn, k); }
        for (int i = 0; i < x.balls.Count && i < y.balls.Count; i++) { var p = x.balls[i]; var q = y.balls[i]; p.at = (p.at - q.at).magnitude > 100 ? q.at : Vector3.Lerp(p.at, q.at, k); p.turn = Quaternion.Slerp(p.turn, q.turn, k); } return x;
    }
    int o; int I() { o += 4; return BitConverter.ToInt32(data, o - 4); } double D() { o += 8; return BitConverter.ToDouble(data, o - 8); } Vector3 V() => new Vector3((float)D(), (float)D(), (float)D()); Quaternion Q() => new Quaternion((float)D(), (float)D(), (float)D(), (float)D());
    string S() { int n = I(); if (n == 0) return ""; int size = n < 0 ? -2 * n : n; if (size < 0 || o + size > data.Length) throw new Exception("damaged recording"); var s = n < 0 ? Encoding.Unicode.GetString(data, o, size) : Encoding.GetEncoding(28591).GetString(data, o, size); o += size; return s.TrimEnd('\0'); }
    void T(out Vector3 p, out Quaternion q) { p = V(); o += 8; q = Q(); }
    Frame Decode(int i)
    {
        o = starts[i]; int v = data[o + 2], end = o + BitConverter.ToInt32(data, o + 3); o += 19; var f = new Frame { time = times[i] };
        for (int n = data[o++]; n > 0; n--)
        {
            var p = new Player { id = I(), name = S() }; o += 4; T(out p.root, out p.rootTurn); T(out p.head, out p.headTurn); T(out p.left, out p.leftTurn); T(out p.right, out p.rightTurn); p.velocity = V(); o += 4 * 4 + 4 + 6 * 4; V(); o += 4; p.leftPose = data[o++]; p.rightPose = data[o++]; S(); o += 64 + 32 + 4 + 12; S(); S(); S(); p.wears = new string[Mathf.Clamp(I(), 0, 200)]; for (int k = 0; k < p.wears.Length; k++) p.wears[k] = S(); if (v == 13) o += 2; f.players.Add(p);
        }
        for (int n = data[o++]; n > 0; n--) { I(); var s = new Other { name = S() }; o += 4 + 1; T(out s.at, out s.turn); f.spectators.Add(s); }
        for (int n = data[o++]; n > 0; n--) { var q = new Ball { at = V(), turn = Q() }; V(); o += 5; q.size = BitConverter.ToSingle(data, o); o += 4 + 4 + 8; f.balls.Add(q); }
        o += 4; if (o != end) throw new Exception($"recording frame {i}: read {o - starts[i]} of {end - starts[i]} bytes"); return f;
    }
    /// The recorded head and hands, as the body solver wants them.
    public static DrifterPose.Input Pose(Player p, float floor)
    {
        NQ q(Quaternion r) => new NQ(r.x, r.y, r.z, r.w); NV v(Vector3 a) => new NV(a.x, a.y, a.z); var inv = Quaternion.Inverse(p.rootTurn); var go = inv * p.velocity;
        return new DrifterPose.Input { head = DrifterPose.From(NV.Zero, q(inv * p.headTurn)), left = DrifterPose.From(v(p.left), q(p.leftTurn)), right = DrifterPose.From(v(p.right), q(p.rightTurn)), leftPose = p.leftPose, rightPose = p.rightPose, floorUp = NV.UnitZ, floor = floor, velocity = new System.Numerics.Vector2(go.x, go.y) };
    }
}
