namespace Sim.Core;

public sealed class Building
{
    public string Id { get; set; } = "";
    public string DefId { get; set; } = "";
    public string MethodId { get; set; } = "";
    public string OwnerId { get; set; } = "";
    public string SlotId { get; set; } = "";
    public int Level { get; set; } = 1;
    public int ConstructionWeeks { get; set; }
    public int TaxExemptUntil { get; set; }
    public bool JointTextile { get; set; }
    public bool PrivatePermit { get; set; }
    public int? AlternativeGrainWeek { get; set; }
    public double Wage { get; set; } = 24;
    public double Occupancy { get; set; }
    public double Profit { get; set; }
    public double Revenue { get; set; }
    public double LegalRevenue { get; set; }
    public double Costs { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public Dictionary<string, double> ReceiptsByGood { get; set; } = [];
    public double UnpaidWages { get; set; }
    public long Cash { get; set; } = 10000;
    public double MoneyRemainder { get; set; }
    public Dictionary<string, double> Inputs { get; set; } = [];
    public Dictionary<string, double> Materials { get; set; } = [];
    public Dictionary<string, double> Outputs { get; set; } = [];
    public Dictionary<string, double> Employment { get; set; } = [];
}

public sealed class Owner
{
    public double MoneyRemainder { get; set; }
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Type { get; set; } = "merchant";
    public string Millet { get; set; } = "muslim";
    public long Cash { get; set; }
}

public sealed class MarketGood
{
    public double Price { get; set; }
    public double FreePrice { get; set; }
    public double Buy { get; set; }
    public double Sell { get; set; }
    public double PreviousBuy { get; set; }
    public double PreviousSell { get; set; }
    public double Fulfillment { get; set; } = 1;
    public double BlackMarket { get; set; }
    public double LegalSold { get; set; }
    public double SoldFraction => Sell <= 0 ? 0 : (LegalSold + BlackMarket) / Sell;
    public double RevenuePerOfferedUnit => Sell <= 0 ? 0 : (LegalSold * Price + BlackMarket * FreePrice) / Sell;
    public List<double> History { get; set; } = [];
}

public sealed class Warehouse
{
    public int? GrainUpgradeWeek { get; set; }
    public string Id { get; set; } = "";
    public string OwnerId { get; set; } = "";
    public string? BuildingId { get; set; }
    public double Capacity { get; set; }
    public Dictionary<string, double> Stock { get; set; } = [];
    public Dictionary<string, double> SellOrders { get; set; } = [];
    public Dictionary<string, double> BuyOrders { get; set; } = [];
    public Dictionary<string, double> PostedSells { get; set; } = [];
    public Dictionary<string, double> PostedBuys { get; set; } = [];
    public List<StoredLot> ProducerLots { get; set; } = [];
}

public sealed class TradeRoute
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string OwnerId { get; set; } = "";
    public string Millet { get; set; } = "muslim";
    public bool Sea { get; set; } = true;
    public double Capacity { get; set; } = 20;
    public double Freight { get; set; } = .05;
    public double CorsairRisk { get; set; } = .05;
    public double CapacityMultiplier { get; set; } = 1;
    public bool Indirect { get; set; }
    public int OpensYear { get; set; } = 1600;
    public int? ClosedFrom { get; set; }
    public int? ClosedThrough { get; set; }
    public int DelayWeeks { get; set; }
    public double Markup { get; set; }
    public string[] Intermediaries { get; set; } = [];
    public string[] ExportGoods { get; set; } = [];
    public string[] ImportGoods { get; set; } = [];
    public Dictionary<string, double> Prices { get; set; } = [];
    public Dictionary<string, double> CurrentPrices { get; set; } = [];
    public Dictionary<string, double> LastVolumes { get; set; } = [];
    public Dictionary<string, double> SmuggledVolumes { get; set; } = [];
    public Dictionary<string, double> SettledVolumes { get; set; } = [];
    public Dictionary<string, double> ImportOffers { get; set; } = [];
    public Dictionary<string, double> ImportCosts { get; set; } = [];
}

public sealed class Ship
{
    public string Id { get; set; } = "";
    public string OwnerId { get; set; } = "";
    public string RouteId { get; set; } = "";
    public double Capacity { get; set; } = 1;
}

public sealed class Estate
{
    public string Id { get; set; } = "";
    public double Power { get; set; }
    public double Satisfaction { get; set; } = 60;
    public double EventOpinion { get; set; }
}

public sealed class Modifier
{
    public string Id { get; set; } = "";
    public string Target { get; set; } = "";
    public double Multiplier { get; set; } = 1;
    public int ExpiresWeek { get; set; }
}

public sealed class Investment
{
    public string Id { get; set; } = "";
    public string OwnerId { get; set; } = "";
    public string BuildingId { get; set; } = "";
    public string SlotId { get; set; } = "";
    public double ExpectedProfit { get; set; }
    public long Cost { get; set; }
}

public sealed class TaxFarm
{
    public double Grievance { get; set; }
    public int AuditUntil { get; set; }
    public int Findings { get; set; }
    public int StartWeek { get; set; }
    public long Advance { get; set; }
    public double Collected { get; set; }
    public string Tax { get; set; } = "";
    public string OwnerId { get; set; } = "";
    public int ExpiresWeek { get; set; }
}

public sealed record BreadReport(double Requested = 0, double Delivered = 0);

public sealed class Policies
{
    public double CustomsRate { get; set; } = .05;
    public double TitheRate { get; set; } = .1;
    public double GuildRate { get; set; } = .02;
    public long CizyePerAdultMale { get; set; } = 12;
    // ECO-34 hamaliye, akçe per legal unit through the port; old saves keep 0.
    public const double DefaultPorterage = 1;
    public double Porterage { get; set; }
    public long AnnualRemittance { get; set; } = 500;
    public Dictionary<string, double> PriceCaps { get; set; } = [];
    public HashSet<string> ExportBans { get; set; } = [];
    public bool IstanbulWheatQuotaOnly { get; set; }
    public string BreadPriority { get; set; } = "equal";
    public HashSet<string> BannedGoods { get; set; } = [];
    public bool SubsidizeProcurement { get; set; }
}

public sealed class Features
{
    public bool Storage { get; set; } = true;
    public bool Trade { get; set; } = true;
    public bool Politics { get; set; } = true;
    public bool Events { get; set; } = true;
    public bool Investment { get; set; } = true;
    public static Features CoreEconomy() => new() { Storage = false, Trade = false, Politics = false, Events = false, Investment = false };
}

public sealed class Cargo
{
    public string TransitRoute { get; set; } = "";
    public bool Documented { get; set; }
    public string Payee { get; set; } = "";
    public long DiscountAdvance { get; set; }
    public int ClothDeadline { get; set; }
    public double ClothQuantity { get; set; }
    public string RouteId { get; set; } = "";
    public string GoodId { get; set; } = "";
    public string OwnerId { get; set; } = "";
    public double Quantity { get; set; }
    public int ArrivalWeek { get; set; }
    public bool Export { get; set; }
    public double Payment { get; set; }
    public bool Landed { get; set; }
}

public sealed class StoredLot
{
    public string GoodId { get; set; } = "";
    public string BuildingId { get; set; } = "";
    public string OwnerId { get; set; } = "";
    public double Quantity { get; set; }
}
