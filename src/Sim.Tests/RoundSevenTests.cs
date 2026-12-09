using Sim.Cli;
using Xunit;

namespace Sim.Tests;

public class RoundSevenTests
{
    [Theory]
    [InlineData(7200, false)]
    [InlineData(7201, true)]
    public void GrainSupportReservesPublicPayrollBeforeSubsidizing(long treasury, bool supported)
    {
        var s = SimulationTests.City();
        s.Week = 1;
        s.Buildings.Clear();
        s.Buildings.Add(new() { DefId = "port", Wage = 10, Employment = new() { ["hamal"] = 10 } });
        s.CurrencyValue = 1;
        s.Policies.AnnualRemittance = 1000;
        s.Treasury = treasury;
        s.Policies.SubsidizeProcurement = !supported;
        new HeadlessPolicy("grain").BeforeWeek(s);
        Assert.Equal(supported, s.Policies.SubsidizeProcurement);
        var replay = SimulationTests.City();
        replay.Policies.SubsidizeProcurement = !supported;
        foreach (var command in s.CommandLog) Sim.Core.CommandHandler.Execute(replay, command.Command);
        Assert.Equal(supported, replay.Policies.SubsidizeProcurement);
    }

    [Theory]
    [InlineData("trade")]
    [InlineData("craft")]
    [InlineData("smuggler")]
    public void OtherPathsDoNotToggleProcurementSupport(string path)
    {
        var s = SimulationTests.City();
        s.Treasury = 0;
        s.Policies.SubsidizeProcurement = true;
        var policy = new HeadlessPolicy(path);
        policy.Initialize(s);
        policy.BeforeWeek(s);
        Assert.True(s.Policies.SubsidizeProcurement);
        Assert.DoesNotContain(s.CommandLog, c => c.Command.Type == "procurement_subsidy");
    }

    [Theory]
    [InlineData(2000, 0, false)]
    [InlineData(2001, 0, true)]
    [InlineData(2500, 1, false)]
    public void GrainSupportPreservesRemittanceReserveAndStopsForArrears(long treasury, double arrears, bool supported)
    {
        var s = SimulationTests.City();
        s.Week = 1;
        s.Buildings.Clear();
        s.Policies.AnnualRemittance = 1000;
        s.Treasury = treasury;
        s.PublicPayrollArrears = arrears;
        s.Policies.SubsidizeProcurement = !supported;
        var random = s.Copy().Random;
        new HeadlessPolicy("grain").BeforeWeek(s);
        Assert.Equal(supported, s.Policies.SubsidizeProcurement);
        Assert.Equal(random.NextDouble(), s.Random.NextDouble());
        Assert.Equal(treasury, s.Treasury);
    }

    [Theory]
    [InlineData(40, 11)]
    [InlineData(60, 17.5)]
    public void GrainBreadCeilingKeepsEmergencyConcessionAndReplays(double satisfaction, double ceiling)
    {
        var s = SimulationTests.City();
        s.Estates["koyluler"].Satisfaction = satisfaction;
        var random = s.Copy().Random;
        new HeadlessPolicy("grain").BeforeWeek(s);
        Assert.Equal(ceiling, s.Policies.PriceCaps["bread"], 8);
        var replay = SimulationTests.City();
        foreach (var command in s.CommandLog) Sim.Core.CommandHandler.Execute(replay, command.Command);
        Assert.Equal(ceiling, replay.Policies.PriceCaps["bread"], 8);
        Assert.Equal(random.NextDouble(), s.Random.NextDouble());
    }
}
