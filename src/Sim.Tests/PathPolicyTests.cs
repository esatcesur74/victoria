using Sim.Cli;
using Sim.Core;
using Xunit;

namespace Sim.Tests;

public class PathPolicyTests
{
    [Fact]
    public void GrainUsesTunedTitheThroughReplayableCommand()
    {
        var s = SimulationTests.City();
        new HeadlessPolicy("grain").Initialize(s);
        Assert.Equal(.0995, s.Policies.TitheRate);
        var replay = SimulationTests.City();
        foreach (var c in s.CommandLog) CommandHandler.Execute(replay, c.Command);
        Assert.Equal(.0995, replay.Policies.TitheRate);
    }

    [Theory]
    [InlineData("craft")]
    [InlineData("trade")]
    [InlineData("smuggler")]
    public void TextilePathsOpenCottonOrdersOnlyUntilSupplierIsPermitted(string path)
    {
        var s = SimulationTests.City();
        s.Buildings.RemoveAll(b => b.DefId == "cotton_farm");
        var policy = new HeadlessPolicy(path);
        policy.BeforeWeek(s);
        Assert.Equal(80, s.Warehouses[0].BuyOrders["cotton"]);
        s.Buildings.Add(new() { DefId = "cotton_farm", ConstructionWeeks = 12 });
        policy.BeforeWeek(s);
        Assert.Equal(0, s.Warehouses[0].BuyOrders["cotton"]);
        var replay = SimulationTests.City();
        foreach (var c in s.CommandLog) CommandHandler.Execute(replay, c.Command);
        Assert.Equal(0, replay.Warehouses[0].BuyOrders["cotton"]);
    }

    [Theory]
    [InlineData("trade", "cotton_farm", "raisin_dryer")]
    [InlineData("trade", "weaver", "raisin_dryer")]
    [InlineData("craft", "weaver", "aba_weaver")]
    public void SpecializationChoosesPreferredProposalForSharedSlot(string path, string preferred, string alternative)
    {
        var s = SimulationTests.City(); s.Buildings.Clear(); s.Applications.Clear();
        var slot = s.Defs.Slots.First(sl => s.Defs.Buildings[preferred].SlotTypes.Contains(sl.Type));
        var owner = s.Owners.First(o => o.Type == "merchant"); owner.Cash = 100000;
        s.Applications.Add(new() { Id = "a", OwnerId = owner.Id, BuildingId = alternative, SlotId = slot.Id, Cost = 100 });
        s.Applications.Add(new() { Id = "z", OwnerId = owner.Id, BuildingId = preferred, SlotId = slot.Id, Cost = 100 });
        new HeadlessPolicy(path).BeforeWeek(s);
        Assert.Contains(s.Buildings, b => b.DefId == preferred);
        Assert.DoesNotContain(s.Buildings, b => b.DefId == alternative);
        Assert.Empty(s.Applications);
    }

    [Fact]
    public void GrainStopsProcurementSupportBeforePublicPayFallsIntoArrears()
    {
        var s = SimulationTests.City();
        var policy = new HeadlessPolicy("grain"); policy.Initialize(s);
        s.Treasury = 1000; s.PublicPayrollArrears = 100;
        policy.BeforeWeek(s);
        Assert.False(s.Policies.SubsidizeProcurement);
        var replay = SimulationTests.City();
        foreach (var c in s.CommandLog) CommandHandler.Execute(replay, c.Command);
        Assert.False(replay.Policies.SubsidizeProcurement);
    }

    [Fact]
    public void PolicyDoesNotNegotiateSecondReliefWhileFirstIsPending()
    {
        var s = SimulationTests.City(); s.Treasury = 0; s.DisasterReliefUntil = 100; s.RemittanceRelief = .5;
        new HeadlessPolicy("grain").BeforeWeek(s);
        Assert.Equal(.5, s.RemittanceRelief);
    }

    [Fact]
    public void BaselineRejectsStaleAlternativesAfterAcceptingFirstProposal()
    {
        var s = SimulationTests.City(); s.Week = 3;
        foreach (var m in s.Market.Values) { m.Buy = 10000; m.PreviousBuy = m.PreviousSell = 100; }
        foreach (var owner in s.Owners) owner.Cash = 1000000;
        new Sim.Economy.InvestmentSystem().Step(s);
        new HeadlessPolicy("baseline").BeforeWeek(s);
        Assert.Empty(s.Applications);
        Assert.Equal(s.Buildings.Count, s.Buildings.Select(b => b.SlotId).Distinct().Count());
    }

    [Theory]
    [InlineData("grain", "strict")]
    [InlineData("trade", "strict")]
    [InlineData("craft", "strict")]
    [InlineData("smuggler", "lax")]
    public void PathsSetTheirPrioritiesThroughCommands(string path, string enforcement)
    {
        var s = SimulationTests.City();
        var treasury = s.Treasury;
        var policy = new HeadlessPolicy(path); policy.Initialize(s); policy.BeforeWeek(s);
        Assert.Equal(enforcement, s.Enforcement["memnu_meta"]);
        Assert.NotEmpty(s.CommandLog);
        if (path == "grain") Assert.True(s.Policies.PriceCaps.ContainsKey("bread"));
        if (path == "trade") Assert.Equal(.03, s.Policies.CustomsRate);
        if (path == "craft") Assert.Equal(.02, s.Policies.GuildRate);
        var replay = SimulationTests.City();
        foreach (var c in s.CommandLog) CommandHandler.Execute(replay, c.Command);
        Assert.Equal(s.Treasury, replay.Treasury);
        Assert.Equal(s.Buildings.Count, replay.Buildings.Count);
        Assert.True(s.Treasury <= treasury);
    }
}
