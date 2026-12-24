using Sim.Core;

namespace Sim.Politics;

public static class FiscalObligations
{
    // Provisional fiscal and reputation calibration, measured in current akçe.
    public static bool Wartime(int year) => year is >= 1645 and <= 1669 or >= 1683 and <= 1699;
    public static void Recover(SimState s, double points)
    {
        if (s.InspectionRestitution > 0 || s.Week < s.InspectionProbationUntil || s.PublicArrears >= 1) return;
        s.Reputation = Math.Clamp(s.Reputation + points, 0, 100);
    }

    public static void Weekly(SimState s)
    {
        if (s.Week < s.RebuildingUntil) Pay(s, "rebuilding", s.RebuildingWeeklyCost);
    }

    private const string FoundationInterest = "foundation_interest";

    public static void PayInterest(SimState s, long due)
    {
        if (due == 0) return;
        var prior = s.ObligationArrears.GetValueOrDefault(FoundationInterest);
        Pay(s, FoundationInterest, due);
        var unpaid = s.ObligationArrears.GetValueOrDefault(FoundationInterest) - prior;
        if (unpaid <= 0) return;
        if (s.Flags.Add("interest_arrears"))
            s.Notify("Vakıf faizi eksik ödendi. Kalan tutar kamu borçlarıyla tahsil edilecek.");
        s.Reputation = Math.Max(0, s.Reputation - .1);
    }

    private static double Transfer(SimState s, string obligation, double due)
    {
        var paid = Math.Min(due, Math.Max(0, Math.Min(s.Treasury, s.Treasury + s.TreasuryRemainder)));
        if (obligation == FoundationInterest)
            RevenueBook.Credit(s.Owners.First(o => o.Type == "vakif"), paid);
        s.AddTreasury(-paid);
        return paid;
    }

    public static void Pay(SimState s, string obligation, double due)
    {
        var paid = Transfer(s, obligation, due);
        if (due > paid)
            s.ObligationArrears[obligation] = s.ObligationArrears.GetValueOrDefault(obligation) + due - paid;
    }

    public static void Repay(SimState s)
    {
        foreach (var obligation in s.ObligationArrears.Keys.ToArray())
        {
            var due = s.ObligationArrears[obligation];
            var paid = Transfer(s, obligation, due);
            if (paid == due)
            {
                s.ObligationArrears.Remove(obligation);
                if (obligation == FoundationInterest)
                {
                    s.Flags.Remove("interest_arrears");
                    s.Notify("Vakıf faizinin geciken kısmı ödendi.");
                }
            }
            else s.ObligationArrears[obligation] = due - paid;
        }
    }

    public static void PayDeferred(SimState s, double amount)
    {
        if (s.GameOver || !s.Features.Politics || !double.IsFinite(amount) || amount <= 0 ||
            amount != Math.Truncate(amount) || amount > s.Treasury || amount > s.DeferredRemittance)
            throw new InvalidOperationException("Ödeme tutarı ertelenen borç ve hazine bakiyesini aşamaz.");
        var paid = checked((long)amount);
        s.Treasury -= paid;
        s.DeferredRemittance -= paid;
        s.Council.Credit("izmir", paid);
        if (s.DeferredRemittance == 0)
        {
            s.MissedRemittances = 0;
            s.Flags.Remove("remittance_unpaid");
        }
        s.Notify($"Merkeze {paid} akçe ödendi. Kalan ertelenmiş borç {s.DeferredRemittance} akçe.");
    }

    public static void CloseYear(SimState s)
    {
        s.LastTaxableRevenue = s.TaxableRevenueYear;
        s.Policies.AnnualRemittance = Math.Max(500, (long)Math.Ceiling(s.TaxableRevenueYear * .10));
        var ordinary = (long)Math.Ceiling(s.Policies.AnnualRemittance * (1 - s.RemittanceRelief));
        if (s.Vacuum.Hold(s, ordinary) > 0) ordinary = 0;   // POL-79: held in escrow, settled once when the centre returns
        var due = ordinary + s.DeferredRemittance;
        s.DeferredRemittance = s.PostponeRemittance ? ordinary : 0;
        if (s.PostponeRemittance) due -= ordinary;
        if (Wartime(s.Year))
        {
            // Avarız (extraordinary cash levy) is cash; nüzul (grain requisition) purchases grain from available public stocks first.
            due += (long)Math.Ceiling(s.LastTaxableRevenue * .05);
            var grainDemand = s.Population * .05;
            double delivered = 0;
            foreach (var w in s.Warehouses)
            foreach (var good in new[] { "wheat", "barley" })
            {
                var owned = w.ProducerLots.Where(l => l.GoodId == good).Sum(l => l.Quantity);
                var take = Math.Min(grainDemand - delivered, Math.Max(0, w.Stock.GetValueOrDefault(good) - owned));
                if (take <= 0 || s.Owners.First(o => o.Id == w.OwnerId).Type != "state") continue;
                w.Stock[good] -= take; delivered += take;
            }
            due += (long)Math.Ceiling(Math.Max(0, grainDemand - delivered) * s.Market["wheat"].Price);
            s.Flags.Add("wartime_demands");
        }
        else s.Flags.Remove("wartime_demands");
        if (s.Treasury >= due)
        {
            s.AddTreasury(-due); s.MissedRemittances = 0;
            s.Council.Credit("izmir", due);
            s.Flags.Remove("remittance_unpaid"); Recover(s, 2);
        }
        else
        {
            // In the building game the centre takes what is in the chest, and the name suffers by what is missing.
            // A treasury one akçe short is not a treasury that sent nothing.
            var sent = s.Works.Enabled ? Math.Max(0, s.Treasury) : 0;
            if (sent > 0) { s.AddTreasury(-sent); s.Council.Credit("izmir", sent); }
            s.DeferredRemittance = checked(s.DeferredRemittance + due - sent);
            if (sent * 2 < due) s.MissedRemittances++;
            s.Flags.Add("remittance_unpaid");
            s.Reputation = Math.Max(0, s.Reputation - Integration.Terms.DebtReputation(s) * (due - sent) / due);
        }
        s.TaxableRevenueYear = 0; s.RemittanceRelief = 0; s.PostponeRemittance = false;
    }
}
