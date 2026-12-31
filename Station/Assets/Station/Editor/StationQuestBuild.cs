using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.Build; using UnityEditor.Build.Reporting; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using UnityEngine.XR.OpenXR; using UnityEngine.XR.OpenXR.Features;
/// Makes the standalone Quest version (an APK). tools/quest.sh runs it: that keeps copies of every setting and texture changed here and puts them back afterwards.
public static class StationQuestBuild
{
    public const string Out = "../StarforgeQuest/Starforge.apk"; const string T = "Assets/Starforge/Textures/Game/";
    static void Set(UnityEngine.Object o, params (string p, object v)[] all) { var s = new SerializedObject(o); foreach (var (p, v) in all) { var q = s.FindProperty(p); if (q == null) { Debug.LogError($"KITQ no setting {p} on {o.name}"); continue; } if (v is bool b) { if (q.propertyType == SerializedPropertyType.Boolean) q.boolValue = b; else q.intValue = b ? 1 : 0; } else if (v is int i) { if (q.propertyType == SerializedPropertyType.Enum) q.intValue = i; else q.intValue = i; } else if (v is float f) q.floatValue = f; else q.objectReferenceValue = (UnityEngine.Object)v; } s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(o); }
    /// The headset cannot read the PC's texture formats: the picture lists become ASTC, the skies plain half floats.
    static void Textures()
    {
        foreach (var f in Directory.GetFiles(T, "*.asset"))
        {
            var p = f.Replace('\\', '/'); var o = AssetDatabase.LoadAssetAtPath<Texture>(p);
            if (o is Texture2DArray a && a.format is TextureFormat.DXT1 or TextureFormat.DXT5)
            {
                bool lin = !UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsSRGBFormat(((Texture2DArray)o).graphicsFormat); var src = (Texture2DArray)o; int w = src.width, h = src.height; var n = new Texture2DArray(w, h, src.depth, TextureFormat.ASTC_6x6, false, lin) { name = src.name, wrapMode = src.wrapMode, filterMode = src.filterMode, anisoLevel = src.anisoLevel }; var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, lin ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
                for (int i = 0; i < src.depth; i++) { Graphics.Blit(src, rt, i, 0); RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGBA32, false, lin); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = null; EditorUtility.CompressTexture(t, TextureFormat.ASTC_6x6, TextureCompressionQuality.Normal); Graphics.CopyTexture(t, 0, n, i); n.SetPixelData(t.GetPixelData<byte>(0), 0, i); UnityEngine.Object.DestroyImmediate(t); }
                n.Apply(false, false); RenderTexture.ReleaseTemporary(rt); Put(n, src, p);
            }
            else if (o is Cubemap c && c.format == TextureFormat.BC6H) Put(SkyCopy(c), c, p);
        }
        AssetDatabase.SaveAssets();
    }
    static void Put(Texture n, Texture into, string p) { EditorUtility.CopySerialized(n, into); EditorUtility.SetDirty(into); UnityEngine.Object.DestroyImmediate(n); Debug.Log($"KITQ {Path.GetFileName(p)} -> {into.graphicsFormat}, for the headset"); }
    static void Settings()
    {
        // the eyes are drawn straight to the headset: no copies of the picture or its depth in between, which is what foveation needs
        var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Starforge/URP.asset"); Set(urp, ("m_RequireDepthTexture", false), ("m_SupportsHDR", false), ("m_MSAA", 4), ("m_RenderScale", 1f), ("m_MainLightShadowmapResolution", 1024), ("m_ShadowDistance", 25f), ("m_ShadowCascadeCount", 1)); Set(AssetDatabase.LoadAssetAtPath<ScriptableRendererData>("Assets/Starforge/URP_Renderer.asset"), ("m_IntermediateTextureMode", 0));
        QualitySettings.SetQualityLevel(2, false); QualitySettings.lodBias = 1; QualitySettings.skinWeights = SkinWeights.FourBones; QualitySettings.globalTextureMipmapLimit = 0;
        var x = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android); foreach (var f in x.GetFeatures()) switch (f.GetType().Name)
        {
            case "FoveatedRenderingFeature": f.enabled = true; EditorUtility.SetDirty(f); break; case "MetaQuestTouchProControllerProfile": f.enabled = true; EditorUtility.SetDirty(f); break;
            case "AutomaticDynamicResolutionFeature": f.enabled = true; Set(f, ("m_MinResolutionScalar", .9f), ("m_MaxResolutionScalar", 1f)); break;
        }
        Set(x, ("m_renderMode", 1), ("m_symmetricProjection", true), ("m_optimizeBufferDiscards", true), ("m_foveatedRenderingApi", 1)); AssetDatabase.SaveAssets();
    }
    [MenuItem("Station/Build for Quest (.apk) - use tools\\quest.sh")] public static void Build()
    {
        bool good = false; try
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android) throw new Exception("start Unity with -buildTarget Android"); if (Environment.GetEnvironmentVariable("QUEST_CONVERTED") != "1") Textures(); StationVrBuild.Feel(); Settings(); var a = NamedBuildTarget.Android;
            PlayerSettings.productName = "Starforge"; PlayerSettings.SplashScreen.show = false; PlayerSettings.SplashScreen.showUnityLogo = false; PlayerSettings.companyName = "Private"; PlayerSettings.SetApplicationIdentifier(a, "com.starforge.game"); PlayerSettings.SetScriptingBackend(a, ScriptingImplementation.IL2CPP); PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.SetManagedStrippingLevel(a, ManagedStrippingLevel.Minimal); PlayerSettings.SetIl2CppCodeGeneration(a, Il2CppCodeGeneration.OptimizeSpeed); PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.Android.forceInternetPermission = true; /* the network part is a plugin, so Unity does not notice that it needs the internet */ PlayerSettings.SetMobileMTRendering(a, true); PlayerSettings.graphicsJobs = false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan }); PlayerSettings.Android.bundleVersionCode = (int)((DateTime.UtcNow - new DateTime(2026, 1, 1)).TotalMinutes); var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Station/UI/Logo_Default.png"); if (icon) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle; EditorUserBuildSettings.buildAppBundle = false; EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC; PlayerSettings.Android.splitApplicationBinary = false; bool parts = Environment.GetEnvironmentVariable("QUEST_EXPORT") == "1"; EditorUserBuildSettings.exportAsGoogleAndroidProject = parts; /* only write the project: tools/quest.sh compiles it afterwards, when Unity is closed and its memory is free again */ Directory.CreateDirectory(Path.GetDirectoryName(Out));
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(), locationPathName = parts ? Path.GetDirectoryName(Out) + "/project" : Out, target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android, options = BuildOptions.CompressWithLz4 }); good = r.summary.result == BuildResult.Succeeded; if (!good && parts && Directory.Exists("Temp/StagingArea")) { FileUtil.DeleteFileOrDirectory("Library/StagingKeep"); FileUtil.CopyFileOrDirectory("Temp/StagingArea", "Library/StagingKeep"); Debug.Log("KITQ kept the temporary files"); } /* Unity throws them away when it closes; tools/il2cpp_alone.py goes on with them */
            Debug.Log($"KITQ apk {r.summary.result}, {r.summary.totalSize >> 20} MB, {r.summary.totalTime.TotalMinutes:0.0} minutes, errors {r.summary.totalErrors}"); foreach (var st in r.steps) foreach (var m in st.messages) if (m.type == LogType.Error || m.type == LogType.Exception) Debug.Log("KITQ " + m.content.Substring(0, Math.Min(600, m.content.Length)));
        }
        catch (Exception e) { Debug.LogError("KITQ " + e); }
        if (Application.isBatchMode) EditorApplication.Exit(good ? 0 : 1);
    }
    /// The same sky in the headset's format, number by number.
    static Cubemap SkyCopy(Cubemap c)
    {
        int w = c.width, mips = c.mipmapCount; var n = new Cubemap(w, TextureFormat.RGB9e5Float, mips > 1) { name = c.name, filterMode = c.filterMode, wrapMode = c.wrapMode };
        for (int i = 0; i < 6; i++) for (int m = 0; m < Mathf.Min(mips, n.mipmapCount); m++) { var px = Real(c, i, m); var d = new uint[px.Length]; for (int k = 0; k < d.Length; k++) d[k] = Pack(px[k]); n.SetPixelData(d, m, (CubemapFace)i); }
        n.Apply(false); return n;
    }
    static uint Pack(Color c)
    {
        float r = Mathf.Clamp(c.r, 0, 65408), g = Mathf.Clamp(c.g, 0, 65408), b = Mathf.Clamp(c.b, 0, 65408), max = Mathf.Max(r, g, b); if (!(max > 1e-9f)) return 0; int e = Mathf.Max(-16, Mathf.FloorToInt(Mathf.Log(max, 2))) + 16; double one = Math.Pow(2, e - 24); if ((int)Math.Floor(max / one + .5) == 512) { one *= 2; e++; }
        return (uint)Math.Floor(r / one + .5) | (uint)Math.Floor(g / one + .5) << 9 | (uint)Math.Floor(b / one + .5) << 18 | (uint)e << 27;
    }
    /// What a shader gets from one side of a cube, as real numbers.
    static Color[] Real(Cubemap c, int side, int mip) { int w = Mathf.Max(1, c.width >> mip); var buf = new CommandBuffer(); var rt = RenderTexture.GetTemporary(w, w, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear); var t2 = new Texture2D(Mathf.Max(4, w), Mathf.Max(4, w), c.graphicsFormat, 1, UnityEngine.Experimental.Rendering.TextureCreationFlags.None) { filterMode = FilterMode.Point }; if (w >= 4) Graphics.CopyTexture(c, side, mip, t2, 0, 0); else { UnityEngine.Object.DestroyImmediate(t2); RenderTexture.ReleaseTemporary(rt); buf.Release(); var up = Real(c, side, mip - 1); var o = new Color[w * w]; int uw = w * 2; for (int y = 0; y < w; y++) for (int x = 0; x < w; x++) o[y * w + x] = (up[y * 2 * uw + x * 2] + up[y * 2 * uw + x * 2 + 1] + up[(y * 2 + 1) * uw + x * 2] + up[(y * 2 + 1) * uw + x * 2 + 1]) * .25f; return o; }
        buf.Release(); Graphics.Blit(t2, rt); RenderTexture.active = rt; var t = new Texture2D(w, w, TextureFormat.RGBAFloat, false, true); t.ReadPixels(new Rect(0, 0, w, w), 0, 0); t.Apply(); RenderTexture.active = null; RenderTexture.ReleaseTemporary(rt); var p = t.GetPixels(); UnityEngine.Object.DestroyImmediate(t); UnityEngine.Object.DestroyImmediate(t2); return p; }
    /// The sky alone with each of the headset's settings, to see which one changes it. Changes nothing for good.
    public static void Skies()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Station/Station.unity"); var map = UnityEngine.Object.FindAnyObjectByType<GameFlow>().maps.First(m => m.name == "Orion"); var sky = map.sky; var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Starforge/URP.asset"); var ren = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>("Assets/Starforge/URP_Renderer.asset");
        foreach (var o in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) o.SetActive(false); var c = new GameObject("c").AddComponent<Camera>(); c.clearFlags = CameraClearFlags.Skybox; c.fieldOfView = 85; c.farClipPlane = 1500; RenderSettings.skybox = sky; var rt = new RenderTexture(320, 200, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; c.targetTexture = rt; Directory.CreateDirectory("../pictures/look");
        string all = string.Join(", ", sky.GetTexturePropertyNames().Select(n => n + "=" + (sky.GetTexture(n) ? sky.GetTexture(n).name + " " + sky.GetTexture(n).graphicsFormat : "-"))); Debug.Log($"KITS sky {sky.shader.name} {all} brightness {(sky.HasProperty("_Brightness") ? sky.GetFloat("_Brightness") : -1)} mips {(sky.HasProperty("_Tex") ? sky.GetTexture("_Tex").mipmapCount : 0)}");
        void Look_(string n) { c.Render(); c.Render(); RenderTexture.active = rt; var t = new Texture2D(320, 200, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 320, 200), 0, 0); RenderTexture.active = null; File.WriteAllBytes($"../pictures/look/sky_{n}.png", t.EncodeToPNG()); Debug.Log($"KITS {n}: {Mean(t.GetPixels())}"); }
        c.transform.rotation = Quaternion.Euler(10, 200, 0); Look_("0_pc"); var tex = sky.GetTexture("_Tex") as Cubemap; var n2 = SkyCopy(tex); var m2 = new Material(sky); m2.SetTexture("_Tex", n2); RenderSettings.skybox = m2; Look_("1_converted");
        var copy = UnityEngine.Object.Instantiate(tex); EditorUtility.CopySerialized(n2, copy); m2.SetTexture("_Tex", copy); Look_("2_copied_over"); RenderSettings.skybox = sky;
        var keepH = urp.supportsHDR; urp.supportsHDR = false; Look_("3_no_hdr"); urp.supportsHDR = keepH; var keepD = urp.supportsCameraDepthTexture; urp.supportsCameraDepthTexture = false; Look_("4_no_depth"); urp.supportsCameraDepthTexture = keepD; int q = QualitySettings.globalTextureMipmapLimit; Look_("5_pc_again");
        EditorApplication.Exit(0);
    }
    static string Mean(Color[] p) { double r = 0, g = 0, b = 0; foreach (var c in p) { r += c.r; g += c.g; b += c.b; } return $"({r / p.Length:0.0000} {g / p.Length:0.0000} {b / p.Length:0.0000})"; }
    /// Pictures of every map with the headset's textures and settings (tools/questlook.sh).
    public static void Look() { try { if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android) throw new Exception("start Unity with -buildTarget Android"); Textures(); Settings(); } catch (Exception e) { Debug.LogError("KITQ " + e); EditorApplication.Exit(1); return; } StationLook.Pictures(); }
    /// The first half on its own. It needs the graphics card; the build itself does not, and with it Unity would unpack every headset texture into memory.
    public static void Convert() { bool good = false; try { if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android) throw new Exception("start Unity with -buildTarget Android"); Textures(); Settings(); good = true; Debug.Log("KITQ converted"); } catch (Exception e) { Debug.LogError("KITQ " + e); } EditorApplication.Exit(good ? 0 : 1); }
    /// Only brings everything in for the headset, so that a stop halfway loses nothing.
    public static void Import() { Debug.Log($"KITQ imported for {EditorUserBuildSettings.activeBuildTarget}"); EditorApplication.Exit(0); }
}
