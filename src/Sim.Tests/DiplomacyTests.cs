using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class DiplomacyTests
{
    // Twenty-six weeks without Izmir cotton: Amsterdam turns to a premium and offers a privilege.
    private static SimState Offered()
    {
        var s = SimulationTests.City();
        s.Week = (1612 - s.StartYear) * 52;
        s.Treasury = 5000;
        s.Diplomacy.Envoys = false; // instant news; envoy travel is covered in EnvoyTests
        for (var i = 0; i < 26 && s.Diplomacy.Offer("amsterdam") is null; i++) Week(s, 0);
        Assert.NotNull(s.Diplomacy.Offer("amsterdam"));
        return s;
    }

    private static void Week(SimState s, double delivered)
    {
        if (delivered > 0) s.Amsterdam.Receive(delivered);
        s.Amsterdam.EndWeek(s);
        s.Diplomacy.Step(s);
        s.Dutch.Step(s);
        s.Week++;
    }

    [Fact]
    public void AcceptedPrivilegeRaisesTheBidAndUsesThePortCharterOnce()
    {
        var s = Offered();
        var factor = s.Amsterdam.PolicyFactor;
        CommandHandler.Execute(s, new("diplomacy", "amsterdam", Choice: "accept"));
        var treaty = s.Diplomacy.Active("amsterdam", s.Week)!;
        Assert.Equal(s.Week + Diplomacy.Term, s.Charter.UntilWeek);
        Assert.Equal("dutch", s.Charter.Active(s.Week));
        Assert.Equal(5000, s.Treasury);
        Assert.NotNull(s.Charter.Blocker(s, "guild"));
        Week(s, 8);
        Assert.Equal(factor * Diplomacy.DutchPremium, s.Amsterdam.PolicyFactor, 9);
        Assert.Equal(8, treaty.Delivered);
        Assert.True(treaty.PremiumValue > 0);
        // Local reaction comes from the charter opinion only, not a second bonus.
        Assert.Equal(6, s.Charter.Opinion(s.Week, "tuccarlar"));
        Assert.Equal(-6, s.Charter.Opinion(s.Week, "loncalar"));
        Assert.True(s.Dutch.Privileged);
    }

    [Fact]
    public void ExistingCharterBlocksTheSameEffectTwice()
    {
        var s = Offered();
        CommandHandler.Execute(s, new("port_charter", "guild"));
        Assert.Contains("iki kez", s.Diplomacy.AcceptBlocker(s, "amsterdam"));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("diplomacy", "amsterdam", Choice: "accept")));
        CommandHandler.Execute(s, new("diplomacy", "amsterdam", Choice: "reject"));
        Assert.Equal("rejected", s.Diplomacy.Treaties[^1].State);
        Assert.False(s.Diplomacy.CanOffer(s, "amsterdam"));
        s.Week += Diplomacy.RejectCooldown;
        Assert.True(s.Diplomacy.CanOffer(s, "amsterdam"));
    }

    [Fact]
    public void UnansweredOfferLapsesOnce()
    {
        var s = Offered();
        for (var i = 0; i < Diplomacy.ResponseWeeks; i++) Week(s, 0);
        Assert.Equal("lapsed", s.Diplomacy.Treaties.Single().State);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("diplomacy", "amsterdam", Choice: "accept")));
    }

    [Fact]
    public void PrivilegeEndsOnTimeAndFreesTheCharter()
    {
        var s = Offered();
        CommandHandler.Execute(s, new("diplomacy", "amsterdam", Choice: "accept"));
        var until = s.Charter.UntilWeek;
        while (s.Week < until) Week(s, 8);
        var treaty = s.Diplomacy.Treaties.Single();
        Assert.Equal("ended", treaty.State);
        Assert.Equal(8 * Diplomacy.Term, treaty.Delivered);
        Assert.Equal(1, s.Diplomacy.BidFactor(s));
        Assert.Equal("open", s.Charter.Active(s.Week));
        Assert.Null(s.Charter.Blocker(s, "guild"));
    }

    [Fact]
    public void PendingOfferSurvivesSave()
    {
        var a = Offered();
        var path = Path.Combine(Path.GetTempPath(), "treaty-" + Guid.NewGuid() + ".json");
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            foreach (var s in new[] { a, b })
            {
                CommandHandler.Execute(s, new("diplomacy", "amsterdam", Choice: "accept"));
                for (var i = 0; i < 10; i++) Week(s, 4);
            }
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
        }
        finally { File.Delete(path); }
    }
}
