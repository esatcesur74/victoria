using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

public class FoundationInterestTests
{
    [Fact]
    public void InterestShortfallRemainsPayableAfterPrincipalClosesAndReloads()
    {
        var s = Borrow(5000);
        var before = Cash(s);
        var reputation = s.Reputation;
        s.Treasury = 4;
        new TaxSystem().Step(s);
        Assert.Equal(0, s.Treasury);
        Assert.Equal(before + 4, Cash(s));
        Assert.Equal(11, s.PublicArrears);
        Assert.Equal(reputation - .1, s.Reputation, 6);
        Assert.Contains("interest_arrears", s.Flags);
        s.Treasury = 5000;
        CommandHandler.Execute(s, new("repay", Value: 5000));
        s = s.Copy();
        s.Treasury = 7;
        FiscalObligations.Repay(s);
        Assert.Equal(4, s.PublicArrears);
        Assert.Equal(before + 5011, Cash(s));
        s.Treasury = 10;
        FiscalObligations.Repay(s);
        FiscalObligations.Repay(s);
        Assert.Equal(6, s.Treasury);
        Assert.Equal(before + 5015, Cash(s));
        Assert.Equal(0, s.PublicArrears);
        Assert.DoesNotContain("interest_arrears", s.Flags);
    }

    [Fact]
    public void ClearingUnpaidInterestDoesNotCreditOrdinaryPublicExpensesToTheLender()
    {
        var s = Borrow(100);
        var before = Cash(s);
        s.Treasury = 0;
        new TaxSystem().Step(s);
        s.ObligationArrears["rebuilding"] = 6;
        s.Treasury = 7;
        FiscalObligations.Repay(s);
        Assert.Equal(before + 1, Cash(s));
        Assert.Equal(0, s.Treasury);
        Assert.Equal(0, s.PublicArrears);
    }

    private static SimState Borrow(long principal)
    {
        var s = SimulationTests.City();
        s.Buildings.Clear();
        s.Pops.Clear();
        s.Routes.Clear();
        CommandHandler.Execute(s, new("borrow", Value: principal));
        return s;
    }

    private static long Cash(SimState s) => s.Owners.Single(o => o.Type == "vakif").Cash;

    [Theory]
    [InlineData(1, 1)]
    [InlineData(100, 15)]
    [InlineData(5000, 750)]
    public void AYearRoundsOnlyTheCumulativeCharge(long principal, long expected)
    {
        var s = Borrow(principal);
        var before = Cash(s);
        var system = new TaxSystem();
        for (var i = 0; i < 52; i++)
        {
            s.Week = i;
            if (i == 17) s = s.Copy();
            system.Step(s);
        }
        Assert.Equal(before + expected, Cash(s));
        Assert.DoesNotContain("interest_arrears", s.Flags);
    }

    [Fact]
    public void PartialRepaymentOnlyChangesFutureInterest()
    {
        var s = Borrow(5000);
        var before = Cash(s);
        var system = new TaxSystem();
        for (var i = 0; i < 52; i++)
        {
            s.Week = i;
            if (i == 26) CommandHandler.Execute(s, new("repay", Value: 3000));
            system.Step(s);
        }
        Assert.Equal(before + 3000 + 525, Cash(s));
    }
}
