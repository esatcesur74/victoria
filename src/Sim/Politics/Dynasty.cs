using Sim.Core;

namespace Sim.Politics;

// POL-71: a marriage pact with a ruling house outside the city, apart from the local family ties
// of POL-59. An unmarried son brings home a bride with a dowry; a daughter leaves with one. The
// pact needs the sovereign's leave (a reputation the centre trusts, by jurisdiction), lasts as
// long as the married child lives and stays of the governor's blood, passes to a son who
// succeeds, and ends at once when the leave is withdrawn, the child dies or an outsider takes
// the office. While it stands the partner court is friendlier and the ally sends a yearly gift.
// Historical frame: Ottoman governors needed the Porte's leave to marry into the Giray or the
// Danubian princely houses; the Venetian Senate restricted patrician marriages abroad; Safavid
// and Mughal nobles married by the ruler's leave; Dutch regents married freely. The houses on
// offer, the thresholds, the dowry and the gift are game assumptions.
public sealed class Dynasty
{
    public const long Dowry = 800, Gift = 200;
    public const int Standing = 5, BreakStanding = 10, BreakReputation = 2, LeaveMargin = 10;

    public sealed record House(string Id, string Name, string Partner);
    public sealed record Leave(int Reputation, string Ruler);

    public static readonly Dictionary<string, House[]> Houses = new()
    {
        ["ottoman"] = [new("giray", "Giray hanedanı", ""), new("eflak", "Eflak voyvodası ailesi", ""), new("venedik_soylu", "Venedikli soylu aile", "venice")],
        ["venetian"] = [new("ragusa", "Raguza soylu ailesi", ""), new("habsburg", "Habsburg kontluğu", "")],
        ["dutch"] = [new("nassau", "Nassau kolu", ""), new("londra", "Londralı tüccar hanesi", "london")],
        ["english"] = [new("iskoc", "İskoç kont ailesi", ""), new("naip", "Amsterdamlı naip hanesi", "amsterdam")],
        ["castilian"] = [new("ceneviz", "Cenevizli banker hanesi", ""), new("fidalgo", "Portekizli fidalgo ailesi", "")],
        ["portuguese"] = [new("kastilya", "Kastilyalı grande ailesi", ""), new("ceneviz", "Cenevizli banker hanesi", "")],
        ["french"] = [new("lorraine", "Lorraine dük ailesi", ""), new("floransa", "Floransalı banker hanesi", "")],
        ["safavid"] = [new("gurcu", "Gürcü prens ailesi", ""), new("babur_emir", "Babür emiri ailesi", "")],
        ["chinese"] = [new("dingguo", "Dingguo dükü ailesi", ""), new("yangzhou", "Yangzhoulu tuz tüccarı hanesi", "")],
        ["japanese"] = [new("yodoya", "Yodoya hanesi", ""), new("asano", "Hiroşima'nın Asano ailesi", "")],
        ["moroccan"] = [new("akit", "Akît kadı ailesi", ""), new("dra", "Dra'nın şerif ailesi", "")],
        ["mexico_1600"] = [new("velasco", "Velasco ailesi, genel valilerin evi", ""), new("moctezuma", "Moctezuma'nın torunları", "")],
        ["manila_1600"] = [new("dasmarinas", "Dasmariñas ailesi", ""), new("meksika", "Meksikalı bir hidalgo ailesi", "")],
        ["malacca_1600"] = [new("eredia", "Erédia ailesi", ""), new("goa_fidalgo", "Goa'lı fidalgo ailesi", "")],
        ["mughal"] = [new("racput", "Racput racası ailesi", ""), new("safevi_emir", "Safevî emiri ailesi", "")],
    };

    public static readonly Dictionary<string, Leave> Leaves = new()
    {
        ["ottoman"] = new(60, "Babıâli"),
        ["venetian"] = new(70, "Senato"),
        ["dutch"] = new(0, ""),
        ["english"] = new(0, ""),
        ["portuguese"] = new(60, "Kral"),
        ["castilian"] = new(60, "Kral"),
        ["french"] = new(60, "Kral"),
        ["safavid"] = new(60, "Şah"),
        ["mughal"] = new(55, "Padişah"),
        ["chinese"] = new(60, "İmparator"),
        ["japanese"] = new(60, "Kale"),
        ["moroccan"] = new(60, "Paşa'nın divanı"),
    };

    public sealed class Pact
    {
        public string House { get; set; } = "";
        public int Person { get; set; }
        public int Spouse { get; set; }
        public int Since { get; set; }
        public bool Over { get; set; }
        public int Ended { get; set; }
        public string Reason { get; set; } = "";
    }

    public List<Pact> Pacts { get; set; } = [];
    public int GiftYear { get; set; }

    public static string Jurisdiction(SimState s) => s.Defs.City.Jurisdiction;
    public static House[] Of(SimState s) => CityProfiles.Local(Houses, s.Defs.City) ?? Houses["ottoman"];
    public static Leave LeaveOf(SimState s) => Leaves.GetValueOrDefault(Jurisdiction(s)) ?? Leaves["ottoman"];
    public IEnumerable<Pact> Live => Pacts.Where(p => !p.Over);

    public string? Blocker(SimState s, string house, string choice)
    {
        if (s.GameOver || !s.Features.Politics) return "Hanedan evliliği kullanılamıyor.";
        if (!s.Governor.Locked || !s.Household.Active) return "Önce vali ve ailesi olmalı.";
        var h = Of(s).FirstOrDefault(x => x.Id == house);
        if (h == null) return "Böyle bir hanedan yok.";
        var pact = Live.FirstOrDefault(p => p.House == house);
        if (choice == "end") return pact == null ? "Bu hanedanla ittifak yok." : null;
        if (pact != null) return "Bu hanedanla zaten ittifak var.";
        var leave = LeaveOf(s);
        if (s.Reputation < leave.Reputation) return $"{leave.Ruler} izni için itibar en az {leave.Reputation} olmalı.";
        if (!int.TryParse(choice, out var id) || s.Household.Get(id) is not { Alive: true } p || !s.Household.Blood(p) ||
            p.Spouse != 0 || p.Age(s.Year) < Household.MarryFrom || p.Id == s.Household.Head)
            return "Evlenecek bekâr bir çocuk yok.";
        if (p.Sex == "f" && s.Household.Purse < Dowry) return $"Çeyiz için aile kesesinde {Dowry} akçe gerekir.";
        return null;
    }

    public void Act(SimState s, string house, string choice)
    {
        if (Blocker(s, house, choice) is { } why) throw new InvalidOperationException(why);
        var h = Of(s).First(x => x.Id == house);
        if (choice == "end") { End(s, Live.First(p => p.House == house), "bozuldu"); return; }
        var hh = s.Household;
        var child = hh.Get(int.Parse(choice))!;
        var spouse = hh.Add($"{h.Name} mensubu", child.Sex == "m" ? "f" : "m", child.Born + (child.Sex == "m" ? 4 : -4), 0, 0, $"dis:{house}");
        Household.Wed(child, spouse);
        hh.Purse += child.Sex == "m" ? Dowry : -Dowry;
        Pacts.Add(new() { House = house, Person = child.Id, Spouse = spouse.Id, Since = s.Week });
        if (h.Partner != "") s.Diplomacy.Adjust(h.Partner, Standing);
        s.Notify($"{child.Name}, {h.Name} ile evlendi; hanedan ittifakı kuruldu (çeyiz {(child.Sex == "m" ? "+" : "−")}{Dowry}).");
    }

    private void End(SimState s, Pact p, string reason)
    {
        p.Over = true;
        p.Ended = s.Week;
        p.Reason = reason;
        var h = Of(s).FirstOrDefault(x => x.Id == p.House);
        if (h?.Partner is { Length: > 0 } partner) s.Diplomacy.Adjust(partner, reason == "bozuldu" ? -Standing - BreakStanding : -Standing);
        if (reason == "bozuldu") s.Reputation = Math.Max(0, s.Reputation - BreakReputation);
        s.Notify($"{h?.Name ?? p.House} ile hanedan ittifakı sona erdi ({reason}).");
    }

    public void Step(SimState s)
    {
        if (s.GameOver || Pacts.Count == 0) return;
        var leave = LeaveOf(s);
        foreach (var p in Live.ToList())
        {
            var person = s.Household.Get(p.Person);
            if (person is not { Alive: true }) End(s, p, "eş öldü");
            else if (!s.Household.Blood(person)) End(s, p, "veraset kesildi");
            else if (s.Reputation < leave.Reputation - LeaveMargin) End(s, p, $"{leave.Ruler} izni geri aldı");
        }
        if (s.Week % 52 == 51 && GiftYear != s.Year && Live.Any())
        {
            GiftYear = s.Year;
            s.Household.Purse += Gift * Live.Count();
        }
    }
}
