using System.Collections; using System.Collections.Generic; using UnityEngine;
/// A training room: goalie and shooting practice, following BP_TackleballTraining (same ball places, targets, speeds, waits and texts).
public class TrainingRoom : MonoBehaviour
{
    [System.Serializable] public class Text { public string name; public TextMesh mesh; public Renderer rend; }
    public Text[] texts; public Transform goalieButton, goalieMinus, goaliePlus, shootButton, shootMinus, shootPlus; public DriftBall ballModel; public Transform gate;
    static readonly Vector3[] Targets = { new Vector3(-2f, 0.6f, 14.95f), new Vector3(-2.1f, 1.2f, 14.95f), new Vector3(-2.2f, 1.75f, 14.95f), new Vector3(-2.25f, 1.95f, 14.95f), new Vector3(-1.5f, 2.25f, 14.95f), new Vector3(-1.15f, 2.4f, 14.95f), new Vector3(-0.65f, 2.4f, 14.95f), new Vector3(-0.15f, 2.4f, 14.95f), new Vector3(0.35f, 2.4f, 14.95f), new Vector3(0.9f, 2.4f, 14.95f), new Vector3(1.4f, 2.4f, 14.95f), new Vector3(1.85f, 2.05f, 14.95f), new Vector3(2.3f, 1.85f, 14.95f), new Vector3(2.1f, 1.2f, 14.95f), new Vector3(1.9f, 0.55f, 14.95f), new Vector3(1.9f, 0.55f, 14.95f), new Vector3(1.3f, 0.55f, 14.95f), new Vector3(0.55f, 0.55f, 14.95f), new Vector3(-0.05f, 0.55f, 14.95f), new Vector3(-0.8f, 0.55f, 14.95f), new Vector3(-1.4f, 0.55f, 14.95f), new Vector3(-1.85f, 0.55f, 14.95f), new Vector3(-1.85f, 1f, 14.95f), new Vector3(-1.85f, 1.7f, 14.95f), new Vector3(-1.85f, 2f, 14.95f), new Vector3(-1.1f, 2f, 14.95f), new Vector3(-0.45f, 2f, 14.95f), new Vector3(0.3f, 2f, 14.95f), new Vector3(0.95f, 2f, 14.95f), new Vector3(1.45f, 2f, 14.95f), new Vector3(1.9f, 2f, 14.95f), new Vector3(1.9f, 1.55f, 14.95f), new Vector3(1.3f, 1.55f, 14.95f), new Vector3(0.7f, 1.55f, 14.95f), new Vector3(0.15f, 1.55f, 14.95f), new Vector3(-0.55f, 1.55f, 14.95f), new Vector3(-1.2f, 1.55f, 14.95f), new Vector3(-1.7f, 1.55f, 14.95f), new Vector3(-1.7f, 0.9f, 14.95f), new Vector3(-0.95f, 0.9f, 14.95f), new Vector3(-0.3f, 0.9f, 14.95f), new Vector3(0.25f, 0.9f, 14.95f), new Vector3(0.8f, 0.9f, 14.95f), new Vector3(1.3f, 0.9f, 14.95f), new Vector3(1.85f, 0.9f, 14.95f) };
    static Vector3 U(float x, float y, float z) => new Vector3(-x, z, y) * .01f;
    static readonly Vector3[] GoalieFrom = { U(3, 119, 208), U(-281, 176, 208), U(-427, 290, 208), U(-575, 479, 208), U(282, 177, 208), U(427, 290, 208), U(577, 480, 208) }, WindupAt = { U(0, 540, -20), U(-455, 540, -20), U(455, 540, -20) };
    static readonly Vector3[] ShootFrom = { U(552, 1105, 158), U(-551, 1105, 158), U(-648, 480, 133), U(652, 480, 133), U(552, 1026, 82), U(-552, 1026, 82), U(577, 480, 208) };
    static readonly float[] ShootYaw = { 120, -60, -60, 180, 180, -60, 120 };
    static readonly string[] Level = { "Easy", "Medium", "Hard", "Zen" }; readonly int[] goalieBest = new int[4], shootBest = new int[4]; int goalieLevel = 1, shootLevel = 1;
    public int Mode { get; private set; } public int Good { get; private set; } public int Shot { get; private set; } float lastSpeed, timer, holdUntil; int most, path; bool ready, loading; readonly List<Live> live = new List<Live>();
    class Live { public DriftBall ball; public bool shrinking; public Vector3 size; }
    static StationGame S => StationGame.I; static readonly Vector3 GoalAt = new Vector3(0, 1.553f, 14.941f), GoalHalf = new Vector3(3.58f, 1.72f, .38f); Vector3 In(Vector3 p) => transform.InverseTransformPoint(p); Vector3 Out(Vector3 p) => transform.TransformPoint(p);
    void Start() { ballModel.gameObject.SetActive(false); Put("GoaliePracticeText", "Begin"); Put("ShootingPracticeText", "Begin"); Levels(); Boards(); Playing(false); }
    async void Load() { loading = true; var b = new Bounds(Out(new Vector3(0, 2.5f, 8)), Vector3.zero); for (int i = 0; i < 8; i++) b.Encapsulate(Out(new Vector3((i & 1) == 0 ? -8 : 8, (i & 2) == 0 ? 0 : 5, (i & 4) == 0 ? 0 : 16))); await ArenaMatch.Prepare(b); ready = true; }
    void Update()
    {
        if (!S) return; var me = In(S.Now); if (!ready) { if (!loading && (S.Now - Out(new Vector3(0, 2, 8))).sqrMagnitude < 900) Load(); return; }
        if (Pressed(goalieButton)) { if (Mode == 1) End(true); else if (Mode == 0) Begin(1); } if (Pressed(shootButton)) { if (Mode == 2) End(true); else if (Mode == 0) Begin(2); }
        if (Mode != 2) { if (Pressed(goaliePlus)) Change(ref goalieLevel, 1, 1); if (Pressed(goalieMinus)) Change(ref goalieLevel, -1, 1); } if (Mode != 1) { if (Pressed(shootPlus)) Change(ref shootLevel, 1, 2); if (Pressed(shootMinus)) Change(ref shootLevel, -1, 2); }
        if (Mode == 0) return; timer += Time.deltaTime; string t = $"{(int)timer / 60:00}:{(int)timer % 60:00}"; Put("TimerText2", t); Put("TimerText3", t); if (Mathf.Abs(me.x) > 9 || me.z < -4 || me.z > 17) { End(true); return; }
        foreach (var l in live.ToArray()) if (l.ball && !l.shrinking && !l.ball.frozen) { var p = In(l.ball.transform.position); if (Mathf.Abs(p.x - GoalAt.x) < GoalHalf.x && Mathf.Abs(p.y - GoalAt.y) < GoalHalf.y && Mathf.Abs(p.z - GoalAt.z) < GoalHalf.z) Goal(l); else if (p.y < -5) StartCoroutine(Shrink(l)); }
    }
    readonly Dictionary<Transform, bool> down = new Dictionary<Transform, bool>();
    bool Pressed(Transform b)
    {
        bool on = false; var p = S.player; if (p.Flying) on = Clicked(b); else for (int i = 0; i < 2; i++) on |= p.HandTracked(i) && (p.HandPosition(i) - b.position).sqrMagnitude < .0081f; down.TryGetValue(b, out var was); down[b] = on; if (!on || was || Time.time < holdUntil) return false; holdUntil = Time.time + .4f; return true;
    }
    bool Clicked(Transform b) { if (testPress == b) { testPress = null; return true; } var m = UnityEngine.InputSystem.Mouse.current; if (m == null || !m.leftButton.isPressed) return false; var h = S.player.head; var d = b.position - h.position; return d.magnitude < 3 && Vector3.Cross(h.forward, d).magnitude < .1f && Vector3.Dot(h.forward, d) > 0; }
    [System.NonSerialized] public Transform testPress;
    void Change(ref int level, int by, int mode) { int to = Mathf.Clamp(level + by, 1, 4); if (to == level) return; if (Mode == mode) End(true); level = to; Levels(); }
    void Levels() { Put("DifficultyText", $"Difficulty: {Level[goalieLevel - 1]}\n  -        + "); Put("ShootingDifficultyText", $"Difficulty: {Level[shootLevel - 1]}\n  -        + "); }
    public void Begin(int mode) { Mode = mode; Good = Shot = 0; lastSpeed = timer = 0; most = (mode == 1 ? goalieLevel : shootLevel) == 4 ? -1 : 30; Put(mode == 1 ? "GoaliePracticeText" : "ShootingPracticeText", "End"); Playing(true); Score(); StartCoroutine(mode == 1 ? Goalie() : Shooting()); }
    public void End(bool cancelled)
    { if (Shot > 0) QuestLog.Add(Mode == 1 ? "Quest_TKB_Tackleball1_GoalPrac" : "Quest_TKB_Tackleball1_ShootPrac");
        StopAllCoroutines(); foreach (var l in live) if (l.ball) Destroy(l.ball.gameObject); live.Clear(); if (!cancelled || Good > 0) { var best = Mode == 1 ? goalieBest : shootBest; int k = (Mode == 1 ? goalieLevel : shootLevel) - 1; best[k] = Mathf.Max(best[k], Good); Boards(); }
        Mode = 0; Put("GoaliePracticeText", "Begin"); Put("ShootingPracticeText", "Begin"); StartCoroutine(Hide());
    }
    IEnumerator Hide() { yield return new WaitForSeconds(2); if (Mode == 0) Playing(false); }
    void Playing(bool on) { foreach (var n in new[] { "TimerText2", "TimerText3", "ScoreText", "ScoreText1" }) foreach (var t in texts) if (t.name == n) t.rend.enabled = on; }
    void Score() { string s = $"Score: {Good} / {most} ({Mathf.RoundToInt(Good * 100f / Mathf.Max(most, 1))}%)\nLast Goal: {lastSpeed:F1}m/s"; Put("ScoreText", s); Put("ScoreText1", s); }
    void Boards() { string B(int[] b, string last) => $"Easy: {b[0]} by {Who(b[0])}\nMedium: {b[1]} by {Who(b[1])}\nHard: {b[2]} by {Who(b[2])}\n{last}: {b[3]} by {Who(b[3])}"; string Who(int n) => n > 0 ? "you" : "none"; Put("GoaliePracticeLeaderboard", "Goalie Practice Local High Scores\n" + B(goalieBest, "Zen")); Put("ShootingPracticeLeaderboard", "Shooting Practice Local High Scores\n" + B(shootBest, "Zen")); }
    void Put(string n, string s) { foreach (var t in texts) if (t.name == n) t.mesh.text = s; } public string Read(string n) { foreach (var t in texts) if (t.name == n) return t.mesh.text; return ""; }

    Live Spawn(Vector3 at) { var b = Instantiate(ballModel, Out(at), transform.rotation, transform); b.ring = S.player.ringGravity; b.frozen = true; b.gameObject.SetActive(true); var l = new Live { ball = b, size = ballModel.transform.localScale }; b.onHit = x => { if (Mode == 1 && !l.shrinking && !b.frozen) { Good++; Score(); StartCoroutine(Shrink(l)); } }; live.Add(l); return l; }
    // Zen gets faster the better you do; the other levels have fixed waits.
    float Wait(float max, float min, int upTo) => Mathf.Clamp(max - (max - min) * Good / upTo, min, max);
    IEnumerator Goalie()
    {
        yield return new WaitForSeconds(1.5f); for (Shot = 0; most < 0 || Shot < most;)
        {
            var l = Spawn(GoalieFrom[Random.Range(0, 7)]); path = (path + 1) % 3; float wait = goalieLevel == 1 ? 3 : goalieLevel == 2 ? 2 : goalieLevel == 3 ? 1.45f : Wait(2.25f, 1.15f, 25); Vector3 a = l.ball.transform.position, b = Out(WindupAt[path] + Vector3.up * In(a).y); for (float t = 0; t < wait; t += Time.deltaTime) { if (!l.ball) yield break; l.ball.transform.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0, 1, t / wait)); yield return null; }
            float speed = Mathf.Clamp(goalieLevel == 4 ? Good * 30 : goalieLevel * (goalieLevel == 1 ? 25 : 550), 850, 2500) * .01f; var from = l.ball.transform.position; var dirs = new List<Vector3>(); foreach (var g in Targets) { var d = Out(g) - from; if (!Physics.Raycast(from, d.normalized, d.magnitude - .6f, 1 << DriftBall.Layer)) dirs.Add(d.normalized); } if (dirs.Count == 0) dirs.Add((Out(GoalAt) - from).normalized);
            var v = transform.InverseTransformDirection(dirs[Random.Range(0, dirs.Count)] * speed); if (Random.Range(0, 2) == 1) v.y = -v.y; /* half of them are bounced in off the floor */ Fire(l, transform.TransformDirection(v)); Shot++;
        }
        yield return Finish();
    }
    IEnumerator Shooting()
    {
        yield return new WaitForSeconds(1.5f); for (Shot = 0; most < 0 || Shot < most;)
        {
            int i = Random.Range(0, 7); var l = Spawn(ShootFrom[i]); yield return new WaitForSeconds(shootLevel == 1 ? 4.5f : shootLevel == 2 ? 4 : shootLevel == 3 ? 3.5f : Wait(5, 3.5f, 25)); if (!l.ball) yield break;
            float speed = Mathf.Clamp(shootLevel == 4 ? Good * 45 : shootLevel * (shootLevel == 1 ? 40 : shootLevel == 2 ? 300 : 500), 500, 1150) * .01f, y = ShootYaw[i] * Mathf.Deg2Rad; Fire(l, transform.TransformDirection(new Vector3(Mathf.Sin(y), 0, Mathf.Cos(y)) * speed)); Shot++;
        }
        yield return Finish();
    }
    void Fire(Live l, Vector3 v) { l.ball.frozen = false; l.ball.velocity = v; StartCoroutine(Kill(l)); }
    IEnumerator Kill(Live l) { yield return new WaitForSeconds(10); if (l.ball && !l.shrinking) yield return Shrink(l); }
    IEnumerator Finish() { while (live.Count > 0) yield return null; yield return new WaitForSeconds(1.5f); End(false); }
    void Goal(Live l) { lastSpeed = l.ball.velocity.magnitude; if (Mode == 2) Good++; l.ball.frozen = true; Score(); StartCoroutine(Shrink(l)); }
    IEnumerator Shrink(Live l) { l.shrinking = true; for (float t = 0; t < 1; t += Time.deltaTime) { if (!l.ball) break; l.ball.transform.localScale = l.size * (1 - t); yield return null; } if (l.ball) Destroy(l.ball.gameObject); live.Remove(l); }
}
