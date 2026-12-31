using System; using System.Collections.Generic; using UnityEngine;
/// The game's menus, their pictures and fonts, and the quest book. Filled in by the builder.
public class KioskBook : ScriptableObject
{
    [Serializable] public class Node { public string type, name, text, cls, bpic, opic, dpic; public string[] rows; public int parent, h, v, row, column, vis, font, just, active; public float fill, angle, op = 1, minw, lineh = 1, w, hh, value, min, max, gap, thick; public float size; public float[] pad, inner, move, scale, pivot, color, btint, otint, dtint, bsize, osize, dsize; public bool even, upper, wrap, bnone, onone, dnone, on, off, down, across; }
    [Serializable] public class Menu { public string name; public Node[] nodes; } [Serializable] class Menus { public Menu[] widgets; }
    [Serializable] public class Task { public string id, name; } [Serializable] public class Quest { public string id, key, name, text; public int need; public Task[] tasks; }
    [Serializable] public class Line { public string id, key, name, text, location, glyph; public int xp; public Quest[] quests; }
    [Serializable] public class Beacon { public string id, title, quest, line, location; public int number; public float[] pos, fwd, up, chips; public float duration, fast, gold, silver, bronze; }
    [Serializable] public class Quests { public Line[] lines; public Beacon[] beacons; }
    public TextAsset menus, questBook, outfit; public Texture2D[] pictures; public Font bold, medium, plain; public static KioskBook I;
    // Unity would otherwise bring these back as empty objects after a script reload
    [NonSerialized] Dictionary<string, Menu> by; [NonSerialized] Dictionary<string, Texture2D> pics; [NonSerialized] Quests quests;
    public Menu Find(string n) { if (by == null) { by = new Dictionary<string, Menu>(); foreach (var m in JsonUtility.FromJson<Menus>(menus.text).widgets) by[m.name] = m; } return by.TryGetValue(n ?? "", out var v) ? v : null; }
    public Texture2D Pic(string n) { if (pics == null) { pics = new Dictionary<string, Texture2D>(); foreach (var p in pictures) if (p) pics[p.name] = p; } return n != null && pics.TryGetValue(n, out var v) ? v : null; }
    public Quests Book => quests ??= JsonUtility.FromJson<Quests>(questBook.text);
    public Font Face(int i) => i == 0 ? bold : i == 1 ? medium : plain;
}
