using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

public class CounterOfferTests
{
    private static (SimState S, Sim.Economy.CityEconomy City) Petitioned(double support)
    {
        var s = SimulationTests.City();
        var city = s.Cities["bursa"];
        city.CentralShare = 30;
        city.Support = support;
        city.LastTax = 100;
        city.PetitionDeadline = s.Week + 14;
        return (s, city);
    }

    private static void Settle(SimState s)
    {
        s.Council.Settle(s);
        s.Week++;
    }

    [Fact]
    public void AcceptedCounterRepricesOnlyLaterWeeks()
    {
        var (s, city) = Petitioned(45);
        Settle(s);
        var accrued = city.AccruedHundredths;
        Assert.Equal(100 * 30, accrued);
        CommandHandler.Execute(s, new("city_counter", "bursa"));
        Settle(s);
        Assert.Equal(accrued + 100 * 30, city.AccruedHundredths);
        Settle(s);
        Assert.Equal("accepted", s.Council.Counters["bursa"].State);
        Assert.Equal(0, city.PetitionDeadline);
        Assert.Equal(accrued + 2 * 100 * 30, city.AccruedHundredths);
        Settle(s);
        Assert.Equal(accrued + 2 * 100 * 30 + 100 * ProvincialCouncil.CounterRate, city.AccruedHundredths);
        Assert.Equal(30, city.CentralShare);
        // No new petition can start while the counter-offer runs.
        for (var i = 0; i < 20; i++) Settle(s);
        Assert.Equal(0, city.PetitionDeadline);
        Assert.Equal(0, city.DissentWeeks);
    }

    [Fact]
    public void RejectedCounterLeavesThePetitionOpen()
    {
        var (s, city) = Petitioned(35);
        CommandHandler.Execute(s, new("city_counter", "bursa"));
        Settle(s); Settle(s);
        Assert.Equal("rejected", s.Council.Counters["bursa"].State);
        Assert.True(city.PetitionDeadline > s.Week);
        Assert.NotNull(s.Council.CounterBlocker(s, "bursa"));
        Settle(s);
        Assert.Equal(100 * 30 * 3, city.AccruedHundredths);
    }

    [Fact]
    public void CounterExpiresWhenThePetitionEndsFirst()
    {
        var (s, city) = Petitioned(45);
        CommandHandler.Execute(s, new("city_counter", "bursa"));
        CommandHandler.Execute(s, new("city_concede", "bursa"));
        Settle(s); Settle(s);
        Assert.Equal("expired", s.Council.Counters["bursa"].State);
        Assert.Equal(20, city.CentralShare);
        Assert.Equal(100 * 20 * 2, city.AccruedHundredths);
    }

    [Fact]
    public void LateCounterIsRefused()
    {
        var (s, city) = Petitioned(45);
        s.Week = city.PetitionDeadline - ProvincialCouncil.CounterDeliberation;
        Assert.NotNull(s.Council.CounterBlocker(s, "bursa"));
        Assert.NotNull(s.Council.CounterBlocker(s, "selanik"));
    }
}
