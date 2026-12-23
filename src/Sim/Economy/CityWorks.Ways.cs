using Sim.Core;

namespace Sim.Economy;

// How a trade works, not only how large it is. Every trade starts the old way. Another way makes
// more, or needs less, and asks for it in material, hands, foreign masters, money, or the goodwill
// of those who lived by the old one. Some need a city law first (CityWorks.Laws.cs) and some
// cannot be undone. All numbers are game-balance assumptions.
// Output, Input, Hands: what the way does to the trade, 0.2 for a fifth more.
// Extra: a good every level needs each week; without it the new way gives only a part of its gain.
// Fee: share of what the standing works would cost now, paid once by the treasury.
public sealed record Way(string Id, string Title, string Text, double Output, double Input, double Hands, double Fee, int Weeks,
    (string Estate, int Points)[] Opinion, string Extra = "", double PerLevel = 0, bool Forever = false, string Law = "", bool Masters = false, double Ground = 0, double Anger = 0);

public sealed class WayChange
{
    public string To { get; set; } = "";
    public int Due { get; set; }
}

public sealed partial class CityWorks
{
    public const string OldWay = "old";
    public const int MastersStanding = 60, WayOpinionCap = 8;
    // While the change is made, a quarter of the work stands still. With no supply of the extra
    // good the new way still gives this share of its gain.
    public const double ChangeLoss = .25, BareGain = .4, BackFee = .5, WornGround = .5, RestedGround = 1.1, GroundReturn = .0003;

    private static readonly Way Old = new(OldWay, "The old way", "As their fathers did. Nobody complains and nothing changes.", 0, 0, 0, 0, 4, []);

    private static readonly Way Ploughs = new("iron", "Iron ploughs", "Deeper furrows and more grain, as long as the smiths keep the ploughs sharp.", .2, 0, 0, .3, 8, [], "tools", .15);
    private static readonly Way Terraces = new("terraces", "Walled terraces", "Stone walls hold the soil and the rain on the slopes.", .2, 0, .1, .3, 10, [], "stone", .8);
    private static readonly Way Estates = new("estate", "Great estates", "One landlord, one steward, fewer families on the land.", .1, 0, -.35, .1, 12,
        [("koyluler", -5), ("tuccarlar", 3)], Forever: true, Law: "estates", Anger: .2);
    private static readonly Way Hard = new("hard", "Take all it gives", "More this year. The ground, the woods or the sea wear out a little every year.", .35, 0, .1, .05, 3, [], Ground: -.0008);
    private static readonly Way Rest = new("rest", "Let it rest", "Less now, while the ground, the woods or the sea recover.", -.15, 0, -.15, 0, 3, [], Ground: .0016);
    private static readonly Way Thrift = new("thrift", "Waste nothing", "Every husk and drop is used twice. It takes more hands.", 0, -.18, .2, .15, 6, [("loncalar", 1)]);
    private static readonly Way Great = new("great", "Great kettles and stones", "Everything larger, and all of it at once.", .25, .12, 0, .35, 10, [("loncalar", -1)], "copperware", .06);
    private static readonly Way Putting = new("putting", "Work put out to homes", "Merchants carry the material to village homes and pay by the piece. The masters lose their hold.", .2, .2, -.2, .15, 8,
        [("loncalar", -4), ("tuccarlar", 3), ("koyluler", 2)], Law: "licensed", Anger: .12);
    private static readonly Way Great_ = new("workshop", "One great workshop", "Foreign masters, one roof, one bell. Half the old shops close.", .45, .35, -.3, .7, 16,
        [("loncalar", -6), ("tuccarlar", 3)], "tools", .3, true, "open", true, Anger: .25);

    private static readonly (string[] Works, Way[] Ways)[] Practices =
    [
        (["wheat_farm", "barley_farm", "cotton_farm", "hemp_farm", "madder_farm", "tobacco_farm"], [Ploughs, Estates]),
        (["vineyard", "fig_orchard", "olive_grove_press", "valonia_grove"], [Terraces, Estates]),
        (["shepherd", "apiary", "lumberyard", "quarry", "charcoal_burner", "saltworks", "fishing_boat"], [Hard, Rest]),
        (["water_mill", "bakery", "winery", "molasses_press", "cheesemaker", "raisin_dryer", "fig_dryer", "powderworks"], [Great, Thrift]),
        (["cotton_spinner", "weaver", "wool_spinner", "aba_weaver", "silk_workshop", "carpet_weaver", "soapworks", "chandler", "cobbler", "potter", "coppersmith",
            "sailmaker", "smith", "brickworks", "ropewalk", "tannery", "dyeworks", "shipyard"], [Putting, Great_]),
    ];

    // The way each trade works, by building; absent means the old one.
    public Dictionary<string, string> Ways { get; set; } = [];
    public Dictionary<string, WayChange> Changing { get; set; } = [];
    // What the ground, the woods or the sea still give, 1 when untouched.
    public Dictionary<string, double> Ground { get; set; } = [];

    // The old way first. Empty for a trade that has only one.
    public static Way[] WaysOf(string def) => Practices.FirstOrDefault(p => p.Works.Contains(def)).Ways is { } ways ? [Old, .. ways] : [];
    public Way WayOf(string def) => Enabled && Ways.TryGetValue(def, out var id) ? WaysOf(def).FirstOrDefault(w => w.Id == id) ?? Old : Old;
    public double GroundOf(string def) => Enabled ? Ground.GetValueOrDefault(def, 1) : 1;

    // What the way does to the trade this week. All three are 1 for the old one.
    public double Makes(string def)
    {
        if (!Enabled) return 1;
        var way = WayOf(def);
        var gain = way.Extra == "" || way.Output <= 0 ? way.Output : way.Output * (BareGain + (1 - BareGain) * CareOf(WayKey(def, way)));
        return (1 + gain) * GroundOf(def) * (Changing.ContainsKey(def) ? 1 - ChangeLoss : 1);
    }
    public double Takes(string def) => !Enabled ? 1 : (1 + WayOf(def).Input) * (Changing.ContainsKey(def) ? 1 - ChangeLoss : 1);
    public double HandsOf(string def) => 1 + WayOf(def).Hands;
    private static string WayKey(string def, Way way) => $"way:{def}:{way.Extra}";

    // The country whose masters would come: the one that likes the city best.
    public static string MastersFrom(SimState s) => s.Abroad.Partners.Where(p => s.Abroad.IsOpen(s, p.Id) && Trade.ForeignMarkets.Standing(s, p.Id) >= MastersStanding)
        .OrderByDescending(p => Trade.ForeignMarkets.Standing(s, p.Id)).ThenBy(p => p.Id, StringComparer.Ordinal).FirstOrDefault()?.Id ?? "";

    public long WayCost(SimState s, string def, Way way)
    {
        var plan = Plans[def];
        var levels = s.Buildings.Where(b => b.DefId == def && b.ConstructionWeeks == 0).Sum(b => b.Level);
        var fee = way.Id == OldWay ? WayOf(def).Fee * BackFee : way.Fee;
        return (long)Math.Round(plan.Cost * fee * levels / plan.Levels / 50) * 50;
    }

    public string? WayBlocker(SimState s, string def, string id)
    {
        if (!Enabled || s.GameOver) return "Construction is not open in this game.";
        if (WaysOf(def).FirstOrDefault(w => w.Id == id) is not { } way) return "This trade does not know that way.";
        if (Changing.TryGetValue(def, out var change)) return FormattableString.Invariant($"The trade is already changing. {Math.Max(1, change.Due - s.Week)} weeks are left.");
        if (WayOf(def) == way) return "The trade works this way now.";
        if (WayOf(def).Forever) return "The old shops and farms are gone. This cannot be undone.";
        if (s.Buildings.All(b => b.DefId != def || b.ConstructionWeeks > 0)) return "The city does not have this trade yet.";
        if (UnknownWay(id) is { } study) return $"Nobody here knows how. The scholars must first learn: {study.Title}.";
        if (way.Law != "" && !Allows(way.Law)) return $"The law forbids it. It needs: {LawTitle(way.Law)}.";
        if (way.Masters && MastersFrom(s) == "") return FormattableString.Invariant($"It needs foreign masters. They come from a country where your standing is {MastersStanding} or more.");
        var cost = WayCost(s, def, way);
        return s.Treasury < cost ? FormattableString.Invariant($"The treasury needs {cost:N0} akçe.") : null;
    }

    public void ChangeWay(SimState s, string def, string id)
    {
        if (WayBlocker(s, def, id) is { } reason) throw new InvalidOperationException(reason);
        var way = WaysOf(def).First(w => w.Id == id);
        s.AddTreasury(-WayCost(s, def, way));
        Changing[def] = new() { To = id, Due = s.Week + way.Weeks };
        s.Notify(Say($"The {Name(def)} changes its way of working: {way.Title}."));
    }

    // The extra good of the new way, bought with the rest of the material.
    private void PostWay(SimState s, Building b, double scale)
    {
        var way = WayOf(b.DefId);
        if (way.Extra == "" || s.Policies.BannedGoods.Contains(way.Extra)) return;
        b.Inputs[way.Extra] = b.Inputs.GetValueOrDefault(way.Extra) + way.PerLevel * scale;
        s.Market[way.Extra].Buy += way.PerLevel * scale;
    }

    private void StepWays(SimState s)
    {
        foreach (var (def, change) in Changing.ToArray())
        {
            if (s.Week + 1 < change.Due) continue;
            Changing.Remove(def);
            var way = WaysOf(def).First(w => w.Id == change.To);
            if (way.Id == OldWay) Ways.Remove(def); else Ways[def] = way.Id;
            if (way.Anger > 0) foreach (var c in ClassesOf(s, def)) c.Anger = Math.Min(1, c.Anger + way.Anger * AngerShare(s, def, c.Id));
            s.Notify(Say($"The {Name(def)} now works a new way: {way.Title}."));
        }
        foreach (var def in Ways.Keys.Union(Ground.Keys).ToArray())
        {
            var way = WayOf(def);
            if (way.Extra != "")
            {
                var key = WayKey(def, way);
                Care[key] = CareOf(key) + (s.Market[way.Extra].Fulfillment - CareOf(key)) * CarePace;
            }
            var now = GroundOf(def);
            var next = way.Ground != 0 ? now + way.Ground : now < 1 ? Math.Min(1, now + GroundReturn) : Math.Max(1, now - GroundReturn);
            next = Math.Clamp(next, WornGround, RestedGround);
            if (Math.Abs(next - 1) < 1e-9) Ground.Remove(def); else Ground[def] = next;
        }
    }

    // The estates remember who was pushed aside, trade by trade, up to a point.
    private double WayOpinion(string estate) => Math.Clamp(Ways.Keys.Sum(def => WayOf(def).Opinion.Where(o => o.Estate == estate).Sum(o => o.Points)), -WayOpinionCap, WayOpinionCap);
}
