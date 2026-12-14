using Sim.Core;
using Xunit;

namespace Sim.Tests;

public class CompactTests
{
    [Theory]
    [InlineData("grain", 1800, 13)]
    [InlineData("caravan", 2400, 26)]
    public void ConstructionChargesOnceAndSurvivesReload(string id, int cost, int weeks)
    {
        var s = Approved(id);
        s.Treasury = cost - 1;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("compact_build", id)));
        s.Treasury++;
        CommandHandler.Execute(s, new("compact_build", id));
        Assert.Equal(0, s.Treasury);
        s = s.Copy();
        s.Treasury = cost;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("compact_build", id)));
        s.Week += weeks - 2;
        s.Compact.Review(s);
        Assert.Empty(s.Compact.Built);
        s.Week++;
        s.Compact.Review(s);
        Assert.Contains(id, s.Compact.Built);
        s.Week++;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("compact", id)));
        CommandHandler.Execute(s, new("compact", id == "grain" ? "caravan" : "grain"));
    }

    [Fact]
    public void UnfundedApprovalLapsesAfterOneQuarter()
    {
        var s = Approved("grain");
        s.Week += 12;
        s.Compact.Review(s);
        s.Week++;
        Assert.Empty(s.Compact.Approved);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("compact_build", "grain")));
        CommandHandler.Execute(s, new("compact", "grain"));
    }

    private static SimState Approved(string id)
    {
        var s = SimulationTests.City();
        CommandHandler.Execute(s, new("compact", id));
        foreach (var estate in s.Estates.Values) estate.Satisfaction = 90;
        s.Week = 3;
        s.Compact.Review(s);
        s.Week++;
        return s;
    }

    [Theory]
    [InlineData("tithe", "koyluler")]
    [InlineData("customs", "tuccarlar")]
    public void PledgesApplyForOneYearEvenAfterTheConsultationEnds(string tax, string bloc)
    {
        var s = SimulationTests.City();
        s.Estates[bloc].Power = 100000;
        CommandHandler.Execute(s, new("compact", "grain"));
        var before = s.Compact.Support(s, "grain");
        CommandHandler.Execute(s, new("compact_pledge", tax));
        Assert.True(s.Compact.Support(s, "grain") > before);
        Assert.Empty(s.Revenue.Bids(s, tax));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("compact_pledge", "customs")));
        s.Week = 3;
        s.Compact.Review(s);
        s = s.Copy();
        s.Week = 51;
        Assert.Equal(tax == "tithe" ? .05 : .1, s.Compact.Tithe(s));
        Assert.Equal(tax == "customs" ? .03 : .05, s.Compact.Customs(s));
        s.Week++;
        Assert.Equal(.1, s.Compact.Tithe(s));
        Assert.Equal(.05, s.Compact.Customs(s));
        Assert.NotEmpty(s.Revenue.Bids(s, tax));
    }

    [Theory]
    [InlineData("grain", "koyluler", true)]
    [InlineData("caravan", "koyluler", false)]
    [InlineData("grain", "tuccarlar", false)]
    [InlineData("caravan", "tuccarlar", true)]
    public void ActualInfluenceAtTheEndOfConsultationDeterminesConsent(string project, string leader, bool success)
    {
        var s = SimulationTests.City();
        CommandHandler.Execute(s, new("compact", project));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("compact", project)));
        s.Week = 2;
        s.Compact.Review(s);
        Assert.Equal(project, s.Compact.Project);
        s = s.Copy();
        s.Estates[leader].Power = 100000;
        s.Week = 3;
        s.Compact.Review(s);
        Assert.Equal(success ? project : "", s.Compact.Approved);
        Assert.Empty(s.Compact.Project);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("compact", project)));
    }
}
