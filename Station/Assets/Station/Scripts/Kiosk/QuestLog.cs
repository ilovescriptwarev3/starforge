using System; using System.Collections.Generic; using System.Linq; using UnityEngine;
/// What you have done so far, kept on this computer: quest progress, XP and your best times. People on the same station tell each other their best times; those are kept too.
public static class QuestLog
{
    [Serializable] public class Count { public string key; public int done; } [Serializable] public class Run { public string beacon, who, when; public float time; }
    [Serializable] class Save { public List<Count> counts = new List<Count>(); public List<string> turnedIn = new List<string>(); public int xp; public List<Run> runs = new List<Run>(), theirs = new List<Run>(); public string tracked = ""; }
    const string Key = "station.quests"; static Save save; public static event Action Changed; public static bool Quiet;
    static Save S { get { if (save == null) { save = Quiet ? new Save() : JsonUtility.FromJson<Save>(PlayerPrefs.GetString(Key, "")) ?? new Save(); } return save; } }
    static void Keep() { if (!Quiet) { PlayerPrefs.SetString(Key, JsonUtility.ToJson(S)); PlayerPrefs.Save(); } Changed?.Invoke(); }
    /// For tests: a fresh log that is never written to disk.
    public static void Blank(bool on) { Quiet = on; save = null; }
    /// The pedestal where the game registers your heartball is not in its files, and there is no server to register with: it counts as done, or New Robot could never be finished.
    const string Registered = "Quest_FTUE_Heartball"; public static bool TurnedIn(string line) => S.turnedIn.Contains(line);
    public static int Done(string key) => key == Registered ? 1 : S.counts.FirstOrDefault(c => c.key == key)?.done ?? 0;
    public static void Add(string key, int n = 1) { var q = Quest(key); var c = S.counts.FirstOrDefault(x => x.key == key); if (c == null) S.counts.Add(c = new Count { key = key }); int to = Mathf.Min(q?.need ?? 1, c.done + n); if (to == c.done) return; c.done = to; Keep(); }
    public static KioskBook.Quest Quest(string key) { if (!KioskBook.I) return null; foreach (var l in KioskBook.I.Book.lines) foreach (var q in l.quests) if (q.key == key) return q; return null; }
    public static float Part(KioskBook.Quest q) => q.tasks != null && q.tasks.Length > 0 ? q.tasks.Count(t => Done(t.id) > 0) / (float)q.tasks.Length : Done(q.key) / (float)Mathf.Max(1, q.need);
    public static float Part(KioskBook.Line l) => l.quests.Length == 0 ? 0 : l.quests.Sum(Part) / l.quests.Length;
    public static bool Ready(KioskBook.Line l) => Part(l) >= .999f && !TurnedIn(l); public static bool TurnedIn(KioskBook.Line l) => S.turnedIn.Contains(l.key);
    public static void TurnIn(KioskBook.Line l) { if (!Ready(l)) return; S.turnedIn.Add(l.key); S.xp += l.xp; Keep(); } public static int XP => S.xp; public static int Waiting => KioskBook.I ? KioskBook.I.Book.lines.Count(Ready) : 0;
    public static void Finish(KioskBook.Beacon b, float time, string who) { S.runs.Add(new Run { beacon = b.id, time = time, who = who, when = DateTime.Now.ToString("yyyy-MM-dd HH:mm") }); var mine = S.runs.Where(r => r.beacon == b.id).ToList(); if (mine.Count > 60) S.runs.Remove(mine.OrderByDescending(r => r.time).First()); if (b.title != "") Task(b.id); Keep(); }
    /// Your best time on each beacon, for the others.
    public static List<Run> Mine => S.runs.GroupBy(r => r.beacon).Select(g => g.OrderBy(r => r.time).First()).ToList();
    /// Somebody else's best time. Only a better one than known counts.
    public static void Heard(string who, string beacon, float time)
    {
        if (who == "" || beacon == "" || beacon.Length > 80 || !(time > 1 && time < 36000)) return; var r = S.theirs.FirstOrDefault(x => x.who == who && x.beacon == beacon); if (r != null && r.time <= time) return; if (r == null) { if (S.theirs.Count > 2000) return; S.theirs.Add(r = new Run { beacon = beacon, who = who }); } r.time = time; r.when = DateTime.Now.ToString("yyyy-MM-dd HH:mm"); Keep();
    }
    /// The leaderboard: everybody's best time, and yours under the name you have now.
    public static List<Run> Top(string beacon, string you) { var l = S.theirs.Where(r => r.beacon == beacon && r.who != you).ToList(); var mine = Best(beacon).FirstOrDefault(); if (mine != null) l.Add(new Run { beacon = beacon, who = you, time = mine.time, when = mine.when }); return l.OrderBy(r => r.time).ToList(); }
    static void Task(string id) { if (S.counts.All(c => c.key != id)) S.counts.Add(new Count { key = id, done = 1 }); }
    public static List<Run> Best(string beacon) => S.runs.Where(r => r.beacon == beacon).OrderBy(r => r.time).ToList(); public static List<Run> Recent(string beacon) => Enumerable.Reverse(S.runs.Where(r => r.beacon == beacon)).ToList();
    public static string Clock(float t) { int c = Mathf.FloorToInt(t * 100 + .001f); return $"{c / 6000}:{c / 100 % 60:00}.{c % 100:00}"; }
}
