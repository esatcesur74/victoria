using Sim.Core;
using Sim.Economy;
using Sim.Events;
using Xunit;
namespace Sim.Tests;
public class DroughtTests
{
    [Fact]
    public void DroughtDrawDoesNotAdvanceTheEconomicRandomStream()
    {
        var state = SimulationTests.City();
        Assert.Contains("drought", state.Defs.Events.Keys);
        state.Defs.City.Events = ["drought"]; state.Week = 15;
        var random = state.Random.State; new EventEngine().Step(state);
        Assert.Equal(random, state.Random.State);
    }
    [Fact]
    public void AnnualDrawOccursBeforeHarvestAndOnlyOncePerYear()
    {
        var triggered = 0;
        for (ulong seed = 1; seed <= 80; seed++)
        {
            var s = SimState.Create(SimulationTests.Data(), seed); s.Defs.City.Events = ["drought"];
            s.Defs.Events["drought"].MtthMonths = .01;
            s.Week = 15; new EventEngine().Step(s);
            Assert.Equal("drought", s.PendingEvent); triggered++;
            EventEngine.Resolve(s, 0); s.Week = 19; new EventEngine().Step(s); Assert.Null(s.PendingEvent);
            s.Week = 67; new EventEngine().Step(s); Assert.Equal("drought", s.PendingEvent);
        }
        Assert.Equal(80, triggered);
    }
    [Fact]
    public void FarmDependenceScalesLossAndPricesAndOptionsDiffer()
    {
        var farm = SimulationTests.City(); var town = SimulationTests.City();
        town.Buildings.RemoveAll(b => b.MethodId.Length > 0 && town.Defs.Methods[b.MethodId].Outputs.Keys.Any(g => g is "wheat" or "barley"));
        foreach (var s in new[] { farm, town }) { s.Week = 16; s.PendingEvent = "drought"; EventEngine.Resolve(s, 0); }
        Assert.True(farm.Multiplier("harvest:wheat") < town.Multiplier("harvest:wheat"));
        Assert.True(farm.Multiplier("price:wheat") > town.Multiplier("price:wheat"));
        var imports = SimulationTests.City(); imports.PendingEvent = "drought"; EventEngine.Resolve(imports, 1);
        var relief = SimulationTests.City(); relief.PendingEvent = "drought"; EventEngine.Resolve(relief, 2);
        Assert.NotEqual(imports.Treasury, relief.Treasury);
        Assert.Contains(imports.Cargoes, c => c.GoodId == "wheat" && !c.Export);
    }
    [Fact]
    public void MissingGrainCausesProvisioningPenaltyButFullGranariesAvoidIt()
    {
        var empty = SimulationTests.City(); var stocked = SimulationTests.City();
        foreach (var w in empty.Warehouses) w.Stock.Clear();
        foreach (var w in stocked.Warehouses) { w.Capacity = 100000; w.Stock["wheat"] = 50000; }
        var reputation = stocked.Reputation;
        foreach (var state in new[] { empty, stocked }) { state.PendingEvent = "drought"; EventEngine.Resolve(state, 0); }
        Assert.True(empty.Reputation < reputation); Assert.Equal(reputation, stocked.Reputation);
        Assert.True(empty.Estates["koyluler"].EventOpinion < stocked.Estates["koyluler"].EventOpinion);
        Assert.Contains(stocked.Warehouses, w => w.SellOrders.GetValueOrDefault("wheat") > 0);
    }
    [Fact]
    public void DroughtReducesOneRealGrainHarvestAndLeavesOtherCropsAlone()
    {
        var a = SimulationTests.City(); a.Week = 16; var b = a.Copy();
        a.PendingEvent = "drought"; EventEngine.Resolve(a, 0);
        foreach (var state in new[] { a, b })
        {
            foreach (var w in state.Warehouses) { w.Stock.Clear(); w.ProducerLots.Clear(); w.Capacity = 10000000; }
            state.Week = 25; new ProductionSystem().Step(state); new HarvestSystem().Step(state);
        }
        Assert.True(a.Warehouses.Sum(w => w.Stock.GetValueOrDefault("wheat")) < b.Warehouses.Sum(w => w.Stock.GetValueOrDefault("wheat")));
        Assert.Equal(1, a.Multiplier("harvest:olive_oil")); Assert.Equal(1, a.Multiplier("harvest:cotton"));
    }
    [Fact]
    public void PurchasedGrainArrivesAfterFourWeeksAndReliefAfterThirteen()
    {
        foreach (var choice in new[] { 1, 2 })
        {
            var state = SimulationTests.City(); state.Week = 16; state.PendingEvent = "drought";
            EventEngine.Resolve(state, choice);
            var cargo = Assert.Single(state.Cargoes); var delay = choice == 1 ? 4 : 13;
            Assert.Equal(16 + delay, cargo.ArrivalWeek);
            state.Week = cargo.ArrivalWeek - 1; new Sim.Trade.TradeSystem().Step(state); Assert.False(cargo.Landed);
            state.Week++; new Sim.Trade.TradeSystem().Step(state); Assert.True(cargo.Landed);
            Assert.True(state.Routes.Single(r => r.Id == cargo.RouteId).ImportOffers["wheat"] >= cargo.Quantity);
        }
    }
    [Fact]
    public void HighValueCraftOutputReducesExposureEvenWithFewCraftJobs()
    {
        var farms = SimulationTests.City(); var diversified = SimulationTests.City();
        diversified.Buildings.Add(new() { Id = "textiles", DefId = "weaver", MethodId = "weaver_method", Level = 5 });
        foreach (var state in new[] { farms, diversified }) { state.PendingEvent = "drought"; EventEngine.Resolve(state, 0); }
        Assert.True(1 - diversified.Multiplier("harvest:wheat") < (1 - farms.Multiplier("harvest:wheat")) / 2);
    }
    [Fact]
    public void AnnualRiskVariesBySeedAndReplaysExactly()
    {
        var outcomes = new HashSet<bool>();
        for (ulong seed = 1; seed <= 80; seed++)
        {
            var a = SimState.Create(SimulationTests.Data(), seed); var b = a.Copy();
            foreach (var state in new[] { a, b }) { state.Defs.City.Events = ["drought"]; state.Week = 15; new EventEngine().Step(state); }
            outcomes.Add(a.PendingEvent is not null);
            Assert.Equal(a.PendingEvent, b.PendingEvent); Assert.Equal(a.Random.State, b.Random.State);
        }
        Assert.Equal(2, outcomes.Count);
    }
    [Fact]
    public void PriceShockAffectsMarketAndExpiresAfterHarvestSeason()
    {
        var a = SimulationTests.City(); var b = a.Copy();
        a.Week = b.Week = 16; a.PendingEvent = "drought"; EventEngine.Resolve(a, 0);
        foreach (var state in new[] { a, b }) { state.Market["wheat"].Buy = state.Market["wheat"].Sell = 100; new PriceSystem().Step(state); }
        Assert.True(a.Market["wheat"].Price > b.Market["wheat"].Price);
        a.Week = 26; new ModifierSystem().Step(a); Assert.Equal(1, a.Multiplier("harvest:wheat"));
        a.Week = 39; new ModifierSystem().Step(a); Assert.Equal(1, a.Multiplier("price:wheat"));
    }
    [Fact]
    public void PendingCrisisAndEffectsReplayAcrossSave()
    {
        var s = SimulationTests.City(); s.Week = 16; s.PendingEvent = "drought";
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        SimState restored;
        try { Sim.Save.SaveGame.Write(s, path); restored = Sim.Save.SaveGame.Read(s.Defs, path); }
        finally { File.Delete(path); }
        EventEngine.Resolve(s, 0); EventEngine.Resolve(restored, 0);
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(s, Sim.Data.Definitions.Json), System.Text.Json.JsonSerializer.Serialize(restored, Sim.Data.Definitions.Json));
        var first = new Sim.Cli.HeadlessPolicy("caretaker"); var second = new Sim.Cli.HeadlessPolicy("caretaker");
        for (var i = 0; i < 52; i++)
        {
            first.BeforeWeek(s); second.BeforeWeek(restored); s.Paused = restored.Paused = false;
            Assert.Equal(new TickRunner().Advance(s), new TickRunner().Advance(restored));
        }
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(s, Sim.Data.Definitions.Json), System.Text.Json.JsonSerializer.Serialize(restored, Sim.Data.Definitions.Json));
        s.Week = 130; new ModifierSystem().Step(s);
        Assert.Equal(1, s.Multiplier("harvest:wheat")); Assert.Equal(1, s.Multiplier("price:wheat"));
    }
}
