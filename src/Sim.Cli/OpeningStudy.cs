using Sim.Core;
using Sim.Data;
using Sim.Economy;

namespace Sim.Cli;

// Matched regional economies, not campaign saves. No city inherits Izmir's political rules.
public static class OpeningStudy
{
    public static readonly string[] Centers = ["izmir", "venice", "amsterdam", "isfahan", "surat"];
    public sealed record Year(string City, int Seed, int YearEnd, long Cash, double Food, long Debt, long Business);

    public static IEnumerable<Year> Compare(Definitions defs, string city, int seed)
    {
        var id = CityIdentity.Resolve(city).City;
        var s = SimState.Create(defs, (ulong)seed);
        var town = CityEconomy.Create(s, id, 2000, 2400, "wheat", "bread");
        town.Material = "wheat";
        town.Product = "bread";
        town.Goods["wheat"].Stock = 150;
        town.NeedPerResident = .05;
        town.WorkshopCapacity = 110;
        town.Supply = id switch
        {
            "izmir" => 105, "venice" => 101, "amsterdam" => 102,
            "isfahan" => 107, "surat" => 104, _ => throw new ArgumentException(nameof(city))
        };
        var random = new SimRandom((ulong)seed);
        long business = 0;
        double sold = 0, needed = 0;
        for (s.Week = 0; s.Week < 520; s.Week++)
        {
            // Exactly two draws per town-week, even outside the contracting quarter.
            bool drought = random.NextDouble() < .2;
            bool interruption = random.NextDouble() < .15;
            town.Produce(s.Season, drought ? .65 : 1);
            town.ClearMarket(s);
            town.SettleTaxes();
            sold += town.Goods["bread"].Sold;
            needed += town.Goods["bread"].Demand;
            if (s.Week % 13 == 0)
            {
                long result = Business(id, s.Week, drought, interruption);
                business += result;
                if (result >= 0) town.Treasury += result;
                else town.ServiceDebt += -result;
                // Quarterly provisioning expense, with a premium when the route is interrupted.
                town.ServiceDebt += interruption ? 750 : 500;
            }
            town.PayServices(s);
            if (s.Week % 52 != 51) continue;
            yield return new(id, seed, s.Year, town.Treasury, sold / needed, town.ServiceDebt, business);
            sold = needed = 0;
            business = 0;
        }
    }

    private static long Business(string city, int week, bool dry, bool blocked)
    {
        switch (city)
        {
            case "izmir":
                return blocked ? 0 : (long)(200 * Policies.DefaultPorterage);
            case "venice":
                return VeniceVoyage.Settle(1000, blocked ? 0 : 1300, true).OperatorNet;
            case "amsterdam":
                var settlement = AmsterdamClearing.Quote(1500, 1000, blocked ? 400 : 1200, week >= 9 * 52);
                return settlement.EndCash - 1500;
            case "isfahan":
                var order = IsfahanSilk.Source(10, dry, blocked);
                return 58L * order.Delivered - order.Total;
            case "surat":
                return SuratContract.Settle(7, week, dry ? 2 : 0, blocked).ProducerNet;
            default: throw new ArgumentException(nameof(city));
        }
    }

    public static IEnumerable<string> Rows()
    {
        var defs = Definitions.Load("data", "izmir_1600");
        yield return "city,seed,yearEnd,cash,foodCoverage,unpaidDebt,annualBusiness";
        foreach (var seed in Enumerable.Range(1, 5))
        foreach (var id in Centers)
        foreach (var y in Compare(defs, id, seed))
            yield return FormattableString.Invariant($"{id},{seed},{y.YearEnd},{y.Cash},{y.Food:F6},{y.Debt},{y.Business}");
    }
}
