using Godot;
using Sim.Integration;
using Victoria.UI;

namespace Victoria;

// Why the governor's reputation moved, and how far it is from the line below which he is sent home.
public partial class Main
{
    private const int YearWeeks = 52, NamesShown = 8, NamesInTip = 5;

    /// What a cause of the book is called on the screen. Commands carry their type and target, weekly systems their own name.
    private string CauseName(string cause)
    {
        var parts = cause.Split(':');
        return state.Works.Say(parts[0] switch
        {
            "remittance" or "obligations" => "the yearly money for the capital", "arrears" => "unpaid wages and bills at the review", "interest" => "unpaid interest",
            "fade" => "people get used to you", "ovens" => "the sultan looks at the bread", "luxury" => "fine goods in daily use", "law" when parts.Length == 1 => "a law the council threw out",
            "strike" => "a strike nobody answered", "Care" => "a council with nothing to do", "neglect" => "a year without orders in a hungry city", "task" => "tasks of the first years", "goal" => "goals you reached",
            "complaint" => $"complaints of the {Lexicon.Estate(parts[1], state.Defs).ToLowerInvariant()} to the capital",
            "Terms" => "promises to the capital", "term" => "how you bargained over a promise", "Governor" => "your own character", "governor" => "choices in your life",
            "Petitions" or "petition" or "petition_centre" => "complaints of the quarters", "Rumours" or "rumour" => "rumours about you", "Chains" or "chain" => "how a story ended",
            "Abroad" or "abroad" when parts.Length == 1 || parts[1] == "" => "what you did abroad", "abroad" => $"your dealings with {Sim.Trade.ForeignMarkets.Countries.FirstOrDefault(c => c.Id == parts[1])?.Name ?? "other countries"}",
            "Dangers" or "danger" => "dangers that struck the city", "Straits" or "straits" => "how you got out of debt", "Dues" or "dues" => "how you raise the city's own money",
            "Loans" or "lender" => "debts to the estates", "Ministries" or "ministry" => "the cabinet", "Ages" or "age" => "how you met the times", "Masters" or "mastery" => "the schools of the city",
            "Aftermath" or "aftermath" => "what you made of old decisions", "Pains" or "pain" => "how you met the growing of the city", "Outskirts" or "outskirts" => "the quarters outside the walls",
            "Shops" or "shops" => "who runs the city's trades", "Standing" or "standing" => "letters left to a clerk", "Cases" or "case" => "how you judged", "Coffers" or "coffers" => "who got money from you",
            "Bribes" or "bribe" => "bribes", "Offices" or "office" => "sold and bought offices", "Interests" or "interest_declare" => "your own interests", "Society" or "society" => "the secret society",
            "Law" or "lawsuit" => "lawsuits", "League" or "league" => "the league of cities", "Intel" or "intel" => "spies in the city", "Asylum" or "asylum" => "people who sought shelter",
            "Vacuum" or "vacuum" => "weeks without a government", "Charters" or "charter" => "the rights of the city", "Plots" or "plot" => "plots against you", "Crisis" or "crisis" => "a crisis left alone",
            "Pledge" or "pledge" => "your public pledge", "Agents" or "agent" => "your agents", "Divan" or "divan" => "the provincial council", "Meddling" or "meddle" => "foreign hands in the city",
            "Dynasty" => "the marriages of your house", "Autonomy" or "autonomy" => "the freedom of the city", "Works" or "law" => "the streets and the council", "Relief" => "hungry quarters",
            "Steward" or "steward" => "your promises to the estates", "WarFinance" or "WarDebt" or "war_finance" => "the money for the war", "War" or "war" or "war_event" => "the war", "rival" => "what you did to other cities",
            "events" or "event_option" => "events", "provisioning" => "grain for the capital", "term_credit" => "loans not paid back", "taxes" => "the tax farmers", "fairs" => "debts from the fairs",
            "modifier" => "inspections of your books", "year_plan" => "your plans for the year", "family" or "dynasty" => "your family", "court" or "court_lobby" => "what you did at court", "Focus" or "focus" => "the way your city took", "focus_option" => "the way your city took",
            _ => "other decisions of yours",
        });
    }

    /// Causes with the same name on the screen are one line.
    private (string Name, double Sum)[] NameCauses(int weeks) => [.. state.Names.Causes(state.Week, weeks).GroupBy(c => CauseName(c.Cause)).Select(g => (g.Key, g.Sum(c => c.Sum)))
        .Where(c => Math.Abs(c.Item2) >= .5).OrderByDescending(c => Math.Abs(c.Item2))];

    private static string Points(double sum) => $"{sum:+0;−0;0}";

    private string NameTip()
    {
        var text = $"Reputation · below {NameBook.Review:0} at a review you are sent home, below {NameBook.Dismissed:0} at once\nNext review in {WeeksText(NameBook.ToReview(state))}";
        var causes = NameCauses(YearWeeks);
        return causes.Length == 0 ? text : $"{text}\n\nWhat moved it in the last year:\n" + string.Join("\n", causes.Take(NamesInTip).Select(c => $"{Points(c.Sum)}  {c.Name}"));
    }

    private static string WeeksText(int weeks) => weeks == 1 ? "1 week" : $"{weeks} weeks";

    /// Reputation on the Politics page: the line of dismissal, the next review and what moved it in the last year.
    private void RefreshNames()
    {
        politicsPage.Add(new Fact("Reputation", $"{state.Reputation:0}", NameBook.AtRisk(state) ? Ui.Red : Ui.GoldLight));
        politicsPage.Add(new Fact("Next review", WeeksText(NameBook.ToReview(state))));
        politicsPage.Add(new Fact("Needed at the review", $"{NameBook.Review:0}"));
        var causes = NameCauses(YearWeeks);
        Line(politicsPage, "What moved your name in the last year", 18, "AB", Ui.GoldLight);
        if (causes.Length == 0) Line(politicsPage, "Nothing worth telling has happened to it yet.", 14);
        foreach (var (name, sum) in causes.Take(NamesShown))
            politicsPage.Add(new Fact(char.ToUpperInvariant(name[0]) + name[1..], Points(sum), sum < 0 ? Ui.Red : Ui.Green));
    }

    private (string Title, string Text, string Meta, bool Urgent, double Progress, Action Click)? NameEntry()
    {
        if (!NameBook.AtRisk(state)) return null;
        var worst = NameCauses(YearWeeks).FirstOrDefault(c => c.Sum < 0);
        return ("Your office is in danger", worst.Name is null ? $"Reputation {state.Reputation:0}" : $"Reputation {state.Reputation:0}. Most was lost to: {worst.Name}",
            state.Reputation < NameBook.Review ? $"REVIEW IN {WeeksText(NameBook.ToReview(state)).ToUpperInvariant()}" : $"BELOW {NameBook.Review:0} YOU MUST GO", true, -1, () => Open("politics"));
    }

    /// The last three years, for the page that ends a game: what cost the governor his name.
    private string FallText()
    {
        var lost = NameCauses(NameBook.Keep).Where(c => c.Sum < 0).Take(4).ToArray();
        return lost.Length == 0 ? "" : "What cost you your name in the last three years:\n" + string.Join("\n", lost.Select(c => $"{Points(c.Sum)}  {c.Name}"));
    }

    private async Task NameShots(Func<string, int, Task> shot)
    {
        Sim.Core.CommandHandler.Execute(state, new("construction_start"));
        void Play(int weeks)
        {
            for (var i = 0; i < weeks && !state.GameOver; i++)
            {
                state.Paused = false;
                state.PendingEvent = null;
                new Sim.Core.TickRunner().Advance(state);
            }
        }
        Play(150);
        Adopt(state);
        Open(null);
        Refresh();
        Open("politics");
        ClosePrompt();
        await shot("n1-politics", 6);
        state.Treasury = 0;
        Play(400);
        Adopt(state);
        Open(null);
        Refresh();
        ClosePrompt();
        await shot("n2-end", 6);
    }
}
