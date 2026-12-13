using Sim.Core;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class BillTests
{
    [Fact]
    public void RegistryRequiresActualCollectionsOnTwoRoutesAndRepricesNewAdvances()
    {
        var s = SimulationTests.City();
        var command = new PlayerCommand("bill_registry");
        var cargo = Shipment();
        cargo.Payee = "merchant";
        cargo.Payment = 5000;
        s.Bills.Mature(s, cargo);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, command));
        var other = Shipment();
        other.Payee = "vakif";
        other.RouteId = "india";
        s.Bills.Mature(s, other);
        s.Treasury = BillBook.RegistryCost - 1;
        Assert.False(s.Bills.CanRegister(s));
        s.Treasury++;
        s.Cargoes.Add(Shipment());
        CommandHandler.Execute(s, command);
        Assert.Equal(0, s.Treasury);
        s = s.Copy();
        Assert.Equal(15000, s.Bills.MandateLimit());
        s.Treasury = 10000;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, command));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("discount_bills", "persia", 972, "merchant")));
        CommandHandler.Execute(s, new("discount_bills", "persia", 976, "merchant"));
        Assert.Equal(976, s.Cargoes.Single().DiscountAdvance);
    }

    [Fact]
    public void TreasuryCanAssumeFrozenClaimsAndCollectOnlyWhenTheRouteReopens()
    {
        var s = SimulationTests.City();
        s.Week = 156;
        s.Bills.Frozen.AddRange([new("persia", "vakif", 600), new("persia", "vakif", 400),
            new("persia", "merchant", 200)]);
        var order = new PlayerCommand("purchase_claim", "persia", 800, "vakif");
        var holder = s.Owners.Single(o => o.Id == "vakif");
        var cash = holder.Cash;
        s.Treasury = 799;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, order));
        s.Treasury = 800;
        CommandHandler.Execute(s, order);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, order));
        Assert.Equal(cash + 800, holder.Cash);
        Assert.Equal(0, s.Bills.Pressure("ulema"));
        Assert.Equal(6, s.Bills.Pressure("tuccarlar"));
        s = s.Copy();
        s.Bills.Resume(s);
        Assert.Equal(0, s.Treasury);
        s.Week = 676;
        s.Bills.Resume(s);
        s.Bills.Resume(s);
        Assert.Equal(1000, s.Treasury);
        Assert.Equal(200, s.Bills.TreasuryRecovered - s.Bills.TreasuryPaid);
        Assert.Equal(cash + 800, s.Owners.Single(o => o.Id == "vakif").Cash);
    }

    [Fact]
    public void MandateSkipsOversizedBillsAndFundsEarliestAffordableMaturity()
    {
        var s = SimulationTests.City();
        s.Bills.Authorize(s, "persia", "merchant");
        s.Bills.Advanced = BillBook.Limit - 100;
        var later = Shipment();
        later.Payment = 100;
        var sooner = Shipment();
        sooner.Payment = 100;
        sooner.ArrivalWeek = 3;
        var large = Shipment();
        large.ArrivalWeek = 2;
        s.Cargoes.AddRange([later, sooner, large]);
        s.Bills.EndWeek(s);
        Assert.Equal("merchant", sooner.Payee);
        Assert.Equal("", later.Payee);
        Assert.Equal("", large.Payee);
        Assert.Equal(BillBook.Limit - 3, s.Bills.Advanced);
        Assert.Equal(97, BillBook.Outstanding(s, "merchant"));
    }

    [Fact]
    public void AllRoutesShareTheSameLenderLimitUntilSettlement()
    {
        var s = SimulationTests.City();
        s.Owners.Single(o => o.Id == "merchant").Cash = 2000;
        s.Cargoes.Add(Shipment());
        CommandHandler.Execute(s, new("discount_bills", "persia", 972, "merchant"));
        var second = Shipment();
        second.RouteId = "india";
        second.OwnerId = "rum_merchant";
        second.Payment = 200;
        s.Cargoes.Add(second);
        s = s.Copy();
        Assert.Equal(28, BillBook.Capacity(s, "merchant"));
        var route = s.Routes.Single(r => r.Id == "india");
        Assert.Null(BillBook.Quote(s, route));
        Assert.NotNull(BillBook.Quote(s, route, "vakif"));
        s.Week = 4;
        s.Features.Trade = false;
        new TradeSystem().Step(s);
        Assert.Equal(1014, BillBook.Capacity(s, "merchant"));
    }

    [Fact]
    public void PersianClosureFreezesOnlyTheExposedHolderUntilReopening()
    {
        var s = SimulationTests.City();
        s.Week = 3 * 52 - 4;
        var cargo = Shipment();
        cargo.ArrivalWeek += s.Week;
        s.Cargoes.Add(cargo);
        CommandHandler.Execute(s, new("discount_bills", "persia", 982, "vakif"));
        var cash = s.Owners.Single(o => o.Id == "vakif").Cash;
        s.Week += 4;
        new TradeSystem().Step(s);
        Assert.Single(s.Bills.Frozen);
        Assert.DoesNotContain(cargo, s.Cargoes);
        Assert.Equal(6, s.Bills.Pressure("ulema"));
        Assert.Equal(0, s.Bills.Pressure("tuccarlar"));
        var india = s.Routes.Single(r => r.Id == "india");
        Assert.False(BillBook.Available(s, india, "vakif"));
        Assert.True(BillBook.Available(s, india, "merchant"));
        s = s.Copy();
        s.Week = 13 * 52;
        s.Bills.Resume(s);
        s.Bills.Resume(s);
        Assert.Empty(s.Bills.Frozen);
        Assert.Equal(1000, s.Bills.Collected);
        Assert.Equal(cash + 1000, s.Owners.Single(o => o.Id == "vakif").Cash);
    }

    [Fact]
    public void MandateWaitsForCapitalAndStopsAtBudgetOrExpiry()
    {
        var s = SimulationTests.City();
        var order = new PlayerCommand("bill_mandate", "persia", Choice: "merchant");
        CommandHandler.Execute(s, order);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, order));
        s.Cargoes.Add(Shipment());
        var buyer = s.Owners.Single(o => o.Id == "merchant");
        buyer.Cash = 100;
        TradeSystem.Settle(s);
        Assert.Equal(0, s.Bills.Advanced);
        buyer.Cash = 10000;
        s = s.Copy();
        TradeSystem.Settle(s);
        Assert.Equal(972, s.Bills.Advanced);
        s.Bills.Advanced = BillBook.Limit - 1;
        s.Cargoes.Add(Shipment());
        s.Bills.EndWeek(s);
        Assert.Equal("", s.Cargoes.Last().Payee);
        s.Week = 52;
        s.Bills.Advanced = 0;
        s.Cargoes.Last().ArrivalWeek = 56;
        s.Bills.EndWeek(s);
        Assert.Equal("", s.Cargoes.Last().Payee);
        CommandHandler.Execute(s, order);
        Assert.Equal(104, s.Bills.Until);
    }

    [Fact]
    public void AssignmentMovesExistingFundsAndPaysOnlyTheHolderAfterReload()
    {
        var s = SimulationTests.City();
        s.Cargoes.Add(Shipment());
        var lender = s.Owners.Single(o => o.Id == "vakif");
        var seller = s.Owners.Single(o => o.Id == "armenian");
        var before = seller.Cash + lender.Cash;
        var command = new PlayerCommand("discount_bills", "persia", 982, "vakif");
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("discount_bills", "persia", 972, "vakif")));
        CommandHandler.Execute(s, command);
        Assert.Equal(before, seller.Cash + lender.Cash);
        Assert.Equal(982, s.Cargoes.Single().DiscountAdvance);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, command));
        s = s.Copy();
        s.Week = 4;
        s.Features.Trade = false;
        new TradeSystem().Step(s);
        new TradeSystem().Step(s);
        Assert.Equal(lender.Cash + 1000, s.Owners.Single(o => o.Id == "vakif").Cash);
        Assert.Equal(seller.Cash, s.Owners.Single(o => o.Id == "armenian").Cash);
    }

    private static Cargo Shipment() => new() { RouteId = "persia", OwnerId = "armenian",
        Export = true, Documented = true, GoodId = "cloth", Payment = 1000.9, Quantity = 20, ArrivalWeek = 4 };

    [Fact]
    public void QuotesRequireDocumentedFutureExportsAndUseWholePayments()
    {
        var s = SimulationTests.City();
        s.Cargoes.AddRange([Shipment(), Shipment(), Shipment(), Shipment(), Shipment()]);
        s.Cargoes[2].Export = false;
        s.Cargoes[3].Documented = false;
        s.Cargoes[4].ArrivalWeek = 0;
        s = s.Copy();
        var route = s.Routes.Single(r => r.Id == "persia");
        Assert.Equal(new BillQuote("persia", 2, 2000, 1944, 4), BillBook.Quote(s, route));
        s.Week = 4;
        Assert.Null(BillBook.Quote(s, route));
    }
}
