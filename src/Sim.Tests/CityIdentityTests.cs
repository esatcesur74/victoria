using Sim.Data;
using Xunit;

namespace Sim.Tests;

public class CityIdentityTests
{
    [Fact]
    public void ExistingStartAndItsRegionalCitiesHaveDistinctIdentities()
    {
        var s = SimulationTests.City();
        CityIdentity.Validate(s.Defs.City,"aydin",s.Cities.Keys);
        Assert.Throws<InvalidDataException>(() => CityIdentity.Validate(s.Defs.City,"aydin",["izmir"]));
        Assert.Throws<InvalidDataException>(() => CityIdentity.Validate(s.Defs.City,"gujarat",[]));
        Assert.Throws<InvalidDataException>(() => CityIdentity.Resolve("persia"));
    }

    [Theory]
    [InlineData("venice_1600","venetian","veneto","venice")]
    [InlineData("amsterdam_1600","dutch","holland","amsterdam")]
    [InlineData("isfahan_1600","safavid","central_iran","persia")]
    [InlineData("surat_1600","mughal","gujarat","india")]
    public void ForeignStartsRejectOwnMarketAndWrongJurisdiction(string id,string country,string region,string market)
    {
        var c = new CityDef { Id = id };
        Assert.Throws<InvalidDataException>(() => CityIdentity.Validate(c,region,[]));
        c.Jurisdiction = country;
        CityIdentity.Validate(c,region,[]);
        c.Routes.Add(new() { Id = "unknown" });
        Assert.Throws<InvalidDataException>(() => CityIdentity.Validate(c,region,[]));
        c.Routes.Clear();
        c.Routes.Add(new() { Id = market });
        Assert.Throws<InvalidDataException>(() => CityIdentity.Validate(c,region,[]));
    }
}
