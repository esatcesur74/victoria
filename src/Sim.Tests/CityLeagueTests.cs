using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// POL-75: dues-paying city leagues where the realm allows them; leaving and debt.
public class CityLeagueTests
{
    private static SimState Start(string city) =>
        SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), 42);

    [Fact]
    public void OnlyRealmsThatAllowLeaguesCanJoinOne()
    {
        Assert.Contains("izin vermez", Start("izmir_1600").League.Blocker(Start("izmir_1600"), "ticaret"));
        var s = Start("amsterdam_1600");
        var trade = s.Multiplier("trade");
        CommandHandler.Execute(s, new("league", Choice: "ticaret"));
        Assert.Equal(trade * CityLeague.Trade, s.Multiplier("trade"), 6);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("league", Choice: "savunma")));
        var treasury = s.Treasury;
        for (var i = 0; i < 10; i++) s.League.Step(s);
        Assert.Equal(treasury - 10 * CityLeague.Dues, s.Treasury, 0);
        CommandHandler.Execute(s, new("league", Choice: "leave"));
        Assert.Equal(trade, s.Multiplier("trade"), 6);
        Assert.Equal(0, s.League.Owed);
    }

    [Fact]
    public void UnpaidDuesBecomeDebtSettledOnLeavingWhenThereIsMoney()
    {
        var s = Start("venice_1600");
        CommandHandler.Execute(s, new("league", Choice: "savunma"));
        var keep = s.Treasury;
        s.Treasury = 0;
        for (var i = 0; i < 5; i++) s.League.Step(s);
        Assert.Equal(5 * CityLeague.Dues, s.League.Debt, 6);
        s.Treasury = keep;
        CommandHandler.Execute(s, new("league", Choice: "leave"));
        Assert.Equal(keep - 5 * CityLeague.Dues, s.Treasury, 0);
        Assert.Equal(0, s.League.Debt);
        Assert.Equal(0, s.League.Owed);
    }

    [Fact]
    public void LeavingInDebtKeepsItOwedAndBlocksReturnUntilPaid()
    {
        var s = Start("amsterdam_1600");
        CommandHandler.Execute(s, new("league", Choice: "savunma"));
        var keep = s.Treasury;
        s.Treasury = 0;
        for (var i = 0; i < 4; i++) s.League.Step(s);
        var reputation = s.Reputation;
        CommandHandler.Execute(s, new("league", Choice: "leave"));
        Assert.Equal(4 * CityLeague.Dues, s.League.Owed, 6);
        Assert.Equal(Math.Max(0, reputation - CityLeague.DefaultReputation), s.Reputation);
        s = s.Copy();
        for (var i = 0; i < 4; i++) s.League.Step(s);                  // outside: no new dues
        Assert.Equal(4 * CityLeague.Dues, s.League.Owed, 6);
        Assert.Contains("borcun", s.League.Blocker(s, "ticaret"));
        s.Treasury = keep;
        CommandHandler.Execute(s, new("league", Choice: "pay"));
        Assert.Equal(keep - 4 * CityLeague.Dues, s.Treasury, 0);
        Assert.Null(s.League.Blocker(s, "ticaret"));
    }
}
