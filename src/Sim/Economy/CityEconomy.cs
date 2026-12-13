using Sim.Core;

namespace Sim.Economy;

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
