using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// POL-62: religious communities ask for representation and trade; the city's law sets the answers.
public class CommunityTests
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

    private static Communities.Request Ask(SimState s, string community, string kind)
    {
        s.Communities.Seeded = true;
        s.Communities.Pending = new() { Id = 1, Community = community, Kind = kind, Deadline = s.Week + Communities.AnswerWeeks };
        return s.Communities.Pending;
    }

    [Fact]
    public void PetitionsArriveOnlyUnderAConfirmedGovernorAndDrawNothingFromTheCity()
    {
        var plain = SimState.Create(Definitions.Load(Root, "izmir_1600"), 3);
        for (var i = 0; i < 520; i++) { plain.Communities.Step(plain); plain.Week++; }
        Assert.Null(plain.Communities.Pending);

        var s = Made();
        var state = s.Random.State;
        for (var i = 0; i < 52 * 20 && s.Communities.Pending == null; i++) { s.Communities.Step(s); s.Week++; }
        Assert.Equal(state, s.Random.State);
        var p = s.Communities.Pending!;
        Assert.Contains(Communities.Of(s), c => c.Id == p.Community);
        Assert.Contains(p.Kind, new[] { Communities.Representation, Communities.Trade });
    }

    [Fact]
    public void TheSameJewishTradePetitionIsOpenInIzmirButLimitedInVenice()
    {
        var izmir = Made();
        Ask(izmir, "yahudi", Communities.Trade);
        Assert.Null(izmir.Communities.Blocker(izmir, "grant"));

        var venice = Made("venice_1600");
        Ask(venice, "yahudi", Communities.Trade);
        Assert.StartsWith("Condotta", venice.Communities.Blocker(venice, "grant"));
        Assert.Null(venice.Communities.Blocker(venice, "limited"));
        var card = Prompts.All(venice).Single(p => p.Key == "community:1");
        Assert.NotNull(card.Options[0].Blocker);
        var treasury = venice.Treasury;
        Prompts.Take(venice, card.Options[1]);
        Assert.Equal(treasury + Communities.LimitedFee, venice.Treasury);
        Assert.Equal(1, venice.Communities.Opinion(venice.Week, "mercanti"));
        Assert.Equal(-1, venice.Communities.Opinion(venice.Week, "chiesa"));
    }

    [Fact]
    public void ACatholicChurchStandsUnderAConsulInIzmirButOnlyHiddenInAmsterdam()
    {
        var frenk = Communities.Table["ottoman"].Single(c => c.Id == "frenk");
        var katolik = Communities.Table["dutch"].Single(c => c.Id == "katolik");
        Assert.NotNull(Communities.Law("ottoman", frenk, Communities.Representation, "grant"));
        Assert.Null(Communities.Law("ottoman", frenk, Communities.Representation, "limited"));
        Assert.StartsWith("Açık ibadet", Communities.Law("dutch", katolik, Communities.Representation, "grant"));
        var sefarad = Communities.Table["dutch"].Single(c => c.Id == "yahudi");
        Assert.Null(Communities.Law("dutch", sefarad, Communities.Representation, "grant"));
        var julfa = Communities.Table["safavid"].Single(c => c.Id == "ermeni");
        Assert.Null(Communities.Law("safavid", julfa, Communities.Representation, "grant"));
        foreach (var (j, list) in Communities.Table)
            foreach (var c in list)
                foreach (var kind in new[] { Communities.Representation, Communities.Trade })
                    Assert.Null(Communities.Law(j, c, kind, "refuse"));
    }

    [Fact]
    public void GrantingATradeRightPaysAFeeAndSetsMerchantsAgainstGuildsAndClergy()
    {
        var s = Made();
        Ask(s, "rum", Communities.Trade);
        var treasury = s.Treasury;
        CommandHandler.Execute(s, new("community", Choice: "grant"));
        Assert.Equal(treasury + Communities.GrantFee, s.Treasury);
        Assert.Equal(3, s.Communities.Opinion(s.Week, "tuccarlar"));
        Assert.Equal(-2, s.Communities.Opinion(s.Week, "loncalar"));
        Assert.Equal(-2, s.Communities.Opinion(s.Week, "ulema"));
        Assert.Equal(0, s.Communities.Opinion(s.Week + Communities.EffectWeeks, "tuccarlar"));
        Assert.Equal("Bekleyen cemaat dilekçesi yok.", s.Communities.Blocker(s, "grant"));
    }

    [Fact]
    public void ARestrictedCommunityProvokesTheClergyMoreAndAnUnansweredPetitionCountsAsRefused()
    {
        var s = Made("isfahan_1600");
        Ask(s, "zerdust", Communities.Trade);
        CommandHandler.Execute(s, new("community", Choice: "grant"));
        Assert.Equal(-3, s.Communities.Opinion(s.Week, "sii_ulema"));

        var t = Made("surat_1600");
        Ask(t, "parsi", Communities.Representation);
        for (var i = 0; i < Communities.AnswerWeeks && t.Communities.Pending != null; i++) { t.Communities.Step(t); t.Week++; }
        Assert.Equal("refuse", t.Communities.History.Single().Answer);
        Assert.Equal(-2, t.Communities.Opinion(t.Week, "tuccar"));
    }

    [Fact]
    public void CommunityPetitionsSurviveSaveAndLoad()
    {
        var s = Made();
        Ask(s, "ermeni", Communities.Representation);
        CommandHandler.Execute(s, new("community", Choice: "grant"));
        Ask(s, "frenk", Communities.Trade);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            var b = SaveGame.Read(s.Defs, path);
            Assert.Equal(JsonSerializer.Serialize(s.Communities, Definitions.Json), JsonSerializer.Serialize(b.Communities, Definitions.Json));
        }
        finally { File.Delete(path); File.Delete(path + ".bak"); }
    }
}
