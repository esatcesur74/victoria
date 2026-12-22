using Sim.Core;

namespace Sim.Economy;

public sealed record CityWeek(int Week, double Sales, long Taxes, double Shortage, double Price);

// Regional towns use aggregate households and local accounts, separate from Izmir's detailed market.
public sealed class LocalGood
{
    public double Stock { get; set; }
    public double Price { get; set; }
    public double Output { get; set; }
    public double Used { get; set; }
    public double Demand { get; set; }
    public double Sold { get; set; }
}

public sealed class CityEconomy
{
    public Technique? Innovation { get; set; }
    public int RoadUntil { get; set; }
    public bool RoadComplete { get; set; }
    public bool RoadOpen() => RoadComplete && ServiceDebt == 0;
    public long AdvanceDue { get; set; }
    public long ServiceDebt { get; set; }
    public long LastServiceCost { get; set; }
    public long LastServicePayment { get; set; }

    public void PayServices(SimState s)
    {
        // Service contracts scale with normal demand, even during a bad trading week.
        var baseCost = Residents * NeedPerResident * s.Defs.Goods[Product].BasePrice;
        LastServiceCost = (long)Math.Ceiling(baseCost * .012) + 2 * Expansions + (RoadComplete ? 5 : 0);
        var due = checked(ServiceDebt + LastServiceCost);
        LastServicePayment = Math.Min(due, Math.Max(0, Treasury));
        Treasury -= LastServicePayment;
        var wasCurrent = ServiceDebt == 0;
        ServiceDebt = due - LastServicePayment;
        if (ServiceDebt > 0)
        {
            Support = Math.Max(0, Support - 2);
            if (wasCurrent) s.Notify($"{Name} · Yerel hizmetler için ödeme aksadı.");
        }
        else if (!wasCurrent) s.Notify($"{Name} · Yerel hizmet borcu kapandı.");
    }

    public List<CityWeek> History { get; set; } = [];

    private void RecordWeek(int week)
    {
        History.Add(new(week, Turnover, LastTax, Shortfall, Goods[Product].Price));
        if (History.Count > 13) History.RemoveAt(0);
    }

    public double WinterPremium { get; set; }

    public string SupplyRoute { get; set; } = "";
    public double ImportedShare { get; set; }
    public Sim.Trade.BusinessCycle? Cycle { get; set; }
    public Sim.Trade.FieldRotation? Fields { get; set; }

    public bool SupplyInterrupted(SimState s) => SupplyRoute != "" &&
        !s.Routes.Any(r => r.Id == SupplyRoute && Trade.TradeSystem.IsOpen(s, r));

    public static void EnsureCities(SimState s)
    {
        if (!s.Features.Trade || s.CityId != s.Defs.City.Id) return;
        foreach (var (id, p) in s.Defs.City.RegionalSources)
        {
            if (s.Cities.ContainsKey(id)) continue;
            var city = Create(s, p.Name, p.Residents, p.Treasury, p.Material, p.Product);
            city.Material = p.Material;
            city.Product = p.Product;
            city.Supply = p.Supply;
            city.WorkshopCapacity = p.WorkshopCapacity;
            city.NeedPerResident = p.NeedPerResident;
            city.InputPerUnit = p.InputPerUnit;
            city.SupplyRoute = p.SupplyRoute;
            city.ImportedShare = p.ImportedShare;
            city.WinterPremium = p.WinterPremium;
            city.Goods[p.Material].Stock = p.OpeningStock;
            // INT-18: political estates once per new linked city.
            if (s.Features.Politics) city.Estates = Politics.LocalEstates.ForCity(id);
            s.Cities.Add(id, city);
        }
    }

    public int Expansions { get; set; }
    public int CompletionWeek { get; set; }
    public int ExpansionCost() => 1200 + 600 * Expansions;

    public string? ExpansionBlocker(SimState s)
    {
        if (s.GameOver || !s.Features.Investment) return "Yatırım kapalı.";
        if (CompletionWeek > 0) return $"İnşaat sürüyor · {CompletionWeek - s.Week} hafta";
        if (Expansions >= 3) return "Azami kapasiteye ulaşıldı.";
        if (ServiceDebt > 0) return "Yerel hizmet borcu kapanmalı.";
        if (Support < 55) return "En az 55 yerel destek gerekiyor.";
        return Treasury < ExpansionCost() ? "Yerel hazine yetersiz." : null;
    }

    public void Expand(SimState s)
    {
        if (ExpansionBlocker(s) is string reason) throw new InvalidOperationException(reason);
        Treasury -= ExpansionCost();
        CompletionWeek = s.Week + 13;
        s.Notify($"{Name} üretim yatırımı başladı.");
    }

    public void Step(SimState s, double extraDemand = 0)
    {
        Innovation?.Step(s);
        var interrupted = SupplyInterrupted(s);
        var availability = interrupted ? 1 - ImportedShare : 1;
        if (Fields != null)
            availability = (1 - ImportedShare) * Fields.Harvest(s.Week) + (interrupted ? 0 : ImportedShare);
        Produce(s.Season, availability);
        ClearMarket(s, extraDemand);
        if (s.Features.Politics) Estates?.Step(s, this);
        SettleTaxes();
        if (s.Features.Politics) PayServices(s);
        RecordWeek(s.Week);
        Cycle?.Observe(s.Week, Goods[Product]);
        if (CompletionWeek > 0 && s.Week + 1 >= CompletionWeek)
        {
            Expansions++;
            CompletionWeek = 0;
            Supply *= 1.1;
            WorkshopCapacity *= 1.1;
            s.Notify($"{Name} hammadde tedariki ve üretim kapasitesi %10 arttı.");
        }
    }

    public string Policy { get; set; } = "balanced";
    public int PolicyUntil { get; set; }
    public double TaxRemainder { get; set; }
    public int DissentWeeks { get; set; }
    public int PetitionDeadline { get; set; }
    public int ResistanceUntil { get; set; }
    public int CentralShare { get; set; } = 20;
    public int ShareLockedUntil { get; set; }
    public long AccruedHundredths { get; set; }
    public long AssessedTax { get; set; }
    public long Arrears { get; set; }
    public long LastTax { get; set; }
    public double Support { get; set; } = 60;
    // Null for older saves and generic towns: they keep the uniform support rule.
    public Politics.LocalEstates? Estates { get; set; }

    public void SetPolicy(SimState s, string policy)
    {
        if (s.GameOver || !s.Features.Politics || s.Week < PolicyUntil ||
            policy is not ("relief" or "levy" or "balanced") || Policy == policy)
            throw new InvalidOperationException("Şehir vergisi şu anda değiştirilemiyor.");
        Policy = policy;
        PolicyUntil = s.Week + 13;
        s.Notify($"{Name} vergi kararı 13 hafta boyunca değiştirilemez.");
    }

    public double TurnoverTaxRate() => Policy switch { "relief" => .02, "levy" => .08, _ => .05 };

    public void SettleTaxes()
    {
        var rate = TurnoverTaxRate();
        var amount = Turnover * rate + TaxRemainder;
        LastTax = checked((long)amount);
        TaxRemainder = amount - LastTax;
        Treasury = checked(Treasury + LastTax);
        var shortage = Shortfall / Math.Max(1, Goods[Product].Demand);
        // Cities with local estates take the political part of the target from them.
        var political = Estates?.Target() ?? 75 - rate * 300 + (20 - CentralShare) * .8;
        var target = Math.Clamp(political - 40 * shortage, 0, 100);
        Support += Math.Clamp(target - Support, -1, 1);
    }

    public double NeedPerResident { get; set; }
    public double Shortfall { get; set; }
    public double Turnover { get; set; }

    public void ClearMarket(SimState s, double extraDemand = 0)
    {
        var raw = Goods[Material];
        var finished = Goods[Product];
        raw.Demand = WorkshopCapacity * InputRate;
        var seasonalNeed = s.Season switch { "winter" => 1 + WinterPremium, "summer" => 1 - WinterPremium, _ => 1 };
        finished.Demand = Residents * NeedPerResident * seasonalNeed + extraDemand;
        static double Quote(double basis, LocalGood good, double available, double costFactor = 1)
        {
            // Only a fraction of carryover above one week of demand enters this week's quote.
            // Stocks remain fully available to fill orders during a production shortfall.
            var opening = Math.Max(0, available - good.Output);
            var release = .4 * Math.Max(0, opening - good.Demand);
            var offered = Math.Min(available, Math.Max(good.Demand, good.Output + release));
            var target = Pricing.Target(basis, good.Demand, offered) * costFactor;
            return Pricing.Smooth(good.Price, Math.Clamp(target, .25 * basis, 1.75 * basis));
        }
        var rawBasis = s.Defs.Goods[Material].BasePrice;
        // Long-term stores cushion shortages, but replacing inputs still costs more in lean seasons.
        var replacement = Pricing.Target(rawBasis, raw.Demand, raw.Output);
        var stored = Quote(rawBasis, raw, raw.Stock + raw.Used);
        raw.Price = Pricing.Smooth(raw.Price, .75 * stored + .25 * replacement);
        var factor = .75 + .25 * raw.Price / rawBasis;
        finished.Price = Quote(s.Defs.Goods[Product].BasePrice, finished, finished.Stock, factor);
        finished.Sold = Math.Min(finished.Demand, finished.Stock);
        finished.Stock -= finished.Sold;
        Shortfall = finished.Demand - finished.Sold;
        Turnover = finished.Sold * finished.Price;
        // Surplus beyond local storage is lost, never counted as sales.
        raw.Stock = Math.Min(raw.Stock, raw.Demand * 8);
        finished.Stock = Math.Min(finished.Stock, finished.Demand * 4);
    }

    public string Material { get; set; } = "";
    public string Product { get; set; } = "";
    public double Supply { get; set; }
    public double WorkshopCapacity { get; set; }
    public double InputPerUnit { get; set; } = 1;

    public void TrainEarly(SimState s)
    {
        const long tools = 200, tuition = 100;
        if (s.GameOver || !s.Features.Investment || Innovation is not { Stage: KnowledgeStage.Reported, Trained: false }
            || Treasury < tools + tuition || ServiceDebt > 0)
            throw new InvalidOperationException("Erken eğitim koşulları sağlanmadı.");
        Treasury -= tools + tuition;
        Innovation.Trained = true;
    }

    private double InputRate => InputPerUnit * (Innovation?.Productive == true ? .9 : 1);

    public void Produce(string season, double availability = 1)
    {
        foreach (var good in Goods.Values)
        {
            good.Output = good.Used = good.Sold = good.Demand = 0;
        }
        var raw = Goods[Material];
        var finished = Goods[Product];
        var seasonal = season switch { "winter" => .75, "summer" => 1.25, _ => 1 };
        raw.Output = Supply * seasonal * availability;
        raw.Stock += raw.Output;
        // Producers reduce shifts as finished stocks rise. Preserve a reserve for seasonal peaks.
        var planned = WorkshopCapacity;
        var weeklyNeed = Residents * NeedPerResident;
        if (weeklyNeed > 0 && finished.Stock > weeklyNeed)
            planned = Math.Clamp(weeklyNeed * 1.25 - (finished.Stock - weeklyNeed) * .5, 0, WorkshopCapacity);
        if (Cycle != null) planned *= Cycle.ShiftFactor();
        finished.Output = Math.Min(planned, raw.Stock / InputRate);
        raw.Used = finished.Output * InputRate;
        raw.Stock = Math.Max(0, raw.Stock - raw.Used);
        finished.Stock += finished.Output;
    }

    public string Name { get; set; } = "";
    public int Residents { get; set; }
    public long Treasury { get; set; }
    public Dictionary<string, LocalGood> Goods { get; set; } = [];

    public static CityEconomy Create(SimState s, string name, int residents, long treasury, params string[] goods)
    {
        if (residents <= 0 || treasury < 0) throw new ArgumentOutOfRangeException(nameof(residents));
        var city = new CityEconomy { Name = name, Residents = residents, Treasury = treasury };
        foreach (var id in goods) city.Goods.Add(id, new() { Price = s.Defs.Goods[id].BasePrice });
        return city;
    }
}
