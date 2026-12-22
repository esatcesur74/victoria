using Sim.Cli;
using Xunit;

namespace Sim.Tests;

public class EconomicStressTests
{
    [Fact]
    public void TopIncomeShareHandlesNoIncomeAndUnequalGroups()
    {
        Assert.Equal(0, EconomicStress.Concentration([0,0]));
        Assert.Equal(.75, EconomicStress.Concentration([0,3,1]));
    }
}
