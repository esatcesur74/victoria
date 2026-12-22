using Sim.Core;

namespace Sim.Politics;

// POL-42: when the governor leaves (dismissal or the 1700 close) whatever is still open is
// handed over, once, without reward or penalty: the record judges only what was decided.
// Free play continues the same governor; anything opened then is handed over at the next end.
public static class TermEnd
{
    public const string HandedOver = "handed_over";

    public static int Close(SimState s)
    {
        var closed = s.Petitions.HandOver(s);
        if (s.Pledge.Id is not null && s.Pledge.Result == "")
        {
            s.Pledge.Result = HandedOver; s.Pledge.Judged = s.Week; closed++;
        }
        if (s.Steward.Failed != "")
        {
            s.Steward.Failed = ""; s.Steward.FailedPledge = ""; closed++;
        }
        if (s.War.Pending is { } war)
        {
            s.War.Done.Add(war.Key); s.War.Pending = null; closed++;
        }
        if (closed > 0) s.Notify($"Görev sona erdi: açık {closed} karar halefe devredildi.");
        return closed;
    }

    // POL-49: a governor's death ends his own promise, not the city's business. The pledge is
    // handed over without reward or penalty; city decisions (petitions, steward, war prompts)
    // stay open, and a war prompt never lapses while the office is empty; debts are the city's
    // and are untouched. Returns the number of items affected.
    public static int Succession(SimState s, int officeOpenUntil)
    {
        var n = 0;
        if (s.Pledge.Id is not null && s.Pledge.Result == "")
        {
            s.Pledge.Result = HandedOver; s.Pledge.Judged = s.Week; n++;
        }
        if (s.War.Pending is { } war && war.Deadline < officeOpenUntil + WarYears.Window / 2)
        {
            war.Deadline = officeOpenUntil + WarYears.Window / 2; n++;
        }
        return n;
    }
}
