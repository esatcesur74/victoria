using Sim.Core;
using Xunit;

namespace Sim.Tests;

public class CompactTests
{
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
