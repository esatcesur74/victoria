using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public sealed record Inheritance(string Heir, decimal Assets, long Debt, int PartnershipBasisPoints);

public sealed partial class CityNetwork
{
    // Owners remain the operating houses. Heirs receive title, not a second payment.
    public Dictionary<string,List<Inheritance[]>> Successions { get; set; } = [];

    public void Succeed(SimState s, string house, int generation, int partnership, params string[] heirs)
    {
        var prior = Successions.GetValueOrDefault(house);
        if (s.GameOver || generation != (prior?.Count ?? 0) + 1 || partnership is < 0 or > 10000 ||
            heirs.Length == 0 || heirs.Any(string.IsNullOrWhiteSpace) || heirs.Distinct().Count() != heirs.Length)
            throw new InvalidOperationException();
        var assets = (decimal)HouseBalance.Read(s,house).FinancialAssets +
            Banks.Values.Where(b => b.Saver == house).Sum(b => (decimal)b.Deposits) +
            Notes.Values.Where(n => n.Holder == house).Sum(n => (decimal)n.Principal + n.Arrears);
        var debt = Banks.Values.Where(b => b.Debtor == house).Sum(b => b.Advances);
        foreach (var bank in PrivateBanks.Values)
        {
            var book = bank.Book;
            if (bank.Founder == house) assets += (decimal)book.Reserve + book.Advances + bank.FeeDue - book.Deposits;
            if (book.Saver == house) assets += book.Deposits;
            if (book.Debtor == house) debt = checked(debt + book.Advances + bank.FeeDue);
        }
        foreach (var company in Companies.Values)
            if (company.Shares.TryGetValue(house, out var units))
                assets += units + (decimal)(company.Cash - company.Capital) * ((decimal)units / company.Capital);
        foreach (var lease in Leases.Values)
        {
            if (lease.Landlord == house) assets += lease.Arrears;
            if (lease.Tenant == house) debt = checked(debt + lease.Arrears);
        }
        foreach (var f in Forwards.Values.Where(f => f.Delivered == null))
        {
            if (f.Buyer == house) assets += f.Total;
            if (f.Seller == house) assets += f.Bond;
        }
        var shares = new List<Inheritance>();
        foreach (var heir in heirs.Order(StringComparer.Ordinal))
        {
            int n = heirs.Length - shares.Count;
            decimal part = n == 1 ? assets : decimal.Truncate(assets / n);
            shares.Add(new(heir,part,debt/n,partnership/n));
            assets -= part;
            debt -= debt/n;
            partnership -= partnership/n;
        }
        (Successions[house] = prior ?? []).Add(shares.ToArray());
    }
}
