using Godot;
using Sim.Core;
using Sim.Economy;

namespace Victoria.UI;

/// The builders' page: what the city lacks on the left, the chosen work with its chain of
/// consequences and the three who could pay for it in the middle, and every other work along the bottom.
public partial class BuildScreen : Control
{
    public SimState State = null!;
    public Action? Closed;
    /// Runs a command; the owner refreshes the game afterwards.
    public Action<PlayerCommand>? Order;

    /// Opens the page of a good: who makes it, who needs it and who sells it.
    public Action<string>? Abroad;
    /// Opens the council page on a study or a law.
    public Action<string, string>? Council;
    /// Opens the page where a task of the first year is done.
    public Action<WorkTask>? Lead;

    private sealed record Look(string Title, string Works, string Text, string Icon);
    private static readonly Dictionary<string, Look> Looks = new()
    {
        ["water_mill"] = new("Enlarge the water mills", "Water mills", "Three new pairs of millstones on the river.", "mill"),
        ["bakery"] = new("Build bakeries", "Bakeries", "Four new ovens near the markets.", "bread"),
        ["fishing_boat"] = new("Launch fishing boats", "Fishing boats", "Five new boats for the gulf.", "boat"),
        ["olive_grove_press"] = new("Plant olive groves", "Olive groves", "Three terraces of trees and a stone press.", "olive"),
        ["saltworks"] = new("Dig salt pans", "Salt pans", "Shallow ponds where the sun does the work.", "salt"),
        ["cheesemaker"] = new("Open dairies", "Dairies", "Three houses that turn the shepherds' milk into cheese.", "cheese"),
        ["winery"] = new("Open wineries", "Wineries", "Three presses and a cool cellar.", "wine"),
        ["molasses_press"] = new("Set up molasses presses", "Molasses presses", "Two kettles that boil grapes down to syrup.", "molasses"),
        ["raisin_dryer"] = new("Lay out raisin yards", "Raisin yards", "Two drying yards. Raisins travel well.", "grapes"),
        ["fig_dryer"] = new("Lay out fig yards", "Fig yards", "Two drying yards. Europe pays well for figs.", "figs"),
        ["wheat_farm"] = new("Plough wheat fields", "Wheat fields", "Eight new fields with their barns.", "wheat"),
        ["barley_farm"] = new("Plough barley fields", "Barley fields", "Five new fields with their barns, on drier land.", "barley"),
        ["cotton_farm"] = new("Plant cotton", "Cotton fields", "Three wide fields on the plain. Spinners need them.", "cotton"),
        ["shepherd"] = new("Bring in flocks", "Flocks", "Four flocks: wool, milk, hides and tallow at once.", "sheep"),
        ["vineyard"] = new("Plant vineyards", "Vineyards", "Three slopes of vines.", "grapes"),
        ["fig_orchard"] = new("Plant fig orchards", "Fig orchards", "Three orchards in the warm valleys.", "figs"),
        ["hemp_farm"] = new("Sow hemp", "Hemp fields", "Two fields. Rope and sails begin here.", "hemp"),
        ["madder_farm"] = new("Sow madder", "Madder fields", "Two fields of the red root the dyers want.", "roots"),
        ["valonia_grove"] = new("Gather valonia", "Valonia oaks", "Two groves whose acorn cups tan leather.", "acorn"),
        ["tobacco_farm"] = new("Plant tobacco", "Tobacco fields", "Two fields of a new and disputed leaf.", "tobacco"),
        ["apiary"] = new("Set out beehives", "Beehives", "Honey for the table, wax for the candles.", "honey"),
        ["lumberyard"] = new("Open a timber yard", "Timber yards", "Planks and beams. Nothing in the city is built without them.", "timber"),
        ["quarry"] = new("Open a quarry", "Quarries", "Stone and clay for every wall in the city.", "stone"),
        ["charcoal_burner"] = new("Burn charcoal", "Charcoal burners", "Six kilns in the woods. No forge burns without them.", "charcoal"),
        ["smith"] = new("Open smithies", "Smithies", "Two forges for tools. Their iron always comes from abroad.", "anvil"),
        ["brickworks"] = new("Open brick kilns", "Brick kilns", "Two kilns for bricks and tiles.", "bricks"),
        ["ropewalk"] = new("Lay a rope walk", "Rope walks", "One long shed where hemp turns into rigging.", "rope"),
        ["tannery"] = new("Open tanneries", "Tanneries", "Two yards that turn hides into leather. Keep them downwind.", "leather"),
        ["dyeworks"] = new("Open dye works", "Dye works", "Two rows of vats. Dyed cloth is worth far more.", "dye"),
        ["cotton_spinner"] = new("Open spinning rooms", "Spinning rooms", "Two rooms of wheels that turn cotton into yarn.", "spindle"),
        ["weaver"] = new("Set up looms", "Looms", "Two weavers' houses for cotton cloth.", "cloth"),
        ["wool_spinner"] = new("Open wool rooms", "Wool rooms", "A room that turns fleece into yarn.", "wool"),
        ["aba_weaver"] = new("Set up aba looms", "Aba looms", "Coarse warm cloth for cloaks and soldiers.", "coat"),
        ["silk_workshop"] = new("Open a silk workshop", "Silk workshops", "The dearest cloth of all. Raw silk comes from abroad.", "silk"),
        ["carpet_weaver"] = new("Set up carpet looms", "Carpet looms", "Slow work that kings buy.", "carpet"),
        ["soapworks"] = new("Open soap works", "Soap works", "Two boilers that turn olive oil into soap.", "soap"),
        ["chandler"] = new("Open candle makers", "Candle makers", "Two shops. Longer evenings for the whole city.", "candles"),
        ["cobbler"] = new("Open cobblers", "Cobblers", "Two shops that need the tanners' leather.", "boots"),
        ["potter"] = new("Open potteries", "Potteries", "Two wheels and a kiln. Oil and wine travel in jars.", "pottery"),
        ["coppersmith"] = new("Open a coppersmith", "Coppersmiths", "Kettles for kitchens, dyers and syrup makers.", "copper"),
        ["sailmaker"] = new("Open a sail loft", "Sail lofts", "One loft. Every merchant ship needs new sails.", "sail"),
        ["shipyard"] = new("Lay down a shipyard", "Shipyards", "New hulls, so that every trade line carries more.", "galleon"),
        ["caravanserai"] = new("Build a caravanserai", "Caravanserais", "Rooms and mules. The caravans carry more.", "camel"),
        ["powderworks"] = new("Open a powder mill", "Powder mills", "Powder for the harbour guns, far from the houses.", "gunpowder"),
        ["bathhouse"] = new("Build bathhouses", "Bathhouses", "Two baths. A clean city is a contented one.", "bath"),
        ["coffeehouse"] = new("Open coffeehouses", "Coffeehouses", "Two rooms full of talk. The coffee comes from abroad.", "beans"),
    };
    private static readonly Dictionary<string, string> GoodIcons = new()
    {
        ["olive_oil"] = "olive", ["olives"] = "olive", ["cotton_yarn"] = "yarn", ["wool_yarn"] = "yarn", ["raw_silk"] = "yarn", ["millet"] = "wheat", ["bulgur"] = "wheat", ["sesame"] = "wheat",
        ["valonia"] = "acorn", ["madder"] = "roots", ["raw_hides"] = "leather", ["milk"] = "molasses", ["beeswax"] = "honey", ["tallow"] = "candles", ["raisins"] = "grapes", ["dried_figs"] = "figs",
        ["aba"] = "coat", ["silk_cloth"] = "silk", ["broadcloth"] = "coat", ["hint_cloth"] = "cloth", ["sailcloth"] = "sail", ["footwear"] = "boots", ["copperware"] = "copper", ["ship"] = "galleon",
        ["coffee"] = "beans", ["coffeehouse"] = "beans", ["bathhouse"] = "bath", ["transport"] = "camel", ["opium"] = "roots",
    };
    public static string GoodIcon(string good)
    {
        var icon = (Lexicon.Governed, good) switch
        {
            ("beijing_1600" or "osaka_1600", "coffee" or "coffeehouse") => "tea", ("osaka_1600", "bread" or "bakery") => "rice",
            ("malacca_1600" or "manila_1600", "coffee" or "coffeehouse") => "betel", ("malacca_1600" or "manila_1600", "olives" or "olive_oil") => "coconut", ("timbuktu_1600", "olives" or "olive_oil") => "acorn", ("timbuktu_1600", "barley") => "wheat",
            _ => GoodIcons.GetValueOrDefault(good, good),
        };
        return ResourceLoader.Exists($"res://Art/UI/Icons/{icon}.png") ? icon : "question";
    }
    private static readonly Color Soft = new("d9ccb0"), Rose = new("e58a80"), Leaf = new("b9d19c");

    private VBoxContainer lack = null!;
    private Control main = null!, others = null!;
    private string selected = "";
    private bool chosen;
    private string group = "table";
    /// The row along the bottom turns to the group of a work picked elsewhere.
    private bool follow = true;
    /// The middle shows how the trade works instead of who enlarges it.
    private bool ways;

    public static string WorkName(string def) => Looks.ContainsKey(def) ? Seen(def).Works : Names.Of(def);
    public static string WorkIcon(string def) => Looks.ContainsKey(def) ? Seen(def).Icon : "trowel";
    /// Beijing and Osaka serve tea in the houses where the other cities serve coffee, and Osaka boils its flour.
    private static Look Seen(string def) => (Lexicon.Governed, def) switch
    {
        ("beijing_1600", "coffeehouse") => new("Open teahouses", "Teahouses", "Two rooms full of talk. The tea comes up the canal.", "tea"),
        ("osaka_1600", "coffeehouse") => new("Open teahouses", "Teahouses", "Two rooms and a small garden. The tea comes down the river from Uji.", "tea"),
        ("osaka_1600", "bakery") => new("Open noodle kitchens", "Noodle kitchens", "Four new kettles near the building sites.", "rice"),
        ("malacca_1600", "coffeehouse") => new("Open betel houses", "Betel houses", "Areca nut, lime and a leaf, and the whole quarter's gossip.", "betel"),
        ("malacca_1600", "olive_grove_press") => new("Plant a coconut grove", "Coconut groves", "Palms along the beach and an ox at the press.", "coconut"),
        ("malacca_1600", "wheat_farm") => new("Plant sago groves", "Sago groves", "Swamp up the river. One trunk feeds a man for a year.", "wheat"),
        ("malacca_1600", "caravanserai") => new("Build a merchants' lodge", "Merchants' lodges", "Rooms and strong doors. The merchants wait here for the wind.", "camel"),
        ("manila_1600", "coffeehouse") => new("Open betel houses", "Betel houses", "Buyo in a box of brass, and nobody talks business before the box has gone round.", "betel"),
        ("manila_1600", "olive_grove_press") => new("Plant a coconut grove", "Coconut groves", "Palms along the bay and a carabao at the press.", "coconut"),
        ("manila_1600", "wheat_farm") => new("Clear fields up the river", "Grain fields", "Two fields of dry rice and millet along the Pasig.", "wheat"),
        ("manila_1600", "caravanserai") => new("Build a merchants' lodge", "Merchants' lodges", "Rooms and strong doors for the captains who miss the wind.", "camel"),
        ("manila_1600", "ropewalk") => new("Lay a rope walk", "Rope walks", "One long shed where abaca turns into rigging. The best ropes in the world.", "rope"),
        ("timbuktu_1600", "coffeehouse") => new("Open kola stalls", "Kola stalls", "A mat, some shade and a basket of nuts in wet leaves. Whoever splits one with you will also tell you the news.", "beans"),
        ("timbuktu_1600", "wheat_farm") => new("Sow where the flood was", "Flood fields", "The river goes down in spring and leaves black mud behind. Wheat stands on it before the heat comes.", "wheat"),
        ("timbuktu_1600", "barley_farm") => new("Sow sorghum", "Sorghum fields", "Five fields on the drier ground behind the dunes. It lives on very little.", "wheat"),
        ("timbuktu_1600", "fishing_boat") => new("Launch Sorko boats", "Sorko boats", "Five boats sewn from planks. The fishermen know every arm of the river by name.", "boat"),
        ("timbuktu_1600", "bakery") => new("Build street ovens", "Street ovens", "Four round ovens of clay at the street corners. Every neighbourhood bakes in its own.", "bread"),
        ("timbuktu_1600", "water_mill") => new("Set up querns", "Grain querns", "Three yards of millstones turned by hand. No water here will turn them.", "mill"),
        ("timbuktu_1600", "brickworks") => new("Open brick yards", "Brick yards", "Two yards at the ponds. Mud, straw and ten days of sun.", "bricks"),
        ("timbuktu_1600", "charcoal_burner") => new("Burn charcoal", "Charcoal burners", "Six kilns in the acacia scrub. Every year they stand a little further off.", "charcoal"),
        ("timbuktu_1600", "quarry") => new("Dig banco pits", "Clay pits", "Grey clay from the pond beds, and a little white stone from the desert.", "stone"),
        ("timbuktu_1600", "caravanserai") => new("Build caravan yards", "Caravan yards", "Walls, a well and room for two hundred camels at the north gate.", "camel"),
        ("mexico_1600", "coffeehouse") => new("Open chocolate houses", "Chocolate houses", "Two rooms, a stone for the cacao and a jug that goes from hand to hand. The ladies have it brought to church.", "beans"),
        ("mexico_1600", "wheat_farm") => new("Plough at Tacubaya", "Wheat fields", "Two fields on the slopes in the west, above the reach of the lake.", "wheat"),
        ("mexico_1600", "barley_farm") => new("Lay out chinampas", "Chinampas", "Five long beds of mud and willow in the sweet water of the south. Maize stands on them all year.", "seed"),
        ("mexico_1600", "fishing_boat") => new("Launch lake canoes", "Lake canoes", "Five dugouts for whitefish and ducks. The nets are older than the city.", "boat"),
        ("mexico_1600", "bakery") => new("Open bakeries", "Bakeries", "Four ovens for the bread of the Spanish streets. The rest of the city slaps tortillas.", "bread"),
        ("mexico_1600", "brickworks") => new("Open adobe yards", "Adobe yards", "Two yards of mud and straw. Lay the walls on stone, or the next flood takes them.", "bricks"),
        ("mexico_1600", "quarry") => new("Cut tezontle", "Tezontle quarries", "Red stone full of holes. It is so light that walls of it do not sink.", "stone"),
        ("mexico_1600", "saltworks") => new("Scrape the salt shore", "Salt mounds", "Earth from the edge of Texcoco, washed and boiled in clay pots.", "salt"),
        ("mexico_1600", "caravanserai") => new("Build mule yards", "Mule yards", "Stables, blacksmiths and beds for the drivers at the causeway.", "camel"),
        ("mexico_1600", "bathhouse") => new("Heat steam baths", "Steam baths", "Two temazcales, low domes where water hisses on hot stones.", "bath"),
        ("mexico_1600", "silk_workshop") => new("Set up silk looms", "Silk looms", "Velvet and taffeta from the thread of the Mixteca and of China.", "silk"),
        ("osaka_1600", "caravanserai") => new("Build a packhorse inn", "Packhorse inns", "Rooms and stables. The roads carry more.", "camel"),
        _ => Looks[def],
    };
    private string GoodName(string good) => Names.Of(State.Defs.Goods[good].Name);
    private CityWorks Works => State.Works;

    public override void _Ready()
    {
        this.FullRect();
        MouseFilter = MouseFilterEnum.Stop;
        this.Add(Ui.Image("Paintings/build.jpg", true)).FullRect();
        this.Add(Ui.Vignette(.2f, .8f)).FullRect();
        this.Add(Ui.Image("Bands/bottom.png")).Across(826, 134);
        var page = this.Frame(.5f);
        page.Add(Ui.Panel()).At(26, 88, 372, 730);
        page.Add(Ui.Panel()).At(414, 88, 1160, 730);
        var scroll = page.Add(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }).At(60, 120, 316, 664);
        lack = scroll.Add(new VBoxContainer { CustomMinimumSize = new(302, 0) });
        lack.AddThemeConstantOverride("separation", 0);
        main = page.Add(new Control { MouseFilter = MouseFilterEnum.Ignore }).At(454, 116, 1080, 680);
        others = page.Add(new Control { MouseFilter = MouseFilterEnum.Ignore }).At(0, 836, 1600, 120);
        var close = page.Add(new TextItem { Text = "×", NormalSize = 30, SelectedSize = 30, NormalColor = Ui.Gold, NormalAlpha = .8f, SelectedFont = "AR",
            RuleOnHover = false, TooltipText = "Close · Esc" }).At(1516, 104, 34, 40);
        close.Pressed += () => Closed?.Invoke();
    }

    /// Opens on the given work, or on the one the city needs most. A work ending in ":ways" opens on how it works.
    public void Open(string def = "")
    {
        ways = def.EndsWith(":ways");
        def = def.Split(':')[0];
        chosen = def != "";
        selected = def;
        follow = true;
        Refresh();
    }

    public void Refresh()
    {
        if (!IsInsideTree() || !Works.Enabled) return;
        var shortages = Works.Shortages(State);
        // Until the player picks something, the page follows the worst shortage nobody is working on yet.
        if (!chosen || !Looks.ContainsKey(selected))
            selected = shortages.FirstOrDefault(x => Works.Active.All(p => p.DefId != x.DefId))?.DefId ?? (shortages.Count > 0 ? shortages[0].DefId : "water_mill");
        if (CityWorks.Groups.FirstOrDefault(g => g.Works.Contains(selected)) is { } home && (follow || CityWorks.Groups.All(g => g.Id != group))) group = home.Id;
        follow = false;
        foreach (var box in new Control[] { lack, main, others }) foreach (var child in box.GetChildren()) { box.RemoveChild(child); child.QueueFree(); }
        FillLack(shortages);
        FillWork(shortages);
        FillOthers(shortages);
    }

    private void Choose(string def)
    {
        Sound.Play("slip", -6);
        (selected, chosen, follow) = (def, true, true);
        Refresh();
    }

    // ---- left: what is missing, and what to do about it ------------------------------------------

    private void FillLack(List<Shortage> shortages)
    {
        lack.Add(Ui.Text(shortages.Count == 0 ? "Nothing is lacking" : "What the city lacks", "AB", 23, Ui.Cream));
        Gap(lack, 8);
        var first = shortages.FirstOrDefault();
        if (first is not null)
        {
            var row = lack.Add(new GlowRow { CustomMinimumSize = new(302, 104), Chosen = selected == first.DefId, TooltipText = $"Show: {WorkName(first.DefId)}" });
            row.Pressed += () => Choose(first.DefId);
            row.Add(Disc(GoodIcon(first.Good), 44, true)).At(12, 8);
            row.Add(Ui.Text(GoodName(first.Good), "AB", 20, Ui.Cream)).At(68, 15, 140, 28);
            row.Add(Ui.Text(Percent(first.Met), "AB", 25, Rose, 1, HorizontalAlignment.Right)).At(196, 11, 94, 34);
            row.Add(new Bar { Share = (float)first.Met, Low = true }).At(12, 60, 278, 7);
            row.Add(Ui.Text(first.Makes == first.Good ? $"{WorkName(first.DefId)} make too little of it." : $"It waits for {GoodName(first.Makes).ToLowerInvariant()}: enlarge the {WorkName(first.DefId).ToLowerInvariant()}.",
                "FR", 13, Ui.Dim)).At(12, 75, 284, 20);
        }
        foreach (var x in shortages.Skip(1).Take(4))
        {
            var row = lack.Add(new GlowRow { CustomMinimumSize = new(302, 34), Chosen = selected == x.DefId, Strength = .1f, TooltipText = $"Show: {WorkName(x.DefId)}" });
            row.Pressed += () => Choose(x.DefId);
            row.Add(Ui.Image($"Icons/{GoodIcon(x.Good)}.png")).At(6, 7, 20, 20);
            row.Add(Ui.Text(GoodName(x.Good), "FR", 14, Ui.Cream)).At(36, 7, 110, 20);
            row.Add(new Bar { Share = (float)x.Met, Low = x.Met < CityWorks.SevereLine, Middling = true }).At(136, 15, 108, 5);
            row.Add(Ui.Text(Percent(x.Met), "FS", 13, x.Met < CityWorks.SevereLine ? Rose : Ui.Gold, 1, HorizontalAlignment.Right)).At(248, 8, 46, 18);
        }
        if (shortages.Count > 5) lack.Add(Ui.Text($"and {shortages.Count - 5} more, less pressing", "AI", 14, Ui.Dim));
        Gap(lack, 14);
        FillRoom();
        Gap(lack, 16);
        if (Works.CurrentTask is { } current && State.Week < Works.Began + 53) FillTasks(current); else FillChapter();
    }

    /// What the city can carry: trades by its people and its name, work by the hands it has.
    private void FillRoom()
    {
        lack.Add(Caps("What the city can carry"));
        var (trades, room) = (Works.Trades(State).Count(), Works.TradeRoom(State));
        var next = CityWorks.NameSteps.FirstOrDefault(n => State.Reputation < n);
        Row("New trades", $"{trades} of {room}", trades / (float)Math.Max(1, room), trades > room,
            $"No city can make everything. Yours has room for {room} new kinds of trade:\none more for every {CityWorks.PeoplePerTrade:N0} people ({State.Population:N0} now)" + (next > 0 ? $", and one more at {next} reputation." : ".") +
            (trades > room ? "\nThere are more than it can carry, so every workshop makes less." : ""));
        var hands = Works.Hands(State);
        Row("Jobs with hands", Percent(hands), (float)hands, hands < .9, "Every new work needs people. Families move here week by week, faster to a city\nwith a good name and full shelves. Until they come, the workshops share the hands there are.");
        var tools = Works.ToolsLeft(State);
        Row("Tools in good order", Percent(tools), (float)tools, tools < .4, "Tools wear out, and fields and workshops make up to a fifth less with worn ones.\nSmiths need iron, and all iron comes from abroad.");

        void Row(string title, string value, float share, bool low, string tip)
        {
            var row = lack.Add(new Control { CustomMinimumSize = new(302, 30), MouseFilter = MouseFilterEnum.Pass, TooltipText = tip });
            row.Add(Ui.Text(title, "FR", 13, Ui.Cream)).At(0, 4, 160, 18);
            row.Add(new Bar { Share = share, Low = low, Middling = true }).At(136, 12, 84, 5);
            row.Add(Ui.Text(value, "FS", 13, low ? Rose : Ui.Gold, 1, HorizontalAlignment.Right)).At(224, 4, 70, 18);
        }
    }

    private void FillTasks(WorkTask current)
    {
        lack.Add(Caps($"Your first year · {Works.TasksDone.Count} of {CityWorks.Tasks.Length}"));
        Gap(lack, 6);
        // The last one done, the one at hand and the next two: a road, not a list of duties.
        var at = Array.IndexOf(CityWorks.Tasks, current);
        foreach (var task in CityWorks.Tasks.Where((t, i) => i >= at - 1 && i <= at + 2))
        {
            var on = task == current;
            var done = Works.TasksDone.Contains(task.Id);
            Step(Works.Say(task.Title), on, done);
            if (!on) continue;
            lack.Add(Rich($"[color=#{Ui.Gold.ToHtml(false)}]How[/color]  {Works.Say(task.How)}", 13, 270, Ui.Dim, 32));
            lack.Add(Rich($"[color=#{Ui.Gold.ToHtml(false)}]Why[/color]  {Works.Say(task.Why)}", 13, 270, Ui.Dim, 32));
            if (task.Page != "build")
            {
                var line = lack.Add(new Control { CustomMinimumSize = new(302, 26), MouseFilter = MouseFilterEnum.Ignore });
                var go = line.Add(new TextItem { Text = "Take me there", NormalFont = "AI", SelectedFont = "AI", NormalSize = 16, SelectedSize = 16, NormalColor = Ui.Gold, NormalAlpha = 1, SelectedColor = Ui.Cream,
                    RuleOnHover = false, Alignment = HorizontalAlignment.Left }).At(32, 0, 200, 26);
                go.Pressed += () => Lead?.Invoke(task);
            }
            Gap(lack, 6);
        }
    }

    private void FillChapter()
    {
        if (Works.CurrentChapter(State) is not { } chapter)
        {
            lack.Add(Caps("The century"));
            lack.Add(Rich("Every chapter is complete. What stands from here on is yours.", 13, 290, Ui.Dim));
            return;
        }
        lack.Add(Caps($"Chapter {Works.ChaptersDone + 1} of {CityWorks.Chapters.Length}"));
        lack.Add(Ui.Text(Works.Say(chapter.Title), "AB", 20, Ui.Cream));
        lack.Add(Rich($"[i]{Works.Say(chapter.Why)}[/i]", 15, 290, Ui.Dim));
        Gap(lack, 8);
        foreach (var goal in Works.Goals(State, chapter.Id))
        {
            var met = goal.Now >= goal.Target;
            var row = lack.Add(new Control { CustomMinimumSize = new(302, 40), MouseFilter = MouseFilterEnum.Ignore });
            row.Add(Ui.Text(goal.Text, "FR", 13, met ? Leaf : Ui.Cream)).At(0, 2, 210, 18);
            row.Add(Ui.Text($"{goal.Now:N0} / {goal.Target:N0}", "FS", 13, met ? Leaf : Ui.Gold, 1, HorizontalAlignment.Right)).At(180, 2, 114, 18);
            row.Add(new Bar { Share = (float)Math.Clamp(goal.Now / goal.Target, 0, 1) }).At(0, 26, 294, 5);
        }
        lack.Add(Rich($"[color=#{Ui.Gold.ToHtml(false)}]Reward[/color]  {chapter.Reward}.", 13, 290, Ui.Dim));
        if (Works.Year != "")
        {
            Gap(lack, 12);
            lack.Add(Caps("Plan of the year"));
            lack.Add(Rich($"{Works.Say(CityWorks.YearPlans.First(p => p.Id == Works.Year).Title)}, {Weeks(Works.YearUntil - State.Week)} left", 13, 290, Ui.Dim));
        }
    }

    private void Step(string title, bool on, bool done)
    {
        var row = lack.Add(new Control { CustomMinimumSize = new(302, on ? 28 : 27), MouseFilter = MouseFilterEnum.Ignore });
        row.Add(new Ornament
        {
            Paint = o =>
            {
                var c = new Vector2(10, 13);
                if (on) for (var i = 4; i > 0; i--) o.DrawCircle(c, 8 + i * 2, Ui.Gold.A(.05f));
                o.DrawArc(c, 7.5f, 0, Mathf.Tau, 32, on ? Ui.Gold : done ? Leaf.A(.8f) : new Color("6d5d45"), 1.5f, true);
                if (on) o.DrawCircle(c, 3.6f, Ui.Gold);
                if (done) o.DrawPolyline([c + new Vector2(-3.5f, 0), c + new Vector2(-1, 3), c + new Vector2(4, -3.5f)], Leaf, 1.8f, true);
            }
        }).At(0, 0, 22, 27);
        row.Add(Ui.Text(title, on ? "AB" : "AR", on ? 18 : 16, on ? Ui.Cream : done ? Leaf : Ui.Dim, on ? 1 : done ? .75f : .6f)).At(32, on ? 0 : 2, 260, 24);
    }

    // ---- middle: the chosen work -----------------------------------------------------------------

    private void FillWork(List<Shortage> shortages)
    {
        var look = Seen(selected);
        var plan = CityWorks.Plan(selected)!;
        var active = Works.Active.FirstOrDefault(p => p.DefId == selected);
        main.Add(Disc(look.Icon, 60, false)).At(0, 2);
        main.Add(Ui.Text(look.Title, "AB", 32, Ui.Cream)).At(78, -4, 620, 42);
        main.Add(Ui.Text(Works.Say(look.Text), "AI", 16, Ui.Dim)).At(78, 38, 700, 24);
        FillCrews();

        var f = Works.Forecast(State, selected);
        var next = shortages.FirstOrDefault(x => x.DefId != selected && x.Good != f.Makes && Works.Active.All(p => p.DefId != x.DefId))?.DefId ?? "";
        if (f.NextGood != "" && f.NextAfter < CityWorks.ShortageLine && CityWorks.BuildingFor(State, f.NextGood) is { Length: > 0 } feeder) next = feeder;
        Link(0, GoodIcon(f.Makes), GoodName(f.Makes), f.Before, f.After, f.After > f.Before + .004 ? "of what the city asks for"
            : f.Before >= .995 ? "the rest can be sold abroad" : "nothing gained until its material arrives", false);
        Arrow(347);
        if (f.NextGood != "")
            Link(373, GoodIcon(f.NextGood), "But then, " + GoodName(f.NextGood).ToLowerInvariant(), f.NextMet, f.NextAfter,
                f.NextAfter < CityWorks.ShortageLine ? "the work eats what the city has" : "there is still enough for all", f.NextAfter < CityWorks.ShortageLine);
        else
        {
            var card = Box(new(373, 82, 334, 102), false);
            card.Add(Disc("people", 44, false)).At(18, 29);
            card.Add(Caps("But then, mouths")).At(76, 18, 250, 16);
            card.Add(Ui.Text($"+{CityWorks.Settlers(State, selected)} people", "AB", 24, Ui.Cream)).At(76, 34, 250, 32);
            card.Add(Ui.Text("they work here, and they eat here", "FR", 13, Ui.Dim)).At(76, 68, 250, 18);
        }
        Arrow(720);
        var after = Box(new(746, 82, 334, 102), false, true);
        after.Add(Disc(next == "" ? "laurel" : Seen(next).Icon, 44, false)).At(18, 29);
        after.Add(Caps("Your likely next work")).At(76, 18, 250, 16);
        after.Add(Ui.Text(next == "" ? "Your own wish" : Seen(next).Works, "AB", 21, Ui.Cream)).At(76, 36, 250, 28);
        after.Add(Ui.Text(next == "" ? "nothing else is short" : $"{Works.CostAfter(CityWorks.Plan(next)!, active is null ? selected : ""):N0} akçe after this one", "FR", 13, Ui.Dim)).At(76, 68, 250, 18);
        if (next != "")
        {
            var press = after.Add(new Button { Flat = true, FocusMode = FocusModeEnum.None, MouseDefaultCursorShape = CursorShape.PointingHand }).At(0, 0, 334, 102);
            foreach (var s in new[] { "normal", "hover", "pressed", "focus" }) press.AddThemeStyleboxOverride(s, new StyleBoxEmpty());
            press.Pressed += () => Choose(next);
        }

        FillHelpers();
        var there = State.Buildings.Any(b => b.DefId == selected && b.ConstructionWeeks == 0) && CityWorks.WaysOf(selected).Length > 0;
        if (there) FillTabs();
        if (there && ways) { FillWays(); return; }
        if (active is not null) { FillProgress(active, plan, there); return; }
        if (!there) main.Add(Caps(Works.Unknown(selected) is null ? "Who pays decides who grows strong" : "What the city must learn first")).At(0, 208, 420, 16);
        if (Works.Unknown(selected) is { } study) { FillUnknown(study); return; }
        FillBill();
        for (var i = 0; i < CityWorks.Funders.Length; i++) FillFunder(i * 366, CityWorks.Funders[i], plan);
    }

    private void FillTabs()
    {
        for (var i = 0; i < 2; i++)
        {
            var second = i == 1;
            var tab = main.Add(new TextItem { Text = second ? "How they work" : "Enlarge", NormalSize = 18, SelectedSize = 18, NormalAlpha = .65f, RuleSide = 22, RuleOffset = 1, Selected = ways == second }).At(second ? 112 : -8, 198, second ? 150 : 104, 28);
            tab.Pressed += () => { Sound.Play("page_1", -10); ways = second; Refresh(); };
        }
    }

    /// Timber, stone and iron: what the work takes, what lies in the yard, and a door to whoever sells it.
    private void FillBill()
    {
        var strip = Box(new(0, 236, 1080, 40), false);
        strip.Add(Caps("It takes")).At(18, 13, 90, 16);
        var x = 100f;
        foreach (var (good, quantity) in Works.BillFor(selected))
        {
            var (have, need) = (Works.YardOf(good), Works.YardNeed(good));
            var free = Math.Max(0, have - need);
            var enough = free >= quantity;
            var makes = State.Market[good].Sell > 0;
            var coming = State.Abroad.Coming(good);
            var item = strip.Add(new GlowRow { Strength = .12f, TooltipText = $"The builders' yard holds {have:0} and the works under way still need {need:0}.\n" +
                (good == "iron" ? "No one in the city makes iron. It has to be bought abroad." : makes ? "The city makes some of its own; the yard buys it week by week." : "Nobody in the city makes it. Carters bring a cartload a week, the rest comes from abroad.") + "\nClick to see who sells it." }).At(x, 4, 316, 32);
            item.Pressed += () => Abroad?.Invoke(good);
            item.Add(Ui.Image($"Icons/{GoodIcon(good)}.png")).At(8, 6, 20, 20);
            item.Add(Ui.Text($"{quantity:0} {GoodName(good).ToLowerInvariant()}", "AB", 17, Ui.Cream)).At(38, 4, 110, 24);
            item.Add(Ui.Text(enough ? $"{free:0} to spare in the yard" : coming ? $"{free:0} to spare, more ordered" : makes && good != "iron" ? $"{free:0} to spare, comes slowly" : $"{free:0} to spare, nobody brings it",
                "FR", 13, enough ? Leaf : coming || makes && good != "iron" ? Ui.Gold : Rose)).At(136, 7, 178, 18);
            x += 324;
        }
    }

    /// A craft nobody in the city knows: the study that opens it.
    private void FillUnknown(Study study)
    {
        var card = Box(new(0, 236, 1080, 200), true);
        card.Add(Disc("book", 74, false)).At(26, 30);
        card.Add(Caps("Nobody here knows this craft yet")).At(126, 26, 600, 16);
        card.Add(Ui.Text(study.Title, "AB", 28, Ui.Cream)).At(126, 44, 620, 38);
        card.Add(Rich($"{Works.Say(study.Text)}{(study.Works.Length > 1 ? $" It also opens {string.Join(", ", study.Works.Where(w => w != selected).Select(w => WorkName(w).ToLowerInvariant()))}." : "")}", 15, 590, Soft)).At(126, 86, 600, 46);
        var cost = Works.StudyCost(State, study);
        var done = Works.Learned.GetValueOrDefault(study.Id);
        card.Add(new Bar { Share = (float)Math.Clamp(done / cost, 0, 1), Gold = true }).At(126, 146, 590, 8);
        var why = Works.StudyBlocker(State, study.Id);
        var left = (int)Math.Ceiling((cost - done) / Works.Thought(State));
        card.Add(Ui.Text(Works.Studying == study.Id ? $"The scholars work on it. {Weeks(left)} left" : why is not null ? why : $"{Weeks(left)} of study at today's pace", "FR", 13, why is not null && Works.Studying != study.Id ? Rose : Ui.Gold)).At(126, 162, 590, 18);
        var go = card.Add(new GoldButton { Text = Works.Studying == study.Id ? "Under study" : "Let the scholars study it", Disabled = why is not null, TooltipText = why ?? "" }).At(756, 46, 296, 46);
        go.Pressed += () => Order?.Invoke(new("study", study.Id));
        var see = card.Add(new GoldButton { Text = "See all studies" }).At(756, 104, 296, 46);
        see.Pressed += () => Council?.Invoke("study", study.Id);
        var teacher = CityWorks.TeacherOf(State, study);
        main.Add(Rich(teacher != "" ? $"[b]{Sim.Trade.ForeignMarkets.Get(teacher).Name}[/b] sends a teacher, because your standing there is high. It takes a third less time."
            : $"A teacher from [b]{string.Join("[/b], [b]", study.Teachers.Where(t => State.Abroad.Of(t) is not null).Select(t => Sim.Trade.ForeignMarkets.Get(t).Name))}[/b] would shorten it by a third. They come when your standing there reaches {CityWorks.TeacherStanding}.", 15, 1000, Soft)).At(4, 452, 1070, 44);
    }

    /// The ways this trade can work: what each gives, what it asks for, and who pays for it.
    private void FillWays()
    {
        var all = CityWorks.WaysOf(selected);
        var now = Works.WayOf(selected);
        for (var i = 0; i < all.Length; i++) FillWay(i * 366, all[i], all[i] == now);
    }

    private void FillWay(float x, Way way, bool now)
    {
        var card = Box(new(x, 236, 348, 428), true);
        if (now) card.Add(new Ornament { Paint = o => o.DrawRect(new Rect2(2, 2, 344, 424), Ui.Gold.A(.8f), false, 2) }).FullRect();
        var change = Works.Changing.GetValueOrDefault(selected);
        var coming = change?.To == way.Id;
        card.Add(Ui.Text(way.Title, "AB", 23, Ui.Cream)).At(20, 16, 310, 32);
        card.Add(Ui.Text(now ? "The city works this way now" : coming ? $"Ready in {Weeks(Math.Max(1, change!.Due - State.Week))}" : way.Forever ? "Once done it cannot be undone" : $"{Weeks(way.Weeks)} to change over", "AI", 15,
            now || coming ? Ui.Gold : way.Forever ? Rose : Ui.Dim)).At(20, 46, 310, 20);
        card.Add(Rich(Works.Say(way.Text), 14, 308, Soft)).At(20, 74, 308, 60);
        var y = 142f;
        void Fact(string icon, string text, int tone)
        {
            card.Add(Ui.Image($"Icons/{icon}.png")).At(20, y + 1, 18, 18);
            card.Add(Ui.Text(text, "FR", 14, tone > 0 ? Leaf : tone < 0 ? Rose : Ui.Dim)).At(48, y, 284, 20);
            y += 25;
        }
        string Sign(double share) => $"{(share > 0 ? "+" : "−")}{Math.Abs(share) * 100:0}%";
        if (way.Id == CityWorks.OldWay) Fact("scales", "nothing gained, nobody angered", 0);
        if (way.Output != 0) Fact(look, $"{Sign(way.Output)} made" + (way.Extra != "" ? $", with enough {GoodName(way.Extra).ToLowerInvariant()}" : ""), Math.Sign(way.Output));
        if (way.Input != 0) Fact("chest", $"{Sign(way.Input)} material used", -Math.Sign(way.Input));
        if (way.Hands != 0) Fact("hands", $"{Sign(way.Hands)} hands needed" + (way.Hands < -.1 ? ", others lose their work" : ""), way.Hands < 0 ? 0 : -1);
        if (way.Extra != "") Fact(GoodIcon(way.Extra), $"needs {GoodName(way.Extra).ToLowerInvariant()} every week ({State.Market[way.Extra].Fulfillment * 100:0}% supplied)", State.Market[way.Extra].Fulfillment > .6 ? 0 : -1);
        if (way.Ground < 0) Fact("warning", "wears out: a little less every year", -1);
        if (way.Ground > 0) Fact("laurel", "recovers a little every week", 1);
        var ground = Works.GroundOf(selected);
        if (now && Math.Abs(ground - 1) > .004) Fact(ground < 1 ? "warning" : "laurel", $"the ground gives {ground * 100:0}% of what it did", ground < 1 ? -1 : 1);
        var moved = way.Opinion.Select(o => new Sim.Politics.Reaction(Works.Local(o.Estate), o.Points)).Where(o => State.Estates.ContainsKey(o.Estate)).ToArray();
        if (moved.Length > 0) card.Add(EchoChips.Of(State, moved, 26)).At(20, y + 6, 308, 28);

        if (now || coming) return;
        var why = Works.WayBlocker(State, selected, way.Id);
        if (why is not null) Lock(card, 282, $"[b]Not possible now.[/b] {Works.Say(why)}", new Color("8d7f68"));
        else Lock(card, 282, way.Forever ? "[b]There is no way back.[/b] The old shops and farms disappear, and those who lived by them stay angry for a long time." : "While it changes over, a quarter of the work stands still. You can go back later for half the price.", way.Forever ? new Color("c0564f") : new Color("8a9d72"));
        var study = Works.UnknownWay(way.Id);
        var law = way.Law != "" && !Works.Allows(way.Law);
        var cost = Works.WayCost(State, selected, way);
        var go = card.Add(new GoldButton { Text = study is not null ? "See the study it needs" : law ? "See the law it needs" : cost > 0 ? $"Change for {cost:N0} akçe" : "Change over", Disabled = why is not null && study is null && !law }).At(18, 370, 312, 44);
        go.Pressed += () => { if (study is not null) Council?.Invoke("study", study.Id); else if (law) Council?.Invoke("law", way.Law); else Order?.Invoke(new("way", selected, Choice: way.Id)); };
    }

    private string look => Seen(selected).Icon;

    /// The goods that make this trade work better, each a door to its own page.
    private void FillHelpers()
    {
        var x = 1080f;
        if (Works.Trades(State).Contains(selected))
        {
            var why = Works.CloseBlocker(State, selected);
            x -= 150;
            var drop = main.Add(new TextItem { Text = "Give up this trade", NormalFont = "AI", SelectedFont = "AI", NormalSize = 15, SelectedSize = 15, NormalColor = Rose, NormalAlpha = .9f, SelectedColor = Ui.Cream,
                RuleOnHover = false, Alignment = HorizontalAlignment.Right, Disabled = why is not null, TooltipText = why ?? "Closes all of it for good and makes room for another trade.\nWhat it cost to build is lost." }).At(x, 204, 150, 22);
            drop.Pressed += () => Order?.Invoke(new("trade_close", selected));
        }
        var helpers = CityWorks.Helpers.Where(h => h.DefId == selected).ToArray();
        if (helpers.Length == 0) return;
        var there = State.Buildings.Any(b => b.DefId == selected && b.ConstructionWeeks == 0);
        x -= 14;
        foreach (var h in helpers.Reverse())
        {
            var care = there ? Works.CareOf($"{h.DefId}:{h.Good}") : State.Market[h.Good].Fulfillment;
            x -= 112;
            var chip = main.Add(new GlowRow { Strength = .12f, TooltipText = (h.Good == "tools" ? $"With worn tools this trade makes up to {CityWorks.WornTools * 100:0}% less." : $"With enough {GoodName(h.Good).ToLowerInvariant()} this trade makes {h.Gain * 100:0}% more.") + "\nClick to see where it comes from." }).At(x, 201, 110, 27);
            chip.Add(Ui.Image($"Icons/{GoodIcon(h.Good)}.png")).At(6, 4, 19, 19);
            chip.Add(Ui.Text(GoodName(h.Good), "FR", 12, Ui.Cream)).At(29, 5, 50, 17).ClipText = true;
            chip.Add(Ui.Text(Percent(care), "FS", 12, care < .35 ? Rose : care > .8 ? Leaf : Ui.Gold, 1, HorizontalAlignment.Right)).At(70, 5, 36, 17);
            chip.Pressed += () => Abroad?.Invoke(h.Good);
        }
        main.Add(Ui.Text("Works better with", "AI", 14, Ui.Dim, 1, HorizontalAlignment.Right)).At(x - 128, 205, 120, 20);
    }

    private void FillCrews()
    {
        var busy = Works.Working.Count();
        var crews = Works.Crews;
        var box = main.Add(new Control { MouseFilter = MouseFilterEnum.Pass, TooltipText = $"Each crew works on one order. Orders beyond that wait their turn.\nCrews above the first {CityWorks.OpeningCrews} cost {CityWorks.CrewHire:N0} akçe to hire and {CityWorks.CrewWage:0} a week." }).At(770, 0, 270, 58);
        box.Add(new Ornament
        {
            Paint = o =>
            {
                for (var i = 0; i < CityWorks.MostCrews; i++)
                {
                    var c = new Vector2(262 - (CityWorks.MostCrews - 1 - i) * 21, 13);
                    if (i < busy) { o.DrawDiamond(c, 15, Ui.Gold.A(.25f)); o.DrawDiamond(c, 11, new("8c6b3d")); }
                    else if (i < crews) o.DrawDiamond(c, 13, Ui.Gold);
                    else o.DrawPolyline([c + new Vector2(0, -8), c + new Vector2(8, 0), c + new Vector2(0, 8), c + new Vector2(-8, 0), c + new Vector2(0, -8)], new("6d5d45"), 1, true);
                }
            }
        }).FullRect();
        box.Add(Ui.Text(busy >= crews ? "Every crew is at work" : $"{crews - busy} of {crews} crews free", "FR", 13, Ui.Dim, 1, HorizontalAlignment.Right)).At(0, 4, 138, 18);
        void Hand(string text, int change, float x)
        {
            var reason = Works.CrewBlocker(State, change);
            var item = box.Add(new TextItem { Text = text, NormalFont = "AI", SelectedFont = "AI", NormalSize = 15, SelectedSize = 15, NormalColor = Ui.Gold, NormalAlpha = 1,
                SelectedColor = Ui.Cream, RuleOnHover = false, Disabled = reason is not null, TooltipText = reason ?? (change > 0 ? $"{CityWorks.CrewHire:N0} akçe now, {CityWorks.CrewWage:0} akçe a week" : $"Saves {CityWorks.CrewWage:0} akçe a week") }).At(x, 32, 120, 20);
            item.Pressed += () => Order?.Invoke(new("crews", Value: change));
        }
        Hand("Hire a crew", 1, 158);
        Hand("Send one away", -1, 26);
    }

    private void Link(float x, string icon, string title, double before, double after, string note, bool bad)
    {
        var card = Box(new(x, 82, 334, 102), false);
        card.Add(Disc(icon, 44, bad)).At(18, 29);
        card.Add(Caps(title)).At(76, 18, 250, 16);
        var row = card.Add(new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore }).At(76, 32, 250, 34);
        row.AddThemeConstantOverride("separation", 8);
        row.Add(Ui.Text(Percent(before) + "  ›", "AR", 25, Ui.Dim, .7f));
        row.Add(Ui.Text(Percent(after), "AB", 25, bad ? Rose : after > before + .004 ? Leaf : Ui.Cream));
        card.Add(Ui.Text(note, "FR", 13, Ui.Dim)).At(76, 68, 250, 18);
    }

    private void Arrow(float x) => main.Add(Ui.Text("›", "AR", 28, Ui.Gold, 1, HorizontalAlignment.Center)).At(x - 13, 112, 26, 40);

    private (string Name, string Purse, string Portrait, string Button) Who(string funder) => funder switch
    {
        "city" => ("The city", "from your treasury", Lexicon.Steward, "Build with city money"),
        "merchants" => ("The merchants", "from their own purse", Lexicon.Portrait(Works.Local("tuccarlar")), "Let the merchants build"),
        "vakif" => (Works.Say("The vakıf"), "from its own chest", Lexicon.Portrait(Works.Local("ulema")), Works.Say("Let the vakıf build")),
        // An estate that took the workshop for a debt.
        _ => (Lexicon.Estate(Works.Local(funder), State.Defs), "from their own chest", Lexicon.Portrait(Works.Local(funder)), ""),
    };

    private void FillFunder(float x, string funder, WorkPlan plan)
    {
        var (name, purse, portrait, order) = Who(funder);
        var blocker = Works.Blocker(State, selected, funder);
        var cost = Works.CostOf(plan);
        var city = funder == "city";
        var card = Box(new(x, 288, 348, 376), true);
        card.Add(new Medallion { Picture = Ui.Tex($"Portraits/{portrait}.png"), Ring = Ui.Gold, Faded = blocker is not null }.At(18, 12, 48, 48));
        card.Add(Ui.Text(name, "AB", 22, Ui.Cream)).At(78, 10, 160, 28);
        card.Add(Ui.Text(purse, "AI", 15, Ui.Dim)).At(78, 37, 170, 20);
        card.Add(EchoChips.Of(State, Sim.Politics.Echo.Says(State, new("build", selected, Choice: funder)), 22)).At(138, 126, 206, 24).AddThemeConstantOverride("separation", 2);
        card.Add(new Ornament
        {
            Paint = o =>
            {
                o.DrawLine(new(18, 68.5f), new(330, 68.5f), Ui.RuleColor.A(.3f), Ui.Hair);
                o.DrawLine(new(18, 122.5f), new(330, 122.5f), Ui.RuleColor.A(.3f), Ui.Hair);
                o.DrawLine(new(178.5f, 69), new(178.5f, 122), Ui.RuleColor.A(.3f), Ui.Hair);
            }
        }).FullRect();
        var thin = city && blocker is null && cost > Works.SafeToSpend(State);
        card.Add(Ui.Text(city ? $"{cost:N0} akçe" : "Free", "AB", 22, Ui.Cream)).At(18, 71, 160, 28);
        var left = card.Add(Ui.Text(city ? $"leaves you {Math.Max(0, State.Treasury - cost):N0}" : $"they pay {cost:N0}", "FR", 13, thin ? Rose : Ui.Dim)).At(18, 99, 160, 18);
        if (thin) { left.MouseFilter = MouseFilterEnum.Stop; left.TooltipText = $"Too little for the wages until the harvest.\nYou need about {Works.Reserve(State):N0} akçe in reserve."; }
        card.Add(Ui.Text(Weeks(Works.WeeksFor(plan, funder)), "AB", 22, Ui.Cream)).At(194, 71, 140, 28);
        card.Add(Ui.Text(Works.Working.Count() < Works.Crews ? "until it opens" : "once a crew is free", "FR", 13, Ui.Dim)).At(194, 99, 140, 18);

        card.Add(Caps("What changes")).At(18, 131, 300, 16);
        var power = $"[color=#{Leaf.ToHtml(false)}]{(city ? "" : funder == "merchants" ? "Merchant" : Works.Say("Ulema"))} power +{CityWorks.InfluencePerWork}[/color] for good.";
        var text = city ? $"It is yours and costs {CityWorks.WeeklyUpkeep:0} akçe a week to keep. {Earning("Its profit flows to the treasury, ")}" : $"It is theirs. {Earning("They keep its profit, ")} {power}";
        if (Works.WouldDominate(funder)) text += $" [color=#{Rose.ToHtml(false)}]{(city ? "The merchants see a city that wants it all." : "Most works would be theirs, and the other estates resent it.")}[/color]";
        else if (thin) text += $" [color=#{Rose.ToHtml(false)}]Wages may run short before the harvest.[/color]";
        card.Add(Rich(text, 14, 312, Soft)).At(18, 157, 312, 76);

        var paid = Works.Projects.Count(p => p.Funder == funder);
        var bill = CityWorks.BringsClaim(paid + 1);
        if (blocker is not null) Lock(card, 238, $"[b]Not possible now.[/b] {Works.Say(blocker)}", new Color("8d7f68"));
        else if (bill) Lock(card, 238, Bill(funder), new Color("c0564f"));
        else Lock(card, 238, "[b]No new demand[/b] comes with this one. A funder names its price after its first work and after its fourth.", new Color("8a9d72"));

        var go = card.Add(new GoldButton { Text = order, Disabled = blocker is not null }).At(18, 326, 312, 40);
        go.Pressed += () => Order?.Invoke(new("build", selected, Choice: funder));
    }

    private string Earning(string whose) => Works.Earns(State, selected) is var week && week >= 1 ? whose + FormattableString.Invariant($"about {week:N0} akçe a week before wages.") : "At this week's prices it earns nothing.";

    private string Bill(string funder) => Works.Say(funder switch
    {
        "city" => "[b]Half a year after it opens[/b] the guilds protest and ask for [b]a third of the profit, for good[/b]. Refuse and they hold it against you for three years.",
        "merchants" => "[b]Half a year after it opens[/b] they ask that their food works [b]never pay the guild levy again[/b]. Refuse and they pay for nothing for two years.",
        _ => "[b]Half a year after it opens[/b] it asks you to [b]cap the price of bread, for good[/b]. Refuse and it pays for nothing for two years.",
    });

    private static void Lock(Control card, float y, string text, Color tone)
    {
        card.Add(new Ornament
        {
            Paint = o =>
            {
                o.DrawPolygon([new(0, 0), new(312, 0), new(312, 80), new(0, 80)], [tone.Darkened(.35f).A(.5f), tone.Darkened(.35f).A(.08f), tone.Darkened(.35f).A(.08f), tone.Darkened(.35f).A(.5f)]);
                o.DrawRect(new Rect2(0, 0, 2, 80), tone);
            }
        }).At(18, y, 312, 80);
        card.Add(Rich(text, 13, 288, new Color("eed3cb"))).At(32, y + 8, 290, 68);
    }

    /// The chosen work is already ordered: how far it is, and what it will bring.
    private void FillProgress(CityProject p, WorkPlan plan, bool tabs)
    {
        var (name, _, portrait, _) = Who(p.Funder);
        var waits = !Works.Working.Contains(p);
        var lack = Works.Awaits(p);
        if (!tabs) main.Add(Caps(lack != "" ? $"It waits for {GoodName(lack).ToLowerInvariant()}" : waits ? "Waiting for a crew" : "Under way")).At(0, 208, 600, 16);
        var card = Box(new(0, 236, 714, 250), true);
        card.Add(new Medallion { Picture = Ui.Tex($"Portraits/{portrait}.png"), Ring = Ui.Gold }.At(22, 22, 62, 62));
        card.Add(Ui.Text(lack != "" ? $"No {GoodName(lack).ToLowerInvariant()} left to build with" : waits ? "The order stands in the queue" : p.Due - State.Week <= 1 ? "It opens this week" : $"Opens in {Weeks(p.Due - State.Week)}", "AB", 25, Ui.Cream)).At(102, 22, 580, 34);
        card.Add(Ui.Text(p.Private ? "The merchants built this on their own, because you ordered nothing" : $"{name} paid {p.Cost:N0} akçe", "AI", 16, Ui.Dim)).At(102, 56, 580, 22);
        var share = 1 - p.Left / CityWorks.WholeOf(p);
        card.Add(new Bar { Share = (float)Math.Clamp(share, 0, 1), Gold = true }).At(22, 106, 670, 10);
        card.Add(Ui.Text($"{share * 100:0}% built", "FS", 13, Ui.Gold)).At(22, 122, 200, 18);
        var at = 22f;
        foreach (var (good, whole) in CityWorks.BillOf(p.DefId))
        {
            var need = whole * p.Left / CityWorks.Plan(p.DefId)!.Weeks;
            var have = Works.YardOf(good);
            var short_ = have < need * .5;
            var item = card.Add(new GlowRow { Strength = .12f, TooltipText = short_ ? "The yard runs short. Click to see who sells it." : "The yard has it." }).At(at, 148, 214, 36);
            item.Pressed += () => Abroad?.Invoke(good);
            item.Add(Ui.Image($"Icons/{GoodIcon(good)}.png")).At(6, 8, 20, 20);
            item.Add(Ui.Text($"{Math.Ceiling(need):0} {GoodName(good).ToLowerInvariant()} to go", "FR", 14, Ui.Cream)).At(34, 2, 176, 18);
            item.Add(Ui.Text($"{have:0} in the yard", "FR", 12, short_ ? Rose : Leaf)).At(34, 19, 176, 16);
            at += 224;
        }
        if (waits)
        {
            var back = card.Add(new GoldButton { Text = $"Take the order back, {(p.Funder == "city" ? "with your" : "and return their")} {p.Cost:N0} akçe" }).At(22, 196, 420, 40);
            back.Pressed += () => Order?.Invoke(new("build_cancel", p.DefId));
        }
        else card.Add(Ui.Text(State.Paused ? "Press Space to let the days pass." : "The days pass. You can leave this page.", "AI", 16, Ui.Gold)).At(22, 204, 660, 22);

        var then = Box(new(732, 236, 348, 250), true);
        then.Add(Caps("When it opens")).At(20, 22, 300, 16);
        then.Add(Rich($"{CityWorks.Settlers(State, p.DefId)} people settle in the city, and {WorkName(p.DefId).ToLowerInvariant()} grow by {plan.Levels} levels.", 14, 308, Soft)).At(20, 44, 308, 60);
        var paid = Works.Projects.Where(x => x.Funder == p.Funder).ToList();
        Lock(then, 120, CityWorks.BringsClaim(paid.IndexOf(p) + 1) ? Bill(p.Funder) : "[b]No new demand[/b] comes with this one.",
            CityWorks.BringsClaim(paid.IndexOf(p) + 1) ? new Color("c0564f") : new Color("8a9d72"));

        if (Works.Active.Count() > 1)
        {
            main.Add(Caps("The order of the works")).At(0, 512, 600, 16);
            var x = 0f;
            var place = 1;
            foreach (var other in Works.Active.Take(6))
            {
                var item = main.Add(new GlowRow { Chosen = other == p }).At(x, 536, 174, 56);
                item.Pressed += () => Choose(other.DefId);
                item.Add(Ui.Text($"{place++}", "AB", 20, Ui.Gold)).At(10, 14, 20, 28);
                item.Add(Ui.Text(WorkName(other.DefId), "AB", 16, Ui.Cream)).At(34, 7, 138, 22);
                item.Add(Ui.Text(Works.Working.Contains(other) ? $"{Weeks(Math.Max(1, other.Due - State.Week))} left" : "waits", "FR", 12, Ui.Dim)).At(34, 30, 138, 16);
                x += 181;
            }
        }
    }

    // ---- bottom: every work the city can order ---------------------------------------------------

    private void FillOthers(List<Shortage> shortages)
    {
        for (var n = 0; n < CityWorks.Groups.Length; n++)
        {
            var g = CityWorks.Groups[n];
            var tab = others.Add(new TextItem { Text = g.Title, NormalSize = 16, SelectedSize = 16, NormalAlpha = .6f, RuleOnHover = false, Alignment = HorizontalAlignment.Left, Selected = g.Id == group }).At(40, 2 + n * 22, 118, 22);
            if (g.Id == group) others.Add(new Ornament { Paint = o => o.DrawDiamond(new(5, 5), 9, Ui.Gold) }).At(25, 8 + n * 22, 10, 10);
            if (shortages.Take(5).Any(x => g.Works.Contains(x.DefId) && Works.Active.All(p => p.DefId != x.DefId)))
                others.Add(new Ornament { Paint = o => { o.DrawCircle(new(5, 5), 5, new Color("c0564f", .25f)); o.DrawCircle(new(5, 5), 3, new("d0685e")); } }).At(148, 8 + n * 22, 10, 10);
            tab.Pressed += () => { Sound.Play("page_1", -10); group = g.Id; Refresh(); };
        }
        var i = 0;
        foreach (var def in CityWorks.Groups.First(g => g.Id == group).Works)
        {
            var plan = CityWorks.Plan(def)!;
            var look = Seen(def);
            var p = Works.Active.FirstOrDefault(a => a.DefId == def);
            var why = p is null ? CityWorks.Funders.Select(f => Works.Blocker(State, def, f)).ToArray() : [];
            var off = p is null && why.All(w => w is not null);
            var wanted = shortages.Take(3).Any(x => x.DefId == def) && p is null;
            var tile = others.Add(new WorkTile { Chosen = def == selected, Wanted = wanted, Share = p is null ? -1 : (float)Math.Clamp(1 - p.Left / CityWorks.WholeOf(p), 0, 1), TooltipText = off ? $"Not possible now: {Works.Say(why[0]!)}" : wanted ? "The city is short of what this makes" : "" })
                .At(166 + i % 6 * 236, i / 6 * 58, 228, 52);
            tile.Pressed += () => Choose(def);
            tile.Add(Disc(look.Icon, 34, false)).At(9, 9);
            tile.Add(Ui.Text(look.Works, "AB", 16, Ui.Cream, off ? .55f : 1)).At(52, 5, 170, 22);
            tile.Add(Ui.Text(p is null && Works.Unknown(def) is { } lost ? $"study: {lost.Title}" : p is null ? $"{Works.CostOf(plan):N0} akçe · {Works.WeeksFor(plan, "city")} wks" : Works.Awaits(p) is { Length: > 0 } stuck ? $"waits for {GoodName(stuck).ToLowerInvariant()}" : Works.Working.Contains(p) ? $"{Weeks(Math.Max(1, p.Due - State.Week))} left" : "waits for a crew",
                "FR", 12, p is null ? Ui.Dim : Ui.Gold, off ? .55f : 1)).At(52, 28, 170, 16);
            i++;
        }
    }

    // ---- small parts -----------------------------------------------------------------------------

    private static string Percent(double share) => $"{Math.Round(share * 100):0}%";
    private static string Weeks(int weeks) => weeks == 1 ? "1 week" : $"{weeks} weeks";
    public static Label Caps(string text) => Ui.Text(text.ToUpperInvariant(), "FS", 12, Ui.Gold, 1, HorizontalAlignment.Left, 14);
    private static void Gap(Control parent, float height) => parent.Add(new Control { CustomMinimumSize = new(0, height), MouseFilter = MouseFilterEnum.Ignore });

    private Control Box(Rect2 at, bool lights, bool dashed = false) => Card(main, at, lights, dashed);

    /// A flat card with a soft fall of light and a thin gold edge that brightens under the pointer.
    public static Control Card(Control parent, Rect2 at, bool lights, bool dashed = false)
    {
        var card = parent.Add(new CardSheet { Lights = lights, Dashed = dashed });
        card.At(at.Position.X, at.Position.Y, at.Size.X, at.Size.Y);
        return card;
    }

    public static Control Disc(string icon, float size, bool alarm)
    {
        var disc = new Ornament
        {
            Size = new(size, size),
            Paint = o =>
            {
                var c = new Vector2(size, size) / 2;
                var r = size / 2 - 1;
                if (alarm) for (var i = 5; i > 0; i--) o.DrawCircle(c, r + i * 2.4f, new Color("c0564f", .05f));
                o.DrawCircle(c, r, new("1c130e"));
                o.DrawCircle(c - new Vector2(0, size * .06f), r * .8f, new Color("3a281b", .75f));
                o.DrawArc(c, r, 0, Mathf.Tau, 64, alarm ? new Color("c0564f") : new Color("a8833f"), 1.5f, true);
            }
        };
        disc.Add(new TextureRect { Texture = Ui.Tex($"Icons/{icon}.png"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore }).At(size * .19f, size * .19f, size * .62f, size * .62f);
        return disc;
    }

    /// Running text with bold, italic and coloured parts.
    public static RichTextLabel Rich(string text, int size, float width, Color color, float indent = 0)
    {
        var label = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false, MouseFilter = MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new(width + indent, 0) };
        label.AddThemeFontOverride("normal_font", Ui.Font("FR"));
        label.AddThemeFontOverride("bold_font", Ui.Font("FS"));
        label.AddThemeFontOverride("italics_font", Ui.Font("AI"));
        foreach (var kind in new[] { "normal", "bold", "italics" }) label.AddThemeFontSizeOverride($"{kind}_font_size", size);
        label.AddThemeColorOverride("default_color", color);
        label.AddThemeConstantOverride("line_separation", 2);
        if (indent > 0) label.AddThemeStyleboxOverride("normal", new StyleBoxEmpty { ContentMarginLeft = indent, ContentMarginBottom = 4 });
        label.Text = text;
        return label;
    }
}

public partial class CardSheet : Control
{
    public bool Lights, Dashed;
    private bool lit;

    public CardSheet() => MouseFilter = MouseFilterEnum.Pass;
    public override void _Ready()
    {
        if (!Lights) return;
        MouseEntered += () => { lit = true; QueueRedraw(); };
        MouseExited += () => { if (GetGlobalRect().HasPoint(GetGlobalMousePosition())) return; lit = false; QueueRedraw(); };
    }

    public override void _Draw()
    {
        var (w, h) = (Size.X, Size.Y);
        for (var i = 6; i > 0; i--) DrawRect(new Rect2(-i, -i + 3, w + i * 2, h + i * 2), new Color(0, 0, 0, .06f));
        if (lit) for (var i = 6; i > 0; i--) DrawRect(new Rect2(-i * 2, -i * 2, w + i * 4, h + i * 4), Ui.Gold.A(.022f));
        var (top, foot) = (new Color("2e2118", .94f), new Color("150f0b", .95f));
        DrawPolygon([new(0, 0), new(w, 0), new(w, h), new(0, h)], [top, top, foot, foot]);
        var edge = lit ? Ui.Gold : Ui.RuleColor.A(.36f);
        if (Dashed)
        {
            foreach (var (a, b) in new[] { (new Vector2(0, 0), new Vector2(w, 0)), (new(w, 0), new(w, h)), (new(w, h), new(0, h)), (new(0, h), new(0, 0)) }) DrawDashedLine(a, b, edge, 1, 4);
            return;
        }
        DrawRect(new Rect2(.5f, .5f, w - 1, h - 1), edge, false, lit ? 1.6f : Ui.Hair);
        DrawLine(new(1, 1.5f), new(w - 1, 1.5f), Ui.GoldLight.A(lit ? .35f : .1f), Ui.Hair);
    }
}

/// Fill of a share: red when dire, gold when middling, green when well.
public partial class Bar : Control
{
    public float Share;
    public bool Low, Middling, Gold;
    public Bar() => MouseFilter = MouseFilterEnum.Ignore;

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(1, 1, 1, .09f));
        var (a, b) = Low ? (new Color("8c322d"), new Color("d0685e")) : Gold || Middling || Share < .999f ? (new Color("8c6b3d"), new Color("d8b46a")) : (new Color("7f9a64"), new Color("a9c58c"));
        var w = Size.X * Math.Clamp(Share, 0, 1);
        if (w <= 0) return;
        DrawPolygon([new(0, 0), new(w, 0), new(w, Size.Y), new(0, Size.Y)], [a, b, b, a]);
        DrawLine(new(0, .5f), new(w, .5f), new Color(1, 1, 1, .18f), Ui.Hair);
        if (Gold) DrawCircle(new(w, Size.Y / 2), Size.Y * .75f, Ui.GoldLight);
    }
}

/// A framed button that turns to gold under the pointer.
public partial class GoldButton : Button
{
    public GoldButton()
    {
        Flat = true;
        FocusMode = FocusModeEnum.None;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        foreach (var state in new[] { "normal", "hover", "pressed", "focus", "disabled", "hover_pressed" }) AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        Ui.Style(this, "AB", 18, Ui.Cream, 1, 0, false);
        foreach (var state in new[] { "font_hover_color", "font_pressed_color", "font_hover_pressed_color" }) AddThemeColorOverride(state, new("20160d"));
        AddThemeColorOverride("font_disabled_color", Ui.Dim.A(.35f));
        MouseEntered += QueueRedraw;
        MouseExited += QueueRedraw;
    }

    public override void _Draw()
    {
        var (w, h) = (Size.X, Size.Y);
        if (IsHovered() && !Disabled)
        {
            var (top, foot) = (new Color("e6c680"), new Color("ac8640"));
            DrawPolygon([new(0, 0), new(w, 0), new(w, h), new(0, h)], [top, top, foot, foot]);
            DrawRect(new Rect2(.5f, .5f, w - 1, h - 1), new("f0d79c"), false, Ui.Hair);
            return;
        }
        DrawPolygon([new(0, 0), new(w, 0), new(w, h), new(0, h)], [Ui.Gold.A(Disabled ? .02f : .12f), Ui.Gold.A(Disabled ? .02f : .12f), Ui.Gold.A(.02f), Ui.Gold.A(.02f)]);
        DrawRect(new Rect2(.5f, .5f, w - 1, h - 1), Disabled ? Ui.RuleColor.A(.2f) : new Color("c09a55"), false, Ui.Hair);
    }
}

/// One work in the row along the bottom.
public partial class WorkTile : Button
{
    public bool Chosen, Wanted;
    public float Share = -1;

    public WorkTile()
    {
        Flat = true;
        FocusMode = FocusModeEnum.None;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        foreach (var state in new[] { "normal", "hover", "pressed", "focus", "disabled", "hover_pressed" }) AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        MouseEntered += QueueRedraw;
        MouseExited += QueueRedraw;
    }

    public override void _Draw()
    {
        var (w, h) = (Size.X, Size.Y);
        var lit = Chosen || IsHovered();
        var (top, foot) = (new Color(lit ? "4a3521" : "2a1f17", .95f), new Color(lit ? "2a1d13" : "1a130f", .95f));
        DrawPolygon([new(0, 0), new(w, 0), new(w, h), new(0, h)], [top, top, foot, foot]);
        DrawRect(new Rect2(.5f, .5f, w - 1, h - 1), Chosen ? Ui.Gold : Ui.RuleColor.A(lit ? .7f : .3f), false, Ui.Hair);
        if (Share >= 0) { DrawRect(new Rect2(1, h - 4, w - 2, 3), new Color(0, 0, 0, .4f)); DrawRect(new Rect2(1, h - 4, (w - 2) * Share, 3), Ui.Gold); }
        if (Wanted) { DrawCircle(new(w - 13, 14), 6, new Color("c0564f", .25f)); DrawCircle(new(w - 13, 14), 3.4f, new("d0685e")); }
    }
}
