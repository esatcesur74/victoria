using Sim.Core;
namespace Sim.Economy;

public sealed class PriceSystem : ISimSystem
{
    public void Step(SimState s)
    {
        foreach (var (id, m) in s.Market)
        {
            var basis = s.Defs.Goods[id].BasePrice;
            m.FreePrice = Math.Clamp(Pricing.Smooth(m.Price, Pricing.Target(basis, m.Buy, m.Sell)), basis * .25, basis * 1.75);
            m.Price = m.FreePrice;
            m.BlackMarket = 0;
            var legalSell = m.Sell;
            if (s.Policies.PriceCaps.TryGetValue(id, out var cap) && cap < m.FreePrice)
            {
                var compliance=s.Features.Politics?Politics.RuleSystem.Settings(s,"narh_ihtisab").Compliance:1;
                cap=m.FreePrice+(cap-m.FreePrice)*Math.Clamp(compliance,0,1);
                m.Price = cap;
                legalSell *= cap / m.FreePrice;
                // Black market reallocates withheld physical supply, never creates goods.
                m.BlackMarket = Math.Min(Math.Max(0, m.Buy - legalSell) * .3, m.Sell - legalSell);
            }
            m.Fulfillment = m.Buy == 0 ? 1 : Math.Min(1, legalSell / m.Buy);
            m.LegalSold = Math.Min(m.Buy, legalSell);
        }
    }
}

public sealed class SettlementSystem : ISimSystem
{
    public void Step(SimState s)
    {
        foreach (var b in s.Buildings)
        {
            if (Textiles.UsesStock(b)) Textiles.Receive(s, b);
            b.ReceiptsByGood = b.Outputs.ToDictionary(o => o.Key, o => o.Value * s.Market[o.Key].RevenuePerOfferedUnit);
            b.LegalRevenue = b.Outputs.Sum(o => s.Market[o.Key].Sell <= 0 ? 0 : o.Value / s.Market[o.Key].Sell * s.Market[o.Key].LegalSold * s.Market[o.Key].Price);
            b.Revenue = b.Outputs.Sum(o =>
            {
                var m = s.Market[o.Key];
                return o.Value * m.RevenuePerOfferedUnit;
            });
            b.Costs = b.Inputs.Sum(i =>
            {
                var m = s.Market[i.Key];
                return i.Value * (m.Fulfillment * m.Price + (m.Buy <= 0 ? 0 : m.BlackMarket / m.Buy * m.FreePrice));
            });
            b.Profit = b.Revenue - b.Costs;
            Transfer(b, b.Profit);
        }
        ConsumptionSystem.Settle(s);
        WarehouseSystem.Settle(s);
    }

    public static void Transfer(Building b, double amount)
    {
        b.MoneyRemainder += amount;
        var whole = checked((long)Math.Truncate(b.MoneyRemainder));
        b.Cash = checked(b.Cash + whole);
        b.MoneyRemainder -= whole;
    }
}

public sealed class WagesSystem : ISimSystem
{
    public void Step(SimState s)
    {
        var wagePools = new Dictionary<string, double>();
        if (s.Features.Politics && s.PublicPayrollArrears > 0)
        {
            var repayment = Math.Min(s.PublicPayrollArrears, Math.Max(0, s.Treasury));
            foreach (var job in s.PayrollArrearsByJob.Keys.ToArray())
            {
                var paid = repayment * s.PayrollArrearsByJob[job] / s.PublicPayrollArrears;
                wagePools[job] = paid;
                s.PayrollArrearsByJob[job] -= paid;
            }
            s.AddTreasury(-repayment); s.PublicPayrollArrears -= repayment;
        }
        foreach (var b in s.Buildings)
        {
            var labor = b.Employment.Values.Sum();
            var bill = labor * b.Wage / s.CurrencyValue;
            var isPublic = s.Defs.Buildings[b.DefId].PublicWorks;
            if (isPublic) bill *= s.Straits.Pay(s);
            var paid = isPublic ? Math.Min(bill, Math.Max(0, s.Treasury)) : Math.Min(bill, Math.Max(0, b.Cash));
            if (isPublic) s.AddTreasury(-paid); else SettlementSystem.Transfer(b, -paid);
            b.UnpaidWages = bill - paid;
            if (isPublic && s.Features.Politics)
            {
                s.PublicPayrollArrears += b.UnpaidWages;
                foreach (var (job, count) in b.Employment)
                    s.PayrollArrearsByJob[job] = s.PayrollArrearsByJob.GetValueOrDefault(job) + (labor <= 0 ? 0 : b.UnpaidWages * count / labor);
            }
            // A master takes twice what his men take.
            double Part(string job) => s.Works.Enabled && job == "esnaf_ustasi" ? CityWorks.MasterPart : 1;
            var parts = b.Employment.Sum(e => e.Value * Part(e.Key));
            foreach (var (job, count) in b.Employment)
                wagePools[job] = wagePools.GetValueOrDefault(job) + (labor == 0 ? 0 : paid * count * Part(job) / parts);
            b.Profit -= paid;
            if (!isPublic && labor > 0)
            {
                b.Wage = s.Works.Enabled ? s.Works.WageOf(b) : Math.Clamp(b.Wage * (b.Profit > 0 ? 1.02 : .98), 1, 1000);
                // The master of a shop lives on what it earns, not on a wage alone.
                if (s.Works.Enabled && b.Employment.ContainsKey("esnaf_ustasi") && Math.Min(b.Profit, b.Cash) * CityWorks.MasterShare is > 0 and var share)
                {
                    SettlementSystem.Transfer(b, -share);
                    wagePools["esnaf_ustasi"] = wagePools.GetValueOrDefault("esnaf_ustasi") + share;
                }
            }
            var owner = s.Owners.First(o => o.Id == b.OwnerId);
            if (!isPublic && !b.JointTextile && b.Cash > 20000)
            {
                var dividend = (b.Cash - 20000) / 4;
                b.Cash -= dividend;
                owner.Cash = checked(owner.Cash + dividend);
            }
        }
        foreach (var cohort in s.Pops.GroupBy(p => p.Profession))
        {
            var workers = cohort.Sum(p => p.Workers);
            foreach (var p in cohort) p.Income = workers == 0 ? 0 : wagePools.GetValueOrDefault(p.Profession) * p.Workers / workers;
        }
    }
}
