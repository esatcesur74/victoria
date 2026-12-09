using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

public class RuleAccountingTests
{
    [Theory]
    [InlineData("lax", 55.125)]
    [InlineData("strict", 55)]
    public void ProhibitedExportFindingUsesEnforcementPenaltyWithoutChangingRandomDraws(string enforcement, double reputation)
    {
        var s = SimulationTests.City(); s.Week = 51; s.InspectionRisk = 1;
        s.Enforcement["memnu_meta"] = enforcement;
        var replay = s.Copy(); replay.Random.NextDouble();
        new RuleSystem().Step(s);
        Assert.Equal(reputation, s.Reputation);
        Assert.Equal(1, s.InspectionFindings);
        Assert.Equal(replay.Random.NextDouble(), s.Random.NextDouble());
    }

    [Fact]
    public void AccumulatedInspectionHazardIsSampledOnlyAtAnnualAudit()
    {
        var s=SimulationTests.City();s.InspectionRisk=1;s.Week=3;
        new RuleSystem().Step(s);Assert.Equal(60,s.Reputation);
        s.Week=51;new RuleSystem().Step(s);Assert.Equal(55,s.Reputation);
        Assert.Equal(.25,s.InspectionRisk,8);
    }

    [Fact]
    public void FoundationLoanAndInterestTransferExistingMoney()
    {
        var s=SimulationTests.City();var lender=s.Owners.First(o=>o.Type=="vakif");
        var total=s.Treasury+lender.Cash;
        CommandHandler.Execute(s,new("borrow",Value:5000));
        Assert.Equal(total,s.Treasury+lender.Cash);Assert.Equal(5000,s.Debt);
        Assert.InRange(s.WeeklyInterest*52,.1,.15);
        s.Buildings.Clear();s.Routes.Clear();s.Pops.Clear();
        new TaxSystem().Step(s);
        Assert.Equal(total,s.Treasury+lender.Cash);
    }

    [Fact]
    public void ProvisioningRewardsRequireEveryGoodAndResetAtYearEnd()
    {
        var s=SimulationTests.City();var quota=s.Defs.Rules["istanbul_iase"];
        foreach(var (id,amount) in quota.AnnualQuota)s.Provisioning[id]=amount;
        var reputation=s.Reputation;
        RuleSystem.CloseProvisioningYear(s);
        Assert.Equal(reputation+4,s.Reputation);Assert.Equal(1,s.LastProvisioningRatio,8);Assert.Empty(s.Provisioning);
        RuleSystem.CloseProvisioningYear(s);Assert.Equal(reputation-4,s.Reputation);
    }

    [Fact]
    public void FirstYearQuotaSurvivesFinalMarketRationing()
    {
        var s=SimState.Create(SimulationTests.Data(),1);var runner=new TickRunner();
        for(var week=0;week<52;week++)
        {
            if(s.PendingEvent is not null)CommandHandler.Execute(s,new("event_option",Value:0));
            foreach(var a in s.Applications.ToArray())
            {
                var feasible = s.Owners.First(o => o.Id == a.OwnerId).Cash >= a.Cost && !s.Buildings.Any(b => b.SlotId == a.SlotId);
                CommandHandler.Execute(s,new("permit",a.Id,Choice:feasible ? "approve" : "reject"));
            }
            s.Paused=false;Assert.True(runner.Advance(s));
        }
        Assert.True(s.LastProvisioningRatio>=1,$"Quota ratio was {s.LastProvisioningRatio:R}");
    }
}
