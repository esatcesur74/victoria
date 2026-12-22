using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// POL-74: schools from the endowment's own income; the income is never counted twice.
public class EndowmentTests
{
    [Fact]
    public void TheEndowmentPaysTheSchoolAndTheTreasuryOnlyTheSponsorship()
    {
        var s = SimulationTests.City();
        var v = Endowments.Endowment(s)!;
        var cash = v.Cash; var treasury = s.Treasury;
        CommandHandler.Execute(s, new("endow", Choice: "found"));
        Assert.Equal(cash - Endowments.FoundCost, v.Cash);
        Assert.Equal(treasury - Endowments.Sponsor, s.Treasury);
        Assert.Equal(1, s.Schools.Schools);
        Assert.True(s.Schools.Access(s) > 0);
        Assert.Equal(Endowments.FaithOpinion, s.Schools.Opinion(s, "ulema"));
        Assert.Equal(Endowments.PoorOpinion, s.Schools.Opinion(s, WarFinance.RolesOf(s).Poor));
        Assert.Equal(0, s.Schools.Opinion(s, "tuccarlar"));
    }

    [Fact]
    public void TheYearlyUpkeepIsChargedOnceEvenAfterReload()
    {
        var s = SimulationTests.City();
        CommandHandler.Execute(s, new("endow", Choice: "found"));
        CommandHandler.Execute(s, new("endow", Choice: "found"));
        var v = Endowments.Endowment(s)!;
        s.Week = Endowments.UpkeepWeek;
        var cash = v.Cash; var treasury = s.Treasury;
        s.Schools.Step(s);
        Assert.Equal(cash - 2 * Endowments.Upkeep, v.Cash);
        s = s.Copy();
        v = Endowments.Endowment(s)!;
        s.Schools.Step(s);                                               // same week after loading
        Assert.Equal(cash - 2 * Endowments.Upkeep, v.Cash);
        Assert.Equal(treasury, s.Treasury);                           // the treasury never pays upkeep
        Assert.Equal(Endowments.FoundCost * 2 + Endowments.Upkeep * 2, s.Schools.Spent);
        Assert.Equal(2 * Endowments.Places / 4, s.Schools.Graduates);
    }

    [Fact]
    public void APoorEndowmentClosesTheSchoolInsteadOfTouchingTheTreasury()
    {
        var s = SimulationTests.City();
        var v = Endowments.Endowment(s)!;
        CommandHandler.Execute(s, new("endow", Choice: "found"));
        v.Cash = Endowments.Upkeep - 1;
        var treasury = s.Treasury;
        s.Week = Endowments.UpkeepWeek;
        s.Schools.Step(s);
        Assert.Equal(0, s.Schools.Schools);
        Assert.Equal(treasury, s.Treasury);
        Assert.Equal(Endowments.Upkeep - 1, v.Cash);
        Assert.NotNull(s.Schools.Blocker(s, "found"));
    }
}
