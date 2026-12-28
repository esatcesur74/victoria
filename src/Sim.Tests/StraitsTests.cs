using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Integration;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// The empty chest: who comes up the stairs, what each way out costs, and what is gone for good.
public class StraitsTests
{
    private static SimState Broke(string city = "lisbon_1600", ulong seed = 1)
    {
        var s = Started(city, seed);
        s.Treasury = 0;
        s.PublicPayrollArrears = 12_000;
        s.PayrollArrearsByJob["hamal"] = 12_000;
        s.ObligationArrears["dear_hands"] = 4_000;
        s.DeferredRemittance = 3_000;
        s.Straits.Deadline = s.Week + 5;
        return s;
    }

    private static SimState Started(string city, ulong seed)
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), seed);
        CommandHandler.Execute(s, new("construction_start"));
        s.Paused = false;
        return s;
    }

    private static void Answer(SimState s, string id) => CommandHandler.Execute(s, new("straits", Choice: id));

    [Fact]
    public void TheyComeAfterWeeksOfEmptinessAndNotBeforeTheHarvest()
    {
        var s = Started("lisbon_1600", 1);
        void Week() { s.Treasury = 0; s.PublicPayrollArrears = 9_000; s.Straits.Step(s); s.Week++; }
        s.Week = 52;
        for (var i = 0; i < Straits.AskAfter - 1; i++) Week();
        Assert.False(s.Straits.Pending(s));
        Week();
        Assert.True(s.Straits.Pending(s));

        s = Started("lisbon_1600", 1);
        s.Week = 52 + CityWorks.HarvestWeek - 8;
        while (CityWorks.WeeksToHarvest(s) > 1) Week();
        Assert.False(s.Straits.Pending(s));
    }

    [Fact]
    public void AFullChestNeverHearsThem()
    {
        var s = Started("lisbon_1600", 1);
        s.PublicPayrollArrears = 9_000;
        for (var i = 0; i < 30; i++) { s.Treasury = 20_000; s.Straits.Step(s); s.Week++; }
        Assert.False(s.Straits.Pending(s));
    }

    [Fact]
    public void HalfPayLastsAYearAndIsPaidForInTrade()
    {
        var s = Broke();
        s.Week = 60;
        s.Straits.Deadline = 65;
        s.Buildings.First(b => s.Defs.Buildings[b.DefId].PublicWorks).Employment["hamal"] = 400;
        var need = s.Works.WeeklyNeed(s);
        var trade = s.Multiplier("trade");
        Answer(s, "half");
        Assert.True(s.Works.WeeklyNeed(s) < need);
        Assert.Equal(Straits.HalfTrade, s.Multiplier("trade") / trade, 6);
        s.Week += Straits.HalfWeeks;
        Assert.Equal(1, s.Straits.Pay(s));
        Assert.Equal(1, s.Straits.Factor(s.Week, "trade"));
    }

    [Fact]
    public void SettlingHalvesWhatIsOwedAndCannotBeRepeatedSoon()
    {
        var s = Broke();
        Answer(s, "settle");
        Assert.Equal(8_000, s.PublicArrears, 3);
        Assert.Equal(6_000, s.PayrollArrearsByJob["hamal"], 3);
        // The merchants lose more than the smaller debt is worth to them.
        Assert.Contains(Prompts.All(Broke()).First(p => p.Key.StartsWith("straits:")).Options, o => o.Commands[0].Choice == "settle");
        Assert.True(EstateSystem.Target(s, "contratadores") < EstateSystem.Target(Broke(), "contratadores") - 5);
        s.Straits.Deadline = s.Week + 5;
        Assert.DoesNotContain(s.Straits.Answers(s), a => a.Id == "settle");
    }

    [Fact]
    public void WhatIsSoldStaysSoldAndIsNeverOfferedAgain()
    {
        var s = Broke();
        var before = s.Multiplier("production");
        Answer(s, "offices");
        Assert.True(s.Treasury > 0);
        Assert.Equal(.97, s.Multiplier("production") / before, 6);
        s.Straits.Deadline = s.Week + 5;
        Assert.DoesNotContain(s.Straits.Answers(s), a => a.Id == "offices");
        Assert.Throws<InvalidOperationException>(() => Answer(s, "offices"));
    }

    [Fact]
    public void TheCrownPaysEverythingAndAsksForMoreEveryYear()
    {
        var s = Broke();
        s.Straits.Sold = ["offices", "plate", "commons"];
        var call = s.Works.SovereignCall(s);
        Answer(s, "crown");
        Assert.Equal(0, s.PublicArrears);
        Assert.Equal(0, s.DeferredRemittance);
        Assert.InRange(s.Works.SovereignCall(s), (long)(call * 1.29), (long)(call * 1.31) + 1);
    }

    [Fact]
    public void TheCapitalThatTakesGrainCannotRaiseACall()
    {
        var s = Broke("izmir_1600");
        s.Straits.Sold = ["offices", "plate", "commons"];
        Assert.DoesNotContain(s.Straits.Answers(s), a => a.Id == "crown");
    }

    [Fact]
    public void SilenceCostsTheNameAndPaysNothing()
    {
        var s = Broke();
        var name = s.Reputation;
        s.Week = s.Straits.Deadline - 1;
        s.Straits.Step(s);
        Assert.False(s.Straits.Pending(s));
        Assert.Equal(name - 2, s.Reputation, 3);
        Assert.Empty(s.Straits.Sold);
        Assert.Equal(16_000, s.PublicArrears, 3);
    }

    [Theory]
    [InlineData("izmir_1600"), InlineData("venice_1600"), InlineData("amsterdam_1600"), InlineData("isfahan_1600"), InlineData("surat_1600"), InlineData("bursa_1600"), InlineData("selanik_1600"), InlineData("kahire_1600"), InlineData("istanbul_1600"), InlineData("london_1600"), InlineData("lisbon_1600"), InlineData("seville_1600"), InlineData("paris_1600"), InlineData("agra_1600"), InlineData("beijing_1600"), InlineData("osaka_1600"), InlineData("malacca_1600"), InlineData("manila_1600"), InlineData("timbuktu_1600"), InlineData("mexico_1600")]
    public void EveryWayOutIsFeltByTheEstatesInEveryCity(string city)
    {
        foreach (var way in Straits.Ways)
        {
            var s = Broke(city);
            s.Straits.Sold = way.Id is "commons" or "crown" ? ["offices", "plate"] : [];
            if (s.Straits.Choices(s).All(w => w.Id != way.Id)) { Assert.Contains(way.Id, new[] { "crown", "half" }); continue; } // No call to raise, no quay to pay for.
            Assert.NotEmpty(Echo.Of(s, new("straits", Choice: way.Id)));
            Assert.Contains(Prompts.All(s), p => p.Key.StartsWith("straits:") && p.Options.Any(o => o.Commands[0].Choice == way.Id));
            Answer(s, way.Id);
            Assert.False(s.Straits.Pending(s));
        }
    }

    [Fact]
    public void ASavedGameRemembersWhatWasSold()
    {
        var s = Broke();
        s.Straits.Sold = ["plate"];
        Answer(s, "commons");
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            var again = SaveGame.Read(s.Defs, path);
            Assert.Equal(["plate", "commons"], again.Straits.Sold);
            Assert.Equal(s.Straits.Next, again.Straits.Next);
        }
        finally { File.Delete(path); }
    }
}
