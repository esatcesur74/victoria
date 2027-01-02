using Sim.Core;
using Sim.Economy;
namespace Sim.Politics;

public sealed class TaxSystem : ISimSystem
{
    public void Step(SimState s)
    {
        var book = s.CashBook;
        book.Measure(s, "customs", () => Trade.TradeSystem.Settle(s));
        if (s.Features.Politics)
        {
            foreach (var b in s.Buildings.Where(b => b.TaxExemptUntil <= s.Week))
            {
                var d = s.Defs.Buildings[b.DefId];
                var rate = d.Sector == "agriculture" && !s.Features.Storage ? s.Policies.TitheRate : d.Sector != "agriculture" ? s.Policies.GuildRate : 0;
                var tax = Math.Min(Math.Max(0, b.Cash), b.LegalRevenue * rate);
                SettlementSystem.Transfer(b, -tax);
                var name = d.Sector == "agriculture" ? "tithe" : "guild";
                s.TaxIncome[name] = s.TaxIncome.GetValueOrDefault(name) + tax;
            }
            if ((s.Week + 1) % 52 == 0)
            {
                foreach (var p in s.Pops.Where(p => s.Defs.Millets[p.Millet].PaysCizye && !s.Defs.Professions[p.Profession].TaxExempt))
                {
                    // TODO(spec): age/sex cohorts are not supplied; 25% adult males is provisional.
                    var tax = (long)((long)(p.Size * .25) * s.Policies.CizyePerAdultMale * RuleSystem.Settings(s,"cizye").Compliance * s.Governor.CizyeFactor(s, p.Millet));
                    p.Tax += tax;
                    s.TaxIncome["cizye"] = s.TaxIncome.GetValueOrDefault("cizye") + tax;
                }
            }
            book.Measure(s, "procurement", () => Procurement(s));
        }
        if (s.TaxIncome.TryGetValue("tithe", out var tithe)) s.TaxIncome["tithe"] = s.Shops.TakeTithe(s, tithe * s.Care.Collected);
        book.Measure(s, "taxes", () => s.Revenue.Collect(s));
        if (!s.Features.Politics) return;
        s.TaxableRevenueYear += s.TaxIncome.Values.Sum() - s.TaxIncome.GetValueOrDefault("hamaliye");
        book.Measure(s, "obligations", () => FiscalObligations.Weekly(s));
        book.Measure(s, "remittance", () => s.Remittance.CloseWeek(s));
        if (s.Debt > 0) book.Measure(s, "interest", () => FiscalObligations.PayInterest(s, s.CreditHistory.AccrueInterest(s)));
        if ((s.Week + 1) % 52 == 0)
        {
            book.Measure(s, "obligations:year", () => FiscalObligations.CloseYear(s));
            book.Measure(s, "provisioning", () => RuleSystem.CloseProvisioningYear(s));
        }
        book.Measure(s, "term_credit", () => TermCredit.CloseWeek(s));
        s.Fiscal.Pump(s);
    }

    private static void Procurement(SimState s)
    {
        var soldiers = s.Pops.Where(p => p.Profession == "asker").Sum(p => p.Workers);
        if (soldiers == 0) return;
        foreach (var b in s.Buildings)
        foreach (var (id, output) in b.Outputs.Where(o => o.Key is "wheat" or "flour" or "cloth"))
        {
            var discount = Math.Min(output, soldiers * .01) * s.Market[id].Price * .25;
            if (s.Policies.SubsidizeProcurement) FiscalObligations.Pay(s, "procurement", discount);
            else { SettlementSystem.Transfer(b, -discount); b.Profit -= discount; }
        }
    }
}
