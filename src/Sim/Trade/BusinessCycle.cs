using Sim.Core;
using Sim.Economy;

namespace Sim.Trade;

public enum CyclePhase { Stable, Contraction, Recovery, Growth }

public sealed class BusinessCycle
{
    public CyclePhase Phase { get; set; }
    public int LastWeek { get; set; } = -1;
    public int Weeks { get; set; }
    public double Output { get; set; }
    public double Demand { get; set; }
    public double? PreviousOutput { get; set; }
    public double? PreviousDemand { get; set; }

    public double ShiftFactor() => Phase switch
    {
        CyclePhase.Contraction => .95, CyclePhase.Growth => 1.05, _ => 1
    };

    public void Observe(int week, LocalGood product)
    {
        if (week <= LastWeek) return;
        LastWeek = week;
        Output += product.Output;
        Demand += product.Demand;
        if (++Weeks < 13) return;
        if (PreviousOutput is double output && PreviousDemand is double demand)
        {
            bool falling = Output < output * .9 && Demand < demand * .9;
            bool rising = Output > output * 1.1 && Demand > demand * 1.1;
            Phase = falling ? CyclePhase.Contraction :
                rising ? (Phase == CyclePhase.Contraction ? CyclePhase.Recovery : CyclePhase.Growth) :
                CyclePhase.Stable;
        }
        PreviousOutput = Output;
        PreviousDemand = Demand;
        Weeks = 0;
        Output = Demand = 0;
    }
}
