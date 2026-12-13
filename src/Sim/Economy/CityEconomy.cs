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
    public string Material { get; set; } = "";
    public string Product { get; set; } = "";
    public double Supply { get; set; }
    public double WorkshopCapacity { get; set; }
    public double InputPerUnit { get; set; } = 1;

    public void Produce(string season)
    {
        foreach (var good in Goods.Values)
        {
            good.Output = good.Used = good.Sold = good.Demand = 0;
        }
        var raw = Goods[Material];
        var finished = Goods[Product];
        var seasonal = season switch { "winter" => .75, "summer" => 1.25, _ => 1 };
        raw.Output = Supply * seasonal;
        raw.Stock += raw.Output;
        finished.Output = Math.Min(WorkshopCapacity, raw.Stock / InputPerUnit);
        raw.Used = finished.Output * InputPerUnit;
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
