using Sim.Core;
using Sim.Economy;
using Sim.Events;
using Xunit;

namespace Sim.Tests;

public class BugHuntRegressionTests
{
    [Fact]
    public void ResumedCommandLineBalanceRetainsCumulativeValueAdded()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root.Parent is not null && !File.Exists(Path.Combine(root.FullName, "Victoria.sln"))) root = root.Parent;
        var output = Path.Combine(root.FullName, "reports", "bughunt1", "resume-regression");
        var cli = Path.Combine(AppContext.BaseDirectory, "sim-cli.dll");
        var bundled = Path.Combine(root.FullName, ".tools", "dotnet", "dotnet.exe");
        var host = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? (File.Exists(bundled) ? bundled : "dotnet");
        void Run(string name, int years, params string[] extra)
        {
            var start = new System.Diagnostics.ProcessStartInfo(host) { UseShellExecute = false, WorkingDirectory = root.FullName };
            foreach (var arg in new[] { cli, "balance", "--policy", "grain", "--seed", "1", "--seeds", "1", "--years", years.ToString(),
                "--scenario", "full", "--output", Path.Combine(output, name) }.Concat(extra)) start.ArgumentList.Add(arg);
            using var process = System.Diagnostics.Process.Start(start)!; process.WaitForExit();
            Assert.Equal(0, process.ExitCode);
        }
        Run("straight", 60);
        Run("first", 30, "--save", Path.Combine(output, "year30.json"));
        Run("resumed", 30, "--load", Path.Combine(output, "year30.json"));
        Assert.Equal(File.ReadAllBytes(Path.Combine(output, "straight", "balance.csv")),
            File.ReadAllBytes(Path.Combine(output, "resumed", "balance.csv")));
        Assert.Equal(File.ReadAllBytes(Path.Combine(output, "straight", "accounts-1.csv")),
            File.ReadAllBytes(Path.Combine(output, "resumed", "accounts-1.csv")));
    }

    [Fact]
    public void HistoricalTreasuryStaysNonnegative()
    {
        var s = SimState.Create(SimulationTests.Data(), 2);
        var policy = new Sim.Cli.HeadlessPolicy("grain"); policy.Initialize(s);
        var runner = new TickRunner();
        while (s.Week < 5200 && !s.GameOver)
        {
            policy.BeforeWeek(s); s.Paused = false; Assert.True(runner.Advance(s));
            Assert.True(s.Treasury >= 0, $"grain seed=2 week={s.Week}: treasury={s.Treasury}");
        }
    }

    [Fact]
    public void RemovingLowCeilingRestoresFreeMarketFloor()
    {
        var s = SimulationTests.City(true);
        CommandHandler.Execute(s, new("price_cap", "bread", 1));
        for (var i = 0; i < 30; i++) new PriceSystem().Step(s);
        CommandHandler.Execute(s, new("price_cap", "bread", 0));
        new PriceSystem().Step(s);
        Assert.True(s.Market["bread"].Price >= s.Defs.Goods["bread"].BasePrice * .25,
            $"seed=42 week=0: uncapped bread price={s.Market["bread"].Price:R}");
    }

    [Fact]
    public void DestroyingProducerTransfersItsCashToSurvivingOwner()
    {
        var s = SimulationTests.City();
        var b = s.Buildings.First(); s.Buildings.Clear(); s.Buildings.Add(b);
        b.Cash = 12345; b.MoneyRemainder = .5;
        var before = s.Owners.Sum(o => o.Cash + o.MoneyRemainder) + b.Cash + b.MoneyRemainder;
        using var effect = System.Text.Json.JsonDocument.Parse("{\"destroy_buildings_pct\":1}");
        EventEngine.Apply(s, effect.RootElement);
        var after = s.Owners.Sum(o => o.Cash + o.MoneyRemainder) + s.Buildings.Sum(x => x.Cash + x.MoneyRemainder);
        Assert.Equal(before, after);
    }

    [Fact]
    public void FinalWeekConstructionCannotOverbookExistingWorkforce()
    {
        var s = SimulationTests.City();
        var template = s.Buildings.First(b => s.Defs.Buildings[b.DefId].Workforce.Count > 0);
        s.Buildings.Clear(); template.Level = 100; template.ConstructionWeeks = 1;
        s.Buildings.Add(template);
        s.Buildings.Add(new() { Id = "active", DefId = template.DefId, MethodId = template.MethodId,
            OwnerId = template.OwnerId, Level = 100 });
        new ProductionSystem().Step(s);
        Assert.All(s.Buildings.SelectMany(b => b.Employment).GroupBy(x => x.Key), group =>
            Assert.True(group.Sum(x => x.Value) <= s.Pops.Where(p => p.Profession == group.Key).Sum(p => p.Workers)));
    }
}
