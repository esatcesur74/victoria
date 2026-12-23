using Sim.Core;
using Sim.Economy;
using Sim.Trade;

namespace Sim.Integration;

// The regional economy at work in a normal Izmir game. ECO-46..65 modelled the business cycle,
// field rotation, craftsmen, roads, rents, luxury buyers, coin, banks, companies, stock-holding,
// forward sales, sea insurance and inheritance, but only tests ever set them up. Here the four
// merchant houses use them on their own, and the governor licenses, taxes or restrains them.
// Off unless Open runs, so older saves, other cities and the balance bots are unchanged.
// Every number is a game-balance assumption, not a historical figure.
public sealed class MerchantHouses
{
    public const int Quarter = 13, MarkWeeks = 52, HeirWeeks = 8, Generation = 28, SailWeek = 44, StipendWeeks = 52, SupplyWeeks = 26;
    public const long BankFee = 1_000, CompanyFee = 2_000, BankCapital = 5_000, Stipend = 600, HeirTaxCap = 4_000;
    public const double CompanyTrade = 1.06, WreckChance = .15, HeirTax = .1, DearPrice = 1.15;
    public const int TenderUnits = 120, HoardLot = 10, HoardMost = 40;
    private const string Silk = "bursa", Port = "selanik";

    public sealed class Mark
    {
        public string Estate { get; set; } = "";
        public int Opinion { get; set; }
        public int Until { get; set; }
    }

    // One yearly sea venture and how it ended.
    public sealed record Voyage(int Year, long Outlay, long Sale, bool Insured, long Claim);

    public bool Enabled { get; set; }
    public int LastWeek { get; set; } = -1;
    public bool Bank { get; set; }
    public bool Company { get; set; }
    public bool InsuranceLaw { get; set; }
    public Dictionary<string, int> StipendUntil { get; set; } = [];
    public List<Mark> Marks { get; set; } = [];
    public List<Voyage> Voyages { get; set; } = [];
    // The house whose heirs wait for the governor's word, and until when.
    public string Heirs { get; set; } = "";
    public int HeirDeadline { get; set; }
    public SimRandom Dice { get; set; } = new(29);

    private static Owner House(SimState s, string id) => s.Owners.Single(o => o.Id == id);
    private static long Free(SimState s, string id) => Politics.TermCredit.Investable(s, House(s, id));

    // The house that speculates in each city, and the material it holds.
    private static readonly (string City, string House)[] Traders = [("bursa", "armenian"), ("istanbul", "tax_farmer"), ("selanik", "rum_merchant")];
    private static readonly string[] Families = ["merchant", "rum_merchant", "armenian"];

    public static string HouseName(string id) => id switch
    {
        "merchant" => "İzmir merchants", "rum_merchant" => "Greek merchants", "armenian" => "Armenian caravan merchants",
        "frenk" => "Venetian merchants", "tax_farmer" => "customs farmer", _ => id
    };

    public void Open(SimState s)
    {
        if (Enabled || s.Week != 0 || !s.Features.Trade || !s.Features.Politics || !s.Cities.ContainsKey(Silk) || !s.Cities.ContainsKey(Port))
            throw new InvalidOperationException("The merchant houses are available only for a new Izmir game.");
        Enabled = true;
        Dice = new(s.Random.State ^ 0x4055e5UL);   // never draws from s.Random
        var net = s.Network;
        net.Port = new();
        foreach (var (id, city) in s.Cities)
        {
            city.Cycle = new();
            city.Fields = new() { Plan = FieldUse.Rotation, Current = FieldUse.Rotation };
            // Rotation is how these fields were already worked, so their usual yield stays the same.
            city.Supply /= .9 + .1 * city.ImportedShare;
            net.Roads[id] = new();
            net.Trades[id] = new() { Masters = city.Residents / 50, Housing = city.Residents * 23 / 20 };
            net.ImportStandards[id] = new(100, 100);
        }
        net.Specialties[Silk] = new(s.Cities[Silk].Material, s.Cities[Silk].Residents / 60);
        net.Specialties[Port] = new(s.Cities[Port].Material, s.Cities[Port].Residents / 60);
        net.Leases[Silk] = new("armenian", "vakif", s.Cities[Silk].Residents, false);
        net.Leases[Port] = new("rum_merchant", "vakif", s.Cities[Port].Residents, true);
        // Only what a house holds above this buys silk and cloth for show.
        net.Baskets["armenian"] = new(Silk, s.Cities[Silk].Product, HouseholdRank.Merchant, 30_000);
        net.Baskets["rum_merchant"] = new(Port, s.Cities[Port].Product, HouseholdRank.Artisan, 30_000);
        // War loans become notes held by one lending house (INT-34).
        if (s.WarDebt.Lender == "") s.WarDebt.Lender = "armenian";
        SetWages(s);
    }

    // ---- what the houses do on their own -------------------------------------------------

    public void Step(SimState s)
    {
        if (!Enabled || s.GameOver || LastWeek >= s.Week) return;
        LastWeek = s.Week;
        Marks.RemoveAll(m => s.Week >= m.Until);
        foreach (var id in s.Network.ImportStandards.Keys.ToArray())
            s.Network.ImportStandards[id] = new(Math.Clamp((int)Math.Round(100 * s.CurrencyValue), 1, 100), 100);
        if (Heirs != "" && s.Week >= HeirDeadline) Inherit(s, tax: false);
        if (s.WeekOfYear == SailWeek) Sail(s);
        if ((s.Week + 1) % Quarter != 0) return;
        SetWages(s);
        Speculate(s);
        SellForward(s);
        BookCall(s);
        if (Bank) Lend(s);
        if (Company) Earn(s);
        Succession(s);
    }

    // Masters go where cloth is dear and masters are few. A stipend from Izmir makes a city look richer.
    private void SetWages(SimState s)
    {
        foreach (var (id, trade) in s.Network.Trades)
        {
            var city = s.Cities[id];
            var price = city.Goods[city.Product].Price / s.Defs.Goods[city.Product].BasePrice;
            var usual = Math.Max(1, city.Residents / 50);
            trade.Wage = (long)Math.Round(100 * price * usual / Math.Max(1, trade.Masters)) + (Paid(s, id) ? 60 : 0);
            // Nobody moves for a small difference.
            trade.Wage = trade.Wage / 10 * 10;
        }
    }

    public bool Paid(SimState s, string city) => StipendUntil.GetValueOrDefault(city) > s.Week;

    private static bool CanTrade(SimState s, string good) => s.Defs.Goods[good].Storable && !s.Policies.BannedGoods.Contains(good);

    // Buy cheap material and hold it back, sell when it is dear.
    private static void Speculate(SimState s)
    {
        foreach (var lot in s.Network.Hoards.ToArray())
            if (CanTrade(s, lot.Good) && Dear(s, lot.City, lot.Good) >= 1.1) Release(s, lot);
        foreach (var (id, house) in Traders)
        {
            var city = s.Cities[id];
            var good = city.Material;
            var stock = city.Goods[good];
            var held = s.Network.Hoards.Where(h => h.City == id && h.Trader == house).Sum(h => h.Units);
            if (!CanTrade(s, good) || Dear(s, id, good) > .95 || held + HoardLot > HoardMost || stock.Stock < 4 * HoardLot ||
                HoardLot * stock.Price + 1 > Free(s, house) / 10) continue;
            SpeculativeStock.Trade(s, id, good, house, HoardLot);
        }
    }

    public static double Dear(SimState s, string city, string good) => s.Cities[city].Goods[good].Price / s.Defs.Goods[good].BasePrice;

    private static void Release(SimState s, SpeculativeStock lot)
    {
        var city = s.Cities[lot.City];
        var units = Math.Min(lot.Units, (int)(Math.Max(0, city.Treasury) / city.Goods[lot.Good].Price));
        if (units > 0) SpeculativeStock.Trade(s, lot.City, lot.Good, lot.Trader, -units);
    }

    // A house with goods in store sells part of them ahead to a house with money.
    private static void SellForward(SimState s)
    {
        var net = s.Network;
        // Rebuilt rather than removed from, so that a loaded game keeps the same order.
        net.Forwards = net.Forwards.Where(f => f.Value.Delivered == null || f.Value.Due + 52 >= s.Week).ToDictionary(f => f.Key, f => f.Value);
        foreach (var lot in net.Hoards.Where(h => h.Units >= 2 * HoardLot).ToArray())
        {
            if (net.Forwards.Values.Any(f => f.City == lot.City && f.Delivered == null) || !CanTrade(s, lot.Good)) continue;
            var total = (long)Math.Ceiling(HoardLot * s.Defs.Goods[lot.Good].BasePrice);
            var bond = Math.Max(1, total / 5);
            var buyer = lot.Trader == "frenk" ? "merchant" : "frenk";
            if (total > Free(s, buyer) || bond > Free(s, lot.Trader)) continue;
            net.SignForward(s, $"{lot.City}:{s.Week}", new(lot.City, lot.Good, lot.Trader, buyer, HoardLot, total, bond, s.Week + Quarter - 1));
        }
    }

    // One cargo a quarter goes to the port with the best mix of fee, time and safety.
    private static void BookCall(SimState s)
    {
        PortBid Bid(string id, int weeks, long fee)
        {
            var city = s.Cities[id];
            return new(id, Math.Max(1, weeks - (city.RoadOpen() ? 1 : 0)), fee, Math.Clamp(60 + (int)(city.Support / 3) + (city.ServiceDebt == 0 ? 5 : 0), 0, 100));
        }
        if (Free(s, "frenk") < 100 || s.Network.Port!.Capacity(35) < 10 || s.Cities.Keys.Any(id => s.Network.Roads[id].Capacity(20) < 10)) return;
        s.Network.BookPort(s, $"call:{s.Week}", "frenk", 10, 600, 15, Bid("istanbul", 2, 60), Bid(Silk, 3, 30), Bid(Port, 3, 40));
    }

    private static readonly RegionalCredit[] Terms = [.. RegionalCredit.Compare(1, false, true, false)];

    private static readonly string[] Borrowers = ["merchant", "vakif", "frenk"];
    // The licensed bank gathers one house's savings and lends to the house that builds in Izmir.
    private static void Lend(SimState s)
    {
        var net = s.Network;
        var bank = net.PrivateBanks["armenian"];
        if (bank.Book is { Deposits: 0, Waiting: 0 } && bank.LoanDue == null && Free(s, "rum_merchant") > 10_000) net.PlaceDeposit(s, Silk, "rum_merchant", 3_000);
        var spare = bank.Book.Reserve - (long)decimal.Ceiling(bank.Book.Deposits / 5m);
        var most = RegionalCredit.Compare(2_500, false, true, false).Single().Limit;
        if (bank.LoanDue == null && bank.Book.Advances == 0 && bank.Book.Waiting == 0 && Math.Min(spare, most) >= 500
            && Borrowers.Select(id => House(s, id)).Where(o => o.Id != bank.Book.Saver && o.Cash < 30_000).MinBy(o => o.Cash) is { } borrower)
            net.FinanceTrade(s, "armenian", borrower.Id, Math.Min(spare, most));

        // The money-changers of Selanik: a rumour from the port can empty them (INT-33).
        var changers = net.Banks[Port];
        var debtor = changers.Debtor == "" ? null : House(s, changers.Debtor);
        if (changers.Advances > 0 && (changers.Waiting > 0 || s.Cities[Port].ServiceDebt > 0) && Free(s, debtor!.Id) is > 0 and var can)
            changers.Recover(debtor, Math.Min(changers.Advances, can));
        if (changers.Waiting > 0) changers.Withdraw(House(s, changers.Saver), panic: false);
        if (changers.Deposits == 0 && s.Panic.Runs.Count == 0 && Free(s, "frenk") > 10_000) changers.Deposit(House(s, "frenk"), 3_000);
        if (changers is { Advances: 0, Waiting: 0, Deposits: > 0 } && changers.Reserve - (long)decimal.Ceiling(changers.Deposits / 5m) is > 0 and var idle)
            changers.Advance(House(s, "rum_merchant"), Math.Min(idle, 2_000));
    }

    // The western buyers pay the silk company for part of what Bursa sells, and it pays out what it earns.
    private static void Earn(SimState s)
    {
        var income = Math.Min((long)(s.Cities[Silk].History.Sum(w => w.Sales) / 20), Free(s, "frenk") / 20);
        if (income <= 0) return;
        var company = s.Network.Companies["silk"];
        company.Receive(s, "frenk", income);
        company.Distribute(s);
    }

    // A yearly venture to the west. Corsairs and storms take some ships; escorts keep more of them.
    private void Sail(SimState s)
    {
        var outlay = Math.Min(2_500, Free(s, "rum_merchant") / 4);
        if (outlay < 500) return;
        var wrecked = Dice.NextDouble() < WreckChance / Math.Max(.5, s.Multiplier("corsair_defense"));
        var sale = wrecked ? 0 : (long)(outlay * (1.05 + .3 * Dice.NextDouble()));
        var insured = InsuranceLaw && Free(s, "frenk") > outlay;
        var policy = insured ? MarinePolicy.Bind(s, $"west:{s.Year}", outlay, outlay * 4 / 5, outlay / 10) : null;
        var (captain, lender, insurer) = policy is not null ? policy.Close(sale, partnership: true)
            : VeniceVoyage.Settle(outlay, sale, partnership: true) is var v ? (v.OperatorNet, v.FinancierNet, 0L) : default;
        House(s, "rum_merchant").Cash += captain;
        // In a partnership a loss falls on the house that put up the money.
        var backer = Free(s, "armenian") >= -Math.Min(0, lender) ? "armenian" : "rum_merchant";
        House(s, backer).Cash += lender;
        House(s, "frenk").Cash += insurer;
        Voyages.Add(new(s.Year, outlay, sale, insured, policy?.Claim ?? 0));
        if (Voyages.Count > 10) Voyages.RemoveAt(0);
        if (!wrecked) return;
        if (insured) s.Notify("A merchant ship was lost. The insurers paid and the houses trade on.");
        else
        {
            Remember(s, "tuccarlar", -4);
            s.Notify("A merchant ship was lost without insurance. The merchants blame the city.");
        }
    }

    // Each house passes to the next generation in its own year.
    private void Succession(SimState s)
    {
        if (Heirs != "") return;
        for (var i = 0; i < Families.Length; i++)
        {
            var done = s.Network.Successions.GetValueOrDefault(Families[i])?.Count ?? 0;
            if (s.Year < s.StartYear + 7 + 6 * i + Generation * done) continue;
            s.Network.Succeed(s, Families[i], done + 1, 10_000, done % 2 == 0 ? ["elder son", "younger son"] : ["elder son", "younger son", "nephew"]);
            Heirs = Families[i];
            HeirDeadline = s.Week + HeirWeeks;
            return;
        }
    }

    private void Remember(SimState s, string estate, int opinion, int weeks = MarkWeeks) =>
        Marks.Add(new() { Estate = estate, Opinion = opinion, Until = s.Week + weeks });

    public double Opinion(int week, string estate)
    {
        if (!Enabled) return 0;
        double value = Marks.Where(m => m.Estate == estate && week < m.Until).Sum(m => m.Opinion);
        if (Bank) value += estate switch { "tuccarlar" => 3, "ulema" => -4, _ => 0 };
        if (Company) value += estate switch { "tuccarlar" => 4, "loncalar" => -5, _ => 0 };
        if (InsuranceLaw) value += estate switch { "frenk_konsolosluklari" => 3, "tuccarlar" => -2, _ => 0 };
        return value;
    }

    public double Influence(string estate) => estate == "tuccarlar" ? (Bank ? 150 : 0) + (Company ? 250 : 0) : 0;

    // ---- what the governor decides -------------------------------------------------------

    public long HeirDue(SimState s) => Heirs == "" ? 0 : Math.Min(HeirTaxCap, (long)(Free(s, Heirs) * HeirTax));

    private void Inherit(SimState s, bool tax)
    {
        if (tax)
        {
            var due = HeirDue(s);
            House(s, Heirs).Cash -= due;
            s.AddTreasury(due);
            Remember(s, "tuccarlar", -5, 2 * MarkWeeks);
        }
        else Remember(s, "tuccarlar", 3);
        Heirs = "";
    }

    public static long TenderAsk(SimState s) => (long)Math.Ceiling(Math.Max(s.Market["timber"].Price, s.Market["stone"].Price) * 1.5);

    // Two houses agree on a price, a third undercuts them but cannot carry much.
    public static Seller[] Offers(SimState s)
    {
        var ask = TenderAsk(s);
        return [new("merchant", TenderUnits, ask / 2, ask, true), new("rum_merchant", TenderUnits, ask / 2, ask, true), new("armenian", TenderUnits / 3, ask / 2, Math.Max(1, ask * 4 / 5), false)];
    }

    public string? Blocker(SimState s, string action, string choice)
    {
        if (!Enabled || s.GameOver) return "The merchant houses are not at work in this game.";
        s.Cities.TryGetValue(choice.Split(':')[0], out var city);
        switch (action)
        {
            case "heirs": return Heirs == "" ? "No house is waiting for this answer." : choice is not ("tax" or "waive") ? "Unknown choice." : null;
            case "bank":
                return Bank ? "The bank already has its licence." : s.Year < s.StartYear + 1 ? "The houses wait a year before they risk their money here."
                    : Free(s, "armenian") < BankCapital + BankFee ? "The founders do not have the money now." : null;
            case "company":
                return Company ? "The company already has its charter." : s.Year < s.StartYear + 3 ? "The houses want to see three years of your rule first."
                    : s.Estates["tuccarlar"].Satisfaction < 50 ? "The merchants do not trust you enough."
                    : new[] { "armenian", "rum_merchant", "frenk" }.Any(h => Free(s, h) < 3_000) || Free(s, "armenian") < 3_000 + CompanyFee ? "The founders do not have the money now." : null;
            case "insurance": return choice is not ("on" or "off") || InsuranceLaw == (choice == "on") ? "This is already the rule." : null;
            case "fields":
                return city is null || !Enum.TryParse<FieldUse>(choice.Split(':').Last(), true, out var use) || !Enum.IsDefined(use) ? "Unknown choice."
                    : city.Fields!.Plan == use ? "The fields are already worked this way." : null;
            case "upkeep":
                return Asset(s, choice.Split(':')[0]) is null || choice.Split(':').Last() is not ("pay" or "defer") ? "Unknown choice."
                    : Asset(s, choice.Split(':')[0])!.Defer == (choice.Split(':').Last() == "defer") ? "This is already the rule." : null;
            case "masters":
                return city is null || !s.Network.Specialties.ContainsKey(choice) ? "Unknown choice." : Paid(s, choice) ? "The stipend is already being paid."
                    : s.Treasury < Stipend ? $"The treasury needs {Stipend} akçe." : null;
            case "release":
                return city is null || s.Network.Hoards.All(h => h.City != choice) ? "Nobody is holding goods back there."
                    : s.Network.Hoards.Where(h => h.City == choice).All(h => Dear(s, choice, h.Good) < DearPrice) ? "Prices there are not high enough to justify it." : null;
            case "tender":
                if (choice is not ("open" or "merchant")) return "Unknown choice.";
                if (!s.Works.Enabled) return "Construction is not open in this game.";
                if (s.Works.SuppliedUntil > s.Week) return "The crews still have material from the last tender.";
                if (choice != "open" && !PublicTender.Connected(s)) return "You have no tie to this house.";
                return s.Treasury < TenderUnits * TenderAsk(s) ? FormattableString.Invariant($"The treasury needs {TenderUnits * TenderAsk(s):N0} akçe.") : null;
            default: return "Unknown choice.";
        }
    }

    private static TransportAsset? Asset(SimState s, string id) => id == "izmir" ? s.Network.Port : s.Network.Roads.GetValueOrDefault(id);

    public void Act(SimState s, string action, string choice)
    {
        if (Blocker(s, action, choice) is { } reason) throw new InvalidOperationException(reason);
        var id = choice.Split(':')[0];
        var net = s.Network;
        switch (action)
        {
            case "heirs": Inherit(s, choice == "tax"); break;
            case "bank":
                House(s, "armenian").Cash -= BankFee;
                s.AddTreasury(BankFee);
                net.Charter(s, Silk, "armenian", 5, BankCapital, Terms);
                net.Banks[Port] = DepositBank.Open(Terms);
                Bank = true;
                break;
            case "company":
                House(s, "armenian").Cash -= CompanyFee;
                s.AddTreasury(CompanyFee);
                net.Incorporate(s, "silk", new() { ["armenian"] = 3_000, ["rum_merchant"] = 2_000, ["frenk"] = 2_000 });
                s.Modifiers.Add(new() { Id = "silk_company", Target = "trade", Multiplier = CompanyTrade, ExpiresWeek = int.MaxValue });
                Company = true;
                break;
            case "insurance": InsuranceLaw = choice == "on"; break;
            case "fields": s.Cities[id].Fields!.Plan = Enum.Parse<FieldUse>(choice.Split(':').Last(), true); break;
            case "upkeep": Asset(s, id)!.Defer = choice.EndsWith(":defer", StringComparison.Ordinal); break;
            case "masters":
                s.AddTreasury(-Stipend);
                StipendUntil[choice] = s.Week + StipendWeeks;
                break;
            case "release":
                foreach (var lot in net.Hoards.Where(h => h.City == choice).ToArray()) Release(s, lot);
                s.Cities[choice].Support = Math.Min(100, s.Cities[choice].Support + 5);
                Remember(s, "tuccarlar", -6);
                Remember(s, "koyluler", 3);
                break;
            case "tender":
                s.Tenders.Tender(s, $"material:{s.Week}", TenderUnits, TenderAsk(s), choice == "open" ? "" : choice, Offers(s));
                s.Works.SuppliedUntil = s.Week + SupplyWeeks;
                if (choice != "open") Remember(s, "tuccarlar", 5);
                break;
        }
    }
}
