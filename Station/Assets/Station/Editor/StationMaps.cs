using System; using System.Collections.Generic; using System.Linq; using UnityEditor; using UnityEngine; using UnityEngine.SceneManagement;
/// The game's other maps: the startup screen, the shuttle and the two Ares stations. Their scenes are made by StationBuilder; this adds what is special to them.
public static class StationMaps
{
    public static readonly string[] Names = { "Entry", "Shuttle", "Ares", "Ares2" }; static readonly Dictionary<string, string> title = new Dictionary<string, string> { ["Entry"] = "", ["Shuttle"] = "Shuttle", ["Ares"] = "Ares", ["Ares2"] = "Ares 2" }, light = new Dictionary<string, string> { ["Entry"] = "", ["Shuttle"] = "March 26", ["Ares"] = "Spring 26", ["Ares2"] = "Spring 26" };
    static StationGameplay.MMap Data(string g) => StationGameplay.F.maps.FirstOrDefault(m => m.name == g);
    public static void Add(string group, Transform root, Dictionary<string, GameObject> by)
    {
        if (!Names.Contains(group)) return; var m = Data(group); var box = root.Find("Made by the builder"); if (!box) { box = new GameObject("Made by the builder").transform; box.SetParent(root, false); }
        if (group == "Shuttle")
        {
            var b = by["PlayerStart_Hangar|BP_Battery_C_1|SM_Battery"].AddComponent<ShuttleBattery>(); b.socket = by["PlayerStart_Hangar|BP_Socket_C_1|SM_Socket"].transform; b.mouth = new Vector3(-.2333f, 0, 0); b.GetComponent<StationPiece>().solid = false; var part = by["PlayerStart_Hangar|BP_Openable_Door_Bulkhead_01_C_2|SM_Door_Top"]; b.door = part.GetComponentInParent<StationDoor>(); Debug.Log($"KITM shuttle battery, door {b.door}");
        }
        if (m != null && m.nodes != null && m.nodes.Length > 0)
        {
            var t = new GameObject("Tow robots").AddComponent<TowNet>(); t.transform.SetParent(box, false); t.nodes = m.nodes.Select(n => new TowNet.Node { at = StationGameplay.V(n.p), to = n.to }).ToArray(); t.calls = m.tow.Where(c => by.ContainsKey(c.id)).Select(c => new TowNet.Call { button = by[c.id].transform, to = c.to }).ToArray(); var bot = by.First(k => k.Key.StartsWith("TowBot|")).Value; t.mesh = bot.GetComponent<MeshFilter>().sharedMesh; t.materials = bot.GetComponent<Renderer>().sharedMaterials; Debug.Log($"KITM {group}: nodes {t.nodes.Length}, call buttons {t.calls.Length}");
        }
    }
    /// In the main scene: the maps with their gravity, starts and light, and the flow between them.
    public static void Main(StationLoader lo, DriftPlayer pl, DriftRingGravity ring, PStart[] starts, Dictionary<string, Bounds> bounds, Action soften)
    {
        var f = new GameObject("Game flow").AddComponent<GameFlow>(); f.loader = lo; f.player = pl; f.fadeShader = Shader.Find("Station/Fade"); var holder = new GameObject("Maps").transform; var list = new List<GameFlow.Map>();
        GameFlow.Map Look(string name) { var s = RenderSettings.sun; return new GameFlow.Map { name = name, scene = "", sky = RenderSettings.skybox, reflection = RenderSettings.customReflectionTexture, sun = s.color, sunPower = s.intensity, sunTurn = s.transform.rotation, up = RenderSettings.ambientSkyColor, side = RenderSettings.ambientEquatorColor, down = RenderSettings.ambientGroundColor }; }
        foreach (var n in Names)
        {
            if (light[n] != "") { OrionLighting.Apply(light[n]); soften(); } var m = Look(n); if (light[n] == "") { m.sky = null; m.up = m.side = m.down = Color.black; m.sunPower = 0; }
            m.title = title[n]; m.scene = "Assets/Station/Scenes/" + n + ".unity"; var g = new GameObject(n + " gravity").AddComponent<MapGravity>(); g.transform.SetParent(holder, false); g.bounds = bounds[n]; var d = Data(n); if (d != null) { g.boxes = d.boxes.Select(b => new MapGravity.Box { centre = StationGameplay.V(b.pos), half = StationGameplay.V(b.half), turn = StationGameplay.Q(b.rot), strength = b.strength }).ToArray(); g.rings = d.rings.Select(r => new MapGravity.Ring { z = r.z, half = r.half, sides = r.sides, radius = r.radius, inner = r.inner }).ToArray(); } m.gravity = g;
            var st = new GameObject(n + " start").transform; st.SetParent(holder, false); var p = starts.FirstOrDefault(x => x.name == "MAP_" + n); if (p != null) { var at = StationGameplay.V(p.pos); var up = g.Up(at + Vector3.up * .5f, out float pull); if (pull <= 0) up = Vector3.up; st.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.ProjectOnPlane(StationGameplay.V(p.fwd), up), up)); } else st.rotation = Quaternion.LookRotation(Vector3.left); m.start = st; list.Add(m);
        }
        OrionLighting.Apply("Summer 26"); soften(); var o = Look("Orion"); o.title = "Orion"; o.gravity = ring; o.start = lo.starts.First(t => t.name == lo.startAt.ToString()); list.Add(o); f.maps = list.ToArray(); f.sunLight = RenderSettings.sun; Debug.Log("KITM maps " + string.Join(", ", list.Select(m => $"{m.name} sky {(m.sky ? m.sky.name : "none")} start {m.start.position}")));
    }
    [MenuItem("Station/Open the shuttle for editing")] static void S() => Open("Shuttle"); [MenuItem("Station/Open the Ares for editing")] static void A() => Open("Ares"); [MenuItem("Station/Open the second Ares for editing")] static void B() => Open("Ares2");
    static void Open(string n) { if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Station/Station.unity"); UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Station/Scenes/" + n + ".unity", UnityEditor.SceneManagement.OpenSceneMode.Additive); foreach (var d in UnityEngine.Object.FindAnyObjectByType<StationLoader>().districts) if (d.far) d.far.SetActive(false); }
}
