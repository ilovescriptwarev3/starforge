using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Text; using UnityEngine; using Random = UnityEngine.Random;
/// Playing together, over Photon: who is here, where they are, what they wear and what they say. The balls and matches are in ArenaNet.cs, talking is in StationVoice.cs.
[DefaultExecutionOrder(70)] public class StationNet : MonoBehaviour
{
    public const string Game = "5422abe3-30f2-477b-9768-60d57936e379"; public const string Version = "station-1"; /* never a made-up one: Photon allows only so many for an app */ public static readonly string World = Environment.GetEnvironmentVariable("STARFORGE_WORLD") is { Length: > 0 } w ? w + "|" : ""; /* in front of every room of a test, so that it never meets a real game: a name with four parts is not a station to those */ public const string Region = "us"; /* everyone has to use the same one, or friends would never meet */ public const int Most = 16;
    internal static class Bridge
    {
        const string D = "orionnet"; [DllImport(D)] public static extern IntPtr on_create(byte[] app, byte[] version, byte[] region, int voice); [DllImport(D)] public static extern void on_destroy(IntPtr n); [DllImport(D)] public static extern void on_service(IntPtr n); [DllImport(D)] public static extern void on_connect(IntPtr n, byte[] user, byte[] name); [DllImport(D)] public static extern void on_join(IntPtr n, byte[] room, int most); [DllImport(D)] public static extern void on_leave(IntPtr n); [DllImport(D)] public static extern void on_browse(IntPtr n);
        [DllImport(D)] public static extern int on_ping(IntPtr n); [DllImport(D)] public static extern int on_time(IntPtr n); [DllImport(D)] public static extern int on_send(IntPtr n, int kind, byte[] data, int size, int sure, int to); [DllImport(D)] public static extern int on_poll(IntPtr n, out int type, out int a, out int b, byte[] into, int room);
        [DllImport(D)] public static extern int on_mic_start(IntPtr n, int rate); [DllImport(D)] public static extern void on_mic_stop(IntPtr n); [DllImport(D)] public static extern void on_mic_push(IntPtr n, float[] s, int count); [DllImport(D)] public static extern void on_mic_open(IntPtr n, int on); [DllImport(D)] public static extern int on_mic_talking(IntPtr n); [DllImport(D)] public static extern int on_hear(IntPtr n, int who, float[] into, int count);
        public static byte[] Z(string s) => Encoding.UTF8.GetBytes((s ?? "") + "\0");
    }
    /// How someone stands at one moment, everything measured from their eyes.
    public struct Pose { public int time; public byte flags, leftPose, rightPose; public sbyte team; public int place; public Vector3 eye, speed, left, right; public Quaternion turn, head, leftTurn, rightTurn; public float floor, lg, lt, rg, rt; public bool Has(int f) => (flags & f) != 0; }
    public const int Flying = 1, Left = 2, Right = 4, ThrustL = 8, ThrustR = 16, Watching = 32;
    public class Other { public int id, holds; public string name = ""; public string key = ""; public DrifterBody body; public GameObject bot; public TextMesh tag; public readonly List<Pose> past = new List<Pose>(); public Pose now; public bool here, dressed; public float heard; public Color32[] skin; public int pattern, eyes, badge; public Vector2 number; public StationVoice.Ear ear; }
    public static StationNet I; public static bool In => I && I.step == Step.In; public static int Me => I ? I.me : 0; public static readonly List<Other> Others = new List<Other>(); /// Where the other players' heads are: doors open for them too.
    public static readonly List<Vector3> Heads = new List<Vector3>(); public string Room { get; private set; } = ""; public string Error { get; private set; } = ""; public enum Step { Off, Connecting, Ready, Entering, In, Leaving } public Step step { get; private set; } [NonSerialized] public string forceRoom;
    IntPtr net; int me; float retry, waitFor = 4, nextPose, nextWho, nextTags; readonly byte[] buf = new byte[4096]; readonly MemoryStream ms = new MemoryStream(1024); BinaryWriter w; string sentWho = ""; int host; string target = "", settled = "", lastMap = "", dock = ""; float decideBy, enteredAt; StationVoice voice;
    static StationGame G => StationGame.I; public int HostId => host; public bool HostHere => host > 0;
    /// To the dashboard that runs this station.
    public void ToHost(int kind, byte[] data) { if (step == Step.In && host > 0) Bridge.on_send(net, kind, data, data.Length, 1, host); } public void Raw(int kind, byte[] data, int to) { if (step == Step.In && (to != 0 || Others.Count > 0)) Bridge.on_send(net, kind, data, data.Length, 1, to); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (I || Environment.GetEnvironmentVariable("ORION_NET") == "0" || Application.isBatchMode && Environment.GetEnvironmentVariable("ORION_NET") == null || !FindAnyObjectByType<StationGame>()) return; var o = new GameObject("Online"); DontDestroyOnLoad(o); I = o.AddComponent<StationNet>(); }
    void Awake() { w = new BinaryWriter(ms); Others.Clear(); Heads.Clear(); Application.runInBackground = true; voice = gameObject.AddComponent<StationVoice>(); gameObject.AddComponent<StationRooms>(); gameObject.AddComponent<PlayerGrab>(); if (G) G.playerName = MyName; }
    /// The name others see: name.txt beside the game if there is one, otherwise a Drifter with a number of its own.
    public static string MyName
    {
        get
        {
            var own = Clean(PlayerPrefs.GetString(NamePad.Chosen, ""), NamePad.Most); if (own != "") return own; // picked on the starting screen
            try { var f = Path.Combine(Application.isMobilePlatform ? Application.persistentDataPath : Path.Combine(Application.dataPath, ".."), "name.txt"); if (File.Exists(f)) { var s = Clean(File.ReadAllText(f)); if (s != "") { PlayerPrefs.SetString("station.name", s); return s; } } } catch (IOException) { }
            var meta = Clean(PlayerPrefs.GetString("station.metaname", "")); if (meta != "") return meta;
            var n = PlayerPrefs.GetString("station.name", ""); if (n == "") PlayerPrefs.SetString("station.name", n = "Drifter" + Random.Range(1000, 10000)); return n;
        }
    }
    public static string Clean(string s, int most = 20) { var b = new StringBuilder(); foreach (char c in (s ?? "").Trim()) if (c >= ' ' && c != '<' && c != '>' && b.Length < most) b.Append(c); return b.ToString().Trim(); }
    /// The same number on every machine for something that stands in the same place.
    public static int IdOf(Vector3 p) { unchecked { int h = 17; h = h * 31 + Mathf.RoundToInt(p.x * 2); h = h * 31 + Mathf.RoundToInt(p.y * 2); h = h * 31 + Mathf.RoundToInt(p.z * 2); return h == 0 || h == 1 ? 2 : h; } }
    public static int Time_ => I && I.net != IntPtr.Zero ? Bridge.on_time(I.net) : 0; public int Ping => net != IntPtr.Zero && step == Step.In ? Bridge.on_ping(net) : 0;
    public static Other Find(int id) { foreach (var o in Others) if (o.id == id) return o; return null; }
    /// How many people, you included, are in this arena on this team.
    public static int Count(int place, int team) { int n = MyPlace == place && G && G.team == team && !Spectator.Client ? 1 : 0; if (In) foreach (var o in Others) if (o.here && !o.now.Has(Watching) && o.now.place == place && o.now.team == team) n++; return n; }
    public static bool Here(int id, int place) { if (id == Me) return MyPlace == place && !Spectator.Client; var o = Find(id); return o != null && o.here && !o.now.Has(Watching) && o.now.place == place; }
    /// Are you the one who looks after this place when nobody does? The one who has been in the room longest.
    public static bool First(int place) { if (MyPlace != place || Spectator.Client) return false; foreach (var o in Others) if (o.id < Me && Here(o.id, place)) return false; return true; }
    /// Is anybody else near enough to care?
    public static bool Seen(Vector3 at, float far) { foreach (var o in Others) if (o.here && (o.now.eye - at).sqrMagnitude < far * far) return true; return false; }
    public static int MyPlace; void Where() { MyPlace = 0; if (!G) return; if (G.arena) { MyPlace = G.arena.Id; return; } if (Scraprun.I && Scraprun.I.Inside) { MyPlace = 1; return; } foreach (var c in Volleyball.All) if ((c.transform.position - G.Now).sqrMagnitude < 14 * 14) { MyPlace = c.Id; return; } }

    // ---- the connection
    string Wanted { get { if (forceRoom != null) return forceRoom; var f = GameFlow.I; if (!G) return ""; if (f && f.Busy) return ""; var map = f ? f.At : "Orion"; if (map != lastMap) { lastMap = map; settled = ""; decideBy = Time.unscaledTime + 15; } if (map == "Shuttle") return Dock(); if (map != "Orion" && map != "Ares" && map != "Ares2") return "";
            if (StationRooms.Map(target) == map) return target; if (settled == map) return StationRooms.Open(map);
            // nobody picked a station: the running server with the most people, or, when there is none, the place everyone without a server shares
            StationRooms.Look(); if (StationRooms.Known || Time.unscaledTime > decideBy) { var s = StationRooms.Any(map); if (s == null) settled = map; else target = s.room; } return StationRooms.Map(target) == map ? target : settled == map ? StationRooms.Open(map) : ""; } }
    /// The shuttle is your own, unless somebody runs a shuttle as a server: then you are on that one together.
    string Dock() { if (dock != "") return dock; if (settled == "Shuttle") return ""; StationRooms.Look(); if (StationRooms.Known || Time.unscaledTime > decideBy) { var s = StationRooms.Any("Shuttle"); if (s == null) settled = "Shuttle"; else dock = s.room; } return dock; }
    /// Someone at the dashboard sent you away.
    void Kicked(string why) { var said = "You were kicked from " + StationRooms.Name(Room); StationRooms.Bar(Room, 300); Notice = said + (why != "" ? ": " + why : ""); Debug.Log("Online: " + Notice); target = dock = settled = ""; decideBy = Time.unscaledTime + 15; if (GameFlow.I && forceRoom == null) GameFlow.I.Away(said + ".", why != "" ? "Reason: " + why : ""); else settled = lastMap; }
    /// What the browser should say about the last trip.
    public static string Notice = "";
    /// Picked in the station browser: go there, also when it is another copy of the map you are on.
    public static void Go(StationRooms.Station s)
    {
        if (s == null || !GameFlow.I || GameFlow.I.Busy) return; if (I && I.Room == s.room && In) { Notice = "You are already there"; return; } if (StationRooms.Barred(s.room)) { Notice = "You were kicked from there, try again later"; return; } Notice = ""; if (I) { if (s.map == "Shuttle") { I.dock = s.room; if (GameFlow.I.At == "Shuttle") return; } else I.target = s.room; } GameFlow.I.Go(s.map, null, true);
    }
    /// The server was stopped, or is not there at all: back to the shuttle, as when the game loses its station.
    void Shut(string why) { Notice = why; Debug.Log("Online: " + why); var s = StationRooms.Of(Room); if (s != null) s.fullUntil = Time.unscaledTime + 30; target = dock = settled = ""; decideBy = Time.unscaledTime + 15; if (GameFlow.I && !GameFlow.I.Busy && forceRoom == null) { if (Spectator.Client) GameFlow.I.Away(why + "."); else GameFlow.I.Go("Shuttle"); } else settled = lastMap; }
    void Fail(string why) { if (why != "") { Error = why; Debug.LogWarning("Online: " + why); } Close(); retry = Time.unscaledTime + waitFor; waitFor = Mathf.Min(60, waitFor * 1.6f); }
    void Close() { Empty(); voice.Close(); if (net != IntPtr.Zero) { Bridge.on_destroy(net); net = IntPtr.Zero; } step = Step.Off; me = 0; Room = ""; }
    void Empty() { foreach (var o in Others) Forget(o); Others.Clear(); Heads.Clear(); sentWho = ""; foreach (var a in ArenaMatch.All) a.Owner(0); foreach (var c in Volleyball.All) c.Owner(0); }
    static void Forget(Other o) { if (o.ear) Destroy(o.ear.gameObject); if (o.body) Destroy(o.body.gameObject); if (o.bot) Destroy(o.bot); if (o.tag) Destroy(o.tag.gameObject); }
    void OnDestroy() { if (heardLog) QuestLog.Changed -= Soon; Close(); if (I == this) I = null; } void OnApplicationPause(bool p) { if (!p && step != Step.Off && Application.isMobilePlatform) { waitFor = 1; Fail(""); } }   // a headset that slept has been dropped already
    void Update()
    {
        if (net == IntPtr.Zero) { if (Time.unscaledTime < retry) return; try { net = Bridge.on_create(Bridge.Z(Game), Bridge.Z(Version), Bridge.Z(Region), 0); } catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException) { Error = e.Message; Debug.LogWarning("Online: " + e.Message); enabled = false; return; } if (net == IntPtr.Zero) { Fail("could not start"); return; } step = Step.Connecting; Bridge.on_connect(net, Bridge.Z(StationLink.Me + "-" + Random.Range(0, 1 << 20)), Bridge.Z(MyName)); }
        Where(); Bridge.on_service(net); for (int k = 0; k < 400 && net != IntPtr.Zero; k++) { int z = Bridge.on_poll(net, out int type, out int a, out int b, buf, buf.Length); if (z < 0) break; Take(type, a, b, z); } if (net == IntPtr.Zero) return;
        var want = Wanted; if (step == Step.Ready && want != "") { step = Step.Entering; Room = want; Bridge.on_join(net, Bridge.Z(World + want), StationRooms.Hosted(want) ? Most + 1 : Most); } else if (step == Step.In && want != Room) { step = Step.Leaving; Empty(); voice.Close(); Bridge.on_leave(net); }
        Heads.Clear(); if (step != Step.In) return; Times(); StationAdmin.Tick(); LevelNet.Tick(); float now = Time.unscaledTime; if (host == 0 && StationRooms.Hosted(Room) && now - enteredAt > 12) { Shut(StationRooms.Name(Room) + " is not running any more"); return; } if (now >= nextWho) { nextWho = now + 1; Who(0, false); }
        int n = Others.Count + 1; if (n > 1 && now >= nextPose && Time_ != 0) { /* the clock of the server comes a moment after the room */ bool watching = Spectator.Client || Spectator.I && Spectator.I.On && G.player.Flying; nextPose = now + (watching ? .5f : 1 / Mathf.Clamp(450f / (n * n), 5, 20)); SendPose(watching); }   // Photon wants a room to stay under 500 messages a second
        float dt = Mathf.Clamp(Time.deltaTime, .001f, .1f); foreach (var o in Others) Move(o, dt, n);
    }
    void Take(int type, int a, int b, int size)
    {
        switch (type)
        {
            case 1: waitFor = 4; Error = ""; step = Step.Ready; break; case 2: Fail($"could not connect ({a}) {Encoding.UTF8.GetString(buf, 0, size)}"); break; case 3: if (step != Step.Off) Fail($"lost the connection ({a})"); break;
            case 4: me = a; step = Step.In; host = 0; StationAdmin.Clear(); LevelNet.Entered(StationRooms.Hosted(Room)); enteredAt = Time.unscaledTime; if (StationRooms.Hosted(Room)) StationGame.StationName = Clean(StationRooms.Name(Room), 30).ToUpperInvariant(); Debug.Log($"Online: in {Room} as number {a}"); nextWho = 0; sentWho = ""; voice.Enter(Room, me); break;
            case 5: if (a == 20 && forceRoom == null) { Notice = (StationRooms.Hosted(Room) ? StationRooms.Name(Room) : "That station") + " is full"; var x = StationRooms.Of(Room); if (x != null) x.fullUntil = Time.unscaledTime + 60; if (x == null) { Fail("full"); break; } target = dock = settled = ""; step = Step.Ready; } else Fail($"could not enter {Room} ({a}) {Encoding.UTF8.GetString(buf, 0, size)}"); break;
            case 6: if (Encoding.UTF8.GetString(buf, 0, size) == "#host") { host = a; sentWho = ""; { var card = StationBan.Card; Bridge.on_send(net, 11, card, card.Length, 1, a); } /* the dashboard wants to know the name too */ break; } if (a != me && Find(a) == null) { Others.Add(new Other { id = a, name = Clean(Encoding.UTF8.GetString(buf, 0, size)), heard = Time.unscaledTime }); Who(a, true); nextTimes = Time.unscaledTime + 3; LevelNet.Came(a); } break;
            case 7: { if (a == host) { host = -1; StationAdmin.Clear(); } var o = Find(a); if (o != null) { Forget(o); Others.Remove(o); } foreach (var x in Others) if (x.holds == a) x.holds = 0; foreach (var x in ArenaMatch.All) if (x.owner == a) x.Owner(0); foreach (var x in Volleyball.All) if (x.owner == a) x.Owner(0); break; }
            case 9: if (step == Step.In) try { using var r = new BinaryReader(new MemoryStream(buf, 0, size, false)); if (b == 16) LevelNet.Heard(a == host, r, size); else Got(a, b, r); } catch (Exception e) when (e is EndOfStreamException || e is ArgumentException) { Debug.LogWarning($"Online: a broken message of kind {b} from {a}"); } break;
            case 10: step = Step.Ready; Room = ""; break; case 11: if (size > 0) Debug.LogWarning("Online: " + Encoding.UTF8.GetString(buf, 0, size)); break;
        }
    }
    void Got(int from, int kind, BinaryReader r)
    {
        if (from == host) { if (kind == 14) StationAdmin.Heard(Encoding.UTF8.GetString(r.ReadBytes(2000))); else if (kind == 7) Shut(StationRooms.Name(Room) + " was shut down"); else if (kind == 12) { StationBan.Heard(Encoding.UTF8.GetString(r.ReadBytes(1000))); if (StationBan.Banned) { Notice = "You are banned"; Debug.Log("Online: banned"); target = dock = settled = ""; if (GameFlow.I) GameFlow.I.Banned(); } } else if (kind == 9) Kicked(Clean(Encoding.UTF8.GetString(r.ReadBytes(800)), 200)); return; } var o = Find(from); if (o == null) return; o.heard = Time.unscaledTime;
        switch (kind)
        {
            case 1: ReadPose(o, r); break; case 2: ReadWho(o, r); break;
            case 3: { int id = r.ReadInt32(); foreach (var a in ArenaMatch.All) if (a.Id == id) { a.Read(from, r); break; } break; } case 4: { int id = r.ReadInt32(); foreach (var c in Volleyball.All) if (c.Id == id) { c.Read(from, r); break; } break; }
            case 5: if (Scraprun.I) Scraprun.I.Heard(r); break; case 6: if (Scraprun.I) Scraprun.I.Follow(r); break; case 8: PlayerGrab.I.Heard(o, r); break; case 13: HeartBall.Heard(from, r); break; case 10: { int n = r.ReadByte(); for (int i = 0; i < n; i++) QuestLog.Heard(o.name, Clean(r.ReadString(), 80), r.ReadSingle()); break; }
        }
    }
    /// Sends what write puts down to everybody, or to one person.
    public static void Send(int kind, bool sure, Action<BinaryWriter> write, int to = 0) { if (!In || Others.Count == 0 && !(kind == 2 && I.host > 0)) return; I.ms.SetLength(0); write(I.w); I.w.Flush(); Bridge.on_send(I.net, kind, I.ms.GetBuffer(), (int)I.ms.Length, sure ? 1 : 0, to); }

    // ---- small numbers on the wire
    public static void Put(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); } public static Vector3 Vec(BinaryReader r) { var v = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); return float.IsFinite(v.x + v.y + v.z) ? v : Vector3.zero; }
    static void H(BinaryWriter w, float f) => w.Write(Mathf.FloatToHalf(f)); static float H(BinaryReader r) { float f = Mathf.HalfToFloat(r.ReadUInt16()); return float.IsFinite(f) ? f : 0; }
    public static void Half(BinaryWriter w, Vector3 v) { H(w, v.x); H(w, v.y); H(w, v.z); } public static Vector3 Half(BinaryReader r) => new Vector3(H(r), H(r), H(r));
    public static void Put(BinaryWriter w, Quaternion q) { w.Write((short)(q.x * 32767)); w.Write((short)(q.y * 32767)); w.Write((short)(q.z * 32767)); w.Write((short)(q.w * 32767)); } public static Quaternion Turn(BinaryReader r) { var q = new Quaternion(r.ReadInt16(), r.ReadInt16(), r.ReadInt16(), r.ReadInt16()); return q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w < 1 ? Quaternion.identity : q.normalized; }

    // ---- where everybody is
    void SendPose(bool watching)
    {
        var p = G.player; var b = DrifterBody.I; Pose s = default; s.time = Time_; s.place = MyPlace; s.team = (sbyte)Mathf.Clamp(G.team, -1, 9); s.turn = s.head = s.leftTurn = s.rightTurn = Quaternion.identity;
        if (watching) { s.flags = Watching; s.eye = StationGame.watch ?? p.head.position; var eye = Spectator.I && Spectator.I.Eye ? Spectator.I.Eye.transform : p.head; s.turn = eye.rotation; s.place = 0; }
        else
        {
            if (!b || !b.gameObject.activeInHierarchy) return; s.eye = b.SentEye; s.turn = b.SentTurn; var n = b.Sent; s.speed = p.Flying ? Vector3.zero : p.Velocity; DrifterBody.Read(n.head, out _, out s.head); DrifterBody.Read(n.left, out s.left, out s.leftTurn); DrifterBody.Read(n.right, out s.right, out s.rightTurn); s.leftPose = (byte)n.leftPose; s.rightPose = (byte)n.rightPose; s.floor = Mathf.Min(n.floor, 1000); s.lg = n.leftFingers.X; s.lt = n.leftFingers.Y; s.rg = n.rightFingers.X; s.rt = n.rightFingers.Y;
            s.flags = (byte)((p.Flying ? Flying : 0) | (p.HandTracked(0) ? Left : 0) | (p.HandTracked(1) ? Right : 0) | (p.ThrustingWith(0) ? ThrustL : 0) | (p.ThrustingWith(1) ? ThrustR : 0));
        }
        Send(1, false, w => { w.Write(s.time); w.Write(s.flags); w.Write(s.place); w.Write(s.team); Put(w, s.eye); Put(w, s.turn); if (watching) return; Half(w, s.speed); Put(w, s.head); H(w, s.floor); Half(w, s.left); Put(w, s.leftTurn); w.Write(s.leftPose); Half(w, s.right); Put(w, s.rightTurn); w.Write(s.rightPose); w.Write((byte)(Mathf.Clamp01(s.lg) * 255)); w.Write((byte)(Mathf.Clamp01(s.lt) * 255)); w.Write((byte)(Mathf.Clamp01(s.rg) * 255)); w.Write((byte)(Mathf.Clamp01(s.rt) * 255)); });
    }
    static void ReadPose(Other o, BinaryReader r)
    {
        Pose s = default; s.time = r.ReadInt32(); s.flags = r.ReadByte(); s.place = r.ReadInt32(); s.team = r.ReadSByte(); s.eye = Vec(r); s.turn = Turn(r); s.head = s.leftTurn = s.rightTurn = Quaternion.identity;
        if (!s.Has(Watching)) { s.speed = Half(r); s.head = Turn(r); s.floor = H(r); s.left = Half(r); s.leftTurn = Turn(r); s.leftPose = r.ReadByte(); s.right = Half(r); s.rightTurn = Turn(r); s.rightPose = r.ReadByte(); s.lg = r.ReadByte() / 255f; s.lt = r.ReadByte() / 255f; s.rg = r.ReadByte() / 255f; s.rt = r.ReadByte() / 255f; }
        int late = s.time - Time_; if (Time_ != 0 && Mathf.Abs(late) > 3000) return; /* sent before their clock was right */ if (o.past.Count > 0) { int step = s.time - o.past[o.past.Count - 1].time; if (step < -1500) o.past.Clear(); else if (step <= 0) return; } o.past.Add(s); if (o.past.Count > 30) o.past.RemoveAt(0); if (!o.here) { o.here = true; o.now = s; }
    }
    static Pose Mix(in Pose a, in Pose b, float t) { if (t >= 1 || (a.eye - b.eye).sqrMagnitude > 64) return b; var m = b; m.eye = Vector3.LerpUnclamped(a.eye, b.eye, t); m.turn = Quaternion.Slerp(a.turn, b.turn, t); m.head = Quaternion.Slerp(a.head, b.head, t); m.speed = Vector3.Lerp(a.speed, b.speed, t); m.left = Vector3.Lerp(a.left, b.left, t); m.right = Vector3.Lerp(a.right, b.right, t); m.leftTurn = Quaternion.Slerp(a.leftTurn, b.leftTurn, t); m.rightTurn = Quaternion.Slerp(a.rightTurn, b.rightTurn, t); m.lg = Mathf.Lerp(a.lg, b.lg, t); m.lt = Mathf.Lerp(a.lt, b.lt, t); m.rg = Mathf.Lerp(a.rg, b.rg, t); m.rt = Mathf.Lerp(a.rt, b.rt, t); return m; }
    // They are shown a moment late, between the last two places heard of, so that they move smoothly; when nothing comes they glide on for a little.
    void Move(Other o, float dt, int n)
    {
        if (Time.unscaledTime - o.heard > 8) { o.here = false; Hide(o); return; } if (!o.here || o.past.Count == 0) return; int gap = Mathf.RoundToInt(1000 / Mathf.Clamp(450f / (n * n), 5, 20)), at = Time_ - gap - 60; var l = o.past; while (l.Count > 2 && at - l[1].time >= 0) l.RemoveAt(0);
        var a = l[0]; if (l.Count > 1) { var b = l[1]; int span = Mathf.Max(1, b.time - a.time); o.now = Mix(a, b, Mathf.Clamp01((at - a.time) / (float)span)); if (at - b.time > 0) o.now.eye += b.speed * Mathf.Min(.15f, (at - b.time) * .001f); } else o.now = a;
        var p = o.now; if (o.ear) o.ear.transform.position = p.eye; var cam = StationGame.watch ?? G.player.Eye; bool near = (p.eye - cam).sqrMagnitude < 200 * 200 || Spectator.I && Spectator.I.On; /* a spectator can switch to anybody, however far away */
        if (p.Has(Watching)) { if (o.body) o.body.gameObject.SetActive(false); if (o.tag) o.tag.gameObject.SetActive(false); var s = Spectator.I; if (!s || !s.bot) return; if (!o.bot) { o.bot = new GameObject("Spectator " + o.name, typeof(MeshFilter), typeof(MeshRenderer)); o.bot.GetComponent<MeshFilter>().sharedMesh = s.bot; o.bot.GetComponent<MeshRenderer>().sharedMaterials = s.botMaterials; } o.bot.SetActive(near); o.bot.transform.SetPositionAndRotation(Vector3.Lerp(o.bot.transform.position, p.eye, dt * 6), Quaternion.Slerp(o.bot.transform.rotation, p.turn, dt * 6)); return; }
        if (o.bot) o.bot.SetActive(false); Heads.Add(p.eye); if (!near || !DrifterBody.I) { Hide(o); return; } if (!o.body) { o.body = DrifterBody.I.Guest("Player " + o.name); o.dressed = false; } if (!o.body.gameObject.activeSelf) o.body.gameObject.SetActive(true); if (!o.dressed && o.skin != null) Dress(o); o.body.team = p.place == 1 ? -1 : p.team;
        var v = Quaternion.Inverse(p.turn) * p.speed * 100; o.body.Show(p.eye, p.turn, new DrifterPose.Input { head = DrifterBody.Mat(p.head, Vector3.zero), left = DrifterBody.Mat(p.leftTurn, p.left), right = DrifterBody.Mat(p.rightTurn, p.right), velocity = new System.Numerics.Vector2(v.z, v.x), floor = p.floor > 159 ? 1e9f : p.floor, floorUp = System.Numerics.Vector3.UnitZ, leftPose = p.leftPose, rightPose = p.rightPose, leftFingers = new System.Numerics.Vector2(p.lg, p.lt), rightFingers = new System.Numerics.Vector2(p.rg, p.rt) }, dt); Tag(o, cam);
    }
    static void Hide(Other o) { if (o.body && o.body.gameObject.activeSelf) o.body.gameObject.SetActive(false); if (o.bot) o.bot.SetActive(false); if (o.tag) o.tag.gameObject.SetActive(false); }
    // UNameTagSubsystem: 30 cm above, facing you, a little bigger far away. While you spectate the spectator draws them itself.
    static void Tag(Other o, Vector3 cam)
    {
        var s = Spectator.I; bool on = s && !s.On && s.tagFont; if (!on) { if (o.tag) o.tag.gameObject.SetActive(false); return; } if (!o.tag) { o.tag = new GameObject("Name tag").AddComponent<TextMesh>(); o.tag.font = s.tagFont; o.tag.fontSize = 64; o.tag.anchor = TextAnchor.LowerCenter; o.tag.alignment = TextAlignment.Center; o.tag.GetComponent<MeshRenderer>().sharedMaterial = s.tagFont.material; }
        var up = o.now.turn * Vector3.up; var at = o.now.eye + up * .3f; float far = (at - cam).magnitude; o.tag.gameObject.SetActive(far < 60); o.tag.text = o.name; o.tag.color = o.now.place != 1 && (o.now.team is 0 or 1) ? ArenaMatch.TeamColour[o.now.team] : Color.white; o.tag.characterSize = .02f * Mathf.Clamp(far / 6, 1, 4); if (far > .1f) o.tag.transform.SetPositionAndRotation(at, Quaternion.LookRotation(at - cam, up));
    }

    // ---- what everybody wears
    void Who(int to, bool always)
    {
        var b = DrifterBody.I; if (!b || !G) return; var c = new Color32[] { b.primary, b.secondary, b.tertiary, b.lights }; var name = MyNameNow; string all = name + string.Join(",", c.Select(x => x.ToString())) + b.pattern + "," + b.eyes + "," + b.badge + b.number; if (!always && all == sentWho) return; if (to == 0) sentWho = all;
        Send(2, true, w => { w.Write(name); foreach (var x in c) { w.Write(x.r); w.Write(x.g); w.Write(x.b); } w.Write((short)b.pattern); w.Write((short)b.eyes); w.Write((short)b.badge); w.Write((byte)b.number.x); w.Write((byte)b.number.y); }, to);
    }
    // ---- best times, for the boards at the collection quests: everyone when they come in or when I beat mine, thirty to a message
    float nextTimes = float.MaxValue; bool heardLog; void Times() { if (!heardLog) { heardLog = true; QuestLog.Changed += Soon; } if (Time.unscaledTime < nextTimes) return; nextTimes = float.MaxValue; var l = QuestLog.Mine; for (int at = 0; at < l.Count; at += 30) { int from = at, n = Mathf.Min(30, l.Count - at); Send(10, true, w => { w.Write((byte)n); for (int i = 0; i < n; i++) { w.Write(l[from + i].beacon); w.Write(l[from + i].time); } }); } }
    string toldTimes = ""; void Soon() { var s = string.Join(",", QuestLog.Mine.Select(r => r.beacon + r.time)); if (s == toldTimes) return; toldTimes = s; nextTimes = Time.unscaledTime + 2; }
    static string MyNameNow => Clean(G.playerName) is var n && n != "" ? n : "Drifter";
    static void ReadWho(Other o, BinaryReader r) { o.name = Clean(r.ReadString()); o.skin = new Color32[4]; for (int i = 0; i < 4; i++) o.skin[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), 255); o.pattern = r.ReadInt16(); o.eyes = r.ReadInt16(); o.badge = r.ReadInt16(); o.number = new Vector2(r.ReadByte(), r.ReadByte()); o.dressed = false; if (o.body) Dress(o); }
    static void Dress(Other o) { var b = o.body; o.dressed = true; b.primary = o.skin[0]; b.secondary = o.skin[1]; b.tertiary = o.skin[2]; b.lights = o.skin[3]; b.pattern = Mathf.Max(0, o.pattern); b.eyes = Mathf.Max(0, o.eyes); b.badge = Mathf.Max(0, o.badge); b.number = o.number; }
}
