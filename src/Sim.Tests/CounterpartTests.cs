using System.Text.Json;
using Sim.Cli;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

public class CounterpartTests
{
    private static PartnerView View(bool need = true, int trust = 60, int influence = 60, bool sanctioning = false,
        bool bound = false, int offers = 0, int since = int.MaxValue, double support = 50) =>
        new("venice", "grain_license", need, trust, influence, sanctioning, bound, offers, since, support);

    [Fact]
    public void ACouncilOffersWaitsOrRefusesFromWhatItCanSee()
    {
        Assert.Equal("offer", Counterparts.Decide(View()).Choice);
        Assert.Equal("wait", Counterparts.Decide(View(need: false)).Choice);
        Assert.Equal("wait", Counterparts.Decide(View(bound: true)).Choice);
        Assert.Equal("wait", Counterparts.Decide(View(offers: Counterparts.MaxOffers)).Choice);
        Assert.Equal("wait", Counterparts.Decide(View(since: Counterparts.MinGap - 1)).Choice);
        Assert.Equal("wait", Counterparts.Decide(View(trust: 35)).Choice);
        Assert.Equal("wait", Counterparts.Decide(View(support: 30)).Choice);
        Assert.Equal("refuse", Counterparts.Decide(View(sanctioning: true)).Choice);
        Assert.Equal("refuse", Counterparts.Decide(View(influence: 20)).Choice);
        Assert.Equal("refuse", Counterparts.Decide(View(trust: 20, need: false)).Choice);
    }

    private static SimState At1612()
    {
        var s = SimulationTests.City();
        s.Week = (1612 - s.StartYear) * 52;
        return s;
    }

    private static void Week(SimState s)
    {
        s.Amsterdam.EndWeek(s);
        s.Diplomacy.Step(s);
        s.Dutch.Step(s);
        s.Venice.Step(s);
        s.Week++;
    }

    [Fact]
    public void AStarvedAmsterdamOffersAtMostTwiceInAnyTwoYears()
    {
        var s = At1612();
        for (var i = 0; i < 312; i++) Week(s);
        var offers = s.Diplomacy.Treaties.Where(t => t.Partner == "amsterdam").Select(t => t.Offered).ToList();
        Assert.NotEmpty(offers);
        foreach (var start in offers)
            Assert.True(offers.Count(w => w >= start && w - start < Counterparts.Window) <= Counterparts.MaxOffers);
        Assert.All(offers.Zip(offers.Skip(1)), p => Assert.True(p.Second - p.First >= Counterparts.MinGap));
        Assert.Contains(s.Diplomacy.Decisions, d => d.Partner == "amsterdam" && d.Choice == "wait");
    }

    [Fact]
    public void IzmirsHiddenStateDoesNotChangeTheirDecisions()
    {
        var a = At1612();
        var b = a.Copy();
        for (var i = 0; i < 104; i++)
        {
            b.Treasury = 1_000_000 + i;
            foreach (var e in b.Estates.Values) e.Satisfaction = i % 100;
            foreach (var w in b.Warehouses) w.Stock["wheat"] = 500 + i;
            Week(a); Week(b);
        }
        Assert.NotEmpty(a.Diplomacy.Decisions);
        Assert.Equal(JsonSerializer.Serialize(a.Diplomacy, Definitions.Json), JsonSerializer.Serialize(b.Diplomacy, Definitions.Json));
    }

    [Fact]
    public void TheSameStartRepeatsTheSameDecisions()
    {
        string Run()
        {
            var s = SimulationTests.City();
            var runner = new TickRunner();
            var policy = new HeadlessPolicy("regional");
            while (s.Year < 1620 && !s.GameOver)
            {
                policy.BeforeWeek(s);
                s.Paused = false;
                if (!runner.Advance(s)) break;
            }
            Assert.NotEmpty(s.Diplomacy.Decisions);
            return JsonSerializer.Serialize(s.Diplomacy, Definitions.Json);
        }
        Assert.Equal(Run(), Run());
    }

    [Fact]
    public void ARefusingSenateTurnsAwayIzmirsEnvoy()
    {
        var s = At1612();
        s.Diplomacy.Envoys = false;
        s.Diplomacy.Influence["venice"] = 20;
        for (var i = 0; i < 14; i++) Week(s);
        Assert.Contains(s.Diplomacy.Decisions, d => d.Partner == "venice" && d.Choice == "refuse");
        Assert.Single(s.Notifications, n => n.Contains("askıya aldı"));
        s.Venice.ShortWeeks = 26;
        s.Diplomacy.Influence["venice"] = 60;
        var treaty = s.Diplomacy.Pitch(s, "venice", "grain_license");
        Assert.Equal("rejected", treaty.State);
        Assert.Equal("görüşmeler askıda", treaty.Terms);
    }
}
