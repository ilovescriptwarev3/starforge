using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using InputDevice = UnityEngine.XR.InputDevice;
using CommonUsages = UnityEngine.XR.CommonUsages;

/// ChallengeDrift's player movement, used with its author's permission.
/// Grip = grab, A / X = thruster on that hand, B / Y = brake, right stick = turn.
/// Moves against every collider that is in the scene when it starts; call RebuildWorld() after changing the map while playing.
[DefaultExecutionOrder(-50)]
public unsafe class DriftPlayer : MonoBehaviour
{
    public Transform head, leftHand, rightHand;
    [Tooltip("Falling this many metres below the lowest piece puts you back at the start.")] public float respawnBelow = 40;
    [Tooltip("No headset connected: fly around with WASD, Q/E and the right mouse button.")] public bool flyWithoutHeadset = true;
    public bool vibration = true;
    [Tooltip("Optional. Without it, down is simply down.")] public DriftRingGravity ringGravity;
    [Tooltip("Set by a level loader that supplies the collision itself.")] public bool externalWorld;
    [Tooltip("All of the original movement settings, in centimetres and seconds.")] public DriftConfig config = new DriftConfig();

    DriftSim sim; Vector3 spawn; Quaternion spawnRot, align = Quaternion.identity; System.Threading.Tasks.Task<DriftSim> pending; float killY, flyYaw, flyPitch; bool headSeen; Vector3 lastHead;
    readonly Vector3[] lastPos = new Vector3[2], lastVel = new Vector3[2]; readonly bool[] handSeen = new bool[2];
    static readonly List<InputDevice> found = new List<InputDevice>();

    // Original axes: X forward, Y right, Z up, centimetres.
    static void PutV(double* d, Vector3 v, double k) { d[0] = v.z * k; d[1] = v.x * k; d[2] = v.y * k; }
    static void PutQ(double* d, Quaternion q) { d[0] = q.z; d[1] = q.x; d[2] = q.y; d[3] = q.w; }
    Vector3 GetV(int o) => new Vector3((float)(sim.P(o + 8) * .01), (float)(sim.P(o + 16) * .01), (float)(sim.P(o) * .01));
    Quaternion BodyRotation => new Quaternion((float)sim.P(0x20), (float)sim.P(0x28), (float)sim.P(0x18), (float)sim.P(0x30));
    public Vector3 HeadPosition => GetV(0);
    public Vector3 Velocity => sim == null ? Vector3.zero : GetV(0x38) + carried; /// How fast something you hold on to is taking you along (a rail).
    [System.NonSerialized] public Vector3 carried; [System.NonSerialized] public float noGrabUntil;
    public bool IsClimbing => *(int*)(sim.Player + 0x378) >= 0;
    public DriftSim Sim => sim;
    // For pads, balls and doors. All of it is optional: with nothing using it the movement is exactly the original.
    public bool Flying { get; private set; }
    public Vector3 Eye => Flying || sim == null ? head.position : HeadPosition;
    public void SetVelocity(Vector3 v) { if (sim != null) PutV((double*)(sim.Player + 0x38), v, 100); }
    public void AddVelocity(Vector3 v) => SetVelocity(Velocity + v);
    public void Push(Vector3 by) { if (Flying) transform.position += by; else if (sim != null) PutV((double*)sim.Player, HeadPosition + by, 100); }
    /// A moving floor takes you along: body, hands and holds together.
    public void Carry(Vector3 by) { if (Flying) transform.position += by; else sim?.Carry(by.z * 100.0, by.x * 100.0, by.y * 100.0); }
    /// The bar you hang on is gone.
    public void LetGo() { if (sim == null) return; int h = ClimbHand; *(int*)(sim.Player + 0x378) = -1; if (h >= 0) gripBroken?.Invoke(h); }
    /// For the sounds and vibrations: what each hand is doing.
    public System.Action<int> gripBroken; [System.NonSerialized] public bool feltElsewhere; public int ClimbHand => sim == null ? -1 : *(int*)(sim.Player + 0x378); public bool Touching(int i) => HandTracked(i) && *(sim.Player + 0x168 + 0x170 * i) != 0; public bool Sliding(int i) => HandTracked(i) && *(sim.Player + 0x169 + 0x170 * i) != 0;
    public bool ThrustingWith(int i) => HandTracked(i) && ((double*)(sim.Input + 0x38 + 0xa8 * i))[17] > 0; public float ContactFeel(int i) => HandTracked(i) ? (float)sim.P(0x398 + 8 * i) : 0;
    public float Trigger(int i) => HandTracked(i) ? (float)((double*)(sim.Input + 0x38 + 0xa8 * i))[18] : 0; [System.NonSerialized] public bool noGrab;
    public Vector3 HandPosition(int i) => (i == 0 ? leftHand : rightHand).position;
    public Quaternion HandRotation(int i) => (i == 0 ? leftHand : rightHand).rotation;
    public bool HandTracked(int i) => !Flying && handSeen[i];
    public float GripAmount(int i) => HandTracked(i) ? (float)((double*)(sim.Input + 0x38 + 0xa8 * i))[19] : 0;
    /// How far the first surface is along a direction, in metres (max when there is none that close).
    public float FloorBelow(Vector3 from, Vector3 dir, float max) => sim == null ? max : (float)(sim.Ray(from.z * 100, from.x * 100, from.y * 100, dir.z, dir.x, dir.y, max * 100) * .01);
    public bool NearSurface(Vector3 at, float r) => sim != null && sim.Near(at.z * 100, at.x * 100, at.y * 100, r * 100);
    public bool Grip(int i) => HandTracked(i) && *(sim.Input + 0x38 + 0xa8 * i + 0x80) != 0;
    public bool Thrusting { get; private set; }
    [System.NonSerialized] public float thrustPower = 1; [System.NonSerialized] public bool stickTurn = true;
    /// Puts you somewhere else at once, and makes it the place you come back to.
    public void MoveTo(Vector3 feet, Quaternion facing) { SetSpawn(feet, facing); if (Flying) { transform.SetPositionAndRotation(feet, facing); align = Quaternion.FromToRotation(Vector3.up, facing * Vector3.up); flyYaw = (Quaternion.Inverse(align) * facing).eulerAngles.y; flyPitch = 0; } if (sim != null) Respawn(); }
    public Vector3 HandVelocity(int i) => Velocity + BodyRotation * lastVel[i];
    public void Buzz(int i, float amount, float seconds) { if (vibration) InputDevices.GetDeviceAtXRNode(i == 0 ? XRNode.LeftHand : XRNode.RightHand).SendHapticImpulse(0, amount, seconds); }

    void Start()
    {
        SetSpawn(transform.position, transform.rotation);
        if (!externalWorld) RebuildWorld(); Respawn(); Application.onBeforeRender += PlaceHead;
        found.Clear(); SubsystemManager.GetSubsystems(inputSystems); foreach (var s in inputSystems) s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
        align = ringGravity ? Quaternion.FromToRotation(Vector3.up, ringGravity.Up(transform.position, out _)) : Quaternion.identity; flyYaw = (Quaternion.Inverse(align) * transform.rotation).eulerAngles.y; flyPitch = 0;
    }
    static readonly List<XRInputSubsystem> inputSystems = new List<XRInputSubsystem>();
    void OnDestroy() { Application.onBeforeRender -= PlaceHead; sim?.Dispose(); sim = null; }

    public void SetSpawn(Vector3 feet, Quaternion facing) { spawn = feet + facing * Vector3.up * 1.1f; spawnRot = facing; }
    public void Respawn() { sim.Reset(spawn.z * 100, spawn.x * 100, spawn.y * 100, 0); PutQ((double*)(sim.Player + 0x18), spawnRot); headSeen = false; }
    /// Collision supplied from outside (already built). Keeps the player exactly where they are.
    public void SetWorld(DriftSim world) { if (sim == null) { sim = world; config.Write(sim.Config); killY = float.MinValue; } else sim.TakeWorldFrom(world); }

    void Gravity(float dt)
    {
        if (!ringGravity) return; var up = ringGravity.Up(HeadPosition, out float g); *(double*)sim.Config = g; if (g <= 0) return;
        PutV((double*)(sim.Player + 0x3c8), up, 1); var b = BodyRotation; var turn = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(b * Vector3.up, up), 200 * dt);
        PutQ((double*)(sim.Player + 0x18), (turn * b).normalized);
    }

    public void RebuildWorld()
    {
        bool keep = sim != null; var p = keep ? HeadPosition : default; var yaw = keep ? BodyRotation.eulerAngles.y : 0;
        sim?.Dispose(); sim = BuildSim(FindObjectsByType<Collider>(FindObjectsSortMode.None), transform, out float low); killY = low - respawnBelow;
        config.Write(sim.Config);
        if (keep) { sim.Reset(p.z * 100, p.x * 100, p.y * 100, yaw * Mathf.Deg2Rad); headSeen = false; }
    }

    public static DriftSim BuildSim(IEnumerable<Collider> colliders, Transform ignore, out float lowest)
    {
        var kinds = new Dictionary<(float, bool), int> { { (.7f, false), 0 }, { (.7f, true), 1 } }; var jobs = new List<(Mesh, Matrix4x4, int)>(); lowest = float.MaxValue; int unreadable = 0;
        foreach (var c in colliders)
        {
            if (!c.enabled || c.isTrigger || (ignore && c.transform.IsChildOf(ignore)) || (c.attachedRigidbody && !c.attachedRigidbody.isKinematic)) continue;
            var s = c.GetComponentInParent<DriftSurface>(); if (s && s.kind == DriftSurface.Kind.Ignore) continue;
            var mc = c as MeshCollider; var key = s ? (s.Grip, s.Climbable) : (.7f, c.name.Contains("GrabBar") || (mc && mc.sharedMesh && mc.sharedMesh.name.Contains("GrabBar")));
            if (!kinds.TryGetValue(key, out int k)) kinds[key] = k = kinds.Count;
            var m = c.transform.localToWorldMatrix; Mesh mesh = null;
            if (mc) mesh = mc.sharedMesh;
            else if (c is BoxCollider b) { mesh = Basic(PrimitiveType.Cube); m *= Matrix4x4.TRS(b.center, Quaternion.identity, b.size); }
            else if (c is SphereCollider sp) { mesh = Basic(PrimitiveType.Sphere); var ls = c.transform.lossyScale; float r = sp.radius * 2 * Mathf.Max(Mathf.Abs(ls.x), Mathf.Abs(ls.y), Mathf.Abs(ls.z)); m = Matrix4x4.TRS(c.transform.TransformPoint(sp.center), c.transform.rotation, Vector3.one * r); }
            else if (c is CapsuleCollider cc) { mesh = Basic(PrimitiveType.Capsule); var turn = cc.direction == 0 ? Quaternion.Euler(0, 0, 90) : cc.direction == 2 ? Quaternion.Euler(90, 0, 0) : Quaternion.identity; m *= Matrix4x4.TRS(cc.center, turn, new Vector3(cc.radius * 2, cc.height / 2, cc.radius * 2)); }
            else { Debug.LogWarning($"DriftPlayer: {c.GetType().Name} on '{c.name}' is not supported, you will pass through it.", c); continue; }
            if (!mesh) continue; if (!mesh.isReadable) { unreadable++; continue; }
            jobs.Add((mesh, m, k));
        }
        if (unreadable > 0) Debug.LogError($"DriftPlayer: {unreadable} colliders skipped. Tick Read/Write in the import settings of those models.");
        var grip = new double[kinds.Count]; var climb = new bool[kinds.Count]; foreach (var e in kinds) { grip[e.Value] = e.Key.Item1; climb[e.Value] = e.Key.Item2; }
        var sim = new DriftSim(grip, climb); var cache = new Dictionary<Mesh, (Vector3[], int[])>();
        foreach (var (mesh, m, k) in jobs)
        {
            if (!cache.TryGetValue(mesh, out var g)) cache[mesh] = g = (mesh.vertices, mesh.triangles);
            var w = new Vector3[g.Item1.Length]; for (int i = 0; i < w.Length; i++) { w[i] = m.MultiplyPoint3x4(g.Item1[i]); if (w[i].y < lowest) lowest = w[i].y; }
            bool mirrored = m.determinant < 0; var t = g.Item2;
            for (int i = 0; i < t.Length; i += 3) { var a = w[t[i]]; var b = w[t[mirrored ? i + 2 : i + 1]]; var c = w[t[mirrored ? i + 1 : i + 2]]; sim.AddTriangle(a.z * 100.0, a.x * 100.0, a.y * 100.0, b.z * 100.0, b.x * 100.0, b.y * 100.0, c.z * 100.0, c.x * 100.0, c.y * 100.0, k); }
        }
        if (sim.Triangles == 0) { Debug.LogWarning("DriftPlayer: no colliders in the scene, adding an invisible floor at height 0."); lowest = 0; sim.AddTriangle(-1e5, -1e5, 0, 1e5, -1e5, 0, 0, 2e5, 0, 0); }
        sim.Build(); return sim;
    }
    // Surface kinds keep their number for the whole session, because the player remembers which one each hand is touching.
    static readonly List<(float grip, bool climb)> surfaceKinds = new List<(float, bool)> { (.7f, false), (.7f, true) }; static readonly Dictionary<Mesh, (Vector3[], int[])> meshCache = new Dictionary<Mesh, (Vector3[], int[])>();
    public static int SurfaceKind(float grip, bool climb) { int i = surfaceKinds.IndexOf((grip, climb)); if (i < 0) { i = surfaceKinds.Count; surfaceKinds.Add((grip, climb)); } return i; }
    /// Lets go of the copies of the solid meshes; they are only needed while the collision is built.
    public static void ForgetMeshes() => meshCache.Clear();
    public static (Vector3[] verts, int[] tris) MeshData(Mesh m) { if (!meshCache.TryGetValue(m, out var g)) meshCache[m] = g = (m.vertices, m.triangles); return g; }
    public static DriftSim BuildFrom(List<(Vector3[] verts, int[] tris, Matrix4x4 m, int kind)> parts, (float grip, bool climb)[] kinds, int room = 0)
    {
        var sim = new DriftSim(System.Array.ConvertAll(kinds, k => (double)k.grip), System.Array.ConvertAll(kinds, k => k.climb));
        long total = 0; foreach (var p in parts) total += p.tris.Length / 3; sim.Reserve((int)System.Math.Max(total, 1) + room);
        foreach (var (v, t, m, k) in parts)
        {
            var w = new Vector3[v.Length]; for (int i = 0; i < w.Length; i++) w[i] = m.MultiplyPoint3x4(v[i]); bool mirrored = m.determinant < 0;
            for (int i = 0; i < t.Length; i += 3) { var a = w[t[i]]; var b = w[t[mirrored ? i + 2 : i + 1]]; var c = w[t[mirrored ? i + 1 : i + 2]]; sim.AddTriangle(a.z * 100.0, a.x * 100.0, a.y * 100.0, b.z * 100.0, b.x * 100.0, b.y * 100.0, c.z * 100.0, c.x * 100.0, c.y * 100.0, k); }
        }
        if (sim.Triangles == 0) sim.AddTriangle(1e7, 0, 0, 1e7, 1, 0, 1e7, 0, 1, 0);
        sim.Build(); return sim;
    }
    public static (float grip, bool climb)[] Kinds => surfaceKinds.ToArray();
    static readonly Dictionary<PrimitiveType, Mesh> basics = new Dictionary<PrimitiveType, Mesh>();
    static Mesh Basic(PrimitiveType t) { if (basics.TryGetValue(t, out var m) && m) return m; var g = GameObject.CreatePrimitive(t); m = g.GetComponent<MeshFilter>().sharedMesh; g.SetActive(false); if (Application.isPlaying) Destroy(g); else DestroyImmediate(g); return basics[t] = m; }

    static bool HeadPose(out Vector3 p, out Quaternion q)
    {
        p = default; q = Quaternion.identity; var d = InputDevices.GetDeviceAtXRNode(XRNode.Head);
        return d.isValid && (d.TryGetFeatureValue(CommonUsages.centerEyePosition, out p) || d.TryGetFeatureValue(CommonUsages.devicePosition, out p)) && (d.TryGetFeatureValue(CommonUsages.centerEyeRotation, out q) || d.TryGetFeatureValue(CommonUsages.deviceRotation, out q));
    }

    void Update()
    {
        if (sim == null) return; double dt = Mathf.Clamp(Time.deltaTime, .002f, .1f);
        if (!HeadPose(out var hp, out var hq)) { headSeen = false; Flying = true; if (flyWithoutHeadset) Fly(); return; }
        Flying = false; Thrusting = false;
        double* q = (double*)sim.Input; PutV(q, headSeen ? hp - lastHead : Vector3.zero, 100); PutQ(q + 3, hq); lastHead = hp; headSeen = true; bool brake = false;
        for (int i = 0; i < 2; i++) brake |= Hand(i, hp, (float)dt);
        var right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand); right.TryGetFeatureValue(CommonUsages.primary2DAxis, out var stick); if (!stickTurn) stick = Vector2.zero;
        q[0x188 / 8] = stick.x; *(sim.Input + 0x190) = (byte)(brake ? 1 : 0);
        if (Application.isEditor) config.Write(sim.Config);   // lets you tune the settings while playing
        Gravity((float)dt); sim.Step(dt);
        if ((ringGravity && ringGravity.Outside(HeadPosition)) || HeadPosition.y < killY || float.IsNaN(HeadPosition.y)) Respawn();
        PlaceHead(); Place(leftHand, 0); Place(rightHand, 1);
    }

    bool Hand(int i, Vector3 hp, float dt)
    {
        var d = InputDevices.GetDeviceAtXRNode(i == 0 ? XRNode.LeftHand : XRNode.RightHand); byte* b = sim.Input + 0x38 + 0xa8 * i; double* p = (double*)b;
        if (!d.isValid || !d.TryGetFeatureValue(CommonUsages.devicePosition, out var pos) || !d.TryGetFeatureValue(CommonUsages.deviceRotation, out var rot)) { for (int k = 7; k < 16; k++) p[k] = 0; b[0x80] = 0; p[17] = 0; handSeen[i] = false; return false; }
        // As in the original: tilt the controller 60 degrees so "forward" is where the fingers point, shift to the palm, limit reach to 1.15 m.
        rot = rot * Quaternion.Euler(60, 0, 0); var rel = pos - rot * new Vector3(0, -.03f, -.04f) - hp; rel = Vector3.ClampMagnitude(rel, 1.15f);
        if (!d.TryGetFeatureValue(CommonUsages.deviceVelocity, out var vel)) vel = handSeen[i] ? (rel - lastPos[i]) / dt : Vector3.zero;
        d.TryGetFeatureValue(CommonUsages.deviceAngularVelocity, out var spin); var acc = handSeen[i] ? (vel - lastVel[i]) / dt : Vector3.zero;
        PutV(p, rel, 100); PutQ(p + 3, rot); PutV(p + 7, vel, 100); PutV(p + 10, acc, 100); PutV(p + 13, spin, 1); lastPos[i] = rel; lastVel[i] = vel; handSeen[i] = true;
        d.TryGetFeatureValue(CommonUsages.grip, out var grip); d.TryGetFeatureValue(CommonUsages.trigger, out var trigger); d.TryGetFeatureValue(CommonUsages.primaryButton, out var thrust); d.TryGetFeatureValue(CommonUsages.secondaryButton, out var brake);
        b[0x80] = (byte)(grip > .5f && !noGrab && Time.time >= noGrabUntil ? 1 : 0); p[17] = thrust ? thrustPower : 0; Thrusting |= thrust; p[18] = trigger; p[19] = grip;
        var amp = (float)sim.P(0x398 + 8 * i); if (vibration && !feltElsewhere && amp > .01f) d.SendHapticImpulse(0, Mathf.Clamp01(amp), .02f);
        return brake;
    }

    void PlaceHead()
    {
        if (sim == null || !headSeen || !HeadPose(out var p, out var q)) return;
        var r = BodyRotation; transform.SetPositionAndRotation(HeadPosition - r * lastHead, r); head.localPosition = p; head.localRotation = q;
    }
    void Place(Transform t, int i) { if (!t) return; double* q = (double*)(sim.Input + 0x50 + 0xa8 * i); t.SetPositionAndRotation(GetV(0x68 + 0x18 * i), BodyRotation * new Quaternion((float)q[1], (float)q[2], (float)q[0], (float)q[3])); }

    void Fly()
    {
        var k = Keyboard.current; var m = Mouse.current; if (k == null) return;
        if (m != null && m.rightButton.isPressed) { var d = m.delta.ReadValue(); flyYaw += d.x * .12f; flyPitch = Mathf.Clamp(flyPitch - d.y * .12f, -89, 89); }
        var v = new Vector3((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), (k.eKey.isPressed ? 1 : 0) - (k.qKey.isPressed ? 1 : 0), (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
        if (ringGravity) { var up = ringGravity.Up(transform.position, out float pull); if (pull > 0) align = Quaternion.Slerp(align, Quaternion.FromToRotation(align * Vector3.up, up) * align, Time.deltaTime * 4); }
        head.rotation = align * Quaternion.Euler(flyPitch, flyYaw, 0); transform.position += head.rotation * v * (k.leftShiftKey.isPressed ? 15 : 5) * Time.deltaTime;
    }
}
