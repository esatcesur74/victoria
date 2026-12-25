using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Integration;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// Money from the estates: what it costs, and what they take when it does not come back.
public class EstateLoansTests
{
    public static TheoryData<string> Cities => ["izmir_1600", "venice_1600", "amsterdam_1600", "isfahan_1600", "surat_1600", "istanbul_1600", "bursa_1600", "selanik_1600", "kahire_1600", "london_1600", "lisbon_1600", "seville_1600", "paris_1600", "agra_1600", "beijing_1600", "osaka_1600", "malacca_1600", "manila_1600", "timbuktu_1600", "mexico_1600"];

    internal static SimState Started(string city = "izmir_1600", ulong seed = 1)
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), seed);
        CommandHandler.Execute(s, new("construction_start"));
        s.Paused = false;
        return s;
    }

    private static void Do(SimState s, string part, string choice) => CommandHandler.Execute(s, new("lender", part, Choice: choice));

    // A finished workshop that the city paid for.
    private static Building Shop(SimState s, string def = "bakery")
    {
        var b = new Building { Id = $"own_{def}", DefId = def, OwnerId = "state", SlotId = $"outskirts_own_{def}", MethodId = s.Defs.Buildings[def].ProductionMethods[0], Cash = 2_000 };
        s.Buildings.Add(b);
        s.Works.Projects.Add(new() { BuildingId = b.Id, DefId = def, Funder = "city", Levels = 1, Cost = 6_000, Done = true });
        return b;
    }

    private static SimState Due(string part, string how, string city = "izmir_1600")
    {
        var s = Started(city);
        if (how == "shop") Shop(s);
        Do(s, part, how);
        s.Treasury = 0;
        s.Week = s.Loans.Open(part)!.Due - 1;
        s.Loans.Step(s);
        s.Week++;
        return s;
    }

    [Theory, MemberData(nameof(Cities))]
    public void EveryEstateLendsOnItsOwnTermsInEveryCity(string city)
    {
        var s = Started(city);
        var lenders = EstateLoans.In(s);
        Assert.True(lenders.Length >= 5);
        Assert.Equal(lenders.Length, lenders.Select(l => (s.Loans.Sum(s, l.Part, false), l.Term, l.Interest)).Distinct().Count());
        foreach (var l in lenders)
        {
            var before = (s.Treasury, Sum: s.Loans.Sum(s, l.Part, false));
            Do(s, l.Part, "word");
            Assert.Equal(before.Treasury + before.Sum, s.Treasury);
            Assert.True(s.Loans.Open(l.Part)!.Owed > before.Sum);
            Do(s, l.Part, "pay");
            Assert.Empty(s.Loans.Loans);
        }
    }

    [Fact]
    public void AWorkshopBringsMoreMoneyThanAWord()
    {
        var s = Started();
        Assert.NotNull(s.Loans.Blocker(s, "loncalar", "shop"));
        Shop(s); Shop(s, "weaver");
        Assert.True(s.Loans.Sum(s, "tuccarlar", true) > s.Loans.Sum(s, "tuccarlar", false));
        Assert.True(EstateLoans.Interest(s, "tuccarlar", true) < EstateLoans.Interest(s, "tuccarlar", false));
        Do(s, "tuccarlar", "shop");
        // The same walls cannot answer for two debts.
        Assert.NotNull(s.Loans.Blocker(s, "ulema", "shop"));
    }

    [Fact]
    public void NobodyLendsToAManWithTwoDebtsOrToOneTheyDoNotTrust()
    {
        var s = Started();
        s.Estates["ulema"].Satisfaction = 20;
        Assert.NotNull(s.Loans.Blocker(s, "ulema", "word"));
        Do(s, "tuccarlar", "word"); Do(s, "loncalar", "word");
        Assert.NotNull(s.Loans.Blocker(s, "yeniceri", "word"));
        Assert.Throws<InvalidOperationException>(() => Do(s, "tuccarlar", "word"));
    }

    [Fact]
    public void AnUnpaidDebtTakesTheWorkshopForGood()
    {
        var s = Due("yeniceri", "shop");
        var card = Assert.Single(Prompts.All(s), p => p.Key.StartsWith("loan-due:"));
        Assert.NotNull(card.Options[0].Blocker);
        var influence = s.Works.Influence("yeniceri");
        Do(s, "yeniceri", "due:shop");
        var b = s.Buildings.First(x => x.Id == "own_bakery");
        Assert.Equal("estate_yeniceri", b.OwnerId);
        Assert.Contains(s.Owners, o => o.Id == b.OwnerId);
        Assert.True(s.Works.Influence("yeniceri") > influence);
        Assert.Empty(s.Loans.Loans);
        Assert.Single(s.Loans.Lost);
        // The city goes on with an owner it never had before.
        for (var i = 0; i < 60; i++) new TickRunner().Advance(s);
        Assert.Contains(s.Buildings, x => x.Id == "own_bakery" && x.OwnerId == "estate_yeniceri");
    }

    [Theory, MemberData(nameof(Cities))]
    public void ARightIsGrantedOnceAndWeighsForEver(string city)
    {
        foreach (var l in EstateLoans.In(Started(city)))
        {
            var s = Due(l.Part, "word", city);
            double Weight() => s.Multiplier("trade") * s.Multiplier("harvest") * Statecraft.LawPace(s) * 1_000 + Statecraft.Room(s) * 100 - s.Loans.Weekly(s);
            var before = Weight();
            Do(s, l.Part, "due:right");
            Assert.True(Weight() < before, l.Part);
            Assert.True(s.Loans.Opinion(s, s.Works.Local(l.Part)) > 0);
            Do(s, l.Part, "word");
            s.Week = s.Loans.Open(l.Part)!.Due; s.Loans.Open(l.Part)!.Deadline = s.Week + 3;
            Assert.DoesNotContain(s.Loans.Answers(s), a => a.Id == "right");
            Assert.Contains(s.Loans.Answers(s), a => a.Id == "seat");
        }
    }

    [Fact]
    public void ASeatGivenForADebtCannotBeTakenBack()
    {
        var s = Due("ulema", "word");
        s.Loans.Rights.Add("ulema");
        Do(s, "ulema", "due:seat");
        Assert.Equal("ulema", s.Ministries.Held(s, "naib"));
        s.Week += 60;
        Assert.NotNull(s.Ministries.Blocker(s, "naib", "empty"));
        s.Week += Ministries.Bound;
        Assert.Null(s.Ministries.Blocker(s, "naib", "empty"));
    }

    [Fact]
    public void OneYearMoreIsGivenOnceAndCosts()
    {
        var s = Due("loncalar", "word");
        var owed = s.Loans.Open("loncalar")!.Owed;
        Do(s, "loncalar", "due:wait");
        var loan = s.Loans.Open("loncalar")!;
        Assert.True(loan.Owed > owed * 1.2);
        Assert.Null(s.Loans.Pending(s));
        loan.Deadline = s.Week + 3;
        Assert.DoesNotContain(s.Loans.Answers(s), a => a.Id == "wait");
    }

    [Fact]
    public void WhoSendsThemAwayFindsEveryDoorClosed()
    {
        var s = Due("tuccarlar", "word");
        var (name, mood) = (s.Reputation, EstateSystem.Target(s, "tuccarlar"));
        Do(s, "tuccarlar", "due:refuse");
        Assert.Equal(name - EstateLoans.RefuseName, s.Reputation, 3);
        Assert.True(EstateSystem.Target(s, "tuccarlar") < mood - 10);
        Assert.All(EstateLoans.In(s), l => Assert.NotNull(s.Loans.Blocker(s, l.Part, "word")));
    }

    [Theory]
    [InlineData("word", 100_000)]
    [InlineData("word", 0)]
    [InlineData("shop", 0)]
    public void SilenceLetsThemHelpThemselves(string how, long chest)
    {
        var s = Due("yeniceri", how);
        s.Treasury = chest;
        var loan = s.Loans.Open("yeniceri")!;
        s.Week = loan.Deadline - 1;
        s.Loans.Step(s);
        Assert.Empty(s.Loans.Loans);
        Assert.Equal(chest > 0, s.Loans.Repaid == 1);
        Assert.Equal(chest == 0 && how == "shop", s.Loans.Lost.Count == 1);
        Assert.Equal(chest == 0 && how == "word", s.Loans.Rights.Contains("yeniceri"));
    }

    [Fact]
    public void ADebtThatFallsDueSoonIsNotMoneyToBuildWith()
    {
        var s = Started();
        var reserve = s.Works.Reserve(s);
        Do(s, "koyluler", "word");
        Assert.Equal(reserve, s.Works.Reserve(s));
        s.Loans.Open("koyluler")!.Due = s.Week + 10;
        Assert.Equal(reserve + s.Loans.Open("koyluler")!.Owed, s.Works.Reserve(s));
    }

    [Fact]
    public void DebtsRightsAndLostWorkshopsAreSaved()
    {
        var s = Due("yeniceri", "shop");
        Do(s, "yeniceri", "due:shop");
        Do(s, "tuccarlar", "word");
        s.Loans.Rights.Add("ulema");
        var copy = System.Text.Json.JsonSerializer.Deserialize<SimState>(System.Text.Json.JsonSerializer.Serialize(s, Definitions.Json), Definitions.Json)!;
        Assert.Equal(s.Loans.Open("tuccarlar")!.Owed, copy.Loans.Open("tuccarlar")!.Owed);
        Assert.Equal(s.Loans.Rights, copy.Loans.Rights);
        Assert.Single(copy.Loans.Lost);
    }

    [Fact]
    public void OlderGamesKnowNothingOfIt()
    {
        var s = SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data")), 1);
        Assert.NotNull(s.Loans.Blocker(s, "ulema", "word"));
        Assert.NotNull(s.Ministries.Blocker(s, "naib", "ulema"));
        s.Loans.Step(s); s.Ministries.Step(s);
        Assert.DoesNotContain(Prompts.All(s), p => p.Key.StartsWith("loan-due") || p.Key.StartsWith("cabinet"));
    }
}
