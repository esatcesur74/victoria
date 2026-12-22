using Sim.Core;
using Sim.Politics;

namespace Sim.Economy;

public static class WorkshopExit
{
    public static void Close(SimState s, string id)
    {
        var b = s.Buildings.SingleOrDefault(x => x.Id == id);
        if (s.GameOver || b == null || !b.PrivatePermit || b.ConstructionWeeks > 0 ||
            s.Defs.Buildings[b.DefId].Sector != "craft" || b.UnpaidWages > 0 || b.Cash + b.MoneyRemainder < 0 ||
            s.Warehouses.Any(w => w.BuildingId == id))
            throw new InvalidOperationException("Yalnız borçsuz özel atölye kapatılabilir.");

        var owner = s.Owners.Single(o => o.Id == b.OwnerId);
        var stock = b.Materials.Where(x => x.Value > 0).ToArray();
        var depot = s.Warehouses.FirstOrDefault(w => w.Id == "state_granary" && WarehouseSystem.Operational(s, w));
        if (stock.Length > 0 && (!s.Features.Storage || depot == null ||
            stock.Any(x => !s.Defs.Goods[x.Key].Storable) ||
            s.Network.DepotSpace(s, depot) < stock.Sum(x => x.Value)))
            throw new InvalidOperationException("Hammadde için yeterli depo yok.");

        owner.Cash = checked(owner.Cash + b.Cash);
        RevenueBook.Credit(owner, b.MoneyRemainder);
        foreach (var (good, quantity) in stock)
        {
            depot!.Stock[good] = depot.Stock.GetValueOrDefault(good) + quantity;
            depot.ProducerLots.Add(new() { OwnerId = owner.Id, BuildingId = id, GoodId = good, Quantity = quantity });
        }
        s.Flags.Add("retired:" + id);
        s.Buildings.Remove(b);
    }
}
