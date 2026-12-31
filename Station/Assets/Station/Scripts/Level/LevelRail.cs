using UnityEngine;
/// A piece of wayrail you put down yourself: the line runs along its own z.
public class LevelRail : MonoBehaviour
{
    public float length = 10, speed = 10; RailRide.Rail rail; Matrix4x4 at;
    void OnEnable() { at = Matrix4x4.zero; } void OnDisable() { if (rail != null && RailRide.I) RailRide.I.Remove(rail); rail = null; }
    void Update() { if (!RailRide.I) return; var m = transform.localToWorldMatrix; if (rail != null && m == at) return; at = m; if (rail != null) RailRide.I.Remove(rail); Vector3 a = m.MultiplyPoint3x4(Vector3.back * length / 2), b = m.MultiplyPoint3x4(Vector3.forward * length / 2); rail = new RailRide.Rail { id = name, level = "Level", speed = speed, pts = new[] { a.x, a.y, a.z, b.x, b.y, b.z } }; rail.Ready(); RailRide.I.Add(rail); }
}
