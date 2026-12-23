using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Events;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class EventUpgradeTests
{
    private static JsonElement Json(string text) => JsonDocument.Parse(text).RootElement.Clone();

    [Theory]
    [InlineData("granary_fill_below", .9, true)]
    [InlineData("granary_fill_above", 0, true)]
    [InlineData("population_above", 1900, true)]
    [InlineData("population_below", 1900, false)]
    [InlineData("treasury_above", 0, true)]
    [InlineData("zumre_above", 50, true)]
    [InlineData("frankish_trade_share_above", .4, true)]
    [InlineData("frankish_trade_share_below", .4, false)]
    public void NewConditionsReadState(string type, double value, bool expected)
    {
        var s = SimulationTests.City();
        foreach (var w in s.Warehouses) { w.Stock.Clear(); w.Stock["wheat"] = w.Capacity / 2; }
        s.Routes.Clear();
        s.Routes.Add(new() { Millet = "frenk", SettledVolumes = new() { ["wheat"] = -30 } });
        s.Routes.Add(new() { Millet = "muslim", SettledVolumes = new() { ["wheat"] = 20 } });
        Assert.Equal(expected, EventEngine.Evaluate(s, new(), Json($"{{\"type\":\"{type}\",\"value\":{value.ToString(System.Globalization.CultureInfo.InvariantCulture)},\"zumre\":\"koyluler\"}}")));
    }

    private static EventDef VariantEvent() => JsonSerializer.Deserialize<EventDef>("""
        {"id":"test_event","historical":true,"once":true,"date_window":["1600-01","1600-12"],
         "variants":[{"text":"Mild","severity":0.5},{"text":"Severe","severity":2}],
         "options":[{"label":"Accept","effects":[{"treasury":-100},{"zumre":{"koyluler":-4}},
           {"modifier":{"id":"test","target":"trade","multiplier":0.8,"weeks":12}}]}]}
        """, Definitions.Json)!;

    [Fact]
    public void VariantsAreSeededAndScaleEffectMagnitude()
    {
        var a = SimulationTests.City(); var b = SimulationTests.City();
        foreach (var s in new[] { a, b })
        {
            var e = VariantEvent(); s.Defs.Events[e.Id] = e; s.Defs.City.Events = [e.Id];
            s.Week = 3; new EventEngine().Step(s);
        }
        Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
        var pending = JsonSerializer.SerializeToElement(a, Definitions.Json);
        var index = pending.GetProperty("pending_event_variant").GetInt32();
        var severity = index == 0 ? .5 : 2;
        var before = a.Treasury;
        EventEngine.Resolve(a, 0);
        Assert.Equal(before - 100 * severity, a.Treasury);
        Assert.Equal(-4 * severity, a.Estates["koyluler"].EventOpinion);
        Assert.Equal(1 - .2 * severity, a.Modifiers.Single().Multiplier, 8);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EventHoldsTimeAndTheChoiceRestoresTheEarlierPace(bool paused)
    {
        var s = SimulationTests.City(); var e = VariantEvent();
        s.Defs.Events[e.Id] = e; s.Defs.City.Events = [e.Id];
        s.Week = 3; s.Paused = paused;
        new EventEngine().Step(s);
        Assert.Equal(e.Id, s.PendingEvent);
        Assert.False(new TickRunner().Advance(s));
        EventEngine.Resolve(s, 0);
        Assert.Equal(paused, s.Paused);
        Assert.Equal(!paused, new TickRunner().Advance(s));
    }

    [Fact]
    public void AlternativeSkipIsPermanentAndHistoricalModeIgnoresIt()
    {
        var s = SimulationTests.City(); var e = VariantEvent();
        e.SkipChance = 1;
        s.Defs.Events[e.Id] = e; s.Defs.City.Events = [e.Id];
        CommandHandler.Execute(s, new("event_mode", Value: 0, Choice: "alternative"));
        s.Week = 3; new EventEngine().Step(s); Assert.Null(s.PendingEvent);
        s.Week = 7; new EventEngine().Step(s); Assert.Null(s.PendingEvent);
        var historical = SimulationTests.City(); historical.Defs.Events[e.Id] = e; historical.Defs.City.Events = [e.Id];
        historical.Week = 3; new EventEngine().Step(historical); Assert.Equal(e.Id, historical.PendingEvent);
    }

    [Fact]
    public void AlternativeScheduleAndPendingVariantSurviveSaveAndContinue()
    {
        var s = SimulationTests.City(); var e = VariantEvent();
        e.DateWindow = ["1650-01", "1650-12"];
        s.Defs.Events[e.Id] = e; s.Defs.City.Events = [e.Id];
        CommandHandler.Execute(s, new("event_mode", Value: 5, Choice: "alternative"));
        var data = JsonSerializer.SerializeToElement(s, Definitions.Json);
        var shift = data.GetProperty("event_schedules").GetProperty(e.Id).GetProperty("year_shift").GetInt32();
        Assert.InRange(shift, -5, 5);
        s.Week = (50 + shift) * 52 + 3;
        new EventEngine().Step(s);
        Assert.Equal(e.Id, s.PendingEvent);
        var path = Path.Combine(AppContext.BaseDirectory, Guid.NewGuid() + ".json");
        try
        {
            SaveGame.Write(s, path); var restored = SaveGame.Read(s.Defs, path);
            Assert.Equal(JsonSerializer.Serialize(s, Definitions.Json), JsonSerializer.Serialize(restored, Definitions.Json));
            Assert.Equal(s.Random.NextDouble(), restored.Random.NextDouble());
            EventEngine.Resolve(s, 0); EventEngine.Resolve(restored, 0);
            s.Paused = restored.Paused = false;
            new TickRunner().Advance(s); new TickRunner().Advance(restored);
            Assert.Equal(JsonSerializer.Serialize(s, Definitions.Json), JsonSerializer.Serialize(restored, Definitions.Json));
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData("skip_chance", "-0.1")]
    [InlineData("skip_chance", "1.1")]
    [InlineData("variants", "[{\"text\":\"one\",\"severity\":1}]")]
    [InlineData("variants", "[{\"text\":\"one\",\"severity\":0},{\"text\":\"two\",\"severity\":1}]")]
    [InlineData("conditions", "[{\"type\":\"population_above\"}]")]
    [InlineData("conditions", "[{\"type\":\"price_above\",\"good\":\"missing\",\"value\":1}]")]
    [InlineData("conditions", "[{\"type\":\"zumre_above\",\"zumre\":\"missing\",\"value\":1}]")]
    [InlineData("conditions", "[{\"type\":\"granary_fill_below\",\"value\":2}]")]
    public void LoaderValidationRejectsInvalidNewFields(string field, string value)
    {
        var d = SimulationTests.Data();
        var e = JsonSerializer.Deserialize<EventDef>($"{{\"id\":\"invalid\",\"{field}\":{value},\"options\":[{{\"label\":\"ok\"}}]}}", Definitions.Json)!;
        d.Events[e.Id] = e;
        Assert.Throws<InvalidDataException>(d.Validate);
    }

    [Fact]
    public void ShiftsCoverBothDirectionsAndAreAppliedToBothWindowEdges()
    {
        var shifts = new HashSet<int>();
        var d = SimulationTests.Data();
        var e = VariantEvent(); e.DateWindow = ["1650-01", "1650-12"]; d.Events[e.Id] = e;
        for (ulong seed = 1; seed <= 30; seed++)
        {
            var s = SimState.Create(d, seed);
            CommandHandler.Execute(s, new("event_mode", Value: 5, Choice: "alternative"));
            var shift = s.EventSchedules[e.Id].YearShift; shifts.Add(shift);
            s.Week = (1650 + shift - 1600) * 52;
            Assert.True(EventEngine.InWindow(s, e));
            Assert.True(EventEngine.Evaluate(s, e, Json("{\"type\":\"date_in_window\"}")));
            s.Week--; Assert.False(EventEngine.InWindow(s, e));
            s.Week += 52; Assert.True(EventEngine.InWindow(s, e));
            s.Week++; Assert.False(EventEngine.InWindow(s, e));
            var again = SimState.Create(d, seed);
            CommandHandler.Execute(again, new("event_mode", Value: 5, Choice: "alternative"));
            Assert.Equal(shift, again.EventSchedules[e.Id].YearShift);
        }
        Assert.Contains(shifts, shift => shift < 0); Assert.Contains(shifts, shift => shift > 0);
    }

    [Fact]
    public void VariantsVaryAcrossSeedsAndThreeEntriesLoad()
    {
        var d = SimulationTests.Data(); var e = VariantEvent();
        e.Variants.Add(new() { Text = "Third", Severity = 1 });
        d.Events[e.Id] = e; d.City.Events = [e.Id]; d.Validate();
        var seen = new HashSet<int>();
        for (ulong seed = 1; seed <= 30; seed++)
        {
            var s = SimState.Create(d, seed); s.Week = 3; new EventEngine().Step(s);
            seen.Add(s.PendingEventVariant!.Value);
            Assert.Equal(e.Variants[s.PendingEventVariant.Value].Text, EventEngine.PendingText(s));
        }
        Assert.Equal(3, seen.Count);
    }

    [Fact]
    public void SeverityScalesQuantitiesAndMultipliersButKeepsFlagsAndDurations()
    {
        var s = SimulationTests.City(); var initial = s.Population;
        EventEngine.Apply(s, Json("""
            {"remove_pop_pct":0.1,"add_pop":{"profession":"irgat","millet":"muslim","size":100,"wealth":8},
             "route_capacity":{"route":"venice","multiplier":0.8},"set_flag":"scaled","ban_good":"tobacco",
             "modifier":{"id":"scaled","target":"trade","multiplier":1.2,"weeks":12}}
            """), 2);
        Assert.Equal(200, s.Pops.Last().Size);
        Assert.True(s.Population < initial + 200);
        Assert.Equal(.6, s.Routes.Single(r => r.Id == "venice").CapacityMultiplier, 8);
        Assert.Equal(1.4, s.Multiplier("trade"), 8);
        Assert.Equal(12, s.Modifiers.Single().ExpiresWeek);
        Assert.Contains("scaled", s.Flags); Assert.Contains("tobacco", s.Policies.BannedGoods);
        EventEngine.Apply(s, Json("{\"destroy_buildings_pct\":0.5}"), 2);
        Assert.Empty(s.Buildings);
    }

    [Fact]
    public void AllNineLegacyEventsRemainUnchangedInHistoricalMode()
    {
        var d = SimulationTests.Data(); Assert.Equal(9, d.Events.Count);
        foreach (var e in d.Events.Values)
        {
            var s = SimState.Create(d); s.Defs.City.Events = [e.Id];
            var year = int.Parse(e.DateWindow[0][..4]); s.Week = (year - s.StartYear) * 52 + 3;
            var random = s.Random.State;
            EventEngine.PrepareSchedules(s); Assert.Equal(random, s.Random.State);
            Assert.Empty(s.EventSchedules); Assert.Empty(e.Variants);
            s.PendingEvent = e.Id; Assert.Equal(e.Text, EventEngine.PendingText(s));
            EventEngine.Resolve(s, 0); Assert.Null(s.PendingEvent);
        }
    }

    [Theory]
    [InlineData("unknown", 5)]
    [InlineData("alternative", -1)]
    [InlineData("alternative", 101)]
    [InlineData("alternative", 1.5)]
    public void InvalidModeSettingsAreRejected(string mode, double shift)
    {
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(SimulationTests.City(), new("event_mode", Value: shift, Choice: mode)));
    }

    [Fact]
    public void VersionOneSaveMigratesToHistoricalMode()
    {
        var s = SimulationTests.City();
        var node = System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(s, Definitions.Json))!;
        foreach (var name in new[] { "event_mode", "historical_shift_years", "event_schedules", "pending_event_variant" }) node.AsObject().Remove(name);
        var path = Path.Combine(AppContext.BaseDirectory, Guid.NewGuid() + ".json");
        try
        {
            File.WriteAllText(path, "{\"version\":1,\"state\":" + node.ToJsonString() + "}");
            var restored = SaveGame.Read(s.Defs, path);
            Assert.Equal("historical", restored.EventMode); Assert.Empty(restored.EventSchedules);
            Assert.Null(restored.PendingEventVariant); Assert.Equal(s.Random.State, restored.Random.State);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void FractionalSkipIsSeededAndZeroShiftKeepsDates()
    {
        var d = SimulationTests.Data(); var e = VariantEvent(); e.SkipChance = .5;
        d.Events[e.Id] = e; d.City.Events = [e.Id];
        var outcomes = new HashSet<bool>();
        for (ulong seed = 1; seed <= 30; seed++)
        {
            var a = SimState.Create(d, seed); var b = SimState.Create(d, seed);
            foreach (var s in new[] { a, b }) CommandHandler.Execute(s, new("event_mode", Value: 0, Choice: "alternative"));
            Assert.Equal(0, a.EventSchedules[e.Id].YearShift);
            Assert.Equal(a.EventSchedules[e.Id].Skipped, b.EventSchedules[e.Id].Skipped);
            outcomes.Add(a.EventSchedules[e.Id].Skipped);
            var saved = a.Copy(); var random = saved.Random.State;
            EventEngine.PrepareSchedules(saved);
            Assert.Equal(random, saved.Random.State);
            Assert.Equal(a.EventSchedules[e.Id].Skipped, saved.EventSchedules[e.Id].Skipped);
        }
        Assert.Equal(2, outcomes.Count);
    }

    [Fact]
    public void EmptyRatiosAreZeroAndStrictThresholdsExcludeEquality()
    {
        var s = SimulationTests.City(); s.Warehouses.Clear(); s.Routes.Clear();
        foreach (var type in new[] { "granary_fill_above", "granary_fill_below", "frankish_trade_share_above", "frankish_trade_share_below" })
            Assert.False(EventEngine.Evaluate(s, new(), Json($"{{\"type\":\"{type}\",\"value\":0}}")));
        Assert.False(EventEngine.Evaluate(s, new(), Json($"{{\"type\":\"population_above\",\"value\":{s.Population}}}")));
        Assert.False(EventEngine.Evaluate(s, new(), Json($"{{\"type\":\"treasury_below\",\"value\":{s.Treasury}}}")));
    }

    [Fact]
    public void IncompleteWarehousesDoNotDiluteGranaryFill()
    {
        var s = SimulationTests.City();
        s.Warehouses.Clear(); s.Buildings.Clear();
        s.Buildings.Add(new() { Id = "unfinished", ConstructionWeeks = 3 });
        s.Warehouses.Add(new() { Capacity = 100, Stock = new() { ["wheat"] = 50 } });
        s.Warehouses.Add(new() { BuildingId = "unfinished", Capacity = 1000 });
        Assert.True(EventEngine.Evaluate(s, new(), Json("{\"type\":\"granary_fill_above\",\"value\":0.4}")));
    }

    [Fact]
    public void ModeCannotChangeAfterPlayStarts()
    {
        var s = SimulationTests.City(); s.Week = 1;
        Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, new("event_mode", Value: 5, Choice: "alternative")));
    }
}
