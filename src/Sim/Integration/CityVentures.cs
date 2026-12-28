using Sim.Core;
using Sim.Economy;

namespace Sim.Integration;

// INT-27..30, London, Lisbon, Seville, Paris, Agra, Beijing, Osaka, Malacca, Manila, Timbuktu and Mexico City: each foreign start's signature business, settled with the economy lane's own
// calculators (ECO-37..40), those of London, Lisbon, Seville, Paris, Agra, Beijing, Osaka, Malacca, Manila, Timbuktu and Mexico City with the few numbers below. One venture at a time; the treasury carries every flow. Sizes,
// odds and sale prices are game-balance assumptions, not historical figures.
public sealed class Venture
{
    public string Kind { get; set; } = "";
    public string Choice { get; set; } = "";
    public long Size { get; set; }
    public int Started { get; set; }
    public int Due { get; set; }
}

public sealed class CityVentures
{
    public sealed record Kind(string Id, string City, string Title, long Min, long Max, string[] Choices, int Weeks);

    public static readonly Kind[] Kinds =
    [
        new("voyage", "venice_1600", "Levant seferi", 500, 2500, ["partnership", "credit"], 26),   // 2500: ECO-37 credit limit
        new("clearing", "amsterdam_1600", "Poliçe takası", 1000, 20000, ["bank", "direct"], 0),
        new("stock", "london_1600", "Doğu Hindistan seferine hisse", 500, 5000, ["insured", "open"], 52),
        new("fleet", "lisbon_1600", "Filoya ortaklık", 500, 5000, ["india", "brazil"], 52),
        new("silver", "seville_1600", "Filoya yük", 500, 5000, ["new_spain", "tierra_firme"], 52),
        new("advance", "paris_1600", "Krala avans", 500, 5000, ["farm", "office"], 52),
        new("vat", "agra_1600", "Çivit avansı", 500, 5000, ["bayana", "koil"], 40),
        new("boats", "beijing_1600", "Pirinç filosuna yük", 500, 5000, ["porcelain", "silk"], 44),
        new("rice", "osaka_1600", "Pirinç karşılığı borç", 500, 5000, ["higo", "kaga"], 40),
        new("viagem", "malacca_1600", "İmtiyaz seferi", 500, 5000, ["macau", "sunda"], 44),
        new("boleta", "manila_1600", "Kalyonda yer", 500, 5000, ["acapulco", "ternate"], 52),
        new("azalai", "timbuktu_1600", "Tuz kervanı", 500, 5000, ["djenne", "market"], 40),
        new("recua", "mexico_1600", "Katır kervanı", 500, 5000, ["zacatecas", "feria"], 44),
        new("silk", "isfahan_1600", "İpek kervanı", 5, 60, ["order"], 8),
        new("weaving", "surat_1600", "Dokuma avansı", 10, 100, ["contract"], 0),
    ];

    public const double VoyageReturn = 1.3, VoyageLossChance = .125, VoyageSalvage = .25;
    // The early East India voyages were separate stocks, wound up when the ships came home; the Royal
    // Exchange had an office for insuring them. The premium is paid on signing.
    public const double StockReturn = 1.4, StockLossChance = .15, StockSalvage = .1, StockCover = .8, StockPremium = .1;
    // The carracks of the India run left in spring and were gone for a year and a half; many never came back.
    // The game shortens that to a year. The sugar caravels of Brazil are home in half of it, for less.
    public const double PepperReturn = 2.1, PepperLossChance = .3, SugarReturn = 1.3, SugarLossChance = .12, FleetSalvage = .1;
    public const int SugarWeeks = 26;
    // The fleets of the Indies sailed under escort and were seldom lost, but the crown took the merchants' silver
    // in a bad year and paid with bonds that were worth far less.
    public const double VeracruzReturn = 1.45, VeracruzLossChance = .08, PortobeloReturn = 1.75, PortobeloLossChance = .14, SeizureChance = .12, SeizurePaid = .6;
    // The king was always a year behind his expenses. Whoever advanced him the money took a tax to collect or a
    // sheet of new offices to sell. Every few years a court of justice asked the lenders to give some of it back.
    public const double FarmReturn = 1.28, FarmLossChance = .1, OfficeReturn = 1.6, OfficeLossChance = .2, AdvanceKept = .5;
    // Money lent to the indigo growers in June came back in autumn as cakes of dye. Bayana made the best in the world, and
    // everybody wanted it; the plainer sort of Koil and Khurja sold for less, but the rains spoilt it less often.
    public const double BayanaReturn = 1.55, BayanaLossChance = .18, KoilReturn = 1.28, KoilLossChance = .09, VatSalvage = .35;
    // The soldiers who brought the tribute rice were allowed to carry goods of their own, and the merchants of the south
    // rode along with them past the customs houses. Porcelain paid best and broke first.
    public const double PorcelainReturn = 1.5, PorcelainLossChance = .17, SilkReturn = 1.26, SilkLossChance = .08, BoatSalvage = .3;
    // The lords were paid in rice and spent silver. They borrowed in spring against the harvest that would lie in their
    // storehouses in Osaka in autumn. The rice of Higo came early and was the standard of the market; that of Kaga had
    // the whole length of the coast before it and paid better, when it came.
    public const double HigoReturn = 1.25, HigoLossChance = .07, KagaReturn = 1.52, KagaLossChance = .17, RiceSalvage = .35;
    // The king paid his captains with voyages: the sole right to send one ship a year to one port. They sold it on. A voyage to
    // Macau was reckoned at 5,500 cruzados of outlay and 10,000 of gain; Sunda was near, and the pepper paid less but surely.
    public const double MacauReturn = 1.55, MacauLossChance = .17, SundaReturn = 1.26, SundaLossChance = .07, HullSalvage = .3;
    // The hold of the galleon was cut into shares, and every citizen had one; widows sold theirs. Silk doubled its price on the way to
    // Acapulco, and about one galleon in five was lost. Ternate was near: rice and cloth went down, cloves came back.
    public const double AcapulcoReturn = 1.62, AcapulcoLossChance = .2, TernateReturn = 1.26, TernateLossChance = .07, GalleonSalvage = .25;
    // Two caravans a year went north to the mines and came back with four slabs of salt on every camel. Sold at the gate it paid at once;
    // taken on by boat to Djenné it doubled its price, when the river was high and nobody had stopped the boats.
    public const double DjenneReturn = 1.56, DjenneLossChance = .17, GateReturn = 1.26, GateLossChance = .07, SlabSalvage = .3;
    // Cloth, iron and mercury went up to the mines on credit and came back as bars. The road was long and not every miner struck silver.
    // At the fair of Acapulco silk was bought off the galleon for coin and sold in the plaza within the month.
    public const double MinesReturn = 1.55, MinesLossChance = .17, FairReturn = 1.26, FairLossChance = .07, MuleSalvage = .3;
    public const double ClearingIncoming = 1.1;
    public const long SilkSale = 60;
    public const double WeavingCancelChance = .1;
    public const int Cooldown = 13;

    public Venture? Active { get; set; }
    public int NextWeek { get; set; }
    public int Done { get; set; }
    public long Net { get; set; }
    public SimRandom Fate { get; set; } = new(7);
    public bool Seeded { get; set; }

    public static Kind? For(SimState s) => Kinds.FirstOrDefault(k => k.City == s.CityId);

    public string? Blocker(SimState s, string kind, long size, string choice)
    {
        if (s.GameOver) return "Dönem kapandı.";
        if (For(s) is not { } k || k.Id != kind) return "Bu şehirde böyle bir iş yok.";
        if (!k.Choices.Contains(choice)) return "Geçersiz seçenek.";
        if (size < k.Min || size > k.Max) return $"Miktar {k.Min}–{k.Max} olmalı.";
        if (Active != null) return "Önce süren iş kapanmalı.";
        if (s.Week < NextWeek) return $"Yeni iş {NextWeek - s.Week} hafta sonra açılır.";
        return s.Treasury < Upfront(s, k, size, choice) ? "Hazine yetersiz." : null;
    }

    // Cash the city must have on the day it signs.
    private static long Upfront(SimState s, Kind k, long size, string choice) => k.Id switch
    {
        "voyage" or "fleet" or "silver" or "advance" or "vat" or "boats" or "rice" or "viagem" or "boleta" or "azalai" or "recua" => size,
        "stock" => size + Premium(size, choice),
        "clearing" => AmsterdamClearing.Quote(s.Treasury, size, Incoming(size), choice == "bank").RequiredCash,
        "silk" => IsfahanSilk.Source((int)size, Drought(s), Interrupted(s)).Total,
        _ => SuratContract.Settle((int)size, s.WeekOfYear, 0, false).WorkshopCost,
    };

    private static long Premium(long size, string choice) => choice == "insured" ? (long)Math.Round(size * StockPremium) : 0;
    private static long Incoming(long outgoing) => (long)Math.Round(outgoing * ClearingIncoming);
    private static bool Drought(SimState s) => s.Year % 7 == 0;
    private static bool Interrupted(SimState s) => s.Year % 11 == 0;

    public void Start(SimState s, string kind, long size, string choice)
    {
        if (Blocker(s, kind, size, choice) is { } reason) throw new InvalidOperationException(reason);
        if (!Seeded) { Fate = new(s.Random.State ^ 0x0a7e_51c3UL); Seeded = true; }   // never draws from s.Random
        var k = For(s)!;
        switch (kind)
        {
            case "voyage" or "fleet" or "silver" or "advance" or "vat" or "boats" or "rice" or "viagem" or "boleta" or "azalai" or "recua":
                s.Treasury -= size;
                break;
            case "stock":
                s.Treasury -= size + Premium(size, choice);
                break;
            case "clearing":
                var q = AmsterdamClearing.Quote(s.Treasury, size, Incoming(size), choice == "bank");
                Book(s, q.EndCash - s.Treasury, kind);
                NextWeek = s.Week + Cooldown;
                return;
            case "silk":
                s.Treasury -= IsfahanSilk.Source((int)size, Drought(s), Interrupted(s)).Total;
                break;
            case "weaving":
                var c = SuratContract.Settle((int)size, s.WeekOfYear, 0, false);
                s.Treasury += c.Advance - c.WorkshopCost;
                Active = new() { Kind = kind, Choice = choice, Size = size, Started = s.Week, Due = s.Week + 1 + c.Wait + 4 };
                s.Notify($"{s.Defs.City.Name} · {k.Title}: {c.Advance} akçe avans alındı.");
                return;
        }
        Active = new() { Kind = kind, Choice = choice, Size = size, Started = s.Week, Due = s.Week + (choice == "brazil" ? SugarWeeks : k.Weeks) };
        s.Notify($"{s.Defs.City.Name} · {k.Title} başladı ({size}).");
    }

    public void Step(SimState s)
    {
        if (Active is not { } v || s.Week < v.Due) return;
        Active = null;
        NextWeek = s.Week + Cooldown;
        switch (v.Kind)
        {
            case "voyage":
                var lost = Fate.NextDouble() < VoyageLossChance;
                var sale = (long)Math.Round(v.Size * (lost ? VoyageSalvage : VoyageReturn));
                var r = VeniceVoyage.Settle(v.Size, sale, v.Choice == "partnership");
                Book(s, v.Size + r.OperatorNet, v.Kind, v.Size);
                break;
            case "stock":
                var wrecked = Fate.NextDouble() < StockLossChance;
                var home = !wrecked ? StockReturn : v.Choice == "insured" ? StockCover : StockSalvage;
                Book(s, (long)Math.Round(v.Size * home), v.Kind, v.Size + Premium(v.Size, v.Choice));
                break;
            case "fleet":
                var pepper = v.Choice == "india";
                var sunk = Fate.NextDouble() < (pepper ? PepperLossChance : SugarLossChance);
                Book(s, (long)Math.Round(v.Size * (sunk ? FleetSalvage : pepper ? PepperReturn : SugarReturn)), v.Kind, v.Size);
                break;
            case "advance":
                var tax = v.Choice == "farm";
                var called = Fate.NextDouble() < (tax ? FarmLossChance : OfficeLossChance);
                Book(s, (long)Math.Round(v.Size * (called ? AdvanceKept : tax ? FarmReturn : OfficeReturn)), v.Kind, v.Size);
                break;
            case "vat":
                var best = v.Choice == "bayana";
                var washed = Fate.NextDouble() < (best ? BayanaLossChance : KoilLossChance);
                Book(s, (long)Math.Round(v.Size * (washed ? VatSalvage : best ? BayanaReturn : KoilReturn)), v.Kind, v.Size);
                break;
            case "boats":
                var fragile = v.Choice == "porcelain";
                var stranded = Fate.NextDouble() < (fragile ? PorcelainLossChance : SilkLossChance);
                Book(s, (long)Math.Round(v.Size * (stranded ? BoatSalvage : fragile ? PorcelainReturn : SilkReturn)), v.Kind, v.Size);
                break;
            case "rice":
                var far = v.Choice == "kaga";
                var short_ = Fate.NextDouble() < (far ? KagaLossChance : HigoLossChance);
                Book(s, (long)Math.Round(v.Size * (short_ ? RiceSalvage : far ? KagaReturn : HigoReturn)), v.Kind, v.Size);
                break;
            case "azalai":
                var river = v.Choice == "djenne";
                var broken = Fate.NextDouble() < (river ? DjenneLossChance : GateLossChance);
                Book(s, (long)Math.Round(v.Size * (broken ? SlabSalvage : river ? DjenneReturn : GateReturn)), v.Kind, v.Size);
                break;
            case "recua":
                var mines = v.Choice == "zacatecas";
                var barren = Fate.NextDouble() < (mines ? MinesLossChance : FairLossChance);
                Book(s, (long)Math.Round(v.Size * (barren ? MuleSalvage : mines ? MinesReturn : FairReturn)), v.Kind, v.Size);
                break;
            case "boleta":
                var across = v.Choice == "acapulco";
                var gone = Fate.NextDouble() < (across ? AcapulcoLossChance : TernateLossChance);
                Book(s, (long)Math.Round(v.Size * (gone ? GalleonSalvage : across ? AcapulcoReturn : TernateReturn)), v.Kind, v.Size);
                break;
            case "viagem":
                var great = v.Choice == "macau";
                var taken = Fate.NextDouble() < (great ? MacauLossChance : SundaLossChance);
                Book(s, (long)Math.Round(v.Size * (taken ? HullSalvage : great ? MacauReturn : SundaReturn)), v.Kind, v.Size);
                break;
            case "silver":
                var galleons = v.Choice == "tierra_firme";
                var fate = Fate.NextDouble();
                var loss = galleons ? PortobeloLossChance : VeracruzLossChance;
                Book(s, (long)Math.Round(v.Size * (fate < loss ? FleetSalvage : fate < loss + SeizureChance ? SeizurePaid : galleons ? PortobeloReturn : VeracruzReturn)), v.Kind, v.Size);
                break;
            case "silk":
                var cost = IsfahanSilk.Source((int)v.Size, Drought(s), Interrupted(s));
                Book(s, cost.Delivered * SilkSale, v.Kind, cost.Total);
                break;
            case "weaving":
                var cancelled = Fate.NextDouble() < WeavingCancelChance;
                var c = SuratContract.Settle((int)v.Size, (v.Started) % 52, 0, cancelled);
                Book(s, c.FinalPayment - c.Refund - c.FinanceCost - c.Freight, v.Kind, c.WorkshopCost - c.Advance);
                break;
        }
    }

    // `paid` is what the city already put in at the start, so Net shows the whole venture.
    private void Book(SimState s, long amount, string kind, long paid = 0)
    {
        s.Treasury += amount;
        Done++;
        Net += amount - paid;
        s.Notify($"{s.Defs.City.Name} · {Kinds.First(k => k.Id == kind).Title} kapandı: {amount - paid:+#;-#;0} akçe.");
    }
}
