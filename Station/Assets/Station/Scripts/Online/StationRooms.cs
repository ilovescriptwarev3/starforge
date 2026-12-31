using System; using System.Collections.Generic; using System.Text; using UnityEngine; using B = StationNet.Bridge;
/// The stations you can pick in the station browser: the servers somebody started in their dashboard, and how many people are on each now. Photon only tells that to someone who is not in a room, so while a browser is open a second connection asks for it.
public class StationRooms : MonoBehaviour
{
    public class Station { public string name, fleet, map, room; public int players; public float fullUntil; } public static readonly List<Station> All = new List<Station>();
    /// A room is called name|map|id. The id "open" is the one people without a server share; it is not in the list.
    public static string Open(string map) => "|" + map + "|open"; public static string Name(string room) => room.Split('|')[0]; public static string Map(string room) { var p = room.Split('|'); return p.Length == 3 ? p[1] : ""; } public static bool Hosted(string room) => room.Split('|').Length == 3 && !room.EndsWith("|open");
    /// Stations you were kicked from, and until when you may not come back.
    static readonly Dictionary<string, float> shut = new Dictionary<string, float>(); public static void Bar(string room, float seconds) => shut[room] = Time.unscaledTime + seconds; public static bool Barred(string room) => shut.TryGetValue(room, out float t) && Time.unscaledTime < t;
    public static StationRooms I; public static int Version { get; private set; } public static bool Known { get; private set; } public static string Status { get; private set; } = ""; IntPtr net; float until, retry; readonly byte[] buf = new byte[16384]; const int Most = StationNet.Most; public static Station Of(string room) { foreach (var s in All) if (s.room == room) return s; return null; }
    void Awake() => I = this; void OnDestroy() { Close(); if (I == this) I = null; }
    /// A browser is open: keep the list fresh for a while.
    public static void Look() { if (I) I.until = Time.unscaledTime + 6; } public static void Refresh() { if (I) { I.Close(); I.retry = 0; Look(); } }
    void Close() { if (net != IntPtr.Zero) B.on_destroy(net); net = IntPtr.Zero; Known = false; }
    void Update()
    {
        float now = Time.unscaledTime; if (now > until) { if (net != IntPtr.Zero) Close(); return; } if (net == IntPtr.Zero) { if (now < retry) return; retry = now + 5; try { net = B.on_create(B.Z(StationNet.Game), B.Z(StationNet.Version), B.Z(StationNet.Region), 0); } catch (DllNotFoundException) { Say("Online play is not available"); until = 0; return; } if (net == IntPtr.Zero) return; Say("Searching"); B.on_connect(net, B.Z(StationLink.Me + "-l" + UnityEngine.Random.Range(0, 1 << 20)), B.Z("")); }
        B.on_service(net); for (int k = 0; k < 50; k++)
        {
            int z = B.on_poll(net, out int type, out int a, out _, buf, buf.Length); if (z < 0) break; if (type == 1) B.on_browse(net); else if (type == 2 || type == 3 || type == 5) { Say("No connection, trying again"); Close(); retry = now + 5; return; }
            else if (type == 12) Read(Encoding.UTF8.GetString(buf, 0, z));
        }
    }
    static void Say(string s) { if (Status == s) return; Status = s; Version++; }
    public static void Read(string s) { var had = new List<Station>(All); All.Clear(); foreach (var l in s.Split('\n')) { var p = l.Split('\t'); if (StationNet.World != "") { if (!l.StartsWith(StationNet.World)) continue; p[0] = p[0].Substring(StationNet.World.Length); } if (p.Length < 3 || !Hosted(p[0]) || !int.TryParse(p[1], out int n)) continue; var map = Map(p[0]); if (map != "Orion" && map != "Ares" && map != "Ares2" && map != "Shuttle") continue; var x = had.Find(y => y.room == p[0]) ?? new Station { room = p[0], name = StationNet.Clean(Name(p[0]), 30), map = map, fleet = map == "Ares2" ? "Ares 2" : map }; x.players = Mathf.Max(0, n - 1); /* the server itself is one of them */ All.Add(x); } All.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase)); Known = true; Status = ""; Version++; }
    /// "Join any station": where most people are and there is still room.
    public static Station Any(string map) { Station best = null; foreach (var s in All) if (s.map == map && s.players < Most && Time.unscaledTime > s.fullUntil && !Barred(s.room) && (best == null || s.players > best.players)) best = s; return best; }
}
