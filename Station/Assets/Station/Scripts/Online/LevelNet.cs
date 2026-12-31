using System; using System.Collections.Generic; using System.IO; using System.IO.Compression; using System.Linq; using System.Text; using UnityEngine;
/// What is built with the level editor, for everybody on the station, headsets included. On a station the dashboard runs, the dashboard keeps it and only takes changes from staff; anywhere else the players keep it between them, and the newest one counts.
/// Message 16: when it was made, which piece of how many, and the level itself, squeezed.
public static class LevelNet
{
    const int Piece = 3000, Most = 400; public static long Stamp { get; private set; } static long coming; static byte[][] got; public static int Sent { get; private set; } public static int Got { get; private set; } static readonly List<int> want = new List<int>(); static float wantAt; static byte[] ready; static LevelData readyOf; static int readyParts;
    public static bool MayBuild => !StationNet.In || !StationAdmin.Station || StationAdmin.Yes;
    public static byte[] Pack(LevelData d) { var raw = Encoding.UTF8.GetBytes(JsonUtility.ToJson(d)); using var m = new MemoryStream(); using (var z = new GZipStream(m, System.IO.Compression.CompressionLevel.Fastest, true)) z.Write(raw, 0, raw.Length); return m.ToArray(); }
    public static LevelData Unpack(byte[] b) { using var z = new GZipStream(new MemoryStream(b), CompressionMode.Decompress); using var o = new MemoryStream(); var c = new byte[8192]; int n; while ((n = z.Read(c, 0, c.Length)) > 0) { o.Write(c, 0, n); if (o.Length > 30_000_000) throw new InvalidDataException("too big"); } var d = JsonUtility.FromJson<LevelData>(Encoding.UTF8.GetString(o.ToArray())); if (d == null) return null; d.prefabs ??= new List<LevelData.Prefab>(); return d; }
    static void Give(byte[] all, long stamp, int to) { int n = Mathf.Max(1, (all.Length + Piece - 1) / Piece); if (n > Most) { Debug.LogWarning("Level: too big to share"); return; } for (int i = 0; i < n; i++) { int at = i * Piece, len = Mathf.Min(Piece, all.Length - at); using var m = new MemoryStream(); using var w = new BinaryWriter(m); w.Write(stamp); w.Write((ushort)i); w.Write((ushort)n); w.Write(all, at, len); w.Flush(); StationNet.I.Raw(16, m.ToArray(), to); } Sent++; }
    /// The level changed here: tell the others. Returns how long to wait before the next one, so that a big level does not fill the line.
    public static float Share(LevelData d)
    {
        Stamp = Math.Max(Stamp + 1, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()); if (!StationNet.In || !MayBuild) return .4f; var all = Pack(d); Give(all, Stamp, StationAdmin.Station ? StationNet.I.HostId : 0); return .4f + all.Length / Piece * .1f;
    }
    /// Somebody came in: where no dashboard keeps the level, whoever has been here longest shows it to them.
    public static void Came(int who) { if (StationNet.In && !StationAdmin.Station && Stamp != 0 && StationNet.Others.All(o => o.id == who || o.id > StationNet.Me)) { want.Add(who); wantAt = Time.unscaledTime + 2; } }
    public static void Tick() { if (want.Count == 0 || Time.unscaledTime < wantAt) return; var h = LevelHost.I; if (h && h.Now != null && StationNet.In && !StationAdmin.Station) { var all = Pack(h.Now); foreach (int w in want) if (w == 0 || StationNet.Find(w) != null) Give(all, Stamp, w); } want.Clear(); }
    /// A new room: what the last one had stays there. What was built on this PC comes along to places nobody runs.
    public static void Entered(bool hosted) { got = null; coming = 0; want.Clear(); if (hosted) Stamp = 0; else if (Stamp != 0) { want.Add(0); wantAt = Time.unscaledTime + 3; } }
    /// What was on this PC from before.
    public static void Old(long stamp) { if (Stamp == 0 && !(StationNet.In && StationAdmin.Station)) Stamp = stamp; }
    public static void Heard(bool fromHost, BinaryReader r, int size)
    {
        if (StationAdmin.Station != fromHost) return; long s = r.ReadInt64(); int i = r.ReadUInt16(), n = r.ReadUInt16(); if (n == 0 || n > Most || i >= n || s == Stamp || s < Stamp && (!fromHost || LevelEditor.I && LevelEditor.I.On && MayBuild) /* an echo of what you changed again since */ || s < coming && !fromHost) return; if (s != coming || got == null || got.Length != n) { coming = s; got = new byte[n][]; } got[i] = r.ReadBytes(size - 12); if (got.Any(b => b == null)) return;
        var all = new byte[got.Sum(b => b.Length)]; int at = 0; foreach (var b in got) { Buffer.BlockCopy(b, 0, all, at, b.Length); at += b.Length; } got = null; LevelData d; try { d = Unpack(all); } catch (Exception e) when (e is InvalidDataException || e is ArgumentException) { Debug.LogWarning("Level: could not be read, " + e.Message); return; } if (d == null) return; Stamp = s; coming = 0; Got++; if (LevelHost.I) LevelHost.I.Take(d);
    }
}
