using System.Globalization;
using Sim.Core;

namespace Sim.Cli;

/// <summary>Read-only observations after policy commands and completed ticks.</summary>
public sealed class AnalysisTrace : IDisposable
{
    private readonly StreamWriter fiscal;
    private readonly StreamWriter reputation;
    private readonly ReputationTrace audit = new();
    private readonly StreamWriter events;
    private readonly StreamWriter states;
    private readonly string output;
    private readonly ulong seed;
    private readonly Dictionary<string, double[]> goods = [];
    private readonly Dictionary<string, double[]> buildings = [];
    private readonly Dictionary<string, double[]> permits = [];

    public void BeforePolicy(SimState s)
    {
        audit.Begin(s);
        foreach (var app in s.Applications)
        {
            if (!permits.TryGetValue(app.BuildingId, out var a)) permits[app.BuildingId] = a = new double[2];
            a[0]++;
            if (s.Defs.Buildings[app.BuildingId].Workforce.Any(w =>
                s.Pops.Where(p=>p.Profession==w.Key).Sum(p=>p.Workers) -
                s.Buildings.Sum(b=>s.Defs.Buildings[b.DefId].Workforce.GetValueOrDefault(w.Key)*b.Level) < w.Value)) a[1]++;
        }
    }

    public AnalysisTrace(string output, ulong seed)
    {
        this.output = output; this.seed = seed;
        reputation = File.CreateText(Path.Combine(output, $"trace-reputation-{seed}.csv"));
        reputation.WriteLine(ReputationTrace.Header);
        fiscal = File.CreateText(Path.Combine(output, $"trace-fiscal-{seed}.csv"));
        events = File.CreateText(Path.Combine(output, $"trace-events-{seed}.csv"));
        states = File.CreateText(Path.Combine(output, $"trace-states-{seed}.csv"));
        fiscal.WriteLine("week,treasury,reputation,tax,remittance,missed,quota,estate_min,population");
        events.WriteLine("week,event,treasury_delta,population_delta,reputation_delta,levels_delta");
        states.WriteLine("week,building,levels,occupancy,workers");
    }

    public void Policy(SimState s, string? pending, (long Treasury, int Population, double Reputation, int Levels) before)
    {
        audit.Commands(s);
        if (pending is not null) events.WriteLine(FormattableString.Invariant($"{s.Week},{pending},{s.Treasury-before.Treasury},{s.Population-before.Population},{s.Reputation-before.Reputation},{s.Buildings.Sum(b=>b.Level)-before.Levels}"));
    }

    public void Week(SimState s)
    {
        audit.Write(reputation, s);
        fiscal.WriteLine(FormattableString.Invariant($"{s.Week},{s.Treasury},{s.Reputation},{s.TaxIncome.Values.Sum():F6},{s.Policies.AnnualRemittance},{s.MissedRemittances},{s.LastProvisioningRatio},{s.Estates.Values.Min(e=>e.Satisfaction)},{s.Population}"));
        foreach (var (id, m) in s.Market)
        {
            if (!goods.TryGetValue(id, out var a)) goods[id] = a = new double[9];
            a[0] += m.Price; a[1] += m.Price / s.Defs.Goods[id].BasePrice;
            a[2] += m.LegalSold*m.Price+m.BlackMarket*m.FreePrice;
            a[3] += s.Pops.Sum(p=>p.Basket.Sum(n=>n.Goods.GetValueOrDefault(id)));
            a[4] += s.Buildings.Sum(b=>b.Inputs.GetValueOrDefault(id));
            a[5] += s.Routes.Sum(r=>Math.Max(0,r.LastVolumes.GetValueOrDefault(id)));
            a[6] += s.Warehouses.Sum(w=>w.PostedBuys.GetValueOrDefault(id));
            a[7] += m.Sell; a[8]++;
        }
        foreach (var b in s.Buildings)
        {
            if (!buildings.TryGetValue(b.DefId, out var a)) buildings[b.DefId] = a = new double[5];
            a[0]+=b.Revenue; a[1]+=b.Costs; a[2]+=b.Profit;
            // Profit is after paid wages and procurement, before guild taxes.
            a[3]+=b.Revenue-b.Costs-b.Profit;
            a[4]+=b.Level;
        }
        if (s.Week % 520 == 0 || s.Week == 1)
            foreach (var g in s.Buildings.GroupBy(b=>b.DefId))
                states.WriteLine(FormattableString.Invariant($"{s.Week},{g.Key},{g.Sum(b=>b.Level)},{g.Average(b=>b.Occupancy)},{g.Sum(b=>b.Employment.Values.Sum())}"));
    }

    public void Dispose()
    {
        reputation.Dispose(); fiscal.Dispose(); events.Dispose(); states.Dispose();
        Write("goods", "good,price_sum,price_base_ratio_sum,receipts,household_orders,production_orders,export_orders,warehouse_orders,supply,weeks", goods);
        Write("buildings", "building,revenue,input_cost,profit,labor_and_procurement,level_weeks", buildings);
        Write("permits", "building,applications,workforce_blocked", permits);
    }

    private void Write(string name, string header, Dictionary<string, double[]> rows)
    {
        using var writer = File.CreateText(Path.Combine(output, $"trace-{name}-{seed}.csv"));
        writer.WriteLine(header);
        foreach (var (id, a) in rows.OrderBy(x=>x.Key, StringComparer.Ordinal))
            writer.WriteLine(id + "," + string.Join(",", a.Select(v=>v.ToString("R", CultureInfo.InvariantCulture))));
    }
}
