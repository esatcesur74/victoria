using System.Globalization;
using System.Text;
using Sim.Economy;

namespace Sim.Cli;

// ECO-26: one row per year and category of treasury flow, plus opening/closing/central rows.
public static class CashBookReport
{
    public static void Write(string path, CashBook book)
    {
        using var w = new StreamWriter(path, false, new UTF8Encoding(false));
        w.WriteLine("year,category,amount");
        w.WriteLine(string.Create(CultureInfo.InvariantCulture, $"0,_peak_week,{book.PeakWeek}"));
        w.WriteLine(string.Create(CultureInfo.InvariantCulture, $"0,_first_falling_year,{book.FirstFallingYear}"));
        w.WriteLine(string.Create(CultureInfo.InvariantCulture, $"0,_first_arrears_week,{book.FirstArrearsWeek}"));
        foreach (var y in book.Years)
        {
            void Row(string c, double v) => w.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{y.Number},{c},{v:F2}"));
            Row("_opening", y.Opening);
            foreach (var (c, v) in y.Flows.OrderBy(f => f.Key, StringComparer.Ordinal)) Row(c, v);
            Row("_central_take", book.CentralTake(y));
            Row("_unattributed", y.Unattributed);
            Row("_closing", y.Closing);
        }
    }
}
