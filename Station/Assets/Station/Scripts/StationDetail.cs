using System; using System.Collections.Generic; using UnityEngine;
/// What the game does to run fast: every object has a distance at which it is no longer drawn, boxes hide the areas you cannot see from where you are, and a district you are outside of is drawn as its cheap far copy. All values are the game's own (tools/drawdist.py). Nothing is switched off, only not drawn.
[DefaultExecutionOrder(110)] public class StationDetail : MonoBehaviour
{
    [Serializable] public class Box { public string name; [Tooltip("On: the areas are only drawn while you are inside. Off: they are not drawn while you are inside.")] public bool include; public Vector3 centre, half; public Quaternion turn = Quaternion.identity; public string[] levels, vista; }
    public static StationDetail I; [Tooltip("Off: everything is always drawn in full.")] public bool on = true; public StationLoader loader; public DriftPlayer player; public Box[] boxes = new Box[0];
    struct Item { public Renderer[] r; public Transform moves; public Vector3 at; public float far2; public int level, group; public bool off; }
    Item[] items = new Item[0]; int seen = -1, wait, next; readonly Dictionary<string, int> levelId = new Dictionary<string, int>(), groupId = new Dictionary<string, int>(); bool[] hideLevel = new bool[0], hideGroup = new bool[0], inside, wasInside; int[][] boxLevels; bool wasOn, all; Vector3 last;
    /// How many objects there are, and how many of them are not being drawn now.
    public int Total => items.Length; public int Hidden { get { int n = 0; foreach (var i in items) if (i.off) n++; return n; } }
    /// Is this district drawn as its far copy now?
    public static bool Away(string district) => I && I.isActiveAndEnabled && I.Works && I.groupId.TryGetValue(district, out int g) && g < I.hideGroup.Length && I.hideGroup[g];
    // two pairs of eyes in different places (a headset and a spectator on one PC) cannot share this
    bool Works => on && !(StationGame.watch.HasValue && player && !player.Flying && player.enabled);
    void Awake() => I = this; void OnDisable() => ShowAll();
    static int Id(Dictionary<string, int> d, string n) { if (!d.TryGetValue(n, out int i)) d[n] = i = d.Count; return i; }
    void Collect()
    {
        ShowAll(); var l = new List<Item>(StationPiece.All.Count); var rs = new List<Renderer>();
        foreach (var p in StationPiece.All)
        {
            if (!p) continue; rs.Clear(); foreach (var r in p.GetComponentsInChildren<Renderer>(true)) if (r.GetComponentInParent<StationPiece>(true) == p) rs.Add(r); if (rs.Count == 0) continue; int cut = p.id == null ? -1 : p.id.IndexOf('|'); var main = p.GetComponent<Renderer>();
            l.Add(new Item { r = rs.ToArray(), moves = p.moves ? p.transform : null, at = main ? main.bounds.center : p.transform.position, far2 = p.seen > 0 ? p.seen * p.seen : float.MaxValue, level = Id(levelId, cut > 0 ? p.id.Substring(0, cut) : ""), group = Id(groupId, p.gameObject.scene.name) });
        }
        items = l.ToArray(); boxLevels = new int[boxes.Length][]; for (int i = 0; i < boxes.Length; i++) boxLevels[i] = Array.ConvertAll(boxes[i].levels ?? new string[0], n => Id(levelId, n)); foreach (var b in boxes) foreach (var v in b.vista ?? new string[0]) Id(groupId, v);
        hideLevel = new bool[levelId.Count]; hideGroup = new bool[groupId.Count]; inside = new bool[boxes.Length]; wasInside = null; next = 0; all = true;
    }
    void ShowAll() { for (int i = 0; i < items.Length; i++) if (items[i].off) Set(ref items[i], false); }
    static void Set(ref Item i, bool off) { i.off = off; foreach (var r in i.r) if (r) r.forceRenderingOff = off; }
    void LateUpdate()
    {
        if (seen != StationPiece.Version) { seen = StationPiece.Version; wait = 3; } if (wait > 0 && --wait == 0) Collect(); if (items.Length == 0) return;
        bool works = Works; if (!works) { if (wasOn) { ShowAll(); Array.Clear(hideGroup, 0, hideGroup.Length); wasOn = false; } return; } if (!wasOn) { wasOn = true; wasInside = null; all = true; }
        var eye = StationGame.watch ?? player.head.position; if ((eye - last).sqrMagnitude > 400) all = true; last = eye;
        bool changed = wasInside == null; for (int i = 0; i < boxes.Length; i++) { var b = boxes[i]; var q = Quaternion.Inverse(b.turn) * (eye - b.centre); bool now = Mathf.Abs(q.x) <= b.half.x && Mathf.Abs(q.y) <= b.half.y && Mathf.Abs(q.z) <= b.half.z; if (wasInside == null || wasInside[i] != now) changed = true; inside[i] = now; }
        if (changed)
        {
            wasInside ??= new bool[boxes.Length]; Array.Copy(inside, wasInside, inside.Length); Array.Clear(hideLevel, 0, hideLevel.Length); Array.Clear(hideGroup, 0, hideGroup.Length);
            for (int i = 0; i < boxes.Length; i++) if (boxes[i].include) foreach (int l in boxLevels[i]) hideLevel[l] = true; for (int i = 0; i < boxes.Length; i++) if (boxes[i].include && inside[i]) foreach (int l in boxLevels[i]) hideLevel[l] = false;
            for (int i = 0; i < boxes.Length; i++) { if (!boxes[i].include && inside[i]) foreach (int l in boxLevels[i]) hideLevel[l] = true; if (!inside[i] && loader && loader.loadEverything) foreach (var v in boxes[i].vista ?? new string[0]) hideGroup[groupId[v]] = true; } all = true;
        }
        int n = all ? items.Length : Mathf.Min(items.Length, items.Length / 4 + 1); all = false;
        for (int k = 0; k < n; k++) { if (next >= items.Length) next = 0; ref var i = ref items[next++]; var at = i.moves ? i.moves.position : i.at; bool off = hideLevel[i.level] || hideGroup[i.group] || (at - eye).sqrMagnitude > i.far2; if (off != i.off) Set(ref i, off); }
    }
    void OnDrawGizmosSelected() { foreach (var b in boxes) { Gizmos.color = b.include ? Color.green : Color.red; Gizmos.matrix = Matrix4x4.TRS(b.centre, b.turn, Vector3.one); Gizmos.DrawWireCube(Vector3.zero, b.half * 2); } }
}
