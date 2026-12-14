using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

public class CouncilEconomyTests
{
    [Fact]
    public void RemittanceCollectsOnlyAvailableCashAndCarriesDebtOnce()
    {
        var s = SimulationTests.City();
        var town = s.Cities["selanik"];
        town.LastTax = 100;
        town.Treasury = 12;
        s.Week = 51;
        s.Council.Settle(s);
        Assert.Equal(8, town.Arrears);
        Assert.Equal(0, town.Treasury);
        s = s.Copy();
        s.Council.Settle(s);
        Assert.Equal(12, s.Council.Balance);
        s.Week = 103;
        s.Cities["selanik"].Treasury = 30;
        s.Council.Settle(s);
        Assert.Equal(40, s.Council.Contributions["selanik"]);
        Assert.Equal(2, s.Cities["selanik"].Treasury);
        Assert.Equal(0, s.Cities["selanik"].Arrears);
    }

    [Fact]
    public void DeferredIzmirRemittanceDoesNotCreateCentralCash()
    {
        var s = SimulationTests.City();
        s.Treasury = 0;
        FiscalObligations.CloseYear(s);
        Assert.Equal(0, s.Council.Balance);
        s.Treasury = 100000;
        FiscalObligations.CloseYear(s);
        Assert.Equal(100000 - s.Treasury, s.Council.Balance);
    }
}
