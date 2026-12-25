using Sim.Politics;

namespace Victoria.UI;

/// What a kind of card is about, said once when the first of its kind arrives, and what happens to
/// each kind when the governor does not answer. The second line stands on every card.
public static class FirstWords
{
    private static readonly Dictionary<string, string> Lessons = new()
    {
        ["divan"] = "From now on a matter of the city comes to your table every few months. Each answer costs something and pleases somebody. You may always say not now.",
        ["rumour"] = "Talk goes round when people are uneasy. While it lives, the estates that believe it like you a little less.",
        ["declare"] = "You have a purse of your own beside the city's treasury. Inspectors from Istanbul compare the two.",
        ["abroad-dispute"] = "Foreign countries quarrel in your streets. Whoever you side with sells to you sooner, and the other one later.",
        ["works-claim"] = "Whoever paid for your buildings comes back for a price. What you grant here is granted for good.",
        ["works-demand"] = "Workers whose life gets worse grow angry. Then they gather and ask for a law.",
        ["rival-town"] = "Other cities want the same goods and the same ships. When one is in trouble or bold, you may help, harm or ignore it.",
        ["works-year"] = "Once a year you see how the city has done, and you choose what the next year is for.",
        ["works-path"] = "This is the largest choice of your term. It decides which trade the city is known for.",
        ["asylum"] = "People driven out of other countries look for a new home. They bring hands and skill, and sometimes the anger of those they fled.",
        ["community"] = "The communities of the city have rights of their own. One of them now asks for more.",
        ["court"] = "Foreign rulers decide things that reach your harbour. You may pay to be heard, or let them decide without you.",
        ["lawsuit"] = "Two estates claim the same property. A judge is slow and fair. Your own word is quick, and it costs you your name.",
        ["coffers"] = "A treasury that is seen to be full draws visitors. What you answer is remembered.",
        ["straits"] = "A city that cannot pay does not fall in one day. You choose who loses first. What you sell is gone, and the next empty year finds you poorer.",
        ["loan-due"] = "Every debt has its day. What you cannot pay in coin you pay in workshops, rights or seats, and those do not come back.",
        ["age"] = "The world changes, and the city has to live in it. Each age asks one thing of you. What you make of it stays when the age is over.",
        ["term"] = "Every three years you answer for one promise. Choose the one your city can keep. When their patience is gone, so is your office.",
        ["mastery"] = "When a field holds nothing new, the city can found a school of its own and become known for one thing. What it does not choose is gone for good.",
        ["cabinet"] = "Whoever sits in your cabinet governs with you. A shared table quarrels, one estate alone grows hungry, and a governor alone makes everybody nervous.",
        ["aftermath"] = "Old decisions and new times bring questions like this. Each is asked once, and the answer stays for good.",
        ["dues"] = "Every city has money that no other city has. It comes every season or all at once, and somebody always pays for it.",
        ["ground"] = "Every city stands on something that must be kept up. The bill comes each autumn and grows with your harvest. What you neglect is quick to spoil and slow to mend.",
        ["danger"] = "A danger announces itself some weeks ahead. What you do now decides how hard it strikes.",
        ["intel"] = "Rivals learn what your agents do, and your trade earns less while it lasts.",
        ["society"] = "An estate that feels crushed begins to meet in secret. The longer it lasts, the stronger it grows.",
        ["plot"] = "Those who are tired of you may complain to Istanbul together. If they are believed, your standing falls.",
        ["bribe"] = "An estate offers money to your own purse. It is the city that pays for it, and it may come to light.",
        ["petition"] = "A neighbourhood asks for help. A promise you do not keep is worse than none.",
        ["centre"] = "Two districts that were not heard went over your head to Istanbul.",
        ["fine"] = "Istanbul sends inspectors now and then. They look at the books and at what you declared.",
        ["great-crack"] = "Great works take years, and stone does not always hold.",
        ["autonomy"] = "An estate that has grown strong wants to rule its own affairs.",
        ["meddle"] = "Foreign powers pay people in your city to make trouble for you.",
        ["accession"] = "With a new ruler every old privilege has to be confirmed again.",
        ["abroad-call"] = "A sworn friend is a friend in war too. That was the price of the treaty.",
        ["standing"] = "You left some letters to a clerk. He answers them all, and now and then he answers one for himself.",
        ["shops"] = "One trade of the city now earns a fortune. Whoever used to live from it wants it back. Letting it or selling cheaply is for good. Keeping it brings the most money at first, and less every year.",
        ["outskirts"] = "Three times in a century the city is large enough for a whole new quarter. It takes three years, much money and full yards, and it can never be pulled down again.",
        ["pain"] = "The city has outgrown something. What you choose stays, and the price grows with every new inhabitant. What you leave lies on the Affairs page and gets worse.",
        ["holding"] = "What you own in another country lies in a land you do not rule. Letters about it come every year or two, and what they change stays changed.",
        ["holding-threat"] = "A share abroad is as safe as your name there. When the ruler stops liking the city, he takes it and pays nothing.",
    };

    /// Null when this kind needs no introduction.
    public static string? Of(string kind) => Lessons.GetValueOrDefault(kind);

    /// What silence means, in the words that follow "If you do not answer, ".
    public static string Silence(Prompt p) => p.Key.Split(':')[0] switch
    {
        "divan" or "rumour" => "nothing is lost",
        "works-claim" => "they take what they ask for, for good",
        "works-year" => "the year passes without a plan",
        "works-demand" => "they lay down their tools",
        "abroad-dispute" when p.Key.Contains(":duty:") => "it counts as a refusal",
        "abroad-dispute" => "you stay out of it",
        "abroad-call" => "the treaty is broken",
        "standing" => "the clerk goes on as before",
        "shops" => "the city keeps the trade as it is",
        "outskirts" => "the ground stays empty, and the builders come back in two years",
        "pain" => "everything stays as it is, and the harm with it",
        "holding" => "the last answer is taken",
        "holding-threat" => "the ruler takes your share",
        "asylum" => "they are turned away",
        "bribe" or "community" or "autonomy" or "coffers" => "it counts as a refusal",
        "declare" => "it counts as declaring too little",
        "society" => "it counts as looking away",
        "aftermath" => "the city finds its own way, and the treasury pays nothing",
        "straits" => "nothing is paid, and everybody hears of it (reputation −2)",
        "loan-due" => "they take the money, or else what was pledged, or else a right",
        "age" => p.Key.Contains(":turn:") ? "everything stays as it is" : "the city takes the way that costs least",
        "term" => p.Key.Contains(":half:") ? "nothing changes" : "they choose the first wish for you",
        "mastery" => p.Key.Contains(":found:") ? "they wait on the council page" : "the last answer that costs no akçe is taken",
        "cabinet" => p.Key.Contains(":shared:") ? "they go on quarrelling, and the work is slow" : p.Key.Contains(":own:") ? "the letter goes to Istanbul (reputation −4)" : "it counts as a refusal",
        "dues" => "it stays as custom has it",
        "ground" => "nothing is mended this year",
        "danger" => "it finds you unprepared",
        "great-crack" => "the masters plaster over it",
        "fine" => "your name cannot recover until it is paid",
        "crisis" => "you stay neutral",
        "intel" => "the leak goes on until it dries up",
        "petition" => "the neighbourhood feels unheard",
        "centre" => "Istanbul reprimands you",
        "accession" => "the privileges lapse",
        "rival-town" => "you let it pass",
        "lawsuit" => "the judge decides",
        "plot" => "the complaint goes on its way",
        "court" => "they decide without you",
        _ => "",
    };
}
