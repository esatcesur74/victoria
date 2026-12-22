using Sim.Core;

namespace Sim.Politics;

// ECO-35: one record per stage of a signed bill, in the same shape as the political layer's
// FiscalEvent (POL-36/40/47) so integration can pass it through unchanged. Kinds produced here:
// "late" and "guarantor_lost" (two separate records at default), "partial" (first collection
// after default, cumulative), "settled" (closed in full). Records are never rewritten.
public sealed record FiscalRecord(string DebtId, string Kind, string Lender, string Guarantor, long Amount, int WeeksLate,
    long Collected = 0, long GuarantorPaid = 0);

// One guaranteed municipal contract at a time. The quoted fee is fixed at signing.
public sealed class TermCredit
{
    // Reproducible, permanent bill id: lender-signing year-sequence (e.g. "vakif-1620-1").
    public string Id { get; set; } = "";
    public long ClaimAtDefault { get; set; }
    public long CollectedAfterDefault { get; set; }
    public const long Principal = 5000;
    public const long GuaranteeLimit = Principal / 2;
    public string LenderId { get; init; } = "";
    public string GuarantorId { get; init; } = "";
    public int DueWeek { get; init; }
    public long GuaranteedAmount { get; init; } = GuaranteeLimit;
    public long Fee { get; init; }
    public long LenderClaim { get; set; }
    public long GuarantorClaim { get; set; }
    public bool Overdue { get; set; }

    // Izmir scenario balance: only actual claims confer political leverage.
    public double Influence(string estate)
    {
        var owner = estate switch { "ulema" => "vakif", "tuccarlar" => "merchant", _ => null };
        var claim = owner == LenderId ? LenderClaim : owner == GuarantorId ? GuarantorClaim : 0;
        return claim / 10.0;
    }

    public int Pressure(SimState s, string estate)
    {
        if (Influence(estate) == 0) return 0;
        if (Overdue) return 18;
        return estate switch
        {
            "ulema" when s.Enforcement["para_vakfi_faiz"] == "lax" => 12,
            "tuccarlar" when s.Compact.Customs(s) > .05 || s.Policies.ExportBans.Count > 0 => 12,
            _ => 0
        };
    }

    public static TermCredit Quote(SimState s, string lender, double term = 0, string security = "")
    {
        if (!s.Features.Politics || s.CityId != "izmir_1600" || lender is not ("vakif" or "merchant"))
            throw new InvalidOperationException("Bu sözleşme kullanılamıyor.");
        var foundation = lender == "vakif";
        var weeks = term switch
        {
            0 => foundation ? 26 : 52,
            26 => 26,
            52 => 52,
            _ => throw new InvalidOperationException("Vade 26 veya 52 hafta olmalı.")
        };
        // Scenario terms: trade a quarter of principal in surety for one annual percentage point.
        var (guarantee, premium) = security switch
        {
            "" or "standard" => (GuaranteeLimit, 0m),
            "limited" => (Principal / 4, .01m),
            "extended" => (Principal * 3 / 4, -.01m),
            _ => throw new InvalidOperationException("Geçersiz kefalet düzeyi.")
        };
        var rule = s.Defs.Rules["para_vakfi_faiz"];
        var floor = (decimal)rule.MinimumInterest;
        var ceiling = foundation && s.Enforcement["para_vakfi_faiz"] == "strict"
            ? floor : (decimal)rule.MaximumInterest;
        var rate = Math.Clamp((decimal)s.CreditHistory.AnnualRate(s, lender) + premium, floor, ceiling);
        var fee = (long)Math.Ceiling(Principal * rate * weeks / 52);
        return new()
        {
            LenderId = lender, GuarantorId = foundation ? "merchant" : "vakif",
            GuaranteedAmount = guarantee, DueWeek = checked(s.Week + weeks), Fee = fee, LenderClaim = Principal + fee
        };
    }

    // Reserve for voluntary commitments only. Trading losses can still exhaust a guarantor.
    public static long Investable(SimState s, Owner owner)
    {
        var held = s.Credit is { Overdue: false } loan && loan.GuarantorId == owner.Id
            ? Math.Min(loan.GuaranteedAmount, loan.LenderClaim) : 0;
        return Math.Max(0, owner.Cash - held);
    }

    public bool Funded(SimState s) =>
        s.Owners.Any(o => o.Id == LenderId && o.Cash >= Principal) &&
        s.Owners.Any(o => o.Id == GuarantorId && o.Cash >= GuaranteedAmount);

    public static void Sign(SimState s, string lenderId, double term = 0, string security = "")
    {
        if (s.Credit != null) throw new InvalidOperationException("Önce mevcut senedi kapatın.");
        var credit = Quote(s, lenderId, term, security);
        var lender = s.Owners.Single(o => o.Id == credit.LenderId);
        var guarantor = s.Owners.Single(o => o.Id == credit.GuarantorId);
        if (!credit.Funded(s))
            throw new InvalidOperationException("Finansörün veya kefilin nakdi yetersiz.");
        s.Treasury = checked(s.Treasury + Principal);
        lender.Cash -= Principal;
        credit.Id = $"{credit.LenderId}-{s.Year}-{++s.CreditSequence}";
        s.Credit = credit;
        s.Notify($"{lender.Name} hazineye {Principal} akçe verdi. Kefil {guarantor.Name}. Yeni finansman için kullanılabilir nakdi en fazla {credit.GuaranteedAmount} akçe azalır.");
    }

    public static void Pay(SimState s)
    {
        var credit = s.Credit ?? throw new InvalidOperationException("Açık senet yok.");
        var paid = Transfer(s, credit.LenderId, credit.LenderClaim);
        credit.LenderClaim -= paid;
        var toGuarantor = Transfer(s, credit.GuarantorId, credit.GuarantorClaim);
        credit.GuarantorClaim -= toGuarantor;
        // Collected counts only what the city paid the lender; the surety's own refund is separate.
        if (credit.Overdue && paid > 0)
        {
            var first = credit.CollectedAfterDefault == 0;
            credit.CollectedAfterDefault += paid;
            if (first && credit.LenderClaim + credit.GuarantorClaim > 0)
                Record(s, credit, "partial", credit.ClaimAtDefault, collected: credit.CollectedAfterDefault);
        }
        if (credit.LenderClaim + credit.GuarantorClaim == 0)
        {
            // Only a bill that went bad is reported as settled: trust recovers after trouble.
            if (credit.Overdue)
                Record(s, credit, "settled", credit.ClaimAtDefault, collected: credit.CollectedAfterDefault, guarantorPaid: credit.GuarantorPaidAtDefault);
            s.CreditHistory.Paid(s, credit);
            s.Credit = null;
            s.Notify("Kefilli senet kapandı.");
        }
    }

    private static long Transfer(SimState s, string ownerId, long claim)
    {
        // WagesSystem alone pays wage arrears. Protect those funds even if a
        // player orders repayment before the next payroll. Lender precedes surety.
        if (claim <= 0 || s.Treasury <= 0 || s.PublicPayrollArrears >= s.Treasury) return 0;
        var reserve = checked((long)Math.Ceiling(Math.Max(0, s.PublicPayrollArrears)));
        var amount = Math.Min(claim, s.Treasury - reserve);
        if (amount == 0) return 0;
        var owner = s.Owners.Single(o => o.Id == ownerId);
        owner.Cash = checked(owner.Cash + amount);
        s.Treasury -= amount;
        return amount;
    }

    public long GuarantorPaidAtDefault { get; set; }

    // Bills from older saves get their id on first use, from fields that never change.
    public string Key => Id != "" ? Id : Id = $"{LenderId}-legacy-{DueWeek}";

    private static void Record(SimState s, TermCredit c, string kind, long amount, long collected = 0, long guarantorPaid = 0) =>
        s.FiscalRecords.Add(new(c.Key, kind, c.LenderId, c.GuarantorId, amount, Math.Max(0, s.Week + 1 - c.DueWeek), collected, guarantorPaid));

    public static void CloseWeek(SimState s)
    {
        if (s.Credit is not { } credit) return;
        if (s.Week + 1 == credit.DueWeek - 4)
            s.Notify($"Senet için son 4 hafta. Ödenecek tutar {credit.LenderClaim} akçe.");
        if (s.Week + 1 < credit.DueWeek) return;
        Pay(s);
        if (s.Credit == null || credit.Overdue) return;

        // The guarantor acquires a claim against the city only for cash actually paid.
        var guarantor = s.Owners.Single(o => o.Id == credit.GuarantorId);
        var lender = s.Owners.Single(o => o.Id == credit.LenderId);
        var covered = Math.Min(Math.Min(credit.GuaranteedAmount, credit.LenderClaim), Math.Max(0, guarantor.Cash));
        lender.Cash = checked(lender.Cash + covered);
        guarantor.Cash -= covered;
        credit.LenderClaim -= covered;
        credit.GuarantorClaim = covered;
        credit.Overdue = true;
        credit.ClaimAtDefault = credit.LenderClaim + covered;
        credit.GuarantorPaidAtDefault = covered;
        Record(s, credit, "late", credit.ClaimAtDefault);
        if (covered > 0) Record(s, credit, "guarantor_lost", covered, guarantorPaid: covered);
        s.CreditHistory.Default(s, credit);
        s.Reputation = Math.Max(0, s.Reputation - 5);
        s.Notify($"Senet gecikti. İtibar −5. {guarantor.Name} {covered} akçe ödedi. Kalan borç her hafta tahsil edilecek.");
    }
}
