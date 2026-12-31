using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

[Serializable] public class KitLight { public string name, sky, reflection; public float[] star, sunForward, sunColor, ambientUp, ambientSide, ambientDown, skyRotation; public float sunIntensity; }
[Serializable] public class KitLights { public KitLight[] presets; }

public class OrionSkyImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Starforge/Lighting/") || !assetPath.EndsWith(".hdr") || !assetImporter.importSettingsMissing) return;
        var t = (TextureImporter)assetImporter; t.textureShape = TextureImporterShape.TextureCube; t.generateCubemap = TextureImporterGenerateCubemap.Cylindrical;
        t.maxTextureSize = 2048; t.wrapMode = TextureWrapMode.Clamp;
        var s = new TextureImporterSettings(); t.ReadTextureSettings(s); s.seamlessCubemap = true; t.SetTextureSettings(s);
    }
}

/// Menu: Starforge > Lighting > (season). Changes only the open scene's sun, sky and ambient light.
public static class OrionLighting
{
    const string Root = "Assets/Starforge/";
    [MenuItem("Starforge/Lighting/Summer 26")] static void A() => Apply("Summer 26");
    [MenuItem("Starforge/Lighting/Spring 26")] static void B() => Apply("Spring 26");
    [MenuItem("Starforge/Lighting/March 26")] static void C() => Apply("March 26");
    [MenuItem("Starforge/Lighting/Winter 25")] static void D() => Apply("Winter 25");
    [MenuItem("Starforge/Lighting/August 25")] static void E() => Apply("August 25");
    [MenuItem("Starforge/Lighting/Blue nebula")] static void F() => Apply("Blue nebula");

    static Color Lin(float[] c) => new Color(c[0], c[1], c[2]).gamma;
    public static void Apply(string name)
    {
        var p = JsonUtility.FromJson<KitLights>(File.ReadAllText(Root + "lighting.json")).presets.First(x => x.name == name);
        var sun = RenderSettings.sun ? RenderSettings.sun : UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional);
        if (!sun) { sun = new GameObject("Sun").AddComponent<Light>(); Undo.RegisterCreatedObjectUndo(sun.gameObject, "Orion lighting"); }
        Undo.RecordObjects(new UnityEngine.Object[] { sun, sun.transform }, "Orion lighting");
        sun.type = LightType.Directional; sun.useColorTemperature = false; sun.shadows = LightShadows.Soft; sun.intensity = p.sunIntensity;
        sun.color = new Color(p.sunColor[0], p.sunColor[1], p.sunColor[2]);
        sun.transform.rotation = Quaternion.LookRotation(new Vector3(p.sunForward[0], p.sunForward[1], p.sunForward[2]));

        var path = Root + "Lighting/Sky " + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Starforge/Sky")); AssetDatabase.CreateAsset(m, path); }
        var q = p.skyRotation; m.SetTexture("_Tex", AssetDatabase.LoadAssetAtPath<Cubemap>(Root + "Lighting/" + p.sky + ".hdr")); m.SetVector("_Rotation", new Vector4(q[0], q[1], q[2], q[3])); EditorUtility.SetDirty(m);
        RenderSettings.sun = sun; RenderSettings.skybox = m; RenderSettings.fog = false;   // the game leaves its fog off
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = Lin(p.ambientUp); RenderSettings.ambientEquatorColor = Lin(p.ambientSide); RenderSettings.ambientGroundColor = Lin(p.ambientDown);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = AssetDatabase.LoadAssetAtPath<Cubemap>(Root + "Lighting/" + p.reflection + ".hdr");
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene()); AssetDatabase.SaveAssets();
    }

    // Batch: light MyMap, then photograph a small set of pieces under every preset (nothing from that is saved).
    public static void Setup()
    {
        var sc = EditorSceneManager.OpenScene("Assets/MyMap.unity"); Apply("Summer 26"); Debug.Log("KITL saved " + EditorSceneManager.SaveScene(sc));
        ShaderUtil.allowAsyncCompilation = false;
        void Put(string n, Vector3 pos, float yaw, float scale = 1) { var g = AssetDatabase.FindAssets(n + " t:Model").Select(AssetDatabase.GUIDToAssetPath).First(x => Path.GetFileNameWithoutExtension(x) == n); var o = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(g)); o.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0)); o.transform.localScale *= scale; }
        Put("SM_Crate_01a", new Vector3(-2, 0, 2), 20); Put("SM_Barrel_01a_CB", new Vector3(-.6f, 0, 2.6f), 40); Put("SM_Bush_Mech_1m_01c", new Vector3(1.2f, 0, 3), 15);
        Put("SM_Door_Bulkhead_Frame_01a_CG1", new Vector3(3.4f, 0, 4), 90); for (int i = 0; i < 4; i++) Put("SM_Wall_1m_T_01", new Vector3(-3.5f + i * 2.4f, 0, 7), 180);
        var c = Camera.main; c.transform.position = new Vector3(0, 1.8f, -4); c.fieldOfView = 75; c.farClipPlane = 1000; c.transform.rotation = Quaternion.Euler(-6, 0, 0);
        const int W = 560, H = 330; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; c.targetTexture = rt; var sheet = new Texture2D(W * 2, H * 6);
        var all = JsonUtility.FromJson<KitLights>(File.ReadAllText(Root + "lighting.json")).presets;
        for (int i = 0; i < 6; i++)
        {
            Apply(all[i].name);
            void Shot(int col) { c.Render(); c.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), col * W, (5 - i) * H); }
            c.transform.SetPositionAndRotation(new Vector3(0, 1.8f, -4), Quaternion.Euler(-6, 0, 0)); Shot(0);
            c.transform.SetPositionAndRotation(new Vector3(0, 500, 0), Quaternion.LookRotation(new Vector3(all[i].star[0], all[i].star[1], all[i].star[2]))); Shot(1);   // star must be dead centre
            Debug.Log($"KITL {all[i].name} sky={RenderSettings.skybox.GetTexture("_Tex")} refl={RenderSettings.customReflectionTexture}");
        }
        sheet.Apply(); File.WriteAllBytes("../lighting_check.png", sheet.EncodeToPNG());
    }
}
