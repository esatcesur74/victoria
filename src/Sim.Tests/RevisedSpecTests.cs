using System.Text.Json;
using Sim.Core;
using Sim.Politics;
using Sim.Trade;
using Xunit;

namespace Sim.Tests;

public class RevisedSpecTests
{
    [Fact]
    public void ApprovedCatalogIncludesAllNewMarketsAndRuleFiles()
    {
        var d=SimulationTests.Data();Assert.Equal(71,d.Goods.Count);Assert.Equal(11,d.City.Routes.Count);Assert.Equal(12,d.Rules.Count);
        Assert.Equal(8,d.City.Routes.First(r=>r.Id=="istanbul").Prices["wheat"]);
        Assert.Equal(12,d.City.Routes.First(r=>r.Id=="venice").Prices["wheat"]);
    }

    [Fact]
    public void HistoricalClosuresAndDutchOpeningRespectBoundaries()
    {
        var s=SimulationTests.City();var venice=s.Routes.First(r=>r.Id=="venice");var dutch=s.Routes.First(r=>r.Id=="amsterdam");
        Assert.False(TradeSystem.IsOpen(s,dutch));s.Week=12*52;Assert.True(TradeSystem.IsOpen(s,dutch));
        s.Week=45*52;Assert.False(TradeSystem.IsOpen(s,venice));s.Week=69*52+51;Assert.False(TradeSystem.IsOpen(s,venice));
        s.Week=70*52;Assert.True(TradeSystem.IsOpen(s,venice));
    }

    [Fact]
    public void IndirectCargoCannotEnterMarketBeforeArrival()
    {
        var s=SimulationTests.City();s.Routes.RemoveAll(r=>r.Id!="india");var route=s.Routes[0];route.Capacity=0;
        s.Cargoes.Add(new(){RouteId="india",GoodId="hint_cloth",OwnerId=route.OwnerId,Quantity=20,ArrivalWeek=12});
        new TradeSystem().Step(s);Assert.Equal(0,s.Market["hint_cloth"].Sell);
        s.Week=12;new TradeSystem().Step(s);Assert.Equal(20,s.Market["hint_cloth"].Sell);
    }

    [Fact]
    public void SeededExternalPricesMoveWithinOnePercentPlusInflation()
    {
        var a=SimulationTests.City();var b=SimulationTests.City();var old=a.Routes[0].CurrentPrices["wheat"];
        new TradeSystem().Step(a);new TradeSystem().Step(b);
        var price=a.Routes[0].CurrentPrices["wheat"];
        Assert.Equal(price,b.Routes[0].CurrentPrices["wheat"]);
        Assert.InRange(price,old*.99,old*1.011);
    }

    [Fact]
    public void EnforcementChangesApplicationWithoutChangingTreatyLaw()
    {
        var s=SimulationTests.City();
        CommandHandler.Execute(s,new("enforcement","memnu_meta",Choice:"strict"));
        var treasury=s.Treasury;new RuleSystem().Step(s);
        Assert.Equal(treasury-40,s.Treasury);
        Assert.Equal(.05,RuleSystem.Settings(s,"memnu_meta").SmugglingShare);
        CommandHandler.Execute(s,new("enforcement","ahidname_customs",Choice:"lax"));
        CommandHandler.Execute(s,new("customs",Value:.2));
        Assert.Equal(.03,TradeSystem.CustomsRate(s,s.Routes.First(r=>r.Id=="venice")));
        Assert.Throws<InvalidOperationException>(()=>CommandHandler.Execute(s,new("enforcement","memnu_meta",Choice:"abolish")));
    }

    [Fact]
    public void LaxEnforcementAccumulatesInspectionRisk()
    {
        var s=SimulationTests.City();CommandHandler.Execute(s,new("enforcement","memnu_meta",Choice:"lax"));
        new RuleSystem().Step(s);Assert.Equal(.004,s.InspectionRisk,8);
    }

    [Fact]
    public void ReputationThresholdsUseImmediateAndThreeYearReviews()
    {
        var s=SimulationTests.City();s.Reputation=29;new GovernanceSystem().Step(s);Assert.False(s.GameOver);
        s.Week=155;new GovernanceSystem().Step(s);Assert.True(s.Dismissed);
        var immediate=SimulationTests.City();immediate.Reputation=9;new GovernanceSystem().Step(immediate);Assert.True(immediate.Dismissed);
        var boundary=SimulationTests.City();boundary.Reputation=30;boundary.Week=155;new GovernanceSystem().Step(boundary);Assert.False(boundary.GameOver);
    }

    [Fact]
    public void NormalModeRestoresLastReviewButIronModeCannot()
    {
        var s=SimulationTests.City();s.Reputation=9;new GovernanceSystem().Step(s);
        CommandHandler.Execute(s,new("restore_review"));Assert.False(s.GameOver);Assert.Equal(60,s.Reputation);Assert.Equal(0,s.Week);
        CommandHandler.Execute(s,new("mode",Choice:"iron"));s.Reputation=9;new GovernanceSystem().Step(s);
        Assert.Throws<InvalidOperationException>(()=>CommandHandler.Execute(s,new("restore_review")));
    }

    [Fact]
    public void GoalRewardsAreAwardedExactlyOnceAndAtMostThreeAreActive()
    {
        var s=SimulationTests.City();s.TotalTradeVolume=10000;var treasury=s.Treasury;
        CommandHandler.Execute(s,new("goal","trade_10000",1));new GovernanceSystem().Step(s);new GovernanceSystem().Step(s);
        Assert.Equal(treasury+1000,s.Treasury);Assert.Contains("trade_10000",s.CompletedGoals);
        foreach(var id in new[]{"population_5000","consulate","market_hub"})CommandHandler.Execute(s,new("goal",id,1));
        Assert.Throws<InvalidOperationException>(()=>CommandHandler.Execute(s,new("goal","crete_provisioning",1)));
    }

    [Fact]
    public void Year1700ScoresAndAllowsExplicitFreePlay()
    {
        var s=SimulationTests.City(true);s.Week=5200;s.Paused=false;
        Assert.False(new TickRunner().Advance(s));Assert.NotNull(s.FinalScore);Assert.True(s.PeriodFinished);
        CommandHandler.Execute(s,new("free_play"));CommandHandler.Execute(s,new("pause",Value:0));
        Assert.True(new TickRunner().Advance(s));Assert.Equal(5201,s.Week);
    }

    [Fact]
    public void CheckpointsDoNotRecursivelyNest()
    {
        var s=SimulationTests.City();GovernanceSystem.Checkpoint(s);var length=s.ReviewCheckpointJson!.Length;
        GovernanceSystem.Checkpoint(s);Assert.Equal(length,s.ReviewCheckpointJson!.Length);
        using var json=JsonDocument.Parse(s.ReviewCheckpointJson);Assert.Equal(JsonValueKind.Null,json.RootElement.GetProperty("review_checkpoint_json").ValueKind);
    }

    [Fact]
    public void ProvisioningPostsOrdersEvenWhenLocalPricesExceedExternalPrices()
    {
        var s=SimulationTests.City();s.Market["wheat"].Price=10;s.Market["wheat"].Sell=100;
        new TradeSystem().Step(s);
        Assert.True(s.Routes.First(r=>r.Id=="istanbul").LastVolumes["wheat"]>0);
    }

    [Fact]
    public void SharedOwnerReservationsPreventMultipleRoutesOverspending()
    {
        var s=SimulationTests.City();s.Routes.RemoveAll(r=>r.Millet!="frenk");
        var owner=s.Owners.First(o=>o.Id=="frenk");owner.Cash=100;
        foreach(var r in s.Routes){r.Prices=new(){{"olive_oil",40}};r.CurrentPrices=new(r.Prices);r.ExportGoods=[];r.ImportGoods=[];}
        s.Market["olive_oil"].Sell=100;
        new TradeSystem().Step(s);
        Assert.InRange(s.ReservedCash.GetValueOrDefault(owner.Id),0,100);
        new Sim.Economy.PriceSystem().Step(s);TradeSystem.Settle(s);
        Assert.True(owner.Cash>=0);
    }

    [Fact]
    public void ExporterPaysItsShareOfBlackMarketPurchases()
    {
        var s=SimulationTests.City();var r=s.Routes[0];s.Routes.RemoveAll(x=>x!=r);
        r.LastVolumes["olive_oil"]=100;r.CurrentPrices["olive_oil"]=20;r.Freight=0;
        var m=s.Market["olive_oil"];m.Buy=100;m.Sell=100;m.Fulfillment=.5;m.BlackMarket=15;m.Price=5;m.FreePrice=10;
        var owner=s.Owners.First(o=>o.Id==r.OwnerId);var before=owner.Cash;
        TradeSystem.Settle(s);
        Assert.Equal(65,r.SettledVolumes["olive_oil"],8);
        // Fixed-price provisioning pays 65*15; purchases cost 50*5+15*10,
        // customs apply only to legal 50*5 at 5 percent, rounded up.
        // ECO-34: hamaliye on the 50 legal units only; smuggled-free black market pays no porters.
        Assert.Equal(before-413+975-(long)(50*s.Policies.Porterage),owner.Cash);
    }

    [Fact]
    public void ClosedRouteRetainsUndeliveredCargoUntilItReopens()
    {
        var s=SimulationTests.City();s.Week=45*52;var route=s.Routes.First(r=>r.Id=="venice");route.Capacity=0;
        s.Cargoes.Add(new(){RouteId=route.Id,OwnerId=route.OwnerId,GoodId="glass",Quantity=10,ArrivalWeek=s.Week});
        new TradeSystem().Step(s);Assert.Equal(0,s.Market["glass"].Sell);
        s.Week=70*52;new TradeSystem().Step(s);Assert.Equal(10,s.Market["glass"].Sell);
    }

    [Fact]
    public void DestroyedProducerKeepsOwnershipOfSurvivingStoredHarvest()
    {
        var s=SimulationTests.City();var w=s.Warehouses[0];w.Stock=new(){{"wheat",100}};w.SellOrders=new(){{"wheat",100}};
        s.Defs.Goods["wheat"].BasePrice=6;
        w.ProducerLots=[new(){GoodId="wheat",BuildingId="destroyed_farm",OwnerId="merchant",Quantity=100}];
        var owner=s.Owners.First(o=>o.Id=="merchant");var before=owner.Cash;
        new Sim.Economy.WarehouseSystem().Step(s);var m=s.Market["wheat"];m.Buy=100;
        new Sim.Economy.PriceSystem().Step(s);Sim.Economy.WarehouseSystem.Settle(s);
        Assert.Equal(before+600,owner.Cash);
    }
}
