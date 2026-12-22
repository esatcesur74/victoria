using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class EnvoyTests
{
    private static SimState At1612()
    {
        var s = SimulationTests.City();
        s.Week = (1612 - s.StartYear) * 52;
        s.Treasury = 5000;
        Assert.True(s.Diplomacy.Envoys);
        return s;
    }

    private static void Step(SimState s, int weeks = 1)
    {
        for (var i = 0; i < weeks; i++) { s.Diplomacy.Step(s); s.Week++; }
    }

    // Amsterdam, short of cotton, sends its envoy.
    private static Treaty Sent(SimState s)
    {
        for (var i = 0; i < 26 && s.Diplomacy.Pending("amsterdam") is null; i++)
        {
            s.Amsterdam.EndWeek(s);
            s.Diplomacy.Step(s);
            s.Dutch.Step(s);
            s.Week++;
        }
        return s.Diplomacy.Pending("amsterdam")!;
    }

    [Fact]
    public void IzmirHearsAnOfferOnlyWhenTheEnvoyLandsAndTheWindowOpensThen()
    {
        var s = At1612();
        var treaty = Sent(s);
        Assert.Equal("travelling", treaty.State);
        Assert.Null(s.Diplomacy.Offer("amsterdam"));
        Assert.Equal(treaty.Offered + Diplomacy.TravelWeeks("amsterdam"), treaty.Arrives);
        Assert.DoesNotContain(s.Notifications, n => n.Contains("iskele ayrıcalığı teklifi"));
        Step(s, treaty.Arrives - s.Week);
        Assert.Same(treaty, s.Diplomacy.Offer("amsterdam"));
        Assert.Equal(treaty.Arrives + Diplomacy.ResponseWeeks, treaty.Deadline);
        Assert.Contains(s.Notifications, n => n.Contains("iskele ayrıcalığı teklifi"));
    }

    [Fact]
    public void AnAnswerSentOnTheLastDayLandsAfterTheDeadlineAndAppliesOnce()
    {
        var s = At1612();
        var treaty = Sent(s);
        Step(s, treaty.Deadline - 1 - s.Week);
        CommandHandler.Execute(s, new("diplomacy", "amsterdam", Choice: "accept"));
        Assert.Equal("accepting", treaty.State);
        Assert.Null(s.Diplomacy.Active("amsterdam", s.Week));
        Assert.True(s.Week >= s.Charter.UntilWeek);
        Step(s, Diplomacy.TravelWeeks("amsterdam") + 3);
        Assert.Equal("active", treaty.State);
        Assert.Equal(treaty.Deadline - 1 + Diplomacy.TravelWeeks("amsterdam"), treaty.Start);
        Assert.Equal(treaty.Start + Diplomacy.Term, s.Charter.UntilWeek);
        Assert.Single(s.Notifications, n => n.Contains("karşı tarafa ulaştı"));
    }

    [Fact]
    public void TheVenetianAnswerDependsOnVeniceWhenTheEnvoyArrives()
    {
        var s = At1612();
        s.Diplomacy.Influence["venice"] = 25;
        s.Venice.ShortWeeks = 14;
        var treaty = s.Diplomacy.Pitch(s, "venice", "grain_license");
        Assert.Equal("pitched", treaty.State);
        s.Venice.ShortWeeks = 0; // the grain arrived meanwhile
        Step(s, Diplomacy.TravelWeeks("venice"));
        Assert.Equal("answering", treaty.State);
        Assert.False(treaty.Answer);
        Step(s, Diplomacy.TravelWeeks("venice"));
        Assert.Equal("rejected", treaty.State);
        Assert.Equal(treaty.Arrives + Diplomacy.LapseCooldown, s.Diplomacy.CooldownUntil["venice"]);
    }

    [Fact]
    public void TheCretanWarLosesNewsInFlightOnce()
    {
        var s = At1612();
        var treaty = s.Diplomacy.Pitch(s, "venice", "grain_license");
        s.Week = (1645 - s.StartYear) * 52;
        Step(s, 10);
        Assert.Equal("lost", treaty.State);
        Assert.Null(s.Diplomacy.Active("venice", s.Week));
        Assert.Single(s.Notifications, n => n.Contains("haber ulaşmadı"));
        Assert.False(s.Diplomacy.Licensed(s, "venice", "wheat"));
    }

    [Fact]
    public void AnEnvoyInFlightSurvivesASaveAndLandsOnce()
    {
        var a = At1612();
        var treaty = a.Diplomacy.Pitch(a, "venice", "grain_license");
        Step(a, 2);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            Assert.Equal("pitched", b.Diplomacy.Treaties.Single().State);
            Step(a, 12); Step(b, 12);
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
            Assert.Single(b.Diplomacy.Treaties, t => t.State == "active");
            Assert.Equal(treaty.Offered + 2 * Diplomacy.TravelWeeks("venice"), b.Diplomacy.Treaties.Single().Start);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void OlderSavesKeepInstantNews()
    {
        var s = At1612();
        s.Diplomacy.Envoys = false;
        Assert.Equal("active", s.Diplomacy.Pitch(s, "venice", "grain_license").State);
        Assert.Equal(0, s.Diplomacy.Travel("amsterdam"));
    }
}
