using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

public class FavoritismTests
{
    // Three patronages of Bursa's merchants, 26 weeks apart.
    private static SimState Favored()
    {
        var s = SimulationTests.City();
        s.Treasury = 5000;
        s.InspectionRisk = 0;
        var city = s.Cities["bursa"];
        for (var i = 0; i < 3; i++)
        {
            city.Treasury = 5000;
            CommandHandler.Execute(s, new("city_patron", "bursa", Choice: "tuccarlar"));
            if (i == 1) Assert.Equal(Favoritism.RiskPerRepeat, s.InspectionRisk, 9);
            s.Week += LocalEstates.PatronageWeeks;
        }
        s.Week -= LocalEstates.PatronageWeeks;
        return s;
    }

    [Fact]
    public void ThirdFavourInTwoYearsDrawsAComplaint()
    {
        var s = Favored();
        Assert.Equal(3 * Favoritism.RiskPerRepeat, s.InspectionRisk, 9);
        Assert.NotNull(s.Favors.Open("Bursa:tuccarlar"));
        // Another group's favour is counted separately.
        s.Cities["selanik"].Treasury = 5000;
        CommandHandler.Execute(s, new("city_patron", "selanik", Choice: "tuccarlar"));
        Assert.Equal(1, s.Favors.Recent("Selanik:tuccarlar", s.Week));
        Assert.Single(s.Favors.Complaints);
    }

    [Fact]
    public void TransparentReviewCostsNowAndClearsTheRecord()
    {
        var s = Favored();
        var (cash, reputation, risk) = (s.Treasury, s.Reputation, s.InspectionRisk);
        CommandHandler.Execute(s, new("favor_review", "Bursa:tuccarlar", Choice: "transparent"));
        Assert.Equal(cash - Favoritism.ReviewCost, s.Treasury);
        Assert.Equal(reputation - 1, s.Reputation);
        Assert.Equal(risk - Favoritism.RiskPerRepeat, s.InspectionRisk, 9);
        Assert.Equal(0, s.Favors.Recent("Bursa:tuccarlar", s.Week));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("favor_review", "Bursa:tuccarlar", Choice: "coverup")));
        s.Favors.Expose(s);
        Assert.Equal(0, s.InspectionRestitution);
    }

    [Fact]
    public void CoverUpIsChargedOnceWhenFound()
    {
        var s = Favored();
        var (cash, reputation, risk) = (s.Treasury, s.Reputation, s.InspectionRisk);
        CommandHandler.Execute(s, new("favor_review", "Bursa:tuccarlar", Choice: "coverup"));
        Assert.Equal(cash - Favoritism.CoverCost, s.Treasury);
        Assert.Equal(reputation, s.Reputation);
        Assert.Equal(risk + Favoritism.CoverRisk, s.InspectionRisk, 9);
        Assert.Equal(1, s.Favors.HiddenCoverUps);
        s.Favors.Expose(s);
        s.Favors.Expose(s);
        Assert.Equal(Favoritism.CoverRestitution, s.InspectionRestitution);
        Assert.Equal(0, s.Favors.HiddenCoverUps);
    }

    [Fact]
    public void AnnualInspectionExposesTheCoverUp()
    {
        var s = Favored();
        CommandHandler.Execute(s, new("favor_review", "Bursa:tuccarlar", Choice: "coverup"));
        s.InspectionRisk = 1;
        s.Week = 51;
        new RuleSystem().Step(s);
        Assert.Equal("exposed", s.Favors.Complaints.Single().State);
        Assert.Contains(s.Notifications, n => n.Contains("örtbas"));
    }

    [Fact]
    public void UnansweredComplaintEscalatesOnce()
    {
        var s = Favored();
        var reputation = s.Reputation;
        for (var i = 0; i < Favoritism.Window + 5; i++, s.Week++) s.Favors.Step(s);
        Assert.Equal("escalated", s.Favors.Complaints.Single().State);
        Assert.Equal(reputation - 2, s.Reputation);
    }
}
