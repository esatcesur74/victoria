using Sim.Core;
using Sim.Economy;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

public class ClaimPriorityTests
{
    [Fact]
    public void PayrollIsReservedBeforeLenderAndSuretyRecoversLast()
    {
        var s = SimulationTests.City();
        s.Buildings.Clear();
        s.Pops = [new() { Profession = "hamal", Size = 10 }];
        long Cash(string id) => s.Owners.Single(o => o.Id == id).Cash;
        var bank = Cash("vakif");
        var surety = Cash("merchant");
        TermCredit.Sign(s, "vakif");
        s.PublicPayrollArrears = s.PayrollArrearsByJob["hamal"] = 100;
        s.Treasury = 125;
        CommandHandler.Execute(s, new("pay_term_credit"));
        Assert.Equal(100, s.Treasury);
        Assert.Equal(5350, s.Credit!.LenderClaim);
        s.Week = 25;
        TermCredit.CloseWeek(s);
        Assert.Equal(2850, s.Credit.LenderClaim);
        Assert.Equal(2500, s.Credit.GuarantorClaim);
        Assert.Equal(surety - 2500, Cash("merchant"));
        s = s.Copy();
        TermCredit.CloseWeek(s);
        new WagesSystem().Step(s);
        Assert.Equal(100, s.Pops.Single().Income);
        Assert.Equal(0, s.PublicPayrollArrears);
        Assert.Equal(0, s.Treasury);
        s.Treasury = 2850;
        TermCredit.CloseWeek(s);
        Assert.Equal(bank + 375, Cash("vakif"));
        Assert.Equal(surety - 2500, Cash("merchant"));
        Assert.Equal(2500, s.TotalDebt);
        s.Treasury = 2501;
        TermCredit.CloseWeek(s);
        TermCredit.CloseWeek(s);
        Assert.Equal(surety, Cash("merchant"));
        Assert.Null(s.Credit);
        Assert.Equal(1, s.Treasury);
    }

    [Theory]
    [InlineData(0.25, 1)]
    [InlineData(6, 6)]
    [InlineData(12, 10)]
    public void WholeCoinDebtCannotConsumeFractionalWages(double arrears, long reserved)
    {
        var s = SimulationTests.City();
        TermCredit.Sign(s, "merchant");
        s.PublicPayrollArrears = arrears;
        s.Treasury = 10;
        TermCredit.Pay(s);
        TermCredit.Pay(s);
        Assert.Equal(reserved, s.Treasury);
        Assert.Equal(5750 - 10 + reserved, s.TotalDebt);
    }
}
