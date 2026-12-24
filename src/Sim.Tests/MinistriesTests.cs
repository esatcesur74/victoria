using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Integration;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// The five seats: what each estate makes of them, and what a shared table, one hand or the governor's own men lead to.
public class MinistriesTests
{
    private static void Seat(SimState s, string post, string who) => CommandHandler.Execute(s, new("ministry", post, Choice: who));
    private static void Say(SimState s, string answer) => CommandHandler.Execute(s, new("ministry", "cabinet", Choice: answer));
    private static readonly string[] All = [.. Ministries.Posts.Select(p => p.Id)];

    private static SimState One(string part, int seats, string city = "izmir_1600")
    {
        var s = EstateLoansTests.Started(city);
        foreach (var p in All.Take(seats)) Seat(s, p, part);
        return s;
    }

    private static SimState Shared()
    {
        var s = EstateLoansTests.Started();
        Seat(s, "defterdar", "tuccarlar"); Seat(s, "muhtesib", "loncalar"); Seat(s, "naib", "ulema"); Seat(s, "subasi", "yeniceri");
        return s;
    }

    private static void Matter(SimState s) { s.Week = s.Ministries.Next - 1; s.Ministries.Step(s); s.Week++; Assert.True(s.Ministries.Pending(s)); }

    [Fact]
    public void EverySeatHasAGoodAndABadHolder()
    {
        foreach (var p in Ministries.Posts)
        {
            Assert.Contains(p.Skills, x => x.Skill == 2);
            Assert.Contains(p.Skills, x => x.Skill < 0);
        }
        // Nobody is good at everything, and in the cities without consuls every seat still has a good holder.
        foreach (var l in EstateLoans.Lenders) Assert.True(Ministries.Posts.Count(p => p.Skill(l.Part) > 0) <= 3);
        foreach (var p in Ministries.Posts) Assert.Contains(p.Skills, x => x.Skill > 0 && x.Part != "frenk_konsolosluklari");
    }

    [Fact]
    public void ASeatChangesTheCityAndTheEstates()
    {
        var s = EstateLoansTests.Started();
        var (laws, crews, trade, raid, ulema, guilds) = (Statecraft.LawPace(s), Statecraft.WorkPace(s), s.Multiplier("trade"), Statecraft.Danger(s, "raid"), EstateSystem.Target(s, "ulema"), EstateSystem.Target(s, "yeniceri"));
        Seat(s, "naib", "ulema");
        Assert.True(Statecraft.LawPace(s) > laws);
        Assert.True(EstateSystem.Target(s, "ulema") > ulema);
        Assert.True(EstateSystem.Target(s, "yeniceri") < guilds);
        Seat(s, "muhtesib", "yeniceri"); Assert.True(Statecraft.WorkPace(s) < crews);
        Seat(s, "emin", "tuccarlar"); Assert.True(s.Multiplier("trade") > trade);
        Seat(s, "subasi", "yeniceri"); Assert.True(Statecraft.Danger(s, "raid") < raid);
        Assert.True(s.Ministries.Influence(s, "ulema") > 0);
    }

    [Fact]
    public void TheTreasuryEarnsWithAMerchantAndBleedsWithASoldier()
    {
        var s = EstateLoansTests.Started();
        Seat(s, "defterdar", "tuccarlar");
        var before = s.Treasury;
        s.Ministries.Step(s);
        Assert.True(s.Treasury > before);
        s.Week += 40;
        Seat(s, "defterdar", "yeniceri");
        before = s.Treasury;
        s.Ministries.Step(s);
        Assert.True(s.Treasury < before);
    }

    [Fact]
    public void ThreeOrdersOfTheTable()
    {
        Assert.Equal("shared", Shared().Ministries.Regime);
        var one = One("ulema", 3);
        Assert.Equal(("monopoly", "ulema"), (one.Ministries.Regime, one.Ministries.Ruler));
        var own = One("own", 4);
        Assert.Equal("own", own.Ministries.Regime);
        Assert.Equal("", One("ulema", 2).Ministries.Regime);
        // In one hand the good seat is worth half as much again.
        Assert.NotEqual(Ministries.Effect(One("tuccarlar", 3), "defterdar", "tuccarlar"), Ministries.Effect(One("tuccarlar", 3), "defterdar", "tuccarlar", true));
        // Slow and calm, strong and hungry, quick and alone.
        Assert.True(Shared().Ministries.Laws(Shared()) < own.Ministries.Laws(own));
        Assert.All(own.Estates.Keys, e => Assert.True(own.Ministries.Opinion(own, e) < 0));
        Assert.All(Shared().Estates.Keys, e => Assert.True(Shared().Ministries.Opinion(Shared(), e) > 0));
        Assert.All(one.Estates.Keys.Where(e => e != "ulema"), e => Assert.True(one.Ministries.Opinion(one, e) < 0));
    }

    [Theory, MemberData(nameof(EstateLoansTests.Cities), MemberType = typeof(EstateLoansTests))]
    public void EveryMatterHasAnswersThatWorkInEveryCity(string city)
    {
        foreach (var l in EstateLoans.In(EstateLoansTests.Started(city)))
            foreach (var id in new[] { "seat", "pay", "right", "refuse", "break" })
            {
                var s = One(l.Part, 3, city);
                s.Treasury = 50_000;
                Matter(s);
                var card = Assert.Single(Prompts.All(s), p => p.Key.StartsWith("cabinet:"));
                Assert.Equal(5, card.Options.Length);
                Say(s, id);
                Assert.False(s.Ministries.Pending(s));
            }
        foreach (var id in new[] { "two", "feast", "ignore" }) { var s = One("own", 5, city); s.Treasury = 50_000; Matter(s); Say(s, id); Assert.False(s.Ministries.Pending(s)); }
    }

    [Fact]
    public void BreakingTheirRuleEmptiesTheSeatsAndTheyDoNotForget()
    {
        var s = One("yeniceri", 4);
        Matter(s);
        var (name, mood) = (s.Reputation, EstateSystem.Target(s, "yeniceri"));
        Say(s, "break");
        Assert.Equal("", s.Ministries.Regime);
        Assert.Equal(0, s.Ministries.Taken(s, "yeniceri"));
        Assert.Equal(name - 4, s.Reputation, 3);
        Assert.True(EstateSystem.Target(s, "yeniceri") < mood - 10);
    }

    [Fact]
    public void AfterThreeYearsTheSeatsAreTheirsByCustom()
    {
        var s = One("ulema", 3);
        for (var i = 0; i < Ministries.RootWeeks; i++) { s.Ministries.Step(s); s.Week++; }
        Assert.True(s.Ministries.Rooted);
        Assert.NotNull(s.Ministries.Blocker(s, "defterdar", "empty"));
        Assert.NotNull(s.Ministries.Blocker(s, "defterdar", "own"));
        s.Ministries.Deadline = s.Week + 5;
        var name = s.Reputation;
        Say(s, "break");
        Assert.Equal(name - 8, s.Reputation, 3);
    }

    [Fact]
    public void ASharedTableQuarrelsAndEitherAnswerLeavesAMark()
    {
        var s = Shared();
        Matter(s);
        var (first, second) = (s.Ministries.First, s.Ministries.Second);
        Assert.NotEqual(first, second);
        var mood = (EstateSystem.Target(s, first), EstateSystem.Target(s, second));
        Say(s, "first");
        Assert.True(EstateSystem.Target(s, first) > mood.Item1);
        Assert.True(EstateSystem.Target(s, second) < mood.Item2);
        Matter(s);
        var pace = Statecraft.WorkPace(s);
        Say(s, "neither");
        Assert.True(Statecraft.WorkPace(s) < pace);
    }

    [Fact]
    public void AManCannotBeSentAwayAsSoonAsHeSitsDown()
    {
        var s = EstateLoansTests.Started();
        s.Week = 5;
        Seat(s, "naib", "ulema");
        Assert.Throws<InvalidOperationException>(() => Seat(s, "naib", "empty"));
        s.Week += Ministries.Settle;
        var mood = EstateSystem.Target(s, "ulema");
        Seat(s, "naib", "loncalar");
        Assert.True(EstateSystem.Target(s, "ulema") < mood - 5);
    }

    [Fact]
    public void WhoHoldsTheTreasuryLendsCheaper()
    {
        var s = EstateLoansTests.Started();
        var plain = EstateLoans.Interest(s, "tuccarlar", false);
        Seat(s, "defterdar", "tuccarlar");
        Assert.Equal(plain - EstateLoans.SeatInterest, EstateLoans.Interest(s, "tuccarlar", false), 6);
    }

    [Fact]
    public void TheTextsFitTheirLines()
    {
        foreach (string city in EstateLoansTests.Cities)
            foreach (var l in EstateLoans.In(EstateLoansTests.Started(city)))
            {
                var s = One(l.Part, 4, city);
                Matter(s);
                Assert.All(s.Ministries.Answers(s), a => { Assert.DoesNotContain("{", a.Label); Assert.InRange(a.Label.Split(" (")[0].Length, 5, 62); });
                Assert.InRange(s.Ministries.Text(s).Length, 80, 330);
            }
    }
}
