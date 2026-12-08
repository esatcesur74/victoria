using System.Text.Json;
namespace Sim.Events;

public sealed class EventDef
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Text { get; set; } = "";
    public string[] DateWindow { get; set; } = [];
    public double MtthMonths { get; set; } = 18;
    public bool Once { get; set; }
    public bool Historical { get; set; }
    public double SkipChance { get; set; }
    public List<EventVariant> Variants { get; set; } = [];
    public List<JsonElement> Conditions { get; set; } = [];
    public List<EventOption> Options { get; set; } = [];
}

public sealed class EventVariant
{
    public string Text { get; set; } = "";
    public double Severity { get; set; } = 1;
}

public sealed class EventSchedule
{
    public int YearShift { get; set; }
    public bool Skipped { get; set; }
}

public sealed class EventOption
{
    public string Label { get; set; } = "";
    public List<JsonElement> Effects { get; set; } = [];
}
