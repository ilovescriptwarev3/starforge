using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEngine;
/// One built level, written down the way the game writes its objects: centimetres and pitch, yaw, roll from the middle of the plot.
[Serializable] public class LevelData
{
    [Serializable] public struct Vec { public float x, y, z; public Vec(Vector3 v) { x = v.x; y = v.y; z = v.z; } public Vector3 V => new Vector3(x, y, z); } [Serializable] public struct Rot { public float pitch, yaw, roll; }
    [Serializable] public class Meta { public bool isInteractable = true; public string folderName = ""; public int orderPriority; }
    [Serializable] public class Prefab { public string prefabType = "Mesh", idx, name, mesh, variant = ""; public int meshId; public Vec position; public Rot rotation; public Vec scale; public bool serverOnly; public Meta __metadata = new Meta(); }
    public string name = "", slot = "LE_Underground_01"; public List<Prefab> prefabs = new List<Prefab>();
}
/// A placed part.
public class LevelObject : MonoBehaviour
{
    public LevelData.Prefab data; public LevelParts.Part part; public Renderer shown; public LevelKit kit;
    /// Its size before turning and stretching, and where it is in the world.
    public Bounds Box => kit ? kit.box : part.mesh ? part.mesh.bounds : new Bounds(part.centre, part.half * 2);
    public Bounds World { get { var b = Box; var w = new Bounds(transform.TransformPoint(b.center), Vector3.zero); for (int i = 0; i < 8; i++) w.Encapsulate(transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)))); return w; } }
    public void Show(bool on) { if (shown) shown.enabled = on; else if (kit && kit.gameObject.activeSelf != on) kit.gameObject.SetActive(on); }
}
/// Puts levels on the building plot, for playing and for editing. Levels are files in the Levels folder.
public class LevelHost : MonoBehaviour
{
    public static LevelHost I; public LevelParts parts; [Tooltip("The middle of the plot; levels are measured from here.")] public Transform plot; public StationLoader loader; readonly List<LevelObject> all = new List<LevelObject>(); public IReadOnlyList<LevelObject> Objects => all; Transform root; public string Playing { get; private set; } = "";
    void Awake() => I = this;
    System.Collections.IEnumerator Start() { while (!loader.Ready) yield return null; yield return null; var n = Active; if (n == "" || Now != null || waiting != null) yield break; Use(n); if (Now != null) { try { LevelNet.Old(new DateTimeOffset(File.GetLastWriteTimeUtc(Path.Combine(Folder, Clean(n) + ".json"))).ToUnixTimeMilliseconds()); } catch (IOException) { } } }
    /// What stands on the station now.
    public LevelData Now { get; private set; } LevelData waiting; float solidAt = -1;
    /// A level from somebody else on the station. It is put up as soon as the station itself is there.
    public void Take(LevelData d) => waiting = d;
    /// You can stand on it a moment after the last change: several changes at once count as one.
    public void SolidSoon(float wait = .25f) => solidAt = Time.time + wait;
    void Update()
    {
        bool here = !loader.hold; if (root && root.gameObject.activeSelf != here) root.gameObject.SetActive(here); if (!here || !loader.Ready) return;
        if (waiting != null) { var d = waiting; waiting = null; if (LevelEditor.I && LevelEditor.I.On) LevelEditor.I.Took(d); else Sync(d); Playing = d.name; Debug.Log($"Level: {d.name}, {all.Count} parts, from the station"); }
        if (solidAt > 0 && Time.time >= solidAt) { solidAt = -1; Solid(); }
    }
    /// Changes only what is different.
    public void Sync(LevelData d)
    {
        var had = new Dictionary<string, LevelObject>(); foreach (var o in all) if (o) had[o.data.idx ?? ""] = o; bool any = false; var list = new List<LevelObject>();
        foreach (var p in d.prefabs) { if (had.TryGetValue(p.idx ?? "", out var o) && o.data.mesh == p.mesh) { had.Remove(p.idx ?? ""); if (JsonUtility.ToJson(o.data) != JsonUtility.ToJson(p)) { bool look = o.data.variant != p.variant; o.data = p; Place(o); if (look) Paint(o); any = true; } else o.data = p; list.Add(o); } else { o = Add(p); if (o == null) { Debug.LogWarning("Level: no part called " + p.mesh); continue; } all.Remove(o); list.Add(o); any = true; } }
        foreach (var o in had.Values) { any = true; o.gameObject.SetActive(false); Destroy(o.gameObject); } all.Clear(); all.AddRange(list); Now = d; if (any) SolidSoon();
    }
    public void Is(LevelData d) { Now = d; Playing = d.name; }
    // ---- files
    static string folder; public static string Folder { get { if (folder == null) { var near = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Levels")); folder = Directory.Exists(near) ? near : Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Levels")); } return folder; } set => folder = value; }
    public static string Clean(string n) { foreach (var c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '_'); return n.Trim().TrimEnd('.'); }
    public static string[] Names() => Directory.Exists(Folder) ? Directory.GetFiles(Folder, "*.json").Select(Path.GetFileNameWithoutExtension).Where(n => n != "active").OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToArray() : new string[0];
    public static LevelData Read(string n) { try { var d = JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Folder, Clean(n) + ".json"))); d.prefabs ??= new List<LevelData.Prefab>(); return d; } catch (Exception e) { Debug.LogWarning("Level " + n + ": " + e.Message); return null; } }
    public static void Write(LevelData d) { Directory.CreateDirectory(Folder); var f = Path.Combine(Folder, Clean(d.name) + ".json"); File.WriteAllText(f + ".new", JsonUtility.ToJson(d, true)); if (File.Exists(f)) File.Replace(f + ".new", f, f + ".old"); else File.Move(f + ".new", f); }
    public static void Move(string from, string to) { var a = Path.Combine(Folder, Clean(from) + ".json"); if (File.Exists(a)) File.Move(a, Path.Combine(Folder, Clean(to) + ".json")); }
    [Serializable] class Use_ { public string level = ""; } public static string Active { get { var f = Path.Combine(Folder, "active.json"); try { return File.Exists(f) ? JsonUtility.FromJson<Use_>(File.ReadAllText(f)).level ?? "" : ""; } catch { return ""; } } set { Directory.CreateDirectory(Folder); File.WriteAllText(Path.Combine(Folder, "active.json"), JsonUtility.ToJson(new Use_ { level = value })); } }
    /// Puts a level on the plot, or clears it with "".
    public void Use(string n) { Playing = n; Show(n == "" ? null : Read(n)); Solid(); }
    // ---- objects
    public Vector3 World(LevelData.Vec p) => plot.TransformPoint(UE.ToUnity(p.V)); public LevelData.Vec Local(Vector3 w) => new LevelData.Vec(UE.FromUnity(plot.InverseTransformPoint(w)));
    // a model turns the way its place goes over: Unity x, y, z = the game's -x, z, y
    public Quaternion World(LevelData.Rot r) { var q = UE.Turn(r.roll, r.pitch, r.yaw); return plot.rotation * Quaternion.LookRotation(UE.Dir(q * UE.Y), UE.Dir(q * UE.Z)); }
    public LevelData.Rot Local(Quaternion w) { var q = Quaternion.Inverse(plot.rotation) * w; var e = UE.Euler(UE.FromXZ(UE.Dir(q * Vector3.left), UE.Dir(q * Vector3.up))); return new LevelData.Rot { roll = e.x, pitch = e.y, yaw = e.z }; }
    static Vector3 Swap(Vector3 s) => new Vector3(s.x, s.z, s.y);
    public LevelObject Add(LevelData.Prefab d, bool asleep = false)
    {
        var p = parts.Find(d.mesh); if (p == null) return null; if (!root) { root = new GameObject("Level").transform; } if (p.kit != null) return Kit(d, p, asleep); var g = new GameObject(d.name) { layer = DriftBall.Layer } /* not DontSave: Unity then leaves it out when asked for everything solid */; g.SetActive(false); g.transform.SetParent(root, false); g.AddComponent<MeshFilter>().sharedMesh = p.mesh; var o = g.AddComponent<LevelObject>(); o.data = d; o.part = p; o.shown = g.AddComponent<MeshRenderer>(); var s = g.AddComponent<StationPiece>(); s.solid = true; s.id = "Level|" + d.idx; g.AddComponent<MeshCollider>().sharedMesh = p.mesh; Place(o); Paint(o); g.SetActive(true); all.Add(o); return o;
    }
    LevelObject Kit(LevelData.Prefab d, LevelParts.Part p, bool asleep) { var g = new GameObject(d.name); g.SetActive(false); g.transform.SetParent(root, false); var o = g.AddComponent<LevelObject>(); o.data = d; o.part = p; if (!Fill(o, asleep)) { Destroy(g); return null; } Place(o); g.SetActive(true); all.Add(o); return o; }
    /// Puts the copy inside.
    bool Fill(LevelObject o, bool asleep) { var from = Resources.Load<GameObject>("Kits/" + o.part.kit); if (!from) { Debug.LogWarning("Level: no piece " + o.part.kit); return false; } var k = Instantiate(from, o.transform, false); k.name = o.part.kit; k.transform.localPosition = Vector3.zero; k.transform.localRotation = Quaternion.identity; k.transform.localScale = Vector3.one; o.kit = k.GetComponent<LevelKit>(); if (asleep) o.kit.Asleep(); else o.kit.Ready(o.data.idx, o.data.name); return true; }
    /// An arena that was moved starts again in its new place, on every machine alike.
    void Fresh(LevelObject o) { bool on = o.gameObject.activeSelf; o.gameObject.SetActive(false); if (o.kit) { o.kit.transform.SetParent(null); Destroy(o.kit.gameObject); } Fill(o, false); o.gameObject.SetActive(on); }
    public void Place(LevelObject o) { var was = o.transform.position; var turn = o.transform.rotation; o.transform.SetPositionAndRotation(World(o.data.position), World(o.data.rotation)); o.transform.localScale = o.part.fixedSize ? Vector3.one : Swap(o.data.scale.V); if (o.kit) { if (o.kit.match && o.gameObject.activeSelf && (o.transform.position - was).sqrMagnitude + Quaternion.Angle(o.transform.rotation, turn) > .001f) Fresh(o); o.kit.Size(); } }
    /// Writes down where it stands now.
    public void Note(LevelObject o, bool moved = false) { if (o.part.fixedSize) o.transform.localScale = Vector3.one; if (moved && o.kit) { if (o.kit.match) Fresh(o); o.kit.Size(); } o.data.position = Local(o.transform.position); o.data.rotation = Local(o.transform.rotation); o.data.scale = new LevelData.Vec(Swap(o.transform.localScale)); }
    public void Paint(LevelObject o) { if (o.kit) return; var l = Array.Find(o.part.looks, x => x.key == o.data.variant); o.shown.sharedMaterials = l != null ? l.mats : o.part.mats; o.GetComponent<MeshFilter>().sharedMesh = parts.Model(o.part, l); }
    public LevelData.Prefab New(LevelParts.Part p, string variant, Vector3 at, Quaternion turn) => new LevelData.Prefab { idx = Guid.NewGuid().ToString("N").Substring(0, 12), name = p.Title, mesh = p.name, meshId = p.id, variant = variant ?? p.variant, position = Local(at), rotation = Local(turn), prefabType = p.kit != null ? "Kit" : "Mesh", scale = new LevelData.Vec(Vector3.one), __metadata = new LevelData.Meta() };
    public void Remove(LevelObject o) { all.Remove(o); if (o) Destroy(o.gameObject); }
    public void Show(LevelData d) { foreach (var o in all) if (o) { o.gameObject.SetActive(false); Destroy(o.gameObject); } all.Clear(); Now = d; if (d != null) foreach (var p in d.prefabs) if (Add(p) == null) Debug.LogWarning("Level: no part called " + p.mesh); }
    /// Lets you stand on what was built.
    public void Solid() => loader.RebuildLevel();
}
