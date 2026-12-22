using Sim.Core;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class MandateTests
{
    [Fact]
    public void CrisisStopsStandingOrdersButAllowsManualDiscount()
    {
        var s = SimulationTests.City();
        s.Network.SetOrder(s, new("city_order", "bursa", 500, "buy"));
        var goods = s.Cities["bursa"].Goods["silk_cloth"];
        goods.Stock = 100;
        goods.Price = 40;
        s.Bills.Authorize(s, "persia", "merchant");
        s.Cargoes.Add(new() { RouteId = "persia", OwnerId = "armenian", Export = true, Documented = true,
            GoodId = "cloth", Payment = 1000.9, Quantity = 20, ArrivalWeek = 4 });
        s.PublicPayrollArrears = 1;
        s.Network.Supply(s);
        s.Bills.EndWeek(s);
        Assert.Empty(s.Network.Shipments);
        Assert.Equal("", s.Cargoes.Single().Payee);
        CommandHandler.Execute(s, new("discount_bills", "persia", 972, "merchant"));
        Assert.Equal("merchant", s.Cargoes.Single().Payee);
        s.PublicPayrollArrears = 0;
        s.Network.WeeklyLimit = 80;
        s.Network.Supply(s);
        Assert.Empty(s.Network.Shipments);
        s.Week++;
        s = s.Copy();
        s.Network.Supply(s);
        Assert.Equal(80, s.Network.Orders["bursa"].Spent);
        Assert.Equal(0, s.Network.Remaining(s));
    }
}
