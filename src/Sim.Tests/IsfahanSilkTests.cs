using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class IsfahanSilkTests
{
    [Fact]
    public void DroughtFavorsImportsUntilTheCaravanIsInterrupted()
    {
        Assert.Equal(380, IsfahanSilk.Source(10,false,false).Total);
        Assert.Equal(460, IsfahanSilk.Source(10,true,false).Total);
        Assert.Equal(520, IsfahanSilk.Source(10,true,true).Total);
        var mixed = IsfahanSilk.Source(20,true,true);
        Assert.Equal(14, mixed.Delivered);
        Assert.Equal(772, mixed.Total);
        Assert.Equal(100, mixed.Caravan);
        Assert.Equal(180, mixed.Water);
        Assert.Throws<ArgumentOutOfRangeException>(() => IsfahanSilk.Source(0,false,false));
    }
}
