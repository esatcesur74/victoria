using Sim.Core;
namespace Sim.Economy;

public static class PopulationUpdate
{
    public static void ApplyWealth(Pop pop, double net)
    {
        pop.WealthNet += net / Math.Max(1, pop.Size);
        if (++pop.WealthWeeks < 4) return;
        pop.Wealth = Math.Clamp(pop.Wealth + Math.Sign(pop.WealthNet), 1, 99);
        pop.WealthNet = 0;
        pop.WealthWeeks = 0;
    }
}
