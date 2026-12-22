using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// POL-76: consular privileges rest on a treaty; they lapse with it and can be revoked.
public class ForeignQuarterTests
{
    private static SimState WithTreaty(string partner = "venice", int weeks = 52)
    {
        var s = SimulationTests.City();
        s.Diplomacy.Treaties.Add(new() { Partner = partner, Kind = "grain_license", State = "active", Until = s.Week + weeks });
        return s;
    }

    [Fact]
    public void PrivilegesNeedATreatyAndChangeTheLineAndTheEstates()
    {
        var s = SimulationTests.City();
        Assert.Contains("antlaşma", s.Quarters.Blocker(s, "grant", "venice", ForeignQuarters.Commerce));
        s = WithTreaty();
        var line = s.Multiplier("route:venice");
        CommandHandler.Execute(s, new("quarter", Choice: "grant:venice:ticaret"));
        CommandHandler.Execute(s, new("quarter", Choice: "grant:venice:yargi"));
        Assert.Equal(line * ForeignQuarters.LineBonus, s.Multiplier("route:venice"), 6);
        Assert.Equal(ForeignQuarters.ForeignOpinion, s.Quarters.Opinion(s.Week, s, "frenk_konsolosluklari"));
        Assert.Equal(-ForeignQuarters.CourtAnger, s.Quarters.Opinion(s.Week, s, "ulema"));
        Assert.Equal(-ForeignQuarters.MerchantAnger, s.Quarters.Opinion(s.Week, s, "tuccarlar"));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("quarter", Choice: "grant:venice:yargi")));
    }

    [Fact]
    public void PrivilegesLapseWhenTheTreatyEndsAcrossASave()
    {
        var s = WithTreaty(weeks: 10);
        var line = s.Multiplier("route:venice");
        CommandHandler.Execute(s, new("quarter", Choice: "grant:venice:ticaret"));
        s = s.Copy();
        s.Week = 10;
        s.Quarters.Step(s);
        Assert.Empty(s.Quarters.Grants);
        Assert.Equal(line, s.Multiplier("route:venice"), 6);
        Assert.Equal(0, s.Quarters.Opinion(s.Week, s, "tuccarlar"));
        Assert.Contains("venice", s.Quarters.Lapsed);
    }

    [Fact]
    public void RevokingCostsStandingAndPleasesTheLocalMerchants()
    {
        var s = WithTreaty();
        CommandHandler.Execute(s, new("quarter", Choice: "grant:venice:yargi"));
        var standing = s.Diplomacy.InfluenceWith("venice");
        CommandHandler.Execute(s, new("quarter", Choice: "revoke:venice"));
        Assert.Empty(s.Quarters.Grants);
        Assert.Equal(standing - ForeignQuarters.RevokeStanding, s.Diplomacy.InfluenceWith("venice"));
        Assert.Equal(-ForeignQuarters.RevokeForeign, s.Quarters.Opinion(s.Week, s, "frenk_konsolosluklari"));
        Assert.Equal(ForeignQuarters.RevokeMerchant, s.Quarters.Opinion(s.Week, s, "tuccarlar"));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("quarter", Choice: "revoke:venice")));
    }
}
