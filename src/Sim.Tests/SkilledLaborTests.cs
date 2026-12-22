using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class SkilledLaborTests
{
    [Fact]
    public void OrdinaryInvitationsCannotRemoveTheTrainedCohort()
    {
        var s = SimulationTests.City();
        var town = s.Cities["bursa"];
        town.Support = 40;
        s.Network.Trades["bursa"] = new() { Masters = town.Residents - 1 };
        Assert.Contains("usta", s.Network.InvitationBlocker(s,"bursa","port"));
    }

    [Fact]
    public void OnlyVacanciesAtHigherWagesAttractTrainedWorkers()
    {
        var s = SimulationTests.City();
        var a = s.Cities["bursa"];
        var b = s.Cities["selanik"];
        int initial = a.Residents + b.Residents;
        s.Network.Trades["bursa"] = new() { Masters=8,Wage=25 };
        s.Network.Trades["selanik"] = new() { Masters=1,Wage=25,Housing=b.Residents+2 };
        s.Week = 12;
        s.Network.Migrate(s);
        Assert.Empty(s.Network.Moves);
        s.Network.Trades["selanik"].Wage = 35;
        s.Week += 13;
        s.Network.Migrate(s);
        s.Week += 13;
        s.Network.Migrate(s);
        Assert.Equal(2,Assert.Single(s.Network.Moves).Count);
        Assert.Equal(3,s.Network.Trades["selanik"].Masters);
        Assert.Equal(9,s.Network.Trades.Values.Sum(x => x.Masters));
        Assert.Equal(initial,a.Residents+b.Residents);
    }
}
