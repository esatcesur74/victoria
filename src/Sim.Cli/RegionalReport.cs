using Sim.Core;

namespace Sim.Cli;

public static class RegionalReport
{
    public const string Header = "week,city,residents,treasury,support,share,arrears,paid_to_center,central_cash,central_grants,expansions,product,stock,quarter_sales,quarter_shortage,quarter_tax,price,trust,service_debt,advance_due,road_open,road_weeks";
    public const string WorksHeader = "week,project,status,support,partner,capital,paid,limit,share_weeks,concession";

    public static void WriteWorks(TextWriter output, SimState s)
    {
        var works = s.Compact;
        foreach (var project in new[] { "grain", "caravan" })
        {
            var stage = works.Built.Contains(project) ? "built" : works.Building == project ? "building"
                : works.Approved == project ? "approved" : works.Project == project ? "consulting" : "idle";
            var share = works.Shares.SingleOrDefault(x => x.Project == project);
            var remaining = share != null && share.Reserved(s.Week) ? share.Expires - Math.Max(s.Week, share.Opens) : 0;
            var cap = s.Week < works.ConcessionUntil ? works.Concession : "";
            output.WriteLine(FormattableString.Invariant($"{s.Week},{project},{stage},{works.Support(s, project):F2},{share?.Partner},{share?.Capital ?? 0},{share?.Paid ?? 0:F2},{share?.Limit ?? 0},{remaining},{cap}"));
        }
    }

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
            output.WriteLine(FormattableString.Invariant($"{s.Week},{id},{c.Residents},{c.Treasury},{c.Support:F2},{c.CentralShare},{c.Arrears},{paid},{s.Council.Balance},{s.Council.Disbursed},{c.Expansions},{c.Product},{product.Stock:F3},{sales:F2},{missing:F3},{taxes},{product.Price:F2},{trust},{c.ServiceDebt},{c.AdvanceDue},{(c.RoadOpen() ? 1 : 0)},{Math.Max(0, c.RoadUntil - s.Week)}"));
        }
    }
}
