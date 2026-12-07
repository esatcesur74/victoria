using Sim.Core;
using Sim.Economy;
namespace Sim.Politics;

public sealed class TaxSystem : ISimSystem
{
    public void Step(SimState s)
    {
        Trade.TradeSystem.Settle(s);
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
                    var tax = (long)((long)(p.Size * .25) * s.Policies.CizyePerAdultMale * RuleSystem.Settings(s,"cizye").Compliance);
                    p.Tax += tax;
                    s.TaxIncome["cizye"] = s.TaxIncome.GetValueOrDefault("cizye") + tax;
                }
            }
            Procurement(s);
        }
        foreach (var (tax, amount) in s.TaxIncome)
        {
            var farm = s.TaxFarms.FirstOrDefault(f => f.Tax == tax);
            if (farm is null) s.AddTreasury(amount);
            else s.Owners.First(o => o.Id == farm.OwnerId).Cash = checked(s.Owners.First(o => o.Id == farm.OwnerId).Cash + (long)amount);
        }
        if (!s.Features.Politics) return;
        if (s.Debt > 0)
        {
            var interest=Math.Min(Math.Max(0,s.Treasury),(long)Math.Ceiling(s.Debt*s.WeeklyInterest));
            s.AddTreasury(-interest);
            s.Owners.First(o=>o.Type=="vakif").Cash=checked(s.Owners.First(o=>o.Type=="vakif").Cash+interest);
            if(interest==0){s.Flags.Add("interest_arrears");s.Reputation=Math.Max(0,s.Reputation-.1);}
        }
        if ((s.Week + 1) % 52 == 0)
        {
            if (s.Treasury >= s.Policies.AnnualRemittance)
            { s.AddTreasury(-s.Policies.AnnualRemittance); s.MissedRemittances = 0; s.Reputation=Math.Min(100,s.Reputation+2); }
            else
            {
                s.MissedRemittances++;
                s.Flags.Add("remittance_unpaid");
                s.Notify("İrsaliye ödenemedi: İstanbul müfettiş gönderiyor.");
                s.Reputation=Math.Max(0,s.Reputation-15);
            }
            RuleSystem.CloseProvisioningYear(s);
        }
    }

    private static void Procurement(SimState s)
    {
        var soldiers = s.Pops.Where(p => p.Profession == "asker").Sum(p => p.Workers);
        if (soldiers == 0) return;
        foreach (var b in s.Buildings)
        foreach (var (id, output) in b.Outputs.Where(o => o.Key is "wheat" or "flour" or "cloth"))
        {
            var discount = Math.Min(output, soldiers * .01) * s.Market[id].Price * .25;
            if (s.Policies.SubsidizeProcurement) s.AddTreasury(-discount);
            else { SettlementSystem.Transfer(b, -discount); b.Profit -= discount; }
        }
    }
}
