using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// The construction start: scarce money, works that move the market, funders who want something
// back, and decisions that cannot be undone.
public class CityWorksTests
{
    private static readonly string Root = Path.Combine(AppContext.BaseDirectory, "data");

    private static SimState Plain(ulong seed = 1, string city = "izmir_1600") => SimState.Create(Definitions.Load(Root, city), seed);

    private static SimState Made(ulong seed = 1)
    {
        var s = Plain(seed);
        CommandHandler.Execute(s, new("construction_start"));
        return s;
    }

    private static void Run(SimState s, int weeks)
    {
        var runner = new TickRunner();
        for (var i = 0; i < weeks && !s.GameOver; i++)
        {
            if (s.PendingEvent is not null) CommandHandler.Execute(s, new("event_option", Value: 0));
            s.Paused = false;
            runner.Advance(s);
        }
    }

    private static void Refused(SimState s, PlayerCommand c) => Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, c));

    [Fact]
    public void WithoutTheStartNothingChanges()
    {
        var s = Plain();
        var treasury = s.Treasury;
        Refused(s, new("build", "water_mill", Choice: "city"));
        Run(s, 60);
        Assert.False(s.Works.Enabled);
        Assert.Empty(s.Works.Projects);
        Assert.Empty(s.Works.Shifts);
        Assert.Equal("", s.Works.Quay);
        Assert.True(treasury > CityWorks.OpeningTreasury);
    }

    [Fact]
    public void TheStartIsOnlyForANewIzmirGame()
    {
        Refused(Plain(city: "venice_1600"), new("construction_start"));
        var late = Plain();
        Run(late, 1);
        Refused(late, new("construction_start"));
        Refused(Made(), new("construction_start"));
    }

    [Fact]
    public void MoneyStaysScarceInTheFirstYearAndWagesArePaid()
    {
        foreach (var seed in new ulong[] { 1, 2, 3 })
        {
            var s = Made(seed);
            Assert.Equal(CityWorks.OpeningTreasury, s.Treasury);
            Run(s, 52);
            Assert.InRange(s.Treasury, 0, 80_000);
            Assert.True(s.PublicArrears < 1);
        }
    }

    [Fact]
    public void TheCityPaysAndTheMillGrowsWhenTheWorkIsDone()
    {
        var s = Made();
        var before = s.Treasury;
        var people = s.Population;
        CommandHandler.Execute(s, new("build", "water_mill", Choice: "city"));
        var work = Assert.Single(s.Works.Projects);
        Assert.Equal(before - work.Cost, s.Treasury);
        var mill = s.Buildings.Single(b => b.Id == work.BuildingId);
        Run(s, work.Due - 1);
        Assert.False(work.Done);
        Run(s, 1);
        Assert.True(work.Done);
        Assert.Equal(work.Levels, mill.Level);
        Assert.Equal(0, mill.ConstructionWeeks);
        Assert.True(s.Population > people);
    }

    [Fact]
    public void ShortagesAreKnownBeforeTheFirstWeekAndLookingChangesNothing()
    {
        var s = Made();
        var before = JsonSerializer.Serialize(s, Definitions.Json);
        var first = s.Works.Shortages(s)[0];
        Assert.Equal(("flour", "water_mill"), (first.Good, first.DefId));
        Assert.Null(s.Works.Blocker(s, "water_mill", "city"));
        Assert.Equal(before, JsonSerializer.Serialize(s, Definitions.Json));
    }

    [Fact]
    public void OtherFundersSpendTheirOwnMoneyAndMerchantsAreFaster()
    {
        foreach (var funder in new[] { "merchants", "vakif" })
        {
            var s = Made();
            var owner = s.Owners.Single(o => o.Id == CityWorks.OwnerOf(funder));
            var (treasury, cash) = (s.Treasury, owner.Cash);
            CommandHandler.Execute(s, new("build", "wheat_farm", Choice: funder));
            Assert.Equal(treasury, s.Treasury);
            Assert.Equal(cash - s.Works.Projects[0].Cost, owner.Cash);
        }
        var plan = CityWorks.Plan("water_mill")!;
        Assert.True(new CityWorks().WeeksFor(plan, "merchants") < new CityWorks().WeeksFor(plan, "city"));
    }

    [Fact]
    public void OrdersThatCannotWorkAreRefusedWithTheReason()
    {
        var s = Made();
        // No yarn is spun in the city yet, so a weaver would stand idle.
        Assert.Contains("yarn", s.Works.Blocker(s, "weaver", "city"));
        Refused(s, new("build", "weaver", Choice: "city"));
        Refused(s, new("build", "water_mill", Choice: "sultan"));
        Refused(s, new("build", "coffeehouse", Choice: "city"));
        s.Treasury = 100;
        Assert.Contains("treasury", s.Works.Blocker(s, "water_mill", "city"));
        s.Treasury = 100_000;
        CommandHandler.Execute(s, new("build", "water_mill", Choice: "city"));
        Refused(s, new("build", "water_mill", Choice: "city"));
        CommandHandler.Execute(s, new("build", "wheat_farm", Choice: "city"));
        Assert.Contains("crews", s.Works.Blocker(s, "barley_farm", "city"));
    }

    [Fact]
    public void EveryWorkMakesTheNextOneDearer()
    {
        var s = Made();
        var mill = CityWorks.Plan("water_mill")!;
        var farm = CityWorks.Plan("wheat_farm")!;
        var (firstMill, firstFarm) = (s.Works.CostOf(mill), s.Works.CostOf(farm));
        CommandHandler.Execute(s, new("build", "water_mill", Choice: "city"));
        Assert.True(s.Works.CostOf(farm) > firstFarm);
        Assert.True((double)s.Works.CostOf(mill) / firstMill > (double)s.Works.CostOf(farm) / firstFarm);
    }

    [Fact]
    public void AMillMovesTheShortageToWheat()
    {
        var with = Made();
        var without = Made();
        CommandHandler.Execute(with, new("build", "water_mill", Choice: "city"));
        Run(with, 30); Run(without, 30);
        Assert.True(with.Market["wheat"].Fulfillment < without.Market["wheat"].Fulfillment - .1);
        var wheat = with.Works.Shortages(with).First(x => x.Makes == "wheat");
        Assert.Equal("wheat_farm", wheat.DefId);
        Assert.True(wheat.After > wheat.Before);
    }

    [Fact]
    public void ALosingWorkshopShortensItsShiftInsteadOfSinkingForEver()
    {
        var s = Made();
        Run(s, 104);
        var bakery = s.Buildings.First(b => b.DefId == "bakery");
        Assert.True(s.Works.Shift(bakery.Id) < 1);
        Assert.True(s.Works.Shift(bakery.Id) >= CityWorks.ShortestShift);
        Assert.True(bakery.Cash > -60_000, $"bakery cash {bakery.Cash}");
    }

    [Fact]
    public void TheQuayIsGivenOnceAndShutsTheOthersOut()
    {
        var s = Made();
        Refused(s, new("quay", Choice: "venice"));
        Run(s, CityWorks.QuayOpens);
        Assert.Contains(Prompts.All(s), p => p.Key == "works-quay");
        CommandHandler.Execute(s, new("quay", Choice: "venice"));
        Refused(s, new("quay", Choice: "amsterdam"));
        Assert.DoesNotContain(Prompts.All(s), p => p.Key == "works-quay");
        Assert.True(s.Works.Shuts("amsterdam"));
        Assert.False(s.Works.Shuts("venice"));
        Assert.All(s.Modifiers.Where(m => m.Id.StartsWith("quay_")), m => Assert.Equal(int.MaxValue, m.ExpiresWeek));
        Assert.True(s.Works.Opinion(s.Week, "loncalar") < 0);
        Assert.Contains("for good", s.Focus.Blocker(s, s.Focus.Get("liman_hollanda")) ?? "");
    }

    [Fact]
    public void LeavingTheQuayUndecidedClosesItToo()
    {
        var s = Made();
        Run(s, CityWorks.QuayCloses);
        Assert.Equal("open", s.Works.Quay);
        Refused(s, new("quay", Choice: "local"));
    }

    private static SimState Claiming(string funder)
    {
        var s = Made();
        s.Works.Claims.Add(new() { Funder = funder, Opens = 0, Deadline = CityWorks.ClaimWeeks });
        return s;
    }

    [Fact]
    public void AGrantedClaimIsPermanent()
    {
        var vakif = Claiming("vakif");
        CommandHandler.Execute(vakif, new("works_claim", "vakif", Choice: "concede"));
        Refused(vakif, new("price_cap", "bread"));
        Refused(vakif, new("works_claim", "vakif", Choice: "refuse"));
        Run(vakif, 3);
        Assert.Equal(vakif.Defs.Goods["bread"].BasePrice, vakif.Policies.PriceCaps["bread"]);

        var merchants = Claiming("merchants");
        CommandHandler.Execute(merchants, new("works_claim", "merchants", Choice: "concede"));
        Assert.All(merchants.Buildings.Where(b => b.OwnerId == "merchant" && merchants.Defs.Buildings[b.DefId].Sector == "food"),
            b => Assert.Equal(int.MaxValue, b.TaxExemptUntil));
    }

    [Fact]
    public void ARefusedFunderHoldsAGrudgeAndStopsPaying()
    {
        var s = Claiming("merchants");
        CommandHandler.Execute(s, new("works_claim", "merchants", Choice: "refuse"));
        Assert.Equal(-12, s.Works.Opinion(s.Week, "tuccarlar"));
        Assert.Contains("quarrel", s.Works.Blocker(s, "wheat_farm", "merchants"));
        Assert.Null(s.Works.Blocker(s, "wheat_farm", "city"));
        Assert.Equal(0, s.Works.Opinion(CityWorks.GrudgeWeeks, "tuccarlar"));
    }

    [Fact]
    public void SilenceGrantsTheClaim()
    {
        var s = Claiming("city");
        Run(s, CityWorks.ClaimWeeks);
        Assert.Equal("concede", s.Works.Claims[0].Answer);
        Assert.True(s.Works.GuildShares);
    }

    [Fact]
    public void LeaningOnOneFunderTurnsTheOthersAgainstIt()
    {
        var s = Made();
        for (var i = 0; i < 3; i++) s.Works.Projects.Add(new() { DefId = "wheat_farm", Funder = "merchants", Done = true });
        Assert.Equal("merchants", s.Works.Dominant());
        Assert.Equal(3 * CityWorks.InfluencePerWork, s.Works.Influence("tuccarlar"));
        Assert.True(s.Works.Opinion(0, "loncalar") < 0);
        for (var i = 0; i < 3; i++) s.Works.Projects.Add(new() { DefId = "wheat_farm", Funder = "vakif", Done = true });
        Assert.Equal("", s.Works.Dominant());
    }

    [Fact]
    public void TasksLeadThroughTheFirstYearAndNeglectIsPunished()
    {
        var s = Made();
        Assert.Equal("start", s.Works.CurrentTask!.Id);
        CommandHandler.Execute(s, new("build", "water_mill", Choice: "merchants"));
        Run(s, 1);
        Assert.Equal("finish", s.Works.CurrentTask!.Id);
        CommandHandler.Execute(s, new("build", "wheat_farm", Choice: "city"));
        Run(s, 13);
        Assert.Equal("quay", s.Works.CurrentTask!.Id);
        CommandHandler.Execute(s, new("quay", Choice: "local"));
        // Istanbul's share is checked in the week after the year closes.
        Run(s, 39);
        Assert.Null(s.Works.CurrentTask);

        var idle = Made();
        Run(idle, 52);
        Assert.True(idle.Reputation < s.Reputation);
        Assert.True(idle.Works.NeglectUntil > idle.Week || idle.Works.Shortages(idle).All(x => x.Met >= CityWorks.SevereLine));
    }

    [Fact]
    public void AManualGranaryOrderIsKept()
    {
        var s = Made();
        var w = s.Warehouses.First(x => x.OwnerId == "state" && x.Stock.GetValueOrDefault("wheat") > 0);
        CommandHandler.Execute(s, new("warehouse_sell", w.Id, 7, "wheat"));
        Run(s, 3);
        Assert.Equal(7, w.SellOrders["wheat"]);
    }

    [Fact]
    public void ASavedGameContinuesTheSameWay()
    {
        var s = Made();
        CommandHandler.Execute(s, new("build", "water_mill", Choice: "vakif"));
        Run(s, 20);
        CommandHandler.Execute(s, new("quay", Choice: "amsterdam"));
        var path = Path.Combine(Path.GetTempPath(), $"works-{Guid.NewGuid():N}.json");
        SaveGame.Write(s, path);
        var copy = SaveGame.Read(Definitions.Load(Root, "izmir_1600"), path);
        File.Delete(path);
        Run(s, 40); Run(copy, 40);
        Assert.Equal(JsonSerializer.Serialize(s.Works), JsonSerializer.Serialize(copy.Works));
        Assert.Equal(s.Treasury, copy.Treasury);
        Assert.Equal(s.Population, copy.Population);
    }
}
