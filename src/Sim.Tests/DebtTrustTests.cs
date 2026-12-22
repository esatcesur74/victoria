using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// POL-47: trust after a debt closes, in part or in full.
public class DebtTrustTests
{
    private static readonly FiscalEvent Late = new("merchant-1625-1", "late", "merchant", "vakif", 2000, 8);

    [Fact]
    public void FullAndPartialClosuresRecoverDifferently()
    {
        var full = SimulationTests.City();
        full.Fiscal.React(full, Late);
        full.Fiscal.React(full, Late with { Kind = "settled", Collected = 2000 });
        var most = SimulationTests.City();
        most.Fiscal.React(most, Late);
        most.Fiscal.React(most, Late with { Kind = "written_off", Collected = 1400 });
        var little = SimulationTests.City();
        little.Fiscal.React(little, Late);
        little.Fiscal.React(little, Late with { Kind = "written_off", Collected = 400 });
        Assert.Equal(FiscalReactions.Settled, full.Fiscal.Opinion(full.Week, "tuccarlar"));
        Assert.Equal(FiscalReactions.SmallLoss, most.Fiscal.Opinion(most.Week, "tuccarlar"));
        Assert.Equal(FiscalReactions.WrittenOff, little.Fiscal.Opinion(little.Week, "tuccarlar"));
        Assert.Equal(0, full.Fiscal.Opinion(full.Week + 1 + FiscalReactions.SettledWeeks, "tuccarlar"));
    }

    [Fact]
    public void WhatTheGuarantorPaidIsNotALoss()
    {
        var s = SimulationTests.City();
        var e = Late with { Kind = "written_off", Collected = 500, GuarantorPaid = 1500 };
        Assert.Equal(0, e.Loss);
        s.Fiscal.React(s, e);
        Assert.Equal(FiscalReactions.Settled, s.Fiscal.Opinion(s.Week, "tuccarlar"));
        var partly = SimulationTests.City();
        partly.Fiscal.React(partly, Late with { Kind = "written_off", Collected = 0, GuarantorPaid = 1200 });
        Assert.Equal(FiscalReactions.SmallLoss, partly.Fiscal.Opinion(partly.Week, "tuccarlar"));
    }

    [Fact]
    public void AClosedDebtRewardsOnce()
    {
        var s = SimulationTests.City();
        var settled = Late with { Kind = "settled", Collected = 2000 };
        Assert.True(s.Fiscal.React(s, settled));
        Assert.False(s.Fiscal.React(s, settled));
        Assert.False(s.Fiscal.React(s, settled with { Kind = "written_off" }));
        Assert.Equal(FiscalReactions.Settled, s.Fiscal.Opinion(s.Week, "tuccarlar"));
        Assert.Single(s.Fiscal.Active);
    }
}
