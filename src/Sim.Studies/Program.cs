using Sim.Cli;
using System.Globalization;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
switch (args)
{
    case ["loom", var path]:
        File.WriteAllLines(path, LoomStudy.Run());
        break;
    default: throw new ArgumentException("loom <csv>");
}
