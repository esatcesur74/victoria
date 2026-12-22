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

        // A governor died: choose the successor, then the office opens again.
        var g = s.Governor;
        // The son then gets the governor screen (background and traits); an appointee is set at once.
        if (g.Enabled && g.Generation > 0 && !g.Locked && g.Succession == "pending" && s.Week < g.SetupUntil)
            list.Add(new("governor:heir", "Valinin halefi", "Vali öldü. Oğlu mu geçsin, yoksa İstanbul mu atasın?", g.SetupUntil,
            [
                One("Oğlu geçsin", new("governor", "heir", Choice: "ogul"), g.Blocker(s, "heir", "ogul")),
                One("İstanbul atasın", new("governor", "heir", Choice: "atama"), g.Blocker(s, "heir", "atama")),
            ]));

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

        return [.. list.OrderBy(x => x.Deadline).ThenBy(x => x.Key, StringComparer.Ordinal)];
    }

    // Runs one option's commands in order; refuses without changing anything when it is blocked.
    public static void Take(SimState s, PromptOption option)
    {
        if (option.Blocker is { } reason) throw new InvalidOperationException(reason);
        foreach (var c in option.Commands) CommandHandler.Execute(s, c);
    }
}
