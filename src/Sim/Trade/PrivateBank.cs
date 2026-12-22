using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public sealed record PrivateBank(string City, string Founder, int Rate, DepositBank Book)
{
    public decimal Score => Rate - (100 - Book.Confidence)
        - (Book.Deposits == 0 ? 0 : 20m * Math.Max(0, Book.Deposits - Book.Reserve) / Book.Deposits);
}

public sealed partial class CityNetwork
{
    public Dictionary<string, PrivateBank> PrivateBanks { get; set; } = [];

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

    public string PlaceDeposit(SimState s, string city, string saver, long amount)
    {
        var owner = s.Owners.Single(x => x.Id == saver);
        if (s.GameOver || !s.Features.Trade || amount <= 0 || amount > Politics.TermCredit.Investable(s, owner))
            throw new InvalidOperationException();
        var bank = PrivateBanks.Values.Where(b => b.City == city && b.Founder != saver
            && b.Book.Waiting == 0 && (b.Book.Deposits == 0 || b.Book.Saver == saver)
            && b.Book.Reserve <= long.MaxValue - amount && b.Book.Deposits <= long.MaxValue - amount)
            .OrderByDescending(b => b.Score).ThenBy(b => b.Founder, StringComparer.Ordinal).First();
        bank.Book.Deposit(owner, amount);
        return bank.Founder;
    }
}
