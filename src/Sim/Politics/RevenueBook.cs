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

public sealed class RevenueBook
{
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
