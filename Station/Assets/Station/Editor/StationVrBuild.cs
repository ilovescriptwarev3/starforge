using System; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.Build.Reporting; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.XR.OpenXR;
/// Makes the game itself as a Windows .exe, for a headset on Link or without one, and tests VR with a pretend headset.
public static class StationVrBuild
{
    public const string Out = "../Starforge/Starforge.exe";
    [MenuItem("Station/Build the game with VR (.exe)")] public static void Build()
    {
        var name = PlayerSettings.productName; var company = PlayerSettings.companyName; bool good = false;
        try
        {
            Feel(); StationHudBuild.Install(); PlayerSettings.productName = "Starforge"; PlayerSettings.SplashScreen.show = false; PlayerSettings.SplashScreen.showUnityLogo = false; PlayerSettings.companyName = "Private";
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(), locationPathName = Out, target = BuildTarget.StandaloneWindows64, options = BuildOptions.CompressWithLz4 }); good = r.summary.result == BuildResult.Succeeded;
            Debug.Log($"KITC game {r.summary.result}, {r.summary.totalSize >> 20} MB, {r.summary.totalTime.TotalMinutes:0.0} minutes, errors {r.summary.totalErrors}"); foreach (var st in r.steps) foreach (var m in st.messages) if (m.type == LogType.Error || m.type == LogType.Exception) Debug.Log("KITC " + m.content.Split('\n')[0]);
        }
        finally { PlayerSettings.productName = name; PlayerSettings.companyName = company; AssetDatabase.SaveAssets(); }
        if (Application.isBatchMode) EditorApplication.Exit(good ? 0 : 1);
    }
    [Serializable] class JL { public string[] wavs; public float db, cents; public PlayerFeel.Curve[] curves; } [Serializable] class JS { public JL[] layers; } [Serializable] class JE { public string key, by; public float[] at; public float far; public JS[] states; } [Serializable] class JF { public JE[] sounds; public PlayerFeel.Feel[] feels; }
    /// The player's own sounds and vibrations, from Data/player.json.
    [MenuItem("Station/Update player sounds and vibrations")] public static void Feel()
    {
        AssetDatabase.Refresh(); StationGameplay.Sounds(); const string P = "Assets/Station/Resources/PlayerFeel.asset"; Directory.CreateDirectory("Assets/Station/Resources"); var d = JsonUtility.FromJson<JF>(File.ReadAllText("Data/player.json")); var a = AssetDatabase.LoadAssetAtPath<PlayerFeel>(P); bool isNew = !a; if (isNew) a = ScriptableObject.CreateInstance<PlayerFeel>(); int none = 0, all = 0;
        AudioClip C(string w) { all++; var c = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Station/Sound/" + w + ".ogg"); if (!c) none++; return c; }
        a.feels = d.feels; a.sounds = d.sounds.Select(e => new PlayerFeel.Sound { key = e.key, by = e.by, at = e.at, far = e.far, states = e.states.Select(s => new PlayerFeel.State { layers = s.layers.Select(l => new PlayerFeel.Layer { clips = l.wavs.Select(C).ToArray(), db = l.db, cents = l.cents, curves = l.curves }).ToArray() }).ToArray() }).ToArray();
        if (isNew) AssetDatabase.CreateAsset(a, P); else EditorUtility.SetDirty(a); AssetDatabase.SaveAssetIfDirty(a); Debug.Log($"KITHMD player sounds {a.sounds.Length}, recordings {all}, missing {none}, vibrations {a.feels.Length}");
    }
    /// The settings changed here are never saved.
    public static void Test()
    {
        Feel(); QualitySettings.globalTextureMipmapLimit = 2; EditorSceneManager.OpenScene("Assets/Station/Station.unity"); UnityEngine.Object.FindAnyObjectByType<GameFlow>().begin = GameFlow.First.Orion; var lo = UnityEngine.Object.FindAnyObjectByType<StationLoader>(); lo.loadEverything = false; lo.loadDistance = 1; lo.unloadDistance = 1e6f; if (System.Environment.GetEnvironmentVariable("RAILS") == "1") { QualitySettings.globalTextureMipmapLimit = 4; lo.startAt = StationLoader.Start_.Transit; lo.loadDistance = -1; lo.unloadDistance = -1; }
        foreach (var f in OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Standalone).GetFeatures()) if (f.GetType().Name is "MockRuntime" or "ConformanceAutomationFeature") { f.enabled = true; EditorUtility.SetDirty(f); }
        if (EditorBuildSettings.TryGetConfigObject(UnityEngine.XR.Management.XRGeneralSettings.k_SettingsKey, out UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget all)) { var x = all.SettingsForBuildTarget(BuildTargetGroup.Standalone); x.InitManagerOnStart = false; EditorUtility.SetDirty(x); }
        SessionState.SetBool("KITHMD", true); EditorApplication.EnterPlaymode();
    }
    [InitializeOnLoadMethod] static void Watch() { if (SessionState.GetBool("KITHMD", false)) EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredPlayMode) { SessionState.SetBool("KITHMD", false); new GameObject("Test").AddComponent<VrTestRun>(); } }; }
}
