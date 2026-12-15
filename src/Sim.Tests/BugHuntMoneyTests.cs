using Sim.Cli;
using Sim.Core;
using Sim.Economy;
using Sim.Events;
using Sim.Politics;
using Sim.Population;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class BugHuntMoneyTests
{
    [Theory]
    [InlineData("grain", 1UL)]
    [InlineData("grain", 2UL)]
    [InlineData("grain", 8UL)]
    [InlineData("trade", 1UL)]
    [InlineData("craft", 1UL)]
    [InlineData("smuggler", 1UL)]
    public void WeeklyTreasuryAndProducerFlowsReconcile(string policy, ulong seed)
    {
        var s = SimState.Create(SimulationTests.Data(), seed);
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root.Parent is not null && !File.Exists(Path.Combine(root.FullName, "Victoria.sln"))) root = root.Parent;
        var output = Path.Combine(root.FullName, "reports", "bugfix1-tests", "ledgers");
        Directory.CreateDirectory(output);
        using var negative = new StreamWriter(Path.Combine(output, $"{policy}-{seed}.csv"));
        negative.WriteLine("policy,seed,week,system,opening_treasury,closing_treasury,expected_flow");
        var administrator = new HeadlessPolicy(policy); administrator.Initialize(s);
        ISimSystem[] systems = [new ModifierSystem(), new ProductionSystem(), new HarvestSystem(),
            new ConsumptionSystem(), new WarehouseSystem(), new TradeSystem(), new PriceSystem(),
            new SettlementSystem(), new WagesSystem(), new TaxSystem(), new PopulationSystem(),
            new EstateSystem(), new InvestmentSystem(), new StatisticsSystem()];
        while (s.Week < 5200 && !s.GameOver)
        {
            administrator.BeforeWeek(s); s.Paused = false;
            foreach (var system in systems)
            {
                var opening = s.Treasury + s.TreasuryRemainder;
                var openingObligations = s.ObligationArrears.Values.Sum();
                var producer = s.Buildings.ToDictionary(b => b.Id, b => (Balance: b.Cash + b.MoneyRemainder, b.Cash, b.Profit));
                var completed = s.CompletedGoals.ToHashSet();
                var expected = 0.0;
                if (system is ModifierSystem)
                    expected = -s.Defs.Rules.Keys.Sum(id => RuleSystem.Settings(s, id).EnforcementCostWeekly);
                if (system is SettlementSystem)
                    foreach (var w in s.Warehouses.Where(w => WarehouseSystem.Operational(s, w) && s.Owners.First(o => o.Id == w.OwnerId).Type == "state"))
                    {
                        foreach (var (id, order) in w.PostedSells)
                        {
                            var stock = w.Stock.GetValueOrDefault(id);
                            var owned = w.ProducerLots.Where(l => l.GoodId == id &&
                                (s.Buildings.Any(b => b.Id == l.BuildingId) || s.Owners.Any(o => o.Id == l.OwnerId))).Sum(l => l.Quantity);
                            expected += order * s.Market[id].RevenuePerOfferedUnit * (stock <= 0 ? 1 : 1 - owned / stock);
                        }
                        foreach (var (id, order) in w.PostedBuys)
                        {
                            var m = s.Market[id];
                            expected -= order * (m.Fulfillment * m.Price + (m.Buy <= 0 ? 0 : m.BlackMarket / m.Buy * m.FreePrice));
                        }
                    }
                if (system is WagesSystem)
                {
                    var cash = s.Treasury; var fraction = s.TreasuryRemainder;
                    void Pay(double amount)
                    {
                        expected -= amount; fraction -= amount;
                        var whole = (long)Math.Truncate(fraction); cash += whole; fraction -= whole;
                    }
                    Pay(Math.Min(s.PublicPayrollArrears, Math.Max(0, cash)));
                    foreach (var b in s.Buildings.Where(b => s.Defs.Buildings[b.DefId].PublicWorks))
                        Pay(Math.Min(b.Employment.Values.Sum() * b.Wage / s.CurrencyValue, Math.Max(0, cash)));
                }
                var procurement = s.Buildings.ToDictionary(b => b.Id, b => b.Outputs.Where(o => o.Key is "wheat" or "flour" or "cloth")
                    .Sum(o => Math.Min(o.Value, s.Pops.Where(p => p.Profession == "asker").Sum(p => p.Workers) * .01) * s.Market[o.Key].Price * .25));
                var subsidy = s.Policies.SubsidizeProcurement ? procurement.Values.Sum() : 0;
                var rebuilding = s.Week < s.RebuildingUntil ? s.RebuildingWeeklyCost : 0;
                var oldDeferred = s.DeferredRemittance; var relief = s.RemittanceRelief; var postpone = s.PostponeRemittance;
                var bribes = s.Routes.Sum(r => r.LastVolumes.Where(v => v.Value > 0 && r.SmuggledVolumes.ContainsKey(v.Key)).Sum(v =>
                {
                    var m = s.Market[v.Key];
                    var quantity = v.Value * (m.Fulfillment + (m.Buy <= 0 ? 0 : m.BlackMarket / m.Buy));
                    // The lagoon quotes against opening stocks before the shipment arrives.
                    var quote = r.Id == "venice" && v.Key is "wheat" or "barley"
                        ? r.CurrentPrices[v.Key] * Math.Clamp(1.10 - .05 * s.Lagoon.Grain / LagoonMarket.WeeklyNeed, .8, 1.1)
                        : r.CurrentPrices[v.Key];
                    return quantity * quote / Math.Pow(1 + r.Markup, r.Intermediaries.Length) * (1 - r.Freight) * RuleSystem.Settings(s, "memnu_meta").BribeIncomePct;
                }));
                var prepaidInterest = s.CreditHistory.InterestCredit52;
                var annual = (s.Week + 1) % 52 == 0;
                system.Step(s);
                if (system is TaxSystem)
                {
                    expected = bribes + s.TaxIncome.Where(t => !s.TaxFarms.Any(f => f.Tax == t.Key)).Sum(t => t.Value) - subsidy - rebuilding;
                    var beforeInterest = opening + expected;
                    var interest = s.Debt > 0 ? Math.Min(Math.Max(0, Math.Truncate(beforeInterest)), Math.Ceiling(s.Debt * s.WeeklyInterest - (double)prepaidInterest / 52 - 1e-9)) : 0;
                    expected -= interest;
                    if (annual && !s.Flags.Contains("remittance_unpaid"))
                    {
                        var due = Math.Ceiling(s.Policies.AnnualRemittance * (1 - relief)) + oldDeferred;
                        if (postpone) due -= Math.Ceiling(s.Policies.AnnualRemittance * (1 - relief));
                        if (FiscalObligations.Wartime(s.Year))
                        {
                            // These policies leave all grain in producer custody; public grain is absent.
                            Assert.All(s.Warehouses, w => Assert.True(new[] { "wheat", "barley" }.All(id =>
                                w.Stock.GetValueOrDefault(id) - w.ProducerLots.Where(l => l.GoodId == id).Sum(l => l.Quantity) < 1e-6)));
                            due += Math.Ceiling(s.LastTaxableRevenue * .05) + Math.Ceiling(s.Population * .05 * s.Market["wheat"].Price);
                        }
                        expected -= due;
                    }
                }
                if (system is StatisticsSystem)
                    expected = s.CompletedGoals.Except(completed).Sum(id => s.Defs.Goals[id].TreasuryReward);
                if (system is ModifierSystem or TaxSystem)
                    expected += s.ObligationArrears.Values.Sum() - openingObligations;
                var context = $"{policy} seed={seed} week={s.Week + 1} {system.GetType().Name}";
                if (opening < 0 || s.Treasury < 0)
                    negative.WriteLine(FormattableString.Invariant($"{policy},{seed},{s.Week + 1},{system.GetType().Name},{opening:R},{s.Treasury + s.TreasuryRemainder:R},{expected:R}"));
                Assert.True(Math.Abs((s.Treasury + s.TreasuryRemainder - opening) - expected) < 1e-5, context + $": treasury flows expected={expected:R}, actual={s.Treasury + s.TreasuryRemainder - opening:R}");
                foreach (var b in s.Buildings)
                {
                    var before = producer[b.Id]; var flow = 0.0;
                    if (system is SettlementSystem) flow = b.Revenue - b.Costs;
                    if (system is WagesSystem && !s.Defs.Buildings[b.DefId].PublicWorks)
                    {
                        flow = b.Profit - before.Profit;
                        var beforeDividend = before.Cash + (long)Math.Truncate(before.Balance - before.Cash + flow);
                        if (beforeDividend > 20000) flow -= (beforeDividend - 20000) / 4;
                    }
                    if (system is TaxSystem)
                    {
                        var d = s.Defs.Buildings[b.DefId];
                        var rate = d.Sector != "agriculture" ? s.Policies.GuildRate : 0;
                        if (b.TaxExemptUntil <= s.Week) flow -= Math.Min(Math.Max(0, before.Cash), b.LegalRevenue * rate);
                        if (!s.Policies.SubsidizeProcurement) flow -= procurement[b.Id];
                    }
                    Assert.True(Math.Abs(b.Cash + b.MoneyRemainder - before.Balance - flow) < 1e-5, context + $": producer {b.Id} expected={flow:R}, actual={b.Cash + b.MoneyRemainder - before.Balance:R}");
                }
            }
            new EventEngine().Step(s); s.Week++;
            if (s.LastReviewWeek == s.Week && !s.GameOver) GovernanceSystem.Checkpoint(s);
            if (s.Year >= s.EndYear && !s.GameOver) GovernanceSystem.FinishPeriod(s);
        }
    }
}
