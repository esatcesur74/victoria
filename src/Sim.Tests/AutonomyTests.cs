using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

// POL-64: autonomy and break-away demands.
public class AutonomyTests
{
    private static readonly string Root = Path.Combine(AppContext.BaseDirectory, "data");

    private static SimState Made(string city = "izmir_1600", ulong seed = 42)
    {
        var s = SimState.Create(Definitions.Load(Root, city), seed);
        CommandHandler.Execute(s, new("governor", "name", Choice: "Vali"));
        CommandHandler.Execute(s, new("governor", "background", Choice: "medrese"));
        CommandHandler.Execute(s, new("governor", "confirm"));
        s.Treasury = 50_000;
        s.Reputation = 60;
        foreach (var e in s.Estates.Values) e.Satisfaction = 60;
        return s;
    }

    private static void Weeks(SimState s, int weeks, Func<SimState, bool>? until = null)
    {
        for (var i = 0; i < weeks && !(until?.Invoke(s) ?? false); i++) { s.Autonomy.Step(s); s.Week++; }
    }

    private static Autonomy.Demand Ask(SimState s, string kind = "vergi")
    {
        s.Autonomy.Seeded = true;
        s.Autonomy.Open = new() { Id = 1, Estate = s.Estates.Keys.Order(StringComparer.Ordinal).First(), Kind = kind, Deadline = s.Week + Autonomy.AnswerWeeks };
        return s.Autonomy.Open;
    }

    [Fact]
    public void TheStrongestUnhappyEstateAsksAndTheCityDrawsNothing()
    {
        var calm = Made();
        Weeks(calm, 520);
        Assert.Null(calm.Autonomy.Open);

        var s = Made();
        foreach (var e in s.Estates.Values) e.Satisfaction = 30;
        var strongest = s.Estates.OrderByDescending(e => e.Value.Power).ThenBy(e => e.Key, StringComparer.Ordinal).First().Key;
        var state = s.Random.State;
        Weeks(s, 520, x => x.Autonomy.Open != null);
        Assert.Equal(state, s.Random.State);
        Assert.Equal(strongest, s.Autonomy.Open!.Estate);
    }

    [Fact]
    public void AConcessionCostsEveryWeekForTwoYearsAndPleasesTheEstate()
    {
        var s = Made();
        var d = Ask(s);
        var card = Prompts.All(s).Single(p => p.Key == "autonomy:1:1");
        Prompts.Take(s, card.Options[0]);
        Assert.Null(s.Autonomy.Open);
        Assert.Equal(Autonomy.ConcedeOpinion, s.Autonomy.Opinion(s.Week, d.Estate));
        var treasury = s.Treasury;
        Weeks(s, 10);
        Assert.Equal(treasury - 10 * Autonomy.TaxWage, s.Treasury);
        Weeks(s, Autonomy.TermWeeks);
        var after = s.Treasury;
        Weeks(s, 5);
        Assert.Equal(after, s.Treasury);
        Assert.Equal(0, s.Autonomy.Opinion(s.Week, d.Estate));

        var t = Made();
        Ask(t, "yetki");
        var risk = t.InspectionRisk;
        CommandHandler.Execute(t, new("autonomy", Choice: "bargain"));
        Assert.Equal(risk + Autonomy.AuthorityRisk / 2, t.InspectionRisk, 6);
        Assert.Equal(Autonomy.AuthorityWage / 2, t.Autonomy.Concessions.Single().Wage);
    }

    [Fact]
    public void OutsideATimeOfWeaknessARefusalStopsAtTheProtest()
    {
        var s = Made();
        while (s.Year < 1612) s.Week += 52;
        Assert.False(Autonomy.Weak("ottoman", s.Year));
        var d = Ask(s);
        CommandHandler.Execute(s, new("autonomy", Choice: "refuse"));
        Assert.Equal(2, d.Level);
        Assert.False(s.Autonomy.Pending(s.Week));
        Weeks(s, Autonomy.ReturnWeeks + 1);
        Assert.True(s.Autonomy.Pending(s.Week));
        Assert.Contains(Prompts.All(s), p => p.Key == "autonomy:1:2");
        CommandHandler.Execute(s, new("autonomy", Choice: "refuse"));
        Assert.Equal(60 - Autonomy.ProtestReputation, s.Reputation);
        Assert.Null(s.Autonomy.Open);
        Assert.Equal(-2 * Autonomy.RefuseOpinion, s.Autonomy.Opinion(s.Week, d.Estate));
    }

    [Fact]
    public void InACelaliYearTheProtestBecomesABreakAwayDemand()
    {
        var s = Made();
        Assert.True(Autonomy.Weak("ottoman", s.Year));
        var d = Ask(s);
        CommandHandler.Execute(s, new("autonomy", Choice: "refuse"));
        Weeks(s, Autonomy.ReturnWeeks + 1);
        CommandHandler.Execute(s, new("autonomy", Choice: "refuse"));
        Weeks(s, Autonomy.ReturnWeeks + 1);
        Assert.Equal(3, d.Level);
        Assert.Contains(Prompts.All(s), p => p.Key == "autonomy:1:3");
        var treasury = s.Treasury;
        CommandHandler.Execute(s, new("autonomy", Choice: "refuse"));
        Assert.Equal(treasury - Autonomy.Suppression, s.Treasury);
        Assert.Equal(60 - Autonomy.ProtestReputation - Autonomy.BreakRefuseReputation, s.Reputation);
        Assert.Null(s.Autonomy.Open);
    }

    [Fact]
    public void ConcedingABreakAwayCostsTheCentresTrust()
    {
        var s = Made("surat_1600");
        while (s.Year < 1664) s.Week += 52;
        var d = Ask(s);
        d.Level = 3;
        CommandHandler.Execute(s, new("autonomy", Choice: "concede"));
        Assert.Equal(60 - Autonomy.BreakConcedeReputation, s.Reputation);
        Assert.Equal(Autonomy.BreakWage, s.Autonomy.Concessions.Single().Wage);
        Assert.False(Autonomy.Weak("dutch", 1650));
        Assert.True(Autonomy.Weak("venetian", 1606));
    }

    [Fact]
    public void AnUnansweredDemandIsRefusedOnceAndSurvivesSaveAndLoad()
    {
        var s = Made();
        while (s.Year < 1612) s.Week += 52;
        var d = Ask(s);
        Weeks(s, Autonomy.AnswerWeeks);
        Assert.Equal(2, d.Level);
        Assert.Single(s.Autonomy.History);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            var b = SaveGame.Read(s.Defs, path);
            Assert.Equal(JsonSerializer.Serialize(s.Autonomy, Definitions.Json), JsonSerializer.Serialize(b.Autonomy, Definitions.Json));
        }
        finally { File.Delete(path); File.Delete(path + ".bak"); }
    }
}
