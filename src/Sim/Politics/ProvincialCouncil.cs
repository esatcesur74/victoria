using Sim.Core;

namespace Sim.Politics;

public sealed class ProvincialCouncil
{
    public long Balance { get; set; }
    public long Received { get; set; }
    public Dictionary<string, long> Contributions { get; set; } = [];
    public int LastWeek { get; set; } = -1;

    public void Credit(string id, long paid)
    {
        if (paid <= 0) return;
        Balance = checked(Balance + paid);
        Received = checked(Received + paid);
        Contributions[id] = checked(Contributions.GetValueOrDefault(id) + paid);
    }

    public void Settle(SimState s)
    {
        if (!s.Features.Politics || s.Week == LastWeek) return;
        LastWeek = s.Week;
        foreach (var (id, city) in s.Cities)
        {
            city.AssessedTax += city.LastTax;
            if ((s.Week + 1) % 52 != 0) continue;
            var due = city.AssessedTax / 5 + city.Arrears;
            var paid = Math.Min(due, Math.Max(0, city.Treasury));
            city.Treasury -= paid;
            city.Arrears = due - paid;
            city.AssessedTax = 0;
            Credit(id, paid);
        }
    }
}
