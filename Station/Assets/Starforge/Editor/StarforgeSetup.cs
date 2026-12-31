using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[Serializable] public class KitFx { public string texA, texB, cut; public float[] color, tileA, tileB, speedA, speedB, dark; public float opacity, edge; public bool solid, noise; }
[Serializable] public class KitMat { public bool glowThird; public float[] glowUV; public string detail, team; public float detailTile, detailAmount; public float[] teamBase, teamHome, teamAway; public KitFx fx; public string name, baseMap, swatch, mask, emission, source; public float[] tint, glow, tile; public bool glass, glowSwatch; }
[Serializable] public class KitFile { public KitMat[] materials; }

/// Import settings for everything under Starforge, so new files dropped in get the same treatment.
public class OrionKitImport : AssetPostprocessor
{
    const string Root = "Assets/Starforge/";
    static HashSet<string> dataMaps;
    static bool IsData(string file)
    {
        if (dataMaps == null)
        {
            var mats = StarforgeSetup.Load().materials;
            dataMaps = new HashSet<string>(mats.SelectMany(m => new[] { m.mask, m.team, System.Text.RegularExpressions.Regex.IsMatch(m.emission ?? "", "Screen|Monitor|Poster|Logo") ? "" : m.emission }).Where(s => !string.IsNullOrEmpty(s)));
            dataMaps.ExceptWith(mats.Select(m => m.baseMap));
        }
        return dataMaps.Contains(file);
    }
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root + "Textures/") || !assetImporter.importSettingsMissing) return;
        var t = (TextureImporter)assetImporter;
        t.maxTextureSize = 2048; t.sRGBTexture = !IsData(Path.GetFileName(assetPath)); t.anisoLevel = 4;
        // Palettes are blocks of flat colour: mipmaps would bleed neighbouring colours together.
        if (assetPath.Contains("ColorSwatch")) { t.mipmapEnabled = false; t.maxTextureSize = 1024; }
    }
    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Root + "Models/") || !assetImporter.importSettingsMissing) return;
        var m = (ModelImporter)assetImporter;
        m.importAnimation = false; m.animationType = ModelImporterAnimationType.None; m.importCameras = false; m.importLights = false;
        m.importBlendShapes = false; m.addCollider = true; m.isReadable = true; /* DriftPlayer reads the triangles */ m.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
    }
    // Uses the kit material with the same name as the slot.
    Material OnAssignMaterialModel(Material source, Renderer r)
    {
        if (!assetPath.StartsWith(Root + "Models/")) return null;
        var n = source.name + ".mat"; return AssetDatabase.LoadAssetAtPath<Material>("Assets/Station/Materials/Game/" + n) ?? AssetDatabase.LoadAssetAtPath<Material>(Root + "Materials/" + n);
    }
    // A piece you drag into the station is solid right away, like the station's own; grab bars are climbable. (Ticks on the piece: Station Piece.)
    void OnPostprocessModel(GameObject g)
    {
        if (!assetPath.StartsWith(Root + "Models/")) return; foreach (var f in g.GetComponentsInChildren<MeshFilter>(true)) { var p = f.gameObject.AddComponent<StationPiece>(); p.solid = true; p.climb = f.name.Contains("GrabBar") || Path.GetFileName(assetPath).Contains("GrabBar"); }
    }
}

public static class StarforgeSetup
{
    const string Root = "Assets/Starforge/";
    static string from = "kit.json"; public static KitFile Load() => JsonUtility.FromJson<KitFile>(File.ReadAllText(Root + from));
    /// Batch, before the models are there: the materials that only the kit uses (kit_extra.json).
    public static void KitMaterials() { from = "kit_extra.json"; Materials(); from = "kit.json"; EditorApplication.Exit(0); }
    /// Batch: checks the building kit in Models/.
    public static void Kit()
    {
        int n = 0, bare = 0, solid = 0, empty = 0; var miss = new HashSet<string>();
        foreach (var id in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Starforge/Models" })) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(id)); if (!g) continue; n++; var rs = g.GetComponentsInChildren<MeshRenderer>(true); if (rs.Length == 0) empty++; if (g.GetComponentInChildren<StationPiece>(true)) solid++; foreach (var m in rs.SelectMany(r => r.sharedMaterials)) if (!m || !AssetDatabase.GetAssetPath(m).EndsWith(".mat")) { bare++; miss.Add(m ? m.name : "none"); } if (n % 200 == 0) { EditorUtility.UnloadUnusedAssetsImmediate(); } }
        Debug.Log($"KITX {n} pieces, {solid} solid, {empty} without a mesh, {bare} slots without a kit material: {string.Join(", ", miss.Take(40))}"); EditorApplication.Exit(0);
    }

    static void Pipeline()
    {
        if (GraphicsSettings.defaultRenderPipeline != null) return;
        var rd = ScriptableObject.CreateInstance<UniversalRendererData>();
        AssetDatabase.CreateAsset(rd, "Assets/Starforge/URP_Renderer.asset");
        ResourceReloader.ReloadAllNullIn(rd, UniversalRenderPipelineAsset.packagePath);
        var a = UniversalRenderPipelineAsset.Create(rd); a.msaaSampleCount = 4;
        AssetDatabase.CreateAsset(a, "Assets/Starforge/URP.asset");
        GraphicsSettings.defaultRenderPipeline = a; QualitySettings.renderPipeline = a;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Starforge/Rebuild materials")]
    public static void Materials()
    {
        Pipeline();
        var sh = Shader.Find("Starforge/Lit");
        Texture2D T(string n) => string.IsNullOrEmpty(n) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/" + n);
        int made = 0, missing = 0;
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var k in Load().materials)
            {
                if (GameMats.Replaced.Contains(k.name)) continue;
                var path = Root + "Materials/" + k.name + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path); bool isNew = m == null;
                if (isNew) m = new Material(sh) { name = k.name };
                if (k.fx != null && k.fx.color != null && k.fx.color.Length == 3)
                {
                    var x = k.fx; m.shader = Shader.Find("Starforge/Effect"); m.SetTexture("_MainTex", T(x.texA)); m.SetTexture("_TexB", T(x.texB)); m.SetTexture("_CutMap", T(x.cut)); m.SetTextureScale("_MainTex", new Vector2(x.tileA[0], x.tileA[1])); m.SetTextureScale("_TexB", new Vector2(x.tileB[0], x.tileB[1])); m.SetColor("_BaseColor", new Color(x.color[0], x.color[1], x.color[2], x.opacity)); m.SetColor("_Dark", new Color(x.dark[0], x.dark[1], x.dark[2]).gamma);
                    m.SetVector("_Speed", new Vector4(x.speedA[0], x.speedA[1], x.speedB[0], x.speedB[1])); m.SetFloat("_Edge", x.edge); m.SetFloat("_Solid", x.solid ? 1 : 0); m.SetFloat("_Noise", x.noise ? 1 : 0); bool cutout = !string.IsNullOrEmpty(x.cut); m.SetFloat("_SrcBlend", x.solid ? 1 : 5); m.SetFloat("_DstBlend", x.solid ? 0 : cutout ? 10 : 1); m.SetFloat("_ZWrite", x.solid ? 1 : 0); m.renderQueue = x.solid ? 2000 : 3000; m.SetOverrideTag("RenderType", x.solid ? "Opaque" : "Transparent"); m.enableInstancing = true;
                    if (isNew) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m); made++; continue;
                }
                m.shader = sh;
                void Set(string p, string n) { var t = T(n); if (t == null && !string.IsNullOrEmpty(n)) { missing++; Debug.LogWarning("KIT missing " + n); } m.SetTexture(p, t); }
                Set("_BaseMap", k.baseMap); Set("_SwatchMap", k.swatch); Set("_MaskMap", k.mask); Set("_EmissionMap", k.emission);
                m.SetColor("_BaseColor", new Color(k.tint[0], k.tint[1], k.tint[2], 1).gamma * new Color(1, 1, 1, k.glass ? .3f : 1));
                m.SetColor("_EmissionColor", new Color(k.glow[0], k.glow[1], k.glow[2]));
                if (k.tile != null && k.tile.Length == 2) m.SetTextureScale("_BaseMap", new Vector2(k.tile[0], k.tile[1])); m.SetFloat("_GlowSwatch", k.glowSwatch ? 1 : 0); m.SetFloat("_GlowThird", k.glowThird ? 1 : 0); if (k.glowUV != null && k.glowUV.Length == 4) m.SetVector("_GlowUV", new Vector4(k.glowUV[0], k.glowUV[1], k.glowUV[2], k.glowUV[3]));
                Set("_DetailMap", k.detail); m.SetFloat("_DetailTiling", k.detailTile > 0 ? k.detailTile : 1); m.SetFloat("_DetailAmount", string.IsNullOrEmpty(k.detail) ? 0 : k.detailAmount); bool team = !string.IsNullOrEmpty(k.team); Set("_TeamMask", k.team); m.SetFloat("_UseTeam", team ? 1 : 0); if (team) { Color C(float[] c) => new Color(c[0], c[1], c[2]).gamma; m.SetColor("_TeamBase", C(k.teamBase)); m.SetColor("_TeamHome", C(k.teamHome)); m.SetColor("_TeamAway", C(k.teamAway)); }
                m.enableInstancing = true;
                if (k.glass)
                {
                    m.SetFloat("_SrcBlend", 5); m.SetFloat("_DstBlend", 10); m.SetFloat("_ZWrite", 0); m.SetFloat("_Smoothness", .9f);
                    m.renderQueue = 3000; m.SetOverrideTag("RenderType", "Transparent"); m.SetShaderPassEnabled("DepthOnly", false); m.SetShaderPassEnabled("ShadowCaster", false);
                }
                if (isNew) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
                made++;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); AssetDatabase.SaveAssets(); }
        Debug.Log($"KIT materials {made} missing textures {missing} shader ok {sh != null && !ShaderUtil.ShaderHasError(sh)}");
    }

    public static void Finish()
    {
        Materials();
        const string path = "Assets/MyMap.unity"; if (File.Exists(path)) return;
        var sc = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var f = GameObject.CreatePrimitive(PrimitiveType.Plane); f.name = "Temporary floor (delete me)"; f.transform.localScale = Vector3.one * 5;
        f.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Root + "Materials/MI_BasicColor_GrayMedium.mat");
        Debug.Log("KIT scene saved " + EditorSceneManager.SaveScene(sc, path));
    }

    /// Batch check: every model has a mesh, a sane size and kit materials. Also renders a picture.
    public static void Verify()
    {
        int n = 0, noMesh = 0, badMat = 0, noSwatchUV = 0, badXform = 0; var bad = new List<string>();
        var paths = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Starforge/Models" }).Select(AssetDatabase.GUIDToAssetPath).ToList();
        foreach (var p in paths)
        {
            n++; var g = AssetDatabase.LoadAssetAtPath<GameObject>(p); var rs = g.GetComponentsInChildren<MeshRenderer>();
            if (rs.Length == 0) { noMesh++; bad.Add("nomesh " + p); continue; }
            if (g.transform.localScale != Vector3.one || Quaternion.Angle(g.transform.localRotation, Quaternion.identity) > .1f) { badXform++; if (badXform < 5) bad.Add($"xform {p} {g.transform.localScale} {g.transform.localEulerAngles}"); }
            foreach (var r in rs)
            {
                if (r.sharedMaterials.Any(m => m == null || m.shader.name != "Starforge/Lit")) { badMat++; bad.Add("mat " + p + " " + string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "null"))); }
                if (r.sharedMaterials.Any(m => m && m.HasProperty("_SwatchMap") && m.GetTexture("_SwatchMap")) && !r.GetComponent<MeshFilter>().sharedMesh.HasVertexAttribute(VertexAttribute.TexCoord2)) noSwatchUV++;
            }
        }
        Debug.Log($"KIT verify models {n} noMesh {noMesh} badMaterial {badMat} badTransform {badXform} paletteWithoutUV2 {noSwatchUV}\n" + string.Join("\n", bad.Take(40)));
        Picture(paths);
    }

    static void Picture(List<string> paths)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var want = new[] { "SM_Door_Bulkhead_Frame_01a_CG1", "SM_Door_Bulkhead_Exterior_4m_01a_CG3_E2", "SM_Barrel_01a_CB", "SM_Crate_01a", "SM_Bush_Mech_1m_01c", "SM_Wall_1m_T_01", "SM_CLB_CentralPond_01", "SM_QuestKioskBeacon_02" };
        var pick = want.Select(w => paths.FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == w)).Where(p => p != null).ToList();
        for (int i = 0; pick.Count < 40 && i < 40; i++) { var p = paths[(int)((long)i * paths.Count / 40)]; if (!pick.Contains(p)) pick.Add(p); }
        for (int i = 0; i < pick.Count; i++)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(pick[i]));
            var rs = g.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            var h = new GameObject("h"); h.transform.position = b.center; g.transform.SetParent(h.transform, true);
            h.transform.localScale = Vector3.one * (2.3f / Mathf.Max(b.size.x, b.size.y, b.size.z)); h.transform.rotation = Quaternion.Euler(-15, 35, 0);
            h.transform.position = new Vector3(i % 8 * 2.8f, -(i / 8) * 2.6f, 0);
        }
        var l = new GameObject("sun").AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.3f; l.transform.rotation = Quaternion.Euler(40, 30, 0);
        RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.55f, .58f, .65f);
        var c = new GameObject("cam").AddComponent<Camera>(); c.orthographic = true; c.orthographicSize = 6.8f; c.transform.position = new Vector3(9.8f, -5.2f, -30); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(.3f, .33f, .4f);
        var rt = new RenderTexture(1500, 880, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        c.targetTexture = rt; ShaderUtil.allowAsyncCompilation = false; c.Render(); c.Render(); RenderTexture.active = rt; var t = new Texture2D(1500, 880); t.ReadPixels(new Rect(0, 0, 1500, 880), 0, 0); t.Apply();
        File.WriteAllBytes("../unity_check.png", t.EncodeToPNG()); Debug.Log("KIT picture saved, " + pick.Count + " models");
    }
}
