using Sim.Core;
using Sim.Politics;

namespace Sim.Integration;

// The council day. Offices, agents, charters, leagues, schools, foreign quarters, marriages and the
// affairs of the province used to wait on a page until the player went looking for them. Every few
// weeks one of them now comes to the governor's table by itself, the most pressing and the longest
// unheard first, with up to three answers or "not now". Only in games begun with the construction
// start. The rhythm and the weights are game-balance assumptions.
public sealed class Divan
{
    public const int FirstWeek = 22, Rhythm = 12, EarlyRhythm = 20, AnswerWeeks = 5, Rest = 104, MostAnswers = 3;
    public string Matter { get; set; } = "";
    public int Deadline { get; set; }
    public int Next { get; set; } = FirstWeek;
    // Matter to the week it was last heard.
    public Dictionary<string, int> Heard { get; set; } = [];
    // How often a matter was heard. One without a term of its own waits longer after every hearing.
    public Dictionary<string, int> Times { get; set; } = [];
    private int RestOf(Affair a) => a.Deadline > 0 ? 8 : a.Id == "offices" ? Rest / 2 : Rest * Math.Max(1, Times.GetValueOrDefault(a.Id));

    private static readonly string[] Skipped = ["mobility", "steward", "automation", "policies", "workshops", "event_mode", "panic"];

    public Affair? Pending(SimState s) => Matter == "" || s.GameOver ? null : Affairs.All(s).FirstOrDefault(a => a.Id == Matter);

    // For an empty post only those who could fill it: with two holders the third post was never offered.
    public static AffairAction[] Answers(Affair a) => [.. a.Actions.Where(x => x.Blocker is null && !(a.Id == "offices" && x.Command.Choice == "dismiss")).Take(a.Id == "offices" ? 2 : MostAnswers)];

    // How much a matter presses now. Decisions with a term of their own come first.
    private double Weight(SimState s, Affair a)
    {
        var sour = s.Estates.Count > 0 && s.Estates.Values.Min(e => e.Satisfaction) < 40;
        var weight = a.Deadline > 0 ? 20 : a.Id.Split(':')[0] switch
        {
            "pledge" => 12,
            "houses" when a.Id == "houses:tender" => s.Works.MaterialShare < .8 ? 10 : 0,
            // Only an empty post comes to the table; who holds one can be sent away in the town hall.
            "offices" => Offices.Posts.Any(p => s.Offices.Holder(p.Id) is null) ? 8 : 0,
            "agents" => s.Agents.Hired.Count == 0 ? 7 : 2,
            "rights" => sour ? 8 : 4,
            "diplomacy" or "quarter" or "league" or "sakiz" => 5,
            "schools" => 5,
            "dynasty" => 3,
            _ => 4,
        };
        return weight <= 0 ? 0 : weight + (s.Week - Heard.GetValueOrDefault(a.Id, s.Week - Rest)) / 52.0;
    }

    public void Step(SimState s)
    {
        if (!s.Works.Enabled || s.GameOver) return;
        if (Matter != "")
        {
            if (s.Week + 1 >= Deadline) Close(s);
            return;
        }
        if (s.Week + 1 < Next || !s.Docket.Free(s)) return;
        var matter = Affairs.All(s).Where(a => !Skipped.Contains(a.Id) && a.Group != Affairs.Setup && Answers(a).Length > 0 && s.Week - Heard.GetValueOrDefault(a.Id, -Rest) >= RestOf(a))
            .Select(a => (a, Weight: Weight(s, a))).Where(x => x.Weight > 0).OrderByDescending(x => x.Weight).ThenBy(x => x.a.Id, StringComparer.Ordinal).FirstOrDefault().a;
        if (matter is null) { Next = s.Week + 1 + Rhythm; return; }
        (Matter, Deadline) = (matter.Id, s.Week + 1 + AnswerWeeks);
        Heard[matter.Id] = s.Week;
        Times[matter.Id] = Times.GetValueOrDefault(matter.Id) + 1;
    }

    public void Close(SimState s)
    {
        if (Matter == "") throw new InvalidOperationException("Nothing is before the council.");
        Matter = "";
        // A new governor is given time to see what the first answers did.
        Next = s.Week + (s.Week < s.Works.Began + 52 ? EarlyRhythm : Rhythm);
    }
}
