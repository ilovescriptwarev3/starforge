using UnityEngine;
/// A trap that runs by itself: what the Scraprun's own traps do, one at a time and anywhere. They turn by the clock of the server, so everybody sees them the same way round.
public class LevelTrap : MonoBehaviour
{
    public enum Kind { Turn, Fan, Hop } public Kind kind; public StationPiece piece; [Tooltip("Which way round it turns, in its own space.")] public Vector3 axis = Vector3.up; [Tooltip("Radians a second")] public float speed = 2; [Tooltip("The fan's wind: where it blows, and how hard (m/s2).")] public Vector3 windCentre, windHalf; public float wind = 22.5f;
    Vector3 p0; Quaternion r0; float began; int phase; StationSounds.Playing hum; static readonly int Fade_ = Shader.PropertyToID("_Fade"); MaterialPropertyBlock block; StationGame S => StationGame.I;
    static float Clock => StationNet.In ? StationNet.Time_ % 3600000 * .001f : Time.time;
    void Awake() { if (!piece) { enabled = false; return; } piece.moves = true; p0 = piece.transform.localPosition; r0 = piece.transform.localRotation; } void OnDisable() { hum?.Stop(); hum = null; }
    void Update()
    {
        if (!S || !piece) return; float far = S.Near(transform.position); if (kind == Kind.Hop) { if (far < 30 || phase != 0) Hop(); return; } if (far > 120) { hum?.Stop(); hum = null; return; }
        var q = Quaternion.AngleAxis((float)((double)Clock * speed * Mathf.Rad2Deg % 360), axis); piece.transform.localPosition = q * p0; piece.transform.localRotation = q * r0; if (kind != Kind.Fan) return;
        if (far < 40 && hum == null) hum = StationSounds.Play("Play_FanWhirrLoop", transform.position, true); var pl = S.player; if (pl.Flying) return; var l = transform.InverseTransformPoint(S.Now) - windCentre; if (Mathf.Abs(l.x) > windHalf.x || Mathf.Abs(l.y) > windHalf.y || Mathf.Abs(l.z) > windHalf.z) return;
        var g = Vector3.zero; if (pl.ringGravity) { var u = pl.ringGravity.Up(S.Now, out float s); g = u * s * .01f; } pl.AddVelocity((transform.up * wind + g) * Time.deltaTime); // it replaces gravity inside its box
    }
    bool OnTop() { var s = MovingSolids.Get(piece); if (s == null || !s.on) return false; var pl = S.player; if (pl.Flying) return false; for (int i = 0; i < 2; i++) if (pl.HandTracked(i) && s.Near(pl.HandPosition(i), .13f, out _) < .13f) return true; return s.Near(S.Now - pl.head.up * .5f, .35f, out _) < .35f; }
    void See(float a) { var r = piece.GetComponent<Renderer>(); r.enabled = a > 0; block ??= new MaterialPropertyBlock(); block.SetFloat(Fade_, a); r.SetPropertyBlock(a >= 1 ? null : block); }
    /// Fades for a second once touched, is gone, and comes back two and a half seconds later.
    void Hop() { if (phase == 0) { if (OnTop()) { phase = 1; began = Time.time; } return; } float t = Time.time - began; if (phase == 1) { See(Mathf.Lerp(1, .3f, t)); if (t >= 1) { phase = 2; See(0); MovingSolids.Set(piece, false); } } else if (t >= 3.5f) { phase = 0; See(1); MovingSolids.Set(piece, true); } }
}
