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

    public string? Blocker(SimState s, string patron)
    {
        if (!s.Features.Politics || s.CityId != "izmir_1600" || patron is not ("tuccarlar" or "loncalar"))
            return "Atama yapılamıyor.";
        if (patron == "tuccarlar" && !s.Features.Trade) return "Ticaret devre dışı.";
        if (Patron != "") return "Mevcut görev süresi dolmadı.";
        if (s.Estates[patron].Satisfaction < 40) return "Zümre memnuniyeti en az 40 olmalı.";
        if (s.Treasury < Cost) return "Hazine yetersiz.";
        return null;
    }

    public void Appoint(SimState s, string patron)
    {
        if (Blocker(s, patron) is string reason) throw new InvalidOperationException(reason);
        Patron = patron;
        EndWeek = s.Week + Duration;
        SuccessfulWeeks = 0;
        s.Treasury -= Cost;
        s.Notify($"{s.Defs.Estates[patron].Name} temsilcisi bir yıllığına atandı.");
    }

    public int Opinion(string id) => Patron == "" ? 0 : id == Patron ? 5 :
        id is "tuccarlar" or "loncalar" ? -5 : 0;

    private static bool Enough(BreadReport report) =>
        report.Requested > 0 && report.Delivered >= .9 * report.Requested;

    public void Review(SimState s)
    {
        if (Patron == "") return;
        var met = Patron == "tuccarlar"
            ? s.Routes.Sum(r => r.SettledVolumes.Values.Sum(Math.Abs)) >= 75
            : Enough(s.PortBread) && Enough(s.InlandBread);
        if (met) SuccessfulWeeks++;
        if (s.Week + 1 < EndWeek) return;
        var before = s.Reputation;
        if (SuccessfulWeeks >= Target) FiscalObligations.Recover(s, 3);
        else s.Reputation = Math.Max(0, s.Reputation - 3);
        LastResult = $"{s.Defs.Estates[Patron].Name} · {SuccessfulWeeks}/{Duration} başarılı hafta · İtibar {s.Reputation - before:+0.#;-0.#;0}";
        s.Notify(LastResult);
        Patron = "";
    }
}
