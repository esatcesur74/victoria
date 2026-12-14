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
    public double UnmetBeforeAid { get; set; }
    public int WeeksServed { get; set; }
    public HashSet<string> ProvenDistricts { get; set; } = [];
    public string LastResult { get; set; } = "";
    public int WeeklyCapacity() => ProvenDistricts.Count >= 2 ? 30 : 20;

    public const int Contribution = 200;
    public string Sponsor { get; set; } = "";

    public int Influence(int week, string estate) => week < Until && (Sponsor, estate) is
        ("vakif", "ulema") or ("merchant", "tuccarlar") ? Contribution : 0;

    public string? Blocker(SimState s, string district, string sponsor)
    {
        if (s.GameOver || !s.Features.Politics || !s.Features.Storage || s.CityId != "izmir_1600" ||
            district is not ("port" or "inland") || s.Week < Until || sponsor is not ("" or "vakif" or "merchant"))
            return "Aşevi açılamıyor.";
        if (s.Treasury < Cost - (sponsor == "" ? 0 : Contribution)) return "Hazine yetersiz.";
        if (sponsor == "") return null;
        if ((district == "port" ? PortShortage : InlandShortage) < 4) return "Dört haftalık mahalle talebi gerekiyor.";
        if (s.Bills.Frozen.Any(b => b.Holder == sponsor)) return "Destekçinin alacakları bloke.";
        if (!s.Owners.Any(o => o.Id == sponsor && TermCredit.Investable(s, o) >= Contribution)) return "Destekçinin nakdi yetersiz.";
        return null;
    }

    public void Open(SimState s, string district, string sponsor)
    {
        if (Blocker(s, district, sponsor) is string reason) throw new InvalidOperationException(reason);
        Sponsor = sponsor;
        if (sponsor != "") s.Owners.Single(o => o.Id == sponsor).Cash -= Contribution;
        s.Treasury -= Cost - (sponsor == "" ? 0 : Contribution);
        District = district;
        Until = s.Week + Duration;
        Served = 0;
        UnmetBeforeAid = 0;
        WeeksServed = 0;
        s.Notify($"{Name(district)} aşevi 13 hafta hizmet verecek.");
    }

    public double Serve(SimState s)
    {
        if (s.Week >= Until || s.Week == LastServed) return 0;
        LastServed = s.Week;
        var report = District == "port" ? s.PortBread : s.InlandBread;
        UnmetBeforeAid += Math.Max(0, report.Requested - report.Delivered);
        if (!s.Features.Storage || s.Policies.BannedGoods.Overlaps(new[] { "wheat", "flour", "bread" })) return 0;
        var store = s.Warehouses.FirstOrDefault(w => w.Id == "state_granary" && w.OwnerId == "state"
            && WarehouseSystem.Operational(s, w));
        if (store == null || report.Requested <= report.Delivered) return 0;
        // The local mill and bakery recipes yield 100 bread per 100 wheat.
        // Leave posted sales and all producer consignments untouched.
        var spare = Math.Max(0, GrainPetition.PublicWheat(store) - store.PostedSells.GetValueOrDefault("wheat"));
        var units = Math.Min(WeeklyCapacity(), Math.Min(spare, report.Requested - report.Delivered));
        if (units <= 0) return 0;
        store.Stock["wheat"] -= units;
        Served += units;
        WeeksServed++;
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
        if (District == "" || s.Week + 1 < Until) return;
        var before = s.Reputation;
        if (WeeksServed >= 4 && Served >= .5 * UnmetBeforeAid)
        {
            FiscalObligations.Recover(s, 2);
            if (ProvenDistricts.Add(District) && ProvenDistricts.Count == 2)
                s.Notify("İki mahallede de başarılı dağıtım yapıldı. Haftalık aşevi kapasitesi 30 birime çıktı.");
        }
        else if (UnmetBeforeAid > 0 && Served < .25 * UnmetBeforeAid)
            s.Reputation = Math.Max(0, s.Reputation - 2);
        LastResult = $"{Name(District)} · {WeeksServed} hafta · Açığın {Served:N1}/{UnmetBeforeAid:N1} birimi karşılandı · İtibar {s.Reputation - before:+0.#;-0.#;0}";
        s.Notify(LastResult);
        District = "";
        Sponsor = "";
    }
}
