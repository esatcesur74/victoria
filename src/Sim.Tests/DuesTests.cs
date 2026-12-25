using Sim.Core;
using Sim.Data;
using Sim.Integration;
using Sim.Politics;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

// The money that belongs to one city only, and the plot that nobody was warned of.
public class DuesTests
{
    private static SimState Started(string city)
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), 1);
        CommandHandler.Execute(s, new("construction_start"));
        return s;
    }

    /// Stands in the spring of the second year, with the question on the table.
    private static SimState Asked(string city)
    {
        var s = Started(city);
        s.Week = s.Works.Began + 52;
        while (s.WeekOfYear != Dues.AskWeek) s.Week++;
        s.Dues.Step(s);
        Assert.True(s.Dues.Pending(s));
        return s;
    }

    private static long Year(SimState s)
    {
        var before = s.Treasury;
        for (var i = 0; i < 52; i++) { s.Dues.Step(s); s.Week++; }
        return s.Treasury - before;
    }

    [Theory]
    [InlineData("izmir_1600"), InlineData("venice_1600"), InlineData("amsterdam_1600"), InlineData("isfahan_1600"), InlineData("surat_1600"), InlineData("bursa_1600"), InlineData("selanik_1600"), InlineData("kahire_1600"), InlineData("istanbul_1600"), InlineData("london_1600"), InlineData("lisbon_1600"), InlineData("seville_1600"), InlineData("paris_1600"), InlineData("agra_1600"), InlineData("beijing_1600"), InlineData("osaka_1600"), InlineData("malacca_1600"), InlineData("manila_1600"), InlineData("timbuktu_1600"), InlineData("mexico_1600")]
    public void EveryCityHasAChoiceOfItsOwnAndEveryAnswerIsFeltByTheEstates(string city)
    {
        var s = Asked(city);
        var card = Prompts.All(s).Single(p => p.Key.StartsWith("dues:"));
        Assert.Equal(3, card.Options.Length);
        Assert.All(card.Options, o => Assert.NotEmpty(Echo.Of(s, o.Commands[0])));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("dues", Choice: "nothing of the kind")));
        CommandHandler.Execute(s, card.Options[1].Commands[0]);
        Assert.False(s.Dues.Pending(s));
        Assert.Equal(s.Dues.Rate, s.Copy().Dues.Rate);
    }

    [Fact]
    public void ThePassingShipsPayEveryQuarterAndFriendsBringMore()
    {
        var s = Asked("amsterdam_1600");
        CommandHandler.Execute(s, new("dues", Choice: "high"));
        var full = Dues.Yearly(s, "high");
        Assert.InRange(Year(s), full * .99, full * 1.01);
        foreach (var p in s.Abroad.Partners.Take(4)) p.Closed = true;
        Assert.True(Dues.Yearly(s, "high") < full);
    }

    [Fact]
    public void AnOpenHarbourEarnsFriendsAndCheaperGoodsButNoMoney()
    {
        var s = Asked("amsterdam_1600");
        var seller = s.Abroad.Partners.First(p => p.Lots.Count > 0);
        var (price, standing) = (s.Abroad.Price(s, seller.Id, seller.Lots[0].Good), ForeignMarkets.Standing(s, seller.Id));
        CommandHandler.Execute(s, new("dues", Choice: "open"));
        Assert.Equal(0, Year(s));
        Assert.True(ForeignMarkets.Standing(s, seller.Id) > standing);
        Assert.True(s.Abroad.Price(s, seller.Id, seller.Lots[0].Good) < price);
    }

    [Theory]
    [InlineData("izmir_1600", "licence"), InlineData("venice_1600", "pawn"), InlineData("isfahan_1600", "julfa")]
    public void AnAdvanceIsGivenBackWithInterest(string city, string choice)
    {
        var s = Asked(city);
        var before = s.Treasury;
        CommandHandler.Execute(s, new("dues", Choice: choice));
        var advance = s.Treasury - before;
        Assert.True(advance > 5_000);
        var back = -(Year(s) + Year(s) + Year(s));
        Assert.InRange(back, advance * 1.1, advance * 1.4);
    }

    [Fact]
    public void AnEmptyChestPaysLaterAndDearerButNeverBelowZero()
    {
        var s = Asked("venice_1600");
        CommandHandler.Execute(s, new("dues", Choice: "pawn"));
        var reputation = s.Reputation;
        s.Treasury = 100;
        Year(s);
        Assert.Equal(0, s.Treasury);
        Assert.True(s.Dues.Behind > s.Dues.Owed - 100);
        Assert.True(s.Reputation < reputation);
        s.Treasury = 100_000;
        Year(s);
        Assert.Equal(0, s.Dues.Behind);
    }

    [Fact]
    public void SmugglersEatTheIncomeOfDearSalt()
    {
        var s = Asked("venice_1600");
        CommandHandler.Execute(s, new("dues", Choice: "dear"));
        var first = Year(s);
        Assert.True(first > 0);
        Assert.InRange(Year(s), first * .4, first * .6);
    }

    [Fact]
    public void SilenceKeepsTheCustomButNeverTakesASecondAdvance()
    {
        var s = Asked("isfahan_1600");
        CommandHandler.Execute(s, new("dues", Choice: "julfa"));
        while (!s.Dues.Pending(s)) { s.Dues.Step(s); s.Week++; }
        var treasury = s.Treasury;
        while (s.Dues.Pending(s)) { s.Dues.Step(s); s.Week++; }
        Assert.Equal("free", s.Dues.Rate);
        Assert.True(s.Treasury <= treasury);
    }

    private static SimState Plotted(double satisfaction)
    {
        var s = Started("izmir_1600");
        s.Governor.Locked = true;
        foreach (var e in s.Estates.Values) e.Satisfaction = 60;
        s.Estates["loncalar"].Satisfaction = satisfaction;
        s.Plots.Seeded = true;
        s.Plots.Active = new() { Id = 1, Leader = "loncalar", Progress = .2 };
        return s;
    }

    [Fact]
    public void NobodyFallsToAPlotWithoutAWarning()
    {
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var s = Plotted(20);
            s.Plots.Dice = new(seed);
            while (s.Plots.Active is { Discovered: false }) { s.Plots.Step(s); s.Week++; }
            Assert.True(s.Plots.Active is { Progress: < Plot.WarnedAt + .02 });
        }
    }

    [Fact]
    public void AGuildThatIsContentAgainDropsItsComplaint()
    {
        var s = Plotted(50);
        for (var i = 0; i < 12; i++) { s.Plots.Step(s); s.Week++; }
        Assert.Null(s.Plots.Active);
        Assert.Equal("dropped", s.Plots.History.Single().Result);
        Assert.Equal(0, s.Plots.Opinion(s.Week, "loncalar"));
    }
}
