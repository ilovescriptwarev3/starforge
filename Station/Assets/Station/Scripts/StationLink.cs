using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Net.Http; using System.Text; using System.Threading.Tasks; using UnityEngine;
/// Talks to the station dashboard the way the game does: says who is here every 15 seconds, asks for the settings every 10, and tells when a match starts or ends. Without a dashboard nothing happens.
public class StationLink : MonoBehaviour
{
    public static StationLink I; [Serializable] class Link { public string url, api_key, deployment_id, station_id; } Link link; HttpClient web; float ask = 2, tell = 3; bool asking, said; public bool Connected { get; private set; } readonly Dictionary<ArenaMatch, bool> running = new Dictionary<ArenaMatch, bool>(); [NonSerialized] public string file;
    /// Who you are to the dashboard; made once.
    public static string Me { get { var id = PlayerPrefs.GetString("station.id", ""); if (id == "") PlayerPrefs.SetString("station.id", id = Guid.NewGuid().ToString("N").Substring(0, 16)); return id; } }
    static string Q(string s) { var b = new StringBuilder("\""); foreach (char c in s ?? "") if (c == '"' || c == '\\') b.Append('\\').Append(c); else if (c < ' ') b.Append(' '); else b.Append(c); return b.Append('"').ToString(); }
    void Awake() => I = this;
    /// The key of the dashboard on this PC, if there is one.
    public static string Key => I && I.Find() ? I.link.api_key : "";
    bool Find()
    {
        if (link != null) return true; try { var f = new[] { file, Path.Combine(Application.dataPath, "..", "dashboard.json"), Path.Combine(Application.dataPath, "..", "..", "Dashboard", "link.json") }.FirstOrDefault(p => !string.IsNullOrEmpty(p) && File.Exists(p)); if (f == null) return false; var l = JsonUtility.FromJson<Link>(File.ReadAllText(f)); if (string.IsNullOrEmpty(l.url) || string.IsNullOrEmpty(l.api_key) || string.IsNullOrEmpty(l.deployment_id)) return false; web = new HttpClient { Timeout = TimeSpan.FromSeconds(6) }; web.DefaultRequestHeaders.Add("x-api-key", l.api_key); link = l; return true; } catch (Exception e) { Debug.Log("Dashboard: " + e.Message); return false; }
    }
    async Task<string> Send(HttpMethod m, string path, string body = null) { using var q = new HttpRequestMessage(m, link.url + path); if (body != null) q.Content = new StringContent(body, Encoding.UTF8, "application/json"); using var r = await web.SendAsync(q).ConfigureAwait(false); return r.IsSuccessStatusCode ? await r.Content.ReadAsStringAsync().ConfigureAwait(false) : null; }
    async void Event(string kind, string data) { if (link == null) return; try { await Send(HttpMethod.Post, $"/deployments/{link.deployment_id}/server_events", "{\"event_type\":" + Q(kind) + ",\"event_data\":" + Q(data) + "}"); } catch { } }
    static readonly HashSet<ArenaMatch.State> idle = new HashSet<ArenaMatch.State> { 0, ArenaMatch.State.WaitingToStart, ArenaMatch.State.BeginPlay, ArenaMatch.State.GameExit };
    void Update()
    {
        float dt = Time.unscaledDeltaTime; if ((ask -= dt) <= 0 && !asking) { ask = 10; Ask(); } if (!Connected) return; if ((tell -= dt) <= 0) { tell = 15; Event("state", State()); }
        if (Time.frameCount % 30 == 0) foreach (var a in FindObjectsByType<ArenaMatch>(FindObjectsSortMode.None)) { bool on = a.Ready && !idle.Contains(a.state); running.TryGetValue(a, out bool was); if (on == was) continue; running[a] = on; Event(on ? "gamemode_started" : "gamemode_stopped", "{\"slot_id\":" + Q(a.Name) + (on ? "" : $",\"scores\":[{a.score[0]},{a.score[1]}]") + "}"); tell = Mathf.Min(tell, .5f); }
    }
    string State()
    {
        var g = StationGame.I; var b = new StringBuilder("{\"players\":["); if (g && !Spectator.Client) b.Append("{\"playerId\":").Append(Q(StationBan.Id)).Append(",\"playerName\":").Append(Q(g.playerName)).Append('}'); if (StationNet.In) foreach (var o in StationNet.Others) { if (b[b.Length - 1] != '[') b.Append(','); b.Append("{\"playerId\":").Append(Q("photon-" + o.id)).Append(",\"playerName\":").Append(Q(o.name)).Append('}'); } b.Append("],\"arenas\":["); int n = 0;
        foreach (var a in FindObjectsByType<ArenaMatch>(FindObjectsSortMode.None)) if (a.Ready) { if (n++ > 0) b.Append(','); b.Append("{\"name\":").Append(Q(a.Name)).Append(",\"state\":").Append(Q(a.state.ToString())).Append($",\"score\":[{a.score[0]},{a.score[1]}],\"clock\":").Append(a.clock.ToString("0.0", CultureInfo.InvariantCulture)).Append('}'); } return b.Append("]}").ToString();
    }
    async void Ask()
    {
        if (!Find()) return; asking = true; string s = null; try { s = await Send(HttpMethod.Get, $"/v1/deployments/{link.deployment_id}/config"); } catch { } if (!this) return; asking = false; bool was = Connected; Connected = s != null; if (!Connected) { said = false; link = null; /* it may have been started again with another key */ return; }
        if (!said) { said = true; tell = .5f; Event("server_launched", "{}"); try { await Send(new HttpMethod("PATCH"), "/deployments/" + link.deployment_id, "{\"ip\":\"127.0.0.1\",\"version\":" + Q(Application.version + (Application.isEditor ? " (Unity)" : "")) + "}"); } catch { } if (!this) return; } Use(Flat(s));
    }
    string lastLevel; void Use(Dictionary<string, string> c)
    {
        if (c.TryGetValue("station_name", out var n) && n != "" && !(StationNet.In && StationRooms.Hosted(StationNet.I.Room))) StationGame.StationName = n; var h = LevelHost.I; if (!h || !h.loader.Ready || !c.TryGetValue("CustomGamemodes.LE_Underground_01", out var l)) return; if (l == lastLevel) return; lastLevel = l; if (LevelEditor.I && LevelEditor.I.On || StationNet.In) return; /* on a shared station the level comes from there */ /* only when another one is picked there: its answer may be older than what was just built here */ if (l != h.Playing) h.Use(l);
    }
    /// A flat list of settings: {"a":"text","b":1,"c":true}.
    public static Dictionary<string, string> Flat(string s)
    {
        var d = new Dictionary<string, string>(); int i = 0; void Skip() { while (i < s.Length && (char.IsWhiteSpace(s[i]) || s[i] == ',' || s[i] == ':' || s[i] == '{')) i++; } string Text() { var b = new StringBuilder(); i++; while (i < s.Length && s[i] != '"') { if (s[i] == '\\' && i + 1 < s.Length) { i++; if (s[i] == 'u' && i + 4 < s.Length) { b.Append((char)int.Parse(s.Substring(i + 1, 4), NumberStyles.HexNumber)); i += 4; } else b.Append(s[i] == 'n' ? '\n' : s[i] == 't' ? '\t' : s[i]); } else b.Append(s[i]); i++; } i++; return b.ToString(); }
        while (true) { Skip(); if (i >= s.Length || s[i] != '"') return d; var k = Text(); Skip(); if (i >= s.Length) return d; if (s[i] == '"') d[k] = Text(); else { int a = i; while (i < s.Length && s[i] != ',' && s[i] != '}') i++; d[k] = s.Substring(a, i - a).Trim(); } }
    }
    void OnApplicationQuit() { if (Connected && link != null) try { Task.Run(() => Send(HttpMethod.Post, $"/deployments/{link.deployment_id}/server_events", "{\"event_type\":\"server_stopped\",\"event_data\":\"{}\"}")).Wait(800); } catch { } }
    void OnDestroy() { if (Application.isEditor) OnApplicationQuit(); web?.Dispose(); }
}
