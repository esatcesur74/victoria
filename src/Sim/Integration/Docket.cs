using Sim.Core;
using Sim.Politics;

namespace Sim.Integration;

// Every system of the city has letters of its own, and together they buried the governor. The docket lets a new
// small matter in only when nothing else has come to the table for a while. What is kept out is not lost: the
// system asks again at its next turn. Wars, dangers, terms and debts do not pass through here. Game assumptions.
public sealed class Docket
{
    public const int Rest = 10;

    public int Last { get; set; } = -99;
    public List<string> Seen { get; set; } = [];

    public bool Free(SimState s) => !s.Works.Enabled || s.Week < Last || s.Week - Last >= Rest;

    // A new matter of any kind starts the rest anew, the great ones as well.
    public void Step(SimState s)
    {
        if (!s.Works.Enabled) return;
        var now = Prompts.All(s).Select(p => p.Key).Where(k => k.Split(':')[0] is not ("works-path" or "family" or "venture")).ToList();
        if (s.PendingEvent is not null || now.Any(k => !Seen.Contains(k))) Last = s.Week;
        Seen = now;
    }
}

// What becomes of a city whose governor only answers letters. Canals, terraces and field roads wear out when nobody
// orders work, so each year without a building of the governor's own takes a part of every harvest and of the tithe
// with it. And when neither a law nor a study is put before the council for a year, every estate feels forgotten.
// Both are announced a season ahead and both are undone by using the pages again. Game assumptions.
public sealed class CityCare
{
    public const int Year = 52, Notice = 16, Worst = 5, MostForgotten = 3;
    public const double Wear = .08;
    public const int Forgotten = -2;

    public int LastWork { get; set; } = -1;
    public int LastCouncil { get; set; } = -1;
    public int Worn { get; set; }
    public int Unheard { get; set; }

    // Weeks until the next loss, or null when there is nothing to lose.
    public int? WorkDue(SimState s) => !s.Works.Enabled || LastWork < 0 || Worn >= Worst ? null : Math.Max(0, LastWork + Year - s.Week);
    public int? CouncilDue(SimState s) => !s.Works.Enabled || LastCouncil < 0 || Unheard >= MostForgotten ? null : Math.Max(0, LastCouncil + Year - s.Week);

    public double Factor(string target) => target == "harvest" ? 1 - Wear * Worn : 1;
    // A poor harvest sells dearer, so the tithe would hardly fall by itself: on worn roads a part of it never arrives.
    public double Collected => 1 - Wear * Worn;
    public int Opinion => Forgotten * Unheard;

    public void Heard(SimState s, PlayerCommand c)
    {
        if (!s.Works.Enabled) return;
        if (c.Type is "build" or "great" or "outskirts")
        {
            if (Worn > 0) Worn--;
            LastWork = s.Week;
        }
        else if (c.Type is "study" or "mastery" || c.Type == "law" && c.Choice.StartsWith("propose", StringComparison.Ordinal))
        {
            Unheard = 0;
            LastCouncil = s.Week;
        }
    }

    public void Step(SimState s)
    {
        if (!s.Works.Enabled || s.GameOver) return;
        // A new city and an older save both start with a whole year.
        if (LastWork < 0) LastWork = s.Week;
        if (LastCouncil < 0) LastCouncil = s.Week;
        // Scholars left alone choose their own books, which is not an order.
        // Work and debate under way count as long as they last.
        if (s.Works.Projects.Any(p => !p.Private && !p.Done) || s.Works.Sites.Any(x => x.DoneWeek == 0)) LastWork = Math.Max(LastWork, s.Week);
        if (s.Works.Debate is not null || s.Masters.Now != "") LastCouncil = Math.Max(LastCouncil, s.Week);
        if (s.Week + 1 >= LastWork + Year && Worn < Worst)
        {
            (Worn, LastWork) = (Worn + 1, s.Week + 1);
            s.Notify(FormattableString.Invariant($"A year without building. Canals and field roads wear out: every harvest and the tithe are now {Wear * Worn * 100:0}% smaller."));
        }
        if (s.Week + 1 >= LastCouncil + Year && Unheard < MostForgotten)
        {
            (Unheard, LastCouncil) = (Unheard + 1, s.Week + 1);
            s.Notify(FormattableString.Invariant($"The council had nothing to do for a year. Every estate feels forgotten ({Opinion})."));
        }
    }
}
