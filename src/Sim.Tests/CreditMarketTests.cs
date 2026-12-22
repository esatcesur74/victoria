using Sim.Core;
using Sim.Politics;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class CreditMarketTests
{
    [Theory]
    [InlineData("limited", 1250, 675)]
    [InlineData("standard", 2500, 625)]
    [InlineData("extended", 3750, 575)]
    public void SignedTermsSurviveReloadAndSettleAgainstTheAgreedReserve(string level, long reserve, long fee)
    {
        var s = SimulationTests.City();
        s.CreditHistory.Trust["vakif"] = 75;
        long Cash(string id) => s.Owners.Single(o => o.Id == id).Cash;
        var before = Cash("merchant");
        var lender = Cash("vakif");
        CommandHandler.Execute(s, new("term_credit", "vakif", 52, level));
        Assert.Equal(before - reserve, TermCredit.Investable(s, s.Owners.Single(o => o.Id == "merchant")));
        CommandHandler.Execute(s, new("enforcement", "para_vakfi_faiz", Choice: "strict"));
        Assert.Equal(500, TermCredit.Quote(s, "vakif", 52, level).Fee);
        var path = Path.GetTempFileName();
        try
        {
            SaveGame.Write(s, path);
            s = SaveGame.Read(s.Defs, path);
        }
        finally { File.Delete(path); }
        Assert.Equal(52, s.Credit!.DueWeek);
        Assert.Equal(fee, s.Credit.Fee);
        Assert.Equal(reserve, s.Credit.GuaranteedAmount);
        s.Treasury = 0;
        s.Week = 51;
        TermCredit.CloseWeek(s);
        TermCredit.CloseWeek(s);
        Assert.Equal(reserve, s.Credit.GuarantorClaim);
        Assert.Equal(5000 + fee - reserve, s.Credit.LenderClaim);
        Assert.Equal(before - reserve, Cash("merchant"));
        Assert.Equal(lender - 5000 + reserve, Cash("vakif"));
    }

    [Fact]
    public void MarketRespectsCeilingsAndLegacyContracts()
    {
        var s = SimulationTests.City();
        Assert.Equal(375, TermCredit.Quote(s, "merchant", 26, "limited").Fee);
        Assert.Equal(750, TermCredit.Quote(s, "merchant").Fee);
        Assert.Equal(350, TermCredit.Quote(s, "merchant", 26, "extended").Fee);
        s.CreditHistory.Trust["merchant"] = 100;
        Assert.Equal(250, TermCredit.Quote(s, "merchant", 26, "extended").Fee);
        Assert.Equal(2500, System.Text.Json.JsonSerializer.Deserialize<TermCredit>("{}")!.GuaranteedAmount);
    }

    [Fact]
    public void InvalidOffersAndInsufficientSuretyLeaveCashUntouched()
    {
        var s = SimulationTests.City();
        var cash = s.Treasury;
        s.Owners.Single(o => o.Id == "vakif").Cash = 1500;
        foreach (var command in new PlayerCommand[] { new("term_credit", "merchant", 26.5, "limited"),
            new("term_credit", "merchant", 26, "unknown"), new("term_credit", "merchant", 52, "extended") })
            Assert.Throws<InvalidOperationException>(() => CommandHandler.Execute(s, command));
        Assert.Null(s.Credit);
        Assert.Empty(s.CommandLog);
        Assert.Equal(cash, s.Treasury);
        CommandHandler.Execute(s, new("term_credit", "merchant", 26, "limited"));
        Assert.Equal(cash + 5000, s.Treasury);
    }
}
