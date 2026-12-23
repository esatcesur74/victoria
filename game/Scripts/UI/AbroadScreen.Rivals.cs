using Godot;
using Sim.Core;
using Sim.Politics;
using Sim.Trade;

namespace Victoria.UI;

/// The two pages about promises and rivals: treaties with one country, and the cities that want the same trade.
public partial class AbroadScreen
{
    private string town = "";

    // ---- treaties with one country ---------------------------------------------------------------

    private void FillPacts(Sim.Trade.Country c)
    {
        if (Abroad.PactWith(c.Id) is { } held) { FillPact(c, held); return; }
        for (var i = 0; i < ForeignMarkets.PactKinds.Length; i++)
        {
            var kind = ForeignMarkets.PactKinds[i];
            var card = BuildScreen.Card(main, new(i * 243, 110, 230, 496), true);
            card.Add(BuildScreen.Disc(kind.Icon, 44, false)).At(14, 14);
            card.Add(Ui.Text(kind.Title, "AB", 20, Ui.Cream)).At(68, 12, 156, 28);
            card.Add(Ui.Text("for three years", "AI", 14, Ui.Dim)).At(68, 38, 156, 20);
            card.Add(BuildScreen.Caps("They")).At(14, 72, 200, 14);
            card.Add(Rich(kind.Gives, 13, 204, Soft)).At(14, 88, 206, 86);
            card.Add(BuildScreen.Caps("You")).At(14, 176, 200, 14);
            card.Add(Rich(kind.Asks, 13, 204, Soft)).At(14, 192, 206, 86);
            card.Add(EchoChips.Of(State, Likes(kind), 24)).At(14, 278, 210, 26);

            // What they weigh, as a small account with its sum.
            card.Add(BuildScreen.Caps("What they weigh")).At(14, 314, 200, 14);
            var y = 332f;
            var weights = Abroad.Weighs(State, c.Id, kind.Id, false);
            foreach (var w in weights.Take(4))
            {
                card.Add(Ui.Text(w.Text, "FR", 12, Ui.Dim)).At(14, y, 172, 16);
                card.Add(Ui.Text(Signed(w.Points), "FS", 13, w.Points < 0 ? Rose : Leaf, 1, HorizontalAlignment.Right)).At(180, y - 1, 38, 17);
                y += 17;
            }
            var sum = weights.Sum(w => w.Points);
            card.Add(new Ornament { Paint = o => o.DrawLine(new(0, 0), new(204, 0), Ui.RuleColor.A(.6f), Ui.Hair) }).At(14, y + 2, 204, 2);
            card.Add(Ui.Text(sum >= 0 ? "They would sign" : "They would refuse", "AB", 15, sum >= 0 ? Leaf : Rose)).At(14, y + 5, 150, 20);
            card.Add(Ui.Text(Signed(sum), "FS", 14, sum >= 0 ? Leaf : Rose, 1, HorizontalAlignment.Right)).At(180, y + 6, 38, 18);
            // The plain envoy when that is enough, the chest of coins when it could tip the scale.
            var sweet = sum < 0 && sum + ForeignMarkets.SweetenPoints >= 0;
            var choice = $"pact:{kind.Id}{(sweet ? ":sweet" : "")}";
            var why = Abroad.Blocker(State, c.Id, choice);
            var sign = card.Add(new GoldButton { Text = FormattableString.Invariant($"{(sweet ? "Envoy and coins" : "Send an envoy")}, {ForeignMarkets.PactCost(sweet):N0}"), Disabled = why is not null,
                TooltipText = why ?? (sweet ? $"A chest of coins is worth {ForeignMarkets.SweetenPoints} points." : "") }).At(14, 446, 202, 38);
            sign.Pressed += () => Order?.Invoke(new("abroad", c.Id, Choice: choice));
        }
        var foe = c.Enemy != "" && Abroad.Of(c.Enemy) is not null ? $" Any treaty here offends {ForeignMarkets.Get(c.Enemy).Name}." : "";
        main.Add(Rich($"The city can keep its word to {ForeignMarkets.MostPacts} countries at once and has given it to {Abroad.Pacts.Count}.{foe} [color=#{Rose.ToHtml(false)}]A broken treaty cannot be mended:[/color] they fall by {ForeignMarkets.BreakCost}, everyone else by {ForeignMarkets.BreakOthers}, your reputation by {ForeignMarkets.BreakReputation}, and it is remembered for five years.", 14, 700, Soft)).At(4, 616, 706, 60);
    }

    private IEnumerable<Reaction> Likes(PactKind kind) => kind.Likes.Select(l => (Estate: State.Works.Local(l.Estate), l.Points)).Where(l => l.Estate != "" && State.Estates.ContainsKey(l.Estate)).Select(l => new Reaction(l.Estate, l.Points));

    private static string Signed(int points) => points > 0 ? $"+{points}" : points < 0 ? $"−{-points}" : "0";

    private void FillPact(Sim.Trade.Country c, Pact held)
    {
        var kind = ForeignMarkets.KindOf(held.Kind);
        var card = BuildScreen.Card(main, new(0, 110, 716, 330), true);
        card.Add(BuildScreen.Disc(kind.Icon, 62, false)).At(22, 22);
        card.Add(Ui.Text(kind.Title, "AB", 26, Ui.Cream)).At(104, 20, 400, 36);
        card.Add(Ui.Text($"in force for {Weeks(Math.Max(1, held.Until - State.Week))} more, then renewed if both still want it", "AI", 15, Ui.Dim)).At(104, 54, 500, 22);
        card.Add(new Bar { Share = (State.Week - held.Signed) / (float)Math.Max(1, held.Until - held.Signed), Gold = true }).At(22, 100, 672, 6);
        card.Add(BuildScreen.Caps("They")).At(22, 126, 300, 16);
        card.Add(Rich(kind.Gives, 16, 316, Soft)).At(22, 146, 320, 90);
        card.Add(BuildScreen.Caps("You")).At(374, 126, 300, 16);
        card.Add(Rich(kind.Asks, 16, 316, Soft)).At(374, 146, 320, 90);
        card.Add(EchoChips.Of(State, Likes(kind), 28)).At(22, 258, 400, 30);
        if (held.Missed > 0) card.Add(Ui.Text("You bought too little at the last sale. Once more and the treaty is broken.", "AB", 15, Rose)).At(22, 296, 660, 22);

        var end = BuildScreen.Card(main, new(0, 456, 716, 118), true);
        end.Add(Rich($"[color=#{Rose.ToHtml(false)}][b]Breaking your word cannot be undone.[/b][/color] {c.Name} falls by {ForeignMarkets.BreakCost} and will not talk for five years. Every other country falls by {ForeignMarkets.BreakOthers}, your reputation by {ForeignMarkets.BreakReputation}.", 15, 430, Soft)).At(22, 20, 436, 84);
        var tear = end.Add(new GoldButton { Text = "Break the treaty" }).At(486, 36, 208, 44);
        tear.Pressed += () => Order?.Invoke(new("abroad", c.Id, Choice: "unpact"));
    }

    // ---- the cities that want the same trade -----------------------------------------------------

    private void FillTowns()
    {
        if (Abroad.TownOf(town) is null) town = Abroad.Towns.OrderByDescending(t => t.Fallen ? -1 : t.Strength).First().Id;
        foreach (var t in Abroad.Towns.OrderByDescending(t => t.Fallen ? -1 : t.Strength))
        {
            var def = Abroad.DefOf(t.Id);
            var row = list.Add(new GlowRow { CustomMinimumSize = new(306, 62), Chosen = town == t.Id, Strength = .12f });
            row.Pressed += () => { Sound.Play("slip", -6); town = t.Id; Refresh(); };
            row.Add(BuildScreen.Disc("tower", 40, t.Strength > 65 && !t.Fallen)).At(4, 10);
            row.Add(Ui.Text(def.Name, "AB", 18, Ui.Cream, t.Fallen ? .6f : 1)).At(56, 7, 150, 26);
            row.Add(Ui.Text(t.Fallen ? "Its trade is yours" : State.Week < t.TruceUntil ? "The trade is shared" : Mood(t), "FR", 12, t.Fallen || State.Week < t.TruceUntil ? Leaf : Ui.Dim, .9f, HorizontalAlignment.Right)).At(170, 13, 126, 16);
            if (t.Fallen) continue;
            row.Add(new Bar { Share = (float)t.Strength / 100, Low = t.Strength > 65, Middling = t.Strength > ForeignMarkets.Steady }).At(56, 41, 208, 6);
            row.Add(Ui.Text($"{t.Strength:0}", "FS", 13, TownTone(t), 1, HorizontalAlignment.Right)).At(262, 34, 34, 18);
        }
        list.Add(new Control { CustomMinimumSize = new(0, 16), MouseFilter = MouseFilterEnum.Ignore });
        list.Add(Rich("A strong rival stands before you in the queues abroad and draws the ships away from your quay. Push one down and the others notice. The better your own name, the fewer ships look for another harbour.", 14, 296, Ui.Dim));
    }

    private static Color TownTone(Town t) => t.Strength > 65 ? Rose : t.Strength > ForeignMarkets.Steady ? Ui.Gold : Leaf;
    private string Mood(Town t) => Abroad.Heading(State, t) - t.Strength is var way && way > 6 ? "Growing" : way < -6 ? "Fading" : "Steady";

    private void FillTown()
    {
        var t = Abroad.TownOf(town)!;
        var def = Abroad.DefOf(town);
        main.Add(BuildScreen.Disc("tower", 62, t.Strength > 65 && !t.Fallen)).At(0, 2);
        main.Add(Ui.Text(def.Name, "AB", 32, Ui.Cream)).At(80, -4, 460, 42);
        main.Add(Ui.Text(def.Text, "AI", 16, Ui.Dim)).At(80, 38, 640, 24);
        main.Add(new RouteMap { City = State.CityId, Port = t.Id, Place = def.Name, Title = Lexicon.City(State.CityId).Name }).At(0, 88, 500, 268);

        main.Add(BuildScreen.Caps("Its strength")).At(530, 88, 300, 16);
        var card = BuildScreen.Card(main, new(530, 110, 550, 92), true);
        if (t.Fallen) card.Add(Rich("Its warehouses are empty and its captains sail for you. The lines it used to trouble carry 5% more, for good.", 16, 500, Soft)).At(22, 22, 506, 60);
        else
        {
            card.Add(Ui.Text($"{t.Strength:0}", "AB", 40, TownTone(t))).At(22, 16, 80, 56);
            card.Add(new Bar { Share = (float)t.Strength / 100, Low = t.Strength > 65, Middling = t.Strength > ForeignMarkets.Steady }).At(104, 30, 420, 8);
            card.Add(Ui.Text($"{Mood(t)}. On its own it would settle near {Abroad.Heading(State, t):0}. At {ForeignMarkets.WeakAt:0} it can be bought out.", "FR", 13, Ui.Dim)).At(104, 48, 430, 20);
        }

        main.Add(BuildScreen.Caps("Where you meet")).At(530, 218, 300, 16);
        var x = 530f;
        foreach (var id in def.Buys.Where(b => Abroad.Of(b) is not null))
        {
            var mine = ForeignMarkets.Standing(State, id);
            var meet = main.Add(new WorkTile()).At(x, 240, 269, 116);
            meet.Pressed += () => { towns = false; pacts = false; Choose(id); };
            meet.Add(Ui.Text(ForeignMarkets.Get(id).Name, "AB", 18, Ui.Cream)).At(16, 8, 240, 26);
            meet.Add(Ui.Text("You", "FR", 13, Ui.GoldLight)).At(16, 38, 60, 18);
            meet.Add(new StandingBar { Value = mine }).At(92, 45, 124, 5);
            meet.Add(Ui.Text($"{mine}", "FS", 13, Ui.GoldLight, 1, HorizontalAlignment.Right)).At(222, 37, 32, 18);
            if (!t.Fallen)
            {
                var theirs = Abroad.Of(id)!.Rivals.GetValueOrDefault(def.Name);
                meet.Add(Ui.Text(def.Name, "FR", 13, Soft)).At(16, 58, 76, 18);
                meet.Add(new StandingBar { Value = (float)theirs, Plain = true }).At(92, 65, 124, 5);
                meet.Add(Ui.Text($"{theirs:0}", "FS", 13, Ui.Dim, 1, HorizontalAlignment.Right)).At(222, 57, 32, 18);
            }
            var ships = (ForeignMarkets.TownFactor(t) - 1) * 100;
            if (State.Routes.Any(r => r.Id == id)) meet.Add(Ui.Text($"your line there {(ships >= 0 ? "+" : "−")}{Math.Abs(ships):0}%", "FR", 13, ships >= 0 ? Leaf : Rose)).At(16, 84, 240, 18);
            x += 281;
        }
        if (t.Fallen) return;

        main.Add(BuildScreen.Caps("What you can do")).At(0, 376, 300, 16);
        var shared = State.Week < t.TruceUntil;
        (string Id, string Icon, string Title, string Text, bool Final)[] moves =
        [
            ("press", "galleon", "Undersell it", $"Your merchants sell below its prices until it gives way. Its strength falls by {ForeignMarkets.PressHarm(t):0}. In one case of three it answers with tales where it buys.", false),
            ("lure", "anvil", "Call its masters", $"Better houses and quiet streets. Its strength falls by {ForeignMarkets.LureHarm:0}, and your scholars learn from the newcomers.", false),
            shared ? ("break", "warning", "Break the agreement", $"It is shared for {Weeks(t.TruceUntil - State.Week)} more. Its strength falls by 6, your reputation by 4, and it never trusts you again for five years.", true)
                : ("truce", "hands", "Share the trade", "For two years it asks for half as much abroad and leaves you alone. You leave it alone as well.", false),
            ("ruin", "chest", "Buy it out", $"Only when its strength is {ForeignMarkets.WeakAt:0} or less. Its trade is yours for good. Your reputation falls by 5, the others grow by 8, and the next one costs twice as much.", true),
        ];
        for (var i = 0; i < moves.Length; i++)
        {
            var move = moves[i];
            var why = Abroad.TownBlocker(State, town, move.Id);
            var box = BuildScreen.Card(main, new(i * 273, 398, 261, 278), true);
            box.Add(BuildScreen.Disc(move.Icon, 40, false)).At(14, 14);
            box.Add(Ui.Text(move.Title, "AB", 18, Ui.Cream)).At(64, 10, 192, 26);
            box.Add(Ui.Text(move.Final ? "cannot be undone" : move.Id == "truce" ? "for two years" : "again and again", "AI", 13, move.Final ? Rose : Ui.Dim)).At(64, 34, 192, 18);
            box.Add(Rich(move.Text, 14, 230, Soft)).At(14, 68, 234, 100);
            box.Add(EchoChips.Of(State, Echo.Says(State, new PlayerCommand("rival", town, Choice: move.Id)), 24)).At(14, 172, 240, 26);
            if (why is not null) box.Add(Ui.Text(why, "FR", 12, Rose)).At(14, 206, 240, 16);
            var cost = ForeignMarkets.TownCost(State, move.Id);
            var act = box.Add(new GoldButton { Text = cost > 0 ? FormattableString.Invariant($"Pay {cost:N0} akçe") : "Break it", Disabled = why is not null, TooltipText = why ?? "" }).At(14, 228, 233, 38);
            act.Pressed += () => Order?.Invoke(new("rival", town, Choice: move.Id));
        }
    }
}
