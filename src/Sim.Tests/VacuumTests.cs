using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// POL-79: temporary authority while the centre is cut off; the remittance is collected once.
public class VacuumTests
{
    private static SimState InVacuum()
    {
        var s = DynastyTests.Governed();
        s.Week = (1603 - s.StartYear) * 52;                              // I. Ahmed's accession year
        s.Treasury = 100_000;
        return s;
    }

    [Fact]
    public void AuthorityOnlyInTheWindowAndOnlyOnce()
    {
        var s = DynastyTests.Governed();
        Assert.Contains("yerinde", s.Vacuum.Blocker(s, "assume"));      // 1600: the reign before the start does not count
        s = InVacuum();
        Assert.True(Vacuum.Cut(s));
        CommandHandler.Execute(s, new("vacuum", Choice: "assume"));
        Assert.Equal(Vacuum.CourtOpinion, s.Vacuum.Opinion(s, "ulema"));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("vacuum", Choice: "assume")));
    }

    private static (SimState S, long Ordinary) Held()
    {
        var s = InVacuum();
        CommandHandler.Execute(s, new("vacuum", Choice: "assume"));
        s.Week += 51;
        var council = s.Council.Balance; var treasury = s.Treasury;
        FiscalObligations.CloseYear(s);
        Assert.True(s.Vacuum.Escrow > 0);
        Assert.Equal(council, s.Council.Balance);                        // nothing sent to the centre now
        Assert.Equal(treasury - s.Vacuum.Escrow, s.Treasury);
        return (s, s.Vacuum.Escrow);
    }

    [Fact]
    public void WhenTheCentreReturnsTheEscrowIsPaidOnceAndNeverChargedAgain()
    {
        var (s, escrow) = Held();
        FiscalObligations.CloseYear(s);                                  // a second close in the same year holds nothing more
        Assert.Equal(escrow, s.Vacuum.Escrow);
        s.Week++;                                                        // new year: the centre is back
        s.Vacuum.Step(s);
        Assert.False(s.Vacuum.Authority);
        Assert.True(s.Vacuum.Pending(s));
        s = s.Copy();
        var council = s.Council.Balance; var treasury = s.Treasury; var deferred = s.DeferredRemittance;
        CommandHandler.Execute(s, new("vacuum", Choice: "pay"));
        Assert.Equal(council + escrow, s.Council.Balance);
        Assert.Equal(treasury, s.Treasury);
        Assert.Equal(deferred, s.DeferredRemittance);
        Assert.Equal(0, s.Vacuum.Escrow);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("vacuum", Choice: "pay")));
    }

    [Fact]
    public void KeepingTheEscrowTurnsItIntoDeferredRemittanceNotASecondCharge()
    {
        var (s, escrow) = Held();
        s.Week++;
        s.Vacuum.Step(s);
        var treasury = s.Treasury; var deferred = s.DeferredRemittance; var council = s.Council.Balance;
        CommandHandler.Execute(s, new("vacuum", Choice: "keep"));
        Assert.Equal(treasury + escrow, s.Treasury);
        Assert.Equal(deferred + escrow, s.DeferredRemittance);
        Assert.Equal(council, s.Council.Balance);
    }

    [Fact]
    public void AnUnansweredSettlementPaysTheCentreWithoutTouchingTheTreasury()
    {
        var (s, escrow) = Held();
        s.Week++;
        s.Vacuum.Step(s);
        var treasury = s.Treasury; var council = s.Council.Balance;
        for (var i = 0; i < Vacuum.AnswerWeeks; i++) { s.Vacuum.Step(s); s.Week++; }
        Assert.False(s.Vacuum.Pending(s));
        Assert.Equal(treasury, s.Treasury);
        Assert.Equal(council + escrow, s.Council.Balance);
    }
}
