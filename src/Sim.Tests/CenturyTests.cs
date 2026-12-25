using Sim.Core;
using Sim.Data;
using Sim.Integration;
using Xunit;

namespace Sim.Tests;

public class CenturyTests
{
    private static SimState Late(string city, int year)
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), 1);
        CommandHandler.Execute(s, new("construction_start"));
        s.Week = (year - 1600) * 52;
        s.Pops[0].Size += 12_000;
        s.Treasury = 60_000;
        return s;
    }

    [Fact]
    public void ACardWaitsForItsOwnDecade()
    {
        var s = Late("izmir_1600", 1639);
        Assert.DoesNotContain(Century.Cards, c => c.When(s));
        s = Late("izmir_1600", 1665);
        Assert.True(Century.Cards.Single(c => c.Id == "c_comet").When(s));
        Assert.False(Century.Cards.Single(c => c.Id == "c_second").When(s));
    }

    [Fact]
    public void NoInkFreezesWhereItNeverSnows()
    {
        var winter = Century.Cards.Single(c => c.Id == "c_winter");
        Assert.True(winter.When(Late("izmir_1600", 1650)));
        Assert.False(winter.When(Late("manila_1600", 1650)));
        Assert.False(winter.When(Late("timbuktu_1600", 1650)));
    }

    [Fact]
    public void TheWeaversDoNotFleeIntoTheCityTheyFledFrom()
    {
        var weavers = Century.Cards.Single(c => c.Id == "c_refugees");
        Assert.True(weavers.When(Late("london_1600", 1686)));
        Assert.False(weavers.When(Late("paris_1600", 1686)));
    }
}
