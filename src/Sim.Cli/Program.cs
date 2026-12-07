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
try { return Run(args); }
catch (Exception e) when (e is ArgumentException or InvalidOperationException or IOException or JsonException or OverflowException)
{ Console.Error.WriteLine($"Error: {e.Message}"); return 2; }

static int Run(string[] args)
{
    if (args.Length == 0 || args[0] is "help" or "--help")
    {
        Console.WriteLine("sim run|balance --city izmir_1600 --years 1 --seed 1 --seeds 20 --scenario full|m1 --policy baseline|caretaker --output reports --data data [--load file] [--save file]\nDefault policy: run=baseline, balance=caretaker. Baseline chooses option 0 and approves permits. Caretaker limits employment, releases seasonal stock and strictly enforces prohibited exports. Interactive games make no automatic choices.");
        return 0;
    }
    if (args[0] is not ("run" or "balance")) throw new ArgumentException("Expected run or balance. Use --help.");
    var options = new Dictionary<string, string>();
    var known = new[] { "city", "years", "seed", "seeds", "scenario", "policy", "output", "data", "load", "save" };
    for (var i = 1; i < args.Length; i += 2)
    {
        if (!args[i].StartsWith("--", StringComparison.Ordinal) || i + 1 >= args.Length || !known.Contains(args[i][2..]) || !options.TryAdd(args[i][2..], args[i+1]))
            throw new ArgumentException($"Invalid or duplicate option: {args[i]}");
    }
    string Opt(string name, string fallback) => options.GetValueOrDefault(name, fallback);
    int Positive(string name, int fallback, int max)
        => int.TryParse(Opt(name, fallback.ToString(CultureInfo.InvariantCulture)), out var n) && n > 0 && n <= max ? n : throw new ArgumentException($"--{name} must be between 1 and {max}.");
    var years = Positive("years", args[0] == "balance" ? 100 : 1, 100);
    var seeds = args[0] == "balance" ? Positive("seeds", 20, 1000) : 1;
    var seed = ulong.TryParse(Opt("seed", "1"), out var parsed) ? parsed : throw new ArgumentException("Invalid --seed.");
    var root = Opt("data", Directory.Exists("data") ? "data" : Path.Combine(AppContext.BaseDirectory, "data"));
    var defs = Definitions.Load(root, Opt("city", "izmir_1600"));
    var scenario = Opt("scenario", "full");
    var policyName=Opt("policy",args[0]=="balance"?"caretaker":"baseline");
    if(policyName is not ("caretaker" or "baseline"))throw new ArgumentException("--policy must be caretaker or baseline.");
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
    summary.WriteLine("seed,policy,weeks,population,treasury,reputation,price_bounds,population_survived,treasury_finite,completed,passed");
    var timer = Stopwatch.StartNew(); var failures = 0;
    for (var i = 0; i < seeds; i++)
    {
        var s = options.TryGetValue("load", out var file) ? SaveGame.Read(defs, file) : SimState.Create(defs, seed + (ulong)i, scenario == "m1" ? Features.CoreEconomy() : null);
        s.Paused = false;
        var initial = s.Population;
        var target = Math.Min(s.Week + years * 52, (s.EndYear - s.StartYear) * 52);
        var runner = new TickRunner();
        var policy=new HeadlessPolicy(policyName);policy.Initialize(s);
        using var annual=new StreamWriter(Path.Combine(output,$"annual-{seed+(ulong)i}.csv"),false,new UTF8Encoding(false));
        annual.WriteLine("year,population,treasury,reputation,wheat_stock,barley_stock,oil_stock,basic_fulfillment,provisioning_ratio");
        using var prices = args[0] == "run" ? new StreamWriter(Path.Combine(output, "prices.csv"), false, new UTF8Encoding(false)) : null;
        using var pops = args[0] == "run" ? new StreamWriter(Path.Combine(output, "pops.csv"), false, new UTF8Encoding(false)) : null;
        prices?.WriteLine("week,good,price,base_price,buy,sell,black_market");
        pops?.WriteLine("week,pop,profession,millet,size,wealth,income,expense,satisfaction");
        var bounds = true; var treasury = true; var survived = true;
        while (s.Week < target && !s.GameOver)
        {
            policy.BeforeWeek(s);
            s.Paused = false;
            if (!runner.Advance(s)) break;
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
        summary.WriteLine($"{seed + (ulong)i},{policyName},{s.Week},{s.Population},{s.Treasury},{s.Reputation:F2},{bounds},{survived},{treasury},{completed},{passed}");
        Console.WriteLine($"Seed {seed + (ulong)i}: {s.Week} weeks; population {s.Population}; treasury {s.Treasury}; {(passed ? "PASS" : "FAIL")} {s.EndReason}");
        if (options.TryGetValue("save", out var save)) SaveGame.Write(s, save);
        if(!passed)SaveGame.Write(s,Path.Combine(output,$"failed-state-{seed+(ulong)i}.json"));
    }
    Console.WriteLine($"{seeds - failures}/{seeds} runs passed in {timer.Elapsed.TotalSeconds:F2}s. Reports: {output}");
    return failures == 0 ? 0 : 1;
}
