using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public sealed record MarketLetter(string Source, string Product, double Price, int Written, int Arrival)
{
    public int Age(int week) => week - Written;
}

public sealed partial class CityNetwork
{
    public Dictionary<string,List<MarketLetter>> Letters { get; set; } = [];

    public MarketLetter? KnownPrice(string id, string good, int week) =>
        Letters.GetValueOrDefault(id)?.Where(x => x.Product == good && x.Arrival <= week)
            .MaxBy(x => x.Written);

    private void SendPrices(SimState s)
    {
        foreach (var id in Rivals.Order(StringComparer.Ordinal))
        {
            if (!s.Cities.TryGetValue(id,out var city)) continue;
            if (!Letters.TryGetValue(id,out var mail)) Letters[id] = mail = [];
            mail.RemoveAll(x => x.Age(s.Week) > 13);
            if (city.SupplyInterrupted(s) || mail.Any(x => x.Written == s.Week)) continue;
            var delay = city.RoadOpen() ? 1 : 3;
            mail.Add(new(s.CityId,city.Material,s.Market[city.Material].Price,s.Week,s.Week + delay));
        }
    }

    public long RivalBudget(string id, CityEconomy city, int week)
    {
        var quote = KnownPrice(id,city.Material,week);
        if (quote == null || quote.Age(week) > 13 || quote.Price > city.Goods[city.Material].Price)
            return 0;
        return LocalPlan.Decide(city).ImportBudget;
    }
}
