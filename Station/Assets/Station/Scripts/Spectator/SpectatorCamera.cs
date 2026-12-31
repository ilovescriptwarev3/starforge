using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.Controls;
/// The game's axes and turns (centimetres, X forward, Y right, Z up), so its camera scripts can be followed line by line.
public static class UE
{
    public static readonly Vector3 X = new Vector3(1, 0, 0), Y = new Vector3(0, 1, 0), Z = new Vector3(0, 0, 1);
    /// Works both ways.
    public static Vector3 Dir(Vector3 v) => new Vector3(-v.x, v.z, v.y);
    public static Vector3 ToUnity(Vector3 p) => Dir(p) * .01f; public static Vector3 FromUnity(Vector3 p) => Dir(p) * 100;
    public static Quaternion ToUnity(Quaternion q) => Quaternion.LookRotation(Dir(q * X), Dir(q * Z)); public static Quaternion FromUnity(Quaternion q) => FromXZ(Dir(q * Vector3.forward), Dir(q * Vector3.up));
    static readonly Quaternion Swap = new Quaternion(-.5f, -.5f, -.5f, .5f); public static Quaternion FromXZ(Vector3 x, Vector3 z) => Quaternion.LookRotation(x, z) * Swap;
    /// x roll, y pitch, z yaw, in degrees (FRotator::Quaternion and FQuat::Rotator).
    public static Quaternion Turn(float roll, float pitch, float yaw)
    {
        float h = Mathf.Deg2Rad / 2, sp = Mathf.Sin(pitch * h), cp = Mathf.Cos(pitch * h), sy = Mathf.Sin(yaw * h), cy = Mathf.Cos(yaw * h), sr = Mathf.Sin(roll * h), cr = Mathf.Cos(roll * h);
        return new Quaternion(cr * sp * sy - sr * cp * cy, -cr * sp * cy - sr * cp * sy, cr * cp * sy - sr * sp * cy, cr * cp * cy + sr * sp * sy);
    }
    public static Quaternion Turn(Vector3 e) => Turn(e.x, e.y, e.z);
    public static Vector3 Euler(Quaternion q)
    {
        float s = q.z * q.x - q.w * q.y, yaw = Mathf.Atan2(2 * (q.w * q.z + q.x * q.y), 1 - 2 * (q.y * q.y + q.z * q.z)) * Mathf.Rad2Deg;
        if (s < -.4999995f) return new Vector3(Mathf.DeltaAngle(0, -yaw - 2 * Mathf.Atan2(q.x, q.w) * Mathf.Rad2Deg), -90, yaw); if (s > .4999995f) return new Vector3(Mathf.DeltaAngle(0, yaw - 2 * Mathf.Atan2(q.x, q.w) * Mathf.Rad2Deg), 90, yaw);
        return new Vector3(Mathf.Atan2(-2 * (q.w * q.x + q.y * q.z), 1 - 2 * (q.x * q.x + q.y * q.y)) * Mathf.Rad2Deg, Mathf.Asin(2 * s) * Mathf.Rad2Deg, yaw);
    }
    /// The game's ease between two cameras: a cubic curve with the handles at a and 1 - b.
    public static float Ease(float t, float a, float b) { float hi = 1, lo = 0; do { float s = (hi + lo) / 2, r = 1 - s; if (3 * r * r * s * a + 3 * r * s * s * (1 - b) + s * s * s >= t) hi = s; else lo = s; } while (hi - lo > 1e-4f); float m = (hi + lo) / 2; return 3 * m * m - 2 * m * m * m; }
}

/// Keys, mouse and gamepad as the camera scripts read them.
public static class SpectatorInput
{
    /// The panels have the mouse / a text box has the keys.
    public static bool mouseTaken, keysTaken; static Mouse M => Mouse.current; static Gamepad G => Gamepad.current;
    public static bool Key(Key k) => !keysTaken && Keyboard.current != null && Keyboard.current[k].isPressed; public static bool KeyDown(Key k) => !keysTaken && Keyboard.current != null && Keyboard.current[k].wasPressedThisFrame;
    static ButtonControl B(int i) => i == 0 ? M.leftButton : i == 1 ? M.rightButton : M.middleButton;
    public static bool Button(int i) => !mouseTaken && M != null && B(i).isPressed; public static bool ButtonDown(int i) => !mouseTaken && M != null && B(i).wasPressedThisFrame; public static bool ButtonUp(int i) => M != null && B(i).wasReleasedThisFrame;
    public static float Wheel => mouseTaken || M == null ? 0 : Mathf.Clamp(M.scroll.ReadValue().y, -1, 1);
    /// With the panels up the pointer is free, and the view only turns while a button is held.
    public static Vector2 Mouse_ => M == null || mouseTaken || Cursor.lockState != CursorLockMode.Locked && !M.leftButton.isPressed && !M.rightButton.isPressed ? Vector2.zero : M.delta.ReadValue() * .07f;
    public static Vector2 Left => G == null ? Vector2.zero : G.leftStick.ReadValue(); public static Vector2 Right => G == null ? Vector2.zero : G.rightStick.ReadValue(); public static float LeftTrigger => G == null ? 0 : G.leftTrigger.ReadValue(); public static float RightTrigger => G == null ? 0 : G.rightTrigger.ReadValue();
    public static bool Pad(System.Func<Gamepad, ButtonControl> b) => G != null && b(G).isPressed; public static bool PadDown(System.Func<Gamepad, ButtonControl> b) => G != null && b(G).wasPressedThisFrame; public static bool PadUp(System.Func<Gamepad, ButtonControl> b) => G != null && b(G).wasReleasedThisFrame;
}

/// One of the game's spectator cameras (USpectatorCamera): the script sets where it wants to be, springs take it there.
public abstract class SpectatorCamera
{
    public Spectator S; public string id; public Key key; public Vector3 position; public Quaternion rotation = Quaternion.identity; public float fieldOfView = 90, positionSmoothing = .1f, rotationSmoothing = .1f, fieldOfViewSmoothing = .1f; public bool hideNearestHead, active; public int followers;
    /// Where it really is.
    public Vector3 at; public Quaternion turn = Quaternion.identity; public float fov = 90; Vector3 speed, spin; float fovSpeed; SpectatorCamera followed, from; float since; Quaternion startTurn; float startFov; bool blending;
    public virtual void Main() { } public abstract void Tick(float dt); public abstract void Gui(SpectatorPanel g);
    public virtual void Begin(Vector3 startPosition, Quaternion startRotation, float startFov) { }
    protected Vector3 Forward => rotation * UE.X; protected Vector3 Right => rotation * UE.Y; protected Vector3 Up => rotation * UE.Z;
    public void LookAt(Vector3 target, Vector3 up) { var f = target - position; if (f.sqrMagnitude < 1e-6f || Vector3.Cross(f, up).sqrMagnitude < 1e-6f) return; rotation = UE.FromXZ(f, up); }
    public void Follow(SpectatorCamera c)
    {
        if (followed == c) return; if (followed != null) followed.followers--; if (c != null) { c.followers++; from = followed ?? this; since = Time.time; startTurn = turn; startFov = fieldOfView; blending = true; } else blending = false; followed = c;
    }
    protected string Pref(string n) => "station.spectator." + id + "." + n;
    protected float Load(string n, float d) => PlayerPrefs.GetFloat(Pref(n), d); protected bool Load(string n, bool d) => PlayerPrefs.GetInt(Pref(n), d ? 1 : 0) == 1; protected void Save(string n, float v) => PlayerPrefs.SetFloat(Pref(n), v); protected void Save(string n, bool v) => PlayerPrefs.SetInt(Pref(n), v ? 1 : 0);
    public void Spring(float dt)
    {
        if (blending)
        {
            float t = (Time.time - since) / .5f; if (t < 1) { float a = UE.Ease(t, .5f, .5f); at = Vector3.Lerp(from.at, followed.at, a); turn = Quaternion.Slerp(startTurn, followed.turn, a); fov = Mathf.Lerp(startFov, followed.fieldOfView, a); return; }
            blending = false;
        }
        if (followed != null) { position = at = followed.at; rotation = turn = followed.turn; fieldOfView = fov = followed.fov; return; }
        if (dt <= 0) return; float w = 1.3862944f / (positionSmoothing + 1e-8f), k = Mathf.Exp(-w * dt); var x = at - position; var m = x * w + speed; at = (m * dt + x) * k + position; speed = (speed - m * w * dt) * k;
        w = 1.3862944f / (rotationSmoothing + 1e-8f); k = Mathf.Exp(-w * dt); var e = UE.Euler(Quaternion.Inverse(rotation) * turn); m = e * w + spin; turn = (rotation * UE.Turn((m * dt + e) * k)).normalized; spin = (spin - m * w * dt) * k;
        w = 1.3862944f / (fieldOfViewSmoothing + 1e-8f); k = Mathf.Exp(-w * dt); float y = fov - fieldOfView, n = y * w + fovSpeed; fov = (n * dt + y) * k + fieldOfView; fovSpeed = (fovSpeed - n * w * dt) * k;
    }
    /// The script's place is taken at once, without a glide.
    public void Snap() { at = position; turn = rotation; fov = fieldOfView; speed = spin = Vector3.zero; fovSpeed = 0; }
}
