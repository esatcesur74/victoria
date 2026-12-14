using Sim.Core;

namespace Sim.Politics;

// Informal support for a public work, not an elected assembly.
public sealed class CityCompact
{
    public int Opinion(string estate) => Built.Sum(id => Interest(id, estate) / 3);

    public HashSet<string> Built { get; set; } = new();
    public string Building { get; set; } = "";
    public int FinishWeek { get; set; }
    public int ApprovalUntil { get; set; }
    public static int Cost(string id) => id switch
    {
        "grain" => 1800, "caravan" => 2400,
        _ => throw new InvalidOperationException("Geçersiz proje.")
    };

    public List<WorksShare> Shares { get; set; } = [];
    public bool Reserved(int week, string tax) => Shares.Any(x => x.Tax == tax && x.Reserved(week));
    public static int Duration(string id) => id == "grain" ? 13 : 26;

    public void Build(SimState s, string id, string partner = "")
    {
        var offer = partner == "" ? null : WorksShare.Offer(s);
        if (partner != "" && offer?.Partner != partner)
            throw new InvalidOperationException("Ortaklık teklifi artık geçerli değil.");
        var contribution = offer?.Capital ?? 0;
        if (s.GameOver || Approved == "" || Approved != id || s.Week >= ApprovalUntil ||
            Built.Contains(id) || Building != "" || s.Treasury < Cost(id) - contribution)
            throw new InvalidOperationException("Geçerli onay veya yeterli ödenek yok.");
        if (offer != null)
        {
            s.Owners.Single(o => o.Id == partner).Cash -= contribution;
            Shares.Add(offer);
        }
        s.Treasury -= Cost(id) - contribution;
        Building = id;
        FinishWeek = s.Week + Duration(id);
        Approved = "";
        s.Notify($"{Name(id)} · İnşaat başladı. Hazine payı {Cost(id) - contribution} akçe.");
    }

    public string Concession { get; set; } = "";
    public int ConcessionUntil { get; set; }

    public bool Active(int week, string tax) => week < ConcessionUntil && Concession == tax;
    public double Tithe(SimState s) => Active(s.Week, "tithe") ? Math.Min(.05, s.Policies.TitheRate) : s.Policies.TitheRate;
    public double Customs(SimState s) => Active(s.Week, "customs") ? Math.Min(.03, s.Policies.CustomsRate) : s.Policies.CustomsRate;

    public bool CanPledge(SimState s, string tax) =>
        !s.GameOver && s.Features.Politics && Project != "" && s.Week < DecisionWeek &&
        s.Week >= ConcessionUntil && (tax == "tithe" || tax == "customs" && s.Features.Trade) &&
        !s.TaxFarms.Any(f => f.Tax == tax);

    public void Pledge(SimState s, string tax)
    {
        if (!CanPledge(s, tax))
            throw new InvalidOperationException("Bu vergi için taahhüt verilemiyor.");
        Concession = tax;
        ConcessionUntil = s.Week + 52;
        s.Notify("Vergi taahhüdü bir yıl geçerli. Proje ertelense de söz tutulacak.");
    }

    private static double PledgeSupport(string tax, string id) => (tax, id) switch
    {
        ("tithe", "koyluler" or "loncalar") or ("customs", "tuccarlar" or "frenk_konsolosluklari") => 15,
        _ => 0
    };

    public string Project { get; set; } = "";
    public EstateAlliance? Alliance { get; set; }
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

    public double Support(SimState s, string project, string preview = "")
    {
        var tax = s.Week < ConcessionUntil ? Concession : CanPledge(s, preview) ? preview : "";
        double total = 0, support = 0;
        foreach (var (id, estate) in s.Estates)
        {
            var weight = Math.Max(1, estate.Power > 0 ? estate.Power : s.Defs.Estates[id].InstitutionalPower);
            var position = estate.Satisfaction + Interest(project, id) + PledgeSupport(tax, id)
                + (Alliance?.Project == project ? Alliance.Position(id) : 0);
            support += weight * Math.Clamp(position, 0, 100);
            total += weight;
        }
        return total == 0 ? 0 : support / total;
    }

    public void Propose(SimState s, string id)
    {
        if (s.GameOver || s.CityId != "izmir_1600" || !s.Features.Politics || !s.Features.Investment ||
            id is not ("grain" or "caravan") || Project != "" || Approved != "" || s.Week < NextProposal ||
            Building != "" || Built.Contains(id) || !s.Features.Storage || (id == "caravan" && !s.Features.Trade))
            throw new InvalidOperationException("Proje görüşmeye açılamıyor.");
        Project = id;
        DecisionWeek = s.Week + 4;
        s.Notify($"{Name(id)} · Dört haftalık istişare başladı.");
    }

    public void Review(SimState s)
    {
        foreach (var share in Shares) share.CloseWeek(s);
        if (Building != "" && s.Week + 1 >= FinishWeek)
        {
            Built.Add(Building);
            Outcome = $"{Name(Building)} hizmete girdi.";
            Building = "";
            s.Notify(Outcome);
        }
        if (Approved != "" && s.Week + 1 >= ApprovalUntil)
        {
            Outcome = $"{Name(Approved)} · Ödenek ayrılmadığı için onay süresi doldu.";
            Approved = "";
            s.Notify(Outcome);
        }
        if (Alliance != null && Alliance.Breaks(s))
        {
            s.Notify($"{s.Defs.Estates[Alliance.Leader].Name}–{s.Defs.Estates[Alliance.Partner].Name} ittifakı dağıldı.");
            Alliance = null;
        }
        if (Project == "" || s.Week + 1 < DecisionWeek) return;
        var score = Support(s, Project);
        if (score >= 60)
        {
            Approved = Project;
            ApprovalUntil = s.Week + 14;
        }
        NextProposal = s.Week + 14;
        Outcome = $"{Name(Project)} · Destek {score:F1}/100 · {(Approved == "" ? "Ertelendi" : "Kabul edildi")}";
        s.Notify(Outcome);
        Project = "";
        Alliance = null;
    }
}
