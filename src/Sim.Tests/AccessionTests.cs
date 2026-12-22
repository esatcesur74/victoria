using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// POL-63: a change of ruler at the centre, apart from the governor's own succession.
public class AccessionTests
{
    private static readonly string Root = Path.Combine(AppContext.BaseDirectory, "data");

    private static SimState Made(string city = "izmir_1600", ulong seed = 42)
    {
        var s = SimState.Create(Definitions.Load(Root, city), seed);
        CommandHandler.Execute(s, new("governor", "name", Choice: "Vali"));
        CommandHandler.Execute(s, new("governor", "background", Choice: "medrese"));
        CommandHandler.Execute(s, new("governor", "confirm"));
        s.Treasury = 50_000;
        return s;
    }

    private static void Weeks(SimState s, int weeks) { for (var i = 0; i < weeks; i++) { s.Accession.Step(s); s.Week++; } }

    private static void ToYear(SimState s, int year) { while (s.Year < year || s.Week % 52 != 1) { s.Accession.Step(s); s.Week++; } }

    [Fact]
    public void TheRulerFollowsTheHistoricalReignsOfEachState()
    {
        Assert.Equal("III. Mehmed", Accession.Current("ottoman", 1600)!.Name);
        Assert.Equal("IV. Murad", Accession.Current("ottoman", 1630)!.Name);
        Assert.Equal("Şah Cihan", Accession.Current("mughal", 1650)!.Name);
        Assert.Equal("Safi", Accession.Current("safavid", 1630)!.Name);
        var s = Made();
        ToYear(s, 1603);
        Assert.Equal("I. Ahmed", s.Accession.Ruler);
        Assert.Equal(1, s.Accession.Accessions);
        ToYear(s, 1623);
        Assert.Equal("IV. Murad", s.Accession.Ruler);
        Assert.Equal(5, s.Accession.Accessions);   // 1617, 1618, 1622, 1623
    }

    [Fact]
    public void AnOttomanAccessionSendsTheGovernorsGrantsBackForConfirmation()
    {
        var s = Made();
        ToYear(s, 1602);
        s.Charter.Policy = "guild"; s.Charter.UntilWeek = s.Week + 200;
        s.Communities.History.Add(new() { Community = "rum", Kind = Communities.Trade, Answer = "grant", Week = s.Week });
        s.Communities.Effects.Add(new() { Estate = "tuccarlar", Amount = 3, Until = s.Week + Communities.EffectWeeks });
        ToYear(s, 1603);
        var grants = s.Accession.Pending(s).ToList();
        Assert.Equal(["charter", "community"], grants.Select(g => g.Kind));
        var card = Prompts.All(s).Single(p => p.Key.StartsWith("accession:"));
        Assert.Equal(2, card.Options.Length);
        var treasury = s.Treasury;
        Prompts.Take(s, card.Options[0]);
        Assert.Equal(treasury - Accession.CharterFee, s.Treasury);
        Weeks(s, Accession.ReviewWeeks);
        Assert.True(s.Week < s.Charter.UntilWeek);                 // renewed: still in force
        Assert.Equal("lapsed", s.Communities.History.Single().Answer);   // not renewed: gone
        Assert.Equal(0, s.Communities.Opinion(s.Week, "tuccarlar"));
        Assert.Equal(-Accession.LapseOpinion, s.Accession.Opinion(s.Week, "tuccarlar"));
        Assert.Empty(s.Accession.Pending(s));
    }

    [Fact]
    public void AnUnrenewedCharterLapsesAtTheEndOfTheWindow()
    {
        var s = Made();
        ToYear(s, 1602);
        s.Charter.Policy = "guild"; s.Charter.UntilWeek = s.Week + 200;
        ToYear(s, 1603);
        Weeks(s, Accession.ReviewWeeks);
        Assert.Equal("open", s.Charter.Active(s.Week));
        Assert.Equal("Yenilenecek böyle bir imtiyaz yok.", s.Accession.Blocker(s, "charter"));
    }

    [Fact]
    public void ANewDogeLeavesVenicesGrantsInForce()
    {
        var s = Made("venice_1600");
        ToYear(s, 1605);
        s.Communities.History.Add(new() { Community = "rum", Kind = Communities.Trade, Answer = "grant", Week = s.Week });
        ToYear(s, 1606);
        Assert.Equal("Leonardo Donà", s.Accession.Ruler);
        Assert.Empty(s.Accession.Pending(s));
        Assert.Equal("grant", s.Communities.History.Single().Answer);
        Assert.Equal(-2, s.Accession.Opinion(s.Week, "patrizi"));
    }

    [Fact]
    public void ARulerChangeAndTheGovernorsSuccessionDoNotTouchEachOther()
    {
        var s = Made();
        var governor = JsonSerializer.Serialize(s.Governor, Definitions.Json);
        var family = JsonSerializer.Serialize(s.Household, Definitions.Json);
        ToYear(s, 1603);
        Assert.Equal(governor, JsonSerializer.Serialize(s.Governor, Definitions.Json));
        Assert.Equal(family, JsonSerializer.Serialize(s.Household, Definitions.Json));

        var t = Made();
        ToYear(t, 1601);
        t.Governor.Die(t, "test");
        Weeks(t, 30);
        Assert.Equal(0, t.Accession.Accessions);
        Assert.Equal("III. Mehmed", t.Accession.Ruler);
    }

    [Fact]
    public void AnOpenReviewSurvivesSaveAndLoad()
    {
        var s = Made();
        ToYear(s, 1602);
        s.Charter.Policy = "guild"; s.Charter.UntilWeek = s.Week + 200;
        ToYear(s, 1603);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            var b = SaveGame.Read(s.Defs, path);
            Assert.Equal(JsonSerializer.Serialize(s.Accession, Definitions.Json), JsonSerializer.Serialize(b.Accession, Definitions.Json));
            Assert.Single(b.Accession.Pending(b));
        }
        finally { File.Delete(path); File.Delete(path + ".bak"); }
    }
}
