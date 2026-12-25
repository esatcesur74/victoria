using Sim.Core;

namespace Sim.Politics;

// POL-79: when the centre's authority is cut (the year in which a sovereign changes in
// the Ottoman, Safavid and Mughal realms, or the Dutch Republic left without a stadtholder in
// 1650), the governor may take temporary authority. Under it the year's ordinary remittance is
// set aside in an escrow instead of being sent to a centre that cannot receive it; the court
// estate rallies behind him. When the centre returns the authority ends and the escrow is settled
// once: paid to the centre (that year's remittance counts as paid and is never charged again) or
// kept, in which case it becomes deferred remittance the centre will collect later, not a second
// charge. Unanswered, the escrow is paid.
// Historical frame: the regicide of 1622, the depositions of 1648 and 1687, the Mughal war of
// succession, the Dutch stadtholderless period. The one-year window, opinions and reputation
// are game assumptions.
public sealed class Vacuum
{
    public const int AnswerWeeks = 8, CourtOpinion = 2;
    public const int PayReputation = 2, KeepReputation = 6;

    public bool Authority { get; set; }
    public int Since { get; set; }
    public long Escrow { get; set; }
    public HashSet<int> HeldYears { get; set; } = [];
    public int SettleBy { get; set; }
    public int Settled { get; set; }

    // The window: a year in which a new sovereign came to power after the start.
    public static bool Cut(SimState s)
    {
        var j = s.Defs.City.Jurisdiction;
        if (j == "dutch") return s.Year == 1650;
        if (j == "english") return s.Year == 1649;
        if (j == "portuguese") return s.Year == 1640;
        if (j == "castilian") return s.Year == 1665;   // a child of four on the throne
        if (j == "french") return s.Year is 1610 or 1643;   // a boy of eight, then one of four
        if (j == "chinese") return s.Year == 1644;   // three emperors in one spring
        if (j == "moroccan") return s.Year is 1603 or 1618 or 1660;   // brothers at war, a sultan who wants no more of it, and nobody's name in the prayer
        if (j == "japanese") return s.Year == 1651;   // a shogun of ten
        return Accession.Renews.Contains(j) && Accession.Reigns.GetValueOrDefault(j)?.Any(r => r.Year == s.Year && r.Year > s.StartYear) == true;
    }

    public bool Holds(SimState s) => Authority && Cut(s);
    public bool Pending(SimState s) => SettleBy > 0 && s.Week < SettleBy;

    private static string? Court(SimState s) => CityProfiles.Clergy(s);
    public int Opinion(SimState s, string estate) => Authority && estate == Court(s) ? CourtOpinion : 0;

    // Called at the year's close instead of sending the ordinary remittance. Returns what was held.
    public long Hold(SimState s, long ordinary)
    {
        if (!Holds(s) || ordinary <= 0 || !HeldYears.Add(s.Year)) return 0;
        var held = Math.Min(ordinary, Math.Max(0, s.Treasury));
        s.AddTreasury(-held);
        Escrow += held;
        if (ordinary > held) s.DeferredRemittance = checked(s.DeferredRemittance + ordinary - held);
        s.Notify($"Geçici yetki: yılın merkez payı ({held} akçe) emanete alındı.");
        return ordinary;
    }

    public string? Blocker(SimState s, string action)
    {
        if (s.GameOver || !s.Features.Politics) return "Geçici yetki kullanılamıyor.";
        switch (action)
        {
            case "assume":
                if (Authority) return "Geçici yetki zaten alındı.";
                return Cut(s) ? null : "Merkezin otoritesi yerinde.";
            case "pay" or "keep":
                return Pending(s) ? null : "Emanet bekleyen bir hesap yok.";
            default:
                return "Geçersiz seçim.";
        }
    }

    public void Act(SimState s, string action, bool quiet = false)
    {
        if (!quiet && Blocker(s, action) is { } why) throw new InvalidOperationException(why);
        switch (action)
        {
            case "assume":
                Authority = true;
                Since = s.Week;
                s.Notify("Merkez sessiz: vali geçici yetkiyi üstlendi.");
                break;
            case "pay":
                s.Council.Credit("izmir", Escrow);
                s.Reputation = Math.Min(100, s.Reputation + PayReputation);
                s.Notify($"Emanet merkeze teslim edildi ({Escrow} akçe).");
                Close();
                break;
            case "keep":
                s.AddTreasury(Escrow);
                s.DeferredRemittance = checked(s.DeferredRemittance + Escrow);
                s.Reputation = Math.Max(0, s.Reputation - KeepReputation);
                s.Notify($"Emanet hazinede tutuldu; {Escrow} akçe merkeze borç yazıldı.");
                Close();
                break;
        }
    }

    private void Close()
    {
        Escrow = 0;
        SettleBy = 0;
        Settled++;
    }

    public void Step(SimState s)
    {
        if (s.GameOver) return;
        if (Pending(s) && s.Week + 1 >= SettleBy) { Act(s, "pay", quiet: true); return; }
        if (!Authority || Cut(s)) return;
        Authority = false;                             // the centre is back
        if (Escrow > 0) { SettleBy = s.Week + AnswerWeeks; s.Notify($"Merkez döndü: emanetteki {Escrow} akçe ne olacak?"); }
        else s.Notify("Merkez döndü; geçici yetki sona erdi.");
    }
}
