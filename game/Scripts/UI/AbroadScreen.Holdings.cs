using Godot;
using Sim.Core;
using Sim.Politics;
using Sim.Trade;

namespace Victoria.UI;

/// The third page of a country: a share of a mine, a field or a workshop there, for a city that is rich and well liked.
public partial class AbroadScreen
{
    private static string Place(string good) => ForeignMarkets.PlaceName(good) is var name ? char.ToUpperInvariant(name[0]) + name[1..] : "";
    private IEnumerable<Reaction> Reactions(string choice) => Echo.Preview(State, [new("abroad", land, Choice: choice)]) ?? [];

    private void FillHoldings(Sim.Trade.Country c, Partner p)
    {
        if (Abroad.HoldingIn(c.Id) is { } own) { FillHolding(c, p, own); return; }
        main.Add(Rich($"A share brings its goods with every sale, before the queue begins. The city can look after {ForeignMarkets.MostHoldings} shares and owns {Abroad.Holdings.Count}. Each one makes the next dearer.", 15, 712, Soft)).At(0, 106, 712, 44);
        var lots = p.Lots.Where(l => l.Good != ForeignMarkets.Seed && ForeignMarkets.PlaceName(l.Good) != "land").ToList();
        var tall = lots.Count > 5 ? 68 : 82;
        var y = 156f;
        foreach (var lot in lots)
        {
            var good = lot.Good;
            var why = Abroad.Blocker(State, c.Id, $"hold:{good}");
            var card = BuildScreen.Card(main, new(0, y, 716, tall), true);
            var mid = tall / 2f;
            card.Add(BuildScreen.Disc(BuildScreen.GoodIcon(good), 44, false)).At(14, mid - 22);
            card.Add(Ui.Text(Place(good), "AB", 19, Ui.Cream)).At(74, mid - 28, 190, 26);
            card.Add(Ui.Text(FormattableString.Invariant($"about {Math.Max(1, lot.Stock * Abroad.ShareOf(State, c.Id, good)):0} {ForeignMarkets.Word(good)} at every sale"), "FR", 13, Ui.Dim)).At(74, mid - 2, 230, 18);
            card.Add(Ui.Text(FormattableString.Invariant($"{Abroad.WorthOf(State, c.Id, good):N0} a year"), "FS", 14, Leaf)).At(310, mid - 24, 130, 20);
            card.Add(EchoChips.Of(State, Reactions($"hold:{good}"), 22)).At(304, mid + 1, 236, 24);
            var buy = card.Add(new GoldButton { Text = FormattableString.Invariant($"Buy, {Abroad.HoldingCost(State, c.Id, good):N0}"), Disabled = why is not null, TooltipText = why ?? "" }).At(548, mid - 19, 154, 38);
            buy.Pressed += () => Order?.Invoke(new("abroad", c.Id, Choice: $"hold:{good}"));
            y += tall + 7;
        }
        var stop = lots.Select(l => Abroad.Blocker(State, c.Id, $"hold:{l.Good}")).FirstOrDefault(w => w is not null);
        main.Add(Rich($"{(stop is null ? "" : $"[b]{stop}[/b] ")}[color=#{Rose.ToHtml(false)}]The money lies in a land you do not rule.[/color] Sold again, a share brings {ForeignMarkets.HoldingBack * 100:0}% of its price. When your standing falls below {ForeignMarkets.TrustedAbove}, the ruler takes it and pays nothing.", 14, 712, Soft)).At(0, y + 4, 712, 60);
    }

    private void FillHolding(Sim.Trade.Country c, Partner p, Holding h)
    {
        var goodName = ForeignMarkets.Word(h.Good);
        var still = h.StillUntil - State.Week;
        var card = BuildScreen.Card(main, new(0, 110, 716, 300), true);
        card.Add(BuildScreen.Disc(BuildScreen.GoodIcon(h.Good), 62, false)).At(22, 22);
        card.Add(Ui.Text(Place(h.Good), "AB", 26, Ui.Cream)).At(104, 18, 400, 36);
        card.Add(Ui.Text(FormattableString.Invariant($"yours since {State.Year - (State.Week - h.Since) / 52}, bought for {h.Paid:N0} akçe"), "AI", 15, Ui.Dim)).At(104, 54, 500, 22);
        Fact(card, 22, "Your part", $"{h.Share * 100:0}%", Ui.Cream);
        Fact(card, 196, "At the next sale", still > 0 ? $"nothing for {Weeks(still)}" : FormattableString.Invariant($"{h.Ready:0} {goodName}"), still > 0 ? Rose : Ui.Cream);
        var left = ForeignMarkets.Standing(State, c.Id) - ForeignMarkets.TrustedAbove;
        Fact(card, 450, "Before they take it", h.TakenAt > 0 ? $"{Weeks(Math.Max(1, h.TakenAt - State.Week))} left" : $"{left} points of standing", h.TakenAt > 0 || left < 10 ? Rose : Leaf);

        card.Add(BuildScreen.Caps("What becomes of the goods")).At(22, 170, 400, 16);
        for (var i = 0; i < 2; i++)
        {
            var sells = i == 1;
            var choice = sells ? "vend:share" : "bring:share";
            var tile = card.Add(new WorkTile { Chosen = h.Sells == sells, TooltipText = h.Sells == sells ? "This is what happens now" : "" }).At(22 + i * 340, 192, 330, 88);
            tile.Add(BuildScreen.Disc(sells ? "coins" : "galleon", 44, false)).At(12, 22);
            tile.Add(Ui.Text(sells ? "Sell them there" : "Bring them home", "AB", 18, Ui.Cream)).At(68, 8, 250, 26);
            tile.Add(Ui.Text(sells ? FormattableString.Invariant($"{h.Ready * State.Defs.Goods[h.Good].BasePrice * ForeignMarkets.SoldThere:N0} akçe at the next sale") : $"they arrive {c.Weeks} weeks after the sale", "FR", 13, Ui.Dim)).At(68, 33, 256, 18);
            if (h.Sells != sells) tile.Add(EchoChips.Of(State, Reactions(choice), 20)).At(68, 56, 250, 24);
            else tile.Add(Ui.Text("in force", "AI", 14, Leaf)).At(68, 56, 200, 20);
            tile.Pressed += () => { if (h.Sells != sells) Order?.Invoke(new("abroad", c.Id, Choice: choice)); };
        }

        var end = BuildScreen.Card(main, new(0, 426, 716, 112), true);
        end.Add(Rich($"Whoever sells in a hurry sells cheaply: [b]{ForeignMarkets.HoldingBack * 100:0}%[/b] of the price comes back. [color=#{Rose.ToHtml(false)}]Below a standing of {ForeignMarkets.TrustedAbove} the ruler takes the share after {ForeignMarkets.TakeWeeks} weeks and pays nothing.[/color] Your standing here falls by {ForeignMarkets.HoldingFade} every year, because nobody likes a foreign owner.", 14, 440, Soft)).At(20, 14, 446, 90);
        var sell = end.Add(new GoldButton { Text = FormattableString.Invariant($"Sell for {ForeignMarkets.SellsFor(h):N0}") }).At(486, 34, 208, 44);
        sell.Pressed += () => Order?.Invoke(new("abroad", c.Id, Choice: "quit:share"));
    }

    private static void Fact(Control card, float x, string title, string value, Color tone)
    {
        card.Add(BuildScreen.Caps(title)).At(x, 102, 240, 16);
        card.Add(Ui.Text(value, "AB", 20, tone)).At(x, 122, 250, 30);
    }
}
