using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// POL-80: assembly, charter and representation by realm and period; revocation.
public class ConstitutionTests
{
    private static SimState Start(string city) =>
        SimState.Create(Definitions.Load(Path.Combine(AppContext.BaseDirectory, "data"), city), 42);

    [Fact]
    public void RightsOpenByRealmAndPeriod()
    {
        var s = Start("izmir_1600");
        s.Reputation = 70;
        Assert.Contains("tanınmaz", s.Charters.Blocker(s, "grant:temsil"));   // no representation in the Ottoman realm
        Assert.Contains("1680", s.Charters.Blocker(s, "grant:meclis"));       // the ayan assemblies come late
        Assert.Null(s.Charters.Blocker(s, "grant:berat:tuccarlar"));
        s.Week = (1680 - s.StartYear) * 52;
        Assert.Null(s.Charters.Blocker(s, "grant:meclis"));

        var v = Start("venice_1600");
        v.Reputation = 70;
        Assert.Contains("1646", v.Charters.Blocker(v, "grant:temsil"));
        Assert.Null(v.Charters.Blocker(v, "grant:meclis"));
        var a = Start("amsterdam_1600");
        a.Reputation = 0;
        Assert.Null(a.Charters.Blocker(a, "grant:temsil"));                   // the towns vote by right
    }

    [Fact]
    public void GrantsChangeOpinionAndRevokingCostsTheHolders()
    {
        var s = Start("amsterdam_1600");
        var merchants = Communities.RolesOf(s).Merchant;
        var other = s.Estates.Keys.First(e => e != merchants);
        CommandHandler.Execute(s, new("rights", Choice: "grant:meclis"));
        CommandHandler.Execute(s, new("rights", Choice: $"grant:berat:{other}"));
        CommandHandler.Execute(s, new("rights", Choice: "grant:temsil"));
        Assert.Equal(Constitution.AssemblyOpinion + Constitution.CharterOpinion, s.Charters.Opinion(s, s.Week, other));
        Assert.Equal(Constitution.AssemblyOpinion - Constitution.CharterEnvy + Constitution.RepresentationOpinion, s.Charters.Opinion(s, s.Week, merchants));
        s = s.Copy();
        var reputation = s.Reputation;
        CommandHandler.Execute(s, new("rights", Choice: "revoke:berat"));
        Assert.Equal(Constitution.AssemblyOpinion - Constitution.RevokeAnger, s.Charters.Opinion(s, s.Week, other));
        Assert.Equal(Math.Max(0, reputation - Constitution.RevokeReputation), s.Reputation);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("rights", Choice: "revoke:berat")));
        CommandHandler.Execute(s, new("rights", Choice: "revoke:meclis"));
        Assert.All(s.Estates.Keys, e => Assert.True(s.Charters.Opinion(s, s.Week, e) <= Constitution.RepresentationOpinion - Constitution.RevokeAnger + 0));
    }

    [Fact]
    public void TheCentreWithdrawsARightWhenItsLeaveLapsesWithoutPenalty()
    {
        var s = Start("izmir_1600");
        s.Reputation = 60;
        CommandHandler.Execute(s, new("rights", Choice: "grant:berat:tuccarlar"));
        s.Reputation = 45;
        s.Charters.Step(s);
        Assert.True(s.Charters.Has(Constitution.Charter));               // still within the margin
        s.Reputation = 35;
        s.Charters.Step(s);
        Assert.False(s.Charters.Has(Constitution.Charter));
        Assert.Contains(Constitution.Charter, s.Charters.Withdrawn);
        Assert.Equal(35, s.Reputation);
        Assert.Empty(s.Charters.Marks);
    }
}
