using System;
using System.Linq;
using Godot;
using Sim.Integration;
using Sim.Politics;

namespace Victoria.UI;

/// The lenders: what every estate would lend, against what, and what it already took.
public partial class CouncilScreen
{
    private void FillLoans()
    {
        var (s, book) = (State, State.Loans);
        var shut = s.Week < book.ShutUntil;
        var owed = book.Loans.Sum(l => l.Owed);
        var head = BuildScreen.Card(main, new(0, 0, 1080, 92), shut);
        head.Add(BuildScreen.Disc("coins", 56, shut)).At(20, 18);
        head.Add(Ui.Text(shut ? "Every door is closed" : owed > 0 ? "The city is in debt" : "Nobody waits for money", "AB", 24, shut ? Rose : Ui.Cream)).At(96, 12, 460, 32);
        head.Add(BuildScreen.Rich(shut ? $"You sent a creditor away. Nobody lends for {Weeks(book.ShutUntil - s.Week)}." : "They lend at once and gladly. What does not come back they take in workshops, rights or seats, and keep it.", 15, 470, Soft)).At(96, 45, 480, 42);
        void Figure(float x, string title, string text, Color tone)
        {
            head.Add(Ui.Text(title, "AI", 15, Ui.Dim)).At(x, 20, 160, 20);
            head.Add(Ui.Text(text, "AB", 20, tone)).At(x, 42, 164, 28);
        }
        Figure(612, "Owed in all", owed == 0 ? "nothing" : $"{owed:N0}", owed == 0 ? Leaf : owed > s.Treasury ? Rose : Ui.Gold);
        Figure(772, "Next one falls due", book.Loans.Count == 0 ? "never" : $"in {Weeks(book.Loans.Min(l => l.Due) - s.Week)}", book.Loans.Count == 0 ? Leaf : Ui.Gold);
        Figure(944, "Given for good", (book.Rights.Count, book.Lost.Count) switch { (0, 0) => "nothing", (var r, 0) => $"{r} right{(r == 1 ? "" : "s")}", (0, var w) => $"{w} work{(w == 1 ? "" : "s")}", var (r, w) => $"{r} right{(r == 1 ? "" : "s")}, {w} work{(w == 1 ? "" : "s")}" }, book.Rights.Count + book.Lost.Count == 0 ? Leaf : Rose);

        var lenders = EstateLoans.In(s);
        for (var i = 0; i < lenders.Length; i++) LenderCard(lenders[i], new(i % 3 * 364, 106 + i / 3 * 266, 352, 254));
        if (lenders.Length < 6) Taken(new(728, 372, 352, 254));
    }

    /// Where a city has five lenders the last place shows what is gone.
    private void Taken(Rect2 at)
    {
        var card = BuildScreen.Card(main, at, false);
        card.Add(BuildScreen.Caps("What is theirs now")).At(18, 16, 300, 16);
        var lines = State.Loans.Lost.OrderByDescending(l => l.Week).Select(l => $"{BuildScreen.WorkName(l.DefId)}: {EstateLoans.Name(State, l.Part)}").Take(6).ToArray();
        if (lines.Length == 0) card.Add(BuildScreen.Rich("Nothing yet. A workshop that was pledged and lost works on under another roof, and its profit goes there too.", 15, 316, Soft)).At(18, 46, 316, 90);
        for (var i = 0; i < lines.Length; i++) card.Add(Ui.Text(lines[i], "FR", 15, Soft)).At(18, 46 + i * 28, 316, 22);
    }

    private void LenderCard(Lender l, Rect2 at)
    {
        var (s, book, estate) = (State, State.Loans, Works.Local(l.Part));
        var loan = book.Open(l.Part);
        var late = loan is not null && loan.Due - s.Week <= EstateLoans.WarnWeeks;
        var card = BuildScreen.Card(main, at, late);
        card.Add(new Medallion { Picture = Ui.Tex($"Portraits/{Lexicon.Portrait(estate)}.png"), Ring = late ? Rose : Ui.Gold }.At(14, 12, 50, 50));
        card.Add(Ui.Text(Lexicon.Estate(estate, s.Defs), "AB", 19, Ui.Cream)).At(76, 10, 266, 26);
        card.Add(BuildScreen.Rich($"[i]{l.Manner}[/i]", 14, 262, Ui.Dim)).At(76, 35, 264, 40);
        var right = book.Rights.Contains(l.Part);
        var price = right ? $"[b]Theirs for good:[/b] {l.Right.Title.ToLowerInvariant()}. {EstateLoans.Terms(s, l.Right)}."
            : $"[b]If you fail, for good:[/b] {l.Right.Title.ToLowerInvariant()}. {EstateLoans.Terms(s, l.Right)}.";
        card.Add(BuildScreen.Rich(price, 14, 320, right ? Rose : Soft)).At(16, 82, 324, 58);
        if (loan is not null)
        {
            var gone = 1 - (float)(loan.Due - s.Week) / Math.Max(1, loan.Due - loan.Since);
            card.Add(Ui.Text($"{loan.Owed:N0} akçe", "AB", 20, late ? Rose : Ui.Gold)).At(16, 142, 170, 28);
            card.Add(Ui.Text(loan.Deadline > 0 ? "they are at the table" : $"due in {Weeks(loan.Due - s.Week)}", "FS", 13, late ? Rose : Ui.Dim, 1, HorizontalAlignment.Right)).At(186, 148, 152, 18);
            card.Add(new Bar { Share = Math.Clamp(gone, 0, 1), Low = late, Middling = gone > .5f }).At(16, 174, 322, 6);
            var shops = loan.Pledged.Select(id => s.Buildings.FirstOrDefault(b => b.Id == id)).OfType<Sim.Core.Building>().Select(b => BuildScreen.WorkName(b.DefId).ToLowerInvariant()).ToArray();
            var pledged = card.Add(Ui.Text(shops.Length == 0 ? "On your word alone" : "Pledged: " + string.Join(", ", shops), "AI", 14, Ui.Dim)).At(16, 185, 322, 20);
            pledged.ClipText = true;
            Offer("pay", $"Pay {loan.Owed:N0} now", 16, 322, "They have it back early, and speak well of you.");
            return;
        }
        foreach (var (how, x, title) in new[] { ("shop", 16f, "Against workshops"), ("word", 182f, "On your word") })
        {
            var shop = how == "shop";
            var why = book.Blocker(s, l.Part, how);
            var sum = why is null || !shop ? book.Sum(s, l.Part, shop) : 0;
            var tone = why is null ? 1 : .5f;
            card.Add(Ui.Text(title, "AI", 14, Ui.Dim, tone)).At(x, 144, 156, 20);
            card.Add(Ui.Text(sum == 0 ? "nothing to pledge" : $"back {EstateLoans.Back(sum, EstateLoans.Interest(s, l.Part, shop)):N0} in {l.Term} weeks", "FR", 13, Soft, tone)).At(x, 165, 158, 18);
            var pledge = shop && why is null ? "You pledge: " + string.Join(", ", book.Pledge(s, l.Part).Select(b => BuildScreen.WorkName(b.DefId).ToLowerInvariant())) + "." : shop ? "" : "Only your name answers for it. It costs more and brings less.";
            Offer(how, sum == 0 ? "Not now" : $"Take {sum:N0}", x, 156, pledge);
        }

        void Offer(string choice, string text, float x, float wide, string note)
        {
            var command = new Sim.Core.PlayerCommand("lender", l.Part, Choice: choice);
            var why = book.Blocker(s, l.Part, choice);
            var button = card.Add(new GoldButton { Text = text, Disabled = why is not null, TooltipText = why ?? note + Felt(command) }).At(x, 208, wide, 34);
            button.Pressed += () => Order?.Invoke(command);
        }
    }

    /// Who gains and who loses, one line each, for a tooltip.
    private string Felt(Sim.Core.PlayerCommand command) =>
        Echo.Preview(State, [command]) is { Length: > 0 } felt ? "\n" + string.Join("\n", felt.Select(m => $"{(m.Points > 0 ? "+" : "−")}{Math.Abs(m.Points):0.#}  {Lexicon.Estate(m.Estate, State.Defs)}")) : "";
}
