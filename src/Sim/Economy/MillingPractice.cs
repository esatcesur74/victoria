using Sim.Core;
using Sim.Trade;

namespace Sim.Economy;

// Adoption of a local milling practice in this scenario, not a global invention date.
public sealed class MillingPractice
{
    public const int RequiredKnowledge = 52;
    public const int TrialLength = 13;
    public const int TeacherCost = 1200;
    public int Knowledge { get; set; }
    public bool TeacherHired { get; set; }
    public bool Testing { get; set; }
    public int TrialWeeks { get; set; }
    public int? LearnedWeek { get; set; }
    public bool Adopted { get; set; }
    public bool Suspended { get; set; }
    public bool Operating { get; set; }
    public double LastWheatSaved { get; set; }
    public long LastUpkeep { get; set; }
    public const long Installation = 3600;
    public const long UpkeepPerLevel = 10;
    public const double WheatFactor = .95;

    public static long WeeklyCost(SimState s) => UpkeepPerLevel * s.Buildings
        .Where(b => b.MethodId == "water_mill" && b.ConstructionWeeks == 0).Sum(b => b.Level);

    public void BeginProduction(SimState s)
    {
        LastWheatSaved = 0;
        LastUpkeep = 0;
        Operating = false;
        if (!Adopted || Suspended || !Available(s)) return;
        var cost = WeeklyCost(s);
        if (cost == 0 || s.Treasury < cost) return;
        s.Treasury -= cost;
        LastUpkeep = cost;
        Operating = true;
    }

    public double Input(string method, string good, double quantity) =>
        Operating && method == "water_mill" && good == "wheat" ? quantity * WheatFactor : quantity;

    public static bool Available(SimState s) =>
        s.CityId == "izmir_1600" && s.Features.Investment && s.Features.Politics;

    public int TrialCost(SimState s) =>
        LearnedWeek is int learned && s.Week >= learned + 52 ? 1500 : 2400;

    public string? Blocker(SimState s, string action)
    {
        if (Available(s) && Adopted && action == "toggle") return null;
        if (Available(s) && !Adopted && action == "adopt" && TrialWeeks >= TrialLength)
        {
            if (WeeklyCost(s) == 0) return "Çalışır durumda bir değirmen gerekli.";
            if (s.Estates["loncalar"].Satisfaction < 50) return "Lonca memnuniyeti en az 50 olmalı.";
            return s.Treasury < Installation + WeeklyCost(s) ? "Kurulum ve ilk bakım için hazine yetersiz." : null;
        }
        if (!Available(s) || Testing || TrialWeeks >= TrialLength) return "Bu aşama açık değil.";
        if (action == "teacher")
        {
            if (TeacherHired || LearnedWeek != null) return "Yeni ustaya ihtiyaç yok.";
            return s.Treasury < TeacherCost ? "Usta ücreti için hazine yetersiz." : null;
        }
        if (action != "trial" || LearnedWeek == null) return "Teknik bilgi eksik.";
        if (!s.Buildings.Any(b => b.MethodId == "water_mill" && b.ConstructionWeeks == 0))
            return "Tamamlanmış su değirmeni gerekli.";
        if (s.Estates["loncalar"].Satisfaction < 50) return "Lonca memnuniyeti en az 50 olmalı.";
        return s.Treasury < TrialCost(s) ? "Deneme için hazine yetersiz." : null;
    }

    public void Start(SimState s, string action)
    {
        if (Blocker(s, action) is string reason) throw new InvalidOperationException(reason);
        if (action == "toggle") { Suspended = !Suspended; return; }
        if (action == "adopt")
        {
            s.Treasury -= Installation;
            Adopted = true;
            s.Notify("Yeni öğütme düzeni kuruldu. Bakım bütçesi olan haftalarda buğday ihtiyacı %5 azalır.");
            return;
        }
        if (action == "teacher")
        {
            s.Treasury -= TeacherCost;
            TeacherHired = true;
        }
        else
        {
            s.Treasury -= TrialCost(s);
            Testing = true;
        }
    }

    public void EndWeek(SimState s)
    {
        if (!Available(s) || TrialWeeks >= TrialLength) return;
        if (LearnedWeek == null)
        {
            var contacts = s.Features.Trade ? s.Routes.Count(r =>
                r.Id is "venice" or "amsterdam" && TradeSystem.IsOpen(s, r) &&
                r.SettledVolumes.Values.Any(v => Math.Abs(v) > .001)) : 0;
            Knowledge = Math.Min(RequiredKnowledge, Knowledge + contacts + (TeacherHired ? 2 : 0));
            if (Knowledge == RequiredKnowledge)
            {
                LearnedWeek = s.Week + 1;
                s.Notify("Değirmen ustaları yeni öğütme düzenini denemeye hazır.");
            }
            return;
        }
        if (!Testing || s.Estates["loncalar"].Satisfaction < 50 ||
            !s.Buildings.Any(b => b.MethodId == "water_mill" && b.Outputs.GetValueOrDefault("flour") > 0 &&
                b.Inputs.GetValueOrDefault("wheat") > 0 && s.Market["wheat"].Fulfillment >= .5)) return;
        if (++TrialWeeks == TrialLength)
        {
            Testing = false;
            s.Notify("Öğütme denemesi tamamlandı. Yeni düzen yaygınlaştırılabilir.");
        }
    }
}
