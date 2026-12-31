#if !UNITY_ANDROID && !SPECTATOR_CLIENT || UNITY_EDITOR && !SPECTATOR_CLIENT
using System; using System.Collections; using System.IO; using UnityEngine;
/// Started with -bantest <folder> (tools/nettest.py ban): goes the normal way in and writes down what a player would see.
public class StationBanTest : MonoBehaviour
{
    string f; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-bantest"); if (i < 0 || i + 1 >= a.Length) return; var o = new GameObject("Ban test"); DontDestroyOnLoad(o); o.AddComponent<StationBanTest>().f = a[i + 1]; }
    void Say(string s) => File.AppendAllText(Path.Combine(f, "ban.txt"), $"{Time.realtimeSinceStartup:0.0}s {s}\n"); void Mark(string n) => File.WriteAllText(Path.Combine(f, n), "");
    IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); var t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); t.Apply(); File.WriteAllBytes(Path.Combine(f, n + ".png"), t.EncodeToPNG()); }
    IEnumerator Start()
    {
        var g = GameFlow.I; bool again = File.Exists(Path.Combine(f, "2_out")); string Last() { var s = g.Typed.Trim(); return s.Replace("\n", " / "); }
        if (!again)
        {
            while (g.At != "Shuttle" || g.Busy) yield return null; Say("in the shuttle"); g.Go("Orion"); while (g.At != "Orion" || g.Busy || !StationNet.In) yield return null; yield return new WaitForSeconds(3); Say("on " + StationNet.I.Room); Mark("1_in");
            while (g.At != "Entry" || !g.Typed.Contains("Until")) yield return null; yield return new WaitForSeconds(2); Say("thrown out: " + Last() + $", on a server {StationNet.In}"); yield return Shot("out"); Mark("2_out"); yield break;
        }
        while (!g.Typed.Contains("banned from Starforge") || !g.Typed.Contains("Until")) { if (g.At == "Shuttle") { Say("WRONG: came in although banned"); yield break; } yield return null; } yield return new WaitForSeconds(2); Say("stopped: " + Last() + $", at {g.At}"); yield return Shot("stopped"); Mark("3_stopped"); while (g.At != "Shuttle" || g.Busy) yield return null; Say("let in: " + g.At); Mark("4_in");
    }
}
#endif
