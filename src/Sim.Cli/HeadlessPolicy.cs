using Sim.Core;
using Sim.Economy;
namespace Sim.Cli;

/// <summary>A repeatable administrator for balance runs, using only player commands.</summary>
public sealed class HeadlessPolicy(string name)
{
    public static readonly string[] Names = ["baseline", "caretaker", "grain", "trade", "craft", "smuggler", "regional", "finance"];
    private bool Managed => name != "baseline";

    // INT-17: a start without a rule (another jurisdiction) or goal simply skips that step.
    private static void Try(SimState s, PlayerCommand c)
    {
        if (c.Type == "enforcement" && !s.Defs.Rules.ContainsKey(c.Target)) return;
        if (c.Type == "goal" && !s.Defs.Goals.ContainsKey(c.Target)) return;
        CommandHandler.Execute(s, c);
    }

    public void Initialize(SimState s)
    {
        if (!Names.Contains(name)) throw new ArgumentException($"Unknown policy: {name}");
        if(!Managed||!s.Features.Politics)return;
        Try(s,new("enforcement","memnu_meta",Choice:name == "smuggler" ? "lax" : "strict"));
        var goals = name switch
        {
            "grain" => new[] { "population_5000", "crete_provisioning", "plague_survival" },
            "craft" => ["market_hub", "trade_10000", "plague_survival"],
            _ => ["trade_10000", "consulate", "plague_survival"]
        };
        foreach(var id in goals)
            if(!s.CompletedGoals.Contains(id)&&s.ActiveGoals.Count<3)Try(s,new("goal",id,1));
        if (name == "grain")
        {
            // Provisional tuned harvest tithe (round 9): 9.95% puts grain survival at 60%; survival is a sharp function of the century-long treasury drain.
            CommandHandler.Execute(s, new("tithe", Value: 0.0995));
            CommandHandler.Execute(s, new("procurement_subsidy", Value: 1));
        }
        if (name is "trade" or "smuggler") CommandHandler.Execute(s, new("customs", Value: .03));
        if (name == "trade") Try(s, new("enforcement", "ahidname_customs", Choice: "strict"));
        if (name == "craft")
        {
            CommandHandler.Execute(s, new("guild_rate", Value: .02));
            Try(s, new("enforcement", "lonca_izni", Choice: "strict"));
        }
    }

    public void BeforeWeek(SimState s)
    {
        if (name == "grain")
        {
            // Provisional reserve: one year of public wages plus two remittances.
            var payroll = s.Buildings.Where(b => s.Defs.Buildings[b.DefId].PublicWorks)
                .Sum(b => b.Employment.Values.Sum() * b.Wage / s.CurrencyValue) * 52;
            var support = s.PublicArrears < 1 && s.Treasury > payroll + s.Policies.AnnualRemittance * 2;
            if (s.Policies.SubsidizeProcurement != support)
                CommandHandler.Execute(s, new("procurement_subsidy", Value: support ? 1 : 0));
        }
        if(s.PendingEvent is string eventId)
        {
            var choice=Managed&&(eventId=="debasement"||(name != "grain" && eventId=="celali_migration"&&s.Estates["koyluler"].Satisfaction>=45))?1:0;
            CommandHandler.Execute(s,new("event_option",Value:choice));
        }
        if (Managed && s.InspectionRestitution > 0 && s.Treasury > s.Policies.AnnualRemittance * 2)
            CommandHandler.Execute(s, new("inspection_restitution"));
        if (Managed && s.Week < s.DisasterReliefUntil && s.RemittanceRelief == 0 && !s.PostponeRemittance && s.Treasury < s.Policies.AnnualRemittance * 2)
            CommandHandler.Execute(s, new("remittance_relief", Choice: "reduce"));
        var applications = name is "baseline" or "caretaker" ? s.Applications.ToArray() : s.Applications.OrderByDescending(a => Priority(s, a.BuildingId)).ThenBy(a => a.Id, StringComparer.Ordinal).ToArray();
        foreach(var a in applications)
        {
            var approve=(!Managed||HasAvailableWorkers(s,a.BuildingId)) && s.Owners.First(o => o.Id == a.OwnerId).Cash >= a.Cost && !s.Buildings.Any(b => b.SlotId == a.SlotId);
            if (name is "grain" or "craft") approve &= Priority(s, a.BuildingId) > 0;
            CommandHandler.Execute(s,new("permit",a.Id,Choice:approve?"approve":"reject"));
        }
        if (!Managed) return;
        if (name is "regional" or "finance" && s.Features.Politics && s.Features.Trade) ManageRegions(s);
        if (name == "finance") FinancePolicy.Manage(s);
        if (s.Week % 13 == 0 && name != "caretaker")
        {
            if (name == "grain")
            {
                var basis = s.Defs.Goods["bread"].BasePrice;
                var cap = basis * (s.Estates["koyluler"].Satisfaction < 45 ? 1.1 : 1.75);
                CommandHandler.Execute(s, new("price_cap", "bread", cap));
            }
            var desired = name switch { "grain" => "warehouse", "craft" => "bedesten", _ => "port" };
            BuildPublicWork(s, desired);
        }
        if(!s.Features.Storage)return;
        if (name is "craft" or "trade" or "smuggler")
        {
            // Provisional opening order makes an absent cotton supplier investable.
            // Close it as soon as a farm is permitted, including construction time.
            var warehouse = s.Warehouses.FirstOrDefault(w => w.OwnerId == "state");
            if (warehouse is not null)
            {
                var order = s.Buildings.Any(b => b.DefId == "cotton_farm") ? 0 : 80;
                if (warehouse.BuyOrders.GetValueOrDefault("cotton") != order)
                    CommandHandler.Execute(s, new("warehouse_buy", warehouse.Id, order, "cotton"));
            }
        }
        foreach(var warehouse in s.Warehouses)
        foreach(var (id,stock) in warehouse.Stock)
        {
            var harvests=s.Defs.Buildings.Values.Where(b=>b.ProductionMethods.Any(m=>s.Defs.Methods[m].Outputs.ContainsKey(id))).SelectMany(b=>b.HarvestWeeks).ToArray();
            if(harvests.Length==0)continue;
            var weeks=harvests.Min(h=>{var until=(h-s.WeekOfYear+52)%52;return until==0?52:until;});
            var release=stock/Math.Max(1,weeks);
            CommandHandler.Execute(s,new("warehouse_sell",warehouse.Id,release,id));
        }
    }

    private static void ManageWorks(SimState s)
    {
        if (!s.Features.Investment || !s.Features.Storage || s.CityId != "izmir_1600") return;
        var works = s.Compact;
        if (works.Approved != "")
        {
            var partner = Politics.WorksShare.Offer(s);
            var cost = Politics.CityCompact.Cost(works.Approved) - (partner?.Capital ?? 0);
            if (s.Treasury >= cost + 5000)
                CommandHandler.Execute(s, new("compact_build", works.Approved, Choice: partner?.Partner ?? ""));
            return;
        }
        if (works.Project != "")
        {
            if (works.DecisionWeek != s.Week + 1 || works.Support(s, works.Project) >= 60) return;
            var tax = new[] { "tithe", "customs" }
                .Where(t => works.CanPledge(s, t) && works.Support(s, works.Project, t) >= 60)
                .OrderBy(t => s.Revenue.LastYear(t) * (t == "tithe" ? .5 : .4))
                .FirstOrDefault();
            if (tax != null) CommandHandler.Execute(s, new("compact_pledge", tax));
            return;
        }
        if (s.Week % 52 != 0 || works.Building != "" || s.Week < works.NextProposal || s.Treasury < 7500) return;
        var next = new[] { "grain", "caravan" }.Where(id => !works.Built.Contains(id))
            .OrderByDescending(id => works.Support(s, id)).FirstOrDefault();
        if (next != null) CommandHandler.Execute(s, new("compact", next));
    }

    private static void ManageRegions(SimState s)
    {
        RegionalBudget.ReviewTithe(s);
        // Preserve a season of payroll before committing cash to old remittances or new works.
        if (s.MissedRemittances > 0 && s.DeferredRemittance > 0)
        {
            var available = RegionalBudget.PayableCash(s);
            var deposit = s.Remittance.Deposit(s);
            if (available >= s.DeferredRemittance)
                CommandHandler.Execute(s, new("pay_deferred", Value: s.DeferredRemittance));
            else if (deposit > 0 && available >= deposit * 2)
                CommandHandler.Execute(s, new("schedule_remittance", Value: deposit));
        }
        var solvent = s.DeferredRemittance == 0 && s.Remittance.Balance == 0 && s.PublicArrears < 1;
        if (solvent) ManageWorks(s);
        foreach (var (id, town) in s.Cities)
        {
            var advance = s.Council.EmergencyOffer(s, id);
            if (advance > 0) CommandHandler.Execute(s, new("city_advance", id, advance));
            if (town.PetitionDeadline > s.Week)
                CommandHandler.Execute(s, new("city_concede", id));
            if (town.Arrears > 0 && town.Treasury > 0)
                CommandHandler.Execute(s, new("city_repay", id));
        }
        if (s.Week % 13 != 0) return;
        if (s.Fairs.Order == null && Trade.RegionalFairs.Opportunity(s) is { } bid &&
            s.Cities[bid.Seller].Goods[bid.Good].Stock >= bid.Target)
            CommandHandler.Execute(s, new("fair_accept", bid.Buyer, bid.Budget, bid.Seller));
        foreach (var (id, town) in s.Cities.OrderByDescending(x => x.Value.Shortfall).ThenBy(x => x.Key, StringComparer.Ordinal))
        {
            if (s.Council.RoadBlocker(s, id) == null && town.Treasury >= Politics.ProvincialCouncil.RoadMatch + town.LastServiceCost * 13)
                CommandHandler.Execute(s, new("city_road", id));
            if (s.Council.GrantBlocker(s, id) == null)
                CommandHandler.Execute(s, new("city_grant", id));
            if (s.Week == 0 && id == "bursa") CommandHandler.Execute(s, new("central_share", id, 30));
            if (s.Week == 0 && id == "selanik" && town.Policy == "balanced" && town.PolicyUntil <= s.Week)
                CommandHandler.Execute(s, new("city_tax", id, Choice: "relief"));
            // Distinguish seasonal unrest from sustained discontent. Wait a full year
            // before reversing relief for support, but act on unpaid services immediately.
            if (town.Policy == "relief" && s.Week >= town.PolicyUntil &&
                ((town.Support < 55 && s.Week >= town.PolicyUntil + 39) || town.ServiceDebt > 0 || town.AdvanceDue > 0))
                CommandHandler.Execute(s, new("city_tax", id, Choice: "balanced"));
            if (!solvent || !s.Features.Storage || s.Network.Orders.ContainsKey(id) ||
                RegionalBudget.PurchasingRoom(s) < 500) continue;
            if (s.Warehouses.Any(w => w.Id == "state_granary"))
            {
                CommandHandler.Execute(s, new("city_order", id, 500, "buy"));
                CommandHandler.Execute(s, new("warehouse_sell", "state_granary", 10, town.Product));
            }
        }
    }

    private int Priority(SimState s, string buildingId)
    {
        var b = s.Defs.Buildings[buildingId];
        return name switch
        {
            "grain" => b.Sector is "agriculture" or "food" || b.StorageCapacity > 0 ? 2 : 0,
            "craft" when buildingId == "weaver" => 5,
            "craft" when buildingId is "cotton_spinner" or "cotton_farm" => 4,
            "craft" => buildingId is "aba_weaver" or "wool_spinner" ? 3 : b.Sector == "craft" ? 2 : b.Sector == "agriculture" ? 1 : 0,
            "trade" when buildingId == "cotton_farm" => 4,
            "trade" when buildingId == "weaver" => 5,
            "trade" when buildingId == "cotton_spinner" => 4,
            "trade" when buildingId is "raisin_dryer" or "fig_dryer" => 3,
            "smuggler" when buildingId == "lumberyard" => 3,
            "trade" or "smuggler" => b.ProductionMethods.Any(m => s.Defs.Methods[m].Outputs.Keys.Any(g => s.Routes.Any(r => r.ExportGoods.Contains(g)))) ? 2 : 1,
            _ => 1
        };
    }

    private static void BuildPublicWork(SimState s, string id)
    {
        if (s.Buildings.Any(b => b.DefId == id)) return;
        var d = s.Defs.Buildings[id];
        if (!d.PublicWorks || s.Year < d.AvailableFrom || !HasAvailableWorkers(s, id)) return;
        var cost = InvestmentSystem.ConstructionCost(s, d);
        if (s.Treasury < cost + s.Policies.AnnualRemittance * 3 + 5000) return;
        var slot = s.Defs.Slots.FirstOrDefault(sl => d.SlotTypes.Contains(sl.Type) && !s.Buildings.Any(b => b.SlotId == sl.Id));
        if (slot is not null) CommandHandler.Execute(s, new("public_build", id, Choice: slot.Id));
    }

    private static bool HasAvailableWorkers(SimState s,string buildingId)
    {
        return InvestmentSystem.CanStaff(s, buildingId);
    }
}
