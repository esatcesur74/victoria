using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Integration;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// Offices, schools, rights, leagues, quarters, refugees and enemies reach the works, the laws and the dangers.
public class StatecraftTests
{
    private static SimState Made(string city = "izmir_1600", bool works = true)
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), 1);
        CommandHandler.Execute(s, new("governor", "background", Choice: Governor.Backgrounds[0].Id));
        CommandHandler.Execute(s, new("governor", "name", Choice: "Ahmed"));
        CommandHandler.Execute(s, new("governor", "confirm"));
        if (works) CommandHandler.Execute(s, new("construction_start"));
        s.Treasury = 40_000;
        return s;
    }

    private static void Post(SimState s, string post, string kind) => CommandHandler.Execute(s, new("office", post, Choice: kind));

    [Fact]
    public void AnInspectorWhoKnowsTheWorkSpeedsTheCrewsAndAFriendSlowsThem()
    {
        var s = Made();
        var plan = CityWorks.Plan("water_mill")! with { Weeks = 40 };
        var plain = s.Works.WeeksFor(plan, "city");
        Post(s, "muhtesib", Offices.Merit);
        Assert.True(s.Works.WeeksFor(plan, "city") < plain);
        Post(s, "muhtesib", "dismiss");
        Assert.Equal(plain, s.Works.WeeksFor(plan, "city"));
        Post(s, "muhtesib", Offices.Loyal);
        Assert.True(s.Works.WeeksFor(plan, "city") > plain);
    }

    [Fact]
    public void AnIntendantGivesRoomOrTakesHisShare()
    {
        var s = Made();
        var plan = CityWorks.Plan("bakery")!;
        var (room, cost) = (s.Works.TradeRoom(s), s.Works.CostOf(plan));
        Post(s, "emin", Offices.Merit);
        Assert.Equal((room + 1, cost), (s.Works.TradeRoom(s), s.Works.CostOf(plan)));
        Post(s, "emin", "dismiss");
        Post(s, "emin", Offices.Loyal);
        Assert.Equal(room, s.Works.TradeRoom(s));
        Assert.True(s.Works.CostOf(plan) > cost);
    }

    [Fact]
    public void TheDeputyAndTheAssemblyMoveTheLaws()
    {
        var s = Made("venice_1600");
        var law = CityWorks.LawOf("leases");
        var plain = s.Works.Pace(s, law);
        Post(s, "naib", Offices.Merit);
        Assert.True(s.Works.Pace(s, law) > plain);
        s.Charters.Rights.Add(new() { Kind = Constitution.Assembly });
        s.Plots.Active = new();
        Assert.True(s.Works.Pace(s, law) < plain);
    }

    [Fact]
    public void SchoolsAndQuartersTeachButAConsulLetsThePlagueIn()
    {
        var s = Made();
        var (thought, plague) = (s.Works.Thought(s), s.Dangers.Through(s, "plague"));
        s.Schools.Schools = 2;
        Assert.True(s.Works.Thought(s) > thought);
        s.Quarters.Grants.Add(new() { Partner = "venice", Privilege = ForeignQuarters.Court });
        Assert.True(s.Dangers.Through(s, "plague") > plague);
    }

    [Fact]
    public void ALeagueOfDefenceKeepsRaidersOffAndOneOfTradeMakesRoom()
    {
        var s = Made("amsterdam_1600");
        var (room, raid) = (s.Works.TradeRoom(s), s.Dangers.Through(s, "raid"));
        CommandHandler.Execute(s, new("league", Choice: "savunma"));
        Assert.Equal(room, s.Works.TradeRoom(s));
        Assert.Equal(raid * Statecraft.LeagueRaid / CityLeague.Defence, s.Dangers.Through(s, "raid"), 9);
        s.League.Kind = "ticaret";
        Assert.Equal(room + 1, s.Works.TradeRoom(s));
    }

    [Fact]
    public void RefugeesBringTheirCraftUntilTheyAreHandedOver()
    {
        var s = Made();
        s.Asylum.Refuges.Add(new() { Group = "morisko", Added = 60 });
        Assert.Equal(Statecraft.MasterWork, Statecraft.WorkPace(s), 9);
        s.Asylum.Refuges[0].Returned = true;
        Assert.Equal(1, Statecraft.WorkPace(s), 9);
    }

    [Fact]
    public void ASecretSocietyIsSeenOnlyByItsTraces()
    {
        var s = Made();
        Assert.DoesNotContain(Statecraft.All(s), t => t.Id == "shadow");
        s.Society.Active = new() { Founder = "loncalar" };
        var sign = Assert.Single(Statecraft.All(s), t => t.Id == "shadow");
        Assert.True(Statecraft.WorkPace(s) < 1);
        Assert.DoesNotContain("guild", sign.Effect, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AHiddenCrackAndABadlyMetDangerFeedTheSociety()
    {
        var s = Made();
        var pressure = s.Society.Pressure(s);
        s.Works.Sites.Add(new() { Id = "waters", Crack = "hide" });
        (s.Dangers.Memory, s.Dangers.MemoryUntil) = (-3, s.Week + 50);
        Assert.Equal(pressure + 2, s.Society.Pressure(s));
    }

    [Fact]
    public void ARumourOfHungerIsTrueWhileTheStoresAreEmpty()
    {
        var s = Made();
        Assert.True(Rumours.True(s, "kitlik"));
        CommandHandler.Execute(s, new("ready", "hunger", Choice: "more"));
        Assert.False(Rumours.True(s, "kitlik"));
        s.Dangers.Coming = "plague";
        Assert.True(Rumours.True(s, "veba"));
    }

    [Fact]
    public void ATrueRumourBackfiresOnceAndEndsWhenTheStoresAreFilled()
    {
        var s = Made();
        s.Rumours.Spread(s, "kitlik");
        var card = Prompts.All(s).Single(p => p.Key.StartsWith("rumour:kitlik"));
        var filled = s.Copy();
        Prompts.Take(filled, card.Options[1]);
        Assert.Empty(filled.Rumours.Live);
        Assert.Equal(1, filled.Dangers.Level("hunger"));

        Prompts.Take(s, card.Options[0]);
        Assert.Single(s.Rumours.Live);
        Assert.NotNull(s.Rumours.Blocker(s, "kitlik"));
        Assert.DoesNotContain(Prompts.All(s), p => p.Key.StartsWith("rumour"));
    }

    [Fact]
    public void OfficialsArePaidEveryWeek()
    {
        var s = Made();
        Post(s, "naib", Offices.Merit);
        Post(s, "emin", Offices.Loyal);
        var before = s.Treasury + s.TreasuryRemainder;
        Statecraft.Step(s);
        Assert.Equal(before - Statecraft.MeritWage - Statecraft.LoyalWage, s.Treasury + s.TreasuryRemainder, 6);
    }

    [Theory]
    [InlineData("izmir_1600")]
    [InlineData("venice_1600")]
    [InlineData("amsterdam_1600")]
    [InlineData("isfahan_1600")]
    [InlineData("surat_1600")]
    [InlineData("london_1600")]
    [InlineData("lisbon_1600")]
    [InlineData("seville_1600")]
    [InlineData("paris_1600")]
    [InlineData("agra_1600")]
    [InlineData("beijing_1600")]
    [InlineData("osaka_1600")]
    [InlineData("malacca_1600")]
    [InlineData("manila_1600")]
    [InlineData("timbuktu_1600")]
    [InlineData("mexico_1600")]
    [InlineData("istanbul_1600")]
    public void TheHallTellsEveryTieWithOrdersThatWork(string city)
    {
        var s = Made(city);
        var ties = Statecraft.All(s);
        Assert.InRange(ties.Count, 5, 9);
        foreach (var action in ties.SelectMany(t => t.Actions)) CommandHandler.Execute(s.Copy(), action.Command);
    }

    [Fact]
    public void AnHonestGovernorDeclaresByHandOnlyOnce()
    {
        var s = Made();
        s.Week = Interests.DeclareWeek;
        s.Interests.Step(s);
        Assert.True(s.Interests.Pending(s));
        CommandHandler.Execute(s, new("declare", Choice: "full"));
        s.Week += 52;
        s.Interests.Step(s);
        Assert.False(s.Interests.Pending(s));
        Assert.Equal(2, s.Interests.Declared.Count);
    }

    [Fact]
    public void AnInspectorsFineComesToTheTableAndHoldsTheNameDown()
    {
        var s = Made();
        s.InspectionRestitution = 2_000;
        Statecraft.Step(s);
        Assert.Contains(Prompts.All(s), p => p.Key.StartsWith("fine"));
        var name = s.Reputation = 40;
        FiscalObligations.Recover(s, 2);
        Assert.Equal(name, s.Reputation);
        CommandHandler.Execute(s, new("fine", Choice: "pay"));
        FiscalObligations.Recover(s, 2);
        Assert.Equal((name + 2, 0), (s.Reputation, s.InspectionRestitution));
        s.InspectionRestitution = 500;
        (s.Week, s.Works.FineNext) = (100, 0);
        Statecraft.Step(s);
        CommandHandler.Execute(s, new("fine", Choice: "later"));
        Statecraft.Step(s);
        Assert.False(Statecraft.FinePending(s));
        s.Week += Statecraft.FineRest;
        Statecraft.Step(s);
        Assert.True(Statecraft.FinePending(s));
    }

    [Fact]
    public void AMatterHeardTwiceWaitsLonger()
    {
        var s = Made();
        s.Divan.Next = 0;
        s.Divan.Step(s);
        var matter = s.Divan.Matter;
        Assert.Equal(1, s.Divan.Times[matter]);
        s.Divan.Close(s);
        s.Divan.Times = Affairs.All(s).ToDictionary(a => a.Id, _ => 3);
        s.Divan.Heard = Affairs.All(s).ToDictionary(a => a.Id, _ => s.Week);
        s.Week += Divan.Rest * 2;
        s.Divan.Step(s);
        Assert.Contains(s.Divan.Matter, new[] { "", "offices" });
    }

    [Fact]
    public void AnOlderGameWithoutWorksIsLeftAsItWas()
    {
        var s = Made(works: false);
        Post(s, "naib", Offices.Merit);
        s.Schools.Schools = 3;
        Assert.Equal((1.0, 1.0, 0, 1.0, 0.0), (Statecraft.WorkPace(s), Statecraft.WorkPrice(s), Statecraft.Room(s), Statecraft.LawPace(s), Statecraft.Thought(s)));
        Assert.Empty(Statecraft.All(s));
    }
}
