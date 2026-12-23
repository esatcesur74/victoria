using Godot;
using Sim.Core;
using Sim.Economy;
using Sim.Politics;
using Sim.Trade;

namespace Victoria.UI;

/// The great works: three questions, two answers to each, and only one of them can ever be built.
public partial class CouncilScreen
{
    /// Opens the market abroad on a good.
    public Action<string>? Abroad;
    private string great = "";

    private void FillGreat()
    {
        if (great == "" || CityWorks.GreatWorks.All(w => w.Id != great)) great = Works.OpenSite?.Id ?? "harbour";
        for (var i = 0; i < CityWorks.GreatQuestions.Length; i++)
        {
            var q = CityWorks.GreatQuestions[i];
            var x = i * 366f;
            main.Add(Ui.Text(q.Title, "AB", 18, Ui.Cream)).At(x, 0, 350, 26);
            main.Add(Ui.Text(q.Text, "AI", 14, Ui.Dim)).At(x, 25, 350, 20);
            var pair = CityWorks.GreatWorks.Where(w => w.Question == q.Id).ToArray();
            for (var n = 0; n < pair.Length; n++) GreatTile(pair[n], new(x, 52 + n * 128, 348, 112), pair[1 - n]);
            main.Add(new Ornament { Paint = o => { o.DrawLine(new(20, 8), new(150, 8), Ui.RuleColor.A(.3f), Ui.Hair); o.DrawLine(new(198, 8), new(328, 8), Ui.RuleColor.A(.3f), Ui.Hair); } }).At(x, 164, 348, 16);
            main.Add(Ui.Text("or", "AI", 15, Ui.Gold, 1, HorizontalAlignment.Center)).At(x + 150, 161, 48, 20);
        }
        FillGreatCard(CityWorks.GreatOf(great));
    }

    private void GreatTile(GreatWork w, Rect2 at, GreatWork other)
    {
        var site = Works.SiteOf(w.Id);
        var lost = site is null && Works.SiteOf(other.Id) is not null;
        var tile = main.Add(new WorkTile { Chosen = w.Id == great, Share = site is { DoneWeek: 0 } ? (float)Progress(site) : -1 }).At(at.Position.X, at.Position.Y, at.Size.X, at.Size.Y);
        tile.Pressed += () => { Sound.Play("slip", -6); great = w.Id; Refresh(); };
        tile.Add(new GreatDrawing { Work = w.Id == "harbour" && Works.Inland ? "road" : w.Id, Built = site is null ? 0 : (float)Progress(site), Lost = lost }).At(172, 10, 166, 84);
        tile.Add(Ui.Text(Works.GreatTitle(w), "AB", 18, lost ? Ui.Dim : Ui.Cream, lost ? .6f : 1)).At(14, 10, 200, 26);
        var why = Works.GreatBlocker(State, w.Id);
        var (text, tone) = lost ? ("closed for ever", Rose) : site is { DoneWeek: > 0 } ? (site.Crack == "hide" ? "stands, with a hidden crack" : "stands", Leaf)
            : site is { Left: > 0 } ? (CityWorks.StageNames[site.Stage].ToLowerInvariant(), Ui.Gold) : site is not null ? ("waits for your order", Rose)
            : why is null ? ("can begin", Leaf) : !Works.Knows(w.Study) ? ("needs a study", Ui.Dim) : ("not yet", Ui.Dim);
        tile.Add(Ui.Text(text, "FS", 14, tone)).At(14, 40, 170, 20);
        if (!lost && site is not { DoneWeek: > 0 }) tile.Add(Ui.Text($"{Works.GreatWhole(w.Id):N0} akçe", "FR", 13, Ui.Dim)).At(14, 62, 160, 18);
        if (site is { DoneWeek: > 0 }) tile.Add(Ui.Text($"since {State.StartYear + (site.DoneWeek - 1) / 52}", "FR", 13, Ui.Dim)).At(14, 62, 160, 18);
    }

    private static double Progress(GreatSite x) => x.DoneWeek > 0 ? 1 : Math.Clamp((x.Stage + (x.Left > 0 ? 1 - Math.Min(1, x.Left / CityWorks.StageWeeks) : 0)) / CityWorks.GreatStages, 0, 1);

    private void FillGreatCard(GreatWork w)
    {
        var card = BuildScreen.Card(main, new(0, 314, 1080, 322), true);
        var site = Works.SiteOf(w.Id);
        card.Add(Ui.Text(Works.GreatTitle(w), "AB", 27, Ui.Cream)).At(24, 12, 440, 36);
        card.Add(BuildScreen.Rich(Works.GreatText(w), 15, 430, Soft)).At(24, 50, 440, 44);
        card.Add(BuildScreen.Caps("For good")).At(24, 100, 200, 16);
        card.Add(BuildScreen.Rich(Works.Say(w.Promise) + ".", 15, 430, Ui.Gold)).At(24, 118, 440, 46);
        var likes = w.Likes.Select(l => new Reaction(Works.Local(l.Estate), l.Points)).Where(r => State.Estates.ContainsKey(r.Estate));
        card.Add(EchoChips.Of(State, likes, 26)).At(24, 168, 430, 30);
        FillGreatBill(card, w, site);
        card.Add(new Ornament { Paint = o => o.DrawLine(new(488, 20), new(488, 302), Ui.RuleColor.A(.3f), Ui.Hair) }).FullRect();

        if (site is { DoneWeek: > 0 })
        {
            card.Add(Ui.Text("It stands", "AB", 24, Leaf)).At(512, 18, 400, 34);
            card.Add(BuildScreen.Rich($"{site.Paid:N0} akçe and {Math.Max(1, (site.DoneWeek - site.Started) / 52)} years went into it. Its guards and masters cost {CityWorks.GreatUpkeep:0} akçe a week.", 15, 520, Soft)).At(512, 54, 540, 50);
            card.Add(new GreatDrawing { Work = w.Id == "harbour" && Works.Inland ? "road" : w.Id, Built = 1 }).At(600, 110, 360, 190);
            return;
        }
        if (site is { Left: > 0 }) { FillGreatStage(card, w, site); return; }
        if (Works.GreatBlocker(State, w.Id) is { } why)
        {
            var study = why.StartsWith("First the city must learn");
            card.Add(Ui.Text(why.StartsWith("The city has chosen") ? "Closed for ever" : "Not yet", "AB", 24, Rose)).At(512, 18, 400, 34);
            card.Add(BuildScreen.Rich(why, 16, 520, Soft)).At(512, 56, 540, 60);
            if (study)
            {
                var go = card.Add(new GoldButton { Text = "Show the study" }).At(512, 130, 210, 44);
                go.Pressed += () => { Sound.Play("page_1", -8); (tab, this.study) = (2, w.Study); Refresh(); };
            }
            return;
        }
        FillGreatOffers(card, w, site);
    }

    /// What one stage eats, and a door to whoever sells it.
    private void FillGreatBill(Control card, GreatWork w, GreatSite? site)
    {
        if (site is { DoneWeek: > 0 }) return;
        card.Add(BuildScreen.Caps("One stage of three takes")).At(24, 208, 300, 16);
        var rare = Works.RareOf(State, w);
        var i = 0;
        foreach (var (good, quantity) in Works.StageBill(w.Id, rare))
        {
            var (have, sellers) = (Works.YardOf(good), State.Abroad.SellersOf(good).ToArray());
            var coming = State.Abroad.Coming(good);
            var made = State.Market[good].Sell > 0;
            var item = card.Add(new GlowRow { Strength = .12f, TooltipText = $"The yard holds {have:0}. " + (sellers.Length > 0 ? $"Sold by {string.Join(", ", sellers.Select(x => ForeignMarkets.Get(x).Name))}." : "Nobody abroad sells it now.") + "\nClick to see who sells it." })
                .At(20 + i % 2 * 226, 228 + i / 2 * 42, 220, 38);
            item.Pressed += () => Abroad?.Invoke(good);
            item.Add(Ui.Image($"Icons/{BuildScreen.GoodIcon(good)}.png")).At(6, 8, 22, 22);
            item.Add(Ui.Text($"{quantity:0} {Names.Of(State.Defs.Goods[good].Name).ToLowerInvariant()}", "AB", 16, Ui.Cream)).At(36, 0, 180, 22).ClipText = true;
            item.Add(Ui.Text($"{have:0} in the yard" + (coming ? ", more ordered" : made ? ", some made here" : ", none on the way"), "FR", 12, have >= quantity ? Leaf : coming || made ? Ui.Gold : Rose)).At(36, 21, 180, 16);
            i++;
        }
    }

    private void FillGreatStage(Control card, GreatWork w, GreatSite site)
    {
        card.Add(Ui.Text(CityWorks.StageNames[site.Stage], "AB", 24, Ui.Cream)).At(512, 18, 330, 34);
        card.Add(Ui.Text($"stage {site.Stage + 1} of {CityWorks.GreatStages}", "FR", 15, Ui.Dim, 1, HorizontalAlignment.Right)).At(860, 26, 190, 20);
        var lack = Works.GreatLack(site);
        var weeks = (int)Math.Ceiling(site.Left / CityWorks.PaceOf(site.Builder));
        card.Add(BuildScreen.Rich(lack == "" ? $"{CityWorks.Builders.First(b => b.Id == site.Builder).Title} are at work. {Weeks(weeks)} more, if the material keeps coming."
            : $"[color=#{Rose.ToHtml(false)}]The site stands still: no {Names.Of(State.Defs.Goods[lack].Name).ToLowerInvariant()} in the yard.[/color] Order it abroad or make it here. {Weeks(weeks)} of work remain.", 15, 520, Soft)).At(512, 54, 540, 44);
        card.Add(new GreatDrawing { Work = w.Id == "harbour" && Works.Inland ? "road" : w.Id, Built = (float)Progress(site) }).At(600, 106, 360, 172);
        if (Works.CrackPending(State) is { } crack) card.Add(Ui.Text($"A crack in the wall waits for your answer, {Weeks(crack.CrackUntil - State.Week)}.", "FS", 14, Rose)).At(512, 290, 540, 20);
        else card.Add(Ui.Text("It keeps one of your crews busy.", "AI", 14, Ui.Dim)).At(512, 290, 540, 20);
    }

    /// Who builds the next stage: a price, a pace, and somebody who minds.
    private void FillGreatOffers(Control card, GreatWork w, GreatSite? site)
    {
        var stage = site?.Stage ?? 0;
        card.Add(Ui.Text(site is null ? "Who lays the first stone?" : $"Who builds {CityWorks.StageNames[stage].ToLowerInvariant()}?", "AB", 24, Ui.Cream)).At(512, 14, 540, 34);
        var other = CityWorks.GreatWorks.First(x => x.Question == w.Question && x.Id != w.Id);
        card.Add(BuildScreen.Rich(site is null ? $"[color=#{Rose.ToHtml(false)}]There is no way back.[/color] {Works.GreatTitle(other)} can then never be built."
            : "The site is silent and the masters wait. After half a year the city begins to mutter.", 14, 540, Soft)).At(512, 48, 550, 22);
        for (var i = 0; i < CityWorks.Builders.Length; i++)
        {
            var b = CityWorks.Builders[i];
            var y = 78f + i * 78;
            var why = Works.GreatBlocker(State, w.Id, b.Id);
            var from = CityWorks.MastersAbroad(State);
            if (i > 0) card.Add(new Ornament { Paint = o => o.DrawLine(new(0, 0), new(540, 0), Ui.RuleColor.A(.2f), Ui.Hair) }).At(512, y - 5, 540, 2);
            card.Add(Ui.Text(b.Id == "foreign" && from != "" ? $"Masters from {ForeignMarkets.Get(from).Name}" : b.Title, "AB", 17, Ui.Cream, why is null ? 1 : .6f)).At(512, y, 330, 24);
            card.Add(Ui.Text(b.Text, "FR", 13, Ui.Dim)).At(512, y + 23, 350, 18);
            card.Add(EchoChips.Of(State, Echo.Says(State, new("great", w.Id, Choice: $"begin:{b.Id}")), 22)).At(512, y + 43, 330, 24);
            var go = card.Add(new GoldButton { Text = $"{Works.GreatCost(w.Id, b.Id):N0} akçe", Disabled = why is not null, TooltipText = why ?? $"About {Weeks((int)Math.Ceiling(CityWorks.StageWeeks / b.Pace))} when the material is there" }).At(872, y + 12, 184, 44);
            go.Pressed += () => Order?.Invoke(new("great", w.Id, Choice: $"begin:{b.Id}"));
        }
    }
}

/// The master builder's drawing of a great work. What stands is inked in gold, the rest is only a pencil line.
public partial class GreatDrawing : Control
{
    public string Work = "";
    public float Built;
    public bool Lost;

    public GreatDrawing() => MouseFilter = MouseFilterEnum.Ignore;

    // Lines on a sheet 200 wide and 100 high, the ground at the bottom.
    private static readonly Dictionary<string, Vector2[][]> Sheets = new()
    {
        ["harbour"] = [Box(4, 0, 128, 16), Row(4, 8, 128), .. Every(12, 16, 9, x => Seg(x, 0, x, 8)), .. Every(4, 8, 8, x => Seg(x + 4, 8, x + 4, 16)), Box(104, 16, 22, 34), Box(100, 50, 30, 4), Box(107, 54, 16, 14), [new(105, 68), new(115, 82), new(125, 68), new(105, 68)], Arch(110, 16, 10, 16), Seg(115, 82, 115, 92),
            [new(142, 8), new(148, 1), new(186, 1), new(194, 11), new(142, 8)], Seg(158, 8, 158, 60), Seg(176, 9, 176, 50), [new(158, 58), new(172, 38), new(158, 18), new(146, 20), new(158, 58)], [new(176, 48), new(190, 30), new(176, 16)], Row(134, 0, 66)],
        ["road"] = [[new(0, 30), new(40, 62), new(62, 44), new(100, 88), new(140, 46), new(160, 60), new(200, 26)], Row(0, 22, 200), Row(0, 27, 200), .. Every(20, 40, 4, x => Arch(x, 0, 30, 20)), .. Every(16, 40, 5, x => Box(x, 0, 4, 22)), Box(150, 27, 34, 20), Arch(162, 27, 10, 13), .. Every(150, 7, 5, x => Box(x, 47, 4, 4))],
        ["walls"] = [Row(0, 0, 200), Box(0, 0, 200, 34), .. Every(0, 10, 20, x => Box(x, 34, 6, 6)), Row(0, 11, 200), Row(0, 22, 200), Box(22, 0, 30, 56), .. Every(20, 9, 4, x => Box(x, 56, 6, 7)), Box(148, 0, 30, 56), .. Every(146, 9, 4, x => Box(x, 56, 6, 7)),
            Box(82, 0, 36, 68), .. Every(80, 9, 5, x => Box(x, 68, 6, 7)), Arch(90, 0, 20, 28), Seg(100, 75, 100, 96), [new(100, 96), new(116, 91), new(100, 86)], Box(33, 28, 8, 10), Box(159, 28, 8, 10), Box(95, 42, 10, 12)],
        ["bazaar"] = [Row(0, 0, 200), Box(6, 0, 188, 38), .. Every(12, 26, 7, x => Arch(x, 0, 18, 26)), Row(6, 42, 188), .. Every(12, 30, 6, x => Dome(x + 13, 42, 12, 15)), Dome(100, 57, 22, 26), Seg(100, 83, 100, 95), Box(78, 42, 44, 15), .. Every(84, 9, 4, x => Arch(x, 45, 5, 8))],
        ["mills"] = [Row(0, 0, 200), Box(20, 0, 130, 62), [new(14, 62), new(85, 88), new(156, 62), new(14, 62)], Row(20, 20, 130), Row(20, 41, 130), .. Every(28, 15, 8, x => Box(x, 25, 8, 11)), .. Every(28, 15, 8, x => Box(x, 46, 8, 11)), Arch(76, 0, 18, 17), .. Every(28, 15, 3, x => Box(x, 5, 8, 10)), .. Every(103, 15, 3, x => Box(x, 5, 8, 10)),
            Ring(172, 28, 26), Ring(172, 28, 20), .. Spokes(172, 28, 26), Seg(150, 28, 172, 28), Box(80, 88, 10, 9)],
        ["waters"] = [Row(0, 0, 200), .. Every(0, 25, 8, x => Arch(x + 3, 0, 19, 40)), Row(0, 44, 200), Row(0, 48, 200), .. Every(0, 25, 8, x => Arch(x + 4, 48, 17, 24)), Row(0, 76, 200), Row(0, 83, 200), .. Every(0, 25, 9, x => Seg(x, 0, x, 76)), .. Every(6, 12, 16, x => Seg(x, 76, x, 83))],
        ["library"] = [Row(0, 0, 200), Box(20, 0, 160, 5), Box(26, 5, 148, 5), Box(34, 10, 132, 42), .. Every(40, 15, 9, x => Arch(x, 10, 9, 32)), Row(30, 56, 140), Row(30, 52, 140), Box(68, 56, 64, 9), .. Every(72, 10, 6, x => Arch(x, 57, 6, 7)), Dome(100, 65, 30, 24), Seg(100, 89, 100, 98), Box(8, 0, 8, 72), Dome(12, 72, 6, 12), Box(184, 0, 8, 72), Dome(188, 72, 6, 12)],
    };

    private static Vector2[] Seg(float a, float b, float c, float d) => [new(a, b), new(c, d)];
    private static Vector2[] Row(float x, float y, float w) => Seg(x, y, x + w, y);
    private static Vector2[] Box(float x, float y, float w, float h) => [new(x, y), new(x, y + h), new(x + w, y + h), new(x + w, y), new(x, y)];
    private static Vector2[] Arch(float x, float y, float w, float h) => [new(x, y), .. Enumerable.Range(0, 11).Select(i => new Vector2(x + w / 2 - w / 2 * Mathf.Cos(i * Mathf.Pi / 10), y + h - w / 2 + w / 2 * Mathf.Sin(i * Mathf.Pi / 10))), new(x + w, y)];
    private static Vector2[] Dome(float x, float y, float r, float h) => [.. Enumerable.Range(0, 17).Select(i => new Vector2(x - r * Mathf.Cos(i * Mathf.Pi / 16), y + h * Mathf.Sin(i * Mathf.Pi / 16)))];
    private static Vector2[] Ring(float x, float y, float r) => [.. Enumerable.Range(0, 37).Select(i => new Vector2(x + r * Mathf.Cos(i * Mathf.Tau / 36), y + r * Mathf.Sin(i * Mathf.Tau / 36)))];
    private static IEnumerable<Vector2[]> Spokes(float x, float y, float r) => Enumerable.Range(0, 6).Select(i => new[] { new Vector2(x, y) - r * Vector2.FromAngle(i * Mathf.Pi / 6), new Vector2(x, y) + r * Vector2.FromAngle(i * Mathf.Pi / 6) });
    private static IEnumerable<Vector2[]> Every(float x, float step, int n, Func<float, Vector2[]> shape) => Enumerable.Range(0, n).Select(i => shape(x + i * step));

    public override void _Draw()
    {
        if (!Sheets.TryGetValue(Work, out var lines)) return;
        var scale = Math.Min(Size.X / 200, Size.Y / 100);
        var origin = new Vector2((Size.X - 200 * scale) / 2, Size.Y - 1);
        Vector2 At(Vector2 p) => origin + new Vector2(p.X * scale, -p.Y * scale);
        var pencil = new Color("cdb890", Lost ? .1f : .26f);
        var ink = new Color("e2bd6a", .95f);
        var top = Built * 100;
        var width = Math.Max(1, scale * .9f);
        foreach (var line in lines)
        {
            for (var i = 1; i < line.Length; i++)
            {
                var (a, b) = (line[i - 1], line[i]);
                if (a.Y > b.Y) (a, b) = (b, a);
                if (Built <= 0 || a.Y > top) { DrawLine(At(a), At(b), pencil, 1, true); continue; }
                if (b.Y <= top) { DrawLine(At(a), At(b), ink, width, true); continue; }
                var cut = a.Lerp(b, (top - a.Y) / (b.Y - a.Y));
                DrawLine(At(a), At(cut), ink, width, true);
                DrawLine(At(cut), At(b), pencil, 1, true);
            }
        }
        // The scaffold stands where the masters work today.
        if (Built is > 0 and < 1)
        {
            DrawDashedLine(At(new(0, top)), At(new(200, top)), new Color("e58a80", .8f), 1, 5);
        }
    }
}
