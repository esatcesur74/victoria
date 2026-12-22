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
}
