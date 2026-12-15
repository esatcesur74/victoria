using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class GovernorTests
{
    private static SimState Made(string background, params string[] traits)
    {
        var s = SimulationTests.City();
        s.Treasury = 10000;
        s.Reputation = 50;
        Assert.True(s.Governor.Enabled);
        CommandHandler.Execute(s, new("governor", "name", Choice: "Hasan Paşa"));
        CommandHandler.Execute(s, new("governor", "background", Choice: background));
        foreach (var t in traits) CommandHandler.Execute(s, new("governor", "add", Choice: t));
        CommandHandler.Execute(s, new("governor", "confirm", Choice: ""));
        return s;
    }

    [Fact]
    public void PointsFlawsAndTheBackgroundGateCreation()
    {
        var s = SimulationTests.City();
        var g = s.Governor;
        Assert.Equal("Önce bir köken seç.", g.Blocker(s, "confirm"));
        CommandHandler.Execute(s, new("governor", "add", Choice: "diplomat"));
        CommandHandler.Execute(s, new("governor", "add", Choice: "comert"));
        Assert.Equal(0, g.PointsLeft);
        Assert.NotNull(g.Blocker(s, "add", "dindar"));
        CommandHandler.Execute(s, new("governor", "add", Choice: "huysuz"));
        Assert.Equal(1, g.PointsLeft);
        Assert.Equal($"En çok {Governor.MaxFlaws} kusur seçilebilir.", g.Blocker(s, "add", "savurgan"));
        CommandHandler.Execute(s, new("governor", "add", Choice: "dindar"));
        Assert.Equal("Önce kusurun karşıladığı özelliği çıkar.", g.Blocker(s, "remove", "huysuz"));
        Assert.NotNull(g.Blocker(s, "add", "sozunun_eri"));
        CommandHandler.Execute(s, new("governor", "background", Choice: "medrese"));
        CommandHandler.Execute(s, new("governor", "confirm", Choice: ""));
        Assert.Equal("Vali zaten göreve başladı.", g.Blocker(s, "add", "gozupek"));
        var late = SimulationTests.City();
        late.Week = Governor.SetupWeeks;
        Assert.Equal("Vali yalnız ilk ay içinde oluşturulabilir.", late.Governor.Blocker(late, "background", "medrese"));
    }

    [Fact]
    public void TraitsAddOpinionModifiersAndStanceOnce()
    {
        var s = Made("tuccar_ailesi", "diplomat", "tuccar_dostu");
        Assert.Equal(5, s.Governor.Opinion(s, "tuccarlar"));
        Assert.Equal(-2 + 2 - 2, s.Governor.Opinion(s, "ulema") + s.Governor.Opinion(s, "loncalar"));
        s.Governor.Step(s);
        s.Governor.Step(s);
        Assert.Equal(1.03 * 1.04, s.Multiplier("trade"), 9);
        Assert.Equal(2, s.Modifiers.Count(m => m.Id.StartsWith("governor:")));
        var plain = SimulationTests.City();
        Assert.Equal(Diplomacy.Standing(plain, "venice") + 5, Diplomacy.Standing(s, "venice"));
    }

    [Fact]
    public void ThriftShortensSpendingAndCleverAgendasRunFaster()
    {
        var thrifty = Made("medrese", "hesapli", "comert");
        Assert.Equal((long)Math.Round(Stewardship.Cost * .85), thrifty.Steward.Price(thrifty, "tuccarlar"));
        var quick = Made("medrese", "isbilir", "comert");
        var f = quick.Focus.All.First(x => quick.Focus.Blocker(quick, x) == null);
        CommandHandler.Execute(quick, new("focus", f.Id));
        Assert.Equal((int)Math.Round(f.Weeks * .85), quick.Focus.DoneWeek - quick.Week);
        var spender = Made("medrese", "savurgan", "comert", "dindar", "halk_adami");
        Assert.Equal((long)Math.Round(Stewardship.Cost * 1.15), spender.Steward.Price(spender, "tuccarlar"));
    }

    [Fact]
    public void BackgroundReputationIsPaidOnceAndBribesCostYearly()
    {
        var s = Made("enderun", "comert", "rusvetci", "dindar", "halk_adami");
        Assert.Equal(60, s.Reputation);
        for (var i = 0; i < 52; i++) { s.Governor.Step(s); s.Week++; }
        Assert.Equal(58, s.Reputation);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            var b = SaveGame.Read(s.Defs, path);
            Assert.Equal(58, b.Reputation);
            for (var i = 0; i < 10; i++) { s.Governor.Step(s); s.Week++; b.Governor.Step(b); b.Week++; }
            Assert.Equal(JsonSerializer.Serialize(s, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void EarnedTraitsArriveOnceFromPlay()
    {
        var s = Made("sipahi", "comert");
        s.Pledge.Id = "pay"; s.Pledge.Result = "kept";
        s.Governor.Mediations = 5;
        s.War.Paid = 5;
        var rep = s.Reputation;
        s.Governor.Step(s);
        s.Governor.Step(s);
        Assert.Equal(["sozunun_eri", "savas_gazisi", "arabulucu"], s.Governor.Gained);
        Assert.Equal(rep + 3, s.Reputation);
        Assert.Equal(2 + 1 + 4, s.Governor.Opinion(s, "yeniceri"));
        Assert.Single(s.Notifications, n => n.Contains("Savaş gazisi"));
    }

    [Fact]
    public void WithoutACharacterOrInOlderSavesNothingChanges()
    {
        var s = SimulationTests.City();
        s.Governor.Step(s);
        Assert.Equal(0, s.Governor.Opinion(s, "ulema"));
        Assert.Equal(Stewardship.Cost, s.Steward.Price(s, "tuccarlar"));
        Assert.DoesNotContain(s.Modifiers, m => m.Id.StartsWith("governor:"));
        var made = Made("levent", "gozupek");
        PoliticalLayer.Disable(made);
        Assert.DoesNotContain(made.Modifiers, m => m.Id.StartsWith("governor:"));
        Assert.All(Governor.Catalogue.SelectMany(t => (IEnumerable<string>?)t.Opinion?.Keys ?? []), e => Assert.Contains(e, s.Defs.Estates.Keys));
    }
}
