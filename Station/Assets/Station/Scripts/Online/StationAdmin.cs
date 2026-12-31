using System; using System.Collections.Generic; using System.Security.Cryptography; using System.Text; using UnityEngine;
/// Staff of a station: who may kick, ban and mute from the settings kiosk. The dashboard decides (its Admin role) and does the work; the game only asks. Messages: 14 from the station: are you staff, who is muted for all, what came of the last request; 15 to the station: a request.
public static class StationAdmin
{
    public static bool Yes { get; private set; } public static string Said { get; private set; } = ""; public static int Version { get; private set; } static readonly HashSet<int> muted = new HashSet<int>(); static readonly Dictionary<int, string> ids = new Dictionary<int, string>(); /// The number that stays the same whatever somebody calls themselves; only staff are told.
    public static string IdOf(int player) => ids.TryGetValue(player, out var s) ? "#" + s : ""; static float saidAt;
    /// Can anybody be staff here at all? Only on a station the dashboard runs.
    public static bool Station => StationNet.In && StationNet.I.HostHere;
    public static bool Muted(int player) => muted.Contains(player); public static bool MeMuted => StationNet.In && muted.Contains(StationNet.Me);
    public static void Clear() { Yes = false; Said = ""; muted.Clear(); ids.Clear(); Version++; }
    public static void Heard(string s) { var l = s.Split('\n'); Yes = l[0] == "1"; muted.Clear(); if (l.Length > 1) foreach (var n in l[1].Split(',')) if (int.TryParse(n, out int i)) muted.Add(i); if (l.Length > 2 && l[2] != "") { Said = StationNet.Clean(l[2], 80); saidAt = Time.unscaledTime; } ids.Clear(); if (l.Length > 3) foreach (var p in l[3].Split(',')) { int k = p.IndexOf(':'); if (k > 0 && int.TryParse(p.Substring(0, k), out int i)) ids[i] = StationNet.Clean(p.Substring(k + 1), 8); } Version++; }
    public static void Tick() { if (Said != "" && Time.unscaledTime - saidAt > 8) { Said = ""; Version++; } }
    static void Ask(params string[] what) { for (int i = 0; i < what.Length; i++) what[i] = what[i].Replace('\n', ' '); StationNet.I.ToHost(15, Encoding.UTF8.GetBytes(string.Join("\n", what))); }
    public static void Kick(int who, string why) { if (Yes) Ask("kick", who + "", why); } public static void Ban(int who, int minutes, string why) { if (Yes) Ask("ban", who + "", minutes + "", why); } public static void Mute(int who, bool on) { if (Yes) Ask("mute", who + "", on ? "1" : "0"); }
    /// The PC the dashboard runs on can show that it is the owner's: it knows the key in link.json.
    public static string Proof(string id) { var k = StationLink.Key; if (string.IsNullOrEmpty(k)) return ""; using var h = new HMACSHA256(Encoding.UTF8.GetBytes(k)); return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(id))).Replace("-", "").ToLowerInvariant(); }
}
