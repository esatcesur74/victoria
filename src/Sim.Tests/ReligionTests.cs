using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

public class ReligionTests
{
    private static SimState Made(string faith, string background = "medrese")
    {
        var s = SimulationTests.City();
        s.Reputation = 50;
        CommandHandler.Execute(s, new("governor", "background", Choice: background));
        CommandHandler.Execute(s, new("governor", "faith", Choice: faith));
        CommandHandler.Execute(s, new("governor", "confirm", Choice: ""));
        return s;
    }

    [Fact]
    public void OttomanZimmiFaithsAreExactlyTheCizyePayingMillets()
    {
        var s = SimulationTests.City();
        foreach (var (id, m) in s.Defs.Millets)
            Assert.Equal(m.PaysCizye, Religion.Status(s, Religion.MilletFaith[id]) == Religion.Zimmi);
        Assert.Equal(Religion.State, Religion.Status(s, "sunni"));
    }

    [Fact]
    public void TheCountryDecidesWhichFaithMayGovern()
    {
        var s = SimulationTests.City();
        foreach (var zimmi in new[] { "ortodoks", "gregoryen", "yahudi", "katolik" })
            Assert.Contains("mühtedi", s.Governor.Blocker(s, "faith", zimmi));
        Assert.Null(s.Governor.Blocker(s, "faith", "alevi"));
        Assert.Null(s.Governor.Blocker(s, "faith", "muhtedi_rum"));
        Assert.Equal("Böyle bir din seçeneği yok.", s.Governor.Blocker(s, "faith", "zerdust"));
        CommandHandler.Execute(s, new("governor", "background", Choice: "enderun"));
        CommandHandler.Execute(s, new("governor", "confirm", Choice: ""));
        Assert.Equal("sunni", s.Governor.Faith);
    }

    [Fact]
    public void AConvertIsBackedByHisBirthCommunity()
    {
        var s = Made("muhtedi_rum");
        Assert.True(Religion.Share(s, "ortodoks") >= Religion.CommunityShare);
        Assert.Equal(6 - 2, s.Governor.Opinion(s, "ulema"));
        Assert.Equal(2, s.Governor.Opinion(s, "tuccarlar"));
        Assert.Equal(2 + 2, s.Governor.Opinion(s, "koyluler"));
        s.Governor.Step(s);
        Assert.Equal(1.03, s.Multiplier("route:venice"), 9);
        Assert.Equal(Religion.ConvertCizye, s.Governor.CizyeFactor(s, "rum"));
        Assert.Equal(1, s.Governor.CizyeFactor(s, "ermeni"));
        Assert.Equal(1, Made("sunni").Governor.CizyeFactor(s, "rum"));
    }

    [Fact]
    public void ConvertRaisesCizyeFromHisCommunityAtYearEnd()
    {
        long Cizye(string faith)
        {
            var s = Made(faith);
            s.Week = 51;
            new TaxSystem().Step(s);
            return s.TaxIncome.GetValueOrDefault("cizye") is var v ? (long)v : 0;
        }
        var plain = Cizye("sunni");
        Assert.True(plain > 0);
        Assert.InRange(Cizye("muhtedi_rum"), plain * 1.09, plain * 1.11);
    }

    [Fact]
    public void AStrangerToTheCityLosesThePeasants()
    {
        var s = Made("sunni");
        foreach (var p in s.Pops.Where(p => p.Millet == "muslim")) p.Size /= 4;
        Assert.True(s.Governor.Acceptance(s) < Religion.LowAcceptance);
        Assert.Equal(-2, s.Governor.Opinion(s, "koyluler") - 2);
    }

    [Fact]
    public void AHiddenKizilbasCanBeExposedOnceAndOthersDrawNoRandom()
    {
        var sunni = Made("sunni");
        var state = sunni.Random.State;
        for (var i = 0; i < 60; i++) { sunni.Governor.Step(sunni); sunni.Week++; }
        Assert.Equal(state, sunni.Random.State);

        var s = Made("alevi");
        s.Household = new();   // keep this governor alive for the whole search (family illness can end him)
        Assert.Equal(6 - 1, s.Governor.Opinion(s, "ulema"));
        Assert.Equal(4, s.Governor.Opinion(s, "yeniceri"));
        for (var i = 0; i < 52 * 300 && !s.Governor.Exposed; i++) { s.Reputation = 50; s.Governor.Age = 0; s.Governor.Step(s); s.Week++; }
        Assert.True(s.Governor.Exposed);
        Assert.Equal(50 - Religion.ExposureReputation, s.Reputation);
        Assert.Equal(6 - 1 - Religion.ExposureUlema, s.Governor.Opinion(s, "ulema"));
        var after = s.Random.State;
        for (var i = 0; i < 104; i++) { s.Governor.Step(s); s.Week++; }
        Assert.Equal(after, s.Random.State);
    }
}
