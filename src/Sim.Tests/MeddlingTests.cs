using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// POL-66: foreign meddling, from the receiving and the sending side.
public class MeddlingTests
{
    private static SimState Made(ulong seed = 42)
    {
        var s = SimState.Create(SimulationTests.Data(), seed);
        CommandHandler.Execute(s, new("governor", "name", Choice: "Hasan Paşa"));
        CommandHandler.Execute(s, new("governor", "background", Choice: "medrese"));
        CommandHandler.Execute(s, new("governor", "confirm"));
        s.Treasury = 50_000;
        s.Reputation = 60;
        s.Household.Ties.Clear();
        foreach (var e in s.Estates.Values) e.Satisfaction = 60;
        return s;
    }

    private static void Weeks(SimState s, int weeks, Func<SimState, bool>? until = null)
    {
        for (var i = 0; i < weeks && !s.GameOver && !(until?.Invoke(s) ?? false); i++) { s.Meddling.Step(s); s.Week++; }
    }

    private static string Lowest(SimState s) => s.Estates.Keys.Order(StringComparer.Ordinal).First();

    private static Meddling.Scheme Plant(SimState s, string power = "balyos")
    {
        s.Meddling.Seeded = true;
        s.Meddling.Inbound = new() { Id = 1, Power = power, Estate = Lowest(s), Until = s.Week + Meddling.Weeks, Spotted = true, AnswerBy = s.Week + Meddling.AnswerWeeks };
        return s.Meddling.Inbound;
    }

    [Fact]
    public void AForeignPowerBacksTheUnhappiestEstateAndEmboldensItsPlot()
    {
        var s = Made();
        var weak = Lowest(s);
        s.Estates[weak].Satisfaction = 30;
        var state = s.Random.State;
        Weeks(s, 52 * 40, x => x.Meddling.Inbound != null);
        Assert.Equal(state, s.Random.State);
        var m = s.Meddling.Inbound!;
        Assert.Equal(weak, m.Estate);
        Assert.Contains(Meddling.For(s.CityId), p => p.Id == m.Power);
        Assert.Equal(-Meddling.Boldness, s.Meddling.Opinion(s.Week, weak));
        Assert.Equal(Meddling.PlotBoost, s.Meddling.Pace(s.Week, new() { Leader = "x", Supporters = [weak] }));
        Assert.Equal(1, s.Meddling.Pace(s.Week, new() { Leader = "x" }));
        Weeks(s, Meddling.Weeks + 1, x => x.Meddling.Inbound == null);
        Assert.Equal(0, s.Meddling.Opinion(s.Week, weak));
    }

    [Fact]
    public void ExpellingTheIntermediaryCostsStandingWithItsMasterAndAngersTheEstate()
    {
        var s = Made();
        var m = Plant(s);
        var standing = s.Diplomacy.InfluenceWith("venice");
        var card = Prompts.All(s).Single(p => p.Key == "meddle:1");
        Assert.Equal(3, card.Options.Length);
        Prompts.Take(s, card.Options[0]);
        Assert.Null(s.Meddling.Inbound);
        Assert.Equal(standing - Meddling.ExpelStanding, s.Diplomacy.InfluenceWith("venice"));
        Assert.Equal(-Meddling.ExpelOpinion, s.Meddling.Opinion(s.Week, m.Estate));
    }

    [Fact]
    public void ReportingWinsReputationAndCostsMoreStanding()
    {
        var s = Made();
        Plant(s, "felemenk");
        var standing = s.Diplomacy.InfluenceWith("amsterdam");
        CommandHandler.Execute(s, new("meddle", Choice: "report"));
        Assert.Equal(60 + Meddling.ReportReputation, s.Reputation);
        Assert.Equal(standing - Meddling.ReportStanding, s.Diplomacy.InfluenceWith("amsterdam"));
        Assert.Equal("Ortaya çıkmış bir yabancı müdahalesi yok.", s.Meddling.Blocker(s, "report"));
    }

    [Fact]
    public void TakingACutKeepsTheMoneyFlowingAndLeavesABribeTheInspectorCanFind()
    {
        var s = Made();
        var m = Plant(s);
        var purse = s.Household.Purse;
        CommandHandler.Execute(s, new("meddle", Choice: "cut"));
        Assert.Equal(purse + Meddling.Cut, s.Household.Purse);
        Assert.Same(m, s.Meddling.Inbound);
        Assert.DoesNotContain(Prompts.All(s), p => p.Key.StartsWith("meddle:"));
        Assert.Equal(1, s.Bribes.Hidden);
        s.Bribes.Expose(s);
        Assert.Equal(60 - Bribery.ExposureReputation, s.Reputation);
        Assert.Equal(1, s.Bribes.Strikes);
    }

    [Fact]
    public void SendingMoneyToTheRivalPortWeakensItWhileItLasts()
    {
        var s = Made(3);
        s.Meddling.Seeded = true;
        s.Meddling.Dice = new(3);
        var pull = s.Sakiz.Pull;
        var treasury = s.Treasury;
        CommandHandler.Execute(s, new("meddle", "out"));
        Assert.Equal(treasury - Meddling.OutCost, s.Treasury);
        Assert.Equal("Rakip limanda zaten bir aracın çalışıyor.", s.Meddling.OutBlocker(s));
        Weeks(s, Meddling.OutWeeks);
        if (s.Meddling.OutExposed == 0)
        {
            Assert.Equal(pull - Meddling.OutWeeks / Meddling.OutEvery, s.Sakiz.Pull);
            Assert.False(s.Meddling.Sending(s.Week));
            Assert.EndsWith("hafta boyunca yeni aracı bulunamaz.", s.Meddling.OutBlocker(s));
        }
        else Assert.Fail("seed 3 was caught; pick another");
    }

    [Fact]
    public void ACaughtIntermediaryCostsReputationAndStrengthensTheRivalAndCoverHalvesTheRisk()
    {
        int Caught(bool cover)
        {
            var n = 0;
            for (ulong seed = 1; seed <= 60; seed++)
            {
                var s = Made(seed);
                if (cover) s.Agents.Hired.Add("tercuman");
                s.Meddling.Seeded = true;
                s.Meddling.Dice = new(seed * 7919);
                s.Meddling.Meddle(s);
                var pull = s.Sakiz.Pull;
                for (var i = 0; i < Meddling.OutWeeks && s.Meddling.Sending(s.Week); i++)
                {
                    var before = s.Sakiz.Pull;
                    s.Meddling.Step(s);
                    if (s.Meddling.OutExposed > 0)
                    {
                        Assert.Equal(60 - Meddling.BlowbackReputation, s.Reputation);
                        Assert.Equal(before + Meddling.BlowbackPull, s.Sakiz.Pull);
                        Assert.Equal(s.Week + Meddling.OutCooldown, s.Meddling.OutBarredUntil);
                        n++;
                        break;
                    }
                    s.Week++;
                }
            }
            return n;
        }
        var bare = Caught(false);
        Assert.True(bare > 0);
        Assert.True(Caught(true) < bare);
    }

    [Fact]
    public void MeddlingSurvivesSaveAndLoad()
    {
        var s = Made();
        Plant(s);
        s.Meddling.Meddle(s);
        Weeks(s, 5);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            var b = SaveGame.Read(s.Defs, path);
            Assert.Equal(JsonSerializer.Serialize(s.Meddling, Definitions.Json), JsonSerializer.Serialize(b.Meddling, Definitions.Json));
        }
        finally { File.Delete(path); File.Delete(path + ".bak"); }
    }
}
