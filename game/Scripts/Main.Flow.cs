using Godot;
using Sim.Data;
using Sim.Save;
using Sim.Core;
using Victoria.UI;

namespace Victoria;

/// Title, character creation, loading and settings screens before and around the game.
public partial class Main
{
    private const string SavePath = "user://izmir-save.json";
    private CanvasLayer? front;
    private bool resumeAfterSettings, played, loading, building;

    private static bool Touring => OS.GetCmdlineUserArgs().Any(a => a.Contains("-tour") || a.StartsWith("--city-bench"));
    private static bool AutomatedRun => OS.GetCmdlineUserArgs().Any(a => a is "--smoke-test" or "--atlas-preview" or "--regional-preview" || a.StartsWith("--city-tour=") || a.StartsWith("--city-bench="));

    private void StartFrontEnd()
    {
        // Tours keep the window they were given.
        if (!Touring && Godot.FileAccess.FileExists("user://settings.cfg")) Preferences.Apply(GetWindow());
        Governor.Load();
        OpenFront();
        ShowTitle();
        Rehearse(state.Defs);
    }

    /// The first weeks of a run compile the simulation as they go, which shows as a hitch.
    /// A throwaway city plays them on another thread while the title is up; the real city is untouched.
    private static void Rehearse(Definitions defs) => System.Threading.Tasks.Task.Run(() =>
    {
        try
        {
            var trial = SimState.Create(defs);
            var weeks = new TickRunner();
            for (var i = 0; i < 53; i++)
            {
                trial.Paused = trial.GameOver = trial.Dismissed = false;
                trial.PendingEvent = null;
                weeks.Advance(trial);
            }
            trial.Copy();
        }
        catch (Exception e) { GD.PushWarning($"Rehearsal stopped: {e.Message}"); }
    });

    private int? fullRate;

    /// A game left in the background draws at most 30 frames a second and leaves the card to others.
    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusOut && fullRate == null && !Touring && !AutomatedRun)
        {
            fullRate = Engine.MaxFps;
            Engine.MaxFps = Engine.MaxFps == 0 ? 30 : Math.Min(Engine.MaxFps, 30);
        }
        else if (what == NotificationApplicationFocusIn && fullRate is int rate)
        {
            Engine.MaxFps = rate;
            fullRate = null;
        }
    }

    private void OpenFront()
    {
        front ??= new CanvasLayer { Layer = 40 };
        if (front.GetParent() == null) AddChild(front);
        city.ProcessMode = ProcessModeEnum.Disabled;
        // Nothing is drawn behind a full screen once it has settled.
        var layer = front;
        layer.CreateTween().TweenCallback(Callable.From(() => { if (front == layer && !loading) city.Visible = false; })).SetDelay(.5);
    }

    private void CloseFront()
    {
        if (front == null) return;
        // The game opens with a descent through the clouds.
        if (loading && !map.Visible && !AutomatedRun) city.Arrive();
        loading = false;
        city.Visible = !map.Visible;
        Motion.Leave(front);
        front = null;
        played = true;
        city.ProcessMode = ProcessModeEnum.Inherit;
    }

    private void Swap(Control screen, bool back = false)
    {
        var old = front!.GetChildren().OfType<Control>().LastOrDefault(c => c.ProcessMode != ProcessModeEnum.Disabled);
        Motion.Turn(front, old, screen, played, back);
    }

    private string? SaveInfo()
    {
        var path = ProjectSettings.GlobalizePath(SavePath);
        if (!System.IO.File.Exists(path)) return null;
        try
        {
            var saved = SaveGame.Read(DefsFor(SaveGame.CityOf(path)), path);
            return $"{Lexicon.City(saved.CityId).Name} · {Ui.Date(saved.WeekOfYear, saved.Year)} · {saved.Governor.Name}";
        }
        catch { return "Saved city"; }
    }

    private void ShowTitle()
    {
        var title = new TitleScreen { SaveInfo = SaveInfo() };
        title.Continue = () => ShowLoading(true);
        title.LoadGame = () => ShowLoading(true);
        title.NewGame = ShowCharacter;
        title.Settings = () => ShowSettings(ShowTitle);
        title.Quit = () => GetTree().Quit();
        Swap(title, true);
    }

    private void ShowCharacter()
    {
        var screen = new CharacterScreen { Back = ShowTitle, Draft = city => SimState.Create(DefsFor(city)) };
        screen.Begin = chosen => { building = BeginWorks(chosen); Adopt(chosen); ShowLoading(false); };
        Swap(screen);
        screen.PickCity();
    }

    private void ShowSettings(Action back) => Swap(new SettingsScreen { Back = back });

    private void ShowLoading(bool load)
    {
        if (load) Load();
        // The city draws its first frames behind this screen, so that it opens without a stutter.
        this.loading = true;
        city.Visible = !map.Visible;
        Sound.Play("book", -8);
        var loading = new LoadingScreen { Year = state.Year, City = state.CityId, Awaited = () => city.Stands };
        loading.Finished = () =>
        {
            CloseFront();
            // The builders' game opens on its page and waits: the first order comes before the first day.
            var works = building && !load;
            building = false;
            if (works) ShowBuild(true);
            else if (!load && !Preferences.On("start_paused")) Act(new("pause", Value: 0));
            Refresh();
        };
        Swap(loading);
    }

    private void OpenSettings()
    {
        resumeAfterSettings = !state.Paused;
        if (resumeAfterSettings) Act(new("pause", Value: 1));
        OpenFront();
        ShowSettings(() =>
        {
            CloseFront();
            if (resumeAfterSettings) Act(new("pause", Value: 0));
        });
    }

    private void AutosaveIfDue()
    {
        if (state.WeekOfYear == 0 && state.Week > 0 && Preferences.On("autosave")) Save();
    }

    /// --ui-tour=<folder>: visits every screen once and writes a PNG of each, then quits.
    private async void UiTour(string folder)
    {
        Motion.On = false;
        System.IO.Directory.CreateDirectory(folder);
        async Task Shot(string name, int frames = 5)
        {
            while (city?.Stands == false) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            for (var i = 0; i < frames; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng(System.IO.Path.Combine(folder, name + ".png"));
            GD.Print("UI SHOT " + name);
        }
        try
        {
            // --cities-only: the choice of a new game.
            if (OS.GetCmdlineUserArgs().Contains("--cities-only"))
            {
                ShowCharacter();
                await Shot("3-cities");
                await front!.GetChildren().OfType<CharacterScreen>().First().Tour(Shot);
                GetTree().Quit();
                return;
            }
            // --holdings-only: what a rich city owns abroad.
            if (OS.GetCmdlineUserArgs().Contains("--holdings-only"))
            {
                CloseFront();
                await HoldingShots(Shot);
                GetTree().Quit();
                return;
            }
            // --names-only: why the reputation moved, and the end of a governor who ran out of money.
            if (OS.GetCmdlineUserArgs().Contains("--names-only"))
            {
                CloseFront();
                await NameShots(Shot);
                GetTree().Quit();
                return;
            }
            // --outlook-only: a chest that reaches the harvest, and one that does not.
            if (OS.GetCmdlineUserArgs().Contains("--outlook-only"))
            {
                CloseFront();
                await OutlookShots(Shot);
                GetTree().Quit();
                return;
            }
            // --growth-only: what a growing city outgrows.
            if (OS.GetCmdlineUserArgs().Contains("--growth-only"))
            {
                CloseFront();
                await GrowthShots(Shot);
                GetTree().Quit();
                return;
            }
            // --works-only: just the construction game, for a quick look at its pages.
            if (OS.GetCmdlineUserArgs().Contains("--works-only"))
            {
                CloseFront();
                await WorksShots(Shot);
                GetTree().Quit();
                return;
            }
            await Shot("1-title", 150); // After the menu has slid in.
            ShowSettings(ShowTitle);
            await Shot("2-settings");
            ShowCharacter();
            await Shot("3-cities");
            var chooser = front!.GetChildren().OfType<CharacterScreen>().First();
            await chooser.Tour(Shot);
            for (var k = 1; k < 6; k++) { front!.GetChildren().OfType<CharacterScreen>().First().Preview(k, k % 5, k % 3); await Shot("3-character-" + k); }
            front!.GetChildren().OfType<CharacterScreen>().First().Approach();
            await Shot("3-character-near");
            front!.GetChildren().OfType<CharacterScreen>().First().Preview(0, 0, 0);
            var loading = new LoadingScreen { Year = state.Year, City = state.CityId, Duration = 1e6f };
            Swap(loading);
            await Shot("4-loading", 4);
            loading.SetProgress(.65f);
            loading.ProcessMode = ProcessModeEnum.Disabled;
            await Shot("4-loading");
            ShowLoading(false);
            for (var i = 0; i < 900 && front != null; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (front != null || city.ProcessMode != ProcessModeEnum.Inherit) throw new InvalidOperationException("Loading screen did not hand over to the game");
            CommandHandler.Execute(state, new("pause", Value: 0));
            for (var i = 0; i < 30 && state.PendingEvent == null; i++) runner.Advance(state);
            state.PendingEvent = null;
            CommandHandler.Execute(state, new("pause", Value: 1));
            Refresh();
            await Shot("5-hud", 10);
            Open("budget");
            await Shot("6-drawer");
            foreach (var page in Pages.Where(p => p.Key != "budget")) { Open(page.Key); await Shot("6-drawer-" + page.Key); }
            Open(null);
            ShowFamily(false);
            state.PendingEvent = "celali_migration";
            ShowCrisis();
            await Shot("7-event");
            state.PendingEvent = "bad_harvest";
            ShowCrisis();
            await Shot("7-event-harvest");
            state.PendingEvent = null;
            ShowCrisis();
            ShowPrompt(new Sim.Politics.Prompt("governor:heir", "", "", state.Week + 3,
                [new("a", [new("governor", "heir", Choice: "ogul")], null), new("b", [new("governor", "heir", Choice: "atama")], "x")]));
            await Shot("7-decision");
            ClosePrompt();
            var izmir = state;
            Adopt(SimState.Create(DefsFor("venice_1600")));
            await Shot("5-hud-venice", 30);
            ShowPrompt(VenturePrompt()!);
            await Shot("7-venture-venice");
            ClosePrompt();
            Adopt(izmir);
            await WorksShots(Shot);
            Adopt(SimState.Create(DefsFor("isfahan_1600")));
            await Shot("5-hud-isfahan", 30);
            var sworn = SimState.Create(DefsFor("izmir_1600"));
            CommandHandler.Execute(sworn, new("governor", "background", Choice: Sim.Politics.Governor.Backgrounds[0].Id));
            CommandHandler.Execute(sworn, new("governor", "name", Choice: "Ahmed"));
            CommandHandler.Execute(sworn, new("governor", "confirm"));
            Adopt(sworn);
            ShowFamily(true);
            await Shot("7-family");
            ShowFamily(false);
            Adopt(izmir);
            passage.Pose(.62f, 0, true);
            await Shot("8-passage-1-clouds");
            passage.Pose(.8f, .45f, true);
            await Shot("8-passage-2-rush");
            passage.Pose(0, 0, true);
            ShowMap(true);
            passage.Pose(0, .45f, false);
            await Shot("8-passage-3-arrive");
            passage.Pose(0, 0, true);
            map.CallDeferred(Control.MethodName._GuiInput, new InputEventMouseMotion { Position = new(700, 470) });
            await Shot("8-map");
            for (var i = 0; i < 4; i++) map._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.WheelUp, Pressed = true, Position = new(800, 520) });
            map._GuiInput(new InputEventMouseMotion { Position = new(20, 900) });
            await Shot("8-map-near");
            map.ShowWorld(true);
            await Shot("9-world");
            map._GuiInput(new InputEventMouseMotion { Position = new(700, 300) });
            await Shot("9-world-realm");
            for (var i = 0; i < 4; i++) map._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.WheelUp, Pressed = true, Position = new(420, 260) });
            await Shot("9-world-near");
            GetTree().Quit();
        }
        catch (Exception e) { GD.PushError(e.ToString()); GetTree().Quit(2); }
    }
}
