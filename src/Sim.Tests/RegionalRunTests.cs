using Sim.Core;
using Sim.Cli;
using Xunit;

namespace Sim.Tests;

public class RegionalRunTests
{
    [Fact]
    public void ReportsKeepOneStableRowPerTownUnderDecimalCommaCultures()
    {
        var s = SimulationTests.City();
        s.Cities["bursa"].Support = 57.25;
        using var output = new StringWriter(new System.Globalization.CultureInfo("tr-TR"));
        RegionalReport.Write(output, s);
        var lines = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(3, lines.Length);
        Assert.All(lines, line => Assert.Equal(RegionalReport.Header.Split(',').Length, line.Split(',').Length));
        Assert.Equal("bursa", lines[0].Split(',')[1]);
        Assert.Equal("57.25", lines[0].Split(',')[4]);
    }

    [Fact]
    public void RegionalAdministratorRunsAcrossAnAnnualReviewAndMidQuarterReload()
    {
        var s = SimState.Create(SimulationTests.Data(), 1);
        var policy = new HeadlessPolicy("regional");
        var runner = new TickRunner();
        policy.Initialize(s);
        for (var week = 0; week < 104; week++)
        {
            if (week == 17) s = s.Copy();
            policy.BeforeWeek(s);
            s.Paused = false;
            Assert.True(runner.Advance(s));
            Assert.Equal(s.Council.Received + s.Council.LoansRepaid, s.Council.Balance + s.Council.Disbursed + s.Council.LoansIssued);
            Assert.All(s.Cities.Values, town => Assert.True(town.Treasury >= 0 && town.Goods.Values.All(g => g.Stock >= 0)));
        }
        Assert.NotEmpty(s.Network.Moves);
        Assert.NotEmpty(s.Fairs.Results);
        Assert.True(s.Council.Disbursed > 0);
    }
}
