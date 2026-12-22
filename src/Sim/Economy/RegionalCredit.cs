using Sim.Core;
#if LOCAL_INSTITUTIONS
using Sim.Politics;
#endif

namespace Sim.Economy;

// Scenario quotes for a 26-week loan. Stress is a reduction of lending capacity,
// not a random default roll. Never reserve cash or change an existing bill here.
public sealed record RegionalCredit(string Source, long Limit, long Principal, long Fee, long CrisisCut)
{
    public long Repayment => Principal + Fee;

    public static IReadOnlyList<RegionalCredit> Compare(long request, bool foundation, bool taxFarm, bool crisis)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(request);
        var quotes = new List<RegionalCredit>(2);
        if (foundation) Add("vakif", 1000, 3, 200);
        if (taxFarm) Add("merchant", 2500, 6, 1500);
        return quotes;

        void Add(string source, long normal, int percent, long cut)
        {
            long limit = crisis ? normal - cut : normal;
            long principal = Math.Min(limit, request);
            quotes.Add(new(source, limit, principal, (principal * percent + 99) / 100, cut));
        }
    }

#if LOCAL_INSTITUTIONS
    public static IReadOnlyList<RegionalCredit> Offers(SimState state, string cityId, long request)
    {
        if (!state.Features.Politics || state.GameOver ||
            !state.Cities.TryGetValue(cityId, out var city) || city.Estates is not { } estates)
            return [];
        return Compare(request, estates.Institutions.Contains(Institution.AvarizVakfi.Id),
            estates.Institutions.Contains(Institution.Malikane.Id), estates.Crisis != null);
    }
#endif
}
