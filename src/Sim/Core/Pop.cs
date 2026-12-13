namespace Sim.Core;

public sealed class Pop
{
    public string District { get; set; } = "";

    public void EnsureResidence()
    {
        // Preserve the original bread catchments for cohorts without an address.
        if (District == "") District = Profession is "hamal" or "balikci" ? "port" : "inland";
        if (District is not ("port" or "inland")) throw new InvalidDataException("Geçersiz mahalle.");
    }

    public string Id { get; set; } = "";
    public string Profession { get; set; } = "";
    public string Millet { get; set; } = "";
    public int Size { get; set; }
    public int Wealth { get; set; } = 18;
    public double WorkerRatio { get; set; } = .4;
    public int Workers => (int)Math.Round(Size * WorkerRatio, MidpointRounding.AwayFromZero);
    public double Income { get; set; }
    public double Expense { get; set; }
    public double Tax { get; set; }
    public double BasicFulfillment { get; set; } = 1;
    public double DailyFulfillment { get; set; } = 1;
    public double Satisfaction { get; set; } = 60;
    public double WealthNet { get; set; }
    public int WealthWeeks { get; set; }
    public int UnhappyWeeks { get; set; }
    public double MigrationRemainder { get; set; }
    public double DemographicRemainder { get; set; }
    public double Births { get; set; }
    public double Deaths { get; set; }
    public string TrainingTarget { get; set; } = "";
    public int TrainingWeeks { get; set; }
    public List<NeedOrder> Basket { get; set; } = [];
}

public sealed record NeedOrder(string Tier, double Requested, Dictionary<string, double> Goods);
