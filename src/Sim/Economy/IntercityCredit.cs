namespace Sim.Economy;

using Sim.Core;

public sealed record CityPosting(string City, long Cash, long Claim, decimal Exchange);

public sealed class IntercityCredit
{
    public string Lender { get; init; } = "";
    public string Borrower { get; init; } = "";
    public int Due { get; init; }
    public long Face { get; init; }
    public decimal OriginalRate { get; init; }
    public long Paid { get; set; }
    public decimal Rounding { get; set; }
    public List<CityPosting> Entries { get; set; } = [];
    public long Outstanding => Face - Paid;
    public bool InDefault(int week) => week >= Due && Outstanding > 0;

    public static void Issue(SimState s, string id, string lender, string borrower, long face, decimal rate, int due)
    {
        var source = Data.CityIdentity.Resolve(lender);
        var target = Data.CityIdentity.Resolve(borrower);
        if (source == target || source.City != lender || target.City != borrower)
            throw new InvalidOperationException("Senet iki ayrı yerel şehir gerektirir.");
        if (s.GameOver || string.IsNullOrWhiteSpace(id) || s.Network.Loans.ContainsKey(id) ||
            lender == borrower || !s.Cities.TryGetValue(lender, out var from) ||
            !s.Cities.TryGetValue(borrower, out var to) || ReferenceEquals(from, to) ||
            face <= 0 || rate <= 0 || due <= s.Week) throw new InvalidOperationException("Geçersiz senet.");
        var loan = new IntercityCredit { Lender = lender, Borrower = borrower, Due = due, Face = face, OriginalRate = rate };
        loan.Post(from, to, face, rate, true);
        s.Network.Loans.Add(id, loan);
    }

    public static void Repay(SimState s, string id, long units, decimal rate)
    {
        if (s.GameOver || !s.Network.Loans.TryGetValue(id, out var loan) || units <= 0 ||
            units > loan.Outstanding || rate <= 0) throw new InvalidOperationException("Geçersiz ödeme.");
        loan.Post(s.Cities[loan.Borrower], s.Cities[loan.Lender], units, rate, false);
        loan.Paid += units;
    }

    // Both treasuries hold akçe. Claims are in contract units. Carry sub-akçe across instalments.
    private void Post(CityEconomy from, CityEconomy to, long units, decimal rate, bool issue)
    {
        var exact = units * rate + (issue ? 0 : Rounding);
        var cash = checked((long)decimal.Round(exact, 0, MidpointRounding.AwayFromZero));
        if ((issue && cash <= 0) || cash > from.Treasury) throw new InvalidOperationException("Nakit yetersiz.");
        var exchange = units * (rate - OriginalRate);
        var balance = checked(to.Treasury + cash);
        from.Treasury -= cash;
        to.Treasury = balance;
        if (!issue) Rounding = exact - cash;
        var signed = issue ? -cash : cash;
        Entries.Add(new(Lender, signed, issue ? units : -units, exchange));
        Entries.Add(new(Borrower, -signed, issue ? -units : units, -exchange));
    }
}
