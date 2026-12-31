#if UNITY_EDITOR
using System.Collections; using System.Linq; using UnityEngine;
/// Tries one volleyball court by itself, with pictures of all three (StationTests.Volley).
public class VolleyTestRun : MonoBehaviour
{
    static void Say(string s) => Debug.Log("KITV " + s); int bad; void Check(string what, bool ok, string more = "") { if (!ok) bad++; Say($"{(ok ? "ok  " : "FAIL")} {what} {more}"); }
    IEnumerator Shot(DriftPlayer pl, string name, Vector3 at, Vector3 from) { var c = pl.head.GetComponent<Camera>(); var up = pl.ringGravity.Up(from, out _); var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; var p0 = c.transform.position; var q0 = c.transform.rotation; c.targetTexture = rt; c.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from, up)); c.Render(); c.Render(); RenderTexture.active = rt; var o = new Texture2D(1280, 720); o.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); RenderTexture.active = null; c.targetTexture = null; c.transform.SetPositionAndRotation(p0, q0); System.IO.Directory.CreateDirectory("../pictures/volley"); System.IO.File.WriteAllBytes($"../pictures/volley/{name}.png", o.EncodeToPNG()); Destroy(o); rt.Release(); Destroy(rt); yield return null; }
    IEnumerator Start()
    {
        var lo = FindAnyObjectByType<StationLoader>(); float t0 = Time.realtimeSinceStartup; while (!lo.Ready && Time.realtimeSinceStartup - t0 < 90) yield return null; var pl = StationGame.I.player; Time.captureDeltaTime = 1 / 60f; var all = FindObjectsByType<Volleyball>(FindObjectsSortMode.InstanceID).OrderBy(v => v.name).ToArray(); Check("courts", all.Length == 3, $"{all.Length}");
        foreach (var v in all)
        {
            var up = v.transform.up; var side = v.transform.right; pl.transform.position += v.transform.position + side * 9 + up * 3 - pl.head.position; for (int i = 0; i < 200 && !v.Ready; i++) yield return null; Check(v.name + " ready", v.Ready); yield return Shot(pl, v.name + "_a", v.transform.position + up, v.transform.position + side * 15 + up * 7); yield return Shot(pl, v.name + "_b", v.transform.position + up, v.transform.position + v.transform.forward * 17 + up * 3); if (v != all[0]) continue;
            var b = v.Ball; yield return new WaitForSeconds(2.3f); Check("ball let go on the tee", !b.frozen, $"{(b.transform.position - v.spawns[0]).magnitude:F2} m from it"); b.transform.position = v.transform.position + v.transform.forward * -4 + up * 2; b.velocity = Vector3.zero; yield return null; float t = 0; while (v.Broken == 0 && t < 5) { t += Time.deltaTime; yield return null; } Check("a tile breaks under the ball", v.Broken > 0, $"after {t:F2} s"); t = 0; while (!b.frozen && t < 8) { t += Time.deltaTime; yield return null; } yield return null; Check("falling through brings the tiles back", v.Broken == 0 && b.frozen, $"after {t:F2} s, broken {v.Broken}"); yield return new WaitForSeconds(1.2f); float d = v.spawns.Min(q => (q - b.transform.position).magnitude); Check("ball goes to a tee", d < .05f, $"{d:F2} m"); yield return new WaitForSeconds(2.2f); Check("and is let go", !b.frozen);
        }
        Say($"finished, {bad} failed"); UnityEditor.EditorApplication.Exit(bad > 0 ? 1 : 0);
    }
}
#endif
