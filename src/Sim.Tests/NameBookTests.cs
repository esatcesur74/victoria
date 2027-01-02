using Sim.Core;
using Sim.Data;
using Sim.Integration;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// The book of the governor's name: every change has a cause, and the causes add up.
public class NameBookTests
{
    private static SimState Started(string city = "izmir_1600")
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), 1);
        CommandHandler.Execute(s, new("construction_start"));
        return s;
    }

    private static void Week(SimState s)
    {
        s.Paused = false;
        if (s.PendingEvent is not null) CommandHandler.Execute(s, new("event_option", Value: 0));
        new TickRunner().Advance(s);
    }

    [Theory]
    [InlineData("izmir_1600"), InlineData("paris_1600"), InlineData("istanbul_1600")]
    public void EveryChangeIsWrittenDown(string city)
    {
        var s = Started(city);
        var first = s.Reputation;
        // An idle governor loses the name quickly, for many reasons.
        for (var i = 0; i < 150 && !s.GameOver; i++) Week(s);
        Assert.NotEqual(first, s.Reputation);
        Assert.Equal(s.Reputation - first, s.Names.Entries.Sum(e => e.Sum), 6);
        Assert.DoesNotContain(s.Names.Entries, e => e.Cause == "");
    }

    [Fact]
    public void ACommandAnswersForItselfAndTheInnermostCauseCounts()
    {
        var s = Started();
        s.Names.By("outer", () =>
        {
            s.Reputation -= 5;
            s.Names.By("inner", () => s.Reputation -= 2);
            s.Reputation += 1;
        });
        s.Reputation = 50; // Nobody was at work.
        Assert.Equal([new("outer", -4), new("inner", -2)], s.Names.Causes(s.Week, 52));
        // A refused or failed piece of work gives its name back.
        Assert.Throws<InvalidOperationException>(() => s.Names.By("broken", () => throw new InvalidOperationException()));
        s.Reputation = 40;
        Assert.DoesNotContain(s.Names.Entries, e => e.Cause == "broken");
    }

    [Fact]
    public void OldChangesAreForgottenAndTheBookSurvivesASavedGame()
    {
        var s = Started();
        s.Names.By("old", () => s.Reputation -= 3);
        s.Week += 70; // Quarters are counted whole, so a year may reach back a little further.
        s.Names.By("new", () => s.Reputation -= 1);
        Assert.Equal(["new"], s.Names.Causes(s.Week, 52).Select(c => c.Cause));
        Assert.Equal(["old", "new"], s.Names.Causes(s.Week, NameBook.Keep).Select(c => c.Cause));
        s.Week += NameBook.Keep + NameBook.Quarter;
        s.Names.By("newer", () => s.Reputation -= 1);
        Assert.Equal(["newer"], s.Names.Entries.Select(e => e.Cause));
        var path = Path.GetTempFileName();
        SaveGame.Write(s, path);
        var back = SaveGame.Read(s.Defs, path);
        File.Delete(path);
        Assert.Equal(s.Reputation, back.Reputation);
        Assert.Equal(s.Names.Entries.Select(e => (e.Week, e.Cause, e.Sum)), back.Names.Entries.Select(e => (e.Week, e.Cause, e.Sum)));
    }

    [Fact]
    public void TheWarningComesBeforeTheLineOfDismissal()
    {
        var s = Started();
        Assert.False(NameBook.AtRisk(s));
        s.Reputation = NameBook.Danger - 1;
        Assert.True(NameBook.AtRisk(s));
        Assert.True(NameBook.Danger > NameBook.Review && NameBook.Review > NameBook.Dismissed);
    }
}
