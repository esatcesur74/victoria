using System.Text.Json;
using Sim.Cli;
using Sim.Core;
using Sim.Data;
using Sim.Integration;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// INT-20/21, 27..30: Venice, Amsterdam, Isfahan and Surat are playable starts: a new game,
// a first decision, the city's own business, no trade with its own market, a save round trip
// in the middle of a venture and a managed century to 1700.
public class ForeignStartTests
{
    private static readonly string Root = Path.Combine(AppContext.BaseDirectory, "data");
    private static SimState New(string city, ulong seed = 1) => SimState.Create(Definitions.Load(Root, city), seed);
    private static string Json(object o) => JsonSerializer.Serialize(o, Definitions.Json);

    public static TheoryData<string, string, long, string> Ventures => new()
    {
        { "venice_1600", "voyage", 2000, "partnership" },
        { "amsterdam_1600", "clearing", 10000, "bank" },
        { "london_1600", "stock", 2000, "insured" },
        { "lisbon_1600", "fleet", 2000, "india" },
        { "seville_1600", "silver", 2000, "tierra_firme" },
        { "paris_1600", "advance", 2000, "office" },
        { "agra_1600", "vat", 2000, "bayana" },
        { "beijing_1600", "boats", 2000, "porcelain" },
        { "osaka_1600", "rice", 2000, "kaga" },
        { "malacca_1600", "viagem", 2000, "macau" },
        { "manila_1600", "boleta", 2000, "acapulco" },
        { "timbuktu_1600", "azalai", 2000, "djenne" },
        { "mexico_1600", "recua", 2000, "zacatecas" },
        { "isfahan_1600", "silk", 30, "order" },
        { "surat_1600", "weaving", 50, "contract" },
    };

    private static void Week(SimState s, TickRunner runner)
    {
        if (s.PendingEvent != null) Sim.Events.EventEngine.Resolve(s, 0);
        s.Paused = false;
        runner.Advance(s);
    }

    [Theory]
    [MemberData(nameof(Ventures))]
    public void TheCitysOwnBusinessSettlesOnceAndSurvivesAReload(string city, string kind, long size, string choice)
    {
        var s = New(city);
        Assert.Equal(city, s.CityId);
        Assert.DoesNotContain(s.Routes, r => r.Id == s.Defs.City.Market);
        Assert.NotNull(s.Ventures.Blocker(s, "voyage" == kind ? "silk" : "voyage", size, choice));   // another city's business is refused
        var before = s.Treasury;
        CommandHandler.Execute(s, new("venture", kind, size, choice));
        Assert.NotNull(s.Ventures.Blocker(s, kind, size, choice));                                   // one at a time
        var runner = new TickRunner();
        var path = Path.GetTempFileName();
        try
        {
            Week(s, runner);
            SaveGame.Write(s, path);
            var reloaded = SaveGame.Read(Definitions.Load(Root, SaveGame.CityOf(path)), path);
            for (var i = 0; i < 60; i++) { Week(s, runner); Week(reloaded, runner); }
            Assert.Equal(Json(s), Json(reloaded));
        }
        finally { File.Delete(path); File.Delete(path + ".bak"); }
        Assert.Null(s.Ventures.Active);
        Assert.Equal(1, s.Ventures.Done);
        Assert.Single(s.Notifications, n => n.Contains("kapandı:"));
        Assert.NotEqual(before, s.Treasury);
    }

    [Fact]
    public void EverySizeAndChoiceSettles()
    {
        foreach (var k in CityVentures.Kinds)
            foreach (var choice in k.Choices)
                foreach (var size in new[] { k.Min, (k.Min + k.Max) / 2, k.Max })
                {
                    var s = New(k.City);
                    CommandHandler.Execute(s, new("venture", k.Id, size, choice));
                    var runner = new TickRunner();
                    for (var i = 0; i < 60; i++) Week(s, runner);
                    Assert.True(s.Ventures.Done == 1, $"{k.Id} {choice} {size}");
                }
    }

    [Fact]
    public void TheFormulasAreTheEconomyLanes()
    {
        var s = New("amsterdam_1600");
        var cash = s.Treasury;
        CommandHandler.Execute(s, new("venture", "clearing", 10000, "bank"));
        var q = Sim.Economy.AmsterdamClearing.Quote(cash, 10000, 11000, true);
        Assert.Equal(q.EndCash, s.Treasury);
        Assert.Equal(11000 - 10000 - q.Fee, s.Ventures.Net);

        var surat = New("surat_1600");
        cash = surat.Treasury;
        CommandHandler.Execute(surat, new("venture", "weaving", 50, "contract"));
        var c = Sim.Economy.SuratContract.Settle(50, surat.WeekOfYear, 0, false);
        Assert.Equal(cash + c.Advance - c.WorkshopCost, surat.Treasury);
    }

    [Fact]
    public void IsfahanTradesByCaravanWithoutASeaPort()
    {
        var s = New("isfahan_1600");
        Assert.DoesNotContain(s.Routes, r => r.Sea);
        var runner = new TickRunner();
        for (var i = 0; i < 156; i++) Week(s, runner);
        Assert.True(s.TotalTradeVolume > 0, string.Join(" | ", s.Routes.Select(r => $"{r.Id}: {string.Join(",", r.CurrentPrices.Select(p => $"{p.Key}={p.Value:0.#}/{(s.Market.TryGetValue(p.Key, out var m) ? m.Price : -1):0.#}"))} cap {r.Capacity}")) + $" cargo {s.Cargoes.Count} owner {s.Owners.First(o => o.Id == "rum_merchant").Cash}");
    }

    [Theory]
    [InlineData("venice_1600")]
    [InlineData("amsterdam_1600")]
    [InlineData("london_1600")]
    [InlineData("lisbon_1600")]
    [InlineData("seville_1600")]
    [InlineData("paris_1600")]
    [InlineData("agra_1600")]
    [InlineData("beijing_1600")]
    [InlineData("osaka_1600")]
    [InlineData("malacca_1600")]
    [InlineData("manila_1600")]
    [InlineData("timbuktu_1600")]
    [InlineData("mexico_1600")]
    [InlineData("isfahan_1600")]
    [InlineData("surat_1600")]
    public void AManagedCenturyReaches1700WithDecisions(string city)
    {
        var s = New(city);
        var policy = new HeadlessPolicy("caretaker"); policy.Initialize(s);
        var runner = new TickRunner();
        var answered = 0;
        var kind = CityVentures.For(s)!;
        while (!s.GameOver && s.Week < 5300)
        {
            policy.BeforeWeek(s);
            foreach (var p in Prompts.All(s))
                if (p.Options.FirstOrDefault(o => o.Blocker == null) is { } open) { Prompts.Take(s, open); answered++; }
            if (s.Ventures.Blocker(s, kind.Id, kind.Min, kind.Choices[0]) == null) CommandHandler.Execute(s, new("venture", kind.Id, kind.Min, kind.Choices[0]));
            s.Paused = false;
            runner.Advance(s);
        }
        Assert.True(s.PeriodFinished, $"{city}: {s.EndReason} at {s.Year}");
        Assert.True(answered > 0);
        Assert.True(s.Ventures.Done > 20);
    }
}
