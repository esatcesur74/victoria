using System.Text.Json;
using System.Text.Json.Nodes;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// INT-03, 04, 05, 11, 12: the joined branches keep their contracts.
public class IntegrationValidationTests
{
    private static string Json(object o) => JsonSerializer.Serialize(o, Definitions.Json);

    private static SimState Run(SimState s, int weeks, Action<SimState>? each = null)
    {
        var runner = new TickRunner();
        for (var i = 0; i < weeks && !s.GameOver; i++)
        {
            if (s.PendingEvent != null) Sim.Events.EventEngine.Resolve(s, 0);
            each?.Invoke(s);
            s.Paused = false;
            runner.Advance(s);
        }
        return s;
    }

    // INT-03: a change of government changes rights and the treasury, never the city's own resources.
    [Fact]
    public void AChangeOfGovernmentKeepsLocalResources()
    {
        var s = Run(SimulationTests.City(), 60);
        var (id, city) = s.Cities.First(c => c.Value.Estates != null);
        city.Treasury = 5_000;
        var before = JsonNode.Parse(Json(city))!.AsObject();
        CommandHandler.Execute(s, new("city_governance", id, Choice: GovernanceForm.Muhafiz.Id));
        var after = JsonNode.Parse(Json(city))!.AsObject();
        Assert.Equal(before["treasury"]!.GetValue<long>() - GovernanceForm.ChangeCost, after["treasury"]!.GetValue<long>());
        Assert.Equal(GovernanceForm.Muhafiz.Id, city.Estates!.Governance);
        foreach (var key in new[] { "treasury", "estates" }) { before.Remove(key); after.Remove(key); }
        Assert.Equal(before.ToJsonString(), after.ToJsonString());
        // Rights follow the new form at once and survive a reload.
        Assert.NotNull(GovernanceForm.ChangeBlocker(s, city, GovernanceForm.Eyalet.Id));
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            Assert.Equal(GovernanceForm.Muhafiz.Id, SaveGame.Read(s.Defs, path).Cities[id].Estates!.Governance);
        }
        finally { File.Delete(path); File.Delete(path + ".bak"); }
    }

    // INT-04: pausing every week, or saving and reloading in the middle, keeps the order of
    // events, deadlines and commands; a decision is applied once.
    [Fact]
    public void PausesAndReloadsKeepTheOrder()
    {
        void Orders(SimState s)
        {
            if (s.Week == 30) CommandHandler.Execute(s, new("price_cap", "bread", 3));
            foreach (var p in Prompts.All(s))
                if (p.Options.FirstOrDefault(o => o.Blocker == null) is { } open) Prompts.Take(s, open);
        }
        var plain = Run(SimulationTests.City(), 260, Orders);

        var paused = SimulationTests.City();
        var runner = new TickRunner();
        for (var i = 0; i < 260 && !paused.GameOver; i++)
        {
            if (paused.PendingEvent != null) Sim.Events.EventEngine.Resolve(paused, 0);
            Orders(paused);
            paused.Paused = true;
            Assert.False(runner.Advance(paused));   // a paused week never moves
            paused.Paused = false;
            runner.Advance(paused);
            if (i == 130)
            {
                var path = Path.GetTempFileName();
                SaveGame.Write(paused, path);
                paused = SaveGame.Read(paused.Defs, path);
                File.Delete(path); File.Delete(path + ".bak");
            }
        }
        Assert.Equal(Json(plain), Json(paused));

        var s = Run(SimulationTests.City(), 1);
        CommandHandler.Execute(s, new("pause", Value: 1));
        s.PendingEvent = "bad_harvest";
        CommandHandler.Execute(s, new("event_option", Value: 0));
        Assert.Null(s.PendingEvent);
        Assert.ThrowsAny<Exception>(() => CommandHandler.Execute(s, new("event_option", Value: 0)));
    }

    // INT-05: a broken reference in a city file is refused with a message that names it.
    [Theory]
    [InlineData("\"start_year\": 1600", "\"start_year\": 1800", "start year")]
    [InlineData("\"jurisdiction\": \"venetian\"", "\"jurisdiction\": \"atlantis\"", "unknown jurisdiction atlantis")]
    [InlineData("\"guild\": \"arsenale\"", "\"guild\": \"nobody\"", "guild estate nobody")]
    [InlineData("\"import_goods\": [", "\"import_goods\": [\"unobtainium\", ", "unknown good unobtainium")]
    public void ABrokenCityFileIsRefusedClearly(string from, string to, string message)
    {
        var src = Path.Combine(AppContext.BaseDirectory, "data");
        var dst = Path.Combine(Path.GetTempPath(), "int05-" + Guid.NewGuid().ToString("N"));
        foreach (var file in Directory.GetFiles(src, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(dst, Path.GetRelativePath(src, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
        var json = Path.Combine(dst, "cities", "venice_1600", "city.json");
        var text = File.ReadAllText(json);
        Assert.Contains(from, text);
        var at = text.IndexOf(from, StringComparison.Ordinal);
        File.WriteAllText(json, text[..at] + to + text[(at + from.Length)..]);
        var e = Assert.Throws<InvalidDataException>(() => Definitions.Load(dst, "venice_1600"));
        Assert.Contains(message, e.Message);
        Directory.Delete(dst, true);
    }

    [Fact]
    public void EveryShippedStartPassesValidation()
    {
        var root = Path.Combine(AppContext.BaseDirectory, "data");
        foreach (var city in Directory.GetDirectories(Path.Combine(root, "cities")).Select(Path.GetFileName))
            Definitions.Load(root, city!);
    }

    // INT-11: a goal pays its reward once, however long the city stays above the target.
    [Fact]
    public void AGoalPaysOnce()
    {
        var s = SimulationTests.City();
        var goal = s.Defs.Goals.Values.First(g => g.Type == "population");
        CommandHandler.Execute(s, new("goal", goal.Id, 1));
        s.Pops[0].Size += (int)goal.Target;
        var score = s.GoalScore;
        Run(s, 20);
        Assert.Contains(goal.Id, s.CompletedGoals);
        Assert.Equal(score + goal.ScoreReward, s.GoalScore);
        Run(s, 60);
        Assert.Equal(score + goal.ScoreReward, s.GoalScore);
    }

    // INT-12: the end of a term never forgives debts or timed agreements; free play carries them on.
    [Fact]
    public void ATermEndKeepsDebtsAndAgreements()
    {
        var s = Run(SimulationTests.City(), 10);
        s.CreditHistory.Trust["vakif"] = 75;
        CommandHandler.Execute(s, new("term_credit", "vakif", 52, "limited"));
        CommandHandler.Execute(s, new("borrow", Value: 5000));
        var credit = Json(s.Credit!);
        var debt = s.TotalDebt;
        s.Week = (s.EndYear - s.StartYear) * 52;
        GovernanceSystem.FinishPeriod(s);
        Assert.True(s.GameOver);
        Assert.Equal(credit, Json(s.Credit!));
        Assert.Equal(debt, s.TotalDebt);
        CommandHandler.Execute(s, new("free_play"));
        Assert.False(s.GameOver);
        Run(s, 60);
        Assert.Null(s.Credit);   // the agreement ran its course in free play
    }
}
