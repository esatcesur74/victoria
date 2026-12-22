using Sim.Core;

namespace Sim.Politics;

// POL-20: switches the POL-02..19 decision layer off for comparison runs. The result is the
// same state an older save would load into: no town estates, no foreign councils, no envoys,
// petitions or event chains. Core governance (reputation, reviews, dismissal) is unchanged.
public static class PoliticalLayer
{
    public static void Disable(SimState s)
    {
        foreach (var city in s.Cities.Values) city.Estates = null;
        s.Dutch = new();
        s.Venice = new();
        s.Amsterdam.PolicyFactor = 1;
        s.Diplomacy.Envoys = false;
        s.Diplomacy.RepairOffers = false;
        s.Petitions.Enabled = false;
        s.Chains.Enabled = false;
        s.Focus = new();
        s.Agents = new();
        s.Sakiz = new();
        s.Pledge = new();
        s.Fiscal = new();
        s.Labour = new();
        s.War = new();
        s.Governor = new();
        s.Courts = new();
        s.Crisis = new();
        s.Modifiers.RemoveAll(m => m.Id.StartsWith("crisis:"));
        s.Modifiers.RemoveAll(m => m.Id.StartsWith("court:"));
        s.Modifiers.RemoveAll(m => m.Id.StartsWith("governor:"));
    }

    public static bool Enabled(SimState s) =>
        s.Petitions.Enabled || s.Chains.Enabled || s.Focus.Enabled || s.Agents.Enabled || s.Sakiz.Enabled || s.Pledge.Enabled || s.Dutch.Estates != null || s.Cities.Values.Any(c => c.Estates != null);
}
