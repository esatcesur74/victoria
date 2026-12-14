using Sim.Core;

namespace Sim.Politics;

public sealed class ProvincialCouncil
{
    public void SetShare(SimState s, PlayerCommand c)
    {
        if (s.GameOver || !s.Features.Politics || c.Value is not (10 or 20 or 30) ||
            !s.Cities.TryGetValue(c.Target, out var town) || s.Week < town.ShareLockedUntil ||
            c.Value == town.CentralShare)
            throw new InvalidOperationException("Merkez payı değiştirilemiyor.");
        town.CentralShare = (int)c.Value;
        town.ShareLockedUntil = s.Week + 52;
        s.Notify($"{town.Name} · Yeni gelirlerin %{town.CentralShare} kadarı bir yıl boyunca merkeze ayrılacak.");
    }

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
            city.AccruedHundredths = checked(city.AccruedHundredths + city.LastTax * city.CentralShare);
            if ((s.Week + 1) % 52 != 0) continue;
            var due = city.AccruedHundredths / 100 + city.Arrears;
            city.AccruedHundredths %= 100;
            var paid = Math.Min(due, Math.Max(0, city.Treasury));
            city.Treasury -= paid;
            city.Arrears = due - paid;
            city.AssessedTax = 0;
            Credit(id, paid);
        }
    }
}
