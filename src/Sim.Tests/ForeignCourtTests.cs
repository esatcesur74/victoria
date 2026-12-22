using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// POL-52..56: four foreign courts at equal depth, each tested through both outcomes.
public class ForeignCourtTests
{
    private static SimState City()
    {
        var s = SimulationTests.City();
        s.Treasury = 10000;
        return s;
    }

    private static void Open(SimState s, string court, string decision, int year = 1610)
    {
        var c = s.Courts.Get(court);
        c.Pending = new() { Decision = decision, Year = year, Deadline = s.Week + 1 };
    }

    private static void SetMood(SimState s, string court, string estate, double value) =>
        ForeignCourts.Estates(s, s.Courts.Get(court))!.Members[estate].Satisfaction = value;

    private static string Last(SimState s, string court) => s.Courts.Get(court).Outcomes[^1].Split(':')[2];

    [Fact]
    public void EveryCourtHasTheSameDepth()
    {
        var s = City();
        Assert.Equal(["venice", "amsterdam", "isfahan", "surat"], s.Courts.Courts.Select(c => c.Id));
        foreach (var def in ForeignCourts.Defs)
        {
            var c = s.Courts.Get(def.Id);
            Assert.Equal(3, ForeignCourts.Estates(s, c)!.Members.Count);
            Assert.Equal(2, def.Decisions.Length);
            foreach (var d in def.Decisions)
            {
                Assert.NotEmpty(d.A.Favour); Assert.NotEmpty(d.B.Favour);
                Assert.Empty(d.A.Favour.Intersect(d.B.Favour));
                Assert.All(d.A.Favour.Concat(d.B.Favour), e => Assert.Contains(e, ForeignCourts.Estates(s, c)!.Members.Keys));
            }
            Assert.NotEmpty(def.Goal);
            Assert.True(def.Successions.Length > 0 || def.SuccessionEvery > 0);
        }
    }

    [Theory]
    [InlineData("venice", "grain_cap", "patrizi", "mercanti", "cap", "free")]
    [InlineData("venice", "arsenal", "arsenale", "mercanti", "galleys", "convoy")]
    [InlineData("amsterdam", "levant_directie", "regentler", "tuccarlar", "charter", "open")]
    [InlineData("amsterdam", "cotton_duty", "regentler", "loncalar", "duty", "relief")]
    [InlineData("isfahan", "silk_duty", "saray", "kervan", "enforce", "yield")]
    [InlineData("isfahan", "gulf_route", "saray", "kervan", "gulf", "caravan")]
    [InlineData("surat", "pilgrim_escort", "tuccar", "liman", "escort", "own")]
    public void EachDecisionHasTwoOutcomesDecidedByItsEstates(string court, string decision, string forA, string forB, string a, string b)
    {
        foreach (var (high, low, expected) in new[] { (forA, forB, a), (forB, forA, b) })
        {
            var s = City();
            foreach (var e in ForeignCourts.Estates(s, s.Courts.Get(court))!.Members.Keys) SetMood(s, court, e, 50);
            SetMood(s, court, high, 100);
            SetMood(s, court, low, 0);
            Open(s, court, decision);
            s.Courts.Step(s);
            Assert.Equal(expected, Last(s, court));
            Assert.Null(s.Courts.Get(court).Pending);
            var opt = ForeignCourts.Def(court).Decisions.First(d => d.Id == decision);
            var win = opt.A.Id == expected ? opt.A : opt.B;
            if (win.Target != "") Assert.Contains(s.Modifiers, m => m.Id == $"court:{court}:{decision}" && m.Multiplier == win.Multiplier);
        }
    }

    [Fact]
    public void LobbyingTipsACloseDecisionOnceAndCosts()
    {
        var s = City();
        Open(s, "isfahan", "gulf_route");
        SetMood(s, "isfahan", "saray", 70);   // gulf .63 against caravan .55: close, but ahead
        var c = s.Courts.Get("isfahan");
        var d = ForeignCourts.Def("isfahan").Decisions[1];
        Assert.Equal("gulf", ForeignCourts.Winner(s, c, d, "").Id);
        var before = s.Treasury;
        CommandHandler.Execute(s, new("court_lobby", "isfahan", Choice: "caravan"));
        Assert.Equal(ForeignCourts.LobbyCost, before - s.Treasury);
        Assert.Equal("Bu karar için zaten aracı gönderildi.", s.Courts.LobbyBlocker(s, "isfahan", "gulf"));
        var standing = s.Diplomacy.InfluenceWith("persia");
        s.Courts.Step(s);
        Assert.Equal("caravan", Last(s, "isfahan"));
        Assert.Equal(standing + 2, s.Diplomacy.InfluenceWith("persia"));
    }

    [Fact]
    public void SuratConcessionCanBeAcceptedRejectedLapseAndExpire()
    {
        SimState Offered()
        {
            var s = City();
            SetMood(s, "surat", "liman", 100); SetMood(s, "surat", "tuccar", 0);
            Open(s, "surat", "concession");
            s.Courts.Step(s);
            Assert.Equal("offered", s.Courts.Get("surat").Concession!.State);
            return s;
        }
        var accept = Offered();
        CommandHandler.Execute(accept, new("surat_concession", "", Choice: "accept"));
        Assert.Contains(accept.Modifiers, m => m.Id == "court:surat:concession");
        for (var i = 0; i < ForeignCourts.ConcessionWeeks + 1; i++) { accept.Courts.Step(accept); accept.Week++; }
        Assert.Equal("expired", accept.Courts.Get("surat").Concession!.State);

        var reject = Offered();
        var standing = reject.Diplomacy.InfluenceWith("india");
        CommandHandler.Execute(reject, new("surat_concession", "", Choice: "reject"));
        Assert.Equal("rejected", reject.Courts.Get("surat").Concession!.State);
        Assert.Equal(standing - 2, reject.Diplomacy.InfluenceWith("india"));
        Assert.Equal("Bekleyen imtiyaz teklifi yok.", reject.Courts.ConcessionBlocker(reject, "accept"));

        var lapse = Offered();
        var cash = lapse.Treasury;
        for (var i = 0; i <= ForeignCourts.Window; i++) { lapse.Courts.Step(lapse); lapse.Week++; }
        Assert.Equal("lapsed", lapse.Courts.Get("surat").Concession!.State);
        Assert.Equal(cash, lapse.Treasury);
    }

    [Fact]
    public void AGoalMetRaisesStandingAndANewRulerKeepsGoalsAndPendingBusiness()
    {
        var s = City();
        var c = s.Courts.Get("isfahan");
        c.GoalBaseline = 10; c.YearVolume = 50;
        Open(s, "isfahan", "silk_duty");
        c.Pending!.Deadline = s.Week + 20;
        s.Week = (1628 - s.StartYear) * 52 + 51;   // year end before the 1629 succession
        s.Courts.Get("surat").Concession = new() { State = "active", Until = s.Week + 60 };
        var standing = s.Diplomacy.InfluenceWith("persia");
        c.Pending.Deadline = s.Week + 20;
        s.Courts.Step(s);
        Assert.Equal(1, c.GoalsMet);
        Assert.Equal(standing + ForeignCourts.GoalStanding, s.Diplomacy.InfluenceWith("persia"));
        Assert.Equal(2, c.Ruler);
        Assert.NotNull(c.Pending);
        Assert.True(c.GoalBaseline > 0);
        Assert.Equal("active", s.Courts.Get("surat").Concession!.State);
    }

    [Fact]
    public void OttomanEventsNeverReachTheCourtsAndOtherCitiesSkipThem()
    {
        var ottoman = WarYears.Events.Select(e => e.Id).Concat(["levy", "petition", "pledge", "cizye"]).ToHashSet();
        Assert.DoesNotContain(ForeignCourts.Defs.SelectMany(d => d.Decisions), d => ottoman.Contains(d.Id));
        var s = City();
        s.CityId = "bursa_1600";
        Open(s, "venice", "grain_cap");
        s.Courts.Step(s);
        Assert.NotNull(s.Courts.Get("venice").Pending);
    }

    [Fact]
    public void CourtsSurviveSaveAndOldSavesStayQuiet()
    {
        var s = City();
        Open(s, "amsterdam", "cotton_duty");
        s.Courts.Get("amsterdam").Pending!.Deadline = s.Week + 5;
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            var b = SaveGame.Read(s.Defs, path);
            for (var i = 0; i < 60; i++) { s.Courts.Step(s); s.Week++; b.Courts.Step(b); b.Week++; }
            Assert.Equal(JsonSerializer.Serialize(s.Courts, Definitions.Json), JsonSerializer.Serialize(b.Courts, Definitions.Json));
        }
        finally { File.Delete(path); }
        var old = City();
        old.Courts = new();
        old.Courts.Step(old);
        Assert.Empty(old.Courts.Courts);
    }
}
