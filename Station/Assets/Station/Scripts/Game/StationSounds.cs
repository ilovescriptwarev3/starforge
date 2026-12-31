using System; using System.Collections.Generic; using UnityEngine;
/// The game's sound events: which files play together, how loud, how late, and which one of several is picked. Filled in by the builder from the game's own sound banks.
public class StationSounds : ScriptableObject
{
    [Serializable] public class Alt { public AudioClip clip; public float db, cents, delay; } [Serializable] public class Layer { public Alt[] alts; } [Serializable] public class Event { public string key; public float far; public Layer[] layers; }
    public Event[] events; Dictionary<string, Event> by; public static StationSounds I; public static float Sfx = 1, Announcer = 1, Npc = 1;
    static readonly List<AudioSource> pool = new List<AudioSource>(); public static readonly List<string> Played = new List<string>();
    public class Playing { public List<(AudioSource s, AudioClip c)> on = new List<(AudioSource, AudioClip)>(); public void Stop() { foreach (var (s, c) in on) if (s && s.clip == c) s.Stop(); on.Clear(); } }
    public bool Has(string k) => Find(k) != null; Event Find(string k) { if (by == null) { by = new Dictionary<string, Event>(); foreach (var e in events) by[e.key] = e; } return by.TryGetValue(k, out var v) ? v : null; }
    public static Playing Play(string key, Vector3 at, bool loop = false)
    {
        var p = new Playing(); if (!I) return p; var e = I.Find(key); if (e == null) return p; Played.Add(key); if (Played.Count > 400) Played.RemoveRange(0, 200); if (StationGame.I && (StationGame.I.Now - at).sqrMagnitude > e.far * e.far) return p;
        foreach (var l in e.layers) { var a = l.alts[UnityEngine.Random.Range(0, l.alts.Length)]; if (!a.clip) continue; var s = Free(); s.transform.position = at; s.clip = a.clip; s.loop = loop; s.spatialBlend = 1; s.dopplerLevel = 0; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = .5f; s.maxDistance = e.far; s.volume = Mathf.Clamp01(Mathf.Pow(10, a.db / 20)) * (key.StartsWith("Play_GameAnnouncer_") ? Announcer : key.StartsWith("Play_GAIA") || key.StartsWith("Play_TowBot_VO") ? Npc : Sfx); s.pitch = Mathf.Pow(2, a.cents / 1200); if (a.delay > 0) s.PlayDelayed(a.delay); else s.Play(); p.on.Add((s, a.clip)); }
        return p;
    }
    public static AudioSource Free() { pool.RemoveAll(x => !x); foreach (var s in pool) if (!s.isPlaying) return s; var n = new GameObject("Sound") { hideFlags = HideFlags.DontSave }.AddComponent<AudioSource>(); n.playOnAwake = false; pool.Add(n); return n; }
}
