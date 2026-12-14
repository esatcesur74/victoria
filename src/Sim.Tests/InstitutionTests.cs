using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

public class InstitutionTests
{
    // These tests cover the institutions themselves; objections are in InstitutionObjectionTests.
    private static SimState City()
    {
        var s = SimulationTests.City();
        foreach (var c in s.Cities.Values) if (c.Estates != null) c.Estates.Objections = false;
        return s;
    }

    [Fact]
    public void ReadinessMakesTheSameFoundationCheaperInIstanbulThanInSelanik()
    {
        var s = City();
        var vakif = Institution.AvarizVakfi;
        Assert.Equal(20, vakif.YearsEarly(s));
        Assert.Equal(1000, vakif.Cost(s, s.Cities["istanbul"].Estates!));
        Assert.Equal(1667, vakif.Cost(s, s.Cities["selanik"].Estates!));
        s.Week = (1620 - s.StartYear) * 52;
        Assert.Equal(500, vakif.Cost(s, s.Cities["istanbul"].Estates!));
    }

    [Fact]
    public void EarlyFoundationCalmsTheGarrisonButAngersTheUlemaForAYear()
    {
        var s = City();
        var early = s.Copy();
        foreach (var x in new[] { s, early })
        {
            var c = x.Cities["selanik"];
            c.Treasury = 3000;
            c.ServiceDebt = 1;
        }
        CommandHandler.Execute(early, new("city_institution", "selanik", Choice: "avariz_vakfi"));
        var adopter = early.Cities["selanik"];
        Assert.Equal(3000 - 1667, adopter.Treasury);
        foreach (var x in new[] { s, early })
            for (var i = 0; i < 20; i++, x.Week++) x.Cities["selanik"].Estates!.Step(x, x.Cities["selanik"]);
        var plain = s.Cities["selanik"].Estates!.Members;
        var founded = adopter.Estates!.Members;
        Assert.True(founded["yeniceri"].Satisfaction > plain["yeniceri"].Satisfaction + 9);
        Assert.True(founded["ulema"].Satisfaction < plain["ulema"].Satisfaction);
        Assert.Equal(3000 - 1667 - 20 * Institution.AvarizVakfi.Upkeep, adopter.Treasury);
        Assert.NotNull(Institution.AvarizVakfi.Blocker(early, adopter));
    }

    [Fact]
    public void MalikaneOpensOnlyTwentyYearsBeforeItsTimeAndHalvesMerchantTaxAnger()
    {
        var s = City();
        var bursa = s.Cities["bursa"];
        bursa.Treasury = 5000;
        Assert.Contains("1675", Institution.Malikane.Blocker(s, bursa));
        s.Week = (1695 - s.StartYear) * 52;
        var before = LocalEstates.Reaction("tuccarlar", bursa, "levy", 20);
        CommandHandler.Execute(s, new("city_institution", "bursa", Choice: "malikane"));
        Assert.Equal(5000 - 900, bursa.Treasury);
        Assert.Equal(before / 2 + 6, LocalEstates.Reaction("tuccarlar", bursa, "levy", 20));
        Assert.Equal(-8 - 6, LocalEstates.Reaction("loncalar", bursa, "levy", 20) + 4 * bursa.Expansions);
    }

    [Fact]
    public void FoundingLeavesTheBillRegistryAndIzmirAlone()
    {
        var s = City();
        s.Cities["istanbul"].Treasury = 5000;
        var bills = JsonSerializer.Serialize(s.Bills, Definitions.Json);
        var treasury = s.Treasury;
        CommandHandler.Execute(s, new("city_institution", "istanbul", Choice: "avariz_vakfi"));
        Assert.Equal(bills, JsonSerializer.Serialize(s.Bills, Definitions.Json));
        Assert.Equal(treasury, s.Treasury);
    }
}
