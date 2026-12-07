namespace Sim.Politics;

public sealed class RuleDef
{
    public string Id { get; set; } = "";
    public string Jurisdiction { get; set; } = "ottoman";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string[] Goods { get; set; } = [];
    public string[] AppliesToMillets { get; set; } = [];
    public Dictionary<string, EnforcementDef> Enforcement { get; set; } = [];
    public Dictionary<string, double> AnnualQuota { get; set; } = [];
    public Dictionary<string, double> FixedPrices { get; set; } = [];
    public double MinimumInterest { get; set; } = .1;
    public double MaximumInterest { get; set; } = .15;
}

public sealed class EnforcementDef
{
    public double SmugglingShare { get; set; }
    public double BribeIncomePct { get; set; }
    public double InspectionRiskWeekly { get; set; }
    public long EnforcementCostWeekly { get; set; }
    public double MigrationMultiplier { get; set; } = 1;
    public double Compliance { get; set; } = 1;
    public Dictionary<string, double> Zumre { get; set; } = [];
}
