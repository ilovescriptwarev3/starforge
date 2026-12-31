using UnityEngine;

/// The station's gravity: a 12-sided ring round the Z axis. Full weight on the outer ring, light further in, none in the centre.
public class DriftRingGravity : MonoBehaviour
{
    [Tooltip("cm/s2, as in the movement settings")] public float full = 550, light = 225;
    public float lightInside = 201.25f, zeroInside = 100.6f, fromZ = -40, toZ = 364, sideDegrees = 30, outsideRadius = 345;
    /// Boxes with a gravity of their own inside the ring (Scraprun's turning corridors); the smallest one you are in counts.
    public class Volume { public Vector3 centre, half, up; public Quaternion turn; public float strength; public bool In(Vector3 p) { var l = Quaternion.Inverse(turn) * (p - centre); return Mathf.Abs(l.x) <= half.x && Mathf.Abs(l.y) <= half.y && Mathf.Abs(l.z) <= half.z; } }
    public static readonly System.Collections.Generic.List<Volume> Extra = new System.Collections.Generic.List<Volume>();
    public virtual Vector3 Up(Vector3 p, out float strength)
    {
        Volume best = null; float small = float.MaxValue; foreach (var v in Extra) if (v.In(p)) { float s = v.half.x * v.half.y * v.half.z; if (s < small) { small = s; best = v; } } if (best != null) { strength = best.strength; return best.up; }
        var q = transform.InverseTransformPoint(p); float r = new Vector2(q.x, q.y).magnitude, a = Mathf.Round(Mathf.Atan2(q.y, q.x) * Mathf.Rad2Deg / sideDegrees) * sideDegrees * Mathf.Deg2Rad;
        strength = q.z < fromZ || q.z > toZ || r < zeroInside ? 0 : r < lightInside ? light : full;
        return transform.TransformDirection(new Vector3(-Mathf.Cos(a), -Mathf.Sin(a), 0));
    }
    public virtual bool Outside(Vector3 p) { var q = transform.InverseTransformPoint(p); return new Vector2(q.x, q.y).magnitude > outsideRadius || q.z < -400 || q.z > 800; }
}
