using Sim.Core;
using Sim.Economy;
using Sim.Politics;

namespace Sim.Integration;

// What the politics of the city do to its works. Offices, endowed schools, leagues, rights, foreign
// quarters, refugees and the quiet work of enemies each used to move only opinions; in a game begun
// with the construction start they also decide how fast crews build, what a building costs, how many
// trades find room, how fast laws pass, how scholars learn and what a danger does. Nearly every one
// of them gives with one hand and takes with the other. All numbers are game-balance assumptions.
public sealed record Tie(string Id, string Title, string Icon, string Matter, string Now, string Effect, int Tone, AffairAction[] Actions);

public static class Statecraft
{
    public const double MeritLaw = 1.15, LoyalLaw = .9, LoyalPrice = 1.06, MeritWork = 1.08, LoyalWork = .93, MeritWage = 14, LoyalWage = 6;
    public const double SchoolThought = .35, QuarterThought = .25, ConsulPlague = 1.12, LeagueRaid = .83, SeatRaid = .85, RumourPlague = .85;
    public const double AssemblyLaw = .85, CourtLaw = .92, CharterPrice = 1.04, MasterWork = 1.05, SabotageWork = .92, IntrigueLaw = .85, LeakPrice = 1.05, GossipLaw = .9;

    private static bool On(SimState s) => s.Works.Enabled;
    private static string Kind(SimState s, string post) => s.Offices.Holder(post)?.Kind ?? "";
    private static double By(string kind, double merit, double loyal) => kind == Offices.Merit ? merit : kind == Offices.Loyal ? loyal : 1;
    private static bool Refugees(SimState s, string kind) => s.Asylum.Refuges.Any(r => !r.Returned && r.Added > 0 && Asylum.Get(r.Group).Kind == kind);
    private static bool OwnCourt(SimState s) => s.Autonomy.Concessions.Any(c => c.Kind == "yetki" && s.Week < c.Until);
    private static bool Told(SimState s, string rumour) => s.Rumours.Live.Any(r => r.Id == rumour && s.Week < r.Until);
    private static bool Sabotage(SimState s) => s.Society.Active is { Dissolves: 0 };
    private static bool Intrigue(SimState s) => s.Plots.Active is not null;
    private static bool Leak(SimState s) => s.Intel.Pending(s);

    // Weeks of work a crew does in a week.
    public static double WorkPace(SimState s) => !On(s) ? 1 : By(Kind(s, "muhtesib"), MeritWork, LoyalWork) * s.Ministries.Works(s) * s.Ages.Factor("work") * s.Masters.Factor("work") * (Refugees(s, "usta") ? MasterWork : 1) * (Sabotage(s) ? SabotageWork : 1);
    public static double WorkPrice(SimState s) => !On(s) ? 1 : By(Kind(s, "emin"), 1, LoyalPrice) * s.Ministries.Price * s.Ages.Factor("price") * s.Masters.Factor("price") * (s.Charters.Has(Constitution.Charter) ? CharterPrice : 1) * (Leak(s) ? LeakPrice : 1) * (1 + Coffers.Glut(s));
    public static int Room(SimState s) => !On(s) ? 0 : (Kind(s, "emin") == Offices.Merit ? 1 : 0) + (s.League.Kind == "ticaret" ? 1 : 0) + (s.Charters.Has(Constitution.Charter) ? 1 : 0) + (Refugees(s, "tuccar") ? 1 : 0) + s.Loans.Room;
    public static double LawPace(SimState s) => !On(s) ? 1 : By(Kind(s, "naib"), MeritLaw, LoyalLaw) * s.Ministries.Laws(s) * s.Ages.Factor("laws") * s.Masters.Factor("laws") * s.Loans.Laws * (s.Charters.Has(Constitution.Assembly) ? AssemblyLaw : 1)
        * (OwnCourt(s) ? CourtLaw : 1) * (Intrigue(s) ? IntrigueLaw : 1) * (Told(s, "rusvet") ? GossipLaw : 1);
    public static double Thought(SimState s) => !On(s) ? 0 : SchoolThought * s.Schools.Schools + QuarterThought * s.Quarters.Grants.Count;

    // The part of a danger's harm that politics lets through.
    public static double Danger(SimState s, string id) => !On(s) ? 1 : s.Ages.Factor(id) * s.Masters.Factor(id) * id switch
    {
        "raid" => s.Ministries.Danger(s, id) * (s.League.Kind == "savunma" ? LeagueRaid : 1) * (s.Charters.Has(Constitution.Representation) ? SeatRaid : 1),
        "plague" => (s.Quarters.Grants.Any(g => g.Privilege == ForeignQuarters.Court) ? ConsulPlague : 1) * (Told(s, "veba") ? RumourPlague : 1) * (s.Coffers.Has("hospital") ? Coffers.HospitalPlague : 1),
        _ => 1,
    };

    // What the governor did to the works also feeds the people who meet at night.
    public static int Grudges(SimState s) => !On(s) ? 0 : s.Works.Sites.Count(x => x.Crack == "hide") + (s.Dangers.Memory < 0 && s.Week < s.Dangers.MemoryUntil ? 1 : 0) + (s.Coffers.Has("palace") ? 1 : 0);

    // Honest men live on their pay, the others only partly.
    public static double Wages(SimState s) => s.Offices.Holders.Sum(h => h.Kind switch { Offices.Merit => MeritWage, Ministries.Estate => 0, _ => LoyalWage });

    // The works read these between two weeks, so they are kept up to date after every order as well.
    public static void Refresh(SimState s)
    {
        if (On(s)) (s.Works.HallPace, s.Works.HallPrice) = (WorkPace(s), WorkPrice(s));
    }

    public static void Step(SimState s)
    {
        if (!On(s) || s.GameOver) return;
        if (Wages(s) is > 0 and var due) FiscalObligations.Pay(s, "offices", due);
        Refresh(s);
        if (s.InspectionRestitution < 1) { s.Works.FineBy = 0; return; }
        if (s.Works.FineBy > 0 && s.Week + 1 >= s.Works.FineBy) Fine(s, "later");
        else if (s.Works.FineBy == 0 && s.Week + 1 >= s.Works.FineNext) s.Works.FineBy = s.Week + 1 + FineWeeks;
    }

    // ---- the inspector's fine ------------------------------------------------------------

    // Until the fine is paid nothing mends the governor's name (FiscalObligations.Recover).
    public const int FineWeeks = 6, FineRest = 26;
    public static bool FinePending(SimState s) => On(s) && !s.GameOver && s.Works.FineBy > 0 && s.InspectionRestitution >= 1;
    public static string? FineBlocker(SimState s) => !FinePending(s) ? "No fine is open." : s.Treasury < s.InspectionRestitution ? FormattableString.Invariant($"The treasury needs {s.InspectionRestitution:N0} akçe.") : null;

    public static void Fine(SimState s, string choice)
    {
        if (!FinePending(s)) throw new InvalidOperationException("No fine is open.");
        if (choice is not ("pay" or "later")) throw new InvalidOperationException("Unknown answer.");
        if (choice == "pay")
        {
            if (FineBlocker(s) is { } reason) throw new InvalidOperationException(reason);
            s.AddTreasury(-s.InspectionRestitution);
            s.InspectionRestitution = 0;
        }
        (s.Works.FineBy, s.Works.FineNext) = (0, s.Week + 1 + FineRest);
    }

    // ---- told to the player --------------------------------------------------------------

    private static string Change(double factor) => FormattableString.Invariant($"{(factor >= 1 ? "+" : "−")}{Math.Abs(factor - 1) * 100:0}%");

    // What an appointment does, for the buttons that make it.
    public static string PostText(string post, string kind)
    {
        static string By(double factor) => FormattableString.Invariant($"{Math.Abs(factor - 1) * 100:0}%");
        return (post, kind) switch
        {
            ("naib", Offices.Merit) => $"laws pass {By(MeritLaw)} faster", ("naib", _) => $"laws pass {By(LoyalLaw)} slower",
            ("emin", Offices.Merit) => "room for one more trade", ("emin", _) => $"every building {By(LoyalPrice)} dearer",
            (_, Offices.Merit) => $"crews build {By(MeritWork)} faster", _ => $"crews build {By(LoyalWork)} slower",
        };
    }

    public static List<Tie> All(SimState s)
    {
        var list = new List<Tie>();
        if (!On(s) || s.GameOver || !s.Features.Politics) return list;
        var affairs = Affairs.All(s);
        AffairAction[] Of(string matter, Func<AffairAction, bool>? only = null) => [.. (affairs.FirstOrDefault(a => a.Id == matter)?.Actions ?? []).Where(a => a.Blocker is null && (only is null || only(a))).Take(2)];
        void Add(string id, string title, string icon, string matter, string now, string effect, int tone, AffairAction[] actions) =>
            list.Add(new(id, s.Works.Say(title), icon, matter, s.Works.Say(now), s.Works.Say(effect), tone, actions));

        if (Ground.Of(s) is { } footing)
            Add("ground", footing.Name, footing.Icon, "", FormattableString.Invariant($"{s.Ground.State * 100:0}% in order"), s.Ground.Effect(s) + " The masters come with their bill every autumn.", s.Ground.State >= .95 ? 1 : s.Ground.State < .7 ? -1 : 0, []);
        if (Dues.Of(s) is { } office)
            Add("dues", office.Name, office.Icon, "", s.Dues.Now(s), office.Effect + " It is settled anew every three years.", Math.Sign(s.Dues.Current(s)), []);
        foreach (var (id, title, icon) in new[] { ("naib", "Deputy judge", "gavel"), ("emin", "Customs intendant", "scales"), ("muhtesib", "Market inspector", "trowel") })
        {
            var h = s.Offices.Holder(id);
            var both = $"One who knows: {PostText(id, Offices.Merit)}. A loyal man: {PostText(id, Offices.Loyal)}.";
            Add(id, title, icon, "offices", h is null ? "Nobody holds the post" : h.Kind == Offices.Merit ? $"{h.Name}, who knows the work" : h.Kind == Ministries.Estate ? $"{h.Name}, sent by {EstateLoans.Name(s, Ministries.PartOf(s, h.Estate))}" : $"{h.Name}, somebody's friend",
                h is null ? both : h.Kind == Ministries.Estate ? Ministries.Capital(Ministries.Effect(s, id, Ministries.PartOf(s, h.Estate))) + ". The seats are given on their own page." : char.ToUpperInvariant(PostText(id, h.Kind)[0]) + PostText(id, h.Kind)[1..] + (h.Kind == Offices.Loyal ? ". An inspector may find out why." : $". He asks {MeritWage:0} akçe a week."),
                h is null ? 0 : h.Kind == Offices.Merit ? 1 : h.Kind == Ministries.Estate ? Math.Sign(Ministries.Of(id).Skill(Ministries.PartOf(s, h.Estate))) : -1, Of("offices", a => a.Command.Target == id));
        }
        var schools = s.Schools.Schools;
        Add("schools", "Endowed schools", "book", "schools", schools == 0 ? "No school lives from an endowment" : schools == 1 ? "One school" : $"{schools} schools",
            schools == 0 ? "Each one lets the scholars learn faster, and pleases the poor." : FormattableString.Invariant($"The scholars learn {SchoolThought * schools:0.0#} more every week."), Math.Sign(schools), Of("schools"));

        var c = s.Charters;
        var rights = new List<string>();
        if (c.Has(Constitution.Assembly)) rights.Add($"The assembly pleases everybody and slows every law ({Change(AssemblyLaw)}).");
        if (c.Has(Constitution.Charter)) rights.Add($"The charter makes room for a trade, and others pay for it (buildings {Change(CharterPrice)}).");
        if (c.Has(Constitution.Representation)) rights.Add($"The capital sends ships sooner (raiders {Change(SeatRaid)}).");
        if (OwnCourt(s)) rights.Add($"An estate judges its own people (laws {Change(CourtLaw)}).");
        Add("rights", "Rights and charters", "scroll", "rights", rights.Count == 0 ? "Nobody holds a right of his own" : rights.Count == 1 ? "One right in force" : $"{rights.Count} rights in force",
            rights.Count == 0 ? "An assembly slows laws, a charter makes room for a trade, a seat in the capital brings ships." : string.Join(" ", rights.Take(2)), rights.Count == 0 ? 0 : 1, Of("rights"));

        var q = s.Quarters.Grants;
        var quarter = q.Count > 0 ? $"quarter:{q[0].Partner}:{q[0].Privilege}" : affairs.FirstOrDefault(a => a.Id.StartsWith("quarter:"))?.Id ?? "";
        if (quarter != "")
            Add("quarters", "Foreign quarters", "globe", quarter, q.Count == 0 ? "No foreigner has a street of his own" : q.Count == 1 ? "One quarter" : $"{q.Count} quarters",
                (q.Count == 0 ? "They bring books and teachers." : FormattableString.Invariant($"Their teachers add {QuarterThought * q.Count:0.0#} to what is learnt every week.")) + $" With a consul's court their ships will not wait (plague {Change(ConsulPlague)}).", Math.Sign(q.Count), Of(quarter));

        if (CityLeague.Allowed(s))
            Add("league", "The city league", "tower", "league", !s.League.Member ? "The city stands alone" : s.League.Kind == "savunma" ? "Sworn to defend each other" : "Partners in trade",
                !s.League.Member ? $"For defence: raiders {Change(LeagueRaid / CityLeague.Defence)}. For trade: room for one more trade." : s.League.Kind == "savunma" ? $"Raiders do less harm ({Change(LeagueRaid / CityLeague.Defence)})." : "Room for one more trade.", s.League.Member ? 1 : 0, Of("league"));

        var (masters, merchants) = (Refugees(s, "usta"), Refugees(s, "tuccar"));
        if (masters || merchants)
            Add("refuge", "Those who were let in", "people", "", "They stayed and found work",
                string.Join(" ", new[] { masters ? $"Their masters help the crews (building {Change(MasterWork)})." : "", merchants ? "Their merchants make room for one more trade." : "" }.Where(x => x != "")), 1, []);

        // Signs only: who is behind them is for the governor to find out.
        var signs = new List<string>();
        if (Sabotage(s)) signs.Add($"Tools vanish from the sites at night (building {Change(SabotageWork)}).");
        if (Intrigue(s)) signs.Add($"Papers go missing before the council meets (laws {Change(IntrigueLaw)}).");
        if (Leak(s)) signs.Add($"Sellers know what you need before you ask (buildings {Change(LeakPrice)}).");
        if (Told(s, "rusvet")) signs.Add($"The council whispers about bribes (laws {Change(GossipLaw)}).");
        if (Told(s, "veba")) signs.Add($"People fear the harbour and stay away (plague {Change(RumourPlague)}).");
        if (signs.Count > 0) Add("shadow", "Something is not right", "warning", "", signs.Count == 1 ? "One sign of trouble" : $"{signs.Count} signs of trouble", string.Join(" ", signs.Take(2)), -1, []);
        return list;
    }
}
