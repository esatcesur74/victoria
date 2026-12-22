using Sim.Core;

namespace Sim.Cli;

// Observable sanctions at the end of each tick. Never replay rules or consume randomness.
// Sanctions are nominal. Residual includes recoveries, caps and unclassified changes.
public sealed class ReputationTrace
{
    public const string Header = "week,year_close,opening,commands,remittance,complaints,arrears_review,other_net,closing,treasury,payroll_due,other_due,deferred,quota,estates";
    private double opening;
    private double afterCommands;

    public void Begin(SimState s) => opening = afterCommands = s.Reputation;
    public void Commands(SimState s) => afterCommands = s.Reputation;

    public void Write(TextWriter writer, SimState s)
    {
        var quarter = s.Features.Politics && s.Week % 13 == 0;
        if (!quarter && opening == afterCommands && s.Reputation == afterCommands) return;
        var missed = quarter && s.Week % 52 == 0 && s.Flags.Contains("remittance_unpaid") ? 15 : 0;
        var complaints = quarter ? s.Estates.Keys
            .Where(id => s.Estates[id].Satisfaction < s.Defs.Estates[id].RevoltThreshold)
            .Order(StringComparer.Ordinal).ToArray() : [];
        var loss = complaints.Length * 2;
        // An immediate dismissal bypasses the three-year arrears review.
        var review = quarter && s.Week % 156 == 0 && s.PublicArrears >= 1 &&
            (!s.Dismissed || s.Reputation >= 10) ? Math.Min(10, 2 + s.PublicArrears / 2000) : 0;
        var other = s.Reputation - afterCommands + missed + loss + review;
        writer.WriteLine(FormattableString.Invariant($"{s.Week},{s.StartYear + (s.Week + 51) / 52},{opening},{afterCommands - opening},{-missed},{-loss},{0 - review},{other},{s.Reputation},{s.Treasury},{s.PublicPayrollArrears:F2},{s.ObligationArrears.Values.Sum():F2},{s.DeferredRemittance},{s.LastProvisioningRatio:F4},{string.Join('|', complaints)}"));
    }
}
