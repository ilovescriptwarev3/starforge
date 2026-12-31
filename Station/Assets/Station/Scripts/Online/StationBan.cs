using System; using System.Collections; using System.Security.Cryptography; using System.Text; using UnityEngine; using B = StationNet.Bridge;
/// Bans from the whole game. While the starting screen types its lines, the dashboard of whoever runs the servers is asked in a room of its own ("#gate"). Someone who is banned stays on that screen until the ban is over or taken back.
public static class StationBan
{
    public const string Gate = "#gate"; public static bool Done { get; private set; } = true; static string id;
    /// This headset or PC, as a number that says nothing about it. It stays the same when the game is installed again.
    public static string Id { get { if (id == null) { using var h = SHA256.Create(); id = BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes("starforge " + SystemInfo.deviceUniqueIdentifier + Environment.GetEnvironmentVariable("STARFORGE_ID")))).Replace("-", "").Substring(0, 24).ToLowerInvariant(); } return id; } }
    const string Key = "station.ban"; static long Now_ => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    // until|reason; until 0 is for good. Kept, so that it still counts when the dashboard is off
    static (long until, string reason) Kept { get { var s = PlayerPrefs.GetString(Key + World, ""); int i = s.IndexOf('|'); return i > 0 && long.TryParse(s.Substring(0, i), out long u) ? (u, s.Substring(i + 1)) : (-1, ""); } } static string World => StationNet.World;
    public static bool Banned { get { var (u, _) = Kept; return u == 0 || u > Now_; } }
    public static string[] Lines { get { var (u, why) = Kept; return new[] { "You are banned from Starforge.", why != "" ? "Reason: " + why : "", u == 0 ? "This ban does not end." : "Until: " + DateTimeOffset.FromUnixTimeSeconds(u).LocalDateTime.ToString("d MMMM yyyy, HH:mm", System.Globalization.CultureInfo.InvariantCulture) }; } }
    /// The dashboard's answer: nothing when all is well, otherwise the seconds that are left (0: for good) and the reason.
    public static void Heard(string s) { int i = s.IndexOf('|'); if (i > 0 && long.TryParse(s.Substring(0, i), out long left) && left >= 0) PlayerPrefs.SetString(Key + World, (left == 0 ? 0 : Now_ + left) + "|" + StationNet.Clean(s.Substring(i + 1), 200)); else PlayerPrefs.DeleteKey(Key + World); PlayerPrefs.Save(); }
    public static byte[] Card => Encoding.UTF8.GetBytes(Id + "\n" + StationNet.MyName + "\n" + StationAdmin.Proof(Id));
    public static bool Off => Environment.GetEnvironmentVariable("ORION_NET") == "0" || Application.isBatchMode && Environment.GetEnvironmentVariable("ORION_NET") == null;
    public static IEnumerator Ask()
    {
        if (Off) { Done = true; yield break; } Done = false; IntPtr n = IntPtr.Zero; float t = Time.realtimeSinceStartup; bool answered = false; var buf = new byte[4096];
        try { n = B.on_create(B.Z(StationNet.Game), B.Z(StationNet.Version), B.Z(StationNet.Region), 0); if (n != IntPtr.Zero) B.on_connect(n, B.Z(StationLink.Me + "-g" + UnityEngine.Random.Range(0, 1 << 20)), B.Z("#guest")); } catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException) { n = IntPtr.Zero; }
        while (n != IntPtr.Zero && !answered && Time.realtimeSinceStartup - t < 9)
        {
            B.on_service(n); for (int k = 0; k < 50 && !answered; k++)
            {
                int z = B.on_poll(n, out int type, out int a, out int kind, buf, buf.Length); if (z < 0) break; if (type == 1) B.on_join(n, B.Z(StationNet.World + Gate), 30); else if (type == 2 || type == 3 || type == 5) { t = -100; break; }
                else if (type == 6 && Encoding.UTF8.GetString(buf, 0, z) == "#host") { var c = Card; B.on_send(n, 11, c, c.Length, 1, a); } else if (type == 9 && kind == 12) { Heard(Encoding.UTF8.GetString(buf, 0, z)); answered = true; }
            }
            yield return null;
        }
        if (n != IntPtr.Zero) B.on_destroy(n); Debug.Log($"Ban check: {(answered ? "answered" : "no dashboard")}, {(Banned ? "banned" : "welcome")}"); Done = true;
    }
}
