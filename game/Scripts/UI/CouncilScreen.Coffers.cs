using System;
using System.Linq;
using Godot;
using Sim.Integration;
using Sim.Politics;
using Sim.Trade;

namespace Victoria.UI;

/// The treasury: what idle gold does to the city, who owes it money, and the foundations that bind it for ever.
public partial class CouncilScreen
{
    private void FillCoffers()
    {
        var (s, c) = (State, State.Coffers);
        var (idle, glut, levy) = (Coffers.Idle(s), Coffers.Glut(s), Sim.Economy.CityWorks.IdleLevy(s));
        var head = BuildScreen.Card(main, new(0, 0, 1080, 104), glut > .2);
        head.Add(BuildScreen.Disc("chest", 60, glut > .2)).At(22, 22);
        head.Add(Ui.Text(idle < Coffers.AskFrom ? "The chests are busy" : glut < .2 ? "Gold lies idle" : "Everybody knows how much lies here", "AB", 25, glut > .2 ? Rose : Ui.Cream)).At(104, 14, 460, 34);
        head.Add(BuildScreen.Rich(idle < Coffers.AskFrom ? "Money that works does no harm. What lies idle makes hands dearer and brings visitors." : "Hands ask for more when they know there is more. Spend it, lend it, or bind it for good.", 15, 440, Soft)).At(104, 50, 456, 46);
        void Figure(float x, string title, string text, Color tone)
        {
            head.Add(Ui.Text(title, "AI", 15, Ui.Dim)).At(x, 24, 160, 20);
            head.Add(Ui.Text(text, "AB", 21, tone)).At(x, 46, 164, 30);
        }
        Figure(582, "Lies idle", $"{idle:N0}", idle < Coffers.AskFrom ? Leaf : Ui.Gold);
        Figure(750, "Hands and works", glut < .005 ? "usual price" : $"{glut * 100:0}% dearer", glut < .005 ? Leaf : glut > .2 ? Rose : Ui.Gold);
        Figure(918, "Taken at New Year", levy == 0 ? "nothing" : $"{levy:N0}", levy == 0 ? Leaf : Rose);

        // Two questions, two answers each; the other closes for ever.
        for (var i = 0; i < Coffers.Deeds.Length; i++)
        {
            var d = Coffers.Deeds[i];
            var (col, row) = (i / 2, i % 2);
            if (row == 0) main.Add(BuildScreen.Caps(d.Question)).At(4 + col * 546, 120, 400, 16);
            DeedCard(d, new(col * 546, 142 + row * 158, 534, 150));
        }

        main.Add(BuildScreen.Caps("Who owes the city")).At(4, 470, 300, 16);
        var loans = c.Loans.OrderByDescending(l => l.Left > 0).ThenByDescending(l => l.Next).Take(4).ToArray();
        if (loans.Length == 0) main.Add(Ui.Text("Nobody. Those who need money will come by themselves once they hear of yours.", "AI", 16, Ui.Dim)).At(4, 494, 900, 24);
        for (var i = 0; i < loans.Length; i++)
        {
            var l = loans[i];
            var row = BuildScreen.Card(main, new(i % 2 * 546, 494 + i / 2 * 72, 534, 64), false);
            row.Add(BuildScreen.Disc(l.To == "crown" ? "seal" : "globe", 40, l.Missed > 0)).At(12, 12);
            row.Add(Ui.Text(l.To == "crown" ? Works.Say("Istanbul") : ForeignMarkets.Get(l.To).Name, "AB", 18, Ui.Cream)).At(64, 8, 230, 26);
            row.Add(Ui.Text($"lent {l.Lent:N0}, {l.Back:N0} came back", "FR", 13, Soft)).At(64, 35, 260, 18);
            row.Add(new Ornament { Paint = o => { for (var n = 0; n < Coffers.Parts; n++) o.DrawDiamond(new(344 + n * 20, 32), 12, n < Coffers.Parts - l.Left - l.Missed ? Ui.Gold : n < Coffers.Parts - l.Left ? Rose : new Color("6d5d45", .5f)); } }).FullRect();
            row.Add(Ui.Text(l.Left == 0 ? "closed" : $"next in {Weeks(l.Next - State.Week)}", "FS", 13, Ui.Dim, 1, HorizontalAlignment.Right)).At(410, 23, 112, 18);
        }
    }

    private void DeedCard(Deed d, Rect2 at)
    {
        var c = State.Coffers;
        var has = c.Has(d.Id);
        var bought = d.Title.StartsWith("Buy ");
        var lost = !has && Coffers.Deeds.Any(x => x.Question == d.Question && c.Has(x.Id));
        var card = BuildScreen.Card(main, at, has);
        if (lost) card.Modulate = new(1, 1, 1, .5f);
        card.Add(BuildScreen.Disc(d.Icon, 44, false)).At(16, 14);
        card.Add(Ui.Text(d.Title, "AB", 20, Ui.Cream)).At(72, 10, 300, 28);
        card.Add(Ui.Text(has ? bought ? "bought for ever" : "founded for ever" : lost ? "closed for ever" : $"{Coffers.CostOf(State, d):N0} akçe", "FS", 14, has ? Leaf : lost ? Rose : Ui.Gold, 1, HorizontalAlignment.Right)).At(376, 16, 142, 20);
        card.Add(Ui.Text(Works.Say(d.Text), "AI", 14, Ui.Dim)).At(72, 38, 450, 20).ClipText = true;
        card.Add(BuildScreen.Rich(Works.Say(d.Promise) + ".", 14, 440, Soft)).At(72, 60, 446, 42);
        card.Add(EchoChips.Of(State, d.Likes.Select(l => new Reaction(Works.Local(l.Estate), l.Points)).Where(r => State.Estates.ContainsKey(r.Estate)), 24)).At(72, 110, 220, 28);
        if (has || lost) return;
        var why = c.DeedBlocker(State, d.Id);
        var sure = deedAsked == d.Id;
        var go = card.Add(new GoldButton { Text = sure ? "Yes, for ever" : bought ? "Buy them" : "Found it", Disabled = why is not null, TooltipText = why ?? $"This cannot be undone, and it closes: {Coffers.Deeds.First(x => x.Question == d.Question && x.Id != d.Id).Title}." }).At(318, 106, 200, 36);
        go.Pressed += () =>
        {
            if (sure) { deedAsked = ""; Order?.Invoke(new("coffers", "found", Choice: d.Id)); }
            else { deedAsked = d.Id; Refresh(); }
        };
    }

    // The first press asks, the second one founds.
    private string deedAsked = "";
}
