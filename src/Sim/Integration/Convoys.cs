using Sim.Core;
using Sim.Trade;

namespace Sim.Integration;

// What Amsterdam lives on: goods that pass through from one country to another. Its fields are few and low, so
// the tithe never carries the wages of a grown city. From the second year the governor sets what a passing ship
// pays for its convoy and its licence. What comes in follows the goodwill of the countries whose doors are open:
// a quarrel, an embargo or a war abroad empties this purse. High dues make the countries colder, an open
// harbour earns nothing and makes friends and cheaper goods. The sum is paid every quarter, also before harvest.
// Convoys and licences were real duties of the Dutch admiralties; the numbers and the choice are game assumptions.
public sealed class Convoys
{
    public const string City = "amsterdam_1600";
    public const int AskWeek = 12, AnswerWeeks = 6, Years = 3, Quarter = 13;
    public const double PerCountry = 7_000, Usual = .6, OpenPrice = .93;
    public const int Chill = 5;
    public const string Flow = "convoy";

    // "", "high", "usual" or "open".
    public string Rate { get; set; } = "";
    public int Deadline { get; set; }
    public int NextAsk { get; set; }
    public long Earned { get; set; }

    public static bool Here(SimState s) => s.Works.Enabled && s.CityId == City;
    public bool Pending(SimState s) => Here(s) && !s.GameOver && Deadline > 0;

    private static double Share(string rate) => rate switch { "high" => 1, "usual" => Usual, _ => 0 };

    // A year of passing trade at the full rate.
    public static double Passing(SimState s) =>
        s.Abroad.Partners.Where(p => s.Abroad.IsOpen(s, p.Id)).Sum(p => PerCountry * ForeignMarkets.Standing(s, p.Id) / 100);

    public static long Yearly(SimState s, string rate) => (long)Math.Round(Passing(s) * Share(rate) / 100) * 100;

    // An open harbour is a market where everybody undersells everybody.
    public double Price(SimState s) => Here(s) && Rate == "open" ? OpenPrice : 1;

    public CoffersAnswer[] Answers(SimState s) =>
    [
        new("usual", FormattableString.Invariant($"Take the usual dues (about {Yearly(s, "usual"):N0} akçe a year)"), null),
        new("high", FormattableString.Invariant($"Make them pay for the convoy (about {Yearly(s, "high"):N0} akçe a year, every country −{Chill})"), null),
        new("open", FormattableString.Invariant($"Keep the harbour open to all (no income, foreign goods {(1 - OpenPrice) * 100:0}% cheaper, every country +{Chill})"), null),
    ];

    public static string Text => "Grain from the north, salt from the south, and most of it is only passing through. The harbour masters ask what a ship pays for its convoy and its licence in the next three years. The more friends the city has, the more ships come.";

    public void Answer(SimState s, string id)
    {
        if (!Pending(s) || Answers(s).All(a => a.Id != id)) throw new InvalidOperationException("Nobody is waiting for this answer.");
        Rate = id;
        Deadline = 0;
        var change = id switch { "high" => -Chill, "open" => Chill, _ => 0 };
        if (change != 0) foreach (var p in s.Abroad.Partners) s.Diplomacy.Adjust(p.Id, change);
    }

    public void Step(SimState s)
    {
        if (!Here(s) || s.GameOver) return;
        if (Rate != "" && (s.Week + 1) % Quarter == 0 && Yearly(s, Rate) / 4 is > 0 and var due)
        {
            s.CashBook.Measure(s, Flow, () => s.AddTreasury(due));
            Earned += due;
        }
        if (Deadline > 0)
        {
            if (s.Week + 1 >= Deadline) { Answer(s, Rate == "" ? "usual" : Rate); s.Notify("Nobody set the dues, so the harbour masters kept to the old ones."); }
            return;
        }
        if (s.WeekOfYear != AskWeek || s.Week < s.Works.Began + 52 || s.Week < NextAsk) return;
        NextAsk = s.Week + 52 * Years - 1;
        Deadline = s.Week + 1 + AnswerWeeks;
        s.Notify("The harbour masters ask for the new dues.");
    }

    public string Now(SimState s) => Rate switch
    {
        "high" => FormattableString.Invariant($"High dues, about {Yearly(s, Rate):N0} akçe a year"),
        "usual" => FormattableString.Invariant($"Usual dues, about {Yearly(s, Rate):N0} akçe a year"),
        "open" => "Open to all", _ => "No dues are set yet",
    };
}
