using Sim.Core;
using Sim.Cli;
using Xunit;

namespace Sim.Tests;

public class RegionalRunTests
{
    [Theory]
    [InlineData(54, 0, "balanced")]
    [InlineData(55, 0, "relief")]
    [InlineData(65, 10, "balanced")]
    public void EndReliefWhenItFailsTheGrantThresholdOrServicesFallBehind(int support, int debt, string expected)
    {
        var s = SimulationTests.City();
        var city = s.Cities["selanik"];
        city.Support = support;
        city.ServiceDebt = debt;
        s.Week = 1;
        CommandHandler.Execute(s, new("city_tax", "selanik", Choice: "relief"));
        var policy = new HeadlessPolicy("regional");
        s.Week = 13;
        policy.BeforeWeek(s);
        Assert.Equal("relief", city.Policy);
        s.Week = 26;
        policy.BeforeWeek(s);
        Assert.Equal(debt > 0 ? "balanced" : "relief", city.Policy);
        s.Week = 65;
        policy.BeforeWeek(s);
        Assert.Equal(expected, city.Policy);
    }

    [Fact]
    public void UnavailableScheduleKeepsCashWhenPartialPaymentCannotClearArrears()
    {
        var s = SimulationTests.City();
        foreach (var b in s.Buildings) b.Employment.Clear();
        s.Week = 26;
        s.Remittance.EligibleWeek = 52;
        s.Policies.AnnualRemittance = 1000;
        s.Treasury = 4000;
        s.DeferredRemittance = 7000;
        s.MissedRemittances = 1;
        var policy = new HeadlessPolicy("regional");
        policy.BeforeWeek(s);
        Assert.Equal(4000, s.Treasury);
        Assert.Equal(7000, s.DeferredRemittance);
        Assert.Equal(0, s.Council.Contributions.GetValueOrDefault("izmir"));
        Assert.Empty(s.Network.Orders);
        s.Week++;
        s.Treasury += 100;
        policy.BeforeWeek(s);
        Assert.Equal(7000, s.DeferredRemittance);
    }

    [Fact]
    public void RegionalTitheRespondsToDistressAndReturnsToNormalAfterRecovery()
    {
        var s = SimulationTests.City();
        var policy = new HeadlessPolicy("regional");
        s.Week = 13;
        s.PublicPayrollArrears = 3000;
        s.Treasury = 500;
        s.Market["bread"].Price = s.Defs.Goods["bread"].BasePrice;
        policy.BeforeWeek(s);
        Assert.Equal(.12, s.Policies.TitheRate);
        s = s.Copy();
        s.Week = 26;
        s.PublicPayrollArrears = 0;
        s.Treasury = 100000;
        policy.BeforeWeek(s);
        Assert.Equal(.10, s.Policies.TitheRate);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void RegionalTitheRespectsBreadStressAndExistingConcessions(bool shortage, bool pledged)
    {
        var s = SimulationTests.City();
        s.Week = 13;
        s.PublicPayrollArrears = 3000;
        s.Market["bread"].Price = s.Defs.Goods["bread"].BasePrice * (shortage ? 1.5 : 1);
        if (pledged)
        {
            s.Compact.Concession = "tithe";
            s.Compact.ConcessionUntil = 52;
        }
        new HeadlessPolicy("regional").BeforeWeek(s);
        Assert.Equal(.10, s.Policies.TitheRate);
    }

    [Fact]
    public void CollectedHarvestCannotBeSpentTwiceBeforePayrollSettles()
    {
        var s = SimulationTests.City();
        s.Week = 5;
        foreach (var b in s.Buildings) b.Employment.Clear();
        s.Treasury = 6000;
        s.PublicPayrollArrears = 4000;
        s.ObligationArrears["rebuilding"] = 501;
        s.MissedRemittances = 1;
        s.DeferredRemittance = 5000;
        new HeadlessPolicy("regional").BeforeWeek(s);
        Assert.Equal(6000, s.Treasury);
        Assert.Equal(5000, s.DeferredRemittance);
        Assert.Equal(0, s.Remittance.Balance);
    }

    [Fact]
    public void QuarterOrdersShareOneCashEnvelopeAndSalesDoNotReserveCash()
    {
        var s = SimulationTests.City();
        s.Week = 13;
        foreach (var b in s.Buildings) b.Employment.Clear();
        s.Treasury = 5500 + s.Policies.AnnualRemittance;
        CommandHandler.Execute(s, new("city_order", "bursa", 1500, "sell"));
        new HeadlessPolicy("regional").BeforeWeek(s);
        Assert.Single(s.Network.Orders.Values, order => order.ToIzmir);
        Assert.Equal(0, RegionalBudget.PurchasingRoom(s));
    }

    [Fact]
    public void ThreeYearReviewRecordsAllThreeConcurrentLosses()
    {
        var s = SimulationTests.City();
        s.Week = 3899;
        s.Reputation = 59;
        s.Treasury = 2364;
        s.TaxableRevenueYear = 81130;
        s.PublicPayrollArrears = 16838;
        foreach (var estate in s.Estates.Values) estate.Satisfaction = 100;
        s.Estates["koyluler"].Satisfaction = 0;
        var audit = new ReputationTrace();
        audit.Begin(s);
        Sim.Politics.FiscalObligations.CloseYear(s);
        new Sim.Politics.GovernanceSystem().Step(s);
        s.Week++;
        using var output = new StringWriter();
        audit.Write(output, s);
        var row = output.ToString().Trim().Split(',');
        Assert.Equal(new[] { "3900", "1675", "59", "0", "-15", "-2", "-10", "0", "32" }, row[..9]);
        Assert.Equal(8113, s.DeferredRemittance);
        Assert.False(s.Dismissed);
    }

    [Fact]
    public void AuditSeparatesCommandsFromQuarterlyPenaltiesWithoutChangingState()
    {
        var s = SimulationTests.City();
        s.Week = 51;
        s.Reputation = 32;
        var audit = new ReputationTrace();
        audit.Begin(s);
        s.Reputation -= 6;
        audit.Commands(s);
        s.Treasury = 0;
        Sim.Politics.FiscalObligations.CloseYear(s);
        foreach (var e in s.Estates.Values) e.Satisfaction = 100;
        s.Estates["koyluler"].Satisfaction = 0;
        new Sim.Politics.GovernanceSystem().Step(s);
        s.Week++;
        var before = s.Random.State;
        using var output = new StringWriter(new System.Globalization.CultureInfo("tr-TR"));
        audit.Write(output, s);
        var row = output.ToString().Trim().Split(',');
        Assert.Equal(ReputationTrace.Header.Split(',').Length, row.Length);
        Assert.Equal(new[] { "52", "1601", "32", "-6", "-15", "-2" }, row[..6]);
        Assert.Equal("9", row[8]);
        Assert.Equal("koyluler", row[^1]);
        Assert.Equal(before, s.Random.State);
        Assert.Equal(9, s.Reputation);
    }

    [Fact]
    public void ReportsKeepOneStableRowPerTownUnderDecimalCommaCultures()
    {
        var s = SimulationTests.City();
        s.Cities["bursa"].Support = 57.25;
        using var output = new StringWriter(new System.Globalization.CultureInfo("tr-TR"));
        RegionalReport.Write(output, s);
        var lines = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(3, lines.Length);
        Assert.All(lines, line => Assert.Equal(RegionalReport.Header.Split(',').Length, line.Split(',').Length));
        Assert.Equal("bursa", lines[0].Split(',')[1]);
        Assert.Equal("57.25", lines[0].Split(',')[4]);
    }

    [Fact]
    public void RegionalAdministratorCanFundAConsentedProjectAndPrioritizesServices()
    {
        var s = SimulationTests.City();
        var policy = new HeadlessPolicy("regional");
        var town = s.Cities["bursa"];
        s.Council.Credit("istanbul", 5000);
        town.ServiceDebt = 500;
        s.Treasury = 20000;
        policy.BeforeWeek(s);
        Assert.Equal(0, town.ServiceDebt);
        Assert.True(town.AdvanceDue > 0);
        Assert.NotEmpty(s.Compact.Project);
        foreach (var estate in s.Estates.Values) estate.Satisfaction = 80;
        s.Week = 3;
        s.Compact.Review(s);
        s.Week++;
        policy.BeforeWeek(s);
        Assert.NotEmpty(s.Compact.Building);
        Assert.Single(s.Compact.Shares);
        using var output = new StringWriter(new System.Globalization.CultureInfo("tr-TR"));
        RegionalReport.WriteWorks(output, s);
        var records = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, records.Length);
        Assert.All(records, row => Assert.Equal(RegionalReport.WorksHeader.Split(',').Length, row.Split(',').Length));
        Assert.Contains(",0.00,", records.Single(row => row.Contains(",building,")));
    }

    [Theory]
    [InlineData(30, "")]
    [InlineData(60, "tithe")]
    [InlineData(90, "")]
    public void OnlyConcedeWhenTheAvailableBlocCanSwingConsent(int satisfaction, string expected)
    {
        var s = SimulationTests.City();
        s.Estates["koyluler"].Power = 100000;
        s.Estates["koyluler"].Satisfaction = satisfaction;
        CommandHandler.Execute(s, new("compact", "caravan"));
        s.Week = 3;
        new HeadlessPolicy("regional").BeforeWeek(s);
        Assert.Equal(expected, s.Compact.Concession);
    }

    [Theory]
    [InlineData(2499, 5000, 0)]
    [InlineData(3500, 0, 4000)]
    [InlineData(6000, 0, 0)]
    public void RegionalTreasuryReservesPayrollBeforeChoosingSettlement(long cash, long deferred, long plan)
    {
        var s = SimulationTests.City();
        foreach (var b in s.Buildings) b.Employment.Clear();
        s.Week = 5;
        s.Treasury = cash;
        s.MissedRemittances = 1;
        s.DeferredRemittance = 5000;
        new HeadlessPolicy("regional").BeforeWeek(s);
        Assert.Equal(deferred, s.DeferredRemittance);
        Assert.Equal(plan, s.Remittance.Balance);
        Assert.Equal(5000, deferred + plan + s.Council.Balance);
    }

    [Fact]
    public void RegionalAdministratorRunsAcrossAnAnnualReviewAndMidQuarterReload()
    {
        var s = SimState.Create(SimulationTests.Data(), 1);
        var policy = new HeadlessPolicy("regional");
        var runner = new TickRunner();
        policy.Initialize(s);
        for (var week = 0; week < 104; week++)
        {
            if (week == 17) s = s.Copy();
            policy.BeforeWeek(s);
            s.Paused = false;
            Assert.True(runner.Advance(s));
            Assert.Equal(s.Council.Received + s.Council.LoansRepaid, s.Council.Balance + s.Council.Disbursed + s.Council.LoansIssued);
            Assert.All(s.Cities.Values, town => Assert.True(town.Treasury >= 0 && town.Goods.Values.All(g => g.Stock >= 0)));
        }
        Assert.NotEmpty(s.Network.Moves);
        Assert.NotEmpty(s.Fairs.Results);
        Assert.True(s.Council.Disbursed > 0);
    }
}
