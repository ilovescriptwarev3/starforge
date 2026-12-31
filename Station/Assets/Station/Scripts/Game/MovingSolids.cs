using System; using System.Collections.Generic; using UnityEngine;
/// Solid pieces that move, turn, vanish and come back while you play. The movement code keeps its own copy of every solid triangle; this keeps that copy in step, carries you along and knocks you aside.
public static class MovingSolids
{
    public class Solid
    {
        public StationPiece piece; public Transform t; public Vector3[] v; public int[] tris; public int first = -1; public int[] nodes; public Matrix4x4 at; public bool on = true, stale; public Vector3[] now; public Bounds box; public float speed; [NonSerialized] public MeshCollider col;
        public void Work(Matrix4x4 m) { at = m; now ??= new Vector3[v.Length]; for (int i = 0; i < v.Length; i++) { now[i] = m.MultiplyPoint3x4(v[i]); if (i == 0) box = new Bounds(now[0], Vector3.zero); else box.Encapsulate(now[i]); } }
        /// The nearest point of the piece's surface.
        public float Near(Vector3 p, float reach, out Vector3 on_)
        {
            on_ = p; if (box.SqrDistance(p) > reach * reach) return float.MaxValue; float best = float.MaxValue; for (int i = 0; i < tris.Length; i += 3) { var c = Closest(p, now[tris[i]], now[tris[i + 1]], now[tris[i + 2]]); float d = (c - p).sqrMagnitude; if (d < best) { best = d; on_ = c; } } return Mathf.Sqrt(best);
        }
    }
    static readonly Dictionary<StationPiece, Solid> all = new Dictionary<StationPiece, Solid>(); public static int Count => all.Count; public static Solid Get(StationPiece p) => p && all.TryGetValue(p, out var s) ? s : null;
    /// The loader's list of moving pieces, in the order their triangles follow each other at the end of the solid list.
    public static List<Solid> Gather(List<StationPiece> pieces, List<(Vector3[], int[], Matrix4x4, int)> parts, Func<StationPiece, int> kind)
    {
        var list = new List<Solid>(); foreach (var p in pieces) { var f = p.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh) continue; var g = DriftPlayer.MeshData(f.sharedMesh); var s = Get(p); if (s == null || s.v.Length != g.verts.Length) s = new Solid { piece = p, t = p.transform, v = g.verts, tris = g.tris, on = s == null || s.on }; parts.Add((g.verts, g.tris, p.transform.localToWorldMatrix, kind(p))); list.Add(s); }
        return list;
    }
    /// Off the main thread: which tree nodes hold each piece.
    public static int[][] Nodes(DriftSim sim, int[] counts) { int total = 0; foreach (int c in counts) total += c; return total == 0 ? new int[0][] : sim.NodesOf(sim.Triangles - total, counts); }
    /// Called right after the new solid list is in use.
    public static void Attach(DriftSim sim, List<Solid> list, int[][] nodes)
    {
        all.Clear(); int total = 0; foreach (var s in list) total += s.tris.Length / 3; int at = sim.MainTriangles - total; for (int i = 0; i < list.Count; i++) { var s = list[i]; s.first = at; s.nodes = nodes[i]; at += s.tris.Length / 3; s.stale = true; if (s.piece) { s.Work(s.t.localToWorldMatrix); all[s.piece] = s; } } foreach (var s in list) if (s.piece) Write(sim, s);
    }
    /// The moving pieces of the small set (the level editor's traps), whose places are counted from its own start.
    public static void AttachMore(DriftSim sim, List<Solid> list, int[][] nodes, Func<StationPiece, bool> mine)
    {
        foreach (var p in new List<StationPiece>(all.Keys)) if (!p || mine(p)) all.Remove(p); int total = 0; foreach (var s in list) total += s.tris.Length / 3; int at = sim.Triangles - total, up = sim.ExtraNode;
        for (int i = 0; i < list.Count; i++) { var s = list[i]; s.first = at; at += s.tris.Length / 3; var n = nodes[i]; var to = new int[n.Length + 1]; for (int k = 0; k < n.Length; k++) to[k] = n[k] + up; /* the last one is the top of the whole tree */ s.nodes = to; s.stale = true; if (!s.piece) continue; s.Work(s.t.localToWorldMatrix); all[s.piece] = s; Write(sim, s); }
    }
    public static void Set(StationPiece p, bool on)
    {
        var s = Get(p); if (s == null || s.on == on) return; s.on = on; s.stale = true; if (!s.col) s.col = p.GetComponent<MeshCollider>(); if (s.col) s.col.enabled = on;
    }
    public static void Grip(DriftSim sim, Solid s, int kind) { if (sim == null || s.first < 0) return; for (int i = 0; i < s.tris.Length / 3; i++) sim.SetSurface(s.first + i, kind); }
    static void Write(DriftSim sim, Solid s)
    {
        bool mir = s.at.determinant < 0; var w = s.now; var t = s.tris; for (int i = 0; i < t.Length; i += 3) { var a = w[t[i]]; var b = w[t[mir ? i + 2 : i + 1]]; var c = w[t[mir ? i + 1 : i + 2]]; sim.SetTriangle(s.first + i / 3, a.z * 100.0, a.x * 100.0, a.y * 100.0, b.z * 100.0, b.x * 100.0, b.y * 100.0, c.z * 100.0, c.x * 100.0, c.y * 100.0, s.on); }
        sim.Refit(s.nodes); s.stale = false;
    }
    const float Hold = .13f;
    /// Every frame, after the pieces moved and before the player does.
    public static void Step(DriftPlayer p, float dt)
    {
        var sim = p.Sim; if (sim == null || all.Count == 0) return; bool body = !p.Flying; var carry = Vector3.zero; float held = Hold; var eye = p.Eye; var up = p.head.up; var chest = eye - up * .4f;
        foreach (var s in all.Values)
        {
            if (!s.t) continue; var m = s.t.localToWorldMatrix; bool moved = m != s.at; if (!moved && !s.stale) continue; var was = s.at; bool near = body && s.box.SqrDistance(eye) < 9;
            if (near && s.on && moved)
            {   // whatever your hands rest on takes you along
                var go = m * was.inverse; for (int i = 0; i < 2; i++) if (p.HandTracked(i)) { var h = p.HandPosition(i); float d = s.Near(h, held, out _); if (d < held) { held = d; carry = go.MultiplyPoint3x4(h) - h; } }
            }
            else if (near && !s.on && p.IsClimbing) for (int i = 0; i < 2; i++) if (p.HandTracked(i) && s.Near(p.HandPosition(i), .2f, out _) < .2f) { p.LetGo(); break; }
            s.Work(m); Write(sim, s);
            if (near && s.on && moved && dt > 0) { var back = was * m.inverse; Knock(p, s, eye, .16f, back, dt); Knock(p, s, chest, .22f, back, dt); }
        }
        if (carry != Vector3.zero && carry.sqrMagnitude < 1) p.Carry(carry);
    }
    // A piece that swings into you pushes you out of the way and passes its speed on.
    static void Knock(DriftPlayer p, Solid s, Vector3 c, float r, Matrix4x4 back, float dt)
    {
        float d = s.Near(c, r, out var q); if (d >= r || d < 1e-4f) return; var n = (c - q) / d; var v = (q - back.MultiplyPoint3x4(q)) / dt; float into = Vector3.Dot(v, n); if (into <= .05f) return; p.Push(n * (r - d)); float mine = Vector3.Dot(p.Velocity, n); if (mine < into) p.AddVelocity(n * (into - mine));
    }
    static Vector3 Closest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 ab = b - a, ac = c - a, ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0 && d2 <= 0) return a; var bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0 && d4 <= d3) return b; float vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + ab * (d1 / Mathf.Max(1e-12f, d1 - d3));
        var cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0 && d5 <= d6) return c; float vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + ac * (d2 / Mathf.Max(1e-12f, d2 - d6)); float va = d3 * d6 - d5 * d4; if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) return b + (c - b) * ((d4 - d3) / Mathf.Max(1e-12f, d4 - d3 + d5 - d6)); float k = va + vb + vc; if (k < 1e-12f) return a; return a + ab * (vb / k) + ac * (vc / k);
    }
}
