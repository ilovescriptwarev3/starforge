using UnityEngine;

/// Put this on a piece (or a parent of several) to change how it feels. Without it, surfaces are Normal,
/// except pieces with "GrabBar" in their name, which are Climbable.
public class DriftSurface : MonoBehaviour
{
    public enum Kind { Normal, Ice, FullGrip, Climbable, Custom, Ignore }
    public Kind kind = Kind.Normal;
    [Tooltip("Only for Custom. 0 = ice, 0.7 = normal, 1 = full grip.")] [Range(0, 1)] public float customGrip = .7f;
    [Tooltip("Only for Custom.")] public bool customClimbable;
    public float Grip => kind == Kind.Ice ? 0 : kind == Kind.FullGrip ? 1 : kind == Kind.Custom ? customGrip : .7f;
    public bool Climbable => kind == Kind.Climbable || (kind == Kind.Custom && customClimbable);
}
