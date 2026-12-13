using Sim.Core;

namespace Sim.Politics;

// Individual counterparties remember the city's conduct, including guarantees they paid.
public sealed class CreditHistory
{
    public Dictionary<string, int> Trust { get; set; } = [];
    public int Standing(string owner) => Trust.GetValueOrDefault(owner, 50);
    private void Change(string owner, int delta) =>
        Trust[owner] = Math.Clamp(Standing(owner) + delta, 0, 100);

    public void Default(TermCredit loan)
    {
        Change(loan.LenderId, -20);
        if (loan.GuarantorClaim > 0) Change(loan.GuarantorId, -10);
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
        var discount = Math.Max(0, Standing(lender) - 50) / 50.0;
        return rule.MaximumInterest - discount * (rule.MaximumInterest - rule.MinimumInterest);
    }
}
