namespace Sim.Core;

public sealed class BalanceLedger
{
    public sealed class Account
    {
        public double Receipts { get; set; }
        public double ValueAdded { get; set; }
        public double Profit { get; set; }
        public void Add(double receipts, double inputs, double profit)
        { Receipts += receipts; ValueAdded += receipts - inputs; Profit += profit; }
    }
    public Dictionary<string, Account> Goods { get; set; } = [];
    public Dictionary<string, Account> Buildings { get; set; } = [];

    public void Record(SimState s)
    {
        foreach (var b in s.Buildings)
        {
            if (!Buildings.TryGetValue(b.DefId, out var total)) Buildings[b.DefId] = total = new();
            total.Add(b.Revenue, b.Costs, b.Profit);
            var weights = new Dictionary<string, double>(b.ReceiptsByGood);
            if (weights.Count == 0) weights = b.Outputs.ToDictionary(o => o.Key, o => o.Value * s.Market[o.Key].Price);
            var sum = weights.Values.Sum();
            if (sum <= 0 && b.MethodId.Length > 0)
                weights = s.Defs.Methods[b.MethodId].Outputs.ToDictionary(o => o.Key, o => o.Value * s.Market[o.Key].Price);
            sum = weights.Values.Sum();
            foreach (var (id, weight) in weights)
            {
                if (!Goods.TryGetValue(id, out var a)) Goods[id] = a = new();
                var share = sum > 0 ? weight / sum : 0;
                a.Add(b.Revenue * share, b.Costs * share, b.Profit * share);
            }
        }
    }
}
