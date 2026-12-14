using Sim.Core;

namespace Sim.Politics;

public sealed class ProvincialCouncil
{
    public const long Grant = 600;
    public long Disbursed { get; set; }
    public int NextGrantWeek { get; set; }

    public string? GrantBlocker(SimState s, string id)
    {
        if (!s.Features.Politics || s.GameOver || !s.Cities.TryGetValue(id, out var city)) return "Şehir bulunamadı.";
        if (s.Week < NextGrantWeek) return $"Yeni ödenek için {NextGrantWeek - s.Week} hafta kaldı.";
        if (Balance < Grant) return "Merkez hazinesinde 600 akçe gerekiyor.";
        if (city.Arrears > 0) return "Önce birikmiş merkez borcu ödenmeli.";
        if (city.Treasury < city.ExpansionCost() - Grant) return "Yerel katkı yetersiz.";
        if (city.Support < 55 || city.CompletionWeek > 0 || city.Expansions >= 3 || !s.Features.Investment)
            return "Şehir şu an yatırım yapamıyor.";
        return null;
    }

    public void CoFund(SimState s, string id)
    {
        if (GrantBlocker(s, id) is string reason) throw new InvalidOperationException(reason);
        var city = s.Cities[id];
        city.Treasury = checked(city.Treasury + Grant);
        city.Expand(s);
        Balance -= Grant;
        Disbursed += Grant;
        NextGrantWeek = s.Week + 52;
        s.Notify($"{city.Name} yatırımı için merkezden {Grant} akçe ayrıldı.");
    }

    public void Repay(SimState s, string id)
    {
        if (!s.Features.Politics || s.GameOver || !s.Cities.TryGetValue(id, out var city)
            || city.Arrears <= 0 || city.Treasury <= 0) throw new InvalidOperationException("Ödeme yapılamıyor.");
        var amount = Math.Min(city.Arrears, city.Treasury);
        city.Arrears -= amount;
        city.Treasury -= amount;
        Credit(id, amount);
        s.Notify($"{city.Name} · Merkez borcunun {amount} akçesi ödendi.");
    }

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
