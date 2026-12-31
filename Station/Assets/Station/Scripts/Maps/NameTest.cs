#if !UNITY_ANDROID && !SPECTATOR_CLIENT || UNITY_EDITOR && !SPECTATOR_CLIENT
using System; using System.Collections; using System.IO; using System.Linq; using UnityEngine;
/// Started with -nametest <folder> (tools/nametest.py), twice: the first time without a name, the second time with one. Your own name is put back at the end.
public class NameTest : MonoBehaviour
{
    string f; int bad; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Begin() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-nametest"); if (i < 0 || i + 1 >= a.Length) return; var o = new GameObject("Name test"); DontDestroyOnLoad(o); var t = o.AddComponent<NameTest>(); t.f = a[i + 1]; if (!File.Exists(Path.Combine(t.f, "own.txt"))) { File.WriteAllText(Path.Combine(t.f, "own.txt"), PlayerPrefs.GetString(NamePad.Chosen, "")); PlayerPrefs.DeleteKey(NamePad.Chosen); } }
    void Ok(string s, bool ok) { if (!ok) bad++; File.AppendAllText(Path.Combine(f, "name.txt"), $"{(ok ? "ok  " : "FAIL")} {Time.realtimeSinceStartup:0.0}s {s}\n"); } IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); var t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); t.Apply(); File.WriteAllBytes(Path.Combine(f, n + ".png"), t.EncodeToPNG()); }
    IEnumerator Start()
    {
        bool again = File.Exists(Path.Combine(f, "second")); while (!NamePad.I) yield return null; yield return new WaitForSeconds(1); var p = NamePad.I; if (!again)
        {
            Ok("empty the first time, and it waits", p.Typed == "" && p.Left < 0); yield return Shot("1_first"); p.Press("PLAY"); yield return null; Ok("no name is not enough", NamePad.I && !p.Done); foreach (var k in "TESTY") p.Press(k.ToString()); Ok("typed: " + p.Typed, p.Typed == "Testy"); p.Press("DELETE"); p.Press("SPACE"); p.Press("B"); p.Press("7"); Ok("typed: " + p.Typed, p.Typed == "Test B7"); for (int i = 0; i < 20; i++) p.Press("X"); Ok("never longer than 16", p.Typed.Length == 16); for (int i = 0; i < 9; i++) p.Press("DELETE"); yield return Shot("2_typed"); Ok("typed: " + p.Typed, p.Typed == "Test B7"); p.Press("PLAY"); File.WriteAllText(Path.Combine(f, "second"), "");
        }
        else { Ok($"the name is there, it goes on in {p.Left:0.0} s", p.Typed == "Test B7" && p.Left > 0 && p.Left < 6); yield return Shot("3_again"); float t0 = Time.realtimeSinceStartup; while (NamePad.I && Time.realtimeSinceStartup - t0 < 10) yield return null; Ok("went on by itself", !NamePad.I); }
        while (GameFlow.I.At != "Shuttle" || GameFlow.I.Busy) yield return null; Ok($"in the shuttle as {StationGame.I.playerName}, #{NamePad.ShortId}", StationGame.I.playerName == "Test B7" && StationNet.MyName == "Test B7");
        if (again) { var own = File.ReadAllText(Path.Combine(f, "own.txt")); if (own == "") PlayerPrefs.DeleteKey(NamePad.Chosen); else PlayerPrefs.SetString(NamePad.Chosen, own); PlayerPrefs.Save(); } File.AppendAllText(Path.Combine(f, "name.txt"), $"finished, {bad} failed\n"); yield return null; Application.Quit();
    }
}
#endif
