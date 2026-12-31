using System; using UnityEngine;
/// The game's sliding and rotating doors: opens while you are in its trigger box, closes when you leave, and blocks you while shut.
[DefaultExecutionOrder(-30)] public class StationDoor : MonoBehaviour
{
    [Serializable] public class Part { public Transform piece; [Tooltip("Metres, in the door's own space")] public Vector3 move; public Vector3 axis = Vector3.right; public float angle, start, time = 1; [HideInInspector] public Vector3 p0; [HideInInspector] public Quaternion r0; [HideInInspector] public Bounds box; }
    public Part[] parts; public Vector3 boxCentre, boxHalf = Vector3.one; public Quaternion boxTurn = Quaternion.identity; [Tooltip("Speed at the end of the slide, from the game's curve")] public float endSlope;
    public bool locked; [Tooltip("Stays shut until it gets power (the shuttle's battery door), then stays open.")] public bool needsPower; [System.NonSerialized] public bool powered; [Tooltip("Seconds before it starts to open")] public float delay; [Tooltip("Sound event; Open or Close is added")] public string sound = ""; float wait; bool was; float t, length; public float Open => length > 0 ? t / length : 0;
    void Start() { foreach (var p in parts) { p.p0 = p.piece.localPosition; p.r0 = p.piece.localRotation; p.box = p.piece.GetComponent<MeshFilter>().sharedMesh.bounds; length = Mathf.Max(length, p.start + p.time); } }
    float Curve(float s, float T) => s * s * (3 - 2 * s) + (s * s * s - s * s) * endSlope * T;
    void Update()
    {
        var g = StationGame.I; if (!g) return; var e = g.Now; if (g.Near(transform.position) > 40 && t == 0 && !powered) return;
        var l = Quaternion.Inverse(transform.rotation * boxTurn) * (e - (transform.position + transform.rotation * boxCentre)); bool inside = !locked && Mathf.Abs(l.x) < boxHalf.x && Mathf.Abs(l.y) < boxHalf.y && Mathf.Abs(l.z) < boxHalf.z; if (!locked) foreach (var h in StationNet.Heads) { if (inside) break; l = Quaternion.Inverse(transform.rotation * boxTurn) * (h - (transform.position + transform.rotation * boxCentre)); inside = Mathf.Abs(l.x) < boxHalf.x && Mathf.Abs(l.y) < boxHalf.y && Mathf.Abs(l.z) < boxHalf.z; }
        if (needsPower) inside = powered && !locked; if (inside != was) { was = inside; wait = inside ? delay : 0; if (sound != "" && (inside || t > 0)) StationSounds.Play(sound + (inside ? "Open" : "Close"), transform.position); } if (wait > 0) { wait -= Time.deltaTime; inside = false; }
        Set(Mathf.Clamp(t + (inside ? 1 : -1) * Time.deltaTime, 0, length)); if (Open < .35f) foreach (var p in parts) Block(p, g);
    }
    public void Set(float to) { if (to == t) return; t = to; foreach (var p in parts) { float s = Curve(Mathf.Clamp01((t - p.start) / p.time), p.time); p.piece.localPosition = p.p0 + p.move * s; p.piece.localRotation = Quaternion.AngleAxis(p.angle * s, p.axis) * p.r0; } }
    void Block(Part p, StationGame g)
    {
        var m = p.piece; Vector3 c = m.TransformPoint(p.box.center), h = Vector3.Scale(p.box.extents, m.lossyScale); h = new Vector3(Mathf.Abs(h.x), Mathf.Abs(h.y), Mathf.Abs(h.z)); int k = h.x < h.y && h.x < h.z ? 0 : h.y < h.z ? 1 : 2; var grow = h; grow[k] += .15f;
        var inv = Quaternion.Inverse(m.rotation); Vector3 a = inv * (g.Last - c), b = inv * (g.player.Eye - c); if (!StationGame.Crosses(a, b, grow)) return;
        float side = a[k] >= 0 ? 1 : -1; var fix = Vector3.zero; fix[k] = side * grow[k] - b[k]; if (fix[k] * side <= 0) return; g.player.Push(m.rotation * fix); if (g.player.Flying) return;
        var n = Vector3.zero; n[k] = side; n = m.rotation * n; float into = Vector3.Dot(g.player.Velocity, n); if (into < 0) g.player.AddVelocity(-into * n);
    }
    void OnDrawGizmosSelected() { Gizmos.color = Color.yellow; Gizmos.matrix = Matrix4x4.TRS(transform.position + transform.rotation * boxCentre, transform.rotation * boxTurn, Vector3.one); Gizmos.DrawWireCube(Vector3.zero, boxHalf * 2); }
}
