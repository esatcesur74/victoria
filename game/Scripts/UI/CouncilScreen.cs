using Godot;
using Sim.Core;
using Sim.Economy;
using Sim.Politics;
using Sim.Trade;

namespace Victoria.UI;

/// The council of the city. On the left the estates, always in sight, because every page here moves them.
/// Five pages: how the people live, which laws stand, what the scholars know, the great works, and the dangers outside.
public partial class CouncilScreen : Control
{
    public SimState State = null!;
    public Action? Closed;
    public Action<PlayerCommand>? Order;
    /// Whether a page has something to say yet.
    public Func<string, bool> Shown = _ => true;
    /// Opens the building page on a work.
    public Action<string>? Build;

    private static readonly Color Soft = new("d9ccb0"), Rose = new("e58a80"), Leaf = new("b9d19c");
    private static readonly string[] Titles = ["The people", "The laws", "Knowledge", "Great works", "Dangers", "Town hall", "Treasury", "Cabinet", "Lenders"];
    private static readonly string[] Keys = ["people", "law", "study", "great", "danger", "hall", "coffers", "seats", "loans"];
    private static readonly Dictionary<string, string> ClassIcons = new() { ["country"] = "wheat", ["hands"] = "hands", ["masters"] = "anvil" };
    private Control side = null!, main = null!, foot = null!;
    private readonly List<TextItem> tabs = [];
    private int tab;
    private string law = "", study = "";

    private CityWorks Works => State.Works;

    public override void _Ready()
    {
        this.FullRect();
        MouseFilter = MouseFilterEnum.Stop;
        this.Add(Ui.Image("Paintings/event.jpg", true)).FullRect();
        this.Add(Ui.Fill(new Color("120b07", .5f))).FullRect();
        this.Add(Ui.Vignette(.2f, .84f)).FullRect();
        this.Add(Ui.Image("Bands/bottom.png")).Across(826, 134);
        var page = this.Frame(.5f);
        page.Add(Ui.Panel()).At(26, 88, 372, 730);
        page.Add(Ui.Panel()).At(414, 88, 1160, 730);
        side = page.Add(new Control { MouseFilter = MouseFilterEnum.Ignore }).At(60, 120, 306, 664);
        for (var i = 0; i < Titles.Length; i++)
        {
            var n = i;
            var item = page.Add(new TextItem { Text = Titles[i], NormalSize = 20, SelectedSize = 20, NormalAlpha = .65f, RuleSide = 30, RuleOffset = 2 }).At(446 + i * 150, 108, 148, 34);
            item.Pressed += () => { Sound.Play("page_1", -8); tab = n; Refresh(); };
            tabs.Add(item);
        }
        main = page.Add(new Control { MouseFilter = MouseFilterEnum.Ignore }).At(454, 160, 1080, 636);
        foot = page.Add(new Control { MouseFilter = MouseFilterEnum.Ignore }).At(0, 836, 1600, 120);
        var close = page.Add(new TextItem { Text = "×", NormalSize = 30, SelectedSize = 30, NormalColor = Ui.Gold, NormalAlpha = .8f, SelectedFont = "AR",
            RuleOnHover = false, TooltipText = "Close · Esc" }).At(1516, 104, 34, 40);
        close.Pressed += () => Closed?.Invoke();
    }

    /// Opens on a study or a law, or where the page was left.
    public void Open(string kind = "", string id = "")
    {
        if (kind == "study") (tab, study) = (2, id);
        if (kind == "law") (tab, law) = (1, id);
        if (kind == "people") tab = 0;
        if (kind == "danger") tab = 4;
        if (kind == "hall") tab = 5;
        if (kind == "coffers") tab = 6;
        if (kind == "seats") tab = 7;
        if (kind == "loans") tab = 8;
        if (kind == "great") (tab, great) = (3, id == "" ? great : id);
        Refresh();
    }

    public void Refresh()
    {
        if (!IsInsideTree() || !Works.Enabled) return;
        foreach (var box in new[] { side, main, foot }) foreach (var child in box.GetChildren()) { box.RemoveChild(child); child.QueueFree(); }
        var x = 446f;
        for (var i = 0; i < tabs.Count; i++)
        {
            tabs[i].Selected = i == tab;
            tabs[i].Visible = i == tab || Shown(Keys[i]);
            // As wide as its words, so that nine of them fit on one line.
            var wide = Ui.Font("AB").GetStringSize(Titles[i], HorizontalAlignment.Left, -1, 20).X + 8;
            tabs[i].At(x, tabs[i].Position.Y, wide, 34);
            if (tabs[i].Visible) x += wide + 21;
        }
        if (law == "" || CityWorks.AllLaws.All(l => l.Id != law)) law = Works.Debate?.Law ?? "leases";
        if (study == "" && Works.Studying == "" && State.Masters.Now != "") study = "school:" + Sim.Integration.Masteries.Of(State.Masters.Now).Field;
        if (!study.StartsWith("school:") && CityWorks.Studies.All(x => x.Id != study)) study = Works.Studying != "" ? Works.Studying : "spinning";
        FillEstates();
        if (tab == 0) FillPeople(); else if (tab == 1) FillLaws(); else if (tab == 2) FillStudies(); else if (tab == 3) FillGreat(); else if (tab == 4) FillDangers(); else if (tab == 5) FillHall(); else if (tab == 6) FillCoffers(); else if (tab == 7) FillSeats(); else FillLoans();
        FillFoot();
    }

    // ---- left: the estates -------------------------------------------------------------------------

    private void FillEstates()
    {
        side.Add(Ui.Text("The estates", "AB", 23, Ui.Cream)).At(0, 0, 300, 32);
        var at = tab == 1 ? CityWorks.LawOf(law) : null;
        side.Add(Ui.Text(at is null ? "What they think of you, and what weighs on them" : "How they stand to the law on the table", "AI", 14, Ui.Dim)).At(0, 32, 306, 20);
        var y = 62f;
        var ids = State.Estates.Keys.OrderByDescending(e => Works.Share(State, e)).ToArray();
        var step = Math.Min(118f, 600f / Math.Max(1, ids.Length));
        foreach (var id in ids)
        {
            var e = State.Estates[id];
            var row = side.Add(new Control { MouseFilter = MouseFilterEnum.Pass, TooltipText = Weighs(id) }).At(0, y, 306, step - 6);
            var tone = e.Satisfaction < 35 ? Rose : e.Satisfaction >= 60 ? Leaf : Ui.Gold;
            row.Add(new Medallion { Picture = Ui.Tex($"Portraits/{Lexicon.Portrait(id)}.png"), Ring = tone }.At(0, 6, 56, 56));
            row.Add(Ui.Text(Lexicon.Estate(id, State.Defs), "AB", 18, Ui.Cream)).At(70, 0, 176, 26);
            row.Add(Ui.Text($"{e.Satisfaction:0}", "AB", 22, tone, 1, HorizontalAlignment.Right)).At(246, -3, 56, 30);
            row.Add(new Bar { Share = (float)(e.Satisfaction / 100), Low = e.Satisfaction < 35, Middling = e.Satisfaction < 60 }).At(70, 30, 232, 6);
            row.Add(Ui.Text($"{Works.Share(State, id) * 100:0}% of the council", "FR", 13, Ui.Dim)).At(70, 42, 140, 18);
            if (at is not null)
            {
                var stance = Works.Stance(id, at);
                var quiet = Works.Debate is { } d && d.Law == at.Id && d.Quiet.Contains(id);
                row.Add(Ui.Text(quiet ? "bought" : stance > 0 ? $"for it  +{stance}" : stance < 0 ? $"against  −{-stance}" : "no opinion", "FS", 14, quiet ? Ui.Gold : stance > 0 ? Leaf : stance < 0 ? Rose : Ui.Dim, 1, HorizontalAlignment.Right)).At(200, 42, 102, 18);
            }
            else
            {
                var way = EstateSystem.Target(State, id) - e.Satisfaction;
                row.Add(Ui.Text(way > 1.5 ? "warming" : way < -1.5 ? "cooling" : "steady", "FS", 14, way > 1.5 ? Leaf : way < -1.5 ? Rose : Ui.Dim, 1, HorizontalAlignment.Right)).At(200, 42, 102, 18);
            }
            y += step;
        }
    }

    /// What the last decisions left behind, for the tooltip.
    private string Weighs(string id)
    {
        var marks = State.Echo.Marks.Where(m => m.Estate == id && m.Until > State.Week).OrderByDescending(m => Math.Abs(m.Points)).ThenByDescending(m => m.Until).Take(6)
            .Select(m => $"{(m.Points > 0 ? "+" : "−")}{Math.Abs(m.Points)}  {Mark(m.Key)}, {Weeks(m.Until - State.Week)} more");
        var laws = Works.InForce.Values.Select(CityWorks.LawOf).Select(l => (l.Title, Points: l.Likes.Where(x => Works.Local(x.Estate) == id).Sum(x => x.Points))).Where(x => x.Points != 0)
            .Select(x => $"{(x.Points > 0 ? "+" : "−")}{Math.Abs(x.Points)}  the law: {x.Title}");
        var pacts = State.Abroad.Pacts.SelectMany(p => Sim.Trade.ForeignMarkets.KindOf(p.Kind).Likes.Where(l => Works.Local(l.Estate) == id).Select(l => $"{(l.Points > 0 ? "+" : "−")}{Math.Abs(l.Points)}  the treaty with {Sim.Trade.ForeignMarkets.Get(p.With).Name}"));
        var stones = Works.Sites.Where(x => x.DoneWeek > 0).SelectMany(x => CityWorks.GreatOf(x.Id).Likes.Where(l => Works.Local(l.Estate) == id).Select(l => $"{(l.Points > 0 ? "+" : "−")}{Math.Abs(l.Points)}  {Works.GreatTitle(CityWorks.GreatOf(x.Id)).ToLowerInvariant()}"));
        string[] table = [.. new[] { (Points: State.Ministries.Opinion(State, id), Why: State.Ministries.Regime switch { "own" => "your own men in every seat", "monopoly" when id != State.Ministries.Ruler => "one estate holds the cabinet", _ => "seats in the cabinet" }),
            (Points: State.Loans.Opinion(State, id), Why: "a right they took for a debt") }.Where(x => x.Points != 0).Select(x => $"{(x.Points > 0 ? "+" : "−")}{Math.Abs(x.Points)}  {x.Why}")];
        var memory = State.Dangers.Opinion(State, id) is not 0 and var held ? new[] { $"{(held > 0 ? "+" : "−")}{Math.Abs(held)}  how the last danger ended" } : [];
        var deeds = State.Coffers.Done.Select(Sim.Integration.Coffers.Of).SelectMany(d => d.Likes.Where(l => Works.Local(l.Estate) == id).Select(l => $"{(l.Points > 0 ? "+" : "−")}{Math.Abs(l.Points)}  {Works.Say(d.Title).ToLowerInvariant()}"));
        var all = laws.Concat(memory).Concat(table).Concat(deeds).Concat(stones).Concat(pacts).Concat(marks).ToArray();
        return all.Length == 0 ? "Nothing you decided lately weighs on them." : "What you decided weighs on them:\n" + string.Join("\n", all);
    }

    private static string Mark(string key)
    {
        var parts = key.Split(':');
        return parts[0] switch
        {
            "build" => $"you built: {BuildScreen.WorkName(parts[1])}",
            "law" => "the last word in the council", "pledge" => "your pledge", "city_patron" => "a friend you chose in another town",
            "abroad" => $"your dealings with {(ForeignMarkets.Countries.FirstOrDefault(c => c.Id == parts[1])?.Name ?? "a country")}",
            "rival" => $"what you did to {Sim.Trade.ForeignMarkets.TownsOf.Values.SelectMany(x => x).FirstOrDefault(x => x.Id == parts[1])?.Name ?? "a rival city"}",
            "aftermath" => "what you made of an old decision",
            "pain" => "how you met the growing of the city",
            "standing" => "letters left to a clerk",
            "shops" => "who runs the city's trades",
            "outskirts" => "who builds outside the walls",
            "straits" => "how you got out of debt",
            "age" => "how you met the times", "mastery" => "the schools of the city", "term" => "what you promised for your office", "lender" => "money you borrowed from an estate", "ministry" => "who sits in your cabinet",
            "dues" => "how you raise the city's own money",
            "ground" => "what you did for the ground under the city", "danger" => "how you met a danger", "ready" => $"the {(Sim.Integration.Dangers.All.FirstOrDefault(d => d.Id == parts[1])?.Guard ?? "guard").ToLowerInvariant()}",
            "coffers" => parts[1] switch { "crown" => "what you gave the capital", "country" => "your answer to a loan", "soldiers" => "the men in the courtyard", "poor" => "the people on the steps", _ => "a visitor to the treasury" },
            "crack" => "a crack in a great wall", "great" => $"the building of {(CityWorks.GreatWorks.FirstOrDefault(w => w.Id == parts[1])?.Title ?? "a great work").ToLowerInvariant()}",
            "schools" => "the schools", "study" => "what the scholars study", "crews" => "the building crews", "trade_close" => "a trade was closed",
            "guild_rate" => "the guild levy", "borrow" or "term_credit" => "a loan", "office" => "an office was filled", "agent" => "your agents", "diplomacy" => "a treaty",
            "bread_priority" => "who gets bread first", "endow" => "a school of the vakıf", "houses" => "the merchant houses",
            _ => "a decision of yours",
        };
    }

    // ---- the people --------------------------------------------------------------------------------

    private void FillPeople()
    {
        for (var i = 0; i < Works.Classes.Count; i++) FillClass(i * 366, Works.Classes[i]);
        if (Works.Classes.Count == 0) main.Add(Ui.Text("The first week has not passed yet.", "AI", 17, Ui.Dim)).At(0, 20, 600, 26);
        var y = 424f;
        main.Add(BuildScreen.Caps("What moves in the streets")).At(0, y, 500, 16);
        var card = BuildScreen.Card(main, new(0, y + 26, 1080, 176), true);
        if (Works.Demand is { } demand)
        {
            var wish = CityWorks.LawOf(demand.Law);
            card.Add(BuildScreen.Disc("warning", 62, true)).At(24, 26);
            card.Add(Ui.Text(Works.Say($"{CityWorks.ClassDefOf(demand.Class).Title} demand: {wish.Title}"), "AB", 23, Ui.Cream)).At(108, 18, 720, 32);
            card.Add(BuildScreen.Rich(Works.Say(wish.Text) + $" In [color=#{Rose.ToHtml(false)}]{Weeks(Math.Max(1, demand.Deadline - State.Week))}[/color] they lay down their tools.", 15, 900, Soft)).At(108, 52, 920, 44);
            var x = 108f;
            foreach (var (answer, text) in new[] { ("grant", "Take it to the council"), ("coins", $"Hand out {Works.CoinsCost(State, demand.Class):N0} akçe"), ("guard", "Send the guard") })
            {
                var why = Works.DemandBlocker(State, answer);
                var go = card.Add(new GoldButton { Text = text, Disabled = why is not null, TooltipText = why ?? (answer == "guard" ? "They go home and never forget it. Your name suffers." : answer == "grant" ? "If the council throws it out they will be angrier than now." : "Their anger falls, their wish stays.") }).At(x, 112, 288, 44);
                go.Pressed += () => Order?.Invoke(new("law", Choice: answer));
                x += 302;
            }
            return;
        }
        var strikes = Works.Classes.Where(c => c.StrikeUntil > State.Week).ToArray();
        var restless = Works.Classes.MaxBy(c => c.Anger);
        card.Add(BuildScreen.Disc(strikes.Length > 0 ? "warning" : "bell", 62, strikes.Length > 0)).At(24, 26);
        card.Add(Ui.Text(strikes.Length > 0 ? Works.Say($"{CityWorks.ClassDefOf(strikes[0].Id).Title} have stopped work") : restless is { Anger: >= .25 } ? Works.Say($"{CityWorks.ClassDefOf(restless.Id).Title} grumble in the coffeehouses") : "The streets are quiet", "AB", 23, Ui.Cream)).At(108, 24, 900, 32);
        card.Add(BuildScreen.Rich(strikes.Length > 0 ? $"For {Weeks(strikes[0].StrikeUntil - State.Week)} more, little more than half of their work is done."
            : "A class whose life falls below what it is used to, that goes hungry or finds no work, grows angry. At forty it gathers and asks for a law. Unanswered, it stops work.", 15, 900, Soft)).At(108, 60, 920, 60);
    }

    private void FillClass(float x, CityClass c)
    {
        var def = CityWorks.ClassDefOf(c.Id);
        var card = BuildScreen.Card(main, new(x, 6, 348, 396), true);
        card.Add(BuildScreen.Disc(ClassIcons.GetValueOrDefault(c.Id, "people"), 60, c.Anger >= CityWorks.Restless)).At(18, 18);
        var title = card.Add(Ui.Text(Works.Say(def.Title), "AB", 20, Ui.Cream, 1, HorizontalAlignment.Left, 0, false));
        title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        title.At(92, 14, 244, 50);
        card.Add(Ui.Text($"{CityWorks.PeopleOf(State, c.Id):N0} people", "AI", 15, Ui.Dim)).At(92, 62, 240, 20);
        card.Add(BuildScreen.Caps("How they live")).At(18, 100, 200, 16);
        var up = c.Living - c.LastLiving;
        card.Add(Ui.Text(CityWorks.LivingWord(c.Living), "AB", 25, Ui.Cream)).At(18, 116, 200, 34);
        card.Add(Ui.Text(Math.Abs(up) < 1 ? "as a year ago" : (up > 0 ? $"+{up:0}" : $"−{-up:0}") + (State.Week < 52 ? " since you came" : " in a year"), "FS", 14, up >= 1 ? Leaf : up <= -1 ? Rose : Ui.Dim, 1, HorizontalAlignment.Right)).At(180, 126, 150, 20);
        card.Add(new UsedBar { Now = (float)c.Living, Used = (float)c.Used, MouseFilter = MouseFilterEnum.Pass, TooltipText = "The mark shows the life they are used to. Below it they grow angry." }).At(18, 156, 312, 16);
        card.Add(BuildScreen.Caps("Their temper")).At(18, 192, 200, 16);
        var hot = c.Anger >= .25;
        card.Add(Ui.Text(CityWorks.AngerWord(c.Anger), "AB", 25, hot ? Rose : Ui.Cream)).At(18, 208, 200, 34);
        card.Add(Ui.Text($"{c.Anger * 100:0} of 100", "FS", 14, hot ? Rose : Ui.Dim, 1, HorizontalAlignment.Right)).At(180, 218, 150, 20);
        card.Add(new Bar { Share = (float)c.Anger, Low = true }).At(18, 248, 312, 7);
        var y = 272f;
        void Fact(string icon, string text, Color tone)
        {
            card.Add(Ui.Image($"Icons/{icon}.png")).At(18, y, 18, 18);
            card.Add(Ui.Text(text, "FR", 14, tone)).At(46, y - 1, 290, 20);
            y += 26;
        }
        Fact("trowel", c.Idle > .05 ? $"{c.Idle * 100:0}% of them find no work" : "all of them find work", c.Idle > .05 ? Rose : Leaf);
        Fact("bread", c.Living < c.Used - 2 ? $"used to a better life: {c.Used:0}, now {c.Living:0}" : "live as well as they are used to", c.Living < c.Used - 2 ? Rose : Leaf);
        if (c.Scar > 0) Fact("tower", "they remember the guard", Rose);
        var estate = Works.Local(def.Estate);
        if (State.Estates.ContainsKey(estate) && CityWorks.AngerOpinion * c.Anger >= 1) Fact("hands", $"their anger costs you {CityWorks.AngerOpinion * c.Anger:0} with {Lexicon.Estate(estate, State.Defs)}", c.Anger > .1 ? Rose : Ui.Dim);
    }

    // ---- the laws ----------------------------------------------------------------------------------

    private void FillLaws()
    {
        for (var i = 0; i < CityWorks.Topics.Length; i++)
        {
            var topic = CityWorks.Topics[i];
            var y = 6 + i * 62f;
            var now = Works.Current(topic.Id);
            main.Add(BuildScreen.Disc(topic.Icon, 40, false)).At(0, y + 5);
            main.Add(Ui.Text(topic.Title, "AB", 18, Ui.Cream)).At(52, y + 12, 160, 26);
            for (var n = 0; n < topic.Laws.Length; n++)
            {
                var l = topic.Laws[n];
                var inForce = l == now;
                var debated = Works.Debate?.Law == l.Id;
                var tile = main.Add(new WorkTile { Chosen = l.Id == law, Share = debated ? (float)Math.Clamp(Works.Debate!.Progress / 100, 0, 1) : -1 }).At(216 + n * 290, y, 280, 52);
                tile.Pressed += () => { Sound.Play("slip", -6); law = l.Id; Refresh(); };
                if (inForce) tile.Add(new Ornament { Paint = o => o.DrawDiamond(new(18, 26), 13, Ui.Gold) }).FullRect();
                tile.Add(Ui.Text(Works.Say(l.Title), "AB", 17, Ui.Cream, inForce || l.Id == law ? 1 : .72f)).At(36, 5, 240, 24);
                tile.Add(Ui.Text(inForce ? l.Forever ? "the law, for ever" : "the law today" : debated ? $"before the council, {Math.Max(0, Works.Debate!.Progress):0}%" : now.Forever ? "closed for ever" : l.Forever ? "cannot be undone" : "possible", "FR", 12,
                    inForce || debated ? Ui.Gold : l.Forever && !now.Forever ? Rose : Ui.Dim, inForce || debated ? 1 : .8f)).At(36, 29, 240, 16);
            }
        }
        FillLaw(CityWorks.LawOf(law));
    }

    private void FillLaw(CityLaw l)
    {
        var card = BuildScreen.Card(main, new(0, 390, 1080, 236), true);
        card.Add(Ui.Text(Works.Say(l.Title), "AB", 27, Ui.Cream)).At(24, 16, 520, 36);
        card.Add(BuildScreen.Rich(Works.Say(l.Text), 15, 560, Soft)).At(24, 54, 570, 66);
        var moved = State.Estates.Keys.Select(e => new Reaction(e, Works.Stance(e, l))).Where(r => r.Points != 0).OrderByDescending(r => r.Points).ToArray();
        if (moved.Length > 0) card.Add(EchoChips.Of(State, moved, 34)).At(24, 124, 560, 40);
        var x = 640f;
        card.Add(new Ornament { Paint = o => o.DrawLine(new(x - 24, 22), new(x - 24, 214), Ui.RuleColor.A(.3f), Ui.Hair) }).FullRect();
        var now = Works.Current(l.Topic) == l;
        var motion = Works.Debate is { } d && d.Law == l.Id ? d : null;
        var pace = Works.Pace(State, l);
        if (now)
        {
            card.Add(Ui.Text("This is the law today", "AB", 21, Ui.Gold)).At(x, 24, 400, 30);
            card.Add(BuildScreen.Rich(l.Forever ? "What was given cannot be taken back." : "Another law of the same row takes its place when the council passes it.", 15, 400, Ui.Dim)).At(x, 58, 410, 60);
            return;
        }
        var weeks = pace > .1 ? (int)Math.Ceiling((100 - (motion?.Progress ?? 0)) / pace) : 0;
        var verdict = pace <= .1 ? "The council will throw it out" : weeks > CityWorks.LawPatience ? "The council will tire of it first" : motion is null ? $"It would pass in about {Weeks(weeks)}" : $"It passes in about {Weeks(weeks)}";
        card.Add(Ui.Text(verdict, "AB", 21, pace <= .1 || weeks > CityWorks.LawPatience ? Rose : Ui.Cream)).At(x, 18, 420, 30);
        if (motion is null)
        {
            var why = Works.LawBlocker(State, l.Id);
            card.Add(BuildScreen.Rich(why is not null ? Works.Say(why) : (l.Forever ? $"[color=#{Rose.ToHtml(false)}][b]There is no way back from this law.[/b][/color] " : "") + "The stronger the estates behind it, the faster it moves. A year of rest follows every law.", 15, 410, Ui.Dim)).At(x, 52, 414, 70);
            var go = card.Add(new GoldButton { Text = "Bring it before the council", Disabled = why is not null }).At(x, 172, 414, 46);
            go.Pressed += () => Order?.Invoke(new("law", Choice: $"propose:{l.Id}"));
            return;
        }
        card.Add(new Bar { Share = (float)Math.Clamp(motion.Progress / 100, 0, 1), Gold = true }).At(x, 56, 414, 9);
        card.Add(Ui.Text($"{Math.Max(0, motion.Progress):0}% won, {(pace >= 0 ? "+" : "−")}{Math.Abs(pace):0.#} a week", "FS", 13, Ui.Gold)).At(x, 70, 300, 18);
        var y = 96f;
        foreach (var e in State.Estates.Keys.Where(e => Works.Stance(e, l) < 0 && !motion.Quiet.Contains(e)).OrderByDescending(e => Works.Share(State, e)).Take(2))
        {
            var why = Works.QuietBlocker(State, e);
            var hush = card.Add(new GlowRow { Disabled = why is not null, TooltipText = why ?? "They take the money and stay away from the council." }).At(x, y, 414, 34);
            hush.Pressed += () => Order?.Invoke(new("law", Choice: $"quiet:{e}"));
            hush.Add(new Medallion { Picture = Ui.Tex($"Portraits/{Lexicon.Portrait(e)}.png"), Ring = Ui.RuleColor }.At(4, 4, 26, 26));
            hush.Add(Ui.Text($"Buy the silence of {Lexicon.Estate(e, State.Defs)}", "AR", 17, Ui.Cream, why is null ? 1 : .5f)).At(40, 5, 270, 24);
            hush.Add(Ui.Text($"{Works.QuietCost(State, e):N0} akçe", "FS", 13, Ui.Gold, why is null ? 1 : .5f, HorizontalAlignment.Right)).At(300, 9, 106, 18);
            y += 36;
        }
        var early = Works.PressBlocker(State);
        var press = card.Add(new GoldButton { Text = "Press it through", Disabled = early is not null, TooltipText = early ?? $"It becomes law now. You lose {CityWorks.PressReputation:0} reputation, and those against it hold it against you for three years." }).At(x, 174, 254, 44);
        press.Pressed += () => Order?.Invoke(new("law", Choice: "press"));
        var back = card.Add(new GoldButton { Text = "Withdraw it" }).At(x + 264, 174, 150, 44);
        back.Pressed += () => Order?.Invoke(new("law", Choice: "withdraw"));
    }

    // ---- knowledge ---------------------------------------------------------------------------------

    private void FillStudies()
    {
        for (var i = 0; i < CityWorks.Fields.Length; i++)
        {
            var field = CityWorks.Fields[i];
            var list = CityWorks.Studies.Where(x => x.Field == field.Id).ToArray();
            var x = i * 273f;
            main.Add(Ui.Image($"Icons/{field.Icon}.png")).At(x + 2, 6, 24, 24);
            main.Add(Ui.Text(field.Title, "AB", 19, Ui.Cream)).At(x + 36, 4, 160, 28);
            main.Add(Ui.Text($"{list.Count(s => Works.Known.Contains(s.Id))} of {list.Length}", "FR", 13, Ui.Dim, 1, HorizontalAlignment.Right)).At(x + 190, 10, 70, 18);
            // The school of the field stands under its studies, so a long list is set a little closer.
            var step = list.Length > 8 ? 38 : 42;
            for (var n = 0; n < list.Length; n++)
            {
                var s = list[n];
                var known = Works.Known.Contains(s.Id);
                var busy = Works.Studying == s.Id;
                var why = known ? null : Works.StudyBlocker(State, s.Id);
                var cost = Works.StudyCost(State, s);
                var got = Works.Learned.GetValueOrDefault(s.Id);
                var tile = main.Add(new WorkTile { Chosen = s.Id == study, Share = busy || got > 0 && !known ? (float)Math.Clamp(got / cost, 0, 1) : -1 }).At(x, 40 + n * step, 262, step - 4);
                tile.Pressed += () => { Sound.Play("slip", -6); study = s.Id; Refresh(); };
                tile.Add(new Ornament
                {
                    Paint = o =>
                    {
                        var c = new Vector2(18, 19);
                        o.DrawArc(c, 7.5f, 0, Mathf.Tau, 32, known ? Leaf : busy ? Ui.Gold : Ui.RuleColor.A(why is null ? .9f : .4f), 1.5f, true);
                        if (known) o.DrawPolyline([c + new Vector2(-3.5f, 0), c + new Vector2(-1, 3), c + new Vector2(4, -3.5f)], Leaf, 1.8f, true);
                        if (busy) o.DrawCircle(c, 3.6f, Ui.Gold);
                    }
                }).FullRect();
                tile.Add(Ui.Text(Works.Say(s.Title), "AB", 15, known ? Leaf : Ui.Cream, known || busy || why is null ? 1 : .5f)).At(36, 8, 170, 22).ClipText = true;
                tile.Add(Ui.Text(known ? "known" : why is not null && !busy ? "later" : Weeks((int)Math.Ceiling((cost - got) / Works.Thought(State))), "FR", 12, busy ? Ui.Gold : Ui.Dim, 1, HorizontalAlignment.Right)).At(192, 11, 62, 16);
            }
            SchoolTile(field.Id, x, 42 + list.Length * step, step - 4);
        }
        if (study.StartsWith("school:")) FillField(study[7..]); else FillStudy(CityWorks.StudyOf(study));
        FillSchools();
    }

    private void FillStudy(Study s)
    {
        var card = BuildScreen.Card(main, new(0, 426, 700, 200), true);
        var known = Works.Known.Contains(s.Id);
        card.Add(Ui.Text(Works.Say(s.Title), "AB", 25, Ui.Cream)).At(22, 12, 420, 34);
        card.Add(BuildScreen.Rich(Works.Say(s.Text), 15, 420, Soft)).At(22, 46, 430, 44);
        var x = 22f;
        foreach (var w in s.Works)
        {
            var door = card.Add(new GlowRow { TooltipText = $"Show: {BuildScreen.WorkName(w)}", CustomMinimumSize = new(40, 40) }).At(x, 98, 44, 44);
            door.Add(BuildScreen.Disc(BuildScreen.WorkIcon(w), 40, false)).At(2, 2);
            door.Pressed += () => Build?.Invoke(w);
            x += 50;
        }
        if (s.Works.Length > 0) card.Add(Ui.Text(string.Join(", ", s.Works.Select(BuildScreen.WorkName)), "FR", 13, Ui.Dim)).At(x + 6, 110, 440 - x, 18).ClipText = true;
        else card.Add(Ui.Text(s.Ways.Length > 0 ? "Opens a new way of working, on the building page" : "Works on the whole city", "FR", 13, Ui.Gold)).At(22, 104, 420, 18);
        if (s.Needs.Length > 0) card.Add(Ui.Text("After: " + string.Join(", ", s.Needs.Select(n => CityWorks.StudyOf(n).Title)), "FR", 13, s.Needs.All(Works.Known.Contains) ? Leaf : Rose)).At(22, 154, 440, 18);
        card.Add(EchoChips.Of(State, Echo.Says(State, new("study", s.Id)), 22)).At(22, 172, 300, 24);

        card.Add(new Ornament { Paint = o => o.DrawLine(new(468, 20), new(468, 180), Ui.RuleColor.A(.3f), Ui.Hair) }).FullRect();
        if (known) { card.Add(Ui.Text("The city knows this", "AB", 19, Leaf)).At(486, 20, 200, 28); return; }
        var why = Works.StudyBlocker(State, s.Id);
        var weeks = (int)Math.Ceiling((Works.StudyCost(State, s) - Works.Learned.GetValueOrDefault(s.Id)) / Works.Thought(State));
        card.Add(Ui.Text(Weeks(weeks), "AB", 24, Ui.Cream)).At(486, 14, 200, 32);
        var teacher = CityWorks.TeacherOf(State, s);
        var could = s.Teachers.Where(t => State.Abroad.Of(t) is not null).Select(t => $"{ForeignMarkets.Get(t).Name} {ForeignMarkets.Standing(State, t)}").ToArray();
        card.Add(BuildScreen.Rich(teacher != "" ? $"[color=#{Leaf.ToHtml(false)}]{ForeignMarkets.Get(teacher).Name} has sent a teacher.[/color] A third less time."
            : could.Length == 0 ? "Nobody abroad could teach it." : $"A teacher comes from {CityWorks.TeacherStanding} standing: {string.Join(", ", could)}.", 13, 196, Ui.Dim)).At(486, 48, 200, 76);
        var go = card.Add(new GoldButton { Text = Works.Studying == s.Id ? "Under study" : "Study this", Disabled = why is not null, TooltipText = why is null ? "" : Works.Say(why) }).At(486, 138, 194, 44);
        go.Pressed += () => Order?.Invoke(new("study", s.Id));
    }

    private void FillSchools()
    {
        var card = BuildScreen.Card(main, new(716, 426, 364, 200), true);
        card.Add(BuildScreen.Caps("The schools")).At(20, 18, 200, 16);
        card.Add(Ui.Text(Works.Schools == 0 ? "No scholars in pay" : Works.Schools == 1 ? "One school" : $"{Works.Schools} schools", "AB", 22, Ui.Cream)).At(20, 34, 260, 32);
        card.Add(new Ornament
        {
            Paint = o => { for (var i = 0; i < CityWorks.MostSchools; i++) o.DrawDiamond(new(268 + i * 22, 50), 13, i < Works.Schools ? Ui.Gold : new Color("6d5d45", .5f)); }
        }).FullRect();
        var paper = Works.CareOf("use:paper");
        card.Add(BuildScreen.Rich($"They learn [b]{Works.Thought(State):0.0}[/b] a week. [b]{paper * 100:0}%[/b] of the paper they need reaches them{(paper < .6 ? $", and without it they are [color=#{Rose.ToHtml(false)}]slow[/color]. Paper comes only from abroad" : "")}.", 14, 322, Soft)).At(20, 70, 326, 64);
        for (var i = 0; i < 2; i++)
        {
            var change = i == 0 ? 1 : -1;
            var why = Works.SchoolBlocker(State, change);
            var go = card.Add(new GoldButton { Text = i == 0 ? $"Open one, {CityWorks.SchoolCost:N0} akçe" : "Close one", Disabled = why is not null, TooltipText = why ?? (i == 0 ? $"{CityWorks.SchoolWage:0} akçe a week after that" : $"Saves {CityWorks.SchoolWage:0} akçe a week") }).At(i == 0 ? 20 : 242, 140, i == 0 ? 214 : 102, 42);
            go.Pressed += () => Order?.Invoke(new("study", "schools", change));
        }
    }

    // ---- the band below ------------------------------------------------------------------------------

    private void FillFoot()
    {
        var x = 60f;
        void Fact(string icon, string title, string text, Color tone, int to)
        {
            var item = foot.Add(new GlowRow { Strength = .1f }).At(x, 18, 356, 60);
            item.Pressed += () => { tab = to; Refresh(); };
            item.Add(BuildScreen.Disc(icon, 40, tone == Rose)).At(8, 10);
            item.Add(Ui.Text(title, "AB", 17, Ui.Cream)).At(60, 8, 290, 24);
            item.Add(Ui.Text(text, "FR", 13, tone)).At(60, 33, 290, 18);
            x += 374;
        }
        var unrest = Works.Unrest(State);
        Fact("people", "The mood of the city", unrest > .3 ? "angry; families stay away" : unrest > .12 ? "restless" : "calm", unrest > .3 ? Rose : unrest > .12 ? Ui.Gold : Leaf, 0);
        Fact("gavel", "Before the council", Works.Debate is { } d ? $"{CityWorks.LawOf(d.Law).Title}, {Math.Max(0, d.Progress):0}% won" : State.Week < Works.NextLaw ? $"rests for {Weeks(Works.NextLaw - State.Week)}" : "no law; one can be brought now", Works.Debate is null && State.Week >= Works.NextLaw ? Ui.Gold : Ui.Dim, 1);
        Fact("book", "The scholars", State.Masters.Now != "" ? Sim.Integration.Masteries.Of(State.Masters.Now).Title : Works.Studying != "" ? $"{CityWorks.StudyOf(Works.Studying).Title}" : "they choose a study this week", Ui.Gold, 2);
        Fact("tower", "What the estates remember", State.Echo.Marks.Count == 0 ? "nothing yet" : $"{State.Echo.Marks.Select(m => m.Key).Distinct().Count()} of your decisions", Ui.Dim, tab);
    }

    private static string Weeks(int weeks) => weeks == 1 ? "1 week" : $"{Math.Max(0, weeks)} weeks";
}

/// How a class lives now, with a mark at the life it is used to.
public partial class UsedBar : Control
{
    public float Now, Used;

    public override void _Draw()
    {
        var (w, h) = (Size.X, 8f);
        const float y = 4;
        DrawRect(new Rect2(0, y, w, h), new Color(1, 1, 1, .09f));
        var (a, b) = Now < 35 ? (new Color("8c322d"), new Color("d0685e")) : Now < 60 ? (new Color("8c6b3d"), new Color("d8b46a")) : (new Color("7f9a64"), new Color("a9c58c"));
        var end = w * Math.Clamp(Now / 100, 0, 1);
        DrawPolygon([new(0, y), new(end, y), new(end, y + h), new(0, y + h)], [a, b, b, a]);
        var mark = w * Math.Clamp(Used / 100, 0, 1);
        DrawLine(new(mark, 0), new(mark, 16), Ui.Cream, 2);
        DrawDiamondAt(new(mark, 0));
    }

    private void DrawDiamondAt(Vector2 c) => this.DrawDiamond(c, 7, Ui.Cream);
}
