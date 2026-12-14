using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

public class CouncilEconomyTests
{
    [Fact]
    public void AJointRoadChangesFutureTravelOnlyAndRequiresMaintenance()
    {
        var s = SimulationTests.City();
        s.Council.Credit("izmir", 5000);
        var town = s.Cities["bursa"];
        town.Goods["silk_cloth"].Stock = 100;
        var before = s.Network.Quote(s, "bursa", true)!;
        Assert.Equal(2, before.Arrival);
        Assert.Equal(20, before.Quantity);
        CommandHandler.Execute(s, new("city_road", "bursa"));
        Assert.Equal(800, town.Treasury);
        Assert.Equal(3200, s.Council.Balance);
        Assert.NotNull(s.Council.RoadBlocker(s, "selanik"));
        s.Week = 25;
        s.Council.Settle(s);
        s.Week++;
        Assert.Null(s.Council.RoadBlocker(s, "selanik"));
        Assert.Equal(27, s.Network.Quote(s, "bursa", true)!.Arrival);
        Assert.Equal(30, s.Network.Quote(s, "bursa", true)!.Quantity);
        town.Treasury = 0;
        town.PayServices(s);
        Assert.Equal(28, s.Network.Quote(s, "bursa", true)!.Arrival);
        Assert.Equal(20, s.Network.Quote(s, "bursa", true)!.Quantity);
    }

    [Fact]
    public void EmergencyAdvanceSettlesServicesAndReturnsOnlyActualReceipts()
    {
        var s = SimulationTests.City();
        var town = s.Cities["bursa"];
        town.Treasury = 0;
        town.ServiceDebt = 160;
        town.LastServiceCost = 10;
        var aid = new PlayerCommand("city_advance", "bursa", 200);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, aid));
        s.Council.Credit("izmir", 250);
        CommandHandler.Execute(s, aid);
        Assert.Equal(40, town.Treasury);
        Assert.Equal(0, town.ServiceDebt);
        Assert.Equal(200, town.AdvanceDue);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, aid));
        town.LastTax = 75;
        s.Council.Settle(s);
        Assert.Equal(192, town.AdvanceDue);
        Assert.Equal(58, s.Council.Balance);
        s.Week++;
        town.LastTax = 0;
        s.Council.Settle(s);
        Assert.Equal(8, s.Council.LoansRepaid);
        Assert.Equal(s.Council.Received + s.Council.LoansRepaid, s.Council.Balance + s.Council.LoansIssued);
    }

    [Fact]
    public void DissentCanBeSettledOrTemporarilyCutsFutureCentralReceipts()
    {
        var s = SimulationTests.City();
        var city = s.Cities["bursa"];
        city.Support = 43;
        city.LastTax = 100;
        CommandHandler.Execute(s, new("central_share", "bursa", 30));
        for (; s.Week < 13; s.Week++) s.Council.Settle(s);
        Assert.Equal(26, city.PetitionDeadline);
        var compromise = s.Copy();
        CommandHandler.Execute(compromise, new("city_concede", "bursa"));
        Assert.Equal(20, compromise.Cities["bursa"].CentralShare);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(compromise, new("city_concede", "bursa")));
        var rep = s.Reputation;
        for (; s.Week < 26; s.Week++) s.Council.Settle(s);
        Assert.Equal(rep - 2, s.Reputation);
        Assert.Equal(52, city.ResistanceUntil);
        var before = city.AccruedHundredths;
        s.Council.Settle(s);
        Assert.Equal(before + 1500, city.AccruedHundredths);
    }

    [Fact]
    public void AGrantRequiresActualLocalMatchingFundsAndCompetesAcrossCities()
    {
        var s = SimulationTests.City();
        var town = s.Cities["bursa"];
        town.Treasury = 650;
        town.Arrears = 51;
        s.Council.Credit("izmir", 1200);
        var order = new PlayerCommand("city_grant", "bursa");
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, order));
        CommandHandler.Execute(s, new("city_repay", "bursa"));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, order));
        Assert.Equal(1251, s.Council.Balance);
        town.Treasury++;
        CommandHandler.Execute(s, order);
        Assert.Equal(0, town.Treasury);
        Assert.Equal(13, town.CompletionWeek);
        Assert.Equal(651, s.Council.Balance);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("city_grant", "selanik")));
        s.Week = 52;
        CommandHandler.Execute(s, new("city_grant", "selanik"));
        Assert.Equal(s.Council.Received, s.Council.Balance + s.Council.Disbursed);
    }

    [Fact]
    public void ChangingTheShareCannotRepricePreviousWeeks()
    {
        var s = SimulationTests.City();
        var town = s.Cities["bursa"];
        town.LastTax = 100;
        s.Week = 50;
        s.Council.Settle(s);
        CommandHandler.Execute(s, new("central_share", "bursa", 10));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("central_share", "bursa", 30)));
        s.Week++;
        s.Council.Settle(s);
        Assert.Equal(30, s.Council.Balance);
        s.Week = 102;
        CommandHandler.Execute(s, new("central_share", "bursa", 30));
        // Bursa judges the share through its merchant-led local estates.
        town.Estates!.Step(s, town);
        town.SettleTaxes();
        Assert.True(town.Support < 60);
    }

    [Fact]
    public void RemittanceCollectsOnlyAvailableCashAndCarriesDebtOnce()
    {
        var s = SimulationTests.City();
        var town = s.Cities["selanik"];
        town.LastTax = 100;
        town.Treasury = 12;
        s.Week = 51;
        s.Council.Settle(s);
        Assert.Equal(8, town.Arrears);
        Assert.Equal(0, town.Treasury);
        s = s.Copy();
        s.Council.Settle(s);
        Assert.Equal(12, s.Council.Balance);
        s.Week = 103;
        s.Cities["selanik"].Treasury = 30;
        s.Council.Settle(s);
        Assert.Equal(40, s.Council.Contributions["selanik"]);
        Assert.Equal(2, s.Cities["selanik"].Treasury);
        Assert.Equal(0, s.Cities["selanik"].Arrears);
    }

    [Fact]
    public void DeferredIzmirRemittanceDoesNotCreateCentralCash()
    {
        var s = SimulationTests.City();
        s.Treasury = 0;
        FiscalObligations.CloseYear(s);
        Assert.Equal(0, s.Council.Balance);
        s.Treasury = 100000;
        FiscalObligations.CloseYear(s);
        Assert.Equal(100000 - s.Treasury, s.Council.Balance);
    }
}
