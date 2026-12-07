namespace Sim.Core;

public sealed record PlayerCommand(string Type, string Target = "", double Value = 0, string Choice = "");
