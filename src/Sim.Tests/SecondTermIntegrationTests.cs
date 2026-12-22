using Sim.Core;
using Sim.Economy;
using Sim.Integration;
using Sim.Politics;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

// INT-32..37: the second-term economy (ECO-44..55) wired to the second-term politics (POL-59..70).
public class SecondTermIntegrationTests
{
    private static Owner House(SimState s, string id) => s.Owners.Single(o => o.Id == id);

    [Fact]
    public void Int32_ClaimsGiveTheHouseOneVoiceAcrossTwoGenerationsUntilRepaid()
    {
        var s = SimulationTests.City();
        var merchants = Communities.RolesOf(s).Merchant;
        Assert.Equal(0, HouseInfluence.Opinion(s, merchants));
        PublicNote.Issue(s, "a", "merchant", 2000, true, 1600);
        Assert.Equal(2, HouseInfluence.Points(s, "merchant"));
        Assert.Equal(2, HouseInfluence.Opinion(s, merchants));
        Assert.Equal(0, HouseInfluence.Opinion(s, "ulema"));
        s.Network.Succeed(s, "merchant", 1, 0, "a", "b");
        Assert.Equal(1, HouseInfluence.Generation(s, "merchant"));
        Assert.Equal(2, HouseInfluence.Opinion(s, merchants));   // two heirs, still one voice
        s = s.Copy();
        s.Network.Succeed(s, "merchant", 2, 0, "c");
        Assert.Equal(2, HouseInfluence.Generation(s, "merchant"));
        Assert.Equal(2, HouseInfluence.Opinion(s, merchants));
        s.Week = 52;
        s.Council.Balance = 10_000;
        s.Network.Notes["a"].Settle(s, 0, false);
        Assert.Equal(0, HouseInfluence.Claim(s, "merchant"));
        Assert.Equal(0, HouseInfluence.Opinion(s, merchants));   // debt closed: the influence falls
    }

    private static (SimState S, DepositBank Bank) Banked()
    {
        var s = SimulationTests.City();
        s.Treasury = 10_000;
        var bank = s.Network.Banks["bursa"] = DepositBank.Open(RegionalCredit.Compare(1, false, true, false));
        bank.Deposit(House(s, "merchant"), 1000);
        bank.Advance(House(s, "armenian"), 800);
        return (s, bank);
    }

    [Fact]
    public void Int33_OnePortRumourStartsOneRunThatAReloadDoesNotRestart()
    {
        var (s, bank) = Banked();
        Assert.True(s.Rumours.Spread(s, "veba"));
        s.Panic.Step(s);
        Assert.Equal(0, s.Panic.Demanded);                       // the news needs a week
        s.Week++;
        s.Panic.Step(s);
        Assert.Equal(1000, s.Panic.Demanded);
        Assert.Equal(200, s.Panic.Paid);
        Assert.Equal(800, bank.Waiting);
        s = s.Copy();
        bank = s.Network.Banks["bursa"];
        bank.Recover(House(s, "armenian"), 800);
        Assert.Equal(800, bank.Withdraw(House(s, "merchant"), false));
        s.Week++;
        s.Panic.Step(s);
        Assert.Equal(1000, s.Panic.Demanded);                    // no second run after loading
        Assert.Equal(0, bank.Waiting);

        (s, bank) = Banked();
        s.Rumours.Spread(s, "kitlik");                           // a quarter rumour does not reach the money-changers
        s.Week += 2;
        s.Panic.Step(s);
        Assert.Equal(0, s.Panic.Demanded);
    }

    [Fact]
    public void Int33_AnOfficialDenialStopsOrCalmsTheRun()
    {
        var (s, bank) = Banked();
        s.Rumours.Spread(s, "veba");
        s.Rumours.Deny(s, "veba");                              // denied in time: no run
        s.Week++;
        s.Panic.Step(s);
        Assert.Equal(0, s.Panic.Demanded);
        Assert.Equal(1000, bank.Reserve + bank.Advances);

        (s, bank) = Banked();
        s.Rumours.Spread(s, "veba");
        s.Week++;
        s.Panic.Step(s);
        Assert.Equal(800, bank.Waiting);
        s.Rumours.Deny(s, "veba");                              // denied late: the queue goes home
        s.Week++;
        s.Panic.Step(s);
        Assert.Equal(0, bank.Waiting);
        Assert.Equal(800, s.Panic.Calmed);
        Assert.Equal(100, bank.Confidence);
        Assert.Equal(800, bank.Deposits);                        // the saver keeps the rest on deposit
        Assert.Empty(s.Panic.Runs);
    }

    private static SimState AtWar()
    {
        var s = SimulationTests.City();
        s.WarFinance.Authority = true;
        s.WarFinance.PendingYear = s.Year;
        s.WarFinance.Deadline = s.Week + WarFinance.AnswerWeeks;
        s.WarDebt.Lender = "merchant";
        return s;
    }

    [Fact]
    public void Int34_TheWarLoanIsOneNoteRolledInWarAndPenalisedOnceAtPeace()
    {
        var s = AtWar();
        var treasury = s.Treasury;
        var cash = House(s, "merchant").Cash;
        var centre = s.Council.Balance;
        s.WarFinance.Answer(s, "loan");
        var id = WarDebt.Id(s.Year);
        Assert.Empty(s.WarFinance.Loans);                        // the city's own repayment is not charged
        Assert.Equal(id, s.WarDebt.Notes[s.Year]);
        Assert.Equal(cash - WarFinance.Cost, House(s, "merchant").Cash);
        Assert.Equal(centre + WarFinance.Cost, s.Council.Balance);
        Assert.Equal(treasury, s.Treasury);
        var note = s.Network.Notes[id];

        s.Week = note.Due;                                       // renewal under wartime authority
        s.Council.Balance = 0;
        s.WarDebt.Step(s);
        Assert.Equal(WarFinance.Cost, note.Principal);
        Assert.Empty(s.WarDebt.Defaulted);
        Assert.Single(s.Network.Notes);

        s = s.Copy();
        note = s.Network.Notes[id];
        s.WarFinance.Authority = false;                          // peace: nothing is rolled
        s.Week = note.Due;
        s.Council.Balance = 100;
        var before = House(s, "merchant").Cash;
        s.WarDebt.Step(s);
        Assert.Equal(0, note.Principal);
        Assert.True(note.Arrears > 0);
        Assert.Equal(before + 100, House(s, "merchant").Cash);
        Assert.Single(s.WarDebt.Marks);
        Assert.Equal(-WarDebt.DefaultAnger, s.WarDebt.Opinion(s.Week, Communities.RolesOf(s).Merchant));
        var arrears = note.Arrears;

        s.Week = note.Due;                                       // default carries no second interest or penalty
        s.Council.Balance = 0;
        s.WarDebt.Step(s);
        Assert.Equal(arrears, note.Arrears);
        Assert.Single(s.WarDebt.Marks);
    }

    [Fact]
    public void Int34_WithoutALenderTheCityRepaysAsBefore()
    {
        var s = AtWar();
        s.WarDebt.Lender = "";
        s.WarFinance.Answer(s, "loan");
        Assert.Single(s.WarFinance.Loans);
        Assert.Empty(s.Network.Notes);
    }

    private static TradeRoute Persia(SimState s)
    {
        var r = s.Routes.Single(x => x.Id == "persia");
        r.Prices["broadcloth"] = r.CurrentPrices["broadcloth"] = 5000;
        House(s, r.OwnerId).Cash = 1_000_000;
        return r;
    }

    private static void Week(SimState s)
    {
        new TradeSystem().Step(s);
        s.Market["broadcloth"].Fulfillment = 1;
        TradeSystem.Settle(s);
    }

    [Fact]
    public void Int35_EmbargoedGoodsAreLegalSmuggledOrSeizedOnceAndRecoverAfterLift()
    {
        var s = SimulationTests.City();
        var r = Persia(s);
        var open = TradeSystem.EffectiveCapacity(s, r);
        var ring = new Contraband { Broker = "merchant", Detection = 1 };
        s.Network.Smuggling.Add(r.Id, ring);
        Week(s);                                                 // no embargo: the ring stays idle
        Assert.Equal(0, ring.Seized + ring.Dispatched);
        Assert.True(r.SettledVolumes.GetValueOrDefault("broadcloth") > 0);

        CommandHandler.Execute(s, new("embargo", r.Id, Choice: "impose"));
        var cargoes = s.Cargoes.Count(c => c.RouteId == r.Id && c.Export);
        Week(s);
        var smuggled = r.SmuggledVolumes.GetValueOrDefault("broadcloth");
        Assert.True(smuggled > 0);
        Assert.Equal(smuggled, ring.Seized, 6);                  // every unit once, all seized
        Assert.Equal(0, ring.Dispatched);
        Assert.Equal(0, r.SettledVolumes["broadcloth"]);
        Assert.True(s.Cargoes.Count(c => c.RouteId == r.Id && c.Export) <= cargoes);   // nothing seized sails

        CommandHandler.Execute(s, new("embargo", r.Id, Choice: "exempt"));
        var seized = ring.Seized;
        Week(s);                                                 // exempted goods are legal again
        Assert.Equal(seized, ring.Seized);
        Assert.False(r.SmuggledVolumes.ContainsKey("broadcloth"));

        CommandHandler.Execute(s, new("embargo", r.Id, Choice: "lift"));
        Assert.Equal(open, TradeSystem.EffectiveCapacity(s, r), 6);
        var customs = s.TaxIncome.GetValueOrDefault("customs");
        Week(s);
        Assert.Equal(seized, ring.Seized);
        Assert.True(r.SettledVolumes["broadcloth"] > 0);
        Assert.True(s.TaxIncome.GetValueOrDefault("customs") > customs);
    }

    private static Seller[] Offers() =>
        [new("merchant", 60, 10, 20, true), new("armenian", 60, 12, 15, false)];

    [Fact]
    public void Int36_TenderLedgersAgreeThroughFavourWithdrawalAndInspection()
    {
        var s = SimulationTests.City();
        s.Treasury = 100_000;
        var treasury = s.Treasury;
        var clean = s.Tenders.Tender(s, "t1", 100, 20, "", Offers());
        Assert.Equal(60, clean.Units["armenian"]);
        Assert.Equal(40, clean.Units["merchant"]);
        Assert.Equal(60 * 15 + 40 * 20, clean.Paid);
        Assert.True(clean.Reconciled);
        Assert.Equal(treasury - clean.Paid, s.Treasury);
        Assert.Throws<InvalidOperationException>(() => s.Tenders.Tender(s, "t1", 10, 20, "", Offers()));
        Assert.Throws<InvalidOperationException>(() => s.Tenders.Tender(s, "t2", 100, 20, "merchant", Offers()));

        s.Household.Ties.Add(new() { Estate = PublicTender.EstateOf(s), Amount = 5 });
        var merchant = House(s, "merchant").Cash;
        var favour = s.Tenders.Tender(s, "t2", 100, 20, "merchant", Offers());
        Assert.Equal(60, favour.Units["merchant"]);
        Assert.Equal((20 - 15) * 60, favour.Premium);
        Assert.Equal(merchant + 60 * 20, House(s, "merchant").Cash);
        Assert.Contains(s.Interests.Conflicts, c => c.Kind == "ihale");
        Assert.True(favour.Reconciled);

        s = s.Copy();
        favour = s.Tenders.Awards.Single(a => a.Id == "t2");
        var armenian = House(s, "armenian").Cash;
        var before = s.Treasury;
        s.Tenders.Withdraw(s, "t2", "armenian");
        Assert.Equal(armenian - 40 * 15, House(s, "armenian").Cash);
        Assert.Equal(before + 40 * 15, s.Treasury);
        Assert.True(favour.Reconciled);

        var reputation = s.Reputation;
        before = s.Treasury;
        s.Tenders.Inspect(s);
        s.Tenders.Inspect(s);                                    // once only
        Assert.Equal(before + 300, s.Treasury);
        Assert.Equal(Math.Max(0, reputation - PublicTender.InspectReputation), s.Reputation);
        Assert.True(favour.Reconciled);
        Assert.Equal(favour.Paid, s.Tenders.Awards.Single(a => a.Id == "t2").Receipts.Values.Sum());
    }

    [Fact]
    public void Int37_PortShareBecomesLeverageThatRisesAndFallsBack()
    {
        var s = SimulationTests.City();
        House(s, "merchant").Cash = 100_000;
        var a = new PortBid("istanbul", 1, 10, 100);
        var b = new PortBid("selanik", 1, 10, 100);
        for (var i = 0; i < 6; i++) s.Network.BookPort(s, $"a{i}", "merchant", 10, 1000, 10, a);
        s.PortPower.Observe(s);
        Assert.Equal(PortPower.MaxPower, s.PortPower.Power(s, "istanbul"));
        Assert.True(s.PortPower.Power(s, "selanik") < 0);

        var ist = s.Cities["istanbul"]; var sel = s.Cities["selanik"];
        foreach (var c in new[] { ist, sel }) { c.PetitionDeadline = s.Week + 10; c.Support = 45; }
        s.Council.Settle(s);
        Assert.Equal(0, ist.PetitionDeadline);                   // 45 + 15 leverage: the centre gives way
        Assert.True(sel.PetitionDeadline > 0);

        s = s.Copy();
        s.Week += PortPower.Window;                             // a year later the trade has moved
        for (var i = 0; i < 6; i++) s.Network.BookPort(s, $"b{i}", "merchant", 10, 1000, 10, b);
        s.PortPower.Observe(s);
        Assert.Equal(PortPower.MaxPower, s.PortPower.Power(s, "selanik"));
        Assert.True(s.PortPower.Power(s, "istanbul") < 0);
        s.Week += PortPower.Window;
        s.PortPower.Observe(s);
        Assert.Equal(0, s.PortPower.Power(s, "istanbul"));     // no calls, no leverage either way
        Assert.Equal(12, s.PortPower.Seen.Count);              // a call is counted once, never again
    }
}
