using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public sealed record PrivateBank(string City, string Founder, int Rate, DepositBank Book)
{
    public bool UsesLocalCharter { get; set; }
    public int? LoanDue { get; set; }
    public long FeeDue { get; set; }
    public int LastCollectionWeek { get; set; } = -1;

    internal void CollectLoan(SimState s)
    {
        if (LoanDue is not int due || s.Week < due || LastCollectionWeek >= s.Week) return;
        var debtor = s.Owners.Single(o => o.Id == Book.Debtor);
        long available = Politics.TermCredit.Investable(s, debtor);
        long principal = Math.Min(Book.Advances, available);
        long fee = Math.Min(FeeDue, available - principal);
        _ = checked(Book.Reserve + principal + fee);
        if (principal > 0) Book.Recover(debtor, principal);
        debtor.Cash -= fee;
        Book.Reserve += fee;
        FeeDue -= fee;
        LastCollectionWeek = s.Week;
        if (Book.Advances == 0 && FeeDue == 0) LoanDue = null;
        if (Book.Waiting > 0 && Book.Reserve > 0)
            Book.Withdraw(s.Owners.Single(o => o.Id == Book.Saver), false);
    }

    public int LastPaymentWeek { get; set; } = -1;
    public int Fraction { get; set; }

    // Payment history belongs to the institution, even after a change of saver.
    public List<decimal> YieldHistory { get; set; } = [];

    internal void PayYield(SimState s)
    {
        if (LastPaymentWeek >= s.Week) return;
        LastPaymentWeek = s.Week;
        if (Book.Deposits == 0 || Book.Waiting > 0) return;

        // Rate is an annual percentage. Unfunded bonuses never become new deposits.
        var scaled = (decimal)Book.Deposits * Rate + Fraction;
        var equity = (decimal)Book.Reserve + Book.Advances - Book.Deposits;
        var liquid = Book.Reserve - decimal.Ceiling(Book.Deposits / 5m);
        long paid = (long)Math.Max(0, Math.Min(decimal.Floor(scaled / 5200), Math.Min(equity, liquid)));
        Fraction = (int)(scaled % 5200);
        var promised = decimal.Floor(scaled / 5200);
        if (promised > 0)
        {
            YieldHistory.Add(paid / promised);
            if (YieldHistory.Count > 13) YieldHistory.RemoveAt(0);
        }
        if (paid == 0) return;
        var saver = s.Owners.Single(o => o.Id == Book.Saver);
        saver.Cash = checked(saver.Cash + paid);
        Book.Reserve -= paid;
    }

    public decimal Score => Rate * (YieldHistory.Count == 0 ? 1m : YieldHistory.Average())
        - (100 - Book.Confidence)
        - (Book.Deposits == 0 ? 0 : 20m * Math.Max(0, Book.Deposits - Book.Reserve) / Book.Deposits);
}

public sealed partial class CityNetwork
{
    public Dictionary<string, PrivateBank> PrivateBanks { get; set; } = [];

#if LOCAL_INSTITUTIONS
    public void Charter(SimState s, string city, string founder, int rate, long capital)
    {
        Charter(s, city, founder, rate, capital, RegionalCredit.Offers(s, city, 1));
        PrivateBanks[founder].UsesLocalCharter = true;
    }
#endif

    // Explicit offers are for scenarios without the local institution model.
    public void Charter(SimState s, string city, string founder, int rate, long capital,
        IEnumerable<RegionalCredit> localOffers)
    {
        var owner = s.Owners.Single(x => x.Id == founder);
        if (s.GameOver || !s.Features.Trade || !s.Cities.ContainsKey(city) || PrivateBanks.ContainsKey(founder)
            || rate is < 0 or > 12 || capital < 100 || capital > Politics.TermCredit.Investable(s, owner))
            throw new InvalidOperationException();
        var book = DepositBank.Open(localOffers);
        book.Reserve = capital;
        PrivateBanks.Add(founder, new(city, founder, rate, book));
        owner.Cash -= capital;
    }

    // One commercial bill per bank, using the regional 26-week merchant schedule.
    public void FinanceTrade(SimState s, string founder, string borrower, long principal)
    {
        if (s.GameOver || !s.Features.Trade || principal <= 0 || founder == borrower ||
            !PrivateBanks.TryGetValue(founder, out var bank) || bank.LoanDue != null ||
            bank.Book.Advances != 0 || bank.Book.Waiting != 0 || bank.Book.Saver == borrower)
            throw new InvalidOperationException();
        RegionalCredit quote;
        if (bank.UsesLocalCharter)
        {
#if LOCAL_INSTITUTIONS
            quote = RegionalCredit.Offers(s, bank.City, principal).Single(q => q.Source == "merchant");
#else
            throw new InvalidOperationException("Yerel finans yetkisi doğrulanamadı.");
#endif
        }
        else quote = RegionalCredit.Compare(principal, false, true, false).Single();
        if (principal > quote.Limit) throw new InvalidOperationException();
        int due = checked(s.Week + 26);
        bank.Book.Advance(s.Owners.Single(o => o.Id == borrower), principal);
        bank.LoanDue = due;
        bank.FeeDue = quote.Fee;
    }

    public string PlaceDeposit(SimState s, string city, string saver, long amount)
    {
        var owner = s.Owners.Single(x => x.Id == saver);
        if (s.GameOver || !s.Features.Trade || amount <= 0 || amount > Politics.TermCredit.Investable(s, owner))
            throw new InvalidOperationException();
        var bank = PrivateBanks.Values.Where(b => b.City == city && b.Founder != saver
            && (b.LoanDue == null || (b.LoanDue > s.Week && b.Book.Debtor != saver))
            && b.Book.Waiting == 0 && (b.Book.Deposits == 0 || b.Book.Saver == saver)
            && b.Book.Reserve <= long.MaxValue - amount && b.Book.Deposits <= long.MaxValue - amount)
            .OrderByDescending(b => b.Score).ThenBy(b => b.Founder, StringComparer.Ordinal).First();
        if (bank.Book.Deposits == 0) bank.Fraction = 0;
        bank.Book.Deposit(owner, amount);
        return bank.Founder;
    }
}
