using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public sealed partial class CityNetwork
{
    public Dictionary<string, PublicNote> Notes { get; set; } = [];
}

public sealed record Renewal(int Week, long Principal, long Interest, long Paid, long Rolled, long Unfunded);

public sealed class PublicNote
{
    public string Holder { get; init; } = "";
    public long Principal { get; set; }
    public int Due { get; set; }
    public long Arrears { get; set; }
    public List<Renewal> History { get; set; } = [];

    // Scenario gate, not a historical founding date. Local authority must also consent.
    public static void Issue(SimState s, string id, string holder, long principal, bool authorized, int opens)
    {
        var owner = s.Owners.Single(o => o.Id == holder);
        if (s.GameOver || !s.Features.Politics || !authorized || s.Year < opens ||
            string.IsNullOrWhiteSpace(id) || s.Network.Notes.ContainsKey(id) ||
            principal <= 0 || Politics.TermCredit.Investable(s,owner) < principal)
            throw new InvalidOperationException();
        var balance = checked(s.Council.Balance + principal);
        s.Network.Notes.Add(id,new() { Holder = holder, Principal = principal, Due = checked(s.Week + 52) });
        owner.Cash -= principal;
        s.Council.Balance = balance;
    }

    public void Settle(SimState s, long rollLimit, bool authorized)
    {
        if (s.GameOver || s.Week < Due || rollLimit < 0 || (Principal == 0 && Arrears == 0))
            throw new InvalidOperationException();
        var owner = s.Owners.Single(o => o.Id == Holder);
        var interest = (long)decimal.Ceiling(Principal * .06m);
        var claim = checked(Arrears + interest + Principal);
        var paid = Math.Min(claim, Math.Max(0,s.Council.Balance));
        var rolled = authorized ? Math.Min(Principal, Math.Min(rollLimit,claim - paid)) : 0;
        var due = checked(s.Week + 52);
        owner.Cash = checked(owner.Cash + paid);
        s.Council.Balance -= paid;
        Arrears = claim - paid - rolled;
        History.Add(new(s.Week,Principal,interest,paid,rolled,Arrears));
        Principal = rolled;
        Due = due;
    }
}
