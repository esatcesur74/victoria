using Sim.Core;

namespace Sim.Politics;

// POL-19: two multi-step political event chains tied to different decades. Each chain has
// two player choices and a delayed outcome that depends on them. The historical anchors are
// cited in docs/politics/OLAY_ZINCIRLERI.md; every number here is a game-balance assumption.
public sealed class ChainState
{
    public string Id { get; set; } = "";
    public int Shift { get; set; }
    public bool Scheduled { get; set; }
    public string Stage { get; set; } = "";
    public int Due { get; set; }
    public int Deadline { get; set; }
    public bool Done { get; set; }
    public Dictionary<string, string> Choices { get; set; } = [];
}

public sealed class EventChains
{
    public const int AnswerWeeks = 8;

    // Effect fields are used by the city chains (CityProfiles.Chains); İzmir's two chains keep
    // their effects in Apply and Outcome below.
    public sealed record Option(string Id, string Label, long Cost = 0, double Reputation = 0,
        (string Estate, int Amount, int Weeks)[]? Moods = null, (string Route, double Multiplier, int Weeks)? Route = null,
        (string Partner, int Amount)? Influence = null);
    public sealed record Stage(string Id, string Text, Option[] Options, string Default);
    // The first outcome whose choices all match applies; an empty When is the fallback.
    public sealed record Result(Dictionary<string, string> When, string Text, double Reputation = 0,
        (string Estate, int Amount, int Weeks)[]? Moods = null, (string Route, double Multiplier, int Weeks)? Route = null,
        (string Partner, int Amount)? Influence = null);
    public sealed record Chain(string Id, string Title, int FirstYear, int LastYear, Stage[] Stages,
        int NextWeeks = 52, int OutcomeWeeks = 26, Result[]? Results = null);

    public static readonly Chain[] All =
    [
        new("consuls", "Konsoloslar İzmir'e taşınıyor", 1619, 1624, NextWeeks: 26, OutcomeWeeks: 52, Stages:
        [
            new("house", "Hollanda konsolosu Sakız'dan İzmir'e taşınmak, gümrük yanında bir ev istiyor.",
                [new("grant", "Gümrük yanında ev ver (200 akçe)"), new("refer", "İstanbul'a havale et")], "refer"),
            new("bailo", "Venedik balyosu Hollanda'ya tanınan kolaylıktan şikâyetçi.",
                [new("venice", "Venedik'i kolla"), new("gifts", "İki tarafa hediye ver (300 akçe)"), new("silent", "Yanıt verme")], "silent"),
        ]),
        new("holy_league", "Viyana seferi ve Kutsal İttifak", 1683, 1686, Stages:
        [
            new("levy", "Viyana seferi için imdâd-ı seferiyye istendi: 1200 akçe.",
                [new("treasury", "Hazineden öde"), new("estates", "Zümrelere yükle")], "estates"),
            new("league", "Venedik Kutsal İttifak'a katıldı. Venedik gemileri limanda.",
                [new("cut", "Venedik ticaretini kes"), new("quiet", "Sessizce sürdür")], "quiet"),
        ]),
    ];

    public bool Enabled { get; set; }
    public Dictionary<string, ChainState> Chains { get; set; } = [];
    public List<Petitions.OpinionEffect> Effects { get; set; } = [];

    public int Opinion(int week, string estate) => Effects.Where(e => e.Estate == estate && week < e.Until).Sum(e => e.Amount);

    public static Chain Get(string id) => All.FirstOrDefault(c => c.Id == id) ?? throw new InvalidOperationException("Olay zinciri bulunamadı.");
    // City depth: each start has its own chains; İzmir and unknown cities use All.
    public static Chain[] Catalogue(string city) => CityProfiles.Chains.GetValueOrDefault(city) ?? All;
    public static Chain Find(string city, string id) => Catalogue(city).FirstOrDefault(c => c.Id == id) ?? throw new InvalidOperationException("Olay zinciri bulunamadı.");

    // The chain's start window, moved in alternative event mode. Drawn once and stored.
    private ChainState Schedule(SimState s, Chain chain)
    {
        if (!Chains.TryGetValue(chain.Id, out var state)) Chains[chain.Id] = state = new() { Id = chain.Id };
        if (state.Scheduled) return state;
        state.Scheduled = true;
        if (s.EventMode == "alternative" && s.HistoricalShiftYears > 0)
        {
            var n = s.HistoricalShiftYears;
            var shift = (int)(s.Random.NextDouble() * (2 * n + 1)) - n;
            state.Shift = Math.Clamp(shift, s.StartYear - chain.FirstYear, s.EndYear - 3 - chain.LastYear);
        }
        return state;
    }

    public bool InWindow(SimState s, Chain chain)
    {
        var shift = Chains.TryGetValue(chain.Id, out var state) ? state.Shift : 0;
        return s.Year >= chain.FirstYear + shift && s.Year <= chain.LastYear + shift;
    }

    public void Step(SimState s)
    {
        if (!Enabled || !s.Features.Politics) return;
        foreach (var chain in Catalogue(s.CityId))
        {
            var state = Schedule(s, chain);
            if (state.Done) continue;
            // A chain starts once: after it has a stage it never re-enters its window.
            if (state.Stage == "")
            {
                if (!InWindow(s, chain)) continue;
                Open(s, chain, state, chain.Stages[0]);
                continue;
            }
            if (state.Stage == "outcome")
            {
                if (s.Week + 1 >= state.Due) { Outcome(s, chain, state); state.Done = true; state.Stage = "done"; }
                continue;
            }
            if (state.Due > s.Week + 1) continue;
            if (state.Deadline == 0) { Open(s, chain, state, chain.Stages.First(x => x.Id == state.Stage)); continue; }
            if (s.Week + 1 >= state.Deadline)
            {
                var stage = chain.Stages.First(x => x.Id == state.Stage);
                s.Notify($"{chain.Title}: karar verilmedi, \"{stage.Options.First(o => o.Id == stage.Default).Label}\" uygulandı.");
                Apply(s, chain, state, stage, stage.Default);
            }
        }
    }

    private static void Open(SimState s, Chain chain, ChainState state, Stage stage)
    {
        state.Stage = stage.Id;
        state.Deadline = s.Week + 1 + AnswerWeeks;
        s.Notify($"{chain.Title}: {stage.Text} Seçenekler: {string.Join(" / ", stage.Options.Select(o => $"{o.Id} ({o.Label})"))}. {AnswerWeeks} hafta.");
    }

    public string? AnswerBlocker(SimState s, string chainId, string choice)
    {
        if (!Enabled || s.GameOver || !s.Features.Politics) return "Olay zincirleri kapalı.";
        if (!Chains.TryGetValue(chainId, out var state) || state.Deadline == 0 || state.Done || state.Stage is "" or "outcome")
            return "Bekleyen karar yok.";
        var stage = Find(s.CityId, chainId).Stages.First(x => x.Id == state.Stage);
        if (stage.Options.FirstOrDefault(o => o.Id == choice) is not { } o) return "Geçersiz seçim.";
        return Price(s, stage.Id, o) > s.Treasury ? "Hazine yetersiz." : null;
    }

    public void Answer(SimState s, string chainId, string choice)
    {
        if (AnswerBlocker(s, chainId, choice) is string reason) throw new InvalidOperationException(reason);
        var chain = Find(s.CityId, chainId);
        var state = Chains[chainId];
        Apply(s, chain, state, chain.Stages.First(x => x.Id == state.Stage), choice);
    }

    // The amounts were set for a purse of a few thousand. The construction game takes in a hundred thousand a year,
    // so there an affair of state costs as much as a building.
    public const int WorksScale = 10;
    public static long Price(SimState s, string stage, Option option) => (Cost(stage, option.Id) + option.Cost) * (s.Works.Enabled ? WorksScale : 1);

    private static long Cost(string stage, string choice) => (stage, choice) switch
    {
        ("house", "grant") => 200, ("bailo", "gifts") => 300, ("levy", "treasury") => 1200, _ => 0
    };

    private void Mood(SimState s, string estate, int amount, int weeks) =>
        Effects.Add(new() { Estate = estate, Amount = amount, Until = s.Week + weeks });

    private static void Reputation(SimState s, double delta) => s.Reputation = Math.Clamp(s.Reputation + delta, 0, 100);

    private static void Route(SimState s, string id, string route, double multiplier, int weeks)
    {
        s.Modifiers.RemoveAll(m => m.Id == id);
        s.Modifiers.Add(new() { Id = id, Target = $"route:{route}", Multiplier = multiplier, ExpiresWeek = s.Week + 1 + weeks });
    }

    // Immediate effects of a choice, then the next step and its delay.
    private void Apply(SimState s, Chain chain, ChainState state, Stage stage, string choice)
    {
        state.Choices[stage.Id] = choice;
        state.Deadline = 0;
        var picked = stage.Options.First(o => o.Id == choice);
        s.Treasury -= Price(s, stage.Id, picked);
        if (chain.Results != null)
            Effect(s, $"chain_{chain.Id}_{stage.Id}", picked.Reputation, picked.Moods, picked.Route, picked.Influence);
        else switch (stage.Id, choice)
        {
            case ("house", "grant"):
                Mood(s, "frenk_konsolosluklari", 6, 52); Mood(s, "ulema", -4, 52);
                s.Amsterdam.Trust = Math.Min(100, s.Amsterdam.Trust + 5);
                break;
            case ("house", "refer"): Mood(s, "frenk_konsolosluklari", -3, 26); break;
            case ("bailo", "venice"):
                s.Diplomacy.Adjust("venice", 6);
                s.Amsterdam.Trust = Math.Max(0, s.Amsterdam.Trust - 6);
                break;
            case ("bailo", "gifts"):
                s.Diplomacy.Adjust("venice", 2);
                s.Amsterdam.Trust = Math.Min(100, s.Amsterdam.Trust + 2);
                break;
            case ("bailo", "silent"): s.Diplomacy.Adjust("venice", -4); break;
            case ("levy", "treasury"): Reputation(s, 2); Mood(s, "yeniceri", 4, 52); break;
            case ("levy", "estates"): Mood(s, "tuccarlar", -6, 52); Mood(s, "loncalar", -6, 52); Mood(s, "koyluler", -4, 52); break;
            case ("league", "cut"):
                Route(s, "chain_league_venice", "venice", .3, 156);
                s.Diplomacy.Adjust("venice", -15);
                Mood(s, "yeniceri", 4, 52); Mood(s, "frenk_konsolosluklari", -6, 52);
                Reputation(s, 2);
                break;
        }
        var index = Array.FindIndex(chain.Stages, x => x.Id == stage.Id);
        if (index + 1 < chain.Stages.Length)
        {
            state.Stage = chain.Stages[index + 1].Id;
            state.Due = s.Week + chain.NextWeeks;
        }
        else
        {
            state.Stage = "outcome";
            state.Due = s.Week + chain.OutcomeWeeks;
        }
    }

    private void Effect(SimState s, string id, double reputation, (string Estate, int Amount, int Weeks)[]? moods,
        (string Route, double Multiplier, int Weeks)? route, (string Partner, int Amount)? influence)
    {
        if (reputation != 0) Reputation(s, reputation);
        foreach (var (estate, amount, weeks) in moods ?? []) Mood(s, estate, amount, weeks);
        if (route is { } r) Route(s, id, r.Route, r.Multiplier, r.Weeks);
        if (influence is { } i) s.Diplomacy.Adjust(i.Partner, i.Amount);
    }

    // The delayed consequence, decided by both earlier choices. Applied once.
    private void Outcome(SimState s, Chain chain, ChainState state)
    {
        var c = state.Choices;
        if (chain.Results != null)
        {
            var r = chain.Results.First(x => x.When.All(w => c.GetValueOrDefault(w.Key) == w.Value));
            Effect(s, $"chain_{chain.Id}", r.Reputation, r.Moods, r.Route, r.Influence);
            s.Notify($"{chain.Title}: {r.Text}");
            return;
        }
        if (chain.Id == "consuls")
        {
            if (c["bailo"] == "venice")
            {
                Route(s, "chain_consuls", "venice", 1.10, 52); Mood(s, "frenk_konsolosluklari", 3, 52);
                s.Notify($"{chain.Title}: Venedik kolonisi İzmir'de kaldı, Venedik hattı bir yıl %10 güçlü.");
            }
            else if (c["house"] == "grant")
            {
                Route(s, "chain_consuls", "amsterdam", 1.15, 52);
                s.Notify($"{chain.Title}: Hollanda gemileri Sakız yerine İzmir'e uğruyor, Amsterdam hattı bir yıl %15 güçlü.");
            }
            else
            {
                Route(s, "chain_consuls_a", "amsterdam", .95, 52); Route(s, "chain_consuls_v", "venice", .95, 52);
                s.Notify($"{chain.Title}: konsoloslar Sakız'da kaldı, iki Frenk hattı bir yıl %5 zayıf.");
            }
            return;
        }
        if (c["league"] == "cut")
        {
            s.Diplomacy.Adjust("venice", -5);
            s.Notify($"{chain.Title}: Venedik gemileri Mora'ya döndü. İstanbul İzmir'in sadakatini kaydetti.");
            return;
        }
        var penalty = c["levy"] == "treasury" ? 1 : 4;
        Reputation(s, -penalty);
        s.Notify($"{chain.Title}: İstanbul Venedik ticaretinin sürdüğünü öğrendi. İtibar −{penalty}.");
    }
}
