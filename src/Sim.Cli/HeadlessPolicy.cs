using Sim.Core;
namespace Sim.Cli;

/// <summary>A repeatable administrator for balance runs, using only player commands.</summary>
public sealed class HeadlessPolicy(string name)
{
    public void Initialize(SimState s)
    {
        if(name!="caretaker"||!s.Features.Politics)return;
        CommandHandler.Execute(s,new("enforcement","memnu_meta",Choice:"strict"));
        foreach(var id in new[]{"trade_10000","consulate","plague_survival"})
            if(!s.CompletedGoals.Contains(id)&&s.ActiveGoals.Count<3)CommandHandler.Execute(s,new("goal",id,1));
    }

    public void BeforeWeek(SimState s)
    {
        if(s.PendingEvent is string eventId)
        {
            var choice=name=="caretaker"&&(eventId=="debasement"||(eventId=="celali_migration"&&s.Estates["koyluler"].Satisfaction>=45))?1:0;
            CommandHandler.Execute(s,new("event_option",Value:choice));
        }
        foreach(var a in s.Applications.ToArray())
        {
            var approve=name!="caretaker"||HasAvailableWorkers(s,a.BuildingId);
            CommandHandler.Execute(s,new("permit",a.Id,Choice:approve?"approve":"reject"));
        }
        if(name!="caretaker"||!s.Features.Storage)return;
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

    private static bool HasAvailableWorkers(SimState s,string buildingId)
    {
        var candidate=s.Defs.Buildings[buildingId];
        foreach(var (job,needed) in candidate.Workforce)
        {
            var available=s.Pops.Where(p=>p.Profession==job).Sum(p=>p.Workers);
            var committed=s.Buildings.Sum(b=>s.Defs.Buildings[b.DefId].Workforce.GetValueOrDefault(job)*b.Level);
            if(available-committed<needed)return false;
        }
        return true;
    }
}
