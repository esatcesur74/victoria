using System;
using System.Linq;
using Godot;
using Sim.Integration;
using Sim.Politics;

namespace Victoria.UI;

/// The town hall: every office, right, school, league and guest of the city with what it does to the works.
public partial class CouncilScreen
{
    /// Opens the affairs page on a group, for matters with more answers than a card can hold.
    public Action<string>? ToAffairs;

    private void FillHall()
    {
        var s = State;
        // Signs of trouble come first: the page has room for nine.
        var ties = Statecraft.All(s).Where(t => !Shown("seats") || Ministries.Posts.All(p => p.Id != t.Id)).OrderBy(t => t.Id == "shadow" ? 0 : 1).ToList();
        var head = BuildScreen.Card(main, new(0, 0, 1080, 92), false);
        var figures = new (string Icon, string Title, string Text, int Tone)[]
        {
            ("trowel", "Crews build", Percent(Statecraft.WorkPace(s), "at the usual pace", "faster", "slower"), Math.Sign(Math.Round(Statecraft.WorkPace(s) - 1, 3))),
            ("coins", "Buildings cost", Percent(Statecraft.WorkPrice(s), "the usual price", "more", "less"), -Math.Sign(Math.Round(Statecraft.WorkPrice(s) - 1, 3))),
            ("gavel", "Laws pass", Percent(Statecraft.LawPace(s), "at the usual pace", "faster", "slower"), Math.Sign(Math.Round(Statecraft.LawPace(s) - 1, 3))),
            ("shop", "New trades", Statecraft.Room(s) switch { 0 => "no extra room", 1 => "room for 1 more", var n => $"room for {n} more" }, Math.Sign(Statecraft.Room(s))),
            ("book", "Scholars learn", Statecraft.Thought(s) > 0 ? FormattableString.Invariant($"{Statecraft.Thought(s):0.0#} more a week") : "nothing extra", Math.Sign(Statecraft.Thought(s))),
        };
        for (var i = 0; i < figures.Length; i++)
        {
            var f = figures[i];
            head.Add(BuildScreen.Disc(f.Icon, 44, f.Tone < 0)).At(18 + i * 212, 24);
            head.Add(Ui.Text(f.Title, "AI", 15, Ui.Dim)).At(70 + i * 212, 20, 150, 20);
            head.Add(Ui.Text(f.Text, "AB", 18, f.Tone > 0 ? Leaf : f.Tone < 0 ? Rose : Ui.Cream)).At(70 + i * 212, 42, 158, 26);
        }
        for (var i = 0; i < Math.Min(9, ties.Count); i++) HallCard(ties[i], new(i % 3 * 364, 106 + i / 3 * 178, 352, 168));
    }

    private static string Percent(double factor, string same, string more, string less) =>
        Math.Abs(factor - 1) < .005 ? same : FormattableString.Invariant($"{Math.Abs(factor - 1) * 100:0}% {(factor > 1 ? more : less)}");

    private void HallCard(Tie tie, Rect2 at)
    {
        var card = BuildScreen.Card(main, at, tie.Id == "shadow");
        card.Add(BuildScreen.Disc(tie.Icon, 40, tie.Tone < 0)).At(14, 12);
        card.Add(Ui.Text(tie.Title, "AB", 19, Ui.Cream)).At(66, 9, 276, 26);
        card.Add(Ui.Text(tie.Now, "AI", 14, tie.Tone > 0 ? Leaf : tie.Tone < 0 ? Rose : Ui.Dim)).At(66, 34, 276, 20);
        card.Add(BuildScreen.Rich(tie.Effect, 14, 320, Soft)).At(16, 62, 324, 60);
        if (tie.Id is "rights" or "quarters")
        {
            if (tie.Actions.Length == 0) return;
            var open = card.Add(new GoldButton { Text = tie.Id == "rights" ? "Grant or take back" : "Speak with the consuls" }).At(16, 124, 320, 34);
            open.Pressed += () => ToAffairs?.Invoke(tie.Id == "rights" ? Affairs.Estates : Affairs.Diplomacy);
            return;
        }
        var wide = tie.Actions.Length == 1 ? 320 : 156;
        for (var i = 0; i < tie.Actions.Length; i++)
        {
            var (label, note) = Short(AffairWords.Plain(tie.Actions[i].Label));
            var command = tie.Actions[i].Command;
            var felt = Echo.Preview(State, [command]) ?? [];
            var button = card.Add(new GoldButton { Text = label, TooltipText = note + (felt.Length == 0 ? "" : (note == "" ? "" : "\n") + string.Join("\n", felt.Select(m => $"{(m.Points > 0 ? "+" : "−")}{Math.Abs(m.Points):0.#}  {Lexicon.Estate(m.Estate, State.Defs)}"))) }).At(16 + i * 164, 124, wide, 34);
            button.Pressed += () => Order?.Invoke(command);
        }
    }

    // "Deputy judge: appoint on merit · 100 (laws pass faster)" becomes a button and its hint.
    private static (string Label, string Note) Short(string text)
    {
        var note = "";
        if (text.EndsWith(')') && text.IndexOf(" (", StringComparison.Ordinal) is > 0 and var cut) (text, note) = (text[..cut], text[(cut + 2)..^1]);
        var parts = text.Split(" · ", 2);
        var label = parts[0].Split(": ")[^1] switch
        {
            "appoint on merit" => "One who knows", "appoint a loyal man" => "A loyal man",
            var t when t.StartsWith("Dismiss") => "Dismiss him", var t when t.StartsWith("Grant a charter to the ") => t["Grant a charter to the ".Length..] is var who ? $"Charter: {who}" : t,
            "Grant a local assembly" => "Call an assembly", "Grant a seat in the higher assembly" => "Ask for a seat", var t => t,
        };
        return (label, (parts.Length > 1 ? $"{AffairWords.Price(parts[1])} akçe{(note == "" ? "" : ", ")}" : "") + note);
    }
}
