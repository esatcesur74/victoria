using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// POL-60: bribes, secret deals and exposure.
public class BriberyTests
{
    private static SimState Made(ulong seed = 42, params string[] traits)
    {
        var s = SimState.Create(SimulationTests.Data(), seed);
        CommandHandler.Execute(s, new("governor", "name", Choice: "Hasan Paşa"));
        CommandHandler.Execute(s, new("governor", "background", Choice: "medrese"));
        foreach (var t in traits) CommandHandler.Execute(s, new("governor", "add", Choice: t));
        CommandHandler.Execute(s, new("governor", "confirm"));
        s.Treasury = 50_000;
        s.Reputation = 60;
        return s;
    }

    // Steps only the bribery clock until an offer arrives.
    private static Bribery.Offer Wait(SimState s)
    {
        for (var i = 0; i < 52 * 30 && s.Bribes.Pending == null; i++) { s.Bribes.Step(s); s.Week++; }
        return s.Bribes.Pending ?? throw new Xunit.Sdk.XunitException("no offer in 30 years");
    }

    [Fact]
    public void OffersComeOnlyToAConfirmedGovernorAndDrawNothingFromTheCity()
    {
        var plain = SimState.Create(SimulationTests.Data(), 9);
        for (var i = 0; i < 520; i++) { plain.Bribes.Step(plain); plain.Week++; }
        Assert.Null(plain.Bribes.Pending);
        Assert.Empty(plain.Bribes.Deals);

        var s = Made(9);
        var state = s.Random.State;
        var o = Wait(s);
        Assert.Equal(state, s.Random.State);
        Assert.InRange(o.Amount, Bribery.MinBribe, Bribery.MaxBribe);
        Assert.Contains(o.Estate, s.Estates.Keys);
    }

    [Fact]
    public void AcceptingFillsTheFamilyPurseCostsTheCityAndLeavesEvidence()
    {
        var s = Made();
        var o = Wait(s);
        var purse = s.Household.Purse; var treasury = s.Treasury;
        var card = Prompts.All(s).Single(p => p.Key == $"bribe:{o.Id}");
        Assert.Equal(3, card.Options.Length);
        Prompts.Take(s, card.Options[0]);
        Assert.Equal(purse + o.Amount, s.Household.Purse);
        Assert.Equal(treasury - (long)(o.Amount * Bribery.PublicLoss), s.Treasury);
        Assert.Equal(Bribery.Favour, s.Bribes.Opinion(s.Week, o.Estate));
        Assert.Equal(1, s.Bribes.Hidden);
        Assert.Null(s.Bribes.Pending);
        Assert.Equal("Bekleyen teklif yok.", s.Bribes.Blocker(s, "accept"));
        Assert.Equal(0, s.Bribes.Opinion(s.Week + Bribery.OpinionWeeks, o.Estate));
    }

    [Fact]
    public void RefusingCoolsTheEstateAndReportingWinsReputationAndAnEnemy()
    {
        var s = Made(3);
        var o = Wait(s);
        CommandHandler.Execute(s, new("bribe", Choice: "refuse"));
        Assert.Equal(-Bribery.Snub, s.Bribes.Opinion(s.Week, o.Estate));
        Assert.Equal(0, s.Bribes.Hidden);

        var r = Made(4);
        var p = Wait(r);
        CommandHandler.Execute(r, new("bribe", Choice: "report"));
        Assert.Equal(60 + Bribery.ReportReputation, r.Reputation);
        Assert.Equal(-Bribery.Enmity, r.Bribes.Opinion(r.Week, p.Estate));
    }

    [Fact]
    public void AnUnansweredOfferIsWithdrawnAndATreasuryThatCannotPayBlocksAcceptance()
    {
        var s = Made(6);
        var o = Wait(s);
        s.Treasury = 10;
        Assert.StartsWith("Hazine bu kaybı karşılayamaz", s.Bribes.Blocker(s, "accept"));
        Assert.Null(s.Bribes.Blocker(s, "report"));
        while (s.Bribes.Pending != null) { s.Bribes.Step(s); s.Week++; }
        Assert.Equal("refuse", s.Bribes.Deals.Single().Choice);
        Assert.True(s.Week <= o.Deadline);
    }

    [Fact]
    public void ExposureIsChargedOnceFromTheFamilyPurseFirstThenTheSecondDismisses()
    {
        var s = Made(8);
        var o = Wait(s);
        CommandHandler.Execute(s, new("bribe", Choice: "accept"));
        s.Household.Purse = o.Amount;   // can pay half of the double restitution
        s.InspectionRestitution = 0;
        s.Bribes.Expose(s);
        Assert.Equal(60 - Bribery.ExposureReputation, s.Reputation);
        Assert.Equal(0, s.Household.Purse);
        Assert.Equal(o.Amount, s.InspectionRestitution);
        Assert.Equal(s.Week + Bribery.ProbationWeeks, s.InspectionProbationUntil);
        Assert.Equal(1, s.Bribes.Strikes);
        s.Bribes.Expose(s);
        Assert.Equal(60 - Bribery.ExposureReputation, s.Reputation);
        Assert.Equal(1, s.Bribes.Strikes);
        Assert.False(s.GameOver);

        Wait(s);
        CommandHandler.Execute(s, new("bribe", Choice: "accept"));
        s.Bribes.Expose(s);
        Assert.True(s.GameOver);
        Assert.True(s.Dismissed);
        Assert.Contains("Rüşvet", s.EndReason);
    }

    [Fact]
    public void TheCorruptFlawInvitesMoreOffers()
    {
        int Count(params string[] traits)
        {
            var n = 0;
            foreach (var seed in Enumerable.Range(1, 20))
            {
                var s = Made((ulong)seed, traits);
                for (var i = 0; i < 52 * 10; i++) { s.Bribes.Step(s); s.Week++; if (s.Bribes.Pending != null) { n++; s.Bribes.Answer(s, "refuse"); } }
            }
            return n;
        }
        Assert.True(Count("rusvetci") > Count() * 1.4);
    }

    [Fact]
    public void DealsSurviveSaveAndLoad()
    {
        var s = Made(11);
        Wait(s);
        CommandHandler.Execute(s, new("bribe", Choice: "accept"));
        Wait(s);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            var b = SaveGame.Read(s.Defs, path);
            Assert.Equal(JsonSerializer.Serialize(s.Bribes, Definitions.Json), JsonSerializer.Serialize(b.Bribes, Definitions.Json));
        }
        finally { File.Delete(path); File.Delete(path + ".bak"); }
    }
}
