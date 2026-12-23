using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// POL-72: secret societies from repression, exposure, crackdown and reconciliation.
public class SecretSocietyTests
{
    private static SimState Pressed()
    {
        var s = DynastyTests.Governed();
        s.Treasury = 10_000;
        foreach (var e in s.Estates.Values.Take(2)) e.Satisfaction = 20;
        return s;
    }

    private static void Weeks(SimState s, int n) { for (var i = 0; i < n; i++) { s.Society.Step(s); s.Week++; } }

    [Fact]
    public void NoPressureNoSocietyAndPressureFoundsOneThatBursts()
    {
        var s = DynastyTests.Governed();
        foreach (var e in s.Estates.Values) e.Satisfaction = 60;
        Weeks(s, 520);
        Assert.Null(s.Society.Active);

        s = Pressed();
        Assert.True(s.Society.Pressure(s) >= SecretSociety.MinPressure);
        for (var i = 0; i < 520 && s.Society.Bursts == 0; i++)
        {
            s.Society.Step(s);
            if (s.Society.Pending(s)) s.Society.Answer(s, "ignore");
            s.Week++;
        }
        Assert.NotNull(s.Society.Active);
        Assert.Equal(s.Estates.OrderBy(e => e.Value.Satisfaction).ThenBy(e => e.Key, StringComparer.Ordinal).First().Key, s.Society.Active!.Founder);
        Assert.Equal(1, s.Society.Bursts);
    }

    private static SimState Exposed()
    {
        var s = Pressed();
        for (var i = 0; i < 2000 && !s.Society.Pending(s); i++) { s.Society.Step(s); s.Week++; }
        Assert.True(s.Society.Pending(s));
        return s;
    }

    [Fact]
    public void ACrackdownEndsTheCellButRaisesThePressure()
    {
        var s = Exposed();
        var pressure = s.Society.Pressure(s);
        var founder = s.Society.Active!.Founder;
        CommandHandler.Execute(s, new("society", Choice: "crush"));
        Assert.Null(s.Society.Active);
        Assert.Equal(pressure + 1, s.Society.Pressure(s));
        Assert.Equal(-SecretSociety.CrushAnger, s.Society.Opinion(s.Week, founder));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("society", Choice: "crush")));
    }

    [Fact]
    public void AfterReconciliationTheSocietyDissolvesAndStaysAwayAcrossASave()
    {
        var s = Exposed();
        var founder = s.Society.Active!.Founder;
        var bursts = s.Society.Bursts;
        CommandHandler.Execute(s, new("society", Choice: "reconcile"));
        Assert.Equal(SecretSociety.ReconcileOpinion, s.Society.Opinion(s.Week, founder));
        s = s.Copy();
        Weeks(s, SecretSociety.DissolveWeeks + 1);
        Assert.Null(s.Society.Active);
        Weeks(s, SecretSociety.QuietWeeks - SecretSociety.DissolveWeeks - 2);   // same pressure: it does not return
        Assert.Null(s.Society.Active);
        Assert.Equal(bursts, s.Society.Bursts);
    }

    [Fact]
    public void AnUnansweredExposureIsIgnoredWithoutMoney()
    {
        var s = Exposed();
        var treasury = s.Treasury;
        Weeks(s, SecretSociety.AnswerWeeks);
        Assert.False(s.Society.Pending(s));
        Assert.NotNull(s.Society.Active);
        Assert.Equal(treasury, s.Treasury);
    }
}
