using Sim.Core;

namespace Sim.Politics;

// INT-10/25: every political decision that waits for the player, in one list the game screens
// can show without knowing each system. Each option carries the exact player commands it runs
// and the reason it is refused right now (null when it can be taken). Read only.
public sealed record PromptOption(string Label, PlayerCommand[] Commands, string? Blocker);

public sealed record Prompt(string Key, string Title, string Text, int Deadline, PromptOption[] Options);

public static class Prompts
{
    private static PromptOption One(string label, PlayerCommand c, string? blocker) => new(label, [c], blocker);

    public static List<Prompt> All(SimState s)
    {
        var list = new List<Prompt>();
        if (!s.Features.Politics || s.GameOver) return list;

        // The one way out that only this story has.
        PromptOption[] Own(string slot) => s.Cases.Of(s, slot) is { } story ? [One(Integration.Cases.Label(s, story), new("case", slot, Choice: "own"), s.Cases.Blocker(s, slot))] : [];

        // A governor died: choose the successor, then the office opens again.
        var g = s.Governor;
        // The son then gets the governor screen (background and traits); an appointee is set at once.
        // POL-59: with a family record each grown son is his own option.
        if (g.Enabled && g.Generation > 0 && !g.Locked && g.Succession == "pending" && s.Week < g.SetupUntil)
        {
            var sons = s.Household.Head != 0 ? s.Household.Sons(s, s.Household.Head).ToList() : [];
            PromptOption[] options = sons.Count > 0
                ? [.. sons.Select(x => One($"Oğlu {x.Name} ({x.Age(s.Year)})", new("governor", "heir", Choice: $"ogul:{x.Id}"), g.Blocker(s, "heir", $"ogul:{x.Id}"))),
                   One("İstanbul atasın", new("governor", "heir", Choice: "atama"), g.Blocker(s, "heir", "atama"))]
                : [One("Oğlu geçsin", new("governor", "heir", Choice: "ogul"), g.Blocker(s, "heir", "ogul")),
                   One("İstanbul atasın", new("governor", "heir", Choice: "atama"), g.Blocker(s, "heir", "atama"))];
            list.Add(new("governor:heir", "Valinin halefi", "Vali öldü. Oğullarından biri mi geçsin, yoksa İstanbul mu atasın?", g.SetupUntil, options));
        }

        // The construction start: a quarrel between two countries, the yearly account and the bill a funder presents later.
        var works = s.Works;
        if (s.Abroad.Pending(s) is { } dispute)
            list.Add(new($"abroad-dispute:{dispute.Id}:{dispute.Deadline}", dispute.Title, dispute.Text, dispute.Deadline,
                [.. s.Abroad.Answers(s).Select(a => One(a.Label, new("abroad", Choice: $"answer:{a.Id}"), a.Blocker))]));
        foreach (var share in s.Abroad.Holdings.Where(x => x.TakenAt > 0 && !x.Warned))
        {
            var (ruler, work) = (Trade.ForeignMarkets.Get(share.Land).Name, Trade.ForeignMarkets.PlaceName(share.Good));
            list.Add(new($"holding-threat:{share.Land}:{share.TakenAt}", $"{ruler} looks at your {work}", $"A foreign city that nobody there likes owns a part of the {work}. The court asks why. In {share.TakenAt - s.Week} weeks it takes your share and pays nothing, unless your standing there is {Trade.ForeignMarkets.TrustedAbove} by then. Today it is {Trade.ForeignMarkets.Standing(s, share.Land)}.", share.TakenAt,
            [
                One(FormattableString.Invariant($"Send presents to the court ({Trade.ForeignMarkets.Calming(share):N0} akçe, {ruler} +{Trade.ForeignMarkets.CalmingStanding})"), new("abroad", share.Land, Choice: "calm:share"), s.Abroad.Blocker(s, share.Land, "calm:share")),
                One(FormattableString.Invariant($"Sell the share while you still can (brings {Trade.ForeignMarkets.SellsFor(share):N0} akçe)"), new("abroad", share.Land, Choice: "quit:share"), null),
                One("Let them talk (you must win them back in time by yourself)", new("abroad", share.Land, Choice: "brave:share"), null),
            ]));
        }
        if (s.Abroad.TalePending(s) is { } tale)
            list.Add(new($"holding:{tale.Id}:{tale.Land}:{tale.Deadline}", s.Abroad.TaleTitle(), s.Abroad.TaleText(), tale.Deadline,
                [.. s.Abroad.TaleAnswers(s).Select(a => One(a.Label, new("abroad", tale.Land, Choice: $"tale:{tale.Id}:{a.Id}"), a.Blocker))]));
        if (s.Abroad.CallPending(s) is { } call)
        {
            var friend = Trade.ForeignMarkets.Get(call.From).Name;
            list.Add(new($"abroad-call:{call.From}:{call.Deadline}", $"{friend} calls on its friend", $"{friend} is at war with {call.Foe}. The treaty says that you must help. Silence breaks it.", call.Deadline,
            [
                One(FormattableString.Invariant($"Send coins ({Trade.ForeignMarkets.CallCoins:N0} akçe, {friend} +6, {call.Foe} −6)"), new("abroad", call.From, Choice: "call:coins"), s.Abroad.Blocker(s, call.From, "call:coins")),
                One($"Lend them ships (all trade −8% for half a year, {friend} +8, {call.Foe} −6)", new("abroad", call.From, Choice: "call:ships"), null),
                One($"Refuse (the treaty is broken. {friend} −{Trade.ForeignMarkets.BreakCost}, reputation −{Trade.ForeignMarkets.BreakReputation}, and nobody forgets it for five years)", new("abroad", call.From, Choice: "call:refuse"), null),
            ]));
        }
        if (s.Abroad.DarePending(s) is { } dare)
            list.Add(new($"rival-town:{dare.Id}:{dare.Deadline}", s.Abroad.DareTitle(), s.Abroad.DareText(), dare.Deadline,
                [.. s.Abroad.DareAnswers(s).Select(a => One(a.Label, new("rival", dare.Town, Choice: $"answer:{a.Id}"), a.Blocker))]));
        if (works.PathPending(s))
            list.Add(new("works-path", works.Say("What kind of city is Izmir?"), "The city can feed itself. Now it needs a trade to live by. This cannot be undone.", s.Week + 52,
                [.. Economy.CityWorks.CityPaths.Select(p => One(works.Say($"{p.Title} ({p.Text})"), new("city_path", Choice: p.Id), null))]));
        if (works.YearPending(s))
            list.Add(new($"works-year:{works.YearAsked}", $"The account of {s.StartYear + (works.YearAsked - 1) / 52}", works.YearReport(s), works.YearAsked + Economy.CityWorks.YearWeeks,
                [.. works.YearOffers(s).Select(p => One(works.Say($"{p.Title} ({Economy.CityWorks.YearText(s, p)})"), new("year_plan", Choice: p.Id), works.YearBlocker(s, p.Id)))]));
        if (s.Divan.Pending(s) is { } matter)
            list.Add(new($"divan:{matter.Id.Replace(':', '/')}:{s.Divan.Deadline}", matter.Title, string.Join(" ", new[] { matter.Summary }.Concat(matter.Lines.Take(2).Select(l => l.TrimEnd('.') + "."))), s.Divan.Deadline,
                [.. Integration.Divan.Answers(matter).Select(a => new PromptOption(a.Label, [a.Command, new("divan")], null)), One("Not now", new("divan"), null)]));
        if (Integration.Statecraft.FinePending(s))
            list.Add(new($"fine:{works.FineBy}", "The inspector's bill", "He found what he was looking for, and the capital wants the money back. Until it is paid, nothing you do will mend your name.", works.FineBy,
            [
                One(FormattableString.Invariant($"Pay it ({s.InspectionRestitution:N0} akçe. Your good works count again)"), new("fine", Choice: "pay"), Integration.Statecraft.FineBlocker(s)),
                One("Let it wait (free. Your reputation cannot rise until it is paid)", new("fine", Choice: "later"), null),
            ]));
        if (works.CrackPending(s) is { } cracked)
        {
            var title = works.GreatTitle(Economy.CityWorks.GreatOf(cracked.Id));
            list.Add(new($"great-crack:{cracked.Id}", "A crack in the wall", $"{title}. The master builder shows it to you by lamplight, before anybody else has seen it.", cracked.CrackUntil,
            [
                One(FormattableString.Invariant($"Cut it out and close it with iron ({works.MendCost(cracked):N0} akçe. Nothing is lost)"), new("great", cracked.Id, Choice: "mend"),
                    s.Treasury < works.MendCost(cracked) ? FormattableString.Invariant($"The treasury needs {works.MendCost(cracked):N0} akçe.") : null),
                One($"Pull the wall down and start it again ({Economy.CityWorks.RedoWeeks:0} more weeks of work and material)", new("great", cracked.Id, Choice: "redo"), null),
                One($"Plaster over it (free. It gives only {Economy.CityWorks.Hidden * 100:0}% of what it could, for good)", new("great", cracked.Id, Choice: "hide"), null),
            ]));
        }
        if (s.Coffers.Pending(s))
            list.Add(new($"coffers:{s.Coffers.Asking}:{s.Coffers.Deadline}", s.Coffers.Title(s), s.Coffers.Text(s), s.Coffers.Deadline,
                [.. s.Coffers.Answers(s).Select(a => One(a.Label, new("coffers", "answer", Choice: $"{s.Coffers.Asking}:{a.Id}"), a.Blocker))]));
        if (s.Ages.Pending(s))
            list.Add(new($"age:{s.Ages.Now}:{s.Ages.Asking}:{s.Ages.Began}", works.Say(s.Ages.Title(s)), works.Say(s.Ages.Text(s)), s.Ages.Deadline,
                [.. s.Ages.Answers(s).Select(a => One(works.Say(a.Label), new("age", s.Ages.Now, Choice: a.Id), a.Blocker))]));
        if (s.Terms.Pending(s))
            list.Add(new($"term:{s.Terms.Asking}:{s.Terms.Began}", works.Say(s.Terms.Title(s)), works.Say(s.Terms.Text(s)), s.Terms.Deadline,
                [.. s.Terms.Answers(s).Select(a => One(works.Say(a.Label), new("term", s.Terms.Asking, Choice: a.Id), a.Blocker))]));
        if (s.Masters.Pending(s))
            list.Add(new($"mastery:{s.Masters.Asking}:{s.Masters.Deadline}", works.Say(s.Masters.Title(s)), works.Say(s.Masters.Text(s)), s.Masters.Deadline,
                [.. s.Masters.Answers(s).Select(a => One(works.Say(a.Label), new("mastery", s.Masters.Asking, Choice: a.Id), a.Blocker))]));
        if (s.Loans.Pending(s) is { } loan)
            list.Add(new(Integration.EstateLoans.Key(loan), Integration.EstateLoans.Title(s, loan), s.Loans.Text(s, loan), loan.Deadline,
                [.. s.Loans.Answers(s).Select(a => One(a.Label, new("lender", loan.Part, Choice: $"due:{a.Id}"), a.Blocker))]));
        if (s.Ministries.Pending(s))
            list.Add(new($"cabinet:{s.Ministries.Regime}:{s.Ministries.Deadline}", s.Ministries.Title(s), s.Ministries.Text(s), s.Ministries.Deadline,
                [.. s.Ministries.Answers(s).Select(a => One(a.Label, new("ministry", "cabinet", Choice: a.Id), a.Blocker))]));
        if (s.Straits.Pending(s))
            list.Add(new($"straits:{s.Straits.Deadline}", Integration.Straits.Title, works.Say(Integration.Straits.Text(s)), s.Straits.Deadline,
                [.. s.Straits.Answers(s).Select(a => One(works.Say(a.Label), new("straits", Choice: a.Id), a.Blocker))]));
        if (s.Dues.Pending(s) && Integration.Dues.Of(s) is { } office)
            list.Add(new($"dues:{s.Dues.Deadline}", office.Title, office.Text, s.Dues.Deadline,
                [.. s.Dues.Answers(s).Select(a => One(a.Label, new("dues", Choice: a.Id), a.Blocker))]));
        if (s.Pains.Pending(s))
        {
            var pain = Integration.GrowingPains.Of(s.Pains.Asking);
            list.Add(new($"pain:{pain.Id}", works.Say(pain.Title), works.Say(FormattableString.Invariant($"The city has {s.Population:N0} people. {pain.Text}")), s.Pains.Deadline,
                [.. s.Pains.Offers(s).Select(a => One(works.Say(a.Label), new("pain", pain.Id, Choice: a.Id), a.Blocker))]));
        }
        if (s.Standing.Pending(s))
        {
            var letter = Integration.Standing.Of(s.Standing.Asking)!;
            list.Add(new($"standing:{letter.Kind}:{s.Standing.Deadline}", works.Say(letter.Title), works.Say(letter.Text), s.Standing.Deadline,
                [.. s.Standing.Answers(s).Select(a => One(works.Say(a.Label), new("standing", letter.Kind, Choice: $"tale:{a.Id}"), a.Blocker))]));
        }
        if (s.Shops.Pending(s))
            list.Add(new($"shops:{s.Shops.Asking}", works.Say(s.Shops.Question(s)), works.Say(s.Shops.Text(s)), s.Shops.Deadline,
                [.. s.Shops.Answers(s).Select(a => One(works.Say(a.Label), new("shops", s.Shops.Asking, Choice: a.Id), a.Blocker))]));
        if (s.Outskirts.Pending(s))
            list.Add(new($"outskirts:{s.Outskirts.Asking}", works.Say(s.Outskirts.Question(s)), works.Say(s.Outskirts.Text(s)), s.Outskirts.Deadline,
                [.. s.Outskirts.Answers(s).Select(a => One(works.Say(a.Label), new("outskirts", s.Outskirts.Asking, Choice: a.Id), a.Blocker))]));
        if (s.Aftermath.Pending(s) is { } sequel)
            list.Add(new($"aftermath:{sequel.Id}", works.Say(sequel.Title), works.Say(sequel.Text), s.Aftermath.Deadline,
                [.. s.Aftermath.Answers(s).Select(a => One(works.Say(a.Label), new("aftermath", sequel.Id, Choice: a.Id), a.Blocker))]));
        if (s.Ground.Pending(s))
            list.Add(new($"ground:{s.Ground.Deadline}", Integration.Ground.Of(s)!.Title, Integration.Ground.Text(s), s.Ground.Deadline,
                [.. s.Ground.Answers(s).Select(a => One(works.Say(a.Label), new("ground", Choice: a.Id), a.Blocker))]));
        if (s.Dangers.Pending(s) is { } danger)
            list.Add(new($"danger:{danger}:{s.Dangers.Strikes}", Integration.Dangers.Of(danger).News, s.Dangers.Text(s), s.Dangers.Strikes,
                [.. s.Dangers.Answers(s).Select(a => One(a.Label, new("danger", Choice: a.Id), a.Blocker))]));
        if (s.Dangers.StonePending(s))
            list.Add(new($"danger-stone:{s.Dangers.StoneUntil}", "What rises from the ashes?", "Whole streets are gone. The people want their houses back before the rain.", s.Dangers.StoneUntil,
            [
                One(FormattableString.Invariant($"Build in stone ({s.Dangers.StoneCost(s):N0} akçe. Every later fire does 40% less, for good)"), new("danger", Choice: "stone"),
                    s.Treasury < s.Dangers.StoneCost(s) ? FormattableString.Invariant($"The treasury needs {s.Dangers.StoneCost(s):N0} akçe.") : null),
                One("Build in wood (free. The chance does not come back until the next fire)", new("danger", Choice: "wood"), null),
            ]));
        if (works.PendingDemand(s) is { } demand)
        {
            var who = Economy.CityWorks.ClassDefOf(demand.Class).Title;
            var wish = Economy.CityWorks.LawOf(demand.Law);
            list.Add(new($"works-demand:{demand.Class}:{demand.Deadline}", $"{who} gather in the streets", works.Say($"They want a new law: {wish.Title}. {wish.Text}"), demand.Deadline,
            [
                One(works.Say("Bring it before the council (if it fails they will be angrier than now)"), new("law", Choice: "grant"), works.DemandBlocker(s, "grant")),
                One(FormattableString.Invariant($"Hand out money ({works.CoinsCost(s, demand.Class):N0} akçe. Their anger falls, their wish stays)"), new("law", Choice: "coins"), works.DemandBlocker(s, "coins")),
                One(works.Say($"Send the guard (reputation −{Economy.CityWorks.GuardReputation:0}. They go home and never forget it)"), new("law", Choice: "guard"), null),
            ]));
        }
        if (works.Enabled && works.PendingClaim(s) is { } claim)
        {
            var again = works.Granted(claim.Funder) > 0;
            var (title, text, yes, no) = claim.Funder switch
            {
                "merchants" when again => ("The merchants want more", "Their food works are free of the guild levy already. They have built more since, and now they want the rest of their works freed as well.",
                    "Grant it (none of the works they own today pays this levy again. Cannot be undone)", "Refuse (they pay for no works for two years and hold a grudge for three)"),
                "vakif" when again => ("The vakıf wants cheaper bread", "The price of bread is fixed already, but it can still rise a quarter above the old price. It wants a tenth and no more.",
                    "Promise it (bakers and farmers earn less from now on. Cannot be undone)", "Refuse (it pays for no works for two years and the ulema hold a grudge for three)"),
                "city" when again => ("The guilds count the profit", "A third of what the city's works earn is theirs already. They have done the sums again and want half.",
                    "Share it (half of the profit is theirs for good. Cannot be undone)", "Refuse (the guilds hold a grudge for three years)"),
                "merchants" => ("The merchants present their bill", "They paid for the city's works. Now they want their food works freed from the guild levy.",
                    "Grant it (they never pay this levy again. Cannot be undone)", "Refuse (they pay for no works for two years and hold a grudge for three)"),
                "vakif" => ("The vakıf asks for a promise", "It fed the city from its own chest. Now it wants the price of bread fixed for good.",
                    "Promise it (the bread ceiling can never be lifted. Cannot be undone)", "Refuse (it pays for no works for two years and the ulema hold a grudge for three)"),
                _ => ("The guilds protest", "The city's own works take their trade. They want a third of the profit.",
                    "Share it (a third of the profit is theirs for good. Cannot be undone)", "Refuse (the guilds hold a grudge for three years)")
            };
            list.Add(new($"works-claim:{claim.Funder}:{claim.Opens}", works.Say(title), works.Say(text), claim.Deadline,
                [One(works.Say(yes), new("works_claim", claim.Funder, Choice: "concede"), null), One(works.Say(no), new("works_claim", claim.Funder, Choice: "refuse"), null)]));
        }

        if (s.Houses.Heirs != "")
        {
            var who = Integration.MerchantHouses.HouseName(s.Houses.Heirs);
            list.Add(new($"works-heirs:{s.Houses.HeirDeadline}", "A house changes hands", $"The head of the {who} has died and the heirs divide the fortune. What does the city ask of them?", s.Houses.HeirDeadline,
                [One(FormattableString.Invariant($"Tax the inheritance ({s.Houses.HeirDue(s):N0} akçe for the treasury. Merchants −5 for two years)"), new("houses", "heirs", Choice: "tax"), null),
                 One("Ask for nothing (merchants +3 for a year)", new("houses", "heirs", Choice: "waive"), null)]));
        }

        // POL-59: the governor's family — suitors for daughters, brides for sons, illness, upbringing, education.
        var h = s.Household;
        if (s.Interests.Pending(s))
        {
            var it = s.Interests;
            list.Add(new($"declare:{it.PendingYear}", "Mal bildirimi", $"Aile kesesi: {s.Household.Purse} akçe. Müfettiş bildirimi gelecek teftişte karşılaştırır.", it.Deadline,
                [One($"Tam bildir" + (it.Illicit(s) > 0 ? $" (itiraf: {it.Illicit(s)} akçe rüşvet geri verilir, ceza yok)" : $" (itibar +{Interests.HonestReputation})"), new("declare", Choice: "full"), it.Blocker(s, "full")),
                 One($"Eksik bildir (teftiş bulursa itibar −{Interests.ConcealReputation} ayrıca)", new("declare", Choice: "short"), it.Blocker(s, "short"))]));
        }
        if (Vacuum.Cut(s) && !s.Vacuum.Authority)
        {
            list.Add(new($"vacuum:{s.Year}", "Merkez sessiz", "Yeni hükümdarın otoritesi henüz kurulmadı. Vali geçici yetki alırsa yılın merkez payı emanette tutulur.", s.Week - s.Week % 52 + 52,
                [One($"Geçici yetkiyi al (din zümresi +{Vacuum.CourtOpinion})", new("vacuum", Choice: "assume"), s.Vacuum.Blocker(s, "assume"))]));
        }
        if (s.Vacuum.Pending(s))
        {
            var vc = s.Vacuum;
            list.Add(new($"vacuum-settle:{vc.Settled}", "Emanet hesabı", $"Merkez döndü. Emanette {vc.Escrow} akçe var.", vc.SettleBy,
                [One($"Merkeze teslim et (itibar +{Vacuum.PayReputation})", new("vacuum", Choice: "pay"), vc.Blocker(s, "pay")),
                 One($"Hazinede tut (merkeze borç yazılır, itibar −{Vacuum.KeepReputation})", new("vacuum", Choice: "keep"), vc.Blocker(s, "keep"))]));
        }
        if (s.Asylum.Asking(s))
        {
            var ay = s.Asylum; var gr = Asylum.Get(ay.Pending);
            var who = gr.Partner != "" ? $", {gr.Origin} duruşu −{Asylum.Standing}" : "";
            list.Add(new($"asylum:{gr.Id}", "Sığınma talebi", $"{gr.Name} ({gr.People} kişi) şehre sığınmak istiyor.", ay.AnswerBy,
                [One($"Kabul et (+{gr.People} kişi{who})", new("asylum", Choice: "accept"), ay.Blocker(s, "accept")),
                 One($"İade et (itibar −{Asylum.ReturnReputation}" + (gr.Partner != "" ? $", {gr.Origin} duruşu +{Asylum.Standing})" : ")"), new("asylum", Choice: "extradite"), ay.Blocker(s, "extradite")),
                 One("Geri çevir", new("asylum", Choice: "refuse"), ay.Blocker(s, "refuse"))]));
        }
        if (s.Asylum.Demand(s) is { } back)
        {
            var ay = s.Asylum; var gr = Asylum.Get(back.Group);
            list.Add(new($"asylum-return:{gr.Id}", "İade talebi", $"{gr.Origin}, sığınan {back.Added} kişiyi geri istiyor.", back.DemandBy,
                [One($"Teslim et (−{back.Added} kişi, duruş +{Asylum.Standing}, itibar −{Asylum.HandOverReputation})", new("asylum", Choice: "handover"), ay.Blocker(s, "handover")),
                 One($"Koru (duruş −{Asylum.Standing})", new("asylum", Choice: "keep"), ay.Blocker(s, "keep"))]));
        }
        if (s.Intel.Pending(s))
        {
            var ci = s.Intel; var lk = ci.Active!;
            var found = lk.Finding != "" ? $" Soruşturma {CounterIntel.Name(lk.Finding)} diyor." : lk.FindingAt > 0 ? " Soruşturma sürüyor." : "";
            list.Add(new($"intel:{lk.Id}", "Bilgi sızıntısı", "Ajanlarımızın işleri rakiplere sızıyor." + found, lk.Until,
                [One($"Soruştur ({CounterIntel.InvestigateCost} akçe, {CounterIntel.InvestigateWeeks} hafta)", new("intel", Choice: "investigate"), ci.Blocker(s, "investigate")),
                 .. CounterIntel.Suspects(s).Select(x => One($"{CounterIntel.Name(x)} suçla" + (x != CounterIntel.Local ? $" (yanlışsa duruş −{CounterIntel.WrongStanding})" : ""), new("intel", Choice: $"accuse:{x}"), ci.Blocker(s, $"accuse:{x}"))), .. Own("intel")]));
        }
        if (s.Law.Pending(s))
        {
            var lc = s.Law; var cs = lc.Open!; var bench = LawCourts.Of(s);
            string N(string e) => Bribery.Name(s, e);
            list.Add(new($"lawsuit:{cs.Id}", "Mülk davası", $"{N(cs.Plaintiff)}, {N(cs.Defendant)} elindeki {cs.Value} akçelik mülkü istiyor. Tapu {N(cs.Deed)} adına.", cs.AnswerBy,
                [One($"{bench.Court} karar versin (temyiz {bench.Appeal})", new("court", Choice: "court"), lc.Blocker(s, "court")),
                 One($"Divanda {N(cs.Plaintiff)} lehine hükmet (itibar −{LawCourts.DivanReputation}, temyiz yok)", new("court", Choice: $"divan:{cs.Plaintiff}"), lc.Blocker(s, $"divan:{cs.Plaintiff}")),
                 One($"Divanda {N(cs.Defendant)} lehine hükmet (itibar −{LawCourts.DivanReputation}, temyiz yok)", new("court", Choice: $"divan:{cs.Defendant}"), lc.Blocker(s, $"divan:{cs.Defendant}")), .. Own("lawsuit")]));
        }
        if (s.Society.Pending(s))
        {
            var so = s.Society;
            var who = Bribery.Name(s, so.Active!.Founder);
            list.Add(new($"society:{so.Active.Id}", "Gizli cemiyet", $"{who} arasında gizli bir cemiyet örgütleniyor (güç %{so.Active.Strength * 100:0}, baskı {so.Pressure(s)}).", so.Active.AnswerBy,
                [One($"Bas ({SecretSociety.CrushCost} akçe, {who} −{SecretSociety.CrushAnger}; baskı artar)", new("society", Choice: "crush"), so.Blocker(s, "crush")),
                 One($"Uzlaş ({SecretSociety.ReconcileCost} akçe, {who} +{SecretSociety.ReconcileOpinion}; cemiyet dağılır)", new("society", Choice: "reconcile"), so.Blocker(s, "reconcile")),
                 One("Göz yum", new("society", Choice: "ignore"), so.Blocker(s, "ignore"))]));
        }
        if (s.Bribes.Pending is { } bribe)
        {
            var b = s.Bribes;
            var who = Bribery.Name(s, bribe.Estate);
            list.Add(new($"bribe:{bribe.Id}", "Gizli teklif", $"{who} {bribe.Amount} akçe teklif ediyor; karşılığında {Bribery.FavourText(bribe.Favour)} istiyorlar.", bribe.Deadline,
                [One($"Kabul et (+{bribe.Amount} aile kesesi, hazine −{b.Cost(bribe)}, {who} +{Bribery.Favour}; ortaya çıkabilir)", new("bribe", Choice: "accept"), b.Blocker(s, "accept")),
                 One($"Sessizce reddet ({who} −{Bribery.Snub})", new("bribe", Choice: "refuse"), b.Blocker(s, "refuse")),
                 One($"İstanbul'a bildir (itibar +{Bribery.ReportReputation}, {who} −{Bribery.Enmity})", new("bribe", Choice: "report"), b.Blocker(s, "report")),
                 .. Interests.Tied(s, bribe.Estate) ? [One("Karardan çekil (kadı reddeder; çıkar çatışması kaydı olmaz)", new("recuse", Choice: "bribe"), s.Interests.RecuseBlocker(s, "bribe"))] : Array.Empty<PromptOption>(), .. Own("bribe")]));
        }
        if (s.Plots.Active is { Discovered: true, InvestigationEnds: 0 } plot && s.Week < plot.AnswerBy)
        {
            var pl = s.Plots;
            list.Add(new($"plot:{plot.Id}", "Komplo ihbarı", $"{Plot.Names(s, plot)} sana karşı İstanbul'a şikâyet hazırlıyor (ilerleme %{plot.Progress * 100:0}, başarı şansı %{pl.AttemptChance(s, plot) * 100:0}).", plot.AnswerBy,
                [One($"Soruştur ({Plot.InvestigationCost} akçe, {Plot.InvestigationWeeks} hafta, %{pl.InvestigationChance(s) * 100:0})", new("plot", Choice: "investigate"), pl.Blocker(s, "investigate")),
                 One($"Affet (itibar −{Plot.PardonReputation}, elebaşı +{Plot.Gratitude})", new("plot", Choice: "pardon"), pl.Blocker(s, "pardon"))]));
        }
        if (s.Meddling.Inbound is { Spotted: true } md && s.Week < md.AnswerBy)
        {
            var me = s.Meddling;
            var power = me.Of(s, md.Power);
            var who = Bribery.Name(s, md.Estate);
            list.Add(new($"meddle:{md.Id}", "Yabancı parası", $"{power.Name}, yerel bir aracıyla {who} zümresine para dağıtıyor. Zümre sana karşı cüretleniyor.", md.AnswerBy,
                [One($"Aracıyı sürgün et ({who} −{Meddling.ExpelOpinion}" + (power.Partner != "" ? $", {power.Name} duruşu −{Meddling.ExpelStanding})" : ")"), new("meddle", Choice: "expel"), me.Blocker(s, "expel")),
                 One($"Payını al (+{Meddling.Cut} aile kesesi; rüşvet kaydı olur)", new("meddle", Choice: "cut"), me.Blocker(s, "cut")),
                 One($"Merkeze bildir (itibar +{Meddling.ReportReputation})", new("meddle", Choice: "report"), me.Blocker(s, "report"))]));
        }
        if (s.Communities.Pending is { } req)
        {
            var cm = s.Communities;
            var com = cm.Get(s, req.Community);
            string Label(string answer, string title)
            {
                var (op, fee) = Communities.Outcome(s, com, req.Kind, answer);
                var parts = op.Select(x => $"{Bribery.Name(s, x.Key)} {x.Value:+0;−0}").ToList();
                if (fee > 0) parts.Add($"+{fee} akçe harç");
                return parts.Count == 0 ? title : $"{title} ({string.Join(", ", parts)})";
            }
            list.Add(new($"community:{req.Id}", "Cemaat dilekçesi", $"{com.Name} {Communities.KindText(req.Kind)} istiyor.", req.Deadline,
                [One(Label("grant", "Kabul et"), new("community", Choice: "grant"), cm.Blocker(s, "grant")),
                 One(Label("limited", "Sınırlı izin"), new("community", Choice: "limited"), cm.Blocker(s, "limited")),
                 One(Label("refuse", "Reddet"), new("community", Choice: "refuse"), cm.Blocker(s, "refuse")), .. Own("community")]));
        }
        if (s.Accession.Pending(s).ToList() is { Count: > 0 } grants)
        {
            var ac = s.Accession;
            list.Add(new($"accession:{ac.Accessions}", $"Cülus: {ac.Ruler}", $"Yeni hükümdar tahta çıktı. Yenilenmeyen imtiyazlar süre sonunda düşer.", ac.ReviewUntil,
                [.. grants.Select(g => One($"{g.Label} yenile ({g.Fee} akçe)", new("accession", Choice: g.Key), ac.Blocker(s, g.Key)))]));
        }
        if (s.Autonomy.Pending(s.Week))
        {
            var au = s.Autonomy;
            var d = au.Open!;
            var who = Bribery.Name(s, d.Estate);
            string Label(string answer, string title)
            {
                var (wage, op, rep) = au.Terms(d, answer);
                var parts = new List<string>();
                if (wage > 0) parts.Add($"2 yıl haftada {wage} akçe");
                if (op > 0) parts.Add($"{who} +{op}");
                if (answer == "refuse") parts.Add($"{who} −{Autonomy.RefuseOpinion}");
                if (rep != 0) parts.Add($"itibar {rep}");
                if (answer == "refuse" && d.Level == 3) parts.Add($"bastırma {Autonomy.Suppression} akçe");
                return $"{title} ({string.Join(", ", parts)})";
            }
            list.Add(new($"autonomy:{d.Id}:{d.Level}", $"Özerklik: {Autonomy.LevelText(d.Level)}", $"{who} {Autonomy.KindText(d.Kind)} istiyor.", d.Deadline,
                [One(Label("concede", "Taviz ver"), new("autonomy", Choice: "concede"), au.Blocker(s, "concede")),
                 One(Label("bargain", "Pazarlık et"), new("autonomy", Choice: "bargain"), au.Blocker(s, "bargain")),
                 One(Label("refuse", "Reddet"), new("autonomy", Choice: "refuse"), au.Blocker(s, "refuse")),
                 .. Interests.Tied(s, d.Estate) ? [One("Karardan çekil (kadı pazarlık eder; çıkar çatışması kaydı olmaz)", new("recuse", Choice: "autonomy"), s.Interests.RecuseBlocker(s, "autonomy"))] : Array.Empty<PromptOption>()]));
        }
        foreach (var ban in s.Embargo.Bans.Where(b => s.Embargo.Offered(s, b)))
            list.Add(new($"embargo:{ban.Route}:{ban.OfferUntil}", "Ambargo uzlaşması", $"{ban.Route} tarafı ambargonun kalkması için {Embargo.Indemnity} akçe tazminat öneriyor.", ban.OfferUntil,
                [One($"Kabul et (+{Embargo.Indemnity} akçe, duruş +{Embargo.LiftStanding}, ambargo kalkar)", new("embargo", ban.Route, Choice: "accept"), s.Embargo.Blocker(s, ban.Route, "accept")),
                 One("Reddet (ambargo sürer)", new("embargo", ban.Route, Choice: "reject"), s.Embargo.Blocker(s, ban.Route, "reject"))]));
        if (s.WarFinance.Pending(s))
        {
            var wf = s.WarFinance;
            string Label(string way, string title)
            {
                var (op, now, rep) = wf.Outcome(s, way);
                var parts = op.Select(x => $"{Bribery.Name(s, x.Key)} {x.Value:+0;−0}").ToList();
                if (now != 0) parts.Add($"hazine {now:+0;−0}");
                if (way == "loan") parts.Add($"bir yıl {WarFinance.Cost * WarFinance.LoanRate:0} akçe geri ödeme");
                if (rep != 0) parts.Add($"itibar {rep:+0;−0}");
                return $"{title} ({string.Join(", ", parts)})";
            }
            list.Add(new($"war_finance:{wf.PendingYear}", "Harp masrafı", $"Şehrin bu yılki savaş masrafı {WarFinance.Cost} akçe.", wf.Deadline,
                [One(Label("treasury", "Hazineden öde"), new("war_finance", Choice: "treasury"), wf.Blocker(s, "treasury")),
                 One(Label("imdad", "İmdad topla"), new("war_finance", Choice: "imdad"), wf.Blocker(s, "imdad")),
                 One(Label("loan", "Tüccarlardan borç al"), new("war_finance", Choice: "loan"), wf.Blocker(s, "loan")),
                 One(Label("exempt", "Muafiyet sat"), new("war_finance", Choice: "exempt"), wf.Blocker(s, "exempt"))]));
        }
        foreach (var rumour in s.Rumours.Live.Where(r => s.Week < r.Until))
        {
            var story = Rumours.Get(rumour.Id);
            if (rumour.Misfired) continue;
            // Talk of empty stores ends when the stores are filled in front of everybody.
            PromptOption[] fill = rumour.Id == "kitlik" && s.Works.Enabled && s.Dangers.Level("hunger") == 0
                ? [new("Fill the stores and show them", [new("ready", "hunger", Choice: "more"), new("rumour", Choice: rumour.Id)], s.Rumours.Blocker(s, rumour.Id) ??
                    (s.Treasury < s.Dangers.LevelCost(s, "hunger") + Rumours.DenyCost ? FormattableString.Invariant($"The treasury needs {s.Dangers.LevelCost(s, "hunger") + Rumours.DenyCost:N0} akçe.") : null))] : [];
            list.Add(new($"rumour:{rumour.Id}:{rumour.Started}", "Söylenti", $"{story.Text} ({story.Source}; {rumour.Until - s.Week} hafta içinde unutulur)", rumour.Until,
                [One($"Yalanla ({Rumours.DenyCost} akçe; yanlışsa itibar +{Rumours.DenyReputation}, doğruysa −{Rumours.BackfireReputation})", new("rumour", Choice: rumour.Id), s.Rumours.Blocker(s, rumour.Id)), .. fill, .. Own($"rumour:{rumour.Id}")]));
        }
        if (h.Active)
        {
            if (h.Proposal is { } bid && h.Get(bid.Person) is { } daughter)
                list.Add(new($"family:suitors:{daughter.Id}:{bid.Deadline}", $"{daughter.Name} için görücüler",
                    $"{daughter.Name} ({daughter.Age(s.Year)}) için {bid.Suitors.Count} aile görücü gönderdi. Kabul edilen aile bağ kurar ve hediye verir, diğerleri küser.", bid.Deadline,
                    [.. bid.Suitors.Select(x => One($"{x.Name} ({x.Age}) · {s.Defs.Estates[x.Estate].Name} · {x.Gift} akçe" +
                        (x.Traits.Count > 0 ? " · " + string.Join(", ", x.Traits.Select(id => Household.Trait(id).Title)) : ""),
                        new("family", "accept", Choice: x.Estate), h.Blocker(s, "accept", x.Estate))),
                     One("Hepsini geri çevir", new("family", "decline"), h.Blocker(s, "decline", ""))]));
            foreach (var son in h.Bachelors(s))
            {
                var families = s.Estates.OrderByDescending(e => e.Value.Satisfaction).ThenBy(e => e.Key, StringComparer.Ordinal).Take(3).Select(e => e.Key);
                list.Add(new($"family:bride:{son.Id}", $"{son.Name} için gelin", $"{son.Name} ({son.Age(s.Year)}) evlenecek yaşta. Bir aileye dünürcü gönder; kabul şansı itibara, hediyeye, yaşa ve özelliklere bağlı.",
                    s.Week + 52, [.. families.SelectMany(e => Household.Offers.Skip(1).Select(gift =>
                        One($"{s.Defs.Estates[e].Name} · {gift} akçe hediye · %{h.Acceptance(s, son, e, gift) * 100:0}", new("family", "propose", gift, $"{son.Id}:{e}"), h.Blocker(s, "propose", $"{son.Id}:{e}", gift))))]));
            }
            foreach (var ill in h.Illnesses)
            {
                var sick = h.Get(ill.Person)!;
                var child = sick.Age(s.Year) < Household.AdultAge;
                list.Add(new($"family:ill:{sick.Id}:{ill.Deadline}", $"{sick.Name} hasta", $"{sick.Name} ({sick.Age(s.Year)}) {ill.Name} hastalığına yakalandı. Daha iyi tedavi iyileşme şansını artırır.", ill.Deadline,
                    [.. Household.Treatments.Select((x, i) => One($"{x.Label} ({x.Cost} akçe) · %{(child ? x.Child : x.Adult) * 100:0}", new("family", "treat", Choice: $"{sick.Id}:{i}"), h.Blocker(s, "treat", $"{sick.Id}:{i}")))]));
            }
            foreach (var grow in h.Growing)
            {
                var kid = h.Get(grow.Person)!;
                var e = Household.Events.First(x => x.Id == grow.Event);
                list.Add(new($"family:grow:{kid.Id}:{grow.Event}:{grow.Deadline}", $"{kid.Name} büyüyor", string.Format(e.Text, kid.Name), grow.Deadline,
                    [One(e.A + (e.TraitA != "" ? $" → {Household.Trait(e.TraitA).Title}" : ""), new("family", "raise", Choice: $"{kid.Id}:A"), h.Blocker(s, "raise", $"{kid.Id}:A")),
                     One(e.B + (e.TraitB != "" ? $" → {Household.Trait(e.TraitB).Title}" : ""), new("family", "raise", Choice: $"{kid.Id}:B"), h.Blocker(s, "raise", $"{kid.Id}:B"))]));
            }
            foreach (var boy in h.Children(h.Head).Where(x => x.Sex == "m" && x.Alive && x.Education == "" && x.Age(s.Year) >= 12))
                list.Add(new($"family:education:{boy.Id}", $"{boy.Name} için eğitim", "Oğlun ileride vali olursa kökeni bu eğitimden gelir.",
                    s.Week + 52, [.. Governor.Backgrounds.Select(b => One(b.Title, new("family", "educate", Choice: $"{boy.Id}:{b.Id}"), h.Blocker(s, "educate", $"{boy.Id}:{b.Id}")))]));
        }

        if (s.War.Pending is { } w)
        {
            var e = s.War.Find(w.Event);
            list.Add(new($"war:{w.Key}", s.War.Name, e.Title, w.Deadline,
                [.. s.War.Options(s).Select(o => One(o.Title + (s.War.Cost(s, o) > 0 ? $" ({s.War.Cost(s, o)} akçe)" : ""),
                    new("war_event", Choice: o.Id), s.War.Blocker(s, o.Id)))]));
        }

        if (s.Crisis.Pending is { } c)
            list.Add(new($"crisis:{c.Treaty}", "İskele krizi", $"{c.Challenger} iskele ayrıcalığına itiraz ediyor; sahibi {c.Holder}.", c.Deadline,
                [.. PrivilegeCrisis.Options.Select(o => One(o.Title + (o.Cost > 0 ? $" ({o.Cost} akçe)" : ""),
                    new("privilege_crisis", Choice: o.Id), s.Crisis.Blocker(s, o.Id)))]));

        foreach (var chain in EventChains.Catalogue(s.CityId))
            if (s.Chains.Chains.TryGetValue(chain.Id, out var st) && st.Deadline > 0 && !st.Done && st.Stage is not ("" or "outcome"))
            {
                var stage = chain.Stages.First(x => x.Id == st.Stage);
                list.Add(new($"chain:{chain.Id}:{stage.Id}", chain.Title, stage.Text, st.Deadline,
                    [.. stage.Options.Select(o => One(o.Label, new("event_chain", chain.Id, Choice: o.Id), s.Chains.AnswerBlocker(s, chain.Id, o.Id)))]));
            }

        foreach (var def in ForeignCourts.Defs)
        {
            var court = s.Courts.Enabled ? s.Courts.Courts.FirstOrDefault(x => x.Id == def.Id) : null;
            if (court?.Pending is { Lobbied: "" } p)
            {
                var d = def.Decisions.First(x => x.Id == p.Decision);
                list.Add(new($"court:{def.Id}:{d.Id}:{p.Year}", $"{def.Name} sarayı", $"{d.Title} Lobi yapmak isteğe bağlı ({ForeignCourts.LobbyCost} akçe).", p.Deadline,
                    [.. new[] { d.A, d.B }.Select(o => One(o.Title, new("court_lobby", def.Id, Choice: o.Id), s.Courts.LobbyBlocker(s, def.Id, o.Id)))]));
            }
            if (court?.Concession is { State: "offered" } offer)
                list.Add(new($"court:{def.Id}:concession", $"{def.Name} imtiyazı",
                    $"{ForeignCourts.ConcessionWeeks} hafta gümrük imtiyazı: {ForeignCourts.ConcessionCost} akçe peşin.", offer.Deadline,
                    [One("Kabul et", new("surat_concession", Choice: "accept"), s.Courts.ConcessionBlocker(s, "accept")),
                     One("Reddet", new("surat_concession", Choice: "reject"), s.Courts.ConcessionBlocker(s, "reject"))]));
        }

        foreach (var pet in s.Petitions.Items.Where(x => x.State == "open" && !x.Promised))
        {
            var target = $"{pet.District}:{pet.Kind}";
            var what = pet.Kind == "bread" ? "ekmek yetmiyor" : "iş kaybı artıyor";
            list.Add(new($"petition:{target}:{pet.Opened}", $"{Petitions.Place(pet.District)} dilekçesi", $"Mahalle diyor ki: {what}.", pet.Deadline,
                [One("Söz ver", new("petition", target, Choice: "promise"), null), One("Reddet", new("petition", target, Choice: "dismiss"), null)]));
        }
        foreach (var kind in new[] { "bread", "jobs" })
            if (s.Petitions.Complaint(kind) is { } e)
                list.Add(new($"centre:{kind}:{e.Opened}", "İstanbul'a şikâyet", "İki mahalle şikâyetini merkeze taşıdı.", e.Deadline,
                    [One($"Uzlaş ({Petitions.SettleCost} akçe)", new("petition_centre", kind), s.Petitions.CentreBlocker(s, kind))]));

        return [.. list.Where(x => !s.Standing.Hides(x)).OrderBy(x => x.Deadline).ThenBy(x => x.Key, StringComparer.Ordinal)];
    }

    // Runs one option's commands in order; refuses without changing anything when it is blocked.
    public static void Take(SimState s, PromptOption option)
    {
        if (option.Blocker is { } reason) throw new InvalidOperationException(reason);
        foreach (var c in option.Commands) CommandHandler.Execute(s, c);
    }
}
