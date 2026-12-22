using Sim.Core;

namespace Sim.Politics;

public sealed class ProvincialCouncil
{
    public const int RoadGrant = 1800;
    public const int RoadMatch = 900;
    public string? RoadBlocker(SimState s, string id)
    {
        if (!s.Features.Investment || !s.Features.Trade || !s.Features.Politics || s.GameOver ||
            !s.Cities.TryGetValue(id, out var town)) return "Yol yatırımı yapılamıyor.";
        if (town.RoadComplete) return "Yol tamamlandı.";
        if (town.RoadUntil > 0) return $"Yol inşaatı · {town.RoadUntil - s.Week} hafta kaldı";
        if (s.Cities.Values.Any(c => c.RoadUntil > 0)) return "Başka bir yol yapım aşamasında.";
        if (town.ServiceDebt + town.Arrears + town.AdvanceDue > 0) return "Önce yerel borçları kapat.";
        if (Balance < RoadGrant || town.Treasury < RoadMatch) return "Merkezden 1.800 ve şehirden 900 akçe gerekir.";
        return null;
    }

    public void ImproveRoad(SimState s, string id)
    {
        if (RoadBlocker(s, id) is string reason) throw new InvalidOperationException(reason);
        var town = s.Cities[id];
        Balance -= RoadGrant;
        Disbursed += RoadGrant;
        town.Treasury -= RoadMatch;
        town.RoadUntil = s.Week + 26;
        s.Notify($"{s.Defs.City.Name} – {town.Name} yolunun yapımı başladı.");
    }

    public long LoansIssued { get; set; }
    public long LoansRepaid { get; set; }

    public long EmergencyOffer(SimState s, string id)
    {
        if (s.GameOver || !s.Features.Politics || !s.Cities.TryGetValue(id, out var town) ||
            town.AdvanceDue > 0 || town.ServiceDebt <= 0 || town.ServiceDebt > 1500) return 0;
        var amount = Math.Min(1500, town.ServiceDebt + 4 * town.LastServiceCost);
        return Balance >= amount ? amount : 0;
    }

    public void Advance(SimState s, PlayerCommand c)
    {
        var amount = EmergencyOffer(s, c.Target);
        if (amount == 0 || c.Value != amount) throw new InvalidOperationException("Yardım tutarı değişti veya şartlar sağlanmadı.");
        var town = s.Cities[c.Target];
        Balance -= amount;
        LoansIssued += amount;
        town.AdvanceDue = amount;
        town.Treasury += amount - town.ServiceDebt;
        town.ServiceDebt = 0;
        s.Notify($"{town.Name} · {amount} akçe avansla hizmet borçları ödendi. Haftalık verginin %10 kadarı geri ödemeye ayrıldı.");
    }

    private void RecoverAdvance(Economy.CityEconomy city)
    {
        if (city.AdvanceDue <= 0 || city.LastTax <= 0 || city.Treasury <= 0) return;
        var payment = Math.Min(Math.Min(city.AdvanceDue, city.Treasury), (city.LastTax + 9) / 10);
        city.Treasury -= payment;
        city.AdvanceDue -= payment;
        Balance += payment;
        LoansRepaid += payment;
    }

    public void Concede(SimState s, string id)
    {
        if (s.GameOver || !s.Features.Politics || !s.Cities.TryGetValue(id, out var city) ||
            city.PetitionDeadline <= s.Week)
            throw new InvalidOperationException("Açık bir itiraz yok.");
        city.CentralShare = 20;
        city.ShareLockedUntil = s.Week + 52;
        city.PetitionDeadline = city.DissentWeeks = 0;
        s.Notify($"{city.Name} itirazı kabul edildi. Merkez payı %20 oldu.");
    }

    // POL-12: a timed counter-offer during a share petition. Only future weeks are repriced.
    public const int CounterRate = 25;
    public const int CounterWeeks = 26;
    public const int CounterDeliberation = 2;
    public const double CounterAcceptSupport = 40;
    public Dictionary<string, CounterOffer> Counters { get; set; } = [];

    public sealed class CounterOffer
    {
        public int Decision { get; set; }
        public int Until { get; set; }
        public string State { get; set; } = "pending";
        public int Petition { get; set; }
    }

    public int EffectiveShare(SimState s, string id, Economy.CityEconomy city) =>
        Counters.TryGetValue(id, out var c) && c.State == "accepted" && s.Week < c.Until ? CounterRate : city.CentralShare;

    public string? CounterBlocker(SimState s, string id)
    {
        if (s.GameOver || !s.Features.Politics || !s.Cities.TryGetValue(id, out var city) || city.PetitionDeadline <= s.Week)
            return "Açık bir itiraz yok.";
        if (Counters.TryGetValue(id, out var c) && c.Petition == city.PetitionDeadline) return "Bu itiraza zaten karşı teklif verildi.";
        return city.PetitionDeadline - s.Week <= CounterDeliberation ? "Şehrin teklifi görüşmesine vakit kalmadı." : null;
    }

    public void Counter(SimState s, string id)
    {
        if (CounterBlocker(s, id) is string reason) throw new InvalidOperationException(reason);
        var city = s.Cities[id];
        Counters[id] = new() { Decision = s.Week + CounterDeliberation, Petition = city.PetitionDeadline };
        s.Notify($"{city.Name}'a karşı teklif: {CounterWeeks} hafta %{CounterRate} merkez payı. Şehir {CounterDeliberation} hafta içinde yanıt verecek.");
    }

    private void Deliberate(SimState s, string id, Economy.CityEconomy city)
    {
        if (!Counters.TryGetValue(id, out var c) || c.State != "pending") return;
        if (city.PetitionDeadline != c.Petition) { c.State = "expired"; return; }
        if (s.Week + 1 < c.Decision) return;
        if (city.Support + s.PortPower.Leverage(s, id) >= CounterAcceptSupport)
        {
            c.State = "accepted";
            c.Until = s.Week + 1 + CounterWeeks;
            city.PetitionDeadline = city.DissentWeeks = 0;
            city.ShareLockedUntil = Math.Max(city.ShareLockedUntil, c.Until);
            s.Notify($"{city.Name} karşı teklifi kabul etti. {CounterWeeks} hafta merkez payı %{CounterRate}.");
        }
        else
        {
            c.State = "rejected";
            s.Notify($"{city.Name} karşı teklifi reddetti. İtiraz sürüyor.");
        }
    }

    private static void Review(SimState s, Economy.CityEconomy city, bool countered, int leverage = 0)
    {
        if (city.PetitionDeadline > 0)
        {
            if (city.Support + leverage >= 55)
            {
                city.PetitionDeadline = city.DissentWeeks = 0;
                s.Notify($"{city.Name} desteği toparlandı. İtiraz geri çekildi.");
            }
            else if (s.Week + 1 >= city.PetitionDeadline)
            {
                city.PetitionDeadline = city.DissentWeeks = 0;
                city.ResistanceUntil = s.Week + 27;
                s.Reputation = Math.Max(0, s.Reputation - 2);
                s.Notify($"{city.Name} itirazı sonuçsuz kaldı. İtibar −2, merkez payı 26 hafta yarıya düştü.");
            }
            return;
        }
        city.DissentWeeks = !countered && city.CentralShare == 30 && city.Support + leverage < 50 && s.Week >= city.ResistanceUntil
            ? city.DissentWeeks + 1 : 0;
        if (city.DissentWeeks < 13) return;
        city.PetitionDeadline = s.Week + 14;
        var leader = city.Estates?.MostAggrieved(s) is { Length: > 0 } name ? $" İtirazın başını {name} çekiyor." : "";
        s.Notify($"{city.Name} merkez payına itiraz ediyor.{leader} 13 hafta içinde payı düşür veya desteği 55 seviyesine çıkar.");
    }

    public const long Grant = 600;
    public long Disbursed { get; set; }
    public int NextGrantWeek { get; set; }

    public string? GrantBlocker(SimState s, string id)
    {
        if (!s.Features.Politics || s.GameOver || !s.Cities.TryGetValue(id, out var city)) return "Şehir bulunamadı.";
        if (s.Week < NextGrantWeek) return $"Yeni ödenek için {NextGrantWeek - s.Week} hafta kaldı.";
        if (Balance < Grant) return "Merkez hazinesinde 600 akçe gerekiyor.";
        if (city.Arrears > 0 || city.ServiceDebt > 0) return "Önce merkez ve hizmet borçları ödenmeli.";
        if (city.Treasury < city.ExpansionCost() - Grant) return "Yerel katkı yetersiz.";
        if (city.Support < 55 || city.CompletionWeek > 0 || city.Expansions >= 3 || !s.Features.Investment)
            return "Şehir şu an yatırım yapamıyor.";
        return city.Estates?.Veto(s, "expansion");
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
            town.PetitionDeadline > s.Week || c.Value == town.CentralShare)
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
        s.PortPower.Observe(s);
        foreach (var (id, city) in s.Cities)
        {
            if (city.RoadUntil > 0 && s.Week + 1 >= city.RoadUntil)
            {
                city.RoadComplete = true;
                city.RoadUntil = 0;
                s.Notify($"{s.Defs.City.Name} – {city.Name} yolu tamamlandı.");
            }
            RecoverAdvance(city);
            city.AssessedTax += city.LastTax;
            var share = EffectiveShare(s, id, city);
            var rate = s.Week < city.ResistanceUntil ? share / 2 : share;
            city.AccruedHundredths = checked(city.AccruedHundredths + city.LastTax * rate);
            Deliberate(s, id, city);
            Review(s, city, EffectiveShare(s, id, city) != city.CentralShare, s.PortPower.Leverage(s, id));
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
