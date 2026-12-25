using Sim.Core;
using Sim.Politics;
using Xunit;

namespace Sim.Tests;

// City depth: Venice, Amsterdam, İsfahan and Surat carry the same political layers as İzmir.
public class CityDepthTests
{
    private static readonly string[] Ottoman = ["ulema", "yeniceri", "koyluler", "frenk_konsolosluklari"];
    private static readonly string[] Routes = ["istanbul", "venice", "marseille", "london", "amsterdam", "alexandria", "persia", "india", "china", "north_africa", "sub_saharan", "brazil", "new_spain", "tierra_firme", "seine", "seville", "new_france", "yamuna", "ajmer", "surat", "deccan", "bukhara", "jiangnan", "linqing", "shanxi", "mongols", "korea", "macao", "setouchi", "kinai", "hokuriku", "kyushu", "ryukyu", "siam", "edo", "java", "johor", "coromandel", "moluccas", "goa", "acapulco", "japan", "borneo", "provinces", "jenne", "taudeni", "tuat", "ghadames", "mali", "hausa", "chalco", "puebla", "zacatecas", "guatemala", "veracruz", "galleon", "peru"];

    public static TheoryData<string> Cities() => [.. CityProfiles.Cities];

    [Theory, MemberData(nameof(Cities))]
    public void EachTreeMatchesIzmirsShape(string city)
    {
        var tree = FocusTree.Trees[city];
        var izmir = FocusTree.Trees["izmir_1600"];
        var branches = tree.Where(f => f.Branch is not ("donem" or "rakip")).GroupBy(f => f.Branch).ToList();
        Assert.Equal(3, branches.Count);
        foreach (var b in branches)
        {
            Assert.True(b.Count() >= 5, b.Key);
            var cap = Assert.Single(b, f => f.Capstone);
            Assert.True(cap.FromYear >= 1620);
            Assert.True(CityProfiles.Endings.ContainsKey(b.Key), b.Key);
        }
        Assert.Single(tree, f => f.Branch == "rakip");
        var period = tree.Where(f => f.Branch == "donem").ToList();
        Assert.True(period.Count >= 5);
        Assert.All(period, f => Assert.True(f.FromYear >= 1600 && f.ToYear >= f.FromYear && f.ToYear <= 1700, f.Id));
        Assert.True(tree.Length >= izmir.Count(f => f.Branch != "iase" && f.Branch != "lonca") );
        Assert.Equal(tree.Length, tree.Select(f => f.Id).Distinct().Count());
        var ids = tree.Select(f => f.Id).ToHashSet();
        Assert.All(tree, f => Assert.True(f.After.Concat(f.AnyOf).Concat(f.Excludes).All(ids.Contains), f.Id));
    }

    [Theory, MemberData(nameof(Cities))]
    public void EffectsAndOpinionsUseTheCitysOwnEstatesAndKnownTargets(string city)
    {
        var defs = SimulationTests.City().Defs;
        var estates = CityProfiles.Estates[city].Select(e => e.Id).ToHashSet();
        Assert.Equal(5, estates.Count);
        Assert.Empty(estates.Intersect(Ottoman));
        foreach (var f in FocusTree.Trees[city])
        {
            Assert.All(f.Opinion.Keys, k => Assert.Contains(k, estates));
            foreach (var e in f.Effects)
            {
                if (e.Target.StartsWith("production:")) Assert.True(defs.Goods.ContainsKey(e.Target[11..]), e.Target);
                else if (e.Target.StartsWith("route:")) Assert.Contains(e.Target[6..], Routes);
                else Assert.Contains(e.Target, new[] { "trade", "production", "corsair_defense" });
            }
            Assert.All((IEnumerable<string>?)f.Stance?.Keys ?? [], k => Assert.Contains(k, Routes));
        }
        Assert.All(CityProfiles.Estates[city], e => Assert.All(e.Likes.Concat(e.Dislikes),
            c => Assert.Contains(c, defs.Estates.Values.SelectMany(d => d.Likes.Concat(d.Dislikes)))));
    }

    [Theory, MemberData(nameof(Cities))]
    public void AGameWithTheCityIdRunsItsAgendaToAnEnding(string city)
    {
        var s = SimulationTests.City();
        s.CityId = city; s.Focus = FocusTree.Create(city); s.Treasury = 1_000_000; s.Reputation = 60;
        Assert.True(s.Focus.Enabled);
        var branch = FocusTree.Trees[city].First(f => f.Capstone).Branch;
        var path = FocusTree.Trees[city].Where(f => f.Branch == branch).ToList();
        while (s.Year < 1620) s.Week += 52;
        for (var guard = 0; guard < 400 && !s.Focus.Completed.Any(id => s.Focus.Get(id).Capstone); guard++)
        {
            if (s.Focus.Active == null && path.FirstOrDefault(f => s.Focus.Blocker(s, f) == null) is { } next)
                s.Focus.Start(s, next.Id);
            s.Focus.Step(s); s.Week++;
        }
        var ending = Legacy.Decide(s)!;
        Assert.Equal(branch, ending.Id);
        Assert.Equal(CityProfiles.Endings[branch].Title, ending.Title);
    }

    [Theory, MemberData(nameof(Cities))]
    public void EachCityHasWarYearsShapedLikeTheCretanWar(string city)
    {
        var (_, events) = CityProfiles.Wars[city];
        var estates = CityProfiles.Estates[city].Select(e => e.Id).ToHashSet();
        Assert.True(events.Length >= WarYears.Events.Length);
        var levy = Assert.Single(events, e => e.Id == "levy");
        Assert.Contains(levy.Options, o => o.Id == "pay");
        Assert.Contains(levy.Options, o => o.Id == "negotiate");
        foreach (var e in events)
        {
            Assert.Contains(e.Options, o => o.Id == e.Lapse);
            Assert.Contains(e.Options, o => o.Requires != null);
            Assert.All(e.Years, y => Assert.InRange(y, 1600, 1700));
            Assert.All(e.Options.SelectMany(o => o.Opinion ?? []), o => Assert.Contains(o.Estate, estates));
            Assert.All(e.Options.SelectMany(o => o.Requires ?? []), id => Governor.Get(id));
        }
    }

    [Theory, MemberData(nameof(Cities))]
    public void ACitysWarPromptOpensAnswersAndLapsesOnce(string city)
    {
        var s = SimulationTests.City();
        s.CityId = city; s.War = WarYears.Create(city); s.Treasury = 100_000;
        Assert.True(s.War.Enabled);
        var first = CityProfiles.Wars[city].Events.SelectMany(e => e.Years).Min();
        s.Week = (first - s.StartYear) * 52;
        for (var i = 0; i < 60 && s.War.Pending == null; i++) { s.War.Step(s); s.Week++; }
        var p = s.War.Pending!;
        Assert.Contains(s.War.Name, s.Notifications.Last());
        var pick = s.War.Options(s).First().Id;
        s.War.Choose(s, pick);
        Assert.Null(s.War.Pending);
        Assert.Contains(p.Key, s.War.Done);
        for (var i = 0; i < 60 && s.War.Pending == null; i++) { s.War.Step(s); s.Week++; }
        if (s.War.Pending is { } next)
        {
            for (var i = 0; i <= WarYears.Window; i++) { s.War.Step(s); s.Week++; }
            Assert.Contains(next.Key, s.War.Done);
        }
        Assert.Equal(s.War.Done.Count, s.War.Done.Distinct().Count());
    }

    [Theory, MemberData(nameof(Cities))]
    public void EachCityHasARivalPortDrivenByItsOwnAgenda(string city)
    {
        var rival = CityProfiles.Rivals[city];
        var ids = FocusTree.Trees[city].Select(f => f.Id).ToHashSet();
        Assert.All(rival.Pushes.Keys, k => Assert.Contains(k, ids));
        Assert.Contains(rival.Pushes, p => p.Value < 0);
        Assert.Contains(rival.Pushes, p => p.Value > 0);
        Assert.All(rival.Routes, r => Assert.Contains(r, Routes));

        var s = SimulationTests.City();
        s.CityId = city; s.Focus = FocusTree.Create(city); s.Sakiz = RivalPort.Create(city);
        s.Week = (Math.Max(rival.FromYear, s.StartYear) - s.StartYear) * 52;
        s.Focus.Completed.Add(FocusTree.Trees[city].Single(f => f.Branch == "rakip").Id);
        for (var i = 0; i < 52 * 3; i++) { s.Sakiz.Weekly(s); s.Week++; }
        Assert.True(s.Sakiz.Pull < RivalPort.Neutral);
        Assert.All(rival.Routes, r => Assert.Contains(s.Modifiers, m => m.Id == $"rival:{rival.Id}:{r}" && m.Multiplier > 1));
        Assert.DoesNotContain(s.Modifiers, m => m.Id.StartsWith("rival:sakiz:"));
    }

    [Fact]
    public void BombayIsNoRivalBefore1668()
    {
        var s = SimulationTests.City();
        s.CityId = CityProfiles.Surat; s.Focus = FocusTree.Create(s.CityId); s.Sakiz = RivalPort.Create(s.CityId);
        s.Focus.Completed.Add("bandar_kapi");
        for (var i = 0; i < 52 * 3; i++) { s.Sakiz.Weekly(s); s.Week++; }
        Assert.Equal(RivalPort.Neutral, s.Sakiz.Pull);
        Assert.Equal("Bombay henüz rakip değil.", s.Sakiz.PactBlocker(s, "sign"));
    }

    [Theory, MemberData(nameof(Cities))]
    public void EachCityHasItsOwnChainsShapedLikeIzmirs(string city)
    {
        var chains = CityProfiles.Chains[city];
        var estates = CityProfiles.Estates[city].Select(e => e.Id).ToHashSet();
        Assert.InRange(chains.Length, EventChains.All.Length, EventChains.All.Length + 1);
        foreach (var c in chains)
        {
            Assert.Equal(2, c.Stages.Length);
            Assert.InRange(c.FirstYear, 1600, 1700);
            Assert.All(c.Stages, st => Assert.Contains(st.Options, o => o.Id == st.Default));
            Assert.Empty(c.Results!.Last().When);
            Assert.All(c.Results!, r => Assert.All(r.When, w => Assert.Contains(c.Stages.Single(st => st.Id == w.Key).Options, o => o.Id == w.Value)));
            var moods = c.Stages.SelectMany(st => st.Options).SelectMany(o => o.Moods ?? []).Concat(c.Results!.SelectMany(r => r.Moods ?? []));
            Assert.All(moods, m => Assert.Contains(m.Estate, estates));
        }
    }

    [Theory, MemberData(nameof(Cities))]
    public void ACitysChainRunsToOneOutcome(string city)
    {
        var s = SimulationTests.City();
        s.CityId = city; s.Chains = new() { Enabled = true }; s.Treasury = 100_000;
        var chain = CityProfiles.Chains[city][0];
        s.Week = (chain.FirstYear - s.StartYear) * 52;
        s.Chains.Step(s);
        var state = s.Chains.Chains[chain.Id];
        Assert.Equal(chain.Stages[0].Id, state.Stage);
        var best = chain.Results![0].When;
        CommandHandler.Execute(s, new("event_chain", chain.Id, Choice: best.GetValueOrDefault(chain.Stages[0].Id, chain.Stages[0].Default)));
        for (var i = 0; i < 200 && !state.Done; i++)
        {
            if (state.Deadline > 0 && state.Stage == chain.Stages[1].Id)
                CommandHandler.Execute(s, new("event_chain", chain.Id, Choice: best.GetValueOrDefault(chain.Stages[1].Id, chain.Stages[1].Default)));
            s.Chains.Step(s); s.Week++;
        }
        Assert.True(state.Done);
        Assert.Contains(s.Notifications, n => n == $"{chain.Title}: {chain.Results[0].Text}");
        var count = s.Notifications.Count;
        for (var i = 0; i < 60; i++) { s.Chains.Step(s); s.Week++; }
        Assert.Equal(count, s.Notifications.Count);
    }

    [Theory, MemberData(nameof(Cities))]
    public void PetitionsInACityLandOnItsOwnEstates(string city)
    {
        var (bread, jobs) = CityProfiles.PetitionEstates[city];
        var estates = CityProfiles.Estates[city].Select(e => e.Id).ToHashSet();
        Assert.Contains(bread, estates); Assert.Contains(jobs, estates);
        var s = SimulationTests.City();
        s.CityId = city;
        for (var i = 0; i < 30; i++) { s.Relief.PortShortage = 5; s.Petitions.Step(s); s.Week++; }
        Assert.Contains(s.Petitions.Effects, e => e.Estate == bread);
        Assert.All(s.Petitions.Effects, e => Assert.Contains(e.Estate, new[] { bread, jobs }));
        Assert.Equal("ulema", Petitions.Estate("izmir_1600", "bread"));
    }

    [Fact]
    public void IzmirAndTheOttomanStartsAreUnchanged()
    {
        Assert.Contains(FocusTree.Trees["izmir_1600"], f => f.Id == "liman_levant");
        Assert.DoesNotContain(FocusTree.Trees["izmir_1600"], f => f.Branch is "laguna" or "kumpanya" or "meydan" or "bandar");
        Assert.False(FocusTree.Create("nowhere_1600").Enabled);
        Assert.False(WarYears.Create("nowhere_1600").Enabled);
        var izmir = WarYears.Create("izmir_1600");
        Assert.True(izmir.Enabled);
        Assert.Equal("Girit Savaşı", izmir.Name);
        Assert.Same(WarYears.Events, izmir.Catalogue);
        var chios = RivalPort.Create("izmir_1600");
        Assert.True(chios.Enabled);
        Assert.Equal("Sakız", chios.Name);
        Assert.Equal("", chios.City);
    }
}
