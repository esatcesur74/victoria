using Sim.Core;

namespace Sim.Politics;

public sealed record TaxWeek(double Customs, double Guild, double Tithe)
{
    public double Amount(string tax) => tax switch
    {
        "customs" => Customs, "guild" => Guild, "tithe" => Tithe,
        _ => throw new ArgumentException("Bu vergi iltizama verilemez.", nameof(tax))
    };
}

public sealed record RevenueBid(string OwnerId, int Weeks, long Advance, double Estimate);
public sealed record FarmResult(string Tax, string OwnerId, int ClosedWeek, long Advance,
    double Collected, long Refund, int Findings);

public sealed class RevenueBook
{
    public List<FarmResult> Results { get; set; } = [];

    public static long Refund(TaxFarm farm, int week)
    {
        if (farm.Advance <= 0 || week < farm.StartWeek || week >= farm.ExpiresWeek) return 0;
        var unelapsed = (double)(farm.ExpiresWeek - week) / (farm.ExpiresWeek - farm.StartWeek);
        // Cover both unearned principal and the remaining term, plus a cancellation premium.
        return checked((long)Math.Ceiling(Math.Max(farm.Advance - farm.Collected, farm.Advance * unelapsed)
            + farm.Advance * .1));
    }

    public void BuyBack(SimState s, PlayerCommand command)
    {
        var farm = s.TaxFarms.SingleOrDefault(f => f.Tax == command.Target);
        if (!s.Features.Politics || s.GameOver || farm == null)
            throw new InvalidOperationException("Geri alınabilecek iltizam yok.");
        var refund = Refund(farm, s.Week);
        if (refund == 0 || refund != command.Value || refund > s.Treasury || farm.OwnerId != command.Choice)
            throw new InvalidOperationException("Geri alım bedeli değişti veya hazine yetersiz.");
        var owner = s.Owners.Single(o => o.Id == farm.OwnerId);
        owner.Cash = checked(owner.Cash + refund);
        s.Treasury -= refund;
        Close(s, farm, s.Week, refund);
    }

    public void Expire(SimState s, int week)
    {
        foreach (var farm in s.TaxFarms.Where(f => f.ExpiresWeek <= week).ToArray())
            Close(s, farm, farm.ExpiresWeek, 0);
    }

    private void Close(SimState s, TaxFarm farm, int week, long refund)
    {
        s.TaxFarms.Remove(farm);
        Results.Add(new(farm.Tax, farm.OwnerId, week, farm.Advance, farm.Collected, refund, farm.Findings));
        if (Results.Count > 8) Results.RemoveAt(0);
        s.Notify($"{Name(farm.Tax)} tahsilatı yeniden hazinede.");
    }

    public const int AuditCost = 400;
    public static double Pressure(SimState s, string estate) =>
        s.TaxFarms.Where(f => s.Week < f.ExpiresWeek && estate == (f.Tax switch
        {
            "customs" => "tuccarlar", "guild" => "loncalar", "tithe" => "koyluler", _ => null
        })).Sum(f => 4 + f.Grievance * .16);

    public static void Audit(SimState s, string tax)
    {
        var farm = s.TaxFarms.SingleOrDefault(f => f.Tax == tax && s.Week < f.ExpiresWeek);
        if (!s.Features.Politics || s.GameOver || farm == null || s.Week < farm.AuditUntil || s.Treasury < AuditCost)
            throw new InvalidOperationException("Denetim için açık sözleşme, dolmuş süre ve yeterli hazine gerekir.");
        s.Treasury -= AuditCost;
        farm.Grievance = Math.Max(0, farm.Grievance - 30);
        farm.AuditUntil = s.Week + 13;
        s.Notify($"{Name(tax)} denetimi başladı. 13 hafta gözetim altında.");
    }

    private static void Review(SimState s, TaxFarm farm, double amount)
    {
        var change = s.Week < farm.AuditUntil || amount <= 0 ? -1 :
            s.Enforcement.GetValueOrDefault("iltizam") switch { "strict" => -2, "lax" => 2, _ => .5 };
        farm.Grievance = Math.Clamp(farm.Grievance + change, 0, 100);
        if ((s.Week + 1 - farm.StartWeek) % 13 != 0 || farm.Grievance < 50 || s.Week < farm.AuditUntil) return;
        farm.Findings++;
        s.Reputation = Math.Max(0, s.Reputation - 2);
        s.InspectionRisk = Math.Min(1, s.InspectionRisk + .03);
        s.Notify($"{Name(farm.Tax)} şikâyetleri merkeze ulaştı. İtibar −2, teftiş riski +3 puan.");
    }

    public static string Name(string tax) => tax switch
    {
        "customs" => "Gümrük", "guild" => "Lonca resmi", "tithe" => "Öşür",
        _ => throw new InvalidOperationException("Geçersiz vergi kalemi.")
    };

    public IEnumerable<RevenueBid> Bids(SimState s, string tax)
    {
        if (!s.Features.Politics || s.GameOver || tax is not ("customs" or "guild" or "tithe")
            || s.Compact.Active(s.Week, tax) || s.Compact.Reserved(s.Week, tax)
            || s.TaxFarms.Any(f => f.Tax == tax)) yield break;
        // Leave unobserved weeks at zero instead of extrapolating a single harvest.
        var annual = LastYear(tax);
        foreach (var owner in s.Owners.OrderBy(o => o.Id, StringComparer.Ordinal))
        {
            var specialist = owner.Type == "tax_farmer";
            if (!specialist && !(s.CityId == "izmir_1600" && owner.Type == "merchant" && owner.Id == "merchant")) continue;
            if (s.TaxFarms.Any(f => f.OwnerId == owner.Id)) continue;
            var years = specialist ? 3 : 1;
            if (!s.FreePlay && s.Week + years * 52 > (s.EndYear - s.StartYear) * 52) continue;
            var estimate = annual * years;
            var budget = specialist ? owner.Cash : TermCredit.Investable(s, owner) / 2;
            var advance = Math.Min(budget, (long)Math.Max(3000, estimate * (specialist ? .65 : .85)));
            if (advance >= 3000) yield return new(owner.Id, years * 52, advance, estimate);
        }
    }

    public void Award(SimState s, PlayerCommand command)
    {
        var bid = Bids(s, command.Target).FirstOrDefault(b => command.Choice == ""
            ? s.Owners.Any(o => o.Id == b.OwnerId && o.Type == "tax_farmer") : b.OwnerId == command.Choice);
        if (bid == null || (command.Value != 0 && command.Value != bid.Advance))
            throw new InvalidOperationException("İltizam teklifi artık geçerli değil.");
        var owner = s.Owners.Single(o => o.Id == bid.OwnerId);
        s.Treasury = checked(s.Treasury + bid.Advance);
        owner.Cash -= bid.Advance;
        s.TaxFarms.Add(new() { Tax = command.Target, OwnerId = bid.OwnerId, Advance = bid.Advance,
            ExpiresWeek = s.Week + bid.Weeks, StartWeek = s.Week });
        s.Notify($"{Name(command.Target)} · {owner.Name} peşin {bid.Advance} akçe ödedi.");
    }

    public List<TaxWeek> History { get; set; } = [];
    public double LastYear(string tax) => History.Sum(w => w.Amount(tax));

    public static void Credit(Owner owner, double amount)
    {
        var balance = owner.MoneyRemainder + amount;
        // For a fractional debit only the remaining whole coins can be committed again.
        var whole = checked((long)Math.Floor(balance));
        owner.Cash = checked(owner.Cash + whole);
        owner.MoneyRemainder = balance - whole;
    }

    public void Collect(SimState s)
    {
        var taxes = s.TaxIncome;
        History.Add(new(taxes.GetValueOrDefault("customs"), taxes.GetValueOrDefault("guild"), taxes.GetValueOrDefault("tithe")));
        if (History.Count > 52) History.RemoveAt(0);
        foreach (var farm in s.TaxFarms.Where(f => s.Week < f.ExpiresWeek))
            Review(s, farm, taxes.GetValueOrDefault(farm.Tax));
        foreach (var (tax, amount) in taxes)
        {
            var farm = s.TaxFarms.FirstOrDefault(f => f.Tax == tax && s.Week < f.ExpiresWeek);
            if (farm == null)
            {
                var contract = s.Compact.Shares.FirstOrDefault(x => x.Tax == tax);
                s.CashBook.Measure(s, "tax:" + tax, () => s.AddTreasury(amount - (contract?.Distribute(s, amount) ?? 0)));
            }
            else
            {
                Credit(s.Owners.Single(o => o.Id == farm.OwnerId), amount);
                farm.Collected += amount;
            }
        }
        Expire(s, s.Week + 1);
    }
}
