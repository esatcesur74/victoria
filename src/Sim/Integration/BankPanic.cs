using Sim.Core;
using Sim.Politics;

namespace Sim.Integration;

// INT-33: a port rumour (POL-68) reaches the merchants and money-changers; a week later every
// city bank (ECO-44) faces a run: its saver asks for the whole deposit, the bank pays from its
// reserve and queues the rest. An official denial within that week stops the run; a denial
// after it calms the queue (the saver leaves the rest on deposit). Each rumour strikes once:
// the set of struck rumours is saved, so loading a game never starts the same panic again.
// The one-week delay is a game assumption.
public sealed class BankPanic
{
    public const int DelayWeeks = 1;

    public sealed class Run
    {
        public string Rumour { get; set; } = "";
        public int Until { get; set; }
    }

    public HashSet<string> Struck { get; set; } = [];
    public Dictionary<string, Run> Runs { get; set; } = [];
    public long Demanded { get; set; }
    public long Paid { get; set; }
    public long Calmed { get; set; }

    public static string Key(Rumours.Rumour r) => $"{r.Id}@{r.Started}";
    public static bool Alarming(string id) => Rumours.Get(id).Source == Rumours.Port;

    public void Step(SimState s)
    {
        if (s.GameOver || s.Network.Banks.Count == 0) return;
        foreach (var (city, run) in Runs.OrderBy(x => x.Key, StringComparer.Ordinal).ToList())
        {
            var live = s.Rumours.Live.Any(r => Key(r) == run.Rumour && s.Week < r.Until);
            if (live) continue;
            if (s.Week < run.Until && s.Network.Banks.TryGetValue(city, out var calm))
            {
                Calmed += calm.Waiting;
                calm.Waiting = 0;
                calm.Confidence = 100;
                s.Notify($"Resmî açıklama: {city} sarrafının önündeki kuyruk dağıldı.");
            }
            Runs.Remove(city);
        }
        foreach (var r in s.Rumours.Live.Where(r => Alarming(r.Id) && s.Week < r.Until && s.Week - r.Started >= DelayWeeks).ToList())
        {
            if (!Struck.Add(Key(r))) continue;
            foreach (var (city, bank) in s.Network.Banks.OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                if (bank.Deposits <= 0 || bank.Waiting > 0 || Runs.ContainsKey(city)) continue;
                if (s.Owners.FirstOrDefault(o => o.Id == bank.Saver) is not { } saver) continue;
                Demanded += bank.Deposits;
                Paid += bank.Withdraw(saver, panic: true);
                Runs[city] = new() { Rumour = Key(r), Until = r.Until };
                s.Notify($"Söylenti sarrafa ulaştı: {city} mevduatı çekiliyor, {bank.Waiting} akçe sırada.");
            }
        }
    }
}
