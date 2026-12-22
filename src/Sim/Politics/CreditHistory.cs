using Sim.Core;

namespace Sim.Politics;

// Individual counterparties remember the city's conduct, including guarantees they paid.
public sealed class CreditHistory
{
    // Carry over the prepaid fraction in 52nds of an akçe, so a year at a fixed
    // annual rate closes exactly even when its weekly share is recurring.
    public decimal InterestCredit52 { get; set; }

    public long AccrueInterest(SimState s)
    {
        var charge = s.Debt * (decimal)(s.WeeklyInterest * 52) - InterestCredit52;
        var due = checked((long)Math.Ceiling(charge / 52m));
        InterestCredit52 = due * 52m - charge;
        return due;
    }

    public Dictionary<string, int> Trust { get; set; } = [];
    public int Standing(string owner) => Trust.GetValueOrDefault(owner, 50);
    private void Change(string owner, int delta) =>
        Trust[owner] = Math.Clamp(Standing(owner) + delta, 0, 100);

    public int DisruptionUntil { get; set; }
    public string? ExposedMerchant { get; set; }
    public double ShippingFactor(SimState s, TradeRoute route)
    {
        if (s.Week >= DisruptionUntil || ExposedMerchant == null) return 1;
        if (route.OwnerId == ExposedMerchant) return .8;
        return route.Id == "amsterdam" ? .9 : 1;
    }

    public void Restore(SimState s)
    {
        if (s.Week >= DisruptionUntil || ExposedMerchant == null || s.Credit != null || s.Treasury < 500)
            throw new InvalidOperationException("Önce senedi kapatın. Ticari güvence için 500 akçe gerekir.");
        var house = s.Owners.Single(o => o.Id == ExposedMerchant);
        house.Cash = checked(house.Cash + 500);
        s.Treasury -= 500;
        DisruptionUntil = s.Week;
        s.Notify("Ticaret güvencesi verildi. Sevkiyat kısıtları kalktı.");
    }

    public void Default(SimState s, TermCredit loan)
    {
        Change(loan.LenderId, -20);
        if (loan.GuarantorClaim > 0) Change(loan.GuarantorId, -10);
        // A merchant with no remaining exposure does not transmit the shock.
        if (loan.Influence("tuccarlar") <= 0 || !s.Features.Trade) return;
        ExposedMerchant = loan.LenderId == "merchant" ? loan.LenderId : loan.GuarantorId;
        DisruptionUntil = s.Week + 1 + 26;
        if (s.Routes.Any(r => r.Id == "amsterdam" && Trade.TradeSystem.IsOpen(s, r)))
            s.Amsterdam.Trust = Math.Max(0, s.Amsterdam.Trust - 5);
        s.Notify("Ödeme krizi 26 hafta boyunca tüccar hatlarını ve Amsterdam ticaretini daralttı.");
    }

    public void Paid(SimState s, TermCredit loan)
    {
        if (loan.Overdue) Change(loan.LenderId, 5);
        else if (s.Week + 1 >= loan.DueWeek) Change(loan.LenderId, 10);
    }

    public double AnnualRate(SimState s, string lender)
    {
        var rule = s.Defs.Rules["para_vakfi_faiz"];
        if (lender == "vakif" && s.Enforcement["para_vakfi_faiz"] == "strict") return rule.MinimumInterest;
        // A blocked portfolio worth one municipal loan absorbs the full loyalty discount.
        // The borrower's history itself survives the liquidity shock.
        var frozen = s.Bills.Frozen.Where(b => b.Holder == lender).Sum(b => (decimal)b.Face);
        var discount = Math.Max(0m, (Standing(lender) - 50) / 50m - frozen / TermCredit.Principal);
        var range = (decimal)rule.MaximumInterest - (decimal)rule.MinimumInterest;
        return (double)((decimal)rule.MaximumInterest - discount * range);
    }
}
