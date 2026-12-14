using Sim.Core;
using Xunit;

namespace Sim.Tests;

public class CompactTests
{
    [Fact]
    public void DeliveredWorksChangeActualLossesAndAffordableLoads()
    {
        var s = SimulationTests.City();
        var depot = s.Warehouses.Single(w => w.Id == "state_granary");
        depot.Stock["wheat"] = 100;
        depot.ProducerLots.Add(new() { GoodId = "wheat", Quantity = 50 });
        s.Cities["selanik"].Goods["aba"].Stock = 50;
        s.Treasury = 5000;
        Assert.Equal(20, s.Network.Quote(s, "selanik", true)!.Quantity);
        s.Compact.Built.UnionWith(new[] { "grain", "caravan" });
        new Sim.Economy.ModifierSystem().Step(s);
        var expected = 100 - 75 * s.Defs.Goods["wheat"].SpoilRateWeekly;
        Assert.Equal(expected, depot.Stock["wheat"], 6);
        Assert.Equal(expected / 2, depot.ProducerLots.Last().Quantity, 6);
        Assert.Equal(25, s.Network.Quote(s, "selanik", true)!.Quantity);
        Assert.Equal(3, s.Network.Quote(s, "selanik", true, 100)!.Quantity);
        Assert.Equal(4, s.Compact.Opinion("loncalar"));
        Assert.Equal(0, s.Compact.Opinion("tuccarlar"));
    }

    [Theory]
    [InlineData("grain", 1800, 13)]
    [InlineData("caravan", 2400, 26)]
    public void ConstructionChargesOnceAndSurvivesReload(string id, int cost, int weeks)
    {
        var s = Approved(id);
        s.Treasury = cost - 1;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("compact_build", id)));
        s.Treasury++;
        CommandHandler.Execute(s, new("compact_build", id));
        Assert.Equal(0, s.Treasury);
        s = s.Copy();
        s.Treasury = cost;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("compact_build", id)));
        s.Week += weeks - 2;
        s.Compact.Review(s);
        Assert.Empty(s.Compact.Built);
        s.Week++;
        s.Compact.Review(s);
        Assert.Contains(id, s.Compact.Built);
        s.Week++;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("compact", id)));
        CommandHandler.Execute(s, new("compact", id == "grain" ? "caravan" : "grain"));
    }

    [Fact]
    public void UnfundedApprovalLapsesAfterOneQuarter()
    {
        var s = Approved("grain");
        s.Week += 12;
        s.Compact.Review(s);
        s.Week++;
        Assert.Empty(s.Compact.Approved);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("compact_build", "grain")));
        CommandHandler.Execute(s, new("compact", "grain"));
    }

    [Theory]
    [InlineData("grain", "vakif", "tithe", 900)]
    [InlineData("caravan", "merchant", "customs", 1200)]
    public void PartnerSharesRealReceiptsOnlyAfterOpeningAndWithinTheLimit(string id, string owner, string tax, int capital)
    {
        var s = Approved(id);
        s.Treasury = capital;
        var partner = s.Owners.Single(o => o.Id == owner);
        partner.Cash = capital;
        CommandHandler.Execute(s, new("compact_build", id, Choice: owner));
        Assert.Equal(0, s.Treasury);
        Assert.Equal(0, partner.Cash);
        Assert.Empty(s.Revenue.Bids(s, tax));
        s.TaxIncome[tax] = 100;
        s.Revenue.Collect(s);
        Assert.Equal(100, s.Treasury);
        s.Week = s.Compact.FinishWeek - 1;
        s.Compact.Review(s);
        s.Week++;
        s = s.Copy();
        partner = s.Owners.Single(o => o.Id == owner);
        s.TaxIncome[tax] = 101;
        s.Revenue.Collect(s);
        Assert.Equal(20.2, partner.Cash + partner.MoneyRemainder, 6);
        Assert.Equal(180.8, s.Treasury + s.TreasuryRemainder, 6);
        s.Week++;
        s.TaxIncome[tax] = 10000;
        s.Revenue.Collect(s);
        Assert.Equal(capital * 1.15, partner.Cash + partner.MoneyRemainder, 6);
        Assert.Equal(10201, s.Treasury + s.TreasuryRemainder + partner.Cash + partner.MoneyRemainder, 6);
        Assert.NotEmpty(s.Revenue.Bids(s, tax));
    }

    [Fact]
    public void PartnerCannotForcePaymentAfterTwoEmptyYearsOrSignWithoutCash()
    {
        var s = Approved("grain");
        var partner = s.Owners.Single(o => o.Id == "vakif");
        partner.Cash = 899;
        s.Treasury = 900;
        var command = new PlayerCommand("compact_build", "grain", Choice: "vakif");
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, command));
        Assert.Equal(900, s.Treasury);
        partner.Cash++;
        CommandHandler.Execute(s, command);
        s.Week = s.Compact.FinishWeek + 104;
        s.Compact.Review(s);
        s.TaxIncome["tithe"] = 1000;
        s.Revenue.Collect(s);
        Assert.Equal(1000, s.Treasury);
        Assert.Equal(0, partner.Cash);
        Assert.Null(s.Credit);
    }

    [Fact]
    public void PoliticalInfluenceTracksExposedCapitalAndEndsAtExpiry()
    {
        var s = Approved("caravan");
        var system = new Sim.Politics.EstateSystem();
        system.Step(s);
        var baseline = s.Estates["tuccarlar"].Power;
        CommandHandler.Execute(s, new("compact_build", "caravan", Choice: "merchant"));
        var share = Assert.Single(s.Compact.Shares);
        system.Step(s);
        Assert.Equal(baseline + 120, s.Estates["tuccarlar"].Power, 6);
        share.Paid = 600;
        system.Step(s);
        Assert.Equal(baseline + 60, s.Estates["tuccarlar"].Power, 6);
        s.Week = share.Expires - 1;
        s.Compact.Review(s);
        Assert.True(share.Closed);
        s.Week++;
        system.Step(s);
        Assert.Equal(baseline, s.Estates["tuccarlar"].Power, 6);
    }

    [Fact]
    public void UnfinishablePartnershipRequiresFreePlay()
    {
        var s = Approved("grain");
        s.Week = (s.EndYear - s.StartYear) * 52 - 116;
        s.Compact.ApprovalUntil = s.Week + 13;
        Assert.Null(Sim.Politics.WorksShare.Offer(s));
        s.FreePlay = true;
        Assert.NotNull(Sim.Politics.WorksShare.Offer(s));
    }

    private static SimState Approved(string id)
    {
        var s = SimulationTests.City();
        CommandHandler.Execute(s, new("compact", id));
        foreach (var estate in s.Estates.Values) estate.Satisfaction = 90;
        s.Week = 3;
        s.Compact.Review(s);
        s.Week++;
        return s;
    }

    [Theory]
    [InlineData("tithe", "koyluler")]
    [InlineData("customs", "tuccarlar")]
    public void PledgesApplyForOneYearEvenAfterTheConsultationEnds(string tax, string bloc)
    {
        var s = SimulationTests.City();
        s.Estates[bloc].Power = 100000;
        CommandHandler.Execute(s, new("compact", "grain"));
        var before = s.Compact.Support(s, "grain");
        var estimate = s.Compact.Support(s, "grain", tax);
        Assert.Empty(s.Compact.Concession);
        CommandHandler.Execute(s, new("compact_pledge", tax));
        Assert.Equal(estimate, s.Compact.Support(s, "grain"));
        Assert.True(s.Compact.Support(s, "grain") > before);
        Assert.Empty(s.Revenue.Bids(s, tax));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("compact_pledge", "customs")));
        s.Week = 3;
        s.Compact.Review(s);
        s = s.Copy();
        s.Week = 51;
        Assert.Equal(tax == "tithe" ? .05 : .1, s.Compact.Tithe(s));
        Assert.Equal(tax == "customs" ? .03 : .05, s.Compact.Customs(s));
        s.Week++;
        Assert.Equal(.1, s.Compact.Tithe(s));
        Assert.Equal(.05, s.Compact.Customs(s));
        Assert.NotEmpty(s.Revenue.Bids(s, tax));
    }

    [Theory]
    [InlineData("grain", "koyluler", true)]
    [InlineData("caravan", "koyluler", false)]
    [InlineData("grain", "tuccarlar", false)]
    [InlineData("caravan", "tuccarlar", true)]
    public void ActualInfluenceAtTheEndOfConsultationDeterminesConsent(string project, string leader, bool success)
    {
        var s = SimulationTests.City();
        CommandHandler.Execute(s, new("compact", project));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("compact", project)));
        s.Week = 2;
        s.Compact.Review(s);
        Assert.Equal(project, s.Compact.Project);
        s = s.Copy();
        s.Estates[leader].Power = 100000;
        s.Week = 3;
        s.Compact.Review(s);
        Assert.Equal(success ? project : "", s.Compact.Approved);
        Assert.Empty(s.Compact.Project);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("compact", project)));
    }
}
