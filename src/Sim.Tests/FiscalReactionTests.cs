using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// Sample events stand in for the ledger until INT connects it.
public class FiscalReactionTests
{
    private static SimState City()
    {
        var s = SimulationTests.City();
        Assert.True(s.Fiscal.Enabled);
        return s;
    }

    [Fact]
    public void ALatePaymentAngersTheLenderForHalfAYear()
    {
        var s = City();
        Assert.True(s.Fiscal.React(s, new("loan-1", "late", "vakif", "merchant", 1000, 4)));
        Assert.Equal(FiscalReactions.Late, s.Fiscal.Opinion(s.Week, "ulema"));
        Assert.Equal(0, s.Fiscal.Opinion(s.Week, "tuccarlar"));
        Assert.Equal(0, s.Fiscal.Opinion(s.Week + 1 + FiscalReactions.LateWeeks, "ulema"));
        var big = City();
        big.Fiscal.React(big, new("loan-2", "late", "merchant", "vakif", 1000, 20));
        Assert.Equal(FiscalReactions.VeryLate, big.Fiscal.Opinion(big.Week, "tuccarlar"));
    }

    [Fact]
    public void LosingAGuarantorHitsItAndTightensCredit()
    {
        var s = City();
        s.Fiscal.React(s, new("loan-1", "guarantor_lost", "merchant", "vakif", 2500, 0));
        Assert.Equal(FiscalReactions.Lost, s.Fiscal.Opinion(s.Week, "ulema"));
        Assert.Equal(FiscalReactions.Tightening, s.Fiscal.Opinion(s.Week, "tuccarlar"));
        Assert.Equal(0, s.Fiscal.Opinion(s.Week + 1 + FiscalReactions.LostWeeks, "ulema"));
    }

    [Fact]
    public void TheSameDebtIsAnsweredOnce()
    {
        var s = City();
        var e = new FiscalEvent("loan-1", "late", "vakif", "merchant", 1000, 4);
        Assert.True(s.Fiscal.React(s, e));
        Assert.False(s.Fiscal.React(s, e with { WeeksLate = 9 }));
        Assert.Equal(FiscalReactions.Late, s.Fiscal.Opinion(s.Week, "ulema"));
        // A different debt, or the guarantor leaving on the same debt, is a new event.
        Assert.True(s.Fiscal.React(s, e with { DebtId = "loan-2" }));
        Assert.True(s.Fiscal.React(s, e with { Kind = "guarantor_lost", Guarantor = "vakif" }));
        Assert.Equal(FiscalReactions.Floor, s.Fiscal.Opinion(s.Week, "ulema"));
    }

    [Fact]
    public void ReloadingRemembersAnsweredDebts()
    {
        var a = City();
        a.Fiscal.React(a, new("loan-1", "late", "vakif", "merchant", 1000, 4));
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            Assert.False(b.Fiscal.React(b, new("loan-1", "late", "vakif", "merchant", 1000, 4)));
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void TheEventIsReadOnlyAndOlderSavesIgnoreIt()
    {
        Assert.All(typeof(FiscalEvent).GetProperties().Where(p => p.CanWrite), p =>
            Assert.Contains(p.SetMethod!.ReturnParameter.GetRequiredCustomModifiers(), m => m.Name == "IsExternalInit"));
        var s = City();
        var treasury = s.Treasury;
        s.Fiscal.Enabled = false;
        Assert.False(s.Fiscal.React(s, new("loan-1", "late", "vakif", "merchant", 1000, 4)));
        Assert.Equal(treasury, s.Treasury);
        Assert.Empty(s.Fiscal.Seen);
    }
}
