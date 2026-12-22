using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class PioneerTests
{
    [Theory]
    [InlineData(1000, true)]
    [InlineData(0, false)]
    public void OnlyScarceInputsCanRecoupTheEarlyCost(int demand, bool gain)
    {
        var s = SimulationTests.City();
        var town = s.Cities["bursa"];
        town.Innovation = new Technique { Reported = 0 };
        town.Treasury = 3000;
        town.WorkshopCapacity = 100;
        town.InputPerUnit = 1;
        town.Supply = 80;
        town.Goods[town.Material].Stock = 0;
        town.Goods[town.Product].Stock = 0;
        var normal = s.Copy().Cities["bursa"];
        town.TrainEarly(s);
        Assert.Throws<InvalidOperationException>(() => town.TrainEarly(s));
        Assert.Equal(300, normal.Treasury - town.Treasury);
        for (int i = 0; i < 17; i++, s.Week++)
            foreach (var c in new[] { town, normal })
            {
                c.Innovation!.Step(s);
                c.Produce("spring");
                c.ClearMarket(s, demand);
                c.SettleTaxes();
            }
        Assert.Equal(gain, town.Treasury > normal.Treasury);
    }
}
