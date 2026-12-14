using Sim.Core;
using Sim.Politics;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class FinancingExposureTests
{
    [Fact]
    public void FrozenBillsReduceOnlyTheExposedHousesDiscountWithoutRepricingExistingDebt()
    {
        var s = SimulationTests.City();
        s.Week = 156;
        s.CreditHistory.Trust["merchant"] = 100;
        s.CreditHistory.Trust["vakif"] = 100;
        var initial = TermCredit.Quote(s, "merchant");
        TermCredit.Sign(s, "merchant");
        s.Bills.Frozen.Add(new("persia", "merchant", 2500));
        Assert.Equal(500, initial.Fee);
        Assert.Equal(initial.Fee, s.Credit!.Fee);
        Assert.Equal(625, TermCredit.Quote(s, "merchant").Fee);
        Assert.Equal(250, TermCredit.Quote(s, "vakif").Fee);
        s = s.Copy();
        CommandHandler.Execute(s, new("purchase_claim", "persia", 2000, "merchant"));
        Assert.Equal(initial.Fee, TermCredit.Quote(s, "merchant").Fee);
        Assert.Equal(100, s.CreditHistory.Standing("merchant"));
        Assert.Equal(initial.Fee, s.Credit!.Fee);
    }

    [Fact]
    public void LiquidityShockCannotExceedTheLegalCeilingOrOverrideFoundationRules()
    {
        var s = SimulationTests.City();
        s.CreditHistory.Trust["vakif"] = 90;
        s.Bills.Frozen.Add(new("persia", "vakif", 10000));
        Assert.Equal(375, TermCredit.Quote(s, "vakif").Fee);
        CommandHandler.Execute(s, new("enforcement", "para_vakfi_faiz", Choice: "strict"));
        Assert.Equal(250, TermCredit.Quote(s, "vakif").Fee);
    }

    [Fact]
    public void GuaranteeReducesNewCommitmentsWithoutRemovingCash()
    {
        var s = SimulationTests.City();
        var merchant = s.Owners.Single(o => o.Id == "merchant");
        merchant.Cash = 8000;
        Assert.Equal(4000, BillBook.Capacity(s, "merchant"));
        Assert.Contains(s.Revenue.Bids(s, "guild"), b => b.OwnerId == "merchant");
        CommandHandler.Execute(s, new("term_credit", "vakif"));
        Assert.Equal(8000, merchant.Cash);
        Assert.Equal(2750, BillBook.Capacity(s, "merchant"));
        Assert.DoesNotContain(s.Revenue.Bids(s, "guild"), b => b.OwnerId == "merchant");
        s = s.Copy();
        s.Treasury = s.Credit!.LenderClaim - 1000;
        CommandHandler.Execute(s, new("pay_term_credit"));
        Assert.Equal(3500, BillBook.Capacity(s, "merchant"));
        Assert.Contains(s.Revenue.Bids(s, "guild"), b => b.OwnerId == "merchant");
        s.Treasury = 1000;
        CommandHandler.Execute(s, new("pay_term_credit"));
        Assert.Equal(4000, BillBook.Capacity(s, "merchant"));
    }

    [Fact]
    public void GuarantorCanCommitAgainAfterSettlingExposureOnce()
    {
        var s = SimulationTests.City();
        var house = s.Owners.Single(o => o.Id == "vakif");
        house.Cash = 3000;
        s.Compact.Approved = "grain";
        s.Compact.ApprovalUntil = 100;
        Assert.NotNull(WorksShare.Offer(s));
        TermCredit.Sign(s, "merchant");
        Assert.Null(WorksShare.Offer(s));
        s.Week = 51;
        s.Treasury = 0;
        TermCredit.CloseWeek(s);
        Assert.Equal(500, house.Cash);
        Assert.Equal(house.Cash, TermCredit.Investable(s, house));
        Assert.Equal(125, BillBook.Capacity(s, "vakif"));
    }
}
