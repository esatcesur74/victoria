using System.Globalization;
using System.Text;
using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Politics;
using Sim.Save;

namespace Sim.Cli;

/// <summary>POL-20: the same starts with the political decision layer on and off.</summary>
public static class PoliticsReport
{
    public const string Header = "seed,politics,weeks,dismissed_year,reputation,treasury,support_mean,support_min,support_final," +
        "crises,unrest_weeks,offers,treaties,treaty_weeks,revoked,refusals_amsterdam,refusals_venice,chains_done,commands,top_command,top_count,longest_streak,focuses,ending,score,agent_wages,agents_caught,sakiz_pull," +
        "pledge,mediations,steward_keep,steward_replace,repairs,sakiz_pacts,institutions,objections_imposed";

    public sealed class Tally
    {
        public double SupportSum; public int SupportSamples; public double SupportMin = 100; public int Crises; public int UnrestWeeks;
        public readonly HashSet<string> Open = [];

        public void Observe(SimState s)
        {
            foreach (var (id, c) in s.Cities)
            {
                SupportSum += c.Support; SupportSamples++; SupportMin = Math.Min(SupportMin, c.Support);
                if (c.Estates?.Crisis != null) { if (Open.Add(id)) Crises++; } else Open.Remove(id);
                if (c.Estates?.Members.Values.Any(m => m.UnrestWeeks > 0) == true) UnrestWeeks++;
            }
        }
    }

    // A minimal diplomatic responder for the "on" runs: it accepts any offer that can be accepted.
    public static void Respond(SimState s)
    {
        foreach (var partner in new[] { "amsterdam", "venice" })
            if (s.Diplomacy.Offer(partner) != null && s.Diplomacy.AcceptBlocker(s, partner) == null)
                CommandHandler.Execute(s, new("diplomacy", partner, Choice: "accept"));
    }

    // The "active" player for the report: besides accepting offers it settles town crises
    // (concede when the town can pay, otherwise suppress where that works), takes the first
    // option of each event chain and sends Venice a grain licence envoy when Venice can listen.
    public static void Act(SimState s)
    {
        Respond(s);
        foreach (var (id, city) in s.Cities)
        {
            if (city.Estates?.Crisis is not { } crisis || s.Week >= crisis.Deadline) continue;
            var pick = LocalCrisis.Options(s, city).FirstOrDefault(o => o.Id != "ignore" && o.Blocker == null);
            if (pick != null) CommandHandler.Execute(s, new("city_crisis", id, Choice: pick.Id));
        }
        foreach (var chain in EventChains.All)
        {
            if (!s.Chains.Chains.TryGetValue(chain.Id, out var state) || state.Deadline == 0) continue;
            var first = chain.Stages.First(x => x.Id == state.Stage).Options[0].Id;
            if (s.Chains.AnswerBlocker(s, chain.Id, first) == null) CommandHandler.Execute(s, new("event_chain", chain.Id, Choice: first));
        }
        if (s.Diplomacy.PitchBlocker(s, "venice", "grain_license") == null && s.Venice.ShortWeeks >= 4)
            CommandHandler.Execute(s, new("diplomacy", "venice", Choice: "offer:grain_license"));
    }

    // POL-22 agenda player: runs the first open focus of its branch, then fills in with the
    // other branches' non-final focuses, keeping a 2000 akçe reserve.
    public const long AgendaReserve = 2000;
    public static void Agenda(SimState s, string branch)
    {
        if (!s.Focus.Enabled || s.Focus.Active != null) return;
        var pick = s.Focus.All.OrderBy(f => f.Branch == branch ? 0 : 1)
            .FirstOrDefault(f => (f.Branch == branch || !f.Capstone) && s.Focus.Blocker(s, f) == null && s.Treasury >= f.Cost + AgendaReserve);
        if (pick != null) CommandHandler.Execute(s, new("focus", pick.Id));
        if (!s.Agents.Enabled) return;
        foreach (var id in AgentsFor(branch))
            if (s.Agents.Blocker(s, id) == null && s.Treasury >= Agents.Get(id).Hire + AgendaReserve)
                CommandHandler.Execute(s, new("agent", id));
    }

    // POL-28: each strategy keeps the agents that serve it; none runs the smuggling ring.
    public static string[] AgentsFor(string branch) => branch switch
    {
        "liman" => ["simsar", "tercuman"],
        "iase" => ["kapi_kethudasi"],
        "lonca" => ["kervanbasi"],
        _ => []
    };

    // POL-38: the decisions added in POL-29..37, answered the way each strategy would.
    // The plain "active" player (no branch) uses the neutral choices.
    public static void Decide(SimState s, string? branch, IReadOnlySet<string>? skip = null)
    {
        if (On(skip, "governor") && s.Governor.Enabled && !s.Governor.Locked && s.Week < s.Governor.SetupUntil)
        {
            var (background, traits) = Character(branch);
            if (s.Governor.Generation > 0)
                CommandHandler.Execute(s, new("governor", "heir", Choice: s.Governor.Blocker(s, "heir", "ogul") == null ? "ogul" : "atama"));
            CommandHandler.Execute(s, new("governor", "background", Choice: background));
            CommandHandler.Execute(s, new("governor", "faith", Choice: branch == "liman" ? "muhtedi_rum" : "sunni"));
            foreach (var t in traits.Where(t => s.Governor.Blocker(s, "add", t) == null)) CommandHandler.Execute(s, new("governor", "add", Choice: t));
            CommandHandler.Execute(s, new("governor", "confirm", Choice: ""));
        }
        var pledge = branch switch { "liman" => "trade", "iase" => "bread", "lonca" => "guild_rate", _ => "pay" };
        if (On(skip, "pledge") && s.Pledge.Enabled && s.Pledge.Id is null && s.Pledge.Blocker(s, pledge) == null) CommandHandler.Execute(s, new("pledge", "", Choice: pledge));

        var patron = branch == "liman" ? "tuccarlar" : "loncalar";
        if (On(skip, "steward") && branch != null && s.Reputation < StewardBelow && s.Steward.Blocker(s, patron) == null && s.Treasury >= s.Steward.Price(s, patron) + AgendaReserve)
            CommandHandler.Execute(s, new("appoint_steward", patron, Choice: "standard"));
        if (s.Steward.Failed != "")
            CommandHandler.Execute(s, new("steward_decision", "", Choice: s.Reputation >= 45 ? "keep" : "replace"));

        var settle = branch switch { "lonca" => "narh", "liman" => "ortaklik", _ => "kadi" };
        foreach (var (id, city) in s.Cities)
        {
            if (city.Estates is not { } e) continue;
            if (On(skip, "mediation") && e.Dispute is { Choice: "" } d && s.Week < d.Deadline && s.Treasury >= GuildMediation.Get(settle).Cost + AgendaReserve)
                CommandHandler.Execute(s, new("guild_mediation", id, Choice: settle));
            if (e.Objection is { Choice: "" } o && s.Week < o.Deadline)
                CommandHandler.Execute(s, new("institution_objection", id,
                    Choice: city.Treasury >= InstitutionObjection.Compensation(o.Paid) + 500 ? "negotiate" : "postpone"));
            foreach (var inst in Institution.All)
                if (On(skip, "institution") && inst.YearsEarly(s) == 0 && inst.Blocker(s, city) == null && city.Treasury >= inst.Cost(s, e) + 1000)
                    CommandHandler.Execute(s, new("city_institution", id, Choice: inst.Id));
        }

        foreach (var partner in new[] { "amsterdam", "venice" })
            if (On(skip, "repair") && DiplomaticRepair.Blocker(s, partner) == null && s.Treasury >= DiplomaticRepair.Cost + AgendaReserve)
                CommandHandler.Execute(s, new("diplomacy", partner, Choice: "repair"));
        if (On(skip, "war") && s.War.Pending is { } war)
        {
            var pick = war.Event switch
            {
                "levy" => s.Treasury >= s.War.LevyCost + AgendaReserve ? "pay" : branch == "lonca" ? "delay" : "spread",
                "ragusa" => branch is "liman" or null ? "accept" : "decline",
                "french" => branch is "liman" or "iase" ? "grant" : "refuse",
                _ => branch == "liman" ? "refuse" : "send",
            };
            // A character option, when the governor has one, is taken first.
            if (s.War.Options(s).FirstOrDefault(o => o.Requires != null && s.War.Blocker(s, o.Id) == null &&
                    s.Treasury >= s.War.Cost(s, o) + AgendaReserve) is { } special) pick = special.Id;
            if (s.War.Blocker(s, pick) == null) CommandHandler.Execute(s, new("war_event", "", Choice: pick));
        }
        // POL-52..55: the port branch backs the side that opens its own routes; it takes Surat's concession.
        if (On(skip, "court") && branch == "liman")
        {
            foreach (var c in s.Courts.Courts.Where(c => c.Pending != null))
            {
                var d = ForeignCourts.Def(c.Id).Decisions.First(x => x.Id == c.Pending!.Decision);
                var pick = d.A.Multiplier > d.B.Multiplier ? d.A : d.B;
                if (s.Courts.LobbyBlocker(s, c.Id, pick.Id) == null && s.Treasury >= s.Governor.Price(ForeignCourts.LobbyCost) + AgendaReserve)
                    CommandHandler.Execute(s, new("court_lobby", c.Id, Choice: pick.Id));
            }
            if (s.Courts.ConcessionBlocker(s, "accept") == null && s.Treasury >= ForeignCourts.ConcessionCost + AgendaReserve)
                CommandHandler.Execute(s, new("surat_concession", "", Choice: "accept"));
        }
        foreach (var kind in new[] { "bread", "jobs" })
            if (On(skip, "centre") && branch != null && s.Petitions.CentreBlocker(s, kind) == null && s.Treasury >= Petitions.SettleCost + AgendaReserve)
                CommandHandler.Execute(s, new("petition_centre", kind));
        if (On(skip, "crisis") && s.Crisis.Pending != null)
        {
            var pick = branch == "liman" && s.Treasury >= PrivilegeCrisis.Options[2].Cost + AgendaReserve ? "compromise" : branch == null ? "neutral" : "retaliate";
            if (s.Crisis.Blocker(s, pick) == null) CommandHandler.Execute(s, new("privilege_crisis", "", Choice: pick));
        }
        if (On(skip, "pact") && s.Sakiz.PactBlocker(s, "sign") == null && s.Sakiz.Rivalry < 1 - RivalPort.Band * 1.5 && s.Treasury >= RivalPort.PactCost + AgendaReserve)
            CommandHandler.Execute(s, new("sakiz_pact", "", Choice: "sign"));
    }

    // Each strategy's governor (3 points).
    public static (string Background, string[] Traits) Character(string? branch) => branch switch
    {
        "liman" => ("tuccar_ailesi", ["diplomat", "tuccar_dostu"]),
        "iase" => ("sipahi", ["halk_adami", "hesapli"]),
        "lonca" => ("medrese", ["halk_adami", "isbilir"]),
        _ => ("enderun", ["comert", "hesapli"]),
    };

    // A representative's reward is reputation; at a full record it only costs money.
    public const double StewardBelow = 80;
    private static bool On(IReadOnlySet<string>? skip, string id) => skip?.Contains(id) != true;

    public static void Week(SimState s, TickRunner runner, HeadlessPolicy policy, bool politics, Tally tally, bool active = false, string? branch = null)
    {
        policy.BeforeWeek(s);
        if (politics && branch != null) Agenda(s, branch);
        if (politics && active) Decide(s, branch);
        if (politics && active) Act(s);
        else if (politics) Respond(s);
        // QA-07: the active bots also answer the prompt cards added after POL-58 (family, bribes,
        // plots, society, courts...) prudently, as a careful player would.
        if (politics && active) AcceptanceRun.AnswerOpen(s);
        s.Paused = false;
        if (runner.Advance(s)) tally.Observe(s);
    }

    public static SimState Start(Definitions defs, ulong seed, bool politics, HeadlessPolicy policy)
    {
        var s = SimState.Create(defs, seed);
        if (!politics) PoliticalLayer.Disable(s);
        policy.Initialize(s);
        return s;
    }

    public static string Row(SimState s, ulong seed, bool politics, Tally t, bool active = false, string? branch = null)
    {
        var d = s.Diplomacy;
        var started = d.Treaties.Where(x => x.Start > 0 || x.State is "active" or "ended" or "revoked" or "renegotiated").ToList();
        var weeks = started.Sum(x => Math.Max(0, Math.Min(x.Until, s.Week) - x.Start));
        var commands = s.CommandLog.Select(c => $"{c.Command.Type}:{c.Command.Target}:{c.Command.Choice}").ToList();
        var top = commands.GroupBy(c => c).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).FirstOrDefault();
        int streak = 0, run = 0;
        for (var i = 0; i < commands.Count; i++) { run = i > 0 && commands[i] == commands[i - 1] ? run + 1 : 1; streak = Math.Max(streak, run); }
        var dismissed = s.Dismissed ? (s.StartYear + s.Week / 52).ToString(CultureInfo.InvariantCulture) : "";
        var final = s.Cities.Values.Select(c => c.Support).DefaultIfEmpty(0).Average();
        var ending = s.Focus.Ending ?? Legacy.Decide(s);
        var score = s.FinalScore?.Total ?? (long)Math.Round(GovernanceSystem.Score(s).Total * (ending?.Multiplier ?? 1));
        string F(double v) => v.ToString("F2", CultureInfo.InvariantCulture);
        string I(long v) => v.ToString(CultureInfo.InvariantCulture);
        return string.Join(",",
            seed.ToString(CultureInfo.InvariantCulture), !politics ? "off" : branch != null ? $"focus_{branch}" : active ? "active" : "on", I(s.Week), dismissed, F(s.Reputation), I(s.Treasury),
            F(t.SupportSum / Math.Max(1, t.SupportSamples)), F(t.SupportMin), F(final),
            I(t.Crises), I(t.UnrestWeeks), I(d.Treaties.Count(x => x.Initiator != "izmir")), I(started.Count), I(weeks),
            I(d.Treaties.Count(x => x.State == "revoked")), I(d.Refusals.GetValueOrDefault("amsterdam")), I(d.Refusals.GetValueOrDefault("venice")),
            I(s.Chains.Chains.Values.Count(c => c.Done)), I(commands.Count), top?.Key ?? "", I(top?.Count() ?? 0), I(streak),
            I(s.Focus.Completed.Count), ending?.Id ?? "", I(score),
            I(s.Agents.WagesPaid), s.Flags.Contains("smuggling_caught") ? "1" : "0", I(s.Sakiz.Pull),
            s.Pledge.Id is null ? "" : $"{s.Pledge.Id}:{s.Pledge.Result}", I(Count(s, "guild_mediation")),
            I(Count(s, "steward_decision", "keep")), I(Count(s, "steward_decision", "replace")), I(Count(s, "diplomacy", "repair")),
            I(Count(s, "sakiz_pact", "sign")), I(s.Cities.Values.Sum(c => c.Estates?.Institutions.Count ?? 0)),
            I(s.Cities.Values.Count(c => c.Estates?.Objection?.Choice == "imposed")));
    }

    // POL-48: player-facing political decisions (routine economic orders are left out).
    public static readonly HashSet<string> Political =
    [
        "pledge", "appoint_steward", "steward_decision", "guild_mediation", "institution_objection", "city_institution",
        "diplomacy", "sakiz_pact", "focus", "agent", "city_crisis", "event_chain", "petition", "city_patron", "war_event", "governor", "court_lobby", "surat_concession", "privilege_crisis", "petition_centre",
    ];

    // One line per decade: decisions, and how many repeat the previous decision of the same type.
    public static IEnumerable<string> Decades(SimState s, ulong seed, string mode)
    {
        var log = s.CommandLog.Where(c => Political.Contains(c.Command.Type)).ToList();
        var last = new Dictionary<string, string>();
        var rows = new SortedDictionary<int, (int Decisions, int Repeats)>();
        // POL-50: war prompts per decade, character options among them, and any outside 1645–1669.
        var war = new SortedDictionary<int, (int All, int Special, int OffPeriod)>();
        var special = WarYears.Events.SelectMany(e => e.Options).Where(o => o.Requires != null).Select(o => o.Id).ToHashSet();
        foreach (var c in log)
        {
            var decade = (s.StartYear + c.Week / 52) / 10 * 10;
            var key = $"{c.Command.Target}:{c.Command.Choice}";
            var repeat = last.TryGetValue(c.Command.Type, out var prev) && prev == key;
            last[c.Command.Type] = key;
            var r = rows.GetValueOrDefault(decade);
            rows[decade] = (r.Decisions + 1, r.Repeats + (repeat ? 1 : 0));
            if (c.Command.Type == "war_event")
            {
                var w = war.GetValueOrDefault(decade);
                var year = s.StartYear + c.Week / 52;
                war[decade] = (w.All + 1, w.Special + (special.Contains(c.Command.Choice) ? 1 : 0),
                    w.OffPeriod + (year is < WarYears.FromYear or > WarYears.ToYear ? 1 : 0));
            }
        }
        var end = s.StartYear + s.Week / 52;
        for (var d = s.StartYear / 10 * 10; d <= end && d < s.EndYear; d += 10)
        {
            var (n, rpt) = rows.GetValueOrDefault(d);
            var (wa, ws, wo) = war.GetValueOrDefault(d);
            yield return string.Join(",", seed.ToString(CultureInfo.InvariantCulture), mode, d.ToString(CultureInfo.InvariantCulture),
                n.ToString(CultureInfo.InvariantCulture), rpt.ToString(CultureInfo.InvariantCulture),
                n < SparseDecade ? "seyrek" : n > DenseDecade ? "yoğun" : "",
                wa.ToString(CultureInfo.InvariantCulture), ws.ToString(CultureInfo.InvariantCulture), wo.ToString(CultureInfo.InvariantCulture));
        }
    }

    // Game assumptions for a 10–35 hour century: under one decision a year feels empty, over
    // six a year piles up. Counts only; bot time is never read as human time.
    public const int SparseDecade = 10, DenseDecade = 60;

    private static int Count(SimState s, string type, string? choice = null) =>
        s.CommandLog.Count(c => c.Command.Type == type && (choice == null || c.Command.Choice == choice));

    public static int Run(string[] args)
    {
        var options = new Dictionary<string, string>();
        for (var i = 1; i + 1 < args.Length; i += 2) options[args[i].TrimStart('-')] = args[i + 1];
        var seed = ulong.Parse(options.GetValueOrDefault("seed", "1"), CultureInfo.InvariantCulture);
        var seeds = int.Parse(options.GetValueOrDefault("seeds", "5"), CultureInfo.InvariantCulture);
        var resumeYear = int.Parse(options.GetValueOrDefault("resume-year", "1650"), CultureInfo.InvariantCulture);
        var root = options.GetValueOrDefault("data", Directory.Exists("data") ? "data" : Path.Combine(AppContext.BaseDirectory, "data"));
        var defs = Definitions.Load(root, "izmir_1600");
        var output = Path.GetFullPath(options.GetValueOrDefault("output", "reports")); Directory.CreateDirectory(output);
        using var csv = new StreamWriter(Path.Combine(output, "politics.csv"), false, new UTF8Encoding(false));
        csv.WriteLine(Header);
        using var decades = new StreamWriter(Path.Combine(output, "politics-decades.csv"), false, new UTF8Encoding(false));
        decades.WriteLine("seed,politics,decade,decisions,repeats,load,war,war_special,war_off_period");
        var modes = new (bool Politics, bool Active, string? Branch)[]
            { (true, false, null), (true, true, null), (false, false, null), (true, true, "liman"), (true, true, "iase"), (true, true, "lonca") };
        foreach (var (politics, active, branch) in modes)
            for (var i = 0; i < seeds; i++)
            {
                var id = seed + (ulong)i;
                var policy = new HeadlessPolicy("regional");
                var s = Start(defs, id, politics, policy);
                var tally = new Tally();
                var runner = new TickRunner();
                var stuck = 0;
                while (!s.GameOver && s.Week < (s.EndYear - s.StartYear) * 52)
                {
                    var week = s.Week;
                    Week(s, runner, policy, politics, tally, active, branch);
                    stuck = s.Week == week ? stuck + 1 : 0;
                    if (Environment.GetEnvironmentVariable("POL_TRACE") == "1" && s.Week % 260 == 0 && s.Week != week)
                    {
                        var node = System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(s, Sim.Data.Definitions.Json))!.AsObject();
                        var big = node.Select(p => (p.Key, Len: p.Value?.ToJsonString().Length ?? 0)).OrderByDescending(x => x.Len).Take(4);
                        Console.Error.WriteLine($"[{id} {(active ? branch ?? "active" : politics ? "on" : "off")} w{s.Week}] " + string.Join(" ", big.Select(b => $"{b.Key}={b.Len / 1000}k")));
                    }
                    if (stuck > 100) { Console.Error.WriteLine($"[{id}] stuck at week {s.Week}: event={s.PendingEvent} paused={s.Paused} :: {string.Join(" || ", s.Notifications.TakeLast(3))}"); break; }
                }
                if (s.GameOver && Environment.GetEnvironmentVariable("POL_TRACE") == "1") Console.Error.WriteLine($"[{id} {(active ? branch ?? "active" : politics ? "on" : "off")}] " + s.EndReason + " :: " + string.Join(" || ", s.Notifications.TakeLast(4)));
                var row = Row(s, id, politics, tally, active, branch);
                csv.WriteLine(row);
                foreach (var line in Decades(s, id, row.Split(',')[1])) decades.WriteLine(line);
                Console.WriteLine(row);
            }
        // Resume checks: save in the middle and continue from the file, for the plain "on" run
        // and for one agenda strategy (POL-28).
        var lines = new List<string>();
        var same = true;
        foreach (var branch in new string?[] { null, "liman" })
        {
            var (ok, line) = Resume(defs, seed, resumeYear, branch, Path.Combine(output, $"politics-resume{(branch is null ? "" : "-" + branch)}.json"));
            same &= ok; lines.Add(line); Console.WriteLine(line);
        }
        File.WriteAllText(Path.Combine(output, "politics-resume.csv"),
            "check,year,result,weeks_straight,weeks_resumed,treasury_straight,treasury_resumed\n" + string.Join("\n", lines) + "\n");
        return same ? 0 : 1;
    }

    public static (bool Same, string Line) Resume(Definitions defs, ulong seed, int year, string? branch, string file)
    {
        bool active = branch != null;
        var ps = new HeadlessPolicy("regional"); var pr = new HeadlessPolicy("regional");
        var straight = Start(defs, seed, true, ps);
        var resumed = Start(defs, seed, true, pr);
        var r = new TickRunner(); var tally = new Tally();
        var cut = (year - resumed.StartYear) * 52;
        while (!resumed.GameOver && resumed.Week < cut) Week(resumed, r, pr, true, tally, active, branch);
        SaveGame.Write(resumed, file);
        resumed = SaveGame.Read(defs, file);
        var end = (resumed.EndYear - resumed.StartYear) * 52;
        r = new TickRunner();
        while (!resumed.GameOver && resumed.Week < end) Week(resumed, r, pr, true, tally, active, branch);
        r = new TickRunner();
        while (!straight.GameOver && straight.Week < end) Week(straight, r, ps, true, tally, active, branch);
        var same = JsonSerializer.Serialize(straight, Definitions.Json) == JsonSerializer.Serialize(resumed, Definitions.Json);
        return (same, $"resume{(branch is null ? "" : "_" + branch)},{year},{(same ? "identical" : "different")},{straight.Week},{resumed.Week},{straight.Treasury},{resumed.Treasury}");
    }
}
