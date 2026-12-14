using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

public class FoundationInterestTests
{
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
