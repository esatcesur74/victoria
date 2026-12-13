using Sim.Core;

namespace Sim.Economy;

public static class Textiles
{
    public static bool UsesStock(Building b) => b.MethodId is "cotton_spinner_method" or "weaver_method";

    // Spinning and weaving each use one material. Purchases settle after production.
    public static double Consume(SimState s, Building b, double scale)
    {
        var recipe = s.Defs.Methods[b.MethodId];
        var (id, quantity) = recipe.Inputs.Single();
        if (scale <= 0 || s.Policies.BannedGoods.Contains(id) ||
            recipe.Outputs.Keys.Any(g => s.Policies.BannedGoods.Contains(g) || s.Year < s.Defs.Goods[g].AvailableFrom))
            return 0;
        var required = quantity * scale;
        var held = b.Materials.GetValueOrDefault(id);
        var used = Math.Min(held, required);
        b.Materials[id] = held - used;
        var order = Math.Max(0, required - b.Materials[id]);
        b.Inputs[id] = order;
        s.Market[id].Buy += order;
        return used / required;
    }

    public static void Receive(SimState s, Building b)
    {
        foreach (var (id, ordered) in b.Inputs)
        {
            var market = s.Market[id];
            var fill = market.Fulfillment + (market.Buy > 0 ? market.BlackMarket / market.Buy : 0);
            b.Materials[id] = b.Materials.GetValueOrDefault(id) + ordered * fill;
        }
    }
}
