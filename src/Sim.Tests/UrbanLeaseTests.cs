using Sim.Core;
using Sim.Trade;
using Sim.Economy;
using Xunit;

namespace Sim.Tests;

public class UrbanLeaseTests
{
    [Fact]
    public void RentRespectsCashAndSurvivesReload()
    {
        var s = SimulationTests.City();
        var city = s.Cities["bursa"];
        var lease = s.Network.Leases["bursa"] = new("merchant", "armenian", city.Residents, true);
        Assert.True(lease.Value(city) > (lease with { Waterfront = false }).Value(city));
        Assert.True(lease.Value(city) > (lease with { Housing = city.Residents * 2 }).Value(city));
        s.Owners.Single(x => x.Id == "merchant").Cash = 3;
        var owner = s.Owners.Single(x => x.Id == "armenian");
        var before = owner.Cash;
        s.Network.Supply(s);
        Assert.Equal(before + 3, owner.Cash);
        Assert.Equal(lease.Value(city) / 52 - 3, lease.Arrears);
        s = s.Copy();
        s.Week++;
        s.Owners.Single(x => x.Id == "merchant").Cash = 100;
        s.Network.Supply(s);
        s.Network.Supply(s);
        Assert.Equal(0, s.Network.Leases["bursa"].Arrears);
        Assert.Equal(before + 2 * (lease.Value(city) / 52), s.Owners.Single(x => x.Id == "armenian").Cash);
    }
}
