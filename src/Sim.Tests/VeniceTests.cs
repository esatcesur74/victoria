using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class VeniceTests
{
    private static SimState At1612()
    {
        var s = SimulationTests.City();
        s.Week = (1612 - s.StartYear) * 52;
        s.Diplomacy.Envoys = false; // instant news; envoy travel is covered in EnvoyTests
        return s;
    }

    private static TradeRoute Route(SimState s, string id) => s.Routes.First(r => r.Id == id);

    private static void Week(SimState s, double grain)
    {
        Route(s, "venice").SettledVolumes["wheat"] = grain;
        s.Diplomacy.Step(s);
        s.Venice.Step(s);
        s.Week++;
    }

    [Fact]
    public void TheSameOfferIsAcceptedInVeniceAndRefusedInAmsterdam()
    {
        var s = At1612();
        Assert.True(s.Venice.Weigh("grain_license", 50) > 0);
        Assert.True(s.Dutch.Weigh("grain_license", 100) < 0);
        CommandHandler.Execute(s, new("diplomacy", "amsterdam", Choice: "offer:grain_license"));
        Assert.Null(s.Diplomacy.Active("amsterdam", s.Week));
        Assert.Equal(s.Week + Diplomacy.LapseCooldown, s.Diplomacy.CooldownUntil["amsterdam"]);
        CommandHandler.Execute(s, new("diplomacy", "venice", Choice: "offer:grain_license"));
        Assert.Equal("grain_license", s.Diplomacy.Active("venice", s.Week)!.Kind);
    }

    [Fact]
    public void VeniceAnswersByItsOwnState()
    {
        var s = At1612();
        s.Diplomacy.Influence["venice"] = 25;
        Assert.Equal("rejected", s.Diplomacy.Pitch(s, "venice", "grain_license").State);
        var hungry = At1612();
        hungry.Diplomacy.Influence["venice"] = 25;
        hungry.Venice.ShortWeeks = 14;
        Assert.Equal("active", hungry.Diplomacy.Pitch(hungry, "venice", "grain_license").State);
    }

    [Fact]
    public void LicenceLiftsTheGrainBanOnlyOnTheVeniceRouteAndKeepsTheFrankCustoms()
    {
        var s = At1612();
        var customs = TradeSystem.CustomsRate(s, Route(s, "venice"));
        Assert.Equal(.03, customs, 9);
        s.Enforcement["memnu_meta"] = "strict"; // as the regional bot plays; under lax rules contraband outruns the quota
        var plain = s.Copy();
        s.Diplomacy.Pitch(s, "venice", "grain_license");
        Assert.True(s.Diplomacy.Licensed(s, "venice", "wheat"));
        Assert.False(s.Diplomacy.Licensed(s, "marseille", "wheat"));
        Assert.False(s.Diplomacy.Licensed(s, "venice", "cotton"));
        Assert.Equal(customs, TradeSystem.CustomsRate(s, Route(s, "venice")), 9);
        Assert.Equal(plain.Charter.UntilWeek, s.Charter.UntilWeek);

        var runner = new TickRunner();
        double licensed = 0, smuggled = 0;
        for (var i = 0; i < 8; i++)
        {
            s.Paused = plain.Paused = false;
            s.PendingEvent = plain.PendingEvent = null;
            runner.Advance(s); runner.Advance(plain);
            licensed += Route(s, "venice").SettledVolumes.GetValueOrDefault("wheat");
            smuggled += Route(plain, "venice").SettledVolumes.GetValueOrDefault("wheat");
        }
        Assert.True(licensed > smuggled);
        Assert.True(s.Diplomacy.Active("venice", s.Week)!.PremiumValue > 0);
        Assert.Equal(customs, TradeSystem.CustomsRate(s, Route(s, "venice")), 9);
    }

    [Fact]
    public void ShortSenateAsksForALicenceAndAShortQuarterIsABreach()
    {
        var s = At1612();
        for (var i = 0; i < 26 && s.Diplomacy.Offer("venice") is null; i++) Week(s, 0);
        Assert.Equal("grain_license", s.Diplomacy.Offer("venice")!.Kind);
        CommandHandler.Execute(s, new("diplomacy", "venice", Choice: "accept"));
        var treasury = s.Treasury;
        for (var i = 0; i < Diplomacy.Quarter; i++) Week(s, 1);
        var treaty = s.Diplomacy.Active("venice", s.Week)!;
        Assert.Equal(1, treaty.Breaches);
        Assert.Equal(42, s.Diplomacy.InfluenceWith("venice"));
        Assert.Equal(treasury + Diplomacy.Quarter * Diplomacy.LicenseFee, s.Treasury);
    }

    [Fact]
    public void LicenceUnsettlesIzmirEstates()
    {
        var s = At1612();
        s.Diplomacy.Pitch(s, "venice", "grain_license");
        Assert.Equal(-4, s.Diplomacy.Opinion(s.Week, "ulema"));
        Assert.Equal(4, s.Diplomacy.Opinion(s.Week, "frenk_konsolosluklari"));
        Assert.Equal(0, s.Diplomacy.Opinion(s.Week + Diplomacy.Term, "ulema"));
    }

    [Fact]
    public void TheCretanWarSuspendsTheLicenceWithoutABreach()
    {
        var s = At1612();
        s.Diplomacy.Pitch(s, "venice", "grain_license");
        s.Week = (1645 - s.StartYear) * 52;
        var treaty = s.Diplomacy.Treaties.Single();
        treaty.Until = s.Week + 10;
        s.Diplomacy.Step(s);
        Assert.Equal("ended", treaty.State);
        Assert.Equal(0, treaty.Breaches);
        Assert.False(s.Diplomacy.CanOffer(s, "venice"));
        Assert.NotNull(s.Diplomacy.PitchBlocker(s, "venice", "grain_license"));
    }

    [Fact]
    public void OldSavesWithoutASenateMakeNoRequestsAndRoundTrip()
    {
        var s = At1612();
        s.Venice = new();
        for (var i = 0; i < 26; i++) Week(s, 0);
        Assert.Null(s.Diplomacy.Offer("venice"));

        var a = At1612();
        a.Diplomacy.Pitch(a, "venice", "grain_license");
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
        }
        finally { File.Delete(path); }
    }
}
