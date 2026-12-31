#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections; using System.Collections.Generic; using System.IO; using UnityEngine; using UnityEngine.XR;
/// The standalone Quest version's own settings, as the game's Quest profile has them: fixed foveation at the low level, full resolution with room to drop to 90%, and 4x MSAA. Also keeps a small speed report, so a slow place can be found afterwards.
public class StationQuest : MonoBehaviour
{
    static readonly List<XRDisplaySubsystem> eyes = new List<XRDisplaySubsystem>(); string file; float next = 10, worst, sum; int frames, errors; readonly List<string> first = new List<string>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { var o = new GameObject("Quest"); DontDestroyOnLoad(o); o.AddComponent<StationQuest>(); }
    void Awake() { file = Path.Combine(Application.persistentDataPath, "speed.txt"); try { File.WriteAllText(file, $"{SystemInfo.deviceModel}, {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}, {SystemInfo.systemMemorySize} MB\n"); } catch (IOException) { file = null; } Application.logMessageReceived += Heard; }
    void OnDestroy() => Application.logMessageReceived -= Heard;
    void Heard(string m, string at, LogType t) { if (t != LogType.Exception && t != LogType.Error) return; if (++errors <= 30) first.Add("ERROR " + m + " @ " + at.Split('\n')[0]); }
    IEnumerator Start()
    {
        for (int k = 0; k < 600; k++) { SubsystemManager.GetSubsystems(eyes); if (eyes.Count > 0 && eyes[0].running) break; yield return null; } if (eyes.Count == 0) yield break;
        eyes[0].foveatedRenderingLevel = 1 / 3f; eyes[0].foveatedRenderingFlags = XRDisplaySubsystem.FoveatedRenderingFlags.None; eyes[0].TryGetDisplayRefreshRate(out float hz); Write($"eyes {XRSettings.eyeTextureWidth}x{XRSettings.eyeTextureHeight}, {hz:0} Hz, foveation {eyes[0].foveatedRenderingLevel:0.00}");
    }
    void Write(string s) { Debug.Log("QUEST " + s); if (file != null) try { File.AppendAllText(file, s + "\n"); } catch (IOException) { } }
    void Update()
    {
        float t = Time.unscaledDeltaTime; sum += t; frames++; worst = Mathf.Max(worst, t); if (Time.unscaledTime < next) return; next = Time.unscaledTime + 10; foreach (var e in first) Write(e); first.Clear();
        var g = StationGame.I; Write($"{Time.unscaledTime:0}s {(GameFlow.I ? GameFlow.I.At : "")}{(g ? " " + g.District + " " + g.Now.ToString("0") : "")}: {frames / sum:0} frames a second, slowest {worst * 1000:0} ms, memory {UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() >> 20} + graphics {UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() >> 20} MB, not drawn {(StationDetail.I ? StationDetail.I.Hidden + " of " + StationDetail.I.Total : "-")}, errors {errors}"); sum = worst = 0; frames = 0;
    }
}
#endif
