using Sim.Core;
namespace Sim.Politics;

public sealed class EstateSystem : ISimSystem
{
    public void Step(SimState s)
    {
        if (!s.Features.Politics) return;
        foreach (var (id, estate) in s.Estates)
        {
            var d = s.Defs.Estates[id];
            estate.Power = EstateBalance.Power(s, id);
            estate.Power += s.Relief.Influence(s.Week, id);
            foreach (var share in s.Compact.Shares) estate.Power += share.Influence(s.Week, id);
            estate.Power += s.Works.Influence(id) + s.Houses.Influence(id) + s.Loans.Influence(s, id) + s.Ministries.Influence(s, id);
            if (s.Credit is { } lender) estate.Power += lender.Influence(id);
            var target = Target(s, id);
            estate.Satisfaction = Math.Clamp(estate.Satisfaction + Math.Clamp(target - estate.Satisfaction, -2, 2), 0, 100);
            foreach (var bonus in d.BonusIfSatisfied)
            {
                var key = $"estate_{id}_{bonus.Key}";
                s.Modifiers.RemoveAll(m => m.Id == key);
                if (estate.Satisfaction >= 60 && estate.Power >= 1000)
                    s.Modifiers.Add(new() { Id = key, Target = bonus.Key, Multiplier = 1 + bonus.Value, ExpiresWeek = s.Week + 2 });
            }
        }
    }

    // The contentment the estate is heading for as things stand.
    public static double Target(SimState s, string id)
    {
        var (estate, d) = (s.Estates[id], s.Defs.Estates[id]);
        var target = 60 + EstateBalance.Mood(s, id) + estate.EventOpinion + s.Charter.Opinion(s.Week, id);
        target += s.Steward.Opinion(id) + s.Steward.Trust(s.Week, id) + s.Fiscal.Opinion(s.Week, id) + s.Labour.Opinion(s.Week, id) + s.War.Opinion(s.Week, id) + s.Governor.Opinion(s, id) + s.Household.Opinion(s, id) + s.Bribes.Opinion(s.Week, id) + s.Plots.Opinion(s.Week, id) + s.Meddling.Opinion(s.Week, id) + s.Communities.Opinion(s.Week, id) + s.Accession.Opinion(s.Week, id) + s.Autonomy.Opinion(s.Week, id) + s.Embargo.Opinion(s, id) + s.WarFinance.Opinion(s.Week, id) + s.Rumours.Opinion(s.Week, id) + s.Offices.Opinion(s.Week, id) + s.Society.Opinion(s.Week, id) + s.Law.Opinion(s.Week, id) + s.Schools.Opinion(s, id) + s.Quarters.Opinion(s.Week, s, id) + s.Asylum.Opinion(s.Week, id) + s.Vacuum.Opinion(s, id) + s.Charters.Opinion(s, s.Week, id);
        target += Integration.HouseInfluence.Opinion(s, id) + s.WarDebt.Opinion(s.Week, id);
        target += s.Works.Opinion(s.Week, id) + s.Abroad.Opinion(s.Week, id) + s.Abroad.PactOpinion(s, id) + s.Abroad.HoldingOpinion(s, id) + s.Pains.Opinion(s, id) + s.Outskirts.Opinion(s, id) + s.Shops.Opinion(s, id) + s.Standing.Opinion + s.Care.Opinion + s.Houses.Opinion(s.Week, id) + s.Echo.Opinion(s.Week, id) + s.Dangers.Opinion(s, id) + s.Coffers.Opinion(s, id) + s.Loans.Opinion(s, id) + s.Ministries.Opinion(s, id) + s.Masters.Felt(s, id);
        target += s.Petitions.Opinion(s.Week, id);
        target += s.Diplomacy.Opinion(s.Week, id);
        target += s.Chains.Opinion(s.Week, id);
        target += s.Compact.Opinion(id);
        target += s.Focus.Opinion(id);
        target += s.Agents.Opinion(s.Week, id);
        target += s.Pledge.Opinion(s.Week, id);
        if (s.Credit is { } credit)
        {
            target -= credit.Pressure(s, id);
        }
        // Provisional payroll grievance, capped separately from review sanctions.
        if (s.PublicArrears >= 1) target -= Math.Min(20, 2 + s.PublicArrears / 1000);
        target += s.Defs.Rules.Keys.Sum(rule=>RuleSystem.Settings(s,rule).Zumre.GetValueOrDefault(id));
        target += d.Likes.Count(l => Condition(s, l)) * 8;
        target -= d.Dislikes.Count(l => Condition(s, l)) * 8;
        target -= RevenueBook.Pressure(s, id);
        target -= s.Bills.Pressure(id);
        return target;
    }

    private static bool Condition(SimState s, string id) => id switch
    {
        "low_bread_price" => s.Market["bread"].Price <= s.Defs.Goods["bread"].BasePrice,
        "wages_paid_on_time" => s.PublicArrears < 1 && s.Buildings.All(b => b.UnpaidWages < 1),
        "coin_debasement" => s.CurrencyValue < 1,
        "price_caps" => s.Policies.PriceCaps.Count > 0,
        "free_exports" => s.Policies.ExportBans.Count == 0,
        "export_bans" => s.Policies.ExportBans.Count > 0,
        "low_customs" => s.Compact.Customs(s) <= .05,
        "guild_protection" => s.Flags.Contains("guild_protection"),
        "guild_competition" => s.Flags.Contains("guild_competition"),
        "coffee_trade" => s.Market.TryGetValue("coffeehouse", out var m) && m.Sell > 0,
        "high_tithe" => s.Compact.Tithe(s) > .15,
        _ => s.Flags.Contains(id)
    };
}
