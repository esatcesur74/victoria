using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

// A share of a mine, a field or a workshop in another country.
public sealed class Holding
{
    public string Land { get; set; } = "";
    public string Good { get; set; } = "";
    public long Paid { get; set; }
    public int Since { get; set; }
    // The city's part of what the place gives.
    public double Share { get; set; }
    // What lies ready for the next sale; it never enters the queue.
    public double Ready { get; set; }
    // Sold on the spot for coins, or sent home.
    public bool Sells { get; set; }
    public int StillUntil { get; set; }
    // The week in which the ruler takes it, unless the city is liked better by then. Nothing threatens at 0.
    public int TakenAt { get; set; }
    public bool Warned { get; set; }
}

public sealed class HoldingTale
{
    public string Id { get; set; } = "";
    public string Land { get; set; } = "";
    public int Deadline { get; set; }
}

// Pay is a part of what the share is worth: below nothing the city pays. Share multiplies the yield for good.
public sealed record HoldingAnswer(string Id, string Label, double Pay = 0, int Standing = 0, int Still = 0, double Share = 1, bool Gone = false, double Craft = 1, params (string Part, int Points)[] Felt);
public sealed record HoldingStory(string Id, Func<SimState, Holding, bool> When, string Title, string Text, HoldingAnswer[] Answers);

// After ten years a rich city can own something abroad. The goods come at every sale and nobody stands before the city
// in that queue. In return its money lies in a land it does not rule: whoever loses the ruler's favour loses the share,
// and every year brings a letter about it that somebody has to answer. Shares in mines, mills and farms abroad were
// common for merchants and cities of the period; the terms, prices and stories here are game assumptions.
public sealed partial class ForeignMarkets
{
    public const int HoldingWeek = 520, MostHoldings = 4, HoldingStanding = 55, TrustedAbove = 35, TakeWeeks = 26, TaleGap = 30, TaleSpread = 30, KnownTales = 8, HoldingFade = 1;
    public const double HoldingShare = .25, HoldingYears = 10, HoldingRise = .25, HoldingBack = .6, SoldThere = .6, MostWorth = 16_000, LeastWorth = 5_000, LargestShare = .5, MostShare = .75, LeastShare = .05;

    public List<Holding> Holdings { get; set; } = [];
    public HoldingTale? Tale { get; set; }
    public int NextTale { get; set; }
    public List<string> TalesTold { get; set; } = [];

    // Places nobody buys into here: the mills and mines there are worked by enslaved people.
    private static readonly string[] Unfree = ["brazil", "new_spain", "tierra_firme"];

    private static readonly Dictionary<string, string> Places = new()
    {
        ["wheat"] = "wheat fields", ["rice"] = "rice fields", ["cotton"] = "cotton fields", ["hemp"] = "hemp fields", ["coffee"] = "coffee gardens", ["sugar"] = "sugar fields",
        ["indigo"] = "indigo fields", ["madder"] = "madder fields", ["dye"] = "dye woods", ["valonia"] = "oak woods", ["spices"] = "spice gardens", ["raisins"] = "vineyards", ["olive_oil"] = "olive groves", ["tobacco"] = "tobacco fields",
        ["iron"] = "iron mine", ["gold"] = "gold mine", ["stone"] = "quarry", ["clay"] = "clay pits", ["salt"] = "salt pans", ["timber"] = "forest", ["charcoal"] = "charcoal woods",
        ["wool"] = "sheep runs", ["raw_hides"] = "cattle runs", ["sheep"] = "sheep runs", ["tallow"] = "cattle runs", ["cheese"] = "dairies", ["honey"] = "beehives", ["beeswax"] = "beehives", ["raw_silk"] = "mulberry gardens", ["fish"] = "fishing fleet",
        ["tools"] = "smithies", ["copperware"] = "copper foundry", ["paper"] = "paper mill", ["glass"] = "glassworks", ["gunpowder"] = "powder mill", ["silk_cloth"] = "silk looms", ["broadcloth"] = "cloth mill",
        ["sailcloth"] = "sail lofts", ["carpet"] = "carpet looms", ["porcelain"] = "kilns", ["cotton_yarn"] = "spinning rooms", ["hint_cloth"] = "cotton looms",
    };
    public static string PlaceName(string good) => Places.GetValueOrDefault(good, "land");

    public Holding? HoldingIn(string land) => Holdings.FirstOrDefault(h => h.Land == land);

    // What a quarter of the usual stock is worth in a year at the plain price.
    private double Quarter(SimState s, string land, string good) =>
        Get(land).Goods.First(g => g.Good == good).Stock * Math.Max(1, s.Population / 2_500.0) * (Of(land)?.Riches.GetValueOrDefault(good, 1) ?? 1) * s.Defs.Goods[good].BasePrice * HoldingShare * 52.0 / SaleWeeks;

    // A quarter of most places, up to half of a poor one and less of a very rich one, so no share is a toy and none outweighs
    // the city's own work.
    public double ShareOf(SimState s, string land, string good)
    {
        var worth = Quarter(s, land, good);
        return worth > MostWorth ? HoldingShare * MostWorth / worth : worth < LeastWorth ? Math.Min(LargestShare, HoldingShare * LeastWorth / worth) : HoldingShare;
    }
    public double WorthOf(SimState s, string land, string good) => Quarter(s, land, good) * ShareOf(s, land, good) / HoldingShare;
    // Every further share is dearer: the bankers know who is asking.
    public long HoldingCost(SimState s, string land, string good) => (long)(Math.Ceiling(WorthOf(s, land, good) * HoldingYears * (1 + HoldingRise * Holdings.Count) / 100) * 100);
    public static long SellsFor(Holding h) => (long)(h.Paid * HoldingBack / 100) * 100;

    private string? HoldBlocker(SimState s, string land, string good)
    {
        if (Of(land)!.Lots.All(l => l.Good != good) || !Places.ContainsKey(good)) return "Nobody there sells a share in this.";
        if (Unfree.Contains(land)) return "The mills and mines there are worked by enslaved people. The city buys no share in that.";
        if (s.Week < HoldingWeek) return $"Nobody abroad knows the city well enough yet. Wait {(HoldingWeek - s.Week + 51) / 52} more years.";
        if (HoldingIn(land) is not null) return "The city has its share in this country already.";
        if (Holdings.Count >= MostHoldings) return $"The city can look after {MostHoldings} shares abroad.";
        if (Shut(s, land) is { } shut) return shut;
        if (Standing(s, land) < HoldingStanding) return $"They sell land only to friends: your standing must be {HoldingStanding}.";
        return s.Treasury < HoldingCost(s, land, good) ? FormattableString.Invariant($"The treasury needs {HoldingCost(s, land, good):N0} akçe.") : null;
    }

    private void Hold(SimState s, string land, string good)
    {
        var (cost, share) = (HoldingCost(s, land, good), ShareOf(s, land, good));
        s.AddTreasury(-cost);
        var h = new Holding { Land = land, Good = good, Paid = cost, Since = s.Week, Share = share };
        if (Holdings.Count == 0) NextTale = s.Week + TaleGap / 2;
        Holdings.Add(h);
        Fill(h, Of(land)!);
        s.Notify(FormattableString.Invariant($"The city now owns a share of the {PlaceName(good)} in {Get(land).Name}. It paid {cost:N0} akçe, and the first goods come with the next sale."));
    }

    private void Leave(SimState s, Holding h, double part)
    {
        var sum = (long)(h.Paid * part / 100) * 100;
        s.AddTreasury(sum);
        Drop(h);
        s.Notify(FormattableString.Invariant($"The share of the {PlaceName(h.Good)} in {Get(h.Land).Name} is sold for {sum:N0} akçe."));
    }

    private void Drop(Holding h)
    {
        Holdings.Remove(h);
        if (Tale?.Land == h.Land) Tale = null;
    }

    // The city's part is set aside before the buyers come.
    private static void Fill(Holding h, Partner p)
    {
        if (p.Lots.FirstOrDefault(l => l.Good == h.Good) is not { } lot) return;
        h.Ready = Math.Round(lot.Stock * h.Share, 1);
        lot.Stock -= h.Ready;
    }

    private void Deliver(SimState s, Partner p)
    {
        if (HoldingIn(p.Id) is not { } h || h.Ready <= 0) return;
        if (s.Week < h.StillUntil || !IsOpen(s, p.Id)) { h.Ready = 0; return; }
        var c = Get(p.Id);
        if (h.Sells) s.AddTreasury(h.Ready * s.Defs.Goods[h.Good].BasePrice * SoldThere);
        else AtSea.Add(new() { From = p.Id, Good = h.Good, Quantity = h.Ready * s.Ground.Factor(s, "trade"), Arrives = s.Week + 1 + c.Weeks });
        h.Ready = 0;
    }

    // Goods that come home ease the ones who need them; coins from abroad please only the counting house.
    // Finished goods that the city makes as well take customers from its own masters.
    public int HoldingOpinion(SimState s, string estate) => Holdings.Sum(h =>
        estate == s.Works.Local("tuccarlar") ? h.Sells ? 2 : 1
        : h.Sells ? estate == s.Works.Local("koyluler") ? -1 : 0
        : CityWorks.IsFood(h.Good) ? estate == s.Works.Local("koyluler") ? 1 : 0
        : estate != s.Works.Local("loncalar") ? 0 : CityWorks.MadeBy(s, h.Good).Any() ? -1 : 1);

    private void StepHoldings(SimState s, int next)
    {
        foreach (var h in Holdings.ToArray())
        {
            var (c, standing) = (Get(h.Land), Standing(s, h.Land));
            // A foreign owner is never quite welcome.
            if ((next - h.Since) % 52 == 0) s.Diplomacy.Adjust(h.Land, -HoldingFade);
            if (standing >= TrustedAbove)
            {
                if (h.TakenAt > 0) s.Notify($"{c.Name} thinks better of the city. The share of the {PlaceName(h.Good)} is safe again.");
                (h.TakenAt, h.Warned) = (0, false);
            }
            else if (h.TakenAt == 0)
            {
                h.TakenAt = next + TakeWeeks;
                s.Notify($"The court of {c.Name} speaks of taking the city's share of the {PlaceName(h.Good)}. In {TakeWeeks} weeks it is gone, unless your standing there is {TrustedAbove} by then.");
            }
            else if (next >= h.TakenAt)
            {
                Drop(h);
                Feel(s, "tuccarlar", -6); Feel(s, "ulema", -2);
                s.Reputation = Math.Max(0, s.Reputation - 3);
                s.Notify(FormattableString.Invariant($"{c.Name} has taken the city's share of the {PlaceName(h.Good)}. The {h.Paid:N0} akçe are lost, and nobody will be asked for them."));
            }
        }
        if (Tale is { } t && next >= t.Deadline) Tell(s, Story(t.Id).Answers[^1].Id);
        if (Tale is null && Holdings.Count > 0 && next >= NextTale) Write(s, next);
    }

    // ---- letters about them --------------------------------------------------------------

    public static readonly HoldingStory[] Stories =
    [
        new("part", (_, _) => true, "The ruler would like a part",
            "The governor of the province has looked at the books of your {place}. He finds that a foreign city earns very well on his land, and he asks very politely for a part of it.",
            [new("give", "Let him have it", Standing: 8, Share: .85, Felt: [("tuccarlar", -2), ("frenk_konsolosluklari", 2)]),
             new("once", "One chest, and no more", -.06, 3, Felt: [("tuccarlar", -1), ("yeniceri", 1)]),
             new("deed", "Show him the deed with his own seal", Standing: -9, Felt: [("tuccarlar", 2), ("ulema", 1), ("frenk_konsolosluklari", -2)])]),
        new("strike", (_, _) => true, "The gate of the {place} is shut",
            "The people who work in your {place} have sat down in front of the gate. Their pay has not changed for years and bread has. The steward writes that he could call the ruler's riders.",
            [new("pay", "Pay them what bread costs now", -.05, 2, Share: .95, Felt: [("koyluler", 3), ("tuccarlar", -2)]),
             new("riders", "Call the riders", Standing: -5, Still: 6, Felt: [("koyluler", -5), ("yeniceri", 3), ("ulema", -3)]),
             new("wait", "Wait until they are hungry", Still: 26, Felt: [("koyluler", -2), ("tuccarlar", -1)])]),
        new("cousin", (_, _) => true, "Somebody's cousin needs a post",
            "The steward of your {place} is old and wants to go home. The rich houses of the city have a cousin who can count. The masters have a man who knows the work. Both of them brought a present.",
            [new("cousin", "Send the cousin", .03, 0, Share: .92, Felt: [("tuccarlar", 5), ("loncalar", -3)]),
             new("master", "Send the man who knows the work", 0, 0, Share: 1.08, Felt: [("loncalar", 4), ("tuccarlar", -4)]),
             new("native", "Take somebody from there", Standing: 6, Felt: [("frenk_konsolosluklari", 2), ("tuccarlar", -2), ("loncalar", -1)])]),
        new("water", (_, _) => true, "Water where it should not be",
            "Eleven days of rain. The road to your {place} is gone, and half of what stood there with it. Nobody was hurt. Nothing leaves the place until somebody rebuilds it.",
            [new("stone", "Rebuild it better than before", -.18, 2, 8, 1.12, Felt: [("loncalar", 3), ("koyluler", -1)]),
             new("wood", "Rebuild it as it was", -.08, 0, 13, Felt: [("loncalar", 1), ("tuccarlar", -1)]),
             new("leave", "Let them mend it themselves", Still: 39, Share: .8, Felt: [("tuccarlar", -3)])]),
        new("offer", (_, h) => h.Share > 0, "Another flag wants the {place}",
            "A company from another country has heard of your {place} in {land}. It offers more than the city paid, in coins, today. {People} would rather keep the owner they know.",
            [new("sell", "Take the money", 1.1, -6, Gone: true, Felt: [("tuccarlar", -3), ("yeniceri", 2), ("koyluler", 1)]),
             new("tell", "Tell the ruler what they offered", Standing: 6, Felt: [("frenk_konsolosluklari", -3), ("tuccarlar", 1)]),
             new("keep", "It is not for sale", Felt: [("tuccarlar", 2), ("ulema", -1)])]),
        new("wider", (_, h) => h.Share <= LargestShare, "The land next to it is free",
            "The neighbour of your {place} has died without a son. The widow would rather sell to somebody she knows than to the ruler's nephew, and she wants an answer before the winter.",
            [new("buy", "Buy it", -.5, -3, 0, 1.5, Felt: [("tuccarlar", 4), ("koyluler", -2), ("ulema", -1)]),
             new("nephew", "Leave it to the nephew", Standing: 6, Felt: [("tuccarlar", -2), ("frenk_konsolosluklari", 1)]),
             new("nothing", "The city has land enough", Felt: [("koyluler", 1), ("tuccarlar", -1)])]),
        new("hunger", (_, h) => CityWorks.IsFood(h.Good), "Hungry people on the quay",
            "The harvest failed in {land}. Every week your ships load food there, and every week more people stand on the quay and watch. So far they only watch.",
            [new("give", "Leave this year's food there", Standing: 14, Still: 52, Felt: [("ulema", 4), ("koyluler", -3), ("tuccarlar", -2)]),
             new("sell", "Sell it to them for what it costs", .04, 5, 26, Felt: [("ulema", 1), ("koyluler", -1), ("tuccarlar", 1)]),
             new("load", "Load at night", Standing: -14, Felt: [("koyluler", 3), ("ulema", -5), ("tuccarlar", 1)])]),
        new("law", (_, _) => true, "A law against strangers",
            "In {land} a new law is read out: no foreigner may own a {place} alone. A judge there explains that there are ways to understand the law, and that he is a poor man.",
            [new("partner", "Take a partner from there", .3, 8, Share: .7, Felt: [("frenk_konsolosluklari", 3), ("tuccarlar", -3)]),
             new("judge", "Help the judge to understand", -.1, -2, Felt: [("ulema", -4), ("tuccarlar", 2)]),
             new("trust", "Trust that nobody reads laws", Standing: -10, Felt: [("tuccarlar", 1), ("ulema", -1)])]),
        new("vein", (_, h) => h.Good is "iron" or "gold" or "stone" or "clay" or "salt" or "timber" or "charcoal", "It goes deeper than anyone thought",
            "The men in your {place} have come upon the best they have ever seen, and it lies where it is dangerous to take. Two of them have already been carried out.",
            [new("props", "First make it safe", -.12, 2, 13, 1.25, Felt: [("koyluler", 2), ("loncalar", 2), ("tuccarlar", -1)]),
             new("quick", "Take it while the price is good", .15, -6, 0, .85, Felt: [("tuccarlar", 3), ("koyluler", -4), ("ulema", -3)]),
             new("leave", "Leave it where it is", Felt: [("ulema", 1), ("tuccarlar", -2)])]),
        new("copy", (_, h) => h.Good is "tools" or "paper" or "glass" or "gunpowder" or "silk_cloth" or "broadcloth" or "sailcloth" or "carpet" or "porcelain" or "copperware" or "cotton_yarn" or "hint_cloth", "How they really do it",
            "Your steward has found out how the {place} in {land} can do what nobody here can. {People} guard it as a secret. He asks whether he should write it down, and on what paper.",
            [new("write", "On thin paper, inside a shoe", -.04, -12, Craft: 1.02, Felt: [("loncalar", 5), ("ulema", 1), ("frenk_konsolosluklari", -5)]),
             new("ask", "Ask them for two teachers", -.12, 3, Craft: 1.02, Felt: [("loncalar", 2), ("ulema", 2), ("tuccarlar", -2)]),
             new("burn", "Burn what he has", Standing: 4, Felt: [("ulema", 1), ("loncalar", -3)])]),
        new("ruin", (s, h) => s.Week - h.Since > 156, "The place is tired",
            "Your {place} has given what it had for years, and every season it is a little less. The steward asks for one good year of rest, or for new ground.",
            [new("rest", "Let it rest for a year", 0, 3, 52, 1.1, Felt: [("koyluler", 1), ("tuccarlar", -2)]),
             new("ground", "Buy new ground", -.2, 0, 0, 1.05, Felt: [("tuccarlar", 1), ("ulema", -1)]),
             new("squeeze", "Take what is left in it", 0, -2, 0, .8, Felt: [("tuccarlar", 2), ("koyluler", -1)])]),
        new("wedding", (_, _) => true, "A wedding in {land}",
            "The daughter of the man who rules there is getting married, and everybody who owns something in his land is invited. Everybody understands what an invitation costs.",
            [new("rich", "A present they will speak of", -.08, 12, Felt: [("tuccarlar", 2), ("koyluler", -3), ("ulema", -1)]),
             new("modest", "A carpet and a good letter", -.02, 3, Felt: [("loncalar", 1), ("tuccarlar", -1)]),
             new("sick", "Our envoy is ill", Standing: -7, Felt: [("ulema", 1), ("koyluler", 1), ("frenk_konsolosluklari", -2)])]),
    ];
    private static HoldingStory Story(string id) => Stories.First(t => t.Id == id);

    private void Write(SimState s, int next)
    {
        // A steward who has had most of his answers writes half as often.
        NextTale = next + TaleGap * (TalesTold.Count >= KnownTales ? 2 : 1) + (int)(Fate.NextDouble() * TaleSpread);
        var free = Holdings.Where(h => IsOpen(s, h.Land)).SelectMany(h => Stories.Where(t => t.When(s, h)).Select(t => (t.Id, h.Land))).ToList();
        if (free.Count == 0) return;
        // Each story once before any comes back, and then the one that was told longest ago.
        var oldest = free.Min(x => TalesTold.LastIndexOf(x.Id));
        free = free.Where(x => TalesTold.LastIndexOf(x.Id) == oldest).ToList();
        var (id, land) = free[Math.Min(free.Count - 1, (int)(Fate.NextDouble() * free.Count))];
        TalesTold.Remove(id);
        TalesTold.Add(id);
        Tale = new() { Id = id, Land = land, Deadline = next + AnswerWeeks };
    }

    public HoldingTale? TalePending(SimState s) => Enabled && !s.GameOver && Tale is { } t && HoldingIn(t.Land) is not null ? t : null;

    private string Told(string text)
    {
        var h = HoldingIn(Tale!.Land)!;
        var c = Get(h.Land);
        return text.Replace("{place}", PlaceName(h.Good)).Replace("{land}", c.Name).Replace("{People}", Upper(c.People));
    }
    public string TaleTitle() => Told(Story(Tale!.Id).Title);
    public string TaleText() => Told(Story(Tale!.Id).Text);

    private static long Sum(Holding h, HoldingAnswer a) => (long)Math.Round(h.Paid * Math.Abs(a.Pay) / 100) * 100;

    public List<(string Id, string Label, string? Blocker)> TaleAnswers(SimState s)
    {
        if (TalePending(s) is not { } t) return [];
        var h = HoldingIn(t.Land)!;
        var name = Get(t.Land).Name;
        return [.. Story(t.Id).Answers.Select(a =>
        {
            var terms = new List<string>();
            if (a.Pay != 0) terms.Add(FormattableString.Invariant($"{(a.Pay < 0 ? "costs" : "brings")} {Sum(h, a):N0} akçe"));
            if (a.Standing != 0) terms.Add($"{name} {(a.Standing > 0 ? "+" : "−")}{Math.Abs(a.Standing)}");
            if (a.Still > 0) terms.Add($"no goods for {a.Still} weeks");
            if (a.Share != 1) terms.Add($"yield {(a.Share > 1 ? "+" : "−")}{Math.Abs(Math.Round((a.Share - 1) * 100)):0}% for good");
            if (a.Craft != 1) terms.Add(FormattableString.Invariant($"the city makes {(a.Craft - 1) * 100:0}% more for good"));
            if (a.Gone) terms.Add("the share is gone");
            return (a.Id, terms.Count == 0 ? $"{a.Label} (nothing changes)" : $"{a.Label} ({string.Join(", ", terms)})",
                a.Pay < 0 && s.Treasury < Sum(h, a) ? FormattableString.Invariant($"The treasury needs {Sum(h, a):N0} akçe.") : (string?)null);
        })];
    }

    public static (string, int)[] Heard(string choice) => choice.Split(':') is ["tale", var story, var answer]
        ? Stories.FirstOrDefault(t => t.Id == story)?.Answers.FirstOrDefault(a => a.Id == answer)?.Felt ?? [] : [];

    private string? TaleBlocker(SimState s, string what) => what.Split(':') is [var story, var answer] && TalePending(s) is { } t && t.Id == story
        && TaleAnswers(s).FirstOrDefault(a => a.Id == answer) is { Id: not null } found ? found.Blocker : "Nobody is waiting for this answer.";

    private void Tell(SimState s, string answer)
    {
        var h = HoldingIn(Tale!.Land)!;
        var a = Story(Tale.Id).Answers.First(x => x.Id == answer);
        Tale = null;
        if (a.Standing != 0) s.Diplomacy.Adjust(h.Land, a.Standing);
        if (a.Gone) { Leave(s, h, a.Pay); return; }
        if (a.Pay != 0) s.AddTreasury(Math.Sign(a.Pay) * Sum(h, a));
        if (a.Still > 0) h.StillUntil = Math.Max(h.StillUntil, s.Week) + a.Still;
        if (a.Craft != 1)
        {
            s.Modifiers.RemoveAll(m => m.Id == "foreign_secret");
            s.Modifiers.Add(new() { Id = "foreign_secret", Target = "production", Multiplier = a.Craft, ExpiresWeek = int.MaxValue });
        }
        h.Share = Math.Clamp(h.Share * a.Share, Math.Min(h.Share, LeastShare), MostShare);
    }

    // The ruler looks away for a present, once per threat.
    public static long Calming(Holding h) => (long)Math.Ceiling(h.Paid * .1 / 100) * 100;
    public const int CalmingStanding = 14;

    private string? TenureBlocker(SimState s, string kind, string what) => HoldingIn(what) is not { } h ? "The city owns nothing there." : kind switch
    {
        "bring" => h.Sells ? null : "The goods come home already.",
        "vend" => h.Sells ? "The goods are sold there already." : null,
        "calm" => h.TakenAt == 0 || h.Warned ? "Nobody is threatening the share." : s.Treasury < Calming(h) ? FormattableString.Invariant($"The treasury needs {Calming(h):N0} akçe.") : null,
        "brave" => h.TakenAt == 0 || h.Warned ? "Nobody is threatening the share." : null,
        _ => null,
    };

    private void Tenure(SimState s, string kind, string what)
    {
        var h = HoldingIn(what)!;
        switch (kind)
        {
            case "bring": h.Sells = false; break;
            case "vend": h.Sells = true; break;
            case "calm": s.AddTreasury(-Calming(h)); s.Diplomacy.Adjust(h.Land, CalmingStanding); h.Warned = true; break;
            case "brave": h.Warned = true; break;
            case "quit": Leave(s, h, HoldingBack); break;
        }
    }
}
