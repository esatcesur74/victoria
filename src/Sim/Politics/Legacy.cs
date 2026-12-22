using Sim.Core;

namespace Sim.Politics;

// POL-22: "Vali'nin mirası". When the term ends (1700 or dismissal) the governor's agenda
// decides one ending and one score multiplier. The ending is stored, so a second end-of-term
// call or a reload never applies it twice. Multipliers are game-balance assumptions.
public static class Legacy
{
    public sealed record Ending(string Id, string Title, double Multiplier, string Text);

    public const double CapstoneMultiplier = 1.25, LeaningMultiplier = 1.10, FadedMultiplier = 0.90;
    public const int LeaningFocuses = 3;
    public const double FadedReputation = 30;

    private static readonly Dictionary<string, (string Title, string Text, string Leaning, string LeaningText)> Branches = new()
    {
        ["liman"] = ("Levant'ın kapısı", "Şehir, Batı ile Doğu arasındaki büyük iskele olarak anıldı.",
            "İskele valisi", "Vali limanı büyüttü, ama Levant'ın kapısı olamadı."),
        ["iase"] = ("İstanbul'un ambarı", "Kıtlık yıllarında bile şehrin ve payitahtın ambarı dolu kaldı.",
            "Halkın valisi", "Vali ekmeği ucuz tuttu; halk onu hayırla andı."),
        ["lonca"] = ("Zanaatkârlar şehri", "Şehrin boyaları, bezleri ve ipeklileri uzak çarşılarda arandı.",
            "Esnafın valisi", "Vali loncaları korudu; çarşı onun adını yaşattı."),
        ["ipek"] = ("İpek yolunun şehri", "Tebriz'den Venedik'e ipek, şehrin hanlarından geçti.",
            "Hanların valisi", "Vali ipek hanlarını canlandırdı."),
        ["cuha"] = ("Çuha tezgâhı", "Ordunun ve çarşının çuhası şehrin tezgâhlarından çıktı.",
            "Tezgâhların valisi", "Vali dokumacıları ayakta tuttu."),
        ["payitaht"] = ("Payitahtın kalbi", "Payitahtın ekmeği ve vakıfları hiç aksamadı.",
            "Kapının valisi", "Vali payitahtta sözü dinlenen biri oldu."),
    };

    private static bool Known(string branch) => Branches.ContainsKey(branch) || CityProfiles.Endings.ContainsKey(branch);
    private static (string Title, string Text, string Leaning, string LeaningText) Of(string branch) =>
        Branches.TryGetValue(branch, out var b) ? b : CityProfiles.Endings[branch];

    public static Ending? Decide(SimState s)
    {
        var f = s.Focus;
        if (!f.Enabled) return null;
        var counts = f.BranchCounts().Where(c => Known(c.Key)).ToDictionary(c => c.Key, c => c.Value);
        var capstone = f.Completed.Select(f.Get).FirstOrDefault(x => x.Capstone);
        if (s.Dismissed)
            return new("azil", "Azledilen vali", 1, "Vali görev bitmeden azledildi; gündemi yarım kaldı.");
        if (capstone is not null)
        {
            var b = Of(capstone.Branch);
            return s.Reputation < FadedReputation
                ? new($"{capstone.Branch}_golge", $"{b.Title} (gölgede)", FadedMultiplier, $"{b.Text} Ama itibarı sarsılan vali bu mirası sahiplenemedi.")
                : new(capstone.Branch, b.Title, CapstoneMultiplier, b.Text);
        }
        var lead = counts.OrderByDescending(c => c.Value).ThenBy(c => c.Key, StringComparer.Ordinal).FirstOrDefault();
        if (lead.Value >= LeaningFocuses && counts.Count(c => c.Value == lead.Value) == 1)
        {
            var b = Of(lead.Key);
            return new($"{lead.Key}_egilim", b.Leaning, LeaningMultiplier, b.LeaningText);
        }
        return new("siradan", "Sıradan bir görev", 1, "Vali defteri kapattı; şehir onu çabuk unuttu.");
    }

    // Applies the ending once to the final score card.
    public static ScoreCard Apply(SimState s, ScoreCard score)
    {
        if (!s.Focus.Enabled) return score;
        var ending = s.Focus.Ending ??= Decide(s);
        if (ending is null) return score;
        return score with
        {
            Total = checked((long)Math.Round(score.Total * ending.Multiplier)),
            Story = $"{score.Story} Vali'nin mirası: {ending.Title}. {ending.Text}"
        };
    }
}
