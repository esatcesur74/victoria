using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// Works that take years, close another for ever and change the city for good.
public class GreatWorksTests
{
    private static SimState Made(string city = "izmir_1600")
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), 1);
        CommandHandler.Execute(s, new("construction_start"));
        s.Treasury = 900_000;
        s.Works.ChaptersDone = CityWorks.GreatChapter;
        s.Works.Known = [.. CityWorks.Studies.Select(x => x.Id)];
        return s;
    }

    private static void Do(SimState s, string id, string what) => CommandHandler.Execute(s, new("great", id, Choice: what));
    private static string Refused(SimState s, string id, string what) => Assert.Throws<InvalidOperationException>(() => Do(s, id, what)).Message;

    private static void Run(SimState s, int weeks, bool supplied = true)
    {
        var runner = new TickRunner();
        for (var i = 0; i < weeks && !s.GameOver; i++)
        {
            if (supplied) foreach (var good in s.Works.YardList) s.Works.Yard[good] = 500;
            (s.Paused, s.PendingEvent) = (false, null);
            runner.Advance(s);
        }
    }

    private static void Finish(SimState s, string id, string crack = "mend")
    {
        s.Treasury = Math.Max(s.Treasury, 900_000);
        while (s.Works.SiteOf(id) is not { DoneWeek: > 0 })
        {
            if (s.Works.CrackPending(s) is not null) Do(s, id, crack);
            if (s.Works.GreatBlocker(s, id, "own") is null) Do(s, id, "begin:own");
            Run(s, 1);
            Assert.False(s.GameOver);
        }
    }

    [Fact]
    public void EveryQuestionHasTwoAnswersThatPleaseAndAnger()
    {
        foreach (var q in CityWorks.GreatQuestions) Assert.Equal(2, CityWorks.GreatWorks.Count(w => w.Question == q.Id));
        foreach (var w in CityWorks.GreatWorks)
        {
            Assert.Contains(CityWorks.Studies, x => x.Id == w.Study);
            Assert.Contains(w.Likes, l => l.Points > 0);
            Assert.Contains(w.Likes, l => l.Points < 0);
        }
    }

    [Fact]
    public void ItNeedsAGrownCityAStudyAndMoney()
    {
        var s = Made();
        s.Works.ChaptersDone = 0;
        Assert.Contains("chapter", Refused(s, "waters", "begin:own"));
        s.Works.ChaptersDone = 2;
        s.Works.Known.Remove("medicine");
        Assert.Contains("must learn", Refused(s, "waters", "begin:own"));
        s.Works.Known.Add("medicine");
        s.Treasury = 10;
        Assert.Contains("treasury", Refused(s, "waters", "begin:own"));
        s.Treasury = 900_000;
        foreach (var id in s.Diplomacy.Influence.Keys.ToArray()) s.Diplomacy.Influence[id] = 20;
        Assert.Contains("standing", Refused(s, "waters", "begin:foreign"));
    }

    [Fact]
    public void TheFirstStoneClosesTheOtherForEver()
    {
        var s = Made();
        Do(s, "waters", "begin:own");
        Assert.Contains("cannot be undone", Refused(s, "library", "begin:own"));
        Assert.Contains("One great work at a time", Refused(s, "harbour", "begin:own"));
        Finish(s, "waters");
        Assert.Contains("cannot be undone", Refused(s, "library", "begin:own"));
        Assert.Contains("stands", Refused(s, "waters", "begin:own"));
        Do(s, "harbour", "begin:own");
        Assert.True(s.Works.GreatWhole("harbour") > CityWorks.GreatOf("harbour").Cost);
    }

    [Fact]
    public void WithoutMaterialTheSiteStandsStill()
    {
        var s = Made();
        s.Policies.BannedGoods.UnionWith(["timber", "stone", "iron", "copperware", "tools"]);
        s.Works.Yard.Clear();
        Do(s, "waters", "begin:own");
        Run(s, 5, false);
        Assert.Equal(CityWorks.StageWeeks, s.Works.OpenSite!.Left);
        Assert.NotEqual("", s.Works.GreatLack(s.Works.OpenSite));
        Run(s, 5);
        Assert.Equal(CityWorks.StageWeeks - 5, s.Works.OpenSite.Left, 3);
    }

    [Fact]
    public void ItKeepsACrewAndAFasterBuilderCostsSomebody()
    {
        var s = Made();
        foreach (var d in new[] { "bakery", "water_mill", "wheat_farm" }) CommandHandler.Execute(s, new("build", d, Choice: "city"));
        var before = s.Works.Working.Count();
        var anger = s.Works.Classes.FirstOrDefault(c => c.Id == "country")?.Anger ?? 0;
        Run(s, 1);
        Do(s, "bazaar", "begin:levy");
        Assert.Equal(before - 1, s.Works.Working.Count());
        Assert.True(s.Works.Classes.Single(c => c.Id == "country").Anger > anger);
        Assert.True(s.Works.GreatCost("bazaar", "levy") < s.Works.GreatCost("bazaar", "own"));
        Assert.Contains(s.Echo.Marks, m => m.Key == "great:bazaar" && m.Estate == "koyluler" && m.Points < 0);
        Run(s, 5);
        Assert.Equal(CityWorks.StageWeeks - 6, s.Works.OpenSite!.Left, 3);
    }

    [Theory]
    [InlineData("mend", 1), InlineData("redo", 1), InlineData("hide", CityWorks.Hidden), InlineData("", CityWorks.Hidden)]
    public void ACrackIsAnsweredOnceAndAHiddenOneNeverHeals(string answer, double strength)
    {
        var s = Made();
        Do(s, "bazaar", "begin:own");
        Assert.Contains("Nothing is cracked", Refused(s, "bazaar", "mend"));
        while (s.Works.CrackPending(s) is null)
        {
            if (s.Works.OpenSite!.Left <= 0) Do(s, "bazaar", "begin:own");
            Run(s, 1);
        }
        Assert.Contains(Prompts.All(s), p => p.Key == "great-crack:bazaar" && p.Options.Length == 3);
        var (gold, left) = (s.Treasury, s.Works.OpenSite!.Left);
        if (answer != "") Do(s, "bazaar", answer); else Run(s, CityWorks.CrackWeeks);
        Assert.Null(s.Works.CrackPending(s));
        if (answer == "mend") Assert.Equal(gold - s.Works.MendCost(s.Works.OpenSite), s.Treasury);
        if (answer == "redo") Assert.Equal(left + CityWorks.RedoWeeks, s.Works.OpenSite.Left);
        Finish(s, "bazaar");
        Assert.Equal(1 + .04 * strength, s.Modifiers.Single(m => m.Id == "great_bazaar_production").Multiplier, 6);
    }

    [Fact]
    public void ASilentSiteAndAFinishedWorkWeighOnTheEstates()
    {
        var s = Made();
        Do(s, "library", "begin:own");
        while (s.Works.OpenSite!.Left > 0) Run(s, 1);
        double Target(string e) => s.Works.Opinion(s.Week, e);
        var fresh = Target("loncalar");
        s.Works.OpenSite.Idle = s.Week - CityWorks.GreatIdle;
        Assert.Equal(fresh + CityWorks.IdleOpinion, Target("loncalar"), 6);
        s.Works.OpenSite.Idle = s.Week;
        var (thought, scholars) = (s.Works.Thought(s), Target("ulema"));
        s.Works.OpenSite.DoneWeek = s.Week;
        Assert.Equal(thought * 1.5, s.Works.Thought(s), 6);
        Assert.Equal(scholars + 7, Target("ulema"), 6);
    }

    [Theory]
    [InlineData("izmir_1600"), InlineData("venice_1600"), InlineData("amsterdam_1600"), InlineData("isfahan_1600"), InlineData("surat_1600"), InlineData("bursa_1600"), InlineData("selanik_1600"), InlineData("kahire_1600"), InlineData("istanbul_1600"), InlineData("london_1600"), InlineData("lisbon_1600"), InlineData("seville_1600"), InlineData("paris_1600"), InlineData("agra_1600"), InlineData("beijing_1600"), InlineData("osaka_1600"), InlineData("malacca_1600"), InlineData("manila_1600"), InlineData("timbuktu_1600"), InlineData("mexico_1600")]
    public void EveryCityCanBuildThemAndTheEstatesHearIt(string city)
    {
        var s = Made(city);
        foreach (var w in CityWorks.GreatWorks)
        {
            Assert.Null(s.Works.GreatBlocker(s, w.Id, "own"));
            Assert.NotEmpty(Echo.Preview(s, [new PlayerCommand("great", w.Id, Choice: "begin:own")])!);
            foreach (var good in new[] { "iron", s.Works.RareOf(s, w) }) Assert.True(s.Abroad.SellersOf(good).Any(), $"{city}: nobody sells {good}");
        }
        Assert.Equal(city is "isfahan_1600" or "bursa_1600" or "agra_1600" or "beijing_1600", s.Works.GreatTitle(CityWorks.GreatOf("harbour")).Contains("road"));
        if (city == "amsterdam_1600") Assert.NotEmpty(s.Abroad.SellersOf("stone"));
    }

    [Fact]
    public void ASaveKeepsTheSite()
    {
        var s = Made();
        Do(s, "walls", "begin:own");
        Run(s, 3);
        var copy = JsonSerializer.Deserialize<SimState>(JsonSerializer.Serialize(s, Definitions.Json), Definitions.Json)!;
        Assert.Equal(s.Works.OpenSite!.Left, copy.Works.OpenSite!.Left);
        Assert.Equal("gunpowder", copy.Works.OpenSite.Rare);
    }
}
