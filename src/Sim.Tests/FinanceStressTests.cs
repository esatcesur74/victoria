using Sim.Cli;
using Sim.Core;
using Sim.Politics;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class FinanceStressTests
{
    [Fact]
    public void ClosedPersianRouteAndGuaranteeReconcileAfterReopening()
    {
        var s = SimulationTests.City();
        s.Week = 132;
        s.Treasury = 0;
        long Cash(string id) => s.Owners.Single(o => o.Id == id).Cash;
        s.Owners.Single(o => o.Id == "merchant").Cash = 5000;
        var foundation = Cash("vakif");
        var exporter = Cash("armenian");
        CommandHandler.Execute(s, new("term_credit", "vakif"));
        Assert.Equal(5000, s.Treasury);
        Assert.Equal(5375, s.Credit!.LenderClaim);
        s.Treasury -= 5000; // Controlled outlay outside the three houses.
        s.Week = 152;
        s.Cargoes.Add(new() { RouteId = "persia", OwnerId = "armenian", Export = true,
            Documented = true, GoodId = "cloth", Payment = 1000, Quantity = 20, ArrivalWeek = 156 });
        CommandHandler.Execute(s, new("discount_bills", "persia", 972, "merchant"));
        Assert.Equal(exporter + 972, Cash("armenian"));
        s.Week = 156;
        s.Features.Trade = false; // Settle arrivals without dispatching new cargo.
        new TradeSystem().Step(s);
        s.Features.Trade = true;
        Assert.Equal(1000, Assert.Single(s.Bills.Frozen).Face);
        Assert.Equal(0, BillBook.Capacity(s, "merchant"));
        s = s.Copy();
        s.Week = 157;
        TermCredit.CloseWeek(s);
        Assert.True(s.Credit!.Overdue);
        Assert.Equal(2500, s.Credit.GuarantorClaim);
        Assert.Equal(2875, s.Credit.LenderClaim);
        Assert.Equal(foundation - 2500, Cash("vakif"));
        Assert.Equal(1528, Cash("merchant"));
        using var ledger = new StringWriter();
        FinanceReport.Write(ledger, s);
        Assert.Contains("157,merchant,1528.00,0,0,1000,0,", ledger.ToString());

        s = s.Copy();
        s.Week = 676;
        s.Bills.Resume(s);
        s.Bills.Resume(s);
        Assert.Empty(s.Bills.Frozen);
        Assert.Equal(1000, s.Bills.Collected);
        Assert.Equal(2528, Cash("merchant"));
        Assert.Equal(1264, BillBook.Capacity(s, "merchant"));
        Assert.Equal(5375, s.Credit!.LenderClaim + s.Credit.GuarantorClaim);
        s.Treasury = 5375; // Recovery revenue.
        TermCredit.CloseWeek(s);
        Assert.Null(s.Credit);
        Assert.Equal(0, s.Treasury);
        Assert.Equal(375, Cash("vakif") - foundation);
        Assert.Equal(28, Cash("merchant") - 5000);
        Assert.Equal(972, Cash("armenian") - exporter);
    }
}
