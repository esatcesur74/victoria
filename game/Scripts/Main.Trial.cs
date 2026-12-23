using Godot;
using Sim.Core;
using Sim.Integration;
using Victoria.UI;

namespace Victoria;

/// --play-tour=<folder>: a new game in Izmir from the title on, by the same buttons a player presses. It writes
/// pictures, plays weeks at top speed with pages open and prints the frame times.
public partial class Main
{
    private static bool Trial => OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--play-tour="));
    /// The game stands still while another window has the keyboard; a trial never takes it.
    private bool Attended => Trial || GetWindow().HasFocus();

    private async void PlayTour(string folder)
    {
        System.IO.Directory.CreateDirectory(folder);
        async Task Frames(int n) { for (var i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        async Task Shot(string name, int wait = 90)
        {
            while (!city.Stands) await Frames(1);
            await Frames(wait);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng(System.IO.Path.Combine(folder, name + ".png"));
            GD.Print("PLAY SHOT " + name);
        }
        void Settle()
        {
            state.PendingEvent = null;
            promptsSeen.UnionWith(PendingPrompts().Select(p => p.Key));
            ClosePrompt();
            ShowCrisis();
        }
        async Task Play(string page, int weeks)
        {
            Open(page);
            await Frames(60);
            speed = 4;
            var until = state.Week + weeks;
            var times = new List<double>();
            var turning = new List<double>();
            Act(new("pause", Value: 0));
            var watch = new System.Diagnostics.Stopwatch();
            var limit = System.Diagnostics.Stopwatch.StartNew();
            while (state.Week < until && limit.Elapsed.TotalSeconds < 25)
            {
                var week = state.Week;
                watch.Restart();
                await Frames(1);
                var took = watch.Elapsed.TotalMilliseconds;
                times.Add(took);
                if (state.Week != week) turning.Add(took);
                if (state.PendingEvent != null || promptCard != null) { Settle(); await Frames(2); }
                if (state.Paused) Act(new("pause", Value: 0));
            }
            Act(new("pause", Value: 1));
            var sorted = times.Order().ToArray();
            GD.Print($"PLAY {page}: {weeks - Math.Max(0, until - state.Week)} weeks, {times.Count} frames, average {times.Average():0.00} ms, " +
                $"99% {sorted[(int)(sorted.Length * .99)]:0.0} ms, worst {sorted[^1]:0.0} ms, week frames {string.Join(" ", turning.Select(t => t.ToString("0")))}");
        }
        try
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GD.Print($"PLAY title after {(DateTime.Now - System.Diagnostics.Process.GetCurrentProcess().StartTime).TotalSeconds:0.00} s");
            await Shot("1-title", 150);
            Governor.City = "izmir_1600";
            front!.GetChildren().OfType<TitleScreen>().Last().NewGame!();
            await Frames(60);
            front!.GetChildren().OfType<CharacterScreen>().Last().FindChildren("*", "", true, false).OfType<TextItem>().First(t => t.Text.StartsWith("Begin"))
                .EmitSignal(BaseButton.SignalName.Pressed);
            var opening = System.Diagnostics.Stopwatch.StartNew();
            while (front != null && opening.Elapsed.TotalSeconds < 30) await Frames(1);
            if (front != null) throw new InvalidOperationException("The game did not open");
            GD.Print($"PLAY city {state.CityId} open after {opening.Elapsed.TotalSeconds:0.0} s, menu: {string.Join(" ", Pages.Select(p => p.Title))}, build page {build.Visible}");
            await Shot("2-build", 400);
            Settle();
            foreach (var (what, who) in new[] { ("water_mill", "merchants"), ("wheat_farm", "city"), ("olive_grove_press", "city") }) Act(new("build", what, Choice: who));
            ShowBuild(false);
            for (var i = 0; i < 3; i++) { state.Paused = false; runner.Advance(state); Settle(); }
            state.Paused = true;
            Refresh();
            await Shot("3-building");
            foreach (var rising in state.Buildings.Where(b => b.ConstructionWeeks > 0).ToArray())
            {
                city.Look(26, state.Defs.Slots.First(s => s.Id == rising.SlotId));
                await Shot("3-building-" + rising.DefId);
            }
            city.ResetView();
            GD.Print($"PLAY works drawn {city.Built}");
            GD.Print("PLAY holdings: " + string.Join(", ", state.Buildings.Select(b => $"{b.DefId}@{b.SlotId}:{b.ConstructionWeeks}")));
            foreach (var (group, _, name) in AffairWords.Groups)
            {
                if (group == Affairs.Setup) continue;
                affairGroup = group;
                Open("affairs");
                Turn();
                await Shot("4-affairs-" + name.ToLowerInvariant(), 40);
            }
            Open(null);
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            Engine.MaxFps = 0;
            affairGroup = Affairs.Trade;
            await Play("decisions", 8);
            await Play("affairs", 8);
            Open(null);
            // Other governed cities with something on every plot, put there directly: only their bodies are looked at.
            foreach (var id in new[] { "venice_1600", "surat_1600" })
            {
                var other = SimState.Create(DefsFor(id));
                var n = 0;
                foreach (var slot in other.Defs.Slots.Where(s => other.Buildings.All(b => b.SlotId != s.Id)))
                {
                    var fits = other.Defs.Buildings.Values.Where(d => d.SlotTypes.Contains(slot.Type)).ToArray();
                    if (fits.Length == 0) continue;
                    var def = fits[n++ % fits.Length];
                    other.Buildings.Add(new() { Id = "trial_" + n, DefId = def.Id, OwnerId = other.Buildings.Count > 0 ? other.Buildings[0].OwnerId : other.Owners[0].Id,
                        SlotId = slot.Id, MethodId = def.ProductionMethods.FirstOrDefault() ?? "", ConstructionWeeks = n % 5 == 0 ? 4 : 0 });
                }
                other.Paused = true;
                Adopt(other);
                Settle();
                while (!city.Stands) await Frames(1);
                await Shot("6-" + id[..^5], 30);
                city.Look(48);
                await Shot("6-" + id[..^5] + "-near", 60);
                GD.Print($"PLAY {id}: {other.Buildings.Count} holdings on {other.Defs.Slots.Count} plots, drawn {city.Built}");
            }
            GD.Print("PLAY DONE");
            GetTree().Quit();
        }
        catch (Exception e) { GD.PushError(e.ToString()); GetTree().Quit(2); }
    }
}
