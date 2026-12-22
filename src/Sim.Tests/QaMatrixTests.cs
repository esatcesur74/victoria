using System.Text.Json;
using System.Text.Json.Nodes;
using Sim.Core;
using Sim.Data;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// QA-11: the five starts opened one after another in the same process carry nothing over.
// QA-08: the governor save matrix (old İzmir save, new governor, before death, after the heir).
public class QaMatrixTests
{
    private static readonly string[] Starts = ["izmir_1600", "venice_1600", "amsterdam_1600", "isfahan_1600", "surat_1600"];

    private static SimState Start(string city) => SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), 7);

    private static SimState Play(SimState s, int weeks)
    {
        var runner = new TickRunner();
        for (var i = 0; i < weeks && !s.GameOver; i++) { s.Paused = false; s.PendingEvent = null; runner.Advance(s); }
        return s;
    }

    private static string Snapshot(SimState s) => JsonSerializer.Serialize(s, Definitions.Json);

    private static void Govern(SimState s)
    {
        CommandHandler.Execute(s, new("governor", "name", Choice: "Hasan"));
        CommandHandler.Execute(s, new("governor", "background", Choice: "medrese"));
        CommandHandler.Execute(s, new("governor", "confirm"));
    }

    [Fact]
    public void FiveStartsInARowCarryNothingOver()
    {
        // Each start alone, before anything else has run.
        var alone = Starts.ToDictionary(c => c, c => { var s = Start(c); Govern(s); return Snapshot(Play(s, 26)); });
        // Then a long, busy İzmir game with debt, goals and decisions, and every start again after it.
        var busy = Start("izmir_1600");
        Govern(busy);
        CommandHandler.Execute(busy, new("borrow", Value: 500));
        Play(busy, 156);
        Assert.True(busy.Week >= 150 || busy.GameOver);
        foreach (var city in Starts)
        {
            var s = Start(city);
            Assert.Empty(s.Notifications);
            Assert.Null(s.PendingEvent);
            Govern(s);
            Assert.Equal(alone[city], Snapshot(Play(s, 26)));
        }
    }

    [Fact]
    public void GovernorSaveMatrixKeepsAgeAuthorityAndDecisions()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"qa08-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        var defs = Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"));
        SimState RoundTrip(SimState s, string name)
        {
            var path = Path.Combine(dir, name + ".json");
            SaveGame.Write(s, path);
            return SaveGame.Read(defs, path);
        }
        void Same(SimState a, SimState b)
        {
            Assert.Equal(a.Governor.Age, b.Governor.Age);
            Assert.Equal(a.Governor.Locked, b.Governor.Locked);
            Assert.Equal(a.Governor.Generation, b.Governor.Generation);
            Assert.Equal(a.Governor.Succession, b.Governor.Succession);
            Assert.Equal(a.Governor.Picks, b.Governor.Picks);
            Assert.Equal(a.Reputation, b.Reputation);
            Assert.Equal(Prompts(a), Prompts(b));
            Assert.Equal(Snapshot(a), Snapshot(b));
        }
        static string[] Prompts(SimState s) => [.. Politics.Prompts.All(s).Select(p => p.Key + ":" + string.Join(",", p.Options.Select(o => o.Blocker ?? "ok")))];

        // 1) An old İzmir save written before the governor existed opens with the governor off.
        var old = Play(SimState.Create(defs, 11), 10);
        var path = Path.Combine(dir, "old.json");
        SaveGame.Write(old, path);
        var json = JsonNode.Parse(File.ReadAllText(path))!;
        json["state"]!.AsObject().Remove("governor");
        File.WriteAllText(path, json.ToJsonString());
        var reopened = SaveGame.Read(defs, path);
        Assert.False(reopened.Governor.Locked);
        Assert.Equal(old.Week, reopened.Week);
        Play(reopened, 4);

        // 2) A new governor, saved in office.
        var s = SimState.Create(defs, 11);
        Govern(s);
        Play(s, 60);
        Same(s, RoundTrip(s, "governor"));

        // 3) Before death and 4) after the heir: the same governor dies, an appointee follows.
        var before = RoundTrip(s, "before");
        Same(s, before);
        before.Governor.Die(before, "test");
        var dead = RoundTrip(before, "dead");
        Same(before, dead);
        Assert.Contains(Politics.Prompts.All(dead), p => p.Key == "governor:heir");
        CommandHandler.Execute(dead, new("governor", "heir", Choice: "atama"));
        var heir = RoundTrip(dead, "heir");
        Same(dead, heir);
        Play(heir, 8);
        Assert.True(heir.Governor.Locked);                 // the appointee takes office in the next weeks
        Assert.Equal(1, heir.Governor.Generation);
        Same(heir, RoundTrip(heir, "heir-in-office"));
        Directory.Delete(dir, true);
    }
}
