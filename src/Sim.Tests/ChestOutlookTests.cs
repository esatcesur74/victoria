using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Integration;
using Xunit;

namespace Sim.Tests;

// The chest until the harvest: what is shown must be what happens.
public class ChestOutlookTests
{
    private static SimState Started(string city = "izmir_1600", int weeks = 0)
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), 1);
        CommandHandler.Execute(s, new("construction_start"));
        for (var i = 0; i < weeks; i++) Week(s);
        return s;
    }

    private static void Week(SimState s)
    {
        s.Paused = false;
        if (s.PendingEvent is not null) CommandHandler.Execute(s, new("event_option", Value: 0));
        new TickRunner().Advance(s);
    }

    [Theory]
    [InlineData("izmir_1600"), InlineData("istanbul_1600"), InlineData("paris_1600"), InlineData("osaka_1600")]
    public void AnIdleCityHoldsAtTheHarvestAboutWhatWasForetold(string city)
    {
        var s = Started(city, CityWorks.HarvestWeek + 4);
        s.Treasury = 95_000;
        var (told, need) = (ChestOutlook.AtHarvest(s), s.Works.Reserve(s));
        while (CityWorks.WeeksToHarvest(s) > 1) Week(s);
        Assert.False(s.GameOver);
        // Prices and wages move for most of a year. The page may be too careful by a third, but must not promise too much.
        Assert.InRange(s.Treasury - told, -need * .1, need * .33);
    }

    [Fact]
    public void TheLinesAddUpToTheWeeklyNeedAndCountEveryCost()
    {
        var s = Started(weeks: 20);
        var before = s.Works.WeeklyNeed(s);
        Assert.Equal(ChestOutlook.Lines(s).Sum(l => l.Sum), before, 6);
        s.Dangers.Levels["raid"] = 2;
        s.Standing.Orders["rumour"] = 0;
        Assert.Equal(before + 3 * Dangers.WeeklyKeep + s.Standing.Weekly(s), s.Works.WeeklyNeed(s), 6);
    }

    [Fact]
    public void AChestThatDoesNotReachTheHarvestIsToldAndCanBeHelped()
    {
        var s = Started(weeks: 60);
        s.Treasury = 500_000;
        Assert.False(ChestOutlook.Short(s));
        s.Treasury = 1_000;
        Assert.True(ChestOutlook.Short(s));
        s.Dangers.Levels["raid"] = 2;
        s.Works.Crews = 4;
        foreach (var saving in ChestOutlook.Savings(s))
        {
            var need = s.Works.WeeklyNeed(s);
            CommandHandler.Execute(s, saving.Command);
            Assert.Equal(need - saving.Weekly, s.Works.WeeklyNeed(s), 6);
        }
    }

    [Fact]
    public void HalfPayCanBeOrderedInTimeButNotForever()
    {
        var s = Started(weeks: 60);
        s.Treasury = 500_000;
        Assert.ThrowsAny<Exception>(() => CommandHandler.Execute(s, new("straits", Choice: "half")));
        s.Treasury = 1_000;
        Assert.Contains(ChestOutlook.Savings(s), x => x.Command.Type == "straits");
        CommandHandler.Execute(s, new("straits", Choice: "half"));
        Assert.Equal(Straits.HalfPay, s.Straits.Pay(s));
        Assert.Equal(1_000, s.Treasury);
        s.Week += Straits.HalfWeeks;
        Assert.Equal(1, s.Straits.Pay(s));
        Assert.DoesNotContain(ChestOutlook.Savings(s), x => x.Command.Type == "straits");
        s.Week += Straits.Rest;
        Assert.Null(s.Straits.HalveBlocker(s));
    }

    [Fact]
    public void LastYearAddsUpToTheChangeOfTheChest()
    {
        var s = Started(weeks: 110);
        var year = ChestOutlook.LastYear(s)!;
        var book = s.CashBook.Years.Single(y => y.Number == year.Year);
        Assert.Equal(book.Closing - book.Opening - book.Unattributed, year.Came + year.Running + year.Chosen, 3);
        Assert.True(year.Came > 0 && year.Running < 0);
        // What the founding of the game took out of the chest is not the governor's spending.
        Assert.InRange(ChestOutlook.LastYear(Started(weeks: 60))!.Chosen, -5_000, 5_000);
    }
}
