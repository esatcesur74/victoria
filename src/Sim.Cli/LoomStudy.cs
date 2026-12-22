using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Politics;

namespace Sim.Cli;

public static class LoomStudy
{
    public static IEnumerable<string> Run()
    {
        yield return "week,firstObserved,capital,cost,forecast,staff,slot,application,existing,staffedAndSupplied,output,yarn,openingYarnUsed,purchases,wages,sales,legal,guildDue";
        var s = SimState.Create(Definitions.Load("data", "izmir_1600"), 4);
        var policy = new HeadlessPolicy("regional");
        policy.Initialize(s);
        var runner = new TickRunner();
        int first = 0;
        while (s.Week < 4364 && !s.GameOver)
        {
            Tick(s, policy, runner);
            if (first == 0 && s.Buildings.Any(b => b.DefId == "weaver")) first = s.Week;
            if (s.Week is not (3444 or 4364)) continue;
            var def = s.Defs.Buildings["weaver"];
            var owner = s.Owners.Single(o => o.Id == "armenian");
            var capital = TermCredit.Investable(s, owner);
            var (profit, cost) = InvestmentSystem.Forecast(s, def);
            var staff = InvestmentSystem.CanStaff(s, def.Id);
            var slot = s.Defs.Slots.Any(sl => def.SlotTypes.Contains(sl.Type) && s.Buildings.All(b => b.SlotId != sl.Id));
            var permit = s.Applications.Any(a => a.BuildingId == def.Id && a.OwnerId == owner.Id);
            foreach (var staffed in new[] { false, true })
            foreach (var (output, yarn) in new[] { (70,80), (56,80), (70,100) })
            {
                var copy = s.Copy();
                copy.Defs = Definitions.Load("data", "izmir_1600");
                if (staffed)
                    foreach (var (job, workers) in def.Workforce)
                        copy.Pops.Add(new() { Id = "study_" + job, Millet = "muslim", Profession = job,
                            District = "inland", Size = workers * 5, WorkerRatio = .5 });
                var method = copy.Defs.Methods["weaver_method"];
                method.Outputs["cloth"] = output;
                method.Inputs["cotton_yarn"] = yarn;
                var loom = copy.Buildings.FirstOrDefault(b => b.DefId == def.Id);
                bool existing = loom != null;
                // Matched operating comparison only. Never inject the test loom into the campaign.
                if (loom == null)
                {
                    loom = new() { Id = "probe", OwnerId = owner.Id, DefId = def.Id, MethodId = method.Id };
                    copy.Buildings.Add(loom);
                }
                const double opening = 5200;
                var price = copy.Market["cotton_yarn"].Price;
                if (staffed) loom.Materials["cotton_yarn"] = opening;
                double inputs = 0, wages = 0, sales = 0, legal = 0, guild = 0;
                var trial = new HeadlessPolicy("regional");
                for (int j = 0; j < 52; j++)
                {
                    var wage = loom.Wage;
                    Tick(copy, trial, new TickRunner());
                    inputs += loom.Costs;
                    wages += Math.Max(0, loom.Employment.Values.Sum() * wage / copy.CurrencyValue - loom.UnpaidWages);
                    sales += loom.Revenue;
                    legal += loom.LegalRevenue;
                    if (copy.Week - 1 >= loom.TaxExemptUntil) guild += loom.LegalRevenue * copy.Policies.GuildRate;
                }
                var used = staffed ? Math.Max(0, opening - loom.Materials.GetValueOrDefault("cotton_yarn")) * price : 0;
                yield return FormattableString.Invariant($"{s.Week},{first},{capital},{cost},{profit:F1},{staff},{slot},{permit},{existing},{staffed},{output},{yarn},{used:F1},{inputs:F1},{wages:F1},{sales:F1},{legal:F1},{guild:F1}");
            }
        }
    }

    private static void Tick(SimState s, HeadlessPolicy bot, TickRunner runner)
    {
        bot.BeforeWeek(s);
        s.Paused = false;
        if (!runner.Advance(s)) throw new InvalidOperationException($"Stopped at {s.Week}");
    }
}
