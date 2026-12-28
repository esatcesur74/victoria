using Sim.Core;
using Sim.Politics;

namespace Sim.Integration;

// What each city stands on, and what it takes to keep it. Isfahan drinks from channels, Surat from a river
// that rises every monsoon, Amsterdam lies behind dikes, Venice in a lagoon that wants to become land, and
// Izmir at the end of a gulf that a river fills with mud. Mountain streams run through Bursa, the marshes of the
// Vardar creep towards the harbour of Salonica, and Cairo lives by what the dams of the Nile let through. Istanbul drinks
// from the aqueducts, the Lord Mayor of London is keeper of the Thames, Lisbon
// lives on the springs under Alfama, Seville on a river that sand and wrecks are closing, Paris in its own mud, Agra drinks from wells, Beijing hangs on the last sluices of a canal a thousand miles long, Osaka stands on the sand of its own river, the suburbs of Malacca hide behind a fence that the ants eat, Manila stands on ground that shakes, the sand walks into Timbuktu, and the lake looks down on Mexico City. Late every year, when the harvest is in, the
// governor decides how much of it goes back into the ground. What is not kept decays, slowly at first, and
// it takes years to mend. Timber and stone for it come out of the builders' yard, and so mostly from abroad.
// Only in games begun with the construction start. All numbers are game-balance assumptions.
public sealed record Footing(string City, string Name, string Title, string Text, string Icon, string Target, string Loses, double Share, double Depth);

public sealed class Ground
{
    public const int AskWeek = 44, AnswerWeeks = 6;
    public const double Mend = .2, LevyMend = .1, HalfLoss = .1, NoneLoss = .3;
    public const double Timber = 40, Stone = 40;
    public const long Least = 1_500;
    public const double Haste = 4;
    public const int AskAgain = 2, QuietYears = 3;

    public static readonly Footing[] Footings =
    [
        new("isfahan_1600", "The channels of the river", "The water masters bring their accounts", "Every garden and field of Isfahan drinks from channels cut out of one river. They silt up, and the villages at the far end go dry first.", "wheat", "harvest", "Harvests", .28, .45),
        new("surat_1600", "The river banks", "The monsoon has eaten the banks", "Each summer the Tapti rises and takes a piece of the town and the fields with it. The breach is still open.", "wheat", "harvest", "Harvests", .22, .45),
        new("amsterdam_1600", "The dikes", "The dike wardens knock", "The land lies lower than the sea. The wardens have walked the dikes and written down every soft place.", "wheat", "harvest", "Harvests", .015, .2),
        new("venice_1600", "The lagoon", "The lagoon is filling up", "The rivers carry sand into the lagoon. Where galleys lay, a man can stand. The water magistrates want to turn the rivers away.", "anchor", "trade", "Trade and foreign deliveries", .08, .2),
        new("izmir_1600", "The mouth of the gulf", "Mud in the gulf", "The Gediz pours its mud into the gulf. The pilots have to feel their way in, and every year the channel is a little narrower.", "anchor", "trade", "Trade and foreign deliveries", .12, .3),
        new("bursa_1600", "The streams of the mountain", "The snow has melted at once", "The streams that turn the mills and water the mulberry gardens come down from the mountain. This spring they brought half of it with them, and the walls along the banks have gone.", "mill", "harvest", "Harvests", .16, .35),
        new("selanik_1600", "The mouths of the Vardar", "The Vardar has left its bed", "The river has broken through to the gulf in a new place and pushes a marsh before it, closer to the harbour every year. The pilots curse, and the fever comes up to the walls.", "anchor", "trade", "Trade and foreign deliveries", .1, .3),
        new("kahire_1600", "The dams of the Nile", "The river has gone back", "When the flood is over, every village mends its dams and digs out its channels. The great dams belong to the sultan, and the inspectors ask what will be done for them this winter.", "wheat", "harvest", "Harvests", .3, .5),
        new("istanbul_1600", "The water of the forty fountains", "The fountains run thin", "The water comes from the forest over arches as high as minarets. Every winter roots and frost open the channels. The bakers, the tanners and the baths are the first to wait.", "mill", "production", "All workshops and fields", .1, .2),
        new("london_1600", "The bed of the Thames", "The shoals are growing", "The Lord Mayor is keeper of the river from Staines to the Medway. Weirs, wrecks and the ballast of a thousand colliers choke it, and at low water the ships lie in the mud.", "anchor", "trade", "Trade and foreign deliveries", .1, .3),
        new("lisbon_1600", "The springs of Alfama", "They fight at the fountain", "Lisbon lies beside a river of salt water and drinks from a few old springs under the castle hill. In summer people wait half the night at the king's fountain, and somebody always draws a knife. The council has the pipes and basins in its care.", "mill", "production", "All workshops and fields", .1, .2),
        new("seville_1600", "The shoals of the Guadalquivir", "The river is closing", "The sea is two days away and every ship has to come up the river. Wrecks and sandbanks lie in the channel, the brickmakers of Triana dig away the banks, and the big galleons already stop far below the bridge. The pilots ask what will be cleared this winter.", "anchor", "trade", "Trade and foreign deliveries", .12, .3),
        new("paris_1600", "The gutters and the mud", "The mud is ankle deep", "Three hundred thousand people and their horses throw everything into the street, and one open gutter runs down the middle of it. The mud of Paris is black, it burns holes in cloth, and the carts sink into it on the way up from the quays. The scavengers ask who will pay for carts and paving this winter.", "stone", "production", "All workshops and fields", .1, .2),
        new("agra_1600", "The wells and the channels", "The oxen walk in vain", "Agra stands high and dry above its river. Every field, garden and bath drinks from wells, and oxen walk down a ramp all day to draw the water up in leather bags. Each summer the wind from Rajputana fills them with sand, and each monsoon brings the walls down. The headmen ask who will dig this winter.", "wheat", "harvest", "Harvests", .22, .4),
        new("beijing_1600", "The sluices of the Tonghui canal", "The boats stop at Tongzhou", "The Grand Canal ends a day short of the city. The last stretch climbs through sluices to the eastern gates, and it lives on springs in the hills that give less water every year. When the sluices leak, the rice of a whole province lies in Tongzhou and has to come in on the backs of porters. The sluice keepers ask what will be mended this winter.", "anchor", "trade", "Trade and foreign deliveries", .12, .3),
        new("osaka_1600", "The mouths of the Yodo", "Sand in the river", "The hills upstream have been cut bare for castles and temples, and every rain brings them down the Yodo. New islands of sand rise in the mouths each year. The big ships already anchor outside and wait for lighters, and in the rainy season the river looks for a way through the streets. The boatmen ask how much will be dug out this winter.", "anchor", "trade", "Trade and foreign deliveries", .12, .3),
        new("malacca_1600", "The palisade of Tranqueira", "The ants are in the palisade", "The fortress on the hill is stone. The town that feeds it lies outside, behind a wall of earth and tree trunks. White ants hollow out a trunk in three years, the rains wash the earth into the ditch, and every morning something is missing from the workshops. The headmen of the quarters ask how much will be renewed before the wind turns.", "stone", "production", "All workshops and fields", .12, .22),
        new("manila_1600", "The walls and the roofs", "The ground has moved again", "Hardly a month goes by without a tremor. Tiles slide, arches open, and lime runs out of the joints with every rain. Outside the wall the roofs are palm leaf, and one lamp is enough to burn a street. The master mason asks how much will be mended before the typhoons come.", "stone", "production", "All workshops and fields", .12, .22),
        new("mexico_1600", "The dykes and the canals", "The lake is rising", "The city stands on an island, and the lake to the north lies higher than its streets. Only dykes of earth and stakes hold it back, and every rainy season the salt water eats a little of them. The canals fill with mud and rubbish until the canoes run aground, and then the water looks for another way, through the houses. The Indian governors ask how many men will be called this winter, and whether they will be paid.", "stone", "production", "All workshops and fields", .12, .24),
        new("timbuktu_1600", "The canal of Kabara", "The sand has come in again", "The river lies half a day to the south, and only a ditch joins it to the harbour of Kabara. When the flood stands high at midwinter the boats come up it and the grain is cheap. But the wind works all year. It fills the ditch, buries the wells and leans against the houses until the doors no longer open. The boatmen ask how much will be dug before the next flood.", "anchor", "trade", "Trade and foreign deliveries", .12, .3),
    ];

    // From 0 (lost) to 1 (in good order).
    public double State { get; set; } = 1;
    public int Asked { get; set; }
    public int Deadline { get; set; }
    // The answer that was given last, and how many years in a row. After two alike the masters stop asking for a while.
    public string Order { get; set; } = "";
    public int Alike { get; set; }

    public static Footing? Of(SimState s) => Footings.FirstOrDefault(f => f.City == s.CityId);
    public bool Pending(SimState s) => s.Works.Enabled && !s.GameOver && Deadline > 0 && Of(s) is not null;

    // What a year of neglect costs is felt in the harvest or in the trade of the place.
    public double Factor(SimState s, string target) => s.Works.Enabled && Of(s) is { } f && f.Target == target ? 1 - f.Depth * (1 - State) : 1;

    // The larger the harvest, the longer the channels and banks that carry it.
    public static long Cost(SimState s)
    {
        var tithe = s.CashBook.Years.LastOrDefault()?.Flows.GetValueOrDefault("tax:tithe") ?? 0;
        return Math.Max(Least, (long)Math.Round(tithe * (Of(s)?.Share ?? 0) / 500) * 500);
    }

    // The work itself, and what is missing from the yard, bought in haste at several times its price.
    private static (long Work, double Timber, double Stone, long Haste) Bill(SimState s, string id)
    {
        var (work, part) = id switch { "whole" => (1.0, 1.0), "half" => (.5, .5), "levy" => (.1, .5), _ => (0.0, 0.0) };
        var (timber, stone) = (Timber * part, Stone * part);
        double Lack(string good, double need) => Math.Max(0, need - s.Works.YardOf(good)) * s.Defs.Goods[good].BasePrice * Haste;
        return ((long)(Cost(s) * work), timber, stone, (long)Math.Round(Lack("timber", timber) + Lack("stone", stone)));
    }

    private static double Change(string id) => id switch { "whole" => Mend, "half" => -HalfLoss, "levy" => LevyMend, _ => -NoneLoss };

    public CoffersAnswer[] Answers(SimState s)
    {
        CoffersAnswer Made(string id, string title)
        {
            var (work, timber, stone, haste) = Bill(s, id);
            var order = FormattableString.Invariant($"{After(id) * 100:0}% in order afterwards");
            if (id == "none") return new(id, $"{title} (free. {order})", null);
            var extra = haste > 0 ? FormattableString.Invariant($", {haste:N0} of it for haste") : "";
            var bill = FormattableString.Invariant($"{work + haste:N0} akçe{extra}. {timber:0} timber, {stone:0} stone. ");
            // Said only of an answer that makes the difference.
            var (left, keep) = (s.Treasury - work - haste, s.Works.Reserve(s));
            if (left < keep && (s.Treasury >= keep || work + haste > s.Treasury / 4)) order += ". Wages may run short before the harvest";
            return new(id, $"{title} ({bill}{order})", s.Treasury < work + haste ? FormattableString.Invariant($"The treasury needs {work + haste:N0} akçe.") : null);
        }
        return
        [
            Made("whole", "Do all of it"), Made("half", "Patch the worst places"),
            Made("levy", "Call the villages out to dig"), Made("none", "Not this year"),
        ];
    }

    private static bool Affordable(SimState s)
    {
        var (work, _, _, haste) = Bill(s, "whole");
        return s.Treasury - work - haste >= s.Works.Reserve(s);
    }

    private double After(string id) => Math.Clamp(State + Change(id), 0, 1);

    public void Answer(SimState s, string id)
    {
        if (!Pending(s) || Answers(s).FirstOrDefault(a => a.Id == id) is not { } a) throw new InvalidOperationException("Nobody is waiting for this answer.");
        if (a.Blocker is { } reason) throw new InvalidOperationException(reason);
        var (work, timber, stone, haste) = Bill(s, id);
        s.AddTreasury(-(work + haste));
        s.Works.Yard["timber"] = Math.Max(0, s.Works.YardOf("timber") - timber);
        s.Works.Yard["stone"] = Math.Max(0, s.Works.YardOf("stone") - stone);
        State = After(id);
        Alike = Order == id ? Alike + 1 : 1;
        Order = id;
        Deadline = 0;
    }

    public void Step(SimState s)
    {
        if (!s.Works.Enabled || s.GameOver || Of(s) is not { } f) return;
        if (Deadline > 0)
        {
            if (s.Week + 1 >= Deadline) { Answer(s, "none"); s.Notify($"{f.Name}: nobody gave an order, so nothing was done this year."); }
            return;
        }
        // The first year belongs to the first steps.
        if (s.WeekOfYear != AskWeek || s.Week < s.Works.Began + 52 || Asked == s.Year) return;
        Asked = s.Year;
        Deadline = s.Week + 1 + AnswerWeeks;
        // Only an order that keeps the ground as it is stands by itself, and only while the wages are safe.
        if (Order == "whole" && Alike is >= AskAgain and var years && years % (AskAgain + QuietYears) >= AskAgain && Affordable(s))
        {
            var before = s.Treasury;
            Answer(s, "whole");
            s.Echo.Hear(s, new("ground", Choice: "whole"));
            s.Notify(FormattableString.Invariant($"{f.Name}: done as every year, for {before - s.Treasury:N0} akçe."));
            return;
        }
        s.Notify($"{f.Title}.");
    }

    public static string Text(SimState s) => Of(s) is not { } f ? "" : $"{f.Text} {f.Loses} suffer until it is mended.";
    public string Effect(SimState s) => Of(s) is not { } f ? "" : State >= .995 ? "In good order. Neglect is felt for years." : FormattableString.Invariant($"{f.Loses} −{f.Depth * (1 - State) * 100:0}% until it is mended.");
}
