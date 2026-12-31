#if UNITY_ANDROID && !UNITY_EDITOR
using System; using Oculus.Platform; using UnityEngine; using User = Oculus.Platform.Models.User;
/// Your Meta username, asked from the headset with Meta's Platform SDK. Works once Meta lets the app see it (Data Use Checkup: User ID and User Profile); until then the name stays Drifter with a number.
public static class MetaName
{
    const string App = "1534328393100411";
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin()
    {
        try { Core.AsyncInitialize(App).OnComplete(m => { if (m.IsError) { No("could not start", m.GetError()?.Message); return; } Users.GetLoggedInUser().OnComplete(u => { if (u.IsError) { No("no user", u.GetError()?.Message); return; } if (Use(u.Data)) return; Users.Get(u.Data.ID).OnComplete(v => { if (v.IsError) No("no name", v.GetError()?.Message); else if (!Use(v.Data)) No("no name", "it came back empty: is the Data Use Checkup approved?"); }); }); }); }
        catch (Exception e) { No("failed", e.Message); }
    }
    static void No(string what, string why) => Debug.LogWarning($"Meta username: {what}: {why}");
    static bool Use(User u) { var n = StationNet.Clean(u?.OculusID); if (n == "") return false; PlayerPrefs.SetString("station.metaname", n); if (StationGame.I) StationGame.I.playerName = StationNet.MyName; Debug.Log("Meta username found"); return true; }
}
#endif
