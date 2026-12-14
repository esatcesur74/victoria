using Sim.Cli;
using Sim.Core;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class FinancePolicyTests
{
    [Fact]
    public void QuarterlyExposureSeparatesGuarantorFromFrozenHolderAndBorrower()
    {
        var s = SimulationTests.City();
        CommandHandler.Execute(s, new("term_credit", "vakif"));
        s.Bills.Frozen.Add(new("persia", "merchant", 750));
        using var output = new StringWriter(new System.Globalization.CultureInfo("tr-TR"));
        FinanceReport.Write(output, s);
        var rows = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split(',')).ToArray();
        Assert.Equal(2, rows.Length);
        Assert.All(rows, row => Assert.Equal(FinanceReport.Header.Split(',').Length, row.Length));
        Assert.Equal("merchant", rows[0][1]);
        Assert.Equal("2500", rows[0][3]);
        Assert.Equal("750", rows[0][5]);
        Assert.Equal("0", rows[0][6]);
        Assert.Equal("0", rows[0][9]);
        Assert.Equal("5375", rows[1][9]);
        Assert.Equal("0.150000", rows[1][8]);
    }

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
