using Sim.Core;
using Sim.Economy;
using Sim.Events;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

public class FiscalDifficultyTests
{
    [Fact]
    public void QuarterlyPlanPreservesDebtAndCreditsEveryOddAkceOnce()
    {
        var s = SimulationTests.City();
        s.DeferredRemittance = s.Treasury = 1003;
        s.MissedRemittances = 1;
        var before = s.TotalDebt;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("schedule_remittance", Value: 200)));
        CommandHandler.Execute(s, new("schedule_remittance", Value: 201));
        Assert.Equal(before - 201, s.TotalDebt);
        Assert.Equal(0, s.DeferredRemittance);
        for (var i = 1; i <= 52; i++)
        {
            if (i == 22) s = s.Copy();
            s.Remittance.CloseWeek(s);
            s.Week++;
            Assert.Equal(4 - i / 13, s.Remittance.Remaining);
            Assert.Equal(1003, s.Remittance.Balance + s.Council.Balance);
        }
        Assert.Equal(0, s.Treasury);
        Assert.Equal(1003, s.Council.Balance);
    }

    [Fact]
    public void FailedPlanRestoresOnlyUnpaidPrincipalAlongsideNewDebt()
    {
        var s = SimulationTests.City();
        s.DeferredRemittance = 1000;
        s.MissedRemittances = 1;
        s.Treasury = 400;
        CommandHandler.Execute(s, new("schedule_remittance", Value: 200));
        s.Week = 12;
        s.Remittance.CloseWeek(s);
        s.DeferredRemittance = 500;
        s.Week = 25;
        s.Remittance.CloseWeek(s);
        Assert.Equal(1100, s.DeferredRemittance);
        Assert.Equal(400, s.Council.Balance);
        Assert.Equal(0, s.Remittance.Balance);
        Assert.Equal(0, s.Remittance.Deposit(s));
        Assert.Contains("remittance_unpaid", s.Flags);
    }

    [Fact]
    public void PartialRemittancesCreditTheCenterOnceAndDoNotForgiveUnpaidBalances()
    {
        var s = SimulationTests.City();
        s.Treasury = 20;
        s.TaxableRevenueYear = 10000;
        FiscalObligations.CloseYear(s);
        var reputation = s.Reputation;
        foreach (var amount in new[] { -1, 0, .99, 21 })
            Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("pay_deferred", Value: amount)));
        CommandHandler.Execute(s, new("pay_deferred", Value: 20));
        s = s.Copy();
        Assert.Equal(980, s.DeferredRemittance);
        Assert.Equal(1, s.MissedRemittances);
        Assert.Contains("remittance_unpaid", s.Flags);
        Assert.Equal(20, s.Council.Balance);
        s.Treasury = 2000;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("pay_deferred", Value: 1000)));
        CommandHandler.Execute(s, new("pay_deferred", Value: 980));
        Assert.DoesNotContain("remittance_unpaid", s.Flags);
        Assert.Equal(0, s.MissedRemittances);
        Assert.Equal(reputation, s.Reputation);
        FiscalObligations.CloseYear(s);
        Assert.Equal(1500, s.Council.Contributions["izmir"]);
        Assert.Equal(520, s.Treasury);
    }

    [Fact]
    public void WarYearPaysCashAndUsesOnlyUnencumberedPublicGrain()
    {
        var s = SimulationTests.City(); s.Week = 45 * 52 + 51; s.Treasury = 100000; s.TaxableRevenueYear = 10000;
        s.Market["wheat"].Price = 6;
        s.Pops.Clear(); s.Pops.Add(new() { Size = 1000 });
        s.Warehouses.Clear();
        s.Warehouses.Add(new() { OwnerId = "state", Stock = new() { ["wheat"] = 70 }, ProducerLots = [new() { GoodId = "wheat", Quantity = 40 }] });
        FiscalObligations.CloseYear(s);
        Assert.Equal(40, s.Warehouses[0].Stock["wheat"]);
        Assert.Equal(100000 - 1000 - 500 - 20 * 6, s.Treasury);
    }

    [Fact]
    public void PostponedRemittanceIsDueAlongsideFollowingYearDemand()
    {
        var s = SimulationTests.City(); s.Treasury = 100000; s.PostponeRemittance = true; s.TaxableRevenueYear = 10000;
        FiscalObligations.CloseYear(s); Assert.Equal(100000, s.Treasury); Assert.Equal(1000, s.DeferredRemittance);
        s.TaxableRevenueYear = 10000; FiscalObligations.CloseYear(s);
        Assert.Equal(98000, s.Treasury); Assert.Equal(0, s.DeferredRemittance);
    }

    [Fact]
    public void RemittanceUsesTrailingTaxRevenue()
    {
        var s = SimulationTests.City(); s.TaxableRevenueYear = 20000; s.Week = 51;
        new TaxSystem().Step(s);
        Assert.Equal((long)Math.Ceiling(s.LastTaxableRevenue * .10), s.Policies.AnnualRemittance);
        Assert.Equal(0, s.TaxableRevenueYear);
    }

    [Theory]
    [InlineData(1644, false)] [InlineData(1645, true)] [InlineData(1669, true)]
    [InlineData(1670, false)] [InlineData(1683, true)] [InlineData(1699, true)] [InlineData(1700, false)]
    public void WarDemandsRespectBothWarWindows(int year, bool war)
    { Assert.Equal(war, FiscalObligations.Wartime(year)); }

    [Fact]
    public void DisasterReliefIsNegotiatedOnceAndCostsReputation()
    {
        var s = SimulationTests.City(); s.DisasterReliefUntil = 52;
        var before = s.Reputation;
        CommandHandler.Execute(s, new("remittance_relief", Choice: "reduce"));
        Assert.Equal(before - 6, s.Reputation); Assert.Equal(.5, s.RemittanceRelief);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("remittance_relief", Choice: "reduce")));
    }

    [Fact]
    public void PublicPayrollArrearsPersistAndAreRepaidToWorkers()
    {
        var s = SimulationTests.City(); s.Buildings.Clear(); s.Treasury = 0;
        s.Buildings.Add(new() { DefId = "port", OwnerId = "state", Wage = 10, Employment = new() { ["hamal"] = 5 } });
        var wages = new WagesSystem(); wages.Step(s);
        Assert.Equal(50, s.PublicPayrollArrears);
        s.Treasury = 100; wages.Step(s);
        Assert.Equal(0, s.PublicPayrollArrears);
        Assert.Equal(0, s.Treasury);
    }

    [Fact]
    public void RepeatedFindingsEscalateAndBlockRecoveryUntilRestitutionAndProbation()
    {
        var s = SimulationTests.City(); s.Week = 51; s.InspectionRisk = 1;
        new RuleSystem().Step(s); var first = s.InspectionRestitution;
        s.Week = 103; s.InspectionRisk = 1; new RuleSystem().Step(s);
        Assert.Equal(2, s.InspectionFindings); Assert.True(s.InspectionRestitution > 2 * first);
        var reputation = s.Reputation; FiscalObligations.Recover(s, 4);
        Assert.Equal(reputation, s.Reputation);
        s.Treasury = 100000; CommandHandler.Execute(s, new("inspection_restitution"));
        FiscalObligations.Recover(s, 4); Assert.Equal(reputation, s.Reputation);
        s.Week = s.InspectionProbationUntil; FiscalObligations.Recover(s, 4);
        Assert.Equal(reputation + 4, s.Reputation);
    }

    [Fact]
    public void FirstOptionAloneDoesNotRestoreReputation()
    {
        var s = SimulationTests.City(); s.PendingEvent = "bad_harvest";
        EventEngine.Resolve(s, 0); Assert.Equal(60, s.Reputation);
    }

    [Fact]
    public void EarthquakeCreatesFiveYearsOfRebuildingCosts()
    {
        var s = SimulationTests.City(); s.Week = 88 * 52; s.PendingEvent = "izmir_earthquake";
        EventEngine.Resolve(s, 0); var opening = s.Treasury;
        FiscalObligations.Weekly(s); Assert.True(s.Treasury < opening);
        s.Week = s.RebuildingUntil; opening = s.Treasury;
        FiscalObligations.Weekly(s); Assert.Equal(opening, s.Treasury);
    }

    [Fact]
    public void ArrearsLowerEstateSatisfactionAndReviewReputation()
    {
        var s = SimulationTests.City(); var clean = s.Copy(); s.PublicPayrollArrears = 10000;
        new EstateSystem().Step(s); new EstateSystem().Step(clean);
        Assert.True(s.Estates["yeniceri"].Satisfaction < clean.Estates["yeniceri"].Satisfaction);
        s.Week = 155; var opening = s.Reputation; new GovernanceSystem().Step(s);
        Assert.True(s.Reputation < opening);
    }
}
