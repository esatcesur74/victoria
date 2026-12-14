using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// POL-33: an envoy keeps the papers and sailing time it left with.
public class EnvoyCredentialTests
{
    private const int Stance = 5;

    private static SimState Hungry()
    {
        var s = SimulationTests.City();
        s.Week = (1612 - s.StartYear) * 52;
        s.Treasury = 5000;
        s.Venice.ShortWeeks = 14;
        // The lowest standing at which the tercüman's +5 turns a refusal into a yes.
        var edge = Enumerable.Range(0, 95).First(i => s.Venice.Weigh("grain_license", i) <= 0 && s.Venice.Weigh("grain_license", i + Stance) > 0);
        s.Diplomacy.Influence["venice"] = edge;
        return s;
    }

    private static void Step(SimState s, int weeks)
    {
        for (var i = 0; i < weeks; i++) { s.Diplomacy.Step(s); s.Week++; }
    }

    [Fact]
    public void HiringAfterTheEnvoyLeftChangesNothingInFlight()
    {
        var s = Hungry();
        var t = s.Diplomacy.Pitch(s, "venice", "grain_license");
        var arrives = t.Arrives;
        s.Agents.Hire(s, "tercuman");
        Assert.Equal(arrives, t.Arrives);
        Step(s, 2 * Diplomacy.TravelWeeks("venice"));
        Assert.Equal("rejected", t.State);
        Assert.Equal(t.Offered + 2 * Diplomacy.TravelWeeks("venice"), t.Arrives);
    }

    [Fact]
    public void DismissingAfterTheEnvoyLeftKeepsItsAuthority()
    {
        var s = Hungry();
        s.Agents.Hire(s, "tercuman");
        var t = s.Diplomacy.Pitch(s, "venice", "grain_license");
        Assert.Equal(Stance, t.Credentials);
        s.Agents.Dismiss(s, "tercuman");
        var leg = Diplomacy.TravelWeeks("venice") - Diplomacy.InterpreterWeeks;
        Step(s, 2 * leg);
        Assert.Equal("active", t.State);
        Assert.Equal(t.Offered + 2 * leg, t.Start);
    }

    [Fact]
    public void OnlyNewAssignmentsSailFaster()
    {
        var plain = Hungry();
        var slow = plain.Diplomacy.Pitch(plain, "venice", "grain_license");
        var helped = Hungry();
        helped.Agents.Hire(helped, "tercuman");
        var fast = helped.Diplomacy.Pitch(helped, "venice", "grain_license");
        Assert.Equal(Diplomacy.TravelWeeks("venice"), slow.Arrives - slow.Offered);
        Assert.Equal(Diplomacy.TravelWeeks("venice") - Diplomacy.InterpreterWeeks, fast.Arrives - fast.Offered);
    }

    [Fact]
    public void AnOfferWindowDoesNotMoveAndExpiresOnTime()
    {
        var s = Hungry();
        s.Diplomacy.Influence["venice"] = 80;
        s.Diplomacy.Propose(s, "venice", "venice_berth", "test");
        var offer = s.Diplomacy.Pending("venice")!;
        var deadline = offer.Deadline;
        Step(s, offer.Arrives - s.Week);
        s.Agents.Hire(s, "tercuman");
        Assert.Equal(deadline, offer.Deadline);
        Step(s, deadline - s.Week);
        Assert.NotEqual("offered", offer.State);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("diplomacy", "venice", Choice: "accept")));
    }

    [Fact]
    public void PapersSurviveASave()
    {
        var a = Hungry();
        a.Agents.Hire(a, "tercuman");
        a.Diplomacy.Pitch(a, "venice", "grain_license");
        a.Agents.Dismiss(a, "tercuman");
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            Step(a, 10); Step(b, 10);
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
            Assert.Equal("active", b.Diplomacy.Treaties.Single().State);
        }
        finally { File.Delete(path); }
    }
}
