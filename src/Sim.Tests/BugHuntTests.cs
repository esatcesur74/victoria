using System.Text;
using System.Text.Json;
using Sim.Cli;
using Sim.Core;
using Sim.Data;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class BugHuntTests
{
    public static IEnumerable<object[]> Cases =>
        from policy in new[] { "grain", "trade", "craft", "smuggler" }
        from seed in new ulong[] { 1, 2, 3, 8 }
        select new object[] { policy, seed };

    [Theory]
    [MemberData(nameof(Cases))]
    public void HistoricalWeeklyInvariants(string policy, ulong seed)
    {
        var s = SimState.Create(SimulationTests.Data(), seed);
        var administrator = new HeadlessPolicy(policy); administrator.Initialize(s);
        var runner = new TickRunner();
        while (s.Week < 5200 && !s.GameOver)
        {
            administrator.BeforeWeek(s); s.Paused = false;
            var opening = s.Treasury;
            Assert.True(runner.Advance(s), $"{policy} seed={seed} week={s.Week}: blocked");
            var context = $"{policy} seed={seed} week={s.Week}";
            foreach (var entity in new object[] { s }.Concat(s.Pops).Concat(s.Buildings).Concat(s.Market.Values)
                .Concat(s.Warehouses).Concat(s.Routes).Concat(s.Modifiers).Concat(s.Cargoes).Concat(s.Estates.Values))
                foreach (var property in NumericProperties(entity.GetType()))
                    Assert.True(double.IsFinite((double)property.GetValue(entity)!), context + $": nonfinite {entity.GetType().Name}.{property.Name}");
            Assert.True(s.Treasury >= 0, context + ": treasury overdrawn");
            Assert.True(s.TreasuryDelta == s.Treasury - opening, context + ": treasury delta");
            Assert.True(Math.Abs(s.TreasuryRemainder) < 1, context + ": treasury remainder");
            foreach (var w in s.Warehouses)
            {
                foreach (var stock in w.Stock)
                    Assert.True(double.IsFinite(stock.Value) && stock.Value >= -1e-8, context + $": stock {w.Id}/{stock.Key}");
                foreach (var lot in w.ProducerLots)
                    Assert.True(double.IsFinite(lot.Quantity) && lot.Quantity >= -1e-8, context + ": producer lot");
            }
            foreach (var p in s.Pops)
                Assert.True(p.Size >= 0 && p.Workers >= 0, context + $": population {p.Id}");
            foreach (var b in s.Buildings)
            {
                Assert.True(b.Employment.Values.All(v => double.IsFinite(v) && v >= 0), context + $": jobs {b.Id}");
                Assert.True(Math.Abs(b.MoneyRemainder) < 1, context + $": producer remainder {b.Id}");
            }
            foreach (var (id, m) in s.Market)
            {
                var basis = s.Defs.Goods[id].BasePrice;
                Assert.True(double.IsFinite(m.Price) && m.Price > 0 && m.Price <= basis * 1.75 + 1e-8 &&
                    (s.Policies.PriceCaps.ContainsKey(id) || m.Price >= basis * .25 - 1e-8), context + $": price {id}");
                var receipts = m.Sell * m.RevenuePerOfferedUnit;
                var spending = m.Buy * m.Fulfillment * m.Price + m.BlackMarket * m.FreePrice;
                Assert.True(Math.Abs(receipts - spending) < 1e-6 * Math.Max(1, spending), context + $": market money {id}");
            }
            // Serialize the complete live state, including all fractional ledgers.
            // The serializer rejects every nonfinite double, even outside market fields.
            if (s.Week % 52 == 0) Assert.NotEmpty(JsonSerializer.Serialize(s, Definitions.Json));
        }
        Assert.True(s.Week == 5200 || s.Dismissed, $"{policy} seed={seed} week={s.Week}: unexplained stop");
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, System.Reflection.PropertyInfo[]> NumericCache = new();
    private static System.Reflection.PropertyInfo[] NumericProperties(Type type) => NumericCache.GetOrAdd(type,
        t => t.GetProperties().Where(p => p.PropertyType == typeof(double)).ToArray());

    [Theory]
    [InlineData("grain")]
    [InlineData("trade")]
    [InlineData("craft")]
    [InlineData("smuggler")]
    public void SameSeedAndYearThirtySaveProduceIdenticalYearSixtyOutput(string policy)
    {
        var defs = SimulationTests.Data();
        var a = SimState.Create(defs, 1); var b = SimState.Create(defs, 1);
        var pa = new HeadlessPolicy(policy); var pb = new HeadlessPolicy(policy);
        pa.Initialize(a); pb.Initialize(b);
        var annualA = new StringBuilder(); var annualB = new StringBuilder();
        Advance(a, pa, 1560, annualA); Advance(b, pb, 1560, annualB);
        Assert.Equal(1560, a.Week);
        var path = Path.Combine(Path.GetTempPath(), "bughunt1-" + Guid.NewGuid() + ".json");
        try
        {
            SaveGame.Write(b, path); b = SaveGame.Read(defs, path);
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
            Advance(a, pa, 3120, annualA); Advance(b, pb, 3120, annualB);
            Assert.Equal(3120, a.Week); Assert.Equal(3120, b.Week);
            Assert.Equal(Encoding.UTF8.GetBytes(annualA.ToString()), Encoding.UTF8.GetBytes(annualB.ToString()));
            Assert.Equal(JsonSerializer.Serialize(a, Definitions.Json), JsonSerializer.Serialize(b, Definitions.Json));
            Assert.Equal(BalanceBytes(a, policy), BalanceBytes(b, policy));
            var repeat = SimState.Create(defs, 1); var pr = new HeadlessPolicy(policy); pr.Initialize(repeat);
            var annualRepeat = new StringBuilder(); Advance(repeat, pr, 3120, annualRepeat);
            Assert.Equal(Encoding.UTF8.GetBytes(annualA.ToString()), Encoding.UTF8.GetBytes(annualRepeat.ToString()));
            Assert.Equal(BalanceBytes(a, policy), BalanceBytes(repeat, policy));
        }
        finally { File.Delete(path); }
    }

    private static byte[] BalanceBytes(SimState s, string policy) => Encoding.UTF8.GetBytes(
        FormattableString.Invariant($"1,{policy},{s.Week},{s.Population},{s.Treasury},{s.Reputation:F2},{Sim.Politics.GovernanceSystem.Score(s).Total}\n"));

    private static void Advance(SimState s, HeadlessPolicy policy, int target, StringBuilder annual)
    {
        var runner = new TickRunner();
        while (s.Week < target && !s.GameOver)
        {
            policy.BeforeWeek(s); s.Paused = false; Assert.True(runner.Advance(s));
            if (s.Week % 52 == 0) annual.AppendLine(FormattableString.Invariant(
                $"{s.Year},{s.Population},{s.Treasury},{s.Reputation:F2},{s.Warehouses.Sum(w => w.Stock.GetValueOrDefault("wheat")):F2},{s.Warehouses.Sum(w => w.Stock.GetValueOrDefault("barley")):F2},{s.Warehouses.Sum(w => w.Stock.GetValueOrDefault("olive_oil")):F2},{s.Pops.Average(p => p.BasicFulfillment):F4},{s.LastProvisioningRatio:F6}"));
        }
    }
}
