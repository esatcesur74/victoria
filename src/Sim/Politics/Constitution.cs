using Sim.Core;

namespace Sim.Politics;

// POL-80: local assembly, charters and representation, each open only where the realm and the
// period allow it. A local assembly gives every estate a voice; a charter (berat, farman) fixes
// one estate's privileges; representation sends the city's merchants to a higher assembly. The
// governor grants them and may take them back, at a cost to those who lose them. Where a right
// rests on the sovereign's leave, the centre withdraws it when the governor's standing falls far
// below what the leave required; then the loss is not the governor's doing and costs him nothing.
// Historical frame: Ottoman berats and the rise of the ayan in the late 17th century; Venetian
// subject-city councils and the sale of patrician status from 1646; the Dutch vroedschap and the
// towns' votes in the States of Holland; Safavid and Mughal farmans. Which right opens when, and
// the effects, are game assumptions.
public sealed class Constitution
{
    public const string Assembly = "meclis", Charter = "berat", Representation = "temsil";
    public const int AssemblyOpinion = 2, CharterOpinion = 5, CharterEnvy = 1, RepresentationOpinion = 3;
    public const int RepresentationReputation = 2, RevokeAnger = 4, RevokeReputation = 2, MarkWeeks = 104, LeaveMargin = 10;

    public sealed record Rule(int From, int Reputation);

    public static readonly Dictionary<string, Dictionary<string, Rule>> Rules = new()
    {
        ["ottoman"] = new() { [Charter] = new(1600, 50), [Assembly] = new(1680, 55) },
        ["venetian"] = new() { [Assembly] = new(1600, 0), [Representation] = new(1646, 60) },
        ["dutch"] = new() { [Assembly] = new(1600, 0), [Representation] = new(1600, 0), [Charter] = new(1600, 0) },
        ["english"] = new() { [Assembly] = new(1600, 0), [Representation] = new(1600, 0), [Charter] = new(1600, 50) },
        ["portuguese"] = new() { [Assembly] = new(1600, 0), [Representation] = new(1600, 0), [Charter] = new(1600, 50) },
        ["french"] = new() { [Assembly] = new(1600, 0), [Representation] = new(1600, 0), [Charter] = new(1600, 50) },
        ["castilian"] = new() { [Assembly] = new(1600, 0), [Representation] = new(1600, 0), [Charter] = new(1600, 50) },
        ["safavid"] = new() { [Charter] = new(1600, 50) },
        ["mughal"] = new() { [Charter] = new(1600, 50) },
        ["chinese"] = new() { [Charter] = new(1600, 50) },
        ["japanese"] = new() { [Charter] = new(1600, 50) },
        ["moroccan"] = new() { [Charter] = new(1600, 50) },
    };

    public sealed class Right
    {
        public string Kind { get; set; } = "";
        public string Estate { get; set; } = "";   // the charter's holder
        public int Since { get; set; }
    }

    public sealed class Mark
    {
        public string Estate { get; set; } = "";
        public int Amount { get; set; }
        public int Until { get; set; }
    }

    public List<Right> Rights { get; set; } = [];
    public List<Mark> Marks { get; set; } = [];
    public List<string> Withdrawn { get; set; } = [];

    public static Rule? RuleOf(SimState s, string kind) => Rules.GetValueOrDefault(s.Defs.City.Jurisdiction)?.GetValueOrDefault(kind);
    public bool Has(string kind) => Rights.Any(r => r.Kind == kind);

    public int Opinion(SimState s, int week, string estate)
    {
        var v = Marks.Where(m => m.Estate == estate && week < m.Until).Sum(m => m.Amount);
        if (Has(Assembly)) v += AssemblyOpinion;
        foreach (var r in Rights.Where(r => r.Kind == Charter)) v += r.Estate == estate ? CharterOpinion : -CharterEnvy;
        if (Has(Representation) && estate == Communities.RolesOf(s).Merchant) v += RepresentationOpinion;
        return v;
    }

    public string? Blocker(SimState s, string choice)
    {
        if (s.GameOver || !s.Features.Politics) return "Temsil hakları kullanılamıyor.";
        var parts = choice.Split(':');
        var (action, kind) = (parts[0], parts.Length > 1 ? parts[1] : "");
        if (kind is not (Assembly or Charter or Representation)) return "Geçersiz hak.";
        if (action == "revoke") return Has(kind) ? null : "Böyle bir hak yok.";
        if (action != "grant") return "Geçersiz seçim.";
        if (RuleOf(s, kind) is not { } rule) return "Bu yönetimde böyle bir hak tanınmaz.";
        if (s.Year < rule.From) return $"Bu hak {rule.From}'den önce tanınmaz.";
        if (s.Reputation < rule.Reputation) return $"Hükümdarın onayı için itibar en az {rule.Reputation} olmalı.";
        if (Has(kind)) return "Bu hak zaten verildi.";
        if (kind == Charter && (parts.Length < 3 || !s.Estates.ContainsKey(parts[2]))) return "Beratın sahibi olacak zümreyi seç.";
        return null;
    }

    public void Act(SimState s, string choice)
    {
        if (Blocker(s, choice) is { } why) throw new InvalidOperationException(why);
        var parts = choice.Split(':');
        var kind = parts[1];
        if (parts[0] == "grant")
        {
            Rights.Add(new() { Kind = kind, Estate = kind == Charter ? parts[2] : "", Since = s.Week });
            if (kind == Representation) s.Reputation = Math.Max(0, s.Reputation - RepresentationReputation);
            s.Notify($"Yeni hak: {Title(kind)}" + (kind == Charter ? $" ({Bribery.Name(s, parts[2])})." : "."));
            return;
        }
        var right = Rights.First(r => r.Kind == kind);
        Rights.Remove(right);
        s.Reputation = Math.Max(0, s.Reputation - RevokeReputation);
        foreach (var estate in Losers(s, right)) Marks.Add(new() { Estate = estate, Amount = -RevokeAnger, Until = s.Week + MarkWeeks });
        s.Notify($"{Title(kind)} geri alındı: itibar −{RevokeReputation}, hak sahipleri −{RevokeAnger}.");
    }

    private static IEnumerable<string> Losers(SimState s, Right r) => r.Kind switch
    {
        Assembly => s.Estates.Keys.Order(StringComparer.Ordinal),
        Charter => [r.Estate],
        _ => [Communities.RolesOf(s).Merchant],
    };

    public static string Title(string kind) => kind switch
    {
        Assembly => "Yerel meclis", Charter => "Berat", _ => "Üst mecliste temsil",
    };

    public void Step(SimState s)
    {
        if (s.GameOver || Rights.Count == 0) return;
        foreach (var r in Rights.ToList())
        {
            var rule = RuleOf(s, r.Kind);
            if (rule != null && (rule.Reputation == 0 || s.Reputation >= rule.Reputation - LeaveMargin)) continue;
            Rights.Remove(r);
            Withdrawn.Add(r.Kind);
            s.Notify($"Hükümdar onayını çekti: {Title(r.Kind)} kaldırıldı.");
        }
    }
}
