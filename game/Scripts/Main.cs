using Godot;
using Sim.Core;
using GranaryRelief = Sim.Events.GranaryRelief;
using Sim.Data;
using Sim.Save;
using Sim.Economy;

namespace Victoria;

public partial class Main : Control
{
    private SimState state = null!;
    private string dataRoot = "";
    private readonly TickRunner runner = new();
    private Label status = null!;
    private VBoxContainer market = null!, budget = null!, decisions = null!, detail = null!;
    private CityView city = null!;
    private Control? crisis;
    private PanelContainer? ending;
    private string selection = "slot_0", selectedGood = "bread";
    private WeekClock weekClock = new(3);
    private int speed = 1;
    private bool smoke;
    private int smokeFrame;

    public override async void _Ready()
    {
        var window = GetWindow();
        window.SizeChanged += () => UI.Ui.Widen(window);
        UI.Ui.Widen(window);
        // A tour never takes the keyboard from whoever is working at the computer.
        if (Touring) window.Unfocusable = true;
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        try
        {
            var root = ProjectSettings.GlobalizePath("res://../data");
            if (!System.IO.Directory.Exists(root)) root=System.IO.Path.Combine(AppContext.BaseDirectory,"data");
            dataRoot=root;
            state=SimState.Create(DefsFor("izmir_1600"));
            smoke=OS.GetCmdlineUserArgs().Contains("--smoke-test");
            if (OS.GetCmdlineUserArgs().Contains("--pace-trial")) weekClock = new WeekClock(6);
            UI.Motion.On = !AutomatedRun && DisplayServer.GetName() != "headless";
            Build(); Refresh();
            if (!Sound.Off && DisplayServer.GetName() != "headless") AddChild(new Sound { Look = Listen });
            var tour = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--ui-tour="));
            var film = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--motion-tour="));
            var faces = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--portraits="));
            if (faces != null) { await UI.People.Paint(this, faces["--portraits=".Length..]); GetTree().Quit(); }
            else if (film != null) { StartFrontEnd(); MotionTour(film["--motion-tour=".Length..]); }
            else if (OS.GetCmdlineUserArgs().Contains("--sound-tour")) { StartFrontEnd(); SoundTour(); }
            else if (WalkTo is { } walk) { StartFrontEnd(); WalkTour(walk); }
            else if (Trial) { StartFrontEnd(); PlayTour(OS.GetCmdlineUserArgs().First(a => a.StartsWith("--play-tour="))["--play-tour=".Length..]); }
            else if (tour != null) { StartFrontEnd(); UiTour(tour["--ui-tour=".Length..]); }
            else if (!AutomatedRun) StartFrontEnd();
        }
        catch(Exception e) { GD.PushError(e.ToString()); GetTree().Quit(2); }
    }

    public override void _Process(double delta)
    {
        if(state is null) return;
        if(smoke)
        {
            if(++smokeFrame==2)
            {
                CommandHandler.Execute(state,new("pause",Value:0));
                runner.Advance(state);
                CommandHandler.Execute(state,new("price_cap","bread",8));
                CommandHandler.Execute(state,new("enforcement","memnu_meta",Choice:"strict"));
                CommandHandler.Execute(state,new("goal","population_5000",1));
                SaveGame.Write(state,ProjectSettings.GlobalizePath("user://smoke-save.json"));
                state=SaveGame.Read(state.Defs,ProjectSettings.GlobalizePath("user://smoke-save.json"));
                Refresh();
                if (state.CityId == "izmir_1600" && state.Features.Politics)
                {
                    var before = state.Treasury;
                    budget.GetNode<Button>("Sign_vakif").EmitSignal(BaseButton.SignalName.Pressed);
                    if (state.Credit is not { } signed || state.Treasury != before + Sim.Politics.TermCredit.Principal)
                    { GD.PushError("Credit signing failed"); GetTree().Quit(2); return; }
                    budget.GetNode<Button>("PayTermCredit").EmitSignal(BaseButton.SignalName.Pressed);
                    if (state.Credit != null || state.Treasury != before - signed.Fee)
                    { GD.PushError("Credit repayment failed"); GetTree().Quit(2); return; }
                }
                if (state.CityId == "izmir_1600" && state.Features.Storage && state.Features.Politics)
                {
                    state.PendingEvent = "bad_harvest";
                    ShowCrisis();
                    var relief = crisis?.FindChild("Relief_merchant", true, false) as Button;
                    if (relief == null || relief.Disabled)
                    { GD.PushError("Missing granary financing"); GetTree().Quit(2); return; }
                    relief.EmitSignal(BaseButton.SignalName.Pressed);
                    if (state.PendingEvent != null || state.Credit?.LenderId != "merchant" ||
                        state.Warehouses.Single(w => w.Id == "state_granary").GrainUpgradeWeek != state.Week + GranaryRelief.BuildWeeks)
                    { GD.PushError("Granary funding failed"); GetTree().Quit(2); return; }
                }
                if (state.CityId == "izmir_1600" && state.Features.Trade && state.Features.Politics && state.Features.Storage)
                {
                    var original = state;
                    state = state.Copy();
                    state.Week = 12 * 52;
                    state.Petition.Deadline = state.Week + 8;
                    RefreshDecisions();
                    decisions.GetNode<Button>("PledgeRelief").EmitSignal(BaseButton.SignalName.Pressed);
                    decisions.GetNode<Button>("ShipRelief").EmitSignal(BaseButton.SignalName.Pressed);
                    decisions.GetNode<Button>("DutchCharter").EmitSignal(BaseButton.SignalName.Pressed);
                    if (state.Petition.ArrivalWeek == null || state.Charter.Active(state.Week) != "dutch")
                    { GD.PushError("Port decisions failed"); GetTree().Quit(2); return; }
                    if (state.Features.Investment)
                    {
                        RefreshDecisions();
                        decisions.GetNode<Button>("Appoint_loncalar").EmitSignal(BaseButton.SignalName.Pressed);
                        decisions.GetNode<Button>("Mill_teacher").EmitSignal(BaseButton.SignalName.Pressed);
                        decisions.GetNode<Button>("Compact_grain").EmitSignal(BaseButton.SignalName.Pressed);
                        decisions.GetNode<Button>("Pledge_tithe").EmitSignal(BaseButton.SignalName.Pressed);
                        if (state.Compact.Project != "grain" || !state.Compact.Active(state.Week, "tithe"))
                        { GD.PushError("Consultation failed"); GetTree().Quit(2); return; }
                        var beforeVote = state;
                        state = state.Copy();
                        state.Week = state.Compact.DecisionWeek - 1;
                        foreach (var faction in state.Estates.Values) faction.Satisfaction = 85;
                        state.Compact.Review(state);
                        state.Week++;
                        RefreshDecisions();
                        var joint = decisions.GetNodeOrNull<Button>("Partner_grain");
                        if (joint == null || joint.Disabled)
                        { GD.PushError("Missing partner"); GetTree().Quit(2); return; }
                        joint.EmitSignal(BaseButton.SignalName.Pressed);
                        if (state.Compact.Shares.Count != 1 || state.Compact.Building != "grain")
                        { GD.PushError("Joint investment failed"); GetTree().Quit(2); return; }
                        state.Treasury = 1500;
                        state.DeferredRemittance = 1500;
                        state.MissedRemittances = 1;
                        RefreshDecisions();
                        decisions.GetNode<Button>("PayPart").EmitSignal(BaseButton.SignalName.Pressed);
                        decisions.GetNode<Button>("ScheduleRemittance").EmitSignal(BaseButton.SignalName.Pressed);
                        if (state.Remittance.Balance != 800 || state.DeferredRemittance != 0)
                        { GD.PushError("Remittance schedule failed"); GetTree().Quit(2); return; }
                        state = beforeVote;
                        if (state.Steward.Patron != "loncalar" || !state.Milling.TeacherHired)
                        { GD.PushError("Council decisions failed"); GetTree().Quit(2); return; }
                    }
                    if (state.Features.Investment)
                    {
                        RefreshDecisions();
                        foreach (var action in new[] { "TextileFarm", "TextileRelease", "Fund_cotton_spinner", "Fund_weaver" })
                        {
                            var button = decisions.GetNodeOrNull<Button>(action);
                            if (button == null || button.Disabled)
                            { GD.PushError($"Missing textile action {action}"); GetTree().Quit(2); return; }
                            button.EmitSignal(BaseButton.SignalName.Pressed);
                        }
                        if (state.Buildings.Count(Textiles.UsesStock) != 2 ||
                            state.Warehouses.Single(w => w.Id == "state_granary").SellOrders.GetValueOrDefault("cotton") != 80)
                        { GD.PushError("Workshop funding failed"); GetTree().Quit(2); return; }
                    }
                    foreach (var key in new[] { "Award_customs_tax_farmer", "Audit_customs", "BuyBack_customs" })
                    {
                        var control = budget.GetNodeOrNull<Button>(key);
                        if (control == null || control.Disabled)
                        { GD.PushError($"Missing budget action {key}"); GetTree().Quit(2); return; }
                        control.EmitSignal(BaseButton.SignalName.Pressed);
                        if (key == "Audit_customs" && state.TaxFarms.Single().AuditUntil != state.Week + 13)
                        { GD.PushError("Audit failed"); GetTree().Quit(2); return; }
                    }
                    if (state.TaxFarms.Count != 0 || state.Revenue.Results.LastOrDefault()?.Refund is not > 0)
                    { GD.PushError("Settlement failed"); GetTree().Quit(2); return; }
                    var mandate = budget.GetNodeOrNull<Button>("Mandate_india_merchant");
                    if (mandate == null || mandate.Disabled)
                    { GD.PushError("Missing trade mandate"); GetTree().Quit(2); return; }
                    mandate.EmitSignal(BaseButton.SignalName.Pressed);
                    if (state.Bills.RouteId != "india" || state.Bills.Until != state.Week + 52)
                    { GD.PushError("Trade mandate failed"); GetTree().Quit(2); return; }
                    state.Bills.Frozen.Add(new("persia", "vakif", 500));
                    state.Bills.ClearedRoutes.UnionWith(new[] { "india", "persia" });
                    state.Bills.Collected = 5000;
                    state.Treasury = 2000;
                    Refresh();
                    foreach (var key in new[] { "Purchase_persia_vakif", "Registry" })
                    {
                        var action = budget.GetNodeOrNull<Button>(key);
                        if (action == null || action.Disabled)
                        { GD.PushError($"Missing bill action {key}"); GetTree().Quit(2); return; }
                        action.EmitSignal(BaseButton.SignalName.Pressed);
                    }
                    if (!state.Bills.Registry || state.Bills.TreasuryPaid != 400 || state.Treasury != 100)
                    { GD.PushError("Bill registry failed"); GetTree().Quit(2); return; }
                    state.Relief.PortShortage = 4;
                    RefreshDecisions();
                    var reliefButton = decisions.GetNodeOrNull<Button>("Kitchen_port_vakif");
                    if (reliefButton == null || reliefButton.Disabled)
                    { GD.PushError("Missing kitchen funding"); GetTree().Quit(2); return; }
                    reliefButton.EmitSignal(BaseButton.SignalName.Pressed);
                    if (state.Relief.District != "port" || state.Relief.Sponsor != "vakif" || state.Treasury != 40)
                    { GD.PushError("Kitchen funding failed"); GetTree().Quit(2); return; }
                    state.Treasury = 1000;
                    RefreshDecisions();
                    var residents = decisions.GetNode<OptionButton>("Residents");
                    var mover = state.Pops.Single(p => p.Id == "pop_3");
                    var index = state.Pops.Where(p => p.Size > 0).ToList().IndexOf(mover);
                    residents.Select(index);
                    residents.EmitSignal(OptionButton.SignalName.ItemSelected, (long)index);
                    var relocation = decisions.GetNode<Button>("Relocate");
                    if (relocation.Disabled)
                    { GD.PushError("Relocation blocked"); GetTree().Quit(2); return; }
                    relocation.EmitSignal(BaseButton.SignalName.Pressed);
                    if (mover.District != "inland" || state.Treasury != 1000 - Sim.Population.Districts.Cost(mover))
                    { GD.PushError("Relocation failed"); GetTree().Quit(2); return; }
                    selectedResidents = "";
                    foreach (var id in new[] { "istanbul", "bursa", "selanik" })
                    {
                        market.GetNode<Button>($"Cities/City_{id}").EmitSignal(BaseButton.SignalName.Pressed);
                        if (selectedCity != id)
                        { GD.PushError($"Missing regional market {id}"); GetTree().Quit(2); return; }
                    }
                    market.GetNode<Button>("RegionTabs/Local").EmitSignal(BaseButton.SignalName.Pressed);
                    var izmirCash = state.Treasury;
                    market.GetNode<Button>("Rates/Tax_relief").EmitSignal(BaseButton.SignalName.Pressed);
                    market.GetNode<Button>("InvestCity").EmitSignal(BaseButton.SignalName.Pressed);
                    if (state.Cities["selanik"].CompletionWeek != state.Week + 13 ||
                        state.Cities["selanik"].Policy != "relief" || state.Treasury != izmirCash)
                    { GD.PushError("Regional decisions failed"); GetTree().Quit(2); return; }
                    state.Cities["selanik"].Goods["aba"].Stock = 10;
                    state.Cities["selanik"].Support = 48;
                    state.Relief.InlandShortage = 0;
                    state.Treasury = 2000;
                    Refresh();
                    market.GetNode<Button>("RegionTabs/Trade").EmitSignal(BaseButton.SignalName.Pressed);
                    if (!market.GetNode<Button>("Trade_buy").Visible || market.GetNode<Button>("InvestCity").Visible)
                    { GD.PushError("Market section visibility failed"); GetTree().Quit(2); return; }
                    foreach (var key in new[] { "Trade_buy", "Invite_inland" })
                    {
                        var control = market.GetNodeOrNull<Button>(key);
                        if (control == null || control.Disabled)
                        { GD.PushError($"Missing city action {key}"); GetTree().Quit(2); return; }
                        control.EmitSignal(BaseButton.SignalName.Pressed);
                    }
                    if (state.Network.Shipments.Count != 1 || state.Network.Moves.Last().To != "izmir")
                    { GD.PushError("City network failed"); GetTree().Quit(2); return; }
                    selectedCity = "bursa";
                    state.Council.Credit("izmir", 600);
                    Refresh();
                    market.GetNode<Button>("RegionTabs/Central").EmitSignal(BaseButton.SignalName.Pressed);
                    foreach (var key in new[] { "Shares/Share_30", "CentralGrant" })
                    {
                        var item = market.GetNodeOrNull<Button>(key);
                        if (item == null || item.Disabled)
                        { GD.PushError($"Missing council action {key}"); GetTree().Quit(2); return; }
                        item.EmitSignal(BaseButton.SignalName.Pressed);
                    }
                    if (state.Cities["bursa"].CentralShare != 30 || state.Council.Disbursed != 600)
                    { GD.PushError("Council decisions failed"); GetTree().Quit(2); return; }
                    market.GetNode<Button>("RegionTabs/Trade").EmitSignal(BaseButton.SignalName.Pressed);
                    foreach (var path in new[] { "Buffer", "BuyPlan/Limit500", "StopOrder", "ReleaseGoods" })
                    {
                        var command = market.GetNodeOrNull<Button>(path);
                        if (command == null || command.Disabled)
                        { GD.PushError($"Missing supply action {path}"); GetTree().Quit(2); return; }
                        command.EmitSignal(BaseButton.SignalName.Pressed);
                        if (path == "BuyPlan/Limit500" && state.Network.Orders["bursa"].Limit != 500)
                        { GD.PushError("Incorrect order limit"); GetTree().Quit(2); return; }
                    }
                    if (!state.Network.Replenish.Contains("raw_silk") || state.Network.Orders.Count != 0 ||
                        state.Warehouses.Single(w => w.Id == "state_granary").SellOrders["silk_cloth"] != 10)
                    { GD.PushError("Supply plan failed"); GetTree().Quit(2); return; }
                    state.Cities["istanbul"].Treasury = 3000;
                    Refresh();
                    var fairButton = market.GetNodeOrNull<Button>("AcceptFair");
                    if (fairButton == null || fairButton.Disabled)
                    { GD.PushError("Missing regional fair"); GetTree().Quit(2); return; }
                    fairButton.EmitSignal(BaseButton.SignalName.Pressed);
                    if (state.Fairs.Order?.Buyer != "istanbul" || market.HasNode("AcceptFair"))
                    { GD.PushError("Fair reservation failed"); GetTree().Quit(2); return; }
                    state.Council.Credit("izmir", 3000);
                    state.Cities["bursa"].Treasury = 2000;
                    state.Cities["bursa"].ServiceDebt = 60;
                    state.Cities["bursa"].LastServiceCost = 10;
                    Refresh();
                    market.GetNode<Button>("RegionTabs/Central").EmitSignal(BaseButton.SignalName.Pressed);
                    market.GetNode<Button>("AdvanceCity").EmitSignal(BaseButton.SignalName.Pressed);
                    if (state.Cities["bursa"].AdvanceDue != 100)
                    { GD.PushError("Emergency advance failed"); GetTree().Quit(2); return; }
                    selectedCity = "selanik";
                    state.Cities["selanik"].Treasury = 2000;
                    Refresh();
                    market.GetNode<Button>("RoadCity").EmitSignal(BaseButton.SignalName.Pressed);
                    if (state.Cities["selanik"].RoadUntil != state.Week + 26)
                    { GD.PushError("Road funding failed"); GetTree().Quit(2); return; }
                    regionTab = "Local";
                    selectedCity = "";
                    state = original;
                    Refresh();
                }
                GD.Print($"SMOKE PASS: week={state.Week}, population={state.Population}, cap={state.Policies.PriceCaps["bread"]}, markets={state.Routes.Count}, rules={state.Enforcement.Count}");
            }
            if(smokeFrame==5) GetTree().Quit();
            return;
        }
        UpdateToast(delta);
        bool running = front == null && promptCard == null && Attended && !state.Paused && !state.GameOver
            && state.PendingEvent is null;
        FollowPage(delta);
        if (running) sinceCard += delta;
        if (weekClock.Step(delta, speed, running) && runner.Advance(state)) { AutosaveIfDue(); Refresh(true); }
        ShowDate();
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if(e is not InputEventKey {Pressed:true,Echo:false} key || front != null) return;
        if(key.Keycode==Key.Escape && family.Visible){ShowFamily(false);GetViewport().SetInputAsHandled();return;}
        if(key.Keycode==Key.Escape && abroad.Visible){ShowAbroad(false);GetViewport().SetInputAsHandled();return;}
        if(key.Keycode==Key.Escape && council.Visible){ShowCouncil(false);GetViewport().SetInputAsHandled();return;}
        if(key.Keycode==Key.Escape && build.Visible){ShowBuild(false);GetViewport().SetInputAsHandled();return;}
        if(key.Keycode==Key.B && state.Works.Enabled && promptCard==null && state.PendingEvent is null){ShowBuild(!build.Visible);return;}
        if(key.Keycode==Key.T && state.Works.Enabled && promptCard==null && state.PendingEvent is null){ShowAbroad(!abroad.Visible);return;}
        if(key.Keycode==Key.C && state.Works.Enabled && promptCard==null && state.PendingEvent is null){ShowCouncil(!council.Visible);return;}
        if(key.Keycode==Key.Escape && openPage != null){Open(null);GetViewport().SetInputAsHandled();return;}
        if(key.Keycode==Key.Space && state.PendingEvent is null) Act(new("pause",Value:state.Paused?0:1));
        if(key.Keycode==Key.N&&!map.Visible){Sound.Play("slip",-4);city.ToggleNight();}
        if(key.Keycode==Key.M && state.PendingEvent is null) TravelMap(!map.Visible);
        if(key.Keycode==Key.F5){Sound.Play("quill",-6);Save();}
        if(key.Keycode==Key.F9) Load();
    }

    private Sound.Scene Listen()=>city.Listen() with{Front=front!=null,Map=map.Visible};

    private void Build()
    {
        market=new VBoxContainer();budget=new VBoxContainer();decisions=new VBoxContainer();detail=new VBoxContainer();
        BuildHud();
    }

    private static StyleBoxFlat Box(string color)=>new(){BgColor=new(color),BorderColor=new("59604a"),BorderWidthBottom=1,BorderWidthTop=1,BorderWidthLeft=1,BorderWidthRight=1,ContentMarginLeft=10,ContentMarginRight=10,ContentMarginTop=8,ContentMarginBottom=8};
    private static string En(string name)=>UI.Names.Of(name);
    [return: System.Diagnostics.CodeAnalysis.NotNullIfNotNull(nameof(reason))]
    private string? Why(string? reason)=>reason==null?null:UI.Notices.Reason(state,reason);
    /// "1 weeks" is the one plural the wording above cannot foresee.
    private static string Count(string text)=>System.Text.RegularExpressions.Regex.Replace(text,@"(?<![\d.,/])1 (weeks|years|units|bills|workshops)\b",m=>m.Value[..^1]);
    private static Label Text(string text,int size=14)
    {
        var label=new Label{Text=Count(text)};
        label.AddThemeFontSizeOverride("font_size",size);
        if(size>=16){label.AddThemeFontOverride("font",UI.Ui.Font("AB"));label.AddThemeColorOverride("font_color",size>=18?UI.Ui.GoldLight:UI.Ui.Cream);}
        return label;
    }
    private static UI.Choice Button(string text,Action clicked)=>new(){Text=Count(text),Clicked=clicked};
    private static VBoxContainer Tab(TabContainer tabs,string name)
    {
        var scroll=new ScrollContainer{Name=name,HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};tabs.AddChild(scroll);
        var box=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};box.AddThemeConstantOverride("separation",8);scroll.AddChild(box);return box;
    }
    private static void Clear(Node node){foreach(var child in node.GetChildren()){node.RemoveChild(child);child.QueueFree();}}
    /// Each kind of decision has its own sound: coins for money, a seal for permits and treaties, the pen for the rest.
    private void Answer(string type)
    {
        if(type is "event_option" or "pause")return;
        var money=new[]{"borrow","repay","city_repay","city_grant","city_advance","city_trade","city_expand","purchase_claim","discount_bills","pay_term_credit","fair_accept","district_relief","lender"};
        var sealed_=new[]{"permit","term_credit","bill_registry","bill_mandate","remittance_relief","invite_city","restore_review","city_path","abroad","law","rival","great","ministry","mastery","term"};
        if(money.Contains(type))Sound.Play("coins_2",-9);
        else if(sealed_.Contains(type))Sound.Play("seal",-9);
        else if(type is "public_build" or "method" or "city_road" or "build" or "crews")Sound.Play("hammer",-11);
        else Sound.Play("quill",-10);
        if(openPage!=null&&pageScrolls.TryGetValue(openPage,out var page))UI.Motion.Turnover(page);
    }

    private void Act(PlayerCommand c)
    {
        try
        {
            CommandHandler.Execute(state,c);
            orders++;
            Answer(c.Type);
            if (c.Type == "restore_review") weekClock.Reset();
            Refresh();
        }
        catch(Exception e){status.Text=Why(e.Message);Sound.Play("denied",-7);}
    }
    private void Save(){try{SaveGame.Write(state,ProjectSettings.GlobalizePath(SavePath),SaveGame.CommandsKept);status.Text="The city ledger has been saved.";}catch(Exception e){status.Text=Why(e.Message);}}
    /// INT-24: the save names its city; that city's definitions are loaded before the save is read.
    private void Load()
    {
        try
        {
            var path=ProjectSettings.GlobalizePath(SavePath);
            var loaded=SaveGame.ReadOrBackup(DefsFor(SaveGame.CityOf(path)),path,out var fromBackup);
            Adopt(loaded);
            CommandHandler.Execute(state,new("pause",Value:1));
            if(fromBackup)status.Text="The save was damaged; the previous save was loaded.";
        }
        catch(Exception e){status.Text=Why(e.Message);}
    }
    private readonly Dictionary<string,Definitions> defsByCity=[];
    private Definitions DefsFor(string city)
    {
        if(!defsByCity.TryGetValue(city,out var defs))defsByCity[city]=defs=Definitions.Load(dataRoot,city);
        return defs;
    }
    /// Makes another city the game's city (a new start or a loaded save) and redraws what depends on it.
    private void Adopt(SimState next)
    {
        state=next;
        UI.Lexicon.Governed=state.CityId;orders++;
        weekClock.Reset();
        map.State=state;
        family.State=state;
        build.State=abroad.State=council.State=state;
        lastPopulation=-1;
        promptsSeen.Clear();
        kindsSeen.Clear();termsSeen.Clear();remindedOf.Clear();
        ClosePrompt();
        ResetNotes();
        BuildEstatePortraits();
        Refresh();
        city.Enter();
    }

    /// Everything the player sees follows the state. Building a page of the drawer costs more than the
    /// week itself, so only the open page is built; the others wait until they are opened.
    private void Refresh(bool weekly=false)
    {
        stalePages.UnionWith(pageScrolls.Keys);
        if(smoke)foreach(var page in pageScrolls.Keys)BuildPage(page);
        else if(openPage!=null&&!weekly)BuildPage(openPage);
        city.State=state;city.Sync();   // New works and finished buildings change the scene.
        status.Text=UI.Notices.English(state,state.GameOver?state.EndReason:state.Notifications.LastOrDefault()??"");
        RefreshHud();
        if(family.Visible)family.Refresh();
        if(abroad.Visible){if(state.Abroad.Enabled)abroad.Refresh();else ShowAbroad(false);}
        if(council.Visible){if(state.Works.Enabled)council.Refresh();else ShowCouncil(false);}
        if(build.Visible){if(state.Works.Enabled)build.Refresh();else ShowBuild(false);}
        ShowCrisis();
        ShowEnding();
        CheckPrompts();
    }

    private readonly HashSet<string> stalePages=[];
    private double pageAge;

    private void BuildPage(string key)
    {
        if(!stalePages.Remove(key))return;
        pageAge=0;
        // The page is written on a loose sheet first; the one on screen takes over what changed.
        ref var page=ref PageBox(key);
        var shown=page;
        page=new VBoxContainer();
        try
        {
            switch(key)
            {
                case "market":RefreshMarket();break;
                case "budget":RefreshBudget();break;
                case "decisions":RefreshDecisions();break;
                case "detail":RefreshDetail();break;
                case "estates":RefreshEstates();break;
                case "trade":RefreshTrade();break;
                case "politics":RefreshPolitics();break;
                case "affairs":RefreshAffairs();break;
                case "ledger":RefreshNotices();break;
            }
            if(key is not ("estates" or "ledger"))UI.Drawer.Dress(page);
            UI.Revision.Apply(shown,page);
        }
        finally{page.Free();page=shown;}
    }

    private ref VBoxContainer PageBox(string key)
    {
        switch(key)
        {
            case "market":return ref market;
            case "budget":return ref budget;
            case "decisions":return ref decisions;
            case "detail":return ref detail;
            case "estates":return ref estatePage;
            case "trade":return ref tradePage;
            case "politics":return ref politicsPage;
            case "affairs":return ref affairsPage;
            case "ledger":return ref ledgerPage;
            default:throw new ArgumentOutOfRangeException(nameof(key));
        }
    }

    /// The open page follows the passing weeks at most twice a second, never in the frame that ran the
    /// week, and never under a pressed button or an open list, which would lose the player's click.
    private void FollowPage(double delta)
    {
        pageAge+=delta;
        if(openPage==null||pageAge<.5||!stalePages.Contains(openPage)||Input.IsMouseButtonPressed(MouseButton.Left))return;
        if(pageScrolls[openPage].FindChildren("*",nameof(OptionButton),true,false).Any(o=>((OptionButton)o).GetPopup().Visible))return;
        BuildPage(openPage);
    }

    private void RefreshMarket()
    {
        Clear(market);
        RefreshRegionalMarkets();
        market.AddChild(Text("WEEKLY MARKET",18));market.AddChild(Text("Price over the past year · price · supply and demand",12));
        foreach(var (id,m) in state.Market.Where(m=>m.Value.Buy>0||m.Value.Sell>0||new[]{"wheat","barley","flour","bread","fish","olive_oil"}.Contains(m.Key)))
        {
            var chosen=id;var row=new UI.GoodRow(En(state.Defs.Goods[id].Name),m.Price,m.Sell,m.Buy,m.History.ToArray());
            row.Pressed+=()=>{Sound.Play("slip",-6);selectedGood=chosen;stalePages.Add("detail");};market.AddChild(row);
        }
    }

    private void RefreshBudget()
    {
        Clear(budget);budget.AddChild(Text("TREASURY LEDGER",18));
        budget.AddChild(new UI.Figures(("Treasury · akçe",$"{state.Treasury:N0}",null),("This week",$"{state.TreasuryDelta:+#,0;−#,0;0}",state.TreasuryDelta<0?UI.Ui.Red:UI.Ui.Green),("Total debt",$"{state.TotalDebt:N0}",state.TotalDebt>0?UI.Ui.Red:null)));
        RefreshOutlook();
        budget.AddChild(Text($"Yearly remittance: {state.Policies.AnnualRemittance:N0} akçe\nMissed remittances: {state.MissedRemittances}"));
        if(state.TaxIncome.Values.Any(v=>v>0))
        {
            budget.AddChild(Text("Weekly income",16));
            budget.AddChild(new UI.Shares(state.TaxIncome.Select(t=>(t.Key switch{"customs"=>"Customs","tithe"=>"Tithe","guild"=>"Guild dues","cizye"=>"Poll tax","hamaliye"=>"Porterage",_=>t.Key},(double)t.Value))));
        }
        budget.AddChild(Button("Borrow 5,000 akçe from the cash vakıf",()=>Act(new("borrow",Value:5000))));
        budget.AddChild(Button("Repay 5,000 akçe to the vakıf",()=>Act(new("repay",Value:5000))));
        RefreshRevenue();
        RefreshBills();
        RefreshCredit();
    }

    private string regionTab = "Local";
    private string selectedCity = "";

    private void RefreshFair()
    {
        var fairs = state.Fairs;
        var order = fairs.Order ?? Sim.Trade.RegionalFairs.Opportunity(state);
        void Line(string message)
        {
            var label = Text(message, 13);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            market.AddChild(label);
        }
        if (order != null)
        {
            var buyer = state.Cities[order.Buyer];
            var supplier = state.Cities[order.Seller];
            var stock = supplier.Goods[order.Good];
            var name = En(state.Defs.Goods[order.Good].Name);
            Line($"{En(buyer.Name)} fair · {En(supplier.Name)} → {En(buyer.Name)} · {order.Deadline - state.Week} weeks left");
            if (fairs.Order == null)
            {
                Line($"{order.Target} {name} · Local stock {stock.Stock:N1} · {fairs.TransitWeeks(order)} weeks on the road · At most 8 units a week");
                var accept = Button($"Set aside {order.Budget} from the budget of {En(buyer.Name)}", () =>
                    Act(new("fair_accept", order.Buyer, order.Budget, order.Seller)));
                accept.Name = "AcceptFair";
                accept.TooltipText = "Only what the town does not use is sent. Full delivery brings +1 standing, less than half costs 1. Unspent money comes back.";
                market.AddChild(accept);
            }
            else
            {
                Line($"{name} · Delivered {order.Delivered}/{order.Target} · On the road {fairs.InTransit.Sum(x => x.Units)} · Paid {order.Spent}/{order.Budget}");
                if (fairs.Remaining() > 0)
                {
                    var remaining = order.Deadline - state.Week - fairs.TransitWeeks(order);
                    if (remaining * 8 < fairs.Remaining()) Line("A full delivery is no longer possible in the time left.");
                    else if (state.Policies.BannedGoods.Contains(order.Good) || state.Policies.ExportBans.Contains(order.Good))
                        Line("Shipping has stopped because of a ban.");
                    else if (stock.Stock < 1) Line("Waiting for stock left over from local use.");
                }
            }
        }
        if (fairs.Results.LastOrDefault() is { } last)
            Line($"Last fair · {En(state.Cities[last.Buyer].Name)} · Delivered {last.Delivered}/{last.Target} · Returned {last.Budget - last.Spent}");
    }

    private void RefreshRegionalMarkets()
    {
        if (state.Cities.Count == 0) return;
        var cities = new HBoxContainer { Name = "Cities" };
        market.AddChild(cities);
        foreach (var (id, entry) in state.Cities)
        {
            var tab = Button(En(entry.Name), () => { selectedCity = selectedCity == id ? "" : id; Refresh(); });
            tab.Name = $"City_{id}";
            tab.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            tab.ToggleMode = true;
            tab.ButtonPressed = selectedCity == id;
            tab.TooltipText = "Open or close the town's account";
            cities.AddChild(tab);
        }
        RefreshFair();
        if (!state.Cities.TryGetValue(selectedCity, out var city)) return;
        var target = selectedCity;
        void Line(string message, int size = 14)
        {
            var label = Text(message, size);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            market.AddChild(label);
        }
        Line($"{En(city.Name)} · {city.Residents:N0} people", 18);
        Line($"Town treasury {city.Treasury:N0} akçe · Support {city.Support:N0}/100");
        var raw = city.Goods[city.Material];
        var output = city.Goods[city.Product];
        Line($"{En(state.Defs.Goods[city.Material].Name)} · Supplied {raw.Output:N1} · Used {raw.Used:N1} · Stock {raw.Stock:N1}");
        if (city.SupplyInterrupted(state)) Line($"The Persian road is closed · Supply lost {city.ImportedShare * 100:N0}%");
        if (target == "istanbul") Line($"Extra demand left to the bakers by the Izmir quota {state.IstanbulWheatShortfall:N1}");
        if (target == "selanik") Line("Demand for aba cloth rises 20% in winter and falls 20% in summer.");
        Line($"{En(state.Defs.Goods[city.Product].Name)} · {output.Price:N2} akçe · Stock {output.Stock:N1}", 16);
        if (city.History.Count > 1)
            market.AddChild(new Sparkline { Values = city.History.Select(w => w.Price).ToArray(), CustomMinimumSize = new(0, 28) });
        Line($"Made {output.Output:N1} · Sold {output.Sold:N1}/{output.Demand:N1} · Short by {city.Shortfall:N1}");
        Line($"Last {city.History.Count} weeks · Turnover {city.History.Sum(w => w.Sales):N0} · Tax {city.History.Sum(w => w.Taxes):N0}");
        var tabs = new HBoxContainer { Name = "RegionTabs" };
        market.AddChild(tabs);
        foreach (var (key, title) in new[] { ("Local", "Local"), ("Central", "Centre"), ("Trade", "Trade and migration") })
        {
            if (key == "Central" && !state.Features.Politics) continue;
            var tab = Button(title, () => { regionTab = key; Refresh(); });
            tab.Name = key;
            tab.ToggleMode = true;
            tab.ButtonPressed = key == regionTab;
            tab.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            tabs.AddChild(tab);
        }
        var sectionStart = market.GetChildCount();
        void FinishSection(string key)
        {
            var end = market.GetChildCount();
            if (regionTab != key)
                for (var i = sectionStart; i < end; i++) market.GetChild<Control>(i).Hide();
            sectionStart = end;
        }
        Line($"Cost of services {city.LastServiceCost:N0} · Paid {city.LastServicePayment:N0} · Owed {city.ServiceDebt:N0}");
        var rates = new HBoxContainer { Name = "Rates" };
        market.AddChild(rates);
        foreach (var (key, title) in new[] { ("relief", "%2"), ("balanced", "%5"), ("levy", "%8") })
        {
            var rate = Button(title, () => Act(new("city_tax", target, Choice: key)));
            rate.Name = $"Tax_{key}";
            rate.ToggleMode = true;
            rate.ButtonPressed = city.Policy == key;
            rate.Disabled = city.Policy == key || state.GameOver || !state.Features.Politics || city.PolicyUntil > state.Week;
            rate.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            rates.AddChild(rate);
        }
        Line(city.PolicyUntil > state.Week ? $"{city.PolicyUntil - state.Week} weeks until the tax can change again."
            : "High taxes wear down support. The choice binds for 13 weeks.");
        var blocker = Why(city.ExpansionBlocker(state));
        var invest = Button($"Expand production · {city.Expansions}/3", () => Act(new("city_expand", target)));
        invest.Name = "InvestCity";
        invest.Disabled = blocker != null;
        market.AddChild(invest);
        Line(blocker ?? $"{city.ExpansionCost():N0} akçe from the town treasury · supply and capacity +10% in 13 weeks");
        market.AddChild(new HSeparator());
        if (state.Features.Politics)
        {
            FinishSection("Local");
            var council = state.Council;
            Line($"Central treasury · {council.Balance:N0} akçe", 16);
            Line($"This year's tax {city.AssessedTax:N0} · Owed to the centre {city.AccruedHundredths / 100:N0} · Old debt {city.Arrears:N0}");
            if (city.Arrears > 0)
            {
                var pay = Button($"Pay the debt · {Math.Min(city.Arrears, city.Treasury):N0}", () => Act(new("city_repay", target)));
                pay.Disabled = state.GameOver || city.Treasury <= 0;
                market.AddChild(pay);
            }
            var shares = new HBoxContainer { Name = "Shares" };
            market.AddChild(shares);
            foreach (var share in new[] { 10, 20, 30 })
            {
                var choice = Button($"%{share}", () => Act(new("central_share", target, share)));
                choice.Name = $"Share_{share}";
                choice.ToggleMode = true;
                choice.ButtonPressed = city.CentralShare == share;
                choice.Disabled = state.GameOver || choice.ButtonPressed || state.Week < city.ShareLockedUntil ||
                    city.PetitionDeadline > state.Week;
                choice.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                shares.AddChild(choice);
            }
            if (city.PetitionDeadline > state.Week)
            {
                Line($"{city.PetitionDeadline - state.Week} weeks to answer the petition · Raise support to 55 or lower the share. Otherwise you lose 2 standing and collect half for 26 weeks.");
                var compromise = Button("Accept the petition · 20%", () => Act(new("city_concede", target)));
                compromise.Disabled = state.GameOver;
                market.AddChild(compromise);
            }
            else if (city.ResistanceUntil > state.Week)
                Line($"Local resistance · only half of the central share is collected for {city.ResistanceUntil - state.Week} weeks.");
            else if (city.ShareLockedUntil > state.Week)
                Line($"Central share fixed for {city.ShareLockedUntil - state.Week} weeks · Petition threshold {city.DissentWeeks}/13 weeks");
            else Line("The central share stays fixed for a year. A 30% share and support below 50 for 13 weeks lead to a petition.");
            var hold = Why(council.GrantBlocker(state, target));
            var grant = Button("Joint investment · 600 from the centre", () => Act(new("city_grant", target)));
            grant.Name = "CentralGrant";
            grant.Disabled = hold != null;
            if (city.AdvanceDue > 0) Line($"Central advance · {city.AdvanceDue:N0} akçe left · 10% of the weekly tax is collected.");
            if (council.EmergencyOffer(state, target) is > 0 and var amount)
            {
                var advance = Button($"Service advance · {amount:N0}", () => Act(new("city_advance", target, amount)));
                advance.Name = "AdvanceCity";
                advance.TooltipText = "The centre clears the service debt. The town repays it with 10% of its weekly tax.";
                market.AddChild(advance);
            }
            var roadBlock = Why(council.RoadBlocker(state, target));
            var road = Button("Improve the road to Izmir", () => Act(new("city_road", target)));
            road.Name = "RoadCity";
            road.Disabled = roadBlock != null;
            market.AddChild(road);
            Line(city.RoadComplete && !city.RoadOpen() ? "Road upkeep suffers from the service debt."
                : roadBlock ?? "Centre 1,800, town 900 akçe · 26 weeks · Weekly upkeep 5 · Load 30 units, road 1 week shorter.");
            market.AddChild(grant);
            Line(hold ?? $"Local share {city.ExpansionCost() - 600:N0} akçe. Other towns receive no grant for a year.");
            market.AddChild(new HSeparator());
        }
        FinishSection(state.Features.Politics ? "Central" : "Local");
        Line("Trade between towns", 16);
        foreach (var buy in new[] { true, false })
        {
            var direction = buy ? "buy" : "sell";
            var good = En(state.Defs.Goods[buy ? city.Product : city.Material].Name);
            var shipment = state.Network.Shipments.FirstOrDefault(x => x.City == target && x.ToIzmir == buy);
            if (shipment != null)
            {
                var left = shipment.Arrival - state.Week;
                var eta = left > 0 ? $"{left} weeks" : "Waiting for delivery";
                Line($"{shipment.Quantity} {good} → {(buy ? "Izmir" : En(city.Name))} · {eta}");
                continue;
            }
            var quote = state.Network.Quote(state, target, buy);
            if (quote == null)
            {
                Line($"{good} · Check the stock of {(buy ? En(city.Name) : "Izmir")}, the buyer's capacity and the bans.");
                continue;
            }
            var title = buy ? $"Buy for Izmir · −{quote.Price}" : $"Sell from Izmir · +{quote.Price}";
            Line($"{quote.Quantity} {good} · {quote.Arrival - state.Week} weeks");
            var trade = Button(title, () => Act(new("city_trade", target, quote.Price, direction)));
            trade.Name = $"Trade_{direction}";
            trade.Disabled = (buy ? state.Treasury : city.Treasury) < quote.Price;
            trade.TooltipText = trade.Disabled ? "The buyer's treasury is too low." : "Paid at once. The goods enter the store on arrival.";
            market.AddChild(trade);
        }
        if (state.Features.Storage && state.Warehouses.FirstOrDefault(w => w.Id == "state_granary" && w.OwnerId == "state") is { } depot)
        {
            Line("Izmir store", 16);
            double PublicStock(string good) => Math.Max(0, depot.Stock.GetValueOrDefault(good) -
                depot.ProducerLots.Where(l => l.GoodId == good).Sum(l => l.Quantity));
            var material = En(state.Defs.Goods[city.Material].Name);
            var product = En(state.Defs.Goods[city.Product].Name);
            Line($"{material} {PublicStock(city.Material):N1} · {product} {PublicStock(city.Product):N1}");
            if (city.Material is "wool" or "raw_silk")
            {
                var active = state.Network.Replenish.Contains(city.Material);
                var buffer = Button(active ? "Stop buying stock" : $"{material} · Fill up to 40 units",
                    () => Act(new("city_buffer", target, active ? 0 : 1)));
                buffer.Name = "Buffer";
                buffer.TooltipText = "Buys at most 10 units a week on the Izmir market, and starts again when the stock falls.";
                buffer.Disabled = state.GameOver;
                market.AddChild(buffer);
            }
            var releasing = depot.SellOrders.GetValueOrDefault(city.Product) > 0;
            var release = Button(releasing ? $"Stop selling {product}" : $"{product} · Sell 10 a week",
                () => Act(new("warehouse_sell", depot.Id, releasing ? 0 : 10, city.Product)));
            release.Name = "ReleaseGoods";
            release.Disabled = state.GameOver;
            release.TooltipText = "Orders a weekly sale from the store on the Izmir market.";
            market.AddChild(release);
            Line("Supply for 13 weeks", 16);
            if (state.Network.Orders.TryGetValue(target, out var plan))
            {
                Line($"{(plan.ToIzmir ? product : material)} · {plan.Units} units · {plan.Spent}/{plan.Limit} akçe · {plan.Until - state.Week} weeks");
                var stop = Button("Stop the supply", () => Act(new("city_order", target, Choice: "stop")));
                stop.Name = "StopOrder";
                stop.Disabled = state.GameOver;
                market.AddChild(stop);
            }
            else
            {
                Line("The buyer keeps 500 akçe in reserve. Izmir never buys above its own market price nor sells below it.");
                foreach (var buying in new[] { true, false })
                {
                    var row = new HBoxContainer { Name = buying ? "BuyPlan" : "SellPlan" };
                    market.AddChild(row);
                    row.AddChild(Text(buying ? $"Buy {product}" : $"Sell {material}", 13));
                    foreach (var limit in new[] { 500, 1500 })
                    {
                        var planButton = Button($"{limit}", () => Act(new("city_order", target, limit, buying ? "buy" : "sell")));
                        planButton.Name = $"Limit{limit}";
                        planButton.Disabled = state.GameOver;
                        planButton.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                        row.AddChild(planButton);
                    }
                }
            }
            market.AddChild(new HSeparator());
        }
        Line("Settling in Izmir", 16);
        foreach (var district in new[] { "port", "inland" })
        {
            var reason = Why(state.Network.InvitationBlocker(state, target, district));
            var invite = Button($"{En(Sim.Politics.DistrictRelief.Name(district))} · 20 people · −200", () =>
                Act(new("invite_city", target, Choice: district)));
            invite.Name = $"Invite_{district}";
            invite.Disabled = reason != null;
            invite.TooltipText = reason ?? "The Izmir treasury pays for the journey. The next invitation is possible after 26 weeks.";
            market.AddChild(invite);
        }
        string Place(string id) => id == "izmir" ? "Izmir" : En(state.Cities[id].Name);
        foreach (var flow in state.Network.Moves.Where(m => m.From == target || m.To == target).TakeLast(3).Reverse())
            Line($"{Place(flow.From)} → {Place(flow.To)} · {flow.Count} people · {state.Week - flow.Week} weeks ago");
        market.AddChild(new HSeparator());
        FinishSection("Trade");
        Line("Izmir", 16);
    }

    private void RefreshRevenue()
    {
        if (!state.Features.Politics) return;
        void Line(string message)
        {
            var label = Text(message, 14);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            budget.AddChild(label);
        }
        void Offer(string key, string title, PlayerCommand command, bool disabled = false)
        {
            var button = Button(title, () => Act(command));
            button.Name = key;
            button.Disabled = disabled;
            budget.AddChild(button);
        }
        string Party(string id) => En(state.Owners.Single(o => o.Id == id).Name);
        var book = state.Revenue;
        budget.AddChild(new HSeparator());
        budget.AddChild(Text("Tax farm register", 17));
        Line($"Based on the gross income of the last {book.History.Count} weeks. The right to collect is handed over for an advance.");
        foreach (var tax in new[] { "customs", "guild", "tithe" })
        {
            var name = En(Sim.Politics.RevenueBook.Name(tax));
            Line($"{name} · {book.LastYear(tax):N0} akçe");
            var farm = state.TaxFarms.SingleOrDefault(f => f.Tax == tax);
            if (farm == null)
            {
                var bids = book.Bids(state, tax).ToArray();
                if (bids.Length == 0) Line("No suitable bid. The treasury collects.");
                foreach (var bid in bids)
                {
                    Line($"{Party(bid.OwnerId)} · Expected over the term {bid.Estimate:N0} akçe");
                    Offer($"Award_{tax}_{bid.OwnerId}", $"Farm out for {bid.Weeks / 52} years · +{bid.Advance:N0}",
                        new("tax_farm", tax, bid.Advance, bid.OwnerId));
                }
                continue;
            }
            Line($"{Party(farm.OwnerId)} · {farm.ExpiresWeek - state.Week} weeks left\nAdvance {farm.Advance:N0} · Collected {farm.Collected:N0} · Complaints {farm.Grievance:N0}/100");
            Line("Complaints of 50 or more at the end of a 13-week term cost 2 standing. An audit lowers them by 30 and protects for 13 weeks.");
            var remaining = farm.AuditUntil - state.Week;
            const int cost = Sim.Politics.RevenueBook.AuditCost;
            Offer($"Audit_{tax}", remaining > 0 ? $"Under watch · {remaining} weeks" : $"Audit · −{cost}",
                new("audit_farm", tax), remaining > 0 || state.Treasury < cost);
            var refund = Sim.Politics.RevenueBook.Refund(farm, state.Week);
            if (refund > 0)
                Offer($"BuyBack_{tax}", $"Buy back · −{refund:N0}", new("buyback_farm", tax, refund, farm.OwnerId),
                    state.Treasury < refund);
        }
        if (book.Results.Count > 0) budget.AddChild(Text("Closed contracts", 16));
        foreach (var result in book.Results.AsEnumerable().Reverse())
        {
            var net = result.Advance > 0 ? (result.Advance - result.Refund).ToString("N0") : "unknown";
            Line($"{En(Sim.Politics.RevenueBook.Name(result.Tax))} · {Party(result.OwnerId)} · {(result.Refund > 0 ? "Bought back" : "Expired")}\nTreasury net {net} · Collected {result.Collected:N0} · Found {result.Findings}");
        }
    }

    private void RefreshBills()
    {
        if (!state.Features.Trade) return;
        var book = state.Bills;
        void Line(string message)
        {
            var label = Text(message, 14);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            budget.AddChild(label);
        }
        string Party(string id) => En(state.Owners.Single(o => o.Id == id).Name);
        string Port(string id) => En(state.Routes.Single(r => r.Id == id).Name);
        budget.AddChild(new HSeparator());
        budget.AddChild(Text("Export bills", 17));
        Line("The merchant takes an advance while the goods travel. The holder is paid when the bill falls due. If the route closes, payment waits and the creditor takes no new bills.");
        var pending = state.Cargoes.Where(c => c.Payee != "").Sum(c => (long)c.Payment);
        Line($"Under way {pending:N0} · Collected {book.Collected:N0} akçe");
        foreach (var party in state.Owners.Where(o => o.Id is "merchant" or "vakif"))
            Line($"{En(party.Name)} · Advanced {Sim.Trade.BillBook.Outstanding(state, party.Id):N0} · Capacity left {Sim.Trade.BillBook.Capacity(state, party.Id):N0}");
        if (book.TreasuryPaid > 0)
            Line($"Treasury · Paid {book.TreasuryPaid:N0} · Recovered {book.TreasuryRecovered:N0} akçe");
        foreach (var group in book.Frozen.GroupBy(b => (b.Route, b.Holder)))
        {
            var (routeId, holder) = group.Key;
            var name = holder == "state" ? "Treasury" : Party(holder);
            Line($"{Port(routeId)} · {name} · {group.Sum(b => b.Face):N0} akçe held up");
            var price = book.PurchasePrice(state, routeId, holder);
            if (price == 0) continue;
            var buy = Button($"Take over for the treasury · −{price:N0}", () => Act(new("purchase_claim", routeId, price, holder)));
            buy.Name = $"Purchase_{routeId}_{holder}";
            buy.Disabled = state.Treasury < price;
            buy.TooltipText = "The creditor is paid at once. The treasury collects the full bill only when the route opens.";
            budget.AddChild(buy);
        }
        var weekly = book.Registry ? "0,1" : "0,2";
        if (!book.Registry && state.Features.Politics)
        {
            Line($"Bill registry · {book.ClearedRoutes.Count}/2 routes · {book.Collected:N0}/{Sim.Trade.BillBook.RequiredCollections:N0} akçe collected");
            var establish = Button($"Found the registry · −{Sim.Trade.BillBook.RegistryCost:N0}", () => Act(new("bill_registry")));
            establish.Name = "Registry";
            establish.Disabled = !book.CanRegister(state);
            budget.AddChild(establish);
            Line("The registry halves the weekly discount and raises the yearly mandate to 15,000 akçe.");
        }
        else if (book.Registry) Line("Bill registry open · Weekly discount 0.1%");
        Line("If the limit is too low, the bills that fall due first and fit the budget are bought.");
        if (book.Until > state.Week)
            Line($"{Port(book.RouteId)} · {Party(book.Lender)} · {book.Until - state.Week} weeks left · Advanced {book.Advanced:N0}/{book.MandateLimit():N0}");
        else Line($"One route can have a 52-week mandate for automatic advances, up to {book.MandateLimit():N0} akçe.");
        foreach (var route in state.Routes.Where(r => r.DelayWeeks > 0 && r.ExportGoods.Length > 0))
        {
            var shown = false;
            foreach (var lender in new[] { "merchant", "vakif" })
            {
                if (!Sim.Trade.BillBook.Available(state, route, lender)) continue;
                var bid = Sim.Trade.BillBook.Quote(state, route, lender);
                if (bid == null && state.Week < book.Until) continue;
                if (!shown) Line($"{En(route.Name)} · {Party(route.OwnerId)} · {route.DelayWeeks} weeks");
                shown = true;
                if (bid != null)
                {
                    Line($"{bid.Count} bills · Face value {bid.Face:N0} · Discount {bid.Face - bid.Advance:N0}");
                    var sale = Button($"{Party(lender)} · Take {bid.Advance:N0}", () =>
                        Act(new("discount_bills", route.Id, bid.Advance, lender)));
                    sale.Name = $"Discount_{route.Id}_{lender}";
                    budget.AddChild(sale);
                }
                if (state.Week >= book.Until)
                {
                    var mandate = Button($"{Party(lender)} · Give a one-year mandate", () =>
                        Act(new("bill_mandate", route.Id, Choice: lender)));
                    mandate.Name = $"Mandate_{route.Id}_{lender}";
                    mandate.TooltipText = lender == "vakif" ? $"Discount 1% + {weekly}% a week. Portfolio limit 25%."
                        : $"Discount 2% + {weekly}% a week. Portfolio limit 50%.";
                    budget.AddChild(mandate);
                }
            }
        }
    }

    private void RefreshCredit()
    {
        if (!state.Features.Politics || state.CityId != "izmir_1600") return;
        void Line(string message)
        {
            var label = Text(message, 14);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            budget.AddChild(label);
        }
        Sim.Core.Owner Party(string id) => state.Owners.Single(o => o.Id == id);
        string Condition(string id) => id == "vakif"
            ? "The Ulema oppose looser control of the vakıfs."
            : "The merchants oppose customs above 5% and export bans.";

        budget.AddChild(new HSeparator());
        budget.AddChild(Text("Guaranteed bond", 17));
        if (state.Credit is not { } loan)
        {
            Line("The treasury receives 5,000 akçe. The fee is fixed, even if you repay early. Collection is automatic on the due date.");
            Line("Late payment costs 5 standing. The guarantor pays at most 2,500 akçe and recovers it from the treasury.");
            foreach (var id in new[] { "vakif", "merchant" })
            {
                var offer = Sim.Politics.TermCredit.Quote(state, id);
                var lender = Party(id);
                var guarantor = Party(offer.GuarantorId);
                Line($"{En(lender.Name)} · {offer.DueWeek - state.Week} weeks · Guarantor {En(guarantor.Name)}");
                Line($"{Condition(id)} A policy against them lowers their satisfaction target by 12.");
                var sign = Button($"Sign · repay {offer.LenderClaim:N0} akçe", () => Act(new("term_credit", id)));
                sign.Name = "Sign_" + id;
                sign.Disabled = !offer.Funded(state);
                budget.AddChild(sign);
                if (sign.Disabled) Line("The lender or the guarantor is short of cash.");
            }
            return;
        }

        Line(loan.Overdue ? "Overdue · Collected every week" : $"Automatic collection in {loan.DueWeek - state.Week} weeks");
        Line($"Fixed fee {loan.Fee} akçe · Unchanged by early repayment.");
        Line($"Creditor {En(Party(loan.LenderId).Name)} · {loan.LenderClaim} akçe");
        Line($"Guarantor {En(Party(loan.GuarantorId).Name)} · {loan.GuarantorClaim} akçe");
        if (!loan.Overdue) Line(Condition(loan.LenderId));
        foreach (var estate in new[] { "ulema", "tuccarlar" })
        {
            var influence = loan.Influence(estate);
            if (influence <= 0) continue;
            var pressure = loan.Pressure(state, estate);
            Line($"{En(state.Defs.Estates[estate].Name)} · Power +{influence:F1}" +
                (pressure > 0 ? $" · Satisfaction target −{pressure}" : ""));
        }
        var amount = Math.Min(Math.Max(0, state.Treasury), loan.LenderClaim + loan.GuarantorClaim);
        var pay = Button($"Pay {amount} akçe on the bond", () => Act(new("pay_term_credit")));
        pay.Name = "PayTermCredit";
        pay.Disabled = amount == 0;
        budget.AddChild(pay);
    }

    private void RefreshTextiles()
    {
        if (state.CityId != "izmir_1600" || !state.Features.Politics || !state.Features.Storage) return;
        void Line(string message, int size = 14)
        {
            var label = Text(message, size);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            decisions.AddChild(label);
        }
        void Choose(string name, string caption, PlayerCommand command, string? reason = null)
        {
            reason = Why(reason);
            var button = Button(caption, () => Act(command));
            button.Name = name;
            button.Disabled = reason != null;
            button.TooltipText = reason ?? "";
            decisions.AddChild(button);
            if (reason != null) Line(reason, 13);
        }
        decisions.AddChild(new HSeparator());
        Line("Cotton and weaving", 18);
        Line("Cotton → Yarn → Cloth", 16);
        Line("Spinners and weavers work up in the next week what they buy in this one.");
        var farm = Sim.Trade.AmsterdamMarket.FarmProject(state);
        var existing = state.Buildings.FirstOrDefault(b => b.DefId == "cotton_farm");
        if (existing != null)
            Line(existing.ConstructionWeeks > 0 ? $"Cotton field · {existing.ConstructionWeeks} weeks left" : "Cotton field · Harvest in week 26 of the year");
        else if (farm.Slot != null)
            Choose("TextileFarm", $"Cotton field · {farm.Cost:N0}", new("cotton_grant"),
                state.Treasury < farm.Cost ? "The treasury is too low." : null);
        else Line("No suitable plot was found for a cotton field.");
        var store = state.Warehouses.FirstOrDefault(w => w.Id == "state_granary");
        if (store != null)
        {
            var selling = store.SellOrders.GetValueOrDefault("cotton") > 0;
            Line($"{store.Stock.GetValueOrDefault("cotton"):F1} cotton in store · Market price {state.Market["cotton"].Price:F1} akçe");
            Choose("TextileRelease", selling ? "Stop selling cotton" : "Sell 80 cotton a week",
                new("warehouse_sell", store.Id, selling ? 0 : 80, "cotton"));
        }

        foreach (var kind in new[] { "cotton_spinner", "weaver" })
        {
            decisions.AddChild(new HSeparator());
            var def = state.Defs.Buildings[kind];
            Line(En(def.Name), 16);
            var shops = state.Buildings.Where(b => b.DefId == kind).ToArray();
            if (shops.Length == 0)
            {
                var offer = Textiles.Offer(state, kind);
                Line($"{def.BuildWeeks} weeks to build. The treasury pays for the building and 5,000 akçe. The merchant adds 5,000 akçe.");
                Choose("Fund_" + kind, $"Form a partnership · {offer.TreasuryCost:N0}", new("textile_partnership", kind), offer.Refusal);
                continue;
            }
            var input = kind == "weaver" ? "cotton_yarn" : "cotton";
            var output = kind == "weaver" ? "cloth" : "cotton_yarn";
            var active = shops.Where(b => b.ConstructionWeeks == 0).ToArray();
            if (shops.Length > active.Length)
                Line($"Next opening · {shops.Where(b => b.ConstructionWeeks > 0).Min(b => b.ConstructionWeeks)} weeks");
            if (active.Length == 0) continue;
            Line($"{active.Length} workshops · {En(state.Defs.Goods[input].Name)} in stock {active.Sum(b => b.Materials.GetValueOrDefault(input)):F1}");
            Line($"Last output {active.Sum(b => b.Outputs.GetValueOrDefault(output)):F1} · Profit {active.Sum(b => b.Profit):+0;-0;0} akçe");
            if (!state.TextileTraining.TryGetValue(kind, out var progress))
                Choose("Train_" + kind, "Train a master · 1,800 akçe", new("textile_training", kind), Textiles.TrainingBlocker(state, kind));
            else if (progress >= Textiles.RequiredWeeks) Line("Mastery gained · 5% less material");
            else Line($"Training {progress}/13 · Needs production, at least 50% of the hands, wages paid and guild satisfaction of 50.");
        }

        decisions.AddChild(new HSeparator());
        Line("Cloth contracts", 17);
        var order = state.Cloth;
        if (order.LastResult.Length > 0) Line(Why(order.LastResult));
        if (order.Route != "")
        {
            var target = Sim.Trade.ClothOrder.Target(order.Route);
            var transit = Math.Max(0, target - order.Delivered - order.Remaining(state));
            Line($"{(order.Route == "persia" ? "Persia" : "North Africa")} · {order.Deadline - state.Week} weeks left");
            Line($"Delivered {order.Delivered:F1}/{target} · On the road {transit:F1} · Deposit 500 akçe");
            return;
        }
        Line("Delivery within 13 weeks. Success returns the 500 akçe deposit. Falling short costs the deposit and 2 standing.");
        foreach (var route in new[] { "north_africa", "persia" })
        {
            var name = route == "persia" ? "Persia" : "North Africa";
            var r = state.Routes.FirstOrDefault(r => r.Id == route);
            if (r == null) continue;
            Line($"{r.DelayWeeks} weeks on the road · At most +{(route == "persia" ? 3 : 2)} standing");
            Choose("Order_" + route, $"{name} · {Sim.Trade.ClothOrder.Target(route)} cloth", new("cloth_order", route), order.Blocker(state, route));
        }
    }

    private void RefreshCouncil()
    {
        if (state.CityId != "izmir_1600" || !state.Features.Politics) return;
        void Line(string message, int size = 14)
        {
            var label = Text(message, size);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            decisions.AddChild(label);
        }
        void Choice(string id, string title, PlayerCommand command, string? reason)
        {
            reason = Why(reason);
            var button = Button(title, () => Act(command));
            button.Name = id;
            button.Disabled = reason != null;
            button.TooltipText = reason ?? "";
            decisions.AddChild(button);
        }

        decisions.AddChild(new HSeparator());
        if (state.Features.Investment && state.Features.Storage)
        {
            var works = state.Compact;
            Line("City council", 17);
            foreach (var share in works.Shares)
            {
                var source = share.Tax == "tithe" ? "Tithe" : "Customs";
                var partner = state.Owners.Single(o => o.Id == share.Partner);
                var status = share.Closed ? "Closed" : state.Week < share.Opens
                    ? $"Starts in {share.Opens - state.Week} weeks" : $"Last {share.Expires - state.Week} weeks";
                Line($"{En(partner.Name)} · {source} share {share.Paid:F1}/{share.Limit} · {status}");
                if (!share.Closed)
                    Line($"Capital not yet recovered {Math.Max(0, share.Capital - share.Paid):F1} akçe · The same tax cannot be farmed out.");
            }
            if (works.Outcome != "") Line(works.Outcome);
            if (state.Week < works.ConcessionUntil)
                Line($"{(works.Concession == "tithe" ? "Tithe at most 5%" : "Customs at most 3%")} · {works.ConcessionUntil - state.Week} weeks left.");
            foreach (var id in new[] { "grain", "caravan" })
            {
                if (id == "caravan" && !state.Features.Trade) continue;
                var title = En(Sim.Politics.CityCompact.Name(id));
                var cost = Sim.Politics.CityCompact.Cost(id);
                var weeks = id == "grain" ? 13 : 26;
                Line(id == "grain" ? "Grain hall · Wheat and barley lost in the city store −25%."
                    : "Caravanserai · Capacity +5 for each shipment between towns.");
                if (works.Built.Contains(id)) Line("In service");
                else if (works.Building == id) Line($"Building · {works.FinishWeek - state.Week} weeks left.");
                else if (works.Approved == id)
                {
                    Line($"The approval holds for {works.ApprovalUntil - state.Week} more weeks.");
                    if (Sim.Politics.WorksShare.Offer(state) is { } offer)
                    {
                        var partner = state.Owners.Single(o => o.Id == offer.Partner);
                        var source = offer.Tax == "tithe" ? "tithe" : "customs";
                        Line($"The partner pays half of the cost and takes 20% of the {source} for two years after the opening, up to {offer.Limit} akçe.");
                        Line("The partner's influence grows until the capital is repaid. A shortfall creates no debt.");
                        Choice("Partner_" + id, $"Build with {En(partner.Name)} · {cost - offer.Capital} akçe",
                            new("compact_build", id, Choice: offer.Partner),
                            state.Treasury < cost - offer.Capital ? "The treasury is too low." : null);
                    }
                    else Line("No partner was found. Check cash, trust, tax farms and the time left in the campaign.");
                    Choice("Build_" + id, $"Build · {cost:N0} akçe · {weeks} weeks", new("compact_build", id),
                        state.Treasury < cost ? "The treasury is too low." : null);
                }
                else if (works.Project == id)
                {
                    Line($"Support {works.Support(state, id):F1}/100 · 60 needed · Decision in {works.DecisionWeek - state.Week} weeks.");
                    if (state.Week >= works.ConcessionUntil)
                    {
                        Line("You can promise only one tax. The promise binds for 52 weeks even if the vote fails.");
                        foreach (var tax in new[] { "tithe", "customs" })
                        {
                            if (tax == "customs" && !state.Features.Trade) continue;
                            if (works.CanPledge(state, tax))
                            {
                                var projected = works.Support(state, id, tax);
                                var source = tax == "tithe" ? "Tithe" : "Customs";
                                Line($"With a promise on the {source}, expected support {projected:F1}/100 · {(projected >= 60 ? "Likely to pass" : "Not enough yet")}");
                            }
                            Choice("Pledge_" + tax, tax == "tithe" ? "Tithe ceiling 5% · Peasants and guilds +15"
                                : "Customs ceiling 3% · Merchants and consuls +15", new("compact_pledge", tax),
                                state.TaxFarms.Any(f => f.Tax == tax) ? "A tax farm is in force." : null);
                        }
                    }
                }
                else if (works.Project == "" && works.Approved == "" && works.Building == "")
                {
                    Line($"Expected support {works.Support(state, id):F1}/100 · {cost:N0} akçe after approval.");
                    Choice("Compact_" + id, $"{title} · 4 weeks of consultation", new("compact", id),
                        state.Week < works.NextProposal ? $"Wait {works.NextProposal - state.Week} weeks." : null);
                }
            }
            decisions.AddChild(new HSeparator());
        }
        var plan = state.Remittance;
        if (plan.Balance > 0 || state.DeferredRemittance > 0)
        {
            Line("Payment plan with the centre", 17);
            if (plan.Balance > 0)
                Line($"{plan.Balance:N0} akçe in instalments · {plan.Remaining} left. {plan.NextAmount():N0} akçe in {plan.NextWeek - state.Week} weeks.");
            if (state.DeferredRemittance > 0)
            {
                Line($"{state.DeferredRemittance:N0} akçe carried to the end of the year · The new yearly duty is collected separately.");
                var payment = Math.Min(state.DeferredRemittance, state.Treasury);
                if (payment > 500)
                    Choice("PayPart", "Pay 500 akçe", new("pay_deferred", Value: 500), null);
                if (payment > 0)
                    Choice("PayAvailable", $"Pay {payment:N0} akçe now", new("pay_deferred", Value: payment), null);
                var deposit = plan.Deposit(state);
                if (deposit > 0)
                {
                    Line("The rest is taken in four instalments, one every 13 weeks. If one is missed, the rest falls due at the end of the year and standing drops by 5.");
                    Choice("ScheduleRemittance", $"Reschedule · {deposit:N0} akçe down", new("schedule_remittance", Value: deposit),
                        state.Treasury < deposit ? "The treasury cannot cover the down payment." : null);
                }
                else if (plan.EligibleWeek > state.Week) Line($"{plan.EligibleWeek - state.Week} weeks until a new plan.");
                else Line("Rescheduling needs a missed payment, at least 500 akçe of debt, 30 standing and a year since the last plan.");
            }
            decisions.AddChild(new HSeparator());
        }
        Line("Credit record", 17);
        var history = state.CreditHistory;
        foreach (var id in new[] { "vakif", "merchant" })
        {
            var name = id == "vakif" ? "Vakıf" : "Merchants";
            Line($"{name} · Trust {history.Standing(id)}/100 · New bond {history.AnnualRate(state, id) * 100:F1}% a year");
        }
        Line("A bond repaid on time improves the lender's next offer.");
        if (state.Week < history.DisruptionUntil)
        {
            Line($"Payment crisis · {history.DisruptionUntil - state.Week} weeks left. Merchant capacity −20%, Amsterdam −10%.");
            Choice("RestoreTrade", "Give a guarantee · 500 akçe", new("restore_credit"),
                state.Credit != null ? "Repay the bond first." : state.Treasury < 500 ? "The treasury is too low." : null);
        }

        decisions.AddChild(new HSeparator());
        Line("City steward", 17);
        var office = state.Steward;
        if (office.LastResult.Length > 0) Line($"Last term · {Why(office.LastResult)}");
        if (office.Patron == "")
            Line("A one-year post · The chosen estate's satisfaction target +5, the other's −5. With 39 good weeks standing rises by up to 3, otherwise it falls by 3.");
        else
            Line($"{En(state.Defs.Estates[office.Patron].Name)} · Good weeks {office.SuccessfulWeeks}/39 · {office.EndWeek - state.Week} weeks left");
        foreach (var patron in new[] { "loncalar", "tuccarlar" })
        {
            if (office.Patron != "" && office.Patron != patron) continue;
            Line(patron == "loncalar"
                ? "Guilds · Flour output +4%. Meet at least 90% of the demand for bread in both quarters."
                : "Merchants · Sea capacity +8%. Trade at least 75 units a week.");
            if (office.Patron == "")
                Choice("Appoint_" + patron, $"{En(state.Defs.Estates[patron].Name)} · 600 akçe",
                    new("appoint_steward", patron), office.Blocker(state, patron));
        }

        if (!MillingPractice.Available(state)) return;
        decisions.AddChild(new HSeparator());
        Line("Water mills", 17);
        var milling = state.Milling;
        void MillChoice(string action, string title)
        {
            var reason = Why(milling.Blocker(state, action));
            Choice("Mill_" + action, title, new("milling", action), reason);
            if (reason != null) Line(reason);
        }
        if (milling.LearnedWeek == null)
        {
            Line($"Know-how · {milling.Knowledge}/52. Trade with Venice and Amsterdam brings 1 point a week for each route.");
            if (milling.TeacherHired) Line("A master is teaching · +2 points a week");
            else MillChoice("teacher", "Bring a master · 1,200 akçe");
        }
        else if (milling.TrialWeeks < MillingPractice.TrialLength)
        {
            Line($"Trial · {milling.TrialWeeks}/13 weeks of milling. Guild satisfaction must be at least 50 and the wheat supply at least 50%.");
            if (!milling.Testing)
            {
                var wait = milling.LearnedWeek.Value + 52 - state.Week;
                if (wait > 0) Line($"Wait {wait} weeks and the trial costs 1,500 akçe.");
                MillChoice("trial", $"Start the trial · {milling.TrialCost(state):N0} akçe");
            }
        }
        else
        {
            Line($"5% less wheat for the same flour. Weekly upkeep {MillingPractice.WeeklyCost(state)} akçe. If it cannot be paid, the old ways return.");
            if (!milling.Adopted) MillChoice("adopt", "Adopt the method · 3,600 akçe");
            else
            {
                Line($"Last week · Wheat ordered fell by {milling.LastWheatSaved:F1} · Upkeep {milling.LastUpkeep} akçe");
                MillChoice("toggle", milling.Suspended ? "Keep the new method" : "Stop the upkeep");
            }
        }
    }

    private void RefreshPorts()
    {
        if (!state.Features.Trade || state.CityId != "izmir_1600") return;
        void Line(string message)
        {
            var label = Text(message, 14);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            decisions.AddChild(label);
        }
        void ActionButton(string name, string title, PlayerCommand command, string? blocker = null)
        {
            var button = Button(title, () => Act(command));
            button.Name = name;
            button.Disabled = blocker != null;
            button.TooltipText = blocker ?? "";
            decisions.AddChild(button);
        }

        decisions.AddChild(new HSeparator());
        decisions.AddChild(Text("Istanbul · Provisioning", 17));
        var demand = Sim.Trade.IstanbulMarket.Demand(state);
        var bid = Sim.Trade.IstanbulMarket.Price(state);
        var fixedPrice = state.Defs.Rules["istanbul_iase"].FixedPrices["wheat"];
        Line($"Wheat in stock {state.IstanbulWheatStock:F1} · Weekly need {demand:F1}");
        Line($"Last shortfall {state.IstanbulWheatShortfall:F1} · Quota price {fixedPrice:F2} · Free price {bid:F2} akçe");
        var petition = state.Petition;
        if (petition.ArrivalWeek is int arrival)
            Line($"Extra relief is on its way · {Math.Max(0, arrival - state.Week)} weeks to delivery");
        else if (petition.Deadline is int deadline)
        {
            Line($"Extra request · {Sim.Trade.GrainPetition.Quantity} wheat · {deadline - state.Week} weeks left");
            Line("Delivery brings up to +2 standing. A broken promise costs 3. Refusing costs nothing.");
            if (petition.Promised)
            {
                var blocked = Why(petition.Blocker(state));
                ActionButton("ShipRelief", "Send from the public store", new("ship_relief"), blocked);
                if (blocked != null) Line(blocked);
            }
            else
            {
                ActionButton("PledgeRelief", "Promise delivery", new("grain_petition", "accept"));
                ActionButton("DeclineRelief", "Refuse the request", new("grain_petition", "decline"));
            }
        }

        var port = state.Routes.FirstOrDefault(r => r.Id == "amsterdam");
        if (port == null || !state.Features.Politics) return;
        decisions.AddChild(new HSeparator());
        decisions.AddChild(Text("Amsterdam · Cotton", 17));
        var market = state.Amsterdam;
        if (Sim.Trade.TradeSystem.IsOpen(state, port))
        {
            var cotton = state.Market["cotton"];
            var offer = market.Bid(port);
            var net = offer * (1 - port.Freight) - cotton.Price * (1 + Sim.Trade.TradeSystem.CustomsRate(state, port));
            Line($"Stock {market.Cotton:F1} · Weekly need {Sim.Trade.AmsterdamMarket.WeeklyNeed:F0} · Short by {market.Shortfall:F1}");
            Line($"Izmir {cotton.Price:F2} · Amsterdam {offer:F2} · Margin after freight and customs {net:+0.00;-0.00;0} akçe");
            Line($"Commercial trust {market.Trust}/100 · Route capacity {Sim.Trade.TradeSystem.EffectiveCapacity(state, port):F1}");
        }
        else Line(state.Year < port.OpensYear ? $"The route opens in {port.OpensYear}." : "The route is closed for now.");
        var project = Sim.Trade.AmsterdamMarket.FarmProject(state);
        if (project.Slot != null)
        {
            Line($"Merchant's field · {state.Defs.Buildings["cotton_farm"].BuildWeeks} weeks to build. Includes 10,000 akçe of working capital.");
            ActionButton("CottonGrant", $"Support cotton planting · {project.Cost:N0}", new("cotton_grant"),
                state.Treasury < project.Cost ? "The treasury is too low." : null);
        }
        var store = state.Warehouses.FirstOrDefault(w => w.Id == "state_granary");
        if (store != null && state.Features.Storage)
        {
            var selling = store.SellOrders.GetValueOrDefault("cotton") > 0;
            Line($"Izmir store · {store.Stock.GetValueOrDefault("cotton"):F1} cotton. After the harvest it sells to every open market.");
            ActionButton("CottonSale", selling ? "Stop selling cotton" : "Sell 80 cotton a week",
                new("warehouse_sell", store.Id, selling ? 0 : 80, "cotton"));
        }
        var policy = state.Charter.Active(state.Week);
        if (policy != "open")
        {
            var title = policy == "guild" ? "Guilds first" : "Quay concession";
            Line($"{title} · {state.Charter.UntilWeek - state.Week} weeks left");
        }
        else
        {
            Line("A one-year choice · Putting local demand for cotton first raises the guilds' satisfaction target by 6 and lowers the merchants' by 6.");
            ActionButton("GuildPriority", "Protect the local spinners", new("port_charter", "guild"));
            Line("The concession gives the merchants +6 and the guilds −6. Capacity grows by 15–35% with trust. A shortage of cotton lowers trust.");
            var reason = Why(state.Charter.Blocker(state, "dutch"));
            ActionButton("DutchCharter", "Quay concession · 400 akçe", new("port_charter", "dutch"), reason);
            if (reason != null && state.Year >= port.OpensYear) Line(reason);
        }
        decisions.AddChild(new HSeparator());
    }

    private string selectedResidents = "";

    private void RefreshDistricts()
    {
        if (!state.Features.Politics) return;
        decisions.AddChild(Text("People of the quarters", 16));
        foreach (var id in new[] { "port", "inland" })
        {
            var report = Sim.Population.Districts.Census(state, id);
            var name = En(Sim.Politics.DistrictRelief.Name(id));
            decisions.AddChild(Text($"{name} · {report.Residents:N0} people · {report.Workers:N0} workers", 14));
            decisions.AddChild(Text($"Satisfaction {report.Satisfaction:N0}% · Room for newcomers {Math.Max(0, report.Capacity - report.Residents):N0}", 13));
        }
        var groups = state.Pops.Where(p => p.Size > 0).ToList();
        if (groups.Count == 0) return;
        var list = new OptionButton { Name = "Residents", FitToLongestItem = false };
        foreach (var group in groups)
            list.AddItem($"{En(Sim.Politics.DistrictRelief.Name(group.District))} · {En(state.Defs.Professions[group.Profession].Name)} · {En(state.Defs.Millets[group.Millet].Name)} · {group.Size}");
        var move = new Button { Name = "Relocate" };
        var note = Text("", 13);
        note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        note.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        PlayerCommand? order = null;
        void SelectGroup(int index)
        {
            var group = groups[index];
            selectedResidents = group.Id;
            var destination = group.District == "port" ? "inland" : "port";
            var cost = Sim.Population.Districts.Cost(group);
            var reason = Why(Sim.Population.Districts.Blocker(state, group, destination));
            order = new("relocate", group.Id, cost, destination);
            move.Text = $"{En(Sim.Politics.DistrictRelief.Name(destination))} · Move {group.Size} people · −{cost:N0}";
            move.Disabled = reason != null;
            note.Text = reason ?? "The whole group moves, at 2 akçe a head. The next move is possible after 13 weeks.";
        }
        list.ItemSelected += i => SelectGroup((int)i);
        move.Pressed += () => { if (order != null) Act(order); };
        var selected = Math.Max(0, groups.FindIndex(p => p.Id == selectedResidents));
        list.Select(selected);
        SelectGroup(selected);
        decisions.AddChild(list);
        decisions.AddChild(move);
        decisions.AddChild(note);
    }

    private void RefreshRelief()
    {
        if (!state.Features.Politics || !state.Features.Storage) return;
        var relief = state.Relief;
        void Line(string message)
        {
            var label = Text(message, 14);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            decisions.AddChild(label);
        }
        decisions.AddChild(Text("Soup kitchens", 16));
        Line($"Weekly capacity {relief.WeeklyCapacity()} · Successful quarters {relief.ProvenDistricts.Count}/2");
        Line($"Weeks with less than 90% of the bread needed · Port quarter {relief.PortShortage} · Inner quarter {relief.InlandShortage}");
        if (relief.LastResult != "") Line(Why(relief.LastResult));
        if (state.Week < relief.Until)
        {
            var patron = relief.Sponsor == "" ? "Treasury" : En(state.Owners.Single(o => o.Id == relief.Sponsor).Name);
            Line($"{En(Sim.Politics.DistrictRelief.Name(relief.District))} · {patron} · {relief.Until - state.Week} weeks left");
            Line($"Served for {relief.WeeksServed} weeks · Shortage met {relief.Served:N1}/{relief.UnmetBeforeAid:N1}");
        }
        else
        {
            Line("For 13 weeks only public wheat that is neither sold nor promised is used. A sponsor can be found for a quarter that has gone hungry for four weeks.");
            foreach (var district in new[] { "port", "inland" })
            {
                var name = En(Sim.Politics.DistrictRelief.Name(district));
                foreach (var sponsor in new[] { "", "vakif", "merchant" })
                {
                    if (sponsor != "" && (district == "port" ? relief.PortShortage : relief.InlandShortage) < 4) continue;
                    var blocker = Why(relief.Blocker(state, district, sponsor));
                    var source = sponsor switch { "vakif" => "Vakıf", "merchant" => "Merchant", _ => "Treasury" };
                    var cost = Sim.Politics.DistrictRelief.Cost - (sponsor == "" ? 0 : Sim.Politics.DistrictRelief.Contribution);
                    var button = Button($"{name} · {source} · −{cost}", () => Act(new("district_relief", district, Choice: sponsor)));
                    button.Name = $"Kitchen_{district}_{sponsor}";
                    button.Disabled = blocker != null;
                    button.TooltipText = blocker ?? (sponsor == "" ? "The treasury pays for everything."
                        : "The sponsor pays 200 akçe. Their estate gains 200 power for 13 weeks.");
                    decisions.AddChild(button);
                }
            }
        }
        Line("Serving for four weeks and meeting half of the shortage counts as success. Success in both quarters raises capacity to 30. Meeting less than a quarter costs 2 standing.");
    }

    private void RefreshDecisions()
    {
        Clear(decisions);decisions.AddChild(Text("CITY DECISIONS",18));
        RefreshPorts();
        RefreshCouncil();
        RefreshTextiles();
        decisions.AddChild(Text(FormattableString.Invariant($"Public wages owed: {state.PublicPayrollArrears:N0} akçe\nDeferred remittance: {state.DeferredRemittance:N0} akçe\nInspection findings: {state.InspectionFindings} · To repay: {state.InspectionRestitution:N0} akçe\nUnder watch: {Math.Max(0, state.InspectionProbationUntil - state.Week)} weeks"), 13));
        if (state.Week < state.DisasterReliefUntil && state.RemittanceRelief == 0 && !state.PostponeRemittance)
        {
            decisions.AddChild(Button("Ask for half the remittance after a disaster (standing −6)", () => Act(new("remittance_relief", Choice: "reduce"))));
            decisions.AddChild(Button("Defer the remittance for a year after a disaster (standing −6)", () => Act(new("remittance_relief", Choice: "postpone"))));
        }
        if (state.InspectionRestitution > 0)
            decisions.AddChild(Button("Repay the inspection findings from the treasury", () => Act(new("inspection_restitution"))));
        if (state.Week < state.RebuildingUntil)
            decisions.AddChild(Text(FormattableString.Invariant($"Rebuilding: {state.RebuildingWeeklyCost:N0} akçe a week, {state.RebuildingUntil - state.Week} weeks left"), 13));
        decisions.AddChild(Text($"Mode: {(state.Mode=="iron"?"Iron":"Normal")} · Risk of inspection {state.InspectionRisk*100:F1}%\nLast review: {state.StartYear+state.LastReviewWeek/52}",13));
        if(state.Week==0)
        {
            decisions.AddChild(Button("Normal mode",()=>Act(new("mode",Choice:"normal"))));
            decisions.AddChild(Button("Iron mode",()=>Act(new("mode",Choice:"iron"))));
        }
        decisions.AddChild(Text("LAWS AND ENFORCEMENT",18));
        foreach(var r in state.Defs.Rules.Values)
        {
            var id=r.Id;decisions.AddChild(Text(En(r.Name),15));
            var levels=new OptionButton{TooltipText=r.Description};
            foreach(var label in new[]{"Loose","Normal","Strict"})levels.AddItem(label);
            levels.Select(Array.IndexOf(new[]{"lax","normal","strict"},state.Enforcement[id]));
            levels.ItemSelected+=i=>Act(new("enforcement",id,Choice:new[]{"lax","normal","strict"}[(int)i]));
            decisions.AddChild(levels);
        }
        if(state.Defs.Rules.TryGetValue("istanbul_iase",out var quota))
        {
            foreach(var (id,target) in quota.AnnualQuota)decisions.AddChild(Text($"Provisioning, {En(state.Defs.Goods[id].Name)}: {state.Provisioning.GetValueOrDefault(id):F0}/{target:F0}",12));
            if (quota.AnnualQuota.ContainsKey("wheat"))
            {
                var quotaOnly = state.Policies.IstanbulWheatQuotaOnly;
                decisions.AddChild(Text($"Istanbul · Wheat in stock {state.IstanbulWheatStock:F1}",12));
                decisions.AddChild(Text($"Weekly shortfall {state.IstanbulWheatShortfall:F1} · On the way {state.Cargoes.Where(c => c.Export && c.RouteId == "istanbul" && c.GoodId == "wheat").Sum(c => c.Quantity):F1}",12));
                decisions.AddChild(Button(quotaOnly ? "Allow sales above the quota" : "Limit wheat to the quota",
                    () => Act(new("istanbul_quota_only", Value: quotaOnly ? 0 : 1))));
            }
        }
        if (state.CityId == "izmir_1600")
        {
            decisions.AddChild(Text("Izmir · Bread", 14));
            string BreadLine(string name, BreadReport report) => report.Requested > 0
                ? $"{name} · {report.Delivered:F1} / {report.Requested:F1}  ({report.Delivered / report.Requested:P0})"
                : $"{name} · No demand";
            decisions.AddChild(Text(BreadLine("Port quarter", state.PortBread), 12));
            decisions.AddChild(Text(BreadLine("Inner quarter", state.InlandBread), 12));
            var distribution = new OptionButton
            {
                TooltipText = "The first figure is the bread handed out, the second the demand. In a famine at most 25% of the other quarter's lawful share is moved."
            };
            string[] priorities = ["equal", "port", "inland"];
            distribution.AddItem("By demand");
            distribution.AddItem("Port quarter first");
            distribution.AddItem("Inner quarter first");
            distribution.Select(Array.IndexOf(priorities, state.Policies.BreadPriority));
            distribution.ItemSelected += i => Act(new("bread_priority", priorities[(int)i]));
            decisions.AddChild(distribution);
            RefreshDistricts();
            RefreshRelief();
        }
        decisions.AddChild(Text("OPTIONAL GOALS",18));
        foreach(var g in state.Defs.Goals.Values)
        {
            var id=g.Id;
            if(state.CompletedGoals.Contains(id)){decisions.AddChild(Text($"✓ {En(g.Name)}",13));continue;}
            var active=state.ActiveGoals.Contains(id);
            var button=Button($"{(active?"Give up":"Choose")}: {En(g.Name)}",()=>Act(new("goal",id,active?0:1)));
            button.TooltipText=UI.Lexicon.Goals.GetValueOrDefault(id,("",g.Description)).Item2+$"\nReward: {g.TreasuryReward} akçe, {g.ReputationReward} standing";decisions.AddChild(button);
        }
        decisions.AddChild(Text($"Customs {state.Policies.CustomsRate*100:F0}% · Frankish treaty rate fixed\nTithe {state.Policies.TitheRate*100:F0}% · Guild dues {state.Policies.GuildRate*100:F0}%",13));
        decisions.AddChild(Button("Set customs to 5%",()=>Act(new("customs",Value:.05))));
        decisions.AddChild(Button("Set customs to 10%",()=>Act(new("customs",Value:.10))));
        decisions.AddChild(Button("Set the tithe to 5%",()=>Act(new("tithe",Value:.05))));
        decisions.AddChild(Button("Set the tithe to 10%",()=>Act(new("tithe",Value:.10))));
        foreach(var id in new[]{"bread","flour","olive_oil","soap","coffee"})
        {
            var chosen=id;var capped=state.Policies.PriceCaps.ContainsKey(id);var cap=state.Defs.Goods[id].BasePrice*.8;
            var command=new PlayerCommand("price_cap",id,capped?0:cap);
            var button=Button($"{En(state.Defs.Goods[id].Name)}: {(capped?"lift the price cap":$"cap the price at {cap:F1}")}",()=>Act(command));
            button.TooltipText="Hold the pointer over a choice to preview it.";
            button.Unique=true;button.MouseEntered+=()=>{try{var p=CommandHandler.Preview(state,command);button.TooltipText=$"Expected change in price {p.PriceDeltas[chosen]:+0.00;-0.00;0}\nGuilds {p.EstateDeltas["loncalar"]:+0;-0;0} · Peasants {p.EstateDeltas["koyluler"]:+0;-0;0}";}catch(Exception e){button.TooltipText=e.Message;}};
            decisions.AddChild(button);
        }
        var banned=state.Policies.ExportBans.Contains("wheat");
        decisions.AddChild(Button(banned?"Allow wheat exports":"Ban wheat exports",()=>Act(new("export_ban","wheat",banned?0:1))));
        foreach(var w in state.Warehouses)
        {
            decisions.AddChild(Text($"Store · {w.Stock.Values.Sum():N0} / {w.Capacity:N0}",15));
            foreach(var (id,qty) in w.Stock)decisions.AddChild(Text($"{En(state.Defs.Goods[id].Name)}: {qty:N0}",12));
            var wid=w.Id;
            if (w.GrainUpgradeWeek is int ready)
                decisions.AddChild(Text(ready > state.Week
                    ? $"The store is being rebuilt · {ready - state.Week} weeks left"
                    : "Wheat and barley losses are halved", 14));
            decisions.AddChild(Button("Open the store (weekly grain)",()=>{Act(new("warehouse_sell",wid,1200,"wheat"));Act(new("warehouse_sell",wid,800,"barley"));}));
            decisions.AddChild(Button("Close the store",()=>{Act(new("warehouse_sell",wid,0,"wheat"));Act(new("warehouse_sell",wid,0,"barley"));}));
            decisions.AddChild(Button("Stock up on wheat (100 / week)",()=>Act(new("warehouse_buy",wid,100,"wheat"))));
        }
        decisions.AddChild(Text("BUILDING PETITIONS",18));
        if(state.Applications.Count==0)decisions.AddChild(Text("No petitions yet.",13));
        foreach(var a in state.Applications)
        {
            var id=a.Id;decisions.AddChild(Text($"{En(state.Defs.Buildings[a.BuildingId].Name)}\n{En(state.Owners.First(o=>o.Id==a.OwnerId).Name)}\nCost {a.Cost:N0} · Expected profit {a.ExpectedProfit:F0}",13));
            decisions.AddChild(Button("Grant the permit",()=>Act(new("permit",id,Choice:"approve"))));
            decisions.AddChild(Button("Grant it with a year free of tax",()=>Act(new("permit",id,Choice:"conditional"))));
            decisions.AddChild(Button("Refuse",()=>Act(new("permit",id,Choice:"reject"))));
        }
    }

    private void RefreshDetail()
    {
        Clear(detail);detail.AddChild(Text("CITY RECORDS",18));
        var slot=state.Defs.Slots.First(sl=>sl.Id==selection);
        var b=state.Buildings.FirstOrDefault(b=>b.SlotId==selection);
        if(b is null)
        {
            detail.AddChild(Text($"{En(slot.Name)}\nKind of plot: {slot.Type}"));
            foreach(var d in state.Defs.Buildings.Values.Where(d=>d.PublicWorks&&d.SlotTypes.Contains(slot.Type)))
            {var id=d.Id;detail.AddChild(Button($"Build {En(d.Name)} · {InvestmentSystem.ConstructionCost(state,d):N0}",()=>Act(new("public_build",id,Choice:slot.Id))));}
        }
        else
        {
            var d=state.Defs.Buildings[b.DefId];
            detail.AddChild(Text(En(d.Name),20));detail.AddChild(Text($"Owner: {En(state.Owners.First(o=>o.Id==b.OwnerId).Name)}\nLevel {b.Level} · Hands {b.Occupancy*100:F0}%\nProfit {b.Profit:N0} akçe a week\nWage {b.Wage:F1} akçe per worker\nCash {b.Cash:N0} akçe\nBuilding: {b.ConstructionWeeks} weeks",13));
            foreach(var (job,count) in b.Employment)detail.AddChild(Text($"{En(state.Defs.Professions[job].Name)}: {count:F1}",12));
            foreach(var method in d.ProductionMethods){var id=method;detail.AddChild(Button(En(state.Defs.Methods[id].Name),()=>Act(new("method",b.Id,Choice:id))));}
        }
        detail.AddChild(new HSeparator());detail.AddChild(Text(En(state.Defs.Goods[selectedGood].Name),18));
        var m=state.Market[selectedGood];detail.AddChild(Text($"Price {m.Price:F2} · Free price {m.FreePrice:F2}\nSupply {m.Sell:F0} · Demand {m.Buy:F0}\nBlack market {m.BlackMarket:F1}",13));
        detail.AddChild(new HSeparator());detail.AddChild(Text("PEOPLE",18));
        foreach(var p in state.Pops)
        {
            var label=Text($"{En(state.Defs.Professions[p.Profession].Name)} · {En(state.Defs.Millets[p.Millet].Name)}\n{p.Size} people · wealth {p.Wealth} · satisfaction {p.Satisfaction:F0}",12);label.AutowrapMode=TextServer.AutowrapMode.WordSmart;detail.AddChild(label);
        }
        detail.AddChild(new HSeparator());detail.AddChild(Text("ESTATES",18));
        foreach(var e in state.Estates.Values)detail.AddChild(Text($"{En(state.Defs.Estates[e.Id].Name)}\nPower {e.Power:N0} · Satisfaction {e.Satisfaction:F0}",12));
        detail.AddChild(new HSeparator());detail.AddChild(Text("FOREIGN MARKETS",18));
        foreach(var r in state.Routes)
        {
            var label=Text($"{En(r.Name)} · {(Sim.Trade.TradeSystem.IsOpen(state,r)?"Open":"Closed")}\nVolume {r.SettledVolumes.Values.Sum(Math.Abs):F1} · {r.DelayWeeks} weeks on the way",12);label.AutowrapMode=TextServer.AutowrapMode.WordSmart;detail.AddChild(label);
        }
        detail.AddChild(Text($"Loads on the road: {state.Cargoes.Count}",12));
    }

    private void ShowEnding()
    {
        if(ending is not null){RemoveChild(ending);ending.QueueFree();ending=null;}
        if(!state.GameOver||state.FinalScore is null)return;
        ending=new PanelContainer{ZIndex=30,Position=new(380,170),CustomMinimumSize=new(840,560)};AddChild(ending);
        var box=new VBoxContainer();ending.AddChild(box);var score=state.FinalScore;
        box.AddChild(Text(state.Dismissed?"THE TERM HAS ENDED":"1700 · THE STORY OF THE CITY",24));
        var fall=state.Dismissed?FallText():"";
        var story=Text(UI.Notices.English(state,state.EndReason)+"\n\n"+$"{UI.Lexicon.City(state.CityId).Name} has {state.Population:N0} people in the year {state.Year}. You governed it for {state.Year-state.StartYear} years."+(fall==""?"":"\n\n"+fall));story.AutowrapMode=TextServer.AutowrapMode.WordSmart;story.CustomMinimumSize=new(720,90);box.AddChild(story);
        box.AddChild(Text($"Score {score.Total:N0}\nPopulation {score.Population:N0} · Total wealth {score.TotalWealth:N0}\nTrade {score.TradeVolume:N0} · Standing {score.Reputation:F0} · Goal points {score.GoalPoints}",18));
        box.AddChild(Text("Population by year",13));box.AddChild(new Sparkline{Values=state.AnnualHistory.Select(h=>(double)h.Population).ToArray(),CustomMinimumSize=new(0,65)});
        box.AddChild(Text("Standing by year",13));box.AddChild(new Sparkline{Values=state.AnnualHistory.Select(h=>h.Reputation).ToArray(),CustomMinimumSize=new(0,55)});
        if(state.Dismissed&&state.Mode=="normal")box.AddChild(Button("Load from the last review",()=>Act(new("restore_review"))));
        if(state.PeriodFinished&&!state.Dismissed)box.AddChild(Button("Continue freely after 1700",()=>Act(new("free_play"))));
    }

    private void AddGranaryOptions(VBoxContainer box)
    {
        if (GranaryRelief.Available(state) is not { } warehouse) return;
        var stock = warehouse.Stock.GetValueOrDefault("wheat");
        var quota = state.Defs.Rules["istanbul_iase"].AnnualQuota["wheat"];
        var remaining = Math.Max(0, quota - state.Provisioning.GetValueOrDefault("wheat"));
        box.AddChild(new HSeparator());
        box.AddChild(Text($"Wheat in store {stock:N0} · Istanbul quota left {remaining:N0}", 14));
        box.AddChild(Text($"Relief and lasting repairs · {GranaryRelief.Cost(state):N0} akçe", 17));
        box.AddChild(Text($"After {GranaryRelief.BuildWeeks} weeks, wheat and barley losses are halved.", 14));
        void Offer(string source, string label)
        {
            var button = Button(label, () => Act(new("granary_relief", source)));
            button.Name = "Relief_" + source;
            button.Disabled = !GranaryRelief.CanPay(state, source);
            if (button.Disabled) button.TooltipText = "Not enough cash in the treasury, with the lender or the guarantor.";
            box.AddChild(button);
        }
        Offer("treasury", "Pay from the treasury");
        if (!state.Features.Politics) return;
        if (state.Credit != null)
        {
            box.AddChild(Text("Close the open bond before taking new credit.", 14));
            return;
        }
        foreach (var id in new[] { "vakif", "merchant" })
        {
            var quote = Sim.Politics.TermCredit.Quote(state, id);
            var name = id == "vakif" ? "Vakıf" : "Merchants";
            Offer(id, $"{name} · {quote.DueWeek - state.Week} weeks · {quote.LenderClaim:N0} akçe");
        }
        box.AddChild(Text("A vakıf loan strengthens the ulema, a merchant loan the merchants.", 14));
        box.AddChild(Text("Late payment costs 5 standing. What the guarantor pays remains a debt.", 14));
    }

}
