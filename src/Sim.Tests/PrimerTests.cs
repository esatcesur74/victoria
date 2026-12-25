using System.Text.RegularExpressions;
using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Integration;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

public class PrimerTests
{
    private static SimState Made(string city = "izmir_1600")
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), 1);
        CommandHandler.Execute(s, new("governor", "background", Choice: Governor.Backgrounds[0].Id));
        CommandHandler.Execute(s, new("governor", "name", Choice: "Ahmed"));
        CommandHandler.Execute(s, new("governor", "confirm"));
        CommandHandler.Execute(s, new("construction_start"));
        return s;
    }

    private static string Root()
    {
        var at = new DirectoryInfo(AppContext.BaseDirectory);
        while (!Directory.Exists(Path.Combine(at.FullName, "game", "Scripts"))) at = at.Parent!;
        return at.FullName;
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
    public void NoLessonIsOpenOnTheFirstDayAndAllAreAfterTwoYears(string city)
    {
        var s = Made(city);
        s.Treasury = 40_000;
        Assert.All(Primer.Lessons, l => Assert.False(Primer.Open(s, l.Page), l.Page));
        foreach (var page in new[] { "build", "market", "budget", "detail" }) Assert.True(Primer.Open(s, page));
        s.Week = s.Works.Began + 104;
        Assert.All(Primer.Lessons, l => Assert.True(Primer.Open(s, l.Page), l.Page));
    }

    [Fact]
    public void AGameWithoutTheConstructionStartHidesNothing()
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), "izmir_1600"), 1);
        Assert.All(Primer.Lessons, l => Assert.True(Primer.Open(s, l.Page)));
    }

    [Fact]
    public void ATaskOpensThePageItIsDoneOn()
    {
        var s = Made();
        foreach (var task in CityWorks.Tasks)
        {
            Assert.Equal(task.Id, s.Works.CurrentTask!.Id);
            Assert.True(Primer.Open(s, task.Page), $"{task.Id} is done on {task.Page}, which is closed");
            s.Works.TasksDone.Add(task.Id);
        }
    }

    [Fact]
    public void ADangerInSightOpensItsPage()
    {
        var s = Made();
        s.Dangers.Coming = "fire";
        Assert.True(Primer.Open(s, "council/danger"));
        Assert.False(Primer.Open(s, "council/great"));
    }

    [Fact]
    public void TheRestBetweenMattersGrowsShorter()
    {
        var s = Made();
        var first = Primer.RestBetween(s);
        s.Week = 60;
        var second = Primer.RestBetween(s);
        s.Week = 160;
        Assert.True(first > second && second > Primer.RestBetween(s));
    }

    [Fact]
    public void TheReckoningTellsWhatMoved()
    {
        var s = Made();
        var before = Reckoning.Before(s);
        Assert.Empty(before.After(s));
        s.Treasury -= 1_000;
        s.Reputation += 3;
        s.Diplomacy.Adjust("venice", 5);
        var lines = before.After(s);
        Assert.Equal(-1_000, lines.Single(l => l.Kind == "treasury").Change);
        Assert.Equal(3, lines.Single(l => l.Kind == "reputation").Change, 6);
        Assert.Equal("venice", lines.Single(l => l.Kind == "country").Id);
        Assert.Equal(3, lines.Length);
    }

    [Fact]
    public void EveryKindOfCardIsWrittenInEnglish()
    {
        // The older political systems name their cards in Turkish; each of them needs its words in the game's own files.
        var root = Root();
        var prompts = File.ReadAllText(Path.Combine(root, "src", "Sim", "Politics", "Prompts.cs"));
        var words = File.ReadAllText(Path.Combine(root, "game", "Scripts", "UI", "PromptWords.cs")) + File.ReadAllText(Path.Combine(root, "game", "Scripts", "Main.Prompts.cs"));
        var turkish = Regex.Matches(prompts, """new\(\$?"([a-z_-]+):[^"]*", \$?"([^"]*)", \$?"([^"]*)""").Where(m => Regex.IsMatch(m.Groups[2].Value + m.Groups[3].Value, "[çğıöşüİ]")).Select(m => m.Groups[1].Value).Distinct().ToArray();
        Assert.Contains("asylum", turkish);
        Assert.All(turkish.Where(k => k != "family"), k => Assert.Contains($"case \"{k}\"", words));
    }
}
