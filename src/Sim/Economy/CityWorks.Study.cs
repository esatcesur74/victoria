using Sim.Core;

namespace Sim.Economy;

// What the city knows. It begins with the trades its people have always worked in. Everything else
// has to be studied first: scholars, money, paper and friends abroad bring the knowledge in.
// All numbers are game-balance assumptions.
// Opens: works and ways of working. Teachers: countries that shorten the study when they like the city.
public sealed record Study(string Id, string Field, string Title, string Text, double Cost, string[] Needs, string[] Works, string[] Ways, string[] Teachers);

public sealed partial class CityWorks
{
    public static readonly (string Id, string Title, string Icon)[] Fields =
        [("land", "The land", "wheat"), ("craft", "The crafts", "anvil"), ("sea", "Roads and sea", "anchor"), ("state", "The city", "book")];

    public static readonly Study[] Studies =
    [
        new("pressing", "land", "Presses and drying yards", "Grapes and figs that keep for a year and sell across the sea.", 85, [], ["winery", "molasses_press", "raisin_dryer", "fig_dryer"], [], ["venice", "marseille"]),
        new("dairy", "land", "Dairies and hives", "Cheese, honey and wax from the flocks and the hills.", 65, [], ["cheesemaker", "apiary"], [], ["amsterdam"]),
        new("fibres", "land", "Plants for the workshops", "Hemp for rope, madder and valonia for the vats.", 115, [], ["hemp_farm", "madder_farm", "valonia_grove"], [], ["persia", "marseille"]),
        new("ploughs", "land", "The iron plough", "A share that turns heavy soil, and a smith who can mend it.", 150, [], [], ["iron"], ["amsterdam", "london"]),
        new("terraces", "land", "Walls on the slopes", "How to hold water and soil on a hillside.", 170, ["ploughs"], [], ["terraces"], ["venice", "china"]),
        new("leaf", "land", "The leaf from the west", "Tobacco. Preachers curse it and everybody smokes it.", 135, ["fibres"], ["tobacco_farm"], [], ["london", "amsterdam"]),

        new("spinning", "craft", "Better spinning wheels", "One pair of hands does the work of three.", 95, [], ["cotton_spinner", "wool_spinner"], [], ["india", "venice"]),
        new("looms", "craft", "Broad looms", "Cotton cloth and warm aba by the bolt.", 150, ["spinning"], ["weaver", "aba_weaver"], [], ["india", "london"]),
        new("kilns", "craft", "Kilns that hold their heat", "Pots, jars, bricks and tiles.", 85, [], ["potter", "brickworks"], [], ["china", "persia"]),
        new("forge", "craft", "Forge and bellows", "Tools and kettles made at home. The iron still comes from abroad.", 160, ["kilns"], ["smith", "coppersmith"], [], ["venice", "london", "istanbul"]),
        new("vats", "craft", "Vats and tan pits", "Leather, shoes and colours that do not wash out.", 150, ["kilns"], ["tannery", "dyeworks", "cobbler"], [], ["persia", "marseille", "istanbul"]),
        new("soap", "craft", "Soap and candles", "What to do with oil and wax that nobody eats.", 115, [], ["soapworks", "chandler"], [], ["marseille", "venice"]),
        new("fine", "craft", "Silk and knots", "The work of a year for one room of a palace.", 285, ["looms", "vats"], ["silk_workshop", "carpet_weaver"], [], ["persia", "china"]),
        new("kettles", "craft", "Great kettles", "Everything larger: millstones, ovens, presses.", 210, ["forge"], [], ["great"], ["amsterdam", "london"]),
        new("manufactory", "craft", "Many hands under one roof", "How the foreigners divide one task among fifty people.", 420, ["looms", "forge"], [], ["workshop"], ["amsterdam", "venice", "london"]),

        new("rope", "sea", "Rope and sail", "Rigging that survives the winter.", 125, ["spinning"], ["ropewalk", "sailmaker"], [], ["amsterdam", "venice"]),
        new("roads", "sea", "Houses for caravans", "A roof, a well and a wall every thirty miles.", 125, [], ["caravanserai"], [], ["persia", "istanbul"]),
        new("charts", "sea", "Charts and stars", "Expeditions meet a third less danger.", 210, ["roads"], [], [], ["amsterdam", "venice", "india"]),
        new("hulls", "sea", "Ribs before planks", "The new way to build a hull: larger, faster, cheaper.", 305, ["rope", "forge"], ["shipyard"], [], ["amsterdam", "venice"]),

        new("town", "state", "Baths and coffeehouses", "Clean people who talk to each other.", 105, [], ["bathhouse", "coffeehouse"], [], ["istanbul", "alexandria"]),
        new("ledgers", "state", "Double books", "Every akçe written down twice. All works cost 6% less.", 170, [], [], [], ["venice", "amsterdam"]),
        new("powder", "state", "Powder and shot", "Saltpetre, charcoal, and a mill far from the houses.", 190, ["ledgers"], ["powderworks"], [], ["istanbul", "london"]),
        new("medicine", "state", "Physicians and quarantine", "Ships wait before they land. Every class lives a little better.", 245, ["town"], [], [], ["alexandria", "venice"]),
        new("press", "state", "The printing press", "Every later study goes a quarter faster. The ulema never forgive it.", 265, ["ledgers"], [], [], ["amsterdam", "venice"]),
    ];

    public const int MostSchools = 4, TeacherStanding = 60;
    public const double PlainThought = 1.2, SchoolThought = 1.1, SchoolWage = 45, PaperShare = .4, TeacherShare = .65, PressGain = .25, LedgerPrice = .94, ChartGain = 1.0 / 3, MedicineLiving = 3;
    public const long SchoolCost = 1_800;
    public const int PressOpinion = -5;

    public List<string> Known { get; set; } = [];
    public string Studying { get; set; } = "";
    // Points gathered in each study; one laid aside keeps what it has.
    public Dictionary<string, double> Learned { get; set; } = [];
    public int Schools { get; set; }

    public static Study StudyOf(string id) => Studies.First(x => x.Id == id);
    public bool Knows(string study) => !Enabled || Known.Contains(study);

    // The study a work or a way waits for, or null when the city knows it already. The trades of the
    // opening and those the land is famous for were never lost.
    public Study? Unknown(string def) => Opening.Contains(def) || Rich.Contains(def) ? null : Studies.FirstOrDefault(x => x.Works.Contains(def) && !Known.Contains(x.Id));
    public Study? UnknownWay(string way) => Studies.FirstOrDefault(x => x.Ways.Contains(way) && !Known.Contains(x.Id));

    // A friend abroad who knows the craft and would send somebody; "" when nobody would.
    public static string TeacherOf(SimState s, Study x) => x.Teachers.FirstOrDefault(t => s.Abroad.Of(t) is not null && s.Abroad.IsOpen(s, t) && Trade.ForeignMarkets.Standing(s, t) >= TeacherStanding) ?? "";
    public double StudyCost(SimState s, Study x) => Math.Round(x.Cost * (TeacherOf(s, x) != "" ? TeacherShare : 1));

    // What the scholars learn in a week. Without paper they work from memory.
    public double Thought(SimState s) => (PlainThought + SchoolThought * Schools + s.Population / 6_000.0 + Integration.Statecraft.Thought(s)) * (1 - PaperShare + PaperShare * CareOf("use:paper")) * (Knows("press") ? 1 + PressGain : 1) * GreatThought;

    public string? StudyBlocker(SimState s, string id)
    {
        if (!Enabled || s.GameOver) return "Construction is not open in this game.";
        if (Studies.FirstOrDefault(x => x.Id == id) is not { } study) return "Unknown study.";
        if (Known.Contains(id)) return "The city knows this.";
        if (Studying == id) return "The scholars are working on it.";
        return study.Needs.FirstOrDefault(n => !Known.Contains(n)) is { } first ? $"First the city must learn: {StudyOf(first).Title}." : null;
    }

    public string? SchoolBlocker(SimState s, int change) => !Enabled || s.GameOver ? "Construction is not open in this game."
        : change > 0 && Schools >= MostSchools ? "There are no more scholars to hire."
        : change > 0 && s.Treasury < SchoolCost ? FormattableString.Invariant($"The treasury needs {SchoolCost:N0} akçe.")
        : change < 0 && Schools <= 0 ? "The city keeps no scholars." : null;

    // study:<id>, or schools with a value of 1 or -1.
    public void Learn(SimState s, string what, int change)
    {
        if (what != "schools")
        {
            if (StudyBlocker(s, what) is { } reason) throw new InvalidOperationException(reason);
            Studying = what;
            s.Masters.Now = "";
            return;
        }
        if (change is not (1 or -1)) throw new InvalidOperationException("Schools open and close one at a time.");
        if (SchoolBlocker(s, change) is { } no) throw new InvalidOperationException(no);
        if (change > 0) s.AddTreasury(-SchoolCost);
        Schools += change;
    }

    private void StepStudy(SimState s)
    {
        Politics.FiscalObligations.Pay(s, "schools", SchoolWage * Schools);
        // Scholars without orders follow the trades of the city: the cheapest study within reach.
        if (s.Masters.Learn(s, Thought(s))) return;
        if (Studying == "")
            Studying = Studies.Where(x => StudyBlocker(s, x.Id) is null).OrderBy(x => x.Cost - Learned.GetValueOrDefault(x.Id)).ThenBy(x => x.Id, StringComparer.Ordinal).FirstOrDefault()?.Id ?? "";
        if (Studying == "") return;
        var study = StudyOf(Studying);
        Learned[study.Id] = Learned.GetValueOrDefault(study.Id) + Thought(s);
        if (Learned[study.Id] < StudyCost(s, study)) return;
        Known.Add(study.Id);
        Learned.Remove(study.Id);
        Studying = "";
        s.Notify(Say($"The scholars have finished their work: {study.Title}."));
    }
}
