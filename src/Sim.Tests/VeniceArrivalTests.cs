using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// POL-45: sample for INT-18. Grain shipped now lands in Venice weeks later.
public class VeniceArrivalTests
{
    private static SimState At1612(bool feed)
    {
        var s = SimulationTests.City();
        s.Week = (1612 - s.StartYear) * 52;
        s.Venice.ShortWeeks = 5;
        s.Venice.ArrivalFeed = feed;
        return s;
    }

    private static TradeRoute Venice(SimState s) => s.Routes.Single(r => r.Id == "venice");

    // One shipment of 20 wheat leaves in the first week and lands after the voyage.
    private static void Run(SimState s, int weeks, bool ship = true)
    {
        for (var i = 0; i < weeks; i++)
        {
            Venice(s).SettledVolumes.Clear();
            if (ship && i == 0)
            {
                Venice(s).SettledVolumes["wheat"] = 20;
                s.Venice.Expect(s.Week + Diplomacy.TravelWeeks("venice"), 20);
            }
            s.Venice.Step(s);
            s.Week++;
        }
    }

    [Fact]
    public void TheSenateReactsWhenTheGrainLandsNotWhenItSails()
    {
        var travel = Diplomacy.TravelWeeks("venice");
        var shipped = At1612(false);
        Run(shipped, 1);
        Assert.Equal(4, shipped.Venice.ShortWeeks);

        var landed = At1612(true);
        Run(landed, travel);
        Assert.Equal(5 + travel, landed.Venice.ShortWeeks);
        Assert.Equal(0, landed.Venice.LastReceived);
        Run(landed, 1, ship: false);
        Assert.Equal(20, landed.Venice.LastReceived);
        Assert.Equal(5 + travel - 1, landed.Venice.ShortWeeks);
        Assert.Empty(landed.Venice.Arrivals);
    }

    [Fact]
    public void ACargoInTransitSurvivesASaveAndLandsOnce()
    {
        var a = At1612(true);
        Run(a, 2);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            Assert.Single(b.Venice.Arrivals);
            foreach (var x in new[] { a, b })
                for (var i = 0; i < 6; i++) { Venice(x).SettledVolumes.Clear(); x.Venice.Step(x); x.Week++; }
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
            Assert.Empty(b.Venice.Arrivals);
        }
        finally { File.Delete(path); }
    }
}
