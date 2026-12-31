using System.Collections.Generic; using UnityEngine;
/// Shared by everything that reacts to the player: where they were last frame, their boost fuel, and the game's boost rules.
[DefaultExecutionOrder(-40)] public class StationGame : MonoBehaviour
{
    public StationSounds sounds; public static StationGame I; public DriftPlayer player;
    [Tooltip("The game's boost fuel. Off = endless thrusters, as in ChallengeDrift.")] public bool useFuel = true;
    [Range(0, 1)] public float fuel = 1; public int team = -1; float sinceThrust; public ArenaMatch arena; /// The arena whose door gave you your team.
    [System.NonSerialized] public ArenaMatch teamFrom; public Vector3 Last { get; private set; } public Vector3 Now { get; private set; }
    [Tooltip("The name on the boards and leaderboards.")] public string playerName = "You"; public KioskBook kiosks; [System.NonSerialized] public bool noBoost; [System.NonSerialized] public ArenaMatch reserved; StationLoader loader;
    /// What the game itself writes on its name plates when it is not connected to a station.
    public static string StationName = "STARFORGE";
    /// The district you are in, as the boards name it.
    public string District => DistrictAt(Now); public string DistrictAt(Vector3 where) { if (GameFlow.I && GameFlow.I.At != "Orion") return GameFlow.I.Title; if (!loader) loader = FindAnyObjectByType<StationLoader>(); string at = "Orion"; float best = 1e9f; if (loader) foreach (var d in loader.districts) { if (d.alwaysLoaded || d.name == "Transit") continue; float q = d.bounds.SqrDistance(where); if (q < best) { best = q; at = d.name; } } return at == "TackleBall" ? "Driftball" : at; }
    /// Quick travel: to a district's start, or to the nearest arena of a kind.
    public void Travel(string to)
    {
        if (!loader) loader = FindAnyObjectByType<StationLoader>(); Vector3 at; Quaternion turn; var m = to == "4v4" ? "Driftball 4v4" : null; ArenaMatch best = null; if (m != null) foreach (var a in FindObjectsByType<ArenaMatch>(FindObjectsSortMode.None)) if (a.mode == m && a.gates.Length > 0 && a.gates[0].door && (!best || (a.transform.position - Now).sqrMagnitude < (best.transform.position - Now).sqrMagnitude)) best = a;
        if (best) { var d = best.gates[0].door; var up = best.transform.up; var off = Vector3.ProjectOnPlane(d.position - best.transform.position, up).normalized; at = d.position + off * 2.5f; turn = Quaternion.LookRotation(-off, up); }
        else { Transform s = null; if (loader) foreach (var t in loader.starts) if (t && t.name == (to == "Driftblitz" || m != null ? "TackleBall" : to)) s = t; if (!s) return; at = s.position; turn = s.rotation; }
        player.MoveTo(at, turn); Last = Now = player.Eye;
    }
    /// Where a spectator is looking from, if there is one: what is near them runs as well.
    public static Vector3? watch;
    public float Near(Vector3 p) { float d = (Now - p).magnitude; return watch.HasValue ? Mathf.Min(d, (watch.Value - p).magnitude) : d; }
    public static readonly List<StationPad> pads = new List<StationPad>();
    void Awake() { I = this; watch = null; if (!GetComponent<StationTouch>()) gameObject.AddComponent<StationTouch>(); if (!GetComponent<StationHud>()) gameObject.AddComponent<StationHud>(); if (!GetComponent<HeartCore>()) gameObject.AddComponent<HeartCore>(); if (!GetComponent<RailRide>()) gameObject.AddComponent<RailRide>(); StationSounds.I = sounds; KioskBook.I = kiosks; StationSounds.Sfx = PlayerPrefs.GetFloat("station.sfx", 1); StationSounds.Npc = PlayerPrefs.GetFloat("station.npc", 1); StationSounds.Announcer = PlayerPrefs.GetFloat("station.announcer", 1); player.stickTurn = PlayerPrefs.GetInt("station.stickturn", 1) == 1; } void Start() { Now = Last = player.Eye; }
    public void Refuel(float f) => fuel = Mathf.Min(1, fuel + f);
    void OnEnable() { ArenaMatch.Finished += Won; ArenaMatch.GoalBy += Goal; } void OnDisable() { ArenaMatch.Finished -= Won; ArenaMatch.GoalBy -= Goal; }
    void Goal(ArenaMatch m, int by) { if (m == arena && by == team && m.mode.StartsWith("Driftball")) QuestLog.Add("Quest_TKB_Tackleball1_Score"); }
    void Won(ArenaMatch m, int by) { if (m != arena || team < 0 || !m.mode.StartsWith("Driftball")) return; QuestLog.Add("Quest_TKB_Tackleball1_Game"); QuestLog.Add("Quest_Excelsior"); if (by != team) return; QuestLog.Add("Quest_TKB_Tackleball1_Win"); QuestLog.Add("Quest_TKB_Tackleball1_Win3"); QuestLog.Add("Quest_Predator"); }
    void Update()
    {
        if (!ReferenceEquals(teamFrom, null) && !teamFrom) { teamFrom = null; team = -1; }   // that arena is gone
        Last = Now; Now = player.Eye; if ((Now - Last).sqrMagnitude > 400) Last = Now; float dt = Time.deltaTime;
        // BP_VRPawn's boost economy: arenas cost 0.25/s and stop when empty; elsewhere 0.05/s and an empty tank still pushes at 0.65 / 2.
        if (player.Thrusting && !player.Flying) { sinceThrust = 0; if (useFuel) fuel = Mathf.Max(0, fuel - (arena ? .25f : .05f) * dt); } else sinceThrust += dt;
        if (arena) { if (sinceThrust > 1 && fuel < .05f) fuel = Mathf.Min(.05f, fuel + .1f * dt); } else if (sinceThrust > 5) Refuel(.01f * dt);
        player.thrustPower = noBoost ? 0 : !useFuel || fuel > .01f ? 1 : arena ? 0 : .325f;
        foreach (var p in pads) p.Check(Last, Now, player);
    }
    /// Does the path a to b touch the box? (a, b in the box's own space, half = half size)
    public static bool Crosses(Vector3 a, Vector3 b, Vector3 half)
    {
        Vector3 d = b - a; float t0 = 0, t1 = 1;
        for (int i = 0; i < 3; i++) { if (Mathf.Abs(d[i]) < 1e-7f) { if (Mathf.Abs(a[i]) > half[i]) return false; continue; } float p = (-half[i] - a[i]) / d[i], q = (half[i] - a[i]) / d[i]; if (p > q) (p, q) = (q, p); t0 = Mathf.Max(t0, p); t1 = Mathf.Min(t1, q); if (t0 > t1) return false; }
        return true;
    }
}
