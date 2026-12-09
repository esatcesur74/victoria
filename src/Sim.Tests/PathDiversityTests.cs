using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Events;
using Sim.Population;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class PathDiversityTests
{
    [Fact]
    public void SettledExportsReduceNextForeignQuoteWithoutExtraRandomDraws()
    {
        var sold = SimulationTests.City(); var quiet = sold.Copy();
        var route = sold.Routes.First(r => r.Prices.ContainsKey("wheat"));
        route.SettledVolumes["wheat"] = 100;
        new Sim.Trade.TradeSystem().Step(sold);
        new Sim.Trade.TradeSystem().Step(quiet);
        Assert.True(route.CurrentPrices["wheat"] < quiet.Routes.First(r => r.Id == route.Id).CurrentPrices["wheat"]);
        Assert.Equal(sold.Random.NextDouble(), quiet.Random.NextDouble());
    }

    [Fact]
    public void AddedSupplyCanOpenExportDemandBelowCurrentLocalPrice()
    {
        var s = SimulationTests.City(); s.Routes.Clear();
        s.Defs.Methods["test_export_method"] = new() { Id = "test_export_method", Outputs = new() { ["raisins"] = 21 } };
        var b = new BuildingDef { Id = "test_export", ProductionMethods = ["test_export_method"] };
        s.Routes.Add(new() { Id = "test_route", Sea = false, OwnerId = s.Owners.First(o => o.Type == "merchant").Id, Millet = "muslim", Capacity = 1000, ExportGoods = ["raisins"], Prices = new() { ["raisins"] = 12.5 }, CurrentPrices = new() { ["raisins"] = 12.5 } });
        s.Market["raisins"].Buy = s.Market["raisins"].Sell = 0;
        Assert.InRange(InvestmentSystem.Forecast(s, b).Profit, 1, 377);
    }

    [Fact]
    public void RepeatedManagedRunsRemainIdenticalWithTrainingAndFiscalLedgers()
    {
        var a = SimulationTests.City(); var b = SimulationTests.City();
        var pa = new Sim.Cli.HeadlessPolicy("trade"); var pb = new Sim.Cli.HeadlessPolicy("trade");
        pa.Initialize(a); pb.Initialize(b);
        for (var i = 0; i < 200; i++)
        {
            pa.BeforeWeek(a); pb.BeforeWeek(b); a.Paused = b.Paused = false;
            Assert.Equal(new TickRunner().Advance(a), new TickRunner().Advance(b));
        }
        Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
    }

    [Theory]
    [InlineData(2, "B021220BA5060C58B2AF4BD757A138C3139EA3A994279582B0138041AD8A5853")]
    [InlineData(5, "56F77FC1EE6E06FD26ACBCE4C792FD80A6CDCDA51581DA74BE0940002021820C")]
    [InlineData(5, "50CA1DF6B89C109505B7526FF5026F8EC6EC47A3E5DE91E2D02E8F104CB66994")]
    [InlineData(5, "F76DE685E16A7BE85369A3084CE8314B905CF1389FB48AE2BE8C76A571F8AAA1")]
    [InlineData(5, "E7720E7AE4A2D67C0623AFA9FF9A8F965B3A2AEAA9F235D7877E133440DA0294")]
    public void PreviousContentSaveMigratesPricesAndCheckpointWithoutAcceptingUnknownContent(int version, string fingerprint)
    {
        var s = SimulationTests.City();
        s.DefinitionFingerprint = fingerprint;
        s.Market["cloth"].Price = 4;
        s.ReviewCheckpointJson = null;
        Sim.Politics.GovernanceSystem.Checkpoint(s);
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            File.WriteAllText(path, "{\"version\":" + version + ",\"state\":" + JsonSerializer.Serialize(s, Definitions.Json) + "}");
            var loaded = SaveGame.Read(s.Defs, path);
            Assert.Equal(s.Defs.Fingerprint, loaded.DefinitionFingerprint);
            Assert.Equal(75, loaded.Market["cloth"].Price);
            loaded.Dismissed = true; Sim.Politics.GovernanceSystem.RestoreReview(loaded);
            Assert.Equal(s.Defs.Fingerprint, loaded.DefinitionFingerprint);
            s.DefinitionFingerprint = "unknown";
            File.WriteAllText(path, "{\"version\":" + version + ",\"state\":" + JsonSerializer.Serialize(s, Definitions.Json) + "}");
            Assert.Throws<InvalidDataException>(() => SaveGame.Read(s.Defs, path));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void UnbuiltDriedFruitCanForecastDemandFromOpenExportRoutes()
    {
        var s = SimulationTests.City(); s.Routes.Clear();
        s.Routes.Add(new() { Id = "test_export", Sea = false, OwnerId = s.Owners.First(o => o.Type == "merchant").Id, Millet = "muslim", Capacity = 1000, ExportGoods = ["raisins"], Prices = new() { ["raisins"] = 100 }, CurrentPrices = new() { ["raisins"] = 100 } });
        s.Market["raisins"].Buy = s.Market["raisins"].Sell = 0;
        s.Market["grapes"].Sell = 100;
        s.Market["grapes"].PreviousSell = s.Market["grapes"].PreviousBuy = 100;
        var recipe = s.Defs.Buildings["raisin_dryer"];
        Assert.True(InvestmentSystem.Forecast(s, recipe).Profit > 0);
        s.Routes[0].ClosedFrom = 1600; s.Routes[0].ClosedThrough = 1700;
        Assert.True(InvestmentSystem.Forecast(s, recipe).Profit < 0);
    }

    [Fact]
    public void ForecastDiscountsUnsoldOutputShortagesAndActualWages()
    {
        var s = SimulationTests.City(); var b = s.Defs.Buildings["bakery"];
        s.Market["bread"].Buy = 10000; s.Market["bread"].Sell = 0;
        s.Market["flour"].PreviousBuy = 100; s.Market["flour"].PreviousSell = 100;
        var healthy = InvestmentSystem.Forecast(s, b).Profit;
        s.Market["bread"].Buy = 0;
        Assert.True(InvestmentSystem.Forecast(s, b).Profit < healthy);
        s.Market["bread"].Buy = 10000; s.Market["flour"].PreviousSell = 0;
        Assert.True(InvestmentSystem.Forecast(s, b).Profit < healthy);
    }

    [Fact]
    public void StaffingAllowsPartlyOccupiedExpansionWithoutReservingEveryNominalJob()
    {
        var s = SimulationTests.City(); s.Buildings.Clear(); s.Pops.Clear();
        s.Defs.Buildings["test_workshop"] = new() { Id = "test_workshop", Workforce = new() { ["hamal"] = 10 } };
        s.Defs.Buildings["blocked_workshop"] = new() { Id = "blocked_workshop", Workforce = new() { ["hamal"] = 10, ["esnaf_ustasi"] = 10 } };
        s.Pops.Add(new() { Profession = "hamal", Size = 25, WorkerRatio = .4 });
        s.Buildings.Add(new() { DefId = "blocked_workshop", Level = 10 });
        Assert.True(InvestmentSystem.CanStaff(s, "test_workshop"));
        s.Pops[0].Size = 1; Assert.False(InvestmentSystem.CanStaff(s, "test_workshop"));
    }

    [Fact]
    public void InvestorRetainsRankedAlternativesWithUniqueIdentifiers()
    {
        var s = SimulationTests.City(); s.Week = 3;
        foreach (var m in s.Market.Values) { m.Buy = 10000; m.PreviousBuy = 100; m.PreviousSell = 100; }
        foreach (var owner in s.Owners) owner.Cash = 1000000;
        new InvestmentSystem().Step(s);
        var proposals = s.Applications.GroupBy(a => a.OwnerId).First();
        Assert.InRange(proposals.Count(), 2, 4);
        Assert.Equal(s.Applications.Count, s.Applications.Select(a => a.Id).Distinct().Count());
        var millet = s.Owners.First(o => o.Id == proposals.Key).Millet;
        Assert.Equal(proposals.OrderByDescending(a => a.ExpectedProfit / a.Cost * s.Defs.Millets[millet].InvestmentWeights.GetValueOrDefault(a.BuildingId, 1)).Select(a => a.Id), proposals.Select(a => a.Id));
    }

    [Theory]
    [InlineData("irgat", "ciftci", 13)] [InlineData("irgat", "hamal", 13)]
    [InlineData("irgat", "kalfa_cirak", 26)] [InlineData("kalfa_cirak", "esnaf_ustasi", 104)]
    public void TrainingHasDelayAndConservesPeople(string source, string target, int weeks)
    {
        var s = SimulationTests.City(); s.Buildings.Clear(); s.Pops.Clear(); s.Applications.Clear();
        s.Defs.Buildings["training_work"] = new() { Id = "training_work", Workforce = new() { [target] = 10 } };
        s.Buildings.Add(new() { DefId = "training_work", Wage = 30 });
        s.Pops.Add(new() { Id = "source", Profession = source, Millet = "muslim", Size = 100 });
        for (var i = 0; i < weeks - 1; i++) WorkforceTransitions.Step(s);
        Assert.Single(s.Pops);
        WorkforceTransitions.Step(s);
        Assert.Contains(s.Pops, p => p.Profession == target && p.Size > 0);
        Assert.Equal(100, s.Population);
    }

    [Fact]
    public void GuildGateStopsApprenticeship()
    {
        var s = SimulationTests.City(); s.Estates["loncalar"].Satisfaction = 20;
        s.Pops.Clear();
        s.Pops.Add(new() { Profession = "kalfa_cirak", Size = 100, Millet = "muslim" });
        for (var i = 0; i < 110; i++) WorkforceTransitions.Step(s);
        Assert.All(s.Pops, p => Assert.Equal(0, p.TrainingWeeks));
    }

    [Fact]
    public void FractionalMortalityDoesNotKillOnePersonPerSmallCohortPerShock()
    {
        var s = SimulationTests.City(); s.Pops.Clear(); s.Pops.Add(new() { Size = 10 });
        using var effect = JsonDocument.Parse("{\"remove_pop_pct\":0.01}");
        for (var i = 0; i < 5; i++) EventEngine.Apply(s, effect.RootElement);
        Assert.Equal(10, s.Population);
        Assert.True(s.Pops[0].DemographicRemainder < 0);
    }

    [Fact]
    public void DemographyCarriesFractionsAndMigrationRespondsInsideOldDeadBand()
    {
        var s = SimulationTests.City(); s.Buildings.Clear(); s.Pops.Clear();
        s.Pops.Add(new() { Profession = "tuccar", Millet = "muslim", Size = 1000, BasicFulfillment = .7, DailyFulfillment = .7, Income = 200, Expense = 100 });
        for (var i = 0; i < 52; i++) new PopulationSystem().Step(s);
        Assert.True(s.Pops[0].Births > 0); Assert.True(s.Pops[0].Deaths > 0);
        Assert.True(s.Pops[0].MigrationRemainder > 0 || s.Population > 1000);
    }

    [Fact]
    public void SaveContinuationPreservesFiscalTrainingAndFractionalFlows()
    {
        var s = SimulationTests.City(); s.TaxableRevenueYear = 123.5; s.InspectionFindings = 2;
        s.Pops[0].TrainingWeeks = 8; s.Pops[0].DemographicRemainder = -.45;
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            SaveGame.Write(s, path); var loaded = SaveGame.Read(s.Defs, path);
            Assert.Equal(JsonSerializer.Serialize(s, Definitions.Json), JsonSerializer.Serialize(loaded, Definitions.Json));
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData("cotton_spinner")] [InlineData("weaver")] [InlineData("soapworks")] [InlineData("raisin_dryer")] [InlineData("fig_dryer")]
    public void RecalibratedChainsCanCoverInputsAndWagesAtBasePrices(string id)
    {
        var s = SimulationTests.City(); var b = s.Defs.Buildings[id];
        var recipe = s.Defs.Methods[b.ProductionMethods[0]];
        var margin = recipe.Outputs.Sum(o => o.Value * s.Defs.Goods[o.Key].BasePrice) - recipe.Inputs.Sum(i => i.Value * s.Defs.Goods[i.Key].BasePrice) - b.Workforce.Sum(w => w.Value * s.Defs.Professions[w.Key].BaseWage);
        Assert.True(margin > 0);
        foreach (var m in s.Market.Values) { m.Buy = 10000; m.PreviousBuy = 100; m.PreviousSell = 100; }
        Assert.True(InvestmentSystem.Forecast(s, b).Profit > 0);
    }
}
