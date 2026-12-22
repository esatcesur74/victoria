using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class GuildMediationTests
{
    private static SimState Split(string city, double guilds = 62, double merchants = 45)
    {
        var s = SimulationTests.City();
        var e = s.Cities[city].Estates!;
        e.Members["loncalar"].Satisfaction = guilds;
        e.Members["tuccarlar"].Satisfaction = merchants;
        GuildMediation.Review(s, s.Cities[city]);
        Assert.NotNull(e.Dispute);
        return s;
    }

    // Only the estate layer moves, so the comparison isolates the settlement.
    private static void Weeks(SimState s, string city, int n)
    {
        var c = s.Cities[city];
        for (var i = 0; i < n; i++) { c.Estates!.Step(s, c); s.Week++; }
    }

    [Fact]
    public void ADisputeOpensOnceWhenTheMoodsDrift()
    {
        var s = Split("bursa");
        var d = s.Cities["bursa"].Estates!.Dispute!;
        GuildMediation.Review(s, s.Cities["bursa"]);
        Assert.Same(d, s.Cities["bursa"].Estates!.Dispute);
        Assert.Single(s.Notifications, n => n.Contains("anlaşmazlık"));
        var calm = SimulationTests.City();
        GuildMediation.Review(calm, calm.Cities["bursa"]);
        Assert.Null(calm.Cities["bursa"].Estates!.Dispute);
        Assert.Null(calm.Cities["istanbul"].Estates?.Dispute);
    }

    [Theory]
    [InlineData("bursa", "ortaklik")]
    [InlineData("selanik", "narh")]
    public void TheBestSettlementDependsOnTheTown(string city, string best)
    {
        var results = new Dictionary<string, double>();
        foreach (var o in GuildMediation.Options)
        {
            var s = Split(city);
            s.Treasury = 1000;
            CommandHandler.Execute(s, new("guild_mediation", city, Choice: o.Id));
            Weeks(s, city, 20);
            results[o.Id] = s.Cities[city].Estates!.Target();
        }
        var worst = results.Where(r => r.Key != "kadi").MinBy(r => r.Value).Key;
        Assert.Equal(best, results.Where(r => r.Key != "kadi").MaxBy(r => r.Value).Key);
        Assert.NotEqual(best, worst);
    }

    [Fact]
    public void EachSettlementLastsItsOwnTermAndTheJudgeCostsTreasury()
    {
        var s = Split("bursa");
        s.Treasury = 1000;
        CommandHandler.Execute(s, new("guild_mediation", "bursa", Choice: "kadi"));
        Assert.Equal(800, s.Treasury);
        var e = s.Cities["bursa"].Estates!;
        Assert.Equal(3, GuildMediation.Term(e, "loncalar", s.Week));
        Assert.Equal(0, GuildMediation.Term(e, "ulema", s.Week));
        Assert.Equal(0, GuildMediation.Term(e, "tuccarlar", s.Week + 78));
        var narh = Split("bursa");
        CommandHandler.Execute(narh, new("guild_mediation", "bursa", Choice: "narh"));
        Assert.Equal(0, GuildMediation.Term(narh.Cities["bursa"].Estates!, "loncalar", narh.Week + 52));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(narh, new("guild_mediation", "bursa", Choice: "kadi")));
    }

    [Fact]
    public void ALapsedDisputeAngersBothOnceAndAHostileSideBreaksThePact()
    {
        var s = Split("selanik");
        Weeks(s, "selanik", GuildMediation.Window + 1);
        var e = s.Cities["selanik"].Estates!;
        Assert.Equal("lapsed", e.Dispute!.Choice);
        Assert.Equal(GuildMediation.LapsePenalty, GuildMediation.Term(e, "loncalar", s.Week));
        Assert.Equal(GuildMediation.LapsePenalty, GuildMediation.Term(e, "tuccarlar", s.Week));
        Assert.Single(s.Notifications, n => n.Contains("çözümsüz"));

        var b = Split("bursa");
        CommandHandler.Execute(b, new("guild_mediation", "bursa", Choice: "narh"));
        b.Cities["bursa"].Estates!.Members["tuccarlar"].Satisfaction = 10;
        GuildMediation.Review(b, b.Cities["bursa"]);
        var d = b.Cities["bursa"].Estates!.Dispute!;
        Assert.Equal(b.Week, d.Ended);
        Assert.Equal(0, GuildMediation.Term(b.Cities["bursa"].Estates!, "loncalar", b.Week));
        // A new dispute waits out the cooldown.
        GuildMediation.Review(b, b.Cities["bursa"]);
        Assert.Same(d, b.Cities["bursa"].Estates!.Dispute);
    }

    [Fact]
    public void ADisputeSurvivesASave()
    {
        var a = Split("bursa");
        CommandHandler.Execute(a, new("guild_mediation", "bursa", Choice: "ortaklik"));
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(a, path);
            var b = SaveGame.Read(a.Defs, path);
            Weeks(a, "bursa", 40); Weeks(b, "bursa", 40);
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
        }
        finally { File.Delete(path); }
    }
}
