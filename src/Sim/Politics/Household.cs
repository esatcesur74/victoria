using Sim.Core;

namespace Sim.Politics;

// POL-59: the governor's family. People are born, marry, fall ill, grow up and die.
// - Daughters receive offers from the city's notable families; for a son the player asks a
//   family, and the answer is scored from reputation, the gift offered, the son's age and traits.
// - Spouses and children carry personal traits; children gain them through upbringing events.
// - Illness comes as a decision: the more the family spends on treatment, the likelier recovery.
// - A marriage ties the family to one estate. Ties belong to the family, not to the office: a son
//   who succeeds keeps half of them, an appointee from Istanbul starts with none, and no personal
//   duty (pledge, mediations, earned titles) passes with them.
// The family has its own purse (never the city treasury) and its own random numbers, so a city
// whose governor is never confirmed runs exactly as before. Every rate and sum is a game
// assumption; plan and history notes: docs/politics/AILE_PLANI.md.
public sealed record PersonTrait(string Id, string Title, string Summary);

public sealed record Upbringing(string Id, string Text, string A, string TraitA, long CostA, string B, string TraitB);

public sealed class Person
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Sex { get; set; } = "m";
    public int Born { get; set; }
    public int Died { get; set; }            // 0 while alive
    public int Father { get; set; }
    public int Mother { get; set; }
    public int Spouse { get; set; }
    public string House { get; set; } = "";  // estate of the family a spouse came from; "" for the governor's own blood
    public string Education { get; set; } = "";
    public List<string> Traits { get; set; } = [];
    public long Wealth { get; set; }         // POL-70: what this person inherited and holds outside the family purse
    public bool Alive => Died == 0;
    public int Age(int year) => (Died == 0 ? year : Died) - Born;
    public bool Has(string trait) => Traits.Contains(trait);
}

public sealed class FamilyTie
{
    public string Estate { get; set; } = "";
    public int Amount { get; set; }
    public int Person { get; set; }          // the family member whose marriage made the tie
}

public sealed class Suitor
{
    public string Estate { get; set; } = "";
    public string Name { get; set; } = "";
    public int Age { get; set; }
    public List<string> Traits { get; set; } = [];
    public long Gift { get; set; }           // paid to the family purse on acceptance
}

public sealed class Proposal
{
    public int Person { get; set; }
    public List<Suitor> Suitors { get; set; } = [];
    public int Deadline { get; set; }
}

public sealed class Illness
{
    public int Person { get; set; }
    public string Name { get; set; } = "";
    public int Deadline { get; set; }
}

public sealed class Growing
{
    public int Person { get; set; }
    public string Event { get; set; } = "";
    public int Deadline { get; set; }
}

public sealed class Household
{
    public const int AdultAge = 16, MarryFrom = 16, BirthFrom = 16, BirthTo = 44, MaxChildren = 8;
    public const int TieAmount = 4, DeclinePenalty = 2, DeclineWeeks = 156, AnswerWeeks = 8, RefusedWeeks = 52;
    public const long StartPurse = 2000, MerchantPurse = 3000, YearlyIncome = 1000, TraitIncome = 200, SpendthriftCost = 300;
    public static readonly long[] Offers = [0, 500, 1500];
    public static readonly (string Label, long Cost, double Child, double Adult)[] Treatments =
        [("Ev ilacı ve dua", 0, .55, .7), ("Şehrin hekimi", 300, .75, .85), ("Saray hekimi", 1000, .9, .95)];
    private static readonly string[] Diseases = ["humma", "çiçek", "dizanteri", "zatürre", "sıtma"];

    public static readonly PersonTrait[] TraitCatalogue =
    [
        new("zeki", "Zeki", "Evlilik puanı +5; vali olursa gündem %10 kısa."),
        new("saglam", "Sağlam", "Hastalık riski yarıya iner."),
        new("zayif", "Zayıf bünye", "Hastalık riski iki katı."),
        new("cazibeli", "Cazibeli", "Evlilik puanı +10."),
        new("muttaki", "Muttaki", "Yaşadıkça şehrin din zümresi +1."),
        new("tutumlu", "Tutumlu", "Aile kesesi yılda +200."),
        new("mirasyedi", "Mirasyedi", "Aile kesesi yılda −300."),
    ];
    public static PersonTrait Trait(string id) => TraitCatalogue.First(t => t.Id == id);

    public static readonly Upbringing[] Events =
    [
        new("hoca", "{0}'in hocası onun olağanüstü zeki olduğunu söylüyor.", "Özel hoca tut (300 akçe)", "zeki", 300, "Kendi hâline bırak", ""),
        new("kavga", "{0} mahalle çocuklarıyla kavgadan yaralı döndü.", "Binicilik ve kılıç öğret (200 akçe)", "saglam", 200, "Camiye ve derse gönder", "muttaki"),
        new("comertlik", "{0} harçlığını yoksullara dağıttı.", "Övgüyle karşıla", "cazibeli", 0, "Paranın değerini öğret", "tutumlu"),
        new("borc", "{0} pazarda borçlanmış.", "Borcunu öde ve unut (150 akçe)", "mirasyedi", 150, "Borcunu çalışarak ödesin", "tutumlu"),
        new("hastalikli", "{0} sık sık hastalanıyor; hekim temiz hava öneriyor.", "Yazları sayfiyeye gönder (250 akçe)", "saglam", 250, "Bir şey yapma", "zayif"),
    ];

    public List<Person> People { get; set; } = [];
    public List<FamilyTie> Ties { get; set; } = [];
    public int Head { get; set; }
    public int NextId { get; set; } = 1;
    public long Purse { get; set; }
    public Proposal? Proposal { get; set; }
    public List<Illness> Illnesses { get; set; } = [];
    public List<Growing> Growing { get; set; } = [];
    public Dictionary<string, int> Snubbed { get; set; } = [];   // estate → week the refusal is forgotten
    public Dictionary<string, int> Refused { get; set; } = [];   // estate → week it may be asked again
    public SimRandom Fate { get; set; } = new(3);
    public bool Seeded { get; set; }

    public Person? Get(int id) => People.FirstOrDefault(p => p.Id == id);
    public Person? Governor => Get(Head);
    public bool Active => Governor is { Alive: true };
    public IEnumerable<Person> Children(int parent) => People.Where(p => parent != 0 && (p.Father == parent || p.Mother == parent));
    public IEnumerable<Person> Sons(SimState s, int parent) =>
        Children(parent).Where(p => p.Sex == "m" && p.Alive && p.Age(s.Year) >= AdultAge).OrderBy(p => p.Born).ThenBy(p => p.Id);
    internal bool Blood(Person p) => p.House == "" && (p.Id == Head || p.Father == Head || p.Mother == Head
        || Get(p.Father) is { House: "" } f && (f.Father == Head || f.Mother == Head));

    private double Roll() => Fate.NextDouble();
    private T Pick<T>(IReadOnlyList<T> list) => list[(int)(Roll() * list.Count)];

    // ---- office ------------------------------------------------------------------------------
    // The governor takes office: his own son, or a new family (already grown) for anyone else.
    public void TakeOffice(SimState s, Governor g, int heir = 0)
    {
        if (!Seeded) { Fate = new(s.Random.State ^ 0xfa317e55UL); Seeded = true; }   // never draws from s.Random
        Illnesses.Clear();
        Growing.Clear();
        if (heir != 0 && Get(heir) is { Alive: true } son)
        {
            // The son brings his own share; in Venice he also manages the brothers' joint purse.
            Purse = son.Wealth + Joint;
            son.Wealth = 0;
            Joint = 0;
            Head = son.Id;
            son.Name = g.Name;
            if (son.Has("zeki") && !g.Gained.Contains("zeki")) g.Gained.Add("zeki");
            return;
        }
        if (Joint > 0 && Children(Head).Where(c => c.Alive && c.Sex == "m").OrderBy(c => c.Born).FirstOrDefault() is { } eldest) eldest.Wealth += Joint;
        Joint = 0;
        Ties.Clear();
        Proposal = null;
        Purse = g.Background == "tuccar_ailesi" ? MerchantPurse : StartPurse;
        var head = Add(g.Name, "m", s.Year - g.Age, 0, 0);
        RandomTraits(head, 1);
        Head = head.Id;
        if (g.Age >= 22) Settle(s, head);
    }

    // A governor arrives with the family he already has: a wife and the children who lived.
    private void Settle(SimState s, Person head)
    {
        var estates = s.Estates.Keys.Order(StringComparer.Ordinal).ToList();
        if (estates.Count == 0) return;
        var wife = Add(Names.Pick(s.CityId, "f", Fate), "f", head.Born + 8 + (int)(Roll() * 5), 0, 0, Pick(estates));
        RandomTraits(wife, 2);
        Wed(head, wife);
        for (var year = Math.Max(wife.Born + 18, head.Born + 22); year < s.Year; year++)
        {
            foreach (var c in Children(head.Id).Where(c => c.Alive).ToList())
                if (Roll() < (year - c.Born < 5 ? .09 : year - c.Born < AdultAge ? .02 : 0)) c.Died = year;
            if (year - wife.Born <= BirthTo && Children(wife.Id).Count() < MaxChildren && Roll() < BirthChance(year - wife.Born))
                Born(s, head, wife, year);
        }
    }

    public void Bury(SimState s)
    {
        if (Governor is not { } g) return;
        g.Died = s.Year;
        Proposal = null;
        Illnesses.Clear();
        Growing.Clear();
        Divide(s, g);
    }

    // ---- inheritance (POL-70) ----------------------------------------------------------------
    // The dead governor's purse is shared by the law of his city (user decision 2026-12-22):
    // - Ottoman cities and Isfahan: Islamic shares (feraiz) — the widow 1/8 with children (1/4
    //   without), sons two shares to a daughter's one. Without children the rest leaves the family.
    // - Venice: the brothers keep one joint purse (fraterna); the widow takes back an eighth as dowry.
    // - Amsterdam: community property — the widow keeps half, the children share the rest equally.
    // - London: the custom of the City — a third to the widow, a third to the children, the last third
    //   by the will of the dead; the game leaves that to the children too.
    // - Seville: the same halves by the law of Castile (gananciales); the fifth and the third a father could move are left out.
    // - Paris: the custom of Paris left half of the common goods to the widow and shared the rest equally among the children of
    //   commoners; the eldest son's larger part of noble land (préciput) and her dower are left out.
    // - Lisbon: community property as in Amsterdam — half stays with the widow (meação), the rest goes to the
    //   children in equal shares; the third the dead might leave by will (terça) is left to them too.
    // - Malacca: the law of Lisbon. The married settlers live by it, and so do their daughters' orchards.
    // - Surat and Agra: an officer's estate returns to the emperor (zabt); the sons recover a quarter.
    // - Beijing: the sons divide the house in equal parts (fenjia) and keep their mother; a daughter has had her share as dowry.
    // - Osaka: one heir takes the house with its name and its debts (katoku), and the others live on what he gives them.
    // The legal forms are historical; the Venetian dowry eighth and the Surat quarter are game assumptions.
    public const string Feraiz = "feraiz", Fraterna = "fraterna", Equal = "esit", Thirds = "ucte_bir", Zabt = "zabt", Brothers = "ogullar", Single = "tek_varis";
    public const double DowryShare = .125, ZabtReturn = .25;

    public static string Law(string city) => city switch
    {
        "venice_1600" => Fraterna,
        "amsterdam_1600" or "lisbon_1600" or "malacca_1600" or "seville_1600" or "manila_1600" or "mexico_1600" or "paris_1600" => Equal,
        "london_1600" => Thirds,
        "surat_1600" or "agra_1600" => Zabt,
        "beijing_1600" => Brothers,
        "osaka_1600" => Single,
        _ => Feraiz,
    };

    public long Joint { get; set; }   // Venice: the brothers' undivided purse, taken by the son who succeeds

    private void Divide(SimState s, Person dead)
    {
        var estate = Purse;
        Purse = 0;
        Joint = 0;
        var widow = Get(dead.Spouse) is { Alive: true } w ? w : null;
        var children = Children(dead.Id).Where(c => c.Alive && c.House == "").OrderBy(c => c.Born).ThenBy(c => c.Id).ToList();
        var sons = children.Where(c => c.Sex == "m").ToList();
        var shares = new Dictionary<Person, long>();
        void Give(Person p, long amount) { if (amount > 0) shares[p] = shares.GetValueOrDefault(p) + amount; }
        long left = estate;
        switch (Law(s.CityId))
        {
            case Fraterna:
                if (widow != null) { var dowry = (long)(estate * DowryShare); Give(widow, dowry); left -= dowry; }
                if (sons.Count > 0) { Joint = left; left = 0; }
                else Split(children, left, 1, 1, Give, ref left);
                break;
            case Equal:
                if (widow != null) { var half = estate / 2; Give(widow, half); left -= half; }
                Split(children, left, 1, 1, Give, ref left);
                break;
            case Thirds:
                if (widow != null) { var third = estate / 3; Give(widow, third); left -= third; }
                Split(children, left, 1, 1, Give, ref left);
                break;
            case Brothers:
                Split(sons.Count > 0 ? sons : children, left, 1, 1, Give, ref left);
                break;
            case Single:
                Split((sons.Count > 0 ? sons : children).Take(1).ToList(), left, 1, 1, Give, ref left);
                break;
            case Zabt:
                left = (long)(estate * ZabtReturn);
                Split(sons.Count > 0 ? sons : children, left, 1, 1, Give, ref left);
                left = 0;
                break;
            default:
                if (widow != null) { var part = estate / (children.Count > 0 ? 8 : 4); Give(widow, part); left -= part; }
                Split(children, left, 2, 1, Give, ref left);
                break;
        }
        foreach (var (p, amount) in shares) p.Wealth += amount;
        var lines = shares.OrderByDescending(x => x.Value).Select(x => $"{x.Key.Name} {x.Value}");
        s.Notify($"{dead.Name}'in terekesi ({estate} akçe, {LawTitle(s.CityId)}): " +
            (Joint > 0 ? $"kardeşlerin ortak kesesi {Joint}" + (shares.Count > 0 ? ", " : "") : "") +
            string.Join(", ", lines) + (shares.Count == 0 && Joint == 0 ? "aileye bir şey kalmadı" : "") + ".");
    }

    // Shares the amount among people: a son counts `son` parts, a daughter `daughter` parts.
    // The remainder from rounding goes to the eldest.
    private static void Split(List<Person> heirs, long amount, int son, int daughter, Action<Person, long> give, ref long left)
    {
        if (heirs.Count == 0 || amount <= 0) return;
        var parts = heirs.Sum(h => h.Sex == "m" ? son : daughter);
        long given = 0;
        foreach (var h in heirs)
        {
            var share = amount * (h.Sex == "m" ? son : daughter) / parts;
            give(h, share);
            given += share;
        }
        give(heirs[0], amount - given);
        left -= amount;
    }

    public static string LawTitle(string city) => Law(city) switch
    {
        Fraterna => "kardeş ortaklığı",
        Equal => "ortak mal ve eşit pay",
        Thirds => "şehir töresi",
        Zabt => "padişaha dönüş",
        Brothers => "oğullara eşit pay",
        Single => "tek vâris",
        _ => "feraiz",
    };

    public void Succeeded(SimState s, bool son)
    {
        if (!son) { Ties.Clear(); return; }
        foreach (var t in Ties) t.Amount /= 2;
        Ties.RemoveAll(t => t.Amount == 0);
    }

    public int Opinion(SimState s, string estate)
    {
        if (People.Count == 0) return 0;
        var v = Ties.Where(t => t.Estate == estate && Get(t.Person) is { Alive: true }).Sum(t => t.Amount);
        if (Snubbed.TryGetValue(estate, out var until) && s.Week < until) v -= DeclinePenalty;
        if (estate == Faithful(s)) v += People.Count(p => p.Alive && p.Has("muttaki") && (Blood(p) || p.Spouse == Head));
        return v;
    }

    // The estate that speaks for religion in the city, if it has one.
    private static string? Faithful(SimState s) =>
        CityProfiles.Clergy(s);

    // ---- people ------------------------------------------------------------------------------
    internal Person Add(string name, string sex, int born, int father, int mother, string house = "")
    {
        var p = new Person { Id = NextId++, Name = name, Sex = sex, Born = born, Father = father, Mother = mother, House = house };
        People.Add(p);
        return p;
    }

    private void RandomTraits(Person p, int max)
    {
        var count = (int)(Roll() * (max + 1));
        for (var i = 0; i < count; i++)
        {
            var t = Pick(TraitCatalogue).Id;
            if (!p.Has(t) && !(t == "saglam" && p.Has("zayif")) && !(t == "zayif" && p.Has("saglam"))) p.Traits.Add(t);
        }
    }

    internal static void Wed(Person a, Person b) { a.Spouse = b.Id; b.Spouse = a.Id; }

    private static double BirthChance(int motherAge) => motherAge <= 30 ? .35 : motherAge <= 35 ? .25 : motherAge <= 40 ? .15 : .05;

    private Person Born(SimState s, Person father, Person mother, int year)
    {
        var sex = Roll() < .5 ? "m" : "f";
        var child = Add(Names.Pick(s.CityId, sex, Fate), sex, year, father.Id, mother.Id);
        foreach (var parent in new[] { father, mother })
            foreach (var t in parent.Traits.Where(t => t is "zeki" or "saglam" or "zayif"))
                if (Roll() < .25 && !child.Has(t) && !(t == "saglam" && child.Has("zayif")) && !(t == "zayif" && child.Has("saglam"))) child.Traits.Add(t);
        return child;
    }

    // ---- weekly and yearly life --------------------------------------------------------------
    public void Weekly(SimState s)
    {
        if (!Active) return;
        foreach (var ill in Illnesses.Where(i => s.Week >= i.Deadline).ToList()) { Treat(s, ill, 0); if (!Active) return; }
        Growing.RemoveAll(g => s.Week >= g.Deadline);
        if (Proposal is { } open && s.Week >= open.Deadline) Decline(s);
        if (Proposal == null && s.Estates.Count >= 2 && Roll() < 1.0 / 52 &&
            People.Where(p => p.Alive && p.Sex == "f" && p.Spouse == 0 && Blood(p) && p.Age(s.Year) >= MarryFrom).OrderBy(p => p.Born).FirstOrDefault() is { } daughter)
            Offer(s, daughter);
    }

    public void Yearly(SimState s)
    {
        if (!Active) return;
        var head = Governor!;
        Purse += YearlyIncome + People.Where(p => p.Alive && (Blood(p) || p.Spouse == Head))
            .Sum(p => (p.Has("tutumlu") ? TraitIncome : 0) - (p.Has("mirasyedi") ? SpendthriftCost : 0));
        Purse = Math.Max(0, Purse);
        foreach (var p in People.Where(p => p.Alive && (Blood(p) || p.Spouse != 0 && Get(p.Spouse) is { } sp && Blood(sp))).ToList())
        {
            var age = p.Age(s.Year);
            if (!Active) return;
            if (p.Id != head.Id && age >= 50 && Roll() < Politics.Governor.DeathChance(age)) { Die(s, p, "yaşlılıktan"); continue; }
            if (Illnesses.All(i => i.Person != p.Id) && Roll() < IllnessChance(p, age))
            {
                var ill = new Illness { Person = p.Id, Name = Pick(Diseases), Deadline = s.Week + 1 + 4 };
                Illnesses.Add(ill);
                s.Notify($"{p.Name} {ill.Name} hastalığına yakalandı. Tedaviye {4} hafta içinde karar ver.");
            }
            if (Blood(p) && p.Id != head.Id && age is >= 5 and < AdultAge && Growing.All(g => g.Person != p.Id) && Roll() < .25)
            {
                var e = Pick(Events);
                Growing.Add(new() { Person = p.Id, Event = e.Id, Deadline = s.Week + 1 + 8 });
                s.Notify(string.Format(e.Text, p.Name));
            }
            if (age == AdultAge && Blood(p)) s.Notify($"Valinin {(p.Sex == "m" ? "oğlu" : "kızı")} {p.Name} yetişkin oldu.");
        }
        if (!Active) return;
        foreach (var mother in People.Where(p => p.Alive && p.Sex == "f" && Get(p.Spouse) is { Alive: true } f && (Blood(f) || Blood(p))).ToList())
        {
            var age = mother.Age(s.Year);
            if (age < BirthFrom || age > BirthTo || Children(mother.Id).Count() >= MaxChildren || Roll() >= BirthChance(age)) continue;
            var father = Get(mother.Spouse)!;
            var child = Born(s, father, mother, s.Year);
            s.Notify($"{father.Name} ve {mother.Name}'in bir {(child.Sex == "m" ? "oğlu" : "kızı")} oldu: {child.Name}.");
        }
    }

    // Children fall ill most; the governor himself less often than his ageing curve already counts.
    private static double IllnessChance(Person p, int age)
    {
        var chance = age < 5 ? .2 : age < AdultAge ? .06 : age < 50 ? .05 : .1;
        if (p.Has("saglam")) chance *= .5;
        if (p.Has("zayif")) chance *= 2;
        return chance;
    }

    private void Die(SimState s, Person p, string cause)
    {
        p.Died = s.Year;
        Illnesses.RemoveAll(i => i.Person == p.Id);
        Growing.RemoveAll(g => g.Person == p.Id);
        if (Proposal?.Person == p.Id) Proposal = null;
        if (p.Id == Head) { s.Governor.Die(s, cause); return; }
        s.Notify($"{p.Name} {p.Age(s.Year)} yaşında {cause} öldü.");
    }

    private void Treat(SimState s, Illness ill, int level)
    {
        Illnesses.Remove(ill);
        var p = Get(ill.Person)!;
        var (_, cost, child, adult) = Treatments[level];
        Purse -= cost;
        if (Roll() < (p.Age(s.Year) < AdultAge ? child : adult)) s.Notify($"{p.Name} {ill.Name} hastalığını atlattı.");
        else Die(s, p, $"{ill.Name} hastalığından");
    }

    // ---- marriage ----------------------------------------------------------------------------
    // Family standing: the city's view of the governor and the depth of the family purse.
    public double Standing(SimState s) => s.Reputation + Math.Min(30, Purse / 200.0);

    private void Offer(SimState s, Person daughter)
    {
        var estates = s.Estates.Keys.Order(StringComparer.Ordinal).ToList();
        var standing = Standing(s);
        var count = 1 + (standing >= 60 ? 1 : 0) + (standing >= 90 ? 1 : 0);
        var bid = new Proposal { Person = daughter.Id, Deadline = s.Week + 1 + AnswerWeeks };
        for (var i = 0; i < count && estates.Count > 0; i++)
        {
            var estate = Pick(estates);
            estates.Remove(estate);
            var suitor = new Suitor { Estate = estate, Name = Names.Pick(s.CityId, "m", Fate), Age = daughter.Age(s.Year) + 3 + (int)(Roll() * 10),
                Gift = (long)Math.Round((200 + standing * 8 + (daughter.Has("cazibeli") ? 300 : 0)) * (.8 + Roll() * .4) / 10) * 10 };
            var who = new Person();
            RandomTraits(who, 2);
            suitor.Traits = who.Traits;
            bid.Suitors.Add(suitor);
        }
        Proposal = bid;
        s.Notify($"{daughter.Name} için {bid.Suitors.Count} aileden görücü geldi ({AnswerWeeks} hafta).");
    }

    // How likely a family is to give a bride to this son: reputation, the gift, his age, his traits
    // and how the family's estate feels about the governor.
    public double Acceptance(SimState s, Person son, string estate, long offer)
    {
        var age = son.Age(s.Year);
        var score = s.Reputation * .5 + offer / 50.0
            + (age < 18 ? -10 : age <= 30 ? 10 : age <= 40 ? 0 : -15)
            + (son.Has("cazibeli") ? 10 : 0) + (son.Has("zeki") ? 5 : 0)
            + (s.Estates.TryGetValue(estate, out var e) ? (e.Satisfaction - 50) / 2 : 0)
            + (Ties.Any(t => t.Estate == estate) ? 5 : 0);
        return Math.Clamp(score / 100, .05, .95);
    }

    public IEnumerable<Person> Bachelors(SimState s) =>
        People.Where(p => p.Alive && p.Sex == "m" && p.Spouse == 0 && Blood(p) && p.Age(s.Year) >= MarryFrom).OrderBy(p => p.Id == Head ? 0 : 1).ThenBy(p => p.Born);

    public string? Blocker(SimState s, string action, string choice, long value = 0)
    {
        if (!Active) return "Valinin ailesi kayıtlı değil.";
        switch (action)
        {
            case "accept":
                if (Proposal is not { } p) return "Bekleyen görücü yok.";
                return p.Suitors.Any(x => x.Estate == choice) ? null : "Bu aile görücü göndermedi.";
            case "decline":
                return Proposal == null ? "Bekleyen görücü yok." : null;
            case "propose":
                var parts = choice.Split(':');
                if (parts.Length != 2 || !int.TryParse(parts[0], out var id) || Get(id) is not { } son || !Bachelors(s).Contains(son))
                    return "Evlenecek böyle bir erkek yok.";
                if (!s.Estates.ContainsKey(parts[1])) return "Böyle bir aile yok.";
                if (Refused.TryGetValue(parts[1], out var until) && s.Week < until) return $"Bu aile {until - s.Week} hafta önce reddetti.";
                if (!Offers.Contains(value)) return "Geçersiz hediye.";
                return Purse < value ? "Aile kesesi yetersiz." : null;
            case "treat":
                var t = choice.Split(':');
                if (t.Length != 2 || !int.TryParse(t[0], out var sick) || Illnesses.All(i => i.Person != sick)) return "Böyle bir hasta yok.";
                if (!int.TryParse(t[1], out var level) || level < 0 || level >= Treatments.Length) return "Geçersiz tedavi.";
                return Purse < Treatments[level].Cost ? "Aile kesesi yetersiz." : null;
            case "raise":
                var r = choice.Split(':');
                if (r.Length != 2 || !int.TryParse(r[0], out var child) || Growing.FirstOrDefault(g => g.Person == child) is not { } grow) return "Bekleyen olay yok.";
                if (r[1] is not ("A" or "B")) return "Geçersiz seçenek.";
                return r[1] == "A" && Purse < Events.First(e => e.Id == grow.Event).CostA ? "Aile kesesi yetersiz." : null;
            case "educate":
                var ed = choice.Split(':');
                if (!int.TryParse(ed[0], out var sid) || Get(sid) is not { Alive: true, Sex: "m" } boy || !Blood(boy) || boy.Id == Head)
                    return "Valinin böyle bir oğlu yok.";
                if (boy.Education != "") return "Eğitimi zaten seçildi.";
                return Politics.Governor.Backgrounds.Any(b => b.Id == ed.ElementAtOrDefault(1)) ? null : "Geçersiz eğitim.";
            default:
                return "Geçersiz aile işlemi.";
        }
    }

    public void Act(SimState s, string action, string choice, long value = 0)
    {
        if (Blocker(s, action, choice, value) is { } reason) throw new InvalidOperationException(reason);
        switch (action)
        {
            case "accept": Accept(s, choice); break;
            case "decline": Decline(s); break;
            case "propose": Propose(s, choice, value); break;
            case "treat":
                var t = choice.Split(':');
                Treat(s, Illnesses.First(i => i.Person == int.Parse(t[0])), int.Parse(t[1]));
                break;
            case "raise":
                var r = choice.Split(':');
                var grow = Growing.First(g => g.Person == int.Parse(r[0]));
                Growing.Remove(grow);
                var e = Events.First(x => x.Id == grow.Event);
                var child = Get(grow.Person)!;
                if (r[1] == "A") Purse -= e.CostA;
                var trait = r[1] == "A" ? e.TraitA : e.TraitB;
                if (trait != "" && !child.Has(trait))
                {
                    if (trait is "saglam" or "zayif") child.Traits.Remove(trait == "saglam" ? "zayif" : "saglam");
                    child.Traits.Add(trait);
                    s.Notify($"{child.Name}: {Trait(trait).Title}. {Trait(trait).Summary}");
                }
                break;
            case "educate":
                var ed = choice.Split(':');
                Get(int.Parse(ed[0]))!.Education = ed[1];
                break;
        }
    }

    private void Accept(SimState s, string estate)
    {
        var p = Proposal!;
        Proposal = null;
        var daughter = Get(p.Person)!;
        var suitor = p.Suitors.First(x => x.Estate == estate);
        var husband = Add(suitor.Name, "m", s.Year - suitor.Age, 0, 0, estate);
        husband.Traits = suitor.Traits;
        Wed(daughter, husband);
        Purse += suitor.Gift;
        Ties.Add(new() { Estate = estate, Amount = TieAmount, Person = daughter.Id });
        foreach (var other in p.Suitors.Where(x => x.Estate != estate)) Snubbed[other.Estate] = s.Week + DeclineWeeks;
        s.Notify($"{daughter.Name}, {s.Defs.Estates[estate].Name} ailesinden {husband.Name} ile evlendi: {s.Defs.Estates[estate].Name} +{TieAmount}, kese +{suitor.Gift}.");
    }

    private void Decline(SimState s)
    {
        var p = Proposal!;
        Proposal = null;
        foreach (var x in p.Suitors) Snubbed[x.Estate] = s.Week + DeclineWeeks;
        s.Notify($"Görücüler geri çevrildi: {string.Join(", ", p.Suitors.Select(x => s.Defs.Estates[x.Estate].Name))} −{DeclinePenalty}.");
    }

    private void Propose(SimState s, string choice, long gift)
    {
        var parts = choice.Split(':');
        var son = Get(int.Parse(parts[0]))!;
        var estate = parts[1];
        var name = s.Defs.Estates[estate].Name;
        if (Roll() >= Acceptance(s, son, estate, gift))
        {
            Refused[estate] = s.Week + RefusedWeeks;
            s.Notify($"{name} ailesi {son.Name} için istenen kızı vermedi.");
            return;
        }
        Purse -= gift;
        var bride = Add(Names.Pick(s.CityId, "f", Fate), "f", s.Year - Math.Clamp(son.Age(s.Year) - 6 - (int)(Roll() * 6), 16, 30), 0, 0, estate);
        RandomTraits(bride, 2);
        Wed(son, bride);
        Ties.Add(new() { Estate = estate, Amount = TieAmount, Person = son.Id });
        s.Notify($"{son.Name}, {name} ailesinden {bride.Name} ile evlendi: {name} +{TieAmount}.");
    }
}

// Given names by the city's people (game lists, common names of the period).
public static class Names
{
    private static readonly string[] OttomanMen = ["Ahmed", "Mehmed", "Mustafa", "Hasan", "Hüseyin", "Ali", "Yusuf", "Süleyman", "İbrahim", "Osman", "Murad", "Ömer"];
    private static readonly string[] OttomanWomen = ["Ayşe", "Fatma", "Hatice", "Emine", "Zeynep", "Hanife", "Rabia", "Safiye", "Saliha", "Hümaşah"];
    private static readonly string[] PersianMen = ["Abbas", "Hüseyin", "Rıza", "Safi", "Kasım", "Mirza", "Nadir", "Davud"];
    private static readonly string[] PersianWomen = ["Pari", "Zahra", "Maryam", "Şirin", "Nur", "Tahmine"];
    private static readonly string[] VenetianMen = ["Marco", "Alvise", "Giovanni", "Francesco", "Pietro", "Nicolò", "Zuane", "Andrea"];
    private static readonly string[] VenetianWomen = ["Elena", "Lucia", "Caterina", "Marina", "Isabella", "Chiara"];
    private static readonly string[] DutchMen = ["Pieter", "Jan", "Cornelis", "Willem", "Hendrick", "Andries", "Jacob", "Dirck"];
    private static readonly string[] DutchWomen = ["Maria", "Geertruyd", "Aeltje", "Catharina", "Neeltje", "Anna"];
    private static readonly string[] EnglishMen = ["Thomas", "John", "William", "Richard", "Robert", "Edward", "Henry", "Nicholas", "George"];
    private static readonly string[] EnglishWomen = ["Elizabeth", "Anne", "Margaret", "Alice", "Joan", "Katherine", "Mary"];
    private static readonly string[] PortugueseMen = ["João", "Manuel", "António", "Francisco", "Pedro", "Diogo", "Luís", "Cristóvão", "Duarte"];
    private static readonly string[] CastilianMen = ["Juan", "Diego", "Fernando", "Alonso", "Gonzalo", "Rodrigo", "Luis", "Gaspar", "Melchor"];
    private static readonly string[] CastilianWomen = ["María", "Isabel", "Juana", "Catalina", "Leonor", "Inés", "Teresa"];
    private static readonly string[] FrenchMen = ["Jean", "Pierre", "Jacques", "François", "Nicolas", "Claude", "Louis", "Étienne", "Guillaume"];
    private static readonly string[] FrenchWomen = ["Marie", "Jeanne", "Marguerite", "Catherine", "Anne", "Madeleine", "Geneviève"];
    private static readonly string[] PortugueseWomen = ["Maria", "Isabel", "Catarina", "Ana", "Beatriz", "Leonor", "Inês"];
    private static readonly string[] ChineseMen = ["Wenbin", "Tinghe", "Yuanhao", "Bangyan", "Jisheng", "Zhaolin", "Shixian", "Guangqi", "Yunlong"];
    private static readonly string[] ChineseWomen = ["Yulan", "Shuzhen", "Miaoyin", "Wanru", "Suzhen", "Ruilan", "Huiniang"];
    private static readonly string[] JapaneseMen = ["Naotaka", "Shigemasa", "Yoshinari", "Munekatsu", "Tadaoki", "Masanobu", "Nagayasu", "Toshimasa", "Kagetsuna"];
    private static readonly string[] JapaneseWomen = ["Matsu", "Kiku", "Sen", "Haru", "Chiyo", "Tama", "Ume"];
    private static readonly string[] HindustaniMen = ["Abdul", "Kasim", "Rustam", "Yusuf", "Daud", "Sadiq", "Asaf", "Mirza", "Bakir", "Shamsher"];
    private static readonly string[] HindustaniWomen = ["Arjumand", "Jahanara", "Salima", "Gulbadan", "Nur", "Ladli", "Hira"];
    private static readonly string[] GujaratiMen = ["Karim", "Yakub", "Rahim", "Habib", "Latif", "Daud", "İbrahim", "Salim"];
    private static readonly string[] GujaratiWomen = ["Zeynep", "Amina", "Halima", "Mumtaz", "Sakina", "Nur"];

    private static readonly string[] NigerMen = ["Mahmud", "Ammar", "Ali", "Süleyman", "Haddu", "Ahmed", "Muhammed", "Said", "Bilal", "Musa"];
    private static readonly string[] NigerWomen = ["Nana", "Kasa", "Aişe", "Hadice", "Meryem", "Zeynep", "Safiye"];

    public static string[] Men(string city) => city switch
    {
        "venice_1600" => VenetianMen, "amsterdam_1600" => DutchMen, "london_1600" => EnglishMen, "lisbon_1600" or "malacca_1600" => PortugueseMen, "seville_1600" or "manila_1600" or "mexico_1600" => CastilianMen, "paris_1600" => FrenchMen, "isfahan_1600" => PersianMen, "surat_1600" => GujaratiMen, "agra_1600" => HindustaniMen, "beijing_1600" => ChineseMen, "osaka_1600" => JapaneseMen, "timbuktu_1600" => NigerMen, _ => OttomanMen,
    };

    public static string Pick(string city, string sex, SimRandom fate)
    {
        var list = (city, sex) switch
        {
            (_, "m") => Men(city),
            ("venice_1600", _) => VenetianWomen, ("amsterdam_1600", _) => DutchWomen, ("london_1600", _) => EnglishWomen, ("lisbon_1600" or "malacca_1600", _) => PortugueseWomen, ("seville_1600" or "manila_1600" or "mexico_1600", _) => CastilianWomen, ("paris_1600", _) => FrenchWomen,
            ("isfahan_1600", _) => PersianWomen, ("surat_1600", _) => GujaratiWomen, ("agra_1600", _) => HindustaniWomen, ("beijing_1600", _) => ChineseWomen, ("osaka_1600", _) => JapaneseWomen, ("timbuktu_1600", _) => NigerWomen, _ => OttomanWomen,
        };
        return list[(int)(fate.NextDouble() * list.Length)];
    }
}
