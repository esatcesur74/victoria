using Sim.Data;
using Xunit;

namespace Sim.Tests;

// INT-02: city identity. A start may carry its own estates and must not trade with its own market.
public class CityIdentityTests
{
    private static string Copy(string city)
    {
        var src = Path.Combine(AppContext.BaseDirectory, "data");
        var dst = Path.Combine(Path.GetTempPath(), "int02-" + Guid.NewGuid().ToString("N"));
        foreach (var file in Directory.GetFiles(src, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(dst, Path.GetRelativePath(src, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
        if (Directory.Exists(Path.Combine(dst, "cities", city))) Directory.Delete(Path.Combine(dst, "cities", city), true);
        Directory.Move(Path.Combine(dst, "cities", "izmir_1600"), Path.Combine(dst, "cities", city));
        var json = Path.Combine(dst, "cities", city, "city.json");
        File.WriteAllText(json, File.ReadAllText(json).Replace("\"izmir_1600\"", $"\"{city}\""));
        return dst;
    }

    [Fact]
    public void IzmirKeepsTheSharedEstatesAndHasNoOwnMarket()
    {
        var d = SimulationTests.Data();
        Assert.Equal("", d.City.Market);
        Assert.Contains("ulema", d.Estates.Keys);
    }

    [Fact]
    public void ARouteToTheCitysOwnMarketIsRejected()
    {
        var root = Copy("venice_1600");
        var json = Path.Combine(root, "cities", "venice_1600", "city.json");
        File.WriteAllText(json, File.ReadAllText(json).Replace("\"jurisdiction\"", "\"market\": \"venice\", \"jurisdiction\""));
        var e = Assert.Throws<InvalidDataException>(() => Definitions.Load(root, "venice_1600"));
        Assert.Contains("own market: venice", e.Message);
    }

    [Fact]
    public void ACityEstateFileReplacesTheSharedList()
    {
        var root = Copy("test_1600");
        File.Copy(Path.Combine(root, "zumre.json"), Path.Combine(root, "cities", "test_1600", "zumre.json"));
        var shared = Definitions.Load(root, "test_1600");
        Assert.Contains("ulema", shared.Estates.Keys);
        var own = Path.Combine(root, "cities", "test_1600", "zumre.json");
        File.WriteAllText(own, File.ReadAllText(own).Replace("\"name\": \"Ulema\"", "\"name\": \"Yerel ulema\""));
        Assert.Equal("Yerel ulema", Definitions.Load(root, "test_1600").Estates["ulema"].Name);
        Assert.Equal("Ulema", SimulationTests.Data().Estates["ulema"].Name);
    }

    // INT-02 (balance/fixes-v1): the shared identity catalogue.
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
    [InlineData("london_1600","english","middlesex","london")]
    [InlineData("lisbon_1600","portuguese","estremadura","lisbon")]
    [InlineData("seville_1600","castilian","andalusia","seville")]
    [InlineData("paris_1600","french","ile_de_france","marseille")]
    [InlineData("agra_1600","mughal","hindustan","india")]
    [InlineData("beijing_1600","chinese","zhili","china")]
    [InlineData("osaka_1600","japanese","settsu","japan")]
    [InlineData("malacca_1600","portuguese","estado_da_india","malacca")]
    [InlineData("manila_1600","castilian","luzon","manila")]
    [InlineData("timbuktu_1600","moroccan","nijer","timbuktu")]
    [InlineData("mexico_1600","castilian","anahuac","mexico")]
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
