using Godot;
using Sim.Core;
using Sim.Economy;
using Sim.Politics;
using Sim.Trade;

namespace Victoria.UI;

/// The world outside. First page: every country by standing, what it sells, who stands before you in the
/// queue, and what moves you up. Second page: the goods, who makes and needs each one, and who sells it.
public partial class AbroadScreen : Control
{
    public SimState State = null!;
    public Action? Closed;
    public Action<PlayerCommand>? Order;
    /// Opens the building page on a work.
    public Action<string>? Build;

    private static readonly Color Soft = new("d9ccb0"), Rose = new("e58a80"), Leaf = new("b9d19c");
    private static readonly Color[] RivalTones = [new("7d6a8f"), new("5f7f8c"), new("8f5f52"), new("6f7d58"), new("8a6d86")];
    private Control page = null!, side = null!, main = null!, foot = null!;
    private VBoxContainer list = null!;
    private ScrollContainer scroll = null!;
    private readonly List<TextItem> tabs = [];
    private string land = "", good = "tools";
    private bool goods, towns, pacts, shares;

    private ForeignMarkets Abroad => State.Abroad;

    public override void _Ready()
    {
        this.FullRect();
        MouseFilter = MouseFilterEnum.Stop;
        this.Add(Ui.Image("Paintings/loading.jpg", true)).FullRect();
        this.Add(Ui.Fill(new Color("120b07", .42f))).FullRect();
        this.Add(Ui.Vignette(.2f, .82f)).FullRect();
        this.Add(Ui.Image("Bands/bottom.png")).Across(826, 134);
        page = this.Frame(.5f);
        side = page.Add(Ui.Panel()).At(26, 88, 372, 730);
        page.Add(Ui.Panel()).At(414, 88, 1160, 730);
        for (var i = 0; i < 3; i++)
        {
            var which = i;
            var tab = page.Add(new TextItem { Text = new[] { "Countries", "Rivals", "Goods" }[i], NormalSize = 19, SelectedSize = 19, NormalAlpha = .65f, RuleSide = 24, RuleOffset = 2 }).At(56 + i * 104, 112, 104, 32);
            tab.Pressed += () => { (towns, goods) = (which == 1, which == 2); scroll.ScrollVertical = 0; Refresh(); };
            tabs.Add(tab);
        }
        scroll = page.Add(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }).At(56, 156, 322, 630);
        list = scroll.Add(new VBoxContainer { CustomMinimumSize = new(306, 0) });
        list.AddThemeConstantOverride("separation", 0);
        main = page.Add(new Control { MouseFilter = MouseFilterEnum.Ignore }).At(454, 116, 1080, 680);
        foot = page.Add(new Control { MouseFilter = MouseFilterEnum.Ignore }).At(0, 836, 1600, 120);
        var close = page.Add(new TextItem { Text = "×", NormalSize = 30, SelectedSize = 30, NormalColor = Ui.Gold, NormalAlpha = .8f, SelectedFont = "AR",
            RuleOnHover = false, TooltipText = "Close · Esc" }).At(1516, 104, 34, 40);
        close.Pressed += () => Closed?.Invoke();
    }

    /// Opens on a country ("venice", or "venice:pacts" for its treaties, "venice:share" for what the city owns there), on a rival city ("town:aleppo"), or on a good.
    public void Open(string country = "", string product = "")
    {
        towns = country.StartsWith("town:");
        (pacts, shares) = (country.EndsWith(":pacts"), country.EndsWith(":share"));
        if (towns) town = country[5..]; else if (country != "") land = country.Split(':')[0];
        if (product != "") good = product;
        goods = product != "";
        Refresh();
    }

    public void Refresh()
    {
        if (!IsInsideTree() || !Abroad.Enabled) return;
        if (land == "" || ForeignMarkets.Countries.All(c => c.Id != land)) land = Abroad.Partners.OrderByDescending(p => ForeignMarkets.Standing(State, p.Id)).First().Id;
        foreach (var box in new Control[] { list, main, foot }) foreach (var child in box.GetChildren()) { box.RemoveChild(child); child.QueueFree(); }
        if (towns && Abroad.Towns.Count == 0) towns = false;
        tabs[0].Selected = !goods && !towns;
        tabs[1].Selected = towns;
        tabs[2].Selected = goods;
        tabs[1].Visible = Abroad.Towns.Count > 0;
        if (towns) { FillTowns(); FillTown(); } else if (goods) { FillGoodsList(); FillGood(); } else { FillCountries(); FillCountry(); }
        FillFoot();
    }

    private void Choose(string id) { Sound.Play("slip", -6); land = id; Refresh(); }
    private string GoodName(string id) => id == ForeignMarkets.Seed ? "Seed corn" : Names.Of(State.Defs.Goods[id].Name);

    // ---- left: the countries ---------------------------------------------------------------------

    private void FillCountries()
    {
        foreach (var p in Abroad.Partners.OrderByDescending(p => ForeignMarkets.Standing(State, p.Id)))
        {
            var c = ForeignMarkets.Get(p.Id);
            var shut = Abroad.Shut(State, p.Id);
            var standing = ForeignMarkets.Standing(State, p.Id);
            var rank = Abroad.Rank(State, p.Id);
            var row = list.Add(new GlowRow { CustomMinimumSize = new(306, 50), Chosen = land == p.Id, Strength = .12f, TooltipText = shut ?? "" });
            row.Pressed += () => Choose(p.Id);
            row.Add(Seal(rank, shut is null, 34)).At(4, 8);
            row.Add(Ui.Text(c.Name, "AB", 17, Ui.Cream, shut is null ? 1 : .6f)).At(48, 4, 170, 24);
            row.Add(Ui.Text(shut is null ? p.Lots.Any(l => l.Order > 0) ? Abroad.PactWith(p.Id) is null ? "You buy here" : "Treaty · you buy here" : Abroad.HoldingIn(p.Id) is not null ? "You own a share" : Abroad.PactWith(p.Id) is not null ? "Treaty" : c.Region : p.Closed ? "Doors closed" : "No way there now", "FR", 12,
                shut is not null ? Rose : p.Lots.Any(l => l.Order > 0) || Abroad.PactWith(p.Id) is not null ? Leaf : Ui.Dim, .85f, HorizontalAlignment.Right)).At(170, 9, 126, 16);
            row.Add(new StandingBar { Value = standing }).At(48, 33, 218, 6);
            row.Add(Ui.Text($"{standing}", "FS", 13, Tone(standing), 1, HorizontalAlignment.Right)).At(262, 26, 34, 18);
        }
        list.Add(new Control { CustomMinimumSize = new(0, 14), MouseFilter = MouseFilterEnum.Ignore });
        list.Add(BuildScreen.Caps("Shores nobody has reached"));
        foreach (var c in ForeignMarkets.Countries.Where(c => ForeignMarkets.Unknown(State, c) && Abroad.Of(c.Id) is null).OrderBy(c => c.Outfit))
        {
            var sails = Abroad.Voyage?.Port == c.Id;
            var row = list.Add(new GlowRow { CustomMinimumSize = new(306, 40), Chosen = land == c.Id, Strength = .1f });
            row.Pressed += () => Choose(c.Id);
            row.Add(Ui.Image("Icons/globe.png")).At(8, 8, 24, 24);
            row.Add(Ui.Text(c.Name, "AR", 17, Ui.Cream, sails ? 1 : .8f)).At(48, 8, 160, 24);
            row.Add(Ui.Text(sails ? "Ships under way" : Abroad.Maps.Contains(c.Id) ? $"{c.Region} · charted" : c.Region, "FR", 12, sails ? Ui.Gold : Ui.Dim, .85f, HorizontalAlignment.Right)).At(170, 13, 126, 16);
        }
    }

    private static Color Tone(int standing) => standing <= ForeignMarkets.OpenAt ? Rose : standing >= 65 ? Leaf : Ui.Gold;

    /// The city's place in the queue, pressed in wax.
    private static Control Seal(int rank, bool open, float size) => new Ornament
    {
        Size = new(size, size), TooltipText = open ? $"Your place in the queue: {rank}" : "Closed to you",
        Paint = o =>
        {
            var c = new Vector2(size, size) / 2;
            var (rim, wax) = !open ? (new Color("5a4a3c"), new Color("2b211a")) : rank == 1 ? (new Color("e9d6a6"), new Color("7c8f4e")) : (new Color("d0a06a"), new Color("8e2a2c"));
            o.DrawColoredPolygon(Ui.Star(c, size / 2, size / 2 - 2.5f, 14), wax.Darkened(.25f));
            o.DrawCircle(c, size / 2 - 4, wax);
            o.DrawArc(c, size / 2 - 6, 0, Mathf.Tau, 40, rim.A(.55f), 1, true);
            o.DrawString(Ui.Font("AB"), new(0, size / 2 + 7), open ? $"{rank}" : "–", HorizontalAlignment.Center, size, 19, new("fff3d8"));
        }
    };

    // ---- middle: one country ---------------------------------------------------------------------

    private void FillCountry()
    {
        var c = ForeignMarkets.Get(land);
        if (Abroad.Of(land) is not { } p) { FillShore(c); return; }
        var standing = ForeignMarkets.Standing(State, land);
        var rank = Abroad.Rank(State, land);
        var shut = Abroad.Shut(State, land);
        main.Add(Seal(rank, shut is null, 62)).At(0, 2);
        main.Add(Ui.Text(c.Name, "AB", 32, Ui.Cream)).At(80, -4, 460, 42);
        main.Add(Ui.Text(shut ?? $"{c.Region}. Goods arrive {c.Weeks} weeks after a sale. The next sale is in {Weeks(Math.Max(1, p.NextSale - State.Week))}.", "AI", 16, shut is null ? Ui.Dim : Rose)).At(80, 38, 640, 24);
        main.Add(Rich(c.Ice ? $"No sale from December to March: the harbours freeze. The toll in the Sound adds {c.Toll * 100:0}%, unless a treaty of open harbours lifts it." : $"The best liked buyer is served first and the last one gets what is left. At {ForeignMarkets.ShutAt} the doors close.", 13, 300, Ui.Dim)).At(740, 6, 300, 50);

        for (var i = 0; i < 3; i++)
        {
            var which = i;
            var turn = main.Add(new TextItem { Text = new[] { "What they sell", "Treaties", "Your share" }[i], NormalSize = 18, SelectedSize = 18, NormalAlpha = .65f, RuleSide = 22, RuleOffset = 1, Selected = (shares ? 2 : pacts ? 1 : 0) == i }).At(new[] { -8, 132, 236 }[i], 72, new[] { 136, 100, 112 }[i], 28);
            turn.Pressed += () => { Sound.Play("page_1", -10); (pacts, shares) = (which == 1, which == 2); Refresh(); };
        }
        if (pacts) FillPacts(c);
        if (shares) FillHoldings(c, p);
        var y = 106f;
        var tall = p.Lots.Count > 5 ? 86 : 104;
        foreach (var lot in pacts || shares ? [] : p.Lots)
        {
            FillLot(p, lot, y, tall);
            y += tall + 8;
        }

        main.Add(BuildScreen.Caps("Who they like best")).At(740, 84, 300, 16);
        var card = BuildScreen.Card(main, new(740, 106, 340, 60 + (p.Rivals.Count + 1) * 48), true);
        var at = 16f;
        foreach (var (name, value, own) in p.Rivals.Select(r => (r.Key, r.Value, false)).Append(("You", standing, true)).OrderByDescending(x => x.Item2).ThenBy(x => x.Item3 ? 0 : 1))
        {
            card.Add(Ui.Text(name, own ? "AB" : "AR", 17, own ? Ui.GoldLight : Soft)).At(18, at, 130, 24);
            card.Add(Ui.Text($"{value:0}", "FS", 14, own ? Ui.GoldLight : Ui.Dim, 1, HorizontalAlignment.Right)).At(118, at + 3, 34, 18);
            card.Add(new StandingBar { Value = (float)value, Plain = !own }).At(18, at + 28, 134, 5);
            if (!own)
            {
                var why = Abroad.Blocker(State, land, $"whisper:{name}");
                var item = card.Add(new TextItem { Text = "Whisper against them", NormalFont = "AI", SelectedFont = "AI", NormalSize = 15, SelectedSize = 15, NormalColor = Ui.Gold, NormalAlpha = 1,
                    SelectedColor = Ui.Cream, RuleOnHover = false, Alignment = HorizontalAlignment.Right, Disabled = why is not null,
                    TooltipText = why ?? $"{ForeignMarkets.WhisperCost:N0} akçe. In two of three cases {name} falls by {ForeignMarkets.WhisperHarm:0}.\nIf your man is caught, {c.Name} and {name} think worse of you." }).At(162, at + 8, 160, 22);
                item.Pressed += () => Order?.Invoke(new("abroad", land, Choice: $"whisper:{name}"));
            }
            at += 48;
        }
        card.Add(Ui.Text(c.Enemy != "" && Abroad.Of(c.Enemy) is not null ? $"What pleases them offends {ForeignMarkets.Get(c.Enemy).Name}." : "Nobody minds when you court them.", "FR", 13, Ui.Dim)).At(18, at + 8, 304, 18);

        var below = 106 + 60 + (p.Rivals.Count + 1) * 48 + 14;
        var gift = Abroad.Blocker(State, land, "gift");
        var give = main.Add(new GoldButton { Text = $"Send a gift, {ForeignMarkets.Gift(State):N0} akçe (+{ForeignMarkets.GiftWorth(State, land)})", Disabled = gift is not null, TooltipText = gift ?? "" }).At(740, below, 340, 44);
        give.Pressed += () => Order?.Invoke(new("abroad", land, Choice: "gift"));
        var lean = Abroad.Leaning(land);
        var line = State.Routes.Any(r => r.Id == land) ? $"Your merchants' own line there carries [b]{(Abroad.LineFactor(State, land) - 1) * 100:+0;−0;0}%[/b] at this standing. " : "";
        var words = line + (lean > ForeignMarkets.LeanShare ? $"[color=#{Rose.ToHtml(false)}]{lean * 100:0}% of what you spend abroad goes here. They know it and ask {ForeignMarkets.LeanPrice * 100:0}% more.[/color]"
            : "Buy from several countries. One that knows it is your only seller asks for more.");
        main.Add(Rich(words, 14, 330, Soft)).At(744, below + 58, 336, 80);
        // Goods the merchants already paid for wait behind a closed road; another country can pass them on.
        if (shut is not null && TransitMarket.Offers(State, land, 0) is { Length: > 0 } ways)
        {
            main.Add(BuildScreen.Caps("Goods stuck on the way")).At(744, below + 138, 300, 16);
            for (var i = 0; i < Math.Min(2, ways.Length); i++)
            {
                var way = ways[i];
                var pass = main.Add(new GoldButton { Text = $"By way of {ForeignMarkets.Get(way.Via).Name}, {way.Cost:N0} akçe", TooltipText = FormattableString.Invariant($"{way.Units:0} loads arrive {way.ExtraWeeks} weeks later than planned.") }).At(740, below + 160 + i * 48, 340, 42);
                pass.Pressed += () => Order?.Invoke(new("reroute_import", way.Origin, way.Cost, way.Via));
            }
            return;
        }
        var known = State.Embargo.Bans.Any(b => b.Route == land);
        if (Abroad.Log.FirstOrDefault(l => l.StartsWith(c.Name + ":")) is { } last && !known)
        {
            main.Add(BuildScreen.Caps("The last sale")).At(744, below + 138, 300, 16);
            main.Add(Rich(last[(c.Name.Length + 2)..], 14, 330, Ui.Dim)).At(744, below + 158, 336, 60);
        }
    }

    private void FillLot(Partner p, Lot lot, float y, float tall)
    {
        var card = BuildScreen.Card(main, new(0, y, 716, tall), true);
        var mid = tall / 2;
        card.Add(BuildScreen.Disc(BuildScreen.GoodIcon(lot.Good), 46, false)).At(14, mid - 23);
        card.Add(Ui.Text(GoodName(lot.Good), "AB", 19, Ui.Cream)).At(74, mid - 34, 190, 26);
        var price = Abroad.Price(State, p.Id, lot.Good);
        var home = lot.Good == ForeignMarkets.Seed ? 0 : State.Market[lot.Good].Price;
        card.Add(Ui.Text(FormattableString.Invariant($"{lot.Stock:0} for sale at {price:0.#} akçe"), "FR", 13, Ui.Dim)).At(74, mid - 8, 200, 18);
        card.Add(Ui.Text(lot.Good == ForeignMarkets.Seed ? "lifts your next harvest" : CityWorks.YardGoods.Contains(lot.Good) && State.Market[lot.Good].Buy < 1 ? "your builders need it" : home > 0 && State.Market[lot.Good].Buy >= 1 ? FormattableString.Invariant($"{home:0.#} in your market, {State.Market[lot.Good].Fulfillment * 100:0}% supplied") : "nobody asks for it at home yet",
            "FR", 12, home > price * 1.05 ? Leaf : Ui.Dim, .9f)).At(74, mid + 11, 210, 16);

        // The queue as one bar: whoever stands first takes from the left.
        var queue = Abroad.Queue(State, p.Id, lot.Good);
        var names = p.Rivals.Keys.ToList();
        card.Add(new Ornament
        {
            Paint = o =>
            {
                const float w = 250, h = 16;
                o.DrawRect(new Rect2(0, 0, w, h), new Color(1, 1, 1, .07f));
                var x = 0f;
                foreach (var q in queue)
                {
                    var part = lot.Stock <= 0 ? 0 : (float)(q.Gets / lot.Stock) * w;
                    if (part <= 0) continue;
                    var tone = q.Own ? Ui.Gold : RivalTones[Math.Max(0, names.IndexOf(q.Name)) % RivalTones.Length];
                    o.DrawPolygon([new(x, 0), new(x + part, 0), new(x + part, h), new(x, h)], [tone.Lightened(.12f), tone.Lightened(.12f), tone.Darkened(.22f), tone.Darkened(.22f)]);
                    if (part > 38) o.DrawString(Ui.Font("FS"), new(x + 5, 12), q.Name, HorizontalAlignment.Left, part - 8, 11, q.Own ? new("24180d") : new("f6ead0"));
                    x += part;
                }
                o.DrawRect(new Rect2(0, 0, w, h), Ui.RuleColor.A(.45f), false, Ui.Hair);
            }
        }).At(290, mid - 28, 250, 16);
        var me = queue.First(q => q.Own);
        var before = queue.TakeWhile(q => !q.Own).Select(q => q.Name).ToArray();
        var text = lot.Order == 0 ? before.Length == 0 ? "You would be served first." : $"{List(before)} would be served before you."
            : me.Gets < .5 ? $"{List(before)} take all of it before your turn." : FormattableString.Invariant($"You get {me.Gets:0} of the {me.Wants:0} you ask for: {me.Gets * price:N0} akçe.");
        card.Add(Rich(text, 13, 250, lot.Order == 0 ? Ui.Dim : me.Gets < .5 ? Rose : me.Gets < me.Wants * .99 ? Ui.Gold : Leaf)).At(290, mid - 6, 252, 38);

        card.Add(BuildScreen.Caps("Standing order")).At(562, mid - 32, 150, 14);
        var dial = card.Add(new OrderDial { Value = lot.Order }).At(558, mid - 12, 142, 40);
        dial.Picked = v => Order?.Invoke(new("abroad", p.Id, v, $"order:{lot.Good}"));
    }

    private static string List(string[] names) => names.Length switch { 0 => "", 1 => names[0], _ => string.Join(", ", names[..^1]) + " and " + names[^1] };

    /// A shore an expedition could open.
    private void FillShore(Sim.Trade.Country c)
    {
        main.Add(BuildScreen.Disc("globe", 62, false)).At(0, 2);
        main.Add(Ui.Text(c.Name, "AB", 32, Ui.Cream)).At(80, -4, 460, 42);
        main.Add(Ui.Text(Abroad.Maps.Contains(c.Id) ? $"{c.Region}. An earlier expedition was lost there, but its map came home." : $"{c.Region}. Travellers speak of it, but no ship of this city has been there.", "AI", 16, Ui.Dim)).At(80, 38, 700, 24);

        main.Add(BuildScreen.Caps("What is said to be there")).At(0, 92, 500, 16);
        for (var i = 0; i < c.Goods.Length; i++)
        {
            var g = c.Goods[i].Good;
            var card = BuildScreen.Card(main, new(i % 2 * 364, 116 + i / 2 * 104, 352, 94), true);
            card.Add(BuildScreen.Disc(BuildScreen.GoodIcon(g), 50, false)).At(16, 22);
            card.Add(Ui.Text(GoodName(g), "AB", 20, Ui.Cream)).At(82, 16, 250, 28);
            card.Add(Ui.Text(FormattableString.Invariant($"about {State.Defs.Goods[g].BasePrice * .6:0.#} akçe, half of what Europe asks"), "FR", 13, Leaf)).At(82, 42, 264, 18);
            var maker = CityWorks.MadeBy(State, g).Except(State.Works.Lacks).Any();
            card.Add(Ui.Text(maker ? "you can also make it at home" : "your city can never make it", "FR", 13, Ui.Dim)).At(82, 61, 264, 18);
        }
        var y = 116 + (c.Goods.Length + 1) / 2 * 104 + 12;
        main.Add(Rich("How rich the land really is, nobody knows before a ship has been there. A new port has few buyers: for some years you stand almost alone in the queue. The road is long, and corsairs take one cargo in ten.", 15, 700, Soft)).At(0, y, 712, 50);
        var out_ = Abroad.Voyage is { } gone && gone.Port == c.Id ? gone : null;
        main.Add(new RouteMap { City = State.CityId, Port = c.Id, Place = c.Name, Title = Lexicon.City(State.CityId).Name,
            Progress = out_ is null ? -1 : (State.Week - out_.Left) / (float)Math.Max(1, out_.Returns - out_.Left) }).At(0, y + 58, 716, 664 - y - 58);

        main.Add(BuildScreen.Caps("Send an expedition")).At(740, 92, 300, 16);
        var x = 740f;
        var top = 116f;
        if (Abroad.Voyage is { } v && v.Port == c.Id)
        {
            var card = BuildScreen.Card(main, new(x, top, 340, 150), true);
            card.Add(Ui.Text($"Back in {Weeks(Math.Max(1, v.Returns - State.Week))}", "AB", 24, Ui.Cream)).At(20, 18, 300, 32);
            card.Add(new Bar { Share = (State.Week - v.Left) / (float)Math.Max(1, v.Returns - v.Left), Gold = true }).At(20, 66, 300, 8);
            card.Add(Rich($"The danger was {v.Danger * 100:0}% when they left. There is nothing to do but wait.", 14, 296, Ui.Dim)).At(20, 86, 300, 44);
            return;
        }
        foreach (var size in new[] { "small", "strong" })
        {
            var why = Abroad.Blocker(State, c.Id, $"sail:{size}");
            var danger = Abroad.DangerOf(State, c.Id, size);
            var card = BuildScreen.Card(main, new(x, top, 340, 172), true);
            card.Add(Ui.Text(size == "small" ? "Two light ships" : "A strong fleet", "AB", 21, Ui.Cream)).At(20, 14, 300, 28);
            card.Add(Ui.Text($"home again in {ForeignMarkets.VoyageWeeks(c.Id)} weeks", "AI", 15, Ui.Dim)).At(20, 42, 300, 20);
            card.Add(Ui.Text("Lost at sea", "FR", 13, Ui.Dim)).At(20, 74, 90, 18);
            card.Add(new Bar { Share = (float)danger, Low = true }).At(112, 81, 156, 6);
            card.Add(Ui.Text($"{danger * 100:0}%", "FS", 14, Rose, 1, HorizontalAlignment.Right)).At(272, 73, 48, 20);
            var go = card.Add(new GoldButton { Text = $"Sail for {ForeignMarkets.Outfit(c.Id, size):N0} akçe", Disabled = why is not null, TooltipText = why ?? "" }).At(20, 112, 300, 44);
            go.Pressed += () => Order?.Invoke(new("abroad", c.Id, Choice: $"sail:{size}"));
            top += 184;
        }
        var ready = new[] { "sailcloth", "rope", "gunpowder" }.Select(g => $"{GoodName(g).ToLowerInvariant()} [b]{State.Works.CareOf("use:" + g) * 100:0}%[/b]");
        main.Add(Rich($"Sails, rope and powder in the city make every voyage safer: {string.Join(", ", ready)}.", 14, 336, Soft)).At(x + 4, top + 4, 336, 60);
        if (Abroad.Of(c.Claims) is not null)
            main.Add(Rich($"[color=#{Rose.ToHtml(false)}]{ForeignMarkets.Get(c.Claims).Name} calls this coast its own.[/color] If you reach it, your standing there falls by 8.", 14, 336, Soft)).At(x + 4, top + 66, 336, 60);
    }

    // ---- the goods ---------------------------------------------------------------------------------

    private IEnumerable<string> AllGoods => State.Defs.Goods.Keys.Where(g => CityWorks.MadeBy(State, g).Any() || CityWorks.NeededBy(State, g).Any() || CityWorks.Helpers.Any(h => h.Good == g) ||
        ForeignMarkets.Countries.Any(c => c.Goods.Any(x => x.Good == g)) || State.Market[g].Buy >= 1);

    private void FillGoodsList()
    {
        // Three kinds: what the city makes, what it could make, what only the world has.
        var all = AllGoods.Select(g => (Good: g, Kind: State.Buildings.Any(b => b.ConstructionWeeks == 0 && b.MethodId != "" && State.Defs.Methods[b.MethodId].Outputs.ContainsKey(g)) ? 0
            : CityWorks.MadeBy(State, g).Except(State.Works.Lacks).Any() ? 1 : 2)).ToArray();
        foreach (var (kind, title) in new[] { (0, "Made in the city"), (1, "Could be made here"), (2, "Only from abroad") })
        {
            var part = all.Where(x => x.Kind == kind).OrderBy(x => State.Market[x.Good].Buy >= 1 ? State.Market[x.Good].Fulfillment : 2).ToArray();
            if (part.Length == 0) continue;
            list.Add(new Control { CustomMinimumSize = new(0, 8), MouseFilter = MouseFilterEnum.Ignore });
            list.Add(BuildScreen.Caps($"{title} · {part.Length}"));
            var box = list.Add(new Control { CustomMinimumSize = new(306, (part.Length + 4) / 5 * 60 + 12), MouseFilter = MouseFilterEnum.Ignore });
            for (var i = 0; i < part.Length; i++)
            {
                var g = part[i].Good;
                var m = State.Market[g];
                var tile = box.Add(new GoodTile { Picture = BuildScreen.GoodIcon(g), Chosen = g == good, Share = m.Buy >= 1 ? (float)m.Fulfillment : -1, TooltipText = GoodName(g) + (m.Buy >= 1 ? $" · {m.Fulfillment * 100:0}% of what is asked for" : " · nobody asks for it yet") }).At(i % 5 * 60, 4 + i / 5 * 60, 54, 54);
                tile.Pressed += () => { Sound.Play("slip", -6); good = g; Refresh(); };
            }
        }
    }

    private void FillGood()
    {
        var def = State.Defs.Goods[good];
        var m = State.Market[good];
        main.Add(BuildScreen.Disc(BuildScreen.GoodIcon(good), 62, m.Buy >= 1 && m.Fulfillment < CityWorks.SevereLine)).At(0, 2);
        main.Add(Ui.Text(GoodName(good), "AB", 32, Ui.Cream)).At(80, -4, 600, 42);
        main.Add(Ui.Text(m.Buy < 1 ? "Nobody in the city asks for it yet." : FormattableString.Invariant($"The city asks for {m.Buy:N0} a week and finds {m.Sell:N0}. It costs {m.Price:0.#} akçe, usually {def.BasePrice:0.#}."), "AI", 16, Ui.Dim)).At(80, 38, 800, 24);

        // Three columns joined by threads: where it comes from, the good itself, where it goes.
        var makers = CityWorks.MadeBy(State, good).ToArray();
        var sellers = Abroad.SellersOf(good).ToArray();
        var shores = ForeignMarkets.Countries.Where(c => ForeignMarkets.Unknown(State, c) && Abroad.Of(c.Id) is null && c.Goods.Any(x => x.Good == good)).ToArray();
        var needs = CityWorks.NeededBy(State, good).ToArray();
        var helps = CityWorks.Helpers.Where(h => h.Good == good).ToArray();
        var uses = CityWorks.Uses.Where(u => u.Good == good).ToArray();

        main.Add(BuildScreen.Caps("Where it comes from")).At(0, 92, 330, 16);
        main.Add(BuildScreen.Caps("Where it goes")).At(690, 92, 330, 16);
        var left = new List<(string Icon, string Title, string Text, Color Tone, bool Faint, Action? Go)>();
        foreach (var d in makers)
        {
            var level = State.Buildings.Where(b => b.DefId == d && b.ConstructionWeeks == 0).Sum(b => b.Level);
            var lacks = State.Works.Lacks.Contains(d);
            left.Add((BuildScreen.WorkIcon(d), BuildScreen.WorkName(d), lacks ? "this land cannot carry it" : level == 0 ? "none in the city yet" : $"{level} in the city", level > 0 ? Leaf : Ui.Dim, lacks, lacks ? null : () => Build?.Invoke(d)));
        }
        foreach (var id in sellers.OrderBy(i => Abroad.Price(State, i, good)))
        {
            var lot = Abroad.Of(id)!.Lots.First(l => l.Good == good);
            left.Add(("anchor", ForeignMarkets.Get(id).Name, FormattableString.Invariant($"{Abroad.Price(State, id, good):0.#} akçe, you stand {Ordinal(Abroad.Rank(State, id))}") + (lot.Order > 0 ? ", ordered" : ""), lot.Order > 0 ? Leaf : Ui.Dim, Abroad.Shut(State, id) is not null,
                () => { goods = false; Choose(id); }));
        }
        foreach (var c in shores) left.Add(("globe", c.Name, "nobody has sailed there yet", Ui.Dim, true, () => { goods = false; Choose(c.Id); }));
        var right = new List<(string Icon, string Title, string Text, Color Tone, bool Faint, Action? Go)>();
        if (def.SubstitutionGroup is not null) right.Add(("people", "Every household", "it is on their table or in their chest", Leaf, false, null));
        foreach (var d in needs)
        {
            var there = State.Buildings.Any(b => b.DefId == d && b.ConstructionWeeks == 0);
            right.Add((BuildScreen.WorkIcon(d), BuildScreen.WorkName(d), "stops without it", there ? Rose : Ui.Dim, !there, State.Works.Lacks.Contains(d) ? null : () => Build?.Invoke(d)));
        }
        foreach (var u in uses) right.Add((u.Target == "reputation" ? "laurel" : u.Target == "trade" ? "galleon" : "tower", u.Payer == "city" ? "The city itself" : "The merchants' ships", u.Text, Leaf, false, null));
        foreach (var h in helps)
        {
            var there = State.Buildings.Any(b => b.DefId == h.DefId && b.ConstructionWeeks == 0);
            right.Add((BuildScreen.WorkIcon(h.DefId), BuildScreen.WorkName(h.DefId), good == "tools" ? $"up to {CityWorks.WornTools * 100:0}% less with worn tools" : $"+{h.Gain * 100:0}% with enough of it", Ui.Gold, !there, State.Works.Lacks.Contains(h.DefId) ? null : () => Build?.Invoke(h.DefId)));
        }
        if (State.Routes.Any(r => r.ExportGoods.Contains(good) && TradeSystem.IsOpen(State, r))) right.Add(("galleon", "Buyers abroad", "the merchants carry the rest away", Leaf, false, null));
        if (right.Count == 0) right.Add(("scales", "The next city", "merchants ship it on for a little less", Ui.Dim, false, null));

        var ys = Column(left, 0);
        var ye = Column(right, 690);
        var hub = new Vector2(540, 372);
        main.Add(new Ornament
        {
            Paint = o =>
            {
                void Thread(Vector2 a, Vector2 b, bool faint)
                {
                    var points = new Vector2[25];
                    for (var i = 0; i < 25; i++)
                    {
                        var t = i / 24f;
                        points[i] = a.BezierInterpolate(new(Mathf.Lerp(a.X, b.X, .55f), a.Y), new(Mathf.Lerp(a.X, b.X, .45f), b.Y), b, t);
                    }
                    if (!faint) o.DrawPolyline(points, Ui.Gold.A(.12f), 7, true);
                    o.DrawPolyline(points, faint ? Ui.RuleColor.A(.28f) : Ui.Gold.A(.8f), faint ? 1 : 1.8f, true);
                }
                for (var i = 0; i < ys.Count; i++) Thread(new(384, ys[i]), hub - new Vector2(62, 0), left[i].Faint);
                for (var i = 0; i < ye.Count; i++) Thread(hub + new Vector2(62, 0), new(690, ye[i]), right[i].Faint);
                for (var i = 7; i > 0; i--) o.DrawCircle(hub, 60 + i * 4, Ui.Gold.A(.02f));
                var share = m.Buy >= 1 ? (float)Math.Clamp(m.Fulfillment, 0, 1) : 0;
                o.DrawArc(hub, 62, 0, Mathf.Tau, 96, new Color(1, 1, 1, .1f), 7, true);
                if (share > 0) o.DrawArc(hub, 62, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * share, 96, share < CityWorks.SevereLine ? new("d0685e") : share < CityWorks.ShortageLine ? new("d8b46a") : new("a9c58c"), 7, true);
            }
        }).FullRect();
        main.Add(BuildScreen.Disc(BuildScreen.GoodIcon(good), 104, false)).At(hub.X - 52, hub.Y - 52);
        main.Add(Ui.Text(m.Buy >= 1 ? $"{m.Fulfillment * 100:0}% supplied" : "not asked for", "AB", 19, Ui.Cream, 1, HorizontalAlignment.Center)).At(hub.X - 100, hub.Y + 78, 200, 26);
        if (State.Works.Bales.TryGetValue(good, out var held)) main.Add(Ui.Text(FormattableString.Invariant($"{held:0} in your store"), "FR", 13, Ui.Dim, 1, HorizontalAlignment.Center)).At(hub.X - 100, hub.Y + 102, 200, 18);
    }

    /// Lays cards down the middle of a column and gives back where their threads fasten.
    private List<float> Column(List<(string Icon, string Title, string Text, Color Tone, bool Faint, Action? Go)> items, float x)
    {
        // More cards than one column holds are set closer.
        var step = Math.Min(66f, 552f / Math.Max(1, items.Count));
        var tall = Math.Min(58, step - 4);
        var y = Math.Max(114, 372 - items.Count * step / 2);
        var middles = new List<float>();
        foreach (var (icon, title, text, tone, faint, go) in items)
        {
            var row = main.Add(new WorkTile { Disabled = go is null }).At(x, y, 384, tall);
            row.Modulate = new(1, 1, 1, faint ? .62f : 1);
            if (go is not null) row.Pressed += go;
            if (tall >= 44)
            {
                row.Add(BuildScreen.Disc(icon, 38, false)).At(9, (tall - 38) / 2);
                row.Add(Ui.Text(title, "AB", 17, Ui.Cream)).At(58, tall / 2 - 23, 316, 24);
                row.Add(Ui.Text(text, "FR", 13, tone)).At(58, tall / 2 + 1, 316, 18);
            }
            else
            {
                row.Add(Ui.Image($"Icons/{icon}.png")).At(9, (tall - 20) / 2, 20, 20);
                row.Add(Ui.Text(title, "AB", 15, Ui.Cream)).At(38, (tall - 22) / 2, 130, 22);
                row.Add(Ui.Text(text, "FR", 12, tone, 1, HorizontalAlignment.Right)).At(164, (tall - 17) / 2, 210, 17);
            }
            middles.Add(y + tall / 2);
            y += step;
        }
        return middles;
    }

    private static string Ordinal(int n) => n switch { 1 => "first", 2 => "second", 3 => "third", 4 => "fourth", _ => $"{n}th" };

    // ---- bottom: what is on the way --------------------------------------------------------------

    private void FillFoot()
    {
        foot.Add(BuildScreen.Caps("On the way")).At(34, 30, 120, 16);
        var x = 166f;
        void Tile(string icon, string title, string text, float share)
        {
            if (x > 1340) return;
            var tile = foot.Add(new WorkTile { Share = share, MouseDefaultCursorShape = CursorShape.Arrow }).At(x, 24, 228, 60);
            tile.Add(BuildScreen.Disc(icon, 38, false)).At(9, 10);
            tile.Add(Ui.Text(title, "AB", 16, Ui.Cream)).At(56, 8, 166, 22);
            tile.Add(Ui.Text(text, "FR", 12, Ui.Gold)).At(56, 31, 166, 16);
            x += 236;
        }
        if (Abroad.Voyage is { } v)
            Tile("globe", ForeignMarkets.Get(v.Port).Name, $"expedition, back in {Weeks(Math.Max(1, v.Returns - State.Week))}", (State.Week - v.Left) / (float)Math.Max(1, v.Returns - v.Left));
        foreach (var f in Abroad.AtSea.OrderBy(f => f.Arrives))
            Tile(BuildScreen.GoodIcon(f.Good), FormattableString.Invariant($"{f.Quantity:0} {GoodName(f.Good).ToLowerInvariant()}"), $"from {ForeignMarkets.Get(f.From).Name}, {Weeks(Math.Max(1, f.Arrives - State.Week))}",
                Math.Clamp(1 - (f.Arrives - State.Week) / (float)Math.Max(1, ForeignMarkets.Get(f.From).Weeks), 0, 1));
        if (x < 200) foot.Add(Ui.Text("No ship is under way. Set a standing order with a country, and it is repeated at every sale.", "AI", 17, Ui.Dim)).At(166, 40, 900, 26);
    }

    private static RichTextLabel Rich(string text, int size, float width, Color color) => BuildScreen.Rich(text, size, width, color);
    private static string Weeks(int weeks) => weeks == 1 ? "1 week" : $"{weeks} weeks";
}

/// A standing from 0 to 100 with the line where the doors close.
public partial class StandingBar : Control
{
    public float Value;
    public bool Plain;
    public StandingBar() => MouseFilter = MouseFilterEnum.Ignore;

    public override void _Draw()
    {
        var (w, h) = (Size.X, Size.Y);
        DrawRect(new Rect2(0, 0, w, h), new Color(1, 1, 1, .09f));
        var (a, b) = Plain ? (new Color("5c5146"), new Color("8d7f68")) : Value <= ForeignMarkets.OpenAt ? (new Color("8c322d"), new Color("d0685e")) : Value >= 65 ? (new Color("7f9a64"), new Color("a9c58c")) : (new Color("8c6b3d"), new Color("d8b46a"));
        var end = w * Math.Clamp(Value / 100, 0, 1);
        DrawPolygon([new(0, 0), new(end, 0), new(end, h), new(0, h)], [a, b, b, a]);
        DrawLine(new(0, .5f), new(end, .5f), new Color(1, 1, 1, .18f), Ui.Hair);
        var gate = w * ForeignMarkets.ShutAt / 100;
        DrawLine(new(gate, -2), new(gate, h + 2), new Color("c0564f"), 1.5f);
    }
}

/// How much of a stock the city asks for: nothing, a quarter, a half, three quarters or all of it.
public partial class OrderDial : Control
{
    public int Value;
    public Action<int>? Picked;
    private int over = -1;
    private static readonly string[] Words = ["nothing", "a quarter", "half", "three quarters", "all of it"];

    public OrderDial()
    {
        MouseDefaultCursorShape = CursorShape.PointingHand;
        MouseExited += () => { over = -1; QueueRedraw(); };
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouse mouse)
        {
            var at = Math.Clamp((int)(mouse.Position.X / (Size.X / 5)), 0, 4);
            if (at != over) { over = at; TooltipText = $"Ask for {Words[at]} at every sale"; QueueRedraw(); }
        }
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { AcceptEvent(); Picked?.Invoke(over); }
    }

    public override void _Draw()
    {
        var step = Size.X / 5;
        var shown = over >= 0 ? over : Value;
        DrawLine(new(step / 2, 9), new(Size.X - step / 2, 9), Ui.RuleColor.A(.5f), Ui.Hair);
        if (Value > 0) DrawLine(new(step / 2, 9), new(step * (Value + .5f), 9), Ui.Gold, 2);
        for (var i = 0; i < 5; i++)
        {
            var c = new Vector2(step * (i + .5f), 9);
            if (i == over) this.DrawDiamond(c, 22, Ui.Gold.A(.2f));
            this.DrawDiamond(c, i == Value ? 15 : 10, i <= Value && Value > 0 || i == Value ? Ui.Gold : new Color("6d5d45"));
        }
        DrawString(Ui.Font("AI"), new(0, 34), Words[shown], HorizontalAlignment.Center, Size.X, 15, over >= 0 && over != Value ? Ui.GoldLight : Value == 0 ? Ui.Dim : Ui.Cream);
    }
}

/// One good in the grid, with its supply as a line beneath.
public partial class GoodTile : WorkTile
{
    public string Picture = "";
    public GoodTile() => TextureFilter = TextureFilterEnum.LinearWithMipmaps;

    public override void _Draw()
    {
        base._Draw();
        var lit = Chosen || IsHovered();
        DrawTextureRect(Ui.Tex($"Icons/{Picture}.png"), new Rect2(11, 9, Size.X - 22, Size.Y - 22), false, new Color(1, 1, 1, lit ? 1 : .8f));
    }
}
