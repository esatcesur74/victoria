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

public sealed class RevenueBook
{
    public static string Name(string tax) => tax switch
    {
        "customs" => "Gümrük", "guild" => "Lonca resmi", "tithe" => "Öşür",
        _ => throw new InvalidOperationException("Geçersiz vergi kalemi.")
    };

    public IEnumerable<RevenueBid> Bids(SimState s, string tax)
    {
        if (!s.Features.Politics || s.GameOver || tax is not ("customs" or "guild" or "tithe")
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
            var budget = specialist ? owner.Cash : owner.Cash / 2;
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
        var whole = checked((long)Math.Truncate(balance));
        owner.Cash = checked(owner.Cash + whole);
        owner.MoneyRemainder = balance - whole;
    }

    public void Collect(SimState s)
    {
        var taxes = s.TaxIncome;
        History.Add(new(taxes.GetValueOrDefault("customs"), taxes.GetValueOrDefault("guild"), taxes.GetValueOrDefault("tithe")));
        if (History.Count > 52) History.RemoveAt(0);
        foreach (var (tax, amount) in taxes)
        {
            var farm = s.TaxFarms.FirstOrDefault(f => f.Tax == tax && s.Week < f.ExpiresWeek);
            if (farm == null) s.AddTreasury(amount);
            else
            {
                Credit(s.Owners.Single(o => o.Id == farm.OwnerId), amount);
                farm.Collected += amount;
            }
        }
    }
}
