using System; using System.Collections.Generic; using System.Linq; using UnityEngine;
/// A piece of the level editor that does something: a boost pad, an arena, a trap... Copied out of the station itself by the builder (StationKits), so each one is the game's own with all its settings. Lives on the top of the copy.
public class LevelKit : MonoBehaviour
{
    [Tooltip("Metres, from the piece's own middle.")] public Bounds box; [Tooltip("Arenas keep their size.")] public bool fixedSize; public ArenaMatch match; public StationPad[] pads = new StationPad[0]; Vector3[] half, centre;
    [Serializable] public class Entry { public string name, title, folder; public float[] centre, half; public bool fixedSize; } [Serializable] public class List_ { public Entry[] kits = new Entry[0]; }
    /// Called before it wakes up. key: the same on every machine.
    public void Ready(string key, string title)
    {
        int n = 0; foreach (var p in GetComponentsInChildren<StationPiece>(true)) { p.id = "Level|" + key + "|" + n++; if (match) continue; /* an arena gives its own pieces colliders when somebody comes near */ if ((p.solid || p.ballOnly) && !p.GetComponent<Collider>()) { var f = p.GetComponent<MeshFilter>(); if (f && f.sharedMesh) { p.gameObject.layer = DriftBall.Layer; p.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; } } }
        half = pads.Select(p => p.boxHalf).ToArray(); centre = pads.Select(p => p.boxCentre).ToArray(); if (match) { match.Called(key); foreach (var b in match.boards) if (b) b.arenaName = title; } Size();
    }
    /// Pads reach as far as they look.
    public void Size() { if (half == null) return; var s = transform.lossyScale; s = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)); for (int i = 0; i < pads.Length; i++) { pads[i].boxHalf = Vector3.Scale(half[i], s); pads[i].boxCentre = Vector3.Scale(centre[i], s); } }
    /// In your hand it is only something to look at.
    public void Asleep() { foreach (var b in GetComponentsInChildren<MonoBehaviour>(true)) if (b && !(b is LevelKit) && !(b is LevelObject)) { if (b is StationPiece p) p.solid = p.ballOnly = false; b.enabled = false; } foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = false; }
}
