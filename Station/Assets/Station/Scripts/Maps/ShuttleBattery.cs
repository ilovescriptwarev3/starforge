using UnityEngine; using UnityEngine.InputSystem;
/// The battery in the shuttle's hangar: carry it to its socket and the powered door opens. Hold it with grip, or click to pick it up and drop it without a headset.
public class ShuttleBattery : MonoBehaviour
{
    public Transform socket; [Tooltip("Where it sits in the socket, in the socket's own space")] public Vector3 seat; [Tooltip("Bring it this close and it clicks in (socket space)")] public Vector3 mouth; public StationDoor door; [Tooltip("The game's gravity share, bounce and top speed for it")] public float gravity = .5f, bounce = .25f, maxSpeed = 18, radius = .15f;
    Vector3 home, velocity, from; Quaternion homeTurn, fromTurn; int held = -1; float loose, slide = -1; Quaternion grabTurn; Vector3 grabAt; bool ready, asked, moved; // it lies in its drop pod until somebody takes it
    public bool Placed { get; private set; } public bool Held => held >= 0;
    void Start() { home = transform.position; homeTurn = transform.rotation; }
    async void Prepare() { asked = true; var b = GetComponent<Renderer>().bounds; b.Expand(320); await ArenaMatch.Prepare(b); ready = true; }
    public void Drop() { held = -1; velocity = Vector3.zero; moved = true; }
    public void Take(int by) { if (Placed) return; held = by; velocity = Vector3.zero; }
    void Update()
    {
        var g = StationGame.I; if (!g) return; var p = g.player; float dt = Mathf.Min(Time.deltaTime, .05f); if (!asked && (g.Now - transform.position).sqrMagnitude < 3600) Prepare();
        if (Placed && slide < 0) { int by = -1; for (int i = 0; i < 2; i++) if (p.HandTracked(i) && p.Grip(i) && (p.HandPosition(i) - transform.position).magnitude < radius + .12f) by = i; var mm = Mouse.current; var cc = Camera.main; if (p.Flying && mm != null && cc && mm.leftButton.wasPressedThisFrame) { var r = cc.ScreenPointToRay(mm.position.ReadValue()); var d = transform.position - r.origin; if (d.magnitude < 6 && Vector3.Cross(r.direction, d).magnitude < .35f) by = 2; } if (by < 0) return; Remove(); held = by; StationTouch.Grab(by); if (by < 2) { grabTurn = Quaternion.Inverse(p.HandRotation(by)) * transform.rotation; grabAt = Quaternion.Inverse(p.HandRotation(by)) * (transform.position - p.HandPosition(by)); } return; }
        if (Placed) { slide = Mathf.Min(1, slide + dt / .5f); float s = slide * slide * (3 - 2 * slide); transform.SetPositionAndRotation(Vector3.Lerp(from, socket.TransformPoint(seat), s), Quaternion.Slerp(fromTurn, socket.rotation, s)); if (slide >= 1) slide = -1; return; }
        for (int i = 0; i < 2 && held < 0; i++) if (p.HandTracked(i) && p.Grip(i) && (p.HandPosition(i) - transform.position).magnitude < radius + .12f) { held = i; StationTouch.Grab(i); grabTurn = Quaternion.Inverse(p.HandRotation(i)) * transform.rotation; grabAt = Quaternion.Inverse(p.HandRotation(i)) * (transform.position - p.HandPosition(i)); }
        var m = Mouse.current; var c = Camera.main; if (p.Flying && m != null && c && m.leftButton.wasPressedThisFrame) { if (held == 2) held = -1; else { var r = c.ScreenPointToRay(m.position.ReadValue()); var d = transform.position - r.origin; if (d.magnitude < 6 && Vector3.Cross(r.direction, d).magnitude < .35f) held = 2; } }
        if (held == 2) { var to = p.head.position + p.head.forward * .9f - p.head.up * .2f; velocity = (to - transform.position) / Mathf.Max(dt, .001f); transform.position = to; }
        else if (held >= 0) { if (p.HandTracked(held) && p.Grip(held)) { transform.SetPositionAndRotation(p.HandPosition(held) + p.HandRotation(held) * grabAt, p.HandRotation(held) * grabTurn); velocity = p.HandVelocity(held); } else held = -1; }
        else if (ready && moved) Fall(p, dt);
        moved |= held >= 0; if (held < 0) { loose = (transform.position - home).sqrMagnitude > .01f ? loose + dt : 0; if (loose > 180 || (transform.position - home).sqrMagnitude > 1e4f) { transform.SetPositionAndRotation(home, homeTurn); velocity = Vector3.zero; loose = 0; moved = false; } } else loose = 0;
        float near = (transform.position - socket.TransformPoint(mouth)).magnitude; if (near > .55f) armed = true; if (near < .35f && armed) Place();
    }
    bool armed = true;
    /// Pulling it out again cuts the power.
    public void Remove() { if (!Placed) return; Placed = armed = false; if (door) door.powered = false; StationSounds.Play("Play_PlayerStart_DoorBatteryRemoved", transform.position); }
    public void Place() { if (Placed) return; Placed = true; held = -1; slide = 0; from = transform.position; fromTurn = transform.rotation; StationSounds.Play("Play_PlayerStart_DoorBatteryPlaced", transform.position); if (door) door.powered = true; }
    void Fall(DriftPlayer p, float dt)
    {
        var up = p.ringGravity.Up(transform.position, out float s); velocity = Vector3.ClampMagnitude(velocity - up * (s * .01f * gravity * dt), maxSpeed); var move = velocity * dt; float d = move.magnitude; if (d < 1e-5f) return;
        // the thin ray also stops it on something the ball shape already touches
        bool wide = Physics.SphereCast(transform.position, radius * .9f, move / d, out var hit, d + .01f, 1 << DriftBall.Layer, QueryTriggerInteraction.Ignore); if (wide || Physics.Raycast(transform.position, move / d, out hit, d + radius, 1 << DriftBall.Layer, QueryTriggerInteraction.Ignore)) { transform.position += move / d * Mathf.Max(0, wide ? hit.distance - .005f : hit.distance - radius); var n = hit.normal; float into = Vector3.Dot(velocity, n); if (into < 0) { velocity -= n * into * (into < -.4f ? 1 + bounce : 1); velocity *= .8f; if (velocity.magnitude < .1f) velocity = Vector3.zero; } } else transform.position += move;
    }
}
