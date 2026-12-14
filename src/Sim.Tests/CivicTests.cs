using Sim.Core;
using Sim.Politics;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class CivicTests
{
    [Fact]
    public void AdoptionPaysForMaintenanceAndReducesRealOrdersWithoutIncreasingFlour()
    {
        var s = SimulationTests.City();
        var original = s.Copy();
        var before = s.Treasury;
        var production = new ProductionSystem();
        production.Step(original);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("milling", "adopt")));
        s.Milling.TrialWeeks = 13;
        CommandHandler.Execute(s, new("milling", "adopt"));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("milling", "adopt")));
        production.Step(s);
        Assert.Equal(before - 3600 - 60, s.Treasury);
        Assert.Equal(original.Market["wheat"].Buy * .95, s.Market["wheat"].Buy, 8);
        Assert.Equal(original.Market["flour"].Sell, s.Market["flour"].Sell);
        Assert.True(s.Milling.LastWheatSaved > 0);
        s = s.Copy();
        CommandHandler.Execute(s, new("milling", "toggle"));
        production.Step(s);
        Assert.False(s.Milling.Operating);
        Assert.Equal(0, s.Milling.LastUpkeep);
        CommandHandler.Execute(s, new("milling", "toggle"));
        s.Treasury = 59;
        production.Step(s);
        Assert.Equal(59, s.Treasury);
        Assert.False(s.Milling.Operating);
        Assert.Equal(0, s.Milling.LastWheatSaved);
    }

    [Fact]
    public void OnlyOpenPortsWithCompletedTradesShareKnowledge()
    {
        var s = SimulationTests.City();
        var venice = s.Routes.Single(r => r.Id == "venice");
        var dutch = s.Routes.Single(r => r.Id == "amsterdam");
        dutch.SettledVolumes["cotton"] = 10;
        s.Milling.EndWeek(s);
        Assert.Equal(0, s.Milling.Knowledge);
        s.Week = 12 * 52;
        venice.SettledVolumes["cotton"] = 1;
        s.Milling.EndWeek(s);
        Assert.Equal(2, s.Milling.Knowledge);
        s.Week = 45 * 52;
        s.Milling.EndWeek(s);
        Assert.Equal(3, s.Milling.Knowledge);
    }

    [Fact]
    public void TrainingRequiresProductiveWeeksAndWaitingLowersTheTrialCost()
    {
        var s = SimulationTests.City();
        var cash = s.Treasury;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("milling", "trial")));
        CommandHandler.Execute(s, new("milling", "teacher"));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("milling", "teacher")));
        for (; s.Week < 26; s.Week++) s.Milling.EndWeek(s);
        Assert.Equal(26, s.Milling.LearnedWeek);
        Assert.Equal(2400, s.Milling.TrialCost(s));
        s.Week += 52;
        CommandHandler.Execute(s, new("milling", "trial"));
        Assert.Equal(cash - 2700, s.Treasury);
        s.Milling.EndWeek(s);
        Assert.Equal(0, s.Milling.TrialWeeks);
        var mill = s.Buildings.First(b => b.MethodId == "water_mill");
        mill.Outputs["flour"] = 90;
        mill.Inputs["wheat"] = 100;
        s.Estates["loncalar"].Satisfaction = 40;
        s.Milling.EndWeek(s);
        Assert.Equal(0, s.Milling.TrialWeeks);
        s.Estates["loncalar"].Satisfaction = 60;
        for (var i = 0; i < 13; i++, s.Week++) s.Milling.EndWeek(s);
        s = s.Copy();
        Assert.False(s.Milling.Testing);
        Assert.Equal(13, s.Milling.TrialWeeks);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("milling", "trial")));
    }

    [Theory]
    [InlineData("tuccarlar", 39, 3)]
    [InlineData("loncalar", 38, -3)]
    public void AppointmentUsesActualResultsForOneYear(string patron, int weeks, int delta)
    {
        var s = SimulationTests.City();
        // The immediate POL-11 judgement; POL-32 decisions are covered in StewardDecisionTests.
        s.Steward.Decisions = false;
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
