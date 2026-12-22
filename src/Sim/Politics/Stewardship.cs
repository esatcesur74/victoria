using Sim.Core;

namespace Sim.Politics;

public sealed class Stewardship
{
    public const int Duration = 52;
    public const int Target = 39;
    public const long Cost = 600;
    public string Patron { get; set; } = "";
    public int EndWeek { get; set; }
    public int SuccessfulWeeks { get; set; }
    public string LastResult { get; set; } = "";
    // POL-11: the measurable promise chosen at appointment and its effect on the next term.
    public string Pledge { get; set; } = "";
    public string RenewalPatron { get; set; } = "";
    public int RenewalUntil { get; set; }
    public Dictionary<string, int> BarredUntil { get; set; } = [];
    public const long RenewalCost = 300;
    public const int RenewalWindow = 26;
    public const int BarWeeks = 52;

    // POL-32: when a term fails the governor keeps or replaces the representative. Keeping wins
    // local trust but costs more standing at the centre; replacing is the old, cheaper path.
    // Older saves leave this off and judge failure at once, as before.
    public bool Decisions { get; set; }
    public string Failed { get; set; } = "";
    public string FailedPledge { get; set; } = "";
    public int DecisionUntil { get; set; }
    public int Term { get; set; }
    public int LastJudgedTerm { get; set; }
    public string LoyaltyEstate { get; set; } = "";
    public int LoyaltyAmount { get; set; }
    public int LoyaltyUntil { get; set; }
    // POL-38: a kept representative gets one second chance. If that term fails too, the old
    // immediate judgement applies; otherwise a weak patron could be kept year after year.
    public int KeptTerm { get; set; }
    public const int DecisionWeeks = 8, KeepExtra = 3, LoyaltyWeeks = 52, Loyalty = 4;

    public int Trust(int week, string estate) => estate == LoyaltyEstate && week < LoyaltyUntil ? LoyaltyAmount : 0;

    public static int Reward(string pledge) => pledge == "ambitious" ? 6 : 3;
    public static string Describe(string patron, string pledge) => (patron, pledge) switch
    {
        ("tuccarlar", "ambitious") => "39 hafta en az 100 birim deniz ticareti",
        ("tuccarlar", _) => "39 hafta en az 75 birim deniz ticareti",
        (_, "ambitious") => "39 hafta iki mahallede ekmeğin tamamı",
        _ => "39 hafta iki mahallede ekmeğin en az %90'ı"
    };

    private bool Renewal(SimState s, string patron) => patron == RenewalPatron && s.Week < RenewalUntil;
    public long Price(SimState s, string patron) => s.Governor.Price(Renewal(s, patron) ? RenewalCost : Cost);

    public string? Blocker(SimState s, string patron)
    {
        if (!s.Features.Politics || s.CityId != "izmir_1600" || patron is not ("tuccarlar" or "loncalar"))
            return "Atama yapılamıyor.";
        if (patron == "tuccarlar" && !s.Features.Trade) return "Ticaret devre dışı.";
        if (Patron != "") return "Mevcut görev süresi dolmadı.";
        if (Failed != "") return "Önce başarısız temsilci hakkında karar ver.";
        if (s.Week < BarredUntil.GetValueOrDefault(patron)) return $"Tutulmayan vaat yüzünden {BarredUntil[patron] - s.Week} hafta atanamaz.";
        if (!Renewal(s, patron) && s.Estates[patron].Satisfaction < 40) return "Zümre memnuniyeti en az 40 olmalı.";
        if (s.Treasury < Price(s, patron)) return "Hazine yetersiz.";
        return null;
    }

    public void Appoint(SimState s, string patron, string pledge = "")
    {
        if (pledge is not ("" or "standard" or "ambitious")) throw new InvalidOperationException("Geçersiz vaat.");
        if (Blocker(s, patron) is string reason) throw new InvalidOperationException(reason);
        var cost = Price(s, patron);
        Patron = patron;
        Pledge = pledge == "standard" ? "" : pledge;
        EndWeek = s.Week + Duration;
        SuccessfulWeeks = 0;
        RenewalPatron = "";
        Term++;
        s.Treasury -= cost;
        s.Notify($"{s.Defs.Estates[patron].Name} temsilcisi bir yıllığına atandı ({cost} akçe). Vaat: {Describe(patron, Pledge)}.");
        s.Favors.Record(s, $"İzmir:{patron}", $"İzmir {s.Defs.Estates[patron].Name}");
    }

    public int Opinion(string id) => Patron == "" ? 0 : id == Patron ? 5 :
        id is "tuccarlar" or "loncalar" ? -5 : 0;

    private static bool Enough(BreadReport report, double share = .9) =>
        report.Requested > 0 && report.Delivered >= share * report.Requested;

    public void Review(SimState s)
    {
        if (Failed != "" && s.Week + 1 >= DecisionUntil) Replace(s);
        if (Patron == "") return;
        var ambitious = Pledge == "ambitious";
        var met = Patron == "tuccarlar"
            ? s.Routes.Sum(r => r.SettledVolumes.Values.Sum(Math.Abs)) >= (ambitious ? 100 : 75)
            : Enough(s.PortBread, ambitious ? 1 : .9) && Enough(s.InlandBread, ambitious ? 1 : .9);
        if (met) SuccessfulWeeks++;
        if (s.Week + 1 < EndWeek) return;
        var before = s.Reputation;
        var reward = Reward(Pledge);
        // A term is judged once; a kept representative's new term starts from zero.
        if (LastJudgedTerm == Term && Term > 0) { Patron = ""; Pledge = ""; return; }
        LastJudgedTerm = Term;
        if (SuccessfulWeeks < Target && Decisions && KeptTerm != Term)
        {
            Failed = Patron; FailedPledge = Pledge; DecisionUntil = s.Week + 1 + DecisionWeeks;
            LastResult = $"{s.Defs.Estates[Patron].Name} · {SuccessfulWeeks}/{Duration} başarılı hafta · vaat tutulmadı";
            s.Notify($"{LastResult}. {DecisionWeeks} hafta içinde karar ver: tut (yerel güven +{Loyalty}, itibar −{reward + KeepExtra}) " +
                     $"ya da değiştir (itibar −{reward}, zümre −{Loyalty}, {BarWeeks} hafta atanamaz).");
            Patron = ""; Pledge = "";
            return;
        }
        if (SuccessfulWeeks >= Target)
        {
            FiscalObligations.Recover(s, reward);
            RenewalPatron = Patron;
            RenewalUntil = s.Week + 1 + RenewalWindow;
        }
        else
        {
            s.Reputation = Math.Max(0, s.Reputation - reward);
            BarredUntil[Patron] = s.Week + 1 + BarWeeks;
        }
        LastResult = $"{s.Defs.Estates[Patron].Name} · {SuccessfulWeeks}/{Duration} başarılı hafta · İtibar {s.Reputation - before:+0.#;-0.#;0}";
        s.Notify(LastResult);
        Patron = "";
        Pledge = "";
    }

    public void Decide(SimState s, string choice)
    {
        if (Failed == "" || s.GameOver) throw new InvalidOperationException("Karar bekleyen temsilci yok.");
        if (choice == "keep") Keep(s);
        else if (choice == "replace") Replace(s);
        else throw new InvalidOperationException("Geçersiz karar.");
    }

    private void Keep(SimState s)
    {
        var patron = Failed;
        s.Reputation = Math.Max(0, s.Reputation - Reward(FailedPledge) - KeepExtra);
        LoyaltyEstate = patron; LoyaltyAmount = Loyalty; LoyaltyUntil = s.Week + LoyaltyWeeks;
        Failed = ""; FailedPledge = "";
        Patron = patron; Pledge = ""; EndWeek = s.Week + Duration; SuccessfulWeeks = 0; Term++; KeptTerm = Term;
        s.Notify($"{s.Defs.Estates[patron].Name} temsilcisi görevde tutuldu: yeni dönem olağan vaatle başladı. Merkez bundan hoşnut değil.");
    }

    private void Replace(SimState s)
    {
        var patron = Failed;
        s.Reputation = Math.Max(0, s.Reputation - Reward(FailedPledge));
        BarredUntil[patron] = s.Week + 1 + BarWeeks;
        LoyaltyEstate = patron; LoyaltyAmount = -Loyalty; LoyaltyUntil = s.Week + LoyaltyWeeks;
        Failed = ""; FailedPledge = "";
        s.Notify($"{s.Defs.Estates[patron].Name} temsilcisi değiştirildi; zümre {BarWeeks} hafta temsilci veremez.");
    }
}
