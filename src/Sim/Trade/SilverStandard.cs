using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public sealed record SilverStandard(int Fineness, int Supply)
{
    // Index 100 represents the contract's reference coin and usual supply.
    public double Premium()
    {
        if (Fineness is < 1 or > 100 || Supply is < 0 or > 100)
            throw new InvalidOperationException();
        return Math.Min(2, (100 + (100 - Supply) * .25) / Fineness);
    }
}

public sealed partial class CityNetwork
{
    public Dictionary<string, SilverStandard> ImportStandards { get; set; } = [];
}
