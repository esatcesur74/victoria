using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Save;
using Sim.Cli;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
Console.OutputEncoding = Encoding.UTF8;
if (args is ["stress", var csv]) { EconomicStress.Run(csv); return 0; }
try { return Run(args); }
catch (Exception e) when (e is ArgumentException or InvalidOperationException or IOException or JsonException or OverflowException)
{ Console.Error.WriteLine($"Error: {e.Message}"); return 2; }

static int Run(string[] args)
{
    if (args.Length == 0 || args[0] is "help" or "--help")
    {
        Console.WriteLine("sim run|balance --city izmir_1600 --years 1 --seed 1 --seeds 20 --scenario full|m1 --policy baseline|caretaker|grain|trade|craft|smuggler|regional|finance --event-mode historical|alternative --event-shift-years 5 --output reports --data data [--load file] [--save file] [--trace true|false]\nDefault policy: run=baseline, balance=caretaker. Event mode defaults to historical. Interactive games make no automatic choices.");
        return 0;
    }
    if (args[0] == "politics") return PoliticsReport.Run(args);
    if (args[0] == "accept") return AcceptanceRun.Run(args);
    if (args[0] is not ("run" or "balance")) throw new ArgumentException("Expected run or balance. Use --help.");
    var options = new Dictionary<string, string>();
    var known = new[] { "city", "years", "seed", "seeds", "scenario", "policy", "output", "data", "load", "save", "event-mode", "event-shift-years", "trace" };
    for (var i = 1; i < args.Length; i += 2)
    {
        if (!args[i].StartsWith("--", StringComparison.Ordinal) || i + 1 >= args.Length || !known.Contains(args[i][2..]) || !options.TryAdd(args[i][2..], args[i+1]))
            throw new ArgumentException($"Invalid or duplicate option: {args[i]}");
    }
    string Opt(string name, string fallback) => options.GetValueOrDefault(name, fallback);
    if (Opt("trace", "false") is not ("true" or "false")) throw new ArgumentException("--trace must be true or false.");
    int Positive(string name, int fallback, int max)
        => int.TryParse(Opt(name, fallback.ToString(CultureInfo.InvariantCulture)), out var n) && n > 0 && n <= max ? n : throw new ArgumentException($"--{name} must be between 1 and {max}.");
    var years = Positive("years", args[0] == "balance" ? 100 : 1, 100);
    var seeds = args[0] == "balance" ? Positive("seeds", 20, 1000) : 1;
    var seed = ulong.TryParse(Opt("seed", "1"), out var parsed) ? parsed : throw new ArgumentException("Invalid --seed.");
    var root = Opt("data", Directory.Exists("data") ? "data" : Path.Combine(AppContext.BaseDirectory, "data"));
    var defs = Definitions.Load(root, Opt("city", "izmir_1600"));
    var scenario = Opt("scenario", "full");
    var policyName=Opt("policy",args[0]=="balance"?"caretaker":"baseline");
    if(!HeadlessPolicy.Names.Contains(policyName))throw new ArgumentException("Unknown --policy. Use --help.");
    var eventMode = Opt("event-mode", "historical");
    if (eventMode is not ("historical" or "alternative")) throw new ArgumentException("--event-mode must be historical or alternative.");
    if (!int.TryParse(Opt("event-shift-years", "5"), out var eventShift) || eventShift is < 0 or > 100) throw new ArgumentException("--event-shift-years must be 0–100.");
    if (options.ContainsKey("load") && (options.ContainsKey("event-mode") || options.ContainsKey("event-shift-years"))) throw new ArgumentException("Loaded saves retain their event settings.");
    if (scenario is not ("m1" or "full")) throw new ArgumentException("--scenario must be full or m1.");
    if (scenario == "m1")
    {
        var fixture = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "scenarios/m1.json")));
        var ids = fixture.RootElement.GetProperty("goods").EnumerateArray().Select(x => x.GetString()!).ToHashSet();
        var needs = fixture.RootElement.GetProperty("needs").EnumerateArray().Select(x => x.GetString()!).ToHashSet();
        foreach (var id in defs.Goods.Keys.Where(id => !ids.Contains(id)).ToArray()) defs.Goods.Remove(id);
        defs.Needs.RemoveAll(n => !needs.Contains(n.Id));
    }
    var output = Path.GetFullPath(Opt("output", "reports")); Directory.CreateDirectory(output);
    using var summary = new StreamWriter(Path.Combine(output, "balance.csv"), false, new UTF8Encoding(false));
    summary.WriteLine("seed,policy,weeks,population,treasury,reputation,price_bounds,population_survived,treasury_finite,completed,passed,reached_1700,dismissal_year,score,top_value_added_good,top_good_value_added");
    var timer = Stopwatch.StartNew(); var failures = 0;
    for (var i = 0; i < seeds; i++)
    {
        var s = options.TryGetValue("load", out var file) ? SaveGame.Read(defs, file) : SimState.Create(defs, seed + (ulong)i, scenario == "m1" ? Features.CoreEconomy() : null);
        if (!options.ContainsKey("load") && (eventMode != "historical" || options.ContainsKey("event-shift-years")))
            CommandHandler.Execute(s, new("event_mode", Value: eventShift, Choice: eventMode));
        s.Paused = false;
        var initial = s.Population;
        var target = Math.Min(s.Week + years * 52, (s.EndYear - s.StartYear) * 52);
        var runner = new TickRunner();
        var policy=new HeadlessPolicy(policyName);policy.Initialize(s);
        using var trace = Opt("trace", "false") == "true" ? new AnalysisTrace(output, seed + (ulong)i) : null;
        using var annual=new StreamWriter(Path.Combine(output,$"annual-{seed+(ulong)i}.csv"),false,new UTF8Encoding(false));
        annual.WriteLine("year,population,treasury,reputation,wheat_stock,barley_stock,oil_stock,basic_fulfillment,provisioning_ratio");
        using var prices = args[0] == "run" ? new StreamWriter(Path.Combine(output, "prices.csv"), false, new UTF8Encoding(false)) : null;
        using var pops = args[0] == "run" ? new StreamWriter(Path.Combine(output, "pops.csv"), false, new UTF8Encoding(false)) : null;
        prices?.WriteLine("week,good,price,base_price,buy,sell,black_market");
        pops?.WriteLine("week,pop,profession,millet,size,wealth,income,expense,satisfaction");
        using var regional = new StreamWriter(Path.Combine(output, $"regions-{seed + (ulong)i}.csv"), false, new UTF8Encoding(false));
        regional.WriteLine(RegionalReport.Header);
        using var works = policyName is "regional" or "finance" ? new StreamWriter(Path.Combine(output, $"works-{seed + (ulong)i}.csv"), false, new UTF8Encoding(false)) : null;
        works?.WriteLine(RegionalReport.WorksHeader);
        using var finance = policyName == "finance" && s.Features.Politics
            ? new StreamWriter(Path.Combine(output, $"finance-{seed + (ulong)i}.csv"), false, new UTF8Encoding(false)) : null;
        finance?.WriteLine(FinanceReport.Header);
        var bounds = true; var treasury = true; var survived = true;
        if (s.Week > 0 && s.Accounts == null)
            Console.WriteLine($"No prior account history. Totals start at week {s.Week}.");
        var accounts = new BalanceAccounts(s.Accounts ??= new());
        while (s.Week < target && !s.GameOver)
        {
            var pending = s.PendingEvent;
            trace?.BeforePolicy(s);
            var opening = (s.Treasury, s.Population, s.Reputation, Levels: s.Buildings.Sum(b => b.Level));
            policy.BeforeWeek(s);
            trace?.Policy(s, pending, opening);
            s.Paused = false;
            if (!runner.Advance(s)) break;
            trace?.Week(s);
            if (s.Week % 13 == 0) RegionalReport.Write(regional, s);
            if (finance != null && (s.Week % 13 == 0 || s.GameOver || s.Week == target))
                FinanceReport.Write(finance, s);
            if (works != null && (s.Week % 13 == 0 || s.Compact.Project != "" || s.Compact.Approved != ""))
                RegionalReport.WriteWorks(works, s);
            if(s.Week%52==0)annual.WriteLine(FormattableString.Invariant($"{s.Year},{s.Population},{s.Treasury},{s.Reputation:F2},{s.Warehouses.Sum(w=>w.Stock.GetValueOrDefault("wheat")):F2},{s.Warehouses.Sum(w=>w.Stock.GetValueOrDefault("barley")):F2},{s.Warehouses.Sum(w=>w.Stock.GetValueOrDefault("olive_oil")):F2},{s.Pops.Average(p=>p.BasicFulfillment):F4},{s.LastProvisioningRatio:F6}"));
            foreach (var (id, m) in s.Market)
            {
                var basis = defs.Goods[id].BasePrice;
                // Explicit ceilings can legally fall below the free-market floor.
                bounds &= double.IsFinite(m.Price) && (s.Policies.PriceCaps.ContainsKey(id) || m.Price >= basis * .25 - 1e-8) && m.Price <= basis * 1.75 + 1e-8;
                prices?.WriteLine(FormattableString.Invariant($"{s.Week},{id},{m.Price:F6},{basis:F6},{m.Buy:F6},{m.Sell:F6},{m.BlackMarket:F6}"));
            }
            foreach (var p in s.Pops) pops?.WriteLine(FormattableString.Invariant($"{s.Week},{p.Id},{p.Profession},{p.Millet},{p.Size},{p.Wealth},{p.Income:F6},{p.Expense:F6},{p.Satisfaction:F6}"));
            survived &= s.Population >= initial * .25;
            treasury &= Math.Abs((double)s.Treasury) < 1e12;
        }
        var completed = s.Week == target;
        var passed = bounds && survived && treasury && completed;
        if (!passed) failures++;
        accounts.Write(Path.Combine(output, $"accounts-{seed + (ulong)i}.csv"));
        CashBookReport.Write(Path.Combine(output, $"treasury-{seed + (ulong)i}.csv"), s.CashBook);
        using (var mix = new StreamWriter(Path.Combine(output, $"buildings-{seed + (ulong)i}.csv")))
        {
            mix.WriteLine("building,levels,occupied_jobs");
            foreach (var group in s.Buildings.GroupBy(b => b.DefId).OrderBy(g => g.Key, StringComparer.Ordinal))
                mix.WriteLine(FormattableString.Invariant($"{group.Key},{group.Sum(b => b.Level)},{group.Sum(b => b.Employment.Values.Sum()):F6}"));
        }
        var topGood = accounts.Goods.OrderByDescending(e => e.Value.ValueAdded).ThenBy(e => e.Key, StringComparer.Ordinal).FirstOrDefault();
        var score = (s.FinalScore ?? Sim.Politics.GovernanceSystem.Score(s)).Total;
        summary.WriteLine($"{seed + (ulong)i},{policyName},{s.Week},{s.Population},{s.Treasury},{s.Reputation:F2},{bounds},{survived},{treasury},{completed},{passed},{s.Year >= 1700 && !s.Dismissed},{(s.Dismissed ? s.Year.ToString(CultureInfo.InvariantCulture) : "")},{score},{topGood.Key},{topGood.Value?.ValueAdded ?? 0:F2}");
        Console.WriteLine($"Seed {seed + (ulong)i}: {s.Week} weeks; population {s.Population}; treasury {s.Treasury}; {(passed ? "PASS" : "FAIL")} {s.EndReason}");
        if (options.TryGetValue("save", out var save)) SaveGame.Write(s, save);
        if(!passed)SaveGame.Write(s,Path.Combine(output,$"failed-state-{seed+(ulong)i}.json"));
    }
    Console.WriteLine($"{seeds - failures}/{seeds} runs passed in {timer.Elapsed.TotalSeconds:F2}s. Reports: {output}");
    return failures == 0 ? 0 : 1;
}
