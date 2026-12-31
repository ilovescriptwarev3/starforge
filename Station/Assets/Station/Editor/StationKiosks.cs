using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEngine;
/// Puts the game's kiosks, boards, name plates and quest beacons into the districts, from Data/kiosks.json and Data/quests.json.
public static class StationKiosks
{
    [Serializable] public class Scr { public string menu, actor, group, level; public float w, h, see, px; public float[] pos, fwd, up; } [Serializable] public class Txt { public string actor, part, group, level, text; public float size, see; public int h, v; public float[] color, pos, fwd, up; } [Serializable] class Fl { public Scr[] screens; public Txt[] texts; }
    [Serializable] class Bn { public string id, label, group, level; public float[] spos, sfwd, sup; } [Serializable] class Qf { public Bn[] beacons; }
    static Fl file; static Fl F => file ??= JsonUtility.FromJson<Fl>(File.ReadAllText("Data/kiosks.json")); static Qf quests; static Qf Q => quests ??= JsonUtility.FromJson<Qf>(File.ReadAllText("Data/quests.json")); static Vector3 V(float[] a) => new Vector3(a[0], a[1], a[2]);
    const string K = "Assets/Station/Kiosk/", U = "Assets/Station/UI/";
    public static KioskBook Book()
    {
        if (!File.Exists(K + "quests.json") || File.ReadAllText(K + "quests.json") != File.ReadAllText("Data/quests.json")) { File.Copy("Data/quests.json", K + "quests.json", true); AssetDatabase.ImportAsset(K + "quests.json"); }
        const string P = K + "KioskBook.asset"; var b = AssetDatabase.LoadAssetAtPath<KioskBook>(P); bool isNew = !b; if (isNew) b = ScriptableObject.CreateInstance<KioskBook>(); b.menus = AssetDatabase.LoadAssetAtPath<TextAsset>(K + "ui.json"); File.Copy("Data/outfit.json", K + "outfit.json", true); AssetDatabase.ImportAsset(K + "outfit.json"); b.outfit = AssetDatabase.LoadAssetAtPath<TextAsset>(K + "outfit.json"); b.questBook = AssetDatabase.LoadAssetAtPath<TextAsset>(K + "quests.json"); b.pictures = Directory.GetFiles(K + "Pics", "*.png").Select(p => AssetDatabase.LoadAssetAtPath<Texture2D>(p.Replace('\\', '/'))).ToArray(); b.bold = AssetDatabase.LoadAssetAtPath<Font>(U + "MagistralBold.otf"); b.medium = AssetDatabase.LoadAssetAtPath<Font>(U + "MagistralMedium.otf"); b.plain = b.medium;
        if (isNew) AssetDatabase.CreateAsset(b, P); else EditorUtility.SetDirty(b); AssetDatabase.SaveAssets(); Debug.Log($"KITG kiosk book: menus {b.menus}, quests {b.questBook}, pictures {b.pictures.Count(x => x)} of {b.pictures.Length}, fonts {b.bold} {b.medium}"); return b;
    }
    public static void Add(string group, Transform root, Dictionary<string, GameObject> by)
    {
        var box = new GameObject("Made by the builder").transform; box.SetParent(root, false); int screens = 0, labels = 0, beacons = 0;
        foreach (var s in F.screens) if (s.group == group) { var k = KioskScreen.Make(box, s.menu, s.w, s.h, s.px, s.see); k.name = "Screen " + s.menu.Replace("WBP_", ""); k.transform.SetPositionAndRotation(V(s.pos), Quaternion.LookRotation(-V(s.fwd), V(s.up))); screens++; }
        foreach (var x in F.texts) if (x.group == group)
        {
            var kind = x.actor == "BP_Station_Nameplate" ? StationLabel.Kind.StationName : x.part == "DisplayText" ? StationLabel.Kind.Reserved : x.part == "PlayerList" ? StationLabel.Kind.ReservedNames : x.part == "AxTextRender_PlayerList" ? StationLabel.Kind.Party : StationLabel.Kind.Fixed;
            var o = new GameObject("Label " + x.part).AddComponent<TextMesh>(); o.transform.SetParent(box, false); o.transform.SetPositionAndRotation(V(x.pos) + V(x.fwd) * .004f, Quaternion.LookRotation(-V(x.fwd), V(x.up))); o.font = AssetDatabase.LoadAssetAtPath<Font>(U + "MagistralBold.otf"); o.fontSize = 96; o.characterSize = x.size / 1.2f * 10 / 96; /* the game's text size is the height of a line, not of the letters */ o.anchor = (TextAnchor)(x.v * 3 + x.h); o.alignment = x.h == 1 ? TextAlignment.Center : x.h == 2 ? TextAlignment.Right : TextAlignment.Left; o.lineSpacing = .945f; o.color = new Color(x.color[0], x.color[1], x.color[2], 255) / 255f; o.text = kind == StationLabel.Kind.StationName ? StationGame.StationName : x.text;
            var r = o.GetComponent<Renderer>(); r.sharedMaterial = StationGameplay.Mat3D(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var l = o.gameObject.AddComponent<StationLabel>(); l.kind = kind; l.mesh = o; l.see = x.see; labels++;
        }
        foreach (var b in Q.beacons) if (b.group == group)
        {
            GameObject P(string part) { by.TryGetValue(b.level + "|" + b.label + "|" + part, out var g); if (!g) Debug.LogError($"KITG no beacon part {b.label} {part}"); return g; } var stand = P("Base"); if (!stand) continue; var q = stand.AddComponent<QuestBeacon>(); q.id = b.id; q.button = P("Button").transform; q.cone = P("Cone").transform; q.chipMesh = Chip.mesh; q.chipMaterial = Chip.mat;
            var k = KioskScreen.Make(stand.transform, "WBP_QuestBeacon", 1000, 610, .001f, 15); k.name = "Made by the builder"; k.transform.SetPositionAndRotation(V(b.spos), Quaternion.LookRotation(-V(b.sfwd), V(b.sup))); beacons++;
        }
        if (screens + labels + beacons == 0) UnityEngine.Object.DestroyImmediate(box.gameObject); else Debug.Log($"KITG {group}: screens {screens}, labels {labels}, quest beacons {beacons}");
    }
    /// The chip you collect; the scene pieces only show it during a quest.
    public static (Mesh mesh, Material mat) Chip;
}
public class StationKioskImport : AssetPostprocessor
{
    void OnPreprocessTexture() { if (!assetPath.StartsWith("Assets/Station/Kiosk/Pics/")) return; var t = (TextureImporter)assetImporter; t.sRGBTexture = true; t.mipmapEnabled = true; t.wrapMode = TextureWrapMode.Clamp; t.alphaIsTransparency = true; t.npotScale = TextureImporterNPOTScale.None; t.maxTextureSize = 1024; }
}
