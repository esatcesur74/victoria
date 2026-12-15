using Sim.Core;
using Sim.Politics;

namespace Sim.Economy;

// Liquid resources and contractual receivables only. Workshops are separate accounts.
public sealed record HouseBalance(double Cash, long Investable, double InTransit,
    double Blocked, long MunicipalClaim)
{
    public double FinancialAssets => Cash + InTransit + Blocked + MunicipalClaim;

    public static HouseBalance Read(SimState s, string id)
    {
        var house = s.Owners.Single(o => o.Id == id);
        double pending = 0, blocked = 0;
        foreach (var cargo in s.Cargoes.Where(c => c.Export))
        {
            var face = cargo.Payee == "" ? 0 : Math.Truncate(cargo.Payment);
            if (cargo.Payee == id) pending += face;
            if (cargo.OwnerId == id) pending += cargo.Payment - face;
        }
        foreach (var bill in s.Bills.Frozen)
        {
            if (bill.Holder == id) blocked += bill.Face;
            if (bill.Exporter == id) blocked += bill.Remainder;
        }
        var loan = s.Credit;
        var claim = loan?.LenderId == id ? loan.LenderClaim : loan?.GuarantorId == id ? loan.GuarantorClaim : 0;
        return new(house.Cash + house.MoneyRemainder, TermCredit.Investable(s, house), pending, blocked, claim);
    }
}
