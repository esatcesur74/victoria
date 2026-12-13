using Sim.Core;
using Sim.Politics;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class CivicTests
{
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
