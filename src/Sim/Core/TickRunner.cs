using Sim.Economy;
using Sim.Population;
using Sim.Politics;
using Sim.Trade;
using Sim.Events;
namespace Sim.Core;

public sealed class TickRunner
{
    // The economic dependency order is a public contract, matching SPEC section 5.1.
    private readonly ISimSystem[] systems =
    [
        new ModifierSystem(),       // 1. expiry, season, opening balances
        new ProductionSystem(),     // 2. employment and recipes
        new HarvestSystem(),        // 3. seasonal harvest
        new ConsumptionSystem(),    // 4. household buy orders
        new WarehouseSystem(),      // 5. warehouse orders
        new TradeSystem(),          // 6. external trade
        new PriceSystem(),          // 7. market clearing and ceilings
        new SettlementSystem(),     // 8. producer cash flow
        new WagesSystem(),          // 9. wages
        new TaxSystem(),            // 10. fiscal flows
        new PopulationSystem(),     // 11. wealth and migration
        new EstateSystem(),         // 12. estate power/opinion
        new InvestmentSystem(),     // 13. permit applications
        new StatisticsSystem()      // 14. bounded histories
    ];
    private readonly EventEngine events = new();
    private static string Category(ISimSystem system) => system.GetType().Name.Replace("System", "").ToLowerInvariant();
    public bool Advance(SimState s)
    {
        if (s.Paused || s.PendingEvent is not null || s.GameOver) return false;
        if (s.Year >= s.EndYear && !s.FreePlay) { GovernanceSystem.FinishPeriod(s); return false; }
        foreach (var system in systems) s.CashBook.Measure(s, Category(system), () => system.Step(s));
        s.CashBook.Measure(s, "events", () => events.Step(s));
        s.Accounts?.Record(s);
        s.Week++;
        if(s.LastReviewWeek==s.Week&&!s.GameOver)s.CashBook.Measure(s, "review", () => GovernanceSystem.Checkpoint(s));
        s.CashBook.Seal(s);
        if(s.Year>=s.EndYear&&!s.FreePlay&&!s.GameOver)GovernanceSystem.FinishPeriod(s);
        return true;
    }
}

public sealed class StatisticsSystem : ISimSystem
{
    public void Step(SimState s)
    {
        var book = s.CashBook;
        book.Measure(s, "network", () => s.Network.Arrive(s));
        book.Measure(s, "cities", () => { foreach (var (id, city) in s.Cities) city.Step(s, id == "istanbul" ? s.IstanbulWheatShortfall : 0); });
        book.Measure(s, "fairs", () => { s.Fairs.Deliver(s); s.Fairs.Dispatch(s); s.Fairs.Close(s); });
        book.Measure(s, "council", () => s.Council.Settle(s));
        book.Measure(s, "ventures", () => s.Ventures.Step(s));
        book.Measure(s, "network", () => { s.Network.Supply(s); s.Network.Migrate(s); });
        book.Measure(s, "governance", () => new GovernanceSystem().Step(s));
        book.Measure(s, "milling", () => s.Milling.EndWeek(s));
        book.Measure(s, "training", () => Textiles.ReviewTraining(s));
        s.TreasuryDelta = s.Treasury - s.WeekOpeningTreasury;
        foreach (var m in s.Market.Values)
        {
            if (!double.IsFinite(m.Price) || m.Price <= 0 || !double.IsFinite(m.Buy) || !double.IsFinite(m.Sell))
                throw new InvalidOperationException("Nonfinite market state.");
            m.History.Add(m.Price);
            if (m.History.Count > 12) m.History.RemoveAt(0);
        }
        var wealth = s.Population == 0 ? 0 : s.Pops.Sum(p => (double)p.Size * p.Wealth) / s.Population;
        s.History.Add(new(s.Week, s.Population, s.Treasury, wealth));
        if (s.History.Count > 52) s.History.RemoveAt(0);
        if((s.Week+1)%52==0)s.AnnualHistory.Add(new(s.Year+1,s.Population,s.Treasury,wealth,s.TotalTradeVolume,s.Reputation));
    }
}
