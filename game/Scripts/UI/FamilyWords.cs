using Godot;
using Sim.Core;
using Sim.Politics;

namespace Victoria.UI;

/// English wording for the governor's household. The simulation keeps its own texts for the log.
public static class FamilyWords
{
    private static readonly Dictionary<string, (string Name, string Text, int Tone)> Traits = new()
    {
        ["zeki"] = ("Clever", "Marriage score +5; as governor, agenda 10% shorter.", 1),
        ["saglam"] = ("Hale", "Half as likely to fall ill.", 1),
        ["zayif"] = ("Frail", "Twice as likely to fall ill.", -1),
        ["cazibeli"] = ("Charming", "Marriage score +10.", 1),
        ["muttaki"] = ("Pious", "The city's clergy +1 while alive.", 0),
        ["tutumlu"] = ("Thrifty", "Family purse +200 a year.", 0),
        ["mirasyedi"] = ("Spendthrift", "Family purse −300 a year.", -1),
    };
    private static readonly Dictionary<string, string> Illnesses = new()
        { ["humma"] = "Fever", ["çiçek"] = "Smallpox", ["dizanteri"] = "Dysentery", ["zatürre"] = "Pneumonia", ["sıtma"] = "Malaria" };
    private static readonly Dictionary<string, (string Text, string A, string B)> Events = new()
    {
        ["hoca"] = ("The tutor says {0} is uncommonly bright.", "Hire a private tutor", "Let nature take its course"),
        ["kavga"] = ("{0} came home hurt from a fight in the street.", "Teach riding and the sword", "Send to prayer and lessons"),
        ["comertlik"] = ("{0} gave away a month's pocket money to the poor.", "Praise the kindness", "Teach the value of money"),
        ["borc"] = ("{0} has run up a debt in the market.", "Pay it and forget", "Let it be worked off"),
        ["hastalikli"] = ("{0} is often ill; the physician advises country air.", "Summers in the country", "Do nothing"),
    };
    private static readonly string[] Treatments = ["Home remedies & prayer", "The city physician", "A palace physician"];

    public static (string Name, string Text, int Tone) Trait(string id) => Traits.TryGetValue(id, out var t) ? t : (id, "", 0);
    public static string Illness(string name) => Illnesses.GetValueOrDefault(name, name);
    /// Drops the note in brackets: "Palace-trained (Enderun)" becomes "Palace-trained".
    public static string Clean(string text) => text.Split(" (")[0];
    public static string School(string background) => background switch
    {
        "enderun" => "palace school", "tuccar_ailesi" => "counting-house", "medrese" => "medrese",
        "sipahi" => "cavalry", "levent" => "the fleet", _ => Clean(Lexicon.GovernorName(background)),
    };
    public static string HouseOf(string estate) => estate switch
    {
        "yeniceri" => "a Janissary house", "ulema" => "an Ulema house", "tuccarlar" => "a merchant house", "loncalar" => "a guild house",
        "koyluler" => "a landed house", "frenk_konsolosluklari" => "a Frankish house", _ => $"a house of the {Lexicon.Estates.GetValueOrDefault(estate, "notables")}",
    };

    public static string LawTitle(string city) => Household.Law(city) switch
    {
        Household.Fraterna => "Inheritance by joint purse", Household.Equal => "Inheritance by equal shares", Household.Thirds => "Inheritance by the custom of London",
        Household.Zabt => "The estate returns to the emperor", Household.Brothers => "The sons divide the house", Household.Single => "One heir takes the house", _ => "Inheritance by Islamic shares",
    };
    public static string LawText(string city) => $"Law of {Lexicon.City(city).Name}: " + Household.Law(city) switch
    {
        Household.Fraterna => "the brothers keep one joint purse; the widow takes back an eighth as her dowry.",
        Household.Equal => "the widow keeps half; the children share the rest equally.",
        Household.Thirds => "a third to the widow, a third to the children; the last third, left by will, goes to the children too.",
        Household.Brothers => "the sons divide the house in equal parts and keep their mother; a daughter has had her share as dowry.",
        Household.Single => "one son takes the house with its name and its debts; the others live on what he gives them.",
        Household.Zabt => "an officer's estate returns to the emperor; the sons recover a quarter.",
        _ => "the widow takes an eighth; a son takes two shares to a daughter's one.",
    };

    /// A governor the player never named is called "İzmir Valisi (2.)" by the simulation.
    public static string Called(string name)
    {
        var at = name.IndexOf(" Valisi", StringComparison.Ordinal);
        if (at < 0) return name;
        var place = name[..at].Replace("İzmir", "Izmir").Replace("İstanbul", "Istanbul").Replace("Selanik", "Salonica").Replace("Venedik", "Venice").Replace("Londra", "London").Replace("Lizbon", "Lisbon").Replace("Sevilla", "Seville").Replace("İsfahan", "Isfahan");
        var count = new string(name[at..].Where(char.IsDigit).ToArray());
        return count switch { "" => $"the Governor of {place}", "2" => "the Second Governor", "3" => "the Third Governor", _ => $"Governor {count} of {place}" };
    }

    public static string Cap(string text) => text == "" ? text : char.ToUpperInvariant(text[0]) + text[1..];

    // ---- decisions -------------------------------------------------------------------------------

    private static string Kind(Prompt p) => p.Key.StartsWith("family:") ? p.Key.Split(':')[1] : p.Key.Split(':')[0];
    private static Growing? Grows(SimState s, Person who) => s.Household.Growing.FirstOrDefault(g => g.Person == who.Id);

    public static string Matter(SimState s, Prompt p, Person who) => Kind(p) switch
    {
        "ill" => $"Ill with {Illness(s.Household.Illnesses.First(i => i.Person == who.Id).Name).ToLowerInvariant()}",
        "suitors" => "Suitors", "bride" => "Seek a bride  ·  chance of acceptance", "grow" => "Growing up", "education" => "Choose an education", _ => p.Title,
    };

    public static string Hint(SimState s, Prompt p, Person who) => Kind(p) switch
    {
        "ill" => "Better care raises the chance of recovery.",
        "suitors" => $"The house you accept is tied to yours (+{Household.TieAmount}) and brings a gift. The others take offence (−{Household.DeclinePenalty}).",
        "bride" => $"The answer depends on your reputation, the gift, {Called(who.Name)}'s age and character. The gift is paid only if they accept.",
        "grow" => string.Format(Events[Grows(s, who)!.Event].Text, Called(who.Name)),
        "education" => "If he is governor one day, his background comes from this schooling.",
        _ => "",
    };

    /// Text, small note, the estate it concerns (for the portrait) and the chance of success (−1: none).
    public static (string Text, string Note, string Estate, double Chance) Option(SimState s, PromptOption o, Person who)
    {
        var c = o.Commands[0];
        var house = s.Household;
        switch (c.Target)
        {
            case "treat":
                var level = int.Parse(c.Choice.Split(':')[1]);
                var t = Household.Treatments[level];
                return (Treatments[level], t.Cost == 0 ? "Free" : $"{t.Cost:N0} akçe", "", who.Age(s.Year) < Household.AdultAge ? t.Child : t.Adult);
            case "accept":
                var suitor = house.Proposal!.Suitors.First(x => x.Estate == c.Choice);
                return ($"{suitor.Name}, {suitor.Age}", string.Join(" · ", new[] { Lexicon.Estate(suitor.Estate, s.Defs), $"gift {suitor.Gift:N0} akçe" }.Concat(suitor.Traits.Select(x => Trait(x).Name.ToLowerInvariant()))), suitor.Estate, -1);
            case "decline":
                return ("Turn them all away", $"Every house takes offence for {Household.DeclineWeeks / 52} years", "", -1);
            case "propose":
                var estate = c.Choice.Split(':')[1];
                return (Lexicon.Estate(estate, s.Defs), $"gift {c.Value:N0} akçe · tie +{Household.TieAmount}", estate, house.Acceptance(s, who, estate, (long)c.Value));
            case "raise":
                var e = Household.Events.First(x => x.Id == Grows(s, who)!.Event);
                var first = c.Choice.EndsWith(":A");
                var trait = first ? e.TraitA : e.TraitB;
                var gain = trait == "" ? "No change" : $"{Trait(trait).Name}: {char.ToLowerInvariant(Trait(trait).Text[0])}{Trait(trait).Text[1..]}";
                return (first ? Events[e.Id].A : Events[e.Id].B, first && e.CostA > 0 ? $"{e.CostA:N0} akçe · {gain}" : gain, "", -1);
            case "educate":
                var school = Lexicon.Governor.TryGetValue(c.Choice.Split(':')[1], out var g) ? g : (c.Choice, "");
                return (Clean(school.Item1), school.Item2, "", -1);
            case "heir":
                return ("Name as heir", "He takes the governor's seat with his own schooling and character", "", -1);
            default:
                return (o.Label, "", "", -1);
        }
    }

    public static string Confirm(PromptOption o) => o.Commands[0].Target switch
    {
        "treat" => "Begin the treatment", "accept" => "Give the hand", "decline" => "Send them away", "propose" => "Send the matchmaker",
        "raise" => "So be it", "educate" => "Send him to school", "heir" => "Name as heir", _ => "Confirm",
    };

    public static string Refusal(string blocker) =>
        blocker.Contains("kesesi") ? "The family purse is too small." : blocker.Contains("reddetti") ? "This house refused lately and must not be asked again so soon." : "Not possible now.";

    /// The card along the bottom of the screen: heading, one line, icon and whether it is a matter of life and death.
    public static (string Title, string Text, string Icon, bool Grave) Card(SimState s, Prompt p, Person? who) => Kind(p) switch
    {
        "ill" => ($"{Cap(Called(who!.Name))} is ill", $"{Matter(s, p, who)}: choose the treatment", "heart", true),
        "suitors" => ($"Suitors for {Called(who!.Name)}", $"{s.Household.Proposal!.Suitors.Count} {(s.Household.Proposal.Suitors.Count == 1 ? "house has" : "houses have")} asked", "hands", false),
        "bride" => ($"A bride for {Called(who!.Name)}", "Send a matchmaker to a house", "hands", false),
        "grow" => ($"{Cap(Called(who!.Name))} is growing up", $"{Events[Grows(s, who)!.Event].A}?", "book", false),
        "education" => ($"Schooling for {Called(who!.Name)}", "Choose his education", "book", false),
        "declare" => ("Yearly declaration", "State the family purse to Istanbul", "scales", false),
        "governor" => ("The seat is empty", "Choose the successor", "seal", true),
        _ => (p.Title, "", "scroll", false),
    };

    // ---- portraits -------------------------------------------------------------------------------

    /// The governor keeps his own face; the others get one that fits their sex, age and origin and never changes with the week.
    public static Texture2D Picture(SimState s, Person p)
    {
        if (p.Id == s.Household.Head) return Ui.Tex("Family/governor.png");
        var age = p.Age(s.Year);
        var kind = (p.Sex, age) switch
        {
            (_, < 4) => "infant", ("m", < 13) => "boy", ("f", < 13) => "girl",
            ("m", < 30) => "youth", ("f", < 30) => "maiden", ("m", < 55) => "man", ("f", < 55) => "woman", ("m", _) => "elder", _ => "matron",
        };
        for (var pick = p.Id % 3; pick > 0; pick--)
            if (ResourceLoader.Exists($"res://Art/UI/Family/{kind}{pick}.png")) return Ui.Tex($"Family/{kind}{pick}.png");
        return Ui.Tex($"Family/{kind}.png");
    }
}
