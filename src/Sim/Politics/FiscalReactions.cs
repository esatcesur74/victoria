using Sim.Core;

namespace Sim.Politics;

// POL-36: the political side of a fiscal crisis. The ledger (economy / integration) reports
// what happened as a read-only event; this layer only turns it into estate opinion. It never
// writes back to the ledger. Until INT connects the real ledger nothing produces events.
// Kinds: "late" (a payment missed its due week), "guarantor_lost" (a guarantor paid and walked),
// POL-40: "partial" (the lender recovered part of it: Collected), "written_off" (the rest is
// lost for good). Stages of one debt share its DebtId and are answered once each.
// POL-47: "settled" (paid in full, counting what a guarantor paid). GuarantorPaid is never a loss.
public sealed record FiscalEvent(string DebtId, string Kind, string Lender, string Guarantor, long Amount, int WeeksLate,
    long Collected = 0, long GuarantorPaid = 0)
{
    public long Loss => Math.Max(0, Amount - Collected - GuarantorPaid);
}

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
    public const int SmallLoss = -4, Settled = 2, SettledWeeks = 26;
    public static readonly string[] Kinds = ["late", "guarantor_lost", "partial", "written_off", "settled"];
    // Debts written off: the ledger is closed, later stages are ignored.
    public HashSet<string> Closed { get; set; } = [];

    // New games only. Older saves ignore fiscal events.
    public bool Enabled { get; set; }
    // "debt:kind" pairs already answered, kept with the save so a reload or a repeated report
    // never draws a second reaction to the same debt.
    public HashSet<string> Seen { get; set; } = [];
    public List<FiscalReaction> Active { get; set; } = [];
    // INT-19: ledger records already passed to React. The ledger (s.FiscalRecords) is read only.
    public int Fed { get; set; }

    public void Pump(SimState s)
    {
        for (; Fed < s.FiscalRecords.Count; Fed++)
        {
            var r = s.FiscalRecords[Fed];
            React(s, new(r.DebtId, r.Kind, r.Lender, r.Guarantor, r.Amount, r.WeeksLate, r.Collected, r.GuarantorPaid));
        }
    }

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
        if (e.Kind is "written_off" or "settled")
        {
            // Closing a debt replaces the lender's earlier moods over it, so they never stack, and
            // closes it, so no later stage (or a repeated report) rewards or punishes it again.
            Active.RemoveAll(r => r.Estate == lender && r.Key.StartsWith(e.DebtId + ":"));
            Closed.Add(e.DebtId);
            if (e.Kind == "settled" || e.Loss == 0)
            {
                Add(s, lender, Settled, SettledWeeks, key);
                s.Notify($"Borç kapandı{(e.GuarantorPaid > 0 ? $" ({e.GuarantorPaid} akçesini kefil ödedi)" : "")}: alacaklının güveni toparlandı, +{Settled}.");
                return true;
            }
            // Only what nobody paid is lost; a small remainder hurts less.
            var hit = e.Loss * 2 <= e.Amount ? SmallLoss : WrittenOff;
            Add(s, lender, hit, WrittenOffWeeks, key);
            s.Notify($"Borç kesin kayıp yazıldı ({e.Loss} akçe): alacaklı zümre {hit}.");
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
