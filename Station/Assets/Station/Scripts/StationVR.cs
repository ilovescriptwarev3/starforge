using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEngine; using UnityEngine.XR; using UnityEngine.XR.Management;
/// Lets you put the headset on at any time. Unity by itself looks for one only once, at the start; this keeps looking for as long as there is none.
public class StationVR : MonoBehaviour
{
    public static StationVR I; /// What the last look found.
    public string State { get; private set; } = "no headset"; public int Tries { get; private set; } [NonSerialized] public Func<bool> there = Present; float next = 2; bool floor; static readonly List<XRInputSubsystem> inputs = new List<XRInputSubsystem>();
#if !SPECTATOR_CLIENT
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (Application.isBatchMode || I || !FindAnyObjectByType<DriftPlayer>()) return; var o = new GameObject("VR"); DontDestroyOnLoad(o); I = o.AddComponent<StationVR>(); }
#endif
    /// Meta's software says when a headset is linked. Asking it costs nothing, starting VR without a headset does.
    static bool Present()
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        try { if (System.Threading.EventWaitHandle.TryOpenExisting("OculusHMDConnected", out var e)) using (e) return e.WaitOne(0); } catch (UnauthorizedAccessException) { }
#endif
        return !asked && (asked = true);   // other headsets have no such sign: looked for once more after the start
    }
    static bool asked; static XRManagerSettings Manager => XRGeneralSettings.Instance ? XRGeneralSettings.Instance.Manager : null;
    void Start()
    {
        asked = false; if (Manager && Manager.activeLoader) State = "connected"; var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-stationtest"); if (!Application.isEditor && i >= 0 && i + 1 < a.Length) StartCoroutine(Check(a[i + 1]));
    }
    void Update()
    {
        var m = Manager; if (!m) return;
        if (m.activeLoader) { State = "connected"; Application.runInBackground = true; /* the headset goes on when another window is in front */ if (!floor) Floor(); return; }
        State = "no headset"; floor = false; if (Time.unscaledTime < next || Spectator.I && Spectator.I.On) return; next = Time.unscaledTime + 2; if (!there()) return;
        Tries++; next = Time.unscaledTime + 10; m.InitializeLoaderSync(); if (!m.activeLoader) return; m.StartSubsystems(); State = "connected"; Debug.Log("VR headset connected");
    }
    /// Heights are measured from your floor.
    void Floor() { SubsystemManager.GetSubsystems(inputs); foreach (var s in inputs) if (s.running) floor |= s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor); }
    /// Started with -stationtest <folder>: goes from the start to the station by itself, writes down how it went and closes.
    IEnumerator Check(string folder)
    {
        Directory.CreateDirectory(folder); var log = new List<string>(); int errors = 0; void Say(string s) { log.Add($"{Time.realtimeSinceStartup:0.0}s {s}"); File.WriteAllLines(Path.Combine(folder, "report.txt"), log); }
        Application.logMessageReceived += (t, st, k) => { if (k == LogType.Exception || k == LogType.Error) { if (++errors < 20) Say("ERROR " + t); } }; Application.runInBackground = true;
        IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); var t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); t.Apply(); File.WriteAllBytes(Path.Combine(folder, n + ".png"), t.EncodeToPNG()); Destroy(t); }
        IEnumerator At(string map) { while (Time.realtimeSinceStartup < 150 && (!GameFlow.I || GameFlow.I.Busy || GameFlow.I.At != map)) yield return null; Say($"in {GameFlow.I.At}, headset: {State}, flying {GameFlow.I.player.Flying}"); yield return new WaitForSeconds(3); }
        Say($"graphics {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName}"); yield return At("Shuttle"); yield return Shot("1_shuttle");
        void Light_(string w) { foreach (var d in FindObjectsByType<StationDistrict>(FindObjectsSortMode.None)) { int wrong = 0; string ex = ""; var maps = LightmapSettings.lightmaps; for (int i = 0; i < d.lit.Length; i++) { var r = d.lit[i]; if (!r) continue; int k = r.lightmapIndex; var have = k >= 0 && k < maps.Length ? maps[k].lightmapColor : null; var want = d.lightTextures[d.litTexture[i]]; if (have != want || r.lightmapScaleOffset != d.litScale[i]) { wrong++; if (wrong < 4) ex += $" [{r.name}: index {k} of {maps.Length}, has {(have ? have.name : "none")}, wants {(want ? want.name : "none")}, scale {r.lightmapScaleOffset} for {d.litScale[i]}]"; } } Say($"{w}: {d.name} {d.lit.Length} lit, {wrong} wrong{ex}; batched {d.lit.Count(r => r && r.isPartOfStaticBatch)}"); } } Light_("light");
        GameFlow.I.Go("Orion"); yield return At("Orion"); yield return Shot("2_station"); Light_("light"); Say($"light lists corrected {StationDistrict.Mended} times"); GameFlow.I.Go("Shuttle"); yield return At("Shuttle"); yield return Shot("3_shuttle_again"); Light_("back");
        Say($"memory {System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 >> 20} MB"); Say($"finished, errors {errors}"); Application.Quit();
    }
}
