using System.Text.Json;
using System.Text.Json.Nodes;
using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Events;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class ObligationTests
{
    [Fact]
    public void UnfundedEnforcementIsRecordedAndPaidAfterRevenueArrives()
    {
        var s = SimulationTests.City(); s.Treasury = 3;
        CommandHandler.Execute(s, new("enforcement", "memnu_meta", Choice: "strict"));
        new RuleSystem().Step(s);
        Assert.Equal(0, s.Treasury);
        Assert.Equal(37, s.ObligationArrears.Values.Sum());
        s.AddTreasury(100);
        new RuleSystem().Step(s);
        Assert.Empty(s.ObligationArrears);
        Assert.Equal(23, s.Treasury);
    }

    [Fact]
    public void RebuildingRetainsFractionalDebtAfterWorkEnds()
    {
        var s = SimulationTests.City(); s.Treasury = 2; s.TreasuryRemainder = -.25;
        s.RebuildingUntil = 1; s.RebuildingWeeklyCost = 10.5;
        FiscalObligations.Weekly(s);
        Assert.Equal(0, s.Treasury);
        Assert.Equal(0, s.TreasuryRemainder);
        Assert.Equal(8.75, s.ObligationArrears["rebuilding"]);
        s.Week = 1; s.AddTreasury(10); FiscalObligations.Repay(s);
        Assert.Empty(s.ObligationArrears);
        Assert.Equal(1.25, s.Treasury + s.TreasuryRemainder);
    }

    [Fact]
    public void ProcurementCannotOverdrawAndRetainsUnpaidSubsidy()
    {
        var s = SimulationTests.City(); s.Treasury = 1;
        s.Pops.Clear(); s.Pops.Add(new() { Profession = "asker", Size = 100 });
        var b = s.Buildings.First(); s.Buildings.Clear(); s.Buildings.Add(b);
        b.TaxExemptUntil = 100; b.Outputs = new() { ["wheat"] = 100 };
        s.Market["wheat"].Price = 100; s.Policies.SubsidizeProcurement = true;
        new TaxSystem().Step(s);
        Assert.Equal(0, s.Treasury);
        Assert.True(s.ObligationArrears["procurement"] > 0);
        var due = s.ObligationArrears["procurement"];
        s.AddTreasury(100); FiscalObligations.Repay(s);
        Assert.Empty(s.ObligationArrears);
        Assert.Equal(100 - due, s.Treasury + s.TreasuryRemainder, 8);
    }

    [Fact]
    public void EventCostsUseTheSameUnpaidLedger()
    {
        var s = SimulationTests.City(); s.Treasury = 3;
        CommandHandler.Execute(s, new("enforcement", "memnu_meta", Choice: "strict"));
        using var effect = JsonDocument.Parse("{\"treasury\":-10.5}");
        EventEngine.Apply(s, effect.RootElement);
        Assert.Equal(0, s.Treasury);
        Assert.Equal(7.5, s.ObligationArrears["event"]);
    }

    [Fact]
    public void FiscalDebtHasTheExistingPayrollConsequences()
    {
        var payroll = SimulationTests.City(); payroll.PublicPayrollArrears = 10000;
        var obligation = SimulationTests.City(); obligation.ObligationArrears["rebuilding"] = 10000;
        foreach (var s in new[] { payroll, obligation })
        {
            FiscalObligations.Recover(s, 4);
            new EstateSystem().Step(s); s.Week = 155; new GovernanceSystem().Step(s);
        }
        Assert.Equal(payroll.Reputation, obligation.Reputation);
        Assert.Equal(payroll.Dismissed, obligation.Dismissed);
        foreach (var id in payroll.Estates.Keys)
            Assert.Equal(payroll.Estates[id].Satisfaction, obligation.Estates[id].Satisfaction);
    }

    [Fact]
    public void SaveRoundTripRetainsDebtAndOwnerFractionsAndOldSaveDefaults()
    {
        var s = SimulationTests.City(); s.ObligationArrears["rebuilding"] = 12.5;
        s.Owners.First().MoneyRemainder = .75;
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            SaveGame.Write(s, path); var loaded = SaveGame.Read(s.Defs, path);
            Assert.Equal(12.5, loaded.ObligationArrears["rebuilding"]);
            Assert.Equal(.75, loaded.Owners.First().MoneyRemainder);
            var json = JsonNode.Parse(File.ReadAllText(path))!;
            json["state"]!.AsObject().Remove("obligation_arrears");
            foreach (var owner in json["state"]!["owners"]!.AsArray()) owner!.AsObject().Remove("money_remainder");
            File.WriteAllText(path, json.ToJsonString()); loaded = SaveGame.Read(s.Defs, path);
            Assert.Empty(loaded.ObligationArrears);
            Assert.All(loaded.Owners, owner => Assert.Equal(0, owner.MoneyRemainder));
        }
        finally { File.Delete(path); }
    }
}
