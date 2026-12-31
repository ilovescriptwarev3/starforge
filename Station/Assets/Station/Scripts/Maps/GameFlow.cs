using System; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; using UnityEngine; using UnityEngine.SceneManagement; using UnityEngine.UI; using UnityEngine.XR;
/// Runs the game like the original: startup screen, the shuttle, and from there to a station. Also the fade to black between maps.
[DefaultExecutionOrder(-120)] public class GameFlow : MonoBehaviour
{
    [Serializable] public class Map { public string name, title, scene; public DriftRingGravity gravity; public Transform start; public Material sky; public Texture reflection; public StationLoader.LightBox[] light; public Color sun, up, side, down; public float sunPower; public Quaternion sunTurn; }
    public enum First { GameStartup, Shuttle, Orion, Ares, Ares2 } [Tooltip("What pressing Play starts with. GameStartup is what the game does; pick a map to go straight there.")] public First begin = First.GameStartup;
    public Map[] maps; public StationLoader loader; public DriftPlayer player; public Light sunLight; public Shader fadeShader; [Tooltip("The build this kit was made from")] public int build = 68365;
    public static GameFlow I; public string At { get; private set; } = "Orion"; public bool Busy { get; private set; } public float Black { get; private set; } public string Typed => text ? text.text : ""; public string Title => Find(At)?.title ?? At; public readonly List<string> Steps = new List<string>();
    Camera cam; Material fade; Text text; GameObject screen; bool looking; float to; StationSounds.Playing hum; Map Find(string n) => maps.FirstOrDefault(m => m.name == n);
    void Awake()
    {
        I = this; cam = player.head.GetComponent<Camera>();
#if SPECTATOR_CLIENT
        begin = First.GameStartup; Black = to = 1;   // the spectator client starts like the game, and then shows the station browser
#endif
        if (begin != First.Orion) loader.hold = true;
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.name = "Fade"; q.hideFlags = HideFlags.DontSave; q.transform.SetParent(cam.transform, false); q.transform.localPosition = Vector3.forward * .12f; q.transform.localScale = Vector3.one * 2; fade = new Material(fadeShader); var r = q.GetComponent<Renderer>(); r.sharedMaterial = fade; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; fadeQuad = r;
    }
    /// Light at once: a spectator has eyes of their own, and the dark sits in front of the player's.
    public void Lift() { to = Black = 0; if (fadeQuad) fadeQuad.enabled = false; }
    Renderer fadeQuad; void Note(string s) { Steps.Add($"{Time.time:F2} {s}"); Debug.Log("FLOW " + s); }
    IEnumerator Start()
    {
        if (begin == First.Orion) { At = "Orion"; yield break; } Busy = true; Black = to = 1; yield return loader.Unload(); foreach (var m in maps) for (int i = SceneManager.sceneCount - 1; i >= 0; i--) { var s = SceneManager.GetSceneAt(i); if (m.scene != "" && s.path == m.scene && s.isLoaded) yield return SceneManager.UnloadSceneAsync(s); }
        StationDistrict.ForgetAll(); At = ""; if (begin == First.GameStartup) yield return Startup(); Busy = false; if (Spectator.Client) { Browse(); yield break; } Go(begin == First.GameStartup ? "Shuttle" : begin.ToString());
    }
    void Update()
    {
        // half a second each way, and never more than a twentieth of a second per frame, as in the game
        Black = Mathf.MoveTowards(Black, to, Mathf.Min(Time.deltaTime, .05f) * 2); fade.SetFloat("_Black", Black); fadeQuad.enabled = Black > 0;
        if (looking) { var d = InputDevices.GetDeviceAtXRNode(XRNode.Head); if (d.isValid && d.TryGetFeatureValue(CommonUsages.centerEyePosition, out var p) && d.TryGetFeatureValue(CommonUsages.centerEyeRotation, out var r)) { cam.transform.localPosition = p; cam.transform.localRotation = r; } }
    }
    // ---- startup: BP_EntryPawn. The lines, the letter speed and the waits are the game's; the sign-in itself is skipped, since its servers are not used.
    IEnumerator Startup()
    {
        var m = Find("Entry"); yield return SceneManager.LoadSceneAsync(m.scene, LoadSceneMode.Additive); At = "Entry"; Look(m); player.enabled = false; player.transform.SetPositionAndRotation(Vector3.zero, m.start.rotation); cam.transform.localPosition = Vector3.up * 1.6f; cam.transform.localRotation = Quaternion.identity; looking = true; Screen_(); Black = to = 0; Note("entry"); StartCoroutine(StationBan.Ask());
        var lines = new Queue<string>(); float t = 0, wait = -1; string now = ""; float letters = 0; lines.Enqueue("Begin A2 Startup Sequence..."); Note("Begin A2 Startup Sequence..."); int step = 0;
        while (true)
        {
            t += Time.deltaTime; if (step == 0 && t > .67f) { step = 1; lines.Enqueue("Device Authentication successful. Beginning Systems Authorization...."); } if (step == 1 && t > .97f) { step = 2; lines.Enqueue("Systems Authorization successful. Begin control link..."); wait = 3; }
            // the first letter after half a second, then one letter a frame at the headset's 72 a second
            if (t > .5f) for (letters += Time.deltaTime * 72; letters >= 1; letters--) { if (now == "" && lines.Count > 0) now = lines.Dequeue(); if (now == "") { letters = 0; break; } text.text += now[0]; now = now.Substring(1); if (now == "") text.text += "\n"; }
            if (wait > 0 && (wait -= Time.deltaTime) <= 0) break; yield return null;
        }
        while (!StationBan.Done) yield return null; if (StationBan.Banned) { text.text = ""; yield return Type(StationBan.Lines); yield return Barred(); }
        yield return NamePad.Ask(cam, player.transform); Note("control link");
    }
    GameObject browser; public KioskScreen Browser { get; private set; }
    /// BP_EntryPawn with "IsSpectatorOnly": the station browser kiosk at twelve times its size, 8.5 m ahead, and nothing else. (The game has its friends list beside it; here the browser stands in the middle.)
    void Browse()
    {
        if (screen) Destroy(screen); browser = new GameObject("Station browser"); var t = browser.transform; t.SetPositionAndRotation(cam.transform.position + cam.transform.forward * 8.47f - cam.transform.up * .11f - cam.transform.right * 1.4f /* the whole kiosk in view */, cam.transform.rotation); var e = SceneManager.GetSceneByPath(Find("Entry").scene); if (e.isLoaded) foreach (var o in e.GetRootGameObjects()) foreach (var q in o.GetComponentsInChildren<Renderer>()) q.enabled = false; /* nothing but the browser */ t.localScale = Vector3.one * 12;
        var k = Resources.Load<GameObject>("SpectatorKiosk"); if (k) Instantiate(k, t, false); Browser = KioskScreen.Make(t, "WBP_StationBrowser", 800, 380, .0012f, 1000); Browser.far = true; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; Note("station browser");
    }
    /// Sent away by whoever runs the station: back on the starting screen, where the reason is typed out, and from there to the shuttle.
    public void Away(params string[] say) => StartCoroutine(Out(say)); bool barred; public void Banned() { if (!barred) StartCoroutine(Out(StationBan.Lines, true)); }
    IEnumerator Type(string[] say) { float letters = 0; foreach (var line in say) { if (string.IsNullOrEmpty(line)) continue; for (int i = 0; i < line.Length;) { for (letters += Time.deltaTime * 72; letters >= 1 && i < line.Length; letters--) text.text += line[i++]; yield return null; } text.text += "\n"; yield return new WaitForSeconds(.4f); } }
    /// Nothing loads as long as you are banned. The dashboard is asked again every minute, so taking a ban back works at once.
    IEnumerator Barred() { barred = true; Note("banned"); while (StationBan.Banned) { float t = 0; while (t < (StationNet.World != "" ? 4 : 60) && StationBan.Banned) { t += Time.unscaledDeltaTime; yield return null; } if (StationBan.Banned) yield return StationBan.Ask(); } barred = false; Note("ban over"); }
    IEnumerator Out(string[] say, bool ban = false)
    {
        if (ban) barred = true; while (Busy) yield return null; Busy = true; Note("sent away"); to = 1; while (Black < 1) yield return null; var game = StationGame.I; if (game) { game.arena = null; game.team = -1; game.noBoost = false; game.reserved = null; } hum?.Stop(); hum = null; if (QuestBeacon.Now) QuestBeacon.Now.Stop(false);
        player.enabled = false; var old = Find(At); if (At == "Orion") yield return loader.Unload(); else if (old != null) { var s = SceneManager.GetSceneByPath(old.scene); if (s.isLoaded) yield return SceneManager.UnloadSceneAsync(s); } StationDistrict.ForgetAll(); yield return Resources.UnloadUnusedAssets();
        var m = Find("Entry"); yield return SceneManager.LoadSceneAsync(m.scene, LoadSceneMode.Additive); At = "Entry"; Look(m); player.transform.SetPositionAndRotation(Vector3.zero, m.start.rotation); cam.transform.localPosition = Vector3.up * 1.6f; cam.transform.localRotation = Quaternion.identity; looking = true; Screen_(); to = 0; yield return new WaitForSeconds(1);
        yield return Type(say); if (ban) yield return Barred();
        if (say.Length > 0 && !ban) yield return new WaitForSeconds(8); Busy = false; if (Spectator.Client) Browse(); else Go("Shuttle");
    }
    void Screen_()
    {
        // EntryWidget: 1300 x 1200, 11.8 m ahead, one pixel to the centimetre
        screen = new GameObject("Entry screen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)) { hideFlags = HideFlags.DontSave }; var c = screen.GetComponent<Canvas>(); c.renderMode = RenderMode.WorldSpace; screen.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 2; var r = (RectTransform)screen.transform; r.sizeDelta = new Vector2(1300, 1200); r.SetPositionAndRotation(new Vector3(-11.8f, 0, 0), Quaternion.LookRotation(Vector3.left, Vector3.up)); r.localScale = Vector3.one * .01f;
        var blue = new Color(0, .384314f, .819608f).gamma; Text Add(string n, float y, float h) { var g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(r, false); var q = (RectTransform)g.transform; q.anchorMin = q.anchorMax = q.pivot = new Vector2(0, 1); q.anchoredPosition = new Vector2(0, -y); q.sizeDelta = new Vector2(1300, h); var x = g.AddComponent<Text>(); x.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); x.fontSize = 32; x.color = blue; x.verticalOverflow = VerticalWrapMode.Overflow; return x; }
        Add("Version", 0, 42).text = "NetCL: " + build; text = Add("Lines", 912, 280);
    }
    // ---- going from map to map
    public void Go(string map, string place = null, bool again = false) { if (Busy || map == At && place == null && !again) return; StartCoroutine(Travel(map, place)); }
    /// Beside the starting point rather than on it, so that two people who arrive together do not stand inside each other: somewhere within a metre and a half with free room round the body and the same floor.
    Vector3 Spot(Transform start)
    {
        if (!StationNet.I || Spectator.Client) return start.position; var up = start.up; var chest = start.position + up * 1.2f; float floor = player.FloorBelow(chest, -up, 4); // the movement's own walls and floors
        for (int i = 0; i < 40; i++) { float a = UnityEngine.Random.value * Mathf.PI * 2, r = UnityEngine.Random.Range(.6f, 1.5f); var to = start.right * Mathf.Cos(a) + start.forward * Mathf.Sin(a); var p = start.position + to * r; if (player.FloorBelow(chest, to, r + .4f) < r + .35f || player.NearSurface(p + up * 1, .35f) || player.NearSurface(p + up * 1.6f, .3f) || Mathf.Abs(player.FloorBelow(p + up * 1.2f, -up, 4) - floor) > .1f) continue; bool free = true; foreach (var o in StationNet.Others) if ((o.now.eye - (p + up * 1.6f)).sqrMagnitude < 1) free = false; if (free) { Note($"beside the start, {r:0.0} m, try {i + 1}"); return p; } }
        Note("no room beside the start");
        return start.position;
    }
    IEnumerator Travel(string map, string place)
    {
        Busy = true; var m = Find(map); if (m == null) { Busy = false; yield break; } Note("to " + map); to = 1; while (Black < 1) yield return null; var game = StationGame.I; if (game) { game.arena = null; game.team = -1; game.noBoost = false; game.reserved = null; } hum?.Stop(); hum = null; if (QuestBeacon.Now) QuestBeacon.Now.Stop(false);
        player.enabled = false; looking = false; if (screen) Destroy(screen); if (browser) Destroy(browser); var old = Find(At); if (At == "Orion") yield return loader.Unload(); else if (old != null) { var s = SceneManager.GetSceneByPath(old.scene); if (s.isLoaded) yield return SceneManager.UnloadSceneAsync(s); }
        StationDistrict.ForgetAll(); yield return Resources.UnloadUnusedAssets(); At = map; Look(m); player.ringGravity = m.gravity; player.transform.SetPositionAndRotation(m.start.position, m.start.rotation); player.head.localPosition = Vector3.up * 1.6f; player.head.localRotation = Quaternion.identity;
        if (map == "Orion") yield return loader.Load(m.start.position);
        else { yield return SceneManager.LoadSceneAsync(m.scene, LoadSceneMode.Additive); var parts = StationLoader.Gather(); var kinds = DriftPlayer.Kinds; var job = Task.Run(() => DriftPlayer.BuildFrom(parts, kinds)); while (!job.IsCompleted) yield return null; if (job.IsFaulted) Debug.LogException(job.Exception); else player.SetWorld(job.Result); DriftPlayer.ForgetMeshes(); }
        player.enabled = true; yield return null; player.MoveTo(Spot(m.start), m.start.rotation); if (map == "Orion" && place != null) game.Travel(place); yield return null; yield return null; to = 0; Note("arrived " + map); Busy = false; StartCoroutine(Welcome(map)); while (Black > 0) yield return null; Note("faded in " + map);
    }
    IEnumerator Welcome(string map)
    {
        if (map != "Shuttle") yield break; hum = StationSounds.Play("Play_Amb_SpawnShuttle", player.Eye, true); yield return new WaitForSeconds(1.5f); if (At == map && !Busy && PlayerPrefs.GetInt("station.gaia", 1) == 1) { StationSounds.Play("Play_GAIA_WelcomeBack", player.Eye); Note("GAIA welcome"); }
    }
    void Look(Map m)
    {
        StationLoader.Light(m.light);
        cam.clearFlags = m.sky ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.farClipPlane = m.name == "Orion" ? 1500 : 45000; /* the other stations and ships hang kilometres away */ RenderSettings.skybox = m.sky; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.ambientSkyColor = m.up; RenderSettings.ambientEquatorColor = m.side; RenderSettings.ambientGroundColor = m.down; RenderSettings.customReflectionTexture = m.reflection; if (sunLight) { sunLight.color = m.sun; sunLight.intensity = m.sunPower; sunLight.transform.rotation = m.sunTurn; }
    }
}
