using System; using System.Collections.Generic; using UnityEngine; using UnityEngine.InputSystem;
/// The Ares' tow robots. A call button brings one to you; hold on to it and it tows you along the map's flight paths to the plaza. Its speeds and timings are the game's.
public class TowNet : MonoBehaviour
{
    [Serializable] public class Node { public Vector3 at; public int[] to; } [Serializable] public class Call { public Transform button; public int to; }
    public Node[] nodes; public Call[] calls; public Mesh mesh; public Material[] materials; HandButton[] press; TowBot bot; public TowBot Bot => bot;
    void Update() { var g = StationGame.I; if (!g) return; press ??= Array.ConvertAll(calls, c => new HandButton(c.button)); for (int i = 0; i < press.Length; i++) if (press[i].Pressed(g.player)) Bring(calls[i].to); }
    public TowBot Bring(int to)
    {
        if (bot) Destroy(bot.gameObject); var g = StationGame.I; var o = new GameObject("Tow robot") { hideFlags = HideFlags.DontSave }; o.transform.SetParent(transform, false); o.transform.SetPositionAndRotation(g.Now + g.player.head.forward * 1.5f, Quaternion.LookRotation(-g.player.head.forward, g.player.head.up)); var m = new GameObject("Model"); m.transform.SetParent(o.transform, false); m.AddComponent<MeshFilter>().sharedMesh = mesh; m.AddComponent<MeshRenderer>().sharedMaterials = materials; bot = o.AddComponent<TowBot>(); bot.net = this; bot.goal = to; bot.model = m.transform; return bot;
    }
    /// The shortest way over the nodes, from where you are.
    public List<Vector3> Path(Vector3 from, int to)
    {
        int n = nodes.Length, a = 0; float best = 1e9f; for (int i = 0; i < n; i++) { float q = (nodes[i].at - from).sqrMagnitude; if (q < best) { best = q; a = i; } } var d = new float[n]; var by = new int[n]; var done = new bool[n]; for (int i = 0; i < n; i++) { d[i] = 1e9f; by[i] = -1; } d[a] = 0;
        for (int k = 0; k < n; k++) { int u = -1; for (int i = 0; i < n; i++) if (!done[i] && (u < 0 || d[i] < d[u])) u = i; if (u < 0 || d[u] > 1e8f) break; done[u] = true; foreach (var v in nodes[u].to) { float w = d[u] + (nodes[v].at - nodes[u].at).magnitude; if (w < d[v]) { d[v] = w; by[v] = u; } } }
        var p = new List<Vector3>(); if (d[to] > 1e8f) return p; for (int i = to; i >= 0; i = by[i]) p.Insert(0, nodes[i].at); return p;
    }
    void OnDrawGizmosSelected() { if (nodes == null) return; Gizmos.color = Color.magenta; foreach (var n in nodes) foreach (var t in n.to) Gizmos.DrawLine(n.at, nodes[t].at); }
}
public class TowBot : MonoBehaviour
{
    public TowNet net; public int goal; public Transform model; const float Near = .6f, Accel = 10, Close = .5f, Go = 2, Top = 80, Size = .6f; enum St { Arrive, Follow, Tow, Leave } St st = St.Arrive; float scale, speed, along, let; Vector3 own, last; readonly List<Vector3> way = new List<Vector3>(); float length; int hand = -1; Vector3 hold; StationSounds.Playing drone; public bool Towing => st == St.Tow; public bool Arrived { get; private set; } public float Speed => speed;
    void Start() { last = transform.position; model.localScale = Vector3.zero; model.localRotation = Quaternion.identity; StationSounds.Play("Play_TowBot_VO_ApproachesPlayer", transform.position); StationSounds.Play("Play_TowBot_SFX_Spawn", transform.position); drone = StationSounds.Play("Play_TowBot_MovementDrone", transform.position, true); }
    void OnDestroy() => drone?.Stop();
    void Update()
    {
        var g = StationGame.I; if (!g) return; var p = g.player; float dt = Mathf.Min(Time.deltaTime, .05f); if (drone != null) foreach (var (s, _) in drone.on) if (s) s.transform.position = transform.position;
        if (st == St.Arrive) { scale = Mathf.Min(1, scale + dt / .25f); if (scale >= 1) st = St.Follow; } else if (st == St.Leave) { scale -= dt / .25f; if (scale <= 0) { StationSounds.Play("Play_TowBot_SFX_De_Spawn", transform.position); Destroy(gameObject); return; } } model.localScale = Vector3.one * Mathf.Max(.001f, scale * Size);
        if (st == St.Follow) { Match(p, dt); if (let > 0 && (let -= dt) <= 0) { st = St.Leave; return; } if (!Arrived) Grab(p); } else if (st == St.Tow) Tow(p, dt);
    }
    void Match(DriftPlayer p, float dt)
    {
        var to = p.Eye + p.head.forward * Near; own = Vector3.MoveTowards(own, p.Flying ? Vector3.zero : p.Velocity, Accel * dt); var d = to - transform.position; float far = d.magnitude; if (far <= speed * speed * .5f / Close) speed = Mathf.Max(0, speed - Close * dt); else speed += Close * dt;
        transform.position += Vector3.ClampMagnitude(d.normalized * speed * dt, far) + own * dt; transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(-p.head.forward, p.head.up), 1 - Mathf.Exp(-1.57f * dt));
    }
    void Grab(DriftPlayer p)
    {
        for (int i = 0; i < 2; i++) if (p.HandTracked(i) && p.Grip(i) && (p.HandPosition(i) - transform.position).magnitude < .28f) { hand = i; StationTouch.Grab(i); Take(p); return; }
        var m = Mouse.current; if (p.Flying && m != null && m.leftButton.wasPressedThisFrame && (p.Eye - transform.position).magnitude < 3) { hand = 2; Take(p); }
    }
    public void Take(DriftPlayer p, int with = -1)
    {
        if (with >= 0) hand = with; hold = transform.position - p.Eye; way.Clear(); var pts = net.Path(transform.position, goal); if (pts.Count == 0) return; pts.Insert(0, transform.position); st = St.Tow; speed = own.magnitude; along = 0; let = 0;
        for (int i = 0; i < pts.Count - 1; i++) { Vector3 T(int k) => k == 0 || k == pts.Count - 1 ? Vector3.zero : Vector3.ClampMagnitude((pts[k + 1] - pts[k - 1]) * .5f, 2); Vector3 a = pts[i], b = pts[i + 1], u = T(i), v = T(i + 1); for (int k = 0; k < 12; k++) { float t = k / 12f, t2 = t * t, t3 = t2 * t; way.Add((2 * t3 - 3 * t2 + 1) * a + (t3 - 2 * t2 + t) * u + (-2 * t3 + 3 * t2) * b + (t3 - t2) * v); } } way.Add(pts[pts.Count - 1]); length = 0; for (int i = 1; i < way.Count; i++) length += (way[i] - way[i - 1]).magnitude;
    }
    Vector3 At(float d) { for (int i = 1; i < way.Count; i++) { float s = (way[i] - way[i - 1]).magnitude; if (d <= s) return s < 1e-5f ? way[i] : Vector3.Lerp(way[i - 1], way[i], d / s); d -= s; } return way[way.Count - 1]; }
    void Tow(DriftPlayer p, float dt)
    {
        if (hand < 2 && hand >= 0 && !(p.HandTracked(hand) && p.Grip(hand))) { Drop(p); return; } speed = length - along > speed * speed * .5f / Go ? speed + Go * dt : speed - Go * dt; speed = Mathf.Clamp(speed, 0, Top); if (length - along < .05f || speed < .02f && length - along < 1) { Arrived = true; StationSounds.Play("Play_TowBot_VO_DeliversPlayer", transform.position); Drop(p); return; }
        speed = Mathf.Max(speed, .05f); along = Mathf.Min(length, along + speed * dt); var was = transform.position; var now = At(along); transform.position = now; var ahead = At(Mathf.Min(length, along + 1)) - now; if (ahead.sqrMagnitude > .001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(ahead, p.ringGravity.Up(now, out _)), 1 - Mathf.Exp(-3.14f * dt));
        var by = now - was; p.Push(p.Flying ? by : by + (hand < 2 ? transform.position - p.HandPosition(hand) - by : Vector3.zero) * Mathf.Min(1, dt * 6)); if (!p.Flying) p.SetVelocity(Vector3.zero); own = by / Mathf.Max(dt, 1e-4f);
    }
    void Drop(DriftPlayer p) { if (!p.Flying) p.SetVelocity(own); st = St.Follow; let = Arrived ? 1.5f : 6; hand = -1; speed = 0; }
}
