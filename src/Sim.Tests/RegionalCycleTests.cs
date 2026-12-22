using Sim.Core;
using Sim.Economy;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class RegionalCycleTests
{
    private sealed record Snapshot(long Cash, long RentDebt, long Reserve, long Consumption,
        double Production, double Turnover, int Fertility, int Quality, CyclePhase Phase);

    // Isolate the regional economic tick from political events and player dismissal.
    private static List<Snapshot> Run(bool reload)
    {
        var s = SimulationTests.City();
        foreach (var city in s.Cities.Values) city.Cycle = new();
        var home = s.Cities["bursa"];
        home.Fields = new() { Plan = FieldUse.Rotation };
        s.Network.Leases["bursa"] = new("merchant", "armenian", home.Residents, true);
        s.Network.Specialties["bursa"] = new(home.Material, 2);
        s.Network.Trades["bursa"] = new() { Masters = 4, Housing = home.Residents };
        s.Network.Baskets["merchant"] = new("bursa", home.Product, HouseholdRank.Merchant, 300);
        s.Network.Charter(s, "bursa", "merchant", 5, 100, RegionalCredit.Compare(1, false, true, false));
        s.Network.PlaceDeposit(s, "bursa", "armenian", 500);
        s.Network.Incorporate(s, "silk", new() { ["merchant"] = 20, ["armenian"] = 30 });
        s.Network.Hoards.Add(new("bursa", "raw_silk", "merchant", 5));
        s.Network.SignForward(s, "trade", new("bursa", "raw_silk", "merchant", "armenian", 5, 50, 10, 28));
        var trace = new List<Snapshot>();
        long consumed = 0;
        double baseline = home.NeedPerResident;
        for (int i = 0; i < 520; i++, s.Week++)
        {
            if (reload && i % 37 == 23) s = s.Copy();
            var town = s.Cities["bursa"];
            // A one-quarter order slump coincides with the first fallow season.
            town.NeedPerResident = i is >= 52 and < 65 ? baseline * .4 : baseline;
            if (i % 52 == 0)
                town.Fields!.Plan = (i / 52 % 3) switch
                {
                    0 => FieldUse.Continuous, 1 => FieldUse.Fallow, _ => FieldUse.Rotation
                };
            foreach (var city in s.Cities.Values) city.Step(s);
            s.Network.Supply(s);
            consumed += s.Network.Baskets["merchant"].Spent;
            var bank = s.Network.PrivateBanks["merchant"].Book;
            Assert.True(bank.Reserve >= bank.Deposits);
            Assert.All(s.Cities.Values, c => Assert.All(c.Goods.Values, g =>
                Assert.True(double.IsFinite(g.Stock) && g.Stock >= 0)));
            trace.Add(new(s.Owners.Single(o => o.Id == "merchant").Cash,
                s.Network.Leases["bursa"].Arrears, bank.Reserve, consumed,
                town.Goods[town.Product].Output, s.Cities.Values.Sum(c => c.Turnover),
                town.Fields!.Fertility, s.Network.Specialties["bursa"].Grade, town.Cycle!.Phase));
        }
        Assert.True(s.Network.Forwards["trade"].Delivered);
        Assert.Equal(5, s.Network.Hoards.Single(h => h.Trader == "armenian").Units);
        Assert.Contains(trace, row => row.Phase == CyclePhase.Contraction);
        Assert.Contains(trace, row => row.Quality > 0);
        Assert.True(trace.Last().Consumption > 0);
        return trace;
    }

    [Fact]
    public void TenYearsMatchAcrossFourteenReloads() => Assert.Equal(Run(false), Run(true));
}
