using System.Text.Json;
using System.Text.Json.Serialization;
using Sim.Data;

namespace Sim.Core;

public sealed class SimState
{
    [JsonIgnore] public Definitions Defs { get; set; } = null!;
    public string DefinitionFingerprint { get; set; } = "";
    public string CityId { get; set; } = "";
    public int StartYear { get; set; } = 1600;
    public int EndYear { get; set; } = 1700;
    public int Week { get; set; }
    [JsonIgnore] public int Year => StartYear + Week / 52;
    [JsonIgnore] public int WeekOfYear => Week % 52;
    [JsonIgnore] public string Season => new[] { "winter", "spring", "summer", "autumn" }[WeekOfYear / 13];
    [JsonIgnore] public string DateLabel => $"{Year} · {WeekOfYear + 1}. hafta";
    [JsonIgnore] public int Population => Pops.Sum(p => p.Size);
    public long Treasury { get; set; }
    public long TreasuryDelta { get; set; }
    public double TreasuryRemainder { get; set; }
    public double CurrencyValue { get; set; } = 1;
    public long Debt { get; set; }
    public Politics.TermCredit? Credit { get; set; }
    // ECO-35: signed-bill counter and the read-only fiscal outbox for the political layer.
    public int CreditSequence { get; set; }
    public List<Politics.FiscalRecord> FiscalRecords { get; set; } = [];
    public Politics.CreditHistory CreditHistory { get; set; } = new();
    public Politics.Stewardship Steward { get; set; } = new();
    public Economy.MillingPractice Milling { get; set; } = new();
    public Dictionary<string, int> TextileTraining { get; set; } = [];
    public Politics.RemittancePlan Remittance { get; set; } = new();
    [JsonIgnore] public long TotalDebt => checked(Debt + (Credit?.LenderClaim ?? 0) + (Credit?.GuarantorClaim ?? 0)
        + DeferredRemittance + Remittance.Balance);
    public double WeeklyInterest { get; set; } = .001;
    public int MissedRemittances { get; set; }
    public double TaxableRevenueYear { get; set; }
    public double LastTaxableRevenue { get; set; }
    public double PublicPayrollArrears { get; set; }
    public Dictionary<string, double> ObligationArrears { get; set; } = [];
    [JsonIgnore] public double PublicArrears => PublicPayrollArrears + ObligationArrears.Values.Sum();
    public Dictionary<string, double> PayrollArrearsByJob { get; set; } = [];
    public int InspectionFindings { get; set; }
    public double InspectionRestitution { get; set; }
    public int InspectionProbationUntil { get; set; }
    public int DisasterReliefUntil { get; set; }
    public double RemittanceRelief { get; set; }
    public bool PostponeRemittance { get; set; }
    public long DeferredRemittance { get; set; }
    public int RebuildingUntil { get; set; }
    public double RebuildingWeeklyCost { get; set; }
    public bool GameOver { get; set; }
    public string EndReason { get; set; } = "";
    public bool Paused { get; set; } = true;
    public SimRandom Random { get; set; } = new(1);
    public Features Features { get; set; } = new();
    public Policies Policies { get; set; } = new();
    public List<Pop> Pops { get; set; } = [];
    public List<Building> Buildings { get; set; } = [];
    public List<Owner> Owners { get; set; } = [];
    public List<Warehouse> Warehouses { get; set; } = [];
    public List<TradeRoute> Routes { get; set; } = [];
    public List<Ship> Ships { get; set; } = [];
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public BalanceLedger? Accounts { get; set; }
    public Economy.CashBook CashBook { get; set; } = new();
    public Politics.CityCompact Compact { get; set; } = new();
    public Politics.ProvincialCouncil Council { get; set; } = new();
    public Trade.RegionalFairs Fairs { get; set; } = new();
    public Trade.CityNetwork Network { get; set; } = new();
    public Dictionary<string, Economy.CityEconomy> Cities { get; set; } = [];
    public Dictionary<string, MarketGood> Market { get; set; } = [];
    public Dictionary<string, Estate> Estates { get; set; } = [];
    // INT-17/26: the city's guild estate; a neutral stand-in where the city has none.
    [System.Text.Json.Serialization.JsonIgnore]
    public Estate Guild => Estates.TryGetValue(Defs?.City.Guild ?? "loncalar", out var g) ? g
        : Estates.TryGetValue("loncalar", out var l) ? l : new() { Id = "loncalar", Satisfaction = 50 };
    public List<Modifier> Modifiers { get; set; } = [];
    public List<Investment> Applications { get; set; } = [];
    public List<TaxFarm> TaxFarms { get; set; } = [];
    public Politics.RevenueBook Revenue { get; set; } = new();
    public HashSet<string> Flags { get; set; } = [];
    public Dictionary<string, int> EventLastWeek { get; set; } = [];
    public string? PendingEvent { get; set; }
    public int? PendingEventVariant { get; set; }
    public string EventMode { get; set; } = "historical";
    public int HistoricalShiftYears { get; set; } = 5;
    public Dictionary<string, Events.EventSchedule> EventSchedules { get; set; } = [];
    public List<string> Notifications { get; set; } = [];
    public List<CommandRecord> CommandLog { get; set; } = [];
    public List<WeeklyRecord> History { get; set; } = [];
    public Dictionary<string, double> TaxIncome { get; set; } = [];
    public long WeekOpeningTreasury { get; set; }
    public Dictionary<string,string> Enforcement { get; set; } = [];
    public double InspectionRisk { get; set; }
    public Integration.NameBook Names { get; set; } = new();
    public double Reputation
    {
        get => reputation;
        set { Names?.Write(Week, value - reputation); reputation = value; }
    }
    private double reputation = 60;
    public string Mode { get; set; } = "normal";
    public int LastReviewWeek { get; set; }
    public bool FreePlay { get; set; }
    public bool PeriodFinished { get; set; }
    public Dictionary<string,double> Provisioning { get; set; } = [];
    public double LastProvisioningRatio { get; set; }
    public double IstanbulWheatStock { get; set; }
    public double IstanbulWheatShortfall { get; set; }
    public Trade.GrainPetition Petition { get; set; } = new();
    public Trade.BillBook Bills { get; set; } = new();
    public Trade.PortCharter Charter { get; set; } = new();
    public Trade.ClothOrder Cloth { get; set; } = new();
    public Trade.LagoonMarket Lagoon { get; set; } = new();
    public Trade.AmsterdamMarket Amsterdam { get; set; } = new();
    // Empty for older saves, which keep the fixed Amsterdam bid.
    public Politics.AmsterdamCouncil Dutch { get; set; } = new();
    public Politics.Diplomacy Diplomacy { get; set; } = new();
    // Empty for older saves: Venice makes no requests there.
    public Politics.VeniceSenate Venice { get; set; } = new();
    // Disabled for older saves.
    public Politics.EventChains Chains { get; set; } = new();
    // Disabled for older saves and for cities without a tree.
    public Politics.FocusTree Focus { get; set; } = new();
    // Disabled for older saves.
    public Politics.Agents Agents { get; set; } = new();
    // Disabled for older saves and outside Izmir.
    public Politics.RivalPort Sakiz { get; set; } = new();
    // Disabled for older saves.
    public Politics.Pledge Pledge { get; set; } = new();
    public Politics.FiscalReactions Fiscal { get; set; } = new();
    public Politics.WorkforceReactions Labour { get; set; } = new();
    public Politics.WarYears War { get; set; } = new();
    public Politics.Governor Governor { get; set; } = new();
    public Politics.Household Household { get; set; } = new();
    public Politics.Bribery Bribes { get; set; } = new();
    public Politics.Plot Plots { get; set; } = new();
    public Politics.Meddling Meddling { get; set; } = new();
    public Politics.Communities Communities { get; set; } = new();
    public Politics.Accession Accession { get; set; } = new();
    public Politics.Autonomy Autonomy { get; set; } = new();
    public Politics.Embargo Embargo { get; set; } = new();
    public Politics.WarFinance WarFinance { get; set; } = new();
    public Politics.Rumours Rumours { get; set; } = new();
    public Politics.Offices Offices { get; set; } = new();
    public Politics.Interests Interests { get; set; } = new();
    public Politics.Dynasty Dynasty { get; set; } = new();
    public Politics.SecretSociety Society { get; set; } = new();
    public Politics.LawCourts Law { get; set; } = new();
    public Politics.Endowments Schools { get; set; } = new();
    public Politics.CityLeague League { get; set; } = new();
    public Politics.ForeignQuarters Quarters { get; set; } = new();
    public Politics.CounterIntel Intel { get; set; } = new();
    public Politics.Asylum Asylum { get; set; } = new();
    public Politics.Vacuum Vacuum { get; set; } = new();
    public Politics.Constitution Charters { get; set; } = new();
    public Integration.SocialMobility Mobility { get; set; } = new();
    public Integration.CityVentures Ventures { get; set; } = new();
    public Integration.BankPanic Panic { get; set; } = new();
    public Integration.WarDebt WarDebt { get; set; } = new();
    public Integration.PublicTender Tenders { get; set; } = new();
    // Off for older saves and until the construction start is chosen.
    public Economy.CityWorks Works { get; set; } = new();
    // Opens with the construction start.
    public Trade.ForeignMarkets Abroad { get; set; } = new();
    public Politics.Echo Echo { get; set; } = new();
    public Integration.Divan Divan { get; set; } = new();
    public Integration.Dangers Dangers { get; set; } = new();
    public Integration.Coffers Coffers { get; set; } = new();
    public Integration.Ground Ground { get; set; } = new();
    public Integration.Dues Dues { get; set; } = new();
    public Integration.Straits Straits { get; set; } = new();
    public Integration.EstateLoans Loans { get; set; } = new();
    public Integration.Ministries Ministries { get; set; } = new();
    public Integration.Ages Ages { get; set; } = new();
    public Integration.Masteries Masters { get; set; } = new();
    public Integration.Terms Terms { get; set; } = new();
    public Integration.Aftermath Aftermath { get; set; } = new();
    public Integration.GrowingPains Pains { get; set; } = new();
    public Integration.Outskirts Outskirts { get; set; } = new();
    public Integration.Docket Docket { get; set; } = new();
    public Integration.CityCare Care { get; set; } = new();
    public Integration.Standing Standing { get; set; } = new();
    public Integration.CrownShops Shops { get; set; } = new();
    public Integration.Cases Cases { get; set; } = new();
    // Off for older saves, other cities and the balance bots.
    public Integration.MerchantHouses Houses { get; set; } = new();
    public Integration.PortPower PortPower { get; set; } = new();
    public Politics.ForeignCourts Courts { get; set; } = new();
    public Politics.PrivilegeCrisis Crisis { get; set; } = new();
    public Politics.Petitions Petitions { get; set; } = new();
    public Politics.Favoritism Favors { get; set; } = new();
    public int NextRelocationWeek { get; set; }
    public Politics.DistrictRelief Relief { get; set; } = new();
    public BreadReport PortBread { get; set; } = new();
    public BreadReport InlandBread { get; set; } = new();
    public List<Cargo> Cargoes { get; set; } = [];
    public Dictionary<string,long> ReservedCash { get; set; } = [];
    public double TotalTradeVolume { get; set; }
    public HashSet<string> ActiveGoals { get; set; } = [];
    public HashSet<string> CompletedGoals { get; set; } = [];
    public int GoalScore { get; set; }
    public ScoreCard? FinalScore { get; set; }
    public bool Dismissed { get; set; }
    public string? ReviewCheckpointJson { get; set; }
    public int? PlagueRecoveryUntil { get; set; }
    public bool PlagueYearSupplied { get; set; } = true;
    public List<AnnualRecord> AnnualHistory { get; set; } = [];

    public static SimState Create(Definitions defs, ulong seed = 1, Features? features = null)
    {
        var city = JsonSerializer.Deserialize<CityDef>(JsonSerializer.Serialize(defs.City, Definitions.Json), Definitions.Json)!;
        var s = new SimState
        {
            Defs = defs, DefinitionFingerprint = defs.Fingerprint, CityId = city.Id,
            StartYear = city.StartYear, EndYear = city.EndYear, Treasury = city.Treasury,
            Pops = city.Pops, Buildings = city.Buildings, Owners = city.Owners,
            Warehouses = city.Warehouses, Routes = city.Routes, Ships = city.Ships,
            Policies = new() { AnnualRemittance = city.AnnualRemittance, Porterage = Policies.DefaultPorterage },
            Random = new(seed), Features = features ?? new()
        };
        foreach (var g in defs.Goods.Values) s.Market[g.Id] = new() { Price = g.BasePrice, FreePrice = g.BasePrice };
        foreach (var e in defs.Estates.Keys) s.Estates[e] = new() { Id = e };
        if (s.Features.Politics) foreach (var e in s.Estates.Values) e.Satisfaction += Politics.EstateBalance.Mood(s, e.Id);
        foreach (var rule in defs.Rules.Keys) s.Enforcement[rule] = "normal";
        foreach (var route in s.Routes) route.CurrentPrices = new(route.Prices);
        foreach (var b in s.Buildings)
            if (b.MethodId.Length == 0) b.MethodId = defs.Buildings[b.DefId].ProductionMethods.FirstOrDefault() ?? "";
        if (s.CityId == "izmir_1600")
            foreach (var pop in s.Pops) pop.EnsureResidence();
        Economy.CityEconomy.EnsureCities(s);
        if (s.Features.Politics && s.Features.Trade) { s.Dutch = Politics.AmsterdamCouncil.Create(); s.Venice = Politics.VeniceSenate.Create(); s.Venice.ArrivalFeed = true; s.Diplomacy.Envoys = true; s.Diplomacy.RepairOffers = true; }
        s.Petitions.Enabled = s.Features.Politics && Politics.Petitions.Covers(s.CityId);
        s.Chains.Enabled = s.Features.Politics && (s.CityId == "izmir_1600" || Politics.CityProfiles.Chains.ContainsKey(s.CityId));
        if (s.Features.Politics) { s.Focus = Politics.FocusTree.Create(s.CityId); s.Agents.Enabled = true; s.Sakiz = Politics.RivalPort.Create(s.CityId); s.Pledge.Enabled = true; s.Steward.Decisions = true; s.Fiscal.Enabled = true; s.Labour.Enabled = true; s.War = Politics.WarYears.Create(s.CityId); s.Governor.Enabled = true; s.Courts = Politics.ForeignCourts.Create(); s.Crisis.Enabled = true; s.Petitions.Escalate = true; }
        Politics.GovernanceSystem.Checkpoint(s);
        return s;
    }

    public SimState Copy()
    {
        var copy = JsonSerializer.Deserialize<SimState>(Json(0, false), Definitions.Json)!;
        copy.Defs = Defs;
        // Neither the records nor the text can change, so the copy shares them.
        copy.CommandLog = [.. CommandLog];
        copy.ReviewCheckpointJson = ReviewCheckpointJson;
        return copy;
    }

    /// The state as text, with only the newest commands. The whole log and the last review
    /// grow for a century and would otherwise make up nearly all of it.
    internal string Json(int commands, bool review)
    {
        var (log, checkpoint) = (CommandLog, ReviewCheckpointJson);
        try
        {
            if (log.Count > commands) CommandLog = log.GetRange(log.Count - commands, commands);
            if (!review) ReviewCheckpointJson = null;
            return JsonSerializer.Serialize(this, Definitions.Json);
        }
        finally { (CommandLog, ReviewCheckpointJson) = (log, checkpoint); }
    }
    public double Multiplier(string target) => Modifiers.Where(m => m.Target == target).Aggregate(Ground.Factor(this, target) * Care.Factor(target) * Aftermath.Factor(target) * Pains.Factor(Week, target) * Outskirts.Factor(target) * Straits.Factor(Week, target) * Loans.Factor(target) * Ministries.Factor(this, target) * Ages.Factor(target) * Masters.Factor(target), (v, m) => v * m.Multiplier);
    public void AddTreasury(double amount)
    {
        TreasuryRemainder += amount;
        var whole = checked((long)Math.Truncate(TreasuryRemainder));
        Treasury = checked(Treasury + whole);
        TreasuryRemainder -= whole;
    }
    public void Notify(string message)
    {
        Notifications.Add(message);
        if (Notifications.Count > 100) Notifications.RemoveAt(0);
    }
}

public sealed record WeeklyRecord(int Week, int Population, long Treasury, double MeanWealth);
public sealed record CommandRecord(int Week, PlayerCommand Command);
public sealed record AnnualRecord(int Year,int Population,long Treasury,double Wealth,double TradeVolume,double Reputation);
public sealed record ScoreCard(int Population,double TotalWealth,double TradeVolume,double Reputation,int GoalPoints,long Total,string Story);
