using System;
using System.Linq;
using Godot;
using Sim.Integration;
using Sim.Politics;

namespace Victoria.UI;

/// The cabinet: five seats, who sits in them, and what kind of table that makes.
public partial class CouncilScreen
{
    // A seat and the man chosen for it; nothing happens until the button is pressed.
    private string seatAsked = "", manAsked = "";

    private void FillSeats()
    {
        var (s, m) = (State, State.Ministries);
        var ruler = m.Ruler == "" ? "" : Lexicon.Estate(m.Ruler, s.Defs);
        var (icon, title, text) = m.Regime switch
        {
            "monopoly" => ("seal", m.Rooted ? $"{ruler}: theirs by custom" : $"{ruler} rule the table", "What they do well they do half as well again. Buildings cost 5% more, the others are bitter, and they always want the next thing." + (m.Rooted ? "" : $" In {Weeks(m.Since + Ministries.RootWeeks - s.Week)} the seats are theirs for good.")),
            "shared" => ("people", "A shared table", "Everybody has a voice, so everybody is a little content. Laws pass 10% slower, and sooner or later two of them quarrel."),
            "own" => ("quill", "Your own men", "The work goes quickly and nobody argues. The estates stand outside, and they write letters."),
            _ => ("gavel", "No order yet", "Four seats among three estates make a shared table. Three seats for one estate make a monopoly. Four men of your own make you alone."),
        };
        var bad = m.Regime == "monopoly";
        var head = BuildScreen.Card(main, new(0, 0, 1080, 112), bad);
        head.Add(BuildScreen.Disc(icon, 60, bad)).At(20, 26);
        head.Add(Ui.Text(title, "AB", 24, bad ? Rose : m.Regime == "shared" ? Leaf : Ui.Cream)).At(100, 12, 540, 32);
        head.Add(BuildScreen.Rich(text, 15, 560, Soft)).At(100, 46, 570, 60);
        var purse = m.Weekly(s);
        var figures = new (string Title, string Text, double Tone)[]
        {
            ("Laws pass", Percent(m.Laws(s), "as usual", "faster", "slower"), m.Laws(s) - 1), ("Crews build", Percent(m.Works(s), "as usual", "faster", "slower"), m.Works(s) - 1),
            ("Trade", Percent(m.Factor(s, "trade"), "as usual", "better", "worse"), m.Factor(s, "trade") - 1), ("Treasury", Math.Abs(purse) < .5 ? "as usual" : $"{(purse > 0 ? "+" : "−")}{Math.Abs(purse):0} a week", purse),
        };
        for (var i = 0; i < figures.Length; i++)
        {
            var (x, y) = (712 + i % 2 * 184, 12 + i / 2 * 48);
            head.Add(Ui.Text(figures[i].Title, "AI", 14, Ui.Dim)).At(x, y, 170, 18);
            head.Add(Ui.Text(figures[i].Text, "AB", 18, Math.Abs(figures[i].Tone) < .001 ? Ui.Cream : figures[i].Tone > 0 ? Leaf : Rose)).At(x, y + 18, 176, 26);
        }
        for (var i = 0; i < Ministries.Posts.Length; i++) SeatRow(Ministries.Posts[i], new(0, 124 + i * 103, 1080, 96));
    }

    private void SeatRow(Seat seat, Rect2 at)
    {
        var (s, m) = (State, State.Ministries);
        var h = s.Offices.Holder(seat.Id);
        var held = m.Held(s, seat.Id);
        var chosen = seatAsked == seat.Id ? manAsked : "";
        var card = BuildScreen.Card(main, at, false);
        card.Add(BuildScreen.Disc(seat.Icon, 46, false)).At(16, 24);
        card.Add(Ui.Text(seat.Title, "AB", 20, Ui.Cream)).At(76, 10, 220, 28);
        card.Add(Ui.Text(h is null ? "Nobody sits here" : held == "" ? $"{h.Name}, your own man" : h.Name, "AB", 15, h is null ? Ui.Dim : Ui.Gold)).At(76, 37, 224, 22);
        var note = card.Add(BuildScreen.Rich($"[i]{seat.Text}[/i]", 13, 222, Ui.Dim)).At(76, 58, 224, 36);
        note.MouseFilter = MouseFilterEnum.Ignore;

        var x = 316f;
        foreach (var part in EstateLoans.In(s).Select(l => l.Part).Append("own"))
        {
            var estate = part == "own" ? "" : Works.Local(part);
            var sits = h is not null && (part == "own" ? h.Kind == Offices.Merit : held == estate);
            var skill = part == "own" ? 1 : seat.Skill(part);
            var name = part == "own" ? "A man of your own" : Lexicon.Estate(estate, s.Defs);
            var pick = card.Add(new Control { MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand, TooltipText = $"{name}: {Ministries.Effect(s, seat.Id, part)}" }).At(x, 12, 56, 78);
            if (sits || chosen == part) pick.Add(Ui.Fill(Ui.Gold.A(sits ? .16f : .3f))).At(-1, -4, 58, 80);
            pick.Add(new Medallion { Picture = Ui.Tex($"Portraits/{(part == "own" ? Lexicon.Steward : Lexicon.Portrait(estate))}.png"), Ring = sits ? Ui.GoldLight : Ui.Gold.A(.5f), Modulate = new(1, 1, 1, sits || chosen == part ? 1 : .62f) }.At(4, 0, 48, 48));
            // One mark for every step of skill: green ones are good, red ones are not.
            pick.Add(new Ornament { Paint = o =>
            {
                var n = Math.Abs(skill);
                if (n == 0) { o.DrawDiamond(new(28, 62), 7, new Color("6d5d45", .7f)); return; }
                for (var i = 0; i < n; i++) o.DrawDiamond(new(28 + (i - (n - 1) / 2f) * 14, 62), 10, skill > 0 ? Leaf : Rose);
            } }).FullRect();
            pick.GuiInput += e =>
            {
                if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) return;
                Sound.Play("page_1", -10);
                (seatAsked, manAsked) = (seat.Id, sits ? h!.Kind == Offices.Merit || held != "" ? "empty" : "" : part);
                Callable.From(Refresh).CallDeferred();
            };
            x += 60;
        }

        const float right = 752;
        if (chosen == "")
        {
            var who = h is null ? "" : held == "" ? "own" : Ministries.PartOf(s, held);
            var effect = h is null ? "Choose who shall have it." : Ministries.Capital(h.Kind == Offices.Loyal ? Statecraft.PostText(seat.Id, h.Kind) : Ministries.Effect(s, seat.Id, who, true)) + ".";
            var tone = h is null ? Ui.Dim : who == "own" || seat.Skill(who) > 0 ? Leaf : seat.Skill(who) < 0 ? Rose : Soft;
            card.Add(Ui.Text(effect, "AB", 17, tone)).At(right, 18, 316, 24);
            var bound = m.BoundUntil.GetValueOrDefault(seat.Id) - s.Week;
            var say = h is null ? "" : bound > 0 ? $"Given for a debt. Bound for {Weeks(bound)}." : m.Rooted && held == m.Ruler ? "Theirs by custom." : held != "" ? "They count it as a favour (+3), and as weight in the council." : $"He asks {Statecraft.MeritWage:0} akçe a week.";
            card.Add(BuildScreen.Rich(say, 14, 306, Soft)).At(right, 46, 310, 40);
            return;
        }
        var command = new Sim.Core.PlayerCommand("ministry", seat.Id, Choice: chosen);
        var why = m.Blocker(s, seat.Id, chosen);
        card.Add(Ui.Text(chosen == "empty" ? "The seat stays empty." : Ministries.Capital(Ministries.Effect(s, seat.Id, chosen)) + ".", "AB", 17, Ui.Cream)).At(right, 8, 316, 24);
        if (why is null && Echo.Preview(s, [command]) is { Length: > 0 } felt) card.Add(EchoChips.Of(s, felt.OrderByDescending(r => Math.Abs(r.Points)).Take(6), 22)).At(right, 33, 316, 24);
        else if (why is not null) { var no = card.Add(Ui.Text(why, "AI", 14, Rose)).At(right, 34, 316, 20); no.ClipText = true; no.TooltipText = why; }
        var go = card.Add(new GoldButton { Text = chosen == "empty" ? "Send him home" : chosen == "own" ? $"Appoint him ({Offices.AppointCost} akçe)" : "Give them the seat", Disabled = why is not null,
            TooltipText = held != "" ? "Whoever loses a seat remembers it for two years." : "" }).At(right, 58, 226, 32);
        go.Pressed += () => { (seatAsked, manAsked) = ("", ""); Order?.Invoke(command); };
        var back = card.Add(new GoldButton { Text = "Leave it" }).At(right + 234, 58, 80, 32);
        back.Pressed += () => { (seatAsked, manAsked) = ("", ""); Refresh(); };
    }
}
