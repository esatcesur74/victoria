using Sim.Core;

namespace Sim.Politics;

// POL-63: a change of ruler at the centre. In the Ottoman, Safavid and Mughal states a grant was
// tied to the ruler who made it: at an accession (cülus) capitulations, berats and farmans had to
// be renewed (tecdid) for a fee. The governor's own grants (the port charter, active treaties and
// community trade rights) return for confirmation: each is renewed for a fee within half a year
// or lapses. In Venice (a new doge) and the Dutch Republic (a new stadtholder) grants belong to
// the state and stay; the change only moves the estates. A ruler change is separate from the
// governor's own succession (POL-49/59): neither touches the other.
// Reign years are historical; which grants lapse, fees, window and opinion shifts are game
// assumptions. In a year with two accessions (Ottoman 1618, 1622–23) the later one counts.
public sealed class Accession
{
    public sealed record Reign(int Year, string Name);

    public const int ReviewWeeks = 26;
    public const long CharterFee = 300, TreatyFee = 400, CommunityFee = 200;
    public const int LapseOpinion = 3, EstateWeeks = 52;

    public static readonly Dictionary<string, Reign[]> Reigns = new()
    {
        ["ottoman"] =
        [
            new(1595, "III. Mehmed"), new(1603, "I. Ahmed"), new(1617, "I. Mustafa"), new(1618, "II. Osman"),
            new(1622, "I. Mustafa"), new(1623, "IV. Murad"), new(1640, "İbrahim"), new(1648, "IV. Mehmed"),
            new(1687, "II. Süleyman"), new(1691, "II. Ahmed"), new(1695, "II. Mustafa"),
        ],
        ["safavid"] = [new(1588, "I. Abbas"), new(1629, "Safi"), new(1642, "II. Abbas"), new(1666, "Süleyman"), new(1694, "Sultan Hüseyin")],
        ["mughal"] = [new(1556, "Ekber"), new(1605, "Cihangir"), new(1628, "Şah Cihan"), new(1658, "Evrengzib")],
        ["venetian"] =
        [
            new(1595, "Marino Grimani"), new(1606, "Leonardo Donà"), new(1612, "Marcantonio Memmo"), new(1615, "Giovanni Bembo"),
            new(1618, "Antonio Priuli"), new(1623, "Francesco Contarini"), new(1625, "Giovanni Corner"), new(1630, "Nicolò Contarini"),
            new(1631, "Francesco Erizzo"), new(1646, "Francesco Molin"), new(1655, "Carlo Contarini"), new(1656, "Bertuccio Valier"),
            new(1658, "Giovanni Pesaro"), new(1659, "Domenico Contarini"), new(1675, "Nicolò Sagredo"), new(1676, "Luigi Contarini"),
            new(1684, "Marcantonio Giustinian"), new(1688, "Francesco Morosini"), new(1694, "Silvestro Valier"),
        ],
        ["dutch"] = [new(1585, "Maurits"), new(1625, "Frederik Hendrik"), new(1647, "II. Willem"), new(1650, "Statthaltersız dönem"), new(1672, "III. Willem")],
        ["english"] =
        [
            new(1558, "I. Elizabeth"), new(1603, "I. James"), new(1625, "I. Charles"), new(1649, "Kralsız dönem"), new(1653, "Oliver Cromwell"),
            new(1658, "Richard Cromwell"), new(1660, "II. Charles"), new(1685, "II. James"), new(1689, "III. William ve II. Mary"),
        ],
        ["castilian"] = [new(1598, "III. Felipe"), new(1621, "IV. Felipe"), new(1665, "II. Carlos")],
        ["french"] = [new(1589, "IV. Henri"), new(1610, "XIII. Louis"), new(1643, "XIV. Louis")],
        // The Taichang emperor reigned for a month in 1620; the Shunzhi emperor was the first of the Qing to rule from Beijing.
        ["chinese"] = [new(1572, "Wanli"), new(1620, "Tianqi"), new(1627, "Chongzhen"), new(1644, "Shunzhi"), new(1661, "Kangxi")],
        // Hideyori was a child in the castle; Ieyasu took the title of shogun in 1603.
        ["japanese"] = [new(1598, "Hideyori"), new(1603, "Ieyasu"), new(1605, "Hidetada"), new(1623, "Iemitsu"), new(1651, "Ietsuna"), new(1680, "Tsunayoshi")],
        // Al-Mansur died of plague in August 1603 and his sons fought over the throne. From 1618 the sultan sent no more pashas, from 1660 his
        // name was no longer read out in Timbuktu; the list goes on because letters from the north did too.
        ["moroccan"] = [new(1578, "Ahmed el-Mansur"), new(1603, "Zidan"), new(1627, "Abdülmelik"), new(1631, "el-Velid"), new(1636, "Muhammed eş-Şeyh"), new(1655, "Ahmed el-Abbas"), new(1666, "Mevlay Reşid"), new(1672, "Mevlay İsmail")],
        // The kings of Spain wore the crown of Portugal until the first of December 1640.
        ["portuguese"] =
        [
            new(1598, "II. Filipe"), new(1621, "III. Filipe"), new(1640, "IV. João"), new(1656, "VI. Afonso"), new(1683, "II. Pedro"),
        ],
    };

    public static readonly HashSet<string> Renews = ["ottoman", "safavid", "mughal"];

    public static string Title(string jurisdiction) => jurisdiction switch
    {
        "ottoman" => "Padişah", "safavid" => "Şah", "mughal" => "Babür hükümdarı", "venetian" => "Doç", "dutch" => "Stathouder", "english" => "İngiltere hükümdarı", "portuguese" => "Portekiz kralı", "castilian" => "İspanya kralı", "french" => "Fransa kralı", "chinese" => "Göğün Oğlu", "japanese" => "Şogun", "moroccan" => "Fas sultanı", _ => "Hükümdar",
    };

    // The estate that cares about who rules: a new ruler unsettles it for a year.
    public static readonly Dictionary<string, string> Court = new()
    {
        ["ottoman"] = "yeniceri", ["safavid"] = "kizilbas", ["mughal"] = "liman", ["venetian"] = "patrizi", ["dutch"] = "oranjistler", ["english"] = "aldermenler", ["portuguese"] = "camara", ["castilian"] = "veinticuatros", ["french"] = "parlement", ["chinese"] = "hadim", ["japanese"] = "daimyo", ["agra_1600"] = "mansabdar", ["malacca_1600"] = "casados", ["manila_1600"] = "vecinos", ["mexico_1600"] = "regidores", ["moroccan"] = "arma",
    };

    public sealed class Grant
    {
        public string Kind { get; set; } = "";     // charter / treaty / community
        public string Key { get; set; } = "";
        public string Label { get; set; } = "";
        public long Fee { get; set; }
        public string State { get; set; } = "pending";   // pending / renewed / lapsed
    }

    public string Ruler { get; set; } = "";
    public int LastYear { get; set; }
    public int ReviewUntil { get; set; }
    public List<Grant> Grants { get; set; } = [];
    public sealed class Mood
    {
        public string Estate { get; set; } = "";
        public int Amount { get; set; }
        public int Until { get; set; }
    }

    public List<Mood> Moods { get; set; } = [];
    public int Accessions { get; set; }

    public static Reign? Current(string jurisdiction, int year) =>
        Reigns.GetValueOrDefault(jurisdiction)?.LastOrDefault(r => r.Year <= year);

    public int Opinion(int week, string estate) => Moods.Where(m => m.Estate == estate && week < m.Until).Sum(m => m.Amount);

    public IEnumerable<Grant> Pending(SimState s) => s.Week < ReviewUntil ? Grants.Where(g => g.State == "pending") : [];

    public void Step(SimState s)
    {
        if (!s.Features.Politics || s.GameOver) return;
        var j = s.Defs.City.Jurisdiction;
        if (Ruler == "") { Ruler = Current(j, s.Year)?.Name ?? ""; LastYear = s.Year; }
        if (ReviewUntil > 0 && s.Week + 1 >= ReviewUntil) Close(s);
        if (s.Week % 52 != 0 || s.Year == LastYear) return;
        LastYear = s.Year;
        if (Reigns.GetValueOrDefault(j)?.LastOrDefault(r => r.Year == s.Year) is not { } reign) return;
        Begin(s, j, reign);
    }

    public void Begin(SimState s, string j, Reign reign)
    {
        if (ReviewUntil > 0) Close(s);
        Ruler = reign.Name;
        Accessions++;
        if (CityProfiles.Local(Court, s.Defs.City) is { } court && s.Estates.ContainsKey(court)) Moods.Add(new() { Estate = court, Amount = -2, Until = s.Week + EstateWeeks });
        if (!Renews.Contains(j))
        {
            s.Notify($"Yeni {Title(j)}: {reign.Name}. Şehrin imtiyazları devletindir, yürürlükte kalır.");
            return;
        }
        Grants.Clear();
        if (s.Week < s.Charter.UntilWeek)
            Grants.Add(new() { Kind = "charter", Key = "charter", Label = "Liman imtiyazı", Fee = CharterFee });
        foreach (var t in s.Diplomacy.Treaties.Where(t => t.State == "active" && s.Week < t.Until))
            Grants.Add(new() { Kind = "treaty", Key = $"{t.Partner}:{t.Kind}", Label = $"{t.Partner} antlaşması ({Diplomacy.Name(t.Kind)})", Fee = TreatyFee });
        foreach (var a in s.Communities.History.Where(a => a.Answer == "grant" && s.Week - a.Week < Communities.EffectWeeks))
            Grants.Add(new() { Kind = "community", Key = $"{a.Community}:{a.Kind}:{a.Week}", Label = $"{a.Community} cemaatinin {a.Kind} hakkı", Fee = CommunityFee });
        if (Grants.Count == 0) { s.Notify($"Cülus: {reign.Name} tahta çıktı. Yenilenecek imtiyaz yok."); return; }
        ReviewUntil = s.Week + ReviewWeeks;
        s.Notify($"Cülus: {reign.Name} tahta çıktı. {Grants.Count} imtiyaz {ReviewWeeks} hafta içinde yenilenmezse düşer.");
    }

    public string? Blocker(SimState s, string key)
    {
        if (s.GameOver) return "Oyun bitti.";
        if (Pending(s).FirstOrDefault(g => g.Key == key) is not { } g) return "Yenilenecek böyle bir imtiyaz yok.";
        if (s.Treasury < g.Fee) return $"Tecdid harcı için {g.Fee} akçe gerekir.";
        return null;
    }

    public void Renew(SimState s, string key)
    {
        if (Blocker(s, key) is { } why) throw new InvalidOperationException(why);
        var g = Grants.First(x => x.Key == key && x.State == "pending");
        s.AddTreasury(-g.Fee);
        g.State = "renewed";
        s.Notify($"{g.Label} yeni hükümdar adına yenilendi ({g.Fee} akçe).");
        if (!Grants.Any(x => x.State == "pending")) ReviewUntil = 0;
    }

    private void Close(SimState s)
    {
        ReviewUntil = 0;
        var merchant = Communities.RolesOf(s).Merchant;
        foreach (var g in Grants.Where(g => g.State == "pending"))
        {
            g.State = "lapsed";
            switch (g.Kind)
            {
                case "charter":
                    s.Charter.UntilWeek = s.Week;
                    break;
                case "treaty":
                    var parts = g.Key.Split(':');
                    if (s.Diplomacy.Treaties.LastOrDefault(t => t.Partner == parts[0] && t.Kind == parts[1] && t.State == "active") is { } t) t.Until = s.Week;
                    break;
                case "community":
                    var c = g.Key.Split(':');
                    if (s.Communities.History.FirstOrDefault(a => a.Community == c[0] && a.Kind == c[1] && a.Week == int.Parse(c[2]) && a.Answer == "grant") is { } a)
                    {
                        a.Answer = "lapsed";
                        s.Communities.Effects.RemoveAll(e => e.Until == a.Week + Communities.EffectWeeks && e.Amount > 0);
                    }
                    if (s.Estates.ContainsKey(merchant)) Moods.Add(new() { Estate = merchant, Amount = -LapseOpinion, Until = s.Week + EstateWeeks });
                    break;
            }
            s.Notify($"{g.Label} yenilenmedi ve düştü.");
        }
    }
}
