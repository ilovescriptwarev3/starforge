using System; using System.Collections.Generic; using System.Text; using UnityEngine; using B = StationNet.Bridge;
/// Talking, over Photon Voice: your microphone goes to everyone in your station, and you hear each of them from where their head is.
public class StationVoice : MonoBehaviour
{
    const string Talk = "cada1b35-b65e-4f33-97bb-a7bca37ecb04"; IntPtr net; string room = ""; int as_, tries; bool inside; float retry; readonly byte[] buf = new byte[4096]; readonly Dictionary<int, int> who = new Dictionary<int, int>(); /* number in the voice room -> number in the station */ AudioClip mic; string device; int read; float[] part = new float[960]; static AudioClip ones; bool asked;
    public bool Connected => inside; public bool Talking => net != IntPtr.Zero && inside && B.on_mic_talking(net) == 1; public static bool Open { get => PlayerPrefs.GetInt("station.mic", 1) == 1; set => PlayerPrefs.SetInt("station.mic", value ? 1 : 0); } public static readonly HashSet<int> Muted = new HashSet<int>(); [NonSerialized] public Func<float[], bool> testMic;
    public void Enter(string r, int me) { room = r; as_ = me; retry = 0; tries = 0; }
    public void Close() { StopMic(); foreach (var o in StationNet.Others) if (o.ear) { o.ear.Off(); Destroy(o.ear.gameObject); o.ear = null; } if (net != IntPtr.Zero) { B.on_destroy(net); net = IntPtr.Zero; } inside = false; room = ""; who.Clear(); }
    void Again() { var r = room; int m = as_, t = tries; Close(); room = r; as_ = m; tries = t + 1; retry = Time.unscaledTime + Mathf.Min(60, 3 * tries); }
    void Update()
    {
        if (room == "") return; if (net == IntPtr.Zero) { if (Time.unscaledTime < retry) return; net = B.on_create(B.Z(Talk), B.Z(StationNet.Version), B.Z(StationNet.Region), 1); if (net == IntPtr.Zero) { room = ""; return; } B.on_connect(net, B.Z(StationLink.Me + "-v" + UnityEngine.Random.Range(0, 1 << 20)), B.Z("#" + as_)); }
        B.on_service(net); for (int k = 0; k < 100; k++)
        {
            int z = B.on_poll(net, out int type, out int a, out _, buf, buf.Length); if (z < 0) break; if (type == 1) B.on_join(net, B.Z(StationNet.World + room), StationNet.Most); else if (type == 2 || type == 3 || type == 5) { Debug.LogWarning($"Voice: no connection ({a}) {Encoding.UTF8.GetString(buf, 0, z)}"); Again(); return; }
            else if (type == 4) { inside = true; tries = 0; } else if (type == 6) { var s = Encoding.UTF8.GetString(buf, 0, z); if (s.StartsWith("#") && int.TryParse(s.Substring(1), out int n) && n != as_) who[a] = n; } else if (type == 7) { if (who.TryGetValue(a, out int n)) { who.Remove(a); var o = StationNet.Find(n); if (o != null && o.ear) { o.ear.Off(); Destroy(o.ear.gameObject); o.ear = null; } } }
        }
        if (!inside) return; Mic(); float loud = PlayerPrefs.GetFloat("station.voip", 1); foreach (var (v, n) in who) { var o = StationNet.Find(n); if (o == null) continue; if (!o.ear) o.ear = Ear.Make(this, v); o.ear.volume = Muted.Contains(n) || StationAdmin.Muted(n) ? 0 : loud; }
    }
    // ---- your microphone. A spectator only listens.
    void Mic()
    {
        if (testMic != null) { if (read == 0) { read = 1; B.on_mic_start(net, 48000); } while (testMic(part)) B.on_mic_push(net, part, part.Length); return; } if (Spectator.Client) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone)) { if (!asked) { asked = true; UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone); } return; }
#endif
        if (!Open) { StopMic(); return; } if (!mic) { if (Time.unscaledTime < retry || Microphone.devices.Length == 0) return; retry = Time.unscaledTime + 10; device = null; Microphone.GetDeviceCaps(device, out int low, out int high); int rate = low == 0 && high == 0 ? 48000 : Mathf.Clamp(48000, low, high); mic = Microphone.Start(device, true, 1, rate); read = 0; if (!mic) return; B.on_mic_start(net, rate); }
        int at = Microphone.GetPosition(device), have = (at - read + mic.samples) % mic.samples; while (have >= part.Length) { mic.GetData(part, read); B.on_mic_push(net, part, part.Length); read = (read + part.Length) % mic.samples; have -= part.Length; }
    }
    void StopMic() { if (mic) { Microphone.End(device); Destroy(mic); mic = null; } read = 0; if (net != IntPtr.Zero) B.on_mic_stop(net); }

    /// One person's voice. The source plays a constant 1, which Unity places in the room; the speech is multiplied into that.
    public class Ear : MonoBehaviour
    {
        IntPtr net; int who, rate; readonly object gate = new object(); readonly float[] raw = new float[4096]; float at = 1, last, next; int have, used; [NonSerialized] public volatile float volume = 1; public float Loud { get; private set; } AudioSource source;
        public static Ear Make(StationVoice v, int who) { if (!ones) { ones = AudioClip.Create("One", 4800, 1, AudioSettings.outputSampleRate, false); var d = new float[4800]; Array.Fill(d, 1); ones.SetData(d, 0); } var g = new GameObject("Voice"); g.SetActive(false); var s = g.AddComponent<AudioSource>(); s.clip = ones; s.loop = true; s.spatialBlend = 1; s.dopplerLevel = 0; s.minDistance = 2; s.maxDistance = 40; s.rolloffMode = AudioRolloffMode.Linear; s.playOnAwake = true; var e = g.AddComponent<Ear>(); e.source = s; e.net = v.net; e.who = who; e.rate = AudioSettings.outputSampleRate; g.SetActive(true); return e; }
        public void Off() { lock (gate) net = IntPtr.Zero; } void OnDestroy() => Off();
        void OnAudioFilterRead(float[] data, int channels)
        {
            lock (gate)
            {
                float step = 48000f / rate, peak = 0, vol = volume; for (int i = 0; i < data.Length; i += channels)
                {
                    at += step; while (at >= 1) { at -= 1; last = next; if (used >= have) { used = 0; int n = Mathf.Min(raw.Length, Mathf.CeilToInt((data.Length - i) / channels * step) + 1); have = net == IntPtr.Zero || B.on_hear(net, who, raw, n) <= 0 ? 0 : n; if (have == 0) { Array.Clear(raw, 0, n); have = n; } } next = raw[used++]; }
                    float s = Mathf.Lerp(last, next, at) * vol; peak = Mathf.Max(peak, Mathf.Abs(s)); for (int c = 0; c < channels; c++) data[i + c] *= s;
                }
                Loud = Mathf.Max(peak, Loud * .8f);
            }
        }
    }
}
