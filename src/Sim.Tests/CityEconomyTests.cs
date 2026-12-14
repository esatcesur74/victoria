using Sim.Core;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class CityEconomyTests
{
    [Fact]
    public void LocalServicesCarryUnpaidCostsAndRecoverWhenReceiptsReturn()
    {
        var s = SimulationTests.City();
        var city = s.Cities["istanbul"];
        city.Treasury = 5;
        city.PayServices(s);
        Assert.Equal(36, city.LastServiceCost);
        Assert.Equal(31, city.ServiceDebt);
        Assert.Equal(0, city.Treasury);
        Assert.Equal(58, city.Support);
        city = s.Copy().Cities["istanbul"];
        city.Treasury = 100;
        Assert.NotNull(city.ExpansionBlocker(s));
        city.PayServices(s);
        Assert.Equal(33, city.Treasury);
        Assert.Equal(0, city.ServiceDebt);
        Assert.Equal(67, city.LastServicePayment);
    }

    [Fact]
    public void EvenFullyExpandedBakeriesFaceSeasonalReplacementCosts()
    {
        var s = SimulationTests.City();
        var city = s.Cities["istanbul"];
        city.Supply *= 1.331;
        city.WorkshopCapacity *= 1.331;
        var prices = new List<double>();
        for (; s.Week < 520; s.Week++)
        {
            city.Step(s);
            if (s.Week >= 468) prices.Add(city.Goods["bread"].Price);
        }
        Assert.True(prices[12] > prices[38]);
        Assert.All(prices, price => Assert.InRange(price, 2.5, 17.5));
    }

    [Fact]
    public void ProducersSlowDownBeforeExcessInventoryPermanentlyDepressesPrices()
    {
        var s = SimulationTests.City();
        var town = Town(s);
        town.NeedPerResident = .1;
        town.Supply = 80;
        town.WorkshopCapacity = 30;
        for (; s.Week < 104; s.Week++) town.Step(s);
        var good = town.Goods["bread"];
        Assert.InRange(good.Stock, 10, 20);
        Assert.InRange(good.Price, 6, 10);
        Assert.Equal(0, town.Shortfall);
        Assert.True(good.Output < town.WorkshopCapacity);
        var prior = good.Price;
        town.Supply = 0;
        town.Goods["wheat"].Stock = 0;
        town.Step(s);
        Assert.Equal(10, good.Sold);
        town.Step(s);
        Assert.True(good.Price > prior);
        Assert.True(town.Shortfall > 0);
    }

    [Fact]
    public void RegionalAccountsResumeMidProjectAndKeepOnlyThirteenWeeks()
    {
        var s = SimulationTests.City();
        s.Cities.Clear(); // A save from before regional accounts.
        var path = Path.GetTempFileName();
        try
        {
            Sim.Save.SaveGame.Write(s, path);
            s = Sim.Save.SaveGame.Read(s.Defs, path);
            Assert.Equal(3, s.Cities.Count);
            CommandHandler.Execute(s, new("city_expand", "bursa"));
            CommandHandler.Execute(s, new("city_tax", "selanik", Choice: "levy"));
            var statistics = new StatisticsSystem();
            for (; s.Week < 7; s.Week++) statistics.Step(s);
            Sim.Save.SaveGame.Write(s, path);
            var resumed = Sim.Save.SaveGame.Read(s.Defs, path);
            for (; s.Week < 26; s.Week++, resumed.Week++)
            {
                statistics.Step(s);
                statistics.Step(resumed);
            }
            Assert.Equal(1, resumed.Cities["bursa"].Expansions);
            Assert.Equal("levy", resumed.Cities["selanik"].Policy);
            foreach (var (id, city) in resumed.Cities)
            {
                Assert.Equal(13, city.History.Count);
                Assert.Equal(13, city.History.First().Week);
                Assert.Equal(s.Cities[id].History, city.History);
                Assert.Equal(s.Cities[id].Treasury, city.Treasury);
                Assert.Equal(s.Cities[id].Goods[city.Product].Stock, city.Goods[city.Product].Stock);
            }
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void SalonicaStockpilesWoolClothBeforePeakWinterDemand()
    {
        var s = SimulationTests.City();
        var town = s.Cities["selanik"];
        s.Week = 26;
        town.Step(s);
        Assert.Equal(24, town.Goods["aba"].Demand, 6);
        Assert.Equal(16, town.Goods["aba"].Stock, 6);
        s.Week = 52;
        town.Step(s);
        Assert.Equal(36, town.Goods["aba"].Demand, 6);
        Assert.Equal(0, town.Shortfall);
        Assert.Equal(1.5 * town.Goods["aba"].Output, town.Goods["wool"].Used, 6);
        Assert.Equal(0, s.Cities["bursa"].Turnover);
    }

    [Fact]
    public void BursaUsesLocalSilkAndReservesWhenThePersianRouteCloses()
    {
        var s = SimulationTests.City();
        var bursa = s.Cities["bursa"];
        bursa.Goods["raw_silk"].Stock = 0;
        bursa.Step(s);
        var open = bursa.Goods["silk_cloth"].Output;
        s.Week = 156;
        bursa.Goods["raw_silk"].Stock = 0;
        bursa.Step(s);
        Assert.Equal(open * .6, bursa.Goods["silk_cloth"].Output, 6);
        Assert.True(bursa.Shortfall > 0);
        bursa.Goods["raw_silk"].Stock = 100;
        bursa.Step(s);
        Assert.Equal(bursa.WorkshopCapacity, bursa.Goods["silk_cloth"].Output, 6);
        Assert.True(bursa.Goods["raw_silk"].Stock < 100);
        s.Week = 676;
        Assert.False(bursa.SupplyInterrupted(s));
    }

    [Fact]
    public void CapitalOnlyAddsTheUnfilledIzmirQuotaToLocalBakeryDemand()
    {
        var s = SimulationTests.City();
        s.IstanbulWheatShortfall = 15;
        s.IstanbulWheatStock = 25;
        new StatisticsSystem().Step(s);
        var capital = s.Cities["istanbul"];
        Assert.Equal(315, capital.Goods["bread"].Demand);
        Assert.Equal(315, capital.Goods["bread"].Sold);
        Assert.Equal(25, s.IstanbulWheatStock);
        var balance = capital.Treasury;
        CityEconomy.EnsureCities(s);
        Assert.Equal(balance, s.Cities["istanbul"].Treasury);
        Assert.Empty(SimulationTests.City(true).Cities);
    }

    [Fact]
    public void InvestmentIsLocalAndCompletesAfterThirteenRunningWeeks()
    {
        var s = SimulationTests.City();
        var city = s.Cities["a"] = Town(s);
        city.Treasury = 1200;
        city.NeedPerResident = .1;
        CommandHandler.Execute(s, new("city_expand", "a"));
        Assert.Equal(0, city.Treasury);
        Assert.Throws<InvalidOperationException>(() => city.Expand(s));
        Assert.False(new TickRunner().Advance(s));
        Assert.Equal(0, city.Turnover);
        for (; s.Week < 12; s.Week++) city.Step(s);
        Assert.Equal(10, city.WorkshopCapacity);
        s = s.Copy();
        s.Paused = false;
        Assert.True(new TickRunner().Advance(s));
        Assert.Equal(11, s.Cities["a"].WorkshopCapacity);
        Assert.Equal(1, s.Cities["a"].Expansions);
    }

    [Fact]
    public void LocalTaxPolicyTradesRevenueForSupportWithoutChargingIzmir()
    {
        var s = SimulationTests.City();
        var cash = s.Treasury;
        var a = s.Cities["a"] = Town(s);
        var b = s.Cities["b"] = Town(s);
        CommandHandler.Execute(s, new("city_tax", "a", Choice: "levy"));
        CommandHandler.Execute(s, new("city_tax", "b", Choice: "relief"));
        Assert.Throws<InvalidOperationException>(() => a.SetPolicy(s, "balanced"));
        foreach (var c in new[] { a, b })
        {
            c.Turnover = 125;
            c.SettleTaxes();
            c.SettleTaxes();
        }
        Assert.Equal(520, a.Treasury);
        Assert.Equal(505, b.Treasury);
        Assert.True(a.Support < b.Support);
        Assert.Equal(cash, s.Treasury);
        s.Week = 13;
        a.SetPolicy(s, "balanced");
    }

    [Fact]
    public void LocalOrdersClearOnlyAgainstAvailableGoodsAndMovePricesIndependently()
    {
        var s = SimulationTests.City();
        var a = Town(s);
        var b = Town(s);
        a.NeedPerResident = b.NeedPerResident = .1;
        b.Goods["bread"].Stock = 20;
        foreach (var c in new[] { a, b })
        {
            c.Produce("winter");
            c.ClearMarket(s);
        }
        Assert.Equal(2.5, a.Shortfall);
        Assert.Equal(82.5, a.Turnover, 6);
        Assert.Equal(0, b.Shortfall);
        Assert.Equal(17.5, b.Goods["bread"].Stock);
        // Carryover releases 4 units alongside 7.5 fresh loaves. Wheat rose 10%, passing 2.5% through.
        Assert.Equal(Pricing.Target(10, 10, 11.5) * 1.025, b.Goods["bread"].Price, 8);
        Assert.Equal(10, s.Market["bread"].Price);
    }

    private static CityEconomy Town(SimState s)
    {
        var c = CityEconomy.Create(s, "Test", 100, 500, "wheat", "bread");
        c.Material = "wheat";
        c.Product = "bread";
        c.Supply = 20;
        c.WorkshopCapacity = 10;
        c.InputPerUnit = 2;
        return c;
    }

    [Fact]
    public void WorkshopsConsumeLocalMaterialsAndCarrySurplusAcrossSeasons()
    {
        var city = Town(SimulationTests.City());
        city.Produce("winter");
        Assert.Equal(7.5, city.Goods["bread"].Stock);
        Assert.Equal(0, city.Goods["wheat"].Stock);
        city.Produce("summer");
        Assert.Equal(5, city.Goods["wheat"].Stock);
        city.Produce("winter");
        Assert.Equal(0, city.Goods["wheat"].Stock);
        Assert.Equal(27.5, city.Goods["bread"].Stock);
    }

    [Fact]
    public void CitiesRetainIndependentAccountsAcrossCopies()
    {
        var s = SimulationTests.City();
        foreach (var id in new[] { "a", "b" })
            s.Cities.Add(id, CityEconomy.Create(s, id, 100, 500, "wheat", "bread"));
        var copy = s.Copy();
        copy.Cities["a"].Treasury -= 100;
        copy.Cities["a"].Goods["bread"].Price = 20;
        Assert.Equal(500, s.Cities["a"].Treasury);
        Assert.Equal(10, copy.Cities["b"].Goods["bread"].Price);
        Assert.Equal(10, copy.Market["bread"].Price);
        Assert.Equal(s.Treasury, copy.Treasury);
    }
}
