using Sim.Core;

namespace Sim.Politics;

// POL-76: a foreign merchant quarter under its consul's protection. Its privileges rest on a
// treaty with the partner: consular jurisdiction (disputes among the foreigners go to their
// consul, not the local court) and trade (the partner's line carries more). A privilege can only
// be granted while the treaty is in force and lapses by itself when the treaty ends. The governor
// may also revoke it: the partner and the foreigners resent it, the local merchants are glad.
// Historical frame: the Ottoman ahidnames gave consuls jurisdiction over their nationals in
// İzmir's Frankish quarter; the Fondaco dei Turchi in Venice; foreign nations' houses in
// Amsterdam; the European factories in Surat under imperial farmans. Effects are game assumptions.
public sealed class ForeignQuarters
{
    public const string Court = "yargi", Commerce = "ticaret";
    public const double LineBonus = 1.05;
    public const int ForeignOpinion = 2, CourtAnger = 1, MerchantAnger = 1;
    public const int RevokeStanding = 10, RevokeForeign = 5, RevokeMerchant = 3, MarkWeeks = 52;

    public sealed class Grant
    {
        public string Partner { get; set; } = "";
        public string Privilege { get; set; } = "";
        public int Since { get; set; }
    }

    public sealed class Mark
    {
        public string Estate { get; set; } = "";
        public int Amount { get; set; }
        public int Until { get; set; }
    }

    public List<Grant> Grants { get; set; } = [];
    public List<Mark> Marks { get; set; } = [];
    public List<string> Lapsed { get; set; } = [];

    public static string Modifier(string partner) => $"quarter:{partner}";
    public static string Nation(string partner) => partner switch
    {
        "venice" => "Venedik", "amsterdam" => "Hollanda", "london" => "İngiliz", "marseille" => "Fransız", _ => partner
    };
    private static string? Faith(SimState s) => new[] { "ulema", "sii_ulema", "chiesa", "predikanten" }.FirstOrDefault(s.Estates.ContainsKey);
    private static string? Foreign(SimState s) => new[] { "frenk_konsolosluklari", "fabrikalar", "avrupali" }.FirstOrDefault(s.Estates.ContainsKey);

    public int Opinion(int week, SimState s, string estate)
    {
        var v = Marks.Where(m => m.Estate == estate && week < m.Until).Sum(m => m.Amount);
        if (estate == Foreign(s)) v += Grants.Count(g => g.Privilege == Court) * ForeignOpinion;
        if (estate == Faith(s)) v -= Grants.Count(g => g.Privilege == Court) * CourtAnger;
        if (estate == Communities.RolesOf(s).Merchant) v -= Grants.Count(g => g.Privilege == Commerce) * MerchantAnger;
        return v;
    }

    public string? Blocker(SimState s, string action, string partner, string privilege = "")
    {
        if (s.GameOver || !s.Features.Politics) return "Konsolosluk himayesi kullanılamıyor.";
        if (action == "revoke") return Grants.Any(g => g.Partner == partner) ? null : "Bu ulusun imtiyazı yok.";
        if (action != "grant") return "Geçersiz seçim.";
        if (privilege is not (Court or Commerce)) return "Geçersiz imtiyaz.";
        if (s.Diplomacy.Active(partner, s.Week) == null) return "İmtiyaz için yürürlükte bir antlaşma gerekir.";
        if (Grants.Any(g => g.Partner == partner && g.Privilege == privilege)) return "Bu imtiyaz zaten verildi.";
        if (privilege == Commerce && s.Routes.All(r => r.Id != partner)) return "Bu ulusun ticaret hattı yok.";
        return null;
    }

    public void Act(SimState s, string choice)
    {
        var parts = choice.Split(':');
        var action = parts[0];
        var partner = parts.Length > 1 ? parts[1] : "";
        var privilege = parts.Length > 2 ? parts[2] : "";
        if (Blocker(s, action, partner, privilege) is { } why) throw new InvalidOperationException(why);
        if (action == "grant")
        {
            Grants.Add(new() { Partner = partner, Privilege = privilege, Since = s.Week });
            Apply(s, partner);
            s.Notify($"{Nation(partner)} konsolosluğuna {(privilege == Court ? "yargı" : "ticaret")} imtiyazı verildi.");
            return;
        }
        Remove(s, partner);
        s.Diplomacy.Adjust(partner, -RevokeStanding);
        if (Foreign(s) is { } f) Marks.Add(new() { Estate = f, Amount = -RevokeForeign, Until = s.Week + MarkWeeks });
        Marks.Add(new() { Estate = Communities.RolesOf(s).Merchant, Amount = RevokeMerchant, Until = s.Week + MarkWeeks });
        s.Notify($"{Nation(partner)} konsolosluğunun imtiyazları iptal edildi: duruş −{RevokeStanding}.");
    }

    private void Apply(SimState s, string partner)
    {
        s.Modifiers.RemoveAll(m => m.Id == Modifier(partner));
        if (Grants.Any(g => g.Partner == partner && g.Privilege == Commerce))
            s.Modifiers.Add(new() { Id = Modifier(partner), Target = $"route:{partner}", Multiplier = LineBonus, ExpiresWeek = int.MaxValue });
    }

    private void Remove(SimState s, string partner)
    {
        Grants.RemoveAll(g => g.Partner == partner);
        s.Modifiers.RemoveAll(m => m.Id == Modifier(partner));
    }

    public void Step(SimState s)
    {
        if (s.GameOver || Grants.Count == 0) return;
        foreach (var partner in Grants.Select(g => g.Partner).Distinct().ToList())
        {
            if (s.Diplomacy.Active(partner, s.Week) != null) continue;
            Remove(s, partner);
            Lapsed.Add(partner);
            s.Notify($"{Nation(partner)} antlaşması bitti; konsolosluk imtiyazları düştü.");
        }
    }
}
