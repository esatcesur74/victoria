using Sim.Core;
using Sim.Economy;
using Sim.Trade;

namespace Sim.Integration;

// One thing at a time. The game has a dozen pages and seven more inside the council, and a new governor
// cannot use most of them on the first day. A page stands open once there is something to do on it: when a
// task of the first year asks for it, when its first matter arrives, or at the latest after a set week.
// Nothing here is saved and nothing in the simulation changes: it is read from the state, and a page that
// has opened stays open on the screen. A player who does the tasks faster gets the pages faster.
public static class Primer
{
    // The page, the latest week of its opening, and what it is for in one sentence.
    public sealed record Lesson(string Page, int Latest, string Title, string Text);

    public static readonly Lesson[] Lessons =
    [
        new("council", 12, "The council", "Here you choose what the scholars study and which laws stand. It also shows what each estate thinks of you, and why."),
        new("estates", 12, "The estates", "Five groups share the power in the city. Almost everything you decide pleases one of them and annoys another."),
        new("abroad", 16, "The countries", "What the city cannot make it buys here. The country that likes you best sells to you first."),
        new("trade", 20, "Trade", "The sea routes: which market is open, and what sails there."),
        new("family", 18, "Your family", "Your household has its own purse, marriages and heirs. A grown son can follow you in office."),
        new("politics", 26, "Politics", "Your standing with Istanbul and the goals of your term. If the standing falls too low, you are recalled."),
        new("decisions", 30, "Decrees", "Taxes, prices and orders that you change yourself. None of them is needed yet."),
        new("affairs", 34, "Affairs", "Everything that can be asked for on your own account. The pressing matters come to you by themselves."),
        new("council/hall", 40, "Town hall", "Offices, schools, rights and leagues, and what each of them does to building, prices and laws."),
        new("council/loans", 28, "Lenders", "Every estate has money, and each lends it on its own terms. What you cannot pay back in time they take in workshops, rights or seats."),
        new("council/seats", 46, "The cabinet", "Five seats beside yours. Share them out, give them all to one estate, or keep them for your own men. Each way has its price."),
        new("council/great", 104, "Great works", "Buildings that take years and that other cities will envy. Each choice shuts out another for good."),
        new("council/danger", 70, "Dangers", "Raiders, plague, fire and hunger. They announce themselves, and you can prepare."),
        new("council/coffers", 90, "Idle gold", "Gold that lies idle makes everything dearer and brings visitors with open hands. Here you can put it to use."),
    ];

    public static Lesson? Of(string page) => Lessons.FirstOrDefault(l => l.Page == page);

    public static bool Open(SimState s, string page)
    {
        if (!s.Works.Enabled || Of(page) is not { } lesson || s.Week >= s.Works.Began + lesson.Latest) return true;
        var works = s.Works;
        // A task opens its page as soon as it is the next one to do.
        bool Asked(string task) => works.TasksDone.Contains(task) || works.CurrentTask?.Id == task;
        var heard = s.Divan.Times.Count > 0 || s.Divan.Matter != "";
        return page switch
        {
            "council" or "estates" => Asked("study") || works.Demand is not null || works.Debate is not null,
            "abroad" => Asked("abroad") || s.Abroad.Pending(s) is not null,
            "trade" => Asked("yard"),
            "politics" => Asked("council") || heard || s.MissedRemittances > 0,
            "decisions" => s.Divan.Times.Count > 0,
            "affairs" => s.Divan.Times.Values.Sum() > 1,
            "council/hall" => s.Divan.Times.Count > 0,
            "council/loans" => s.Loans.Loans.Count > 0 || s.Treasury < 3_000 && s.Week > s.Works.Began + 4,
            "council/seats" => s.Offices.Holders.Count > 0,
            "council/great" => works.GreatOpen(s) || works.Sites.Count > 0,
            "council/danger" => s.Dangers.Coming != "" || s.Dangers.Past.Count > 0 || s.Dangers.Levels.Values.Any(l => l > 0),
            "council/coffers" => Coffers.Glut(s) > 0 || s.Coffers.Asking != "" || s.Coffers.Done.Count > 0,
            _ => false,
        };
    }

    // How many weeks of rest the governor gets between two new matters that can wait.
    public static int RestBetween(SimState s) => s.Week < s.Works.Began + 52 ? 6 : s.Week < s.Works.Began + 104 ? 4 : 3;
}

// What the governor's last decision changed: the state is measured before and after the answer.
public sealed class Reckoning
{
    public sealed record Line(string Kind, string Id, double Now, double Change);

    private readonly double treasury, reputation, currency;
    private readonly long debt;
    private readonly Dictionary<string, int> countries;

    private Reckoning(SimState s)
    {
        (treasury, reputation, currency, debt) = (Purse(s), s.Reputation, s.CurrencyValue, s.TotalDebt);
        countries = s.Works.Enabled ? s.Abroad.Partners.ToDictionary(p => p.Id, p => ForeignMarkets.Standing(s, p.Id)) : [];
    }

    // The treasury with its fraction, so that a price of 1,000 is not told as 999.
    private static double Purse(SimState s) => Math.Round(CashBook.Cash(s));

    public static Reckoning Before(SimState s) => new(s);

    public Line[] After(SimState s)
    {
        var list = new List<Line>();
        void Add(string kind, string id, double was, double now, double least) { if (Math.Abs(now - was) >= least) list.Add(new(kind, id, now, now - was)); }
        Add("treasury", "", treasury, Purse(s), 1);
        Add("debt", "", debt, s.TotalDebt, 1);
        Add("reputation", "", reputation, s.Reputation, .5);
        Add("currency", "", currency, s.CurrencyValue, .005);
        foreach (var (id, was) in countries) Add("country", id, was, ForeignMarkets.Standing(s, id), 1);
        return [.. list];
    }
}
