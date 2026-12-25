using Sim.Core;

namespace Sim.Politics;

// POL-74: schools paid from the city's religious or charitable endowment (the vakıf owner, or its
// local equivalent). The governor sponsors a school; the endowment pays the founding and a yearly
// upkeep out of its own purse, so the endowment's property income is counted once, where it was
// earned, and never again as city revenue. Each school opens places for pupils; access is the
// places over the school-age population (a tenth of the people). The faith estate and the poor
// approve while the schools run. When the endowment cannot pay a year's upkeep the school closes;
// the treasury never steps in. A year's upkeep is charged once, also after a reload.
// Historical frame: mektebs and medreses on Ottoman vakıf income, the Venetian scuole, Dutch
// city Latin schools from church property, Safavid and Mughal madrasas on vaqf and madad-i ma'ash
// grants. Costs, places and opinions are game assumptions.
public sealed class Endowments
{
    public const long FoundCost = 1000, Upkeep = 400, Sponsor = 100;
    public const int Places = 20, MaxSchools = 3, FaithOpinion = 2, PoorOpinion = 1, UpkeepWeek = 40;
    public const double SchoolAge = .1;

    public static readonly Dictionary<string, string> Kinds = new()
    {
        ["ottoman"] = "vakıf mektebi",
        ["venetian"] = "scuola",
        ["dutch"] = "Latin okulu",
        ["english"] = "hibe okulu",
        ["castilian"] = "Cizvit koleji",
        ["portuguese"] = "Cizvit koleji",
        ["french"] = "üniversite koleji",
        ["safavid"] = "vakf medresesi",
        ["chinese"] = "hayır okulu (yixue)",
        ["japanese"] = "tapınak okulu (terakoya)",
        ["moroccan"] = "Kur'an mektebi",
        ["mughal"] = "mektep (madad-i maaş)",
    };

    public int Schools { get; set; }
    public long Spent { get; set; }
    public int Graduates { get; set; }
    public HashSet<int> Paid { get; set; } = [];

    public static string Kind(SimState s) => Kinds.GetValueOrDefault(s.Defs.City.Jurisdiction) ?? Kinds["ottoman"];
    public static Owner? Endowment(SimState s) => s.Owners.FirstOrDefault(o => o.Type == "vakif");
    public double Access(SimState s) => s.Population <= 0 ? 0 : Math.Min(1, Schools * Places / (s.Population * SchoolAge));

    private static string? Faith(SimState s) => CityProfiles.Clergy(s);

    public int Opinion(SimState s, string estate)
    {
        if (Schools == 0) return 0;
        if (estate == Faith(s)) return FaithOpinion * Schools;
        return estate == WarFinance.RolesOf(s).Poor ? PoorOpinion * Schools : 0;
    }

    public string? Blocker(SimState s, string action)
    {
        if (s.GameOver || !s.Features.Politics) return "Vakıf okulu kullanılamıyor.";
        if (Endowment(s) is not { } v) return "Bu şehirde vakıf yok.";
        switch (action)
        {
            case "found":
                if (Schools >= MaxSchools) return $"En çok {MaxSchools} okul.";
                if (v.Cash < FoundCost + Upkeep) return $"Vakfın kasasında {FoundCost + Upkeep} akçe olmalı.";
                return s.Treasury < Sponsor ? $"Hamilik için {Sponsor} akçe gerekir." : null;
            case "close":
                return Schools == 0 ? "Açık okul yok." : null;
            default:
                return "Geçersiz seçim.";
        }
    }

    public void Act(SimState s, string action)
    {
        if (Blocker(s, action) is { } why) throw new InvalidOperationException(why);
        var v = Endowment(s)!;
        if (action == "close") { Schools--; s.Notify($"Bir {Kind(s)} kapatıldı."); return; }
        v.Cash -= FoundCost;
        Spent += FoundCost;
        s.AddTreasury(-Sponsor);
        Schools++;
        s.Notify($"{v.Name} gelirinden yeni bir {Kind(s)} açıldı ({Places} öğrenci).");
    }

    public void Step(SimState s)
    {
        if (s.GameOver || Schools == 0 || s.Week % 52 != UpkeepWeek || !Paid.Add(s.Year)) return;
        if (Endowment(s) is not { } v) { Schools = 0; return; }
        var open = 0;
        for (var i = 0; i < Schools; i++)
        {
            if (v.Cash < Upkeep) break;
            v.Cash -= Upkeep;
            Spent += Upkeep;
            open++;
        }
        if (open < Schools) s.Notify($"{v.Name} {Schools - open} okulun yıllık giderini karşılayamadı; okul kapandı.");
        Schools = open;
        Graduates += open * Places / 4;   // a quarter of the places finish each year
    }
}
