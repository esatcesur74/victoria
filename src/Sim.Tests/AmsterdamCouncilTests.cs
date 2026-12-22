using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class AmsterdamCouncilTests
{
    private static SimState Open()
    {
        var s = SimulationTests.City();
        s.Week = (1612 - s.StartYear) * 52;
        return s;
    }

    // One Amsterdam week: Izmir's deliveries arrive (or not), importers consume, the council reacts.
    private static void Week(SimState s, double delivered)
    {
        if (delivered > 0) s.Amsterdam.Receive(delivered);
        s.Amsterdam.EndWeek(s);
        s.Dutch.Step(s);
        s.Week++;
    }

    [Fact]
    public void AmsterdamIsGovernedByRegentsWithItsOwnEstates()
    {
        var s = SimulationTests.City();
        Assert.Equal("cumhuriyet", s.Dutch.Estates!.Governance);
        Assert.Equal(new[] { "regentler", "tuccarlar", "loncalar" }, s.Dutch.Estates.Members.Keys.ToArray());
        Assert.Null(SimulationTests.City(true).Dutch.Estates);
    }

    [Fact]
    public void SteadySupplyKeepsTheUsualBid()
    {
        var s = Open();
        for (var i = 0; i < 26; i++) Week(s, AmsterdamMarketNeed);
        Assert.Equal("open", s.Dutch.Stance);
        Assert.Equal(1, s.Amsterdam.PolicyFactor);
    }

    private const double AmsterdamMarketNeed = Sim.Trade.AmsterdamMarket.WeeklyNeed;

    [Fact]
    public void IzmirSupplyCutTurnsAmsterdamToAPremiumBid()
    {
        var supplied = Open();
        var cut = supplied.Copy();
        var route = supplied.Routes.Single(r => r.Id == "amsterdam");
        for (var i = 0; i < 26; i++) { Week(supplied, AmsterdamMarketNeed); Week(cut, 0); }
        Assert.Equal("premium", cut.Dutch.Stance);
        Assert.Contains("%10", cut.Dutch.LastOffer);
        // Same cover, different council: the next offer to Izmir is 10% higher.
        cut.Amsterdam.Cotton = supplied.Amsterdam.Cotton;
        Assert.Equal(supplied.Amsterdam.Bid(route) * 1.10, cut.Amsterdam.Bid(route), 9);
        Assert.True(cut.Dutch.Estates!.Members["loncalar"].Satisfaction < supplied.Dutch.Estates!.Members["loncalar"].Satisfaction);
    }

    [Fact]
    public void CutWithBrokenTrustTurnsAmsterdamAway()
    {
        var s = Open();
        s.Amsterdam.Trust = 15;
        for (var i = 0; i < 26; i++) Week(s, 0);
        Assert.Equal("diversify", s.Dutch.Stance);
        Assert.Equal(.85, s.Amsterdam.PolicyFactor);
    }

    [Fact]
    public void CouncilNeverMovesCottonOrMoney()
    {
        var s = Open();
        for (var i = 0; i < 20; i++) Week(s, 0);
        var copy = s.Copy();
        s.Dutch.Step(s);
        s.Notifications.Clear(); copy.Notifications.Clear();
        s.Dutch = copy.Dutch;
        Assert.Equal(JsonSerializer.Serialize(copy, Definitions.Json), JsonSerializer.Serialize(s, Definitions.Json));
        Assert.Equal(copy.Amsterdam.Cotton, s.Amsterdam.Cotton);
        Assert.Equal(copy.Treasury, s.Treasury);
    }

    [Fact]
    public void OlderSavesKeepTheFixedBid()
    {
        var s = Open();
        s.Dutch = new();
        for (var i = 0; i < 26; i++) Week(s, 0);
        Assert.Equal(1, s.Amsterdam.PolicyFactor);
        Assert.Equal("open", s.Dutch.Stance);
    }

    [Fact]
    public void CouncilDecisionsContinueIdenticallyAfterSave()
    {
        var a = Open();
        for (var i = 0; i < 10; i++) Week(a, 0);
        var path = Path.Combine(Path.GetTempPath(), "dutch-" + Guid.NewGuid() + ".json");
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            for (var i = 0; i < 20; i++) { Week(a, 0); Week(b, 0); }
            Assert.Equal("premium", b.Dutch.Stance);
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
        }
        finally { File.Delete(path); }
    }
}
