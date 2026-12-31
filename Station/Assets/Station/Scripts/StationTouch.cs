using System.Collections.Generic; using UnityEngine; using UnityEngine.XR;
/// What you hear and feel of your own body, by the game's rules: hands touching, pushing off and sliding, grabbing, thrusters, and body and head bumps.
[DefaultExecutionOrder(90)] public class StationTouch : MonoBehaviour
{
    public static StationTouch I; PlayerFeel book; DriftPlayer pl; public readonly float[] Amp = new float[2], Peak = new float[2]; public readonly List<string> Did = new List<string>();
    /// Speeds in centimetres a second, as the game's own curves expect them.
    class Now_ { public float speed, impulse, reach, body, head; public float Of(string n) => n == "speed" ? speed : n == "impulse" ? impulse : n == "reach" ? reach : n == "body" ? body : n == "head" ? head : 0; }
    class HandState { public Now_ now = new Now_(); public bool touch, slide, brake, thrust, seen; public Vector3 rel; public Loop slideLoop, brakeLoop, thrustLoop, railLoop, grindLoop; public PlayerFeel.Feel feel; public float feelAt, feelScale, tap, tapUntil, hit, hitAt = -9, rest; public bool feelLoop, onBall, tapNew; public float ballOff = -9; public readonly float[] past = new float[7]; public int k; }
    readonly HandState[] H = { new HandState(), new HandState() }; readonly Now_ body = new Now_(); Loop bodyLoop; bool low, wasIn; int climb = -1; Vector3 last;
    void Awake() { I = this; book = Resources.Load<PlayerFeel>("PlayerFeel"); }
    void OnDestroy() { if (pl) { pl.feltElsewhere = false; pl.gripBroken -= Broken; } if (I == this) I = null; }

    // ---- vibrations
    PlayerFeel.Feel Find(string n) { if (book) foreach (var f in book.feels) if (f.name == n) return f; return null; }
    /// Plays one of the game's patterns on a hand (0 left, 1 right, -1 both).
    public static void Play(string name, int hand, float scale = 1, bool loop = false) { if (!I) return; var f = I.Find(name); if (f == null) return; I.Note("feel " + name); for (int i = 0; i < 2; i++) if (hand < 0 || hand == i) { var h = I.H[i]; h.feel = f; h.feelAt = Time.time; h.feelScale = scale; h.feelLoop = loop; } }
    public static void Stop(int hand) { if (I) I.H[hand].feel = null; }
    /// Weaker the further away it happens.
    public static void PlayAt(string name, Vector3 at, float near, float far, float atNear, float atFar) { if (!I || !I.pl) return; for (int i = 0; i < 2; i++) { float d = (I.pl.HandPosition(i) - at).magnitude; if (d < far) Play(name, i, Mathf.Lerp(atNear, atFar, Mathf.InverseLerp(near, far, d))); } }
    public static void Grab(int hand) { if (hand >= 0 && hand < 2) Play("Grab", hand); }
    /// One short tick, as the screens give.
    public static void Tap(int hand, float amount) { if (!I || hand < 0 || hand > 1) return; I.H[hand].tap = amount; I.H[hand].tapUntil = Time.time + .02f; I.H[hand].tapNew = true; I.Note("tap " + amount); }
    /// The ball at a hand this frame: how hard a new hit was (0 when it is not one), and how fast the hand pushes it along, cm/s.
    public static void Ball(int hand, bool touching, float hit, float push)
    {
        if (!I) return; var h = I.H[hand]; if (!touching) return; if (!h.onBall && Time.time - h.ballOff > .5f) { float a = Mathf.Clamp01(hit * .25f) * .4f + .6f; if (a > h.hit) { h.hit = a; h.hitAt = Time.time; I.Note("ball " + hand); } } h.onBall = true; h.ballOff = Time.time; h.rest = Mathf.Max(h.rest, Mathf.Clamp01(push / 6) * .4f);
    }
    void Send(int i)
    {
        var h = H[i]; float a; h.past[h.k = (h.k + 1) % 7] = h.rest; h.rest = 0; if (h.onBall && Time.time > h.ballOff) h.onBall = false; float sum = 0; foreach (var p in h.past) sum += p; float ball = Mathf.Max(sum / 7, h.hit); if (Time.time - h.hitAt > .05f) { h.hit *= .7f; if (h.hit < .05f) h.hit = 0; }
        if (h.feel != null) { float t = Time.time - h.feelAt; if (h.feelLoop) t %= Mathf.Max(.01f, h.feel.Length); if (t > h.feel.Length) h.feel = null; else { Give(i, h.feel.At(t) * h.feelScale); return; } }
        a = ball > 1e-8f ? ball : pl.ContactFeel(i); if (h.tapNew || Time.time <= h.tapUntil) a = h.tap; h.tapNew = false; /* always at least one frame, however slow */ Give(i, a);
    }
    void Give(int i, float a) { a = Mathf.Clamp01(a); Amp[i] = a; Peak[i] = Mathf.Max(Peak[i], a); if (a > .005f && pl.vibration) InputDevices.GetDeviceAtXRNode(i == 0 ? XRNode.LeftHand : XRNode.RightHand).SendHapticImpulse(0, a, Mathf.Clamp(Time.deltaTime * 1.5f, .015f, .05f)); }

    // ---- sounds
    void Note(string s) { Did.Add(s); if (Did.Count > 400) Did.RemoveRange(0, 200); }
    PlayerFeel.Sound Sound(string k) { if (book) foreach (var s in book.sounds) if (s.key == k) return s; return null; }
    static int StateOf(PlayerFeel.Sound s, Now_ n) { float v = n.Of(s.by); int k = 0; while (k + 1 < s.at.Length && v >= s.at[k + 1]) k++; return k; }
    static void Level(AudioSource a, PlayerFeel.Layer l, Now_ n) { float vol = Mathf.Pow(10, l.db / 20), cents = l.cents; foreach (var c in l.curves) { float y = c.At(n.Of(c.by)); if (c.what == 0) vol *= Mathf.Clamp(1 + y, 0, 2); else cents += y; } a.volume = Mathf.Clamp01(vol) * StationSounds.Sfx; a.pitch = Mathf.Pow(2, cents / 1200); }
    static AudioSource Start_(PlayerFeel.Layer l, Now_ n, Vector3 at, float far, bool loop) { if (l.clips.Length == 0) return null; var c = l.clips[Random.Range(0, l.clips.Length)]; if (!c) return null; var a = StationSounds.Free(); a.transform.position = at; a.clip = c; a.loop = loop; a.spatialBlend = 1; a.dopplerLevel = 0; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = .5f; a.maxDistance = far; Level(a, l, n); a.Play(); return a; }
    void Once(string key, Now_ n, Vector3 at) { var s = Sound(key); if (s == null) return; int k = StateOf(s, n); foreach (var l in s.states[k].layers) Start_(l, n, at, s.far, false); Note(key + (s.states.Length > 1 ? "@" + k : "")); }
    class Loop { public PlayerFeel.Sound s; public int state = -1; public readonly List<(AudioSource a, AudioClip c, PlayerFeel.Layer l)> on = new List<(AudioSource, AudioClip, PlayerFeel.Layer)>(); public void Stop() { foreach (var (a, c, _) in on) if (a && a.clip == c) a.Stop(); on.Clear(); state = -1; } }
    void Run(ref Loop p, string key, bool on, Now_ n, Vector3 at)
    {
        if (!on) { if (p != null) { p.Stop(); p = null; } return; } if (p == null) { p = new Loop { s = Sound(key) }; Note(key); } if (p.s == null) return;
        int k = StateOf(p.s, n); if (k != p.state) { p.Stop(); p.state = k; foreach (var l in p.s.states[k].layers) { var a = Start_(l, n, at, p.s.far, true); if (a) p.on.Add((a, a.clip, l)); } } foreach (var (a, c, l) in p.on) if (a && a.clip == c) { a.transform.position = at; Level(a, l, n); }
    }
    void Broken(int hand) { Play("ForceRelease", hand); Once("Play_UI_GripBroken", body, pl.Eye); }
    void Quiet() { for (int i = 0; i < 2; i++) { var h = H[i]; Run(ref h.slideLoop, "", false, null, default); Run(ref h.brakeLoop, "", false, null, default); Run(ref h.thrustLoop, "", false, null, default); Run(ref h.railLoop, "", false, null, default); Run(ref h.grindLoop, "", false, null, default); h.touch = h.slide = h.brake = h.thrust = h.seen = false; h.feel = null; h.hit = h.rest = 0; Amp[i] = 0; } Run(ref bodyLoop, "", false, null, default); low = wasIn = false; climb = -1; }

    void LateUpdate()
    {
        var g = StationGame.I; if (!g || !g.player) return; if (!pl) { pl = g.player; pl.feltElsewhere = true; pl.gripBroken += Broken; } if (pl.Flying || !pl.enabled || pl.Sim == null) { if (wasIn) Quiet(); return; }
        float dt = Mathf.Max(1e-4f, Time.deltaTime); var v = pl.Velocity * 100; if (!wasIn) { last = v; } wasIn = true; var dv = v - last; var turn = Quaternion.Inverse(pl.transform.rotation); bool any = false;
        for (int i = 0; i < 2; i++)
        {
            var h = H[i]; if (!pl.HandTracked(i)) { h.seen = false; continue; } var at = pl.HandPosition(i); var rel = turn * (at - pl.Eye) * 100; var own = h.seen ? pl.transform.rotation * (rel - h.rel) / dt : Vector3.zero; h.rel = rel; h.now.speed = v.magnitude; h.now.reach = own.magnitude; h.now.impulse = (dv - own).magnitude; if ((v + own).magnitude > 5000) { h.now.impulse = v.magnitude; h.now.reach = 0; } h.seen = true;
            bool touch = pl.Touching(i), slide = touch && pl.Sliding(i); any |= touch || h.touch; if (touch != h.touch) Once(touch ? "Play_PlayerPaddle_Attack" : "Play_PlayerPaddle_Release", h.now, at); h.touch = touch;
            Run(ref h.slideLoop, "Play_Player_HandSlide", slide, h.now, at); Run(ref h.brakeLoop, "Play_Player_Slide_Brake", slide && pl.Grip(i), h.now, at);
            { bool ride = RailRide.With(i, out bool grey); if (ride && !grey && h.railLoop == null) Once("Play_Player_Conveyor_Rail_Start", h.now, at); Run(ref h.railLoop, "Play_Player_Conveyor_Rail_Loop", ride && !grey, h.now, at); Run(ref h.grindLoop, "Play_Player_HandSlide_Rail", ride && grey, h.now, at); }
            bool thrust = pl.ThrustingWith(i); Run(ref h.thrustLoop, "Play_Player_IonThrust_Loop", thrust, h.now, at); if (h.thrust && !thrust) { Once("Play_PlayerIonThrustRelease", h.now, at); Once("Play_PlayerIonThrustRelease", h.now, at); } h.thrust = thrust;   // the game posts it twice as well
        }
        int c = pl.ClimbHand; if (c != climb && c >= 0 && c < 2) { Once("Play_PlayerGrabGeo", H[c].now, pl.HandPosition(c)); Grab(c); } climb = c;
        var eye = pl.Eye; var up = Vector3.up; float pull = 1; if (pl.ringGravity) up = pl.ringGravity.Up(eye, out pull); body.speed = v.magnitude; bool down = pull > 0 && pl.FloorBelow(eye, -up, 1) < .57f; if (down && !low) { body.body = Mathf.Max(0, Vector3.Dot(last, -up)); Once("Play_Player_BodyCollide", body, eye - up * .5f); } low = down; Run(ref bodyLoop, "Play_Player_BodySlide", down, body, eye - up * .5f);
        if (!any && !down && dv.magnitude > 50 && pl.NearSurface(eye, .2f)) { body.head = last.magnitude; Once("Play_Player_HeadCollide", body, eye); } last = v;
        for (int i = 0; i < 2; i++) Send(i);
    }
}
