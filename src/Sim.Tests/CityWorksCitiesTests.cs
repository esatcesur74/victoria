using System.Text.RegularExpressions;
using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

// The construction game in Venice, Amsterdam, Isfahan and Surat: same rules, own estates,
// own words, own once-only privilege, and a sovereign who asks for more each year.
public class CityWorksCitiesTests
{
    public static readonly TheoryData<string> Abroad = ["venice_1600", "amsterdam_1600", "isfahan_1600", "surat_1600"];

    private static SimState Started(string city, ulong seed = 1)
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), seed);
        CommandHandler.Execute(s, new("construction_start"));
        return s;
    }

    private static void Run(SimState s, int weeks)
    {
        var runner = new TickRunner();
        for (var i = 0; i < weeks && !s.GameOver; i++) { s.Paused = false; s.PendingEvent = null; runner.Advance(s); }
    }

    [Theory, MemberData(nameof(Abroad))]
    public void EveryPartAndPrivilegeBelongsToTheCity(string city)
    {
        var s = Started(city);
        Assert.Equal(CityWorks.OpeningTreasury, s.Treasury);
        var style = CityWorks.Styles[city];
        foreach (var part in new[] { "loncalar", "tuccarlar", "ulema", "koyluler", "yeniceri" }) Assert.Contains(s.Works.Local(part), s.Estates.Keys);
        Assert.Equal(5, style.Parts.Values.Distinct().Count());
        Assert.Equal(3, style.Quays.Length);
        foreach (var q in style.Quays)
        {
            Assert.All(q.Routes, r => Assert.Contains(s.Routes, x => x.Id == r.Route));
            Assert.All(q.Opinion, o => Assert.Contains(o.Estate, s.Estates.Keys));
            Assert.Contains(q.Portrait, s.Estates.Keys);
            Assert.Contains(q.Routes, r => r.Factor > 1); Assert.Contains(q.Routes, r => r.Factor < 1);
            Assert.Contains(q.Opinion, o => o.Opinion > 0); Assert.Contains(q.Opinion, o => o.Opinion < 0);
        }
    }

    [Theory, MemberData(nameof(Abroad))]
    public void NothingSpeaksOfIzmirsPeopleInAnotherCity(string city)
    {
        var w = Started(city).Works;
        var texts = CityWorks.Tasks.SelectMany(t => new[] { t.Title, t.How, t.Why })
            .Concat(CityWorks.Chapters.SelectMany(c => new[] { c.Title, c.Why, c.Reward }))
            .Concat(CityWorks.CityPaths.SelectMany(p => new[] { p.Title, p.Text }))
            .Concat(CityWorks.YearPlans.SelectMany(p => new[] { p.Title, p.Text }))
            .Append("The vakıf asks for a promise. The ulema and the janissaries are angry at the Porte.").Select(w.Say).ToArray();
        Assert.All(texts, t => Assert.DoesNotMatch(@"Istanbul|Izmir|Porte|Aegean|vakıf|[Uu]lema|[Jj]anissar|[Pp]easant|the the|(^|\. )\p{Ll}", t));
    }

    [Fact]
    public void IzmirKeepsItsOwnWords()
    {
        var w = Started("izmir_1600").Works;
        Assert.Equal("Pay Istanbul's share", w.Say("Pay Istanbul's share"));
        Assert.Equal("ulema", w.Local("ulema"));
        Assert.Equal(0, w.SovereignCall(Started("izmir_1600")));
    }

    [Theory, MemberData(nameof(Abroad))]
    public void ThePrivilegeIsGivenOnceAndMovesTheEstates(string city)
    {
        var s = Started(city);
        Run(s, CityWorks.QuayOpens);
        Assert.Contains(Politics.Prompts.All(s), p => p.Key == "works-quay");
        var pick = s.Works.Paths[0];
        CommandHandler.Execute(s, new("quay", Choice: pick.Id));
        Assert.Equal(pick.Routes[0].Factor, s.Multiplier($"route:{pick.Routes[0].Route}"));
        Assert.All(pick.Opinion, o => Assert.Equal(o.Opinion, s.Works.Opinion(s.Week, o.Estate)));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("quay", Choice: s.Works.Paths[1].Id)));
        Assert.False(s.Works.Shuts("amsterdam"));
    }

    [Fact]
    public void TheSovereignIsPaidOrRemembersIt()
    {
        SimState NewYear(bool rich)
        {
            var s = Started("venice_1600");
            Run(s, 51);
            s.Treasury = rich ? 60_000 : 0;
            return s;
        }
        var (rich, poor) = (NewYear(true), NewYear(false));
        var call = rich.Works.SovereignCall(rich);
        Assert.True(call >= CityWorks.CallBase);
        poor.Works.StepSovereign(poor); rich.Works.StepSovereign(rich);
        Assert.InRange(rich.Treasury, 60_000 - call - 1, 60_000 - call + 1);
        Assert.True(poor.Reputation < rich.Reputation);
    }

    [Fact]
    public void IsfahanHasNoFishingBoats()
    {
        var s = Started("isfahan_1600");
        Assert.All(CityWorks.Funders, f => Assert.Equal("Isfahan has no sea.", s.Works.Blocker(s, "fishing_boat", f)));
        Assert.DoesNotContain(s.Works.Shortages(s), x => x.Good == "fish");
    }

    [Theory, MemberData(nameof(Abroad))]
    public void AnIdleGovernorIsSentHomeAndABuilderStays(string city)
    {
        var idle = Started(city);
        Run(idle, 52 * 16);
        Assert.True(idle.GameOver, $"{city} reputation {idle.Reputation}");
        Assert.InRange(idle.Year, 1603, 1615);

        var busy = Started(city);
        for (var i = 0; i < 52 * 16 && !busy.GameOver; i++)
        {
            if (busy.Works.QuayPending(busy)) CommandHandler.Execute(busy, new("quay", Choice: "local"));
            if (busy.Works.Active.Count() < busy.Works.Crews)
                foreach (var x in busy.Works.Shortages(busy))
                    if (CityWorks.Funders.FirstOrDefault(f => busy.Works.Blocker(busy, x.DefId, f) is null &&
                        (f != "city" || busy.Works.SafeToSpend(busy) > busy.Works.CostOf(CityWorks.Plan(x.DefId)!))) is { } funder)
                    { CommandHandler.Execute(busy, new("build", x.DefId, Choice: funder)); break; }
            Run(busy, 1);
        }
        Assert.False(busy.GameOver, busy.EndReason);
        Assert.True(busy.Population > idle.Population);
    }

    [Fact]
    public void ASavedGameKeepsItsCity()
    {
        var s = Started("surat_1600");
        Run(s, 20);
        var copy = s.Copy();
        Assert.Equal("surat_1600", copy.Works.City);
        Run(s, 60); Run(copy, 60);
        Assert.Equal((s.Treasury, s.Population, s.Reputation), (copy.Treasury, copy.Population, copy.Reputation));
    }
}
