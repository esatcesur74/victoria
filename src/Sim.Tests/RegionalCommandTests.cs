using Sim.Core;
using Sim.Economy;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class RegionalCommandTests
{
    [Fact]
    public void NewsAndSpendingLimitsSurviveARealSave()
    {
        var s = SimulationTests.City();
        CommandHandler.Execute(s,new("regional_management","bursa",1));
        CommandHandler.Execute(s,new("automation_limit",Value:80));
        CommandHandler.Execute(s,new("city_technique","bursa",Choice:"persia"));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s,new("city_training","bursa")));
        var runner = new TickRunner();
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s,path);
            s = SaveGame.Read(s.Defs,path);
        }
        finally { File.Delete(path); }
        Assert.Contains("bursa",s.Network.Rivals);
        Assert.Equal(80,s.Network.WeeklyLimit);
        Assert.Contains(s.CommandLog,c => c.Command.Type == "city_technique");
        for (int i = 0; i < 4; i++)
        {
            s.Paused = false;
            Assert.True(runner.Advance(s));
        }
        var town = s.Cities["bursa"];
        Assert.Equal(KnowledgeStage.Reported,town.Innovation!.Stage);
        var before = town.Treasury;
        CommandHandler.Execute(s,new("city_training","bursa"));
        Assert.Equal(before-300,town.Treasury);
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s,new("city_training","bursa")));
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s,new("regional_management","bursa",0)));
    }

    [Fact]
    public void InvalidSetupDoesNotWriteCommandsOrSpendFunds()
    {
        var s = SimulationTests.City();
        int count = s.CommandLog.Count;
        foreach (var command in new PlayerCommand[] { new("automation_limit",Value:-1),
            new("automation_limit",Value:.5),new("city_technique","bursa",Choice:"missing"),
            new("regional_management","unknown",1) })
            Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s,command));
        Assert.Equal(count,s.CommandLog.Count);
        Assert.Equal(long.MaxValue,s.Network.WeeklyLimit);
        Assert.Null(s.Cities["bursa"].Innovation);
    }
}
