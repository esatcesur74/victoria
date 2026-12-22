using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class CartelMarketTests
{
    [Fact]
    public void UndercuttingAndEntryReduceCartelShare()
    {
        var a = new Seller("a",60,6,9,true);
        var b = a with { House="b" };
        var fixedPrice = CartelMarket.Clear(100,12,a,b);
        Assert.Equal(600,fixedPrice.Sum(x => x.Margin));
        var split = CartelMarket.Clear(100,12,a,b with { Member=false });
        Assert.Equal(.4m,split.Single(x => x.House == "a").Share);
        Assert.Equal(420,split.Sum(x => x.Margin));
        var entry = CartelMarket.Clear(100,12,a,b,new Seller("c",80,7,8,false));
        Assert.Equal(.8m,entry[0].Share);
        Assert.Equal(100,entry.Sum(x => x.Units));
        Assert.Equal(1m,entry.Sum(x => x.Share));
        Assert.Equal(200,entry.Sum(x => x.Margin));
    }
}
