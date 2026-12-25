using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Events;
using Sim.Integration;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// Raiders, plague, fire and hunger: seen from afar, prepared for in quiet years, remembered afterwards.
public class DangersTests
{
    private static SimState Made(string city = "izmir_1600", ulong seed = 1)
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), seed);
        CommandHandler.Execute(s, new("construction_start"));
        s.Treasury = 90_000;
        s.Dangers.QuietUntil = 0;
        return s;
    }

    private static void Do(SimState s, string type, string target, string choice) => CommandHandler.Execute(s, new(type, target, Choice: choice));
    private static string Refused(SimState s, string type, string target, string choice) => Assert.Throws<InvalidOperationException>(() => Do(s, type, target, choice)).Message;

    private static void Coming(SimState s, string kind, double force = 1)
    {
        s.Week = Math.Max(s.Week, Dangers.Grace + 1);
        s.Dangers.Announce(s, kind);
        s.Dangers.Force = force;
        Assert.Equal(kind, s.Dangers.Pending(s));
    }

    // Ends the danger with dice that do not let it pass by.
    private static DangerRecord Strike(SimState s)
    {
        for (ulong seed = 1; ; seed++) if (new SimRandom(seed) is var dice && dice.NextDouble() > Dangers.MissOdds + .2) { s.Dangers.Dice = new SimRandom(seed); break; }
        s.Dangers.Strikes = s.Week + 1;
        s.Dangers.Step(s);
        return s.Dangers.Past[0];
    }

    [Fact]
    public void TheOldEventsAnnounceThemselvesInsteadOfStriking()
    {
        var s = Made();
        s.Week = Dangers.Grace + 3;
        s.EventLastWeek.Clear();
        var engine = new EventEngine();
        for (var i = 0; i < 4_000 && s.Dangers.Coming == ""; i++) { s.PendingEvent = null; s.EventLastWeek.Clear(); engine.Step(s); }
        Assert.Contains(s.Dangers.Coming, new[] { "raid", "plague" });
        Assert.NotEqual("plague", s.PendingEvent);
        Assert.Contains(Prompts.All(s), p => p.Key.StartsWith("danger:") && p.Options.Length >= 3);
        // Without the construction start the older game is as it was.
        Assert.Null(Dangers.Takes(SimState.Create(s.Defs, 1), "plague"));
    }

    [Fact]
    public void PreparingCostsMoneyStudyAndSomebodysPatience()
    {
        var s = Made();
        var gold = s.Treasury;
        var cost = s.Dangers.LevelCost(s, "raid");
        var need = s.Works.WeeklyNeed(s);
        Do(s, "ready", "raid", "more");
        Assert.Equal(gold - cost, s.Treasury);
        Assert.True(s.Dangers.Keep > 0);
        Assert.True(s.Works.WeeklyNeed(s) >= need);
        Assert.Contains(s.Echo.Marks, m => m.Key == "ready:raid" && m.Points > 0);
        Assert.Contains(s.Echo.Marks, m => m.Key == "ready:raid" && m.Points < 0);
        Assert.Contains("must learn", Refused(s, "ready", "raid", "more"));
        s.Works.Known.Add("powder");
        Do(s, "ready", "raid", "more");
        Do(s, "ready", "raid", "more");
        Assert.Contains("no more", Refused(s, "ready", "raid", "more"));
        Do(s, "ready", "raid", "less");
        Assert.Equal(2, s.Dangers.Level("raid"));
        Assert.Contains("nothing", Refused(s, "ready", "fire", "less"));
    }

    [Theory]
    [InlineData("raid"), InlineData("plague"), InlineData("fire")]
    public void APreparedCitySuffersLess(string kind)
    {
        double Harm(int level)
        {
            var s = Made();
            s.Dangers.Levels[kind] = level;
            Coming(s, kind);
            return Strike(s).Harm;
        }
        Assert.True(Harm(3) < Harm(1));
        Assert.True(Harm(1) < Harm(0));
    }

    [Fact]
    public void PlagueKillsAndAShutHarbourCostsTrade()
    {
        var open = Made();
        Coming(open, "plague");
        Do(open, "danger", "", "none");
        var people = open.Population;
        Assert.True(Strike(open).Harm > .9);
        Assert.True(open.Population < people * .95);

        var shut = Made();
        Coming(shut, "plague");
        Assert.Contains("quarantine house", Refused(shut, "danger", "", "wait"));
        var trade = shut.Multiplier("trade");
        Do(shut, "danger", "", "shut");
        Assert.Equal(trade * .4, shut.Multiplier("trade"), 6);
        Assert.Contains("Nobody is waiting", Refused(shut, "danger", "", "none"));
        Assert.True(Strike(shut).Harm < .4);
    }

    [Fact]
    public void RaidersTakeGoldGoodsAndTheBusiestRoadAndComeBackWhenPaid()
    {
        var s = Made();
        s.Works.Land("tools", 100);
        Coming(s, "raid");
        var gold = s.Treasury;
        Strike(s);
        Assert.True(s.Treasury < gold - 5_000);
        Assert.True(s.Works.Bales["tools"] < 60);
        Assert.Contains(s.Modifiers, m => m.Id == "danger_raid" && m.Target.StartsWith("route:") && m.Multiplier < .5);

        s = Made();
        Coming(s, "raid");
        Do(s, "danger", "", "tribute");
        gold = s.Treasury;
        Assert.Equal(0, Strike(s).Harm);
        Assert.Equal(gold, s.Treasury);
        Assert.Equal(1, s.Dangers.Greed);
    }

    [Fact]
    public void AGreatFireClosesWorkshopsAndStoneIsForGood()
    {
        var s = Made();
        Coming(s, "fire");
        var open = s.Buildings.Count(b => b.ConstructionWeeks == 0);
        Assert.True(Strike(s).Harm >= Dangers.Serious);
        Assert.True(s.Buildings.Count(b => b.ConstructionWeeks == 0) < open);
        Assert.Contains(Prompts.All(s), p => p.Key.StartsWith("danger-stone"));
        var through = s.Dangers.Through(s, "fire");
        Do(s, "danger", "", "stone");
        Assert.Equal(through * Dangers.StoneGain, s.Dangers.Through(s, "fire"), 6);
        Assert.False(s.Dangers.StonePending(s));
        Assert.Contains("Nothing has burnt", Refused(s, "danger", "", "stone"));
    }

    [Fact]
    public void AFailedHarvestOpensTheStoresOnce()
    {
        var s = Made();
        Do(s, "ready", "hunger", "more");
        var before = s.Works.Bales.GetValueOrDefault("wheat");
        s.PendingEvent = "bad_harvest";
        CommandHandler.Execute(s, new("event_option", Value: 0));
        Assert.True(s.Works.Bales["wheat"] > before + 100);
        Assert.Equal(0, s.Dangers.Level("hunger"));
        Assert.Equal("hunger", s.Dangers.Past[0].Kind);
        Assert.True(s.Dangers.Opinion(s, "koyluler") > 0);
        Assert.Equal(0, s.Dangers.Opinion(s, "tuccarlar"));
    }

    [Fact]
    public void GreatWorksAreAShield()
    {
        var s = Made();
        var (raid, fire) = (s.Dangers.Through(s, "raid"), s.Dangers.Through(s, "fire"));
        s.Works.Sites.Add(new() { Id = "walls", DoneWeek = 5 });
        s.Works.Sites.Add(new() { Id = "waters", DoneWeek = 9 });
        s.Modifiers.Add(new() { Id = "great_walls_corsair_defense", Target = "corsair_defense", Multiplier = 1.8, ExpiresWeek = int.MaxValue });
        Assert.Equal(raid * .55, s.Dangers.Through(s, "raid"), 6);
        Assert.Equal(fire * .7, s.Dangers.Through(s, "fire"), 6);
    }

    [Theory]
    [InlineData("izmir_1600"), InlineData("venice_1600"), InlineData("amsterdam_1600"), InlineData("isfahan_1600"), InlineData("surat_1600"), InlineData("bursa_1600"), InlineData("selanik_1600"), InlineData("kahire_1600"), InlineData("istanbul_1600"), InlineData("london_1600"), InlineData("lisbon_1600"), InlineData("seville_1600"), InlineData("paris_1600"), InlineData("agra_1600"), InlineData("beijing_1600"), InlineData("osaka_1600"), InlineData("malacca_1600"), InlineData("manila_1600"), InlineData("timbuktu_1600"), InlineData("mexico_1600")]
    public void EveryAnswerInEveryCityReachesTheEstates(string city)
    {
        foreach (var kind in new[] { "raid", "plague", "fire" })
        {
            var s = Made(city);
            s.Dangers.Levels["plague"] = 1;
            Coming(s, kind);
            foreach (var a in s.Dangers.Answers(s))
            {
                Assert.Null(a.Blocker);
                Assert.NotEmpty(Echo.Preview(s, [new PlayerCommand("danger", Choice: a.Id)])!);
            }
            Assert.NotEqual("", Strike(s).Text);
        }
    }

    [Fact]
    public void ASaveKeepsWhatIsComing()
    {
        var s = Made();
        Do(s, "ready", "fire", "more");
        Coming(s, "fire");
        var copy = JsonSerializer.Deserialize<SimState>(JsonSerializer.Serialize(s, Definitions.Json), Definitions.Json)!;
        Assert.Equal((s.Dangers.Coming, s.Dangers.Strikes, s.Dangers.Force), (copy.Dangers.Coming, copy.Dangers.Strikes, copy.Dangers.Force));
        Assert.Equal(1, copy.Dangers.Level("fire"));
        Assert.Equal(s.Dangers.Dice.State, copy.Dangers.Dice.State);
    }
}
