using System.Text.RegularExpressions;
using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

// The construction game in Venice, Amsterdam, Isfahan and Surat: same rules, own estates,
// own words, own soil, and a sovereign who asks for more each year.
public class CityWorksCitiesTests
{
    public static readonly TheoryData<string> Abroad = ["venice_1600", "amsterdam_1600", "isfahan_1600", "surat_1600", "london_1600", "lisbon_1600", "seville_1600", "paris_1600", "agra_1600", "beijing_1600", "osaka_1600", "malacca_1600", "manila_1600", "timbuktu_1600", "mexico_1600"];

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
    public void EveryPartBelongsToTheCity(string city)
    {
        var s = Started(city);
        Assert.Equal(CityWorks.OpeningTreasury, s.Treasury);
        var style = CityWorks.Styles[city];
        foreach (var part in new[] { "loncalar", "tuccarlar", "ulema", "koyluler", "yeniceri" }) Assert.Contains(s.Works.Local(part), s.Estates.Keys);
        Assert.Equal(5, style.Parts.Values.Distinct().Count());
    }

    [Theory, MemberData(nameof(Abroad))]
    public void NothingSpeaksOfIzmirsPeopleInAnotherCity(string city)
    {
        var w = Started(city).Works;
        var texts = CityWorks.Tasks.SelectMany(t => new[] { t.Title, t.How, t.Why })
            .Concat(CityWorks.Chapters.SelectMany(c => new[] { c.Title, c.Why, c.Reward }))
            .Concat(CityWorks.CityPaths.SelectMany(p => new[] { p.Title, p.Text }))
            .Concat(CityWorks.YearPlans.SelectMany(p => new[] { p.Title, p.Text }))
            .Concat(Sim.Integration.Outskirts.Plans.SelectMany(p => new[] { p.Title, p.Text, p.Promise }))
            .Concat(Sim.Integration.Standing.Letters.SelectMany(x => x.Ways.Select(o => o.Label).Append(x.Title).Append(x.Text)))
            .Concat(Sim.Integration.CrownShops.Later.SelectMany(x => x.Outcomes.Select(o => o.Label).Append(x.Title).Append(x.Text)))
            .Concat(Sim.Integration.Century.Cards.SelectMany(x => x.Outcomes.Select(o => o.Label).Append(x.Title).Append(x.Text)))
            .Concat(Sim.Integration.Outskirts.Later.SelectMany(x => x.Outcomes.Select(o => o.Label).Append(x.Title).Append(x.Text)))
            .Concat(Sim.Integration.Coffers.Callers.SelectMany(c => c.Gifts.Select(g => g.Label).Append(c.Title).Append(c.Text)))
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
            // Whoever comes to the full chests gets an answer.
            if (Sim.Politics.Prompts.All(busy).FirstOrDefault(p => p.Key.StartsWith("coffers")) is { } visitor) Sim.Politics.Prompts.Take(busy, visitor.Options.First(o => o.Blocker is null));
            // The channels, banks and dikes are kept up.
            if (busy.Ground.Pending(busy)) CommandHandler.Execute(busy, new("ground", Choice: busy.Ground.Answers(busy).First(o => o.Blocker is null).Id));
            // A seller who serves others first gets a present.
            foreach (var p in busy.Abroad.Partners.Where(p => p.Lots.Any(l => l.Good == "iron")).ToArray())
                if (busy.Treasury > 6_000 && busy.Abroad.Rank(busy, p.Id) > 1 && busy.Abroad.Blocker(busy, p.Id, "gift") is null) CommandHandler.Execute(busy, new("abroad", p.Id, Choice: "gift"));
            foreach (var p in busy.Abroad.Partners)
                foreach (var l in p.Lots.Where(l => l.Order == 0 && (l.Good is "tools" or "iron" or "timber" || l.Good is "wheat" or "rice" && busy.Works.Supply(busy, "wheat") < .8))) CommandHandler.Execute(busy, new("abroad", p.Id, 2, $"order:{l.Good}"));
            if (busy.Works.Active.Count() < busy.Works.Crews)
                foreach (var x in busy.Works.Shortages(busy))
                    if (CityWorks.Funders.FirstOrDefault(f => busy.Works.Blocker(busy, x.DefId, f) is null &&
                        (f != "city" || busy.Works.SafeToSpend(busy) > busy.Works.CostOf(CityWorks.Plan(x.DefId)!))) is { } funder)
                    { CommandHandler.Execute(busy, new("build", x.DefId, Choice: funder)); break; }
            Run(busy, 1);
        }
        // Building alone keeps the office for sixteen years, except in the hardest cities: there it only buys time.
        if (Sim.Integration.Terms.Of(city).Level < 5) Assert.False(busy.GameOver, busy.EndReason);
        Assert.True(busy.Year >= idle.Year + 3, $"{city} idle {idle.Year}, builder {busy.Year} {busy.EndReason}");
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
