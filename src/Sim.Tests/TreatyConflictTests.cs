using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

public class TreatyConflictTests
{
    private static SimState VeniceHoldsTheQuay()
    {
        var s = SimulationTests.City();
        s.Week = (1612 - s.StartYear) * 52;
        s.Treasury = 5000;
        s.Diplomacy.Envoys = false;
        Assert.Equal("active", s.Diplomacy.Pitch(s, "venice", "venice_berth").State);
        s.Diplomacy.Propose(s, "amsterdam", "dutch_berth", "test");
        return s;
    }

    private static void Step(SimState s, int weeks)
    {
        for (var i = 0; i < weeks; i++) { s.Diplomacy.Step(s); s.Week++; }
    }

    [Fact]
    public void GrantingTheQuayTwiceShowsTheObligationAndTheBreachCost()
    {
        var s = VeniceHoldsTheQuay();
        Assert.Equal(1.15, s.Multiplier("route:venice"), 9);
        var reason = s.Diplomacy.AcceptBlocker(s, "amsterdam")!;
        Assert.Contains("venice ile 104 hafta daha", reason);
        Assert.Contains($"nüfuz −{Diplomacy.BreachInfluence}", reason);
        Assert.Contains("26 hafta %50 hat yaptırımı", reason);
        Assert.Contains("vazgeç", reason);
        Assert.Contains($"yeniden müzakere ({Diplomacy.Indemnity} akçe", reason);
        Assert.Throws<InvalidOperationException>(() =>
            CommandHandler.Execute(s, new("diplomacy", "amsterdam", Choice: "accept")));
        Assert.True(s.Week >= s.Charter.UntilWeek);
    }

    [Fact]
    public void WithdrawingKeepsTheExistingTreaty()
    {
        var s = VeniceHoldsTheQuay();
        CommandHandler.Execute(s, new("diplomacy", "amsterdam", Choice: "reject"));
        Assert.Equal("venice_berth", s.Diplomacy.Active("venice", s.Week)!.Kind);
        Assert.Equal(1.15, s.Multiplier("route:venice"), 9);
        Assert.Equal(50, s.Diplomacy.InfluenceWith("venice"));
    }

    [Fact]
    public void RenegotiationBuysVeniceOutWithoutASanctionAndFreesTheQuay()
    {
        var s = VeniceHoldsTheQuay();
        Step(s, 52);
        var treasury = s.Treasury;
        var price = s.Diplomacy.Buyout(s, s.Diplomacy.Active("venice", s.Week)!);
        Assert.Equal(Diplomacy.Indemnity * 52 / Diplomacy.Term, price);
        s.Diplomacy.Propose(s, "amsterdam", "dutch_berth", "test");
        CommandHandler.Execute(s, new("diplomacy", "venice", Choice: "renegotiate"));
        Assert.Null(s.Diplomacy.Active("venice", s.Week));
        Assert.Equal("renegotiated", s.Diplomacy.Treaties[0].State);
        Assert.Equal(1, s.Multiplier("route:venice"), 9);
        Assert.False(s.Diplomacy.Sanctioned("venice", s.Week));
        Assert.Equal(50 + 4 * Diplomacy.KeptInfluence - Diplomacy.RenegotiationInfluence, s.Diplomacy.InfluenceWith("venice"));
        Assert.Equal(treasury - price, s.Treasury);
        CommandHandler.Execute(s, new("diplomacy", "amsterdam", Choice: "accept"));
        Assert.Equal("dutch", s.Charter.Active(s.Week));
    }

    [Fact]
    public void AnExpiredTreatyNoLongerBlocksAndDifferentPrivilegesCoexist()
    {
        var s = VeniceHoldsTheQuay();
        s.Diplomacy.Treaties.RemoveAll(t => t.Partner == "amsterdam");
        Step(s, Diplomacy.Term);
        Assert.Equal("ended", s.Diplomacy.Treaties[0].State);
        Assert.Equal(8 * Diplomacy.BerthRent, s.Diplomacy.Treaties[0].PremiumValue);
        s.Diplomacy.Propose(s, "amsterdam", "dutch_berth", "test");
        Assert.Null(s.Diplomacy.AcceptBlocker(s, "amsterdam"));
        CommandHandler.Execute(s, new("diplomacy", "amsterdam", Choice: "accept"));
        s.Diplomacy.CooldownUntil.Clear();
        Assert.Equal("active", s.Diplomacy.Pitch(s, "venice", "grain_license").State);
        Assert.NotNull(s.Diplomacy.Active("amsterdam", s.Week));
    }

    [Fact]
    public void AnEnvoyLandingAfterTheQuayWasGivenAwayIsLostOnce()
    {
        var s = SimulationTests.City();
        s.Week = (1612 - s.StartYear) * 52;
        var envoy = s.Diplomacy.Pitch(s, "venice", "venice_berth");
        Assert.Equal("pitched", envoy.State);
        s.Diplomacy.Envoys = false;
        s.Diplomacy.Propose(s, "amsterdam", "dutch_berth", "test");
        s.Diplomacy.Respond(s, "amsterdam", true);
        s.Diplomacy.Envoys = true;
        Step(s, 2 * Diplomacy.TravelWeeks("venice"));
        Assert.Equal("lost", envoy.State);
        Assert.Single(s.Notifications, n => n.Contains("ayrıcalık amsterdam tarafına verildi"));
        Assert.Equal(1, s.Multiplier("route:venice"), 9);
    }

    [Fact]
    public void AFedAndFriendlySenateAsksForTheQuay()
    {
        var s = SimulationTests.City();
        s.Week = (1612 - s.StartYear) * 52;
        s.Diplomacy.Influence["venice"] = 60;
        for (var i = 0; i < 26 && s.Diplomacy.Pending("venice") is null && s.Diplomacy.Offer("venice") is null; i++)
        {
            s.Venice.Expect(s.Week, 10);   // INT-18: new games read landed grain
            s.Diplomacy.Step(s);
            s.Venice.Step(s);
            s.Week++;
        }
        Assert.Equal("venice_berth", (s.Diplomacy.Pending("venice") ?? s.Diplomacy.Offer("venice"))!.Kind);
    }
}
