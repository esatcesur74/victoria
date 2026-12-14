using Sim.Core;

namespace Sim.Politics;

// One negotiated schedule for already missed remittances. New annual obligations remain separate.
public sealed class RemittancePlan
{
    public long Balance { get; set; }
    public int Remaining { get; set; }
    public int NextWeek { get; set; }
    public int EligibleWeek { get; set; }
    public long NextAmount() => Remaining <= 0 ? 0 : (long)Math.Ceiling((decimal)Balance / Remaining);

    public long Deposit(SimState s)
    {
        if (!s.Features.Politics || s.GameOver || s.MissedRemittances < 1 || s.DeferredRemittance < 500 ||
            Balance != 0 || s.Week < EligibleWeek || s.Reputation < 30 ||
            (!s.FreePlay && s.Week + 52 > (s.EndYear - s.StartYear) * 52)) return 0;
        return (long)Math.Ceiling(s.DeferredRemittance / 5m);
    }

    public void Sign(SimState s, double quote)
    {
        var deposit = Deposit(s);
        if (deposit == 0 || quote != deposit || s.Treasury < deposit)
            throw new InvalidOperationException("Peşinat veya yapılandırma koşulları değişti.");
        FiscalObligations.PayDeferred(s, deposit);
        Balance = s.DeferredRemittance;
        s.DeferredRemittance = 0;
        s.MissedRemittances = 0;
        s.Flags.Remove("remittance_unpaid");
        Remaining = 4;
        NextWeek = s.Week + 13;
        EligibleWeek = s.Week + 156;
        s.Notify($"Merkezle ödeme takvimi belirlendi. İlk taksit {NextAmount()} akçe.");
    }

    public void CloseWeek(SimState s)
    {
        if (Remaining == 0 || s.Week + 1 < NextWeek) return;
        var due = NextAmount();
        if (s.Treasury < due)
        {
            s.DeferredRemittance = checked(s.DeferredRemittance + Balance);
            s.MissedRemittances++;
            s.Flags.Add("remittance_unpaid");
            s.Reputation = Math.Max(0, s.Reputation - 5);
            s.Notify($"Taksit aksadı. {Balance} akçe yeniden yıl sonuna devredildi. İtibar −5.");
            Balance = Remaining = NextWeek = 0;
            return;
        }
        s.Treasury -= due;
        s.Council.Credit("izmir", due);
        Balance -= due;
        Remaining--;
        NextWeek = Remaining == 0 ? 0 : NextWeek + 13;
        s.Notify($"Merkeze {due} akçe taksit ödendi. Kalan {Balance} akçe.");
    }
}
