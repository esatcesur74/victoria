using System.Text.Json;
using Sim.Core;
using Sim.Data;
using Sim.Economy;
using Sim.Events;
using Sim.Politics;
using Sim.Trade;
using Sim.Save;
using Xunit;

namespace Sim.Tests;

public class PolicyTests
{
    [Fact]
    public void TreatyRateDoesNotChangeWhenOrdinaryCustomsChange()
    {
        var s=SimulationTests.City();
        CommandHandler.Execute(s,new("customs",Value:.2));
        Assert.Equal(.03,TradeSystem.CustomsRate(s,s.Routes.First(r=>r.Millet=="frenk")));
        Assert.Equal(.2,TradeSystem.CustomsRate(s,s.Routes.First(r=>r.Millet=="muslim")));
    }

    [Fact]
    public void ExportBanPreventsOnlyExports()
    {
        var s=SimulationTests.City();var r=s.Routes[0];
        s.Defs.Rules["istanbul_iase"].AnnualQuota.Clear();
        r.Prices.Clear();r.Prices["wheat"]=12;r.CurrentPrices=new(r.Prices);r.ExportGoods=[];r.ImportGoods=[];
        s.Market["wheat"].Sell=100;
        CommandHandler.Execute(s,new("export_ban","wheat",1));
        new TradeSystem().Step(s);
        Assert.False(r.LastVolumes.ContainsKey("wheat"));
        r.Prices["wheat"]=1;
        r.CurrentPrices=new(r.Prices);
        new TradeSystem().Step(s);
        Assert.True(r.LastVolumes["wheat"]<0);
    }

    [Fact]
    public void SeaCapacityIsHalvedInWinterAndSharedBetweenGoods()
    {
        var winter=SimulationTests.City();winter.Routes[0].Prices=new(){{"iron",1},{"coffee",1}};winter.Routes[0].CurrentPrices=new(winter.Routes[0].Prices);winter.Routes[0].ImportGoods=[];
        var summer=winter.Copy();summer.Week=26;
        new TradeSystem().Step(winter);new TradeSystem().Step(summer);
        var a=winter.Routes[0].LastVolumes.Values.Sum(Math.Abs);
        var b=summer.Routes[0].LastVolumes.Values.Sum(Math.Abs);
        Assert.Equal(b*.5,a,8);
        Assert.True(b<=summer.Routes[0].Capacity);
        Assert.Equal(0,TradeSystem.Volume(0,20,10,0,0));
    }

    [Fact]
    public void StorageSpoilsAndNeverExceedsCapacity()
    {
        var s=SimulationTests.City();var w=s.Warehouses[0];
        w.Stock=new(){{"wheat",100}};w.SellOrders.Clear();w.Capacity=100;
        new ModifierSystem().Step(s);
        Assert.Equal(99.8,w.Stock["wheat"],6);
        w.BuyOrders["wheat"]=100;s.Market["wheat"].Fulfillment=1;
        new WarehouseSystem().Step(s);
        WarehouseSystem.Settle(s);
        Assert.Equal(100,w.Stock.Values.Sum(),6);
    }

    [Fact]
    public void TaxFarmTransfersUpfrontCashAndExpiresAfter156Weeks()
    {
        var s=SimulationTests.City();var total=s.Treasury+s.Owners.Sum(o=>o.Cash);
        CommandHandler.Execute(s,new("tax_farm","customs"));
        Assert.Equal(total,s.Treasury+s.Owners.Sum(o=>o.Cash));
        Assert.Single(s.TaxFarms);
        s.Week=156;new ModifierSystem().Step(s);
        Assert.Empty(s.TaxFarms);
    }

    [Fact]
    public void CizyeIsAnnualAndExcludesTreatyForeigners()
    {
        var s=SimulationTests.City();s.Buildings.Clear();s.Pops.Clear();
        s.Pops.Add(new(){Id="rum",Profession="hamal",Millet="rum",Size=100});
        s.Pops.Add(new(){Id="frenk",Profession="frenk_tuccar",Millet="frenk",Size=100});
        new TaxSystem().Step(s);Assert.Equal(0,s.Pops[0].Tax);
        s.Week=51;new TaxSystem().Step(s);
        Assert.Equal(300,s.Pops[0].Tax);Assert.Equal(0,s.Pops[1].Tax);
    }

    [Fact]
    public void UnpaidRemittancesReduceReputationAndTenureRulesDecideDismissal()
    {
        var s=SimulationTests.City();s.Treasury=0;s.Buildings.Clear();s.Pops.Clear();
        s.Week=51;new TaxSystem().Step(s);Assert.False(s.GameOver);
        s.Week=103;new TaxSystem().Step(s);Assert.False(s.GameOver);
        Assert.True(s.Reputation<30);
        s.Week=155;new GovernanceSystem().Step(s);Assert.True(s.GameOver);
    }

    [Fact]
    public void EstateSatisfactionChangesAtMostTwoPointsPerWeek()
    {
        var s=SimulationTests.City();s.Estates["ulema"].EventOpinion=-100;
        new EstateSystem().Step(s);
        Assert.Equal(58,s.Estates["ulema"].Satisfaction);
    }

    [Fact]
    public void PreviewDoesNotMutateStateOrRandomSequence()
    {
        var s=SimulationTests.City();var before=JsonSerializer.Serialize(s,Definitions.Json);
        var result=CommandHandler.Preview(s,new("price_cap","bread",8));
        Assert.Equal(before,JsonSerializer.Serialize(s,Definitions.Json));
        Assert.True(result.PriceDeltas["bread"]<0);
    }

    [Fact]
    public void MerchantCannotBeBuiltThroughPublicWorksCommand()
    {
        var s=SimulationTests.City();
        Assert.Throws<InvalidOperationException>(()=>CommandHandler.Execute(s,new("public_build","bakery",Choice:"expansion_0")));
        Assert.Throws<ArgumentOutOfRangeException>(()=>CommandHandler.Execute(s,new("customs",Value:-1)));
    }

    [Fact]
    public void SaveLoadPreservesContinuationAndPendingCrisis()
    {
        var a=SimulationTests.City();a.PendingEvent="celali_migration";
        a.Modifiers.Add(new(){Id="test",Target="harvest",Multiplier=.5,ExpiresWeek=13});
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try
        {
            SaveGame.Write(a,path);var b=SaveGame.Read(a.Defs,path);
            Assert.Equal("celali_migration",b.PendingEvent);
            CommandHandler.Execute(a,new("event_option",Value:0));CommandHandler.Execute(b,new("event_option",Value:0));
            a.Paused=b.Paused=false;
            for(var i=0;i<20;i++){new TickRunner().Advance(a);new TickRunner().Advance(b);}
            Assert.Equal(JsonSerializer.Serialize(a,Definitions.Json),JsonSerializer.Serialize(b,Definitions.Json));
        }
        finally {File.Delete(path);}
    }

    [Theory]
    [InlineData("{\"type\":\"price_above\",\"good\":\"bread\",\"value\":9}")]
    [InlineData("{\"type\":\"price_below\",\"good\":\"bread\",\"value\":11}")]
    [InlineData("{\"type\":\"zumre_below\",\"zumre\":\"ulema\",\"value\":70}")]
    [InlineData("{\"type\":\"treasury_below\",\"value\":1000000}")]
    [InlineData("{\"type\":\"stock_below\",\"good\":\"wheat\",\"value\":100000}")]
    [InlineData("{\"type\":\"pop_wealth_below\",\"value\":20}")]
    [InlineData("{\"type\":\"season_is\",\"season\":\"winter\"}")]
    [InlineData("{\"type\":\"date_in_window\"}")]
    public void EventConditionsUseLiveState(string json)
    {
        var s=SimulationTests.City();using var doc=JsonDocument.Parse(json);
        Assert.True(EventEngine.Evaluate(s,s.Defs.Events["celali_migration"],doc.RootElement));
    }

    [Fact]
    public void FlagsAndAllEventEffectsAreApplied()
    {
        var s=SimulationTests.City();var treasury=s.Treasury;
        using var doc=JsonDocument.Parse("""
        {"treasury":-100,"zumre":{"ulema":5},"set_flag":"tested","modifier":{"id":"slow","target":"trade","multiplier":0.5,"weeks":4},"route_capacity":{"route":"venice","multiplier":0.2},"ban_good":"tobacco","remove_pop_pct":0.1,"destroy_buildings_pct":0}
        """);
        EventEngine.Apply(s,doc.RootElement);
        Assert.Equal(treasury-100,s.Treasury);Assert.Contains("tested",s.Flags);
        Assert.Equal(.5,s.Multiplier("trade"));Assert.Equal(.2,s.Routes[1].CapacityMultiplier);
        Assert.Contains("tobacco",s.Policies.BannedGoods);Assert.True(s.Population<1925);
        using var flag=JsonDocument.Parse("{\"type\":\"flag_set\",\"flag\":\"tested\"}");
        Assert.True(EventEngine.Evaluate(s,s.Defs.Events["plague"],flag.RootElement));
        s.Week=4;new ModifierSystem().Step(s);Assert.Equal(1,s.Multiplier("trade"));
    }

    [Fact]
    public void CrisisStopsTicksUntilExplicitChoiceAndResume()
    {
        var s=SimulationTests.City();s.Week=1716;s.Paused=false;
        s.PendingEvent="murad_ban";
        Assert.False(new TickRunner().Advance(s));
        CommandHandler.Execute(s,new("event_option",Value:0));
        Assert.Contains("coffeehouse",s.Policies.BannedGoods);
        CommandHandler.Execute(s,new("pause",Value:0));Assert.True(new TickRunner().Advance(s));
    }

    [Fact]
    public void DefinitionLoaderRejectsDuplicateAndMissingReferences()
    {
        var source=Path.Combine(AppContext.BaseDirectory,"data");
        var temp=Path.Combine(Path.GetTempPath(),"izmir-"+Guid.NewGuid());
        foreach(var file in Directory.GetFiles(source,"*.json",SearchOption.AllDirectories))
        {var target=Path.Combine(temp,Path.GetRelativePath(source,file));Directory.CreateDirectory(Path.GetDirectoryName(target)!);File.Copy(file,target);}
        try
        {
            var path=Path.Combine(temp,"goods.json");var goods=JsonSerializer.Deserialize<List<GoodDef>>(File.ReadAllText(path),Definitions.Json)!;
            goods.Add(goods[0]);File.WriteAllText(path,JsonSerializer.Serialize(goods,Definitions.Json));
            Assert.Throws<InvalidDataException>(()=>Definitions.Load(temp));
            goods.RemoveAt(goods.Count-1);File.WriteAllText(path,JsonSerializer.Serialize(goods,Definitions.Json));
            var defs=Definitions.Load(temp);defs.Methods["water_mill"].Inputs["missing_good"]=10;
            Assert.Throws<InvalidDataException>(defs.Validate);
        }
        finally {Directory.Delete(temp,true);}
    }
}
