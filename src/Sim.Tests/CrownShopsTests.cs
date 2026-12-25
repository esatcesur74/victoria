using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Integration;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// A trade that earns the city a fortune becomes a question: keep it, let it or sell cheaply.
public class CrownShopsTests
{
    private static SimState Rich(string def = "weaver", double year = 200_000)
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), "izmir_1600"), 1);
        CommandHandler.Execute(s, new("construction_start"));
        (s.Week, s.Treasury) = (700, 300_000);
        s.Shops.Trades[def] = new() { Year = year };
        s.Shops.Step(s);
        return s;
    }

    private static void Do(SimState s, string choice, string def = "weaver") => CommandHandler.Execute(s, new("shops", def, Choice: choice));

    [Fact]
    public void OnlyAFortuneBringsTheGuildToTheDoor()
    {
        Assert.False(Rich(year: CrownShops.Much - 1_000).Shops.Pending(Rich()));
        var s = Rich();
        var card = Assert.Single(Prompts.All(s), p => p.Key == "shops:weaver");
        Assert.Equal(["own", "lease", "fair"], card.Options.Select(o => o.Commands[0].Choice));
        Assert.All(card.Options, o => Assert.NotEmpty(Echo.Preview(s, o.Commands)!));
    }

    [Fact]
    public void LettingBringsMoneyOnceAndAThirdForGood()
    {
        var s = Rich();
        var cash = s.Treasury;
        Do(s, "lease");
        Assert.InRange(s.Treasury - cash, 95_000, 100_000);
        Assert.Equal(350, s.Shops.Take(s, "weaver", 1_000));
        Assert.Equal(1_000, s.Shops.Take(s, "smith", 1_000));
        Assert.True(s.Shops.Opinion(s, s.Works.Local("loncalar")) > 0);
        foreach (var other in new[] { "own", "fair", "lease", "inspect" }) Assert.Throws<InvalidOperationException>(() => Do(s, other));
        s.Week += 1_000;
        s.Shops.Step(s);
        Assert.False(s.Shops.Pending(s));
    }

    [Fact]
    public void SellingCheaplyPleasesTheTownAndCostsNearlyHalf()
    {
        var s = Rich();
        s.Reputation = 50;
        Do(s, "fair");
        Assert.Equal(50 + CrownShops.FairReputation, s.Reputation, 6);
        Assert.Equal(550, s.Shops.Take(s, "weaver", 1_000));
        Assert.True(s.Shops.Opinion(s, s.Works.Local("koyluler")) > 0);
        Assert.True(s.Shops.Opinion(s, s.Works.Local("loncalar")) < 0);
    }

    [Fact]
    public void WhatTheCityKeepsLeaksUntilTheInspectorsCome()
    {
        var s = Rich();
        Do(s, "own");
        var first = s.Shops.Take(s, "weaver", 1_000);
        Assert.Throws<InvalidOperationException>(() => Do(s, "inspect"));
        s.Week += 5 * 52;
        Assert.True(s.Shops.Take(s, "weaver", 1_000) < first - 300);
        Assert.Contains(Affairs.All(s), a => a.Id == "shops" && a.Actions.Single().Blocker is null);
        var cash = s.Treasury;
        Do(s, "inspect");
        Assert.True(s.Treasury < cash);
        Assert.Equal(first, s.Shops.Take(s, "weaver", 1_000));
        s.Week += 100 * 52;
        Assert.Equal(400, s.Shops.Take(s, "weaver", 1_000));
    }

    [Fact]
    public void SilenceKeepsTheTradeAndTheGuildComesBack()
    {
        var s = Rich();
        s.Week = s.Shops.Deadline;
        s.Shops.Step(s);
        Assert.Equal("own", s.Shops.Trades["weaver"].Rule);
        s.Shops.Trades["weaver"].Year = 200_000;
        s.Week += CrownShops.AgainWeeks + 1;
        s.Shops.Step(s);
        var card = Assert.Single(Prompts.All(s), p => p.Key == "shops:weaver");
        Assert.Equal(["inspect", "lease", "fair", "leave"], card.Options.Select(o => o.Commands[0].Choice));
        Do(s, "leave");
        Assert.False(s.Shops.Pending(s));
    }

    [Fact]
    public void FieldsBelongToThePeasantsAndOneTradeAsksAtATime()
    {
        var s = Rich("cotton_farm");
        s.Shops.Trades["weaver"] = new() { Year = 300_000 };
        Assert.Contains("peasants", Prompts.All(s).Single(p => p.Key == "shops:cotton_farm").Options[1].Label);
        Do(s, "lease", "cotton_farm");
        Assert.True(s.Shops.Opinion(s, s.Works.Local("koyluler")) > 0);
        s.Shops.Step(s);
        Assert.False(s.Shops.Pending(s));
        s.Week += CrownShops.Rest;
        s.Shops.Step(s);
        Assert.Equal("weaver", s.Shops.Asking);
    }

    [Fact]
    public void EachAnswerHasItsSequelAndASaveKeepsIt()
    {
        foreach (var rule in new[] { "own", "lease", "fair" })
        {
            var s = Rich();
            Do(s, rule);
            s.Week += 6 * 52;
            Assert.Equal($"shops_{rule}", Assert.Single(CrownShops.Later, x => x.When(s)).Id);
            var copy = JsonSerializer.Deserialize<SimState>(JsonSerializer.Serialize(s, Definitions.Json), Definitions.Json)!;
            Assert.Equal(JsonSerializer.Serialize(s.Shops), JsonSerializer.Serialize(copy.Shops));
        }
    }

    [Fact]
    public void OnlyTheRichPartOfAHarvestIsDivided()
    {
        var s = Rich(CrownShops.Tithe, 500_000);
        var card = Assert.Single(Prompts.All(s), p => p.Key == "shops:tithe");
        Assert.Contains("merchants", card.Options[1].Label);
        Assert.All(card.Options, o => Assert.NotEmpty(Echo.Preview(s, o.Commands)!));
        Do(s, "lease", CrownShops.Tithe);
        Assert.Equal(350, s.Shops.TakeTithe(s, 1_000), 6);
        s.Shops.Trades[CrownShops.Tithe].Year = 0;
        Assert.Equal(200_000, s.Shops.TakeTithe(s, 200_000), 6);
        Assert.Equal(100_000 + 35_000, s.Shops.TakeTithe(s, 200_000), 6);
        Assert.True(s.Shops.Opinion(s, s.Works.Local("koyluler")) < 0);
        s.Week += 156;
        Assert.Equal("tithe_lease", Assert.Single(CrownShops.Later, x => x.When(s)).Id);
        Assert.Contains(Affairs.All(s), a => a.Id == "shops" && a.Lines.Single().Contains("let to the merchants"));
    }

    [Fact]
    public void ALargerCityKeepsMoreOfItsHarvest()
    {
        var s = Rich();
        s.Pops[0].Size += 20_000 - s.Population;
        Assert.Equal(900_000, CrownShops.Common(s), 6);
        s.Shops.Trades[CrownShops.Tithe] = new() { Rule = "lease" };
        Assert.Equal(900_000, s.Shops.TakeTithe(s, 900_000), 6);
        Assert.Equal(35_000, s.Shops.TakeTithe(s, 100_000), 6);
    }

    [Fact]
    public void ACommonHarvestAsksNothing() => Assert.False(Rich(CrownShops.Tithe, CrownShops.RichTithe * CrownShops.CommonTithe - 5_000).Shops.Trades[CrownShops.Tithe].Rule != "" || Rich(CrownShops.Tithe, CrownShops.RichTithe * CrownShops.CommonTithe - 5_000).Shops.Asking != "");
}
