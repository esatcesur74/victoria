using Sim.Core;
using Sim.Data;
using Sim.Integration;
using Sim.Politics;

// QA-09/10/12: plays whole campaigns with a prudent decision bot. It answers every prompt card
// and every waiting Affairs decision with the option that leaves reputation, estate satisfaction
// and treasury highest one step later, and resolves events with their first option. It reports
// how the campaign ended and how many decisions each decade asked for. Bot time is not human time.
public static class AcceptanceRun
{
    public static int Run(string[] args)
    {
        string Opt(string name, string fallback) { var i = Array.IndexOf(args, "--" + name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback; }
        var data = Opt("data", "data");
        var seeds = int.Parse(Opt("seeds", "3"));
        var startYear = int.Parse(Opt("from", "1600"));
        var years = int.Parse(Opt("years", "100"));
        Console.WriteLine("city,seed,end_year,dismissed,population,treasury,reputation,decisions,kinds,per_decade,most_repeated");
        foreach (var city in Opt("cities", "izmir_1600").Split(','))
            for (ulong seed = 1; seed <= (ulong)seeds; seed++)
            {
                var s = SimState.Create(Definitions.Load(data, city), seed);
                CommandHandler.Execute(s, new("governor", "name", Choice: "Bot"));
                CommandHandler.Execute(s, new("governor", "background", Choice: "medrese"));
                CommandHandler.Execute(s, new("governor", "confirm"));
                var runner = new TickRunner();
                var decades = new int[Math.Max(1, (years + 9) / 10)];
                var kinds = new Dictionary<string, int>();
                var until = (startYear - s.StartYear + years) * 52;
                var from = (startYear - s.StartYear) * 52;
                while (s.Week < until && !s.GameOver)
                {
                    var counting = s.Week >= from;
                    if (s.PendingEvent != null) { try { CommandHandler.Execute(s, new("event_option", Value: 0)); } catch (InvalidOperationException) { s.PendingEvent = null; } }
                    foreach (var key in AnswerOpen(s)) Count(key);
                    s.Paused = false;
                    if (!runner.Advance(s) && s.PendingEvent == null) break;
                    void Count(string key) { if (!counting) return; decades[Math.Min(decades.Length - 1, (s.Week - from) / 520)]++; var k = key.Split(':')[0] + (key.StartsWith("affair:") ? ":" + key.Split(':')[1] : ""); kinds[k] = kinds.GetValueOrDefault(k) + 1; }
                }
                var dismissed = s.GameOver && s.Year < s.EndYear;
                Console.WriteLine($"{city},{seed},{s.Year},{dismissed},{s.Population},{s.Treasury},{s.Reputation:F0},{decades.Sum()},{kinds.Count},{string.Join(" ", decades)},{string.Join(" ", kinds.OrderByDescending(k => k.Value).ThenBy(k => k.Key, StringComparer.Ordinal).Take(3).Select(k => $"{k.Key}={k.Value}"))}");
            }
        return 0;
    }

    // Answers every open prompt card and every waiting Affairs decision prudently; returns their keys.
    public static List<string> AnswerOpen(SimState s)
    {
        var keys = new List<string>();
        foreach (var p in Prompts.All(s))
            if (Best(s, p.Options.Where(o => o.Blocker == null).Select(o => (Action<SimState>)(c => Prompts.Take(c, o)))) is { } take)
                { take(s); keys.Add(p.Key); }
        foreach (var a in Affairs.All(s).Where(a => a.Deadline > 0))
            if (Best(s, a.Actions.Where(x => x.Blocker == null).Select(x => (Action<SimState>)(c => CommandHandler.Execute(c, x.Command)))) is { } act)
                { act(s); keys.Add("affair:" + a.Id); }
        return keys;
    }

    private static Action<SimState>? Best(SimState s, IEnumerable<Action<SimState>> options)
    {
        Action<SimState>? best = null;
        var top = double.MinValue;
        foreach (var option in options)
        {
            var copy = s.Copy();
            try { option(copy); } catch (InvalidOperationException) { continue; }
            var score = copy.Reputation * 1000 + (copy.Estates.Count == 0 ? 0 : copy.Estates.Values.Average(e => e.Satisfaction)) * 100 + copy.Treasury / 100.0;
            if (score > top) { top = score; best = option; }
        }
        return best;
    }
}
