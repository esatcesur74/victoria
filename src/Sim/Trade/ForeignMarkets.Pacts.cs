using Sim.Core;
using Sim.Politics;

namespace Sim.Trade;

// Treaties with the countries of the Abroad page. Each binds both sides: they give something no gift
// can buy, and the city promises something in return. A broken word is remembered everywhere for years.
// All terms, sums and odds are game assumptions, not records of real treaties.
public sealed class Pact
{
    public string With { get; set; } = "";
    public string Kind { get; set; } = "";
    public int Signed { get; set; }
    public int Until { get; set; }
    // Sales in a row at which the city did not buy what it promised.
    public int Missed { get; set; }
    public int HelpAfter { get; set; }
}

public sealed record PactKind(string Id, string Title, string Icon, int Standing, string Gives, string Asks, (string Estate, int Points)[] Likes);
public sealed record Weight(string Text, int Points);
public sealed class Summons
{
    public string From { get; set; } = "";
    public string Foe { get; set; } = "";
    public int Deadline { get; set; }
}

public sealed partial class ForeignMarkets
{
    public const string Baltic = "danzig";
    public const int PactWeeks = 156, MostPacts = 3, PactRest = 26, MostMissed = 2, WordWeeks = 260, FriendsWarWeeks = 26;
    public const long EnvoyCost = 600, SweetenCost = 1_500, SaleDuty = 500, Forfeit = 2_000, CallCoins = 2_500;
    public const double SupplyShare = .3, SupplyDiscount = .1, OpenGain = .15, OpenToll = 30, BrotherSafety = .1, FriendsGrain = 200, FriendsWarTrade = .92;
    public const int SweetenPoints = 10, FoePoints = -25, WordPoints = -12, FoeCost = 10, BreakCost = 30, BreakOthers = 6, BreakReputation = 6;

    public static readonly PactKind[] PactKinds =
    [
        new("supply", "A fixed share", "scales", 45, "They keep three tenths of every sale for you, whoever stands before you, and ask a tenth less.",
            "At every sale you buy for at least 500 akçe. Miss two in a row and the treaty is broken by you.", [("tuccarlar", 2), ("loncalar", -2)]),
        new("open", "Open harbours", "anchor", 55, "Your merchants' line there carries 15% more, no toll is asked on the way, and their doors never close.",
            "Their traders pay less at your customs, 30 akçe a week. An embargo against them breaks the treaty.", [("frenk_konsolosluklari", 4), ("tuccarlar", 1), ("loncalar", -4)]),
        new("brothers", "Sworn friendship", "seal", 70, "They send grain when the city hungers, their pilots make every expedition safer, and they never cool towards you.",
            "Their enemy hates you for it. In a quarrel you may not wrong them, and when they call for help you must come.", [("yeniceri", 3), ("ulema", -3)]),
    ];

    // Countries a city deals with although no merchants' line of its own runs there. Nobody drags masts across
    // the deserts to Isfahan, or around Africa to Surat. Bursa meets the western ships at Mudanya.
    public static readonly Dictionary<string, string[]> Reach = new()
    {
        ["izmir_1600"] = [Baltic], ["venice_1600"] = [Baltic], ["amsterdam_1600"] = [Baltic],
        ["bursa_1600"] = ["venice", "marseille", "crimea"], ["selanik_1600"] = ["crimea"], ["kahire_1600"] = ["taurus", "sennar"],
        ["istanbul_1600"] = ["danube", "crimea"], ["london_1600"] = [Baltic, "newcastle"], ["lisbon_1600"] = [Baltic], ["seville_1600"] = [Baltic], ["paris_1600"] = [Baltic], ["beijing_1600"] = ["bukhara"], ["osaka_1600"] = ["korea"], ["malacca_1600"] = ["india"], ["manila_1600"] = ["siam"], ["timbuktu_1600"] = ["alexandria"], ["mexico_1600"] = ["itza", "japan"],
    };

    public List<Pact> Pacts { get; set; } = [];
    // The weeks in which the city broke its word.
    public List<int> Broken { get; set; } = [];
    public Dictionary<string, int> PactAfter { get; set; } = [];
    public Summons? Call { get; set; }
    public SimRandom Fate { get; set; } = new();
    public bool Wide { get; set; }

    public Pact? PactWith(string id) => Pacts.FirstOrDefault(p => p.With == id);
    public static PactKind KindOf(string id) => PactKinds.First(k => k.Id == id);
    private double KeptShare(string id) => PactWith(id)?.Kind == "supply" ? SupplyShare : 0;

    // What came into the game later: the timber coast in the north and the rival cities. Also for older saves.
    private void Widen(SimState s)
    {
        if (Wide) return;
        Wide = true;
        Fate = new(unchecked((s.Random.State ^ 0x71a7e5c17e5UL) * 0x9e3779b97f4a7c15UL));
        foreach (var id in Reach.GetValueOrDefault(s.CityId, []).Where(id => Of(id) is null))
        {
            s.Diplomacy.Influence[id] = Get(id).Standing;
            Add(s, Get(id), Partners.Count);
        }
        SettleTowns(s);
    }

    // No ship leaves the ice between December and March.
    public static int Thaw(Country c, int week) => !c.Ice ? week : (week % 52) switch { >= 48 and var late => week + 64 - late, < 12 and var early => week + 12 - early, _ => week };

    // ---- signing -----------------------------------------------------------------------

    // Everything they weigh, in plain figures: they sign when the sum is not below nothing.
    public List<Weight> Weighs(SimState s, string id, string kind, bool sweet)
    {
        var c = Get(id);
        var list = new List<Weight> { new($"your standing, {KindOf(kind).Standing} is enough", Standing(s, id) - KindOf(kind).Standing) };
        if ((int)Math.Round((s.Reputation - 60) / 4) is not 0 and var name) list.Add(new("your name at court", name));
        if (Leaning(id) > .25) list.Add(new("you are a good customer", 8));
        if (c.Enemy != "" && PactWith(c.Enemy) is not null) list.Add(new($"your treaty with {Get(c.Enemy).Name}", FoePoints));
        if (Broken.Count(w => s.Week - w < WordWeeks) is > 0 and var times) list.Add(new("you broke your word before", times * WordPoints));
        if (sweet) list.Add(new("a chest of coins", SweetenPoints));
        return list;
    }

    public static long PactCost(bool sweet) => EnvoyCost + (sweet ? SweetenCost : 0);

    private string? PactBlocker(SimState s, string id, string what)
    {
        var kind = what.Split(':')[0];
        var sweet = what.EndsWith(":sweet");
        if (PactKinds.All(k => k.Id != kind)) return "Unknown treaty.";
        if (PactWith(id) is not null) return "There is a treaty with them already.";
        if (Pacts.Count >= MostPacts) return $"The city can keep its word to {MostPacts} countries at once.";
        if (Shut(s, id) is { } shut) return shut;
        if (s.Week < PactAfter.GetValueOrDefault(id)) return $"They will not talk for {PactAfter[id] - s.Week} weeks.";
        if (kind == "brothers" && Get(id).Enemy is { Length: > 0 } foe && PactWith(foe)?.Kind == "brothers") return $"You are sworn to {Get(foe).Name}, their enemy.";
        if (Weighs(s, id, kind, sweet).Sum(w => w.Points) is < 0 and var lack) return $"They would refuse. {-lack} points are missing.";
        return s.Treasury < PactCost(sweet) ? FormattableString.Invariant($"The treasury needs {PactCost(sweet):N0} akçe.") : null;
    }

    private void Sign(SimState s, string id, string what)
    {
        var kind = KindOf(what.Split(':')[0]);
        s.AddTreasury(-PactCost(what.EndsWith(":sweet")));
        Pacts.Add(new() { With = id, Kind = kind.Id, Signed = s.Week, Until = s.Week + PactWeeks });
        if (Get(id).Enemy is { Length: > 0 } foe && Of(foe) is not null) s.Diplomacy.Adjust(foe, kind.Id == "brothers" ? -FoeCost : -EnemyCost);
        s.Notify($"A treaty with {Get(id).Name} is sealed: {kind.Title}. It binds both sides for three years.");
    }

    // The city breaks its word.
    private void Break(SimState s, Pact p)
    {
        Pacts.Remove(p);
        Broken.Add(s.Week);
        s.Diplomacy.Adjust(p.With, -BreakCost);
        foreach (var other in Partners.Where(x => x.Id != p.With)) s.Diplomacy.Adjust(other.Id, -BreakOthers);
        s.Reputation = Math.Max(0, s.Reputation - BreakReputation);
        PactAfter[p.With] = s.Week + WordWeeks;
        if (Call?.From == p.With) Call = null;
        Feel(s, "ulema", -3); Feel(s, "tuccarlar", -3); Feel(s, "yeniceri", 1);
        s.Notify($"The city has broken its treaty with {Get(p.With).Name}. Every harbour hears of it, and it will be remembered for five years.");
    }

    private void End(SimState s, Pact p, string words)
    {
        Pacts.Remove(p);
        PactAfter[p.With] = s.Week + PactRest;
        if (Call?.From == p.With) Call = null;
        s.Notify(words);
    }

    // What the treaties in force weigh with an estate, by the part it plays.
    public int PactOpinion(SimState s, string estate) => Pacts.SelectMany(p => KindOf(p.Kind).Likes).Where(l => s.Works.Local(l.Estate) == estate).Sum(l => l.Points);

    // ---- keeping it --------------------------------------------------------------------

    private void Honour(SimState s, Partner p, double spent)
    {
        if (PactWith(p.Id) is not { Kind: "supply" } pact || !IsOpen(s, p.Id)) return;
        if (spent * s.CurrencyValue >= SaleDuty) { pact.Missed = 0; return; }
        if (++pact.Missed >= MostMissed) Break(s, pact);
        else s.Notify(FormattableString.Invariant($"{Get(p.Id).Name} kept your share, and you bought for less than the {SaleDuty:N0} akçe you promised. A second time breaks the treaty."));
    }

    private void StepPacts(SimState s, int next)
    {
        Broken.RemoveAll(w => next - w >= WordWeeks);
        FiscalObligations.Pay(s, "open_harbours", OpenToll * Pacts.Count(p => p.Kind == "open"));
        foreach (var p in Pacts.ToArray())
        {
            var name = Get(p.With).Name;
            if (p.Kind == "open" && s.Embargo.Bans.Any(b => b.Route == p.With)) { Break(s, p); continue; }
            if (next >= p.Until)
            {
                if (Weighs(s, p.With, p.Kind, false).Sum(w => w.Points) < 0) { End(s, p, $"The treaty with {name} has run out, and they do not care to renew it."); continue; }
                p.Until = next + PactWeeks;
                s.Notify($"The treaty with {name} is renewed for three years.");
            }
            if (p.Kind == "brothers" && next >= p.HelpAfter && (s.Market["wheat"].Buy > 1 && s.Market["wheat"].Fulfillment < .6 || s.Market["bread"].Buy > 1 && s.Market["bread"].Fulfillment < .6))
            {
                p.HelpAfter = next + 52;
                AtSea.Add(new() { From = p.With, Good = "wheat", Quantity = FriendsGrain * Math.Max(1, s.Population / 2_500.0), Arrives = next + Get(p.With).Weeks });
                s.Notify($"{name} has heard that the city is hungry. Ships with grain are on the way, and they ask nothing for it.");
            }
            if ((next - p.Signed) % 52 != 0) continue;
            if (Standing(s, p.With) < KindOf(p.Kind).Standing - 25) { End(s, p, $"{name} no longer trusts the city and has ended the treaty."); continue; }
            // They are tempted as well. Whoever breaks a treaty with the city pays for it.
            if (p.Kind != "brothers" && Of(p.With)!.Rivals.OrderByDescending(r => r.Value).FirstOrDefault() is var top && top.Value > Standing(s, p.With) + 12 && Fate.NextDouble() < .2)
            {
                s.AddTreasury(Forfeit);
                FiscalObligations.Recover(s, 2);
                End(s, p, FormattableString.Invariant($"{top.Key} has talked {name} out of its treaty with the city. They pay the forfeit of {Forfeit:N0} akçe, and the shame is theirs."));
                continue;
            }
            if (p.Kind == "brothers" && Call is null && Get(p.With).Enemy is { Length: > 0 } foe && Fate.NextDouble() < .5)
            {
                Call = new() { From = p.With, Foe = Get(foe).Name, Deadline = next + AnswerWeeks };
                s.Notify($"{name} is at war with {Get(foe).Name} and calls on its friend.");
            }
        }
        // Silence is an answer too, and not the one a friend hopes for.
        if (Call is { } call && next >= call.Deadline) Break(s, PactWith(call.From)!);
    }

    public Summons? CallPending(SimState s) => Enabled && !s.GameOver ? Call : null;

    private string? CallBlocker(SimState s, string answer) => Call is null ? "Nobody is waiting for this answer."
        : answer is not ("coins" or "ships" or "refuse") ? "Unknown answer."
        : answer == "coins" && s.Treasury < CallCoins ? FormattableString.Invariant($"The treasury needs {CallCoins:N0} akçe.") : null;

    private void AnswerCall(SimState s, string answer)
    {
        var call = Call!;
        Call = null;
        switch (answer)
        {
            case "coins": s.AddTreasury(-CallCoins); s.Diplomacy.Adjust(call.From, 6); Feel(s, "koyluler", -2); Feel(s, "tuccarlar", 1); break;
            case "ships":
                s.Diplomacy.Adjust(call.From, 8);
                s.Modifiers.RemoveAll(m => m.Id == "friends_war");
                s.Modifiers.Add(new() { Id = "friends_war", Target = "trade", Multiplier = FriendsWarTrade, ExpiresWeek = s.Week + FriendsWarWeeks });
                Feel(s, "yeniceri", 3); Feel(s, "tuccarlar", -4); break;
            default: Break(s, PactWith(call.From)!); return;
        }
        if (Get(call.From).Enemy is { Length: > 0 } foe && Of(foe) is not null) s.Diplomacy.Adjust(foe, -6);
    }
}
