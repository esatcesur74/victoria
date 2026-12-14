using Sim.Cli;
using Sim.Core;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class FinancePolicyTests
{
    [Fact]
    public void MandatesRequireRealCargoAndFavorNewCounterpartiesUntilRegistration()
    {
        var s = SimulationTests.City();
        FinancePolicy.Manage(s);
        Assert.Empty(s.Bills.RouteId);
        s.Bills.ClearedRoutes.Add("persia");
        s.Cargoes.Add(new() { RouteId = "persia", OwnerId = "armenian", Quantity = 10,
            Payment = 1000, ArrivalWeek = 4, Documented = true, Export = true });
        s.Cargoes.Add(new() { RouteId = "india", OwnerId = "rum_merchant", Quantity = 10,
            Payment = 200, ArrivalWeek = 5, Documented = true, Export = true });
        FinancePolicy.Manage(s);
        Assert.Equal("india", s.Bills.RouteId);
        Assert.Equal("vakif", s.Bills.Lender);
        s = s.Copy();
        FinancePolicy.Manage(s);
        s.Bills.EndWeek(s);
        Assert.True(s.Bills.Advanced > 0);
        Assert.Empty(s.Cargoes[0].Payee);
        Assert.Equal("vakif", s.Cargoes[1].Payee);
    }

    [Fact]
    public void PublicArrearsAndThePayrollReserveTakePriorityOverARegistry()
    {
        var s = SimulationTests.City();
        s.Bills.Collected = BillBook.RequiredCollections;
        s.Bills.ClearedRoutes.UnionWith(["persia", "india"]);
        s.PublicPayrollArrears = 500;
        FinancePolicy.Manage(s);
        Assert.False(s.Bills.Registry);
        s.PublicPayrollArrears = 0;
        s.Treasury = BillBook.RegistryCost;
        FinancePolicy.Manage(s);
        Assert.False(s.Bills.Registry);
        s.Treasury = 100000;
        FinancePolicy.Manage(s);
        FinancePolicy.Manage(s);
        Assert.True(s.Bills.Registry);
        Assert.Equal(100000 - BillBook.RegistryCost, s.Treasury);
    }
}
