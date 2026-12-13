using Sim.Core;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class TermCreditTests
{
    private static Owner OwnerOf(SimState s, string id) => s.Owners.Single(o => o.Id == id);
    private static long Money(SimState s) => s.Treasury + s.Owners.Sum(o => o.Cash);
    private static void Sign(SimState s, string lender = "vakif") =>
        CommandHandler.Execute(s, new("term_credit", lender));

    [Theory]
    [InlineData("merchant", "tuccarlar")]
    [InlineData("vakif", "ulema")]
    public void CreditorPressureDependsOnPolicyAndEndsAfterPayment(string lender, string estate)
    {
        var s = SimulationTests.City();
        var politics = new EstateSystem();
        politics.Step(s);
        var baseline = s.Estates[estate].Power;
        Sign(s, lender);
        var loan = s.Credit!;
        Assert.Equal(0, loan.Pressure(s, estate));
        CommandHandler.Execute(s, new("customs", Value: .10));
        CommandHandler.Execute(s, new("enforcement", "para_vakfi_faiz", Choice: "lax"));
        Assert.Equal(12, loan.Pressure(s, estate));
        Assert.Equal(0, loan.Pressure(s, "loncalar"));
        var control = s.Copy();
        CommandHandler.Execute(control, new("pay_term_credit"));
        for (int week = 0; week < 20; week++)
        {
            politics.Step(s);
            politics.Step(control);
        }
        Assert.True(s.Estates[estate].Power > baseline);
        Assert.Equal(control.Estates[estate].Satisfaction - 12, s.Estates[estate].Satisfaction, 8);
        CommandHandler.Execute(s, new("pay_term_credit"));
        politics.Step(s);
        Assert.Equal(baseline, s.Estates[estate].Power);
    }

    [Fact]
    public void DefaultMovesInfluenceToGuarantorAndCostsReputationOnce()
    {
        var s = SimulationTests.City();
        Sign(s);
        s.Treasury = 4000;
        s.Week = 25;
        var reputation = s.Reputation;
        var taxes = new TaxSystem();
        s.Buildings.Clear(); s.Routes.Clear(); s.Pops.Clear();
        taxes.Step(s);
        Assert.Equal(0, s.Credit!.Influence("ulema"));
        Assert.Equal(137.5, s.Credit.Influence("tuccarlar"));
        Assert.Equal(18, s.Credit.Pressure(s, "tuccarlar"));
        Assert.Equal(reputation - 5, s.Reputation);
        s.Week++;
        taxes.Step(s);
        Assert.Equal(reputation - 5, s.Reputation);
        s.Treasury = 1375;
        s.Week++;
        taxes.Step(s);
        Assert.Null(s.Credit);
    }

    [Theory]
    [InlineData("vakif", 26, 5375)]
    [InlineData("merchant", 52, 5750)]
    public void PrincipalMovesOnceAndMaturityClearsTheFixedClaim(string lender, int weeks, long due)
    {
        var s = SimulationTests.City();
        var money = Money(s);
        var before = s.Treasury;
        var cash = OwnerOf(s, lender).Cash;
        Sign(s, lender);
        Assert.Equal(before + 5000, s.Treasury);
        Assert.Equal(cash - 5000, OwnerOf(s, lender).Cash);
        Assert.Equal(due, s.TotalDebt);
        Assert.Equal(money, Money(s));
        Assert.Throws<InvalidOperationException>(() => Sign(s));
        s.Week = weeks - 2;
        TermCredit.CloseWeek(s);
        Assert.Equal(due, s.TotalDebt);
        s.Week++;
        TermCredit.CloseWeek(s);
        Assert.Null(s.Credit);
        Assert.Equal(cash + due - 5000, OwnerOf(s, lender).Cash);
        Assert.Equal(money, Money(s));
    }

    [Theory]
    [InlineData(10000, 2500)]
    [InlineData(200, 200)]
    [InlineData(0, 0)]
    public void GuaranteeTransfersTheClaimOnceAcrossSaveAndReload(long available, long covered)
    {
        var s = SimulationTests.City();
        Sign(s);
        s.Treasury = 1000;
        OwnerOf(s, "merchant").Cash = available;
        var money = Money(s);
        s.Week = 25;
        TermCredit.CloseWeek(s);
        Assert.Equal(4375, s.TotalDebt);
        Assert.Equal(covered, s.Credit!.GuarantorClaim);
        Assert.Equal(4375 - covered, s.Credit.LenderClaim);
        Assert.Equal(money, Money(s));
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            s = SaveGame.Read(s.Defs, path);
            OwnerOf(s, "merchant").Cash += 5000;
            s.Week++;
            TermCredit.CloseWeek(s);
            Assert.Equal(covered, s.Credit!.GuarantorClaim);
            s.Treasury = 5000;
            CommandHandler.Execute(s, new("pay_term_credit"));
            Assert.Null(s.Credit);
            Assert.Equal(625, s.Treasury);
            Assert.Equal(available + 5000, OwnerOf(s, "merchant").Cash);
            Assert.Equal(money + 10000, Money(s));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void InvalidOrUnfundedOfferDoesNotChangeBalances()
    {
        var s = SimulationTests.City();
        OwnerOf(s, "merchant").Cash = 100;
        var money = Money(s);
        Assert.Throws<InvalidOperationException>(() => Sign(s, "state"));
        Assert.Throws<InvalidOperationException>(() => Sign(s, "merchant"));
        Assert.Throws<InvalidOperationException>(() => Sign(s, "vakif"));
        Assert.Equal(money, Money(s));
        Assert.Null(s.Credit);
    }

    [Fact]
    public void EarlyPartialPaymentDoesNotChangeOrdinaryLoanOrChargeWeeklyInterest()
    {
        var s = SimulationTests.City();
        CommandHandler.Execute(s, new("borrow", Value: 5000));
        Sign(s);
        s.Treasury = 2000;
        CommandHandler.Execute(s, new("pay_term_credit"));
        Assert.Equal(5000, s.Debt);
        Assert.Equal(8375, s.TotalDebt);
        Assert.Equal(0, s.Treasury);
        s.Treasury = 1000;
        s.Buildings.Clear(); s.Routes.Clear(); s.Pops.Clear();
        new TaxSystem().Step(s);
        Assert.Equal(1000 - (long)Math.Ceiling(5000 * s.WeeklyInterest), s.Treasury);
        Assert.Equal(8375, s.TotalDebt);
    }
}
