using Sim.Core;
namespace Sim.Politics;

public sealed class RuleSystem : ISimSystem
{
    public static EnforcementDef Settings(SimState s, string rule)
        => s.Defs.Rules.TryGetValue(rule,out var def) ? def.Enforcement[s.Enforcement.GetValueOrDefault(rule,"normal")] : new();

    public void Step(SimState s)
    {
        if(!s.Features.Politics) return;
        foreach(var (id,rule) in s.Defs.Rules)
        {
            var e=Settings(s,id);
            s.InspectionRisk=Math.Clamp(s.InspectionRisk+e.InspectionRiskWeekly,0,1);
            s.AddTreasury(-e.EnforcementCostWeekly);
        }
        // Accumulated inspection risk is sampled at the annual audit. Sampling
        // the entire accumulated hazard every month would multiply the risk.
        if((s.Week+1)%52==0 && s.Random.NextDouble()<s.InspectionRisk)
        {
            s.Reputation=Math.Clamp(s.Reputation-12,0,100);
            s.InspectionRisk*=.25;
            s.Flags.Add("inspection_report");s.Notify("Müfettiş raporu: gevşek uygulamalar itibarınızı düşürdü.");
        }
        if(s.Enforcement.GetValueOrDefault("lonca_izni")=="strict") s.Flags.Add("guild_protection");
        else s.Flags.Remove("guild_protection");
    }

    public static void CloseProvisioningYear(SimState s)
    {
        if(!s.Defs.Rules.TryGetValue("istanbul_iase",out var rule))return;
        var compliance=Settings(s,"istanbul_iase").Compliance;
        s.LastProvisioningRatio=rule.AnnualQuota.Count==0?1:rule.AnnualQuota.Min(q=>s.Provisioning.GetValueOrDefault(q.Key)/Math.Max(1e-9,q.Value*compliance));
        var met=rule.AnnualQuota.All(q=>s.Provisioning.GetValueOrDefault(q.Key)+1e-6>=q.Value*compliance);
        s.Reputation=Math.Clamp(s.Reputation+(met?4:-8),0,100);
        s.Notify(met?"İstanbul iaşe kotası tamamlandı.":"İstanbul iaşe kotası eksik: itibar −8.");
        if(met && s.Year is >=1645 and <=1669)s.Flags.Add("crete_quota_met");
        s.Provisioning.Clear();
    }
}
