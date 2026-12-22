using Sim.Cli;
using System.Globalization;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
switch (args)
{
    case ["loom", var path]:
        File.WriteAllLines(path, LoomStudy.Run());
        break;
    case ["porterage", var path]:
        var rows = Enumerable.Range(1, 5).AsParallel().AsOrdered().WithDegreeOfParallelism(4)
            .SelectMany(seed => new[] { .5, 1 }.Select(rate => EconomicStress.Measure(seed, "regional", rate)));
        File.WriteAllLines(path, rows.Prepend(EconomicStress.Header));
        break;
    case ["openings", var path]:
        File.WriteAllLines(path, OpeningStudy.Rows());
        break;
    default: throw new ArgumentException("loom|porterage|openings <csv>");
}
