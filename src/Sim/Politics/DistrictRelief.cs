using Sim.Core;

namespace Sim.Politics;

public sealed class DistrictRelief
{
    public int PortShortage { get; set; }
    public int InlandShortage { get; set; }

    public static string Name(string district) => district switch
    {
        "port" => "İskele", "inland" => "İç Mahalle",
        _ => throw new InvalidOperationException("Geçersiz mahalle.")
    };

    private static int Observe(SimState s, string district, BreadReport report, int previous)
    {
        if (report.Requested <= 0 || report.Delivered >= .9 * report.Requested) return 0;
        if (previous == 3) s.Notify($"{Name(district)} dört haftadır yeterli ekmek alamıyor. Mahalle yardım talep ediyor.");
        return previous + 1;
    }

    public void Review(SimState s)
    {
        if (!s.Features.Politics || s.CityId != "izmir_1600") return;
        PortShortage = Observe(s, "port", s.PortBread, PortShortage);
        InlandShortage = Observe(s, "inland", s.InlandBread, InlandShortage);
    }
}
