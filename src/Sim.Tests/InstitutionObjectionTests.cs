using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class InstitutionObjectionTests
{
    // Istanbul in 1620: the avarız foundation is on time, the garrison loses leverage.
    private static SimState Announced()
    {
        var s = SimulationTests.City();
        s.Week = (1620 - s.StartYear) * 52;
        var c = s.Cities["istanbul"];
        c.Treasury = 5000;
        c.ServiceDebt = 1;
        CommandHandler.Execute(s, new("city_institution", "istanbul", Choice: "avariz_vakfi"));
        return s;
    }

    private static CityEconomy Istanbul(SimState s) => s.Cities["istanbul"];

    private static void Weeks(SimState s, int n)
    {
        for (var i = 0; i < n; i++, s.Week++) Istanbul(s).Estates!.Step(s, Istanbul(s));
    }

    [Fact]
    public void TheLoserIsNamedAndNothingWorksBeforeOpening()
    {
        var s = Announced();
        var e = Istanbul(s).Estates!;
        Assert.Equal("yeniceri", e.Objection!.Loser);
        Assert.Equal(5000 - 500, Istanbul(s).Treasury);
        Weeks(s, 3);
        Assert.DoesNotContain("avariz_vakfi", e.Institutions);
        Assert.Equal(15, Institution.ServiceDebtPenalty(e));
        Assert.Equal(0, Institution.Bias(e, "ulema", s.Week));
        Assert.Equal(5000 - 500, Istanbul(s).Treasury); // no upkeep yet
        Assert.Equal("Önceki kurumun itirazı sürüyor.", Institution.AvarizVakfi.Blocker(s, Istanbul(s)));
    }

    [Fact]
    public void NegotiationOpensSoonerAtACostPostponementLaterWithAnImpatientSponsor()
    {
        var talk = Announced();
        CommandHandler.Execute(talk, new("institution_objection", "istanbul", Choice: "negotiate"));
        var wait = Announced();
        CommandHandler.Execute(wait, new("institution_objection", "istanbul", Choice: "postpone"));

        Assert.Equal(5000 - 500 - InstitutionObjection.Compensation(500), Istanbul(talk).Treasury);
        Assert.Equal(5000 - 500, Istanbul(wait).Treasury);
        Assert.Equal(InstitutionObjection.Impatience, InstitutionObjection.Term(Istanbul(wait).Estates!, "ulema", wait.Week));
        Assert.Equal(0, InstitutionObjection.Term(Istanbul(wait).Estates!, "yeniceri", wait.Week));
        Assert.Equal(InstitutionObjection.NegotiateGrudge, InstitutionObjection.Term(Istanbul(talk).Estates!, "yeniceri", talk.Week));

        Weeks(talk, InstitutionObjection.NegotiateWeeks + 1);
        Weeks(wait, InstitutionObjection.NegotiateWeeks + 1);
        Assert.Contains("avariz_vakfi", Istanbul(talk).Estates!.Institutions);
        Assert.DoesNotContain("avariz_vakfi", Istanbul(wait).Estates!.Institutions);
        Assert.True(Istanbul(wait).Estates!.Members["ulema"].Satisfaction < Istanbul(talk).Estates!.Members["ulema"].Satisfaction);

        Weeks(wait, InstitutionObjection.PostponeWeeks - InstitutionObjection.NegotiateWeeks);
        Assert.Contains("avariz_vakfi", Istanbul(wait).Estates!.Institutions);
        Assert.Equal(0, InstitutionObjection.Term(Istanbul(wait).Estates!, "ulema", wait.Week));
        Assert.Single(wait.Notifications, n => n.Contains("Avarız vakfı kuruldu"));
    }

    [Fact]
    public void IgnoringTheObjectionImposesTheInstitutionWithALongGrudge()
    {
        var s = Announced();
        Weeks(s, InstitutionObjection.Window + 1);
        var o = Istanbul(s).Estates!.Objection!;
        Assert.Equal("imposed", o.Choice);
        Assert.Contains("avariz_vakfi", Istanbul(s).Estates!.Institutions);
        Assert.Equal(InstitutionObjection.Imposed, InstitutionObjection.Term(Istanbul(s).Estates!, "yeniceri", s.Week));
        Assert.Equal(0, InstitutionObjection.Term(Istanbul(s).Estates!, "yeniceri", o.GrudgeUntil));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("institution_objection", "istanbul", Choice: "negotiate")));
    }

    [Fact]
    public void AnObjectionSurvivesASaveAndOpensOnce()
    {
        var a = Announced();
        CommandHandler.Execute(a, new("institution_objection", "istanbul", Choice: "postpone"));
        Weeks(a, 5);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            Weeks(a, 40); Weeks(b, 40);
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
            Assert.Single(b.Cities["istanbul"].Estates!.Institutions, i => i == "avariz_vakfi");
        }
        finally { File.Delete(path); }
    }
}
