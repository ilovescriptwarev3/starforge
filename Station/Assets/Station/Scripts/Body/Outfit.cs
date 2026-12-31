using System; using System.Collections.Generic; using System.Linq; using UnityEngine;
/// What you own and wear. You own what every new player of the game owns, and what its quests give you once you hand them in; what the game sells is not in here.
public static class Outfit
{
    [Serializable] public class Item { public string id, name, icon, quest; public int slot, index; public string[] colors; public Color Get(int i) => ColorUtility.TryParseHtmlString(colors != null && colors.Length > i ? colors[i] : "#FFFFFF", out var c) ? c : Color.white; }
    [Serializable] class File_ { public Item[] items; public string[] worn; public Pay[] pay; } [Serializable] class Pay { public string quest; public int driftium; } static File_ file; public static event Action Changed;
    // the game's slot numbers
    public const int Pattern = 3, Eyes = 4, CoreWrap = 6, Colour = 8, Head = 9, Back = 11, Arms = 13, Badge = 17, Team = 18, Shoulder = 20, Heart = 25;
    static File_ F { get { if (file == null) { var b = KioskBook.I ? KioskBook.I.outfit : null; file = b ? JsonUtility.FromJson<File_>(b.text) : new File_ { items = new Item[0], worn = new string[0], pay = new Pay[0] }; } return file; } }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { file = null; Changed = null; }
    public static List<Item> Owned(int slot) => F.items.Where(i => i.slot == slot && Has(i)).ToList();
    static bool Has(Item i) => string.IsNullOrEmpty(i.quest) || QuestLog.TurnedIn(i.quest);
    /// What a quest line gives: its items and its Driftium.
    public static List<Item> Rewards(string line) => F.items.Where(i => i.quest == line).ToList(); public static int Pays(string line) => F.pay.Where(p => p.quest == line).Sum(p => p.driftium);
    /// Your Driftium: everything your quests have paid so far.
    public static int Driftium => F.pay.Where(p => QuestLog.TurnedIn(p.quest)).Sum(p => p.driftium);
    static string Key(int slot) => "station.wear." + slot;
    public static Item Worn(int slot) { var start = F.items.FirstOrDefault(i => i.slot == slot && F.worn.Contains(i.id)); var id = PlayerPrefs.GetString(Key(slot), start != null ? start.id : ""); return F.items.FirstOrDefault(i => i.slot == slot && i.id == id && Has(i)) ?? start; }
    public static void Wear(int slot, Item i) { PlayerPrefs.SetString(Key(slot), i != null ? i.id : "-"); Changed?.Invoke(); }
    /// The two digits on your body, "00" to "99".
    public static string Number { get => PlayerPrefs.GetString("station.number", "00"); set { PlayerPrefs.SetString("station.number", value); Changed?.Invoke(); } }
}
