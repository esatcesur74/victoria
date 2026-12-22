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

    private static readonly string[] Interrupting = ["governor", "war", "crisis", "chain", "court"];

    private List<Prompt> PendingPrompts() => state.Features.Politics ? Prompts.All(state) : [];

    /// Opens the card for the first new interrupting prompt; called after every refresh.
    private void CheckPrompts()
    {
        if (state.PendingEvent != null || promptCard != null || front != null) return;
        var fresh = PendingPrompts().FirstOrDefault(p => !promptsSeen.Contains(p.Key) && Interrupting.Contains(p.Key.Split(':')[0]));
        if (fresh == null) return;
        promptsSeen.Add(fresh.Key);
        if (!state.Paused) Act(new("pause", Value: 1));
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
        var labels = p.Options.Select(o => o.Label).ToArray();
        switch (parts[0])
        {
            case "governor":
                return ("The governor has died", "Choose the successor: his son, who gets fewer points to spend, or a governor appointed by Istanbul.",
                    ["His son succeeds", "Istanbul appoints"]);
            case "crisis":
                return ("Harbour privilege dispute", p.Text, labels);
            case "court" when parts[2] == "concession":
                return ("Customs concession", $"A customs concession for {ForeignCourts.ConcessionWeeks} weeks, {ForeignCourts.ConcessionCost:N0} akçe paid up front.",
                    ["Accept", "Decline"]);
            case "court":
                return ($"A decision at the {Lexicon.City(parts[1] + "_1600").Name} court", $"Sending an envoy is optional ({ForeignCourts.LobbyCost} akçe). {p.Text}",
                    [.. labels.Select(l => "Lobby: " + l)]);
            case "petition":
                var kind = parts[2] == "bread" ? "Bread is short in the district." : "People are losing their work.";
                return ("A neighbourhood petition", $"{Petitions.Place(parts[1])}: {kind} Promise relief, or dismiss it.", ["Promise relief", "Dismiss"]);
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
        var card = promptCard.Add(new Control { MouseFilter = MouseFilterEnum.Ignore });
        var sheet = card.Add(Ui.Panel());

        card.Add(Ui.Text(title, "AB", 28, Ui.GoldLight, 1, HorizontalAlignment.Center)).At(40, 36, 640, 38);
        card.Add(new Ornament { Paint = o => o.DrawDiamondRule(new(360, 82), 140, 8, .7f, 10) }).At(0, 0, 720, 100);
        var weeks = Math.Max(0, p.Deadline - state.Week);
        card.Add(Ui.Text(weeks > 0 ? $"{weeks} weeks to decide" : "Decide this week", "AI", 14, weeks <= 2 ? Ui.Red : Ui.Dim, .85f,
            HorizontalAlignment.Center)).At(40, 92, 640, 19);
        var body = Ui.Text(text, "AR", 17, Ui.Dim, 1, HorizontalAlignment.Left, 0, false);
        body.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        card.Add(body.At(56, 126, 608, 96));
        card.Add(Ui.Fill(Ui.RuleColor.A(.35f))).At(40, 232, 640, 1);

        var y = 244f;
        for (var i = 0; i < p.Options.Length; i++)
        {
            var option = p.Options[i];
            var blocked = option.Blocker != null;
            var row = card.Add(new GlowRow { Name = $"Prompt_{i}", Disabled = blocked }).At(40, y, 640, 50);
            var numeral = row.Add(Ui.Text(Numerals[Math.Min(i, Numerals.Length - 1)], "AB", 18, new("a8553f"))).At(16, 12, 30, 24);
            var label = row.Add(Ui.Text(i < labels.Length ? labels[i] : option.Label, "AR", 20, blocked ? Ui.Dim.A(.45f) : Ui.Dim, .9f)).At(52, 10, 570, 28);
            if (blocked) row.TooltipText = "Not possible now: " + option.Blocker;
            row.HoverChanged = lit =>
            {
                Ui.Style(label, lit ? "AB" : "AR", 20, lit ? Ui.Cream : Ui.Dim, lit ? 1 : .9f);
                numeral.AddThemeColorOverride("font_color", new Color(lit ? "d9786a" : "a8553f"));
            };
            row.Pressed += () =>
            {
                try { Prompts.Take(state, option); status.Text = ""; }
                catch (Exception e) { status.Text = e.Message; }
                ClosePrompt();
                Refresh();
            };
            y += 54;
        }
        var later = card.Add(new TextItem { Text = "Decide later  ›", NormalFont = "AI", SelectedFont = "AI", NormalSize = 16, SelectedSize = 16,
            NormalColor = Ui.Gold, SelectedColor = Ui.Cream, NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Right }).At(500, y + 6, 180, 22);
        later.Pressed += () => { ClosePrompt(); Refresh(); };

        var height = y + 56;
        card.At(440, Math.Max(96, (Ui.H - height) / 2), 720, height);
        sheet.At(0, 0, 720, height);
    }

    /// The ledger line for waiting decisions: the nearest deadline first.
    private (string Title, string Text, string Meta, bool Urgent, double Progress, Action Click)? PromptEntry()
    {
        var list = PendingPrompts();
        if (list.Count == 0) return null;
        var first = list[0];
        var weeks = Math.Max(0, first.Deadline - state.Week);
        var title = list.Count == 1 ? Words(first).Title : $"{list.Count} decisions are waiting";
        return (title, list.Count == 1 ? "Awaiting your decision" : $"Nearest: {Words(first).Title}", weeks <= 4 ? $"{weeks} WEEKS" : "WAITING",
            weeks <= 4, -1, () => ShowPrompt(first));
    }
}
