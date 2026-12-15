using Sim.Core;

namespace Sim.Politics;

// POL-36: the political side of a fiscal crisis. The ledger (economy / integration) reports
// what happened as a read-only event; this layer only turns it into estate opinion. It never
// writes back to the ledger. Until INT connects the real ledger nothing produces events.
// Kinds: "late" (a payment missed its due week), "guarantor_lost" (a guarantor paid and walked),
// POL-40: "partial" (the lender recovered part of it: Collected), "written_off" (the rest is
// lost for good). Stages of one debt share its DebtId and are answered once each.
public sealed record FiscalEvent(string DebtId, string Kind, string Lender, string Guarantor, long Amount, int WeeksLate, long Collected = 0);

public sealed class FiscalReaction
{
    public string Estate { get; set; } = "";
    public int Amount { get; set; }
    public int Until { get; set; }
    public string Key { get; set; } = "";
}

public sealed class FiscalReactions
{
    public const int LateWeeks = 26, LostWeeks = 52, Late = -4, VeryLate = -6, LongDelay = 13, Lost = -6, Tightening = -3, Floor = -10;
    public const long LargeDebt = 3000;
    public const int PartialMost = -2, PartialLittle = -4, WrittenOff = -8, WrittenOffWeeks = 52;
    public static readonly string[] Kinds = ["late", "guarantor_lost", "partial", "written_off"];
    // Debts written off: the ledger is closed, later stages are ignored.
    public HashSet<string> Closed { get; set; } = [];

    // New games only. Older saves ignore fiscal events.
    public bool Enabled { get; set; }
    // "debt:kind" pairs already answered, kept with the save so a reload or a repeated report
    // never draws a second reaction to the same debt.
    public HashSet<string> Seen { get; set; } = [];
    public List<FiscalReaction> Active { get; set; } = [];

    public static string? Estate(string owner) => owner switch
    {
        "merchant" => "tuccarlar", "vakif" => "ulema", _ => null
    };

    // Returns false when the event is ignored: layer off, unknown kind or already answered.
    public bool React(SimState s, FiscalEvent e)
    {
        if (!Enabled || !s.Features.Politics || !Kinds.Contains(e.Kind) || Closed.Contains(e.DebtId)) return false;
        var key = $"{e.DebtId}:{e.Kind}";
        if (!Seen.Add(key)) return false;
        var lender = Estate(e.Lender) ?? "tuccarlar";
        if (e.Kind == "partial")
        {
            // Partial recovery is not a loss: the smaller the share recovered, the sharper the mood.
            var hit = e.Collected * 2 >= e.Amount ? PartialMost : PartialLittle;
            Add(s, lender, hit, LateWeeks, key);
            s.Notify($"Borcun {e.Collected}/{e.Amount} akçesi tahsil edildi: alacaklı zümre {hit}.");
            return true;
        }
        if (e.Kind == "written_off")
        {
            // The final loss replaces the lender's earlier moods over this debt, so they never stack.
            Active.RemoveAll(r => r.Estate == lender && r.Key.StartsWith(e.DebtId + ":"));
            Closed.Add(e.DebtId);
            Add(s, lender, WrittenOff, WrittenOffWeeks, key);
            s.Notify($"Borç kesin kayıp yazıldı ({e.Amount - e.Collected} akçe): alacaklı zümre {WrittenOff}.");
            return true;
        }
        var big = e.Amount >= LargeDebt;
        if (e.Kind == "late")
        {
            var hit = e.WeeksLate >= LongDelay || big ? VeryLate : Late;
            Add(s, Estate(e.Lender) ?? "tuccarlar", hit, LateWeeks, key);
            s.Notify($"Borç ödemesi {e.WeeksLate} hafta gecikti: alacaklı zümre {hit}.");
        }
        else
        {
            var guarantor = Estate(e.Guarantor) ?? "tuccarlar";
            Add(s, guarantor, Lost, LostWeeks, key);
            if (guarantor != "tuccarlar") Add(s, "tuccarlar", Tightening, LostWeeks, key);
            s.Notify($"Kefil çekildi: {s.Defs.Estates[guarantor].Name} {Lost}, piyasada kredi daraldı.");
        }
        return true;
    }

    private void Add(SimState s, string estate, int amount, int weeks, string key) =>
        Active.Add(new() { Estate = estate, Amount = amount, Until = s.Week + 1 + weeks, Key = key });

    // Summed into EstateSystem's target once; several crises together never pass the floor.
    public int Opinion(int week, string estate) =>
        Math.Max(Floor, Active.Where(r => r.Estate == estate && week < r.Until).Sum(r => r.Amount));

    public void Expire(int week) => Active.RemoveAll(r => week >= r.Until);
}
