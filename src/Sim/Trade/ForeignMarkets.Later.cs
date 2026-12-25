using Sim.Core;
using Sim.Integration;

namespace Sim.Trade;

// One answer to a late card. A and B move the two countries (or, on a rival's card, A moves the country courted and
// Town the rival's strength); Money grows with the city. In the label {a}, {b} and {t} stand for the names.
public sealed record LateAnswer(string Id, string Label, int A = 0, int B = 0, int Money = 0, int Name = 0, int Town = 0,
    string Target = "", double Factor = 1, int Weeks = 0, params (string Estate, int Points)[] Felt);
public sealed record LateCard(string Id, int From, string Title, string Text, LateAnswer[] Answers);

// In the first years the world quarrels about storehouses and stolen ships. Later it quarrels about what the city has
// become: its mint, its paper, its quarantine, its judges. These cards join the old ones after From weeks, and because
// each of them has to be dealt before any comes a second time, a long game hears most of them only once or twice.
// The troubles are of the period; the numbers are game assumptions.
public sealed partial class ForeignMarkets
{
    public static readonly LateCard[] LateQuarrels =
    [
        new("clock", 520, "A present that is wrong by an hour",
            "{A} have sent the city a clock with golden angels. It is wrong by one hour. It shows the hour of their capital, and {b} have noticed before you did.",
            [new("a", "Hang it on the customs house", 8, -7, Felt: [("tuccarlar", 2), ("ulema", -3)]),
             new("b", "Set it right, in front of the envoy", -6, 5, Name: 2, Felt: [("ulema", 3), ("frenk_konsolosluklari", -2)]),
             new("none", "Thank them and put it in the cellar", -2, 0, Felt: [("loncalar", -1)])]),
        new("quarantine", 520, "Forty days",
            "A ship of {a} has a sick man on board and silk in the hold. The doctors say forty days. The envoy says that a captain of {b} waited four.",
            [new("a", "Four days, like the other one", 8, 0, 2_500, -2, Target: "production", Factor: .97, Weeks: 52, Felt: [("tuccarlar", 4), ("koyluler", -4)]),
             new("b", "Forty days, and for {b} as well from now on", -5, -6, 0, 3, Felt: [("koyluler", 4), ("ulema", 2), ("tuccarlar", -4)]),
             new("none", "Take the silk and send the ship away", -9, 0, 1_500, -1, Felt: [("yeniceri", 2), ("ulema", -3)])]),
        new("coin", 780, "The lighter coin",
            "For a year the merchants of {a} have been paying in coins that look like yours and weigh a tenth less. {B} found out, because they were paid in them.",
            [new("a", "Accept them at their real weight", -2, 2, Target: "trade", Factor: 1.02, Weeks: 104, Felt: [("tuccarlar", 3), ("ulema", -2), ("koyluler", -2)]),
             new("b", "Melt every one of them on the square", -9, 5, -2_500, 3, Felt: [("koyluler", 3), ("ulema", 2), ("tuccarlar", -4)]),
             new("none", "Pay {b} with them too", 3, -8, 3_000, -3, Felt: [("tuccarlar", 2), ("ulema", -4)])]),
        new("press", 780, "A book printed in your city",
            "Somebody here has printed a book about the ruler of {a}. It has forty pages, and he is asleep on all of them. {B} have ordered three hundred.",
            [new("a", "Burn it, and pay the printer for his paper", 7, -4, -1_500, -1, Felt: [("ulema", 2), ("loncalar", -3)]),
             new("b", "Sell the three hundred", -12, 7, 2_500, 0, Felt: [("loncalar", 4), ("frenk_konsolosluklari", -4)]),
             new("none", "Say that nobody here can read", -3, -1, 0, -2, Felt: [("koyluler", -2), ("yeniceri", 1)])]),
        new("bride", 1_040, "She has two contracts",
            "A merchant's daughter of {a} has married into your city. It turns out that she had already been promised to a man of {b}. Both fathers have come, with witnesses and with brothers.",
            [new("a", "The marriage stands", 6, -9, Felt: [("koyluler", 3), ("tuccarlar", -2)]),
             new("b", "The older promise stands", -9, 6, Felt: [("ulema", 3), ("koyluler", -4)]),
             new("none", "Ask her", -3, -3, 0, 2, Felt: [("ulema", -4), ("koyluler", 3)])]),
        new("debt", 1_040, "Their treasury is empty",
            "The treasury of {a} pays nobody this year. Your merchants hold its paper. {B} would buy the paper from them for a third, and nobody asks what they want with it.",
            [new("a", "Give them time, and carry your merchants through", 12, -2, -6_000, 2, Felt: [("tuccarlar", 4), ("koyluler", -3)]),
             new("b", "Sell the paper", -14, 9, 4_000, 0, Felt: [("tuccarlar", 1), ("ulema", -2)]),
             new("none", "Whoever lends to kings must know what he does", 2, 0, Target: "trade", Factor: .96, Weeks: 78, Felt: [("tuccarlar", -5), ("koyluler", 2)])]),
        new("grave", 1_300, "The consul's funeral",
            "The old consul of {a} is dead. He wanted to be buried here, with a bell and a song. The consul of {b} has asked for the place beside the wall that you had in mind.",
            [new("a", "With the bell and the song", 9, -4, Felt: [("frenk_konsolosluklari", 4), ("ulema", -5)]),
             new("b", "Another place, and quietly", -5, 4, Felt: [("ulema", 3), ("frenk_konsolosluklari", -3)]),
             new("none", "Send him home by the next ship", -2, 1, 0, -1, Felt: [("yeniceri", 1), ("koyluler", -1)])]),
        new("spy", 1_300, "Your own clerk",
            "For six years a clerk of yours has copied every letter for {a}. {B} hand him to you with a ribbon round his neck. They have clearly known for longer than a week.",
            [new("a", "Let him go on, and dictate to him", 4, -4, 0, 0, Target: "trade", Factor: 1.03, Weeks: 104, Felt: [("tuccarlar", 3), ("ulema", -3)]),
             new("b", "Put him on trial with open doors", -9, 7, 0, 3, Felt: [("yeniceri", 4), ("tuccarlar", -2)]),
             new("none", "Ask {b} how long they have known", 0, -7, 0, 1, Felt: [("ulema", 2), ("frenk_konsolosluklari", -3)])]),
        new("chart", 1_560, "The island that is not there",
            "{A} have sold {b} an island. Your captain has sailed over the spot twice. Now both want him as a witness, and both have sent him a horse.",
            [new("a", "He saw something green", 8, -5, 2_000, -3, Felt: [("tuccarlar", 2), ("ulema", -3)]),
             new("b", "He saw water", -8, 8, 0, 2, Felt: [("ulema", 3), ("frenk_konsolosluklari", -2)]),
             new("none", "He is at sea and cannot be reached", -2, -2, Felt: [("koyluler", 1), ("yeniceri", -1)])]),
        new("workers", 1_560, "They came for one summer",
            "Two hundred masons of {a} came for one summer. That was four years ago. Now their ruler wants them back, their children speak your language, and {b} offer them a street of their own.",
            [new("a", "Send them home with their wages", 9, -2, -2_500, 0, Felt: [("loncalar", 4), ("koyluler", -4)]),
             new("b", "They live here, so they are ours", -10, -3, 0, 3, Target: "production", Factor: 1.05, Weeks: 156, Felt: [("koyluler", 4), ("loncalar", -5)]),
             new("none", "Let everyone choose for himself", -4, 3, 0, 1, Felt: [("ulema", 1), ("loncalar", -2)])]),
        new("sea", 1_820, "Whose sea is it?",
            "{A} have drawn a line through the sea and call one side of it theirs. {B} have drawn another. Your fishermen work between the two and have been fined by both.",
            [new("a", "Accept the line of {a}", 10, -11, Felt: [("tuccarlar", 2), ("koyluler", -3)]),
             new("b", "Pay the fishermen's fines, both of them", 1, 1, -3_500, 2, Felt: [("koyluler", 5), ("yeniceri", -3)]),
             new("none", "Tell the fishermen to go out at night", -3, -3, Felt: [("koyluler", 1), ("yeniceri", -1)])]),
        new("portrait", 1_820, "Painted too small",
            "In the great hall of {a} hangs a new painting of the harbours of the world. Yours is in the corner, behind a goat. {B} have sent you a drawing of the goat.",
            [new("a", "Send them a better painter", 6, -2, -3_000, 2, Felt: [("loncalar", 3), ("koyluler", -2)]),
             new("b", "Raise the dues on their paint and paper", -8, 4, 1_500, -1, Felt: [("yeniceri", 3), ("tuccarlar", -3)]),
             new("none", "Ask for a copy, with the goat", 5, -1, 0, 1, Felt: [("koyluler", 2), ("yeniceri", -3)])]),
    ];

    public static readonly LateCard[] LateDares =
    [
        new("name", 260, "{T} sells under your name",
            "On the markets inland people sell cloth with your seal on it. It comes from {t}. It is not even bad cloth.",
            [new("a", "A new seal that nobody can copy", 0, 0, -2_000, 2, -4, Felt: [("loncalar", 4), ("tuccarlar", -1)]),
             new("b", "Copy theirs", 0, 0, 2_000, -3, -5, Felt: [("tuccarlar", 3), ("ulema", -4)]),
             new("none", "Be flattered", 0, 0, 0, 0, 4, Felt: [("loncalar", -4), ("ulema", 1)])]),
        new("fair", 260, "A fair on the same day",
            "{T} has moved its fair. It now opens on the same morning as yours, one day's road closer to the caravans, with free stables.",
            [new("a", "Free stables here as well, and free beds", 0, 0, -3_000, 1, -5, Felt: [("tuccarlar", 4), ("koyluler", -2)]),
             new("b", "Break the bridge on their road", 0, 0, 0, -4, -9, Felt: [("yeniceri", 3), ("ulema", -4)]),
             new("none", "Hold yours a week earlier", 0, 0, 0, 0, 1, "trade", .97, 52, ("loncalar", -2), ("koyluler", 1))]),
        new("refugees", 520, "They have left {t}",
            "A bad governor sits in {t}, and since the spring its people have been coming to you with their pots on their backs. Today the governor's men came as well, with a list.",
            [new("a", "Let them in, all of them", 0, 0, -2_500, 3, -7, "production", 1.04, 104, ("koyluler", 3), ("loncalar", -4)),
             new("b", "Let in those who have a trade", 0, 0, 0, -1, -4, Felt: [("loncalar", 2), ("ulema", -3)]),
             new("none", "Give the men with the list what they came for", 0, 0, 1_500, -4, 5, Felt: [("yeniceri", 2), ("koyluler", -5)])]),
        new("well", 520, "One river, two cities",
            "{T} is building a dam. The river is theirs up there and yours down here, and it will be a very different river when it arrives.",
            [new("a", "Pay for a gate in the dam", 0, 0, -4_000, 1, 2, Felt: [("koyluler", 4), ("tuccarlar", -2)]),
             new("b", "Send two hundred men with shovels", 0, 0, 0, -3, -8, Felt: [("yeniceri", 4), ("koyluler", 2), ("ulema", -4)]),
             new("none", "Wait and see how much water comes", 0, 0, 0, 0, 3, "harvest", .95, 104, ("koyluler", -4), ("yeniceri", -1))]),
        new("doctor", 780, "{T} has the only doctor",
            "Children in your city have a fever that closes the throat. In {t} there is a doctor who can treat it. The city council there has forbidden him to travel, and has written to you about the price.",
            [new("a", "Pay the price", 0, 0, -5_000, 1, 5, Felt: [("koyluler", 6), ("tuccarlar", -2)]),
             new("b", "Fetch him at night", 0, 0, 0, -3, -4, Felt: [("koyluler", 4), ("yeniceri", 2), ("ulema", -4)]),
             new("none", "Pray, and close the schools", 0, 0, 0, 0, 0, "production", .96, 52, ("ulema", 3), ("koyluler", -6))]),
        new("insult", 780, "A play about you",
            "In {t} they are giving a play in which a governor counts his money while his city burns. He has your walk. People travel there to see it, and they come back humming.",
            [new("a", "Go and see it, and laugh the loudest", 0, 0, -500, 4, 2, Felt: [("koyluler", 4), ("yeniceri", -4)]),
             new("b", "Buy the actors", 0, 0, -3_500, 1, -3, Felt: [("tuccarlar", 2), ("ulema", -3)]),
             new("none", "Forbid humming", 0, 0, 0, -3, 2, Felt: [("yeniceri", 3), ("koyluler", -4)])]),
        new("alliance", 1_040, "{T} proposes a common price",
            "An old man from {t} sits down in your room without being asked. Two cities, he says, one price. The buyers will have nowhere else to go. He has already written it down.",
            [new("a", "Sign it", 0, 0, 0, -4, 8, "trade", 1.06, 104, ("tuccarlar", 6), ("koyluler", -4)),
             new("b", "Sign it and sell cheaper at night", 0, 0, 4_000, -5, -6, Felt: [("tuccarlar", 3), ("ulema", -5)]),
             new("none", "Show him the door", 0, 0, 0, 3, -1, Felt: [("koyluler", 2), ("tuccarlar", -4)])]),
        new("heir", 1_040, "Two governors in {t}",
            "Since Friday {t} has had two governors. Each of them has a seal, half of the soldiers and a letter for you. Only one of the letters is polite.",
            [new("a", "Help the polite one", 0, 0, -3_000, 2, 3, "trade", 1.03, 104, ("ulema", 3), ("yeniceri", -3)),
             new("b", "Help both of them, a little", 0, 0, -2_000, -4, -14, Felt: [("tuccarlar", 3), ("ulema", -4)]),
             new("none", "Answer when there is only one", 0, 0, 0, 0, -4, Felt: [("yeniceri", -1), ("tuccarlar", 1)])]),
    ];

    // The rivals' last challenges, so that none comes again before the others have had their turn.
    public List<string> LastDares { get; set; } = [];

    private static LateCard? LateOf(LateCard[] cards, string id) => Array.Find(cards, c => c.Id == id);
    private static IEnumerable<string> Ripe(SimState s, LateCard[] cards) => cards.Where(c => s.Week >= c.From).Select(c => c.Id);
    public static long LateSum(SimState s, LateAnswer a) => (long)Math.Round(a.Money * Math.Clamp(s.Population / 4_000.0, .7, Aftermath.LargestCity) / 100) * 100;

    // Whatever has waited longest is dealt first: a list of the last ones, two shorter than the pack.
    private string Deal(string[] pack, List<string> last, double roll)
    {
        var free = pack.Where(k => !last.Contains(k)).ToArray();
        if (free.Length == 0) free = pack;
        var kind = free[(int)(roll * free.Length)];
        last.Remove(kind);
        last.Add(kind);
        while (last.Count > pack.Length - 2) last.RemoveAt(0);
        return kind;
    }

    private static string Fill(string text, string a, string b, string town = "") => text
        .Replace("{a}", a).Replace("{b}", b).Replace("{t}", town).Replace("{A}", Upper2(a)).Replace("{B}", Upper2(b)).Replace("{T}", Upper2(town));
    private static string Upper2(string text) => text.Length == 0 ? text : Upper(text);

    // The label speaks of the people, the account behind it of the country.
    private static DisputeAnswer Offer(SimState s, LateAnswer x, Country? one, Country? two, string town)
    {
        var (a, b, sum) = (one?.Name ?? "", two?.Name ?? "", LateSum(s, x));
        static string Sign(int n) => $"{(n < 0 ? "−" : "+")}{Math.Abs(n)}";
        var parts = new List<string>();
        if (sum < 0) parts.Add(FormattableString.Invariant($"{-sum:N0} akçe to pay"));
        if (sum > 0) parts.Add(FormattableString.Invariant($"{sum:N0} akçe for the treasury"));
        if (x.A != 0 && a.Length > 0) parts.Add($"{a} {Sign(x.A)}");
        if (x.B != 0) parts.Add($"{b} {Sign(x.B)}");
        if (x.Town != 0) parts.Add($"{town} {Sign(x.Town)}");
        if (x.Name != 0) parts.Add($"reputation {Sign(x.Name)}");
        if (x.Target != "") parts.Add($"{x.Target switch { "production" => "all works", "harvest" => "harvests", _ => "trade" }} {Sign((int)Math.Round((x.Factor - 1) * 100))}% for {(x.Weeks == 52 ? "a year" : x.Weeks == 78 ? "a year and a half" : x.Weeks == 104 ? "two years" : "three years")}");
        return new(x.Id, $"{Fill(x.Label, one?.People ?? "", two?.People ?? "", town)} ({(parts.Count == 0 ? "nothing else changes" : string.Join(", ", parts))})",
            sum < 0 && Math.Max(0, s.Treasury) < -sum ? FormattableString.Invariant($"The treasury needs {-sum:N0} akçe.") : null);
    }

    private void SettleLate(SimState s, LateAnswer x, string id)
    {
        s.AddTreasury(LateSum(s, x));
        s.Reputation = Math.Clamp(s.Reputation + x.Name, 0, 100);
        foreach (var (estate, points) in x.Felt) Feel(s, estate, points);
        if (x.Target == "") return;
        s.Modifiers.RemoveAll(m => m.Id == $"late_{id}");
        s.Modifiers.Add(new() { Id = $"late_{id}", Target = x.Target, Multiplier = x.Factor, ExpiresWeek = s.Week + x.Weeks });
    }
}
