using Sim.Core;
using Sim.Data;
using Sim.Politics;

namespace Sim.Cli;

public static class EconomicStress
{
    public static double Concentration(IEnumerable<double> income)
    {
        var amounts = income.Select(x => Math.Max(0, x)).ToArray();
        return amounts.Sum() == 0 ? 0 : amounts.Max() / amounts.Sum();
    }

    public static void Run(string path)
    {
        var cases = (from seed in Enumerable.Range(1, 20)
                     from policy in new[] { "regional", "finance", "grain" }
                     select (seed, policy)).ToArray();
        var rows = new string[cases.Length];
        Parallel.For(0, cases.Length, new ParallelOptions { MaxDegreeOfParallelism = 5 }, i =>
        {
            var (seed, policy) = cases[i];
            rows[i] = Measure(seed, policy, 1);
            Console.WriteLine(rows[i]);
        });
        File.WriteAllLines(path, new[] { Header }.Concat(rows));
    }

    public const string Header = "seed,policy,porterage,weeks,cash,dismissed,scarcityWeeks,priceViolations,defaults,payrollWeeks,topIncomeShare,score";

    public static string Measure(int seed, string policy, double rate)
    {
        var defs = Definitions.Load("data", "izmir_1600");
        var s = SimState.Create(defs, (ulong)seed);
        s.Policies.Porterage = rate;
        var bot = new HeadlessPolicy(policy);
        bot.Initialize(s);
        var runner = new TickRunner();
        int scarcity = 0, violations = 0, arrears = 0;
        Dictionary<string, double> incomes = [];
        while (s.Week < 5200 && !s.GameOver)
        {
            bot.BeforeWeek(s);
            s.Paused = false;
            if (!runner.Advance(s)) throw new InvalidOperationException($"Stalled at {s.Week}");
            if (s.Pops.Sum(p => p.BasicFulfillment * p.Size) < .8 * s.Population) scarcity++;
            if (s.PublicPayrollArrears > .01) arrears++;
            foreach (var p in s.Pops)
                incomes[p.Profession] = incomes.GetValueOrDefault(p.Profession) + p.Income;
            foreach (var (id, m) in s.Market)
            {
                var basis = defs.Goods[id].BasePrice;
                if (!double.IsFinite(m.Price) || m.Price <= 0 || m.Price > 1.75 * basis + 1e-8 ||
                    (!s.Policies.PriceCaps.ContainsKey(id) && m.Price < .25 * basis - 1e-8)) violations++;
            }
        }
        var defaults = s.FiscalRecords.Count(f => f.Kind == "late");
        var score = (s.FinalScore ?? GovernanceSystem.Score(s)).Total;
        return FormattableString.Invariant($"{seed},{policy},{rate},{s.Week},{s.Treasury},{(s.Dismissed ? 1 : 0)},{scarcity},{violations},{defaults},{arrears},{Concentration(incomes.Values):F5},{score}");
    }
}
