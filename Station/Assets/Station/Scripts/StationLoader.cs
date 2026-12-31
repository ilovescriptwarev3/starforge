using System; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; using UnityEngine; using UnityEngine.SceneManagement;

/// Shows the full-quality version of districts near you and the game's cheap far-away copy of the rest.
[DefaultExecutionOrder(-100)] public class StationLoader : MonoBehaviour
{
    [Serializable] public class District { public string name, scene; public Bounds bounds; public GameObject far; public bool alwaysLoaded; [NonSerialized] public bool loaded, busy; }
    public enum Start_ { TackleBall, Club, Parkour, Central, Scraprun, ZDrift, Transit }
    [Tooltip("Where you begin.")] public Start_ startAt = Start_.TackleBall;
    [Tooltip("Load every district at once. Fine on a PC; turn off for a Quest.")] public bool loadEverything = true;
    [Tooltip("Metres from a district at which it switches to full quality.")] public float loadDistance = 60, unloadDistance = 110;
    [Tooltip("Brightness of the game's baked light.")] [Range(.2f, 5)] public float bakedBrightness = 1;
    public DriftPlayer player; public Transform[] starts; public District[] districts;
    /// Waits: the game is still in another map (GameFlow).
    [NonSerialized] public bool hold;
    bool dirty, gone; Task<DriftSim> build; List<MovingSolids.Solid> movers; int[][] nodes; public bool Ready { get; private set; }

    void Awake()
    {
        Shader.SetGlobalFloat("_StationExposureBias", bakedBrightness - 1); var s = starts.FirstOrDefault(t => t.name == startAt.ToString()); if (s) player.transform.SetPositionAndRotation(s.position, s.rotation);
        player.externalWorld = true; player.enabled = false;
        for (int i = 0; i < SceneManager.sceneCount; i++) { var d = districts.FirstOrDefault(x => x.scene == SceneManager.GetSceneAt(i).path); if (d != null) d.loaded = true; }
    }
    /// The game's own light for things without baked light, as a box of cells.
    [System.Serializable] public class LightBox { public Texture3D map, average, direction; public Vector3 low, size, cells; public int rows; }
    [Header("The game's light for things without baked light: the close box, then the wide one")] public LightBox[] light = new LightBox[0];
    public void Light(bool on) => Light(on ? light : null);
    /// Moving things take their light from here: the station's own boxes, or that of the shuttle or the Ares.
    public static void Light(LightBox[] b)
    {
        int n = 0; if (b != null) foreach (var x in b) if (x != null && x.map && x.average && x.direction) { Shader.SetGlobalTexture("_LightM" + n, x.map); Shader.SetGlobalTexture("_LightA" + n, x.average); Shader.SetGlobalTexture("_LightB" + n, x.direction); Shader.SetGlobalVector("_LightLo" + n, x.low); Shader.SetGlobalVector("_LightSize" + n, new Vector4(x.size.x, x.size.y, x.size.z, x.rows)); Shader.SetGlobalVector("_LightCells" + n, x.cells); if (++n == 2) break; }
        Shader.SetGlobalFloat("_StationGrid", n);
    }
    void OnValidate() { Shader.SetGlobalFloat("_StationExposureBias", bakedBrightness - 1); Light(true); }
    IEnumerator Start() { Light(!hold); if (hold) yield break; Refresh(player.transform.position); while (districts.Any(d => d.busy)) yield return null; dirty = true; }
    /// Brings the station in at a place; wait for Ready.
    public IEnumerator Load(Vector3 at) { Ready = false; while (build != null && !build.IsCompleted) yield return null; build = null; hold = false; Light(true); Refresh(at); while (districts.Any(d => d.busy)) yield return null; dirty = true; while (!Ready) yield return null; }
    public IEnumerator Unload() { hold = true; Light(false); Ready = false; while (build != null && !build.IsCompleted) yield return null; build = null; dirty = false; while (districts.Any(d => d.busy)) yield return null; foreach (var d in districts) { if (d.loaded) StartCoroutine(Switch(d, false)); } while (districts.Any(d => d.busy)) yield return null; foreach (var d in districts) if (d.far) d.far.SetActive(false); dirty = false; }
    void Refresh(Vector3 p)
    {
        foreach (var d in districts)
        {
            if (d.busy) continue; float m = Mathf.Sqrt(d.bounds.SqrDistance(p)); if (StationGame.watch is Vector3 eye) { float e = Mathf.Sqrt(d.bounds.SqrDistance(eye)); m = player.Flying ? e : Mathf.Min(m, e); } /* only a player in a headset needs the ground round them kept */ bool want = d.alwaysLoaded || loadEverything || QuestBeacon.Now && QuestBeacon.Now.gameObject.scene.path == d.scene /* a collection quest may lead far from its beacon */ || m < (d.loaded ? unloadDistance : loadDistance);
            if (want != d.loaded) StartCoroutine(Switch(d, want)); if (d.far) { bool far = !d.loaded || StationDetail.Away(d.name); if (d.far.activeSelf != far) d.far.SetActive(far); }
        }
    }
    IEnumerator Switch(District d, bool load)
    {
        d.busy = true; var op = load ? SceneManager.LoadSceneAsync(d.scene, LoadSceneMode.Additive) : SceneManager.UnloadSceneAsync(d.scene); while (op != null && !op.isDone) yield return null;
        d.loaded = load; d.busy = false; gone |= !load; if (d.far) d.far.SetActive(!load); dirty = true;
    }
    /// Something solid was added or taken away: work out again what you can stand on.
    public void Rebuild() { if (Ready) dirty = true; }
    // What is built with the level editor is a small set of its own next to the station's three million triangles: a change there is solid in a moment (DriftSimExtra).
    bool levelDirty; Task<DriftSim> levelBuild; DriftSim level; List<MovingSolids.Solid> levelMovers = new List<MovingSolids.Solid>(); int[][] levelNodes = new int[0][]; int room = 60000, kindsThen; public void RebuildLevel() => levelDirty = true; static bool OfLevel(StationPiece s) => s.id != null && s.id.StartsWith("Level|");
    void LevelSolid()
    {
        if (levelBuild != null && levelBuild.IsCompleted) { if (levelBuild.IsFaulted) Debug.LogException(levelBuild.Exception); else { level?.Dispose(); level = levelBuild.Result; Hang(); } levelBuild = null; }
        if (!levelDirty || levelBuild != null || build != null || dirty || !Ready) return; levelDirty = false; var parts = new List<(Vector3[], int[], Matrix4x4, int)>(); var live = new List<StationPiece>(); foreach (var s in StationPiece.All) { if (!s || !s.solid || !OfLevel(s)) continue; if (s.moves) { live.Add(s); continue; } var f = s.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh) continue; var g = DriftPlayer.MeshData(f.sharedMesh); parts.Add((g.verts, g.tris, f.transform.localToWorldMatrix, Kind(s))); }
        levelMovers = MovingSolids.Gather(live, parts, Kind); var kinds = DriftPlayer.Kinds; if (kinds.Length > kindsThen) { dirty = levelDirty = true; return; } if (parts.Count == 0) { level?.Dispose(); level = null; levelNodes = new int[0][]; Hang(); return; }
        var counts = levelMovers.Select(m => m.tris.Length / 3).ToArray(); levelBuild = Task.Run(() => { var sim = DriftPlayer.BuildFrom(parts, kinds); levelNodes = MovingSolids.Nodes(sim, counts); return sim; });
    }
    void Hang() { var sim = player.Sim; if (sim == null || !sim.HasRoom) return; if (!sim.SetExtra(level)) { room = level.Triangles * 2; dirty = true; return; } MovingSolids.AttachMore(sim, levelMovers, levelNodes, OfLevel); }
    void OnDestroy() { level?.Dispose(); level = null; }
    static int Kind(StationPiece s) => s.climb ? DriftPlayer.SurfaceKind(.7f, true) : s.grip == .7f ? 0 : DriftPlayer.SurfaceKind(s.grip, false);
    public static List<(Vector3[], int[], Matrix4x4, int)> Gather(List<StationPiece> moving = null)
    {
        var parts = new List<(Vector3[], int[], Matrix4x4, int)>();
        foreach (var s in FindObjectsByType<StationPiece>(FindObjectsSortMode.None)) { if (!s.solid || OfLevel(s)) continue; if (s.moves) { moving?.Add(s); if (moving != null) continue; } var f = s.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh) continue; var g = DriftPlayer.MeshData(f.sharedMesh); parts.Add((g.verts, g.tris, f.transform.localToWorldMatrix, Kind(s))); }
        return parts;
    }
    void Update()
    {
        if (hold) return;
        if (Ready) Refresh(player.head.position);
        if (dirty && build == null && !districts.Any(d => d.busy)) { dirty = false; var live = new List<StationPiece>(); var parts = Gather(live); movers = MovingSolids.Gather(live, parts, Kind); DriftPlayer.SurfaceKind(0, false); var kinds = DriftPlayer.Kinds; kindsThen = kinds.Length; int more = room; var counts = movers.Select(m => m.tris.Length / 3).ToArray(); build = Task.Run(() => { var sim = DriftPlayer.BuildFrom(parts, kinds, more); sim.MakeRoom(more); nodes = MovingSolids.Nodes(sim, counts); return sim; }); }
        if (Ready && !Scraprun.I) MovingSolids.Step(player, Time.deltaTime); /* the Scraprun does this itself; without its district the level editor's traps still have to move */ LevelSolid();
        if (build != null && build.IsCompleted) { if (build.IsFaulted) Debug.LogException(build.Exception); else { player.SetWorld(build.Result); MovingSolids.Attach(player.Sim, movers, nodes); Hang(); if (!Ready) { Ready = true; player.enabled = true; Debug.Log($"Station ready: {player.Sim.Triangles} solid triangles"); } } build = null; DriftPlayer.ForgetMeshes(); if (gone) { gone = false; Resources.UnloadUnusedAssets(); } }
    }
}
