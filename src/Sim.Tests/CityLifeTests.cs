using System.Text.RegularExpressions;
using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Integration;
using Sim.Politics;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

// Ways of working, the classes and their movements, the city's laws, its studies, the builders'
// yard, the estates' answer to every decision and the council day.
public class CityLifeTests
{
    private static SimState Made(string city = "izmir_1600", ulong seed = 3)
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), seed);
        CommandHandler.Execute(s, new("construction_start"));
        s.Treasury = 200_000;
        return s;
    }

    private static SimState Run(SimState s, int weeks)
    {
        var runner = new TickRunner();
        for (var i = 0; i < weeks && !s.GameOver; i++) { s.Paused = false; s.PendingEvent = null; s.Reputation = 60; runner.Advance(s); }
        return s;
    }

    private static void Do(SimState s, string type, string target = "", string choice = "", double value = 0) => CommandHandler.Execute(s, new(type, target, value, choice));
    private static string Refused(SimState s, string type, string target = "", string choice = "") => Assert.Throws<InvalidOperationException>(() => Do(s, type, target, choice)).Message;
    private static void KnowAll(SimState s) => s.Works.Known.AddRange(CityWorks.Studies.Select(x => x.Id).Except(s.Works.Known).ToArray());

    // ---- studies ---------------------------------------------------------------------

    [Fact]
    public void AWorkWaitsForItsStudy()
    {
        var s = Made();
        Assert.Contains("Better spinning wheels", s.Works.Blocker(s, "cotton_spinner", "city"));
        Assert.Null(s.Works.Blocker(s, "water_mill", "city"));
        Do(s, "study", "spinning");
        Assert.Contains("working on it", Refused(s, "study", "spinning"));
        Assert.Contains("Better spinning wheels", Refused(s, "study", "looms"));
        s.Works.Learned["spinning"] = 1_000;
        Run(s, 1);
        Assert.Contains("spinning", s.Works.Known);
        Assert.DoesNotContain("learn", s.Works.Blocker(s, "cotton_spinner", "city") ?? "");
        // Scholars who get no order choose one themselves, and one laid aside keeps its points.
        Run(s, 1);
        Assert.NotEqual("", s.Works.Studying);
        var points = s.Works.Learned[s.Works.Studying];
        var first = s.Works.Studying;
        Do(s, "study", CityWorks.Studies.First(x => x.Id != first && s.Works.StudyBlocker(s, x.Id) is null).Id);
        Assert.Equal(points, s.Works.Learned[first]);
    }

    [Fact]
    public void SchoolsFriendsAndThePressMakeStudyFaster()
    {
        var s = Made();
        var slow = s.Works.Thought(s);
        Do(s, "study", "schools", value: 1);
        Assert.True(s.Works.Thought(s) > slow);
        Assert.Throws<InvalidOperationException>(() => Do(s, "study", "schools", value: 3));
        var forge = CityWorks.StudyOf("forge");
        s.Diplomacy.Influence["venice"] = 40; s.Diplomacy.Influence["london"] = 40; s.Diplomacy.Influence["istanbul"] = 40;
        var alone = s.Works.StudyCost(s, forge);
        s.Diplomacy.Influence["venice"] = 70;
        Assert.Equal("venice", CityWorks.TeacherOf(s, forge));
        Assert.True(s.Works.StudyCost(s, forge) < alone);
        var before = s.Works.Thought(s);
        s.Works.Known.Add("press");
        Assert.Equal(before * (1 + CityWorks.PressGain), s.Works.Thought(s), 6);
    }

    [Fact]
    public void EveryStudyOpensSomethingAndEveryNeedExists()
    {
        var ids = CityWorks.Studies.Select(x => x.Id).ToHashSet();
        Assert.Equal(CityWorks.Studies.Length, ids.Count);
        foreach (var x in CityWorks.Studies)
        {
            Assert.All(x.Needs, n => Assert.Contains(n, ids));
            Assert.All(x.Works, w => Assert.Contains(w, CityWorks.Catalogue));
            Assert.All(x.Teachers, t => Assert.Contains(ForeignMarkets.Countries, c => c.Id == t));
            Assert.True(x.Works.Length + x.Ways.Length > 0 || x.Id is "charts" or "ledgers" or "medicine" or "press");
        }
        var s = Made();
        var plain = s.Abroad.DangerOf(s, "golconda", "small");
        s.Works.Known.Add("charts");
        Assert.True(s.Abroad.DangerOf(s, "golconda", "small") < plain);
    }

    // ---- ways ------------------------------------------------------------------------

    [Fact]
    public void ANewWayTakesTimeAndGivesMoreOnlyWithItsMaterial()
    {
        var s = Made();
        Assert.Contains("The iron plough", Refused(s, "way", "wheat_farm", "iron"));
        KnowAll(s);
        var cash = s.Treasury;
        Do(s, "way", "wheat_farm", "iron");
        Assert.True(s.Treasury < cash);
        Assert.True(s.Works.Makes("wheat_farm") < 1);
        Refused(s, "way", "wheat_farm", "estate");
        Run(s, 9);
        Assert.Equal("iron", s.Works.WayOf("wheat_farm").Id);
        s.Works.Care["way:wheat_farm:tools"] = 0;
        var bare = s.Works.Makes("wheat_farm");
        s.Works.Care["way:wheat_farm:tools"] = 1;
        Assert.True(bare > 1 && s.Works.Makes("wheat_farm") > bare);
        Do(s, "way", "wheat_farm", "old");
        Run(s, 5);
        Assert.Equal("old", s.Works.WayOf("wheat_farm").Id);
    }

    [Fact]
    public void GreatEstatesNeedTheLawAndCannotBeUndone()
    {
        var s = Made();
        Assert.Contains("Land for sale", Refused(s, "way", "wheat_farm", "estate"));
        s.Works.InForce["land"] = "estates";
        var peasants = EstateSystem.Target(s, "koyluler");
        Do(s, "way", "wheat_farm", "estate");
        Run(s, 13);
        Assert.Equal("estate", s.Works.WayOf("wheat_farm").Id);
        Assert.True(s.Works.HandsOf("wheat_farm") < 1);
        Assert.Contains("cannot be undone", Refused(s, "way", "wheat_farm", "old"));
        Assert.Contains("cannot be taken back", Refused(s, "law", choice: "propose:commons"));
        Assert.True(EstateSystem.Target(s, "koyluler") < peasants);
    }

    [Fact]
    public void GroundThatIsForcedWearsOutAndRecovers()
    {
        var s = Made();
        var trade = s.Buildings.First(b => CityWorks.WaysOf(b.DefId).Any(w => w.Id == "hard")).DefId;
        s.Works.Ways[trade] = "hard";
        Run(s, 60);
        var worn = s.Works.GroundOf(trade);
        Assert.InRange(worn, CityWorks.WornGround, .97);
        s.Works.Ways[trade] = "rest";
        Run(s, 40);
        Assert.True(s.Works.GroundOf(trade) > worn);
    }

    // ---- laws and movements ----------------------------------------------------------

    [Fact]
    public void ALawMovesWithThePowerBehindIt()
    {
        var s = Made();
        Assert.All(CityWorks.AllLaws, l => Assert.Equal(l.Topic, CityWorks.Topics.Single(t => t.Laws.Contains(l)).Id));
        Run(s, 1); // the estates weigh nothing before the first week
        Do(s, "law", choice: "propose:leases");
        Refused(s, "law", choice: "propose:floor");
        Refused(s, "law", choice: "press");
        var pace = s.Works.Pace(s, CityWorks.LawOf("leases"));
        var foe = s.Estates.Keys.Single(e => s.Works.Stance(e, CityWorks.LawOf("leases")) < 0);
        Do(s, "law", choice: $"quiet:{foe}");
        Assert.True(s.Works.Pace(s, CityWorks.LawOf("leases")) > pace);
        for (var i = 0; i < CityWorks.LawPatience && s.Works.Debate is not null; i++) Run(s, 1);
        Assert.Equal("leases", s.Works.InForce["land"]);
        Assert.Contains("needs rest", Refused(s, "law", choice: "propose:floor"));
    }

    [Fact]
    public void ALawPressedThroughIsRemembered()
    {
        var s = Made();
        Do(s, "law", choice: "propose:open");
        s.Works.Debate!.Progress = CityWorks.PressFrom;
        var guilds = EstateSystem.Target(s, "loncalar");
        var name = s.Reputation;
        Do(s, "law", choice: "press");
        Assert.Equal("open", s.Works.InForce["guilds"]);
        Assert.Equal(name - CityWorks.PressReputation, s.Reputation);
        // The law itself and the way it was made.
        Assert.True(EstateSystem.Target(s, "loncalar") < guilds + CityWorks.PressPoints);
    }

    [Fact]
    public void AnAngryClassAsksAndStopsWorkWhenNobodyAnswers()
    {
        var s = Made();
        Run(s, 1);
        CityClass Hands() => s.Works.Classes.Single(c => c.Id == "hands");
        Hands().Anger = .9;
        Run(s, 1);
        var prompt = Prompts.All(s).Single(p => p.Key.StartsWith("works-demand"));
        Assert.Equal(3, prompt.Options.Length);
        var paid = s.Copy(); var forced = s.Copy(); var granted = s.Copy();
        Do(paid, "law", choice: "coins");
        Assert.True(paid.Works.Classes.Single(c => c.Id == "hands").Anger < Hands().Anger);
        Do(forced, "law", choice: "guard");
        Assert.True(forced.Works.Classes.Single(c => c.Id == "hands").Scar > 0);
        Do(granted, "law", choice: "grant");
        Assert.Equal("hands", granted.Works.Debate!.For);
        for (var i = 0; i < CityWorks.AnswerWeeks + 1; i++) { Hands().Anger = .9; Run(s, 1); }
        Assert.True(Hands().StrikeUntil > s.Week);
        Assert.Equal(CityWorks.StrikeWork, s.Works.Attendance(s, "bakery"));
    }

    [Fact]
    public void ShopsPayWagesAndTheWageLawsHold()
    {
        var s = Run(Made(), 30);
        var shops = s.Buildings.Where(b => !s.Defs.Buildings[b.DefId].PublicWorks && b.ConstructionWeeks == 0).ToArray();
        Assert.All(shops, b => Assert.InRange(b.Wage, CityWorks.PoorestWage, CityWorks.RichestWage));
        s.Works.InForce["wages"] = "floor";
        Assert.All(shops, b => Assert.True(s.Works.WageOf(b) >= CityWorks.LowestWage));
        s.Works.InForce["wages"] = "cap";
        Assert.All(shops, b => Assert.True(s.Works.WageOf(b) <= CityWorks.HighestWage));
    }

    // ---- the estates hear everything ---------------------------------------------------

    [Fact]
    public void EveryCommandReachesTheEstates()
    {
        var root = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(root, "src", "Sim"))) root = Path.GetDirectoryName(root)!;
        var handler = File.ReadAllText(Path.Combine(root, "src", "Sim", "Core", "CommandHandler.cs"));
        var s = Made();
        var deaf = Regex.Matches(handler, "case \"([a-z_-]+)\"").Select(m => m.Groups[1].Value).Distinct()
            .Where(c => c != "divan" && !Echo.Answers(c) && Echo.Of(s, new(c, c == "build" ? "bakery" : c == "study" ? "schools" : c == "ready" ? "fire" : c == "aftermath" ? "granary" : c == "pain" ? "streets" : c == "standing" ? "rumour" : c == "shops" ? "weaver" : c == "outskirts" ? "harbour" : c == "coffers" ? "answer" : c == "lender" ? "loncalar" : c == "mastery" ? "offer:deep" : "", 1, c switch { "abroad" => "gift", "pledge" => "pay", "law" => "propose:leases", "rival" => "press", "great" => "begin:own", "danger" => "shut", "ground" => "whole", "dues" => "wink", "straits" => "plate", "lender" => "word", "ministry" => "own", "age" => "ease", "mastery" => "raise", "term" => "works", "aftermath" => "give", "pain" => "wide", "outskirts" => "city", "shops" => "lease", "standing" => "0", "coffers" => "poor:pay", _ => "" })).Length == 0);
        Assert.Empty(deaf);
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
    public void APreviewTellsWhatThenHappens(string city)
    {
        var s = Made(city);
        var before = s.Estates.Keys.ToDictionary(e => e, e => EstateSystem.Target(s, e));
        var told = Echo.Preview(s, [new("study", "schools", 1)])!;
        Assert.NotEmpty(told);
        Assert.Equal(0, s.Works.Schools);
        Assert.Null(Echo.Preview(s, [new("build", "smith", Choice: "city")]));
        Do(s, "study", "schools", value: 1);
        foreach (var r in told) Assert.Equal(r.Points, EstateSystem.Target(s, r.Estate) - before[r.Estate], 1);
        // Said twice, it is still one mark.
        var marks = s.Echo.Marks.Count;
        Do(s, "study", "schools", value: 1);
        Assert.Equal(marks, s.Echo.Marks.Count);
        Run(s, Echo.Weeks + 1);
        Assert.DoesNotContain(s.Echo.Marks, m => m.Key == "schools");
    }

    // ---- the council day ---------------------------------------------------------------

    [Theory]
    [InlineData("izmir_1600")]
    [InlineData("venice_1600")]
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
    public void MattersComeToTheGovernorByThemselves(string city)
    {
        var s = Made(city);
        var seen = new HashSet<string>();
        for (var i = 0; i < 150; i++)
        {
            Run(s, 1);
            if (Prompts.All(s).FirstOrDefault(p => p.Key.StartsWith("divan:")) is not { } p) continue;
            seen.Add(p.Key.Split(':')[1]);
            Assert.InRange(p.Options.Length, 2, Divan.MostAnswers + 1);
            Prompts.Take(s, p.Options.First(o => o.Blocker is null));
            Assert.Equal("", s.Divan.Matter);
        }
        Assert.True(seen.Count >= 4, string.Join(" ", seen));
    }

    [Fact]
    public void ASavedGameKeepsAllOfIt()
    {
        static string Play(bool reload)
        {
            var s = Made();
            Do(s, "study", "schools", value: 1);
            Do(s, "law", choice: "propose:leases");
            Do(s, "build", "bakery", "city");
            for (var i = 0; i < 4; i++) { Run(s, 23); if (reload) s = s.Copy(); }
            return System.Text.Json.JsonSerializer.Serialize(new { s.Treasury, s.Works, s.Echo, s.Divan }, Definitions.Json);
        }
        Assert.Equal(Play(false), Play(true));
    }
}
