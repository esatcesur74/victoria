using Sim.Core;

namespace Sim.Politics;

// POL-77: counter-intelligence against the governor's own agents (POL-25). While agents are on
// the payroll the governor's plans can leak: a foreign partner, or a local hand, learns them and
// the city's trade suffers (rivals act first). The governor may investigate (the finding is
// right with a known chance, better with a tercüman), then accuse a suspect. A right accusation
// ends the leak and earns credit; a wrong one against a foreign partner costs dearly in
// standing and reputation, and the leak goes on. A leak dies out by itself after a year.
// Historical frame: the Venetian bailo's informers in Istanbul, dragomans serving two masters,
// the Dutch and English consuls' correspondents in İzmir. Every number is a game assumption.
public sealed class CounterIntel
{
    public const int CheckWeeks = 26, LeakWeeks = 52, InvestigateWeeks = 6;
    public const double LeakChance = .15, PerAgent = .05, TradeLoss = .98, Accuracy = .7, TercumanBonus = .1;
    public const long InvestigateCost = 300;
    public const int RightReputation = 2, RightStanding = 3, WrongReputation = 2, WrongStanding = 10;
    public const string Local = "yerel";

    public static readonly string[] Partners = ["venice", "amsterdam", "london"];

    public sealed class Leak
    {
        public int Id { get; set; }
        public string Source { get; set; } = "";
        public int Until { get; set; }
        public int FindingAt { get; set; }        // investigation result week (0: none)
        public string Finding { get; set; } = "";
        public List<string> Accused { get; set; } = [];
    }

    public SimRandom Dice { get; set; } = new(37);
    public bool Seeded { get; set; }
    public int NextId { get; set; } = 1;
    public Leak? Active { get; set; }
    public int Caught { get; set; }
    public int Wrong { get; set; }

    public const string ModifierId = "leak";
    // A city has no envoy of its own in its own streets.
    public static string[] Suspects(SimState s) => [.. Partners.Where(p => !s.CityId.StartsWith(p)), Local];
    public bool Pending(SimState s) => Active is { } l && s.Week < l.Until;

    public void Step(SimState s)
    {
        if (!s.Governor.Locked || s.GameOver) return;
        if (!Seeded) { Dice = new(s.Random.State ^ 0x5b1e5UL); Seeded = true; }   // never draws from s.Random
        if (Active is { } l)
        {
            if (l.FindingAt > 0 && s.Week >= l.FindingAt && l.Finding == "")
            {
                var right = Accuracy + (s.Agents.Hired.Contains("tercuman") ? TercumanBonus : 0);
                var others = Suspects(s).Where(x => x != l.Source).ToList();
                l.Finding = Dice.NextDouble() < right ? l.Source : others[(int)(Dice.NextDouble() * others.Count)];
                s.Notify($"Soruşturma sonucu: sızıntı {Name(l.Finding)} tarafından yapılıyor gibi görünüyor.");
            }
            if (s.Week >= l.Until) Close(s, "Sızıntı kendiliğinden kurudu.");
            return;
        }
        if (!s.Docket.Free(s) || s.Agents.Hired.Count == 0 || (s.Week + 1) % CheckWeeks != 0) return;
        if (Dice.NextDouble() >= LeakChance + PerAgent * s.Agents.Hired.Count) return;
        var suspects = Suspects(s);
        var source = suspects[(int)(Dice.NextDouble() * suspects.Length)];
        Active = new() { Id = NextId++, Source = source, Until = s.Week + LeakWeeks };
        s.Modifiers.RemoveAll(m => m.Id == ModifierId);
        s.Modifiers.Add(new() { Id = ModifierId, Target = "trade", Multiplier = TradeLoss, ExpiresWeek = s.Week + LeakWeeks });
        s.Notify("Planlarımız sızıyor: rakipler ticaret kararlarımızı önceden öğreniyor.");
    }

    public static string Name(string suspect) => suspect == Local ? "yerel bir kâtip" : ForeignQuarters.Nation(suspect) + " temsilcisi";

    public string? Blocker(SimState s, string choice)
    {
        if (s.GameOver) return "Oyun bitti.";
        if (!Pending(s)) return "Bilinen bir sızıntı yok.";
        var l = Active!;
        if (choice == "investigate")
        {
            if (l.FindingAt > 0) return "Soruşturma zaten yapıldı.";
            return s.Treasury < InvestigateCost ? $"Soruşturma için {InvestigateCost} akçe gerekir." : null;
        }
        if (choice.StartsWith("accuse:") && choice[7..] is var who && Suspects(s).Contains(who))
            return l.Accused.Contains(who) ? "Bu taraf zaten suçlandı." : null;
        return "Geçersiz seçim.";
    }

    public void Act(SimState s, string choice)
    {
        if (Blocker(s, choice) is { } why) throw new InvalidOperationException(why);
        var l = Active!;
        if (choice == "investigate")
        {
            s.AddTreasury(-InvestigateCost);
            l.FindingAt = s.Week + InvestigateWeeks;
            return;
        }
        var who = choice[7..];
        l.Accused.Add(who);
        if (who == l.Source)
        {
            Caught++;
            s.Reputation = Math.Min(100, s.Reputation + RightReputation);
            if (who != Local) s.Diplomacy.Adjust(who, -RightStanding);
            Close(s, $"Sızıntı kapatıldı: {Name(who)} yakalandı (itibar +{RightReputation}).");
            return;
        }
        Wrong++;
        s.Reputation = Math.Max(0, s.Reputation - WrongReputation);
        if (who != Local) s.Diplomacy.Adjust(who, -WrongStanding);
        s.Notify($"Yanlış suçlama: {Name(who)} masum çıktı" + (who != Local ? $", duruş −{WrongStanding}" : "") + $", itibar −{WrongReputation}. Sızıntı sürüyor.");
    }

    // The leak is stopped without asking whose it was (Integration/Cases).
    public void Settle(SimState s) => Close(s, "Sızıntı kapandı; kimden geldiği öğrenilmedi.");

    private void Close(SimState s, string text)
    {
        Active = null;
        s.Modifiers.RemoveAll(m => m.Id == ModifierId);
        s.Notify(text);
    }
}
