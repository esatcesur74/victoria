using Sim.Core;
using Sim.Politics;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class CivicTests
{
    [Theory]
    [InlineData("tuccarlar", 39, 3)]
    [InlineData("loncalar", 38, -3)]
    public void AppointmentUsesActualResultsForOneYear(string patron, int weeks, int delta)
    {
        var s = SimulationTests.City();
        var before = s.Treasury;
        var reputation = s.Reputation;
        CommandHandler.Execute(s, new("appoint_steward", patron));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("appoint_steward", patron)));
        Assert.Equal(before - 600, s.Treasury);
        Assert.Equal(5, s.Steward.Opinion(patron));
        for (; s.Week < 52; s.Week++)
        {
            if (s.Week == 26) s = s.Copy();
            s.PortBread = new(100, 100);
            s.InlandBread = new(100, s.Week < weeks ? 90 : 89);
            s.Routes[0].SettledVolumes["wheat"] = s.Week < weeks ? 75 : 74;
            s.Steward.Review(s);
        }
        s.Steward.Review(s);
        Assert.Equal(weeks, s.Steward.SuccessfulWeeks);
        Assert.Equal(reputation + delta, s.Reputation);
        Assert.Equal(0, s.Steward.Opinion(patron));
    }

    [Fact]
    public void DefaultSpreadsToExposedRoutesAndCanBeRepairedOnlyAfterSettlement()
    {
        var s = SimulationTests.City();
        s.Week = 12 * 52;
        TermCredit.Sign(s, "merchant");
        s.Week += 51;
        s.Treasury = 0;
        var ist = s.Routes.Single(r => r.Id == "istanbul");
        var dutch = s.Routes.Single(r => r.Id == "amsterdam");
        var before = Sim.Trade.TradeSystem.EffectiveCapacity(s, ist);
        TermCredit.CloseWeek(s);
        Assert.Equal(before * .8, Sim.Trade.TradeSystem.EffectiveCapacity(s, ist), 8);
        Assert.Equal(.9, s.CreditHistory.ShippingFactor(s, dutch));
        Assert.Equal(45, s.Amsterdam.Trust);
        var expiry = s.Copy();
        expiry.Week += 27;
        Assert.Equal(1, expiry.CreditHistory.ShippingFactor(expiry, dutch));
        s.Treasury = 8000;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("restore_credit")));
        TermCredit.Pay(s);
        var merchant = s.Owners.Single(o => o.Id == "merchant");
        var money = s.Treasury + merchant.Cash;
        CommandHandler.Execute(s, new("restore_credit"));
        Assert.Equal(money, s.Treasury + merchant.Cash);
        Assert.Equal(before, Sim.Trade.TradeSystem.EffectiveCapacity(s, ist), 8);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("restore_credit")));
    }

    [Fact]
    public void OnTimePaymentImprovesOnlyTheLendersNextOffer()
    {
        var s = SimulationTests.City();
        TermCredit.Sign(s, "merchant");
        TermCredit.Pay(s);
        Assert.Equal(50, s.CreditHistory.Standing("merchant"));
        TermCredit.Sign(s, "merchant");
        s.Week = 51;
        TermCredit.CloseWeek(s);
        s = s.Copy();
        Assert.Equal(60, s.CreditHistory.Standing("merchant"));
        Assert.Equal(50, s.CreditHistory.Standing("vakif"));
        Assert.InRange(TermCredit.Quote(s, "merchant").Fee, 500, 749);
        Assert.Equal(375, TermCredit.Quote(s, "vakif").Fee);
    }

    [Fact]
    public void GuarantorRemembersPaymentAndPartialRecoveryOnlyOnce()
    {
        var s = SimulationTests.City();
        TermCredit.Sign(s, "vakif");
        s.Week = 25;
        s.Treasury = 0;
        TermCredit.CloseWeek(s);
        s.Week++;
        TermCredit.CloseWeek(s);
        Assert.Equal(30, s.CreditHistory.Standing("vakif"));
        Assert.Equal(40, s.CreditHistory.Standing("merchant"));
        s.Treasury = 6000;
        TermCredit.Pay(s);
        Assert.Equal(35, s.CreditHistory.Standing("vakif"));
    }
}
