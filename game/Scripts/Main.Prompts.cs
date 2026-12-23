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

    private static readonly string[] Interrupting = ["governor", "war", "crisis", "chain", "court", "abroad-dispute", "abroad-call", "works-claim", "works-path", "works-year", "works-heirs", "works-demand", "great-crack", "danger", "danger-stone", "fine", "coffers"];
    /// Smaller matters come to the table too, but never two within three weeks.
    private static readonly string[] Knocking = ["rival-town", "divan", "bribe", "plot", "meddle", "society", "community", "asylum", "asylum-return", "autonomy", "embargo", "vacuum", "vacuum-settle", "rumour", "war_finance", "accession", "petition", "centre", "declare", "intel"];
    private const int KnockRest = 3;
    private int lastCard = -KnockRest;

    private List<Prompt> PendingPrompts() => state.Features.Politics ? Prompts.All(state) : [];

    /// Opens the card for the first new interrupting prompt; called after every refresh.
    private void CheckPrompts()
    {
        if (state.PendingEvent != null || promptCard != null || front != null) return;
        var fresh = PendingPrompts().FirstOrDefault(p => !promptsSeen.Contains(p.Key) && Interrupting.Contains(p.Key.Split(':')[0]));
        if (fresh == null && state.Works.Enabled && (state.Week - lastCard >= KnockRest || state.Week < lastCard))
            fresh = PendingPrompts().FirstOrDefault(p => !promptsSeen.Contains(p.Key) && Knocking.Contains(p.Key.Split(':')[0]) && p.Options.Any(o => o.Blocker == null));
        if (fresh == null) return;
        lastCard = state.Week;
        promptsSeen.Add(fresh.Key);
        ShowPrompt(fresh);
    }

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
        var parts = p.Key.Split(':');
        if (PromptWords.For(state, p) is { } words) return words;
        var labels = p.Options.Select(o => o.Label).ToArray();
        switch (parts[0])
        {
            case "divan" when state.Divan.Pending(state) is { } matter:
                AffairWords.Name(state);
                string Told(string text) => AffairWords.Say(state, matter, text);
                return (Told(matter.Title), string.Join(" ", new[] { Told(matter.Summary) }.Concat(matter.Lines.Take(2).Select(l => AffairWords.Entry(Told(l)).TrimEnd('.') + "."))),
                    [.. labels.Select(l => Told(l).Split(" · ", 2) is [var what, var price] ? $"{what} ({AffairWords.Price(price).Replace(" (", " akçe, ").TrimEnd(')')})" : Told(l))]);
            case "governor":
                return ("The governor has died", "Choose the successor: his son, who gets fewer points to spend, or a governor appointed by Istanbul.",
                    ["His son succeeds", "Istanbul appoints"]);
            case "court" when parts[2] == "concession":
                return ("Customs concession", $"A customs concession for {ForeignCourts.ConcessionWeeks} weeks, {ForeignCourts.ConcessionCost:N0} akçe paid up front.",
                    ["Accept", "Decline"]);
            case "petition":
                var kind = parts[2] == "bread" ? "Bread is short in the district." : "People are losing their work.";
                return ("A neighbourhood petition", $"{Petitions.Place(parts[1])}: {kind} Promise relief, or dismiss it.", ["Promise relief", "Dismiss"]);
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
        if (!p.Key.StartsWith("venture:")) card.Add(Ui.Text(weeks > 0 ? $"{weeks} weeks to decide" : "Decide this week", "AI", 14, weeks <= 2 ? Ui.Red : Ui.Dim, .85f,
            HorizontalAlignment.Center)).At(40, 92, 640, 19);
        var body = Ui.Text(text, "AR", 17, Ui.Dim, 1, HorizontalAlignment.Left, 0, false);
        body.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var tall = text.Length switch { < 80 => 30, < 170 => 54, < 260 => 78, _ => 102 };
        card.Add(body.At(56, 126, 608, tall));
        card.Add(Ui.Fill(Ui.RuleColor.A(.35f))).At(40, 138 + tall, 640, Ui.Thin);

        var y = 150f + tall;
        // What each answer would do to the estates, worked out in a copy of the game.
        var moves = state.Works.Enabled ? Echo.Previews(state, p.Options.Select(o => (IEnumerable<Sim.Core.PlayerCommand>)(o.Blocker == null ? o.Commands : []))) : null;
        for (var i = 0; i < p.Options.Length; i++)
        {
            var option = p.Options[i];
            var blocked = option.Blocker != null;
            var felt = blocked ? null : moves?[i] is { Length: > 0 } some ? some : null;
            var high = felt == null ? 50 : 76;
            var row = card.Add(new GlowRow { Name = $"Prompt_{i}", Disabled = blocked }).At(40, y, 640, high);
            if (felt != null) row.Add(EchoChips.Of(state, felt, 22)).At(52, 49, 570, 22);
            var numeral = row.Add(Ui.Text(Numerals[Math.Min(i, Numerals.Length - 1)], "AB", 18, new("a8553f"))).At(16, 12, 30, 24);
            // What an option costs or brings stands in brackets at its end: that goes on a line of its own.
            var words = i < labels.Length ? labels[i] : option.Label;
            var bracket = words.EndsWith(')') ? words.LastIndexOf(" (", StringComparison.Ordinal) : -1;
            var note = bracket > 0 ? words[(bracket + 2)..^1] : "";
            var label = row.Add(Ui.Text(bracket > 0 ? words[..bracket] : words, "AR", 20, blocked ? Ui.Dim.A(.45f) : Ui.Dim, .9f)).At(52, note == "" ? 10 : 2, 570, 28);
            if (note != "") row.Add(Ui.Text(char.ToUpperInvariant(note[0]) + note[1..], "FR", 13, blocked ? Ui.Dim.A(.4f) : Ui.Dim, .85f)).At(52, 29, 570, 18);
            if (blocked) row.TooltipText = $"Not possible now: {PromptWords.Blocker(state, option.Blocker)}.";
            row.HoverChanged = lit =>
            {
                Ui.Style(label, lit ? "AB" : "AR", 20, lit ? Ui.Cream : Ui.Dim, lit ? 1 : .9f);
                numeral.AddThemeColorOverride("font_color", new Color(lit ? "d9786a" : "a8553f"));
            };
            row.Pressed += () =>
            {
                try { Prompts.Take(state, option); status.Text = ""; }
                catch (Exception e) { status.Text = Why(e.Message); }
                ClosePrompt();
                Refresh();
            };
            y += high + 4;
        }
        var later = card.Add(new TextItem { Text = "Decide later  ›", NormalFont = "AI", SelectedFont = "AI", NormalSize = 16, SelectedSize = 16,
            NormalColor = Ui.Gold, SelectedColor = Ui.Cream, NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Right }).At(500, y + 6, 180, 22);
        later.Pressed += () => { ClosePrompt(); Refresh(); };

        var height = y + 56;
        card.At(440, Math.Max(96, (Ui.H - height) / 2), 720, height);
        sheet.At(0, 0, 720, height);
    }

    private static readonly Dictionary<string, string> VentureNames = new()
    {
        ["voyage"] = "A Levant voyage", ["clearing"] = "Clear bills at the Exchange Bank",
        ["silk"] = "Order a silk caravan", ["weaving"] = "Advance money to the weavers",
    };
    private static readonly Dictionary<string, string> VentureTexts = new()
    {
        ["voyage"] = "Fit out a galley for the Levant. It returns in half a year; one in eight is lost. A partner shares a third of the profit and all of a loss; a lender takes a fixed fee.",
        ["clearing"] = "Settle the city's bills against a merchant's incoming payment. Through the bank only the difference moves and the fee is a quarter as large.",
        ["silk"] = "Buy silk at home or from Gilan, weave it and send it west. The caravan sells after eight weeks; drought and broken roads raise the cost.",
        ["weaving"] = "European factors pay a quarter in advance for cloth. Ships do not sail in the monsoon; a cancelled order returns the advance.",
    };
    private static string VentureLabel(string kind, Sim.Politics.PromptOption o)
    {
        var c = o.Commands[0];
        var unit = kind switch { "silk" or "weaving" => " bolts", _ => " akçe" };
        var how = c.Choice switch { "partnership" => " with a partner", "credit" => " on credit", "bank" => " through the bank", "direct" => " directly", _ => "" };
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
