using Sim.Core;

namespace Sim.Politics;

// POL-29: in the first year of the term the governor may give one estate one measurable
// promise. It is judged once, at the three-year review (or earlier when it is plainly broken).
// A kept promise leaves lasting trust, a broken one a three-year grudge. Balance assumptions.
public sealed class Pledge
{
    public sealed record Kind(string Id, string Estate, string Text);

    public static readonly Kind[] All =
    [
        new("bread", "koyluler", "Üç yıl halkın temel ihtiyacı ortalama %90 karşılanacak."),
        new("trade", "tuccarlar", "Üç yıl haftalık ticaret hacmi söz anındakinden %20 yüksek olacak."),
        new("guild_rate", "loncalar", "Üç yıl lonca resmi artırılmayacak."),
        new("pay", "yeniceri", "Üç yıl ücret ve kamu borcu gecikmeyecek."),
    ];

    public const int OfferWeeks = 52, Term = 156;
    public const int KeptOpinion = 8, BrokenOpinion = -10;
    public const double KeptReputation = 3, BrokenReputation = 4, BreadTarget = .9, TradeGrowth = 1.2;

    public bool Enabled { get; set; }
    public string? Id { get; set; }
    public int Given { get; set; }
    public int Due { get; set; }
    public double Baseline { get; set; }
    public double TradeAtPledge { get; set; }
    public double FulfillmentSum { get; set; }
    public int Samples { get; set; }
    // "", "kept" or "broken"; set once.
    public string Result { get; set; } = "";
    public int Judged { get; set; }

    public static Kind Get(string id) => All.FirstOrDefault(k => k.Id == id) ?? throw new InvalidOperationException("Böyle bir söz yok.");

    public string? Blocker(SimState s, string id)
    {
        Get(id);
        if (!Enabled || !s.Features.Politics || s.GameOver) return "Söz verme bu oyunda kapalı.";
        if (Id is not null) return "Bu görevde söz zaten verildi.";
        if (s.Week >= OfferWeeks) return "Söz yalnız görevin ilk yılında verilebilir.";
        return null;
    }

    public void Give(SimState s, string id)
    {
        if (Blocker(s, id) is { } reason) throw new InvalidOperationException(reason);
        var k = Get(id);
        Id = id; Given = s.Week; Due = s.Week + Term;
        Baseline = id switch { "trade" => s.TotalTradeVolume / Math.Max(1, s.Week), "guild_rate" => s.Policies.GuildRate, _ => 0 };
        TradeAtPledge = s.TotalTradeVolume;
        s.Notify($"Vali söz verdi: {k.Text}");
    }

    public int Opinion(int week, string estate)
    {
        if (!Enabled || Id is null || Get(Id).Estate != estate) return 0;
        return Result switch { "kept" => KeptOpinion, "broken" when week < Judged + Term => BrokenOpinion, _ => 0 };
    }

    public void Step(SimState s)
    {
        if (!Enabled || Id is null || Result != "" || !s.Features.Politics) return;
        switch (Id)
        {
            case "bread":
                FulfillmentSum += s.Pops.Count == 0 ? 1 : s.Pops.Average(p => p.BasicFulfillment); Samples++;
                break;
            case "guild_rate" when s.Policies.GuildRate > Baseline + 1e-9:
            case "pay" when s.PublicArrears >= 1:
                Judge(s, false); return;
        }
        if (s.Week < Due) return;
        var kept = Id switch
        {
            "bread" => FulfillmentSum / Math.Max(1, Samples) >= BreadTarget,
            "trade" => (s.TotalTradeVolume - TradeAtPledge) / Term >= Baseline * TradeGrowth,
            _ => true
        };
        Judge(s, kept);
    }

    private void Judge(SimState s, bool kept)
    {
        Result = kept ? "kept" : "broken"; Judged = s.Week;
        var k = Get(Id!);
        s.Reputation = Math.Clamp(s.Reputation + (kept ? KeptReputation : -BrokenReputation), 0, 100);
        s.Notify(kept
            ? $"Söz tutuldu: {k.Text} Zümrenin güveni kalıcı olarak arttı, itibar +{KeptReputation}."
            : $"Söz bozuldu: {k.Text} Zümre üç yıl küskün, itibar −{BrokenReputation}.");
    }
}
