using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
/// The game's spectator mode. K goes in (and out again), U shows the match overlay, F1 the panels, F2 the cameras, F3 the current camera's settings, F6 recordings, F7 picture effects. X, P, Y and J pick a camera.
[DefaultExecutionOrder(100)] public class Spectator : MonoBehaviour
{
    public static Spectator I; public Font panelFont, iconFont, overlayFont, nameFont, tagFont; public Texture2D face; public TextAsset stationPlaces, looks; [Tooltip("What other people see of a spectator.")] public Mesh bot; public Material[] botMaterials; public Material dotMaterial;
    /// Someone who can be watched, in the game's units.
    public class Seen { public string key, name; public Vector3 head, root, velocity; public Quaternion headTurn, rootTurn; public DrifterBody body; public Color first, second; }
    public class Watcher { public string name; public Vector3 at; }
    /// The picture settings the game lets a spectator change.
    public class Effects { public float bloom, threshold, fstop = 4, focus, sensor = 24.576f, fringe, blur, vignette, exposure; public Effects Copy() => (Effects)MemberwiseClone(); }
    public Effects effects = new Effects(); Effects start = new Effects(); public bool nameTags = true; public float nearPlane = 1; public bool On { get; private set; } public Camera Eye { get; private set; }
    public readonly List<Seen> players = new List<Seen>(); public readonly List<Watcher> watchers = new List<Watcher>(); public readonly List<Transform> balls = new List<Transform>(); public ArenaMatch[] arenas = new ArenaMatch[0]; public readonly List<SpectatorReplay> replays = new List<SpectatorReplay>();
    readonly List<SpectatorCamera> cameras = new List<SpectatorCamera>(); SpectatorCamera active, from; float blendAt, blendFor = .5f; Quaternion blendTurn; Vector3 at; Quaternion turn = Quaternion.identity; float fov = 90; bool lods; float look;
    SpectatorPanel panel; SpectatorPanel.Window camerasWindow, cameraWindow, replayWindow, effectsWindow, settingsWindow; public bool showPanels; bool flew, headListened; Camera head; string rebinding; public SpectatorOverlay overlay = new SpectatorOverlay(); Volume volume; string[] files = new string[0]; string chosen, message = ""; readonly Dictionary<string, (int slot, int index, Color[] c)> wear = new Dictionary<string, (int, int, Color[])>();
    StationGame G => StationGame.I; public SpectatorPanel Panel => panel; public SpectatorCamera Active => active; public SpectatorCamera Camera(string id) => cameras.Find(c => c.id == id);
    [Serializable] class Look { public string id; public int slot, index; public string[] colors; } [Serializable] class Looks { public Look[] items; }

    void Awake()
    {
        I = this; if (looks) foreach (var l in JsonUtility.FromJson<Looks>(looks.text).items) wear[l.id] = (l.slot, l.index, l.colors.Select(h => ColorUtility.TryParseHtmlString(h, out var c) ? c : Color.white).ToArray());
        Add(new FreeCam(), "anotheraxiom.freecam", Key.X); Add(new PlayerCam(), "anotheraxiom.playercamera", Key.P); Add(new SidelineCam(), "anotheraxiom.sideline", Key.None); Add(new StationCam(), "anotheraxiom.stationcam", Key.None); Add(new DroneCam(), "anotheraxiom.drone", Key.Y); Add(new RingCam(), "anotheraxiom.ringspin", Key.J); lods = PlayerPrefs.GetInt("station.spectator.lods", 1) == 1;
        panel = new SpectatorPanel(panelFont, iconFont); camerasWindow = panel.Add("Cameras (F2)", new Rect(40, 40, 620, 330), CamerasPage); cameraWindow = panel.Add("Current Camera (F3)", new Rect(40, 390, 620, 560), g => { if (active != null) { g.Push(active.id); active.Gui(g); g.Pop(); } }); replayWindow = panel.Add("Replay (F6)", new Rect(700, 40, 760, 620), ReplayPage); effectsWindow = panel.Add("Post Processing (F7)", new Rect(700, 240, 620, 380), EffectsPage); settingsWindow = panel.Add("Settings", new Rect(700, 680, 380, 170), SettingsPage);
    }
    /// The spectator client: nothing but a spectator, like the game's own. You have no Drifter in the station and K does not take you out.
#if SPECTATOR_CLIENT
    public const bool Client = true;
    System.Collections.IEnumerator Start()
    {
        Application.runInBackground = true; var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-spectatortest"); if (i >= 0 && i + 1 < a.Length) gameObject.AddComponent<SpectatorClientTest>().folder = a[i + 1];
        var lo = FindAnyObjectByType<StationLoader>(); while (!GameFlow.I || !lo) yield return null; var f = GameFlow.I; while (true)
        {   // the browser first; a spectator from the moment a map is there until the next trip
            while (f.Busy || f.At == "" || f.At == "Entry" || f.At == "Orion" && !lo.Ready) yield return null; yield return null; if (DrifterBody.I) DrifterBody.I.gameObject.SetActive(false); f.Lift(); Enter(); while (!f.Busy) yield return null; Leave();
        }
    }
#else
    public const bool Client = false;
#endif
    void Add(SpectatorCamera c, string id, Key key) { c.S = this; c.id = id; c.key = (Key)PlayerPrefs.GetInt("station.spectator.key." + id, (int)key); c.Main(); c.Snap(); cameras.Add(c); }
    void OnDestroy() { panel?.Listen(false); foreach (var r in replays) Drop(r); if (On) StationGame.watch = null; }

    // ---- lending the eyes, the mouse and the windows to something else (the level editor)
    SpectatorCamera guest; Action under; readonly List<SpectatorPanel.Window> lent = new List<SpectatorPanel.Window>(), closed = new List<SpectatorPanel.Window>(); public bool Lent => guest != null && guest.active;
    public void Begin(SpectatorCamera c, SpectatorPanel.Window[] windows, Action drawUnder) { c.S = this; guest = c; under = drawUnder; closed.Clear(); foreach (var w in panel.windows) if (w.open && !windows.Contains(w)) { closed.Add(w); w.open = false; } lent.Clear(); lent.AddRange(windows); foreach (var w in windows) w.open = true; Activate(c, 0); showPanels = true; Mouse(); }
    public void End(SpectatorCamera back, bool panels) { under = null; foreach (var w in lent) w.open = false; foreach (var w in closed) w.open = true; if (!On) return; Activate(back ?? cameras[0], .5f); showPanels = panels && closed.Count > 0; Mouse(); }
    // ---- in and out
    public void Enter()
    {
        if (On || !G || !G.player || GameFlow.I && GameFlow.I.Busy) return; var p = G.player; if (!Client && GameFlow.I && GameFlow.I.At != "Orion") GameFlow.I.Go("Orion"); // spectators watch the station
        On = true; head = p.head.GetComponent<Camera>(); flew = p.flyWithoutHeadset; p.flyWithoutHeadset = false; var o = new GameObject("Spectator camera") { hideFlags = HideFlags.DontSave }; Eye = o.AddComponent<Camera>(); Eye.CopyFrom(head); Eye.targetTexture = null; Eye.stereoTargetEye = StereoTargetEyeMask.None; Eye.depth = head.depth + 10; Eye.enabled = true; var a = Eye.GetUniversalAdditionalCameraData(); var b = head.GetUniversalAdditionalCameraData(); a.allowXRRendering = false; a.renderPostProcessing = b.renderPostProcessing; a.antialiasing = b.antialiasing; a.renderShadows = b.renderShadows;
        at = UE.FromUnity(head.transform.position); turn = UE.FromUnity(head.transform.rotation); fov = 90; if (p.Flying || !p.enabled) head.enabled = false; var l = head.GetComponent<AudioListener>(); headListened = l && l.enabled; if (l) l.enabled = false; o.AddComponent<AudioListener>();
        Lods(); Volume_(); look = 0; Gather(); active = null; showPanels = false; Mouse(); Activate(Camera(PlayerPrefs.GetString("station.spectator.default", "anotheraxiom.freecam")) ?? cameras[0], .5f); Place();
    }
    public void Leave()
    {
        if (!On) return; On = false; StationGame.watch = null; if (active != null) active.active = false; active = null; if (LevelEditor.I && LevelEditor.I.On) LevelEditor.I.Leave(); if (Eye) Destroy(Eye.gameObject); if (volume) Destroy(volume.gameObject); if (head) { head.enabled = true; var l = head.GetComponent<AudioListener>(); if (l) l.enabled = headListened; } if (G && G.player) G.player.flyWithoutHeadset = flew; if (StationDetail.I) StationDetail.I.on = true; if (DrifterBody.I) DrifterBody.I.ownView = true; overlay.Hide(); showPanels = false; panel.Listen(false); Cursor.lockState = CursorLockMode.None; Cursor.visible = true; foreach (var t in tags) if (t) t.gameObject.SetActive(false); SpectatorInput.mouseTaken = SpectatorInput.keysTaken = false; foreach (var d in dots) if (d) d.SetActive(false);
    }
    [NonSerialized] public static bool looseMouse; /* tests must not take the mouse */ void Mouse() { Cursor.lockState = showPanels || looseMouse ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = showPanels || looseMouse; panel.Listen(showPanels); }
    /// "Enable LODs": off, the whole station in full; on, the game's own draw distances, hidden areas and far copies.
    void Lods() { if (StationDetail.I) StationDetail.I.on = lods; }
    public void SetLods(bool on) { lods = on; PlayerPrefs.SetInt("station.spectator.lods", on ? 1 : 0); if (On) Lods(); }

    // ---- cameras
    public void Activate(SpectatorCamera c, float blend)
    {
        if (c == null) return; from = active ?? c; blendAt = Time.time; blendFor = blend; blendTurn = turn; if (active != null) active.active = false; active = c; c.active = true; c.Begin(at, turn, fov);
    }
    void Place()
    {
        if (active == null || !Eye) return; var p = active.at; var q = active.turn; float f = active.fov, t = blendFor <= 0 ? 1 : (Time.time - blendAt) / blendFor; if (t < 1) { float a = UE.Ease(t, .5f, .5f); p = Vector3.Lerp(from.at, p, a); q = Quaternion.Slerp(blendTurn, q, a); f = Mathf.Lerp(from.fov, f, a); }
        at = p; turn = q.normalized; fov = f; var v = UE.ToUnity(p); Eye.transform.SetPositionAndRotation(v, UE.ToUnity(turn)); StationGame.watch = v; Eye.fieldOfView = Mathf.Clamp(2 * Mathf.Atan(Mathf.Tan(Mathf.Clamp(f, 1, 179) * Mathf.Deg2Rad / 2) / Eye.aspect) * Mathf.Rad2Deg, .5f, 178); /* the game counts it from side to side */ Eye.nearClipPlane = Mathf.Max(.01f, nearPlane * .01f); if (head) { Eye.farClipPlane = Mathf.Max(head.farClipPlane, 45000); /* some of the game's cameras stand kilometres out */ Eye.clearFlags = head.clearFlags; Eye.backgroundColor = head.backgroundColor; }
    }
    public Vector3 UpDirection(Vector3 p) { var g = G && G.player ? G.player.ringGravity : null; if (!g) return UE.Z; var u = g.Up(UE.ToUnity(p), out float s); return s == 0 && u == Vector3.zero ? UE.Z : UE.Dir(u); } public float Pull(Vector3 p) { var g = G && G.player ? G.player.ringGravity : null; if (!g) return 980; g.Up(UE.ToUnity(p), out float s); return s; }
    public Quaternion UpRotation(Vector3 p) { var b = UpDirection(p).normalized; float w = 1 + b.z; return w < 1e-6f ? new Quaternion(0, -1, 0, 0) : new Quaternion(-b.y, b.x, 0, w).normalized; }
    /// The first surface between two places.
    public bool Cast(Vector3 a, Vector3 b, out Vector3 hit, out Vector3 normal)
    {
        hit = b; normal = UE.Z; var pl = G ? G.player : null; if (!pl || pl.Sim == null) return false; Vector3 s = UE.ToUnity(a), d = UE.ToUnity(b) - s; float m = d.magnitude; if (m < 1e-4f) return false; d /= m; float r = pl.FloorBelow(s, d, m); if (r >= m) return false; hit = UE.FromUnity(s + d * r);
        Vector3 x = Vector3.Cross(d, Mathf.Abs(d.y) < .9f ? Vector3.up : Vector3.right).normalized * .01f, y = Vector3.Cross(d, x), h = s + d * r; Vector3 P(Vector3 o) => s + o + d * pl.FloorBelow(s + o, d, r + .5f); var n = Vector3.Cross(P(x) - h, P(y) - h).normalized; if (Vector3.Dot(n, d) > 0) n = -n; normal = n == Vector3.zero ? UE.Dir(-d) : UE.Dir(n); return true;
    }
    public bool CastFromMouse(out Vector3 hit) { hit = default; if (!Eye) return false; var m = UnityEngine.InputSystem.Mouse.current; var r = Eye.ScreenPointToRay(Cursor.lockState == CursorLockMode.Locked || m == null ? new Vector2(Eye.pixelWidth, Eye.pixelHeight) / 2 : m.position.ReadValue()); return Cast(UE.FromUnity(r.origin), UE.FromUnity(r.origin + r.direction * 2000), out hit, out _); }

    // ---- who is there
    void Gather()
    {
        if ((look -= Time.deltaTime) <= 0) { look = 1; arenas = FindObjectsByType<ArenaMatch>(FindObjectsSortMode.None).OrderBy(a => a.Name, StringComparer.Ordinal).ThenBy(a => a.transform.position.z).ThenBy(a => a.transform.position.x).ToArray(); found = FindObjectsByType<DriftBall>(FindObjectsSortMode.None); } balls.Clear(); foreach (var b in found) if (b && b.isActiveAndEnabled) balls.Add(b.transform);
        players.Clear(); watchers.Clear(); if (On) watchers.Add(new Watcher { name = G.playerName, at = at }); var me = DrifterBody.I; if (!Client && me && G && G.player) players.Add(new Seen { key = "me", name = G.playerName, head = UE.FromUnity(G.player.head.position), headTurn = UE.FromUnity(G.player.head.rotation), root = UE.FromUnity(me.transform.position), rootTurn = UE.FromUnity(me.transform.rotation), velocity = G.player.Flying ? Vector3.zero : UE.FromUnity(G.player.Velocity), body = me, first = me.primary, second = me.secondary });
        if (StationNet.In) foreach (var o in StationNet.Others) if (o.here && o.now.Has(StationNet.Watching)) watchers.Add(new Watcher { name = o.name, at = UE.FromUnity(o.now.eye) }); else if (o.here && o.body) players.Add(new Seen { key = "net" + o.id, name = o.name, head = UE.FromUnity(o.now.eye), headTurn = UE.FromUnity(o.now.turn * o.now.head), root = UE.FromUnity(o.now.eye), rootTurn = UE.FromUnity(o.now.turn), velocity = UE.FromUnity(o.now.speed), body = o.body, first = o.body.primary, second = o.body.secondary });
        foreach (var r in replays) Play(r);
    }
    DriftBall[] found = new DriftBall[0];
    void Play(SpectatorReplay r)
    {
        if (r.error != null) return; try { r.Step(Time.deltaTime); } catch (Exception e) { r.error = e.Message; Debug.LogWarning("Recording stopped: " + e.Message); foreach (var b in r.bodies) if (b) b.gameObject.SetActive(false); return; } int n = 0; var hide = r.hidden.Split(',').Select(s => s.Trim()).ToArray();
        if (!DrifterBody.I) return; foreach (var p in r.now.players)
        {
            if (hide.Contains(p.name)) continue; if (n == r.bodies.Count) r.bodies.Add(DrifterBody.I.Guest(p.name)); var b = r.bodies[n++]; b.gameObject.SetActive(true); Vector3 eye = UE.ToUnity(p.root); var body = UE.ToUnity(p.rootTurn); Dress(b, p.wears); float floor = G.player.FloorBelow(eye, -(body * Vector3.up), 1.6f) * 100; b.Show(eye, body, SpectatorReplay.Pose(p, floor > 159 ? 1e9f : floor), Mathf.Clamp(Time.deltaTime, .001f, .1f));
            players.Add(new Seen { key = r.file + "#" + p.id, name = p.name, head = p.root, headTurn = p.headTurn, root = p.root, rootTurn = p.rootTurn, velocity = p.velocity, body = b, first = b.primary, second = b.secondary });
        }
        for (int i = n; i < r.bodies.Count; i++) if (r.bodies[i]) r.bodies[i].gameObject.SetActive(false); n = 0;
        if (r.showSpectators) foreach (var s in r.now.spectators) { watchers.Add(new Watcher { name = s.name, at = s.at }); if (!bot) continue; if (n == r.others.Count) { var o = new GameObject("Spectator bot", typeof(MeshFilter), typeof(MeshRenderer)) { hideFlags = HideFlags.DontSave }; o.GetComponent<MeshFilter>().sharedMesh = bot; o.GetComponent<MeshRenderer>().sharedMaterials = botMaterials; r.others.Add(o); } var g = r.others[n++]; g.SetActive(true); g.transform.SetPositionAndRotation(UE.ToUnity(s.at), UE.ToUnity(s.turn)); } for (int i = n; i < r.others.Count; i++) if (r.others[i]) r.others[i].SetActive(false);
    }
    void Dress(DrifterBody b, string[] w) { foreach (var id in w) if (wear.TryGetValue(id, out var x)) { if (x.slot == Outfit.Colour && x.c.Length >= 4) { b.primary = x.c[0]; b.secondary = x.c[1]; b.tertiary = x.c[2]; b.lights = x.c[3]; } else if (x.slot == Outfit.Pattern) b.pattern = x.index; else if (x.slot == Outfit.Eyes) b.eyes = x.index; else if (x.slot == Outfit.Badge) b.badge = x.index; } }
    void Drop(SpectatorReplay r) { foreach (var b in r.bodies) if (b) Destroy(b.gameObject); foreach (var o in r.others) if (o) Destroy(o); r.bodies.Clear(); r.others.Clear(); }
    public SpectatorReplay LoadReplay(string path) { var r = new SpectatorReplay(path); if (r.error != null) { message = Path.GetFileName(path) + ": " + r.error; return r; } message = ""; replays.Add(r); return r; }
    public static string ReplayFolder => Path.Combine(Application.streamingAssetsPath, "Replays");
    static string[] Find() => Directory.Exists(ReplayFolder) ? Directory.GetFiles(ReplayFolder, "*.a2replay", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal).ToArray() : new string[0];

    // ---- every frame
    void Update()
    {
        var k = Keyboard.current; if (k == null) return; if (rebinding != null) { foreach (var c in k.allKeys) if (c != null && c.wasPressedThisFrame) { var cam = Camera(rebinding); if (c.keyCode != Key.Escape) { cam.key = c.keyCode; PlayerPrefs.SetInt("station.spectator.key." + cam.id, (int)cam.key); } rebinding = null; break; } return; }
        if (panel.Typing || Lent) return; if (k.kKey.wasPressedThisFrame) { if (!On) Enter(); else if (!Client) Leave(); return; } if (!On) return; if (k.uKey.wasPressedThisFrame) overlay.Toggle();
        if (k.f1Key.wasPressedThisFrame) { showPanels = !showPanels; if (showPanels && !panel.windows.Any(w => w.open)) camerasWindow.open = cameraWindow.open = settingsWindow.open = true; Mouse(); } Window(k.f2Key.wasPressedThisFrame, camerasWindow); Window(k.f3Key.wasPressedThisFrame, cameraWindow); Window(k.f6Key.wasPressedThisFrame, replayWindow); Window(k.f7Key.wasPressedThisFrame, effectsWindow);
        foreach (var c in cameras) if (c.key != Key.None && k[c.key].wasPressedThisFrame) Activate(c, .5f); var m = UnityEngine.InputSystem.Mouse.current; if (!showPanels && Cursor.lockState != CursorLockMode.Locked && m != null && m.leftButton.wasPressedThisFrame) Mouse();
    }
    void Window(bool pressed, SpectatorPanel.Window w) { if (!pressed) return; bool show = !(w.open && showPanels); w.open = show; if (w == replayWindow && show) files = Find(); if (show && !showPanels) { foreach (var o in panel.windows) if (o != w) o.open = false; showPanels = true; Mouse(); } else if (!panel.windows.Any(o => o.open)) { showPanels = false; Mouse(); } }
    void LateUpdate()
    {
        if (!On && replays.Count == 0) return; Gather(); if (!On) return; var build = Lent && LevelEditor.I && LevelEditor.I.On ? LevelEditor.I.Ui : null; SpectatorInput.mouseTaken = build != null ? build.Busy : showPanels && panel.Busy; SpectatorInput.keysTaken = build != null ? build.Typing != null : panel.Typing || rebinding != null; dotCount = 0;
        if (!G.player.Flying && G.player.enabled && !head.enabled) head.enabled = true; float dt = Time.deltaTime; foreach (var c in cameras) if (c.active || c.followers > 0) c.Tick(dt); foreach (var c in cameras) c.Spring(dt); if (Lent) { guest.Tick(dt); guest.Spring(dt); } Place(); Heads(); Tags(); Picture(); overlay.Think(this, at); for (int i = dotCount; i < dots.Count; i++) if (dots[i]) dots[i].SetActive(false);
    }
    /// Seen from outside everyone has a head, except the one whose eyes you are looking through. Someone in the headset keeps their own view.
    void Heads() { Seen near = null; if (active.hideNearestHead) foreach (var p in players) if (near == null || (p.head - at).sqrMagnitude < (near.head - at).sqrMagnitude) near = p; foreach (var p in players) if (p.body) p.body.ownView = p == near || !p.body.guest && head && head.enabled; }
    readonly List<TextMesh> tags = new List<TextMesh>(); void Tags()
    {   // UNameTagSubsystem: 30 cm above, facing you, a little bigger far away, the nearest twelve
        int n = 0; if (nameTags && tagFont) foreach (var p in players.OrderBy(p => (p.head - at).sqrMagnitude).Take(12)) { if (active.hideNearestHead && n == 0 && (p.head - at).magnitude < 30) continue; if (n == tags.Count) { var o = new GameObject("Name tag") { hideFlags = HideFlags.DontSave }; var x = o.AddComponent<TextMesh>(); x.font = tagFont; x.fontSize = 64; x.anchor = TextAnchor.LowerCenter; x.alignment = TextAlignment.Center; o.GetComponent<MeshRenderer>().sharedMaterial = tagFont.material; tags.Add(x); } var t = tags[n++]; t.gameObject.SetActive(true); if (t.text != p.name) t.text = p.name; var up = p.rootTurn * UE.Z; var w = p.root + up * 30; float far = (at - w).magnitude, s = Mathf.Clamp(far / 3000 + .75f, .75f, 4); t.characterSize = .012f * s; t.transform.position = UE.ToUnity(w); var f = UE.Dir(w - at); if (Vector3.Cross(f, up).sqrMagnitude > 1e-6f) t.transform.rotation = Quaternion.LookRotation(f, UE.Dir(up)); }
        for (int i = n; i < tags.Count; i++) if (tags[i]) tags[i].gameObject.SetActive(false);
    }
    readonly List<GameObject> dots = new List<GameObject>(); int dotCount; Material dotInk; MaterialPropertyBlock dotBlock;
    /// The marks the sideline camera puts on balls (WorldDraw.drawPoint), size in centimetres.
    public void Dot(Vector3 p, Color c, float size) { if (dotCount == dots.Count) { var o = GameObject.CreatePrimitive(PrimitiveType.Sphere); o.hideFlags = HideFlags.DontSave; Destroy(o.GetComponent<Collider>()); dotInk = dotMaterial; o.GetComponent<MeshRenderer>().sharedMaterial = dotInk; dots.Add(o); } var d = dots[dotCount++]; d.SetActive(true); d.transform.position = UE.ToUnity(p); d.transform.localScale = Vector3.one * size * .01f; dotBlock ??= new MaterialPropertyBlock(); dotBlock.SetColor("_BaseColor", c); d.GetComponent<Renderer>().SetPropertyBlock(dotBlock); }

    // ---- picture effects
    Bloom bloom; DepthOfField field; ChromaticAberration fringe; MotionBlur blur; Vignette vignette; ColorAdjustments colour;
    void Volume_()
    {
        var o = new GameObject("Spectator picture") { hideFlags = HideFlags.DontSave }; volume = o.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 1000; var p = volume.profile; bloom = p.Add<Bloom>(); field = p.Add<DepthOfField>(); fringe = p.Add<ChromaticAberration>(); blur = p.Add<MotionBlur>(); vignette = p.Add<Vignette>(); colour = p.Add<ColorAdjustments>();
        // begin with the picture as the station has it
        var s = VolumeManager.instance.stack; bool post = head.GetUniversalAdditionalCameraData().renderPostProcessing; start = new Effects(); if (s != null && post) { start.bloom = s.GetComponent<Bloom>().intensity.value; start.threshold = s.GetComponent<Bloom>().threshold.value; start.fringe = s.GetComponent<ChromaticAberration>().intensity.value; start.blur = s.GetComponent<MotionBlur>().intensity.value; start.vignette = s.GetComponent<Vignette>().intensity.value; start.exposure = s.GetComponent<ColorAdjustments>().postExposure.value; } effects = start.Copy();
    }
    void Picture()
    {
        if (!volume) return; void Put(FloatParameter p, float v, float was) { p.overrideState = v != was; p.value = v; } Put(bloom.intensity, effects.bloom, start.bloom); Put(bloom.threshold, Mathf.Max(0, effects.threshold), start.threshold); Put(fringe.intensity, Mathf.Clamp01(effects.fringe), start.fringe); Put(blur.intensity, effects.blur, start.blur); Put(vignette.intensity, effects.vignette, start.vignette); Put(colour.postExposure, effects.exposure, start.exposure);
        bool f = effects.focus > 1; field.mode.Override(f ? DepthOfFieldMode.Bokeh : DepthOfFieldMode.Off); if (f) { field.focusDistance.Override(effects.focus * .01f); field.aperture.Override(Mathf.Clamp(effects.fstop, 1, 32)); field.focalLength.Override(Mathf.Clamp(effects.sensor / (2 * Mathf.Tan(Mathf.Clamp(fov, 1, 179) * Mathf.Deg2Rad / 2)), 1, 300)); }
        var d = Eye.GetUniversalAdditionalCameraData(); d.renderPostProcessing = head.GetUniversalAdditionalCameraData().renderPostProcessing || f || effects.bloom != start.bloom || effects.fringe != start.fringe || effects.blur != start.blur || effects.vignette != start.vignette || effects.exposure != start.exposure;
    }

    // ---- the windows
    void OnGUI() { if (!On || Event.current.type != EventType.Repaint) return; under?.Invoke(); overlay.Draw(this); panel.Draw(showPanels); }
    public void OpenWindows(params string[] names) { showPanels = true; Mouse(); files = Find(); foreach (var w in panel.windows) w.open = names.Any(n => w.title.StartsWith(n)); }
    void CamerasPage(SpectatorPanel g)
    {
        if (g.Button("Reload All")) { bool was = active != null; var id = active?.id; foreach (var c in cameras) c.Follow(null); cameras.Clear(); active = from = null; Add(new FreeCam(), "anotheraxiom.freecam", Key.X); Add(new PlayerCam(), "anotheraxiom.playercamera", Key.P); Add(new SidelineCam(), "anotheraxiom.sideline", Key.None); Add(new StationCam(), "anotheraxiom.stationcam", Key.None); Add(new DroneCam(), "anotheraxiom.drone", Key.Y); Add(new RingCam(), "anotheraxiom.ringspin", Key.J); if (was) Activate(Camera(id), 0); return; }
        var start = PlayerPrefs.GetString("station.spectator.default", "anotheraxiom.freecam"); if (g.Combo("Select default camera", start)) { bool did = false; foreach (var c in cameras) if (g.Selectable(c.id, c.id == start)) { PlayerPrefs.SetString("station.spectator.default", c.id); did = true; } g.EndCombo(did); }
        SpectatorCamera pick = null; if (g.Combo("Select current camera", active != null ? active.id : "None")) { foreach (var c in cameras) if (g.Selectable(c.id, c == active)) pick = c; g.EndCombo(pick != null); }
        g.Row(0, true); g.Cell(0); g.Text("Switch to"); g.Cell(.2f); g.Text("Camera ID"); g.Cell(.65f); g.Text("Keybinds"); int n = 0;
        foreach (var c in cameras) { g.Push(c.id); g.Row(n++, false); g.Cell(0); if (g.Button("Activate", true)) pick = c; g.Cell(.2f); g.Text(c.id); g.Cell(.65f); if (g.Button(rebinding == c.id ? "..." : c.key.ToString(), true)) rebinding = rebinding == c.id ? null : c.id; if (c.key != Key.None) { g.SameLine(); if (g.Button("\uf00d", true)) { c.key = Key.None; rebinding = null; PlayerPrefs.SetInt("station.spectator.key." + c.id, 0); } } g.Pop(); } if (pick != null) Activate(pick, 0);
    }
    void SettingsPage(SpectatorPanel g) { bool full = g.Checkbox("Fullscreen", Screen.fullScreen); if (full != Screen.fullScreen) Screen.fullScreen = full; bool l = g.Checkbox("Enable LODs", lods); if (l != lods) SetLods(l); if (Client && g.Button("Station browser") && GameFlow.I && !GameFlow.I.Busy) GameFlow.I.Away(); }
    void EffectsPage(SpectatorPanel g)
    {
        var e = effects; e.bloom = g.Slider("Bloom Intensity", e.bloom, 0, 10); g.Tooltip("Multiplier for all bloom contributions"); e.threshold = g.Slider("Bloom Threshold", e.threshold, -1, 100); g.Tooltip("Minimum brightness the bloom starts having effect"); e.fstop = g.Slider("Depth of Field Fstop", e.fstop, 0, 22, "f/0.0"); g.Tooltip("Defines the opening of the camera lens, Aperture is 1/ fstop, typical lens go down to f/ 1.2 (large opening), larger numbers reduce the DOF effect"); e.focus = g.Drag("Depth of Field Focal Distance", e.focus, 1, 0, 10000000, "0.0 cm"); g.Tooltip("Distance in which the Depth of Field effect should be sharp, in unreal units (cm)"); e.sensor = g.Slider("Depth of Field Sensor Width", e.sensor, 0, 200, "0.000000 mm"); g.Tooltip("Width of the camera sensor to assume, in mm.");
        e.fringe = g.Slider("Chromatic Aberration Intensity", e.fringe, 0, 2); e.blur = g.Slider("Motion Blur Amount", e.blur, 0, 1); g.Tooltip("Strength of motion blur, 0:off"); e.vignette = g.Slider("Vignette Intensity", e.vignette, 0, 1); e.exposure = g.Slider("Exposure Bias", e.exposure, -6, 6); g.Tooltip("Logarithmic adjustment for the exposure. 0: no adjustment, -1:2x darker, -2:4x darker, 1:2x brighter, 2:4x brighter, ..."); if (g.Button("\uf0e2##reset")) effects = start.Copy(); g.SameLine(); g.Text("Reset");
    }
    void ReplayPage(SpectatorPanel g)
    {
        if (g.Button("Open Replays Folder")) Application.OpenURL("file://" + ReplayFolder); g.SameLine(); if (g.Button("Refresh List")) files = Find(); g.BeginList("Select Replay File to Load", 230); for (int i = files.Length - 1; i >= 0; i--) if (g.Selectable(Path.GetFileName(files[i]), files[i] == chosen)) LoadReplay(chosen = files[i]); g.EndList(); if (message != "") g.Text(message); g.NewLine();
        for (int i = 0; i < replays.Count; i++)
        {
            var r = replays[i]; g.Push(i.ToString()); if (g.Header(Path.GetFileNameWithoutExtension(r.file), true, out bool shut))
            {
                g.Indent(); if (r.error != null) g.Text(r.error); if (g.Button(r.playing ? "\uf04c##play" : "\uf04b##play")) { r.playing = !r.playing; if (r.playing && r.time >= r.Length) r.time = 0; } g.Tooltip(r.playing ? "Pause" : "Play"); g.SameLine(); float t = (float)r.time, n = g.Slider("Playback Time (s)", t, 0, (float)r.Length, "0.000 s"); if (g.Dragging2("Playback Time (s)")) { r.playing = false; r.time = n; }
                if (g.Button("0.5x")) r.speed = .5f; g.Tooltip("Play back at half speed"); g.SameLine(); if (g.Button("1x")) r.speed = 1; g.Tooltip("Reset speed"); g.SameLine(); if (g.Button("2x")) r.speed = 2; g.Tooltip("Play back at 2x speed"); g.SameLine(); r.speed = g.Drag("Playback Speed", r.speed, .005f, 0, 0, "0.000", 120); r.showSpectators = g.Checkbox("Show Spectators", r.showSpectators); g.SameLine(); r.interpolate = g.Checkbox("Interpolate", r.interpolate); r.hidden = g.Input("Hidden Players", r.hidden); g.Tooltip("Comma separated list of player names to hide. e.g. Player1,Player2,Player3"); g.Unindent();
            }
            g.Pop(); if (shut) { Drop(r); replays.RemoveAt(i--); }
        }
    }
}
