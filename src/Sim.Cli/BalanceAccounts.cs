using Sim.Core;

namespace Sim.Cli;

public sealed class BalanceAccounts(BalanceLedger? existing = null)
{
    private readonly BalanceLedger ledger = existing ?? new();
    public Dictionary<string, BalanceLedger.Account> Goods => ledger.Goods;
    public Dictionary<string, BalanceLedger.Account> Buildings => ledger.Buildings;
    public void Record(SimState s) => ledger.Record(s);

    public void Write(string path)
    {
        using var file = new StreamWriter(path);
        file.WriteLine("kind,id,gross_receipts,value_added,profit_after_wages");
        foreach (var (kind, accounts) in new[] { ("good", Goods), ("building", Buildings) })
        foreach (var (id, a) in accounts.OrderBy(a => a.Key, StringComparer.Ordinal))
            file.WriteLine(FormattableString.Invariant($"{kind},{id},{a.Receipts:F6},{a.ValueAdded:F6},{a.Profit:F6}"));
    }
}
