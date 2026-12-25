using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Integration;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

public class CasesTests
{
    private static SimState Started(string city = "izmir_1600")
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), 7);
        CommandHandler.Execute(s, new("construction_start"));
        s.Treasury = 60_000;
        return s;
    }

    private static string Slot(Case c) => c.Kind == "rumour" ? $"rumour:{c.Of}" : c.Kind;

    // Opens a matter of the kind and gives it this very story.
    private static SimState With(string city, Case c)
    {
        var s = Started(city);
        var (a, b) = (s.Works.Local("loncalar"), s.Works.Local("tuccarlar"));
        switch (c.Kind)
        {
            case "bribe": s.Bribes.Pending = new() { Id = 1, Estate = a, Favour = "ihale", Amount = 600, Deadline = 8 }; break;
            case "lawsuit": s.Law.Cases.Add(new() { Id = 1, Plaintiff = a, Defendant = b, Value = 900, Deed = b, AnswerBy = 8 }); break;
            case "community": s.Communities.Pending = new() { Id = 1, Community = Communities.Of(s)[0].Id, Kind = c.Of, Deadline = 8 }; break;
            case "intel": s.Intel.Active = new() { Id = 1, Source = CounterIntel.Local, Until = 52 }; break;
            default: s.Rumours.Spread(s, c.Of); break;
        }
        s.Cases.Step(s);
        s.Cases.Dealt[Slot(c)] = c.Id;
        return s;
    }

    [Fact]
    public void EveryStoryIsWholeAndNoWayOutIsFree()
    {
        Assert.Equal(Cases.All.Length, Cases.All.Select(c => c.Id).Distinct().Count());
        foreach (var kind in new[] { "bribe", "lawsuit", "community", "intel" }) Assert.True(Cases.All.Count(c => c.Kind == kind) >= 6, kind);
        foreach (var r in Rumours.Stories.Concat(Rumours.TownStories))
            foreach (var sea in new[] { true, false }) Assert.Contains(Cases.All, c => c.Kind == "rumour" && c.Of == r.Id && (c.Sea is null || c.Sea == sea));
        Assert.All(Cases.All, c => Assert.True(c.Way.Money < 0 || c.Way.Factor < 1 || c.Way.Reputation < 0 || c.Way.Felt!.Any(f => f.Points < 0), c.Id));
        // Bribes, rumours and idle property do harm; no two stories of a kind end the same way.
        Assert.All(Cases.All.Where(c => c.Kind is "bribe" or "rumour" or "lawsuit"), c => Assert.True(c.Target != "" && c.Factor < 1, c.Id));
        Assert.Equal(Cases.All.Length - 1, Cases.All.Select(c => (c.Kind, c.Way.Money, c.Way.Reputation, c.Way.Target, c.Way.Factor, string.Join(",", c.Way.Felt!))).Distinct().Count());
        Assert.All(Cases.All, c => Assert.Contains(c.Target, new[] { "", "harvest", "trade", "production" }));
    }

    [Theory]
    [InlineData("izmir_1600"), InlineData("venice_1600"), InlineData("amsterdam_1600"), InlineData("isfahan_1600"), InlineData("surat_1600"), InlineData("bursa_1600"), InlineData("selanik_1600"), InlineData("kahire_1600"), InlineData("istanbul_1600"), InlineData("london_1600"), InlineData("lisbon_1600"), InlineData("seville_1600"), InlineData("paris_1600"), InlineData("agra_1600"), InlineData("beijing_1600"), InlineData("osaka_1600"), InlineData("malacca_1600"), InlineData("manila_1600"), InlineData("timbuktu_1600"), InlineData("mexico_1600")]
    public void EveryStoryCanBeAnsweredInItsOwnWayInEveryCity(string city)
    {
        foreach (var c in Cases.All)
        {
            var s = With(city, c);
            if (c.Sea is { } sea && sea == s.Works.Inland) continue;
            var card = Prompts.All(s).Single(p => p.Key.StartsWith(Slot(c) + ":"));
            var own = Assert.Single(card.Options, o => o.Commands[0].Type == "case");
            Assert.Null(own.Blocker);
            Assert.NotEmpty(Echo.Preview(s, own.Commands)!);
            var purse = s.Treasury;
            CommandHandler.Execute(s, own.Commands[0]);
            Assert.Equal(purse + Cases.Sum(s, c.Way), s.Treasury);
            Assert.DoesNotContain(Prompts.All(s), p => p.Key == card.Key);
            Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, own.Commands[0]));
            if (c.Way.Target != "") Assert.Contains(s.Modifiers, m => m.Target == c.Way.Target && m.Multiplier == c.Way.Factor);
            Assert.DoesNotContain(s.Modifiers, m => m.Id == $"case:{c.Id}");
        }
    }

    [Fact]
    public void ABribeTakenIsPaidForByTheCity()
    {
        var c = Cases.All.First(x => x.Id == "bribe:pasture");
        var s = With("izmir_1600", c);
        var before = s.Multiplier("harvest");
        CommandHandler.Execute(s, new("bribe", Choice: "accept"));
        Assert.Equal((double)(before * c.Factor), s.Multiplier("harvest"), 6);
        Assert.True(s.Chains.Opinion(s.Week, "koyluler") < 0);
        // Saying no costs the fields nothing.
        s = With("izmir_1600", c);
        CommandHandler.Execute(s, new("bribe", Choice: "refuse"));
        Assert.Equal(before, s.Multiplier("harvest"), 6);
    }

    [Fact]
    public void ARumourWeighsAsLongAsItLivesAndASuitAsLongAsItLasts()
    {
        var s = With("izmir_1600", Cases.All.First(x => x.Id == "rumour:define"));
        s.Cases.Step(s);
        Assert.Contains(s.Modifiers, m => m.Id == "case:rumour:define");
        CommandHandler.Execute(s, new("rumour", Choice: "define"));
        s.Cases.Step(s);
        Assert.DoesNotContain(s.Modifiers, m => m.Id == "case:rumour:define");

        s = With("izmir_1600", Cases.All.First(x => x.Id == "lawsuit:mill"));
        // Nobody answers: the judges take it, and the mill stands still meanwhile.
        s.Law.Cases[0].Stage = "court"; s.Law.Cases[0].Due = 4;
        s.Cases.Step(s);
        Assert.Contains(s.Modifiers, m => m.Id == "case:lawsuit:mill");
        s.Law.Cases[0].Stage = "final";
        s.Cases.Step(s);
        Assert.DoesNotContain(s.Modifiers, m => m.Id == "case:lawsuit:mill");
    }

    [Fact]
    public void TheDeckIsPlayedOutBeforeAStoryComesBack()
    {
        var s = Started();
        var told = new List<string>();
        var all = Cases.All.Count(c => c.Kind == "bribe");
        for (var i = 1; i <= all; i++)
        {
            s.Bribes.Pending = new() { Id = i, Estate = "loncalar", Favour = "ihale", Amount = 500, Deadline = 9_999 };
            s.Cases.Step(s);
            told.Add(s.Cases.Of(s, "bribe")!.Id);
        }
        Assert.Equal(all, told.Distinct().Count());
    }

    [Fact]
    public void OldGamesKeepTheirPlainCards()
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), "izmir_1600"), 7);
        s.Bribes.Pending = new() { Id = 1, Estate = "loncalar", Favour = "ihale", Amount = 500, Deadline = 8 };
        s.Cases.Step(s);
        Assert.Null(s.Cases.Of(s, "bribe"));
        Assert.DoesNotContain(Prompts.All(s).SelectMany(p => p.Options), o => o.Commands[0].Type == "case");
    }

    // Cities whose line to Holland carries no cotton can hold the berth treaty as well.
    [Theory]
    [InlineData("london_1600"), InlineData("lisbon_1600"), InlineData("seville_1600"), InlineData("paris_1600"), InlineData("agra_1600"), InlineData("beijing_1600"), InlineData("osaka_1600"), InlineData("malacca_1600"), InlineData("manila_1600"), InlineData("timbuktu_1600"), InlineData("mexico_1600"), InlineData("izmir_1600")]
    public void TheDutchBerthStandsWithoutCotton(string city)
    {
        var s = Started(city);
        s.Diplomacy.Treaties.Add(new() { Partner = "amsterdam", Kind = "dutch_berth", State = "active", Until = 104 });
        for (var i = 0; i < 4; i++) s.Diplomacy.Step(s);
        Assert.NotNull(s.Diplomacy.Active("amsterdam", s.Week));
    }
}
