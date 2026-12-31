using System; using System.Collections.Generic; using UnityEngine;
/// The cosmetics kiosk: twelve pages of eight, showing what you own; pressing one puts it on, pressing it again takes off what can be taken off (all as in the game's script).
public class CustomizePage : KioskPage
{
    static readonly string[] Names = { "HEAD", "SHOULDER", "HEARTCORE", "BACK", "ARMS", "COLOR", "PATTERN", "OPTICS", "BADGE", "CORE WRAP", "NUMBER", "TEAM" };
    static readonly (string tile, int slot, bool off)[] Pages = { ("WBP_HeadPreview", Outfit.Head, true), ("WBP_ShoulderPreview", Outfit.Shoulder, true), ("WBP_HeartPreview", Outfit.Heart, false), ("WBP_BackPreview", Outfit.Back, true), ("WBP_ArmsPreview", Outfit.Arms, true), ("WBP_ColorSwatch_", Outfit.Colour, false), ("WBP_PatternPreview_", Outfit.Pattern, false), ("WBP_EyesPreview_", Outfit.Eyes, false), ("WBP_BadgePreview", Outfit.Badge, true), ("WBP_BallSkinPreview", Outfit.CoreWrap, true), (null, 0, false), ("WBP_TeamPreview_", Outfit.Team, false) };
    readonly int[] at = new int[12]; int page; readonly List<KioskPart> tabs = new List<KioskPart>(); string digits;
    public override void Fill()
    {
        var list = R.Find("CategoryListView"); list.Clear(); tabs.Clear(); for (int i = 0; i < 12; i++) { int to = i; var t = KioskPart.Make(KioskBook.I, "WBP_CustomizationCategory", list); t.Find("CategoryText").Say(Names[i]); tabs.Add(t); } digits = Outfit.Number;
        Button("BackPage", () => { if (at[page] > 0) { at[page]--; Draw(); } }); Button("NextPage", () => { if (at[page] < Last(page)) { at[page]++; Draw(); } });
        for (int i = 0; i < 10; i++) { int n = i; Button("Button" + i, () => { digits = (digits + n).Substring((digits + n).Length - 2); Outfit.Number = digits; Draw(); }); } Outfit.Changed += Draw; QuestLog.Changed += Draw; Draw();
    }
    public override void Gone() { Outfit.Changed -= Draw; QuestLog.Changed -= Draw; }
    /// Fills one of the game's item tiles: four colours, or a picture.
    public static void Tile(KioskPart t, Outfit.Item it)
    {
        bool col = it.slot == Outfit.Colour; for (int c = 0; c < 4; c++) { var p = t.Find(new[] { "PrimaryColor", "SecondaryColor", "TertiaryColor", "EmissiveColor" }[c]); p.Show(col); if (col) p.tint = it.Get(c); }
        var img = t.Find("ItemImage"); img.Show(!col && it.icon != ""); img.picture = it.icon; t.Find("ItemBackground").Show(!col); t.Find("NoPlayerColor").Show(false); t.Find("TextEquipped_Right").Show(false);
    }
    int Last(int p) => Pages[p].tile == null ? 0 : Mathf.Max(0, (Outfit.Owned(Pages[p].slot).Count + 7) / 8 - 1);
    void Draw()
    {
        R.Find("CosmeticsPanel").active = page; for (int i = 0; i < 12; i++) { int to = i; tabs[i].Find("CategoryBackgroundImage").tint = i == page ? Color.cyan : new Color(.5f, .5f, .5f).gamma; tabs[i].pressRow = () => { page = to; Draw(); }; }
        int last = Last(page); Say("Text_Page", $"{at[page] + 1}/{last + 1}"); R.Find("BackPage").show = at[page] > 0 ? 0 : 1; R.Find("NextPage").show = at[page] < last ? 0 : 1; Say("Text_PlayerNumberInput", digits); var (tile, slot, off) = Pages[page]; if (tile == null) { s.Dirty(); return; }
        var own = Outfit.Owned(slot); var worn = Outfit.Worn(slot);
        for (int k = 0; k < 8; k++)
        {
            var t = R.Find(tile + (k + 1)); if (t == null) continue; int n = at[page] * 8 + k; if (n >= own.Count) { t.show = 1; continue; } t.show = 0; var it = own[n]; t.Find("ItemText").Say(it.name); bool on = worn == it; Tile(t, it);
            t.Find("TextEquipped").Show(on); t.Find("ItemButton").click = () => Outfit.Wear(slot, on && off ? null : it);
        }
        s.Dirty();
    }
}
