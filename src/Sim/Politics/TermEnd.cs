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
}
