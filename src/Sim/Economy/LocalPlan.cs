namespace Sim.Economy;

public sealed record LocalPlan(string Policy, bool Expand, long ImportBudget)
{
    public static LocalPlan Decide(CityEconomy c)
    {
        var reserve = Math.Max(500, c.LastServiceCost * 13) + c.ServiceDebt + c.Arrears + c.AdvanceDue;
        var spare = Math.Max(0, c.Treasury - reserve);
        var policy = c.Support < 55 ? "relief" : spare == 0 ? "levy" : "balanced";
        var raw = c.Goods[c.Material];
        bool import = raw.Stock < c.WorkshopCapacity * c.InputPerUnit;
        bool expand = !import && c.Shortfall > 0 && spare >= c.ExpansionCost() && c.Support >= 55;
        return new(policy, expand, import ? Math.Min(spare, 1500) : 0);
    }
}
