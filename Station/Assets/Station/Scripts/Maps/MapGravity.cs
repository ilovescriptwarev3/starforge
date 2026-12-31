using System; using UnityEngine;
/// Gravity of the shuttle and the Ares: boxes with flat gravity, and spinning rings (all from the game's own gravity volumes). Anywhere else you float.
public class MapGravity : DriftRingGravity
{
    [Serializable] public class Box { public Vector3 centre, half; public Quaternion turn = Quaternion.identity; [Tooltip("cm/s2")] public float strength = 550; }
    [Serializable] public class Ring { public float z, half, sides = 60, radius, inner; }
    public Box[] boxes = new Box[0]; public Ring[] rings = new Ring[0]; public Bounds bounds;
    public override Vector3 Up(Vector3 p, out float strength)
    {
        // the smallest box you are in counts: the zero-gravity hall overlaps the rooms beside it
        Box best = null; float small = 1e18f; foreach (var b in boxes) { var l = Quaternion.Inverse(b.turn) * (p - b.centre); if (Mathf.Abs(l.x) > b.half.x || Mathf.Abs(l.y) > b.half.y || Mathf.Abs(l.z) > b.half.z) continue; float v = b.half.x * b.half.y * b.half.z; if (v < small) { small = v; best = b; } }
        if (best != null) { strength = best.strength; return best.turn * Vector3.up; }
        float r = new Vector2(p.x, p.y).magnitude, deg = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg; foreach (var g in rings) if (Mathf.Abs(p.z - g.z) <= g.half && r <= g.radius)
        {
            float off = g.sides > 45 ? 30 : 0, a = (Mathf.Round((deg - off) / g.sides) * g.sides + off) * Mathf.Deg2Rad; strength = r < g.inner ? 0 : full; return new Vector3(-Mathf.Cos(a), -Mathf.Sin(a), 0);
        }
        strength = 0; if (rings.Length == 0) return Vector3.up; float q = (Mathf.Round((deg - 30) / 60) * 60 + 30) * Mathf.Deg2Rad; return r < 25 ? Vector3.up : new Vector3(-Mathf.Cos(q), -Mathf.Sin(q), 0);
    }
    public override bool Outside(Vector3 p) 
    {   // lost in space: well away from every room or ring
        if (rings.Length > 0) { float a = 1e9f, b = -1e9f; foreach (var g in rings) { a = Mathf.Min(a, g.z - g.half); b = Mathf.Max(b, g.z + g.half); } return new Vector2(p.x, p.y).magnitude > 250 || p.z < a - 100 || p.z > b + 100; }
        foreach (var b in boxes) if ((p - b.centre).magnitude < b.half.magnitude + 120) return false; return boxes.Length > 0;
    }
    void OnDrawGizmosSelected() { Gizmos.color = Color.cyan; foreach (var b in boxes) { Gizmos.matrix = Matrix4x4.TRS(b.centre, b.turn, Vector3.one); Gizmos.DrawWireCube(Vector3.zero, b.half * 2); } }
}
