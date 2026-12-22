using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

// POL-65: targeted embargo, exemption, lifting; neutral lines and cargo at sea are untouched.
public class EmbargoTests
{
    private static readonly string Root = Path.Combine(AppContext.BaseDirectory, "data");

    private static SimState Made()
    {
        var s = SimState.Create(Definitions.Load(Root, "izmir_1600"), 42);
        s.Treasury = 50_000;
        return s;
    }

    private static double Cap(SimState s, string route) => TradeSystem.EffectiveCapacity(s, s.Routes.Single(r => r.Id == route));

    [Fact]
    public void AnEmbargoCutsOnlyItsOwnLineAndExemptionReopensHalf()
    {
        var s = Made();
        var london = Cap(s, "london"); var marseille = Cap(s, "marseille");
        var standing = s.Diplomacy.InfluenceWith("london");
        CommandHandler.Execute(s, new("embargo", "london", Choice: "impose"));
        Assert.Equal(london * Embargo.Banned, Cap(s, "london"), 6);
        Assert.Equal(marseille, Cap(s, "marseille"), 6);
        Assert.Equal(standing - Embargo.Standing, s.Diplomacy.InfluenceWith("london"));
        Assert.Equal(-Embargo.MerchantAnger, s.Embargo.Opinion(s, "tuccarlar"));
        Assert.Equal(0, s.Embargo.Opinion(s, "ulema"));
        CommandHandler.Execute(s, new("embargo", "london", Choice: "exempt"));
        Assert.Equal(london * Embargo.Exempted, Cap(s, "london"), 6);
        Assert.Equal(-Embargo.ExemptAnger, s.Embargo.Opinion(s, "tuccarlar"));
        CommandHandler.Execute(s, new("embargo", "london", Choice: "lift"));
        Assert.Equal(london, Cap(s, "london"), 6);
        Assert.Equal(0, s.Embargo.Opinion(s, "tuccarlar"));
    }

    [Fact]
    public void DomesticAndClosedLinesCannotBeEmbargoed()
    {
        var s = Made();
        Assert.Equal("Devletin kendi hattına ambargo konamaz.", s.Embargo.Blocker(s, "istanbul", "impose"));
        Assert.Equal("Böyle bir ticaret hattı yok.", s.Embargo.Blocker(s, "nowhere", "impose"));
        Assert.Equal("Bu hatta ambargo yok.", s.Embargo.Blocker(s, "london", "lift"));
        s.Week = (1650 - s.StartYear) * 52;
        Assert.Equal("Hat zaten kapalı.", s.Embargo.Blocker(s, "venice", "impose"));
        CommandHandler.Execute(s, new("embargo", "london", Choice: "impose"));
        Assert.Equal("Bu hatta zaten ambargo var.", s.Embargo.Blocker(s, "london", "impose"));
    }

    [Fact]
    public void CargoAlreadyAtSeaStillArrives()
    {
        var s = Made();
        var owner = s.Routes.Single(r => r.Id == "london").OwnerId;
        s.Cargoes.Add(new() { RouteId = "london", GoodId = s.Defs.Goods.Keys.First(), OwnerId = owner, Quantity = 10, ArrivalWeek = s.Week + 3, Export = true, Payment = 100 });
        var cash = s.Owners.Single(o => o.Id == owner).Cash;
        CommandHandler.Execute(s, new("embargo", "london", Choice: "impose"));
        Assert.Single(s.Cargoes, c => c.RouteId == "london" && c.Quantity == 10 && c.ArrivalWeek == s.Week + 3);
        s.Week += 3;
        new TradeSystem().Step(s);
        Assert.DoesNotContain(s.Cargoes, c => c.RouteId == "london" && c.Export && c.Payment == 100);
    }

    [Fact]
    public void ThePartnerOffersAnIndemnityAndARejectedOfferReturnsLater()
    {
        var s = Made();
        CommandHandler.Execute(s, new("embargo", "london", Choice: "impose"));
        for (var i = 0; i < Embargo.OfferAfter + 1; i++) { s.Embargo.Step(s); s.Week++; }
        var card = Prompts.All(s).Single(p => p.Key.StartsWith("embargo:london:"));
        Prompts.Take(s, card.Options[1]);
        Assert.NotNull(s.Embargo.Get("london"));
        Assert.Equal("Bekleyen bir uzlaşma teklifi yok.", s.Embargo.Blocker(s, "london", "accept"));
        for (var i = 0; i < Embargo.OfferAgain + 1; i++) { s.Embargo.Step(s); s.Week++; }
        var treasury = s.Treasury;
        CommandHandler.Execute(s, new("embargo", "london", Choice: "accept"));
        Assert.Equal(treasury + Embargo.Indemnity, s.Treasury);
        Assert.Null(s.Embargo.Get("london"));
        Assert.DoesNotContain(s.Modifiers, m => m.Id == Embargo.Id("london"));
    }

    [Fact]
    public void AnUnansweredOfferLapsesAndTheEmbargoSurvivesSaveAndLoad()
    {
        var s = Made();
        CommandHandler.Execute(s, new("embargo", "marseille", Choice: "impose"));
        for (var i = 0; i < Embargo.OfferAfter + Embargo.AnswerWeeks + 1; i++) { s.Embargo.Step(s); s.Week++; }
        Assert.False(s.Embargo.Offered(s, s.Embargo.Get("marseille")!));
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            var b = SaveGame.Read(s.Defs, path);
            Assert.Equal(JsonSerializer.Serialize(s.Embargo, Definitions.Json), JsonSerializer.Serialize(b.Embargo, Definitions.Json));
            Assert.Equal(Cap(s, "marseille"), Cap(b, "marseille"), 6);
        }
        finally { File.Delete(path); File.Delete(path + ".bak"); }
    }
}
