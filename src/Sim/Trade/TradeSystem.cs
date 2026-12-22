using Sim.Core;
using Sim.Politics;
namespace Sim.Trade;

public sealed class TradeSystem : ISimSystem
{
    public static double CustomsRate(SimState s, TradeRoute route) => s.Defs.Millets[route.Millet].CustomsRateOverride ?? s.Compact.Customs(s);
    public static double Volume(double capacity,double external,double local,double freight,double customs)
    {
        if(capacity<=0||local<=0)return 0;
        var gap=external-local;
        return capacity*Math.Sign(gap)*Math.Clamp(Math.Max(0,Math.Abs(gap)-local*(freight+customs))/local,0,1);
    }
    public static bool IsOpen(SimState s,TradeRoute r) => s.Year>=r.OpensYear && !(r.ClosedFrom is int from&&r.ClosedThrough is int through&&s.Year>=from&&s.Year<=through) && !(r.Id=="persia"&&(s.Year is >=1603 and <=1612 or >=1623 and <=1639));

    private static void DeliverExport(SimState s, string route, string good, string ownerId, double quantity, double payment, double assignedFace = 0)
    {
        var owner = s.Owners.First(o => o.Id == ownerId);
        RevenueBook.Credit(owner, payment);
        if (route == "istanbul" && good == "wheat") s.IstanbulWheatStock += quantity;
        if (route == "venice" && good is "wheat" or "barley")
        {
            s.Lagoon.Receive(quantity, payment, assignedFace);
            // INT-18: the Senate weighs grain in the week it lands (POL-45).
            if (s.Venice.ArrivalFeed) s.Venice.Expect(s.Week, quantity);
        }
        if (route == "amsterdam" && good == "cotton") s.Amsterdam.Receive(quantity, payment, assignedFace);
    }

    public void Step(SimState s)
    {
        s.Petition.Receive(s);
        s.Bills.Resume(s);
        foreach(var cargo in s.Cargoes.Where(c=>c.Export&&c.ArrivalWeek<=s.Week).ToArray())
        {
            // Goods already dispatched arrive even if the exchange cannot clear the assigned bill.
            if (cargo.Payee != "") s.Bills.Mature(s, cargo);
            DeliverExport(s, cargo.RouteId, cargo.GoodId, cargo.OwnerId, cargo.Quantity,
                cargo.Payee == "" ? cargo.Payment : 0, cargo.Payee == "" ? 0 : cargo.Payment);
            if (cargo.ClothQuantity > 0) s.Cloth.Receive(s, cargo.RouteId, cargo.ClothDeadline, cargo.ClothQuantity);
            s.Cargoes.Remove(cargo);
        }
        foreach(var r in s.Routes)
        {
            r.LastVolumes.Clear();r.SmuggledVolumes.Clear();r.ImportOffers.Clear();r.ImportCosts.Clear();
            if(!s.Features.Trade){r.SettledVolumes.Clear();continue;}
            var inflation=Math.Pow(1+s.Defs.City.AnnualInflation,1.0/52);
            foreach(var (id,basis) in r.Prices)
            {
                var previous=r.CurrentPrices.GetValueOrDefault(id,basis);
                // Provisional export-market depth: a full route's exports lower
                // next week's quote by 0.1%. Import supply uses the world quote.
                var pressure = .001 * Math.Clamp(r.SettledVolumes.GetValueOrDefault(id) / Math.Max(1, EffectiveCapacity(s, r)), 0, 1);
                r.CurrentPrices[id]=previous*(.99+s.Random.NextDouble()*.02)*inflation*(1-pressure);
            }
            r.SettledVolumes.Clear();
            foreach(var cargo in s.Cargoes.Where(c=>!c.Export&&c.RouteId==r.Id&&c.ArrivalWeek<=s.Week))
            {
                if (!cargo.Landed && (cargo.TransitRoute == "" ? IsOpen(s, r) :
                    s.Routes.Any(via => via.Id == cargo.TransitRoute && IsOpen(s, via)))) cargo.Landed = true;
                if(cargo.Landed)r.ImportOffers[cargo.GoodId]=r.ImportOffers.GetValueOrDefault(cargo.GoodId)+cargo.Quantity;
            }
            if(IsOpen(s,r))Dispatch(s,r);
            foreach(var (id,qty) in r.ImportOffers)
            {if(s.Policies.BannedGoods.Contains(id))continue;s.Market[id].Sell+=qty;r.LastVolumes[id]=-qty;}
        }
    }

    public static double EffectiveCapacity(SimState s, TradeRoute r)
    {
        var ships=r.Sea&&!r.Indirect?s.Ships.Where(sh=>sh.RouteId==r.Id).Sum(sh=>sh.Capacity):1;
        var month=s.WeekOfYear*12/52+1;
        var winter=r.Sea&&!r.Indirect&&(month<3||month>10)?.5:1;
        if (r.Id == "amsterdam" && s.Charter.Active(s.Week) == "dutch")
            ships *= 1.15 + s.Amsterdam.Trust * .002;
        var network=s.Defs.Millets[r.Millet].TradeNetworkBonus.GetValueOrDefault(r.Id);
        ships *= s.CreditHistory.ShippingFactor(s, r);
        if (s.Steward.Patron == "tuccarlar" && r.Sea) ships *= 1.08;
        ships *= s.Abroad.LineFactor(s, r.Id);
        return r.Capacity*ships*winter*Math.Max(0,1-r.CorsairRisk/s.Multiplier("corsair_defense"))*r.CapacityMultiplier*s.Multiplier("trade")*s.Multiplier($"route:{r.Id}")*(1+network);
    }

    public static double Quote(SimState s, TradeRoute r, string id) => (r.Id, id) switch
    {
        ("istanbul", "wheat") => IstanbulMarket.Price(s),
        ("venice", "wheat" or "barley") => s.Lagoon.Bid(r, id),
        ("amsterdam", "cotton") => s.Amsterdam.Bid(r),
        _ => r.CurrentPrices.GetValueOrDefault(id, r.Prices[id])
    };

    // Foreign suppliers require settlement at today's silver content. Existing
    // domestic bills and export contracts are nominal akçe, not revalued.
    public static double ImportQuote(SimState s, TradeRoute r, string good)
    {
        if (!double.IsFinite(s.CurrencyValue) || s.CurrencyValue <= 0)
            throw new InvalidOperationException("Geçersiz para değeri.");
        var world = r.CurrentPrices[good] * Math.Pow(1 + r.Markup, r.Intermediaries.Length);
        return world / s.CurrencyValue;
    }

    private static void Dispatch(SimState s,TradeRoute r)
    {
        var capacity = EffectiveCapacity(s, r);
        if (r.Id == "istanbul" && s.Petition.DispatchedWeek == s.Week)
            capacity = Math.Max(0, capacity - GrainPetition.Quantity);
        var month = s.WeekOfYear * 12 / 52 + 1;
        var winter = r.Sea && !r.Indirect && (month < 3 || month > 10) ? .5 : 1;
        var owner=s.Owners.First(o=>o.Id==r.OwnerId);
        var budget=(double)Math.Max(0,owner.Cash-s.ReservedCash.GetValueOrDefault(owner.Id));
        var candidates=new List<(string Id,double Qty,bool Smuggled,double Mandatory)>();
        foreach(var id in r.CurrentPrices.Keys.Where(r.Prices.ContainsKey))
        {
            if(!s.Market.ContainsKey(id)||s.Year<s.Defs.Goods[id].AvailableFrom||s.Policies.BannedGoods.Contains(id))continue;
            var bid = Quote(s, r, id);
            var landedPrice=bid*Math.Pow(1+r.Markup,r.Intermediaries.Length);
            var qty=Volume(capacity,landedPrice,s.Market[id].Price,r.Freight,CustomsRate(s,r));
            if (qty < 0 && s.CurrencyValue != 1)
            {
                landedPrice = ImportQuote(s, r, id);
                // A costlier import may be cancelled but cannot create an export order.
                qty = Math.Min(0, Volume(capacity, landedPrice, s.Market[id].Price, r.Freight, CustomsRate(s, r)));
            }
            double mandatory=0;
            if (id == "cloth" && s.Cloth.Reserve(s, r) is > 0 and var reserved)
            {
                mandatory = reserved;
                qty = Math.Max(qty, mandatory);
            }
            // Compulsory provisioning is independent of profitable arbitrage.
            if(r.Id=="istanbul"&&s.Defs.Rules.TryGetValue("istanbul_iase",out var quotaRule)&&quotaRule.AnnualQuota.TryGetValue(id,out var required))
            {
                var remainingWeight=Enumerable.Range(s.WeekOfYear,52-s.WeekOfYear).Sum(w=>{var m=w*12/52+1;return r.Sea&&(m<3||m>10)?.5:1;});
                var outstanding=Math.Max(0,required-s.Provisioning.GetValueOrDefault(id));
                // Orders are rationed after dispatch. A 0.1% shipping reserve
                // prevents an almost-complete floating basket from missing the
                // annual contract by a few thousandths of one grain unit.
                mandatory=outstanding<=0?0:(outstanding+required*.001)/Math.Max(.5,remainingWeight)*winter;
                var market=s.Market[id];
                var expectedFill=market.PreviousBuy<=0?1:Math.Clamp(market.PreviousSell/market.PreviousBuy,.1,1);
                mandatory/=expectedFill;
                if (id == "wheat" && s.Policies.IstanbulWheatQuotaOnly)
                {
                    mandatory = Math.Min(mandatory, outstanding);
                    qty = mandatory;
                }
                else qty=Math.Max(qty,mandatory);
            }
            var restricted=false;
            if(qty>0)
            {
                if(s.Policies.ExportBans.Contains(id)||(r.ExportGoods.Length>0&&!r.ExportGoods.Contains(id)))continue;
                if(s.Defs.Rules.TryGetValue("memnu_meta",out var rule)&&rule.Goods.Contains(id)&&rule.AppliesToMillets.Contains(r.Millet))
                {
                    // A licence (POL-15) makes a weekly quota legal; it does not open the whole hold.
                    // Where contraband would move more than the quota, the licence changes nothing.
                    var share=RuleSystem.Settings(s,"memnu_meta").SmugglingShare;
                    if(s.Diplomacy.Licensed(s,r.Id,id)&&Math.Min(qty,Politics.Diplomacy.LicenseQuota)>=qty*share)qty=Math.Min(qty,Politics.Diplomacy.LicenseQuota);
                    else{restricted=true;qty*=share;}
                }
                // INT-35: under a full embargo the line's remaining trickle is contraband; where a
                // smuggling ring serves the line it goes through the ring, never through customs.
                if(!restricted&&s.Network.Smuggling.ContainsKey(r.Id)&&s.Embargo.Get(r.Id) is {Exempt:false})restricted=true;
                qty=Math.Min(qty,Math.Min(s.Charter.Exportable(s,id),budget/(s.Defs.Goods[id].BasePrice*1.75)));
                mandatory=Math.Min(mandatory,qty);
            }
            else
            {
                if(r.ImportGoods.Length>0&&!r.ImportGoods.Contains(id))continue;
                qty=-Math.Min(-qty,budget/Math.Max(.01,landedPrice*(1+r.Freight)));
            }
            candidates.Add((id,qty,restricted,mandatory));
        }
        var mandatoryTotal=candidates.Sum(c=>c.Mandatory);
        var mandatoryScale=mandatoryTotal>capacity?capacity/mandatoryTotal:1;
        var discretionaryTotal=candidates.Sum(c=>Math.Abs(c.Qty)-c.Mandatory);
        var discretionaryScale=discretionaryTotal<=0?0:Math.Min(1,Math.Max(0,capacity-mandatoryTotal*mandatoryScale)/discretionaryTotal);
        foreach(var (id,volume,smuggled,mandatory) in candidates.OrderByDescending(c=>c.Mandatory))
        {
            var qty=volume>=0?mandatory*mandatoryScale+(volume-mandatory)*discretionaryScale:volume*discretionaryScale;
            if(qty>0)
            {
                var maxCost=s.Defs.Goods[id].BasePrice*1.75*(1+CustomsRate(s,r));
                var available=(long)Math.Floor(budget);
                qty=Math.Min(qty,available/maxCost);
                var reservation=Math.Min(available,(long)Math.Ceiling(qty*maxCost));budget-=reservation;
                s.ReservedCash[owner.Id]=s.ReservedCash.GetValueOrDefault(owner.Id)+reservation;
                r.LastVolumes[id]=qty;s.Market[id].Buy+=qty;
                if(smuggled)r.SmuggledVolumes[id]=qty;
            }
            else if(qty<0)
            {
                var price=ImportQuote(s, r, id)*(1+r.Freight);
                var quantity=Math.Min(-qty,budget/price);var cost=(long)Math.Ceiling(quantity*price);
                if(cost>owner.Cash||cost>budget)continue;
                RevenueBook.Credit(owner, -quantity * price);
                budget -= cost;
                s.Cargoes.Add(new(){RouteId=r.Id,GoodId=id,OwnerId=r.OwnerId,Quantity=quantity,ArrivalWeek=s.Week+r.DelayWeeks,Landed=r.DelayWeeks==0});
                if(r.DelayWeeks==0)r.ImportOffers[id]=r.ImportOffers.GetValueOrDefault(id)+quantity;
            }
        }
    }

    // ECO-34: hamaliye. Merchants pay the port's porters per legal unit loaded or unloaded;
    // the fee goes to the treasury that pays the port's wages. Smuggled goods skip the quay.
    // Game assumption: the rate (s.Policies.Porterage, akçe per unit).
    public static void Porterage(SimState s, Owner owner, double units)
    {
        if (units <= 0 || s.Policies.Porterage <= 0 || !s.Buildings.Any(b => b.DefId == "port" && b.Level > 0)) return;
        var fee = units * s.Policies.Porterage;
        RevenueBook.Credit(owner, -fee);
        s.TaxIncome["hamaliye"] = s.TaxIncome.GetValueOrDefault("hamaliye") + fee;
    }

    public static void Settle(SimState s)
    {
        if(!s.Features.Trade)return;
        foreach(var r in s.Routes)
        {
            var owner=s.Owners.First(o=>o.Id==r.OwnerId);
            foreach(var (id,offered) in r.ImportOffers)
            {
                if(s.Policies.BannedGoods.Contains(id))continue;
                var m=s.Market[id];var sold=offered*m.SoldFraction;
                var revenue=offered*m.RevenuePerOfferedUnit;
                var legal=m.Sell<=0?0:offered/m.Sell*m.LegalSold;
                var tax=legal*m.Price*CustomsRate(s,r);
                RevenueBook.Credit(owner, revenue - tax);
                s.TaxIncome["customs"]=s.TaxIncome.GetValueOrDefault("customs")+tax;
                Porterage(s, owner, legal);
                r.SettledVolumes[id]=-sold;s.TotalTradeVolume+=sold;
                var remaining=sold;
                foreach(var cargo in s.Cargoes.Where(c=>!c.Export&&c.RouteId==r.Id&&c.GoodId==id&&c.Landed))
                {var consumed=Math.Min(cargo.Quantity,remaining);cargo.Quantity-=consumed;remaining-=consumed;}
                if(id=="gold"&&sold>0)s.Modifiers.Add(new(){Id=$"gold_{s.Week}",Target="currency",Multiplier=1+Math.Min(.005,sold*.0001),ExpiresWeek=s.Week+52});
            }
            foreach(var (id,requested) in r.LastVolumes.Where(v=>v.Value>0))
            {
                var m=s.Market[id];var legal=requested*m.Fulfillment;
                var black=m.Buy<=0?0:requested/m.Buy*m.BlackMarket;
                var qty=legal+black;
                var cost=legal*m.Price+black*m.FreePrice;
                var smuggled=r.SmuggledVolumes.ContainsKey(id);
                var tax=smuggled?0:legal*m.Price*CustomsRate(s,r);
                var external=Quote(s,r,id)/Math.Pow(1+r.Markup,r.Intermediaries.Length);
                if(r.Id=="istanbul"&&!smuggled&&s.Defs.Rules.TryGetValue("istanbul_iase",out var quota)&&quota.FixedPrices.TryGetValue(id,out var fixedPrice))
                {
                    var sent = s.Provisioning.GetValueOrDefault(id);
                    var contract = Math.Clamp(quota.AnnualQuota.GetValueOrDefault(id) - sent, 0, qty);
                    external = id == "wheat" && qty > 0
                        ? (contract * fixedPrice + (qty - contract) * IstanbulMarket.Price(s)) / qty
                        : fixedPrice;
                    s.Provisioning[id] = sent + qty;
                }
                RevenueBook.Credit(owner, -cost - tax);
                s.TaxIncome["customs"]=s.TaxIncome.GetValueOrDefault("customs")+tax;
                if(!smuggled)Porterage(s, owner, legal);
                if (smuggled && s.Network.Smuggling.TryGetValue(r.Id,out var ring))
                {
                    qty = ring.Clear(s, owner, qty, cost);
                    if (qty == 0) { r.SettledVolumes[id] = 0; continue; }
                }
                var payment=qty*external*(1-r.Freight);
                var promised = id == "cloth" && !smuggled && s.Cloth.Route == r.Id &&
                    s.Week + r.DelayWeeks < s.Cloth.Deadline ? Math.Min(legal, s.Cloth.Remaining(s)) : 0;
                if (r.DelayWeeks > 0)
                    s.Cargoes.Add(new() { RouteId = r.Id, GoodId = id, OwnerId = r.OwnerId, Quantity = qty,
                        ArrivalWeek = s.Week + r.DelayWeeks, Export = true, Payment = payment,
                        Documented = !smuggled && black == 0 && legal > 0,
                        ClothDeadline = promised > 0 ? s.Cloth.Deadline : 0, ClothQuantity = promised });
                else
                {
                    DeliverExport(s, r.Id, id, owner.Id, qty, payment);
                    if (promised > 0) s.Cloth.Receive(s, r.Id, s.Cloth.Deadline, promised);
                }
                if(smuggled)s.AddTreasury(payment*RuleSystem.Settings(s,"memnu_meta").BribeIncomePct);
                r.SettledVolumes[id]=qty;s.TotalTradeVolume+=qty;
            }
        }
        s.Cargoes.RemoveAll(c=>c.Quantity<=1e-9);
        s.Bills.EndWeek(s);
        s.Amsterdam.EndWeek(s);
        s.Lagoon.EndWeek(s);
        s.Cloth.Review(s);
        // Model only the share of Istanbul's weekly demand assigned to Izmir.
        if (s.Defs.Rules.ContainsKey("istanbul_iase"))
        {
            var demand = IstanbulMarket.Demand(s);
            var consumed = Math.Min(s.IstanbulWheatStock, demand);
            s.IstanbulWheatStock -= consumed;
            s.IstanbulWheatShortfall = demand - consumed;
            s.Petition.EndWeek(s);
        }
    }
}
