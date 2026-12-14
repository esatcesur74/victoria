using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

public class CouncilEconomyTests
{
    [Fact]
    public void ChangingTheShareCannotRepricePreviousWeeks()
    {
        var s = SimulationTests.City();
        var town = s.Cities["bursa"];
        town.LastTax = 100;
        s.Week = 50;
        s.Council.Settle(s);
        CommandHandler.Execute(s, new("central_share", "bursa", 10));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("central_share", "bursa", 30)));
        s.Week++;
        s.Council.Settle(s);
        Assert.Equal(30, s.Council.Balance);
        s.Week = 102;
        CommandHandler.Execute(s, new("central_share", "bursa", 30));
        town.SettleTaxes();
        Assert.Equal(59, town.Support);
    }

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
