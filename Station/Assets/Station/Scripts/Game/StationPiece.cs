using UnityEngine;
/// On every piece of the station. Remembers where the game had it, so a rebuild can tell what you changed and keep it.
[DisallowMultipleComponent] public class StationPiece : MonoBehaviour
{
    [Tooltip("You can stand on it and grab it. Works for copies too.")] public bool solid;
    [Tooltip("Climbable like a grab bar.")] public bool climb;
    [Tooltip("Stops the ball but not you, like the arena doors.")] public bool ballOnly;
    [Tooltip("How well hands stick to it: 0.7 = normal, 0 = slippery.")] public float grip = .7f; [System.NonSerialized] public bool moves;
    [Tooltip("Metres at which the game stops drawing it. 0 = never.")] public float seen;
    public static readonly System.Collections.Generic.List<StationPiece> All = new System.Collections.Generic.List<StationPiece>(); public static int Version { get; private set; } void OnEnable() { if (solid && OnlyBalls(name)) { solid = false; ballOnly = true; } if (name.StartsWith("SM_MERGED_SCP_Rail")) solid = climb = true; /* the rails at the Scraprun stands */ All.Add(this); Version++; } void OnDisable() { All.Remove(this); Version++; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { All.Clear(); Version = 0; }
    /// Pieces the game itself marks "BlockOnlyProp": players walk through, balls bounce off.
    public static bool OnlyBalls(string piece) => piece.StartsWith("SM_TKB_ArenaShieldCollision_MergedC");
    [HideInInspector] public string id; [HideInInspector] public Vector3 madePos, madeScale; [HideInInspector] public Quaternion madeRot;
    public void Remember(string i) { id = i; madePos = transform.position; madeRot = transform.rotation; madeScale = transform.localScale; }
    public bool Moved => (transform.position - madePos).sqrMagnitude > 1e-5f || Quaternion.Angle(transform.rotation, madeRot) > .05f || (transform.localScale - madeScale).sqrMagnitude > 1e-6f;
}
