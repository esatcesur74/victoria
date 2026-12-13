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
