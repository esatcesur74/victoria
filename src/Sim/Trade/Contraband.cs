using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

using Sim.Politics;

public sealed partial class CityNetwork
{
    public Dictionary<string,Contraband> Smuggling { get; set; } = [];
}

public sealed class Contraband
{
    public string Broker { get; init; } = "";
    public double Detection { get; init; }
    public double Seized { get; set; }
    public double Dispatched { get; set; }
    public double Fees { get; set; }
    public double Fines { get; set; }

    // Only an opted-in illicit route makes a detection draw. All purchased units cost money.
    public double Clear(SimState s, Owner sender, double quantity, double cost)
    {
        if (quantity <= 0) return 0;
        if (!double.IsFinite(Detection) || Detection is < 0 or > 1 || sender.Id == Broker || cost < 0)
            throw new InvalidOperationException();
        var broker = s.Owners.Single(o => o.Id == Broker);
        bool caught = s.Random.NextDouble() < Detection;
        var fee = .04 * cost;
        var fine = caught ? .2 * cost : 0;
        RevenueBook.Credit(sender,-fee-fine);
        RevenueBook.Credit(broker,fee);
        Fees += fee;
        Fines += fine;
        if (!caught) { Dispatched += quantity; return quantity; }
        Seized += quantity;
        s.AddTreasury(fine);
        return 0;
    }
}
