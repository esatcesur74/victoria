using Sim.Core;

namespace Sim.Politics;

// POL-75: a league of cities for defence or trade, where the realm lets its cities bind
// themselves to one another. The city pays weekly dues; the league guards the coast (corsair
// defence) or opens its markets (trade). Dues the treasury cannot meet become the league's debt.
// The city may leave: with the debt settled it leaves in good standing; leaving in debt costs
// reputation, the debt stays owed and the league will not take the city back until it is paid.
// Historical frame: the Union of Utrecht and the voting towns of the States of Holland; the
// Venetian mainland cities bound to the Republic; in the Ottoman, Safavid and Mughal realms a
// city league outside the sovereign's order had no legal standing. Dues, effects and costs are
// game assumptions.
public sealed class CityLeague
{
    public const double Dues = 20, Defence = 1.15, Trade = 1.03;
    public const int DefaultReputation = 3;

    public static readonly Dictionary<string, string[]> Members = new()
    {
        ["dutch"] = ["Haarlem", "Leiden", "Delft", "Gouda"],
        ["venetian"] = ["Padova", "Verona", "Vicenza"],
    };

    public string Kind { get; set; } = "";       // savunma / ticaret; "" when outside
    public int Since { get; set; }
    public double Debt { get; set; }
    public double Owed { get; set; }             // left in debt: still owed
    public double Paid { get; set; }

    public bool Member => Kind != "";
    public static string Id => "league";
    public static bool Allowed(SimState s) => Members.ContainsKey(s.Defs.City.Jurisdiction);

    public string? Blocker(SimState s, string action)
    {
        if (s.GameOver || !s.Features.Politics) return "Şehir birliği kullanılamıyor.";
        if (!Allowed(s)) return "Hükümdar şehirlerin kendi aralarında birlik kurmasına izin vermez.";
        switch (action)
        {
            case "savunma" or "ticaret":
                if (Member) return "Şehir zaten birlikte.";
                return Owed > 0 ? $"Birlik önce eski {Owed:0} akçe borcun ödenmesini istiyor." : null;
            case "leave":
                return Member ? null : "Şehir birlikte değil.";
            case "pay":
                if (Debt + Owed <= 0) return "Birliğe borç yok.";
                return s.Treasury < Debt + Owed ? $"Borç için {Debt + Owed:0} akçe gerekir." : null;
            default:
                return "Geçersiz seçim.";
        }
    }

    public void Act(SimState s, string action)
    {
        if (Blocker(s, action) is { } why) throw new InvalidOperationException(why);
        switch (action)
        {
            case "savunma" or "ticaret":
                Kind = action;
                Since = s.Week;
                s.Modifiers.RemoveAll(m => m.Id == Id);
                s.Modifiers.Add(new() { Id = Id, Target = action == "savunma" ? "corsair_defense" : "trade", Multiplier = action == "savunma" ? Defence : Trade, ExpiresWeek = int.MaxValue });
                s.Notify($"Şehir {string.Join(", ", Members[s.Defs.City.Jurisdiction])} ile {action} birliğine girdi (haftada {Dues:0} akçe aidat).");
                break;
            case "leave":
                Kind = "";
                s.Modifiers.RemoveAll(m => m.Id == Id);
                if (Debt <= 0) { s.Notify("Şehir borcu olmadan birlikten ayrıldı."); break; }
                if (s.Treasury >= Debt) { s.AddTreasury(-Debt); Paid += Debt; Debt = 0; s.Notify("Şehir aidat borcunu ödeyip birlikten ayrıldı."); break; }
                Owed += Debt;
                Debt = 0;
                s.Reputation = Math.Max(0, s.Reputation - DefaultReputation);
                s.Notify($"Şehir borçlu ayrıldı: {Owed:0} akçe birliğe borçlu kaldı, itibar −{DefaultReputation}.");
                break;
            case "pay":
                var due = Debt + Owed;
                s.AddTreasury(-due);
                Paid += due;
                Debt = Owed = 0;
                s.Notify("Birliğe olan borç ödendi.");
                break;
        }
    }

    public void Step(SimState s)
    {
        if (s.GameOver || !Member) return;
        var paid = Math.Min(Dues, Math.Max(0, s.Treasury));
        s.AddTreasury(-paid);
        Paid += paid;
        Debt += Dues - paid;
    }
}
