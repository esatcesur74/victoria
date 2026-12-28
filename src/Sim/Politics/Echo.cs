using System.Text.Json;
using Sim.Core;
using Sim.Economy;
using Sim.Integration;

namespace Sim.Politics;

public sealed class EchoMark
{
    public string Key { get; set; } = "";
    public string Estate { get; set; } = "";
    public int Points { get; set; }
    public int Until { get; set; }
}

public sealed record Reaction(string Estate, double Points);

// Nothing the governor decides passes unnoticed. Decisions that already move the estates through
// their own system are left as they are; every other one leaves a mark here for a while: somebody
// gains by it, somebody loses. The same decision taken twice renews its mark instead of adding one.
// Only in games begun with the construction start, so older balance runs are unchanged.
// All numbers are game-balance assumptions. Estates are named by the part they play in Izmir.
public sealed class Echo
{
    public const int Weeks = 52, WorkWeeks = 26, MostPoints = 8;
    public List<EchoMark> Marks { get; set; } = [];

    // Decisions with an estate effect of their own, or none that anybody in the city could see.
    private static readonly HashSet<string> Silent =
    [
        // Settings of the game and its bookkeeping.
        "event_mode", "goal", "mode", "restore_review", "free_play", "pause", "city_buffer", "automation_limit", "regional_management", "construction_start", "houses_start", "build_cancel",
        "remittance_relief", "city_order", "invite_city",
        // These move the estates themselves, now or in the weeks after.
        "city_path", "year_plan", "works_claim", "way", "war_event", "bribe", "petition", "event_chain", "steward_decision", "appoint_steward", "customs", "tithe", "export_ban", "price_cap",
        "enforcement", "community", "society", "vacuum", "rights", "autonomy", "accession", "governor", "favor_review", "estate_alliance", "compact", "compact_pledge", "meddle", "war_finance", "granary_relief",
        "event_option", "tax_farm", "audit_farm", "buyback_farm", "court", "focus", "bill_mandate", "privilege_crisis", "plot", "embargo", "surat_concession", "relocate", "quarter", "rumour", "case",
    ];

    // What a decision means to the estates; empty for a silent one.
    public static (string Estate, int Points)[] Of(SimState s, PlayerCommand c) => Silent.Contains(c.Type) ? [] : c.Type switch
    {
        "build" => [.. Builds(c.Target, c.Choice)],
        "pledge" => Pledge.All.FirstOrDefault(k => k.Id == c.Choice) is { } k ? [(k.Estate, 2), (k.Estate == "koyluler" ? "yeniceri" : "koyluler", -1)] : [],
        "city_patron" => [(c.Choice, 2), (c.Choice == "koyluler" ? "yeniceri" : "koyluler", -1)],
        "court_lobby" => [("tuccarlar", 1), ("ulema", -1)],
        "petition_centre" => [("koyluler", 2), ("tuccarlar", -1)],
        // Whoever gains by a law notes who brought it; the guard and the purse have friends of their own.
        "law" => c.Choice.Split(':') switch
        {
            ["propose", var id] when CityWorks.AllLaws.FirstOrDefault(l => l.Id == id) is { } law => [.. law.Likes.Select(l => (l.Estate, Math.Sign(l.Points)))],
            ["quiet", _] => [("ulema", -1)], ["withdraw"] => [("yeniceri", -1), ("ulema", 1)],
            ["guard"] => [("yeniceri", 2), ("ulema", -1)], ["coins"] => [("koyluler", 1), ("tuccarlar", -1)], ["grant"] => [("loncalar", 1), ("tuccarlar", -1)], _ => [],
        },
        // Who gets the work on a great site, and what becomes of a crack.
        "great" => c.Choice switch
        {
            "begin:own" => [("loncalar", 3), ("tuccarlar", -1)], "begin:foreign" => [("frenk_konsolosluklari", 3), ("loncalar", -3)], "begin:levy" => [("koyluler", -5), ("tuccarlar", 1)],
            "mend" => [("loncalar", 2), ("koyluler", -1)], "redo" => [("ulema", 2), ("tuccarlar", -1)], "hide" => [("ulema", -4), ("loncalar", -2)], _ => [],
        },
        "ready" => Integration.Dangers.All.FirstOrDefault(d => d.Id == c.Target) is not { } danger ? [] : [.. danger.Raise.Select(r => (r.Estate, c.Choice == "less" ? -r.Points : r.Points))],
        // Whoever came with an open hand notes what was put into it. The foundations have friends of their own.
        "coffers" when c.Target == "answer" => c.Choice.Split(':') switch
        {
            ["crown", "lend"] => [("yeniceri", 2), ("koyluler", -2)], ["crown", "give"] => [("yeniceri", 1), ("tuccarlar", -2)], ["crown", _] => [("koyluler", 1), ("yeniceri", -2)],
            ["country", "lend"] => [("tuccarlar", 3), ("loncalar", -2)], ["country", "goods"] => [("loncalar", 3), ("tuccarlar", -1)], ["country", _] => [("ulema", 1), ("tuccarlar", -2)],
            ["soldiers", "pay"] => [("yeniceri", 6), ("koyluler", -2)], ["soldiers", "work"] => [("yeniceri", 2), ("tuccarlar", 2), ("koyluler", -1)], ["soldiers", _] => [("yeniceri", -7), ("ulema", 1)],
            ["poor", "pay"] => [("koyluler", 5), ("tuccarlar", -2)], ["poor", "work"] => [("koyluler", 2), ("loncalar", -2)], ["poor", _] => [("koyluler", -5), ("yeniceri", 1)],
            [var who, var answer] => Integration.Coffers.Heard(who, answer), _ => [],
        },
        "pain" => Integration.GrowingPains.Heard(c.Target, c.Choice),
        "standing" => Integration.Standing.Heard(c.Target, c.Choice),
        "shops" => Integration.CrownShops.Heard(s, c.Target, c.Choice),
        "outskirts" => Integration.Outskirts.Heard(c.Target, c.Choice),
        "aftermath" => Aftermath.Sequels.FirstOrDefault(x => x.Id == c.Target)?.Outcomes.FirstOrDefault(o => o.Id == c.Choice)?.Felt ?? [],
        "straits" => c.Choice switch
        {
            "half" => [("koyluler", -4), ("yeniceri", -3), ("loncalar", -1), ("tuccarlar", 2)],
            "settle" => [("tuccarlar", -6), ("loncalar", -4), ("koyluler", -3), ("yeniceri", -3), ("ulema", -2), ("frenk_konsolosluklari", -4)],
            "offices" => [("tuccarlar", 4), ("loncalar", -4), ("koyluler", -2)], "plate" => [("ulema", -8), ("yeniceri", 2), ("koyluler", -1)],
            "commons" => [("koyluler", -7), ("tuccarlar", 4), ("ulema", -1)], "crown" => [("yeniceri", 3), ("koyluler", -3), ("tuccarlar", -2)], _ => [],
        },
        // Whoever is asked for money feels needed; the one who was passed over does not. A seat is noticed by whoever sits opposite.
        "lender" => c.Choice switch
        {
            "shop" or "word" => [(c.Target, 2), (Integration.Ministries.Rival(c.Target), -2)], "pay" or "due:pay" => [(c.Target, 1)],
            "due:shop" => [(c.Target, 2), ("loncalar", -2), ("koyluler", -1)], "due:right" or "due:seat" => [(c.Target, 1), (Integration.Ministries.Rival(c.Target), -3)],
            "due:wait" => [(c.Target, -3)], "due:refuse" => [("koyluler", 1)], _ => [],
        },
        // A stance is felt for as long as the age lasts, and by its own rules; the rest is noticed like any other money.
        "age" => c.Choice switch { "hold" => [("ulema", 1), ("tuccarlar", -1)], "ease" => [("koyluler", 2), ("loncalar", 1), ("yeniceri", -1)], _ => [("ulema", -1)] },
        "term" => Integration.Terms.Heard(c.Choice),
        "mastery" => Integration.Masteries.Heard(c.Target, c.Choice),
        "ministry" when c.Target == "cabinet" => c.Choice switch
        {
            "neither" => [("ulema", -1)], "two" => [("koyluler", 1)], "feast" => [("koyluler", -1), ("tuccarlar", 1)], "ignore" => [("yeniceri", -1)],
            "seat" or "right" => [("koyluler", -1), ("loncalar", -1)], "pay" => [("koyluler", -2)], "refuse" => [("koyluler", 1)], "break" => [("koyluler", 1)], _ => [("ulema", 1)],
        },
        "ministry" => c.Choice == "own" ? [("ulema", 1), ("yeniceri", -1)] : c.Choice == "empty" ? [("ulema", -1)] : [(c.Choice, 1), (Integration.Ministries.Rival(c.Choice), -2)],
        "dues" => c.Choice switch
        {
            "watch" => [("ulema", 2), ("frenk_konsolosluklari", -3)], "wink" => [("koyluler", 3), ("frenk_konsolosluklari", 3), ("ulema", -4), ("yeniceri", 1)], "licence" => [("tuccarlar", 3), ("ulema", -1), ("loncalar", -3)],
            "plain" => [("koyluler", 1), ("tuccarlar", -1)], "dear" => [("yeniceri", 2), ("koyluler", -5), ("ulema", -1)], "pawn" => [("tuccarlar", 3), ("koyluler", -2)],
            "free" => [("tuccarlar", 2), ("yeniceri", -2)], "court" => [("yeniceri", 5), ("tuccarlar", -5), ("loncalar", -1)], "julfa" => [("tuccarlar", 3), ("ulema", -3)],
            "custom" => [("tuccarlar", 1), ("ulema", -1)], "toll" => [("yeniceri", 2), ("ulema", -5), ("koyluler", -2)], "alms" => [("ulema", 4), ("koyluler", 3), ("tuccarlar", -3)],
            "high" => [("yeniceri", 3), ("koyluler", 1), ("tuccarlar", -4)], "usual" => [("koyluler", 1), ("tuccarlar", -1)], "open" => [("tuccarlar", 5), ("loncalar", -3), ("yeniceri", -1)],
            "scales" => [("tuccarlar", 1), ("yeniceri", -1)], "twice" => [("yeniceri", 3), ("tuccarlar", -5), ("loncalar", -1)], "farm" => [("tuccarlar", 3), ("loncalar", -3), ("ulema", -1)],
            "bolts" => [("yeniceri", 1), ("loncalar", -1)], "thin" => [("loncalar", 3), ("tuccarlar", 2), ("yeniceri", -7)], "wool" => [("loncalar", 4), ("yeniceri", 3), ("frenk_konsolosluklari", -5), ("tuccarlar", -2)],
            "beans" => [("tuccarlar", 2), ("ulema", -1)], "corner" => [("yeniceri", 3), ("tuccarlar", -4), ("koyluler", -2)], "holy" => [("ulema", 6), ("koyluler", 1), ("tuccarlar", -3)],
            "share" => [("loncalar", 1), ("tuccarlar", -1)], "hold" => [("tuccarlar", 4), ("yeniceri", -5), ("koyluler", -3), ("ulema", -2)], "loaf" => [("yeniceri", 4), ("koyluler", 3), ("loncalar", -2), ("tuccarlar", -3)],
            "bushel" => [("tuccarlar", 1), ("koyluler", -1)], "heap" => [("koyluler", 3), ("yeniceri", -4), ("tuccarlar", -3)], "office" => [("koyluler", 2), ("loncalar", -3), ("yeniceri", -1)],
            "stamp" => [("koyluler", 1), ("tuccarlar", -1)], "heavy" => [("yeniceri", 3), ("koyluler", 1), ("tuccarlar", -4)], "contract" => [("tuccarlar", 3), ("koyluler", -2), ("ulema", -1)],
            "written" => [("tuccarlar", 1), ("ulema", -1)], "lids" => [("koyluler", 2), ("yeniceri", 1), ("tuccarlar", -6)], "genoese" => [("tuccarlar", 2), ("yeniceri", -2), ("koyluler", -2)],
            "gauge" => [("koyluler", 1), ("tuccarlar", -1)], "arrears" => [("tuccarlar", -4), ("yeniceri", -3), ("koyluler", 2)], "farmed" => [("tuccarlar", 3), ("yeniceri", -3), ("ulema", -1)],
            "custom_rate" => [("tuccarlar", 1), ("ulema", -1)], "bales" => [("tuccarlar", -5), ("loncalar", -1), ("yeniceri", 2)], "ferrymen" => [("tuccarlar", 2), ("koyluler", -3), ("ulema", -1)],
            "gate_rate" => [("tuccarlar", 1), ("koyluler", -1)], "every_cart" => [("tuccarlar", -5), ("loncalar", -2), ("yeniceri", 2)], "palace_men" => [("koyluler", 5), ("ulema", -4), ("tuccarlar", -2)],
            "boat_stamp" => [("tuccarlar", 1), ("ulema", -1)], "every_koku" => [("tuccarlar", -5), ("koyluler", -2), ("yeniceri", 2)], "one_house" => [("tuccarlar", 4), ("loncalar", -3), ("koyluler", -2)],
            "old_custom" => [("tuccarlar", 1), ("yeniceri", -1)], "every_sail" => [("yeniceri", 4), ("tuccarlar", -5), ("loncalar", -2)], "captains_lease" => [("yeniceri", 5), ("koyluler", -4), ("tuccarlar", -2)],
            "three_in_hundred" => [("loncalar", 1), ("yeniceri", -1)], "every_licence" => [("yeniceri", 3), ("loncalar", -6), ("tuccarlar", -1)], "alcalde_lease" => [("tuccarlar", 4), ("loncalar", -4), ("ulema", -2)],
            "one_slab" => [("tuccarlar", 1), ("yeniceri", -1)], "every_load" => [("yeniceri", 3), ("tuccarlar", -6), ("koyluler", -1)], "kasbah_lease" => [("yeniceri", 5), ("tuccarlar", -3), ("ulema", -3)],
            "two_in_hundred" => [("loncalar", 1), ("yeniceri", -1)], "every_basket" => [("yeniceri", 2), ("koyluler", -6), ("loncalar", -2)], "consulado_farm" => [("tuccarlar", 5), ("koyluler", -3), ("loncalar", -3)], _ => [],
        },
        "ground" => c.Choice switch
        {
            "whole" => [("koyluler", 2), ("loncalar", 2), ("tuccarlar", -1)], "half" => [("tuccarlar", 1), ("koyluler", -2)],
            "levy" => [("koyluler", -6), ("tuccarlar", 2), ("ulema", -1)], "none" => [("koyluler", -4), ("yeniceri", 1)], _ => [],
        },
        "danger" => c.Choice switch
        {
            "shut" => [("ulema", 2), ("tuccarlar", -5)], "wait" => [("ulema", 2), ("tuccarlar", -2)], "galleys" => [("yeniceri", 3), ("koyluler", -1)], "port" => [("tuccarlar", -4), ("loncalar", -1)],
            "tribute" => [("tuccarlar", 2), ("yeniceri", -5)], "kilns" => [("loncalar", -4), ("koyluler", 1)], "gap" => [("koyluler", -3), ("yeniceri", 1)], "none" => [("ulema", -2)],
            "stone" => [("loncalar", 3), ("koyluler", -2)], "wood" => [("koyluler", 1), ("ulema", -2)], _ => [],
        },
        "crews" => c.Value > 0 ? [("loncalar", 2), ("koyluler", -1)] : [("loncalar", -2), ("tuccarlar", 1)],
        "trade_close" => [("loncalar", -4), ("koyluler", -1), ("tuccarlar", 1)],
        "study" when c.Target == "schools" => c.Value > 0 ? [("ulema", 2), ("yeniceri", -1)] : [("ulema", -2)],
        "study" => CityWorks.Studies.FirstOrDefault(x => x.Id == c.Target)?.Field switch
        {
            "land" => [("koyluler", 1), ("tuccarlar", -1)], "craft" => [("tuccarlar", 1), ("loncalar", -1)], "sea" => [("tuccarlar", 1), ("koyluler", -1)], "state" => [("yeniceri", 1), ("ulema", -1)], _ => []
        },
        "abroad" => c.Choice.Split(':')[0] switch
        {
            "gift" => [("frenk_konsolosluklari", 1), ("tuccarlar", 1), ("ulema", -1), ("koyluler", -1)],
            "whisper" => [("frenk_konsolosluklari", -3), ("yeniceri", 1)],
            "tale" => Trade.ForeignMarkets.Heard(c.Choice),
            // Coins leave the city for a hill nobody here has seen. Food and raw material frighten farmers, finished goods the masters.
            "hold" => CityWorks.IsFood(c.Choice[5..]) ? [("tuccarlar", 4), ("frenk_konsolosluklari", 2), ("koyluler", -4), ("ulema", -1)] : [("tuccarlar", 4), ("frenk_konsolosluklari", 2), ("loncalar", -3), ("koyluler", -2)],
            "bring" => [("loncalar", 1), ("koyluler", 1), ("tuccarlar", -2)], "vend" => [("tuccarlar", 2), ("koyluler", -2), ("loncalar", -1)],
            "calm" => [("tuccarlar", 2), ("koyluler", -2), ("yeniceri", -1)], "brave" => [("yeniceri", 2), ("tuccarlar", -2)], "quit" => [("koyluler", 2), ("tuccarlar", -3)],
            "sail" => [("tuccarlar", 3), ("ulema", -1), ("yeniceri", -1)],
            // Bread from abroad pleases the street; finished goods from abroad take the masters' customers.
            "order" when c.Value > 0 => CityWorks.IsFood(c.Choice[6..]) ? [("koyluler", -1), ("yeniceri", 1)] : CityWorks.YardGoods.Contains(c.Choice[6..]) || c.Choice[6..] == "seed" ? [("tuccarlar", 1)] : [("tuccarlar", 1), ("loncalar", -1)],
            _ => [],
        },
        "rival" => c.Choice switch
        {
            "press" => [("tuccarlar", 2), ("loncalar", -2), ("koyluler", -1)],
            "lure" => [("loncalar", -3), ("tuccarlar", 1), ("ulema", 1)],
            "truce" => [("loncalar", 1), ("ulema", 1), ("tuccarlar", -2)],
            "break" => [("tuccarlar", 1), ("yeniceri", 1), ("ulema", -3)],
            "ruin" => [("tuccarlar", 4), ("yeniceri", 1), ("ulema", -2), ("koyluler", -1)], _ => [],
        },
        "houses" => c.Target switch
        {
            "bank" => [("tuccarlar", 3), ("ulema", -3)], "company" => [("tuccarlar", 3), ("loncalar", -3)],
            "insurance" => c.Choice == "on" ? [("frenk_konsolosluklari", 2), ("tuccarlar", -1)] : [("frenk_konsolosluklari", -2), ("tuccarlar", 1)],
            "tender" => c.Choice == "merchant" ? [("tuccarlar", 3), ("loncalar", -3)] : [("loncalar", 1), ("tuccarlar", 1)],
            "upkeep" => c.Choice.EndsWith("defer") ? [("tuccarlar", -2)] : [("tuccarlar", 1), ("koyluler", -1)],
            "fields" => [("koyluler", c.Choice.EndsWith("fallow") ? 1 : -1)], "masters" => [("loncalar", -2), ("tuccarlar", 1)], _ => [("tuccarlar", 1), ("koyluler", -1)],
        },
        "agent" => c.Choice == "dismiss" ? [("yeniceri", 1)] : c.Target == "kacakci" ? [("tuccarlar", 2), ("ulema", -3)] : [("yeniceri", -1), ("tuccarlar", 1)],
        "office" => c.Choice == Offices.Merit ? [("ulema", 1), ("yeniceri", -2)] : c.Choice == "dismiss" ? [("ulema", -1)] : [("yeniceri", 2), ("ulema", -2)],
        "diplomacy" => c.Choice.StartsWith("reject") ? [("ulema", 1), ("frenk_konsolosluklari", -2)] : [("tuccarlar", 2), ("frenk_konsolosluklari", 2), ("yeniceri", -2)],
        "sakiz_pact" => c.Choice == "sign" ? [("tuccarlar", 2), ("yeniceri", -2)] : [("yeniceri", 2), ("tuccarlar", -3)],
        "league" => c.Choice == "leave" ? [("tuccarlar", -2), ("yeniceri", 1)] : c.Choice == "savunma" ? [("yeniceri", 2), ("koyluler", -1)] : [("tuccarlar", 2), ("loncalar", -1)],
        "dynasty" => c.Choice == "end" ? [("ulema", -1), ("frenk_konsolosluklari", -1)] : [("yeniceri", 1), ("koyluler", -2)],
        "family" => [("ulema", 1), ("koyluler", -1)],
        "declare" => c.Choice == "full" ? [("ulema", 2), ("tuccarlar", -1)] : [("tuccarlar", 1)],
        "fine" => c.Choice == "pay" ? [("ulema", 1), ("loncalar", 1)] : [("ulema", -2), ("yeniceri", 1)],
        "recuse" => [("ulema", 2)],
        "intel" => [("yeniceri", 1), ("tuccarlar", -1)],
        "asylum" => c.Choice switch { "accept" => [("ulema", 2), ("koyluler", -2)], "keep" => [("ulema", 1), ("frenk_konsolosluklari", -2)], "extradite" or "handover" => [("ulema", -2), ("frenk_konsolosluklari", 2)], _ => [("koyluler", 1), ("ulema", -1)] },
        "endow" => c.Choice == "close" ? [("ulema", -4)] : [("ulema", 3), ("yeniceri", -1)],
        "guild_rate" => c.Value >= .15 ? [("loncalar", -4), ("yeniceri", 1)] : c.Value <= .05 ? [("loncalar", 3), ("yeniceri", -2)] : [("loncalar", -1)],
        "procurement_subsidy" => c.Value > 0 ? [("loncalar", 2), ("tuccarlar", -2)] : [("loncalar", -2), ("tuccarlar", 1)],
        "bread_priority" => c.Choice == "port" ? [("yeniceri", 1), ("koyluler", -2)] : c.Choice == "inland" ? [("koyluler", 2), ("tuccarlar", -1)] : [("koyluler", 1)],
        "district_relief" => [("koyluler", 2), ("tuccarlar", -1)],
        "ship_relief" or "istanbul_quota_only" => [("tuccarlar", 1), ("koyluler", -1)],
        "grain_petition" => [("koyluler", 2), ("yeniceri", -1)],
        "port_charter" => [("tuccarlar", 2), ("loncalar", -1)],
        "textile_training" or "city_training" or "city_technique" => [("loncalar", -1), ("tuccarlar", 1)],
        "cloth_order" or "cotton_grant" => [("loncalar", 2), ("koyluler", -1)],
        "textile_partnership" => [("tuccarlar", 2), ("loncalar", -2)],
        "leave_partnership" or "close_workshop" => [("loncalar", -2), ("ulema", 1)],
        "permit" => [("tuccarlar", 2), ("loncalar", -1)],
        "public_build" => [("koyluler", 2), ("tuccarlar", -1)],
        "method" => [("loncalar", -2), ("tuccarlar", 1)],
        "milling" => [("tuccarlar", 1), ("koyluler", -1)],
        "warehouse_buy" => [("koyluler", 1), ("tuccarlar", -1)],
        "warehouse_sell" => [("tuccarlar", 1), ("koyluler", -1)],
        "borrow" or "term_credit" => [("tuccarlar", 1), ("ulema", -2)],
        "repay" or "pay_term_credit" or "restore_credit" => [("ulema", 1), ("tuccarlar", 1), ("yeniceri", -1)],
        "bill_registry" or "purchase_claim" or "discount_bills" => [("tuccarlar", 2), ("ulema", -2)],
        "schedule_remittance" => [("tuccarlar", 1), ("yeniceri", -1)],
        "pay_deferred" or "inspection_restitution" => [("ulema", 1)],
        "city_trade" or "fair_accept" or "reroute_import" => [("tuccarlar", 1), ("loncalar", -1)],
        "city_concede" => [("koyluler", 1), ("yeniceri", -1)],
        "city_counter" => [("yeniceri", 1), ("koyluler", -1)],
        "city_road" or "city_expand" or "compact_build" => [("koyluler", 1), ("tuccarlar", 1), ("yeniceri", -1)],
        "city_advance" or "city_grant" => [("koyluler", 1), ("tuccarlar", -1)],
        "city_repay" or "central_share" => [("yeniceri", 1), ("koyluler", -1)],
        "city_governance" or "city_institution" or "institution_objection" => [("ulema", 1), ("yeniceri", -1)],
        "guild_mediation" => c.Choice switch { "narh" => [("loncalar", 2), ("tuccarlar", -2)], "ortaklik" => [("tuccarlar", 2), ("loncalar", -2)], _ => [("ulema", 2)] },
        "city_crisis" => [("koyluler", 1), ("yeniceri", -1)],
        "city_tax" => [("koyluler", c.Value > .1 ? -2 : 1), ("tuccarlar", 1)],
        "venture" => [("tuccarlar", 2), ("ulema", -1)],
        _ => [],
    };

    public static bool Answers(string command) => Silent.Contains(command);

    // Works please those who live by them and those who pay; hands and money are missed elsewhere.
    private static IEnumerable<(string, int)> Builds(string def, string funder)
    {
        yield return funder switch { "merchants" => ("tuccarlar", 1), "vakif" => ("ulema", 1), _ => ("yeniceri", 1) };
        yield return funder switch { "merchants" => ("ulema", -1), "vakif" => ("tuccarlar", -1), _ => ("ulema", -1) };
        switch (CityWorks.Groups.FirstOrDefault(g => g.Works.Contains(def))?.Id)
        {
            case "land": yield return ("koyluler", 1); break;
            case "table": yield return ("koyluler", 1); break;
            case "materials" or "workshops": yield return ("loncalar", 1); yield return ("koyluler", -1); break;
            case "town": yield return ("loncalar", 1); yield return ("ulema", -1); break;
        }
    }

    public void Hear(SimState s, PlayerCommand c)
    {
        if (!s.Works.Enabled || s.GameOver) return;
        var said = Of(s, c);
        if (said.Length == 0 && c.Type != "abroad") return;
        var key = c.Type switch { "abroad" => $"abroad:{c.Target}:{(c.Choice.Contains(':') ? c.Choice : "gift")}", "study" => c.Target == "schools" ? "schools" : "study", "build" => $"build:{c.Target}", "law" => "law", "great" when !c.Choice.StartsWith("begin") => $"crack:{c.Target}", "coffers" => $"coffers:{c.Choice.Split(':')[0]}", _ => $"{c.Type}:{c.Target}" };
        Marks.RemoveAll(m => m.Key == key);
        foreach (var (part, points) in said)
            if (Whose(s, part) is { } estate)
                Marks.Add(new() { Key = key, Estate = estate, Points = points, Until = s.Week + (c.Type is "build" or "abroad" ? WorkWeeks : Weeks) });
    }

    // The local estate that plays the part; some decisions name the estate itself.
    private static string? Whose(SimState s, string part) => s.Works.Local(part) is { Length: > 0 } local && s.Estates.ContainsKey(local) ? local : s.Estates.ContainsKey(part) ? part : null;

    public void Step(SimState s) => Marks.RemoveAll(m => s.Week + 1 >= m.Until);

    public double Opinion(int week, string estate) => Math.Clamp(Marks.Where(m => m.Estate == estate && week < m.Until).Sum(m => m.Points), -MostPoints, MostPoints);

    // ---- what the player sees before deciding --------------------------------------------

    // Takes the decision in a copy of the game and compares how content each estate is heading to be.
    // So the page shows what the rules really do, whichever system does it. Null: refused right now.
    public static Reaction[]? Preview(SimState s, IEnumerable<PlayerCommand> commands) => Previews(s, [commands])[0];

    // Several decisions against the same week; the game is written down only once.
    public static Reaction[]?[] Previews(SimState s, IEnumerable<IEnumerable<PlayerCommand>> choices)
    {
        var review = s.ReviewCheckpointJson;
        s.ReviewCheckpointJson = null; // half of a save, and no decision shown here reads it
        string page;
        try { page = JsonSerializer.Serialize(s, Data.Definitions.Json); }
        finally { s.ReviewCheckpointJson = review; }
        var before = s.Estates.Keys.ToDictionary(e => e, e => EstateSystem.Target(s, e));
        return [.. choices.Select(commands =>
        {
            var copy = JsonSerializer.Deserialize<SimState>(page, Data.Definitions.Json)!;
            copy.Defs = s.Defs;
            try { foreach (var c in commands) CommandHandler.Execute(copy, c); }
            catch (Exception e) when (e is InvalidOperationException or ArgumentException or KeyNotFoundException) { return null; }
            return before.Keys.Select(e => new Reaction(e, Math.Round(EstateSystem.Target(copy, e) - before[e], 1))).Where(r => Math.Abs(r.Points) >= .5).OrderByDescending(r => r.Points).ToArray();
        })];
    }

    // The same for a decision that only leaves a mark, without playing it: cheap enough for every card of a page.
    public static Reaction[] Says(SimState s, PlayerCommand c) =>
        [.. Of(s, c).GroupBy(x => Whose(s, x.Estate)).Where(g => g.Key is not null).Select(g => new Reaction(g.Key!, g.Sum(x => x.Points))).Where(r => r.Points != 0).OrderByDescending(r => r.Points)];
}
