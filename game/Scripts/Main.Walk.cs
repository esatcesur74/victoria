using Godot;
using Sim.Core;
using Sim.Economy;
using Sim.Politics;
using Victoria.UI;

namespace Victoria;

/// --walk-tour=<folder>: the first three years as a new player meets them. It opens a game in Izmir by the title's
/// own buttons, does what the task of the first year asks, answers every card with its first possible answer, and
/// writes down week by week what came to the table, what the ledger said and which pages stood open.
/// --pictures=after,divan: only pictures whose name holds one of these words are taken, for each costs time.
public partial class Main
{
    private static string? WalkTo => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--walk-tour="))?["--walk-tour=".Length..];

    private async void WalkTour(string folder)
    {
        System.IO.Directory.CreateDirectory(folder);
        async Task Frames(int n) { for (var i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        var pictures = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--pictures="))?["--pictures=".Length..].Split(',') ?? [];
        async Task Shot(string name)
        {
            if (!pictures.Any(name.Contains)) return;
            city.Visible = !Covering; // Slow to draw without a graphics card, so it is seen only on pictures.
            // Cards and pages arrive with a movement; the picture waits for its end.
            var arriving = System.Diagnostics.Stopwatch.StartNew();
            while (arriving.Elapsed.TotalSeconds < .8) await Frames(1);
            await Frames(2);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SaveJpg(System.IO.Path.Combine(folder, name + ".jpg"), .92f);
            city.Visible = false;
        }
        string When() => $"{state.Week / 52 + 1}.{state.Week % 52:00}";
        try
        {
            await Frames(5);
            UI.Governor.City = (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--city="))?["--city=".Length..] ?? "izmir") + "_1600";
            front!.GetChildren().OfType<TitleScreen>().Last().NewGame!();
            await Frames(30);
            await Shot("00-governor");
            front!.GetChildren().OfType<CharacterScreen>().Last().FindChildren("*", "", true, false).OfType<TextItem>().First(t => t.Text.StartsWith("Begin"))
                .EmitSignal(BaseButton.SignalName.Pressed);
            var opening = System.Diagnostics.Stopwatch.StartNew();
            while (front != null && opening.Elapsed.TotalSeconds < 60) await Frames(1);
            while (!city.Stands) await Frames(1);
            await Frames(8);
            await Shot("00-first-sight");
            while (!build.Visible && opening.Elapsed.TotalSeconds < 90) await Frames(1);
            await Frames(20);
            ShowBuild(false);
            Refresh();
            await Shot("01-first-hud");
            city.Visible = false;
            var (last, told, cards) = ("", "", 0);
            var until = int.TryParse(OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--weeks="))?["--weeks=".Length..], out var w) ? w : 156;
            while (state.Week < until && !state.GameOver)
            {
                if (!OS.GetCmdlineUserArgs().Contains("--no-orders")) WalkOrders(); // With it: a governor who only answers cards.
                sinceCard = CalmSeconds; // No real time passes here between two weeks.
                Refresh();
                for (var guard = 0; guard < 6 && (state.PendingEvent != null || promptCard != null); guard++)
                {
                    var title = state.PendingEvent ?? promptsSeen.LastOrDefault() ?? "";
                    var face = (promptCard ?? crisis!).FindChildren("*", "", true, false).Select(n => n switch { Label l => l.Text, TextItem i => i.Text, _ => "" });
                    GD.Print($"WALK {When()} CARD {title} | {string.Join(" / ", face.Where(x => x.Length > 1)).ReplaceLineEndings(" ")}");
                    await Shot($"{state.Week:000}-{cards:00}-{title.Split(':')[0]}");
                    cards++;
                    var row = (promptCard ?? crisis!).FindChildren(state.PendingEvent != null ? "Option_*" : "Prompt_*", "", true, false).OfType<BaseButton>().FirstOrDefault(b => !b.Disabled);
                    if (row == null) { ClosePrompt(); break; }
                    row.EmitSignal(BaseButton.SignalName.Pressed);
                    await Frames(2);
                    await Shot($"{state.Week:000}-{cards:00}-after");
                }
                var note = noteCard.Visible ? string.Join(" / ", noteCard.FindChildren("*", "Label", true, false).OfType<Label>().Select(l => l.Text)) : "";
                if (note != told) { GD.Print($"WALK {When()}   TOLD {note}"); await Shot($"{state.Week:000}-told"); }
                told = note;
                noteCard.Visible = false; // Read at once.
                var says = string.Join(" / ", ledger.GetChildren().Where(c => !c.IsQueuedForDeletion()).OfType<Label>().Select(l => l.Text));
                var pages = string.Join(" ", menu.Where(m => m.Value.Label.Visible).Select(m => m.Key));
                if (says + pages != last && state.Week % 4 == 0) GD.Print($"WALK {When()} gold {state.Treasury} | {says} | {pages}");
                last = says + pages;
                state.Paused = false;
                runner.Advance(state);
                state.Paused = true;
            }
            await Shot("99-last");
            GD.Print($"WALK DONE {When()}, {cards} cards, over {state.GameOver} {state.EndReason}");
            GetTree().Quit();
        }
        catch (Exception e) { GD.PushError(e.ToString()); GetTree().Quit(2); }
    }

    /// The least a player who follows the tasks would do in a week.
    private void WalkOrders()
    {
        void Try(PlayerCommand c) { try { CommandHandler.Execute(state, c); } catch (Exception) { } }
        string Seller(string good) => state.Abroad.Partners.First(p => state.Abroad.IsOpen(state, p.Id) && p.Lots.Any(l => l.Good == good)).Id;
        var works = state.Works;
        if (state.Treasury > 1500 && works.Active.Count() < 2 && works.Shortages(state).FirstOrDefault() is { } worst)
            foreach (var def in state.Defs.Buildings.Keys.Where(d => state.Defs.Buildings[d].ProductionMethods.Any(m => state.Defs.Methods[m].Outputs.ContainsKey(worst.Good))))
                foreach (var funder in CityWorks.Funders.Reverse()) if (works.Blocker(state, def, funder) is null) { Try(new("build", def, Choice: funder)); break; }
        switch (works.CurrentTask?.Id)
        {
            case "study": Try(new("study", "forge")); break;
            case "abroad": Try(new("abroad", Seller("iron"), Choice: "gift")); break;
            case "yard": Try(new("abroad", Seller("iron"), 2, "order:iron")); break;
            case "council": Try(new("law", Choice: "propose:leases")); break;
        }
        if (works.Studying == "") foreach (var s in CityWorks.Studies) if (works.StudyBlocker(state, s.Id) is null && !works.Known.Contains(s.Id)) { Try(new("study", s.Id)); break; }
    }
}
