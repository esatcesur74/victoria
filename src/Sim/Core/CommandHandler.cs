using Sim.Politics;
using Sim.Economy;
using Sim.Events;
namespace Sim.Core;

public static class CommandHandler
{
    public static void Execute(SimState s, PlayerCommand c)
    {
        if (!double.IsFinite(c.Value)) throw new ArgumentOutOfRangeException(nameof(c));
        s.CashBook.Measure(s, "command:" + c.Type, () => s.Names.By($"{c.Type}:{c.Target}", () => Run(s, c)));
        s.Works.Note(c);
        s.Echo.Hear(s, c);
        Integration.Statecraft.Refresh(s);
    }

    private static void Run(SimState s, PlayerCommand c)
    {
        switch (c.Type)
        {
            case "schedule_remittance": s.Remittance.Sign(s, c.Value); break;
            case "pay_deferred": Politics.FiscalObligations.PayDeferred(s, c.Value); break;
            case "remittance_relief":
                if (s.Week >= s.DisasterReliefUntil || s.RemittanceRelief > 0 || s.PostponeRemittance || c.Choice is not ("reduce" or "postpone"))
                    throw new InvalidOperationException("No disaster relief negotiation available.");
                s.DisasterReliefUntil = 0;
                s.Reputation = Math.Max(0, s.Reputation - 6);
                if (c.Choice == "reduce") s.RemittanceRelief = .5;
                else s.PostponeRemittance = true;
                break;
            case "fine": Integration.Statecraft.Fine(s, c.Choice); break;
            case "inspection_restitution":
                var restitution = Math.Min(s.InspectionRestitution, Math.Max(0, s.Treasury));
                s.AddTreasury(-restitution); s.InspectionRestitution -= restitution;
                break;
            case "event_mode":
                if (s.Week != 0 || s.PendingEvent is not null || s.EventSchedules.Count != 0 ||
                    c.Choice is not ("historical" or "alternative") || c.Value < 0 || c.Value > 100 || c.Value != Math.Truncate(c.Value))
                    throw new InvalidOperationException("Event mode and shift (0–100 years) must be selected before play.");
                s.EventMode = c.Choice; s.HistoricalShiftYears = (int)c.Value;
                EventEngine.PrepareSchedules(s);
                Politics.GovernanceSystem.Checkpoint(s);
                break;
            case "enforcement":
                if(!s.Defs.Rules.TryGetValue(c.Target,out var rule)||!rule.Enforcement.ContainsKey(c.Choice))throw new InvalidOperationException("Geçersiz uygulama sıkılığı.");
                s.Enforcement[c.Target]=c.Choice;break;
            case "goal":
                if(!s.Defs.Goals.ContainsKey(c.Target)||s.CompletedGoals.Contains(c.Target))throw new InvalidOperationException("Geçersiz hedef.");
                if(c.Value==0)s.ActiveGoals.Remove(c.Target);
                else {if(s.ActiveGoals.Count>=3&&!s.ActiveGoals.Contains(c.Target))throw new InvalidOperationException("Aynı anda en fazla üç hedef seçilebilir.");s.ActiveGoals.Add(c.Target);}break;
            case "mode":
                if(s.Week!=0||c.Choice is not ("normal" or "iron"))throw new InvalidOperationException("Mod yalnız başlangıçta seçilebilir.");
                s.Mode=c.Choice;Politics.GovernanceSystem.Checkpoint(s);break;
            case "restore_review": Politics.GovernanceSystem.RestoreReview(s);break;
            case "free_play":
                if(!s.PeriodFinished||s.Dismissed)throw new InvalidOperationException("Serbest devam yalnız dönem sonunda açılır.");
                s.FreePlay=true;s.GameOver=false;s.Paused=true;break;
            case "pause": s.Paused = c.Value != 0; break;
            case "price_cap":
                if (c.Target is not ("bread" or "flour" or "meat" or "olive_oil" or "soap" or "coffee")) throw new InvalidOperationException("Bu mala narh uygulanamaz.");
                Good(s, c.Target);
                if (c.Target == "bread" && s.Works.BreadCeiling) throw new InvalidOperationException("The bread ceiling was promised to the vakıf for good.");
                if (c.Value <= 0) s.Policies.PriceCaps.Remove(c.Target); else s.Policies.PriceCaps[c.Target] = c.Value;
                break;
            case "invite_city": s.Network.Invite(s, c.Target, c.Choice); break;
            case "city_buffer": s.Network.SetBuffer(s, c); break;
            case "automation_limit":
                if (s.GameOver || !s.Features.Trade || c.Value < 0 || c.Value >= long.MaxValue ||
                    Math.Truncate(c.Value) != c.Value)
                    throw new InvalidOperationException("Haftalık sınır negatif olmayan tam akçe olmalı.");
                s.Network.WeeklyLimit = (long)c.Value;
                break;
            case "regional_management":
                if (s.GameOver || s.Week != 0 || !s.Features.Trade || !s.Cities.ContainsKey(c.Target) ||
                    c.Value is not (0 or 1))
                    throw new InvalidOperationException("Yerel yönetim başlangıçta seçilir.");
                if (c.Value == 1) s.Network.Rivals.Add(c.Target);
                else s.Network.Rivals.Remove(c.Target);
                break;
            case "city_technique":
                if (s.GameOver || s.Week != 0 || !s.Features.Trade || !s.Features.Investment ||
                    !s.Cities.TryGetValue(c.Target, out var recipient) || recipient.Innovation != null ||
                    !s.Routes.Any(r => r.Id == c.Choice))
                    throw new InvalidOperationException("Teknik için geçerli bir başlangıç hattı seç.");
                recipient.Innovation = new Technique { Route = c.Choice, Invented = s.Week };
                break;
            case "city_training":
                if (!s.Cities.TryGetValue(c.Target, out var trainee))
                    throw new InvalidOperationException("Şehir bulunamadı.");
                trainee.TrainEarly(s);
                break;
            case "city_order": s.Network.SetOrder(s, c); break;
            case "fair_accept": s.Fairs.Accept(s, c); break;
            case "reroute_import": Trade.ImportDiversion.Accept(s, c); break;
            case "city_trade": s.Network.Dispatch(s, c); break;
            case "city_concede": s.Council.Concede(s, c.Target); break;
            case "city_counter": s.Council.Counter(s, c.Target); break;
            case "city_road": s.Council.ImproveRoad(s, c.Target); break;
            case "city_advance": s.Council.Advance(s, c); break;
            case "city_grant": s.Council.CoFund(s, c.Target); break;
            case "city_repay": s.Council.Repay(s, c.Target); break;
            case "compact_build": s.Compact.Build(s, c.Target, c.Choice); break;
            case "compact_pledge": s.Compact.Pledge(s, c.Target); break;
            case "compact": s.Compact.Propose(s, c.Target); break;
            case "central_share": s.Council.SetShare(s, c); break;
            case "city_expand":
                if (!s.Cities.TryGetValue(c.Target, out var town)) throw new InvalidOperationException("Şehir bulunamadı.");
                town.Expand(s);
                break;
            case "city_patron":
                if (!s.Cities.TryGetValue(c.Target, out var patronCity) || patronCity.Estates is null)
                    throw new InvalidOperationException("Bu şehirde yerel zümre yok.");
                patronCity.Estates.Patronize(s, patronCity, c.Choice);
                break;
            case "construction_start": s.Works.Begin(s); break;
            case "build": s.Works.Build(s, c.Target, c.Choice); break;
            case "build_cancel": s.Works.Cancel(s, c.Target); break;
            case "crews": s.Works.ChangeCrews(s, (int)c.Value); break;
            case "city_path": s.Works.ChoosePath(s, c.Choice); break;
            case "year_plan": s.Works.ChooseYear(s, c.Choice); break;
            case "works_claim": s.Works.AnswerClaim(s, c.Target, c.Choice); break;
            case "way": s.Works.ChangeWay(s, c.Target, c.Choice); break;
            case "law": s.Works.Rule(s, c.Choice); break;
            case "coffers": s.Coffers.Act(s, c.Target, c.Choice); break;
            case "ground": s.Ground.Answer(s, c.Choice); break;
            case "case": s.Cases.Answer(s, c.Target); break;
            case "pain": s.Pains.Act(s, c.Target, c.Choice); break;
            case "standing": s.Standing.Act(s, c.Target, c.Choice); break;
            case "shops": s.Shops.Act(s, c.Target, c.Choice); break;
            case "outskirts": s.Outskirts.Act(s, c.Target, c.Choice); break;
            case "aftermath": s.Aftermath.Answer(s, c.Choice); break;
            case "straits": s.Straits.Answer(s, c.Choice); break;
            case "lender": s.Loans.Act(s, c.Target, c.Choice); break;
            case "age": s.Ages.Answer(s, c.Choice); break;
            case "term": s.Terms.Answer(s, c.Choice); break;
            case "mastery": s.Masters.Act(s, c.Target, c.Choice); break;
            case "ministry": s.Ministries.Act(s, c.Target, c.Choice); break;
            case "dues": s.Dues.Answer(s, c.Choice); break;
            case "danger": s.Dangers.Decide(s, c.Choice); break;
            case "ready": s.Dangers.Prepare(s, c.Target, c.Choice); break;
            case "great": s.Works.Raise(s, c.Target, c.Choice); break;
            case "study": s.Works.Learn(s, c.Target, (int)c.Value); break;
            case "divan": s.Divan.Close(s); break;
            case "houses_start": s.Houses.Open(s); break;
            case "houses": s.Houses.Act(s, c.Target, c.Choice); break;
            case "trade_close": s.Works.CloseTrade(s, c.Target); break;
            case "rival": s.Abroad.Vie(s, c.Target, c.Choice); break;
            case "abroad": s.Abroad.Act(s, c.Target, c.Choice, (int)c.Value); break;
            case "venture":
                s.Ventures.Start(s, c.Target, (long)c.Value, c.Choice);
                break;
            case "city_governance":
                if (!s.Cities.TryGetValue(c.Target, out var governed)) throw new InvalidOperationException("Şehir bulunamadı.");
                GovernanceForm.Change(s, governed, c.Choice);
                break;
            case "diplomacy":
                if (c.Choice == "compensate") { s.Diplomacy.Compensate(s, c.Target); break; }
                if (c.Choice == "repair") { DiplomaticRepair.Accept(s, c.Target); break; }
                if (c.Choice == "renegotiate") { s.Diplomacy.Renegotiate(s, c.Target); break; }
                if (c.Choice.StartsWith("offer:")) { s.Diplomacy.Pitch(s, c.Target, c.Choice["offer:".Length..]); break; }
                if (c.Choice is not ("accept" or "reject")) throw new InvalidOperationException("Geçersiz yanıt.");
                s.Diplomacy.Respond(s, c.Target, c.Choice == "accept");
                break;
            case "city_institution":
                if (!s.Cities.TryGetValue(c.Target, out var host)) throw new InvalidOperationException("Şehir bulunamadı.");
                Institution.Get(c.Choice).Adopt(s, host);
                break;
            case "pledge": s.Pledge.Give(s, c.Choice); break;
            case "sakiz_pact": s.Sakiz.Pact(s, c.Choice); break;
            case "war_event": s.War.Choose(s, c.Choice); break;
            case "governor": s.Governor.Edit(s, c.Target, c.Choice); break;
            case "meddle": if (c.Target == "out") s.Meddling.Meddle(s); else s.Meddling.Answer(s, c.Choice); break;
            case "declare": s.Interests.Answer(s, c.Choice); break;
            case "recuse": s.Interests.Recuse(s, c.Choice); break;
            case "office": s.Offices.Act(s, c.Target, c.Choice); break;
            case "rumour": s.Rumours.Deny(s, c.Choice); break;
            case "war_finance": s.WarFinance.Answer(s, c.Choice); break;
            case "embargo": s.Embargo.Act(s, c.Target, c.Choice); break;
            case "autonomy": s.Autonomy.Answer(s, c.Choice); break;
            case "accession": s.Accession.Renew(s, c.Choice); break;
            case "community": s.Cases.Follow(s, "community", c.Choice, () => s.Communities.Answer(s, c.Choice)); break;
            case "dynasty": s.Dynasty.Act(s, c.Target, c.Choice); break;
            case "society": s.Society.Answer(s, c.Choice); break;
            case "court": s.Cases.Follow(s, "lawsuit", c.Choice, () => s.Law.Answer(s, c.Choice)); break;
            case "endow": s.Schools.Act(s, c.Choice); break;
            case "league": s.League.Act(s, c.Choice); break;
            case "quarter": s.Quarters.Act(s, c.Choice); break;
            case "intel": s.Intel.Act(s, c.Choice); break;
            case "asylum": s.Asylum.Answer(s, c.Choice); break;
            case "vacuum": s.Vacuum.Act(s, c.Choice); break;
            case "rights": s.Charters.Act(s, c.Choice); break;
            case "plot": s.Plots.Answer(s, c.Choice); break;
            case "bribe": s.Cases.Follow(s, "bribe", c.Choice, () => s.Bribes.Answer(s, c.Choice)); break;
            case "family": s.Household.Act(s, c.Target, c.Choice, (long)c.Value); break;
            case "court_lobby": s.Courts.Lobby(s, c.Target, c.Choice); break;
            case "surat_concession": s.Courts.Answer(s, c.Choice); break;
            case "privilege_crisis": s.Crisis.Choose(s, c.Choice); break;
            case "agent":
                if (c.Choice == "dismiss") s.Agents.Dismiss(s, c.Target); else s.Agents.Hire(s, c.Target);
                break;
            case "focus":
                if (c.Choice == "cancel") s.Focus.Cancel(s); else s.Focus.Start(s, c.Target);
                break;
            case "event_chain": s.Chains.Answer(s, c.Target, c.Choice); break;
            case "estate_alliance": EstateAlliance.Broker(s, c.Target, c.Choice); break;
            case "favor_review": s.Favors.Answer(s, c.Target, c.Choice); break;
            case "petition": s.Petitions.Answer(s, c.Target, c.Choice); break;
            case "petition_centre": s.Petitions.Settle(s, c.Target); break;
            case "guild_mediation": Politics.GuildMediation.Settle(s, c.Target, c.Choice); break;
            case "institution_objection": Politics.InstitutionObjection.Resolve(s, c.Target, c.Choice); break;
            case "city_crisis":
                if (!s.Cities.TryGetValue(c.Target, out var crisisCity)) throw new InvalidOperationException("Şehir bulunamadı.");
                LocalCrisis.Resolve(s, crisisCity, c.Choice);
                break;
            case "city_tax":
                if (!s.Cities.TryGetValue(c.Target, out var city)) throw new InvalidOperationException("Şehir bulunamadı.");
                city.SetPolicy(s, c.Choice);
                break;
            case "relocate": Population.Districts.Relocate(s, c); break;
            case "district_relief": s.Relief.Open(s, c.Target, c.Choice); break;
            case "bread_priority":
                if (s.CityId != "izmir_1600" || c.Target is not ("port" or "inland" or "equal"))
                    throw new InvalidOperationException("Geçersiz ekmek dağıtım tercihi.");
                s.Policies.BreadPriority = c.Target;
                break;
            case "grain_petition": s.Petition.Respond(s, c.Target); break;
            case "ship_relief": s.Petition.Ship(s); break;
            case "port_charter": s.Charter.Enact(s, c.Target); break;
            case "textile_training": Textiles.Train(s, c.Target); break;
            case "cloth_order": s.Cloth.Sign(s, c.Target); break;
            case "leave_partnership": Textiles.Withdraw(s, c.Target); break;
            case "textile_partnership":
                var offer = Textiles.Offer(s, c.Target);
                if (offer.Refusal != null) throw new InvalidOperationException(offer.Refusal);
                var partner = s.Owners.Single(o => o.Id == "merchant");
                Construct(s, c.Target, partner.Id, offer.Slot, 0);
                partner.Cash -= Textiles.PartnerCapital;
                s.Treasury -= offer.TreasuryCost;
                s.Buildings[^1].Cash = 2 * Textiles.PartnerCapital;
                s.Buildings[^1].JointTextile = true;
                break;
            case "cotton_grant":
                var project = Trade.AmsterdamMarket.FarmProject(s);
                if (project.Slot == null || project.Cost > s.Treasury)
                    throw new InvalidOperationException("Pamuk yatırımı için boş arazi veya ödenek yok.");
                Construct(s, "cotton_farm", "merchant", project.Slot, 0);
                s.Buildings[^1].Cash = Trade.AmsterdamMarket.FarmCapital;
                s.Treasury -= project.Cost;
                break;
            case "istanbul_quota_only":
                if (c.Value is not (0 or 1)) throw new InvalidOperationException("Geçersiz iaşe tercihi.");
                s.Policies.IstanbulWheatQuotaOnly = c.Value == 1;
                break;
            case "export_ban":
                Good(s, c.Target);
                if (c.Value == 0) s.Policies.ExportBans.Remove(c.Target); else s.Policies.ExportBans.Add(c.Target);
                break;
            case "customs": s.Policies.CustomsRate = Rate(c.Value, .3); break;
            case "tithe": s.Policies.TitheRate = Rate(c.Value, .5); break;
            case "guild_rate": s.Policies.GuildRate = Rate(c.Value, .2); break;
            case "warehouse_sell": case "warehouse_buy":
                Good(s, c.Choice);
                if (!s.Defs.Goods[c.Choice].Storable || c.Value < 0) throw new InvalidOperationException("Geçersiz ambar emri.");
                var warehouse = s.Warehouses.First(w => w.Id == c.Target);
                if (s.Works.Enabled && c.Type == "warehouse_sell") s.Works.ManualGoods.Add(c.Choice);
                (c.Type == "warehouse_sell" ? warehouse.SellOrders : warehouse.BuyOrders)[c.Choice] = c.Value;
                break;
            case "granary_relief": GranaryRelief.Start(s, c.Target); break;
            case "event_option": EventEngine.Resolve(s, checked((int)c.Value)); break;
            case "close_workshop": WorkshopExit.Close(s, c.Target); break;
            case "permit":
                var application = s.Applications.First(a => a.Id == c.Target);
                if (c.Choice != "reject")
                {
                    var owner = s.Owners.First(o => o.Id == application.OwnerId);
                    if (Politics.TermCredit.Investable(s, owner) < application.Cost || s.Buildings.Any(b => b.SlotId == application.SlotId)) throw new InvalidOperationException("Yatırım artık mümkün değil.");
                    owner.Cash -= application.Cost;
                    Construct(s, application.BuildingId, application.OwnerId, application.SlotId, c.Choice == "conditional" ? s.Week + 52 : 0);
                    s.Buildings[^1].PrivatePermit = true;
                }
                s.Applications.Remove(application); break;
            case "public_build":
                var building = s.Defs.Buildings[c.Target];
                if (!building.PublicWorks) throw new InvalidOperationException("Yalnız kamu yatırımı doğrudan kurulabilir.");
                var slot = s.Defs.Slots.First(sl => sl.Id == c.Choice);
                if (!building.SlotTypes.Contains(slot.Type) || s.Buildings.Any(b => b.SlotId == slot.Id)) throw new InvalidOperationException("Uygun olmayan slot.");
                var cost = InvestmentSystem.ConstructionCost(s, building);
                if (cost > s.Treasury) throw new InvalidOperationException("Hazine yetersiz.");
                s.AddTreasury(-cost); Construct(s, c.Target, "state", c.Choice, 0); break;
            case "method":
                if (s.Guild.Satisfaction < 50) throw new InvalidOperationException("Lonca memnuniyeti en az 50 olmalı.");
                var b = s.Buildings.First(b => b.Id == c.Target);
                var method = s.Defs.Methods[c.Choice];
                if (!s.Defs.Buildings[b.DefId].ProductionMethods.Contains(c.Choice)) throw new InvalidOperationException("Geçersiz üretim yöntemi.");
                if (method.Requires.TryGetValue("slot_type", out var type) && s.Defs.Slots.FirstOrDefault(sl => sl.Id == b.SlotId)?.Type != type) throw new InvalidOperationException("Yöntem slotla uyumsuz.");
                b.MethodId = c.Choice; break;
            case "term_credit": Politics.TermCredit.Sign(s, c.Target, c.Value, c.Choice); break;
            case "restore_credit": s.CreditHistory.Restore(s); break;
            case "steward_decision": s.Steward.Decide(s, c.Choice); break;
            case "appoint_steward": s.Steward.Appoint(s, c.Target, c.Choice); break;
            case "milling": s.Milling.Start(s, c.Target); break;
            case "pay_term_credit": Politics.TermCredit.Pay(s); break;
            case "borrow":
                if (c.Value <= 0 || c.Value > 1000000) throw new InvalidOperationException("Geçersiz borç miktarı.");
                var lender=s.Owners.First(o=>o.Type=="vakif");
                if(lender.Cash<c.Value)throw new InvalidOperationException("Para vakfının kredi havuzu yetersiz.");
                var lending=s.Defs.Rules["para_vakfi_faiz"];
                s.WeeklyInterest=(s.Enforcement["para_vakfi_faiz"]=="strict"?lending.MinimumInterest:lending.MaximumInterest)/52;
                lender.Cash-=(long)c.Value;s.Debt=checked(s.Debt+(long)c.Value);s.AddTreasury((long)c.Value);break;
            case "repay":
                var repayment = Math.Min((long)Math.Max(0, c.Value), Math.Min(s.Debt, Math.Max(0, s.Treasury)));
                s.Debt -= repayment; s.AddTreasury(-repayment);s.Owners.First(o=>o.Type=="vakif").Cash+=repayment;break;
            case "bill_registry": s.Bills.EstablishRegistry(s); break;
            case "purchase_claim": s.Bills.Purchase(s, c); break;
            case "bill_mandate": s.Bills.Authorize(s, c.Target, c.Choice); break;
            case "discount_bills": Trade.BillBook.Discount(s, c); break;
            case "tax_farm": s.Revenue.Award(s, c); break;
            case "audit_farm": Politics.RevenueBook.Audit(s, c.Target); break;
            case "buyback_farm": s.Revenue.BuyBack(s, c); break;
            case "procurement_subsidy": s.Policies.SubsidizeProcurement = c.Value != 0; break;
            default: throw new InvalidOperationException($"Bilinmeyen komut: {c.Type}");
        }
        s.Care.Heard(s, c);
        s.CommandLog.Add(new(s.Week, c));
    }

    private static void Good(SimState s, string id)
    { if (!s.Defs.Goods.ContainsKey(id)) throw new InvalidOperationException($"Bilinmeyen mal: {id}"); }
    private static double Rate(double value, double maximum) => value >= 0 && value <= maximum ? value : throw new ArgumentOutOfRangeException(nameof(value));
    private static void Construct(SimState s, string id, string owner, string slot, int exemption)
    {
        var d = s.Defs.Buildings[id];
        var suffix = s.Buildings.Count;
        var newId = $"{id}_{s.Week}_{suffix}";
        while (s.Buildings.Any(b => b.Id == newId) || s.Flags.Contains("retired:" + newId))
            newId = $"{id}_{s.Week}_{++suffix}";
        s.Buildings.Add(new() { Id = newId, DefId = id, OwnerId = owner, SlotId = slot, MethodId = d.ProductionMethods.FirstOrDefault() ?? "", ConstructionWeeks = d.BuildWeeks, TaxExemptUntil = exemption, Cash = 0 });
        if (d.StorageCapacity > 0) s.Warehouses.Add(new() { Id = newId, BuildingId = newId, OwnerId = owner, Capacity = d.StorageCapacity });
    }

    public static DecisionPreview Preview(SimState state, PlayerCommand command)
    {
        var copy = state.Copy();
        Execute(copy, command);
        if (copy.PendingEvent is null) { copy.Paused = false; new TickRunner().Advance(copy); }
        return new(copy.Treasury - state.Treasury, copy.Market.ToDictionary(m => m.Key, m => m.Value.Price - state.Market[m.Key].Price), copy.Estates.ToDictionary(e => e.Key, e => e.Value.Satisfaction - state.Estates[e.Key].Satisfaction));
    }
}

public sealed record DecisionPreview(long TreasuryDelta, Dictionary<string, double> PriceDeltas, Dictionary<string, double> EstateDeltas);
