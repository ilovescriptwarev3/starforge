/// Your wallet counts the Driftium your quests have paid. The screens on the shop's stands and money machines. What they sell and for how much came from the game's store server, so they show what the game shows when it has no offer: an empty screen, no price, and a button that does nothing.
public class ShopPage : KioskPage
{
    void Wallet() { Say("PlayerBalanceText", (s.menu == "WBP_SharedATMKiosk" ? "Current balance: " : "Wallet: ") + Outfit.Driftium); s.Dirty(); } public override void Gone() => QuestLog.Changed -= Wallet;
    public override void Fill()
    {
        QuestLog.Changed += Wallet; Wallet(); var sw = R.Find("StateWidgetSwitcher"); if (sw != null) sw.active = 0; Show("PurchasePriceText", true); Say("PurchasePriceText", "---"); Show("HardCurrencyDriftiumImage", false);
        var b = R.Find("PurchaseButton"); if (b != null) { b.Find("ButtonCommonTextBlock")?.Say("Purchase"); b.dim = true; } foreach (var n in new[] { "Purchase1000Button", "Purchase2200Button", "Purchase5000Button", "Purchase11000Button" }) { var p = R.Find(n); if (p != null) p.dim = true; } s.Dirty();
    }
}
