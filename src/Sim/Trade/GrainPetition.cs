using Sim.Core;

namespace Sim.Trade;

public sealed class GrainPetition
{
    public const int Quantity = 25;
    public int ShortWeeks { get; set; }
    public int NextEligibleWeek { get; set; }
    public int? Deadline { get; set; }
    public bool Promised { get; set; }

    public void Respond(SimState s, string answer)
    {
        if (Deadline == null || s.Week >= Deadline || Promised || answer is not ("accept" or "decline"))
            throw new InvalidOperationException("Yanıt bekleyen iaşe talebi yok.");
        if (answer == "accept")
        {
            Promised = true;
            s.Notify("İstanbul'a ek buğday sözü verildi. Süresinde teslim edilmezse itibar −3.");
        }
        else
        {
            Close(s);
            s.Notify("Ek sevkiyat reddedildi. Yıllık kota değişmedi.");
        }
    }

    public void Close(SimState s)
    {
        Deadline = null;
        Promised = false;
        ShortWeeks = 0;
        NextEligibleWeek = s.Week + 52;
    }

    public void EndWeek(SimState s)
    {
        if (!s.Features.Politics || !s.Features.Storage || !s.Features.Trade) return;
        if (Deadline.HasValue)
        {
            if (s.Week + 1 >= Deadline)
            {
                if (Promised) s.Reputation = Math.Max(0, s.Reputation - 3);
                s.Notify(Promised ? "Ek sevkiyat yetişmedi. İtibar −3." : "İstanbul'un ek talebinin süresi doldu.");
                Close(s);
            }
            return;
        }
        if (s.Week < NextEligibleWeek) return;
        var demand = IstanbulMarket.Demand(s);
        ShortWeeks = demand > 0 && s.IstanbulWheatShortfall >= demand * .25 ? ShortWeeks + 1 : 0;
        if (ShortWeeks < 3 || !s.Routes.Any(r => r.Id == "istanbul" && TradeSystem.IsOpen(s, r))) return;
        Deadline = s.Week + 1 + 8;
        s.Notify($"İstanbul 8 hafta içinde {Quantity} birim ek buğday istiyor. İaşe bölümünden yanıtlayın.");
    }
}
