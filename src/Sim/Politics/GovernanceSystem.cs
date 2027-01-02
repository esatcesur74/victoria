using System.Text.Json;
using Sim.Core;
using Sim.Data;
namespace Sim.Politics;

public sealed class GovernanceSystem : ISimSystem
{
    public void Step(SimState s)
    {
        if(!s.Features.Politics)return;
        Integration.Statecraft.Step(s);
        // Each system answers for what it does to the governor's name.
        void By(string who, Action<SimState> step) => s.Names.By(who, () => step(s));
        By("Works", s.Works.Step);
        By("Echo", s.Echo.Step);
        By("Abroad", s.Abroad.Step);
        By("Houses", s.Houses.Step);
        By("Compact", s.Compact.Review);
        By("Steward", s.Steward.Review);
        By("Relief", s.Relief.Review);
        By("Petitions", s.Petitions.Step);
        By("Favors", s.Favors.Step);
        By("Bribes", s.Bribes.Step);
        By("Meddling", s.Meddling.Step);
        By("Communities", s.Communities.Step);
        By("Accession", s.Accession.Step);
        By("Autonomy", s.Autonomy.Step);
        By("Embargo", s.Embargo.Step);
        By("WarFinance", s.WarFinance.Step);
        By("WarDebt", s.WarDebt.Step);
        By("Rumours", s.Rumours.Step);
        By("Panic", s.Panic.Step);
        By("Offices", s.Offices.Step);
        By("Interests", s.Interests.Step);
        By("Dynasty", s.Dynasty.Step);
        By("Society", s.Society.Step);
        By("Law", s.Law.Step);
        By("Schools", s.Schools.Step);
        By("League", s.League.Step);
        By("Quarters", s.Quarters.Step);
        By("Intel", s.Intel.Step);
        By("Asylum", s.Asylum.Step);
        By("Vacuum", s.Vacuum.Step);
        By("Charters", s.Charters.Step);
        By("Mobility", s.Mobility.Step);
        By("Plots", s.Plots.Step);
        By("Diplomacy", s.Diplomacy.Step);
        By("Dutch", s.Dutch.Step);
        By("Venice", s.Venice.Step);
        By("Courts", s.Courts.Step);
        By("Crisis", s.Crisis.Step);
        By("Chains", s.Chains.Step);
        By("Focus", s.Focus.Step);
        By("Agents", s.Agents.Step);
        By("Sakiz", s.Sakiz.Weekly);
        By("Pledge", s.Pledge.Step);
        s.Fiscal.Expire(s.Week + 1);
        s.Labour.Expire(s.Week + 1);
        By("War", s.War.Step);
        By("Governor", s.Governor.Step);
        By("Dangers", s.Dangers.Step);
        By("Coffers", s.Coffers.Step);
        By("Ground", s.Ground.Step);
        By("Dues", s.Dues.Step);
        By("Loans", s.Loans.Step);
        By("Ministries", s.Ministries.Step);
        By("Ages", s.Ages.Step);
        By("Masters", s.Masters.Step);
        By("Terms", s.Terms.Step);
        By("Straits", s.Straits.Step);
        By("Aftermath", s.Aftermath.Step);
        By("Pains", s.Pains.Step);
        By("Outskirts", s.Outskirts.Step);
        By("Shops", s.Shops.Step);
        By("Standing", s.Standing.Step);
        By("Cases", s.Cases.Step);
        By("Divan", s.Divan.Step);
        By("Care", s.Care.Step);
        s.Docket.Step(s);
        if(s.PlagueRecoveryUntil is int recovery)
        {
            s.PlagueYearSupplied &= s.Pops.All(p=>p.BasicFulfillment>=.8);
            if(s.Week>=recovery)
            {
                if(s.PlagueYearSupplied)s.Flags.Add("plague_year_supplied");
                s.PlagueRecoveryUntil=null;
            }
        }
        foreach(var id in s.ActiveGoals.ToArray())
        {
            if(s.CompletedGoals.Contains(id))continue;
            var g=s.Defs.Goals[id];
            var complete=g.Type switch
            {
                "population"=>s.Population>=g.Target,
                "trade"=>s.TotalTradeVolume>=g.Target,
                "flag"=>g.Flag is not null && s.Flags.Contains(g.Flag),
                "buildings"=>g.Buildings.All(b=>s.Buildings.Any(x=>x.DefId==b&&x.ConstructionWeeks==0)),
                _=>false
            };
            if(!complete)continue;
            s.CompletedGoals.Add(id);s.ActiveGoals.Remove(id);s.GoalScore+=g.ScoreReward;
            s.AddTreasury(g.TreasuryReward);s.Names.By("goal",()=>FiscalObligations.Recover(s,g.ReputationReward));
            s.Notify($"Hedef tamamlandı: {g.Name}");
        }
        if((s.Week+1)%13==0)
            foreach(var (id,e) in s.Estates)
                if(e.Satisfaction<s.Defs.Estates[id].RevoltThreshold){s.Names.By("complaint:"+id,()=>s.Reputation=Math.Max(0,s.Reputation-2));s.Flags.Add("estate_complaint");}
        if(s.Reputation<10){Dismiss(s,"İtibar 10'un altına düştü; derhal azledildiniz.");return;}
        if((s.Week+1)%156==0)
        {
            // Provisional arrears sanction; unpaid wages still block recovery.
            if (s.PublicArrears >= 1) s.Names.By("arrears", () => s.Reputation = Math.Max(0, s.Reputation - Math.Min(10, 2 + s.PublicArrears / 2000)));
            if(s.Reputation<30){Dismiss(s,"Üç yıllık değerlendirme: itibar 30'un altında; azledildiniz.");return;}
            if(!s.Terms.Review(s)){Dismiss(s,s.Works.Say("Istanbul has run out of patience. Too many of your promises were not kept, and another governor is on the way."));return;}
            s.LastReviewWeek=s.Week+1;s.Notify("Üç yıllık değerlendirme: göreviniz yenilendi.");
        }
    }

    internal static void Dismiss(SimState s,string reason)
    {s.GameOver=true;s.Dismissed=true;s.Paused=true;s.EndReason=reason;TermEnd.Close(s);s.FinalScore=Legacy.Apply(s,Score(s));}

    public static ScoreCard Score(SimState s)
    {
        var wealth=s.Pops.Sum(p=>(double)p.Size*p.Wealth);
        var reservePoints = 1200 * Math.Log10(1 + Math.Max(0, (double)s.Treasury - s.TotalDebt) / 10000);
        var score=checked((long)(s.Population+wealth/10+s.TotalTradeVolume/100+s.Reputation*100+s.GoalScore+reservePoints));
        return new(s.Population,wealth,s.TotalTradeVolume,s.Reputation,s.GoalScore,score,
            FormattableString.Invariant($"{s.StartYear} yılında {s.Defs.City.Name} küçük bir limandı. {s.Year} yılında {s.Population:N0} kişi, {s.CompletedGoals.Count} tamamlanan hedef ve {s.TotalTradeVolume:N0} birim ticaretle bu görev dönemi kapandı."));
    }

    public static void FinishPeriod(SimState s)
    {s.PeriodFinished=true;s.GameOver=true;s.Paused=true;s.EndReason="1700: şehir defteri kapandı.";TermEnd.Close(s);s.FinalScore=Legacy.Apply(s,Score(s));}

    public static void Checkpoint(SimState s)
    {
        // Neither earlier checkpoints nor the command log are nested in the next checkpoint.
        s.ReviewCheckpointJson=s.Json(0,false);
    }

    public static void RestoreReview(SimState s)
    {
        if(s.Mode!="normal"||!s.Dismissed||s.ReviewCheckpointJson is null)throw new InvalidOperationException("Bu modda göreve dönüş mümkün değil.");
        var checkpoint=s.ReviewCheckpointJson;
        var restored=JsonSerializer.Deserialize<SimState>(checkpoint,Definitions.Json)!;
        restored.Defs=s.Defs;restored.ReviewCheckpointJson=checkpoint;
        restored.CommandLog=s.CommandLog.Where(c=>c.Week<=restored.Week).ToList();
        foreach(var property in typeof(SimState).GetProperties().Where(p=>p.CanWrite))property.SetValue(s,property.GetValue(restored));
        s.Paused=true;
    }
}
