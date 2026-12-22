using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

public class GovernanceFormTests
{
    [Fact]
    public void SavesWithoutAFormKeepTheProvincialRules()
    {
        var s = SimulationTests.City();
        var bursa = s.Cities["bursa"];
        var json = JsonSerializer.Serialize(bursa.Estates, Definitions.Json).Replace("\"governance\": \"eyalet\",", "");
        Assert.DoesNotContain("governance\"", json);
        var restored = JsonSerializer.Deserialize<LocalEstates>(json, Definitions.Json)!;
        Assert.Equal(GovernanceForm.Default, restored.Governance);
        // Values measured before POL-04 for the same decisions.
        Assert.Equal(-15 - 8, LocalEstates.Reaction("tuccarlar", bursa, "levy", 30));
        Assert.Equal(20, LocalEstates.Reaction("yeniceri", bursa, "levy", 20));
        Assert.Equal(285, bursa.Estates!.PatronagePrice("tuccarlar"));
    }

    [Fact]
    public void SameLevyAndPatronageCostDifferentlyUnderEachForm()
    {
        var s = SimulationTests.City();
        var bursa = s.Cities["bursa"];
        var results = new Dictionary<string, (double Levy, long Patronage)>();
        foreach (var form in GovernanceForm.All)
        {
            bursa.Estates!.Governance = form.Id;
            results[form.Id] = (bursa.Estates.Preview(bursa, "levy", 20), bursa.Estates.PatronagePrice("tuccarlar"));
        }
        Assert.True(results["cumhuriyet"].Levy > results["eyalet"].Levy);
        Assert.True(results["muhafiz"].Levy < results["eyalet"].Levy);
        Assert.Equal(428, results["muhafiz"].Patronage);
        Assert.Equal(200, results["cumhuriyet"].Patronage);
    }

    [Fact]
    public void GarrisonCommandWinsWhereProvincialSuppressionFails()
    {
        foreach (var (form, holds, open) in new[] { ("eyalet", false, true), ("muhafiz", true, true), ("cumhuriyet", false, false) })
        {
            var s = SimulationTests.City();
            var city = s.Cities["bursa"];
            city.Treasury = 5000;
            city.Estates!.Governance = form;
            city.Estates.Crisis = new() { Estate = "loncalar", Deadline = s.Week + 4 };
            Assert.Equal(holds, LocalCrisis.SuppressionHolds(city.Estates, "loncalar"));
            Assert.Equal(open, LocalCrisis.Options(s, city).Single(o => o.Id == "suppress").Blocker is null);
        }
    }

    [Fact]
    public void CouncilCanRequestAGarrisonCommandOnceEveryThreeYears()
    {
        var s = SimulationTests.City();
        var city = s.Cities["bursa"];
        city.Treasury = 2000;
        Assert.NotNull(GovernanceForm.ChangeBlocker(s, city, "cumhuriyet"));
        CommandHandler.Execute(s, new("city_governance", "bursa", Choice: "muhafiz"));
        Assert.Equal("muhafiz", city.Estates!.Governance);
        Assert.Equal(1200, city.Treasury);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("city_governance", "bursa", Choice: "eyalet")));
        s.Week = GovernanceForm.ChangeLock;
        city.Estates.Crisis = new() { Estate = "tuccarlar", Deadline = s.Week + 4 };
        Assert.Equal("Açık kriz varken yönetim değişmez.", GovernanceForm.ChangeBlocker(s, city, "eyalet"));
        city.Estates.Crisis = null;
        Assert.Null(GovernanceForm.ChangeBlocker(s, city, "eyalet"));
    }
}
