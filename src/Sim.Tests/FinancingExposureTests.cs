using Sim.Core;
using Sim.Politics;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class FinancingExposureTests
{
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
