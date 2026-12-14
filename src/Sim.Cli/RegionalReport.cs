using Sim.Core;

namespace Sim.Cli;

public static class RegionalReport
{
    public const string Header = "week,city,residents,treasury,support,share,arrears,paid_to_center,central_cash,central_grants,expansions,product,stock,quarter_sales,quarter_shortage,quarter_tax,price,trust";

    public static void Write(TextWriter output, SimState s)
    {
        foreach (var (id, c) in s.Cities.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            var product = c.Goods[c.Product];
            var paid = s.Council.Contributions.GetValueOrDefault(id);
            var sales = c.History.Sum(h => h.Sales);
            var missing = c.History.Sum(h => h.Shortage);
            var taxes = c.History.Sum(h => h.Taxes);
            var trust = s.Fairs.Trust.GetValueOrDefault(id);
            output.WriteLine(FormattableString.Invariant($"{s.Week},{id},{c.Residents},{c.Treasury},{c.Support:F2},{c.CentralShare},{c.Arrears},{paid},{s.Council.Balance},{s.Council.Disbursed},{c.Expansions},{c.Product},{product.Stock:F3},{sales:F2},{missing:F3},{taxes},{product.Price:F2},{trust}"));
        }
    }
}
