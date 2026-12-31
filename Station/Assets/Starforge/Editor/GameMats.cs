using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

[Serializable] public class GamePic { public string name, file, kind; public bool srgb, cx, cy, near; }
[Serializable] public class GameTex { public string slot, tex; }
[Serializable] public class GameMat { public string name, shader, mode; public float[] regs; public GameTex[] tex; public int cull; public bool tangent; }
[Serializable] public class GameMatFile { public GameMat[] materials; public GamePic[] textures; }

/// Materials that run the game's own translated shaders (tools/gamemat.py writes Data/gamemats.json).
public static class GameMats
{
    const string Tex = "Assets/Starforge/Textures/Game/", Mat = "Assets/Station/Materials/Game/";
    static GameMatFile file; public static GameMatFile File_ => file ??= JsonUtility.FromJson<GameMatFile>(File.ReadAllText("Data/gamemats.json"));
    /// Kit materials that are no longer used because the game's own shader took over; not loading them saves about a gigabyte.
    static HashSet<string> replaced; public static HashSet<string> Replaced => replaced ??= new HashSet<string>(File_.materials.Select(g => g.name));
    static Texture Picture(GamePic p)
    {
        if (p.kind == "2d")
        {
            var path = Tex + p.file; var t = (TextureImporter)AssetImporter.GetAtPath(path); if (!t) { Debug.LogError("GAMEMAT no picture " + p.file); return null; }
            var wu = p.cx ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; var wv = p.cy ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; bool small = p.name.StartsWith("Good64") || p.name.Contains("ColorSwatch");
            if (t.sRGBTexture != p.srgb || t.wrapModeU != wu || t.wrapModeV != wv || t.npotScale != TextureImporterNPOTScale.None || t.alphaIsTransparency || (small && t.mipmapEnabled)) { t.sRGBTexture = p.srgb; t.wrapModeU = wu; t.wrapModeV = wv; t.npotScale = TextureImporterNPOTScale.None; t.alphaIsTransparency = false; t.filterMode = p.near ? FilterMode.Point : FilterMode.Bilinear; t.maxTextureSize = 2048; t.anisoLevel = 4; if (small) { t.mipmapEnabled = false; t.textureCompression = TextureImporterCompression.Uncompressed; } t.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        var o = Tex + p.name + ".asset"; var a = AssetDatabase.LoadAssetAtPath<Texture>(o); if (a) return a;
        var b = File.ReadAllBytes("Data/pics/" + p.name + ".bytes"); int kind = BitConverter.ToInt32(b, 0), w = BitConverter.ToInt32(b, 4), n = BitConverter.ToInt32(b, 12), z = (b.Length - 16) / n; Texture r;
        if (p.kind == "array") { var x = new Texture2DArray(w, w, n, kind == 5 ? TextureFormat.BGRA32 : kind == 4 ? TextureFormat.DXT1 : TextureFormat.DXT5, false, !p.srgb); for (int i = 0; i < n; i++) x.SetPixelData(b, 0, i, 16 + i * z); x.wrapMode = TextureWrapMode.Clamp; x.Apply(false, true); r = x; }
        else { var c = new Cubemap(w, kind == 2 ? TextureFormat.BC6H : kind == 4 ? TextureFormat.DXT1 : kind == 1 ? TextureFormat.DXT5 : TextureFormat.RGBAHalf, kind == 3); for (int i = 0; i < 6; i++) c.SetPixelData(b, 0, (CubemapFace)i, 16 + i * z); c.Apply(kind == 3, false); r = c; }
        r.name = p.name; AssetDatabase.CreateAsset(r, o); return r;
    }
    /// Puts the translated materials in place of the kit ones.
    public static void Use(Dictionary<string, Material> mats)
    {
        AssetDatabase.Refresh(); Directory.CreateDirectory(Mat); var pics = File_.textures.ToDictionary(p => p.name, Picture); int ok = 0, bad = 0;
        foreach (var g in File_.materials)
        {
            var sh = Shader.Find(g.shader); if (!sh || ShaderUtil.ShaderHasError(sh)) { bad++; Debug.LogError("GAMEMAT shader " + g.shader + (sh ? " " + string.Join(" | ", ShaderUtil.GetShaderMessages(sh).Take(3).Select(m => m.message + " @" + m.line)) : " missing")); continue; }
            var path = Mat + g.name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); bool made = !m; if (made) m = new Material(sh); else m.shader = sh;
            for (int i = 0; i * 4 < g.regs.Length; i++) m.SetVector("_M" + i, new Vector4(g.regs[i * 4], g.regs[i * 4 + 1], g.regs[i * 4 + 2], g.regs[i * 4 + 3]));
            foreach (var t in g.tex) m.SetTexture(t.slot, pics[t.tex]); m.SetFloat("_Cull", g.cull); m.enableInstancing = true; if (made) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m); mats[g.name] = m; ok++;
        }
        var urp = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline; urp.supportsCameraDepthTexture = true; EditorUtility.SetDirty(urp); AssetDatabase.SaveAssets(); Debug.Log($"GAMEMAT {ok} materials in place, {bad} bad, {pics.Count(p => !p.Value)} pictures missing");
    }
    /// The crystals and a few others need to know which way their picture runs across the surface.
    public static void Tangents(IEnumerable<Mesh> meshes) { int n = 0; foreach (var m in meshes.Distinct()) if (m && !m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent)) { m.RecalculateTangents(); EditorUtility.SetDirty(m); n++; } Debug.Log("GAMEMAT tangents added to " + n); }
    /// Batch check: compiles every shader and says what is wrong.
    public static void Check() { AssetDatabase.Refresh(); var d = new Dictionary<string, Material>(); Use(d); foreach (var s in d.Values.Select(m => m.shader).Distinct()) { ShaderUtil.CompilePass(d.Values.First(m => m.shader == s), 0, true); var e = ShaderUtil.GetShaderMessages(s).Where(m => m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error).ToArray(); if (e.Length > 0) Debug.LogError("GAMEMAT " + s.name + ": " + string.Join(" | ", e.Take(3).Select(m => m.message + " @" + m.line + " " + Path.GetFileName(m.file)))); } Debug.Log("GAMEMAT check done"); }
}
