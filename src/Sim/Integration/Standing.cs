using Sim.Core;
using Sim.Politics;

namespace Sim.Integration;

// Text is told when the clerk who answers these letters has made something of his own out of it.
public sealed record Letter(string Kind, string Name, string Leave, string Title, string Text, Outcome[] Ways);

// After five years the same letters come again and again. The governor may leave one kind of them to a clerk, who answers
// each in the same way from then on. It saves time and costs three things: his pay every week, the goodwill of every
// estate (nobody gets past the clerk any more), and every few years the discovery of what he has been doing.
// An order can be taken back at any time. All numbers are game assumptions.
public sealed class Standing
{
    public const int FirstWeek = 5 * 52, AnswerWeeks = 8, Gap = 156, GapSpread = 104, Honest = 6 * 52, Ignore = -1;
    public const double Wage = 25;

    public static readonly Letter[] Letters =
    [
        new("rumour", "Rumours", "", "He starts them himself", "Your clerk denies every rumour, and he is paid for each one. This year there were twice as many. The last three were about his own mother-in-law.",
            [new("out", "Dismiss him. You answer again", 0, 2, Felt: [("ulema", 2)]), new("pay", "Pay him by the year instead", -4_000, 0, Felt: [("koyluler", 1)]), new("quiet", "At least they are denied", 0, -3, Felt: [("koyluler", -3), ("tuccarlar", 1)])]),
        new("lawsuit", "Lawsuits about property", "", "The house with the good roof", "Your clerk has decided forty lawsuits, always in the same way. The people have understood the way. Now they sue first and build later.",
            [new("out", "Dismiss him. You answer again", 0, 2, Felt: [("ulema", 3), ("tuccarlar", -1)]), new("pay", "Pay for a second clerk who reads the files", -5_000, 1, Felt: [("ulema", 1)]), new("quiet", "A rule is a rule", 0, -3, Felt: [("ulema", -3), ("tuccarlar", 2)])]),
        new("bribe", "Secret offers", "", "The clerk has a waiting room", "People who want to bribe you first have to bribe your clerk, so that he lets the bribe through. He has put chairs in the corridor.",
            [new("out", "Dismiss him, and the chairs", 0, 3, Felt: [("koyluler", 2), ("tuccarlar", -2)]), new("pay", "Pay him so well that he needs no chairs", -7_000, 1, Felt: [("yeniceri", -1)]), new("quiet", "Take half of the chairs", 8_000, -5, Felt: [("koyluler", -3), ("tuccarlar", 2)])]),
        new("meddle", "Foreign money", "", "He receives a pension", "Your clerk deals with foreign agents, and he knows them all by now. One of them pays him a pension, for the friendship. The clerk is thirty-one.",
            [new("out", "He can retire, then", 0, 2, 0, Felt: [("yeniceri", 2), ("frenk_konsolosluklari", -2)]), new("pay", "Pay him a better pension", -6_000, 0, Felt: [("tuccarlar", -1), ("yeniceri", 1)]), new("quiet", "Let him report what they pay for", 0, -2, 3, Felt: [("frenk_konsolosluklari", 3), ("yeniceri", -3)])]),
        new("community", "Wishes of the communities", "", "All of them on Tuesday", "Your clerk hears the communities on Tuesdays, all at once and in one room. He says that they have started to agree with each other. It is about him.",
            [new("out", "Hear them yourself again", 0, 3, Felt: [("koyluler", 2), ("ulema", 1)]), new("pay", "Pay for four rooms and four days", -5_000, 1, Felt: [("frenk_konsolosluklari", 2), ("ulema", -1)]), new("quiet", "At least they agree", 0, -2, Felt: [("frenk_konsolosluklari", -3), ("ulema", 1)])]),
        new("war_finance", "The cost of the war", "", "The war that is over", "Your clerk has collected for the war every year, in the same way. This year a merchant asked which war. The clerk had to look it up, and it ended some time ago.",
            [new("out", "Give it back and dismiss him", -6_000, 5, Felt: [("tuccarlar", 4), ("koyluler", 3)]), new("pay", "Buy him a calendar and a master", -3_000, 0, Felt: [("tuccarlar", -1), ("ulema", 1)]), new("quiet", "There will be another war", 9_000, -5, Felt: [("tuccarlar", -4), ("yeniceri", 2)])]),
        new("petition", "Petitions of the quarters", "", "The stamp", "Your clerk answers every petition with one stamp. A child has copied the stamp with half a potato, and for two months the potato has governed three quarters. They seem content.",
            [new("out", "Dismiss the clerk and answer yourself", 0, 2, Felt: [("koyluler", 3)]), new("pay", "Employ the child as well", -2_500, 2, Felt: [("koyluler", 2), ("ulema", -2)]), new("quiet", "Forbid potatoes", 0, -3, Felt: [("koyluler", -4), ("yeniceri", 1)])]),
        new("court", "Quarrels at foreign courts", "Take no side", "Somebody did take a side", "Letters from foreign courts go straight to your clerk, who files them. He has filed one with an answer, a seal and a small gift. You have apparently promised something to a doge.",
            [new("out", "Dismiss him and write to the doge", 0, 0, 3, Felt: [("frenk_konsolosluklari", 2)]), new("pay", "Keep the promise, whatever it was", -6_000, 0, 5, Felt: [("frenk_konsolosluklari", 3), ("ulema", -2)]), new("quiet", "The letter got lost at sea", 0, -1, -4, Felt: [("frenk_konsolosluklari", -3), ("yeniceri", 1)])]),
    ];
    public static Letter? Of(string kind) => Letters.FirstOrDefault(l => l.Kind == kind);

    // Which answer the clerk gives, by its place on the card; Ignore lets the matter pass.
    public Dictionary<string, int> Orders { get; set; } = [];
    public string Asking { get; set; } = "";
    public int Deadline { get; set; }
    public int Next { get; set; }
    public int Handled { get; set; }
    public SimRandom Dice { get; set; } = new();
    public bool Rolled { get; set; }

    private static string Kind(Prompt p) => p.Key.Split(':') is ["court", _, "concession", ..] ? "" : p.Key.Split(':')[0];
    public static bool Fits(Prompt p) => Of(Kind(p)) is not null;
    public bool Open(SimState s) => s.Works.Enabled && !s.GameOver && s.Week >= s.Works.Began + FirstWeek;
    public bool Pending(SimState s) => Open(s) && Asking != "" && Orders.ContainsKey(Asking);
    public double Weekly(SimState s) => Orders.Count * Wage * Math.Clamp(s.Population / 4_000.0, 1, 4);
    public int Opinion => -Orders.Count;
    // A matter that is always left alone does not come to the table.
    public bool Hides(Prompt p) => Orders.Count > 0 && Orders.GetValueOrDefault(Kind(p), 0) == Ignore;

    public string? Blocker(SimState s, string kind, string choice)
    {
        if (!Open(s)) return "A clerk learns your answers in five years. Until then every letter is yours.";
        if (Of(kind) is not { } letter) return "No clerk can answer this for you.";
        if (choice.StartsWith("tale:")) return !Pending(s) || kind != Asking ? "Nobody is waiting for this answer." : Answers(s).FirstOrDefault(a => a.Id == choice[5..]) is { } a ? a.Blocker : "Nobody is waiting for this answer.";
        if (choice == "back") return Orders.ContainsKey(kind) ? null : "You answer these letters yourself.";
        if (choice == "leave") return letter.Leave == "" ? "Somebody has to answer this." : null;
        return kind != "court" && int.TryParse(choice, out var place) && place is >= 0 and < 4 ? null : "The clerk needs one answer that always fits.";
    }

    public void Act(SimState s, string kind, string choice)
    {
        if (Blocker(s, kind, choice) is { } why) throw new InvalidOperationException(why);
        if (choice.StartsWith("tale:")) { Answer(s, choice[5..]); return; }
        if (choice == "back") Orders.Remove(kind); else Orders[kind] = choice == "leave" ? Ignore : int.Parse(choice);
        if (Next == 0) Next = s.Week + Gap;
        if (choice == "back" && Asking == kind) Asking = "";
    }

    public CoffersAnswer[] Answers(SimState s) => !Pending(s) ? [] : [.. Of(Asking)!.Ways.Select(o =>
    {
        var sum = Aftermath.Sum(s, o);
        List<string> parts = [];
        if (o.Id == "out") parts.Add("these letters come to you again");
        if (o.Id == "pay") parts.Add("he stays honest for six years");
        if (sum != 0) parts.Add(FormattableString.Invariant($"{Math.Abs(sum):N0} akçe {(sum > 0 ? "for the treasury" : "to pay")}"));
        if (o.Reputation != 0) parts.Add($"reputation {(o.Reputation < 0 ? "−" : "+")}{Math.Abs(o.Reputation)}");
        if (o.Countries != 0) parts.Add($"every country {(o.Countries < 0 ? "−" : "+")}{Math.Abs(o.Countries)}");
        return new CoffersAnswer(o.Id, $"{o.Label} ({string.Join(", ", parts)})", -sum > Math.Max(0, s.Treasury) ? FormattableString.Invariant($"The treasury needs {-sum:N0} akçe.") : null);
    })];

    private void Answer(SimState s, string id)
    {
        var o = Of(Asking)!.Ways.First(x => x.Id == id);
        s.AddTreasury(Aftermath.Sum(s, o));
        s.Reputation = Math.Clamp(s.Reputation + o.Reputation, 0, 100);
        if (o.Countries != 0) s.Abroad.Everyone(s, o.Countries);
        if (id == "out") Orders.Remove(Asking);
        (Asking, Deadline, Next) = ("", 0, s.Week + (id == "pay" ? Honest : Gap) + (int)(Dice.NextDouble() * GapSpread));
    }

    public static (string, int)[] Heard(string kind, string choice) => Of(kind) is not { } letter ? []
        : choice.StartsWith("tale:") ? letter.Ways.FirstOrDefault(o => o.Id == choice[5..])?.Felt ?? []
        : choice == "back" ? [("koyluler", 1), ("ulema", 1)] : [("koyluler", -1), ("ulema", -1), ("tuccarlar", -1)];

    public void Step(SimState s)
    {
        if (Orders.Count == 0 || !Open(s)) return;
        if (!Rolled) { Rolled = true; Dice = new(unchecked((s.Random.State ^ 0x5c1e2bUL) * 0x9e3779b97f4a7c15UL)); }
        FiscalObligations.Pay(s, "clerks", Weekly(s));
        foreach (var p in Prompts.All(s))
            if (Orders.TryGetValue(Kind(p), out var place) && place >= 0 && place < p.Options.Length && p.Options[place] is { Blocker: null } option)
            {
                // The log holds what the player ordered. The clerk's letters follow from the order.
                var logged = s.CommandLog.Count;
                Prompts.Take(s, option);
                s.CommandLog.RemoveRange(logged, s.CommandLog.Count - logged);
                Handled++;
                break;
            }
        if (Asking != "")
        {
            if (!Orders.ContainsKey(Asking)) Asking = "";
            else if (s.Week + 1 >= Deadline) Answer(s, "quiet");
            return;
        }
        if (!s.Features.Events || s.Week < Next) return;
        var kinds = Orders.Keys.Order(StringComparer.Ordinal).ToArray();
        (Asking, Deadline) = (kinds[(int)(Dice.NextDouble() * kinds.Length)], s.Week + 1 + AnswerWeeks);
        s.Notify(s.Works.Say(Of(Asking)!.Title) + ".");
    }
}
