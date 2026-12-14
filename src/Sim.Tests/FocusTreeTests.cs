using System.Text.Json;
using System.Text.Json.Nodes;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class FocusTreeTests
{
    private static SimState At(int year)
    {
        var s = SimulationTests.City();
        s.Week = (year - s.StartYear) * 52;
        s.Treasury = 20000;
        Assert.True(s.Focus.Enabled);
        return s;
    }

    private static void Step(SimState s, int weeks)
    {
        for (var i = 0; i < weeks; i++) { s.Focus.Step(s); s.Week++; }
    }

    private static void Run(SimState s, string id)
    {
        CommandHandler.Execute(s, new("focus", id));
        Step(s, s.Focus.Get(id).Weeks + 1);
        Assert.Contains(id, s.Focus.Completed);
    }

    [Fact]
    public void IzmirHasThreeBranchesOfSixFocuses()
    {
        var s = At(1600);
        var tree = s.Focus.All;
        Assert.Equal(26, tree.Count);
        Assert.Equal(7, tree.Count(f => f.Branch == "donem" && !f.Capstone && f.ToYear > 0));
        foreach (var branch in new[] { "liman", "iase", "lonca" })
        {
            Assert.Equal(6, tree.Count(f => f.Branch == branch));
            Assert.Single(tree, f => f.Branch == branch && f.Capstone);
        }
        var ids = tree.Select(f => f.Id).ToHashSet();
        Assert.All(tree, f => Assert.All(f.After.Concat(f.AnyOf).Concat(f.Excludes), r => Assert.Contains(r, ids)));
        foreach (var f in tree.SelectMany(f => f.Effects))
            if (f.Target.StartsWith("production:")) Assert.Contains(f.Target["production:".Length..], s.Defs.Goods.Keys);
        Assert.All(tree.SelectMany(f => f.Opinion.Keys), e => Assert.Contains(e, s.Defs.Estates.Keys));
    }

    [Fact]
    public void AFocusChargesOnceAndAppliesItsEffectsOnce()
    {
        var s = At(1600);
        CommandHandler.Execute(s, new("focus", "liman_iskele"));
        Assert.Equal(19600, s.Treasury);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("focus", "iase_ambar")));
        Step(s, 25);
        Assert.Empty(s.Focus.Completed);
        Assert.Equal(0, s.Focus.Opinion("tuccarlar"));
        Step(s, 5);
        Assert.Equal(["liman_iskele"], s.Focus.Completed);
        Assert.Single(s.Modifiers, m => m.Id.StartsWith("focus:liman_iskele"));
        Assert.Equal(1.05, s.Multiplier("trade"), 6);
        Assert.Equal(3, s.Focus.Opinion("tuccarlar"));
        Assert.Equal(-2, s.Focus.Opinion("koyluler"));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("focus", "liman_iskele")));
    }

    [Fact]
    public void PrerequisitesYearsAndTreasuryAreChecked()
    {
        var s = At(1600);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("focus", "liman_konsolos")));
        Run(s, "lonca_usta");
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("focus", "lonca_ipek")));
        s.Week = 10 * 52;
        s.Treasury = 100;
        Assert.Contains("Hazine", s.Focus.Blocker(s, s.Focus.Get("lonca_ipek")));
        s.Treasury = 5000;
        Run(s, "lonca_ipek");
    }

    [Fact]
    public void ExclusionsCloseTheOtherPath()
    {
        var s = At(1600);
        Run(s, "lonca_gedik");
        Run(s, "liman_iskele");
        Assert.Contains("dışlıyor", s.Focus.Blocker(s, s.Focus.Get("liman_konsolos")));

        var t = At(1600);
        Run(t, "liman_iskele");
        Run(t, "liman_konsolos");
        Run(t, "liman_venedik");
        Assert.NotNull(t.Focus.Blocker(t, t.Focus.Get("liman_hollanda")));
        Assert.Equal(1.10 * 1.0, t.Multiplier("route:venice"), 6);
        Assert.Equal(0.95, t.Multiplier("route:amsterdam"), 6);
    }

    [Fact]
    public void OnlyOneCapstoneCanBeTaken()
    {
        var s = At(1625);
        foreach (var id in new[] { "liman_iskele", "liman_kadirga", "liman_konsolos", "liman_hollanda", "liman_levant" }) Run(s, id);
        foreach (var id in new[] { "iase_ambar", "iase_narh", "iase_tarla" }) Run(s, id);
        Assert.Contains("dışlıyor", s.Focus.Blocker(s, s.Focus.Get("iase_ambari")));
        Assert.Equal(new Dictionary<string, int> { ["liman"] = 5, ["iase"] = 3 }, s.Focus.BranchCounts());
    }

    [Fact]
    public void CancellingKeepsTheFeeAndPausesTheAgenda()
    {
        var s = At(1600);
        CommandHandler.Execute(s, new("focus", "iase_ambar"));
        Step(s, 5);
        CommandHandler.Execute(s, new("focus", Choice: "cancel"));
        Assert.Null(s.Focus.Active);
        Assert.Equal(19700, s.Treasury);
        Assert.Contains("hafta sonra", s.Focus.Blocker(s, s.Focus.Get("iase_ambar")));
        Step(s, FocusTree.CancelCooldown);
        Assert.Null(s.Focus.Blocker(s, s.Focus.Get("iase_ambar")));
        Step(s, 30);
        Assert.Empty(s.Focus.Completed);
    }

    [Fact]
    public void ARunningFocusSurvivesASaveAndCompletesOnce()
    {
        var a = At(1600);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(a, new("focus", "iase_tarla")));
        Run(a, "iase_ambar");
        CommandHandler.Execute(a, new("focus", "iase_tarla"));
        Step(a, 20);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            Assert.Equal("iase_tarla", b.Focus.Active);
            Step(a, 40); Step(b, 40);
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
            Assert.Equal(2, b.Modifiers.Count(m => m.Id.StartsWith("focus:iase_tarla")));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void OlderSavesAndOtherCitiesHaveNoAgenda()
    {
        var s = At(1600);
        var node = JsonNode.Parse(JsonSerializer.Serialize(s, Definitions.Json))!.AsObject();
        node.Remove("focus");
        var old = JsonSerializer.Deserialize<SimState>(node.ToJsonString(), Definitions.Json)!;
        old.Defs = s.Defs;
        Assert.False(old.Focus.Enabled);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(old, new("focus", "liman_iskele")));
        Assert.Equal(0, old.Focus.Opinion("tuccarlar"));

        var other = FocusTree.Create("kudus_1600");
        Assert.False(other.Enabled);
        Assert.Empty(other.All);

        var off = At(1600);
        PoliticalLayer.Disable(off);
        Assert.False(off.Focus.Enabled);
    }

    [Theory]
    [InlineData("bursa_1600", "ipek")]
    [InlineData("selanik_1600", "cuha")]
    [InlineData("istanbul_1600", "payitaht")]
    public void EachStartingCityHasItsOwnBranch(string city, string branch)
    {
        var s = At(1625);
        s.CityId = city;
        s.Focus = FocusTree.Create(city);
        Assert.True(s.Focus.Enabled);
        var tree = s.Focus.All;
        var ids = tree.Select(f => f.Id).ToHashSet();
        Assert.Equal(ids.Count, tree.Count);
        Assert.DoesNotContain(tree, f => f.Branch == "liman");
        Assert.All(tree, f => Assert.All(f.After.Concat(f.AnyOf), r => Assert.Contains(r, ids)));
        foreach (var e in tree.SelectMany(f => f.Effects))
            if (e.Target.StartsWith("production:")) Assert.Contains(e.Target["production:".Length..], s.Defs.Goods.Keys);
        Assert.All(tree.SelectMany(f => f.Opinion.Keys), e => Assert.Contains(e, s.Defs.Estates.Keys));
        var own = tree.Where(f => f.Branch == branch).ToList();
        Assert.Single(own, f => f.Capstone);
        foreach (var f in own.OrderBy(f => f.Capstone)) Run(s, f.Id);
        Assert.Contains("dışlıyor", s.Focus.Blocker(s, s.Focus.Get("lonca_zanaat")));
        s.Reputation = 60;
        Assert.Equal(branch, Legacy.Decide(s)!.Id);
    }

    [Fact]
    public void PeriodFocusesOpenOnlyInTheirWindow()
    {
        var s = At(1630);
        var tobacco = s.Focus.Get("donem_tutun_sik");
        Assert.Contains("1633", s.Focus.Blocker(s, tobacco));
        s.Week = (1641 - s.StartYear) * 52;
        Assert.Contains("kapandı", s.Focus.Blocker(s, tobacco));
        s.Week = (1635 - s.StartYear) * 52;
        Run(s, "donem_tutun_goz");
        Assert.Contains("dışlıyor", s.Focus.Blocker(s, tobacco));
        Assert.Equal(1.10, s.Multiplier("production:tobacco"), 6);
        Assert.Equal(new Dictionary<string, int> { ["donem"] = 1 }, s.Focus.BranchCounts());
        Assert.Equal("siradan", Legacy.Decide(s)!.Id);
    }

    [Fact]
    public void AlternativeModeShiftsEachWindowOnceInsideTheCampaign()
    {
        var a = At(1600);
        a.EventMode = "alternative";
        a.HistoricalShiftYears = 5;
        Step(a, 1);
        var shifts = new Dictionary<string, int>(a.Focus.Shifts);
        Assert.Equal(7, shifts.Count);
        Assert.All(shifts, x => Assert.InRange(x.Value, -5, 5));
        Assert.InRange(shifts["donem_sekban"], 0, 5);
        Assert.InRange(shifts["donem_malikane"], -5, 0);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            Step(a, 60); Step(b, 60);
            Assert.Equal(shifts, b.Focus.Shifts);
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
        }
        finally { File.Delete(path); }
        var h = At(1600);
        Step(h, 5);
        Assert.Empty(h.Focus.Shifts);
    }
}
