using System; using System.Collections.Generic; using UnityEngine; using UnityEngine.XR; using NM = System.Numerics.Matrix4x4; using NV = System.Numerics.Vector3; using InputDevice = UnityEngine.XR.InputDevice; using CommonUsages = UnityEngine.XR.CommonUsages;
/// The Drifter you wear. DrifterPose does the posing, this feeds it your head, hands, buttons and the floor.
[DefaultExecutionOrder(60)] public class DrifterBody : MonoBehaviour
{
    public DriftPlayer player; public TextAsset data; [Tooltip("The model without a head, as the game shows your own body.")] public Mesh firstPerson; [Tooltip("The whole Drifter, as others see you.")] public Mesh whole; public Material material; [Tooltip("The starter parts: the heart in the chest and the default shoulder pads.")] public Mesh heart, pad, padOwn; public Material heartMaterial; readonly List<(MeshRenderer r, string part)> worn = new List<(MeshRenderer, string)>();
    [Tooltip("On: your own view. Off: the whole Drifter with its head.")] public bool ownView = true;
    public DrifterPose Pose { get; private set; } Transform[] bones; SkinnedMeshRenderer skin; bool shownOwn; Vector3 last; readonly byte[] hold = new byte[2]; float floorAt; float floor = 1e9f; readonly bool[] touch = new bool[2]; [NonSerialized] public DrifterPose.Input? test;
    /// A thing in the hand: 0 nothing, 2 a ball, 3 something with a handle.
    public static DrifterBody I; public static void Holding(int hand, int kind) { if (I && hand >= 0 && hand < 2) I.hold[hand] = (byte)kind; }

    [Header("The skin. These are the game's starting ones: Boot Up Basic, Default pattern, Capsule eyes, no badge")] public Color primary = new Color32(0x54, 0x54, 0x54, 255), secondary = new Color32(0xBC, 0xBC, 0xBC, 255), tertiary = new Color32(0xBC, 0xBC, 0xBC, 255), lights = new Color32(0, 255, 0xFD, 255); public int pattern, eyes, badge; public Vector2 number;
    /// In an arena the first two colours are the team's (APlayerRenderer: MaskColor1 and 2); your own pattern, lights and parts stay.
    [NonSerialized] public int team = -1; [NonSerialized] public bool heartOut; public Transform HeartAt { get { foreach (var (r, part) in worn) if (part == "heart") return r.transform; return null; } }
    MaterialPropertyBlock block; float blink, blinkFor = .3f, blinkIn = 5;
    void Paint(float dt)
    {
        if ((blinkIn -= dt) <= 0) { if (blink < 1) blink = Mathf.Clamp01(blink + dt / blinkFor); else { blinkFor = UnityEngine.Random.Range(.2f, .5f); blink = 0; blinkIn = UnityEngine.Random.Range(4f, 8f); } }
        block ??= new MaterialPropertyBlock(); bool side = team == 0 || team == 1; block.SetVector("_Color1", (side ? ArenaMatch.TeamColour[team] : primary).linear); block.SetVector("_Color2", (side ? ArenaMatch.TeamSecond : secondary).linear); block.SetVector("_Color3", tertiary.linear); block.SetVector("_Glow", new Vector4(lights.linear.r, lights.linear.g, lights.linear.b, 0)); block.SetVector("_Pick", new Vector4(pattern, eyes, badge, 0)); block.SetFloat("_Blink", blink); block.SetVector("_Number", number); skin.SetPropertyBlock(block); foreach (var (r, part) in worn) { bool on = part == "heart" ? heart && !heartOut && Outfit.Worn(Outfit.Heart) != null : Outfit.Worn(Outfit.Shoulder) != null; if (r.enabled != on) r.enabled = on; if (part == "pad") { r.SetPropertyBlock(block); var f = r.GetComponent<MeshFilter>(); var m = ownView && padOwn ? padOwn : pad; if (f.sharedMesh != m) f.sharedMesh = m; } }
    }

    static NV N(Vector3 v) => new NV(v.z, v.x, v.y);
    static Vector3 U(NV v) => new Vector3(v.Y, v.Z, v.X);
    public static NM Mat(Quaternion q, Vector3 p) => DrifterPose.Rows(N(q * Vector3.forward), N(q * Vector3.right), N(q * Vector3.up), N(p) * 100);
    /// The bones' axes are carried over name for name, so a bone's X is Unity's Z, and so on.
    public static void Read(in NM m, out Vector3 p, out Quaternion q) { p = U(new NV(m.M41, m.M42, m.M43)) * .01f; q = Quaternion.LookRotation(U(new NV(m.M11, m.M12, m.M13)), U(new NV(m.M31, m.M32, m.M33))); }

    [NonSerialized] public bool guest; /* someone else: posed and dressed by whoever made it */
    void Awake() { if (!guest) I = this; Make(); } void OnEnable() { if (guest) return; Outfit.Changed += Dress; QuestLog.Changed += Dress; } void OnDisable() { Outfit.Changed -= Dress; QuestLog.Changed -= Dress; } void Start() { if (!guest) Dress(); }
    /// Another Drifter like this one, for people who are not you.
    public DrifterBody Guest(string name) { var g = new GameObject(name) { hideFlags = HideFlags.DontSave }; g.SetActive(false); var b = g.AddComponent<DrifterBody>(); b.guest = true; b.data = data; b.whole = whole; b.firstPerson = firstPerson; b.material = material; b.heart = heart; b.pad = pad; b.padOwn = padOwn; b.heartMaterial = heartMaterial; b.ownView = false; g.SetActive(true); return b; }
    /// Puts on what the cosmetics kiosk says.
    void Dress()
    {
        var c = Outfit.Worn(Outfit.Colour); if (c != null) { primary = c.Get(0); secondary = c.Get(1); tertiary = c.Get(2); lights = c.Get(3); } pattern = Outfit.Worn(Outfit.Pattern)?.index ?? 0; eyes = Outfit.Worn(Outfit.Eyes)?.index ?? 0; badge = Outfit.Worn(Outfit.Badge)?.index ?? 0; var n = Outfit.Number; number = new Vector2(n[1] - '0', n[0] - '0');
    }
    public void Make()
    {
        if (bones != null) return; var d = JsonUtility.FromJson<DrifterPose.Data>(data.text); Pose = new DrifterPose(d); bones = new Transform[Pose.N]; for (int i = 0; i < bones.Length; i++) { bones[i] = new GameObject(d.bones[i].name).transform; bones[i].SetParent(transform, false); }
        var g = new GameObject("Drifter"); g.transform.SetParent(transform, false); skin = g.AddComponent<SkinnedMeshRenderer>(); skin.bones = bones; skin.rootBone = bones[0]; skin.sharedMaterial = material; skin.updateWhenOffscreen = false; skin.localBounds = new Bounds(Vector3.zero, Vector3.one * 3.2f); skin.quality = SkinQuality.Bone2; Wear();
        foreach (var w in d.wear) { var o = new GameObject(w.part, typeof(MeshFilter), typeof(MeshRenderer)); o.transform.SetParent(bones[w.bone], false); var a = w.at; Read(DrifterPose.Rows(new NV(a[0], a[1], a[2]), new NV(a[3], a[4], a[5]), new NV(a[6], a[7], a[8]), new NV(a[9], a[10], a[11])), out var p, out var q); o.transform.localPosition = p; o.transform.localRotation = q; o.GetComponent<MeshFilter>().sharedMesh = w.part == "heart" ? heart : pad; var r = o.GetComponent<MeshRenderer>(); r.sharedMaterial = w.part == "heart" ? heartMaterial : material; worn.Add((r, w.part)); }
    }
    void Wear() { shownOwn = ownView; skin.sharedMesh = ownView ? firstPerson : whole; }

    void LateUpdate() { if (!guest) team = StationGame.I && !(Scraprun.I && Scraprun.I.Inside) ? StationGame.I.team : -1; if (player) Follow(Mathf.Clamp(Time.deltaTime, .001f, .1f)); }
    public void Follow(float dt)
    {
        if (shownOwn != ownView) Wear(); var head = player.head; var eye = head.position; var body = player.Flying ? Quaternion.LookRotation(Vector3.ProjectOnPlane(head.forward, Up(eye)).sqrMagnitude > 1e-4f ? Vector3.ProjectOnPlane(head.forward, Up(eye)) : Vector3.ProjectOnPlane(head.up, Up(eye)), Up(eye)) : player.transform.rotation; var inv = Quaternion.Inverse(body);
        DrifterPose.Input n; if (test != null) n = test.Value;
        else
        {
            n = new DrifterPose.Input { head = Mat(inv * head.rotation, Vector3.zero), leftPose = 0xB1, rightPose = 0xB1, floorUp = NV.UnitZ }; var v = inv * player.Velocity * 100; n.velocity = player.Flying ? default : new System.Numerics.Vector2(v.z, v.x);
            if ((floorAt -= dt) <= 0) { floorAt = .03f; floor = player.FloorBelow(eye, -(body * Vector3.up), 1.6f) * 100; if (floor > 159) floor = 1e9f; for (int i = 0; i < 2; i++) touch[i] = player.HandTracked(i) && player.NearSurface(player.HandPosition(i), .045f); } n.floor = floor;
            for (int i = 0; i < 2; i++)
            {
                NM h; int pose = 0xB1; float grip = 0, trigger = 0;
                if (player.HandTracked(i)) { h = Mat(inv * player.HandRotation(i), inv * (player.HandPosition(i) - eye)); (grip, trigger) = (player.GripAmount(i), player.Trigger(i)); var (thumb, index) = Touched(i); pose = (hold[i] != 0 ? hold[i] << 4 : touch[i] && grip < .5f ? 0x10 : 0xB0) | (thumb ? 1 : 0) | (trigger < .1f && !index ? 4 : 0); }
                else h = Mat(Quaternion.Euler(50, 0, 0), new Vector3(i == 0 ? -.28f : .28f, -.55f, .18f));   // no controller: arms hang down
                if (i == 0) { n.left = h; n.leftPose = pose; n.leftFingers = new System.Numerics.Vector2(grip, trigger); } else { n.right = h; n.rightPose = pose; n.rightFingers = new System.Numerics.Vector2(grip, trigger); }
            }
        }
        if ((eye - last).sqrMagnitude > 25) Pose.Face(N(inv * head.forward)); last = eye; hold[0] = hold[1] = 0; SentEye = eye; SentTurn = body; Sent = n; Show(eye, body, n, dt);
    }
    /// What was shown last, for telling others.
    [NonSerialized] public Vector3 SentEye; [NonSerialized] public Quaternion SentTurn = Quaternion.identity; public DrifterPose.Input Sent;
    public void Show(Vector3 eye, Quaternion body, in DrifterPose.Input n, float dt)
    {
        if (shownOwn != ownView) Wear(); Pose.Solve(n, dt); transform.SetPositionAndRotation(eye, body);
        Paint(dt); for (int i = 0; i < bones.Length; i++) { var m = Pose.comp[i] * DrifterPose.Root; Read(m, out var p, out var q); bones[i].localPosition = p; bones[i].localRotation = q; }
    }
    Vector3 Up(Vector3 p) { if (!player.ringGravity) return Vector3.up; var u = player.ringGravity.Up(p, out float g); return g > 0 ? u : player.head.up; }

    static readonly InputFeatureUsage<bool> a = new InputFeatureUsage<bool>("IndexTouch"), b = new InputFeatureUsage<bool>("TriggerTouch");
    /// Is the thumb on the buttons, the finger on the trigger? A controller that cannot tell counts as yes.
    static (bool, bool) Touched(int i)
    {
        var d = InputDevices.GetDeviceAtXRNode(i == 0 ? XRNode.LeftHand : XRNode.RightHand); bool know = false, thumb = false; foreach (var u in new[] { CommonUsages.primaryTouch, CommonUsages.secondaryTouch, CommonUsages.primary2DAxisTouch }) if (d.TryGetFeatureValue(u, out bool t)) { know = true; thumb |= t; }
        bool index = !(d.TryGetFeatureValue(a, out bool x) || d.TryGetFeatureValue(b, out x)) || x; return (!know || thumb, index);
    }
}
