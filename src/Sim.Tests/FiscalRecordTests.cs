using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// ECO-35: permanent bill ids and the stage records the political layer (POL-40/47) reads.
public class FiscalRecordTests
{
    private static SimState Defaulted()
    {
        var s = SimulationTests.City();
        s.Buildings.Clear();
        s.Pops = [new() { Profession = "hamal", Size = 10 }];
        TermCredit.Sign(s, "vakif");
        s.Treasury = 0;
        s.Week = 25;
        TermCredit.CloseWeek(s);
        return s;
    }

    [Fact]
    public void BillsGetReproduciblePermanentIds()
    {
        var a = Defaulted();
        var b = Defaulted();
        Assert.Equal("vakif-1600-1", a.Credit!.Id);
        Assert.Equal(a.Credit.Id, b.Credit!.Id);
        Assert.Equal(1, a.CreditSequence);
        var legacy = new TermCredit { LenderId = "merchant", DueWeek = 80 };
        Assert.Equal("merchant-legacy-80", legacy.Key);
        Assert.Equal(legacy.Key, legacy.Key);
    }

    [Fact]
    public void DefaultWritesLateAndGuarantorAsTwoRecords()
    {
        var s = Defaulted();
        Assert.Equal(["late", "guarantor_lost"], s.FiscalRecords.Select(r => r.Kind));
        var late = s.FiscalRecords[0];
        var surety = s.FiscalRecords[1];
        Assert.Equal(("vakif-1600-1", "vakif", "merchant"), (late.DebtId, late.Lender, late.Guarantor));
        Assert.Equal(s.Credit!.LenderClaim + 2500, late.Amount);
        Assert.Equal(2500, surety.Amount);
        Assert.Equal(2500, surety.GuarantorPaid);
        Assert.Equal(0, late.WeeksLate);
    }

    [Fact]
    public void PartialCollectionIsRecordedOnceAndSurvivesALoad()
    {
        var s = Defaulted();
        var claim = s.Credit!.LenderClaim;
        s.Treasury = claim / 2;
        s.Week++;
        TermCredit.CloseWeek(s);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            var b = SaveGame.Read(s.Defs, path);
            foreach (var x in new[] { s, b })
            {
                x.Treasury = 100;
                x.Week++;
                TermCredit.CloseWeek(x);
            }
            Assert.Equal(JsonSerializer.Serialize(s.FiscalRecords, Definitions.Json), JsonSerializer.Serialize(b.FiscalRecords, Definitions.Json));
            var partial = Assert.Single(b.FiscalRecords, r => r.Kind == "partial");
            Assert.Equal(claim / 2, partial.Collected);
            Assert.Equal(1, partial.WeeksLate);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void FullRecoveryIsSettledWithTheSuretyNotCountedAsLoss()
    {
        var s = Defaulted();
        var lenderClaim = s.Credit!.LenderClaim;
        s.Treasury = 100000;
        s.Week++;
        TermCredit.CloseWeek(s);
        Assert.Null(s.Credit);
        var settled = Assert.Single(s.FiscalRecords, r => r.Kind == "settled");
        Assert.Equal(lenderClaim, settled.Collected);
        Assert.Equal(2500, settled.GuarantorPaid);
        Assert.Equal(settled.Amount, settled.Collected + settled.GuarantorPaid);
        Assert.DoesNotContain(s.FiscalRecords, r => r.Kind == "partial");
    }

    [Fact]
    public void ABillPaidOnTimeWritesNothing()
    {
        var s = SimulationTests.City();
        TermCredit.Sign(s, "merchant");
        s.Treasury = 100000;
        s.Week = s.Credit!.DueWeek - 1;
        TermCredit.CloseWeek(s);
        Assert.Null(s.Credit);
        Assert.Empty(s.FiscalRecords);
    }
}
