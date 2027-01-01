using System.Text.Json.Serialization;
using Sim.Core;

namespace Sim.Integration;

public sealed record NameChange(string Cause, double Sum);

// Why the governor's reputation is what it is. Almost everything in the game can move it, and it decides whether the
// governor stays, so every change is written down under whatever caused it. The book fills itself: SimState.Reputation
// reports each change, and the command or weekly system at work says who it is. It only watches and changes nothing.
public sealed class NameBook
{
    // Changes of one cause within a quarter are one entry, and three years are kept: the time between two reviews.
    public const int Quarter = 13, Keep = 156, Danger = 40;
    public const double Dismissed = 10, Review = 30;

    public sealed class Entry
    {
        public int Week { get; set; }
        public string Cause { get; set; } = "";
        public double Sum { get; set; }
    }

    public List<Entry> Entries { get; set; } = [];
    [JsonIgnore] private string cause = "";

    // Whatever changes the name while this runs is written under the given cause. The innermost one counts.
    public void By(string who, Action act)
    {
        var before = cause;
        cause = who;
        try { act(); }
        finally { cause = before; }
    }

    // Outside a running game, for example while a saved game is read, nobody is at work and nothing is written.
    internal void Write(int week, double change)
    {
        if (cause == "" || change == 0) return;
        var start = week - week % Quarter;
        Entries.RemoveAll(e => e.Week + Quarter <= week - Keep);
        if (Entries.LastOrDefault(e => e.Week == start && e.Cause == cause) is { } entry) entry.Sum += change;
        else Entries.Add(new() { Week = start, Cause = cause, Sum = change });
    }

    // What moved the name in the last weeks, the heaviest first. Crumbs are left out.
    public NameChange[] Causes(int now, int weeks) => [.. Entries.Where(e => e.Week + Quarter > now - weeks).GroupBy(e => e.Cause)
        .Select(g => new NameChange(g.Key, g.Sum(e => e.Sum))).Where(c => Math.Abs(c.Sum) >= .5)
        .OrderByDescending(c => Math.Abs(c.Sum)).ThenBy(c => c.Cause, StringComparer.Ordinal)];

    public static int ToReview(SimState s) => 156 - s.Week % 156;
    // Near the line below which the governor is sent home, at the review or at once.
    public static bool AtRisk(SimState s) => s.Works.Enabled && !s.GameOver && s.Reputation < Danger;
}
