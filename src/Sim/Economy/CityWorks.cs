using Sim.Core;

namespace Sim.Economy;

// The construction game, first tried in Izmir (user decision 2026-12-22): scarce opening money and a
// construction loop the player runs. A shortage names the building that eases it, the building
// needs workers and inputs, and those open the next shortage. Who pays for a building decides
// who grows strong in the city, and some decisions cannot be taken back.
// Off unless Begin runs, so older saves and the balance bots are unchanged.
// Every number is a game-balance assumption, not a historical figure.
public sealed class CityProject
{
    public string BuildingId { get; set; } = "";
    public string DefId { get; set; } = "";
    public string Funder { get; set; } = "";
    public int Levels { get; set; }
    public long Cost { get; set; }
    public int Started { get; set; }
    public int Due { get; set; }
    public bool Done { get; set; }
    // Weeks of one crew's work still to do. A work waiting in the queue keeps its full amount.
    public double Left { get; set; }
    public bool Begun { get; set; }
    // Started by the merchants on their own because the governor ordered nothing.
    public bool Private { get; set; }
    // How much larger than the plain plan it is, in weeks, timber, stone and iron.
    public double Scale { get; set; } = 1;
}

public sealed class CityClaim
{
    public string Funder { get; set; } = "";
    public int Opens { get; set; }
    public int Deadline { get; set; }
    // "", "concede" or "refuse"; set once.
    public string Answer { get; set; } = "";
    public int Answered { get; set; }
}

public sealed record WorkPlan(string DefId, int Levels, long Cost, int Weeks);
// DefId is the building to order. When the workshop that makes Good is itself starved of
// material, that is the maker of the material, and Good's own supply waits for it.
public sealed record Shortage(string Good, double Met, string DefId, string Makes, double Before, double After, string NextGood, double NextMet, double NextAfter);
// What one more work of a kind does to the good it makes and to the material it needs most.
public sealed record WorkForecast(string Makes, double Before, double After, string NextGood, double NextMet, double NextAfter);
public sealed record WorkTask(string Id, string Title, string How, string Why, string Page = "build");

public sealed partial class CityWorks
{
    public const long OpeningTreasury = 40_000, WorkingCapital = 2_000;
    public const int OpeningCrews = 2, MostCrews = 6, QueueRoom = 4, ClaimDelay = 26, ClaimWeeks = 8, GrudgeWeeks = 156, RefusalWeeks = 104;
    public const int NeglectOpinion = -6;
    public const double NeglectReputation = 6, TaskReputation = 2, MerchantSpeed = .75, GuildShare = 1.0 / 3, SecondGuildShare = .5;
    public const double ShortageLine = .95, SevereLine = .75, WorkshopGap = .1;
    public const int InfluencePerWork = 200, StagesPerBuilding = 3;
    // Every work makes the next dearer, and the city's own works cost money to keep each week.
    public const double SameKindRise = .35, AnyKindRise = .1, WeeklyUpkeep = 30;
    public const long CrewHire = 1_500;
    public const double CrewWage = 60;
    public const int PrivateAfter = 26;
    // The merchants buy Istanbul's yearly grain with this money. Spend it on walls and the ships stay empty.
    public const long ShippingMoney = 6_000;
    // Weeks in which a good work pays its price back to the merchants or the vakıf.
    public const double DearGrain = 1.5, LoomYield = .08;
    public const int PaybackWeeks = 104;
    public const double CeilingFactor = 1.25, SecondCeilingFactor = 1.1, FloorBread = 1.12;
    public const double SettlerWorkerRatio = .8, ShiftCut = .92, ShiftRise = .03, ShortestShift = .3;

    public static readonly string[] Funders = ["city", "merchants", "vakif"];

    public static readonly WorkTask[] Tasks =
    [
        new("start", "Ease the first shortage", "Open Build, pick the good with the lowest supply and choose who pays.",
            "Bakers cannot bake more bread than there is flour. Everything else in the city waits on food."),
        new("finish", "Open the new building", "Go back to the city and press Space. The builders work as the days pass.",
            "New workers settle with their families. They produce more, and they also eat."),
        new("follow", "Follow the chain", "Look at the shortage list again and start a second, different building.",
            "A larger mill grinds more wheat, so wheat runs short next. Every building moves the shortage somewhere else."),
        new("study", "Put the scholars to work", "Open Council, then Knowledge, and choose what they study next.",
            "Smithies, looms and shipyards cannot be built before the city knows how. A friendly country can send a teacher.", "council"),
        new("abroad", "Win a friend abroad", "Open Abroad, send gifts to a country or order goods from it.",
            "This city cannot make everything. The country that likes you best sells to you first.", "abroad"),
        new("yard", "Fill the builders' yard", "In Abroad, set a standing order for iron or timber. It is repeated at every sale.",
            "Every work eats timber, stone and iron, and no iron is dug here. When the yard is empty the builders stop.", "abroad"),
        new("council", "Speak to the council", "Open Council, then The laws, and propose one. Or answer the people when they demand one.",
            "The small faces under a choice show who will like it. An estate you anger too often stops working for you.", "council"),
        new("rival", "Look a rival in the eye", "In Abroad, open Rivals. Undersell one, call its masters, share the trade, or answer when it acts first.",
            "Other cities want the same goods and the same ships. A strong one stands before you in every queue.", "abroad"),
        new("remit", "Pay Istanbul's share", "Keep enough akçe in the treasury for the last week of the year.",
            "A missed payment costs 15 standing with the Porte. Low standing ends your term."),
    ];

    public bool Enabled { get; set; }
    public int Began { get; set; }
    public List<CityProject> Projects { get; set; } = [];
    public List<CityClaim> Claims { get; set; } = [];
    public List<string> TasksDone { get; set; } = [];
    public HashSet<string> ManualGoods { get; set; } = [];
    // Share of its full shift a losing workshop still works; absent means a full shift.
    public Dictionary<string, double> Shifts { get; set; } = [];
    public int Crews { get; set; } = OpeningCrews;
    public bool GuildShares { get; set; }
    public bool BreadCeiling { get; set; }
    public int NeglectUntil { get; set; }

    // ---- start -------------------------------------------------------------------------

    public void Begin(SimState s)
    {
        if (Enabled || s.Week != 0 || !Styles.ContainsKey(s.CityId) || !s.Features.Storage || !s.Features.Politics || !s.Features.Trade)
            throw new InvalidOperationException("The construction start is available only for a new game in a city that has a builders' page.");
        Enabled = true; Began = s.Week; City = s.CityId;
        Opening = [.. s.Buildings.Select(b => b.DefId).Distinct()];
        // The tools of the opening are good for a while yet.
        foreach (var h in Helpers.Where(h => h.Good == "tools")) Care[$"{h.DefId}:tools"] = 1;
        s.Treasury = OpeningTreasury;
        // The grain in the state granary at the start is the growers' own harvest in custody:
        // it still feeds the city, but its sale no longer fills the treasury.
        foreach (var w in s.Warehouses.Where(w => w.OwnerId == "state"))
            foreach (var (good, quantity) in w.Stock.Where(x => x.Value > 0).ToArray())
            {
                var grower = s.Buildings.FirstOrDefault(b => s.Defs.Buildings[b.DefId].HarvestWeeks.Length > 0 &&
                    b.MethodId.Length > 0 && s.Defs.Methods[b.MethodId].Outputs.ContainsKey(good));
                if (grower is null || w.ProducerLots.Any(l => l.GoodId == good)) continue;
                w.ProducerLots.Add(new() { GoodId = good, BuildingId = grower.Id, OwnerId = grower.OwnerId, Quantity = quantity });
            }
        // One bolt of cloth sells for 300 akçe, so a loom that turned every bundle of yarn into a
        // bolt would drown the treasury in gold and end the game's scarcity.
        s.Modifiers.Add(new() { Id = "loom_yield", Target = "production:cloth", Multiplier = LoomYield, ExpiresWeek = int.MaxValue });
        s.Applications.Clear();
        foreach (var (good, quantity) in OpeningYard) Yard[good] = quantity;
        s.Abroad.Open(s);
        Remember(s);
        Politics.GovernanceSystem.Checkpoint(s);
    }

    // ---- building ----------------------------------------------------------------------

    public static WorkPlan? Plan(string def) => Plans.GetValueOrDefault(def);
    public static IEnumerable<string> Catalogue => Plans.Keys;

    public static string OwnerOf(string funder) => funder switch { "city" => "state", "merchants" => "merchant", "vakif" => "vakif", _ => $"estate_{funder}" };
    private static string EstateOf(string funder) => funder switch { "city" => "loncalar", "merchants" => "tuccarlar", "vakif" => "ulema", _ => funder };

    public long CostOf(WorkPlan plan) => CostAfter(plan, "");
    // Good ground runs out with every work, but a grown city has more of it to offer.
    public double Grown { get; set; } = 1;
    private const double OpeningPeople = 2_100;
    // The price once one more work, of the given kind, has been ordered; "" for the price now.
    public long CostAfter(WorkPlan plan, string ordered) => (long)Math.Round(plan.Cost * PathCost(plan.DefId) * YearCost * HallPrice * (Known.Contains("ledgers") ? LedgerPrice : 1) *
        (1 + (SameKindRise * (Projects.Count(p => p.DefId == plan.DefId) + (ordered == plan.DefId ? 1 : 0))
           + AnyKindRise * (Projects.Count + (ordered == "" ? 0 : 1))) / Grown) / 100) * 100;
    // Weeks the work takes at the pace of this week, not counting the wait for a crew.
    public int WeeksFor(WorkPlan plan, string funder) => (int)Math.Ceiling(plan.Weeks * NextScale / Pace(funder) - 1e-9);
    // What the men and rights of the town hall do to pace and price (Statecraft).
    public double HallPace { get; set; } = 1;
    public double HallPrice { get; set; } = 1;
    // An inspector's fine comes to the table until it is paid: the week the question closes, and the week it returns.
    public int FineBy { get; set; }
    public int FineNext { get; set; }
    private double Pace(string funder) => YearPace * HallPace / (funder == "merchants" ? MerchantSpeed : 1);
    // Until this week a tender keeps the builders' yard full.
    public int SuppliedUntil { get; set; }
    public IEnumerable<CityProject> Active => Projects.Where(p => !p.Done);

    // Orders are worked in the order they were given, one crew to each.
    public IEnumerable<CityProject> Working => Active.OrderBy(p => Lack(p) == "" ? 0 : 1).Take(Crews - GreatCrew);

    // A funder first enlarges its own building, up to three stages, then takes new land. Once the
    // land is gone it builds higher on what it has, and the rising price is the only limit.
    private Building? Existing(SimState s, string def, string funder)
    {
        var own = s.Buildings.Where(b => b.DefId == def && b.OwnerId == OwnerOf(funder) && b.ConstructionWeeks == 0)
            .OrderBy(b => Projects.Count(p => p.BuildingId == b.Id)).FirstOrDefault();
        return own is null || Projects.Count(p => p.BuildingId == own.Id) < StagesPerBuilding || FreeSlot(s, def) is null ? own : null;
    }

    private static Data.SlotDef? FreeSlot(SimState s, string def) => s.Defs.Slots.FirstOrDefault(sl =>
        s.Defs.Buildings[def].SlotTypes.Contains(sl.Type) && s.Buildings.All(b => b.SlotId != sl.Id) && s.Applications.All(a => a.SlotId != sl.Id));

    // Once the old town and its fields are full, new works rise outside them, a few for every thousand people.
    private const string Outskirt = "outskirts_";
    public const int OutskirtsPerThousand = 5;
    public static bool Outside(Building b) => b.SlotId.StartsWith(Outskirt);
    private static int Outskirts(SimState s) => s.Buildings.Count(Outside);
    private static int OutskirtRoom(SimState s) => s.Population * OutskirtsPerThousand / 1_000;

    private static bool OwesGrain(SimState s) => s.Defs.Rules.ContainsKey("istanbul_iase") && s.Routes.Any(r => r.Id == "istanbul");

    public string? Blocker(SimState s, string def, string funder)
    {
        if (!Enabled || s.GameOver) return "Construction is not open in this game.";
        if (def == "fishing_boat" && Style.NoSea != "") return Style.NoSea;
        if (Lacks.Contains(def)) return "The land here does not bear it. It has to come from abroad.";
        if (Plan(def) is not { } plan || !Funders.Contains(funder)) return "This building cannot be ordered.";
        if (Unknown(def) is { } study) return $"Nobody here knows this craft yet. The scholars must first learn: {study.Title}.";
        if (NewTrade(s, def) && Trades(s).Count() >= TradeRoom(s)) return FormattableString.Invariant($"The city has room for {TradeRoom(s)} new trades and has them. More people or a better name make room for another.");
        if (Active.Count() >= Crews + QueueRoom) return "The crews already have more orders than they can take.";
        if (Active.Any(p => p.DefId == def)) return "This building is already under construction.";
        var owner = s.Owners.First(o => o.Id == OwnerOf(funder));
        var cost = CostOf(plan);
        if (funder == "city" && s.Treasury < cost) return FormattableString.Invariant($"The treasury needs {cost:N0} akçe.");
        if (funder == "merchants" && owner.Cash >= cost && OwesGrain(s) && owner.Cash < cost + ShippingMoney) return "They need the rest of their money to buy Istanbul's grain.";
        if (funder != "city" && owner.Cash < cost) return "They do not have the money now.";
        if (Claims.Any(c => c.Funder == funder && c.Answer == "refuse" && s.Week < c.Answered + RefusalWeeks))
            return "They will not pay for the city's works while the quarrel lasts.";
        // A workshop without its material would stand idle: say so before the money is spent.
        var method = s.Defs.Methods[s.Defs.Buildings[def].ProductionMethods[0]];
        var market = Market(s);
        if (method.Inputs.Keys.FirstOrDefault(g => market[g].Sell <= 0 && market[g].PreviousSell <= 0 && !Bales.ContainsKey(g) && !s.Abroad.Coming(g)) is { } missing)
            return $"There is no {s.Defs.Goods[missing].Id.Replace('_', ' ')} in the city for it to work with." + (MakerOf(s, missing) is null ? " It has to be ordered abroad." : "");
        return Existing(s, def, funder) is null && FreeSlot(s, def) is null && Outskirts(s) >= OutskirtRoom(s)
            ? "There is no free land of the right kind. The city spreads as its people grow." : null;
    }

    public void Build(SimState s, string def, string funder)
    {
        if (Blocker(s, def, funder) is { } reason) throw new InvalidOperationException(reason);
        var plan = Plan(def)!;
        var owner = s.Owners.First(o => o.Id == OwnerOf(funder));
        var cost = CostOf(plan);
        if (funder == "city") s.AddTreasury(-cost); else owner.Cash -= cost;
        var due = s.Week + WeeksFor(plan, funder);
        var target = Existing(s, def, funder);
        if (target is null)
        {
            var id = $"work_{def}_{s.Week}_{Projects.Count}";
            target = new() { Id = id, DefId = def, OwnerId = owner.Id, SlotId = FreeSlot(s, def)?.Id ?? $"{Outskirt}{id}", Level = 0,
                MethodId = s.Defs.Buildings[def].ProductionMethods[0], ConstructionWeeks = due - s.Week, Cash = 0 };
            s.Buildings.Add(target);
        }
        Projects.Add(new() { BuildingId = target.Id, DefId = def, Funder = funder, Levels = plan.Levels, Cost = cost, Started = s.Week, Due = due, Left = plan.Weeks * NextScale, Scale = NextScale });
        s.Notify(Say(Active.Count() > Crews - GreatCrew ? $"Ordered: {Name(def)}. It waits for a free crew." : $"Construction began: {Name(def)}, ready in {due - s.Week} weeks."));
    }

    public string? CancelBlocker(string def) => Active.FirstOrDefault(p => p.DefId == def) is not { } p ? "This work was not ordered."
        : p.Begun || Working.Contains(p) ? "The crew is already at work." : null;

    // An order that no crew has touched yet can be taken back with its money.
    public void Cancel(SimState s, string def)
    {
        if (CancelBlocker(def) is { } reason) throw new InvalidOperationException(reason);
        var p = Active.First(x => x.DefId == def);
        Projects.Remove(p);
        if (s.Buildings.FirstOrDefault(b => b.Id == p.BuildingId) is { Level: 0 } empty) s.Buildings.Remove(empty);
        if (p.Funder == "city") s.AddTreasury(p.Cost); else s.Owners.First(o => o.Id == OwnerOf(p.Funder)).Cash += p.Cost;
    }

    public string? CrewBlocker(SimState s, int change) => !Enabled || s.GameOver ? "Construction is not open in this game."
        : change > 0 && Crews >= MostCrews ? "The city has no room for more crews."
        : change > 0 && s.Treasury < CrewHire ? FormattableString.Invariant($"The treasury needs {CrewHire:N0} akçe.")
        : change < 0 && Crews <= OpeningCrews + (FreeCrew ? 1 : 0) ? "The city always keeps these crews." : null;

    public void ChangeCrews(SimState s, int change)
    {
        if (change is not (1 or -1)) throw new InvalidOperationException("Crews are hired or sent away one at a time.");
        if (CrewBlocker(s, change) is { } reason) throw new InvalidOperationException(reason);
        if (change > 0) s.AddTreasury(-CrewHire);
        Crews += change;
    }

    // What the crews ask of the market this week. The price of the work already covers it.
    public void PostMaterials(SimState s)
    {
        if (!Enabled) return;
        PostYard(s);
        PostUses(s);
        PostBales(s);
    }

    private void Work(SimState s)
    {
        FillYard(s);
        var working = Working.ToArray();
        double asked = 0, done = 0;
        foreach (var p in working)
        {
            p.Begun = true;
            var step = Math.Min(p.Left, Pace(p.Funder));
            var share = Draw(p, step);
            asked += step; done += step * share;
            p.Left -= step * share;
            if (p.Left <= 1e-9) { Finish(s, p); continue; }
            p.Due = s.Week + 1 + (int)Math.Ceiling(p.Left / Pace(p.Funder) - 1e-9);
        }
        MaterialShare = asked <= 0 ? 1 : done / asked;
        // A new site opens only when its crew is done, however long that takes.
        foreach (var p in Active)
            if (s.Buildings.FirstOrDefault(b => b.Id == p.BuildingId) is { Level: 0 } site) site.ConstructionWeeks = Math.Max(2, p.Due - s.Week);
    }

    // Money does not wait for the governor: after half a year without an order the merchants
    // build what the city lacks most, and the power that comes with it is theirs.
    private void PrivateOrder(SimState s)
    {
        if ((s.Week + 1) % 13 != 0 || Active.Any() || s.Week - Projects.Select(p => p.Started).DefaultIfEmpty(Began).Max() < PrivateAfter) return;
        if (Shortages(s).FirstOrDefault(x => x.Met < SevereLine && Blocker(s, x.DefId, "merchants") is null) is not { } worst) return;
        Build(s, worst.DefId, "merchants");
        Projects[^1].Private = true;
        s.Notify(Say($"You ordered nothing for half a year, so the merchants build on their own: {Name(worst.DefId)}."));
    }

    public static string Name(string def) => def switch
    {
        "olive_grove_press" => "olive grove and press", "fishing_boat" => "fishing boats", "soapworks" => "soap works",
        _ => def.Replace('_', ' ')
    };

    private void Finish(SimState s, CityProject p)
    {
        p.Done = true;
        if (s.Buildings.FirstOrDefault(b => b.Id == p.BuildingId) is not { } b) return;
        b.Level += p.Levels; b.ConstructionWeeks = 0;
        b.Cash = checked(b.Cash + WorkingCapital);
        // New fields come with their barns, or the granary would overflow at the first harvest.
        var d = s.Defs.Buildings[p.DefId];
        if (d.HarvestWeeks.Length > 0 && s.Warehouses.FirstOrDefault(w => w.OwnerId == "state") is { } granary)
            granary.Capacity += s.Defs.Methods[d.ProductionMethods[0]].Outputs.Values.Sum() * p.Levels * d.HarvestMultiplier;
        // The town has no idle hands, so the builder settles families from the countryside: mostly
        // young hands without a household yet. A city with a poor name or empty shelves draws fewer,
        // and until the rest come every workshop shares the hands there are.
        var welcome = Welcome(s);
        foreach (var (job, workers) in d.Workforce) Settle(s, job, (int)Math.Ceiling(workers * p.Levels / SettlerWorkerRatio * welcome * FirstHands));
        if (BringsClaim(Projects.Count(x => x.Done && x.Funder == p.Funder))) Claims.Add(new() { Funder = p.Funder, Opens = s.Week + ClaimDelay, Deadline = s.Week + ClaimDelay + ClaimWeeks });
        s.Notify(Say($"Construction finished: {Name(p.DefId)}. New families have settled in the city."));
    }

    // A funder presents its bill after its first and its fourth finished work.
    public static bool BringsClaim(int finished) => finished is 1 or 4;

    // ---- consequences ------------------------------------------------------------------

    public CityClaim? PendingClaim(SimState s) => Claims.FirstOrDefault(c => c.Answer == "" && s.Week >= c.Opens);

    public string? ClaimBlocker(SimState s, string funder, string answer) =>
        PendingClaim(s) is not { } c || c.Funder != funder ? "Nobody is waiting for this answer."
        : answer is not ("concede" or "refuse") ? "Unknown answer." : null;

    public void AnswerClaim(SimState s, string funder, string answer)
    {
        if (ClaimBlocker(s, funder, answer) is { } reason) throw new InvalidOperationException(reason);
        Settle(s, PendingClaim(s)!, answer);
    }

    // Who was granted the first bill asks for more with the second.
    public int Granted(string funder) => Claims.Count(c => c.Funder == funder && c.Answer == "concede");
    // The vakıf fixes the price after the baker's own bills: where the law sets a lowest wage, a loaf may cost a little more.
    private double CeilingNow => (Granted("vakif") > 1 ? SecondCeilingFactor : CeilingFactor) * (Stands("floor") ? FloorBread : 1);

    private void Settle(SimState s, CityClaim c, string answer)
    {
        c.Answer = answer; c.Answered = s.Week;
        if (answer == "concede")
            switch (c.Funder)
            {
                case "merchants":
                    // For good: the food works the merchants own never pay the guild levy again, and after a second bill none of their works do.
                    foreach (var b in s.Buildings.Where(b => b.OwnerId == "merchant" && (Granted("merchants") > 1 || s.Defs.Buildings[b.DefId].Sector == "food"))) b.TaxExemptUntil = int.MaxValue;
                    break;
                case "vakif":
                    BreadCeiling = true;
                    s.Policies.PriceCaps["bread"] = s.Defs.Goods["bread"].BasePrice * CeilingNow;
                    break;
                default: GuildShares = true; break;
            }
    }

    // The strongest funder draws the others together against it.
    public string Dominant() => Strongest(Projects.Where(p => p.Done).Select(p => p.Funder));

    // True when one more work paid by this funder would turn the others against it.
    public bool WouldDominate(string funder) => Strongest(Projects.Select(p => p.Funder).Append(funder)) == funder && Strongest(Projects.Select(p => p.Funder)) != funder;

    private static string Strongest(IEnumerable<string> funders)
    {
        var done = funders.GroupBy(f => f).Select(g => (g.Key, Count: g.Count())).OrderByDescending(g => g.Count).ToArray();
        return done.Length > 0 && done[0].Count >= 3 && done[0].Count * 2 > done.Sum(d => d.Count) ? done[0].Key : "";
    }

    public double Influence(string estate) => !Enabled ? 0 :
        InfluencePerWork * Projects.Count(p => p.Done && p.Funder != "city" && Local(EstateOf(p.Funder)) == estate) + LawPowerOf(estate);

    public double Opinion(int week, string estate)
    {
        if (!Enabled) return 0;
        var value = PartsOf(estate).Sum(part => PartOpinion(week, part));
        return value + GrudgeOpinion(week, estate);
    }

    private double PartOpinion(int week, string estate)
    {
        double value = 0;
        foreach (var c in Claims)
        {
            if (c.Answer == "concede")
                value += (c.Funder, estate) switch
                {
                    ("vakif", "koyluler") => 4, ("vakif", "loncalar") => -4,
                    _ => EstateOf(c.Funder) == estate ? 6 : 0
                };
            else if (c.Answer == "refuse" && EstateOf(c.Funder) == estate && week < c.Answered + GrudgeWeeks) value -= 12;
        }
        value += (Dominant(), estate) switch
        {
            ("merchants", "loncalar") or ("vakif", "tuccarlar") => -5,
            ("merchants", "ulema") or ("vakif", "yeniceri") => -3,
            ("city", "tuccarlar") => -4,
            _ => 0
        };
        value += YearOpinion(week, estate) + WayOpinion(estate) + LawOpinion(estate) + AngerOpinionOf(estate) + GreatOpinion(week, estate) + (estate == "ulema" && Known.Contains("press") ? PressOpinion : 0);
        if (estate == "koyluler" && week < NeglectUntil) value += NeglectOpinion;
        return value;
    }

    // ---- what the player reads ---------------------------------------------------------

    private static double Met(double sell, double buy) => buy <= 0 ? 1 : Math.Clamp(sell / buy, 0, 1);

    private SimState? opening;

    // Nothing has been traded or paid before the first week, so the opening screen would have
    // nothing to show. A copy of the game plays that one week and is read instead.
    internal SimState View(SimState s)
    {
        if (s.Week != Began || s.Market.Values.Any(m => m.Sell > 0)) return s;
        if (opening is not null) return opening;
        var copy = System.Text.Json.JsonSerializer.Deserialize<SimState>(System.Text.Json.JsonSerializer.Serialize(s, Data.Definitions.Json), Data.Definitions.Json)!;
        copy.Defs = s.Defs; copy.Paused = false; copy.PendingEvent = null;
        new TickRunner().Advance(copy);
        return opening = copy;
    }

    private Dictionary<string, MarketGood> Market(SimState s) => View(s).Market;

    // ---- the purse ---------------------------------------------------------------------

    // The tithe comes in once a year, with the harvest. Until then the city lives on what it holds.
    public static int WeeksToHarvest(SimState s) => (HarvestWeek - s.WeekOfYear + 51) % 52 + 1;
    public const int HarvestWeek = 26;

    // Wages and upkeep of a plain week, less the taxes that come in every week. Tithe and cizye come once a year.
    public double WeeklyNeed(SimState s) => Integration.ChestOutlook.Weekly(s);
    public double Upkeep => WeeklyUpkeep * Projects.Count(p => p.Done && p.Funder == "city") + GreatDues;
    public double CrewPay => CrewWage * PaidCrews;
    public double LawPay => InForce.Values.Sum(l => LawOf(l).Weekly);

    // What the treasury must keep to reach the harvest, with Istanbul's share when that falls due first.
    public long Reserve(SimState s) => (long)Math.Ceiling(WeeklyNeed(s) * WeeksToHarvest(s) + s.DeferredRemittance + s.Loans.Soon(s) +
        (s.WeekOfYear >= HarvestWeek ? s.TaxableRevenueYear * .1 + SovereignCall(s) : 0));
    public long SafeToSpend(SimState s) => Math.Max(0, s.Treasury - Reserve(s));
    private int PaidCrews => Crews - OpeningCrews - (FreeCrew ? 1 : 0);

    // The building whose first product it is, or else one that gives it on the side.
    private static WorkPlan? MakerOf(SimState s, string good) => Plans.Values.Where(p => s.Defs.Methods[s.Defs.Buildings[p.DefId].ProductionMethods[0]].Outputs.ContainsKey(good))
        .OrderBy(p => s.Defs.Methods[s.Defs.Buildings[p.DefId].ProductionMethods[0]].Outputs.Keys.First() == good ? 0 : 1).FirstOrDefault();

    // Goods the city buys but cannot get enough of, worst first, with the building that eases
    // each one and what that building does to its own input. A plain estimate from this week's
    // market, not a look into the future.
    public List<Shortage> Shortages(SimState s)
    {
        var list = new List<Shortage>();
        var market = Market(s);
        // Workshops on short shifts have hands to spare; another one would only join them.
        bool Idle(string def) => s.Buildings.Any(b => b.DefId == def && Shift(b.Id) < .9);
        // A material nobody sells is missing, even while no workshop is there to ask for it.
        double Supplied(string good) => market[good].Sell <= 0 && market[good].PreviousSell <= 0 ? 0 : Met(market[good].Sell, market[good].Buy);
        foreach (var good in Plans.Values.SelectMany(p => s.Defs.Methods[s.Defs.Buildings[p.DefId].ProductionMethods[0]].Outputs.Keys).Distinct())
        {
            if (good == "fish" && Style.NoSea != "") continue;
            if (market[good].Buy < 1 || market[good].Fulfillment >= ShortageLine) continue;
            var makes = good;
            var plan = MakerOf(s, good)!;
            // Another mill is no help while the mills already standing wait for wheat.
            // But when the material is far easier to find than the product, there are too few workshops.
            for (var i = 0; i < 3 && Input(s, market, plan) is { } short_ && Supplied(short_) < (Idle(plan.DefId) ? ShortageLine : Math.Min(ShortageLine, Supplied(makes) + WorkshopGap)) && MakerOf(s, short_) is { } maker; i++)
                (makes, plan) = (short_, maker);
            if (Lacks.Contains(plan.DefId)) continue;
            var f = Forecast(s, plan.DefId, makes);
            list.Add(new(good, market[good].Fulfillment, plan.DefId, makes, f.Before, f.After, f.NextGood, f.NextMet, f.NextAfter));
        }
        var awaited = Active.Select(Lack).Where(g => g != "").ToHashSet();
        return [.. list.OrderBy(x => awaited.Contains(x.Good) || x.Good != "salt" && IsFood(x.Good) || x.Good == "tools" && ToolsLeft(s) < .7 ? 0 : Wanted(s, x.Good) ? 1 : 2).ThenBy(x => x.Met).ThenBy(x => x.Good, StringComparer.Ordinal)];
    }

    // People or a workshop's recipe ask for it, not only a trade that would like it.
    private static bool Wanted(SimState s, string good) => s.Defs.Goods[good].SubstitutionGroup is not null ||
        s.Buildings.Any(b => b.MethodId != "" && s.Defs.Methods[b.MethodId].Inputs.ContainsKey(good));

    public WorkForecast Forecast(SimState s, string def, string product = "")
    {
        var market = Market(s);
        var plan = Plans[def];
        var d = s.Defs.Buildings[def];
        var method = s.Defs.Methods[d.ProductionMethods[0]];
        var makes = product != "" && method.Outputs.ContainsKey(product) ? product : method.Outputs.Keys.First();
        double nextMet = 1, nextAfter = 1;
        var input = Input(s, market, plan);
        if (input is not null)
        {
            var im = market[input];
            nextMet = Met(im.Sell, im.Buy);
            nextAfter = Met(im.Sell, im.Buy + method.Inputs[input] * Takes(def) * plan.Levels);
        }
        var tithe = d.HarvestWeeks.Length > 0 ? 1 - s.Compact.Tithe(s) : 1;
        var m = market[makes];
        return new(makes, Met(m.Sell, m.Buy), Met(m.Sell + method.Outputs[makes] * s.Multiplier($"production:{makes}") * Makes(def) * plan.Levels * nextAfter * tithe, m.Buy), input ?? "", nextMet, nextAfter);
    }

    // Share of a good's demand that is met; 1 when nobody asks for it.
    public double Supply(SimState s, string good) => Market(s)[good] is var m && m.Buy < 1 ? 1 : m.Fulfillment;

    // Weeks until the people ask why nothing was ordered in a whole year while food was short, or null when they have no reason to.
    // One order of the governor's own is enough. Zero means today.
    public int? Neglected(SimState s)
    {
        if (!Enabled) return null;
        var left = 51 - (s.Week - Began) % 52;
        return Projects.All(p => p.Private || p.Started < s.Week + left - 51) &&
            Shortages(s).Any(x => x.Met < (Abroad ? ShortageLine : SevereLine) && IsFood(x.Good) && Funders.Any(f => Blocker(s, x.DefId, f) is null)) ? left : null;
    }

    // The building that makes a good, or "" when the city cannot order one.
    public static string BuildingFor(SimState s, string good) => MakerOf(s, good)?.DefId ?? "";

    // People who settle when a work of this kind opens.
    public static int Settlers(SimState s, string def) =>
        s.Defs.Buildings[def].Workforce.Values.Sum(w => (int)Math.Ceiling(w * Plans[def].Levels / SettlerWorkerRatio));

    // The scarcest material of a building, or null when it needs none.
    private static string? Input(SimState s, Dictionary<string, MarketGood> market, WorkPlan plan) => s.Defs.Methods[s.Defs.Buildings[plan.DefId].ProductionMethods[0]].Inputs.Keys
        .OrderBy(g => market[g].Sell <= 0 && market[g].PreviousSell <= 0 ? 0 : Met(market[g].Sell, market[g].Buy)).ThenBy(g => g, StringComparer.Ordinal).FirstOrDefault();

    public double Shift(string building) => Enabled ? Shifts.GetValueOrDefault(building, 1) : 1;

    public WorkTask? CurrentTask => Enabled ? Tasks.FirstOrDefault(t => !TasksDone.Contains(t.Id)) : null;

    // What the governor has tried with his own hand; what happens by itself teaches nobody.
    public HashSet<string> Did { get; set; } = [];
    public void Note(PlayerCommand c)
    {
        if (!Enabled) return;
        if (c.Type == "study" && c.Target != "schools") Did.Add("study");
        else if (c.Type == "abroad" && c.Value > 0 && c.Choice.StartsWith("order:") && YardGoods.Contains(c.Choice[6..])) Did.Add("yard");
        else if (c.Type == "law") Did.Add("council");
        else if (c.Type == "rival") Did.Add("rival");
    }

    private bool Reached(SimState s, string task) => task switch
    {
        "start" => Projects.Count > 0,
        "finish" => Projects.Any(p => p.Done),
        "follow" => Projects.Select(p => p.DefId).Distinct().Count() > 1,
        "study" or "yard" or "council" or "rival" => Did.Contains(task),
        "abroad" => s.Abroad.Met,
        _ => s.Week >= Began + 52 && s.MissedRemittances == 0
    };

    // ---- the week ----------------------------------------------------------------------

    // Grain leaves the granary evenly until the next harvest, so the player does not have to
    // reset the same order every week. A manual order takes that good back into hand.
    public void PlanGranary(SimState s)
    {
        if (!Enabled) return;
        foreach (var w in s.Warehouses.Where(w => w.OwnerId == "state"))
            foreach (var (good, stock) in w.Stock)
            {
                if (ManualGoods.Contains(good)) continue;
                var harvests = s.Defs.Buildings.Values.Where(d => d.HarvestWeeks.Length > 0 && d.ProductionMethods.Any(m => s.Defs.Methods[m].Outputs.ContainsKey(good)))
                    .SelectMany(d => d.HarvestWeeks).ToArray();
                if (harvests.Length == 0) continue;
                var weeks = harvests.Min(h => (h - s.WeekOfYear + 52) % 52 is var left && left == 0 ? 52 : left);
                w.SellOrders[good] = stock / weeks;
            }
    }

    // What the ships did not carry to Istanbul by New Year, the treasury buys there at a dear
    // price, if it can. A year's failed quota then costs money the player can see.
    public long ProvisionCost(SimState s, IEnumerable<KeyValuePair<string, double>> quota, double compliance) =>
        (long)Math.Ceiling(quota.Sum(q => Math.Max(0, q.Value * compliance - s.Provisioning.GetValueOrDefault(q.Key)) * s.Market[q.Key].Price * DearGrain));

    public void MakeUpProvisions(SimState s, Dictionary<string, double> quota, double compliance)
    {
        if (!Enabled || ProvisionCost(s, quota, compliance) is not (> 0 and var cost) || s.Treasury < cost) return;
        s.AddTreasury(-cost);
        foreach (var (good, amount) in quota) s.Provisioning[good] = Math.Max(s.Provisioning.GetValueOrDefault(good), amount * compliance);
        s.Notify(Say(FormattableString.Invariant($"The ships carried too little food to Istanbul. The treasury made up the rest for {cost:N0} akçe.")));
    }

    public void Step(SimState s)
    {
        if (!Enabled || s.GameOver) return;
        StepGoods(s);
        StepWays(s);
        StepPeople(s);
        StepLaws(s);
        StepStudy(s);
        DrawHands(s);
        Grown = Math.Max(1, s.Population / OpeningPeople);
        Work(s);
        StepGreat(s);
        PrivateOrder(s);
        StepYears(s);

        // Profit of the city's own works goes to the treasury and counts for Istanbul's tenth.
        foreach (var b in s.Buildings.Where(b => b.OwnerId == "state" && b.ConstructionWeeks == 0 && !s.Defs.Buildings[b.DefId].PublicWorks && b.Cash > WorkingCapital))
        {
            var profit = b.Cash - WorkingCapital;
            b.Cash -= profit;
            profit = s.Shops.Take(s, b.DefId, profit);
            var guilds = GuildShares ? (long)(profit * (Granted("city") > 1 ? SecondGuildShare : GuildShare)) : 0;
            // The guild chest spends its share in the masters' own shops.
            var shop = guilds == 0 ? null : s.Buildings.FirstOrDefault(x => x.OwnerId != "state" && s.Defs.Buildings[x.DefId].Workforce.ContainsKey("esnaf_ustasi"));
            if (shop is null) guilds = 0; else shop.Cash = checked(shop.Cash + guilds);
            s.AddTreasury(profit - guilds);
            s.TaxableRevenueYear += profit - guilds;
        }

        // The merchants and the vakıf earn their money back from what they paid for, and can pay again.
        foreach (var p in Projects.Where(p => p.Done && p.Funder != "city"))
            if (s.Buildings.FirstOrDefault(b => b.Id == p.BuildingId) is { } b && Math.Min(b.Cash - WorkingCapital / 2, p.Cost / PaybackWeeks) is > 0 and var rent)
            {
                b.Cash -= rent;
                var owner = s.Owners.First(o => o.Id == b.OwnerId);
                owner.Cash = checked(owner.Cash + rent);
            }

        // A workshop that runs on debt shortens its shift until it pays its way again.
        foreach (var b in s.Buildings.Where(b => b.ConstructionWeeks == 0 && !s.Defs.Buildings[b.DefId].PublicWorks && s.Defs.Buildings[b.DefId].HarvestWeeks.Length == 0))
        {
            var shift = Shift(b.Id);
            shift = b.Cash < 0 && b.Profit < 0 ? Math.Max(ShortestShift, shift * ShiftCut) : Math.Min(1, shift + (b.Profit > 0 ? ShiftRise : 0));
            if (shift < 1) Shifts[b.Id] = shift; else Shifts.Remove(b.Id);
        }
        Politics.FiscalObligations.Pay(s, "works_upkeep", WeeklyUpkeep * Projects.Count(p => p.Done && p.Funder == "city") + CrewWage * PaidCrews + GreatDues);

        foreach (var c in Claims.Where(c => c.Answer == "" && s.Week + 1 >= c.Deadline).ToArray())
        {
            // Silence is consent: they take what they asked for.
            Settle(s, c, "concede");
            s.Notify(Say("No answer was given, so the claim was taken as granted."));
        }
        if (BreadCeiling) s.Policies.PriceCaps["bread"] = s.Defs.Goods["bread"].BasePrice * CeilingNow;

        if (Neglected(s) == 0)
        {
            s.Names.By("neglect", () => s.Reputation = Math.Max(0, s.Reputation - NeglectReputation));
            NeglectUntil = s.Week + 1 + 52;
            s.Notify(Say("A year has passed without a single order while the city went short. The people hold you to account."));
        }
        while (CurrentTask is { } task && Reached(s, task.Id))
        {
            TasksDone.Add(task.Id);
            s.Names.By("task", () => Politics.FiscalObligations.Recover(s, TaskReputation));
            s.Notify(Say($"Task done: {task.Title}."));
        }
    }
}
