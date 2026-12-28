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
        s.Works.Step(s);
        s.Echo.Step(s);
        s.Abroad.Step(s);
        s.Houses.Step(s);
        s.Compact.Review(s);
        s.Steward.Review(s);
        s.Relief.Review(s);
        s.Petitions.Step(s);
        s.Favors.Step(s);
        s.Bribes.Step(s);
        s.Meddling.Step(s);
        s.Communities.Step(s);
        s.Accession.Step(s);
        s.Autonomy.Step(s);
        s.Embargo.Step(s);
        s.WarFinance.Step(s);
        s.WarDebt.Step(s);
        s.Rumours.Step(s);
        s.Panic.Step(s);
        s.Offices.Step(s);
        s.Interests.Step(s);
        s.Dynasty.Step(s);
        s.Society.Step(s);
        s.Law.Step(s);
        s.Schools.Step(s);
        s.League.Step(s);
        s.Quarters.Step(s);
        s.Intel.Step(s);
        s.Asylum.Step(s);
        s.Vacuum.Step(s);
        s.Charters.Step(s);
        s.Mobility.Step(s);
        s.Plots.Step(s);
        s.Diplomacy.Step(s);
        s.Dutch.Step(s);
        s.Venice.Step(s);
        s.Courts.Step(s);
        s.Crisis.Step(s);
        s.Chains.Step(s);
        s.Focus.Step(s);
        s.Agents.Step(s);
        s.Sakiz.Weekly(s);
        s.Pledge.Step(s);
        s.Fiscal.Expire(s.Week + 1);
        s.Labour.Expire(s.Week + 1);
        s.War.Step(s);
        s.Governor.Step(s);
        s.Dangers.Step(s);
        s.Coffers.Step(s);
        s.Ground.Step(s);
        s.Dues.Step(s);
        s.Loans.Step(s);
        s.Ministries.Step(s);
        s.Ages.Step(s);
        s.Masters.Step(s);
        s.Terms.Step(s);
        s.Straits.Step(s);
        s.Aftermath.Step(s);
        s.Pains.Step(s);
        s.Outskirts.Step(s);
        s.Shops.Step(s);
        s.Standing.Step(s);
        s.Cases.Step(s);
        s.Divan.Step(s);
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
            s.AddTreasury(g.TreasuryReward);FiscalObligations.Recover(s,g.ReputationReward);
            s.Notify($"Hedef tamamlandı: {g.Name}");
        }
        if((s.Week+1)%13==0)
            foreach(var (id,e) in s.Estates)
                if(e.Satisfaction<s.Defs.Estates[id].RevoltThreshold){s.Reputation=Math.Max(0,s.Reputation-2);s.Flags.Add("estate_complaint");}
        if(s.Reputation<10){Dismiss(s,"İtibar 10'un altına düştü; derhal azledildiniz.");return;}
        if((s.Week+1)%156==0)
        {
            // Provisional arrears sanction; unpaid wages still block recovery.
            if (s.PublicArrears >= 1) s.Reputation = Math.Max(0, s.Reputation - Math.Min(10, 2 + s.PublicArrears / 2000));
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
