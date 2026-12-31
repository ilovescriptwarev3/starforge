using System; using System.Collections.Generic; using System.Linq; using UnityEngine;
/// What each of the game's menus shows and what its buttons do.
public abstract class KioskPage
{
    protected KioskScreen s; protected KioskPart R => s.root; protected KioskPart F(string n) => s.root.Find(n) ?? none; static readonly KioskPart none = null;
    public abstract void Fill(); public virtual void Tick() { } public virtual void Gone() { }
    protected void Button(string n, Action a) { var p = R.Find(n); if (p != null) p.click = a; } protected void Show(string n, bool yes) => R.Find(n)?.Show(yes); protected void Say(string n, string t) => R.Find(n)?.Say(t);
    public static KioskPage For(KioskScreen s)
    {
        KioskPage p = s.menu switch { "WBP_SettingsAndSafety" => new SettingsPage(), "ARENA" => new SettingsPage { arena = true }, "WBP_Customization" => new CustomizePage(), "WBP_SharedIAPKiosk" => new ShopPage(), "WBP_SharedATMKiosk" => new ShopPage(), "WBP_UniversalQuestKiosk" => new QuestPage(), "WBP_Roster" => new RosterPage(), "WBP_Scraprun_RosterRunners" => new RosterPage { runners = true }, "WBP_DriftballMatchmakerWidget" => new MatchPage(), "WBP_StationBrowser" => new TravelPage(), "WBP_QuestBeacon" => new BeaconPage(), "WBP_Scoreboard_Scraprun_Global" => new ScraprunPage(), "WBP_MatchStartScreen" => new MatchStartPage(), _ => null };
        if (p != null) p.s = s; return p;
    }
    public static string You => string.IsNullOrWhiteSpace(StationGame.I ? StationGame.I.playerName : null) ? "You" : StationGame.I.playerName;
}
/// Settings kiosk: only tabs that do something without the game's servers are shown.
public class SettingsPage : KioskPage
{
    public bool arena; static readonly (string button, int page)[] tabs = { ("Button_SafetyCategory", 0), ("Button_AudioCategory", 1), ("Button_GameCategory", 2), ("Button_AdminCategory", 4), ("Button_ArenaCategory", 5) }; int tab; ArenaMatch match;
    void Go(int t) { tab = t; R.Find("Switcher").active = t; foreach (var (b, p) in tabs) { var k = R.Find(b); k.tint = p == t ? new Color(.515f, 0, 1).gamma : new Color(.0723f, .0723f, .0723f).gamma; } s.Dirty(); }
    void Tick(string box, string pref, bool start, Action<bool> to = null) { var c = R.Find(box); if (c == null) return; c.on = PlayerPrefs.GetInt(pref, start ? 1 : 0) == 1; c.toggled = v => { PlayerPrefs.SetInt(pref, v ? 1 : 0); to?.Invoke(v); }; }
    void Slider(string n, string pref, float start, Action<float> to) { var p = R.Find(n); if (p == null) return; p.value = PlayerPrefs.GetFloat(pref, start); p.slid = v => { PlayerPrefs.SetFloat(pref, v); to?.Invoke(v); }; }
    public override void Fill()
    {
        foreach (var n in new[] { "Button_CreditsCategory", "Button_ReplayCategory", "Button_LogCategory", "Button_CosmeticsCategory" }) Show(n, false); Show("Button_ArenaCategory", arena); foreach (var (b, p) in tabs) { int to = p; Button(b, () => Go(to)); }
        // Safety: the list of other players here. Alone there is nobody to mute or report.
        Show("WBP_PlayerSortingRadioButtons", false); foreach (var n in new[] { "WBP_ReportPlayerListEntry", "WBP_ReportPlayerListEntry_1", "WBP_ReportPlayerListEntry_2" }) Show(n, false);
        Slider("Slider_SfxVolume", "station.sfx", 1, v => StationSounds.Sfx = v); Slider("Slider_MusicVolume", "station.music", 1, null); Slider("Slider_AnnouncerVolume", "station.announcer", 1, v => StationSounds.Announcer = v); Slider("Slider_StationNPCVolume", "station.npc", 1, v => StationSounds.Npc = v); Slider("Slider_VOIPVolume", "station.voip", 1, null); Tick("Checkbox_PlayGAIA", "station.gaia", true); Show("MicSettingBox_1", false);
        Button("Button_ResetAudio", () => { foreach (var (n, p) in new[] { ("Slider_SfxVolume", "sfx"), ("Slider_MusicVolume", "music"), ("Slider_AnnouncerVolume", "announcer"), ("Slider_StationNPCVolume", "npc"), ("Slider_VOIPVolume", "voip") }) { PlayerPrefs.SetFloat("station." + p, 1); R.Find(n).value = 1; } StationSounds.Sfx = StationSounds.Announcer = StationSounds.Npc = 1; s.Dirty(); });
        Tick("CheckBox_ThumbstickTurn", "station.stickturn", true, v => StationGame.I.player.stickTurn = v); foreach (var n in new[] { "Bubble", "HorizontalBox_0", "HideSpectators", "ExperimentalHighPerformanceGameplay", "DashboardPermissionGatedOverlay_222" }) Show(n, false);
        Tick("CheckBox_ShowHUDBrackets", "station.hudbrackets", true); Admin(); if (arena) Arena(); Go(arena ? 5 : 0);
    }
    /// The game's staff panel: everyone else here, with mute for all, ban and kick. The dashboard decides who is staff and does the work (StationAdmin). Its rows were made for the game's longer names; here every button has a width of its own.
    KioskPart admin, people; int adminPage; string adminSeen = ""; const int Rows = 6; static KioskBook.Node N(string type, string name, Action<KioskBook.Node> more = null) { var n = new KioskBook.Node { type = type, name = name, parent = 0 }; more?.Invoke(n); return n; }
    KioskPart Put(KioskPart up, KioskBook.Node n) => new KioskPart(KioskBook.I, n, up, null); void Line(string t, float size, bool wrap = false, float shade = 1) => Put(people, N("TextBlock", "Line", n => { n.size = size; n.font = 1; n.wrap = wrap; n.color = new[] { shade, shade, shade, 1 }; n.pad = new float[] { 0, 0, 0, 3 }; })).Say(t);
    void AdminView(int i) { admin.Find("WidgetSwitcher_Admin").active = i; s.Dirty(); }
    void Admin()
    {
        var a = admin = R.Find("WBP_PlayerAdmin"); var sc = a.Find("ScaleBox_115"); sc.Clear(); people = Put(Put(sc, N("SizeBox", "People", n => { n.w = 440; n.hh = 196; })), N("VerticalBox", "VerticalBox_PlayerList", n => n.gap = 4));
        a.Find("Button_BackPage").click = () => { adminPage--; People(); }; a.Find("Button_ForwardPage").click = () => { adminPage++; People(); }; foreach (var n in new[] { "Button_Back", "Button_Back_1" }) a.Find(n).click = () => AdminView(0);
        howLong = Radio(a.Find("RadioButtons_BanDuration"), "10 Minutes", "1 Hour", "1 Day", "1 Week"); banWhy = Radio(a.Find("RadioButtons_BanReason"), reasons); kickWhy = Radio(a.Find("RadioButtons_KickReason"), reasons); AdminView(0); People();
    }
    Func<int> howLong, banWhy, kickWhy; static readonly int[] minutes = { 10, 60, 1440, 10080 }; static readonly string[] reasons = { "Cheating", "Griefing", "Hate Speech", "Verbal Abuse", "Other" };
    /// The list, drawn again when somebody comes or goes or the station answers.
    void People()
    {
        people.Clear(); var all = StationNet.In ? StationNet.Others.OrderBy(o => o.name, StringComparer.OrdinalIgnoreCase).ToList() : new List<StationNet.Other>(); int pages = StationAdmin.Yes ? Mathf.Max(1, (all.Count + Rows - 1) / Rows) : 1; adminPage = Mathf.Clamp(adminPage, 0, pages - 1); foreach (var (n, on) in new[] { ("Button_BackPage", adminPage > 0), ("TextBlock_11", adminPage > 0), ("Button_ForwardPage", adminPage < pages - 1), ("TextBlock", adminPage < pages - 1) }) admin.Find(n)?.Show(on);
        if (!StationAdmin.Station) Line("This works on a server that runs from the dashboard. You are not on one now.", 11, true, .75f);
        else if (!StationAdmin.Yes) Line("You are not an admin on this station. In the dashboard: Players, then Roles next to a name, then Admin.", 11, true, .75f);
        else
        {
            Line(StationAdmin.Said != "" ? StationAdmin.Said : all.Count == 0 ? "Nobody else is here" : all.Count == 1 ? "1 other player here" : all.Count + " other players here", 10, false, StationAdmin.Said != "" ? 1 : .75f);
            foreach (var o in all.Skip(adminPage * Rows).Take(Rows)) Person(o);
        }
        s.Dirty();
    }
    void Person(StationNet.Other o)
    {
        int id = o.id; string name = o.name; var row = Put(Put(people, N("Border", "Row " + id, n => { n.btint = new[] { .012f, .02f, .05f, 1 }; n.inner = new float[] { 10, 3, 6, 3 }; })), N("HorizontalBox", "In", n => n.gap = 8));
        Put(Put(Put(row, N("SizeBox", "Name", n => { n.fill = 1; n.hh = 20; n.v = 2; })), N("ScaleBox", "Fit", n => { n.h = 1; n.down = true; })), N("TextBlock", "Text_PlayerName", n => { n.size = 11; n.h = 1; n.v = 2; n.color = new float[] { 1, 1, 1, 1 }; })).Say(name); if (StationAdmin.IdOf(id) != "") Put(row, N("TextBlock", "Text_PlayerId", n => { n.size = 9; n.font = 1; n.v = 2; n.color = new[] { .07f, .67f, 1, 1 }; })).Say(StationAdmin.IdOf(id));
        var from = R.Find("CheckBox_ThumbstickTurn").d; var box = Put(row, N("CheckBox", "CheckBox_MuteForAll", n => { n.v = 2; n.bsize = new float[] { 15, 15 }; n.bpic = from.bpic; n.dpic = from.dpic; n.btint = from.btint; n.dtint = from.dtint; })); Put(box, N("TextBlock", "TextBlock_MuteForAll", n => { n.size = 9; n.v = 2; n.pad = new float[] { 6, 0, 0, 0 }; n.color = new float[] { 1, 1, 1, 1 }; })).Say("Mute for All"); box.on = StationAdmin.Muted(id); box.toggled = v => StationAdmin.Mute(id, v);
        void B(string n, string t, Action go) { var b = Put(row, N("A2Button", n, x => { x.v = 2; x.minw = 58; x.inner = new float[] { 0, 3, 0, 3 }; x.btint = new[] { .0723f, .0723f, .0723f, 1 }; x.dtint = new[] { .515f, 0, 1, 1 }; })); Put(b, N("TextBlock", n + "Label", x => { x.size = 10; x.font = 0; x.h = 2; x.v = 2; x.color = new float[] { 1, 1, 1, 1 }; })).Say(t); b.click = go; }
        B("Button_Kick", "KICK", () => { admin.Find("Text_PlayerToKickName").Say(name); admin.Find("Button_Confirm_1").click = () => { StationAdmin.Kick(id, reasons[kickWhy()]); AdminView(0); }; AdminView(2); });
        B("Button_Ban", "BAN", () => { admin.Find("Text_PlayerToBanName").Say(name); admin.Find("Button_Confirm").click = () => { StationAdmin.Ban(id, minutes[howLong()], reasons[banWhy()]); AdminView(0); }; AdminView(1); });
    }
    public override void Tick() { string now = StationAdmin.Version + "|" + StationNet.In + "|" + StationAdmin.Station + "|" + string.Join("|", StationNet.Others.Select(o => o.id + o.name)); if (now == adminSeen) return; adminSeen = now; People(); }
    /// The game's radio buttons: one of the rows is always chosen, the first to begin with. Gives back which one.
    Func<int> Radio(KioskPart p, params string[] rows)
    {
        var box = p.Find(p.d.across ? "HorizontalBox_RadioButtons" : "VerticalBox_RadioButtons"); box.Clear(); var all = new List<KioskPart>();
        foreach (var r in rows) { var b = KioskPart.Make(KioskBook.I, "WBP_RadioButton", box).Find("Checkbox_RadioButton"); b.d.pad = new float[] { 0, 0, 0, 5 }; b.Find("Text_RadioButton").Say(r); b.on = all.Count == 0; b.toggled = _ => { foreach (var o in all) o.on = o == b; s.Dirty(); }; all.Add(b); }
        return () => Mathf.Max(0, all.FindIndex(o => o.on));
    }
    void Arena()
    {
        match = UnityEngine.Object.FindObjectsByType<ArenaMatch>(FindObjectsSortMode.None).OrderBy(m => (m.transform.position - s.transform.position).sqrMagnitude).FirstOrDefault(); if (!match) return;
        void Step(string dec, string inc, Func<int> get, Action<int> set, int by, int min, int max) { Button(dec, () => { set(Mathf.Max(min, get() - by)); Numbers(); }); Button(inc, () => { set(Mathf.Min(max, get() + by)); Numbers(); }); }
        Step("HomeSizeDec", "HomeSizeInc", () => match.teamSize, v => match.teamSize = v, 1, 1, 10); Step("AwaySizeDec", "AwaySizeInc", () => match.awaySize, v => match.awaySize = v, 1, 1, 10);
        Step("GameTimeMinutesDec", "GameTimeMinutesInc", () => (int)match.matchSeconds / 60, v => match.matchSeconds = Mathf.Max(1, v * 60 + (int)match.matchSeconds % 60), 1, 0, 60); Step("GameTimeSecondsDec", "GameTimeSecondsInc", () => (int)match.matchSeconds % 60, v => match.matchSeconds = Mathf.Max(1, (int)match.matchSeconds / 60 * 60 + v), 1, 0, 59);
        Button("ButtonOneRound", () => { match.bestOf = 1; Numbers(); }); Button("ButtonThreeRound", () => { match.bestOf = 3; Numbers(); }); Button("ButtonFiveRound", () => { match.bestOf = 5; Numbers(); }); foreach (var n in new[] { "LosingTeamEjected", "ShuffleTeamsAfter", "SetClosedTeamVoip" }) Show(n, false); Numbers();
    }
    void Numbers()
    {
        Say("HomeTeamSizeVal", match.teamSize.ToString()); Say("AwayTeamSizeVal", match.awaySize.ToString()); Say("MinutesText", ((int)match.matchSeconds / 60).ToString()); Say("SecondsText", ((int)match.matchSeconds % 60).ToString());
        foreach (var (n, v) in new[] { ("ButtonOneRound", 1), ("ButtonThreeRound", 3), ("ButtonFiveRound", 5) }) { var p = R.Find(n); p.tint = match.bestOf == v ? new Color(.515f, 0, 1).gamma : new Color(.0723f, .0723f, .0723f).gamma; } s.Dirty();
    }
}
/// The quest kiosk: districts across the top, their quest lines on the left, the quests of the chosen line and what they ask.
public class QuestPage : KioskPage
{
    int place, line, quest; List<string> places; KioskBook.Line[] lines; static readonly Color Amber = new Color(1, .57f, 0);
    static readonly Dictionary<string, (string pic, Color c)> look = new Dictionary<string, (string, Color)> { ["Driftball"] = ("T_StationBrowser_Driftball", new Color(.165f, .0742f, .922f)), ["Parkour"] = ("T_StationBrowser_Parkour", new Color(1, .35f, 0)), ["Club"] = ("T_StationBrowser_DriftBlitz", new Color(.05f, .5f, .02f)) };
    public override void Fill() { places = KioskBook.I.Book.lines.Select(l => l.location).Distinct().OrderBy(l => l == "Driftball" ? 0 : l == "Parkour" ? 1 : 2).ToList(); int i = places.FindIndex(p => KioskBook.I.Book.lines.Any(l => l.location == p && QuestLog.Ready(l))); if (i >= 0) place = i; foreach (var n in new[] { "BeaconSonarButton", "TaskTitleText", "TaskBestTimeText" }) Show(n, false); Button("TodoButton", () => { int k = places.FindIndex(p => KioskBook.I.Book.lines.Any(l => l.location == p && QuestLog.Ready(l))); if (k < 0) return; place = k; line = Array.FindIndex(KioskBook.I.Book.lines.Where(l => l.location == places[k]).ToArray(), QuestLog.Ready); quest = 0; Draw(); }); QuestLog.Changed += Draw; Draw(); }
    public override void Gone() => QuestLog.Changed -= Draw;
    KioskPart Row(KioskPart list, string menu) { var p = KioskPart.Make(KioskBook.I, menu, list); return p; }
    KioskPart Press(KioskPart p, Action a) { var b = new KioskPart(KioskBook.I, new KioskBook.Node { name = "Press", type = "Button", parent = 0, bnone = true, onone = true, dnone = true, bsize = new float[] { 1, 1 } }, p, null); b.click = a; return p; }
    void Draw()
    {
        var B = KioskBook.I.Book; lines = B.lines.Where(l => l.location == places[place]).ToArray(); line = Mathf.Clamp(line, 0, lines.Length - 1); var L = lines[line]; quest = Mathf.Clamp(quest, 0, L.quests.Length - 1); var Q = L.quests[quest];
        Say("XPTotalText", QuestLog.XP + " XP"); int w = QuestLog.Waiting; Say("TodoText", w.ToString()); Show("ToDoOverlay", w > 0);
        var list = R.Find("LocationListView"); list.Clear(); for (int i = 0; i < places.Count; i++) { int k = i; var p = Press(Row(list, "WBP_UniversalLocationEntry"), () => { place = k; line = quest = 0; Draw(); }); look.TryGetValue(places[i], out var a); var ic = p.Find("IconImage"); ic.picture = a.pic; var t = p.Find("LabelText"); t.Say(places[i] + "\nDistrict"); t.color = i == place ? Color.white : a.c.gamma; ic.tint = i == place ? Color.white : new Color(1, 1, 1, .5f); }
        list = R.Find("QuestLineSelectionListView"); list.Clear(); for (int i = 0; i < lines.Length; i++) { int k = i; var p = Press(Row(list, "WBP_UniversalQuestLineSelectionEntry"), () => { line = k; quest = 0; Draw(); }); p.Find("QuestLineTitleText").Say(lines[i].name); p.Find("SelectionImage").show = i == line ? 0 : 1; p.Find("BackgroundBorder").tint = QuestLog.TurnedIn(lines[i]) ? new Color(.35f, .8f, .35f) : i == line ? Color.white : new Color(.62f, .66f, .74f); }
        Say("QuestLineDescriptionText", L.text); Say("QuestText", Q.name); Say("QuestDescriptionText", Q.text); R.Find("QuestDescriptionText").d.wrap = true; float part = QuestLog.Part(L); Say("QuestProgressText", Mathf.FloorToInt(part * 100 + .01f) + "%"); var gl = R.Find("QuestLineGlyphImage"); gl.picture = KioskBook.I.Pic("Glyph_" + L.glyph) ? "Glyph_" + L.glyph : "Glyph_None"; gl.tint = Color.white;
        list = R.Find("QuestListView"); list.Clear(); for (int i = 0; i < L.quests.Length; i++) { int k = i; var p = Press(Row(list, "WBP_UniveralQuestEntry"), () => { quest = k; Draw(); }); State(p, QuestLog.Part(L.quests[i])); p.Find("SelectedImage").show = i == quest ? 0 : 1; p.Find("BarImage").Show(i < L.quests.Length - 1); }
        list = R.Find("TaskListView"); list.Clear(); foreach (var t in Q.tasks) { var p = Row(list, "WBP_UniveralTaskEntry"); State(p, QuestLog.Done(t.id) > 0 ? 1 : 0); p.Find("SelectedImage").show = 1; }
        if (Q.tasks.Length == 0 && Q.need > 1) Say("QuestDescriptionText", Q.text + $"\n{QuestLog.Done(Q.key)} / {Q.need}");
        list = R.Find("RewardListView"); list.Clear(); if (L.xp > 0) { var p = Row(list, "WBP_UniversalRewardEntry"); p.Find("XPButton").show = 0; p.Find("RewardNameText").Say(L.xp + " XP"); p.Find("AlreadyGrantedImage").Show(QuestLog.TurnedIn(L)); }
        // what else the game gives for it: Driftium and cosmetics
        int pays = Outfit.Pays(L.key); if (pays > 0) { var p = Row(list, "WBP_UniversalRewardEntry"); p.Find("XPButton").show = 0; p.Find("XPImage").picture = "T_Driftium_Icon"; p.Find("XPButton").tint = new Color(.03f, .06f, .1f); p.Find("RewardNameText").Say(pays + " Driftium"); p.Find("AlreadyGrantedImage").Show(QuestLog.TurnedIn(L)); }
        foreach (var it in Outfit.Rewards(L.key)) { var p = Row(list, "WBP_UniversalRewardEntry"); var th = p.Find("WBP_ItemThumbnail"); th.show = 0; CustomizePage.Tile(th, it); th.Find("TextEquipped").Show(false); p.Find("RewardNameText").Say(it.name); p.Find("AlreadyGrantedImage").Show(QuestLog.TurnedIn(L)); }
        foreach (var k in list.kids) k.d.w = Mathf.Min(130, 740f / list.kids.Count - list.d.gap);
        Show("InteractionButton", QuestLog.Ready(L)); Button("InteractionButton", () => { StationSounds.Play("Play_Quest_RedCoinTimed_Complete", s.transform.position); QuestLog.TurnIn(L); }); s.Dirty();
    }
    static void State(KioskPart p, float part) { var i = p.Find("StateImage"); i.picture = part >= .999f ? "T_RadioButton_Checked" : "T_RadioButton_Unchecked"; i.tint = part >= .999f ? new Color(.35f, 1, .35f) : part > 0 ? Amber : Color.white; }
}
/// Who is on the station and where: you first, then everyone else in the order they came.
public class RosterPage : KioskPage
{
    public bool runners; float next; string was = "";
    public static List<(string name, string at)> Here(bool runners) { var all = new List<(string, string)>(); var g = StationGame.I; if (!runners || StationNet.MyPlace == 1) all.Add((KioskPage.You, g.District)); foreach (var o in StationNet.Others) if (o.here && !o.now.Has(StationNet.Watching) && (!runners || o.now.place == 1)) all.Add((o.name, g.DistrictAt(o.now.eye))); return all; }
    public override void Fill() { Say("TitleText", StationGame.StationName); Show("BackPageButton", false); Show("ForwardPageButton", false); }
    public override void Tick() { if ((next -= Time.deltaTime) > 0) return; next = 1; var all = Here(runners); string at = string.Join("\n", all.Select(x => x.at)), t = string.Join("\n", all.Select(x => x.name)), k = t + at; if (k == was) return; was = k; foreach (var n in new[] { "NameListRichTextBlock", "LocationListRichTextBlock" }) { var p = R.Find(n); p.d.font = 0; p.d.size = 14; p.color = new Color(1, .83f, .12f); } Say("NameListRichTextBlock", t); Say("LocationListRichTextBlock", at); Say("PlayerCountAndPageText", $"Drifters: {all.Count}, Page 1/1"); s.Dirty(); }
}
/// Driftball match finder: keeps you a place in the nearest arena that is free.
public class MatchPage : KioskPage
{
    public override void Fill() { Button("FindMatchButton", () => Find("Driftball")); Button("FindPremiumMatchButton", () => Find("Driftball 4v4")); }
    void Find(string mode) { var m = UnityEngine.Object.FindObjectsByType<ArenaMatch>(FindObjectsSortMode.None).Where(a => a.mode == mode && a.state <= ArenaMatch.State.WaitingToStart).OrderBy(a => (a.transform.position - s.transform.position).sqrMagnitude).FirstOrDefault(); StationGame.I.reserved = m; Say("FoundArenaName", m ? m.Name : "RESERVE AN ARENA SLOT"); s.Dirty(); }
}
/// The station browser: quick travel on its first page, and behind Browse Stations the list of stations with the people on them.
public class TravelPage : KioskPage
{
    KioskPart list; string fleet = ""; int sort, seen = -1, open; bool browsing; StationRooms.Station pick; string shown = "";
    public override void Fill()
    {
        StationRooms.Look(); Button("Button_Start_Browse", () => Page(true)); Button("Button_BackToStart", () => Page(false)); Button("Button_Start_Random", () => { var any = StationRooms.Any("Orion"); if (any != null) StationNet.Go(any); else GameFlow.I?.Go("Orion"); }); foreach (var (b, to) in new[] { ("Shuttle", "Shuttle"), ("Orion", "Orion"), ("Ares", "Ares"), ("Ares_2", "Ares2") }) { string t = to; Show("Button_JoinOffline_" + b, true); Button("Button_JoinOffline_" + b, () => GameFlow.I?.Go(t)); } Show("WeeklyChallengeOverlay", false);
        foreach (var (b, to) in new[] { ("Driftball", "TackleBall"), ("DriftballPro", "4v4"), ("DriftBlitz", "Driftblitz"), ("Parkour", "Parkour"), ("ScrapRun", "Scraprun"), ("Club", "Club"), ("ZDrift", "ZDrift") }) { string t = to; Button("Button_Start_Activity_" + b, () => { if (GameFlow.I && GameFlow.I.At != "Orion") GameFlow.I.Go("Orion", t); else StationGame.I.Travel(t); }); }
        // everyone is on one Photon region and there is no keyboard or headcount per district, so those three stay out
        foreach (var n in new[] { "Button_Region", "Button_District", "Button_Search", "SearchFeedback" }) Show(n, false); Say("NetCLvalue", GameFlow.I ? GameFlow.I.build.ToString() : ""); Button("Button_Refresh", () => { StationRooms.Refresh(); seen = -1; }); Button("Button_Travel", () => { if (pick != null) StationNet.Go(pick); else StationNet.Notice = "Select a station first"; seen = -1; });
        Button("Button_Pop", () => Sorting(2)); Button("Button_AZ", () => Sorting(3)); foreach (var (b, k) in new[] { ("Button_PopHigh", 1), ("Button_PopLow", 2), ("Button_SortAZ", 3), ("Button_SortZA", 4) }) { int to = k; Button(b, () => { sort = to; Sorting(0); seen = -1; }); } Button("Button_Reset", () => { sort = 0; fleet = ""; pick = null; Sorting(0); seen = -1; });
        var fl = R.Find("VerticalBox_Fleets"); if (fl != null) { fl.Clear(); foreach (var n in new[] { "All", "Orion", "Ares", "Ares 2", "Shuttle" }) { string to = n == "All" ? "" : n; var p = KioskPart.Make(KioskBook.I, "WBP_StationBrowserFleetButton", fl); p.Find("TextBlock").Say(n); p.Find("Button_Fleet").click = () => { fleet = to; seen = -1; }; } }
        var at = R.Find("WBP_StationList"); if (at != null) { at.Clear(); list = KioskPart.Box("Stations", "VerticalBox", at); } Page(false);
    }
    void Page(bool browse) { browsing = browse; R.Find("StartAndBrowseSwitcher").active = browse ? 1 : 0; Sorting(0); seen = -1; if (browse) StationRooms.Look(); s.Dirty(); }
    void Sorting(int page) { open = open == page ? 0 : page; var p = R.Find("SortSwitcher"); if (p != null) p.active = open; s.Dirty(); }
    public override void Tick()
    {
        StationRooms.Look(); if (!browsing || list == null) return; string now = (StationNet.In ? StationNet.I.Room : "") + StationNet.Notice + StationRooms.Status; if (seen == StationRooms.Version && now == shown) return; seen = StationRooms.Version; shown = now; Draw();
    }
    void Draw()
    {
        if (pick != null) pick = StationRooms.Of(pick.room); IEnumerable<StationRooms.Station> l = StationRooms.All.Where(x => fleet == "" || x.fleet == fleet); l = sort switch { 1 => l.OrderByDescending(x => x.players), 2 => l.OrderBy(x => x.players), 3 => l.OrderBy(x => x.name, StringComparer.Ordinal), 4 => l.OrderByDescending(x => x.name, StringComparer.Ordinal), _ => l }; list.Clear();
        foreach (var x in l.Take(8)) { var st = x; var p = KioskPart.Make(KioskBook.I, "WBP_StationEntry", list); p.Find("Text_Name").Say(x.name); p.Find("Text_Fleet").Say(x.fleet); p.Find("Text_Pop").Say(StationRooms.Known ? $"{x.players}/{StationNet.Most}" : "-"); p.Find("Text_RadioButton").Show(false); var dot = p.Find("Checkbox_RadioButton"); dot.on = pick == x; dot.toggled = _ => { pick = st; seen = -1; }; p.pressRow = () => { pick = st; seen = -1; }; }
        var here = StationNet.In ? StationRooms.Of(StationNet.I.Room) : null; Say("CurrentStationName", here != null ? here.name : "<not connected>"); Say("StationInformation", pick == null ? "Select a station" : $"{pick.name}\nFleet: {pick.fleet}\nPlayers: {(StationRooms.Known ? pick.players + " of " + StationNet.Most : "?")}\nRegion: {StationNet.Region.ToUpperInvariant()}{(pick == here ? "\nYou are here" : "")}"); Say("JoinInfoText", StationNet.Notice != "" ? StationNet.Notice : StationRooms.Status != "" ? StationRooms.Status : StationRooms.All.Count == 0 ? "No stations are running" : ""); s.Dirty();
    }
    // tests press what a finger would
    public void Pick(string name) { pick = StationRooms.All.First(x => x.name == name); seen = -1; } public bool Browsing => browsing; public int Rows => list == null ? 0 : list.kids.Count;
}
public class ScraprunPage : KioskPage
{
    int last = -1; public override void Fill() { Say("CourseName", "Mystery Course"); foreach (var n in new[] { "RunnerStar1", "RunnerStar2", "ScrapperStar1", "ScrapperStar2" }) Show(n, false); last = -1; Tick(); }
    public override void Tick()
    {
        var g = Scraprun.I; int t = g ? Mathf.CeilToInt(g.clock) : 0, w = g ? g.winner : -1, now = t * 100 + (g ? g.Runners * 10 + g.Scrappers : 0) + (w + 1) * 1000000; if (now == last) return; last = now; Say("MatchTime", $"{t / 60}:{t % 60:00}"); Say("RunnersCount", (g ? g.Runners : 0).ToString()); Say("ScrapperCount", (g ? g.Scrappers : 0).ToString()); foreach (var n in new[] { "RunnerStar1", "RunnerStar2" }) Show(n, w == 0); foreach (var n in new[] { "ScrapperStar1", "ScrapperStar2" }) Show(n, w == 1); s.Dirty();
    }
}
/// The board by the start plates: who is in, against what a prize match needs (20 players, 10 runners, 2 scrappers).
public class MatchStartPage : KioskPage
{
    int last = -1; public override void Fill() { Say("MatchTypeText", "practice round"); foreach (var (w, n) in new[] { ("PlayerCountWidget", 20), ("RunnerCountWidget", 10), ("ScrapperCountWidget", 2) }) { var p = R.Find(w); p?.Find("Number")?.Say(n + "+"); p?.Find("Unit")?.Say(w.StartsWith("Player") ? "players" : w.StartsWith("Runner") ? "runners" : "scrappers"); } Tick(); }
    public override void Tick() { var g = Scraprun.I; int r = g ? g.Runners : 0, k = g ? g.Scrappers : 0; if (r * 10 + k == last) return; last = r * 10 + k; foreach (var (w, v) in new[] { ("PlayerCountWidget", (r + k) / 20f), ("RunnerCountWidget", r / 10f), ("ScrapperCountWidget", k / 2f) }) { var p = R.Find(w)?.Find("ProgessBar"); if (p != null) p.value = v; } s.Dirty(); }
}
/// The screen on a collection quest's beacon, with its leaderboard.
public class BeaconPage : KioskPage
{
    QuestBeacon b; public override void Fill() { b = s.GetComponentInParent<QuestBeacon>(); QuestLog.Changed += Draw; Draw(); } public override void Gone() => QuestLog.Changed -= Draw;
    float shown = -1; public override void Tick() { if (!b || !b.Running && shown < 0) return; float t = b.Running ? Mathf.Floor(b.Left) : -1; if (t == shown) return; shown = t; if (t >= 0) { var p = R.Find("LastText").Show(true); p.Say($"{b.Got} / {b.Total}   {QuestLog.Clock(t)}"); s.Dirty(); } else Draw(); }
    public void Draw()
    {
        if (!b) return; var i = b.Info; bool named = i.title != ""; Say("QuestLineNameText", named ? i.line : i.location); Say("QuestNameAndTaskNumberText", named ? i.quest : "Collection Quest"); var q = R.Find("QuestNameAndTaskNumberText"); q.d.wrap = true; Say("TaskNameText", named ? i.title : "Collection Quest " + i.number); R.Find("TaskNameText").d.wrap = true; if (!named) q.Show(false);
        var best = QuestLog.Best(i.id); float mine = best.Count > 0 ? best[0].time : 1e9f; foreach (var (k, t, pic) in new[] { (1, i.gold, "Gold"), (2, i.silver, "Silver"), (3, i.bronze, "Bronze") }) { var im = R.Find($"Tier{k}Image"); im.parent.Show(t > 0); Say($"Tier{k}Text", $"[{QuestLog.Clock(t)}]"); im.tint = mine <= t ? Color.white : new Color(1, 1, 1, .35f); }
        R.Find("BestText").Show(best.Count > 0).Say(best.Count > 0 ? $"Best: [{QuestLog.Clock(mine)}]" : ""); var last = QuestLog.Recent(i.id); R.Find("LastText").Show(last.Count > 0).Say(last.Count > 0 ? $"Last: [{QuestLog.Clock(last[0].time)}]" : "");
        Say("PlayerNameAndXPText", $"{You}: {QuestLog.XP} XP"); var g = R.Find("GlyphImage"); g.picture = "Glyph_" + b.Glyph; g.tint = Color.white; R.Find("DifficultyImage")?.parent.Show(false);
        Say("RecentTimesText", string.Join("\n", last.Take(8).Select(r => QuestLog.Clock(r.time)))); Say("RecentNamesText", string.Join("\n", last.Take(8).Select(r => You)));
        var top = R.Find("TopTimesBox"); top.Clear(); int n = 0; foreach (var r in QuestLog.Top(i.id, You).Take(10)) { var e = KioskPart.Make(KioskBook.I, "WBP_ChallengeLeaderboardEntry", top); string c = QuestLog.Clock(r.time); e.Find("Rank").Say($"{++n}."); e.Find("Username").Say(r.who); e.Find("Time").Say(c.Substring(0, c.Length - 3)); e.Find("TimeDecimals").Say(c.Substring(c.Length - 3)); } var fr = R.Find("FriendsTimesBox"); fr.Clear(); s.Dirty();
    }
}
