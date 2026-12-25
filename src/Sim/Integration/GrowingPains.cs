using Sim.Core;
using Sim.Politics;

namespace Sim.Integration;

// PerHead is paid once for every inhabitant; Weekly for every thousand of them, for good (below nothing it is income).
public sealed record Remedy(string Id, string Label, double PerHead, int Weekly = 0, string Target = "", double Factor = 1, int Reputation = 0, params (string Estate, int Points)[] Felt);
// Burden is what stays when nothing is done; Harm works on Target until somebody mends it.
public sealed record Pain(string Id, int People, string Title, string Text, string Burden, string Target, double Harm, int Shame, (string Estate, int Points)[] Left, Remedy[] Remedies);

// A town of three thousand is not run like one of twenty thousand. At ten sizes the city outgrows something it never had
// to think about: its streets, its water, its graveyard. The price grows with the people, so a rich city has something
// to spend on, and whatever is chosen stays. Doing nothing is free and leaves a burden that doubles after ten years and
// costs half as much again when it is mended late. Every remedy has a sequel of its own (Later), told by the Aftermath.
// The troubles are those of growing cities of the period; the sizes, prices and effects are game assumptions.
public sealed class GrowingPains
{
    public const int AnswerWeeks = 10, Rest = 60, OldAfter = 520, FirstWeek = 208;
    public const double LatePrice = 1.5;
    // Above this many people the city needs servants it never had: sweepers, clerks, watchmen, somebody who counts the wells.
    public const int ServedFrom = 10_000;
    public const double ServantsPerThousand = 150;

    public static readonly Pain[] All =
    [
        new("streets", 7_000, "Two carts cannot pass",
            "On Tuesday two carts met in the street of the coppersmiths. On Thursday they were still there. The streets were laid out for a town that could be crossed in the time of one prayer.",
            "Blocked streets", "trade", .97, 0, [("tuccarlar", -3), ("koyluler", 1)],
            [new("wide", "Pull down the front houses", 7, 0, "trade", 1.03, 0, ("tuccarlar", 4), ("koyluler", -5)),
             new("night", "Heavy carts only at night", 1.5, 8, "trade", 1.01, 0, ("ulema", 1), ("loncalar", -2), ("koyluler", -1))]),
        new("suburb", 8_500, "A second town outside the gate",
            "Nobody planned it. First came a well, then a tavern, then four hundred huts. The people there work in the city, sleep outside it, and belong to nobody.",
            "Huts nobody rules", "production", .97, 0, [("koyluler", -4), ("yeniceri", 1)],
            [new("walls", "Draw the wall around them", 8, 0, "corsair_defense", 1.08, 0, ("yeniceri", 4), ("koyluler", 3), ("tuccarlar", -3)),
             new("judge", "Give them a judge and a market of their own", 2, 14, "production", 1.02, 0, ("koyluler", 4), ("ulema", -2), ("loncalar", -2))]),
        new("water", 10_000, "The queue at the fountain",
            "The first women come to the fountain before the morning star. The last ones go home at noon with half a jar. Yesterday there was a knife in the queue.",
            "Thirsty quarters", "production", .97, 0, [("koyluler", -4), ("tuccarlar", 1)],
            [new("pipes", "Bring a second river into the city", 10, 0, "production", 1.03, 1, ("koyluler", 6), ("loncalar", 2), ("tuccarlar", -3)),
             new("sellers", "Sell the right to carry water", .5, -16, "", 1, -2, ("tuccarlar", 4), ("koyluler", -6))]),
        new("dead", 12_000, "No room for the dead",
            "The graveyard is full. The gravediggers have begun to dig where they dug before, and they do not talk about it at home.",
            "Shallow graves", "production", .98, -4, [("ulema", -4), ("tuccarlar", 1)],
            [new("field", "Buy a wide field outside the walls", 5, 0, "", 1, 3, ("koyluler", 3), ("ulema", -3)),
             new("vaults", "Build vaults, and let families pay for a place", 3, -10, "", 1, 0, ("ulema", 4), ("tuccarlar", 1), ("koyluler", -4))]),
        new("night", 14_000, "After the last bell",
            "After dark the city belongs to whoever owns the longest stick. The watch is forty men, as it was when everybody knew everybody.",
            "Dark streets", "trade", .97, 0, [("tuccarlar", -4), ("yeniceri", 1)],
            [new("lamps", "Four hundred lamps, and men to light them", 4, 22, "trade", 1.03, 0, ("tuccarlar", 4), ("koyluler", 2), ("yeniceri", -3)),
             new("guilds", "Let every guild guard its own street", .5, 0, "production", 1.01, 0, ("loncalar", 5), ("yeniceri", -5), ("koyluler", -1))]),
        new("bread", 16_000, "Four bells for one loaf",
            "Bread is baked where it was always baked, and people live where nobody ever lived. A woman from the new streets walks an hour for a loaf and stands for another three.",
            "Bread too far away", "production", .97, 0, [("koyluler", -5), ("loncalar", 2)],
            [new("ovens", "City ovens in every quarter", 8, 0, "production", 1.03, 0, ("koyluler", 6), ("loncalar", -5)),
             new("carts", "Pay the merchants to bring it to the door", 2, 26, "trade", 1.02, 0, ("tuccarlar", 5), ("koyluler", 2), ("loncalar", -3))]),
        new("children", 18_000, "Children who belong to nobody",
            "They sleep in the lime kilns, because lime stays warm. Someone counted them last winter and came to six hundred. He counted again in spring, and there were fewer.",
            "Children in the kilns", "production", .98, -5, [("ulema", -4), ("koyluler", -2), ("tuccarlar", 1)],
            [new("house", "A house, a bed and a teacher", 7, 20, "production", 1.02, 4, ("ulema", 4), ("koyluler", 4), ("tuccarlar", -4)),
             new("bind", "Give each one to a master until he is twenty", 1, 0, "production", 1.03, -3, ("loncalar", 6), ("koyluler", -4), ("ulema", -3))]),
        new("courts", 20_000, "The case of the third grandson",
            "A man won his case today. His grandfather brought it. There is one court for twenty thousand people, and the judge has gone blind over the papers.",
            "Justice that never comes", "trade", .97, 0, [("ulema", 2), ("tuccarlar", -4), ("koyluler", -2)],
            [new("four", "Four courts, and a clerk in each who can read", 6, 24, "trade", 1.03, 2, ("tuccarlar", 4), ("koyluler", 3), ("yeniceri", -4)),
             new("own", "Let every estate judge its own people", .5, 0, "trade", 1.01, -2, ("tuccarlar", 4), ("loncalar", 4), ("ulema", -7), ("koyluler", -3))]),
        new("wood", 22_000, "The last tree on the hill",
            "Old people remember a forest where you now see stones. The city burns a hill every winter, and there are no more hills. When it rains, the hill comes into the fields.",
            "Bare hills", "harvest", .96, 0, [("koyluler", -4), ("loncalar", 2)],
            [new("plant", "Plant it again and hang nobody's axe there", 6, 0, "harvest", 1.04, 0, ("koyluler", 4), ("ulema", 1), ("loncalar", -5)),
             new("ships", "Bring wood from over the horizon", 3, 30, "production", 1.03, 0, ("tuccarlar", 5), ("loncalar", 3), ("koyluler", -3))]),
        new("halves", 24_000, "One name for two cities",
            "People in the new quarters say \"I am going to the city\" when they walk over the old ditch. They have their own songs, their own saint and their own opinion of you.",
            "A city in two halves", "trade", .97, -5, [("yeniceri", 2), ("koyluler", -4), ("loncalar", -2)],
            [new("hall", "One great hall on the ditch, with doors on both sides", 11, 0, "trade", 1.03, 5, ("koyluler", 5), ("ulema", 2), ("tuccarlar", -4)),
             new("split", "Two councils under one governor", 2, 34, "production", 1.03, 0, ("koyluler", 4), ("loncalar", 3), ("yeniceri", -5), ("ulema", -2))]),
    ];
    public static Pain Of(string id) => All.First(p => p.Id == id);

    // What came of each remedy, years later. Asked by the Aftermath in its own time.
    private static Func<SimState, bool> Did(string pain, string remedy) => s => s.Pains.Answers.GetValueOrDefault(pain) == remedy;
    public static readonly Sequel[] Later =
    [
        new("streets_wide", Did("streets", "wide"), "The straight street", "The new street is so straight that you can see the harbour from the prison. Rich families want to live on it. Those whose houses you pulled down live behind it now, and ask who the street is for.",
            [new("rich", "Sell the best corners", 9_000, 0, Felt: [("tuccarlar", 4), ("koyluler", -5)]), new("shops", "Small shops on the ground floor, by law", 0, 1, 0, "production", 1.01, [("loncalar", 5), ("tuccarlar", -4)]), new("trees", "Plant trees and say nothing", -3_000, 2, Felt: [("koyluler", 3), ("tuccarlar", -1)])]),
        new("streets_night", Did("streets", "night"), "Nobody sleeps any more", "Iron wheels on stone, from the last prayer to the first. A baker has thrown a loaf at a carter, and then an oven door.",
            [new("wool", "Straw on the streets, every evening", -5_000, 0, Felt: [("koyluler", 4), ("tuccarlar", -1)]), new("day", "Give them two hours of the day back", 0, 0, 0, "trade", 1.01, [("tuccarlar", 3), ("loncalar", -3)]), new("loaf", "Fine the baker", 0, -1, Felt: [("tuccarlar", 2), ("loncalar", -4)])]),
        new("suburb_walls", Did("suburb", "walls"), "The inside of the new wall", "The huts are inside now, and rent is paid inside. Those who built them have been sold together with their floors, and a third town is growing outside the new gate.",
            [new("rent", "No rent may rise for ten years", 0, 2, Felt: [("koyluler", 5), ("tuccarlar", -6)]), new("buy", "Buy the ground and give it to them", -11_000, 4, 0, "production", 1.02, [("koyluler", 7), ("tuccarlar", -2)]), new("market", "A wall keeps people out, not prices", 0, -2, Felt: [("tuccarlar", 4), ("koyluler", -5)])]),
        new("suburb_judge", Did("suburb", "judge"), "The market that is cheaper", "In the market outside the gate everything costs one coin less, because nobody there pays the guild. Now the city goes shopping there, and the guild comes to you.",
            [new("same", "The same dues on both sides of the gate", 8_000, 0, Felt: [("loncalar", 5), ("koyluler", -4)]), new("open", "Then the guild must become cheaper", 0, 0, 0, "trade", 1.02, [("koyluler", 4), ("tuccarlar", 2), ("loncalar", -6)]), new("wink", "Look the other way", 0, -1, Felt: [("koyluler", 2), ("loncalar", -3)])]),
        new("water_pipes", Did("water", "pipes"), "The river that is missing", "You brought a river into the city. In three villages it is not there any more. An old miller has carried his millstone to your door and sat down on it.",
            [new("pay", "Pay for every dry mill", -9_000, 2, Felt: [("koyluler", 5), ("tuccarlar", -2)]), new("share", "Give them the river on Fridays", 0, 1, 0, "harvest", 1.02, [("koyluler", 3), ("loncalar", -4)]), new("stone", "Ask him to take his stone home", 0, -3, 0, "harvest", .98, [("loncalar", 2), ("koyluler", -5)])]),
        new("water_sellers", Did("water", "sellers"), "The price of a jar", "There are two families left who sell water. They are cousins. In August a jar costs what a loaf costs, and people drink from the ditch again.",
            [new("price", "Write the price on every fountain", 0, 2, Felt: [("koyluler", 5), ("tuccarlar", -5)]), new("take", "Buy the right back and open the pipes", -14_000, 4, 0, "production", 1.02, [("koyluler", 7), ("tuccarlar", -3)]), new("part", "Ask the cousins for a part of it", 10_000, -5, Felt: [("yeniceri", 2), ("koyluler", -7)])]),
        new("dead_field", Did("dead", "field"), "The road of the dead", "To the new graveyard it is an hour on foot. The poor carry their dead there at night, because by day it costs them half a day's pay.",
            [new("carts", "The city sends the cart", -5_000, 3, Felt: [("koyluler", 5), ("ulema", 1), ("tuccarlar", -1)]), new("feast", "One day in the month nobody works", 0, 2, 0, "production", .99, [("ulema", 5), ("koyluler", 3), ("tuccarlar", -4)]), new("night", "It is peaceful at night", 0, -2, Felt: [("tuccarlar", 1), ("koyluler", -3)])]),
        new("dead_vaults", Did("dead", "vaults"), "The third year unpaid", "Whoever stops paying for a place in the vaults is asked to take his father home. It happened on Monday, in front of a wedding.",
            [new("free", "Whoever lies there stays there", -6_000, 4, Felt: [("koyluler", 5), ("ulema", 2), ("tuccarlar", -2)]), new("poor", "One vault for those who cannot pay", 0, 1, Felt: [("koyluler", 3), ("ulema", -2)]), new("rule", "A rule is a rule", 7_000, -5, Felt: [("tuccarlar", 2), ("koyluler", -6), ("ulema", -2)])]),
        new("night_lamps", Did("night", "lamps"), "What the light shows", "The lamps burn until dawn, and the workshops have noticed. Some of them now work until dawn as well.",
            [new("bell", "At the tenth bell every shop is dark", 0, 2, Felt: [("koyluler", 4), ("ulema", 3), ("tuccarlar", -4)]), new("work", "Light is for working", 0, -2, 0, "production", 1.03, [("tuccarlar", 5), ("loncalar", -2), ("koyluler", -5)]), new("oil", "Let the workshops pay for the oil", 6_000, 0, Felt: [("koyluler", 1), ("loncalar", -4)])]),
        new("night_guilds", Did("night", "guilds"), "The butchers' war", "The butchers guard the street of the butchers. Since Sunday they also guard the street of the bakers, and the bakers are in bed with bandages.",
            [new("watch", "A real watch after all", -9_000, 1, 0, "trade", 1.02, [("yeniceri", 6), ("loncalar", -4)]), new("peace", "Make both masters dance at one wedding", 0, 1, Felt: [("ulema", 2), ("loncalar", 2), ("yeniceri", -3)]), new("strong", "At least somebody is on guard", 0, -3, Felt: [("loncalar", 2), ("koyluler", -4)])]),
        new("bread_ovens", Did("bread", "ovens"), "The bakers' last batch", "Bread from the city's ovens is cheap and not very good. Bread from the bakers is good, and nobody buys it. This morning they gave it away, with black ribbons round it.",
            [new("master", "Make the bakers masters of the ovens", 0, 0, 0, "production", 1.02, [("loncalar", 7), ("koyluler", -2)]), new("cakes", "Leave them the white bread and the feasts", 0, 1, Felt: [("loncalar", 3), ("ulema", -2)]), new("cheap", "Cheap is what people eat", 0, -1, Felt: [("koyluler", 3), ("loncalar", -6)])]),
        new("bread_carts", Did("bread", "carts"), "The cart that did not come", "On market day no bread cart came to the new streets. The merchants say it was the axle. It was also the day on which the price of flour was talked over.",
            [new("break", "Break the contract and buy carts", -10_000, 2, Felt: [("koyluler", 5), ("tuccarlar", -6)]), new("raise", "Pay them more", -6_000, 0, 0, "trade", 1.01, [("tuccarlar", 5), ("koyluler", -2)]), new("axle", "Believe in the axle", 0, -4, Felt: [("tuccarlar", 2), ("koyluler", -5)])]),
        new("children_house", Did("children", "house"), "The girl who corrected the judge", "A girl from the children's house has read a contract in court and found the mistake in it. The judge is offended, the merchants want to hire her, and she wants to be a judge.",
            [new("clerk", "She shall be a clerk of the court", 0, 3, 2, "trade", 1.02, [("tuccarlar", 4), ("koyluler", 3), ("ulema", -5)]), new("teach", "She shall teach the others", 0, 2, 0, "production", 1.02, [("koyluler", 3), ("ulema", -1)]), new("quiet", "Find her a quiet place", 0, -3, Felt: [("ulema", 3), ("koyluler", -4)])]),
        new("children_bind", Did("children", "bind"), "Twenty years old, more or less", "The children who were given to masters are grown men now. Nobody wrote down how old they were. By their masters' count not one of them has turned twenty.",
            [new("free", "Whoever has a beard is twenty", 0, 4, Felt: [("koyluler", 6), ("loncalar", -6)]), new("wage", "They may stay, for a full wage", 0, 1, 0, "production", 1.01, [("koyluler", 3), ("loncalar", -3)]), new("count", "The masters will know", 0, -5, Felt: [("loncalar", 4), ("ulema", -3), ("koyluler", -5)])]),
        new("courts_four", Did("courts", "four"), "Judged four times", "The dyers lost their case in the first court, the second and the third. In the fourth they won. Now everybody goes to the fourth court.",
            [new("high", "One high court above the four", -10_000, 3, 0, "trade", 1.02, [("ulema", 4), ("tuccarlar", 2), ("koyluler", -2)]), new("quarter", "Everybody to the court of his own quarter", 0, 1, Felt: [("koyluler", 2), ("tuccarlar", -3)]), new("fees", "Let the winner pay a fee", 11_000, -4, Felt: [("yeniceri", 2), ("koyluler", -4), ("ulema", -3)])]),
        new("courts_own", Did("courts", "own"), "A merchant has killed a porter", "Everybody saw it. The merchants' own court has heard the case and fined him two barrels of oil, to be paid to the merchants.",
            [new("yours", "Bring him before you", 0, 6, 0, "trade", .98, [("koyluler", 7), ("ulema", 4), ("tuccarlar", -8)]), new("widow", "Pay the widow from the treasury", -4_000, 0, Felt: [("koyluler", 2), ("ulema", -3)]), new("oil", "Their court, their law", 0, -7, Felt: [("tuccarlar", 4), ("koyluler", -8)])]),
        new("wood_plant", Did("wood", "plant"), "Smoke in the young forest", "The trees are as high as a child. Every night somebody cuts the ones at the edge. Last night the foresters caught him. He is a widower, and his house has been cold since November.",
            [new("dead", "Dead wood belongs to the poor", 0, 3, Felt: [("koyluler", 5), ("yeniceri", -2)]), new("guard", "More foresters", -5_000, 0, 0, "harvest", 1.02, [("yeniceri", 3), ("koyluler", -4)]), new("example", "Make an example of him", 0, -4, 0, "harvest", 1.01, [("yeniceri", 2), ("koyluler", -7), ("ulema", -2)])]),
        new("wood_ships", Did("wood", "ships"), "Whose forest is it?", "The wood comes from over the horizon, and now you know what is there. An envoy has laid a stump on your table. He counted its rings for you. There were three hundred.",
            [new("less", "Buy half and burn less", 0, 2, 5, "production", .98, [("ulema", 2), ("loncalar", -4)]), new("pay", "Pay for the planting there", -9_000, 1, 6, Felt: [("frenk_konsolosluklari", 4), ("tuccarlar", -2)]), new("other", "There are other horizons", 0, -1, -6, "production", 1.01, [("tuccarlar", 4), ("frenk_konsolosluklari", -5)])]),
        new("halves_hall", Did("halves", "hall"), "Two doors, two queues", "The great hall has a door to the old city and a door to the new one. It is a fine hall. In five years nobody has gone in by one door and out by the other.",
            [new("wall", "Brick up both and open one in the middle", -7_000, 4, Felt: [("koyluler", 4), ("ulema", 2), ("tuccarlar", -2)]), new("feast", "A feast on the day of nobody's saint", -3_000, 2, Felt: [("koyluler", 3), ("ulema", -4)]), new("doors", "Leave the doors to the people", 0, -1, Felt: [("yeniceri", 1), ("koyluler", -2)])]),
        new("halves_split", Did("halves", "split"), "The other council has written", "The second council thanks you for your trust. It has looked at its books, finds that it pays more than it gets, and would like a governor of its own.",
            [new("purse", "Give it a purse of its own", -12_000, 2, 0, "production", 1.03, [("koyluler", 6), ("yeniceri", -4)]), new("men", "Put your own men into it", 0, -3, Felt: [("yeniceri", 5), ("koyluler", -6)]), new("read", "Thank them for the letter", 0, -1, Felt: [("koyluler", -3), ("ulema", 1)])]),
    ];

    // The pain and what was answered; "leave" is a burden.
    public Dictionary<string, string> Answers { get; set; } = [];
    // The week in which a burden was taken up.
    public Dictionary<string, int> Since { get; set; } = [];
    public string Asking { get; set; } = "";
    public int Deadline { get; set; }
    public int Next { get; set; }
    public bool ServantsTold { get; set; }

    public bool Pending(SimState s) => s.Works.Enabled && !s.GameOver && Asking != "";
    public IEnumerable<Pain> Burdens => All.Where(p => Answers.GetValueOrDefault(p.Id) == "leave");
    public bool Old(int week, string id) => Answers.GetValueOrDefault(id) == "leave" && week - Since.GetValueOrDefault(id, week) >= OldAfter;
    private Remedy? Taken(Pain p) => p.Remedies.FirstOrDefault(r => r.Id == Answers.GetValueOrDefault(p.Id));

    public double Factor(int week, string target)
    {
        if (Answers.Count == 0) return 1;
        var value = 1.0;
        foreach (var p in All)
            if (Taken(p) is { } r) value *= r.Target == target ? r.Factor : 1;
            else if (p.Target == target && Answers.ContainsKey(p.Id)) value *= Old(week, p.Id) ? p.Harm * p.Harm : p.Harm;
        return value;
    }

    public static double Servants(SimState s) => Math.Max(0, s.Population - ServedFrom) / 1_000.0 * ServantsPerThousand;
    // What the remedies cost or bring every week.
    public double Upkeep(SimState s) => Answers.Count == 0 ? 0 : All.Sum(p => Taken(p)?.Weekly ?? 0) * s.Population / 1_000.0;
    public double Weekly(SimState s) => Servants(s) + Upkeep(s);
    public Pain? Coming => All.FirstOrDefault(p => !Answers.ContainsKey(p.Id));

    // Those who live with it do not forget it.
    public int Opinion(SimState s, string estate) => estate != s.Works.Local("koyluler") ? 0 : -Burdens.Sum(p => Old(s.Week, p.Id) ? 2 : 1);

    private static long Round(double sum) => (long)Math.Round(sum / 500) * 500;
    public static long Cost(SimState s, Remedy r) => Round(r.PerHead * s.Population);
    public static long MendCost(SimState s, Pain p) => Round(p.Remedies[0].PerHead * s.Population * LatePrice);

    private static string Word(string target) => target switch { "harvest" => "harvests", "trade" => "trade", "production" => "workshops", _ => "defence at sea" };
    private static string Move(string target, double factor) => $"{Word(target)} {(factor < 1 ? "−" : "+")}{Math.Abs(factor - 1) * 100:0}% for good";
    private static string Terms(SimState s, Remedy r, long cost)
    {
        var list = new List<string> { FormattableString.Invariant($"{cost:N0} akçe to pay") };
        if (r.Weekly != 0) list.Add(FormattableString.Invariant($"{Math.Abs(r.Weekly * s.Population / 1_000.0):0} akçe {(r.Weekly > 0 ? "every week after that" : "a week comes in")}"));
        if (r.Target != "") list.Add(Move(r.Target, r.Factor));
        if (r.Reputation != 0) list.Add($"reputation {(r.Reputation < 0 ? "−" : "+")}{Math.Abs(r.Reputation)}");
        return string.Join(", ", list);
    }
    public static string Harm(Pain p, bool old = false) => $"{Word(p.Target)} −{(1 - (old ? p.Harm * p.Harm : p.Harm)) * 100:0}%";

    public CoffersAnswer[] Offers(SimState s)
    {
        if (!Pending(s)) return [];
        var p = Of(Asking);
        return
        [
            .. p.Remedies.Select(r => new CoffersAnswer(r.Id, $"{r.Label} ({Terms(s, r, Cost(s, r))})", Short(s, Cost(s, r)))),
            new("leave", $"Leave it as it is ({Harm(p)}{(p.Shame != 0 ? $", reputation −{-p.Shame}" : "")}. It doubles after ten years. Mending it later costs half as much again)", null),
        ];
    }
    private static string? Short(SimState s, long cost) => Math.Max(0, s.Treasury) < cost ? FormattableString.Invariant($"The treasury needs {cost:N0} akçe.") : null;

    public string? Blocker(SimState s, string id, string choice)
    {
        if (!s.Works.Enabled || s.GameOver || All.FirstOrDefault(p => p.Id == id) is not { } p) return "Unknown trouble.";
        if (Asking == id) return Offers(s).FirstOrDefault(o => o.Id == choice) is { } offer ? offer.Blocker : "Unknown answer.";
        return choice != "mend" || Answers.GetValueOrDefault(id) != "leave" ? "Nobody is waiting for this answer." : Short(s, MendCost(s, p));
    }

    public void Act(SimState s, string id, string choice)
    {
        if (Blocker(s, id, choice) is { } why) throw new InvalidOperationException(why);
        var p = Of(id);
        if (choice == "leave") { Answers[id] = choice; Since[id] = s.Week; Fame(s, p.Shame); }
        else
        {
            var r = choice == "mend" ? p.Remedies[0] : p.Remedies.First(x => x.Id == choice);
            s.AddTreasury(-(choice == "mend" ? MendCost(s, p) : Cost(s, r)));
            Answers[id] = r.Id;
            Since.Remove(id);
            Fame(s, r.Reputation);
        }
        if (Asking == id) (Asking, Deadline, Next) = ("", 0, s.Week + Rest);
    }
    private static void Fame(SimState s, int points) => s.Reputation = Math.Clamp(s.Reputation + points, 0, 100);

    public static (string, int)[] Heard(string id, string choice) => All.FirstOrDefault(p => p.Id == id) is not { } p ? [] : choice switch
    {
        "leave" => p.Left, "mend" => p.Remedies[0].Felt, _ => p.Remedies.FirstOrDefault(r => r.Id == choice)?.Felt ?? [],
    };

    public void Step(SimState s)
    {
        if (!s.Works.Enabled || s.GameOver) return;
        if (Weekly(s) is not 0 and var due) if (due > 0) FiscalObligations.Pay(s, "quarters", due); else s.AddTreasury(-due);
        if (!ServantsTold && s.Population > ServedFrom)
        {
            ServantsTold = true;
            s.Notify(FormattableString.Invariant($"The city has more than {ServedFrom:N0} people. From now on it needs more servants: {ServantsPerThousand:0} akçe a week for every thousand above that."));
        }
        foreach (var p in Burdens.Where(p => s.Week + 1 - Since.GetValueOrDefault(p.Id, s.Week) == OldAfter))
            s.Notify($"{p.Burden}: ten years, and nobody has done anything. The harm has doubled ({Harm(p, true)}).");
        if (Asking != "")
        {
            if (s.Week + 1 < Deadline) return;
            var command = new PlayerCommand("pain", Asking, Choice: "leave");
            Act(s, Asking, "leave");
            s.Echo.Hear(s, command);
            s.Notify("You gave no answer, and everything stayed as it was.");
            return;
        }
        if (s.Week < Math.Max(Next, s.Works.Began + FirstWeek)) return;
        if (Coming is not { } next || s.Population < next.People) return;
        (Asking, Deadline) = (next.Id, s.Week + 1 + AnswerWeeks);
        s.Notify(FormattableString.Invariant($"The city has {s.Population:N0} people. {next.Title}."));
    }
}
