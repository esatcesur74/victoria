using Sim.Core;
using Sim.Economy;

namespace Sim.Integration;

public sealed record WeeklyLine(string Id, string Name, double Sum);
public sealed record Saving(string Title, string Effect, double Weekly, PlayerCommand Command);
public sealed record YearSums(int Year, double Came, double Running, double Chosen);

// What the chest has to last for. The tithe comes once a year, so a falling chest is nothing unusual and a full one in
// summer is no wealth: only what is left over on the day of the harvest may be spent. Reads the city and changes nothing.
public static class ChestOutlook
{
    // Every plain week: costs positive, steady income negative. Tithe and poll tax come once a year and are left out.
    public static IEnumerable<WeeklyLine> Lines(SimState s)
    {
        var w = s.Works;
        // On the first day nobody has been paid yet, so the first week is played ahead on a copy.
        var v = w.View(s);
        var wages = v.Buildings.Where(b => s.Defs.Buildings[b.DefId].PublicWorks).Sum(b => b.Employment.Values.Sum() * b.Wage) / v.CurrencyValue * v.Straits.Pay(v);
        WeeklyLine[] all =
        [
            new("wages", "Wages of the city's own people", wages),
            new("works", "Upkeep of what the city built", w.Upkeep),
            new("crews", "Extra building crews", w.CrewPay),
            new("guards", "Guards and stores", s.Dangers.Keep),
            new("quarters", "Streets, watch and servants of a large city", s.Pains.Weekly(s)),
            new("outside", "New quarters outside the walls", s.Outskirts.Weekly(s)),
            new("schools", "Schools and their masters", s.Masters.Weekly),
            new("clerks", "Clerks who answer letters", s.Standing.Weekly(s)),
            new("laws", "Laws that cost money", w.LawPay),
            new("rights", "Rights given to estates", s.Loans.Weekly(s)),
            new("cabinet", "The cabinet", -s.Ministries.Weekly(s)),
            new("age", "What the age demands", -s.Ages.Weekly(s)),
            new("taxes", "Customs, guild dues and porterage", -v.TaxIncome.Where(t => t.Key is not ("tithe" or "cizye")).Sum(t => t.Value)),
        ];
        return all.Where(l => Math.Abs(l.Sum) >= 1);
    }

    public static double Weekly(SimState s) => Math.Max(0, Lines(s).Sum(l => l.Sum));

    // Bills that fall due in one piece before the harvest.
    public static long Bills(SimState s) => Math.Max(0, s.Works.Reserve(s) - (long)Math.Ceiling(Weekly(s) * CityWorks.WeeksToHarvest(s)));
    // What is left when the harvest comes, if nothing more is spent. Below zero: the wages will not be paid.
    public static long AtHarvest(SimState s) => s.Treasury - s.Works.Reserve(s);
    public static bool Short(SimState s) => s.Works.Enabled && !s.GameOver && AtHarvest(s) < 0;
    // Weeks the chest lasts at this pace.
    public static int Lasts(SimState s) => Weekly(s) <= 0 ? 999 : (int)Math.Min(999, Math.Max(0, s.Treasury) / Weekly(s));

    // What the last whole year brought in, what ran by itself, and what the governor chose to spend.
    public static YearSums? LastYear(SimState s)
    {
        if (s.CashBook.Years.LastOrDefault(y => y.Number == s.Year - 1) is not { } year) return null;
        double Part(Func<string, bool> of) => year.Flows.Where(f => of(f.Key)).Sum(f => f.Value);
        static bool Tax(string key) => key.StartsWith("tax", StringComparison.Ordinal);
        static bool Own(string key) => key.StartsWith("command", StringComparison.Ordinal);
        // The founding of the game sets the chest to what a city of the time had. Nobody earned or spent that.
        static bool Founding(string key) => key == "command:construction_start";
        return new(year.Number, Part(Tax), Part(k => !Tax(k) && !Own(k)), Part(k => Own(k) && !Founding(k)));
    }

    // What can be cut with one order, the least harmful first. Each goes through the ordinary command. Guards come
    // last: raising a rank again costs more than some months of its keep, and the danger does not wait.
    public static Saving[] Savings(SimState s)
    {
        var list = new List<Saving>();
        if (s.Works.CrewBlocker(s, -1) is null)
            list.Add(new("Send one building crew away", "Orders take longer.", CityWorks.CrewWage, new("crews", Value: -1)));
        foreach (var kind in s.Standing.Orders.Keys.Order(StringComparer.Ordinal))
            list.Add(new($"Dismiss the clerk for: {Standing.Of(kind)?.Name ?? kind}", "These letters come to you again.", s.Standing.Weekly(s) / s.Standing.Orders.Count, new("standing", kind, Choice: "back")));
        if (s.Straits.HalveBlocker(s) is null && Lines(s).FirstOrDefault(l => l.Id == "wages") is { } wages)
            list.Add(new("Half pay for the city's men, for a year", FormattableString.Invariant($"Trade is {(1 - Straits.HalfTrade) * 100:0}% lower. Peasants, soldiers and guilds resent it, merchants do not."), wages.Sum * (1 - Straits.HalfPay), new("straits", Choice: "half")));
        foreach (var d in Dangers.All.Where(d => s.Dangers.Level(d.Id) > 0).OrderByDescending(d => s.Dangers.Level(d.Id)))
            list.Add(new($"Send guards and stores away: {d.Guard}", $"Rank {s.Dangers.Level(d.Id)} becomes {s.Dangers.Level(d.Id) - 1}. Raising it again costs money.", Dangers.WeeklyKeep * s.Dangers.Level(d.Id), new("ready", d.Id, Choice: "less")));
        return [.. list];
    }
}
