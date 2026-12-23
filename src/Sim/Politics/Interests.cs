using Sim.Core;

namespace Sim.Politics;

// POL-70 (second part): declaration of wealth, recusal and review.
// - Declaration (mal bildirimi): once a year the governor declares the family purse. A full
//   declaration that includes hidden bribes (POL-60) is a confession: the money is returned from
//   the purse and those deals can no longer be charged, without a strike. A short declaration
//   hides them; if the inspector later finds anything, the concealment costs reputation on top.
//   Unanswered, the clerk files the purse as recorded: a short declaration.
// - Conflict of interest: deciding in favour of an estate the family married into (a bribe
//   accepted, an autonomy concession, a loyal appointment from that family) leaves a mark.
//   Recusal (çekilme) hands the decision to the kadı, who gives the neutral answer, and leaves
//   no mark.
// - Review (inceleme): an annual inspection that finds anything charges every open mark and any
//   concealment once.
// The family purse and the city treasury never mix: nothing here moves money between them.
// Historical frame: inspectors (müfettiş) and kadıs did look into governors' estates and
// favouritism; the yearly declaration and all numbers are game assumptions.
public sealed class Interests
{
    public const int DeclareWeek = 26, AnswerWeeks = 8;
    public const int HonestReputation = 1, ConcealReputation = 3, ConflictReputation = 1;

    public sealed class Conflict
    {
        public string Kind { get; set; } = "";
        public string Estate { get; set; } = "";
        public int Week { get; set; }
        public string State { get; set; } = "open";   // open / charged
    }

    public int PendingYear { get; set; }
    public int Deadline { get; set; }
    public HashSet<int> Declared { get; set; } = [];
    public long LastDeclared { get; set; }
    public long Concealed { get; set; }               // hidden bribe money left out of the last declaration
    public List<Conflict> Conflicts { get; set; } = [];
    public int Recusals { get; set; }

    public static bool Tied(SimState s, string estate) => Plot.Tied(s, estate);

    public bool Pending(SimState s) => PendingYear != 0 && s.Week < Deadline;

    // Called by the deciding systems when the governor rules for a tied estate.
    public void Note(SimState s, string kind, string estate)
    {
        if (!Tied(s, estate)) return;
        Conflicts.Add(new() { Kind = kind, Estate = estate, Week = s.Week });
        s.Notify($"Çıkar çatışması: {Bribery.Name(s, estate)} valinin evlilikle bağlı olduğu aile. Müfettiş bunu sorabilir.");
    }

    public void Step(SimState s)
    {
        if (!s.Governor.Locked || s.GameOver) return;
        if (PendingYear != 0 && s.Week + 1 >= Deadline) Answer(s, "short", quiet: true);
        if (PendingYear != 0 || s.Week % 52 != DeclareWeek || Declared.Contains(s.Year)) return;
        PendingYear = s.Year;
        Deadline = s.Week + AnswerWeeks;
        // A governor with nothing to hide who has declared before lets the clerk write the paper again.
        if (s.Works.Enabled && Declared.Count > 0 && Illicit(s) == 0) Answer(s, "full", quiet: true);
    }

    public long Illicit(SimState s) => s.Bribes.Deals.Where(d => d.State == "hidden").Sum(d => d.Amount);

    public string? Blocker(SimState s, string choice)
    {
        if (s.GameOver) return "Oyun bitti.";
        if (!Pending(s)) return "Bekleyen mal bildirimi yok.";
        return choice is "full" or "short" ? null : "Geçersiz seçim.";
    }

    public void Answer(SimState s, string choice, bool quiet = false)
    {
        if (!quiet && Blocker(s, choice) is { } why) throw new InvalidOperationException(why);
        Declared.Add(PendingYear);
        PendingYear = 0;
        var illicit = Illicit(s);
        switch (choice)
        {
            case "full":
                foreach (var d in s.Bribes.Deals.Where(d => d.State == "hidden")) d.State = "confessed";
                var back = Math.Min(illicit, Math.Max(0, s.Household.Purse));
                s.Household.Purse -= back;
                Concealed = 0;
                LastDeclared = s.Household.Purse;
                if (illicit == 0) s.Reputation = Math.Min(100, s.Reputation + HonestReputation);
                s.Notify(illicit == 0
                    ? $"Mal bildirimi: aile kesesi {LastDeclared} akçe, temiz. İtibar +{HonestReputation}."
                    : $"Mal bildirimi ve itiraf: {back} akçe rüşvet aile kesesinden geri verildi; bu kayıtlar artık cezalandırılmaz.");
                break;
            default:
                Concealed = illicit;
                LastDeclared = s.Household.Purse - illicit;
                s.Notify($"Mal bildirimi: aile kesesi {LastDeclared} akçe bildirildi.");
                break;
        }
    }

    // Called once per annual inspection that finds anything (before bribes are exposed).
    public void Review(SimState s)
    {
        var open = Conflicts.Where(c => c.State == "open").ToList();
        foreach (var c in open) c.State = "charged";
        var loss = open.Count * ConflictReputation + (Concealed > 0 && s.Bribes.Hidden > 0 ? ConcealReputation : 0);
        if (loss == 0) return;
        s.Reputation = Math.Max(0, s.Reputation - loss);
        s.Notify($"İnceleme: {open.Count} çıkar çatışması" + (Concealed > 0 && s.Bribes.Hidden > 0 ? " ve eksik mal bildirimi" : "") + $" bulundu. İtibar −{loss}.");
        Concealed = 0;
    }

    // Recusal: the kadı answers a pending decision about a tied estate with the neutral choice.
    public string? RecuseBlocker(SimState s, string kind)
    {
        if (s.GameOver) return "Oyun bitti.";
        var estate = kind switch
        {
            "bribe" => s.Bribes.Pending?.Estate,
            "autonomy" => s.Autonomy.Pending(s.Week) ? s.Autonomy.Open!.Estate : null,
            _ => null,
        };
        if (estate == null) return "Çekilinecek bekleyen bir karar yok.";
        return Tied(s, estate) ? null : "Bu kararda çıkar çatışması yok.";
    }

    public void Recuse(SimState s, string kind)
    {
        if (RecuseBlocker(s, kind) is { } why) throw new InvalidOperationException(why);
        Recusals++;
        s.Notify("Vali karardan çekildi; kadı karar verdi.");
        if (kind == "bribe") s.Bribes.Answer(s, "refuse");
        else s.Autonomy.Answer(s, "bargain", quiet: true, recused: true);
    }
}
