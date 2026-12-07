namespace Sim.Economy;

public record Substitute(string Id, double Price, double Availability, double Weight, bool Preferred);

public static class Consumption
{
    public static Dictionary<string, double> Allocate(double quantity, int wealth, IReadOnlyList<Substitute> goods)
    {
        var result = goods.ToDictionary(g => g.Id, _ => 0.0);
        if (quantity <= 0 || goods.Count == 0) return result;
        var eligible = goods.Where(g => g.Availability > 0 && g.Price > 0 && g.Weight > 0).ToArray();
        if (eligible.Length == 0) return result;
        var remaining = quantity;
        var preferred = eligible.FirstOrDefault(g => g.Preferred);
        if (wealth >= 50 && preferred is not null)
        { result[preferred.Id] = quantity * .5; remaining *= .5; }
        var sum = eligible.Sum(g => g.Weight * g.Availability / g.Price);
        foreach (var g in eligible) result[g.Id] += remaining * (g.Weight * g.Availability / g.Price) / sum;
        return result;
    }
}
