using Sim.Core;

namespace Sim.Politics;

/// Who weighs what in a city, and in what mood the governor finds them. Counted by heads alone the villages would hold
/// two thirds of every city and all of them would be governed alike.
/// The weights follow what the cities were known for; every number is a game assumption.
public static class EstateBalance
{
    /// How long the mood of the first day is remembered.
    public const int Fades = 208;

    // Share of the power on the first day, and points of the opening mood.
    private static readonly Dictionary<string, (string Estate, int Share, int Mood)[]> Cities = new()
    {
        ["izmir_1600"] = [("tuccarlar", 26, 6), ("frenk_konsolosluklari", 20, 5), ("koyluler", 20, 4), ("loncalar", 14, 0), ("yeniceri", 11, -3), ("ulema", 9, 0)],
        ["istanbul_1600"] = [("yeniceri", 31, -10), ("ulema", 20, 0), ("loncalar", 19, 2), ("tuccarlar", 13, 3), ("frenk_konsolosluklari", 9, 5), ("koyluler", 8, -4)],
        ["bursa_1600"] = [("loncalar", 34, -5), ("tuccarlar", 21, -3), ("ulema", 17, 5), ("koyluler", 14, 0), ("yeniceri", 10, -3), ("frenk_konsolosluklari", 4, 0)],
        ["selanik_1600"] = [("loncalar", 30, 4), ("tuccarlar", 21, 4), ("yeniceri", 18, 3), ("koyluler", 17, 0), ("ulema", 8, -4), ("frenk_konsolosluklari", 6, 0)],
        ["kahire_1600"] = [("ulema", 28, 5), ("yeniceri", 25, -9), ("koyluler", 21, -4), ("tuccarlar", 14, 4), ("loncalar", 9, 0), ("frenk_konsolosluklari", 3, 0)],
        ["venice_1600"] = [("patrizi", 38, 2), ("arsenale", 19, 4), ("mercanti", 19, -6), ("chiesa", 13, -7), ("popolani", 11, 0)],
        ["amsterdam_1600"] = [("tuccarlar", 34, 6), ("regentler", 28, 2), ("loncalar", 15, 0), ("oranjistler", 12, -7), ("predikanten", 11, -5)],
        ["london_1600"] = [("tuccarlar", 27, 4), ("loncalar", 25, 0), ("aldermenler", 24, 2), ("ciraklar", 15, -12), ("ruhban", 9, -3)],
        ["lisbon_1600"] = [("contratadores", 27, 4), ("igreja", 24, 2), ("camara", 21, -7), ("ribeira", 17, 0), ("mesteres", 11, 0)],
        ["seville_1600"] = [("cargadores", 31, 4), ("iglesia", 25, 2), ("veinticuatros", 20, 0), ("gremios", 14, -7), ("collaciones", 10, -10)],
        ["isfahan_1600"] = [("saray", 36, 6), ("esnaf", 20, 2), ("kervan", 18, 5), ("sii_ulema", 14, 0), ("kizilbas", 12, -10)],
        ["surat_1600"] = [("tuccar", 33, 6), ("dokumaci", 20, 2), ("liman", 18, 0), ("sarraf", 16, 4), ("fabrikalar", 13, -3)],
        ["paris_1600"] = [("parlement", 28, -4), ("merciers", 23, 4), ("sorbonne", 19, -6), ("metiers", 16, 0), ("quartiers", 14, -8)],
        ["agra_1600"] = [("mansabdar", 37, 4), ("karhane", 19, 3), ("mahajan", 18, 4), ("zemindar", 15, -7), ("sadr", 11, -5)],
        ["beijing_1600"] = [("hadim", 30, -4), ("hanlin", 29, -8), ("huiguan", 16, 4), ("puhang", 13, -4), ("garnizon", 12, -6)],
        ["osaka_1600"] = [("senba", 29, 5), ("daimyo", 27, -6), ("shokunin", 18, 2), ("jiin", 14, 0), ("hatamoto", 12, -3)],
        ["mexico_1600"] = [("consulado", 27, 5), ("mitra", 26, 2), ("regidores", 22, 3), ("parcialidades", 14, -8), ("agremiados", 11, -3)],
        ["manila_1600"] = [("vecinos", 29, 4), ("frailes", 26, 3), ("tercio", 19, -7), ("sangley", 16, -6), ("principales", 10, -4)],
        ["timbuktu_1600"] = [("arma", 32, -7), ("tujjar", 23, 4), ("sankore", 21, -10), ("songhay", 14, -6), ("hayyat", 10, 2)],
        ["malacca_1600"] = [("quelins", 28, 5), ("casados", 25, 2), ("soldados", 19, -7), ("padroado", 18, 0), ("jaus", 10, -5)],
    };

    /// The numbers of the city, when they speak of the estates that live there.
    private static (string Estate, int Share, int Mood)[]? Of(SimState s) =>
        Cities.TryGetValue(s.CityId, out var all) && all.Length == s.Defs.Estates.Count && all.All(e => s.Defs.Estates.ContainsKey(e.Estate)) ? all : null;

    /// Standing and following of an estate before anybody's favours are counted.
    private static double Heads(SimState s, string id, IEnumerable<Pop> pops) =>
        s.Defs.Estates[id].InstitutionalPower + pops.Sum(p => p.Size * p.Wealth * s.Defs.Professions[p.Profession].ZumreWeights.GetValueOrDefault(id));

    /// The power of an estate grows and shrinks with its people, from the weight it has in this city.
    public static double Power(SimState s, string id)
    {
        var now = Heads(s, id, s.Pops);
        if (Of(s) is not { } all) return now;
        var first = s.Defs.City.Pops;
        return now / Heads(s, id, first) * all.First(e => e.Estate == id).Share / 100 * s.Defs.Estates.Keys.Sum(e => Heads(s, e, first));
    }

    public static double Mood(SimState s, string id) => (Of(s)?.First(e => e.Estate == id).Mood ?? 0) * Math.Clamp(1 - s.Week / (double)Fades, 0, 1);

    /// What a new governor finds: share of the power and contentment, the strongest first.
    public static IReadOnlyList<(string Estate, double Share, double Mood)> Opening(SimState s)
    {
        var power = s.Defs.Estates.Keys.ToDictionary(e => e, e => Power(s, e));
        var all = power.Values.Sum();
        return [.. power.OrderByDescending(p => p.Value).Select(p => (p.Key, p.Value / all, 60 + Mood(s, p.Key)))];
    }
}
