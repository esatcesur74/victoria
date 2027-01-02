using Sim.Core;

namespace Sim.Politics;

// POL-66: foreign meddling, seen from both sides.
// Receiving: a foreign power quietly pays a local estate through a local intermediary. The backed
// estate grows bolder against the governor (opinion) and a plot it belongs to moves faster
// (POL-61). Once uncovered, the governor expels the intermediary, takes a cut (a hidden bribe on
// the POL-60 ledger) or reports it to the centre.
// Sending: the governor funds a faction in the rival port (POL-26) through his own intermediary.
// It weakens the rival while it lasts; a court interpreter or a Porte agent (POL-25) halves the
// risk of exposure; exposure costs reputation and pushes the rival back up.
// Historical frame: consuls, companies and the Porte did work through dragomans, brokers and
// local notables (Levant Company, VOC, Venetian bailo, the English and Portuguese in Surat and
// Hormuz); which power meddles when, and every number here, are game assumptions.
public sealed class Meddling
{
    public sealed record Power(string Id, string Name, string Partner);

    public const int CheckWeeks = 13;
    public const double StartChance = .1;
    public const int Weeks = 104;
    public const int Boldness = 3;                        // the backed estate's opinion of the governor
    public const double PlotBoost = 1.5;
    public const double SpotChance = .015, SpotPerTie = .01;
    public const int AnswerWeeks = 6;
    public const int ExpelOpinion = 3, ExpelStanding = 5, ReportStanding = 10, ReportReputation = 3;
    public const long Cut = 300;
    public const long OutCost = 600, OutWage = 30;
    public const int OutWeeks = 26, OutEvery = 4, OutCooldown = 52, BlowbackPull = 3, BlowbackReputation = 4;
    public const double OutCatch = .01;

    public static readonly Dictionary<string, Power[]> Powers = new()
    {
        ["ottoman"] =
        [
            new("levant", "İngiliz Levant Kumpanyası", ""),
            new("felemenk", "Felemenk konsolosluğu", "amsterdam"),
            new("balyos", "Venedik balyosu", "venice"),
            new("fransa", "Fransız konsolosu", ""),
        ],
        ["venice_1600"] = [new("babiali", "Babıâli", ""), new("ispanya", "İspanya Habsburgları", "")],
        ["amsterdam_1600"] = [new("ispanya", "İspanyol Hollandası", ""), new("ingiltere", "İngiliz kumpanyaları", "")],
        ["london_1600"] = [new("ispanya", "İspanya elçiliği", ""), new("hollanda", "Felemenk elçiliği", "amsterdam")],
        ["seville_1600"] = [new("ceneviz", "Cenevizli bankerler", ""), new("felemenk", "Felemenk tüccarları", "amsterdam")],
        ["paris_1600"] = [new("ispanya", "İspanya elçiliği", ""), new("ingiltere", "İngiltere elçiliği", "london")],
        ["lisbon_1600"] = [new("ispanya", "Kastilya sarayı", ""), new("ingiltere", "İngiliz tüccarları", "london")],
        ["isfahan_1600"] = [new("babiali", "Babıâli", ""), new("portekiz", "Hürmüz Portekizlileri", ""), new("eic", "İngiliz Doğu Hindistan Kumpanyası", "")],
        ["beijing_1600"] = [new("mogol", "Moğol hanlarının elçileri", "mongols"), new("kore", "Kore elçiliği", "korea")],
        ["manila_1600"] = [new("voc_batavya", "Felemenk Doğu Hindistan Kumpanyası", ""), new("fujian", "Fujian'ın deniz beyleri", "china")],
        ["mexico_1600"] = [new("sevilla_consulado", "Sevilla Consuladosu'nun adamları", ""), new("pichilingues", "Felemenk ve İngiliz korsanlarının casusları", "")],
        ["timbuktu_1600"] = [new("marakes", "Sultanın gizli adamları", ""), new("askiya", "Dendi'deki Askia'nın elçileri", "hausa")],
        ["malacca_1600"] = [new("voc_batavya", "Felemenk Doğu Hindistan Kumpanyası", ""), new("johor", "Johor sultanı", "johor")],
        ["osaka_1600"] = [new("kapitan", "Portekizli başkaptan", "kyushu"), new("satsuma", "Satsuma'nın adamları", "ryukyu")],
        ["agra_1600"] = [new("safevi", "Şah'ın elçisi", "persia"), new("dekken", "Dekken sultanlarının adamları", "deccan")],
        ["surat_1600"] = [new("eic", "İngiliz Doğu Hindistan Kumpanyası", ""), new("portekiz", "Portekiz Estado da Índia", ""), new("voc", "Felemenk VOC", "")],
    };

    public static Power[] For(string city) => Powers.GetValueOrDefault(city) ?? Powers["ottoman"];

    public sealed class Scheme
    {
        public int Id { get; set; }
        public string Power { get; set; } = "";
        public string Estate { get; set; } = "";
        public int Until { get; set; }
        public bool Spotted { get; set; }
        public int AnswerBy { get; set; }
    }

    public sealed class Record
    {
        public string Power { get; set; } = "";
        public string Estate { get; set; } = "";
        public string Result { get; set; } = "";       // expired / expelled / cut / reported
        public int Week { get; set; }
    }

    public SimRandom Dice { get; set; } = new(11);
    public bool Seeded { get; set; }
    public int NextId { get; set; } = 1;
    public Scheme? Inbound { get; set; }
    public List<Record> History { get; set; } = [];
    public int OutUntil { get; set; }
    public int OutBarredUntil { get; set; }
    public int OutExposed { get; set; }

    public Power Of(SimState s, string id) => For(s.CityId).FirstOrDefault(p => p.Id == id) ?? new(id, id, "");

    public bool Backs(int week, string estate) => Inbound is { } m && m.Estate == estate && week < m.Until;

    public int Opinion(int week, string estate) =>
        (Backs(week, estate) ? -Boldness : 0) +
        History.Where(h => h.Estate == estate && h.Result == "expelled" && week - h.Week < Weeks).Sum(_ => -ExpelOpinion);

    public double Pace(int week, Plot.Conspiracy c) =>
        Backs(week, c.Leader) || c.Supporters.Any(e => Backs(week, e)) ? PlotBoost : 1;

    public void Step(SimState s)
    {
        if (!s.Governor.Locked || s.GameOver) return;
        if (!Seeded) { Dice = new(s.Random.State ^ 0x3edd1eUL); Seeded = true; }   // never draws from s.Random
        Receive(s);
        Send(s);
    }

    private void Receive(SimState s)
    {
        if (Inbound is { } m)
        {
            if (s.Week + 1 >= m.Until) { Close(s, m, "expired", null); return; }
            if (m.Spotted) return;
            var ties = s.Household.Ties.Count(t => t.Amount > 0);
            if (Dice.NextDouble() < SpotChance + SpotPerTie * ties)
            {
                m.Spotted = true;
                m.AnswerBy = s.Week + AnswerWeeks;
                s.Notify($"Yerel bir aracı {Of(s, m.Power).Name} adına {Bribery.Name(s, m.Estate)} zümresine gizlice para dağıtıyor.");
            }
            return;
        }
        if (!s.Docket.Free(s) || (s.Week + 1) % CheckWeeks != 0 || s.Estates.Count == 0 || Dice.NextDouble() >= StartChance) return;
        var powers = For(s.CityId);
        var power = powers[(int)(Dice.NextDouble() * powers.Length)];
        var estate = s.Estates.OrderBy(e => e.Value.Satisfaction).ThenBy(e => e.Key, StringComparer.Ordinal).First().Key;
        Inbound = new() { Id = NextId++, Power = power.Id, Estate = estate, Until = s.Week + Weeks };
    }

    public string? Blocker(SimState s, string choice)
    {
        if (s.GameOver) return "Oyun bitti.";
        if (Inbound is not { Spotted: true } m || s.Week >= m.AnswerBy) return "Ortaya çıkmış bir yabancı müdahalesi yok.";
        if (choice is not ("expel" or "cut" or "report")) return "Geçersiz seçim.";
        return null;
    }

    public void Answer(SimState s, string choice)
    {
        if (Blocker(s, choice) is { } why) throw new InvalidOperationException(why);
        var m = Inbound!;
        var power = Of(s, m.Power);
        switch (choice)
        {
            case "expel":
                if (power.Partner != "") s.Diplomacy.Adjust(power.Partner, -ExpelStanding);
                Close(s, m, "expelled", $"{power.Name} aracısı sürüldü; {Bribery.Name(s, m.Estate)} kırgın (−{ExpelOpinion}).");
                break;
            case "report":
                if (power.Partner != "") s.Diplomacy.Adjust(power.Partner, -ReportStanding);
                s.Reputation = Math.Min(100, s.Reputation + ReportReputation);
                Close(s, m, "reported", $"{power.Name} müdahalesi merkeze bildirildi: itibar +{ReportReputation}.");
                break;
            default:
                // The money keeps flowing and the governor takes his share: a hidden bribe that
                // the POL-60 inspection or an informant can expose like any other.
                s.Household.Purse += Cut;
                s.Bribes.Deals.Add(new() { Id = -m.Id, Estate = m.Estate, Choice = "accept", Amount = Cut, Week = s.Week, State = "hidden" });
                m.AnswerBy = 0;
                History.Add(new() { Power = m.Power, Estate = m.Estate, Result = "cut", Week = s.Week });
                s.Notify($"{power.Name} aracısından {Cut} akçe pay alındı; para akmaya devam ediyor.");
                break;
        }
    }

    private void Close(SimState s, Scheme m, string result, string? notice)
    {
        History.Add(new() { Power = m.Power, Estate = m.Estate, Result = result, Week = s.Week });
        Inbound = null;
        if (notice != null) s.Notify(notice);
    }

    // ---- sending -------------------------------------------------------------------------------
    public bool Sending(int week) => week < OutUntil;

    public static bool Covered(SimState s) => s.Agents.Hired.Contains("tercuman") || s.Agents.Hired.Contains("kapi_kethudasi");

    public string? OutBlocker(SimState s)
    {
        if (s.GameOver) return "Oyun bitti.";
        if (!s.Sakiz.Enabled) return "Bu şehrin rakip limanı yok.";
        if (Sending(s.Week)) return "Rakip limanda zaten bir aracın çalışıyor.";
        if (s.Week < OutBarredUntil) return $"{OutBarredUntil - s.Week} hafta boyunca yeni aracı bulunamaz.";
        if (s.Treasury < OutCost) return $"Hazine yetersiz: {OutCost} akçe gerekir.";
        return null;
    }

    public void Meddle(SimState s)
    {
        if (OutBlocker(s) is { } why) throw new InvalidOperationException(why);
        s.AddTreasury(-OutCost);
        OutUntil = s.Week + OutWeeks;
        s.Notify($"{s.Sakiz.Name} limanındaki bir hizbe aracıyla para gönderildi: {OutWeeks} hafta, haftada {OutWage} akçe.");
    }

    private void Send(SimState s)
    {
        if (!Sending(s.Week)) return;
        FiscalObligations.Pay(s, "meddling", OutWage);
        var catchChance = Covered(s) ? OutCatch / 2 : OutCatch;
        if (Dice.NextDouble() < catchChance)
        {
            OutUntil = 0;
            OutExposed++;
            OutBarredUntil = s.Week + OutCooldown;
            s.Reputation = Math.Max(0, s.Reputation - BlowbackReputation);
            s.Sakiz.Pull = Math.Min(100, s.Sakiz.Pull + BlowbackPull);
            s.Notify($"{s.Sakiz.Name} aracını yakaladı: itibar −{BlowbackReputation}, rakip liman güçlendi.");
            return;
        }
        if ((OutUntil - s.Week) % OutEvery == 0) s.Sakiz.Pull = Math.Max(0, s.Sakiz.Pull - 1);
        if (s.Week + 1 >= OutUntil) { OutBarredUntil = OutUntil + OutCooldown; s.Notify($"{s.Sakiz.Name} limanındaki aracının işi bitti."); }
    }
}
