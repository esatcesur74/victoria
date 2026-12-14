using Sim.Core;

namespace Sim.Economy;

public static class Textiles
{
    public const long PartnerCapital = 5000;
    public const int TrainingCost = 1800;
    public const int RequiredWeeks = 13;

    public static string? TrainingBlocker(SimState s, string kind)
    {
        if (s.CityId != "izmir_1600" || !s.Features.Investment || !s.Features.Politics ||
            kind is not ("cotton_spinner" or "weaver") || s.TextileTraining.ContainsKey(kind))
            return "Yeni eğitim açılamıyor.";
        if (!s.Buildings.Any(b => b.DefId == kind && b.ConstructionWeeks == 0))
            return "Önce atölye tamamlanmalı.";
        if (s.Estates["loncalar"].Satisfaction < 50) return "Lonca memnuniyeti en az 50 olmalı.";
        return s.Treasury < TrainingCost ? "Hazine yetersiz." : null;
    }

    public static void Train(SimState s, string kind)
    {
        if (TrainingBlocker(s, kind) is string reason) throw new InvalidOperationException(reason);
        s.Treasury -= TrainingCost;
        s.TextileTraining.Add(kind, 0);
    }

    public static double MaterialFactor(SimState s, string kind) =>
        s.TextileTraining.GetValueOrDefault(kind) >= RequiredWeeks ? .95 : 1;

    public static void ReviewTraining(SimState s)
    {
        if (s.TextileTraining.Count == 0 || s.Estates["loncalar"].Satisfaction < 50) return;
        foreach (var kind in s.TextileTraining.Keys.ToArray())
        {
            if (s.TextileTraining[kind] >= RequiredWeeks) continue;
            if (!s.Buildings.Any(b => b.DefId == kind && b.Occupancy >= .5 && b.UnpaidWages < 1 &&
                b.Outputs.Values.Any(v => v > 0))) continue;
            if (++s.TextileTraining[kind] == RequiredWeeks)
                s.Notify($"{s.Defs.Buildings[kind].Name} eğitimi tamamlandı. Girdi ihtiyacı %5 azaldı.");
        }
    }
    public sealed record Proposal(string Slot, long TreasuryCost, string? Refusal);

    public static Proposal Offer(SimState s, string kind)
    {
        if (kind is not ("cotton_spinner" or "weaver") || s.CityId != "izmir_1600" ||
            !s.Features.Politics || !s.Features.Investment || !s.Features.Storage ||
            !s.Defs.Buildings.TryGetValue(kind, out var def) || def.AvailableFrom > s.Year ||
            !def.OwnerTypes.Contains("merchant"))
            return new("", 0, "Bu yatırım kullanılamıyor.");
        var cost = InvestmentSystem.ConstructionCost(s, def) + PartnerCapital;
        if (s.Buildings.Any(b => b.DefId == kind)) return new("", cost, "Bu atölye zaten mevcut.");
        if (s.Estates["loncalar"].Satisfaction < 40) return new("", cost, "Lonca memnuniyeti en az 40 olmalı.");
        if (!s.Owners.Any(o => o.Id == "merchant" && o.Cash >= PartnerCapital))
            return new("", cost, "Tüccar ortağın sermayesi yetersiz.");
        if (s.Treasury < cost) return new("", cost, "Hazine yetersiz.");
        var slot = s.Defs.Slots.Where(sl => def.SlotTypes.Contains(sl.Type) &&
                !s.Buildings.Any(b => b.SlotId == sl.Id) && !s.Applications.Any(a => a.SlotId == sl.Id))
            .OrderBy(sl => sl.Type == "urban" ? 0 : 1).FirstOrDefault();
        return slot == null ? new("", cost, "Uygun boş arazi yok.") : new(slot.Id, cost, null);
    }

    public static bool UsesStock(Building b) => b.MethodId is "cotton_spinner_method" or "weaver_method"
        or "wool_spinner_method" or "aba_weaver_method" or "silk_workshop_method" or "carpet_weaver_method";

    // Match inputs before taking any stock. Purchases settle after production.
    public static double Consume(SimState s, Building b, double scale)
    {
        var recipe = s.Defs.Methods[b.MethodId];
        if (scale <= 0 || recipe.Inputs.Keys.Any(s.Policies.BannedGoods.Contains) ||
            recipe.Outputs.Keys.Any(g => s.Policies.BannedGoods.Contains(g) || s.Year < s.Defs.Goods[g].AvailableFrom))
            return 0;
        var factor = scale * MaterialFactor(s, b.DefId);
        var fraction = 1d;
        foreach (var (id, quantity) in recipe.Inputs)
            fraction = Math.Min(fraction, b.Materials.GetValueOrDefault(id) / (quantity * factor));

        foreach (var (id, quantity) in recipe.Inputs)
        {
            var required = quantity * factor;
            b.Materials[id] = Math.Max(0, b.Materials.GetValueOrDefault(id) - required * fraction);
            var order = Math.Max(0, required - b.Materials[id]);
            b.Inputs[id] = order;
            s.Market[id].Buy += order;
        }
        return fraction;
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
