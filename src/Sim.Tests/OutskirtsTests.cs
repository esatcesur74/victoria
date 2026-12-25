using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Integration;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// What a large and rich city does with its money: new quarters, dearer years and stranger visitors.
public class OutskirtsTests
{
    private static SimState Grown(int people = 9_000, string city = "izmir_1600")
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), 1);
        CommandHandler.Execute(s, new("construction_start"));
        s.Pops[0].Size += people - s.Population;
        (s.Week, s.Treasury) = (1_400, 400_000);
        foreach (var good in new[] { "timber", "stone", "iron" }) s.Works.Yard[good] = 5_000;
        return s;
    }

    private static void Do(SimState s, string target, string choice) => CommandHandler.Execute(s, new("outskirts", target, Choice: choice));

    private static SimState Begun(string id, string holder)
    {
        var s = Grown();
        s.Outskirts.Drawn = [id];
        Do(s, "", "ask");
        Do(s, "what", id);
        Do(s, id, holder);
        return s;
    }

    private static void Finish(SimState s) { for (var i = 0; i < 400 && s.Outskirts.Open is not null; i++) s.Outskirts.Step(s); }

    [Fact]
    public void TheBuildersComeToARichAndLargeCityByThemselves()
    {
        var small = Grown(7_000);
        small.Outskirts.Step(small);
        Assert.False(small.Outskirts.Pending(small));
        var poor = Grown();
        poor.Treasury = 5_000;
        poor.Outskirts.Step(poor);
        Assert.False(poor.Outskirts.Pending(poor));
        var s = Grown();
        s.Outskirts.Step(s);
        var card = Assert.Single(Prompts.All(s), p => p.Key == "outskirts:what");
        Assert.Equal(4, card.Options.Length);
        Prompts.Take(s, card.Options[0]);
        card = Assert.Single(Prompts.All(s), p => p.Key.StartsWith("outskirts:"));
        Assert.Equal(["city", "estate", "levy", "later"], card.Options.Select(o => o.Commands[0].Choice));
        Assert.All(card.Options.Take(3), o => Assert.NotEmpty(Echo.Preview(s, o.Commands)!));
    }

    [Fact]
    public void ItCostsItsPriceAndStandsForGood()
    {
        foreach (var plan in Outskirts.Plans)
        {
            var s = Begun(plan.Id, "city");
            var (price, cash, stone) = (s.Outskirts.Open!.Price, s.Treasury, s.Works.YardOf("stone"));
            Assert.True(s.Outskirts.Weekly(s) > 0);
            Finish(s);
            Assert.InRange(cash - s.Treasury, price * .97, price * 1.03);
            Assert.True(s.Works.YardOf("stone") < stone - 400);
            foreach (var (target, factor) in plan.Effects) Assert.Equal(factor, s.Outskirts.Factor(target), 6);
            Assert.Equal(-plan.Weekly, s.Outskirts.Weekly(s), 6);
            Assert.NotEqual(0, s.Outskirts.Opinion(s, s.Works.Local(plan.Likes[1].Estate)));
            Assert.Throws<InvalidOperationException>(() => Do(s, "", "ask"));
            Assert.Contains(Affairs.All(s), a => a.Id == "outskirts" && a.Lines.Any(l => l.Contains("stands")));
        }
    }

    [Fact]
    public void WhoeverBuildsItKeepsIt()
    {
        var (own, estate, levy) = (Begun("harbour", "city"), Begun("harbour", "estate"), Begun("harbour", "levy"));
        Assert.InRange(estate.Outskirts.Open!.Price, own.Outskirts.Open!.Price / 2 - 500, own.Outskirts.Open!.Price / 2 + 500);
        Assert.True(levy.Outskirts.Open!.Price < own.Outskirts.Open!.Price);
        Assert.True(levy.Reputation < own.Reputation);
        foreach (var s in new[] { own, estate, levy }) Finish(s);
        Assert.Equal(0, estate.Outskirts.Weekly(estate));
        Assert.True(own.Outskirts.Weekly(own) < 0);
        var merchants = own.Works.Local("tuccarlar");
        Assert.True(estate.Outskirts.Opinion(estate, merchants) > own.Outskirts.Opinion(own, merchants));
        Assert.True(levy.Outskirts.Opinion(levy, "koyluler") < own.Outskirts.Opinion(own, "koyluler"));
    }

    [Fact]
    public void AnEmptyYardSlowsTheWorkAndAnEmptyChestStopsIt()
    {
        var s = Begun("gardens", "city");
        s.Works.Yard["stone"] = 0;
        s.Outskirts.Step(s);
        Assert.Equal(Outskirts.BuildWeeks - Outskirts.SlowPace, s.Outskirts.Open!.Left, 6);
        s.Treasury = 10;
        s.Outskirts.Step(s);
        Assert.Equal(Outskirts.BuildWeeks - Outskirts.SlowPace, s.Outskirts.Open!.Left, 6);
        Assert.True(s.Works.YardNeed("stone") >= Outskirts.Stone * 100);
    }

    [Fact]
    public void ThreeOfSixAndSilenceLeavesTheGroundEmpty()
    {
        var s = Grown(30_000);
        s.Outskirts.Step(s);
        s.Week = s.Outskirts.Deadline;
        s.Outskirts.Step(s);
        Assert.False(s.Outskirts.Pending(s));
        for (var i = 0; i < 3; i++)
        {
            (s.Treasury, s.Week) = (2_000_000, s.Week + 1);
            Do(s, "", "ask");
            Do(s, "what", s.Outskirts.Drawn[0]);
            Do(s, s.Outskirts.Asking, "city");
            Finish(s);
        }
        Assert.Equal(3, s.Outskirts.Sites.Select(x => x.Id).Distinct().Count());
        Assert.Equal("All the ground outside the walls is taken.", s.Outskirts.Blocker(s, "ask"));
    }

    [Fact]
    public void EveryQuarterHasAStoryForEveryKeeper()
    {
        foreach (var plan in Outskirts.Plans)
            foreach (var holder in new[] { "city", "estate", "levy" })
            {
                var s = Begun(plan.Id, holder);
                Finish(s);
                Assert.Single(Outskirts.Later, x => x.When(s));
            }
        Assert.All(Outskirts.Later, x => { Assert.Contains(x.Outcomes, o => o.Money == 0); Assert.All(x.Outcomes, o => Assert.True(o.Felt.Any(f => f.Points > 0) || o.Felt.Any(f => f.Points < 0))); });
        Assert.Equal(Aftermath.Sequels.Length, Aftermath.Sequels.Select(x => x.Id).Distinct().Count());
    }

    [Fact]
    public void ASaveKeepsTheBuildingSite()
    {
        var s = Begun("learned", "estate");
        var copy = JsonSerializer.Deserialize<SimState>(JsonSerializer.Serialize(s, Definitions.Json), Definitions.Json)!;
        Assert.Equal(JsonSerializer.Serialize(s.Outskirts), JsonSerializer.Serialize(copy.Outskirts));
    }

    [Fact]
    public void LateYearsAreDearerAndOfferMore()
    {
        var s = Grown(16_000);
        var plan = CityWorks.YearPlans.First(p => p.Cost > 0);
        Assert.Equal(plan.Cost * 2, CityWorks.PlanCost(s, plan));
        Assert.StartsWith((plan.Cost * 2).ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " akçe. ", CityWorks.YearText(s, plan));
        var seen = new HashSet<string>();
        for (var year = 30; year < 50; year++)
        {
            s.Works.YearAsked = year * 52;
            var offers = s.Works.YearOffers(s).Select(p => p.Id).ToArray();
            Assert.Equal(3, offers.Distinct().Count());
            seen.UnionWith(offers);
        }
        Assert.Equal(CityWorks.YearPlans.Length, seen.Count);
        s.Works.YearAsked = 3 * 52;
        Assert.All(s.Works.YearOffers(s), p => Assert.Contains(p, CityWorks.YearPlans.Take(CityWorks.EarlyPlans)));
    }

    [Fact]
    public void EveryLateVisitorCanBeAnsweredAndTheEstatesNotice()
    {
        foreach (var caller in Coffers.Callers)
            foreach (var gift in caller.Gifts)
            {
                var s = Grown();
                (s.Coffers.Asking, s.Coffers.Sum, s.Coffers.Deadline) = (caller.Id, 20_000, s.Week + 6);
                var card = Assert.Single(Prompts.All(s), p => p.Key.StartsWith("coffers"));
                Assert.Equal("refuse", card.Options[^1].Commands[0].Choice.Split(':')[1]);
                var option = card.Options.Single(o => o.Commands[0].Choice == $"{caller.Id}:{gift.Id}");
                Assert.NotEmpty(Echo.Preview(s, option.Commands)!);
                var cash = s.Treasury;
                Prompts.Take(s, option);
                Assert.Equal((long)(20_000 * gift.Part), cash - s.Treasury);
                Assert.False(s.Coffers.Pending(s));
                Assert.Equal(gift.Target != "", s.Modifiers.Any(m => m.Id == $"caller_{caller.Id}"));
            }
    }

    [Fact]
    public void VisitorsTakeTurns()
    {
        var s = Grown();
        s.Week = 2_600;
        var heard = new List<string>();
        for (var i = 0; i < 48; i++) { s.Coffers.Knock(s); heard.Add(s.Coffers.Asking); CommandHandler.Execute(s, new("coffers", "answer", Choice: $"{s.Coffers.Asking}:refuse")); }
        Assert.All(Coffers.Callers, c => Assert.Contains(c.Id, heard));
        for (var i = 1; i < heard.Count; i++) Assert.DoesNotContain(heard[i], heard.Skip(Math.Max(0, i - 10)).Take(Math.Min(i, 10)));
    }
}
