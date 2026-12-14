using Sim.Core;

namespace Sim.Politics;

// Informal support for a public work, not an elected assembly.
public sealed class CityCompact
{
    public string Concession { get; set; } = "";
    public int ConcessionUntil { get; set; }

    public bool Active(int week, string tax) => week < ConcessionUntil && Concession == tax;
    public double Tithe(SimState s) => Active(s.Week, "tithe") ? Math.Min(.05, s.Policies.TitheRate) : s.Policies.TitheRate;
    public double Customs(SimState s) => Active(s.Week, "customs") ? Math.Min(.03, s.Policies.CustomsRate) : s.Policies.CustomsRate;

    public void Pledge(SimState s, string tax)
    {
        if (s.GameOver || !s.Features.Politics || Project == "" || s.Week >= DecisionWeek ||
            s.Week < ConcessionUntil || tax is not ("tithe" or "customs") ||
            (tax == "customs" && !s.Features.Trade) || s.TaxFarms.Any(f => f.Tax == tax))
            throw new InvalidOperationException("Bu vergi için taahhüt verilemiyor.");
        Concession = tax;
        ConcessionUntil = s.Week + 52;
        s.Notify("Vergi taahhüdü bir yıl geçerli. Proje ertelense de söz tutulacak.");
    }

    private double PledgeSupport(SimState s, string id) =>
        Active(s.Week, "tithe") && id is "koyluler" or "loncalar" ? 15 :
        Active(s.Week, "customs") && id is "tuccarlar" or "frenk_konsolosluklari" ? 15 : 0;

    public string Project { get; set; } = "";
    public int DecisionWeek { get; set; }
    public int NextProposal { get; set; }
    public string Outcome { get; set; } = "";
    public string Approved { get; set; } = "";

    public static string Name(string id) => id switch
    {
        "grain" => "Zahire kapanı", "caravan" => "Kervansaray",
        _ => throw new InvalidOperationException("Geçersiz proje.")
    };

    public static int Interest(string project, string estate) => (project, estate) switch
    {
        ("grain", "koyluler" or "loncalar") or ("caravan", "tuccarlar" or "frenk_konsolosluklari") => 12,
        ("grain", "tuccarlar") or ("caravan", "koyluler") => -12,
        _ => 0
    };

    public double Support(SimState s, string project)
    {
        double total = 0, support = 0;
        foreach (var (id, estate) in s.Estates)
        {
            var weight = Math.Max(1, estate.Power > 0 ? estate.Power : s.Defs.Estates[id].InstitutionalPower);
            var position = estate.Satisfaction + Interest(project, id) + PledgeSupport(s, id);
            support += weight * Math.Clamp(position, 0, 100);
            total += weight;
        }
        return total == 0 ? 0 : support / total;
    }

    public void Propose(SimState s, string id)
    {
        if (s.GameOver || s.CityId != "izmir_1600" || !s.Features.Politics || !s.Features.Investment ||
            id is not ("grain" or "caravan") || Project != "" || Approved != "" || s.Week < NextProposal ||
            !s.Features.Storage || (id == "caravan" && !s.Features.Trade))
            throw new InvalidOperationException("Proje görüşmeye açılamıyor.");
        Project = id;
        DecisionWeek = s.Week + 4;
        s.Notify($"{Name(id)} · Dört haftalık istişare başladı.");
    }

    public void Review(SimState s)
    {
        if (Project == "" || s.Week + 1 < DecisionWeek) return;
        var score = Support(s, Project);
        if (score >= 60) Approved = Project;
        NextProposal = s.Week + 14;
        Outcome = $"{Name(Project)} · Destek {score:F1}/100 · {(Approved == "" ? "Ertelendi" : "Kabul edildi")}";
        s.Notify(Outcome);
        Project = "";
    }
}
