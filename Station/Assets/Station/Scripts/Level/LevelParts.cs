using System; using UnityEngine;
/// The level editor's catalogue: the game's own parts, with their folders, icons and colour versions (tools/leveleditor.py).
public class LevelParts : ScriptableObject
{
    [Serializable] public class Look { public string key; public Material[] mats; public Mesh mesh; public int uv = -1; }
    [Serializable] public class Part { public string name, folder, variant; public int id, icon; public Mesh mesh; public Material[] mats; public Look[] looks; public Vector3 centre, half; /// Pieces that do something: a copy out of the station, only fetched when one is put down (Resources/Kits).
        [NonSerialized] public string kit, title; [NonSerialized] public bool fixedSize; [NonSerialized] public Texture2D pic; public string Title => !string.IsNullOrEmpty(title) ? title : name.StartsWith("SM_") ? name.Substring(3).Replace('_', ' ') : name.Replace('_', ' '); }
    public Part[] parts; public Texture2D icons; public int columns, rows; [NonSerialized] Part[] all; /// The game's plain parts and the working pieces.
    public Part[] All { get { if (all != null) return all; var t = Resources.Load<TextAsset>("Kits/list"); var l = t ? JsonUtility.FromJson<LevelKit.List_>(t.text).kits : new LevelKit.Entry[0]; Vector3 V(float[] a) => new Vector3(a[0], a[1], a[2]); var k = Array.ConvertAll(l, e => new Part { name = e.name, title = e.title, folder = e.folder, kit = e.name, variant = "", icon = -1, mats = new Material[0], looks = new Look[0], centre = V(e.centre), half = V(e.half), fixedSize = e.fixedSize, pic = Resources.Load<Texture2D>("Kits/Pics/" + e.name) }); all = new Part[k.Length + parts.Length]; k.CopyTo(all, 0); parts.CopyTo(all, k.Length); return all; } }
    public Part Find(string n) => Array.Find(All, p => p.name == n);
    [Tooltip("The colour versions: other places on the shared colour sheet.")] public TextAsset colours; readonly System.Collections.Generic.Dictionary<Look, Mesh> made = new System.Collections.Generic.Dictionary<Look, Mesh>();
    /// The model of a part in one of its colours.
    public Mesh Model(Part p, Look l)
    {
        if (l == null) return p.mesh; if (l.mesh) return l.mesh; if (l.uv < 0) return p.mesh; if (made.TryGetValue(l, out var m) && m) return m; int n = p.mesh.vertexCount; var uv = colours.GetData<Vector2>().GetSubArray(l.uv, n); m = Instantiate(p.mesh); m.name = p.mesh.name + " " + l.key; m.hideFlags = HideFlags.DontSave; m.SetUVs(0, uv); return made[l] = m;
    }
    public Rect Uv(Part p) => new Rect((float)(p.icon % columns) / columns, 1 - (float)(p.icon / columns + 1) / rows, 1f / columns, 1f / rows);
}
