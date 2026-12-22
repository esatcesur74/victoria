using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class DiplomaticStanceTests
{
    private static SimState At(int year)
    {
        var s = SimulationTests.City();
        s.Week = (year - s.StartYear) * 52;
        s.Treasury = 20000;
        s.Diplomacy.Envoys = false;
        return s;
    }

    private static void Run(SimState s, string id)
    {
        CommandHandler.Execute(s, new("focus", id));
        for (var i = 0; i <= s.Focus.Get(id).Weeks; i++) { s.Focus.Step(s); s.Week++; }
        Assert.Contains(id, s.Focus.Completed);
    }

    [Fact]
    public void LeaningTowardVeniceMovesBothPartnersOnce()
    {
        var s = At(1610);
        var venice = s.Diplomacy.InfluenceWith("venice");
        var dutch = s.Diplomacy.InfluenceWith("amsterdam");
        Run(s, "liman_iskele");
        Run(s, "liman_konsolos");
        Assert.Equal(venice + 5, Diplomacy.Standing(s, "venice"));
        Run(s, "liman_venedik");
        Assert.Equal(17, s.Focus.Stance("venice"));
        Assert.Equal(-3, s.Focus.Stance("amsterdam"));
        Assert.Equal("dost", s.Focus.StanceLabel("venice"));
        Assert.Equal("tarafsız", s.Focus.StanceLabel("amsterdam"));
        Assert.Equal(venice + 17, Diplomacy.Standing(s, "venice"));
        Assert.Equal(dutch - 3, Diplomacy.Standing(s, "amsterdam"));
        // The stance is never written into the stored influence.
        Assert.Equal(venice, s.Diplomacy.InfluenceWith("venice"));
        Assert.Equal(dutch, s.Diplomacy.InfluenceWith("amsterdam"));
        Assert.Contains(s.Notifications, n => n.Contains("Venedik artık İzmir'e dost"));
    }

    [Fact]
    public void TheStanceChangesWhatAPartnerDecides()
    {
        var s = At(1646);
        s.Diplomacy.Adjust("venice", 42 - s.Diplomacy.InfluenceWith("venice"));
        var before = Counterparts.View(s, "venice", "grain_license", true, 60, 50);
        Assert.Equal("offer", Counterparts.Decide(before).Choice);
        Run(s, "donem_girit");
        Assert.Equal("rakip", s.Focus.StanceLabel("venice"));
        var after = Counterparts.View(s, "venice", "grain_license", true, 60, 50);
        Assert.Equal(27, after.Influence);
        Assert.Equal("refuse", Counterparts.Decide(after).Choice);
        Assert.False(s.Diplomacy.CanOffer(s, "venice"));
        Assert.Equal(42, s.Diplomacy.InfluenceWith("venice"));
    }

    [Fact]
    public void ClosedGuildsCoolBothPartnersAndTheStanceSurvivesASave()
    {
        var a = At(1625);
        Run(a, "lonca_gedik");
        Run(a, "lonca_usta");
        Run(a, "lonca_boyahane");
        Run(a, "lonca_ipek");
        Run(a, "lonca_esnaf");
        Run(a, "lonca_zanaat");
        Assert.Equal(-10, a.Focus.Stance("amsterdam"));
        Assert.Equal("rakip", a.Focus.StanceLabel("amsterdam"));
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            Assert.Equal(-10, b.Focus.Stance("amsterdam"));
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
        }
        finally { File.Delete(path); }
        PoliticalLayer.Disable(a);
        Assert.Equal(0, a.Focus.Stance("amsterdam"));
        Assert.Equal(a.Diplomacy.InfluenceWith("amsterdam"), Diplomacy.Standing(a, "amsterdam"));
    }
}
