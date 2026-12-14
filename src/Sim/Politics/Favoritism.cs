using Sim.Core;

namespace Sim.Politics;

// POL-13: repeated privileges to the same group within two years raise inspection risk and
// let a rival file a complaint. The player answers with a transparent review or a cover-up.
// A cover-up is charged once, at the first annual inspection that finds anything.
public sealed class Favoritism
{
    public const int Memory = 104;
    public const int ComplaintAt = 3;
    public const double RiskPerRepeat = .05;
    public const int Window = 8;
    public const long ReviewCost = 300;
    public const long CoverCost = 150;
    public const double CoverRisk = .10;
    public const long CoverRestitution = 500;

    public sealed class Grant
    {
        public string Group { get; set; } = "";
        public int Week { get; set; }
    }

    public sealed class Complaint
    {
        public string Group { get; set; } = "";
        public int Deadline { get; set; }
        public string State { get; set; } = "open";
    }

    public List<Grant> Grants { get; set; } = [];
    public List<Complaint> Complaints { get; set; } = [];

    public int Recent(string group, int week) => Grants.Count(g => g.Group == group && week - g.Week < Memory);
    public Complaint? Open(string group) => Complaints.LastOrDefault(c => c.Group == group && c.State == "open");
    public int HiddenCoverUps => Complaints.Count(c => c.State == "covered");

    public void Record(SimState s, string group, string label)
    {
        Grants.RemoveAll(g => s.Week - g.Week >= Memory);
        Grants.Add(new() { Group = group, Week = s.Week });
        var count = Recent(group, s.Week);
        if (count < 2) return;
        s.InspectionRisk = Math.Clamp(s.InspectionRisk + RiskPerRepeat * (count - 1), 0, 1);
        if (count < ComplaintAt || Open(group) != null) return;
        Complaints.Add(new() { Group = group, Deadline = s.Week + Window });
        s.Notify($"Kayırma şikâyeti: {label} iki yılda {count} kez ayrıcalık aldı. {Window} hafta içinde şeffaf inceleme ({ReviewCost} akçe, itibar −1) " +
                 $"veya örtbas ({CoverCost} akçe, teftiş riski +{CoverRisk:P0}, ortaya çıkarsa {CoverRestitution} akçe tazmin) seç.");
    }

    public void Answer(SimState s, string group, string choice)
    {
        if (s.GameOver || Open(group) is not { } c || choice is not ("transparent" or "coverup"))
            throw new InvalidOperationException("Yanıtlanacak şikâyet yok.");
        var cost = choice == "transparent" ? ReviewCost : CoverCost;
        if (s.Treasury < cost) throw new InvalidOperationException("Hazine yetersiz.");
        s.Treasury -= cost;
        if (choice == "transparent")
        {
            c.State = "reviewed";
            s.Reputation = Math.Max(0, s.Reputation - 1);
            s.InspectionRisk = Math.Max(0, s.InspectionRisk - RiskPerRepeat);
            Grants.RemoveAll(g => g.Group == group);
            s.Notify("Şeffaf inceleme yapıldı. Kayıtlar temizlendi.");
        }
        else
        {
            c.State = "covered";
            s.InspectionRisk = Math.Clamp(s.InspectionRisk + CoverRisk, 0, 1);
            s.Notify("Şikâyet örtbas edildi. Müfettiş gelirse ortaya çıkabilir.");
        }
    }

    public void Step(SimState s)
    {
        foreach (var c in Complaints.Where(c => c.State == "open" && s.Week + 1 >= c.Deadline))
        {
            c.State = "escalated";
            s.Reputation = Math.Max(0, s.Reputation - 2);
            s.InspectionRisk = Math.Clamp(s.InspectionRisk + RiskPerRepeat, 0, 1);
            s.Notify("Yanıtlanmayan kayırma şikâyeti merkeze gitti. İtibar −2.");
        }
    }

    // Called once per annual inspection finding: hidden cover-ups are exposed and charged once.
    public void Expose(SimState s)
    {
        var hidden = Complaints.Where(c => c.State == "covered").ToList();
        if (hidden.Count == 0) return;
        foreach (var c in hidden) c.State = "exposed";
        s.InspectionRestitution += CoverRestitution * hidden.Count;
        s.Notify($"Müfettiş {hidden.Count} örtbası ortaya çıkardı. Tazmin +{CoverRestitution * hidden.Count} akçe.");
    }
}
