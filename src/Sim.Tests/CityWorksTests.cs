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
        Assert.True(treasury > CityWorks.OpeningTreasury);
    }

    [Fact]
    public void TheStartIsOnlyForANewGameInACityWithABuildingTable()
    {
        var elsewhere = Plain();
        elsewhere.CityId = "nowhere_1600";
        Refused(elsewhere, new("construction_start"));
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
        Assert.Contains("learn", s.Works.Blocker(s, "weaver", "city"));
        s.Works.Known.AddRange(CityWorks.Studies.Select(x => x.Id));
        Assert.Contains("yarn", s.Works.Blocker(s, "weaver", "city"));
        Refused(s, new("build", "weaver", Choice: "city"));
        Refused(s, new("build", "water_mill", Choice: "sultan"));
        Refused(s, new("build", "port", Choice: "city"));
        s.Treasury = 100;
        Assert.Contains("treasury", s.Works.Blocker(s, "water_mill", "city"));
        s.Treasury = 100_000;
        CommandHandler.Execute(s, new("build", "water_mill", Choice: "city"));
        Refused(s, new("build", "water_mill", Choice: "city"));
        CommandHandler.Execute(s, new("build", "wheat_farm", Choice: "city"));
        // The third order waits in the queue; only a full queue refuses.
        foreach (var def in new[] { "barley_farm", "bakery", "fishing_boat", "lumberyard" })
        {
            Assert.Null(s.Works.Blocker(s, def, "city"));
            CommandHandler.Execute(s, new("build", def, Choice: "city"));
        }
        Assert.Contains("crews", s.Works.Blocker(s, "quarry", "city"));
        s.Owners.First(o => o.Id == "merchant").Cash = s.Works.CostOf(CityWorks.Plan("quarry")!) + 10;
        s.Works.Projects.RemoveAt(5);
        Assert.Contains("grain", s.Works.Blocker(s, "quarry", "merchants"));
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
        Assert.Equal(vakif.Defs.Goods["bread"].BasePrice * CityWorks.CeilingFactor, vakif.Policies.PriceCaps["bread"]);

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
        // The scholars study by themselves as well; the task waits for the governor's own choice.
        Assert.NotEqual("", s.Works.Studying);
        Assert.Equal("study", s.Works.CurrentTask!.Id);
        CommandHandler.Execute(s, new("study", s.Works.Studying == "kilns" ? "dairy" : "kilns"));
        Run(s, 1);
        Assert.Equal("abroad", s.Works.CurrentTask!.Id);
        s.Treasury += 5_000;
        CommandHandler.Execute(s, new("abroad", "venice", Choice: "gift"));
        CommandHandler.Execute(s, new("abroad", "venice", 1, "order:iron"));
        CommandHandler.Execute(s, new("law", Choice: $"propose:{CityWorks.AllLaws.First(l => s.Works.LawBlocker(s, l.Id) is null).Id}"));
        CommandHandler.Execute(s, new("rival", "aleppo", Choice: "truce"));
        Run(s, 1);
        Assert.Equal("remit", s.Works.CurrentTask!.Id);
        // Istanbul's share is checked in the week after the year closes.
        Run(s, 37);
        Assert.Null(s.Works.CurrentTask);

        var idle = Made();
        Run(idle, 40);
        // The warning comes weeks before the blame, and one order ends it.
        if (idle.Works.Neglected(idle) is { } left) Assert.Equal(11, left);
        Run(idle, 12);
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
        CommandHandler.Execute(s, new("abroad", "london", 2, "order:tools"));
        var path = Path.Combine(Path.GetTempPath(), $"works-{Guid.NewGuid():N}.json");
        SaveGame.Write(s, path);
        var copy = SaveGame.Read(Definitions.Load(Root, "izmir_1600"), path);
        File.Delete(path);
        Run(s, 40); Run(copy, 40);
        Assert.Equal(JsonSerializer.Serialize(s.Works), JsonSerializer.Serialize(copy.Works));
        Assert.Equal(s.Treasury, copy.Treasury);
        Assert.Equal(s.Population, copy.Population);
    }

    [Fact]
    public void AnOrderInTheQueueCanBeTakenBackWithItsMoney()
    {
        var s = Made();
        s.Treasury = 100_000;
        foreach (var def in new[] { "water_mill", "wheat_farm" }) CommandHandler.Execute(s, new("build", def, Choice: "city"));
        var (before, buildings) = (s.Treasury, s.Buildings.Count);
        CommandHandler.Execute(s, new("build", "quarry", Choice: "city"));
        Assert.DoesNotContain(s.Works.Working, p => p.DefId == "quarry");
        CommandHandler.Execute(s, new("build_cancel", "quarry"));
        Assert.Equal(before, s.Treasury);
        Assert.Equal(buildings, s.Buildings.Count);
        Refused(s, new("build_cancel", "water_mill"));
        Refused(s, new("build_cancel", "bakery"));
    }

    [Fact]
    public void AnotherCrewStartsTheWaitingOrderAndCostsAWage()
    {
        var s = Made();
        s.Treasury = 100_000;
        foreach (var def in new[] { "water_mill", "wheat_farm", "bakery" }) CommandHandler.Execute(s, new("build", def, Choice: "city"));
        Refused(s, new("crews", Value: -1));
        Refused(s, new("crews", Value: 2));
        var (before, need) = (s.Treasury, s.Works.WeeklyNeed(s));
        CommandHandler.Execute(s, new("crews", Value: 1));
        Assert.Equal(before - CityWorks.CrewHire, s.Treasury);
        Assert.Equal(need + CityWorks.CrewWage, s.Works.WeeklyNeed(s), 6);
        Assert.Contains(s.Works.Working, p => p.DefId == "bakery");
    }

    [Fact]
    public void AWorkTakesTheMaterialOnItsBillAndWaitsWithoutIt()
    {
        var s = Made();
        CommandHandler.Execute(s, new("build", "water_mill", Choice: "city"));
        var p = s.Works.Projects[^1];
        var bill = CityWorks.BillOf("water_mill");
        var iron = s.Works.YardOf("iron");
        Run(s, 1);
        Assert.True(p.Left < CityWorks.WholeOf(p));
        Assert.True(s.Works.YardOf("iron") < iron);
        Assert.Equal("", s.Works.Awaits(p));
        s.Works.Yard["iron"] = 0;
        var left = p.Left;
        Run(s, 1);
        // Nobody at home makes iron, so the crew stands and the page says what it waits for.
        Assert.Equal(left, p.Left);
        Assert.Equal("iron", s.Works.Awaits(p));
        Assert.All(CityWorks.Catalogue, d => Assert.NotEmpty(CityWorks.BillOf(d)));
        Assert.True(bill["timber"] < s.Works.BillFor("water_mill")["timber"] * 1.03);
    }

    [Fact]
    public void AfterHalfAYearWithoutAnOrderTheMerchantsBuildOnTheirOwn()
    {
        var s = Made();
        s.Owners.First(o => o.Id == "merchant").Cash = 100_000;
        Run(s, 25);
        Assert.Empty(s.Works.Projects);
        Run(s, 26);
        Assert.Contains(s.Works.Projects, p => p is { Private: true, Funder: "merchants" });
    }

    [Fact]
    public void ANewFieldBringsRoomForItsHarvest()
    {
        var s = Made();
        var before = s.Warehouses.First(w => w.OwnerId == "state").Capacity;
        CommandHandler.Execute(s, new("build", "wheat_farm", Choice: "city"));
        Run(s, 20);
        Assert.True(s.Works.Projects[0].Done);
        Assert.True(s.Warehouses.First(w => w.OwnerId == "state").Capacity > before);
    }

    [Fact]
    public void WhatTheShipsDidNotCarryIsPaidFor()
    {
        var s = Made();
        Run(s, 1);
        var quota = new Dictionary<string, double> { ["wheat"] = 100 };
        s.Provisioning.Clear();
        var cost = s.Works.ProvisionCost(s, quota, 1);
        Assert.True(cost > 0);
        s.Treasury = cost - 1;
        s.Works.MakeUpProvisions(s, quota, 1);
        Assert.Empty(s.Provisioning);
        s.Treasury = cost + 5;
        s.Works.MakeUpProvisions(s, quota, 1);
        Assert.InRange(s.Treasury, 4, 6);
        Assert.Equal(100, s.Provisioning["wheat"]);
    }

    [Fact]
    public void TheCityChoosesItsPathOnce()
    {
        var s = Made();
        Refused(s, new("city_path", Choice: "granary"));
        s.Works.ChaptersDone = 1;
        var (mill, soap) = (s.Works.CostOf(CityWorks.Plan("water_mill")!), s.Works.CostOf(CityWorks.Plan("soapworks")!));
        Assert.Contains(Prompts.All(s), p => p.Key == "works-path");
        CommandHandler.Execute(s, new("city_path", Choice: "granary"));
        Assert.True(s.Works.CostOf(CityWorks.Plan("water_mill")!) < mill);
        Assert.True(s.Works.CostOf(CityWorks.Plan("soapworks")!) > soap);
        Assert.True(s.Multiplier("harvest") > 1);
        Refused(s, new("city_path", Choice: "harbour"));
        Assert.DoesNotContain(Prompts.All(s), p => p.Key == "works-path");
    }

    [Fact]
    public void EveryNewYearAsksForOnePlanAndTheYearEndsIt()
    {
        var s = Made();
        Run(s, 52);
        Assert.True(s.Works.YearPending(s));
        s.Treasury = 100_000;
        var offers = s.Works.YearOffers(s);
        Assert.Equal(3, offers.Select(o => o.Id).Distinct().Count());
        Refused(s, new("year_plan", Choice: CityWorks.YearPlans.First(p => !offers.Contains(p)).Id));
        CommandHandler.Execute(s, new("year_plan", Choice: offers[0].Id));
        Assert.Equal(100_000 - offers[0].Cost, s.Treasury);
        Refused(s, new("year_plan", Choice: offers[1].Id));
        Run(s, 52);
        Assert.Equal("", s.Works.Year);
        Assert.True(s.Works.YearPending(s));
        Run(s, CityWorks.YearWeeks);
        Assert.False(s.Works.YearPending(s));
    }

    [Fact]
    public void IstanbulTakesAShareOfIdleGold()
    {
        var s = Made();
        s.Treasury = CityWorks.IdleGold;
        Assert.Equal(0, CityWorks.IdleLevy(s));
        s.Treasury += 10_000;
        Assert.Equal((long)(10_000 * CityWorks.IdleShare), CityWorks.IdleLevy(s));
        s.Treasury = CityWorks.RichGold + 100_000;
        Assert.True(CityWorks.IdleLevy(s) > (s.Treasury - CityWorks.IdleGold) * CityWorks.IdleShare);
    }

    [Fact]
    public void ChaptersCloseInOrderWhenTheirGoalsAreMet()
    {
        var s = Made();
        Assert.Null(s.Works.CurrentChapter(s));
        s.Works.TasksDone = [.. CityWorks.Tasks.Select(t => t.Id)];
        s.Works.ChaptersDone = 2;
        Assert.Equal("harbour", s.Works.CurrentChapter(s)!.Id);
        Run(s, 1);
        Assert.Equal(2, s.Works.ChaptersDone);
        s.TotalTradeVolume = 1_000_000;
        s.Pops[0].Size += 10_000;
        foreach (var e in s.Estates.Values) e.Satisfaction = 90;
        s.Works.StepChapters(s);
        Assert.Equal("century", s.Works.CurrentChapter(s)!.Id);
    }

    // A governor who follows the shortage list keeps his post far longer than one who does nothing.
    [Fact]
    public void WorkKeepsTheGovernorInOfficeAndIdlenessDoesNot()
    {
        var idle = Made(3);
        Run(idle, 52 * 15);
        Assert.True(idle.Dismissed);

        var busy = Made(3);
        for (var week = 0; week < 52 * 15 && !busy.GameOver; week++)
        {
            foreach (var p in Prompts.All(busy).Where(p => p.Key.StartsWith("works") || p.Key.StartsWith("petition") || p.Key.StartsWith("coffers")))
                if (p.Options.FirstOrDefault(o => o.Blocker is null) is { } option) Prompts.Take(busy, option);
            if (busy.Works.Active.Count() <= busy.Works.Crews)
                foreach (var (def, funder) in busy.Works.Shortages(busy).SelectMany(x => CityWorks.Funders.Select(f => (x.DefId, f))).ToArray())
                    if (busy.Works.Blocker(busy, def, funder) is null && (funder != "city" || busy.Works.SafeToSpend(busy) > busy.Works.CostOf(CityWorks.Plan(def)!)))
                        CommandHandler.Execute(busy, new("build", def, Choice: funder));
            if (busy.Works.SafeToSpend(busy) > 0)
                foreach (var l in busy.Abroad.Partners.SelectMany(p => p.Lots.Select(l => (p.Id, l.Good, l.Order))).ToArray().Where(l => l.Good is "tools" or "iron" && l.Order == 0)) CommandHandler.Execute(busy, new("abroad", l.Id, 2, $"order:{l.Good}"));
            Run(busy, 1);
        }
        Assert.False(busy.GameOver);
        Assert.True(busy.Population > 1.5 * 2_100);
        Assert.True(busy.Treasury < 400_000);
    }
}
