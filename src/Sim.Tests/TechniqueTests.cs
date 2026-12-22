using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class TechniqueTests
{
    [Fact]
    public void InterruptedRouteDelaysOnlyTheNews()
    {
        var s = SimulationTests.City();
        var city = s.Cities["bursa"];
        var route = s.Routes.First(r => r.Id == "persia");
        var start = (1603 - s.StartYear) * 52 - 2;
        var news = city.Innovation = new Technique { Route = route.Id, Invented = start };
        for (s.Week = start; s.Week < start + 2 + 520; s.Week++)
        {
            news.Step(s);
            news.Step(s);
        }
        Assert.Equal(520, news.ClosedWeeks);
        Assert.Equal(KnowledgeStage.Invented, news.Stage);
        var copy = s.Copy();
        var saved = copy.Cities["bursa"].Innovation!;
        for (int i = 0; i < 19; i++, copy.Week++) saved.Step(copy);
        Assert.Equal(start + 3 + 520, saved.Reported);
        Assert.Equal(saved.Reported + 4, saved.Trial);
        Assert.Equal(saved.Trial + 13, saved.Widespread);
        Assert.Equal(KnowledgeStage.Widespread, saved.Stage);
    }
}
