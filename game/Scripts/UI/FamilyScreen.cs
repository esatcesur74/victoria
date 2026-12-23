using Godot;
using Sim.Core;
using Sim.Politics;

namespace Victoria.UI;

/// The governor's household: the family tree in the middle, what the family owns and whom it is tied to on the
/// left, the chosen person with every decision about them on the right, and the matters that wait along the bottom.
public partial class FamilyScreen : Control
{
    public SimState State = null!;
    public Action? Closed;
    /// Runs one option of a waiting decision; the owner refreshes the game afterwards.
    public Action<PromptOption>? Decide;
    /// Opens the card of a decision that is not about one person, such as the yearly declaration.
    public Action<Prompt>? Card;

    private static readonly string[] Tabs = ["Family tree", "Marriages", "Fortune & inheritance", "Chronicle"];
    private static readonly Color Woman = new("b48a9a"), Hair = new("a8833f");
    private static readonly Color[] ShareColours = [new("d8b46a"), new("b48a9a"), new("c08a4a"), new("9c7fb0"), new("7d9a6a"), new("8c6b3d"), new("a86a5a"), new("6f8fa0")];

    private Label title = null!, subtitle = null!;
    private Control middle = null!, matters = null!;
    private VBoxContainer household = null!, person = null!;
    private ScrollContainer personScroll = null!;
    private readonly List<TextItem> tabs = [];
    private int tab, selected;
    private PromptOption? chosen;
    private (string Key, List<(string Name, long Amount, Color Colour)> Parts, long Total)? will;

    private Dictionary<int, long> shares = [];

    private Household House => State.Household;
    private static string Called(Person p) => FamilyWords.Called(p.Name);

    public override void _Ready()
    {
        this.FullRect();
        MouseFilter = MouseFilterEnum.Stop;
        this.Add(Ui.Image("Paintings/family.jpg", true)).FullRect();
        this.Add(Ui.Vignette(.3f, .7f)).FullRect();
        this.Add(Ui.Image("Bands/bottom.png")).Across(842, 118);
        var page = this.Frame(.5f);
        title = page.Add(Ui.Text("", "AB", 34, Ui.Cream, 1, HorizontalAlignment.Center)).At(400, 90, 800, 46);
        page.Add(new Ornament { Paint = o => o.DrawDiamondRule(new(800, 149), 200, 8, .7f, 10) }).FullRect();
        subtitle = page.Add(Ui.Text("", "AI", 15, Ui.Dim, 1, HorizontalAlignment.Center)).At(400, 158, 800, 22);
        var row = page.Add(new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }).At(400, 184, 800, 28);
        row.AddThemeConstantOverride("separation", 30);
        for (var i = 0; i < Tabs.Length; i++)
        {
            var index = i;
            var item = row.Add(new TextItem { Text = Tabs[i], NormalSize = 16, SelectedSize = 16, SelectedFont = "AR", RuleSide = 26, RuleOffset = 2, Name = $"Tab_{i}" });
            item.Pressed += () => { tab = index; Refresh(); };
            tabs.Add(item);
        }
        var close = page.Add(new TextItem { Text = "×", NormalSize = 30, SelectedSize = 30, NormalColor = Ui.Gold, NormalAlpha = .8f, SelectedFont = "AR",
            RuleOnHover = false, TooltipText = "Close · Esc" }).At(1526, 92, 34, 40);
        close.Pressed += () => Closed?.Invoke();

        page.Add(Ui.Panel()).At(22, 222, 330, 608);
        household = Column(page, 56, 258, 262, 540, out _);
        middle = page.Add(new Control { MouseFilter = MouseFilterEnum.Ignore }).At(360, 222, 800, 608);
        page.Add(Ui.Panel()).At(1168, 222, 410, 608);
        person = Column(page, 1204, 258, 338, 540, out personScroll);
        matters = page.Add(new Control { MouseFilter = MouseFilterEnum.Ignore }).At(0, 842, 1600, 118);
    }

    private static VBoxContainer Column(Control parent, float x, float y, float w, float h, out ScrollContainer scroll)
    {
        scroll = parent.Add(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }).At(x, y, w + 10, h);
        var box = scroll.Add(new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        box.AddThemeConstantOverride("separation", 0);
        return box;
    }

    public void Open(int who = 0)
    {
        tab = 0;
        Select(who);
    }

    private void Select(int who)
    {
        selected = who;
        chosen = null;
        Refresh();
        personScroll.ScrollVertical = 0;
    }

    public void Refresh()
    {
        if (!IsInsideTree()) return;
        var prompts = Prompts.All(State);
        if (House.Get(selected) == null) selected = About(prompts.FirstOrDefault(p => About(p) != 0)) is var first and not 0 ? first : House.Head;
        if (chosen != null) chosen = prompts.SelectMany(p => p.Options).FirstOrDefault(o => Same(o, chosen));
        for (var i = 0; i < tabs.Count; i++) tabs[i].Selected = i == tab;
        var governor = House.Governor;
        title.Text = governor == null ? "The Governor's House" : $"The House of {FamilyWords.Called(State.Governor.Name)}";
        var generations = governor == null ? 0 : 1 + Depth(governor.Id);
        subtitle.Text = governor == null ? "The family is entered in the register once the governor takes office"
            : $"{(generations == 1 ? "One generation" : generations == 2 ? "Two generations" : "Three generations")}  ·  Governor of {Lexicon.City(State.CityId).Name}  ·  {FamilyWords.LawTitle(State.CityId)}";
        foreach (var box in new Control[] { household, person, middle, matters }) Clear(box);
        FillHousehold();
        if (governor != null) FillPerson(prompts);
        if (governor != null)
            switch (tab)
            {
                case 1: FillMarriages(prompts); break;
                case 2: FillFortune(); break;
                case 3: FillChronicle(); break;
                default: FillTree(prompts); break;
            }
        FillMatters(prompts);
    }

    private static void Clear(Node node) { foreach (var child in node.GetChildren()) { node.RemoveChild(child); child.QueueFree(); } }

    private int Depth(int id) => House.Children(id).Select(c => 1 + Depth(c.Id)).DefaultIfEmpty(0).Max();

    /// The person a waiting decision is about, or 0.
    private static int About(Prompt? p)
    {
        var parts = p?.Key.Split(':');
        return parts is ["family", _, var id, ..] && int.TryParse(id, out var who) ? who : 0;
    }

    private static bool Same(PromptOption a, PromptOption b) => a.Commands[0].Type == b.Commands[0].Type && a.Commands[0].Target == b.Commands[0].Target
        && a.Commands[0].Value == b.Commands[0].Value && a.Commands[0].Choice == b.Commands[0].Choice;

    // ---- left: the household ---------------------------------------------------------------------

    private void FillHousehold()
    {
        household.Add(Ui.Text("Household", "AB", 23, Ui.Cream));
        household.Add(Gap(10));
        var kin = House.People.Where(p => p.Alive && (p.House == "" || p.Spouse == House.Head)).ToList();
        var yearly = Household.YearlyIncome + kin.Sum(p => (p.Has("tutumlu") ? Household.TraitIncome : 0) - (p.Has("mirasyedi") ? Household.SpendthriftCost : 0));
        Fact("Family purse", $"{House.Purse:N0}", $"akçe  {(yearly < 0 ? "−" : "+")}{Math.Abs(yearly):N0} / yr", yearly < 0 ? Ui.Red : Ui.Green);
        Fact("Standing", $"{House.Standing(State):0}", "reputation + purse", Ui.Dim);
        Fact("Living members", $"{House.People.Count(p => p.Alive)}", "", Ui.Dim);

        Heading(household, "Ties by marriage");
        var ties = House.Ties.Where(t => House.Get(t.Person) is { Alive: true }).GroupBy(t => t.Estate).ToList();
        if (ties.Count == 0) Note(household, "No family of the city is tied to this house yet.");
        foreach (var tie in ties) Tie(household, tie.Key, tie.Sum(t => t.Amount));

        Heading(household, "If the governor died today");
        var (parts, total) = Will();
        household.Add(new Ornament
        {
            CustomMinimumSize = new(0, 16),
            Paint = o =>
            {
                float x = 0;
                foreach (var (_, amount, colour) in parts)
                {
                    var w = total == 0 ? 0 : o.Size.X * amount / total;
                    o.DrawRect(new Rect2(x, 2, w, 11), colour);
                    x += w;
                }
                o.DrawRect(new Rect2(.5f, 1.5f, o.Size.X - 1, 12), Ui.Gold.A(.35f), false, Ui.Hair);
            }
        });
        var legend = household.Add(new HFlowContainer());
        legend.AddThemeConstantOverride("h_separation", 12);
        legend.AddThemeConstantOverride("v_separation", 1);
        foreach (var (name, amount, colour) in parts)
        {
            var entry = legend.Add(new HBoxContainer());
            entry.AddThemeConstantOverride("separation", 5);
            entry.Add(new Ornament { CustomMinimumSize = new(9, 16), Paint = o => o.DrawRect(new Rect2(0, 4, 9, 9), colour) });
            entry.Add(Ui.Text($"{name} {amount:N0}", "FR", 12, Ui.Dim));
        }
        household.Add(Gap(8));
        Note(household, FamilyWords.LawText(State.CityId));
    }

    private void Fact(string name, string value, string extra, Color colour)
    {
        var row = household.Add(new HBoxContainer { CustomMinimumSize = new(0, 38) });
        row.AddThemeConstantOverride("separation", 6);
        var label = row.Add(Ui.Text(name, "FR", 14, Ui.Cream, .9f));
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        label.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.Add(Ui.Text(value, "AB", 21, Ui.Cream)).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        if (extra != "") row.Add(Ui.Text(extra, "FR", 12, colour)).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Rule(household);
    }

    private void Tie(Control parent, string estate, int amount)
    {
        var row = parent.Add(new HBoxContainer { CustomMinimumSize = new(0, 44) });
        row.AddThemeConstantOverride("separation", 10);
        row.Add(new Medallion { Picture = Ui.Tex($"Portraits/{Lexicon.Portrait(estate)}.png"), Ring = Ui.RuleColor, CustomMinimumSize = new(34, 34), SizeFlagsVertical = SizeFlags.ShrinkCenter });
        var text = row.Add(new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter });
        text.AddThemeConstantOverride("separation", 3);
        text.Add(Ui.Text(Lexicon.Estate(estate, State.Defs), "FR", 14, Ui.Cream));
        text.Add(Meter(Math.Clamp(amount / 8f, .05f, 1), Ui.Gold));
        row.Add(Ui.Text($"+{amount}", "FS", 14, Ui.Gold)).SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }

    /// The division the law would make this week, worked out by the simulation itself on a copy.
    private (List<(string Name, long Amount, Color Colour)>, long) Will()
    {
        var key = $"{State.CityId}:{State.Week}:{House.Purse}:{House.People.Count(p => p.Alive)}:{House.Head}";
        if (will is { } known && known.Key == key) return (known.Parts, known.Total);
        var parts = new List<(string, long, Color)>();
        var total = House.Purse;
        if (House.Active && total > 0)
        {
            var copy = State.Copy();
            var before = copy.Household.People.ToDictionary(p => p.Id, p => p.Wealth);
            copy.Household.Bury(copy);
            var gains = copy.Household.People.Select(p => (Person: p, Amount: p.Wealth - before[p.Id])).Where(x => x.Amount > 0).OrderByDescending(x => x.Amount).ToList();
            if (copy.Household.Joint > 0) parts.Add(("The brothers' joint purse", copy.Household.Joint, ShareColours[0]));
            foreach (var (heir, amount) in gains.Take(5)) parts.Add((Called(heir), amount, ShareColours[parts.Count % ShareColours.Length]));
            shares = gains.ToDictionary(g => g.Person.Id, g => g.Amount);
            if (gains.Count > 5) parts.Add(("others", gains.Skip(5).Sum(g => g.Amount), new("5d6c4c")));
            var lost = total - parts.Sum(p => p.Item2);
            if (lost > 0) parts.Add(("leaves the family", lost, new("4a3f36")));
        }
        will = (key, parts, total);
        return (parts, total);
    }

    // ---- middle: tree, marriages, fortune, chronicle ---------------------------------------------

    private void FillTree(List<Prompt> prompts)
    {
        var head = House.Governor!;
        var children = House.Children(head.Id).OrderBy(c => c.Born).ThenBy(c => c.Id).ToList();
        // A child with a family of its own needs room for the spouse and the grandchildren beside it.
        const float Slot = 122, Small = 104;
        var families = children.ToDictionary(c => c.Id, c => (Spouse: House.Get(c.Spouse), Kids: House.Children(c.Id).OrderBy(k => k.Born).ToList()));
        float Room(Person c) => Math.Max(Slot, (families[c.Id].Spouse != null ? Small : 0) + families[c.Id].Kids.Count * Small);
        var width = Math.Max(800, children.Sum(Room) + 20);
        var scroll = middle.Add(new ScrollContainer { VerticalScrollMode = ScrollContainer.ScrollMode.Disabled });
        scroll.FullRect();
        var tree = scroll.Add(new Control { CustomMinimumSize = new(width, 590), MouseFilter = MouseFilterEnum.Ignore });
        var lines = new List<(Vector2 A, Vector2 B)>();
        var knots = new List<Vector2>();
        tree.Add(new Ornament
        {
            Size = new(width, 590),
            Paint = o =>
            {
                foreach (var (a, b) in lines) o.DrawLine(a, b, Hair.A(.85f), 1.4f, true);
                foreach (var k in knots) o.DrawDiamond(k, 11, Ui.Gold);
            }
        });

        var wife = House.Get(head.Spouse);
        var centre = width / 2;
        if (wife != null)
        {
            Node(tree, head, centre - 96, 24, 86, prompts);
            Node(tree, wife, centre + 96, 24, 86, prompts);
            lines.Add((new(centre - 48, 68), new(centre + 48, 68)));
            knots.Add(new(centre, 68));
        }
        else Node(tree, head, centre, 24, 86, prompts);

        if (children.Count > 0)
        {
            const float bus = 192;
            lines.Add((new(centre, wife != null ? 68 : 172), new(centre, bus)));
            var x = (width - children.Sum(Room)) / 2;
            var tops = new List<float>();
            foreach (var child in children)
            {
                var (spouse, kids) = families[child.Id];
                var own = (spouse != null ? 1 : 0) + kids.Count;
                var cx = x + (own > 1 ? Small / 2 + 8 : Room(child) / 2);
                var small = child.Age(State.Year) < 6 || !child.Alive;
                Node(tree, child, cx, small ? 218 : 208, small ? 66 : 84, prompts);
                lines.Add((new(cx, bus), new(cx, small ? 216 : 206)));
                tops.Add(cx);
                if (own > 0)
                {
                    const float knot = 392;
                    if (spouse != null) Node(tree, spouse, cx, 424, 64, prompts);
                    lines.Add((new(cx, 376), new(cx, spouse != null ? 422 : knot)));
                    knots.Add(new(cx, knot));
                    for (var k = 0; k < kids.Count; k++)
                    {
                        var gx = cx + (k + (spouse != null ? 1 : 0)) * Small;
                        Node(tree, kids[k], gx, 424, 64, prompts);
                        lines.Add((new(gx, knot), new(gx, 422)));
                        if (k == kids.Count - 1) lines.Add((new(cx, knot), new(gx, knot)));
                    }
                }
                x += Room(child);
            }
            lines.Add((new(Math.Min(centre, tops.Min()), bus), new(Math.Max(centre, tops.Max()), bus)));
        }
        else
        {
            var none = tree.Add(Ui.Text("No children yet", "AI", 17, Ui.Dim, .8f, HorizontalAlignment.Center)).At(centre - 150, 250, 300, 24);
            none.Name = "NoChildren";
        }
    }

    private void Node(Control tree, Person p, float x, float y, float size, List<Prompt> prompts)
    {
        var node = tree.Add(new Button { Flat = true, FocusMode = FocusModeEnum.None, MouseDefaultCursorShape = CursorShape.PointingHand, Name = $"Person_{p.Id}" })
            .At(x - 52, y - 4, 104, size + 90);
        foreach (var s in new[] { "normal", "hover", "pressed", "focus", "hover_pressed" }) node.AddThemeStyleboxOverride(s, new StyleBoxEmpty());
        node.Pressed += () => { Select(p.Id); };
        var ill = House.Illnesses.Any(i => i.Person == p.Id);
        var face = node.Add(new Medallion
        {
            Picture = FamilyWords.Picture(State, p), Ring = p.Sex == "f" ? Woman : Ui.Gold, Lit = p.Id == selected, Faded = !p.Alive,
            Sign = ill ? "ill" : House.Proposal?.Person == p.Id ? "ring" : House.Growing.Any(g => g.Person == p.Id) || prompts.Any(q => About(q) == p.Id) ? "ask" : "",
        }).At(52 - size / 2, 4, size, size);
        node.MouseEntered += () => { face.Hovered = true; face.QueueRedraw(); };
        node.MouseExited += () => { face.Hovered = false; face.QueueRedraw(); };
        var small = size < 80;
        node.Add(Ui.Text((p.Alive ? "" : "† ") + FamilyWords.Cap(Called(p)), "AB", small ? 15 : 17, Ui.Cream, p.Alive ? 1 : .55f, HorizontalAlignment.Center)).At(-14, size + 6, 132, 24);
        var line = !p.Alive ? $"{p.Born}–{p.Died}" : p.Id == House.Head ? $"{p.Age(State.Year)} · Governor" : p.House != "" ? $"{p.Age(State.Year)} · {FamilyWords.HouseOf(p.House)}"
            : $"{p.Age(State.Year)}{(p.Education != "" ? " · " + FamilyWords.School(p.Education) : p.Age(State.Year) >= Household.AdultAge && p.Spouse == 0 ? " · unmarried" : "")}";
        node.Add(Ui.Text(line, "AI", 13, Ui.Dim, p.Alive ? 1 : .55f, HorizontalAlignment.Center)).At(-14, size + (small ? 25 : 28), 132, 18);
        if (!p.Alive) return;
        var chips = node.Add(new HFlowContainer { Alignment = FlowContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore }).At(-10, size + (small ? 44 : 49), 124, 40);
        chips.AddThemeConstantOverride("h_separation", 4);
        chips.AddThemeConstantOverride("v_separation", 3);
        if (ill) chips.Add(Chip(FamilyWords.Illness(House.Illnesses.First(i => i.Person == p.Id).Name), -1));
        foreach (var t in p.Traits.Take(ill ? 1 : 2)) chips.Add(Chip(FamilyWords.Trait(t).Name, FamilyWords.Trait(t).Tone));
    }

    private static Control Chip(string text, int tone)
    {
        var colour = tone > 0 ? Ui.Green : tone < 0 ? Ui.Red : Ui.Gold;
        var box = new StyleBoxFlat { BgColor = new Color("140e0a", .6f), BorderColor = colour.A(.55f), ContentMarginLeft = 7, ContentMarginRight = 7, ContentMarginTop = 0, ContentMarginBottom = 1 };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(9);
        var chip = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        chip.AddThemeStyleboxOverride("panel", box);
        chip.Add(Ui.Text(text, "FM", 11, colour, 1, HorizontalAlignment.Left, 0, false));
        return chip;
    }

    /// A quiet dark sheet for the tabs that are lists.
    private VBoxContainer Sheet()
    {
        middle.Add(Ui.Panel()).At(0, 0, 800, 608);
        return Column(middle, 48, 40, 694, 530, out _);
    }

    private void FillMarriages(List<Prompt> prompts)
    {
        var sheet = Sheet();
        Heading(sheet, "Couples", 0);
        var couples = House.People.Where(p => p.Sex == "m" && House.Get(p.Spouse) != null).ToList();
        foreach (var man in couples)
        {
            var wife = House.Get(man.Spouse)!;
            var guest = man.House != "" ? man : wife;
            var gain = House.Ties.Where(t => t.Person == man.Id || t.Person == wife.Id).Sum(t => t.Amount);
            Line(sheet, FamilyWords.Picture(State, man), $"{Named(man)}  &  {Named(wife)}",
                $"{Called(guest)} comes from {FamilyWords.HouseOf(guest.House)} · {House.Children(man.Id).Count(c => c.Alive)} living children",
                gain > 0 && man.Alive && wife.Alive ? $"tie +{gain}" : "", () => Select(man.Id == House.Head ? wife.Id : man.House != "" ? wife.Id : man.Id));
        }
        if (couples.Count == 0) Note(sheet, "Nobody in the house is married.");
        Heading(sheet, "Of age and unmarried");
        var free = House.People.Where(p => p.Alive && p.House == "" && p.Spouse == 0 && p.Age(State.Year) >= Household.MarryFrom).OrderBy(p => p.Born).ToList();
        foreach (var p in free)
            Line(sheet, FamilyWords.Picture(State, p), FamilyWords.Cap(Called(p)), p.Sex == "f"
                    ? House.Proposal?.Person == p.Id ? $"{House.Proposal.Suitors.Count} houses have sent suitors" : "Waits for a suitor from the houses of the city"
                    : "You may send a matchmaker to a house of the city",
                $"{p.Age(State.Year)}", () => Select(p.Id));
        if (free.Count == 0) Note(sheet, $"Sons and daughters can marry from the age of {Household.MarryFrom}.");
        var sore = House.Snubbed.Where(x => State.Week < x.Value).ToList();
        if (sore.Count == 0) return;
        Heading(sheet, "Offended houses");
        foreach (var (estate, until) in sore)
            Line(sheet, Ui.Tex($"Portraits/{Lexicon.Portrait(estate)}.png"), Lexicon.Estate(estate, State.Defs), $"Their suitor was turned away; forgotten in {Weeks(until - State.Week)}", $"−{Household.DeclinePenalty}", null);
    }

    private static string Named(Person p) => (p.Alive ? "" : "† ") + FamilyWords.Cap(Called(p));

    private void FillFortune()
    {
        var sheet = Sheet();
        Heading(sheet, "The estate, if the governor died today", 0);
        var (parts, total) = Will();
        if (total == 0) Note(sheet, "The family purse is empty: there is nothing to divide.");
        foreach (var (name, amount, colour) in parts)
        {
            var row = sheet.Add(new HBoxContainer { CustomMinimumSize = new(0, 42) });
            row.AddThemeConstantOverride("separation", 14);
            var label = row.Add(Ui.Text(name, "AB", 17, Ui.Cream));
            label.CustomMinimumSize = new(230, 0);
            label.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var bar = row.Add(Meter(amount / (float)total, colour, 10));
            bar.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            bar.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var sum = row.Add(Ui.Text($"{amount:N0} akçe", "FS", 14, Ui.Gold, 1, HorizontalAlignment.Right));
            sum.CustomMinimumSize = new(110, 0);
            sum.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            Rule(sheet);
        }
        sheet.Add(Gap(10));
        Note(sheet, FamilyWords.LawText(State.CityId));
        Heading(sheet, "What each member holds");
        var rich = House.People.Where(p => p.Alive && p.Wealth > 0).OrderByDescending(p => p.Wealth).ToList();
        foreach (var p in rich) Line(sheet, FamilyWords.Picture(State, p), FamilyWords.Cap(Called(p)), "Inherited, apart from the family purse", $"{p.Wealth:N0} akçe", () => Select(p.Id));
        if (rich.Count == 0) Note(sheet, "Nobody holds money of their own; everything is in the family purse.");
    }

    private void FillChronicle()
    {
        var sheet = Sheet();
        Heading(sheet, "Births and deaths", 0);
        var events = House.People.Where(p => p.House == "" && p.Father != 0).Select(p => (Year: p.Born, Who: p, Text: $"{Called(p)} is born to {(House.Get(p.Mother) is { } mother ? Called(mother) : "the house")} and {(House.Get(p.Father) is { } father ? Called(father) : "the governor")}"))
            .Concat(House.People.Where(p => !p.Alive).Select(p => (Year: p.Died, Who: p, Text: $"{Called(p)} dies at the age of {p.Age(State.Year)}")))
            .OrderByDescending(e => e.Year).ThenByDescending(e => e.Who.Id).ToList();
        if (events.Count == 0) Note(sheet, "The register of the house is still empty.");
        foreach (var (year, who, text) in events) Line(sheet, FamilyWords.Picture(State, who), FamilyWords.Cap(text), "", $"{year}", () => Select(who.Id));
    }

    // ---- right: the chosen person ----------------------------------------------------------------

    private void FillPerson(List<Prompt> prompts)
    {
        var p = House.Get(selected)!;
        var head = person.Add(new HBoxContainer { CustomMinimumSize = new(0, 104) });
        head.AddThemeConstantOverride("separation", 16);
        head.Add(new Medallion { Picture = FamilyWords.Picture(State, p), Ring = p.Sex == "f" ? Woman : Ui.Gold, Faded = !p.Alive, CustomMinimumSize = new(96, 96), SizeFlagsVertical = SizeFlags.ShrinkCenter });
        var names = head.Add(new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter, SizeFlagsHorizontal = SizeFlags.ExpandFill });
        names.AddThemeConstantOverride("separation", 1);
        names.Add(Ui.Text(Named(p), "AB", 25, Ui.Cream));
        names.Add(Wrapped(Ui.Text(p.Alive ? $"{Relation(p)} · {p.Age(State.Year)}" : $"{Relation(p)} · {p.Born}–{p.Died}", "AI", 15, Ui.Dim)));
        if (House.Get(p.Spouse) is { } mate) names.Add(Wrapped(Ui.Text($"{(mate.Alive ? "Married to" : p.Sex == "m" ? "Widower of" : "Widow of")} {Called(mate)}", "AI", 15, Ui.Dim)));
        var share = Will().Item2 > 0 ? shares.GetValueOrDefault(p.Id) : 0;
        if (share > 0 && p.Alive) names.Add(Ui.Text($"Share if the governor dies: {share:N0} akçe", "FR", 12, Ui.Dim, .8f));

        if (p.Traits.Count > 0 || p.Sex == "m" && p.House == "" && p.Id != House.Head)
        {
            Heading(person, "Traits");
            foreach (var t in p.Traits) Trait(FamilyWords.Trait(t).Name, FamilyWords.Trait(t).Text);
            if (p.Sex == "m" && p.House == "" && p.Id != House.Head)
                Trait("Education", p.Education != "" ? FamilyWords.Clean(Lexicon.GovernorName(p.Education)) : p.Age(State.Year) >= 12 ? "Not yet chosen" : "Chosen from the age of 12");
        }

        var any = false;
        foreach (var prompt in prompts.Where(q => About(q) == p.Id))
        {
            any = true;
            var weeks = Math.Max(0, prompt.Deadline - State.Week);
            var kind = prompt.Key.Split(':')[1];
            Heading(person, FamilyWords.Matter(State, prompt, p) + (kind is "bride" or "education" ? "" : weeks > 0 ? $"  ·  {Weeks(weeks)} to decide" : "  ·  decide this week"));
            var hint = FamilyWords.Hint(State, prompt, p);
            if (hint != "") Callout(hint, kind == "ill");
            foreach (var option in prompt.Options) Choice(option, p);
        }
        var heir = prompts.FirstOrDefault(q => q.Key == "governor:heir")?.Options.FirstOrDefault(o => o.Commands[0].Choice == $"ogul:{p.Id}");
        if (heir != null)
        {
            any = true;
            Heading(person, "The governor's seat is empty");
            Choice(heir, p);
        }
        if (!any && p.Alive) { person.Add(Gap(14)); Note(person, "Nothing about this person waits for your decision."); }
        if (chosen == null) return;
        person.Add(Gap(12));
        var confirm = person.Add(new TextItem { Text = FamilyWords.Confirm(chosen) + "  ›", NormalFont = "AB", SelectedFont = "AB", NormalSize = 18, SelectedSize = 18, NormalColor = Ui.Gold,
            SelectedColor = Ui.Cream, NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Right, Name = "Confirm" });
        confirm.Pressed += () => { var option = chosen; chosen = null; Decide?.Invoke(option); };
        Callable.From(() => { if (IsInstanceValid(confirm)) personScroll.EnsureControlVisible(confirm); }).CallDeferred();
    }

    private string Relation(Person p)
    {
        if (p.Id == House.Head) return "Governor";
        if (p.Spouse == House.Head && p.House != "") return p.Sex == "f" ? "Wife of the governor" : "Husband of the governor";
        if (p.Father == House.Head || p.Mother == House.Head)
        {
            var peers = House.Children(House.Head).Where(c => c.Sex == p.Sex).OrderBy(c => c.Born).ThenBy(c => c.Id).ToList();
            var word = p.Sex == "m" ? "son" : "daughter";
            string[] order = ["Eldest", "Second", "Third", "Fourth", "Fifth", "Sixth", "Seventh", "Eighth"];
            return peers.Count == 1 ? $"Only {word}" : $"{order[Math.Min(peers.IndexOf(p), order.Length - 1)]} {word}";
        }
        if (House.Get(p.Spouse) is { } mate && p.House != "") return $"{(p.Sex == "f" ? "Wife" : "Husband")} of {Called(mate)}";
        if (House.Get(p.Father) is { } father && (father.Father == House.Head || father.Mother == House.Head)) return $"{(p.Sex == "m" ? "Son" : "Daughter")} of {Called(father)}";
        return House.Get(House.Head) is { } head && (head.Father == p.Id || head.Mother == p.Id) ? p.Sex == "m" ? "Father of the governor" : "Mother of the governor"
            : House.Get(p.Mother) is { } mother ? $"{(p.Sex == "m" ? "Son" : "Daughter")} of {Called(mother)}" : "Kin";
    }

    private void Trait(string name, string text)
    {
        var row = person.Add(new HBoxContainer { CustomMinimumSize = new(0, 32) });
        row.AddThemeConstantOverride("separation", 10);
        var label = row.Add(Ui.Text(name, "AB", 16, Ui.Cream));
        label.CustomMinimumSize = new(92, 0);
        label.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var what = row.Add(Wrapped(Ui.Text(text, "FR", 13, Ui.Dim)));
        what.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Rule(person);
    }

    private void Callout(string text, bool grave)
    {
        var colour = grave ? new Color("c0564f") : Ui.Gold;
        var box = person.Add(new PanelContainer());
        box.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = grave ? new Color("7a2028", .34f) : Ui.Gold.A(.09f), BorderColor = colour, BorderWidthLeft = 2,
            ContentMarginLeft = 12, ContentMarginRight = 10, ContentMarginTop = 7, ContentMarginBottom = 8 });
        box.Add(Wrapped(Ui.Text(text, "FR", 13, Ui.Cream, .9f, HorizontalAlignment.Left, 0, false)));
        person.Add(Gap(3));
    }

    /// One way to answer: choosing it lights the row, the line below carries it out.
    private void Choice(PromptOption option, Person p)
    {
        var (text, note, estate, chance) = FamilyWords.Option(State, option, p);
        var blocked = option.Blocker != null;
        var row = person.Add(new GlowRow { CustomMinimumSize = new(0, estate != "" ? 50 : 42), Disabled = blocked, Chosen = chosen != null && Same(chosen, option),
            MouseDefaultCursorShape = blocked ? CursorShape.Arrow : CursorShape.PointingHand });
        row.Name = "Option_" + option.Commands[0].Choice.Replace(':', '_') + "_" + option.Commands[0].Value;
        if (blocked) row.TooltipText = FamilyWords.Refusal(option.Blocker!);
        row.Pressed += () => { chosen = option; Refresh(); };
        var line = row.Add(new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore });
        line.FullRect();
        line.OffsetLeft = 8;
        line.AddThemeConstantOverride("separation", 10);
        var fade = blocked ? .4f : 1;
        if (estate != "") line.Add(new Medallion { Picture = Ui.Tex($"Portraits/{Lexicon.Portrait(estate)}.png"), Ring = Ui.RuleColor, CustomMinimumSize = new(32, 32), SizeFlagsVertical = SizeFlags.ShrinkCenter, Modulate = new(1, 1, 1, fade) });
        var words = line.Add(new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
        words.AddThemeConstantOverride("separation", -1);
        words.Add(Ui.Text(text, "AB", 16, Ui.Cream, fade)).TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        if (note != "") words.Add(Wrapped(Ui.Text(note, "FR", 12, Ui.Dim, .85f * fade)));
        if (chance >= 0)
        {
            line.Add(Ui.Text($"{chance * 100:0}%", "FS", 14, Ui.Gold, fade)).SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var meter = line.Add(Meter((float)chance, chance >= .6 ? Ui.Green : chance >= .35 ? Ui.Gold : Ui.Red));
            meter.CustomMinimumSize = new(72, 5);
            meter.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        }
        Rule(person);
    }

    // ---- bottom: what waits ----------------------------------------------------------------------

    private void FillMatters(List<Prompt> prompts)
    {
        var waiting = prompts.Where(p => p.Key.StartsWith("family:") || p.Key.StartsWith("declare:") || p.Key == "governor:heir").ToList();
        matters.Add(Ui.Text("Family matters", "FS", 13, Ui.Gold)).At(40, 40, 140, 18);
        matters.Add(Ui.Text(waiting.Count == 0 ? "nothing awaits you" : $"{waiting.Count} awaiting you", "AI", 14, Ui.Dim)).At(40, 60, 140, 20);
        var scroll = matters.Add(new ScrollContainer { VerticalScrollMode = ScrollContainer.ScrollMode.Disabled }).At(180, 28, 1384, 82);
        var row = scroll.Add(new HBoxContainer());
        row.AddThemeConstantOverride("separation", 16);
        foreach (var prompt in waiting)
        {
            var who = House.Get(About(prompt));
            var (heading, text, icon, grave) = FamilyWords.Card(State, prompt, who);
            var weeks = Math.Max(0, prompt.Deadline - State.Week);
            var card = row.Add(new Button { FocusMode = FocusModeEnum.None, CustomMinimumSize = new(302, 68), MouseDefaultCursorShape = CursorShape.PointingHand, Name = "Matter_" + prompt.Key.Replace(':', '_') });
            var normal = new StyleBoxFlat { BgColor = new Color("1f1712", .92f), BorderColor = Ui.Gold.A(.3f) };
            normal.SetBorderWidthAll(1);
            var hover = (StyleBoxFlat)normal.Duplicate();
            hover.BgColor = new Color("33261b", .95f);
            hover.BorderColor = Ui.Gold.A(.7f);
            foreach (var (s, style) in new[] { ("normal", normal), ("hover", hover), ("pressed", hover), ("hover_pressed", hover) }) card.AddThemeStyleboxOverride(s, style);
            card.Add(Ui.Fill(grave ? new Color("c0564f") : Ui.Gold)).At(0, 0, 3, 68);
            card.Add(new Ornament { Paint = o => { o.DrawCircle(new(38, 34), 20, new("2b1d14")); o.DrawArc(new(38, 34), 20, 0, Mathf.Tau, 48, Ui.RuleColor, 1.2f, true); } });
            card.Add(Ui.Image($"Icons/{icon}.png")).At(26, 22, 24, 24);
            card.Add(Ui.Text(heading, "AB", 16, Ui.Cream)).At(70, 11, 176, 22).ClipText = true;
            card.Add(Ui.Text(text, "FR", 12, Ui.Dim)).At(70, 35, 222, 18).ClipText = true;
            card.Add(Ui.Text(prompt.Key.Contains(":bride:") || prompt.Key.Contains(":education:") ? "open" : $"{weeks} wks", "FS", 12, weeks <= 2 ? Ui.Red : Ui.Gold, 1, HorizontalAlignment.Right)).At(236, 14, 54, 16);
            card.Pressed += () =>
            {
                if (who != null) { tab = 0; Select(who.Id); }
                else Card?.Invoke(prompt);
            };
        }
    }

    // ---- small parts -----------------------------------------------------------------------------

    private static string Weeks(int n) => n == 1 ? "1 week" : n >= 104 ? $"{n / 52} years" : $"{n} weeks";
    private static Control Gap(float h) => new() { CustomMinimumSize = new(0, h), MouseFilter = MouseFilterEnum.Ignore };
    private static Label Wrapped(Label label) { label.AutowrapMode = TextServer.AutowrapMode.WordSmart; label.SizeFlagsHorizontal = SizeFlags.ExpandFill; return label; }
    private static void Rule(Control parent) { var line = parent.Add(Ui.Fill(Ui.RuleColor.A(.2f))); line.CustomMinimumSize = new(0, 1); }
    private static void Note(Control parent, string text) => parent.Add(Wrapped(Ui.Text(text, "FR", 13, Ui.Dim, .9f)));

    private static void Heading(Control parent, string text, float above = 18)
    {
        if (above > 0) parent.Add(Gap(above));
        parent.Add(Wrapped(Ui.Text(text, "FS", 13, Ui.Gold)));
        parent.Add(Gap(6));
    }

    private static Ornament Meter(float share, Color colour, float height = 5) => new()
    {
        CustomMinimumSize = new(60, height),
        Paint = o =>
        {
            o.DrawRect(new Rect2(Vector2.Zero, o.Size), new Color(1, 1, 1, .09f));
            o.DrawRect(new Rect2(0, 0, o.Size.X * Math.Clamp(share, 0, 1), o.Size.Y), colour);
        }
    };

    private static void Line(Control parent, Texture2D picture, string text, string note, string right, Action? click)
    {
        var row = parent.Add(new GlowRow { CustomMinimumSize = new(0, 52), MouseDefaultCursorShape = click != null ? CursorShape.PointingHand : CursorShape.Arrow });
        if (click != null) row.Pressed += click;
        var line = row.Add(new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore });
        line.FullRect();
        line.OffsetLeft = 6;
        line.OffsetRight = -8;
        line.AddThemeConstantOverride("separation", 14);
        line.Add(new Medallion { Picture = picture, Ring = Ui.RuleColor, CustomMinimumSize = new(38, 38), SizeFlagsVertical = SizeFlags.ShrinkCenter });
        var words = line.Add(new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
        words.AddThemeConstantOverride("separation", 0);
        words.Add(Ui.Text(text, "AB", 17, Ui.Cream));
        if (note != "") words.Add(Ui.Text(note, "FR", 13, Ui.Dim));
        line.Add(Ui.Text(right, "FS", 14, Ui.Gold)).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Rule(parent);
    }
}

/// A round portrait in a metal ring, with a small sign for what is happening to the person.
public partial class Medallion : Control
{
    public Texture2D? Picture;
    public Color Ring = Ui.Gold;
    public bool Lit, Faded, Hovered;
    public string Sign = "";
    private static ShaderMaterial? plain, grey;

    private static ShaderMaterial Mask(bool faded) => new()
    {
        Shader = new Shader
        {
            Code = "shader_type canvas_item;\nvoid fragment(){\n    float d=distance(UV,vec2(.5));\n    vec4 c=texture(TEXTURE,UV);\n"
                + (faded ? "    c.rgb=vec3(dot(c.rgb,vec3(.3,.6,.1)))*.55;\n" : "")
                + "    COLOR=vec4(c.rgb,c.a*(1.-smoothstep(.485,.5,d)));\n}"
        }
    };

    public Medallion() => MouseFilter = MouseFilterEnum.Ignore;

    public override void _Ready()
    {
        var face = this.Add(new TextureRect { Texture = Picture, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale,
            MouseFilter = MouseFilterEnum.Ignore, Material = Faded ? grey ??= Mask(true) : plain ??= Mask(false), ShowBehindParent = true });
        face.FullRect();
        face.OffsetLeft = face.OffsetTop = 2;
        face.OffsetRight = face.OffsetBottom = -2;
        if (Sign != "") this.Add(new Ornament { Paint = DrawSign }).At(Size.X - 26, -4, 28, 28);
    }

    public override void _Draw()
    {
        var c = Size / 2;
        var r = Math.Min(c.X, c.Y) - 1;
        var ring = Faded ? new Color("6a6058") : Ring;
        if (Lit || Hovered)
            for (var i = 5; i > 0; i--) DrawArc(c, r + i * 2.2f, 0, Mathf.Tau, 64, Ui.Gold.A((Lit ? .16f : .07f) * (6 - i) / 3), 2.6f, true);
        DrawArc(c, r + 1, 0, Mathf.Tau, 64, new Color(0, 0, 0, .55f), 4, true);
        DrawArc(c, r, 0, Mathf.Tau, 64, ring, Size.X > 50 ? 3 : 1.6f, true);
        DrawArc(c, r + 1, -2.6f, -.6f, 24, ring.Lightened(.35f).A(Faded ? .2f : .8f), 1, true);
    }

    private void DrawSign(Ornament o)
    {
        var c = new Vector2(14, 14);
        o.DrawCircle(c, 14, new(0, 0, 0, .5f));
        o.DrawCircle(c, 13, Sign == "ill" ? new("4a1815") : new Color("2b1d14"));
        o.DrawArc(c, 13, 0, Mathf.Tau, 40, Sign == "ill" ? new Color("c0564f") : Ui.Gold, 1.4f, true);
        switch (Sign)
        {
            case "ill":
                o.DrawRect(new Rect2(12, 7.5f, 4, 13), new("f0c4bd"));
                o.DrawRect(new Rect2(7.5f, 12, 13, 4), new("f0c4bd"));
                break;
            case "ring":
                o.DrawArc(c + new Vector2(0, 2), 5, 0, Mathf.Tau, 32, Ui.GoldLight, 1.8f, true);
                o.DrawDiamond(c + new Vector2(0, -5), 6, Ui.Cream);
                break;
            default:
                o.DrawDiamond(c, 9, Ui.GoldLight);
                break;
        }
    }
}
