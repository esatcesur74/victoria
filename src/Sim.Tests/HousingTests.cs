using Sim.Core;
using Sim.Population;
using Xunit;

namespace Sim.Tests;

public class HousingTests
{
    private static SimState Opening(int residents, string profession = "hamal")
    {
        var s = SimulationTests.City();
        s.Week = 12;
        s.Buildings = [new() { DefId = "port" }];
        s.Pops = [
            new() { Id = "moving", District = "inland", Profession = "hamal", Size = 50, UnhappyWeeks = 13, TrainingWeeks = 6 },
            new() { Id = "home", District = "inland", Profession = "irgat", Size = 1300 },
            new() { Id = "locals", District = "port", Profession = profession, Size = residents }
        ];
        return s;
    }

    [Fact]
    public void MoveKeepsCohortsTrainingAndWorkersAndDebitsNoPublicMoney()
    {
        var s = Opening(80);
        var cash = s.Treasury;
        var workers = s.Pops.Sum(p => p.Workers);
        Districts.ReviewHousing(s);
        s = s.Copy();
        Assert.Equal("port", s.Pops[0].District);
        Assert.Equal(6, s.Pops[0].TrainingWeeks);
        Assert.Equal(3, s.Pops.Count);
        Assert.Equal(1430, s.Population);
        Assert.Equal(workers, s.Pops.Sum(p => p.Workers));
        Assert.Equal(cash, s.Treasury);
        Assert.Equal(25, s.NextRelocationWeek);
    }

    [Theory]
    [InlineData(180, "hamal", 0, 13)] // only four vacancies
    [InlineData(450, "irgat", 0, 13)] // rent after moving exceeds current rent
    [InlineData(601, "irgat", 0, 13)] // no room
    [InlineData(80, "hamal", 4, 13)]
    [InlineData(80, "hamal", 0, 12)]
    public void NoMoveWithoutWorkHousingFoodAndPersistentDistress(int residents, string job, int shortage, int weeks)
    {
        var s = Opening(residents, job);
        s.Relief.PortShortage = shortage;
        s.Pops[0].UnhappyWeeks = weeks;
        Districts.ReviewHousing(s);
        Assert.Equal("inland", s.Pops[0].District);
        Assert.Equal(0, s.NextRelocationWeek);
    }
}
