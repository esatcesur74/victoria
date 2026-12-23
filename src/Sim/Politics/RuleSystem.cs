using Sim.Core;
namespace Sim.Politics;

public sealed class RuleSystem : ISimSystem
{
    public static EnforcementDef Settings(SimState s, string rule)
        => s.Defs.Rules.TryGetValue(rule,out var def) ? def.Enforcement[s.Enforcement.GetValueOrDefault(rule,"normal")] : new();

    public void Step(SimState s)
    {
        if(!s.Features.Politics) return;
        FiscalObligations.Repay(s);
        foreach(var (id,rule) in s.Defs.Rules)
        {
            var e=Settings(s,id);
            s.InspectionRisk=Math.Clamp(s.InspectionRisk+e.InspectionRiskWeekly,0,1);
            FiscalObligations.Pay(s, "enforcement:" + id, e.EnforcementCostWeekly);
        }
        // Accumulated inspection risk is sampled at the annual audit. Sampling
        // the entire accumulated hazard every month would multiply the risk.
        if((s.Week+1)%52==0 && s.Random.NextDouble()<s.InspectionRisk)
        {
            // Provisional bounded penalties allow recovery after settled findings.
            var baseLoss = s.Enforcement.GetValueOrDefault("memnu_meta") == "lax" ? 4.875 : 5;
            s.Reputation=Math.Clamp(s.Reputation-baseLoss,0,100);
            s.InspectionFindings++;
            s.Reputation = Math.Max(0, s.Reputation - Math.Min(2, s.InspectionFindings - 1));
            s.InspectionRestitution += 1000 * Math.Min(3, s.InspectionFindings) + s.LastTaxableRevenue * .025;
            s.InspectionProbationUntil = s.Week + 26;
            s.InspectionRisk*=.25;
            s.Favors.Expose(s);
            s.Interests.Review(s);
            s.Bribes.Expose(s);
            s.Offices.Inspect(s);
            s.Tenders.Inspect(s);
            s.Flags.Add("inspection_report");s.Notify("Müfettiş raporu: gevşek uygulamalar itibarınızı düşürdü.");
        }
        if(s.Enforcement.GetValueOrDefault("lonca_izni")=="strict") s.Flags.Add("guild_protection");
        else s.Flags.Remove("guild_protection");
    }

    public static void CloseProvisioningYear(SimState s)
    {
        if(!s.Defs.Rules.TryGetValue("istanbul_iase",out var rule))return;
        // INT-17: the capital itself, or a start with no route to it, owes no shipping quota.
        if(s.Routes.All(r=>r.Id!="istanbul")){s.LastProvisioningRatio=1;s.Provisioning.Clear();return;}
        var compliance=Settings(s,"istanbul_iase").Compliance;
        s.Works.MakeUpProvisions(s, rule.AnnualQuota, compliance);
        s.LastProvisioningRatio=rule.AnnualQuota.Count==0?1:rule.AnnualQuota.Min(q=>s.Provisioning.GetValueOrDefault(q.Key)/Math.Max(1e-9,q.Value*compliance));
        var met=rule.AnnualQuota.All(q=>s.Provisioning.GetValueOrDefault(q.Key)+1e-6>=q.Value*compliance);
        if (met) FiscalObligations.Recover(s, 4);
        else s.Reputation = Math.Max(0, s.Reputation - 8);
        s.Notify(met?"İstanbul iaşe kotası tamamlandı.":"İstanbul iaşe kotası eksik: itibar −8.");
        if(met && s.Year is >=1645 and <=1669)s.Flags.Add("crete_quota_met");
        s.Provisioning.Clear();
    }
}
