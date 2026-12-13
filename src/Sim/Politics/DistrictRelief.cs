using Sim.Core;
using Sim.Economy;
using Sim.Trade;

namespace Sim.Politics;

public sealed class DistrictRelief
{
    public const int Cost = 260;
    public const int Duration = 13;
    public string District { get; set; } = "";
    public int Until { get; set; }
    public int LastServed { get; set; } = -1;
    public double Served { get; set; }

    public void Open(SimState s, string district)
    {
        if (s.GameOver || !s.Features.Politics || !s.Features.Storage || s.CityId != "izmir_1600" ||
            district is not ("port" or "inland") || s.Week < Until || s.Treasury < Cost)
            throw new InvalidOperationException("Aşevi için uygun mahalle, boş dönem ve yeterli hazine gerekir.");
        s.Treasury -= Cost;
        District = district;
        Until = s.Week + Duration;
        Served = 0;
        s.Notify($"{Name(district)} aşevi 13 hafta hizmet verecek.");
    }

    public double Serve(SimState s)
    {
        if (s.Week >= Until || s.Week == LastServed || !s.Features.Storage ||
            s.Policies.BannedGoods.Overlaps(new[] { "wheat", "flour", "bread" })) return 0;
        LastServed = s.Week;
        var report = District == "port" ? s.PortBread : s.InlandBread;
        var store = s.Warehouses.FirstOrDefault(w => w.Id == "state_granary" && w.OwnerId == "state"
            && WarehouseSystem.Operational(s, w));
        if (store == null || report.Requested <= report.Delivered) return 0;
        // The local mill and bakery recipes yield 100 bread per 100 wheat.
        // Leave posted sales and all producer consignments untouched.
        var spare = Math.Max(0, GrainPetition.PublicWheat(store) - store.PostedSells.GetValueOrDefault("wheat"));
        var units = Math.Min(20, Math.Min(spare, report.Requested - report.Delivered));
        if (units <= 0) return 0;
        store.Stock["wheat"] -= units;
        Served += units;
        var updated = report with { Delivered = report.Delivered + units };
        if (District == "port") s.PortBread = updated;
        else s.InlandBread = updated;
        return units / report.Requested;
    }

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
