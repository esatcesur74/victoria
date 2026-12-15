using Sim.Core;

namespace Sim.Politics;

// One guaranteed municipal contract at a time. The quoted fee is fixed at signing.
public sealed class TermCredit
{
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
        s.Credit = credit;
        s.Notify($"{lender.Name} hazineye {Principal} akçe verdi. Kefil {guarantor.Name}. Yeni finansman için kullanılabilir nakdi en fazla {credit.GuaranteedAmount} akçe azalır.");
    }

    public static void Pay(SimState s)
    {
        var credit = s.Credit ?? throw new InvalidOperationException("Açık senet yok.");
        credit.LenderClaim -= Transfer(s, credit.LenderId, credit.LenderClaim);
        credit.GuarantorClaim -= Transfer(s, credit.GuarantorId, credit.GuarantorClaim);
        if (credit.LenderClaim + credit.GuarantorClaim == 0)
        {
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
        s.CreditHistory.Default(s, credit);
        s.Reputation = Math.Max(0, s.Reputation - 5);
        s.Notify($"Senet gecikti. İtibar −5. {guarantor.Name} {covered} akçe ödedi. Kalan borç her hafta tahsil edilecek.");
    }
}
