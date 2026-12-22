using Sim.Core;

namespace Sim.Trade;

// The importers served by this route, not the entire city's textile industry.
public sealed class AmsterdamMarket
{
    public const double WeeklyNeed = 8;
    public const long FarmCapital = 10000;

    public static (string? Slot, long Cost) FarmProject(SimState s)
    {
        if (s.CityId != "izmir_1600" || !s.Features.Storage || !s.Features.Investment ||
            !s.Features.Trade || !s.Features.Politics || s.Buildings.Any(b => b.DefId == "cotton_farm") ||
            !s.Owners.Any(o => o.Id == "merchant") || !s.Defs.Buildings.TryGetValue("cotton_farm", out var farm) ||
            farm.AvailableFrom > s.Year || !farm.OwnerTypes.Contains("merchant")) return (null, 0);
        var slot = s.Defs.Slots.FirstOrDefault(sl => farm.SlotTypes.Contains(sl.Type)
            && !s.Buildings.Any(b => b.SlotId == sl.Id) && !s.Applications.Any(a => a.SlotId == sl.Id));
        return (slot?.Id, FarmCapital + Sim.Economy.InvestmentSystem.ConstructionCost(s, farm));
    }
    public double Cotton { get; set; } = 32;
    public double Shortfall { get; set; }
    public int Trust { get; set; } = 50;
    public double ReceivedThisWeek { get; set; }
    // Set by Amsterdam's council (POL-05); 1 for older saves and when politics is off.
    public double PolicyFactor { get; set; } = 1;
    public double LastReceived { get; set; }
    public double Delivered { get; set; }
    public double Consumed { get; set; }
    public double UnfilledNeed { get; set; }
    public double DirectPayments { get; set; }
    // Assigned face is not another cash payment. BillBook handles collection or blocking.
    public double AssignedFace { get; set; }

    public double Bid(TradeRoute route)
    {
        var cover = Cotton / WeeklyNeed;
        return route.Prices["cotton"] * Math.Clamp(1.20 - cover * .05, .40, 1.20) * PolicyFactor;
    }

    public void Receive(double qty, double payment = 0, double assignedFace = 0)
    {
        Delivered += qty;
        DirectPayments += payment;
        AssignedFace += assignedFace;
        Cotton += qty;
        ReceivedThisWeek += qty;
    }

    public void EndWeek(SimState s)
    {
        var port = s.Routes.FirstOrDefault(r => r.Id == "amsterdam");
        if (port == null || s.Year < port.OpensYear) return;
        var used = Math.Min(Cotton, WeeklyNeed);
        Cotton -= used;
        Shortfall = WeeklyNeed - used;
        Consumed += used;
        UnfilledNeed += Shortfall;
        if (TradeSystem.IsOpen(s, port) && s.Charter.Active(s.Week) == "dutch")
        {
            // Trust is earned through delivery, never by granting the privilege alone.
            if (ReceivedThisWeek >= WeeklyNeed) Trust = Math.Min(100, Trust + 1);
            else if (Shortfall > 0) Trust = Math.Max(0, Trust - 1);
        }
        LastReceived = ReceivedThisWeek;
        ReceivedThisWeek = 0;
    }
}
