using Sim.Core;
using Sim.Politics;

namespace Sim.Integration;

// The game's register of everything the player can see or do outside the prompt cards. Each
// affair is a short English summary, status lines and the actions with the command they send.
// The UI draws this list as it is (one drawer, grouped by Group), so a system added to the
// simulation becomes playable by adding its entry here. A blocker is the simulation's own
// refusal text (Turkish, translated by the UI's refusal table); when it is null the action may
// still be refused on press and the UI shows that refusal. Affairs with a Deadline are
// decisions waiting for the player.
public sealed record AffairAction(string Label, PlayerCommand Command, string? Blocker = null);

public sealed record Affair(string Id, string Group, string Title, string Summary, string[] Lines, AffairAction[] Actions, int Deadline = 0);

public static class Affairs
{
    public const string Decisions = "Decisions", Court = "Court & Family", Estates = "Estates", Diplomacy = "Diplomacy",
        Province = "Province", Trade = "Trade & Finance", Society = "Society", Setup = "New game";

    public static readonly Dictionary<string, string> EstateNames = new()
    {
        ["ulema"] = "Ulema", ["yeniceri"] = "Janissaries", ["loncalar"] = "Guilds", ["tuccarlar"] = "Merchants",
        ["frenk_konsolosluklari"] = "Frankish consuls", ["koyluler"] = "Peasants",
    };

    public static string Estate(string id) => EstateNames.GetValueOrDefault(id) ?? id;

    private static string City(SimState s, string id) => s.Cities.TryGetValue(id, out var c) ? c.Name : id;

    private static readonly Dictionary<string, string> AgentNames = new()
    {
        ["simsar"] = "Broker", ["kervanbasi"] = "Caravan master", ["tercuman"] = "Dragoman", ["kapi_kethudasi"] = "Agent at the Porte", ["kacakci"] = "Smuggling ring",
    };

    private static readonly Dictionary<string, string> PostNames = new() { ["naib"] = "Deputy judge", ["emin"] = "Customs intendant", ["muhtesib"] = "Market inspector" };

    public static List<Affair> All(SimState s)
    {
        var list = new List<Affair>();
        if (s.GameOver) return list;
        if (s.Features.Politics)
        {
            Waiting(s, list);
            CourtAffairs(s, list);
            EstateAffairs(s, list);
            DiplomacyAffairs(s, list);
            Burdens(s, list);
        }
        if (s.Features.Trade) ProvinceAffairs(s, list);
        TradeAffairs(s, list);
        if (s.Houses.Enabled) HouseAffairs(s, list);
        SocietyAffairs(s, list);
        if (s.Week == 0) SetupAffairs(s, list);
        return list;
    }

    // What the city has outgrown and nobody has mended.
    private static void Burdens(SimState s, List<Affair> list)
    {
        if (s.Works.Enabled && s.Population >= GrowingPains.All[0].People - 1_000)
            list.Add(new("pain:size", Province, "The size of the city", "A city that grows outgrows things: its streets, its water, its graveyard. Every time you choose what is done about it, and the price grows with the people.",
                [FormattableString.Invariant($"People: {s.Population:N0}"), FormattableString.Invariant($"Servants of the city: {GrowingPains.Servants(s):0} akçe a week"), FormattableString.Invariant($"What you decided so far: {Math.Abs(s.Pains.Upkeep(s)):0} akçe a week {(s.Pains.Upkeep(s) < 0 ? "comes in" : "to pay")}"),
                    s.Pains.Coming is { } next ? FormattableString.Invariant($"The next trouble is expected at {next.People:N0} people") : "Nothing more is expected"], []));
        if (s.Standing.Open(s))
        {
            var orders = s.Standing.Orders.OrderBy(o => o.Key, StringComparer.Ordinal).ToArray();
            list.Add(new("standing", Province, "Letters left to a clerk", "The same letters come every year. A clerk can always give the same answer. He wants pay, every estate minds that nobody gets past him, and sooner or later he makes something of his own out of it.",
                orders.Length == 0 ? ["You answer everything yourself. A card that you have seen too often can be left to a clerk"]
                    : [.. orders.Select(o => $"{Standing.Of(o.Key)!.Name}: {(o.Value == Standing.Ignore ? "left alone" : $"always answer {o.Value + 1} of the card")}"),
                        FormattableString.Invariant($"{s.Standing.Handled} letters answered so far, {s.Standing.Weekly(s):N0} akçe a week, every estate −{orders.Length}")],
                [.. orders.Select(o => new AffairAction($"Answer yourself again: {Standing.Of(o.Key)!.Name.ToLowerInvariant()}", new("standing", o.Key, Choice: "back")))]));
        }
        if (s.Works.Enabled && s.Shops.Trades.Any(t => t.Value.Rule != ""))
        {
            var ruled = s.Shops.Trades.Where(t => t.Value.Rule != "").OrderByDescending(t => t.Value.Year).ThenBy(t => t.Key, StringComparer.Ordinal).ToArray();
            list.Add(new("shops", Province, "The city's own trades", "Trades that earn a fortune for the city. What is let or sold cheaply stays so. What the city keeps leaks a little more every year.",
                [.. ruled.Select(t => FormattableString.Invariant($"{CrownShops.Name(t.Key)}: {t.Value.Rule switch { "lease" => t.Key == CrownShops.Tithe ? "let to the merchants" : "let to the masters", "fair" => t.Key == CrownShops.Tithe ? "light in good years" : "sold cheaply to the town", _ => "kept by the city" }}. It earns {t.Value.Year:N0} akçe a year, and {CrownShops.Part(s, t.Value) * 100:0} of every hundred{(t.Key == CrownShops.Tithe ? FormattableString.Invariant($" above the first {CrownShops.Common(s):N0}") : "")} reach the treasury"))],
                [.. ruled.Where(t => t.Value.Rule == "own").Select(t => new AffairAction(FormattableString.Invariant($"Send inspectors: {CrownShops.Name(t.Key)} ({CrownShops.InspectCost(s, t.Key, t.Value):N0} akçe)"), new("shops", t.Key, Choice: "inspect"), s.Shops.Blocker(s, t.Key, "inspect")))]));
        }
        if (s.Works.Enabled && s.Population >= Outskirts.Grounds[0] - 1_000)
        {
            var o = s.Outskirts;
            var lines = o.Sites.Select(x => x.DoneWeek > 0
                ? $"{Outskirts.Title(s, x.Id)}: it stands. {Outskirts.Of(x.Id).Promise}"
                : FormattableString.Invariant($"{Outskirts.Title(s, x.Id)}: {(1 - x.Left / Outskirts.BuildWeeks) * 100:0}% built, {x.Price / Outskirts.BuildWeeks:N0} akçe a week. Still needed: {o.Need("timber"):0} timber, {o.Need("stone"):0} stone, {o.Need("iron"):0} iron")).ToList();
            lines.Add(o.NextGround is { } size ? FormattableString.Invariant($"The next piece of ground is needed at {size:N0} people") : "All the ground outside the walls is taken");
            list.Add(new("outskirts", Province, "The ground outside the walls", "Three times a city can lay out a whole new quarter. What stands there stands for good.", [.. lines],
                o.NextGround is null ? [] : [new("Send for the builders", new("outskirts", Choice: "ask"), o.Blocker(s, "ask"))]));
        }
        foreach (var p in s.Pains.Burdens)
        {
            var old = s.Pains.Old(s.Week, p.Id);
            list.Add(new($"pain:{p.Id}", Province, p.Burden, p.Text,
                [$"What it costs the city: {GrowingPains.Harm(p, old)}", old ? "It is ten years old, and the harm has doubled" : $"It doubles in {(GrowingPains.OldAfter - (s.Week - s.Pains.Since.GetValueOrDefault(p.Id)) + 51) / 52} years"],
                [new(FormattableString.Invariant($"{p.Remedies[0].Label} · {GrowingPains.MendCost(s, p)}"), new("pain", p.Id, Choice: "mend"), s.Pains.Blocker(s, p.Id, "mend"))]));
        }
    }

    // Decisions that wait for an answer and have no prompt card of their own.
    private static void Waiting(SimState s, List<Affair> list)
    {
        var st = s.Steward;
        if (st.Failed != "")
            list.Add(new("steward:decide", Decisions, "A representative failed his pledge",
                $"The {Estate(st.Failed)}' representative did not keep his promise. Keep him for a new term or replace him.",
                [], [new("Keep him (the centre is displeased)", new("steward_decision", Choice: "keep")),
                     new("Replace him (estate barred for a year)", new("steward_decision", Choice: "replace"))], st.DecisionUntil));
        foreach (var c in s.Favors.Complaints.Where(c => c.State == "open"))
            list.Add(new($"favor:{c.Group}", Decisions, "Complaint of favouritism",
                $"Rivals say {Estate(c.Group)} receive favours again and again.",
                [], [new($"Open a transparent review · {Favoritism.ReviewCost}", new("favor_review", c.Group, Choice: "transparent")),
                     new($"Cover it up · {Favoritism.CoverCost} (may come out)", new("favor_review", c.Group, Choice: "coverup"))], c.Deadline));
        var cp = s.Compact;
        if (cp.Project != "" && cp.Alliance == null)
        {
            var actions = new List<AffairAction>();
            foreach (var leader in s.Estates.Keys.Order(StringComparer.Ordinal).Where(e => CityCompact.Interest(cp.Project, e) > 0))
                foreach (var partner in s.Estates.Keys.Order(StringComparer.Ordinal).Where(e => CityCompact.Interest(cp.Project, e) < 0))
                    actions.Add(new($"Bring {Estate(partner)} behind {Estate(leader)} · {EstateAlliance.Cost}", new("estate_alliance", leader, Choice: partner), EstateAlliance.Blocker(s, leader, partner)));
            if (actions.Count > 0)
                list.Add(new("compact:alliance", Decisions, "Broker an estate alliance", "A supporter of the city project can win over an opponent for the duration of the consultation.", [], [.. actions]));
        }
        if (s.Pledge.Enabled && s.Pledge.Id is null && s.Week < Pledge.OfferWeeks)
            list.Add(new("pledge", Decisions, "Make a pledge on taking office",
                "Promise one estate a measurable result for three years. Kept: their trust and your reputation rise. Broken: both fall.",
                [], [.. Pledge.All.Select(k => new AffairAction($"Pledge to the {Estate(k.Estate)}: {PledgeText(k.Id)}", new("pledge", Choice: k.Id), s.Pledge.Blocker(s, k.Id)))], Pledge.OfferWeeks));
        foreach (var (id, city) in s.Cities.OrderBy(c => c.Key, StringComparer.Ordinal))
        {
            var e = city.Estates;
            if (e?.Crisis is { } crisis)
                list.Add(new($"crisis:{id}", Decisions, $"Unrest in {city.Name}",
                    $"The {Estate(crisis.Estate)} of {city.Name} resist the centre's collections.",
                    [], [.. LocalCrisis.Options(s, city).Select(o => new AffairAction(o.Id switch
                        {
                            "concede" => $"Concede · {o.Cost}", "suppress" => $"Suppress · {o.Cost}", _ => "Wait it out (half the central share is lost)",
                        }, new("city_crisis", id, Choice: o.Id), o.Blocker))], crisis.Deadline));
            if (e?.Dispute is { Choice: "" } d && d.Deadline > s.Week)
                list.Add(new($"guild:{id}", Decisions, $"Guilds and merchants quarrel in {city.Name}", "Choose how to settle the dispute before it lapses.",
                    [], [new("Fix prices: the guilds are protected", new("guild_mediation", id, Choice: "narh")),
                         new("Give the merchants a partnership share", new("guild_mediation", id, Choice: "ortaklik")),
                         new("Judge's arbitration · 200", new("guild_mediation", id, Choice: "kadi"))], d.Deadline));
            if (e?.Objection is { Choice: "" } o)
                list.Add(new($"objection:{id}", Decisions, $"Objection to a new institution in {city.Name}",
                    $"The {Estate(o.Loser)} lose by it. Negotiate a compensation or postpone the opening.",
                    [], [new($"Negotiate · {InstitutionObjection.Compensation(Institution.Get(o.Id).Cost(s, e))}", new("institution_objection", id, Choice: "negotiate")),
                         new($"Postpone {InstitutionObjection.PostponeWeeks} weeks", new("institution_objection", id, Choice: "postpone"))], o.Deadline));
        }
    }

    private static string PledgeText(string id) => id switch
    {
        "bread" => "basic needs at 90% for three years",
        "trade" => "trade 20% higher for three years",
        "guild_rate" => "no rise in the guild levy",
        _ => "wages and public debt paid on time",
    };

    private static void CourtAffairs(SimState s, List<Affair> list)
    {
        if (s.Agents.Enabled)
            list.Add(new("agents", Court, "Agents", $"Keep up to {Agents.MaxAgents} agents on a weekly wage.",
                [.. s.Agents.Hired.Select(id => $"Employed: {AgentNames.GetValueOrDefault(id, id)}")],
                [.. Agents.All.Select(a => s.Agents.Hired.Contains(a.Id)
                    ? new AffairAction($"Dismiss the {AgentNames.GetValueOrDefault(a.Id, a.Id).ToLowerInvariant()}", new("agent", a.Id, Choice: "dismiss"))
                    : new AffairAction($"Hire a {AgentNames.GetValueOrDefault(a.Id, a.Id).ToLowerInvariant()} · {s.Governor.Price(a.Hire)} akçe, then {a.Wage} a week", new("agent", a.Id), s.Agents.Blocker(s, a.Id)))]));
        if (s.Governor.Locked)
        {
            var actions = new List<AffairAction>();
            var lines = new List<string>();
            // In a building game each appointment says what it does to the works.
            string Does(string post, string kind) => s.Works.Enabled ? $" ({Statecraft.PostText(post, kind)}. {(kind == Offices.Merit ? Statecraft.MeritWage : Statecraft.LoyalWage):0} akçe a week)" : "";
            foreach (var p in Offices.Posts)
            {
                var name = PostNames.GetValueOrDefault(p.Id, p.Id);
                if (s.Offices.Holder(p.Id) is { } holder)
                {
                    lines.Add($"{name}: held ({(holder.Kind == Offices.Merit ? "merit" : "loyalty")})");
                    actions.Add(new($"Dismiss the {name.ToLowerInvariant()}", new("office", p.Id, Choice: "dismiss"), s.Offices.Blocker(s, p.Id, "dismiss")));
                }
                else
                {
                    lines.Add($"{name}: vacant");
                    actions.Add(new($"{name}: appoint on merit · {Offices.AppointCost}{Does(p.Id, Offices.Merit)}", new("office", p.Id, Choice: Offices.Merit), s.Offices.Blocker(s, p.Id, Offices.Merit)));
                    actions.Add(new($"{name}: appoint a loyal man · {Offices.AppointCost}{Does(p.Id, Offices.Loyal)}", new("office", p.Id, Choice: Offices.Loyal), s.Offices.Blocker(s, p.Id, Offices.Loyal)));
                }
            }
            list.Add(new("offices", Court, "Offices", "Merit works faster and is honest; loyalty pleases patrons but risks corruption.", [.. lines], [.. actions]));
        }
        if (s.Governor.Locked && s.Household.Active)
        {
            var actions = new List<AffairAction>();
            var lines = s.Dynasty.Live.Select(p => $"Allied by marriage with {p.House}").ToList();
            var single = s.Household.People.Where(p => p.Alive && s.Household.Blood(p) && p.Spouse == 0 && p.Id != s.Household.Head && p.Age(s.Year) >= Household.MarryFrom).ToList();
            foreach (var house in Dynasty.Of(s))
            {
                if (s.Dynasty.Live.Any(p => p.House == house.Id)) { actions.Add(new($"End the alliance with {house.Id}", new("dynasty", house.Id, Choice: "end"), s.Dynasty.Blocker(s, house.Id, "end"))); continue; }
                foreach (var child in single)
                    actions.Add(new($"Marry {child.Name} into the house of {house.Id}" + (child.Sex == "f" ? $" · dowry {Dynasty.Dowry}" : ""), new("dynasty", house.Id, Choice: child.Id.ToString()), s.Dynasty.Blocker(s, house.Id, child.Id.ToString())));
            }
            list.Add(new("dynasty", Court, "Dynastic marriages", "A marriage into a foreign ruling house needs the sovereign's leave and brings standing and yearly gifts.", [.. lines], [.. actions]));
        }
    }

    private static void EstateAffairs(SimState s, List<Affair> list)
    {
        var c = s.Charters;
        var rights = new[] { Constitution.Assembly, Constitution.Representation };
        var actions = new List<AffairAction>();
        foreach (var kind in rights)
            actions.Add(c.Has(kind) ? new($"Revoke the {RightName(kind)}", new("rights", Choice: $"revoke:{kind}"), c.Blocker(s, $"revoke:{kind}"))
                                    : new($"Grant a {RightName(kind)}" + (!s.Works.Enabled ? "" : kind == Constitution.Assembly ? " (everybody is pleased, laws pass more slowly)" : " (the capital sends ships against raiders)"), new("rights", Choice: $"grant:{kind}"), c.Blocker(s, $"grant:{kind}")));
        if (c.Has(Constitution.Charter)) actions.Add(new("Revoke the charter", new("rights", Choice: "revoke:berat"), c.Blocker(s, "revoke:berat")));
        else foreach (var e in s.Estates.Keys.Order(StringComparer.Ordinal))
            actions.Add(new($"Grant a charter to the {Estate(e)}" + (s.Works.Enabled ? " (room for one more trade, buildings 4% dearer)" : ""), new("rights", Choice: $"grant:berat:{e}"), c.Blocker(s, $"grant:berat:{e}")));
        list.Add(new("rights", Estates, "Assembly, charters and representation", "Which rights can be granted depends on the realm and the period. Taking a right back angers those who held it.",
            [.. c.Rights.Select(r => $"In force: {RightName(r.Kind)}" + (r.Estate != "" ? $" ({Estate(r.Estate)})" : ""))], [.. actions]));
        var st = s.Steward;
        if (st.Patron != "") list.Add(new("steward", Estates, "City representative", $"The {Estate(st.Patron)}' representative serves until week {st.EndWeek}: {st.SuccessfulWeeks} good weeks so far.", [], []));
        if (s.Mobility.Log.Count > 0)
            list.Add(new("mobility", Estates, "Generations", "Each year the young may rise by wealth, schooling or office, or fall into debt.",
                [.. s.Mobility.Log.TakeLast(6).Select(m => $"{m.Year}: {m.People} from {m.From} to {m.To} ({MobilityCause(m.Cause)})")], []));
    }

    private static string RightName(string kind) => kind switch
    {
        Constitution.Assembly => "local assembly", Constitution.Representation => "seat in the higher assembly", _ => "charter",
    };

    private static string MobilityCause(string cause) => cause switch { "servet" => "wealth", "yetki" => "office", "eğitim" => "schooling", _ => "debt" };

    private static void DiplomacyAffairs(SimState s, List<Affair> list)
    {
        var d = s.Diplomacy;
        foreach (var partner in new[] { "amsterdam", "venice" })
        {
            var actions = new List<AffairAction>();
            var lines = new List<string>();
            if (d.Offer(partner) != null)
            {
                actions.Add(new("Accept their offer", new("diplomacy", partner, Choice: "accept"), d.AcceptBlocker(s, partner)));
                actions.Add(new("Reject their offer", new("diplomacy", partner, Choice: "reject")));
            }
            foreach (var kind in Politics.Diplomacy.Pitches)
                actions.Add(new($"Propose {(kind == "grain_license" ? "a grain licence" : "a berth for Venice")}", new("diplomacy", partner, Choice: $"offer:{kind}"), d.PitchBlocker(s, partner, kind)));
            if (d.RenegotiateBlocker(s, partner) is null) actions.Add(new("Renegotiate the treaty", new("diplomacy", partner, Choice: "renegotiate")));
            if (d.Sanctioned(partner, s.Week)) { lines.Add("Under sanction"); actions.Add(new($"Pay the indemnity · {Politics.Diplomacy.Indemnity}", new("diplomacy", partner, Choice: "compensate"), d.CompensateBlocker(s, partner))); }
            if (DiplomaticRepair.Open(s, partner) != null) actions.Add(new($"Accept the repair offer · {DiplomaticRepair.Cost}", new("diplomacy", partner, Choice: "repair"), DiplomaticRepair.Blocker(s, partner)));
            if (d.Pending(partner) is { } t) lines.Add($"Envoy {t.State}");
            if (s.Defs.City.Jurisdiction == "ottoman" || d.Treaties.Any(t => t.Partner == partner))
                list.Add(new($"diplomacy:{partner}", Diplomacy, partner == "amsterdam" ? "Amsterdam" : "Venice", "Treaties travel with envoys; answers take weeks.", [.. lines], [.. actions]));
            foreach (var privilege in new[] { ForeignQuarters.Court, ForeignQuarters.Commerce })
                if (s.Quarters.Grants.Any(g => g.Partner == partner && g.Privilege == privilege) is var held && (held || s.Quarters.Blocker(s, "grant", partner, privilege) is null))
                    list.Add(new($"quarter:{partner}:{privilege}", Diplomacy, $"{(partner == "amsterdam" ? "Dutch" : "Venetian")} quarter",
                        privilege == ForeignQuarters.Court ? "Consular jurisdiction over their own merchants." : "Their own warehouses and trade privileges.",
                        [held ? "Granted" : "Not granted"],
                        [held ? new("Revoke the quarter", new("quarter", Choice: $"revoke:{partner}"))
                              : new(s.Works.Enabled ? privilege == ForeignQuarters.Court ? "Grant it (their teachers come, but their ships will not wait in a plague)" : "Grant it (their teachers come)" : "Grant it", new("quarter", Choice: $"grant:{partner}:{privilege}"))]));
        }
        var sk = s.Sakiz;
        if (sk.Enabled && s.Features.Trade)
            list.Add(new("sakiz", Diplomacy, "Rival port", sk.InPact(s.Week) ? $"A truce limits the rivalry until week {sk.PactUntil}." : "A truce limits the rivalry for a time.",
                [], [sk.InPact(s.Week) ? new("Break the truce", new("sakiz_pact", Choice: "break"), sk.PactBlocker(s, "break"))
                                       : new($"Sign a truce · {RivalPort.PactCost}", new("sakiz_pact", Choice: "sign"), sk.PactBlocker(s, "sign"))]));
        var lg = s.League;
        if (CityLeague.Allowed(s))
            list.Add(new("league", Diplomacy, "City league", lg.Member ? $"Member ({(lg.Kind == "savunma" ? "defence" : "trade")}); dues {CityLeague.Dues}/week." : "Join a league of cities for defence or trade.",
                lg.Owed > 0 ? [$"Owed: {lg.Owed:F0}"] : [],
                lg.Member ? [new("Leave the league", new("league", Choice: "leave"), lg.Blocker(s, "leave"))]
                          : [new(s.Works.Enabled ? "Join for defence (raiders do much less harm)" : "Join for defence", new("league", Choice: "savunma"), lg.Blocker(s, "savunma")),
                             new(s.Works.Enabled ? "Join for trade (room for one more trade)" : "Join for trade", new("league", Choice: "ticaret"), lg.Blocker(s, "ticaret")),
                             .. lg.Owed > 0 ? new[] { new AffairAction("Pay what is owed", new("league", Choice: "pay"), lg.Blocker(s, "pay")) } : []]));
    }

    private static void ProvinceAffairs(SimState s, List<Affair> list)
    {
        foreach (var (id, city) in s.Cities.OrderBy(c => c.Key, StringComparer.Ordinal))
        {
            var actions = new List<AffairAction>();
            if (s.Features.Politics && s.Council.CounterBlocker(s, id) is null)
                actions.Add(new("Counter-offer on the central share", new("city_counter", id)));
            if (city.Estates is { } e && s.Features.Politics)
            {
                foreach (var estate in e.Members.Keys.Order(StringComparer.Ordinal))
                    actions.Add(new($"Patronise the {Estate(estate)} · {e.PatronagePrice(estate)}", new("city_patron", id, Choice: estate), e.PatronageBlocker(s, city, estate)));
                foreach (var form in GovernanceForm.All.Where(f => f.Id != e.Governance))
                    actions.Add(new($"Govern as {FormName(form.Id)}", new("city_governance", id, Choice: form.Id), GovernanceForm.ChangeBlocker(s, city, form.Id)));
                foreach (var inst in Institution.All)
                    if (inst.Blocker(s, city) is null || s.Year >= inst.Year - 10)
                        actions.Add(new($"Found the {InstitutionName(inst.Id)} · {inst.Cost(s, e)}", new("city_institution", id, Choice: inst.Id), inst.Blocker(s, city)));
            }
            actions.Add(new("Train workers early", new("city_training", id)));
            var lines = new List<string> { $"Treasury {city.Treasury:N0} · support {city.Support:F0}" };
            if (city.Estates is { } es) lines.Add($"Governed as {FormName(es.Governance)}");
            list.Add(new($"province:{id}", Province, city.Name, "A city of the province: patronage, form of government and local institutions.", [.. lines], [.. actions]));
        }
    }

    private static string FormName(string id) => id switch { "muhafiz" => "a garrison command", "cumhuriyet" => "merchant regents", _ => "a province" };
    private static string InstitutionName(string id) => id switch { "avariz_vakfi" => "emergency-levy endowment", "malikane" => "life-term tax farm", _ => id };

    private static void TradeAffairs(SimState s, List<Affair> list)
    {
        if (s.Features.Trade)
        {
            var limit = s.Network.WeeklyLimit;
            list.Add(new("automation", Trade, "Standing orders", limit == long.MaxValue ? "Automatic purchases have no weekly limit." : $"Automatic purchases stop at {limit:N0} a week.",
                [], [new("Limit to 200 a week", new("automation_limit", Value: 200)), new("Limit to 500 a week", new("automation_limit", Value: 500)),
                     new("Remove the limit", new("automation_limit", Value: long.MaxValue - 1))]));
        }
        list.Add(new("policies", Trade, "Guild levy and procurement", $"Guild levy {s.Policies.GuildRate:P0}. Procurement subsidy {(s.Policies.SubsidizeProcurement ? "on" : "off")}.",
            [], [new("Guild levy 5%", new("guild_rate", Value: .05)), new("Guild levy 10%", new("guild_rate", Value: .1)), new("Guild levy 15%", new("guild_rate", Value: .15)),
                 new(s.Policies.SubsidizeProcurement ? "Stop the procurement subsidy" : "Subsidise procurement", new("procurement_subsidy", Value: s.Policies.SubsidizeProcurement ? 0 : 1))]));
        var shops = s.Buildings.Where(b => b.PrivatePermit && b.ConstructionWeeks == 0 && s.Defs.Buildings[b.DefId].Sector == "craft").ToList();
        var joint = s.Buildings.Where(b => b.JointTextile && b.ConstructionWeeks == 0).ToList();
        if (shops.Count + joint.Count > 0)
            list.Add(new("workshops", Trade, "Private workshops", "Close a debt-free private workshop or leave a textile partnership.", [],
                [.. shops.Select(b => new AffairAction($"Close {b.Id}", new("close_workshop", b.Id))), .. joint.Select(b => new AffairAction($"Leave the partnership in {b.Id}", new("leave_partnership", b.Id)))]));
        foreach (var origin in s.Routes.Select(r => r.Id).Order(StringComparer.Ordinal))
        {
            var offers = s.Routes.Where(r => r.Id != origin).Select(r => Sim.Trade.ImportDiversion.Quote(s, origin, r.Id)).OfType<Sim.Trade.ImportDiversion>().ToArray();
            if (offers.Length > 0)
                list.Add(new($"reroute:{origin}", Trade, $"Cargo stuck on the {origin} line", "Send it round by another road at a cost.", [],
                    [.. offers.Select(o => new AffairAction($"Reroute via {o.Via} · +{o.ExtraWeeks} weeks · {o.Cost}", new("reroute_import", o.Origin, o.Cost, o.Via)))]));
        }
        if (s.Panic.Runs.Count > 0) list.Add(new("panic", Trade, "Run on the bank", $"Depositors have demanded {s.Panic.Demanded:N0}; {s.Panic.Paid:N0} paid out so far.", [], []));
    }

    private static AffairAction House(SimState s, string label, string action, string choice = "") =>
        new(label, new("houses", action, Choice: choice), s.Houses.Blocker(s, action, choice));

    // The merchant houses and the three cities they work in (MerchantHouses).
    private static void HouseAffairs(SimState s, List<Affair> list)
    {
        var h = s.Houses;
        var net = s.Network;
        var bank = net.PrivateBanks.GetValueOrDefault("armenian");
        list.Add(new("houses:bank", Trade, "The Armenian bank", h.Bank ? "It gathers savings and lends to the merchants who build in İzmir." : "A licence lets them lend to the merchants who build here. The ulema call it usury. It cannot be taken back.",
            bank is null ? [] : [$"Deposits {bank.Book.Deposits:N0}, lent out {bank.Book.Advances:N0}", $"Selanik money-changers hold {net.Banks["selanik"].Reserve:N0} against {net.Banks["selanik"].Deposits:N0} of savings"],
            h.Bank ? [] : [House(s, $"Grant the licence · they pay {MerchantHouses.BankFee:N0}", "bank")]));
        var company = net.Companies.GetValueOrDefault("silk");
        list.Add(new("houses:company", Trade, "The silk company", h.Company ? "Trade +6% for good. Its partners share what it earns." : "Three houses pool their money. Trade +6% for good, merchants stronger, guilds angry. It cannot be taken back.",
            company is null ? [] : [.. company.Shares.OrderByDescending(x => x.Value).Select(x => $"{MerchantHouses.HouseName(x.Key)}: {100 * x.Value / company.Capital}%")],
            h.Company ? [] : [House(s, $"Grant the charter · they pay {MerchantHouses.CompanyFee:N0}", "company")]));
        list.Add(new("houses:insurance", Trade, "Ships to the west", "Each autumn a merchant ship sails west. If it is lost uninsured, the merchants blame the city. The Franks write the policies.",
            [h.InsuranceLaw ? "Insurance is required" : "Insurance is not required", .. h.Voyages.TakeLast(3).Reverse().Select(v => v.Sale == 0 ? $"{v.Year}: lost, {(v.Insured ? $"insurers paid {v.Claim:N0}" : "not insured")}" : $"{v.Year}: sold for {v.Sale:N0}, cost {v.Outlay:N0}")],
            [h.InsuranceLaw ? House(s, "Drop the requirement", "insurance", "off") : House(s, "Require insurance", "insurance", "on")]));
        if (s.Works.Enabled)
        {
            var cost = MerchantHouses.TenderUnits * MerchantHouses.TenderAsk(s);
            list.Add(new("houses:tender", Trade, "Tender for timber and stone", "Half a year of timber and stone for the builders' yard. The iron still has to come from abroad.",
                s.Works.SuppliedUntil > s.Week ? [$"Supplied for {s.Works.SuppliedUntil - s.Week} more weeks"] : [],
                [House(s, $"Open tender · up to {cost:N0}", "tender", "open"), .. PublicTender.Connected(s) ? new[] { House(s, "Favour the merchants you are tied to (an inspector may notice)", "tender", "merchant") } : []]));
        }
        var port = net.Port!;
        list.Add(new("houses:port", Province, "İzmir harbour works", "Quays wear down. Without repair fewer goods pass between the cities.", [$"Wear {port.Wear}%, handles {port.Capacity(35)} units a load"],
            [port.Defer ? House(s, "Pay for repairs again", "upkeep", "izmir:pay") : House(s, "Put off repairs", "upkeep", "izmir:defer")]));
        foreach (var (id, city) in s.Cities.OrderBy(c => c.Key, StringComparer.Ordinal))
        {
            var fields = city.Fields!;
            var lines = new List<string> { $"Soil {fields.Fertility}%, worked by {fields.Current.ToString().ToLowerInvariant()}", $"Business: {city.Cycle!.Phase switch { Sim.Trade.CyclePhase.Contraction => "shrinking", Sim.Trade.CyclePhase.Recovery => "recovering", Sim.Trade.CyclePhase.Growth => "growing", _ => "steady" }}" };
            if (net.Specialties.TryGetValue(id, out var craft)) lines.Add($"Masters {net.Trades[id].Masters} of {craft.RequiredMasters} needed for fine cloth, quality {craft.Grade} of 20");
            lines.AddRange(net.Hoards.Where(x => x.City == id).OrderBy(x => x.Trader, StringComparer.Ordinal).Select(x => $"{MerchantHouses.HouseName(x.Trader)} hold back {x.Units} {x.Good.Replace('_', ' ')}"));
            if (net.Leases.TryGetValue(id, out var lease) && lease.Arrears > 0) lines.Add($"{MerchantHouses.HouseName(lease.Tenant)} owe {lease.Arrears:N0} in rent");
            var actions = new List<AffairAction>
            {
                House(s, "Rest a third of the land each year (steady)", "fields", $"{id}:rotation"),
                House(s, "Plough everything (more now, tired soil later)", "fields", $"{id}:continuous"),
                House(s, "Leave the land fallow (no harvest, soil recovers)", "fields", $"{id}:fallow"),
            };
            if (craft is not null) actions.Add(House(s, $"Pay masters to settle there · {MerchantHouses.Stipend}", "masters", id));
            if (net.Hoards.Any(x => x.City == id)) actions.Add(House(s, "Force the stores open (merchants −6, peasants +3)", "release", id));
            if (city.RoadComplete) actions.Add(net.Roads[id].Defer ? House(s, "Repair the road again", "upkeep", $"{id}:pay") : House(s, "Put off road repairs", "upkeep", $"{id}:defer"));
            list.Add(new($"houses:{id}", Province, $"Fields and workshops of {city.Name}", "Its harvest, craftsmen and traders shape what İzmir can buy and what Istanbul demands.", [.. lines], [.. actions]));
        }
    }

    private static void SocietyAffairs(SimState s, List<Affair> list)
    {
        if (!s.Features.Politics || !s.Governor.Locked) return;
        var sc = s.Schools;
        list.Add(new("schools", Society, "Endowed schools", $"{sc.Schools} school(s), {sc.Graduates} graduates. Built and kept from the endowment's own funds.",
            [$"Access {sc.Access(s):P0} of school-age children"],
            [new($"Found a school · {Endowments.Sponsor} (the endowment pays the other {Endowments.FoundCost:N0}" + (s.Works.Enabled ? ", the scholars learn faster)" : ")"), new("endow", Choice: "found"), sc.Blocker(s, "found")),
             .. sc.Schools > 0 ? new[] { new AffairAction("Close a school", new("endow", Choice: "close"), sc.Blocker(s, "close")) } : []]));
    }

    private static void SetupAffairs(SimState s, List<Affair> list)
    {
        list.Add(new("event_mode", Setup, "Course of history", "Historical events at their dates, or shifted by chance.", [],
            [new("Historical", new("event_mode", Choice: "historical", Value: 0)), new("Alternative", new("event_mode", Choice: "alternative", Value: 50))]));
        if (!s.Features.Trade) return;
        foreach (var (id, city) in s.Cities.OrderBy(c => c.Key, StringComparer.Ordinal))
        {
            var rival = s.Network.Rivals.Contains(id);
            list.Add(new($"setup:{id}", Setup, city.Name, rival ? "Runs its own economy." : "Follows İzmir's lead.", [],
                [new(rival ? "Let İzmir lead it" : "Let it run its own economy", new("regional_management", id, rival ? 0 : 1)),
                 .. s.Routes.Where(_ => city.Innovation == null).Select(r => new AffairAction($"Give it a new technique from the {r.Id} line", new("city_technique", id, Choice: r.Id)))]));
        }
    }
}
