using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// POL-51: across background, faith, trait and flaw combinations a refused governor command
// leaves the whole state unchanged and always says why.
public class GovernorAuthorityTests
{
    private static readonly string[] Actions = ["background", "faith", "add", "remove", "name", "heir", "confirm", "bogus"];
    private static IEnumerable<string> Ids() =>
        Governor.Catalogue.Select(t => t.Id).Concat(Religion.Choices.Select(c => c.Id)).Concat(Religion.Faiths.Select(f => f.Id))
            .Concat(["ogul", "atama", "", "x", new string('a', Governor.MaxNameLength + 1)]).Distinct();

    private static string Snap(SimState s) => JsonSerializer.Serialize(s, Definitions.Json);

    private static void Sweep(SimState s)
    {
        foreach (var action in Actions)
            foreach (var id in Ids())
            {
                var reason = s.Governor.Blocker(s, action, id);
                if (reason == null) continue;
                Assert.False(string.IsNullOrWhiteSpace(reason));
                var before = Snap(s);
                var ex = Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("governor", action, Choice: id)));
                Assert.Equal(reason, ex.Message);
                Assert.Equal(before, Snap(s));
            }
    }

    [Fact]
    public void RefusalsChangeNothingAtEveryStageOfCreation()
    {
        var r = new SimRandom(11);
        for (var round = 0; round < 3; round++)
        {
            var s = SimulationTests.City();
            Sweep(s);
            // A random valid path: background, faith, then traits and at most one flaw.
            var steps = new List<(string, string)> { ("background", Governor.Backgrounds[(int)(r.NextDouble() * 5)].Id),
                ("faith", Religion.Choices[(int)(r.NextDouble() * Religion.Choices.Length)].Id) };
            foreach (var t in Governor.Traits.Concat(Governor.Flaws).OrderBy(_ => r.NextDouble()).Take(4)) steps.Add(("add", t.Id));
            foreach (var (action, id) in steps)
            {
                if (s.Governor.Blocker(s, action, id) == null) CommandHandler.Execute(s, new("governor", action, Choice: id));
                Sweep(s);
            }
            Assert.True(s.Governor.PointsLeft >= 0);
            Assert.True(s.Governor.Picks.Count(p => Governor.Get(p).Kind == "flaw") <= Governor.MaxFlaws);
            CommandHandler.Execute(s, new("governor", "confirm", Choice: ""));
            Sweep(s);
        }
    }

    [Fact]
    public void ZimmiFaithsAndHeirsOutsideSuccessionAreRefusedWithTheRule()
    {
        var s = SimulationTests.City();
        Assert.Contains("Zimmî", s.Governor.Blocker(s, "faith", "ortodoks"));
        Assert.Contains("Müstemin", s.Governor.Blocker(s, "faith", "katolik"));
        Assert.Equal("Halef yalnız vali öldüğünde seçilir.", s.Governor.Blocker(s, "heir", "ogul"));
        Assert.Equal("Geçersiz işlem.", s.Governor.Blocker(s, "bogus"));
    }
}
