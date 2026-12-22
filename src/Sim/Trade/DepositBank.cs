using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public sealed partial class CityNetwork
{
    public Dictionary<string, DepositBank> Banks { get; set; } = [];

#if LOCAL_INSTITUTIONS
    public void OpenBank(SimState s, string city)
    {
        var eligible = RegionalCredit.Offers(s, city, 1);
        Banks.Add(city, DepositBank.Open(eligible));
    }
#endif
}

// A scenario bank holds demand deposits and committed advances in the same currency.
public sealed class DepositBank
{
    public long Deposits { get; set; }
    public long Reserve { get; set; }
    public long Advances { get; set; }
    public long Waiting { get; set; }
    public int Confidence { get; set; } = 100;

    public static DepositBank Open(IEnumerable<RegionalCredit> offers)
    {
        if (!offers.Any(q => q.Source == "merchant" && q.Limit > 0))
            throw new InvalidOperationException("Mevduat yetkisi yok.");
        return new();
    }

    public void Deposit(Owner saver, long amount)
    {
        if (string.IsNullOrWhiteSpace(saver.Id) || (Deposits > 0 && saver.Id != Saver) || amount <= 0 || saver.Cash < amount) throw new InvalidOperationException();
        Deposits = checked(Deposits + amount);
        Saver = saver.Id;
        Reserve += amount;
        saver.Cash -= amount;
    }

    public string Debtor { get; set; } = "";

    public void Advance(Owner firm, long amount)
    {
        if (string.IsNullOrWhiteSpace(firm.Id) || (Advances > 0 && firm.Id != Debtor) || amount <= 0 || Waiting > 0 || amount > Reserve - decimal.Ceiling(Deposits / 5m))
            throw new InvalidOperationException();
        firm.Cash = checked(firm.Cash + amount);
        Debtor = firm.Id;
        Reserve -= amount;
        Advances += amount;
    }

    public void Recover(Owner firm, long amount)
    {
        if (firm.Id != Debtor || amount <= 0 || amount > Advances || amount > firm.Cash) throw new InvalidOperationException();
        firm.Cash -= amount;
        Reserve += amount;
        Advances -= amount;
    }

    public string Saver { get; set; } = "";

    public long Withdraw(Owner saver, bool panic)
    {
        if (saver.Id != Saver) throw new InvalidOperationException();
        long requested = panic ? Deposits : Waiting;
        long paid = Math.Min(requested, Reserve);
        saver.Cash = checked(saver.Cash + paid);
        Reserve -= paid;
        Deposits -= paid;
        Waiting = requested - paid;
        if (requested > 0) Confidence = Waiting > 0 ? 20 : 100;
        return paid;
    }
}
