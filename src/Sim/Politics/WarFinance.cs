using Sim.Core;

namespace Sim.Politics;

// POL-67: how the city pays its own war costs (walls, guards, provisions) in each war year,
// beside the centre's levy (WarYears). Four ways, each with its own estate reaction:
// - treasury: the city pays; reputation +1.
// - forced contribution (imdad/avarız): the guilds and the poor pay; only under wartime authority.
// - loan: merchants and money-changers lend; the city repays 1.2× over a year; merchants pleased.
// - sale of exemptions: the rich buy their way out at a premium; the others pay and resent it.
// War brings a temporary authority (sefer yetkisi) that allows the forced contribution; at peace
// it ends at once, and no forced contribution can be raised or kept collecting.
// Historical frame: imdad-ı seferiye, avarız and exemptions (muafiyet) were real wartime fiscal
// tools; the amounts, the repayment and the opinion shifts are game assumptions.
public sealed class WarFinance
{
    public const long Cost = 800, Premium = 200;
    public const double LoanRate = 1.2;
    public const int LoanWeeks = 52, Offset = 30, AnswerWeeks = 8, TermWeeks = 52;

    public sealed record Roles(string Guild, string Poor, string Merchant);

    public static readonly Dictionary<string, Roles> RolesBy = new()
    {
        ["ottoman"] = new("loncalar", "koyluler", "tuccarlar"),
        ["venetian"] = new("arsenale", "popolani", "mercanti"),
        ["dutch"] = new("loncalar", "oranjistler", "tuccarlar"),
        ["english"] = new("loncalar", "ciraklar", "tuccarlar"),
        ["castilian"] = new("gremios", "collaciones", "cargadores"),
        ["french"] = new("metiers", "quartiers", "merciers"),
        ["portuguese"] = new("mesteres", "ribeira", "contratadores"),
        ["safavid"] = new("esnaf", "esnaf", "kervan"),
        ["mughal"] = new("dokumaci", "dokumaci", "tuccar"),
        ["chinese"] = new("puhang", "garnizon", "huiguan"),
        ["japanese"] = new("shokunin", "hatamoto", "senba"),
        ["agra_1600"] = new("karhane", "zemindar", "mahajan"),
        ["mexico_1600"] = new("agremiados", "parcialidades", "consulado"),
        ["manila_1600"] = new("sangley", "principales", "vecinos"),
        ["moroccan"] = new("hayyat", "songhay", "tujjar"),
        ["malacca_1600"] = new("jaus", "casados", "quelins"),
    };

    public static Roles RolesOf(SimState s) => CityProfiles.Local(RolesBy, s.Defs.City) ?? RolesBy["ottoman"];

    public sealed class Term
    {
        public string Estate { get; set; } = "";
        public int Amount { get; set; }
        public int Until { get; set; }
        public string Way { get; set; } = "";
    }

    public sealed class Loan
    {
        public double Weekly { get; set; }
        public int Until { get; set; }
    }

    public bool Authority { get; set; }
    public int PendingYear { get; set; }
    public int Deadline { get; set; }
    public HashSet<int> Done { get; set; } = [];
    public List<Term> Terms { get; set; } = [];
    public List<Loan> Loans { get; set; } = [];
    public Dictionary<string, int> Chosen { get; set; } = [];

    // The war's span: İzmir's Cretan War, or the first to the last war event of the city's profile.
    public static (int From, int To)? Span(SimState s)
    {
        if (!s.War.Enabled) return null;
        var years = s.War.Catalogue.SelectMany(e => e.Years).ToList();
        if (s.War.City == "") return (WarYears.FromYear, WarYears.ToYear);
        return years.Count == 0 ? null : (years.Min(), years.Max());
    }

    public static bool AtWar(SimState s) => Span(s) is { } w && s.Year >= w.From && s.Year <= w.To;

    public int Opinion(int week, string estate) => Terms.Where(t => t.Estate == estate && week < t.Until).Sum(t => t.Amount);

    public bool Pending(SimState s) => PendingYear != 0 && s.Week < Deadline;

    public void Step(SimState s)
    {
        if (!s.Features.Politics || s.GameOver) return;
        foreach (var l in Loans.Where(l => s.Week < l.Until)) FiscalObligations.Pay(s, "war_loan", l.Weekly);
        var war = AtWar(s);
        if (war && !Authority) { Authority = true; s.Notify("Savaş: valiye geçici sefer yetkisi verildi (imdad toplanabilir)."); }
        if (!war && Authority)
        {
            Authority = false;
            Terms.RemoveAll(t => t.Way == "imdad");   // the collection stops with the authority
            s.Notify("Barış: sefer yetkisi sona erdi; imdad toplanamaz.");
        }
        if (PendingYear != 0 && s.Week + 1 >= Deadline) Answer(s, "imdad", quiet: true);   // unanswered: raised by force, no city money moves
        if (!war || PendingYear != 0 || Done.Contains(s.Year) || s.Week % 52 < Offset) return;
        PendingYear = s.Year;
        Deadline = s.Week + AnswerWeeks;
        s.Notify($"Savaş yılı: şehrin kendi harp masrafı {Cost} akçe. Hazine, imdad, borç ya da muafiyet satışı seç.");
    }

    public (Dictionary<string, int> Opinion, long Now, int Reputation) Outcome(SimState s, string way)
    {
        var r = RolesOf(s);
        var o = new Dictionary<string, int>();
        void Add(string estate, int amount) { if (s.Estates.ContainsKey(estate)) o[estate] = o.GetValueOrDefault(estate) + amount; }
        void Each(int amount, params string[] estates) { foreach (var e in estates.Distinct()) Add(e, amount); }
        switch (way)
        {
            case "treasury": return (o, -Cost, 1);
            case "imdad": Each(-3, r.Guild, r.Poor); return (o, 0, 0);
            case "loan": Add(r.Merchant, 2); return (o, 0, 0);
            default: Add(r.Merchant, 2); Each(-4, r.Guild, r.Poor); return (o, Premium, -1);
        }
    }

    public string? Blocker(SimState s, string way)
    {
        if (s.GameOver) return "Oyun bitti.";
        if (!Pending(s)) return "Bekleyen harp masrafı yok.";
        if (way is not ("treasury" or "imdad" or "loan" or "exempt")) return "Geçersiz seçim.";
        if (way == "treasury" && s.Treasury < Cost) return $"Hazinede {Cost} akçe yok.";
        if (way == "imdad" && !Authority) return "İmdad yalnız savaşta, sefer yetkisiyle toplanır.";
        return null;
    }

    public void Answer(SimState s, string way, bool quiet = false)
    {
        if (!quiet && Blocker(s, way) is { } why) throw new InvalidOperationException(why);
        var (opinion, now, reputation) = Outcome(s, way);
        foreach (var (estate, amount) in opinion) Terms.Add(new() { Estate = estate, Amount = amount, Until = s.Week + TermWeeks, Way = way });
        if (now != 0) s.AddTreasury(now);
        if (way == "loan" && !s.WarDebt.Finance(s, PendingYear)) Loans.Add(new() { Weekly = Cost * LoanRate / LoanWeeks, Until = s.Week + LoanWeeks });
        s.Reputation = Math.Clamp(s.Reputation + reputation, 0, 100);
        Chosen[way] = Chosen.GetValueOrDefault(way) + 1;
        Done.Add(PendingYear);
        PendingYear = 0;
        s.Notify(way switch
        {
            "treasury" => $"Harp masrafı hazineden ödendi ({Cost} akçe).",
            "imdad" => "Harp masrafı imdad olarak loncalardan ve halktan toplandı.",
            "loan" => $"Harp masrafı tüccarlardan borç alındı: bir yıl haftada {Cost * LoanRate / LoanWeeks:0} akçe geri ödenecek.",
            _ => $"Muafiyetler satıldı: zenginler ödemeden kurtuldu, hazineye {Premium} akçe fazla girdi.",
        });
    }
}
