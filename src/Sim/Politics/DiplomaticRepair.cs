using Sim.Core;

namespace Sim.Politics;

// POL-34: after a treaty is revoked the partner leaves a door open for a while. A goodwill
// payment inside the window wins back standing in quarterly steps. Each partner keeps its own
// repair, so mending Venice never moves Amsterdam. Amounts are game-balance assumptions.
public sealed class Repair
{
    public string Partner { get; set; } = "";
    public string Kind { get; set; } = "";
    public string State { get; set; } = "open"; // open, accepted, lapsed, done
    public int Deadline { get; set; }
    public int Accepted { get; set; }
    // Installments already credited. Saved with the game, so a reload never pays one twice.
    public int Paid { get; set; }
}

public static class DiplomaticRepair
{
    public const int Window = 26;
    public const long Cost = 300;
    public const int Installments = 4;
    public const int Step = 3;

    public static Repair? Open(SimState s, string partner) =>
        s.Diplomacy.Repairs.LastOrDefault(r => r.Partner == partner && r.State == "open");

    // Called once when the second breach revokes a treaty.
    public static void Offer(SimState s, Treaty t)
    {
        if (!s.Diplomacy.RepairOffers) return;
        foreach (var old in s.Diplomacy.Repairs.Where(r => r.Partner == t.Partner && r.State == "open")) old.State = "lapsed";
        s.Diplomacy.Repairs.Add(new() { Partner = t.Partner, Kind = t.Kind, Deadline = s.Week + 1 + Window });
        s.Notify($"{t.Partner} onarım kapısını açık bıraktı: {Window} hafta içinde {Cost} akçe nişane gönderilirse " +
                 $"nüfuz {Installments} çeyrekte +{Installments * Step} geri gelir.");
    }

    public static string? Blocker(SimState s, string partner)
    {
        if (s.GameOver || !s.Features.Politics) return "Diplomasi kapalı.";
        if (Open(s, partner) is not { } r || s.Week >= r.Deadline) return "Açık bir onarım teklifi yok.";
        return s.Treasury < s.Governor.Price(Cost) ? "Nişane için hazine yetersiz." : null;
    }

    public static void Accept(SimState s, string partner)
    {
        if (Blocker(s, partner) is string reason) throw new InvalidOperationException(reason);
        var r = Open(s, partner)!;
        var cost = s.Governor.Price(Cost);
        s.Treasury -= cost;
        r.State = "accepted";
        r.Accepted = s.Week;
        s.Notify($"{partner} için {cost} akçe nişane gönderildi. Nüfuz her çeyrek +{Step} geri gelecek.");
    }

    // Weekly, inside Diplomacy.Step. Each installment lands once, keyed by its due week.
    public static void Weekly(SimState s)
    {
        var next = s.Week + 1;
        foreach (var r in s.Diplomacy.Repairs)
        {
            if (r.State == "open" && next >= r.Deadline)
            {
                r.State = "lapsed";
                s.Notify($"{r.Partner} onarım teklifi zamanında yanıtlanmadı; kapı kapandı.");
            }
            while (r.State == "accepted" && r.Paid < Installments && next >= r.Accepted + Diplomacy.Quarter * (r.Paid + 1))
            {
                r.Paid++;
                s.Diplomacy.Adjust(r.Partner, Step);
                if (r.Paid == Installments)
                {
                    r.State = "done";
                    s.Notify($"{r.Partner} ile itibar onarıldı: nüfuz toplam +{Installments * Step}.");
                }
            }
        }
    }
}
