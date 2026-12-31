using System; using System.Linq; using UnityEditor; using UnityEditor.Build; using UnityEditor.Build.Reporting; using UnityEngine; using UnityEngine.XR.Management;
/// Makes the spectator client: a Windows game of its own that opens straight into the spectator.
public static class StationClient
{
    public const string Out = "../StarforgeSpectator/StarforgeSpectator.exe";
    /// The kiosk round the giant browser, with the places from BP_Station_Browser_Kiosk: SM_CosmeticsKioskA 1.3 times as wide, and the screen 22 cm across, 36 up and 19 forward, leaning back 40 degrees.
    static void Kiosk()
    {
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.FindAssets("SM_CosmeticsKioskA t:Mesh", new[] { "Assets/Station/Meshes" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(x => x).First()); var paint = AssetDatabase.LoadAssetAtPath<Material>("Assets/Starforge/Materials/MI_Kiosk_A_Unlit.mat");
        var screen = Matrix4x4.TRS(UE.ToUnity(new Vector3(-21.69643f, 18.845749f, 36.333088f)), Quaternion.LookRotation(new Vector3(0, -.64279f, -.76604f), new Vector3(0, .76604f, -.64279f)), Vector3.one); var m = screen.inverse * Matrix4x4.TRS(UE.ToUnity(new Vector3(-8.949798f, 0, 0)), Quaternion.identity, new Vector3(1.3f, 1, 1));
        var o = new GameObject("SpectatorKiosk"); var c = new GameObject("Kiosk", typeof(MeshFilter), typeof(MeshRenderer)); c.transform.SetParent(o.transform, false); c.transform.localPosition = m.GetPosition(); c.transform.localRotation = m.rotation; c.transform.localScale = new Vector3(1.3f, 1, 1); c.GetComponent<MeshFilter>().sharedMesh = mesh; c.GetComponent<MeshRenderer>().sharedMaterials = Enumerable.Repeat(paint, mesh.subMeshCount).ToArray();
        PrefabUtility.SaveAsPrefabAsset(o, "Assets/Station/Resources/SpectatorKiosk.prefab"); UnityEngine.Object.DestroyImmediate(o); Debug.Log($"KITC kiosk {mesh.name}, {mesh.subMeshCount} parts, paint {(bool)paint}, at {m.GetPosition()}");
    }
    [MenuItem("Station/Build spectator client (.exe)")] public static void Build()
    {
        Kiosk(); StationExtras.InstallSpectator(); var name = PlayerSettings.productName; var company = PlayerSettings.companyName; var icons = PlayerSettings.GetIcons(NamedBuildTarget.Standalone, IconKind.Application); XRGeneralSettings xr = null; bool xrOn = false; bool good = false;
        try
        {
            if (EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget all)) { xr = all.SettingsForBuildTarget(BuildTargetGroup.Standalone); if (xr) { xrOn = xr.InitManagerOnStart; xr.InitManagerOnStart = false; EditorUtility.SetDirty(xr); } }   // no headset for this one
            PlayerSettings.productName = "Starforge Spectator"; PlayerSettings.SplashScreen.show = false; PlayerSettings.SplashScreen.showUnityLogo = false; PlayerSettings.companyName = "Private"; var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Station/UI/Logo_Default.png"); if (icon) PlayerSettings.SetIcons(NamedBuildTarget.Standalone, Enumerable.Repeat(icon, PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application).Length).ToArray(), IconKind.Application);
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(), locationPathName = Out, target = BuildTarget.StandaloneWindows64, options = BuildOptions.CompressWithLz4, extraScriptingDefines = new[] { "SPECTATOR_CLIENT" } });
            good = r.summary.result == BuildResult.Succeeded;
            if (good) { var boot = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Out), "StarforgeSpectator_Data/boot.config"); System.IO.File.WriteAllLines(boot, System.IO.File.ReadAllLines(boot).Where(l => !l.StartsWith("xrsdk-pre-init"))); var debug = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Out), "Starforge Spectator_BurstDebugInformation_DoNotShip"); if (System.IO.Directory.Exists(debug)) System.IO.Directory.Delete(debug, true); }
             Debug.Log($"KITC client {r.summary.result}, {r.summary.totalSize >> 20} MB, {r.summary.totalTime.TotalMinutes:0.0} minutes, errors {r.summary.totalErrors}"); foreach (var st in r.steps) foreach (var m in st.messages) if (m.type == LogType.Error || m.type == LogType.Exception) Debug.Log("KITC " + m.content.Split('\n')[0]);
        }
        finally { PlayerSettings.productName = name; PlayerSettings.companyName = company; PlayerSettings.SetIcons(NamedBuildTarget.Standalone, icons, IconKind.Application); if (xr) { xr.InitManagerOnStart = xrOn; EditorUtility.SetDirty(xr); } AssetDatabase.SaveAssets(); }
        if (Application.isBatchMode) EditorApplication.Exit(good ? 0 : 1);
    }
}
