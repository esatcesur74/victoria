using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// POL-40: one debt reported in stages, as the ledger is expected to send them.
public class FiscalStageTests
{
    private static readonly FiscalEvent Late = new("vakif-1620-1", "late", "vakif", "merchant", 2000, 6);

    [Fact]
    public void TwoStagesOfOneDebtAreAnsweredOnceEach()
    {
        var s = SimulationTests.City();
        Assert.True(s.Fiscal.React(s, Late));
        Assert.True(s.Fiscal.React(s, Late with { Kind = "partial", Collected = 1500 }));
        Assert.False(s.Fiscal.React(s, Late with { Kind = "partial", Collected = 1600 }));
        Assert.Equal(FiscalReactions.Late + FiscalReactions.PartialMost, s.Fiscal.Opinion(s.Week, "ulema"));
    }

    [Fact]
    public void PartialRecoveryIsMilderThanAFinalLoss()
    {
        var most = SimulationTests.City();
        most.Fiscal.React(most, Late with { Kind = "partial", Collected = 1500 });
        var little = SimulationTests.City();
        little.Fiscal.React(little, Late with { Kind = "partial", Collected = 300 });
        var lost = SimulationTests.City();
        lost.Fiscal.React(lost, Late with { Kind = "written_off", Collected = 300 });
        Assert.Equal(FiscalReactions.PartialMost, most.Fiscal.Opinion(most.Week, "ulema"));
        Assert.Equal(FiscalReactions.PartialLittle, little.Fiscal.Opinion(little.Week, "ulema"));
        Assert.Equal(FiscalReactions.WrittenOff, lost.Fiscal.Opinion(lost.Week, "ulema"));
        Assert.Equal(0, lost.Fiscal.Opinion(lost.Week + 1 + FiscalReactions.WrittenOffWeeks, "ulema"));
    }

    [Fact]
    public void AFinalLossReplacesEarlierMoodsAndClosesTheDebt()
    {
        var s = SimulationTests.City();
        s.Fiscal.React(s, Late);
        s.Fiscal.React(s, Late with { Kind = "partial", Collected = 300 });
        s.Fiscal.React(s, Late with { Kind = "written_off", Collected = 300 });
        Assert.Equal(FiscalReactions.WrittenOff, s.Fiscal.Opinion(s.Week, "ulema"));
        Assert.False(s.Fiscal.React(s, Late with { Kind = "guarantor_lost" }));
        // Another debt is unaffected.
        Assert.True(s.Fiscal.React(s, Late with { DebtId = "vakif-1620-2" }));
    }

    [Fact]
    public void StagesSurviveAReload()
    {
        var a = SimulationTests.City();
        a.Fiscal.React(a, Late);
        a.Fiscal.React(a, Late with { Kind = "written_off" });
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            Assert.False(b.Fiscal.React(b, Late with { Kind = "partial", Collected = 100 }));
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
        }
        finally { File.Delete(path); }
    }
}
