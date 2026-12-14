using Sim.Core;
using Sim.Politics;

namespace Sim.Population;

public sealed record DistrictReport(int Residents, int Workers, double Satisfaction, int Capacity);

public static class Districts
{
    public static DistrictReport Census(SimState s, string district)
    {
        var capacity = district switch
        {
            "port" => 650, "inland" => 1800,
            _ => throw new InvalidOperationException("Geçersiz mahalle.")
        };
        var residents = 0;
        var workers = 0;
        double satisfaction = 0;
        foreach (var p in s.Pops.Where(p => p.District == district))
        {
            residents += p.Size;
            workers += p.Workers;
            satisfaction += p.Size * p.Satisfaction;
        }
        return new(residents, workers, residents == 0 ? 0 : satisfaction / residents, capacity);
    }

    // Relative rent index, not an additional withdrawal from household income.
    public static double Rent(DistrictReport area, int arrivals = 0) =>
        1 + Math.Pow((area.Residents + arrivals) / (double)area.Capacity, 2);

    public static void ReviewHousing(SimState s)
    {
        if (s.CityId != "izmir_1600" || !s.Features.Politics || s.GameOver ||
            (s.Week + 1) % 13 != 0 || s.Week < s.NextRelocationWeek) return;
        foreach (var p in s.Pops.Where(p => p.UnhappyWeeks >= 13 && p.Workers > 0)
                     .OrderByDescending(p => p.UnhappyWeeks).ThenBy(p => p.Id, StringComparer.Ordinal))
        {
            var destination = p.District == "port" ? "inland" : "port";
            var target = Census(s, destination);
            if (target.Residents + p.Size > target.Capacity ||
                (destination == "port" ? s.Relief.PortShortage : s.Relief.InlandShortage) >= 4 ||
                Rent(target, p.Size) >= Rent(Census(s, p.District))) continue;

            var jobs = 0d;
            foreach (var b in s.Buildings.Where(b => b.ConstructionWeeks == 0))
            {
                var district = b.DefId is "port" or "fishing_boat" or "ropewalk" or "sailmaker" ? "port" : "inland";
                if (district != destination) continue;
                var factor = b.MethodId == "" ? 1 : s.Defs.Methods[b.MethodId].WorkforceMult;
                jobs += s.Defs.Buildings[b.DefId].Workforce.GetValueOrDefault(p.Profession) * b.Level * factor;
            }
            var local = s.Pops.Where(x => x.District == destination && x.Profession == p.Profession).Sum(x => x.Workers);
            if (jobs - local < p.Workers) continue;
            p.District = destination;
            s.NextRelocationWeek = s.Week + 13;
            s.Notify($"{p.Size} kişi iş ve düşük kira için taşındı. Yeni mahalle · {DistrictRelief.Name(destination)}");
            return;
        }
    }

    public static long Cost(Pop group) => 2L * group.Size;

    public static string? Blocker(SimState s, Pop group, string destination)
    {
        if (s.CityId != "izmir_1600" || !s.Features.Politics || s.GameOver || group.Size <= 0 ||
            destination is not ("port" or "inland") || destination == group.District) return "Nakil yapılamıyor.";
        if (s.Week < s.NextRelocationWeek) return $"Yeni nakil için {s.NextRelocationWeek - s.Week} hafta kaldı.";
        if ((destination == "port" ? s.Relief.PortShortage : s.Relief.InlandShortage) >= 4)
            return "Hedef mahallede ekmek kıtlığı sürüyor.";
        var target = Census(s, destination);
        if (target.Capacity - target.Residents < group.Size) return "Gruptaki herkes için boş yer yok.";
        return s.Treasury < Cost(group) ? "Hazine yetersiz." : null;
    }

    public static void Relocate(SimState s, PlayerCommand command)
    {
        var group = s.Pops.SingleOrDefault(p => p.Id == command.Target);
        if (group == null || command.Value != Cost(group)) throw new InvalidOperationException("Nakil bedeli değişti.");
        if (Blocker(s, group, command.Choice) is string reason) throw new InvalidOperationException(reason);
        s.Treasury -= Cost(group);
        group.District = command.Choice;
        s.NextRelocationWeek = s.Week + 13;
        s.Notify($"{group.Size} kişi taşındı. Yeni mahalle · {DistrictRelief.Name(group.District)}");
    }
}
