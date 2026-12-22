using Sim.Core;
using Sim.Politics;
using Sim.Trade;

namespace Sim.Integration;

// INT-36: a public tender (the city buys a supply order) cleared by the cartel market (ECO-51).
// The city's ledger pays every unit once; each house's ledger receives exactly what the city
// paid it. The governor may favour a house his family or a loyal official is tied to: it fills
// the order first at its own ask, and the premium over the cheapest rival is recorded as a
// conflict of interest (POL-70). A house that withdraws after the award returns its receipts;
// an inspection claws back the premium once. After every step the two ledgers agree.
// The clawback and the reputation loss are game assumptions.
public sealed class PublicTender
{
    public const int InspectReputation = 2;

    public sealed class Award
    {
        public string Id { get; set; } = "";
        public int Week { get; set; }
        public string Favoured { get; set; } = "";
        public long Premium { get; set; }
        public long Paid { get; set; }                       // city ledger, net
        public Dictionary<string, long> Receipts { get; set; } = [];   // house ledgers, net
        public Dictionary<string, int> Units { get; set; } = [];
        public long Owed { get; set; }                       // what a house could not hand back
        public bool Inspected { get; set; }
        public bool Reconciled => Paid == Receipts.Values.Sum() + Owed;
    }

    public List<Award> Awards { get; set; } = [];

    public static string EstateOf(SimState s) => Communities.RolesOf(s).Merchant;

    public static bool Connected(SimState s) =>
        Interests.Tied(s, EstateOf(s)) || s.Offices.Holders.Any(h => h.Kind == Offices.Loyal && h.Estate == EstateOf(s));

    public Award Tender(SimState s, string id, int demand, long cartelAsk, string favour, params Seller[] offers)
    {
        if (s.GameOver || string.IsNullOrWhiteSpace(id) || Awards.Any(a => a.Id == id) ||
            offers.Any(o => s.Owners.All(x => x.Id != o.House)))
            throw new InvalidOperationException("İhale açılamıyor.");
        Seller? favoured = null;
        if (favour != "")
        {
            favoured = offers.FirstOrDefault(o => o.House == favour) ?? throw new InvalidOperationException("Kayrılan hane teklif vermedi.");
            if (!Connected(s)) throw new InvalidOperationException("Valinin bu haneyle bağı yok.");
        }
        var sales = new List<Sale>();
        long premium = 0;
        var rest = demand;
        if (favoured != null)
        {
            var price = favoured.Member ? cartelAsk : favoured.Ask;
            var units = Math.Min(demand, favoured.Capacity);
            var rivals = offers.Where(o => o != favoured && o.Capacity > 0).Select(o => o.Member ? cartelAsk : o.Ask).ToList();
            var fair = rivals.Count == 0 ? price : Math.Min(price, rivals.Min());
            premium = (price - fair) * units;
            sales.Add(new(favoured.House, units, price, (price - favoured.Cost) * units, 0));
            rest -= units;
        }
        var others = offers.Where(o => o != favoured).ToArray();
        if (rest > 0 && others.Length > 0) sales.AddRange(CartelMarket.Clear(rest, cartelAsk, others));
        var cost = sales.Sum(x => checked(x.Price * x.Units));
        if (s.Treasury < cost) throw new InvalidOperationException($"Hazinede {cost} akçe yok.");
        var award = new Award { Id = id, Week = s.Week, Favoured = favour, Premium = premium };
        s.AddTreasury(-cost);
        award.Paid = cost;
        foreach (var x in sales.Where(x => x.Units > 0))
        {
            s.Owners.Single(o => o.Id == x.House).Cash += x.Price * x.Units;
            award.Receipts[x.House] = award.Receipts.GetValueOrDefault(x.House) + x.Price * x.Units;
            award.Units[x.House] = award.Units.GetValueOrDefault(x.House) + x.Units;
        }
        Awards.Add(award);
        if (favoured != null) s.Interests.Note(s, "ihale", EstateOf(s));
        return award;
    }

    // A house backs out after the award: what it received goes back to the city.
    public void Withdraw(SimState s, string id, string house)
    {
        var a = Awards.FirstOrDefault(x => x.Id == id) ?? throw new InvalidOperationException("Böyle bir ihale yok.");
        if (!a.Receipts.TryGetValue(house, out var got) || got == 0) throw new InvalidOperationException("Hane bu ihalede yok.");
        Return(s, a, house, got);
        a.Units[house] = 0;
        if (a.Favoured == house) a.Premium = 0;
    }

    // Annual inspection: the favour premium is clawed back once.
    public void Inspect(SimState s)
    {
        foreach (var a in Awards.Where(a => !a.Inspected && a.Premium > 0))
        {
            Return(s, a, a.Favoured, a.Premium);
            a.Inspected = true;
            s.Reputation = Math.Max(0, s.Reputation - InspectReputation);
            s.Notify($"Müfettiş {a.Id} ihalesinde kayırma buldu: {a.Premium} akçe geri alındı, itibar −{InspectReputation}.");
        }
    }

    private static void Return(SimState s, Award a, string house, long amount)
    {
        var owner = s.Owners.Single(o => o.Id == house);
        var back = Math.Min(amount, Math.Max(0, owner.Cash));
        owner.Cash -= back;
        s.AddTreasury(back);
        a.Paid -= amount;
        a.Receipts[house] -= amount;
        a.Owed += amount - back;
        a.Paid += amount - back;   // the unpaid part stays out of the city's purse, owed by the house
    }
}
