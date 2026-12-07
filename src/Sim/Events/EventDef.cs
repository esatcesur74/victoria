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
    public List<JsonElement> Conditions { get; set; } = [];
    public List<EventOption> Options { get; set; } = [];
}

public sealed class EventOption
{
    public string Label { get; set; } = "";
    public List<JsonElement> Effects { get; set; } = [];
}
