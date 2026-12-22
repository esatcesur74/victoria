using Sim.Core;
using Sim.Trade;

namespace Sim.Economy;

public enum KnowledgeStage { Invented, Reported, Trial, Widespread }

// Once a sample reaches the town, local trials no longer depend on the route.
public sealed class Technique
{
    public string Route { get; init; } = "";
    public int Invented { get; init; }
    public int LastWeek { get; set; } = -1;
    public bool Trained { get; set; }
    public bool Productive => Widespread.HasValue || (Trained && Trial.HasValue);
    public int ClosedWeeks { get; set; }
    public int Travel { get; set; }
    public int? Reported { get; set; }
    public int? Trial { get; set; }
    public int? Widespread { get; set; }
    public KnowledgeStage Stage => Widespread.HasValue ? KnowledgeStage.Widespread :
        Trial.HasValue ? KnowledgeStage.Trial : Reported.HasValue ? KnowledgeStage.Reported : KnowledgeStage.Invented;

    public void Step(SimState s)
    {
        if (s.Week <= LastWeek || s.Week < Invented || Widespread.HasValue) return;
        LastWeek = s.Week;
        if (!Reported.HasValue)
        {
            if (!s.Routes.Any(r => r.Id == Route && TradeSystem.IsOpen(s, r))) ClosedWeeks++;
            else if (++Travel == 4) Reported = s.Week;
        }
        else if (!Trial.HasValue && s.Week >= Reported + 4) Trial = s.Week;
        else if (s.Week >= Trial + 13) Widespread = s.Week;
    }
}
