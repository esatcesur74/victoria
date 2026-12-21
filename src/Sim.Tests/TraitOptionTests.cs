using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

public class TraitOptionTests
{
    private static SimState At(string ev, int year, string background, params string[] traits)
    {
        var s = SimulationTests.City();
        s.Treasury = 10000;
        s.Reputation = 50;
        CommandHandler.Execute(s, new("governor", "background", Choice: background));
        foreach (var t in traits) CommandHandler.Execute(s, new("governor", "add", Choice: t));
        CommandHandler.Execute(s, new("governor", "confirm", Choice: ""));
        var e = WarYears.Get(ev);
        s.Week = (year - s.StartYear) * 52 + e.Offset;
        foreach (var other in WarYears.Events.Where(x => x.Id != ev))
            foreach (var y in other.Years) s.War.Done.Add($"{other.Id}:{y}");
        s.War.Step(s);
        Assert.Equal(ev, s.War.Pending?.Event);
        return s;
    }

    [Fact]
    public void CharacterOptionsAreHiddenAndBlockedWithoutTheTrait()
    {
        var s = At("levy", 1645, "medrese", "comert");
        Assert.DoesNotContain(s.War.Options(s), o => o.Requires != null);
        Assert.Contains("Diplomat", s.War.Blocker(s, "negotiate"));
        Assert.DoesNotContain(s.Notifications, n => n.Contains("pazarlık"));
        var d = At("levy", 1645, "medrese", "diplomat");
        Assert.Contains(d.Notifications, n => n.Contains("pazarlık"));
        Assert.Null(d.War.Blocker(d, "negotiate"));
    }

    [Fact]
    public void ADiplomatHalvesTheLevyAndItCountsAsPaid()
    {
        var s = At("levy", 1645, "medrese", "diplomat");
        var before = s.Treasury;
        CommandHandler.Execute(s, new("war_event", "", Choice: "negotiate"));
        Assert.Equal(WarYears.LevyBase / 2, before - s.Treasury);
        Assert.Equal(1, s.War.Paid);
        Assert.Equal(0, s.War.Delayed);
    }

    [Fact]
    public void BackgroundsOpenOptionsToo()
    {
        var s = At("dardanelles", 1656, "medrese");
        Assert.Null(s.War.Blocker(s, "fetva"));
        Assert.NotNull(s.War.Blocker(s, "convoy"));
        CommandHandler.Execute(s, new("war_event", "", Choice: "fetva"));
        Assert.Equal(53, s.Reputation);
        var l = At("levy", 1647, "levent");
        CommandHandler.Execute(l, new("war_event", "", Choice: "crew"));
        Assert.Equal(52, l.Reputation);
        Assert.Contains(l.Modifiers, m => m.Target == "corsair_defense" && m.Multiplier == 0.9);
    }

    [Fact]
    public void TollIsIncomeAndNotScaledByThrift()
    {
        var s = At("ragusa", 1648, "tuccar_ailesi", "hesapli");
        var before = s.Treasury;
        CommandHandler.Execute(s, new("war_event", "", Choice: "toll"));
        Assert.Equal(before + 200, s.Treasury);
    }

    [Fact]
    public void ALapseNeverPicksACharacterOption()
    {
        foreach (var e in WarYears.Events)
            Assert.Null(e.Options.First(o => o.Id == e.Lapse).Requires);
        Assert.All(WarYears.Events.SelectMany(e => e.Options).SelectMany(o => o.Requires ?? []), id => Governor.Get(id));
    }
}
