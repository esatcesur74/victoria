namespace Sim.Politics;

public sealed class GoalDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Type { get; set; } = "population";
    public double Target { get; set; }
    public string[] Buildings { get; set; } = [];
    public string? Flag { get; set; }
    public long TreasuryReward { get; set; }
    public double ReputationReward { get; set; }
    public int ScoreReward { get; set; } = 100;
}
