using Godot;
using Sim.Politics;
using Victoria.UI;

namespace Victoria;

/// Political decisions that wait for the player (wars, crises, chains, courts, petitions, the
/// successor): a ledger entry and a card in the event-card style. A new war, crisis, chain stage,
/// court decision or succession opens the card and pauses once; petitions wait in the ledger.
public partial class Main
{
    private Control? promptCard;
    private readonly HashSet<string> promptsSeen = [];

    private static readonly string[] Interrupting = ["governor", "war", "crisis", "chain", "court", "lawsuit", "abroad-dispute", "abroad-call", "holding", "holding-threat", "works-claim", "works-path", "works-year", "works-heirs", "works-demand", "great-crack", "danger", "danger-stone", "fine", "coffers", "straits", "loan-due", "cabinet", "term", "age", "mastery", "ground", "dues", "aftermath", "pain", "outskirts", "shops", "standing"];
    /// Smaller matters come to the table too, but never two within three weeks. Where silence costs nothing
    /// (the provincial council, rumours) no card opens by itself: the matter waits in the ledger.
    private static readonly string[] Knocking = ["rival-town", "bribe", "plot", "meddle", "society", "community", "asylum", "asylum-return", "autonomy", "embargo", "vacuum", "vacuum-settle", "war_finance", "accession", "petition", "centre", "declare", "intel"];
    /// These cannot wait for a quiet week, whatever came last.
    private static readonly string[] Pressing = ["governor", "war", "crisis", "chain", "danger", "danger-stone", "fine", "straits", "term", "loan-due", "great-crack", "works-year", "works-path", "abroad-call", "holding-threat"];
    private int lastCard = -99;
    /// Seconds of running time the player gets between two cards that can wait, at every speed.
    private const double CalmSeconds = 8;
    private double sinceCard = CalmSeconds;
    /// Kinds of card this player has met, so that each is introduced once.
    private readonly HashSet<string> kindsSeen = [];

    private List<Prompt> PendingPrompts() => state.Features.Politics ? Prompts.All(state) : [];

    /// Opens the card for the first new interrupting prompt; called after every refresh.
    private void CheckPrompts()
    {
        if (state.PendingEvent != null || promptCard != null || front != null) return;
        static string Kind(Prompt p) => p.Key.Split(':')[0];
        var pending = PendingPrompts();
        // The same matter may come back with a new term, as a plot does after its inquiry. And what was put off comes once more in its last week.
        foreach (var p in pending.Where(p => promptsSeen.Contains(p.Key) && Kind(p) is not ("works-path" or "family" or "venture")))
        {
            var known = termsSeen.GetValueOrDefault(p.Key, p.Deadline);
            if (p.Deadline > known || state.Works.Enabled && known == p.Deadline && p.Deadline - state.Week <= 1 && remindedOf.Add(p.Key)) promptsSeen.Remove(p.Key);
        }
        var waiting = pending.Where(p => !promptsSeen.Contains(p.Key)).ToArray();
        // Matters come one at a time with a rest between them, longer in the first years. One whose term runs out does not wait.
        var rested = sinceCard >= CalmSeconds && (state.Week < lastCard || state.Week - lastCard >= Sim.Integration.Primer.RestBetween(state));
        var fresh = waiting.FirstOrDefault(p => state.Works.Enabled ? Pressing.Contains(Kind(p)) : Interrupting.Contains(Kind(p)));
        if (fresh == null && state.Works.Enabled)
            fresh = waiting.Where(p => (rested || p.Deadline - state.Week <= 1) && (Interrupting.Contains(Kind(p)) || Knocking.Contains(Kind(p)) && p.Options.Any(o => o.Blocker == null)))
                .OrderBy(p => p.Deadline).FirstOrDefault();
        if (fresh == null) return;
        lastCard = state.Week;
        sinceCard = 0;
        promptsSeen.Add(fresh.Key);
        termsSeen[fresh.Key] = fresh.Deadline;
        ShowPrompt(fresh);
    }

    private readonly Dictionary<string, int> termsSeen = [];
    private readonly HashSet<string> remindedOf = [];
    private string introduced = "";

    private void ClosePrompt()
    {
        if (promptCard == null) return;
        RemoveChild(promptCard);
        promptCard.QueueFree();
        promptCard = null;
    }

    /// English wording for a prompt; texts from the city's own catalogues stay as written there.
    private (string Title, string Text, string[] Labels) Words(Prompt p)
    {
        var (title, text, labels) = Wording(p);
        return (InTown(title), InTown(text), [.. labels.Select(InTown)]);
    }

    /// The same sentence in the words of the governed city: whose capital, whose estates.
    private string InTown(string text) => state.Works.Enabled ? state.Works.Say(text) : text;

    private (string Title, string Text, string[] Labels) Wording(Prompt p)
    {
        var parts = p.Key.Split(':');
        if (PromptWords.For(state, p) is { } words) return words;
        var labels = p.Options.Select(o => o.Label).ToArray();
        switch (parts[0])
        {
            case "divan" when state.Divan.Pending(state) is { } matter:
                AffairWords.Name(state);
                string Told(string text) => AffairWords.Say(state, matter, text);
                return (Told(matter.Title), string.Join(" ", new[] { Told(matter.Summary) }.Concat(matter.Lines.Take(2).Select(l => AffairWords.Entry(Told(l)).TrimEnd('.') + "."))),
                    [.. labels.Select(l => Told(l).Split(" · ", 2) is [var what, var price] ? $"{what} ({AffairWords.Price(price).Replace(" (", " akçe, ").TrimEnd(')') + (long.TryParse(price, out _) ? " akçe" : "")})" : Told(l))]);
            case "loan-due":
                // The rules know a workshop by its key, the player by its name.
                return (p.Title, p.Text, [.. labels.Select(l => state.Loans.Open(parts[1])?.Pledged.Select(id => state.Buildings.FirstOrDefault(b => b.Id == id)?.DefId).OfType<string>()
                    .Aggregate(l, (text, def) => text.Replace($"the {Sim.Integration.EstateLoans.Work(def)}", $"the {BuildScreen.WorkName(def).ToLowerInvariant()}")) ?? l)]);
            case "governor":
                return ("The governor has died", "Choose the successor: his son, who gets fewer points to spend, or a governor appointed by Istanbul.",
                    ["His son succeeds", "Istanbul appoints"]);
            case "court" when parts[2] == "concession":
                return ("Customs concession", $"A customs concession for {ForeignCourts.ConcessionWeeks} weeks, {ForeignCourts.ConcessionCost:N0} akçe paid up front.",
                    ["Accept", "Decline"]);
            case "petition":
                var kind = parts[2] == "bread" ? "Bread is short in the district." : "People are losing their work.";
                return ("A neighbourhood petition", $"{UI.Names.Of(Petitions.Place(parts[1]))}: {kind} Promise relief, or dismiss it.", ["Promise relief", "Dismiss"]);
            case "venture":
                return (VentureNames.GetValueOrDefault(parts[1], parts[1]), VentureTexts.GetValueOrDefault(parts[1], ""),
                    [.. p.Options.Select(o => VentureLabel(parts[1], o))]);
            case "centre":
                return ("Complaint to Istanbul", $"Two districts took their complaint to the Porte. Settling costs {Petitions.SettleCost} akçe.", ["Settle"]);
            default:
                return (p.Title, p.Text, labels);
        }
    }

    private void ShowPrompt(Prompt p)
    {
        ClosePrompt();
        var (title, text, labels) = Words(p);
        promptCard = new Control { ZIndex = 20, MouseFilter = MouseFilterEnum.Stop };
        AddChild(promptCard);
        promptCard.FullRect();
        promptCard.Add(Ui.Fill(new Color(0.03f, 0.02f, 0.015f, .55f))).FullRect();
        var card = promptCard.Frame(.5f).Add(new Control { MouseFilter = MouseFilterEnum.Ignore });
        var sheet = card.Add(Ui.Panel());

        card.Add(Ui.Text(title, "AB", 28, Ui.GoldLight, 1, HorizontalAlignment.Center)).At(40, 36, 640, 38);
        card.Add(new Ornament { Paint = o => o.DrawDiamondRule(new(360, 82), 140, 8, .7f, 10) }).At(0, 0, 720, 100);
        var weeks = Math.Max(0, p.Deadline - state.Week);
        var silence = FirstWords.Silence(p);
        var term = weeks > 1 ? $"{weeks} weeks to decide" : "Decide this week";
        if (!p.Key.StartsWith("venture:")) card.Add(Ui.Text(silence == "" ? term : InTown($"{term}. If you do not answer, {silence}."), "AI", 14, weeks <= 2 ? Ui.Red : Ui.Dim, .85f,
            HorizontalAlignment.Center)).At(40, 92, 640, 19);
        var body = Ui.Text(text, "AR", 17, Ui.Dim, 1, HorizontalAlignment.Left, 0, false);
        body.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        // As high as its own lines, so that the rule below keeps the same distance on every card.
        var tall = (int)Ui.Font("AR").GetMultilineStringSize(text, HorizontalAlignment.Left, 608, 17).Y + 8;
        // The first card of its kind says what kind it is.
        var kind = p.Key.Split(':')[0];
        if (state.Works.Enabled && (kindsSeen.Add(kind) || introduced == p.Key) && FirstWords.Of(kind) is { } plain && InTown(plain) is { } lesson)
        {
            introduced = p.Key;
            var high = Ui.Font("AI").GetMultilineStringSize(lesson, HorizontalAlignment.Left, 584, 16).Y + 6;
            card.Add(Ui.Fill(Ui.Gold.A(.55f))).At(56, 130, 2, high - 4);
            var first = Ui.Text(lesson, "AI", 16, Ui.Gold, 1, HorizontalAlignment.Left, 0, false);
            first.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            card.Add(first.At(70, 126, 594, high));
            body.At(56, 134 + high, 608, tall);
            card.Add(body);
            tall += (int)high + 8;
        }
        else card.Add(body.At(56, 126, 608, tall));
        card.Add(Ui.Fill(Ui.RuleColor.A(.35f))).At(40, 138 + tall, 640, Ui.Thin);

        // A letter that comes too often can be left to a clerk: the answer chosen now is then given every time.
        var letter = Sim.Integration.Standing.Fits(p) && state.Standing.Open(state) ? Sim.Integration.Standing.Of(p.Key.Split(':')[0]) : null;
        var always = false;
        var y = 150f + tall;
        // What each answer would do to the estates, worked out in a copy of the game.
        var moves = state.Works.Enabled ? Echo.Previews(state, p.Options.Select(o => (IEnumerable<Sim.Core.PlayerCommand>)(o.Blocker == null ? o.Commands : []))) : null;
        for (var i = 0; i < p.Options.Length; i++)
        {
            var (option, place) = (p.Options[i], i);
            var blocked = option.Blocker != null;
            var felt = blocked ? null : moves?[i] is { Length: > 0 } some ? some : null;
            // What an option costs or brings stands in brackets at its end: that goes on a line of its own.
            var words = i < labels.Length ? labels[i] : option.Label;
            var bracket = words.EndsWith(')') ? words.LastIndexOf(" (", StringComparison.Ordinal) : -1;
            var note = bracket > 0 ? words[(bracket + 2)..^1] : "";
            // A long one takes a second line and pushes the rest of the row down.
            var second = note != "" && Ui.Font("FR").GetStringSize(note, HorizontalAlignment.Left, -1, 13).X > 568 ? 18 : 0;
            var high = (felt == null ? 52 : 80) + second;
            var row = card.Add(new GlowRow { Name = $"Prompt_{i}", Disabled = blocked }).At(40, y, 640, high);
            if (felt != null) row.Add(EchoChips.Of(state, felt, 22)).At(52, 52 + second, 570, 22);
            var numeral = row.Add(Ui.Text(Numerals[Math.Min(i, Numerals.Length - 1)], "AB", 18, new("a8553f"))).At(16, 12, 30, 24);
            var label = row.Add(Ui.Text(bracket > 0 ? words[..bracket] : words, "AR", 20, blocked ? Ui.Dim.A(.45f) : Ui.Dim, .9f)).At(52, note == "" ? 10 : 2, 570, 28);
            if (note != "")
            {
                var small = Ui.Text(char.ToUpperInvariant(note[0]) + note[1..], "FR", 13, blocked ? Ui.Dim.A(.4f) : Ui.Dim, .85f, HorizontalAlignment.Left, 0, false);
                small.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                row.Add(small).At(52, 29, 570, 18 + second);
            }
            if (blocked) row.TooltipText = $"Not possible now: {PromptWords.Blocker(state, option.Blocker)}.";
            row.HoverChanged = lit =>
            {
                Ui.Style(label, lit ? "AB" : "AR", 20, lit ? Ui.Cream : Ui.Dim, lit ? 1 : .9f);
                numeral.AddThemeColorOverride("font_color", new Color(lit ? "d9786a" : "a8553f"));
            };
            row.Pressed += () =>
            {
                var before = Sim.Integration.Reckoning.Before(state);
                try
                {
                    Prompts.Take(state, option);
                    if (always) Sim.Core.CommandHandler.Execute(state, new("standing", letter!.Kind, Choice: place.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                    status.Text = ""; Tell(words, before, felt ?? []);
                }
                catch (Exception e) { status.Text = Why(e.Message); }
                ClosePrompt();
                Refresh();
            };
            y += high + 8;
        }
        var later = card.Add(new TextItem { Text = "Decide later  ›", NormalFont = "AI", SelectedFont = "AI", NormalSize = 16, SelectedSize = 16,
            NormalColor = Ui.Gold, SelectedColor = Ui.Cream, NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Right }).At(500, y + 6, 180, 22);
        later.Pressed += () => { ClosePrompt(); Refresh(); };
        if (letter is not null)
        {
            var alone = letter.Leave != "";
            string Clerk() => alone ? $"{letter.Leave}, always  ›" : always ? FormattableString.Invariant($"✓  From now on, always ({Sim.Integration.Standing.Wage * Math.Clamp(state.Population / 4_000.0, 1, 4):0} akçe a week, every estate −1)") : "Always answer like this";
            var clerk = card.Add(new TextItem { Text = Clerk(), NormalFont = "AI", SelectedFont = "AI", NormalSize = 16, SelectedSize = 16,
                NormalColor = Ui.Gold, SelectedColor = Ui.Cream, NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Left }).At(52, y + 6, 400, 22);
            clerk.TooltipText = InTown(FormattableString.Invariant($"A clerk answers these letters from now on. It costs {Sim.Integration.Standing.Wage:0} akçe a week or more, and every estate −1. You can take it back on the Affairs page."));
            clerk.Pressed += () =>
            {
                if (!alone) { always = !always; clerk.Text = Clerk(); return; }
                try { Sim.Core.CommandHandler.Execute(state, new("standing", letter.Kind, Choice: "leave")); status.Text = ""; }
                catch (Exception e) { status.Text = Why(e.Message); }
                ClosePrompt();
                Refresh();
            };
        }

        var height = y + 56;
        card.At(440, Math.Max(96, (Ui.H - height) / 2), 720, height);
        sheet.At(0, 0, 720, height);
    }

    private static readonly Dictionary<string, string> VentureNames = new()
    {
        ["voyage"] = "A Levant voyage", ["clearing"] = "Clear bills at the Exchange Bank",
        ["stock"] = "Subscribe to an East India voyage",
        ["fleet"] = "Take a share in the fleets",
        ["silver"] = "Lade goods for the Indies",
        ["advance"] = "Advance the king money",
        ["vat"] = "Lend to the indigo growers",
        ["boats"] = "Load the returning rice boats",
        ["rice"] = "Lend against the autumn rice",
        ["viagem"] = "Buy a captain's voyage",
        ["boleta"] = "Space in the galleon",
        ["azalai"] = "The salt caravan",
        ["recua"] = "The mule train",
        ["silk"] = "Order a silk caravan", ["weaving"] = "Advance money to the weavers",
    };
    private static readonly Dictionary<string, string> VentureTexts = new()
    {
        ["voyage"] = "Fit out a galley for the Levant. It returns in half a year; one in eight is lost. A partner shares a third of the profit and all of a loss; a lender takes a fixed fee.",
        ["clearing"] = "Settle the city's bills against a merchant's incoming payment. Through the bank only the difference moves and the fee is a quarter as large.",
        ["stock"] = "Take a share in ships bound for Bantam and Surat. They are home in a year with pepper and indigo, or not at all. The Office of Assurance at the Exchange covers four fifths for a tenth of the stake.",
        ["fleet"] = "A share in the carracks of India can double in a year, but three in ten do not come home. The sugar caravels of Brazil are back in half a year, safer and for less.",
        ["silver"] = "Goods sold at Veracruz bring a fair gain, at Portobelo a better one with more danger. In a bad year the king takes the silver and pays in bonds. The same ships carry licences for enslaved Africans; the city takes no share in that trade.",
        ["advance"] = "The king spends today what he collects next year. Take the right to gather a tax and the gain is small and fairly safe. Take a sheet of new offices to sell and it is larger, unless a chamber of justice asks for it back.",
        ["vat"] = "Money lent to the villages in June comes back in autumn as dry cakes of indigo. That of Bayana is the best there is, and late rain can wash a whole crop out of the vats. The dye of Koil is plainer and safer.",
        ["boats"] = "Every boat of the rice fleet may carry a few dozen loads of its own. Buy in Jiangnan and the goods come up with the grain, free of toll at every gate but one. Silk brings the better price, and the clerks of the Chongwen Gate look for it first. Porcelain earns less and gets through.",
        ["rice"] = "The lords spend silver in spring and own rice in autumn. Lend to the stewards of Higo and you are paid from the first and best rice of the market. The boats of Kaga have the whole northern coast before them: they pay more, and some years they pay late or not at all.",
        ["viagem"] = "The king pays his captains with voyages: the sole right to send one ship a year to one port. Most of them sell it. The ship to Macau comes back with silk and porcelain and doubles the money, if the Dutch do not see her first. Sunda is near and its pepper pays less, but it pays.",
        ["boleta"] = "The hold of the galleon is cut into shares, and every citizen owns a few; widows and friars sell theirs. Silk doubles its price on the way to Acapulco, but one galleon in five never comes back. Ternate is near: rice and cloth go down, cloves come up.",
        ["recua"] = "Two hundred mules stand in the yard, and somebody has to pay for what they carry. Up at the mines of Zacatecas cloth, iron and quicksilver are sold on credit, and not every miner strikes silver. Down at the fair of Acapulco the silk of the galleon is paid for in coin.",
        ["azalai"] = "Three weeks to the north men break salt out of the ground in white slabs, and a camel carries four of them. At the gate of Timbuktu a slab pays at once. On to Djenné by boat it doubles its price, if the river is high and nobody stops the boats.",
        ["silk"] = "Buy silk at home or from Gilan, weave it and send it west. The caravan sells after eight weeks; drought and broken roads raise the cost.",
        ["weaving"] = "European factors pay a quarter in advance for cloth. Ships do not sail in the monsoon; a cancelled order returns the advance.",
    };
    private static string VentureLabel(string kind, Sim.Politics.PromptOption o)
    {
        var c = o.Commands[0];
        var unit = kind switch { "silk" or "weaving" => " bolts", _ => " akçe" };
        var how = c.Choice switch { "partnership" => " with a partner", "credit" => " on credit", "bank" => " through the bank", "direct" => " directly", "insured" => ", insured", "open" => ", uninsured", "india" => " with the India carracks", "brazil" => " with the Brazil caravels", "new_spain" => " for Veracruz", "tierra_firme" => " for Portobelo", "porcelain" => " on porcelain", "higo" => " to the lord of Higo", "kaga" => " to the lord of Kaga", "macau" => " to Macau", "sunda" => " to Sunda", "djenne" => " on to Djenné", "market" => " at the gate", "zacatecas" => " to Zacatecas", "feria" => " to the fair of Acapulco", "acapulco" => " to Acapulco", "ternate" => " to Ternate", "bayana" => " at Bayana", "koil" => " at Koil", "farm" => " against a tax", "office" => " against new offices", _ => "" };
        return $"{c.Value:N0}{unit}{how}";
    }

    /// The city's own business (INT-27..30) as a card of options, when one can be signed.
    private Prompt? VenturePrompt()
    {
        if (Sim.Integration.CityVentures.For(state) is not { } k || state.Ventures.Active != null) return null;
        var sizes = new[] { k.Min, (k.Min + k.Max) / 2, k.Max };
        var options = k.Choices.SelectMany(choice => sizes.Select(size =>
            new PromptOption("", [new("venture", k.Id, size, choice)], state.Ventures.Blocker(state, k.Id, size, choice)))).ToArray();
        return options.Any(o => o.Blocker == null) ? new($"venture:{k.Id}", "", "", state.Week + 13, options) : null;
    }

    private string Heading(Prompt p) => p.Key.StartsWith("family:") && state.Household.Get(int.Parse(p.Key.Split(':')[2])) is { } who
        ? FamilyWords.Card(state, p, who).Item1 : Words(p).Title;

    /// The ledger line for waiting decisions: the nearest deadline first.
    private (string Title, string Text, string Meta, bool Urgent, double Progress, Action Click)? PromptEntry()
    {
        var list = PendingPrompts();
        if (list.Count == 0 && VenturePrompt() is { } venture)
            return (Words(venture).Title, "The city's own business is ready", "OPEN", false, -1, () => ShowPrompt(venture));
        if (list.Count == 0) return null;
        var first = list[0];
        var weeks = Math.Max(0, first.Deadline - state.Week);
        var title = list.Count == 1 ? Heading(first) : $"{list.Count} decisions are waiting";
        return (title, list.Count == 1 ? "Awaiting your decision" : $"Nearest: {Heading(first)}", weeks == 1 ? "1 WEEK" : weeks <= 4 ? $"{weeks} WEEKS" : "WAITING",
            weeks <= 4, -1, () => { if (first.Key.StartsWith("family:")) ShowFamily(true, int.Parse(first.Key.Split(':')[2])); else ShowPrompt(first); });
    }
}
