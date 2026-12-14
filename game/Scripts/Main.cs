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
    private readonly TickRunner runner = new();
    private Label top = null!, status = null!, estates = null!;
    private VBoxContainer market = null!, budget = null!, decisions = null!, detail = null!;
    private CityView city = null!;
    private PanelContainer? crisis;
    private PanelContainer? ending;
    private string selection = "slot_0", selectedGood = "bread";
    private WeekClock weekClock = new(1);
    private int speed = 1;
    private bool smoke;
    private int smokeFrame;

    public override void _Ready()
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        try
        {
            var root = ProjectSettings.GlobalizePath("res://../data");
            if (!System.IO.Directory.Exists(root)) root=System.IO.Path.Combine(AppContext.BaseDirectory,"data");
            state=SimState.Create(Definitions.Load(root));
            smoke=OS.GetCmdlineUserArgs().Contains("--smoke-test");
            if (OS.GetCmdlineUserArgs().Contains("--pace-trial")) weekClock = new WeekClock(6);
            Build(); Refresh();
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
        bool running = GetWindow().HasFocus() && !state.Paused && !state.GameOver
            && state.PendingEvent is null;
        if (weekClock.Step(delta, speed, running) && runner.Advance(state)) Refresh();
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if(e is not InputEventKey {Pressed:true,Echo:false} key) return;
        if(key.Keycode==Key.Space) Act(new("pause",Value:state.Paused?0:1));
        if(key.Keycode==Key.F5) Save();
        if(key.Keycode==Key.F9) Load();
    }

    private void Build()
    {
        var theme=new Theme();
        theme.DefaultFontSize=14;
        theme.SetColor("font_color","Label",new("e3d9bd"));
        foreach(var type in new[]{"PanelContainer","TabContainer"}) theme.SetStylebox("panel",type,Box("16272b"));
        theme.SetStylebox("normal","Button",Box("263c40"));
        theme.SetStylebox("hover","Button",Box("3c5658"));
        theme.SetStylebox("pressed","Button",Box("6b5b37"));
        theme.SetStylebox("tab_selected","TabContainer",Box("3d4d45"));
        theme.SetStylebox("tab_unselected","TabContainer",Box("1d3034"));
        theme.SetColor("font_color","Button",new("eee4cb"));
        Theme=theme;
        var bg=new ColorRect{Color=new("0e1c20"),MouseFilter=MouseFilterEnum.Ignore}; bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);AddChild(bg);
        var margin=new MarginContainer();margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach(var side in new[]{"left","right","top","bottom"}) margin.AddThemeConstantOverride("margin_"+side,16);
        AddChild(margin);
        var root=new VBoxContainer();root.AddThemeConstantOverride("separation",12);margin.AddChild(root);
        var header=new HBoxContainer();root.AddChild(header);
        var title=Text("İZMİR 1600",28);title.AddThemeColorOverride("font_color",new("d8bd80"));header.AddChild(title);
        header.AddChild(new Control{SizeFlagsHorizontal=SizeFlags.ExpandFill});
        header.AddChild(Button("Kaydet · F5",Save));header.AddChild(Button("Yükle · F9",Load));
        var bar=new HBoxContainer();root.AddChild(bar);top=Text("");top.SizeFlagsHorizontal=SizeFlags.ExpandFill;bar.AddChild(top);
        bar.AddChild(Button("Ⅱ",()=>Act(new("pause",Value:1))));
        foreach(var value in new[]{1,2,4}){var chosen=value;bar.AddChild(Button($"{value}×",()=>{speed=chosen;Act(new("pause",Value:0));}));}
        estates=Text("");root.AddChild(estates);
        var body=new HBoxContainer{SizeFlagsVertical=SizeFlags.ExpandFill};body.AddThemeConstantOverride("separation",12);root.AddChild(body);
        var tabs=new TabContainer{CustomMinimumSize=new(355,0)};body.AddChild(tabs);
        market=Tab(tabs,"Pazar");budget=Tab(tabs,"Bütçe");decisions=Tab(tabs,"Kararlar");
        var middle=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};body.AddChild(middle);
        var cityHeader=new HBoxContainer();middle.AddChild(cityHeader);cityHeader.AddChild(Text("ŞEHİR DEFTERİ",18));
        var layers=new OptionButton();foreach(var layer in new[]{"Şehir","Fiyat","Millet","Memnuniyet","Mülkiyet"})layers.AddItem(layer);
        layers.SizeFlagsHorizontal=SizeFlags.ExpandFill;cityHeader.AddChild(layers);
        layers.ItemSelected+=i=>{city.Overlay=layers.GetItemText((int)i);city.QueueRedraw();};
        city=new CityView{State=state,SizeFlagsHorizontal=SizeFlags.ExpandFill,SizeFlagsVertical=SizeFlags.ExpandFill,CustomMinimumSize=new(400,450)};
        city.Selected=id=>{selection=id;RefreshDetail();};middle.AddChild(city);
        middle.AddChild(Text("Şehrin geleceğini vergi, narh ve imar izinleriyle şekillendir.",13));
        var right=new PanelContainer{CustomMinimumSize=new(280,0)};body.AddChild(right);
        var scroll=new ScrollContainer{HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};right.AddChild(scroll);
        detail=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};scroll.AddChild(detail);
        status=Text("");status.AutowrapMode=TextServer.AutowrapMode.WordSmart;root.AddChild(status);
    }

    private static StyleBoxFlat Box(string color)=>new(){BgColor=new(color),BorderColor=new("59604a"),BorderWidthBottom=1,BorderWidthTop=1,BorderWidthLeft=1,BorderWidthRight=1,ContentMarginLeft=10,ContentMarginRight=10,ContentMarginTop=8,ContentMarginBottom=8};
    private static Label Text(string text,int size=14){var label=new Label{Text=text};label.AddThemeFontSizeOverride("font_size",size);return label;}
    private static Button Button(string text,Action clicked){var button=new Button{Text=text};button.Pressed+=clicked;return button;}
    private static VBoxContainer Tab(TabContainer tabs,string name)
    {
        var scroll=new ScrollContainer{Name=name,HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};tabs.AddChild(scroll);
        var box=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};box.AddThemeConstantOverride("separation",8);scroll.AddChild(box);return box;
    }
    private static void Clear(Node node){foreach(var child in node.GetChildren()){node.RemoveChild(child);child.QueueFree();}}
    private void Act(PlayerCommand c)
    {
        try
        {
            CommandHandler.Execute(state,c);
            if (c.Type == "restore_review") weekClock.Reset();
            Refresh();
        }
        catch(Exception e){status.Text=e.Message;}
    }
    private void Save(){try{SaveGame.Write(state,ProjectSettings.GlobalizePath("user://izmir-save.json"));status.Text="Şehir defteri kaydedildi.";}catch(Exception e){status.Text=e.Message;}}
    private void Load(){try{state=SaveGame.Read(state.Defs,ProjectSettings.GlobalizePath("user://izmir-save.json"));weekClock.Reset();CommandHandler.Execute(state,new("pause",Value:1));Refresh();}catch(Exception e){status.Text=e.Message;}}

    private void Refresh()
    {
        var season=new Dictionary<string,string>{{"winter","Kış"},{"spring","İlkbahar"},{"summer","Yaz"},{"autumn","Sonbahar"}};
        top.Text=$"{state.DateLabel} · {season[state.Season]}     Hazine {state.Treasury:N0} ({state.TreasuryDelta:+0;-0;0})     Nüfus {state.Population:N0}     İtibar {state.Reputation:F0}     Akçe %{state.CurrencyValue*100:F0}    {(state.Paused?"DURAKLATILDI":"")}";
        estates.Text=string.Join("     ·     ",state.Estates.Select(e=>$"{state.Defs.Estates[e.Key].Name} {e.Value.Satisfaction:F0}"));
        Clear(market);
        RefreshRegionalMarkets();
        market.AddChild(Text("HAFTALIK PAZAR",18));market.AddChild(Text("Mal                         Fiyat     Arz / Talep",12));
        foreach(var (id,m) in state.Market.Where(m=>m.Value.Buy>0||m.Value.Sell>0||new[]{"wheat","barley","flour","bread","fish","olive_oil"}.Contains(m.Key)))
        {
            var chosen=id;var row=Button($"{state.Defs.Goods[id].Name,-17} {m.Price,6:F1}    {m.Sell:F0}/{m.Buy:F0}",()=>{selectedGood=chosen;RefreshDetail();});
            row.Alignment=HorizontalAlignment.Left;market.AddChild(row);
            var line=new Sparkline{Values=m.History.ToArray(),CustomMinimumSize=new(0,22)};market.AddChild(line);
        }
        Clear(budget);budget.AddChild(Text("HAZİNE DEFTERİ",18));
        budget.AddChild(Text($"Mevcut: {state.Treasury:N0} akçe\nHaftalık fark: {state.TreasuryDelta:+0;-0;0}\nToplam borç: {state.TotalDebt:N0} akçe\nYıllık irsaliye: {state.Policies.AnnualRemittance:N0}\nÖdenmeyen irsaliye: {state.MissedRemittances}"));
        foreach(var (tax,income) in state.TaxIncome)budget.AddChild(Text($"{tax}: {income:N1} akçe"));
        budget.AddChild(Button("Para vakfından 5.000 akçe borç al",()=>Act(new("borrow",Value:5000))));
        budget.AddChild(Button("Vakıf borcuna 5.000 akçe öde",()=>Act(new("repay",Value:5000))));
        RefreshRevenue();
        RefreshBills();
        RefreshCredit();
        RefreshDecisions();RefreshDetail();city.State=state;city.QueueRedraw();
        status.Text=state.GameOver?state.EndReason:state.Notifications.LastOrDefault()??"Şehir sakin. Zamanı başlatmak için 1× düğmesine basın. Space: duraklat.";
        ShowCrisis();
        ShowEnding();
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
            var name = state.Defs.Goods[order.Good].Name;
            Line($"{buyer.Name} panayırı · {supplier.Name} → {buyer.Name} · {order.Deadline - state.Week} hafta kaldı");
            if (fairs.Order == null)
            {
                Line($"{order.Target} {name} · Yerel stok {stock.Stock:N1} · Yol {fairs.TransitWeeks(order)} hafta · Haftada en çok 8 birim");
                var accept = Button($"{buyer.Name} bütçesinden {order.Budget} ayır", () =>
                    Act(new("fair_accept", order.Buyer, order.Budget, order.Seller)));
                accept.Name = "AcceptFair";
                accept.TooltipText = "Yerel tüketimden kalan mal gönderilir. Tam teslim +1 itibar, yarıdan az teslim −1 itibar. Artan para geri döner.";
                market.AddChild(accept);
            }
            else
            {
                Line($"{name} · Teslim {order.Delivered}/{order.Target} · Yolda {fairs.InTransit.Sum(x => x.Units)} · Ödenen {order.Spent}/{order.Budget}");
                if (fairs.Remaining() > 0)
                {
                    var remaining = order.Deadline - state.Week - fairs.TransitWeeks(order);
                    if (remaining * 8 < fairs.Remaining()) Line("Kalan sürede tam teslim mümkün değil.");
                    else if (state.Policies.BannedGoods.Contains(order.Good) || state.Policies.ExportBans.Contains(order.Good))
                        Line("Yasak nedeniyle sevkiyat durdu.");
                    else if (stock.Stock < 1) Line("Yerel tüketim sonrası stok bekleniyor.");
                }
            }
        }
        if (fairs.Results.LastOrDefault() is { } last)
            Line($"Son panayır · {state.Cities[last.Buyer].Name} · Teslim {last.Delivered}/{last.Target} · İade {last.Budget - last.Spent}");
    }

    private void RefreshRegionalMarkets()
    {
        if (state.Cities.Count == 0) return;
        var cities = new HBoxContainer { Name = "Cities" };
        market.AddChild(cities);
        foreach (var (id, entry) in state.Cities)
        {
            var tab = Button(entry.Name, () => { selectedCity = selectedCity == id ? "" : id; Refresh(); });
            tab.Name = $"City_{id}";
            tab.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            tab.ToggleMode = true;
            tab.ButtonPressed = selectedCity == id;
            tab.TooltipText = "Şehir hesabını aç veya kapat";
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
        Line($"{city.Name} · {city.Residents:N0} kişi", 18);
        Line($"Yerel hazine {city.Treasury:N0} akçe · Destek {city.Support:N0}/100");
        var raw = city.Goods[city.Material];
        var output = city.Goods[city.Product];
        Line($"{state.Defs.Goods[city.Material].Name} · Tedarik {raw.Output:N1} · Kullanım {raw.Used:N1} · Stok {raw.Stock:N1}");
        if (city.SupplyInterrupted(state)) Line($"İran hattı kapalı · Tedarik kaybı %{city.ImportedShare * 100:N0}");
        if (target == "istanbul") Line($"İzmir kotasından yerel fırınlara kalan ek talep {state.IstanbulWheatShortfall:N1}");
        if (target == "selanik") Line("Aba talebi kışın %20 artar, yazın %20 azalır.");
        Line($"{state.Defs.Goods[city.Product].Name} · {output.Price:N2} akçe · Stok {output.Stock:N1}", 16);
        if (city.History.Count > 1)
            market.AddChild(new Sparkline { Values = city.History.Select(w => w.Price).ToArray(), CustomMinimumSize = new(0, 28) });
        Line($"Üretim {output.Output:N1} · Satış {output.Sold:N1}/{output.Demand:N1} · Açık {city.Shortfall:N1}");
        Line($"Son {city.History.Count} hafta · Ciro {city.History.Sum(w => w.Sales):N0} · Vergi {city.History.Sum(w => w.Taxes):N0}");
        var tabs = new HBoxContainer { Name = "RegionTabs" };
        market.AddChild(tabs);
        foreach (var (key, title) in new[] { ("Local", "Yerel"), ("Central", "Merkez"), ("Trade", "Ticaret ve göç") })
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
        Line($"Hizmet gideri {city.LastServiceCost:N0} · Ödenen {city.LastServicePayment:N0} · Borç {city.ServiceDebt:N0}");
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
        Line(city.PolicyUntil > state.Week ? $"Vergi değişikliği için {city.PolicyUntil - state.Week} hafta kaldı."
            : "Yüksek vergi desteği azaltır. Karar 13 hafta bağlayıcıdır.");
        var blocker = city.ExpansionBlocker(state);
        var invest = Button($"Üretimi genişlet · {city.Expansions}/3", () => Act(new("city_expand", target)));
        invest.Name = "InvestCity";
        invest.Disabled = blocker != null;
        market.AddChild(invest);
        Line(blocker ?? $"Yerel hazineden {city.ExpansionCost():N0} akçe · 13 haftada tedarik ve kapasite +%10");
        market.AddChild(new HSeparator());
        if (state.Features.Politics)
        {
            FinishSection("Local");
            var council = state.Council;
            Line($"Merkez hazinesi · {council.Balance:N0} akçe", 16);
            Line($"Yılın vergi geliri {city.AssessedTax:N0} · Merkez alacağı {city.AccruedHundredths / 100:N0} · Eski borç {city.Arrears:N0}");
            if (city.Arrears > 0)
            {
                var pay = Button($"Borcu öde · {Math.Min(city.Arrears, city.Treasury):N0}", () => Act(new("city_repay", target)));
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
                Line($"İtiraz için {city.PetitionDeadline - state.Week} hafta · Desteği 55’e çıkar veya payı düşür. Aksi halde 2 itibar kaybı ve 26 hafta yarım tahsilat.");
                var compromise = Button("İtirazı kabul et · %20", () => Act(new("city_concede", target)));
                compromise.Disabled = state.GameOver;
                market.AddChild(compromise);
            }
            else if (city.ResistanceUntil > state.Week)
                Line($"Yerel direniş · {city.ResistanceUntil - state.Week} hafta boyunca merkez payının yarısı tahsil edilir.");
            else if (city.ShareLockedUntil > state.Week)
                Line($"Merkez payı {city.ShareLockedUntil - state.Week} hafta sabit · İtiraz eşiği {city.DissentWeeks}/13 hafta");
            else Line("Merkez payı bir yıl sabit kalır. %30 pay ve 13 hafta boyunca 50 altında destek itiraz doğurur.");
            var hold = council.GrantBlocker(state, target);
            var grant = Button("Ortak yatırım · Merkezden 600", () => Act(new("city_grant", target)));
            grant.Name = "CentralGrant";
            grant.Disabled = hold != null;
            if (city.AdvanceDue > 0) Line($"Merkez avansı · Kalan {city.AdvanceDue:N0} akçe · Haftalık verginin %10’u tahsil edilir.");
            if (council.EmergencyOffer(state, target) is > 0 and var amount)
            {
                var advance = Button($"Hizmet avansı · {amount:N0}", () => Act(new("city_advance", target, amount)));
                advance.Name = "AdvanceCity";
                advance.TooltipText = "Merkez hizmet borcunu kapatır. Şehir haftalık vergisinin %10’u ile geri öder.";
                market.AddChild(advance);
            }
            var roadBlock = council.RoadBlocker(state, target);
            var road = Button("İzmir yolunu iyileştir", () => Act(new("city_road", target)));
            road.Name = "RoadCity";
            road.Disabled = roadBlock != null;
            market.AddChild(road);
            Line(city.RoadComplete && !city.RoadOpen() ? "Yol bakımı hizmet borcu yüzünden aksıyor."
                : roadBlock ?? "Merkez 1.800, şehir 900 akçe · 26 hafta · Haftalık bakım 5 · Yük 30 birim, yol 1 hafta kısalır.");
            market.AddChild(grant);
            Line(hold ?? $"Yerel katkı {city.ExpansionCost() - 600:N0} akçe. Diğer şehirler bir yıl ödenek alamaz.");
            market.AddChild(new HSeparator());
        }
        FinishSection(state.Features.Politics ? "Central" : "Local");
        Line("Şehirler arası ticaret", 16);
        foreach (var buy in new[] { true, false })
        {
            var direction = buy ? "buy" : "sell";
            var good = state.Defs.Goods[buy ? city.Product : city.Material].Name;
            var shipment = state.Network.Shipments.FirstOrDefault(x => x.City == target && x.ToIzmir == buy);
            if (shipment != null)
            {
                var left = shipment.Arrival - state.Week;
                var eta = left > 0 ? $"{left} hafta" : "Teslimat bekliyor";
                Line($"{shipment.Quantity} {good} → {(buy ? "İzmir" : city.Name)} · {eta}");
                continue;
            }
            var quote = state.Network.Quote(state, target, buy);
            if (quote == null)
            {
                Line($"{good} · {(buy ? city.Name : "İzmir")} stoklarını, alıcı kapasitesini ve yasakları kontrol et.");
                continue;
            }
            var title = buy ? $"İzmir’e al · −{quote.Price}" : $"İzmir’den sat · +{quote.Price}";
            Line($"{quote.Quantity} {good} · {quote.Arrival - state.Week} hafta");
            var trade = Button(title, () => Act(new("city_trade", target, quote.Price, direction)));
            trade.Name = $"Trade_{direction}";
            trade.Disabled = (buy ? state.Treasury : city.Treasury) < quote.Price;
            trade.TooltipText = trade.Disabled ? "Alıcının hazinesi yetersiz." : "Bedel hemen ödenir. Mal varışta ambara girer.";
            market.AddChild(trade);
        }
        if (state.Features.Storage && state.Warehouses.FirstOrDefault(w => w.Id == "state_granary" && w.OwnerId == "state") is { } depot)
        {
            Line("İzmir ambarı", 16);
            double PublicStock(string good) => Math.Max(0, depot.Stock.GetValueOrDefault(good) -
                depot.ProducerLots.Where(l => l.GoodId == good).Sum(l => l.Quantity));
            var material = state.Defs.Goods[city.Material].Name;
            var product = state.Defs.Goods[city.Product].Name;
            Line($"{material} {PublicStock(city.Material):N1} · {product} {PublicStock(city.Product):N1}");
            if (city.Material is "wool" or "raw_silk")
            {
                var active = state.Network.Replenish.Contains(city.Material);
                var buffer = Button(active ? "Stok alımını durdur" : $"{material} · 40 birime tamamla",
                    () => Act(new("city_buffer", target, active ? 0 : 1)));
                buffer.Name = "Buffer";
                buffer.TooltipText = "İzmir pazarından haftada en fazla 10 birim alır. Stok azaldığında yeniden başlar.";
                buffer.Disabled = state.GameOver;
                market.AddChild(buffer);
            }
            var releasing = depot.SellOrders.GetValueOrDefault(city.Product) > 0;
            var release = Button(releasing ? $"{product} satışını durdur" : $"{product} · Haftada 10 sat",
                () => Act(new("warehouse_sell", depot.Id, releasing ? 0 : 10, city.Product)));
            release.Name = "ReleaseGoods";
            release.Disabled = state.GameOver;
            release.TooltipText = "Ambar stoklarından İzmir pazarına haftalık satış emri verir.";
            market.AddChild(release);
            Line("13 haftalık ikmal", 16);
            if (state.Network.Orders.TryGetValue(target, out var plan))
            {
                Line($"{(plan.ToIzmir ? product : material)} · {plan.Units} birim · {plan.Spent}/{plan.Limit} akçe · {plan.Until - state.Week} hafta");
                var stop = Button("İkmali durdur", () => Act(new("city_order", target, Choice: "stop")));
                stop.Name = "StopOrder";
                stop.Disabled = state.GameOver;
                market.AddChild(stop);
            }
            else
            {
                Line("Alıcı 500 akçe yedek tutar. İzmir kendi pazar fiyatının üstünde almaz, altında satmaz.");
                foreach (var buying in new[] { true, false })
                {
                    var row = new HBoxContainer { Name = buying ? "BuyPlan" : "SellPlan" };
                    market.AddChild(row);
                    row.AddChild(Text(buying ? $"{product} al" : $"{material} sat", 13));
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
        Line("İzmir’e yerleşim", 16);
        foreach (var district in new[] { "port", "inland" })
        {
            var reason = state.Network.InvitationBlocker(state, target, district);
            var invite = Button($"{Sim.Politics.DistrictRelief.Name(district)} · 20 kişi · −200", () =>
                Act(new("invite_city", target, Choice: district)));
            invite.Name = $"Invite_{district}";
            invite.Disabled = reason != null;
            invite.TooltipText = reason ?? "İzmir hazinesi yol masrafını öder. Yeni davet 26 hafta sonra yapılabilir.";
            market.AddChild(invite);
        }
        string Place(string id) => id == "izmir" ? "İzmir" : state.Cities[id].Name;
        foreach (var flow in state.Network.Moves.Where(m => m.From == target || m.To == target).TakeLast(3).Reverse())
            Line($"{Place(flow.From)} → {Place(flow.To)} · {flow.Count} kişi · {state.Week - flow.Week} hafta önce");
        market.AddChild(new HSeparator());
        FinishSection("Trade");
        Line("İzmir", 16);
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
        string Party(string id) => state.Owners.Single(o => o.Id == id).Name;
        var book = state.Revenue;
        budget.AddChild(new HSeparator());
        budget.AddChild(Text("İltizam defteri", 17));
        Line($"Son {book.History.Count} haftanın brüt geliri esas alınır. Peşinat karşılığında tahsilat hakkı devredilir.");
        foreach (var tax in new[] { "customs", "guild", "tithe" })
        {
            var name = Sim.Politics.RevenueBook.Name(tax);
            Line($"{name} · {book.LastYear(tax):N0} akçe");
            var farm = state.TaxFarms.SingleOrDefault(f => f.Tax == tax);
            if (farm == null)
            {
                var bids = book.Bids(state, tax).ToArray();
                if (bids.Length == 0) Line("Uygun teklif yok. Tahsilat hazinede.");
                foreach (var bid in bids)
                {
                    Line($"{Party(bid.OwnerId)} · Dönem tahmini {bid.Estimate:N0} akçe");
                    Offer($"Award_{tax}_{bid.OwnerId}", $"{bid.Weeks / 52} yıl için devret · +{bid.Advance:N0}",
                        new("tax_farm", tax, bid.Advance, bid.OwnerId));
                }
                continue;
            }
            Line($"{Party(farm.OwnerId)} · {farm.ExpiresWeek - state.Week} hafta kaldı\nPeşin {farm.Advance:N0} · Tahsilat {farm.Collected:N0} · Şikâyet {farm.Grievance:N0}/100");
            Line("13 haftalık dönem sonunda 50 ve üzeri şikâyet itibarı 2 düşürür. Denetim şikâyeti 30 azaltır ve 13 hafta korur.");
            var remaining = farm.AuditUntil - state.Week;
            const int cost = Sim.Politics.RevenueBook.AuditCost;
            Offer($"Audit_{tax}", remaining > 0 ? $"Gözetim · {remaining} hafta" : $"Denetle · −{cost}",
                new("audit_farm", tax), remaining > 0 || state.Treasury < cost);
            var refund = Sim.Politics.RevenueBook.Refund(farm, state.Week);
            if (refund > 0)
                Offer($"BuyBack_{tax}", $"Geri al · −{refund:N0}", new("buyback_farm", tax, refund, farm.OwnerId),
                    state.Treasury < refund);
        }
        if (book.Results.Count > 0) budget.AddChild(Text("Kapanan sözleşmeler", 16));
        foreach (var result in book.Results.AsEnumerable().Reverse())
        {
            var net = result.Advance > 0 ? (result.Advance - result.Refund).ToString("N0") : "bilinmiyor";
            Line($"{Sim.Politics.RevenueBook.Name(result.Tax)} · {Party(result.OwnerId)} · {(result.Refund > 0 ? "Geri alındı" : "Süresi doldu")}\nHazine neti {net} · Tahsilat {result.Collected:N0} · Bulgu {result.Findings}");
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
        string Party(string id) => state.Owners.Single(o => o.Id == id).Name;
        string Port(string id) => state.Routes.Single(r => r.Id == id).Name;
        budget.AddChild(new HSeparator());
        budget.AddChild(Text("İhracat senetleri", 17));
        Line("Tüccar mal yoldayken avans alır. Vade gelince senet sahibine ödeme yapılır. Hat kapanırsa ödeme bekler ve alacaklı yeni senet almaz.");
        var pending = state.Cargoes.Where(c => c.Payee != "").Sum(c => (long)c.Payment);
        Line($"Yolda {pending:N0} · Tahsil edilen {book.Collected:N0} akçe");
        foreach (var party in state.Owners.Where(o => o.Id is "merchant" or "vakif"))
            Line($"{party.Name} · Verilen avans {Sim.Trade.BillBook.Outstanding(state, party.Id):N0} · Kalan kapasite {Sim.Trade.BillBook.Capacity(state, party.Id):N0}");
        if (book.TreasuryPaid > 0)
            Line($"Hazine · Ödenen {book.TreasuryPaid:N0} · Geri alınan {book.TreasuryRecovered:N0} akçe");
        foreach (var group in book.Frozen.GroupBy(b => (b.Route, b.Holder)))
        {
            var (routeId, holder) = group.Key;
            var name = holder == "state" ? "Hazine" : Party(holder);
            Line($"{Port(routeId)} · {name} · Bloke {group.Sum(b => b.Face):N0} akçe");
            var price = book.PurchasePrice(state, routeId, holder);
            if (price == 0) continue;
            var buy = Button($"Hazineye devral · −{price:N0}", () => Act(new("purchase_claim", routeId, price, holder)));
            buy.Name = $"Purchase_{routeId}_{holder}";
            buy.Disabled = state.Treasury < price;
            buy.TooltipText = "Alacaklı hemen ödeme alır. Hazine senedin tamamını ancak hat açılınca tahsil eder.";
            budget.AddChild(buy);
        }
        var weekly = book.Registry ? "0,1" : "0,2";
        if (!book.Registry && state.Features.Politics)
        {
            Line($"Senet sicili · {book.ClearedRoutes.Count}/2 hat · {book.Collected:N0}/{Sim.Trade.BillBook.RequiredCollections:N0} akçe tahsilat");
            var establish = Button($"Sicil kur · −{Sim.Trade.BillBook.RegistryCost:N0}", () => Act(new("bill_registry")));
            establish.Name = "Registry";
            establish.Disabled = !book.CanRegister(state);
            budget.AddChild(establish);
            Line("Sicil haftalık kesintiyi yarıya indirir ve yıllık yetki sınırını 15.000 akçeye çıkarır.");
        }
        else if (book.Registry) Line("Senet sicili açık · Haftalık kesinti %0,1");
        Line("Limit yetmezse önce vadesi en yakın, bütçeye sığan senetler alınır.");
        if (book.Until > state.Week)
            Line($"{Port(book.RouteId)} · {Party(book.Lender)} · {book.Until - state.Week} hafta kaldı · Avans {book.Advanced:N0}/{book.MandateLimit():N0}");
        else Line($"Bir hat için 52 hafta otomatik avans yetkisi verilebilir. Üst sınır {book.MandateLimit():N0} akçe.");
        foreach (var route in state.Routes.Where(r => r.DelayWeeks > 0 && r.ExportGoods.Length > 0))
        {
            var shown = false;
            foreach (var lender in new[] { "merchant", "vakif" })
            {
                if (!Sim.Trade.BillBook.Available(state, route, lender)) continue;
                var bid = Sim.Trade.BillBook.Quote(state, route, lender);
                if (bid == null && state.Week < book.Until) continue;
                if (!shown) Line($"{route.Name} · {Party(route.OwnerId)} · {route.DelayWeeks} hafta");
                shown = true;
                if (bid != null)
                {
                    Line($"{bid.Count} senet · Vade değeri {bid.Face:N0} · Kesinti {bid.Face - bid.Advance:N0}");
                    var sale = Button($"{Party(lender)} · {bid.Advance:N0} al", () =>
                        Act(new("discount_bills", route.Id, bid.Advance, lender)));
                    sale.Name = $"Discount_{route.Id}_{lender}";
                    budget.AddChild(sale);
                }
                if (state.Week >= book.Until)
                {
                    var mandate = Button($"{Party(lender)} · 1 yıl yetki ver", () =>
                        Act(new("bill_mandate", route.Id, Choice: lender)));
                    mandate.Name = $"Mandate_{route.Id}_{lender}";
                    mandate.TooltipText = lender == "vakif" ? $"Kesinti %1 + haftalık %{weekly}. Portföy sınırı %25."
                        : $"Kesinti %2 + haftalık %{weekly}. Portföy sınırı %50.";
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
            ? "Ulema, vakıf denetiminin gevşetilmesine karşı."
            : "Tüccarlar, %5 üstü gümrüğe ve ihracat yasaklarına karşı.";

        budget.AddChild(new HSeparator());
        budget.AddChild(Text("Kefilli senet", 17));
        if (state.Credit is not { } loan)
        {
            Line("Hazineye 5.000 akçe girer. Sabit bedel erken ödemede değişmez. Vadede tahsilat otomatiktir.");
            Line("Gecikme −5 itibar. Kefil en fazla 2.500 akçe öder ve ödediğini hazineden alır.");
            foreach (var id in new[] { "vakif", "merchant" })
            {
                var offer = Sim.Politics.TermCredit.Quote(state, id);
                var lender = Party(id);
                var guarantor = Party(offer.GuarantorId);
                Line($"{lender.Name} · {offer.DueWeek - state.Week} hafta · Kefil {guarantor.Name}");
                Line($"{Condition(id)} Aykırı politikada memnuniyet hedefi −12.");
                var sign = Button($"İmzala · {offer.LenderClaim} akçe öde", () => Act(new("term_credit", id)));
                sign.Name = "Sign_" + id;
                sign.Disabled = !offer.Funded(state);
                budget.AddChild(sign);
                if (sign.Disabled) Line("Finansörün veya kefilin nakdi yetersiz.");
            }
            return;
        }

        Line(loan.Overdue ? "Vade geçti · Her hafta tahsilat" : $"Otomatik tahsilata {loan.DueWeek - state.Week} hafta");
        Line($"Sabit bedel {loan.Fee} akçe · Erken ödemede değişmez.");
        Line($"Alacaklı {Party(loan.LenderId).Name} · {loan.LenderClaim} akçe");
        Line($"Kefil {Party(loan.GuarantorId).Name} · {loan.GuarantorClaim} akçe");
        if (!loan.Overdue) Line(Condition(loan.LenderId));
        foreach (var estate in new[] { "ulema", "tuccarlar" })
        {
            var influence = loan.Influence(estate);
            if (influence <= 0) continue;
            var pressure = loan.Pressure(state, estate);
            Line($"{state.Defs.Estates[estate].Name} · Güç +{influence:F1}" +
                (pressure > 0 ? $" · Memnuniyet hedefi −{pressure}" : ""));
        }
        var amount = Math.Min(Math.Max(0, state.Treasury), loan.LenderClaim + loan.GuarantorClaim);
        var pay = Button($"Senede {amount} akçe öde", () => Act(new("pay_term_credit")));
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
            var button = Button(caption, () => Act(command));
            button.Name = name;
            button.Disabled = reason != null;
            button.TooltipText = reason ?? "";
            decisions.AddChild(button);
            if (reason != null) Line(reason, 13);
        }
        decisions.AddChild(new HSeparator());
        Line("Pamuk ve dokuma", 18);
        Line("Pamuk → İplik → Bez", 16);
        Line("İplikçi ve dokumacı, satın aldıkları malzemeyi sonraki hafta işler.");
        var farm = Sim.Trade.AmsterdamMarket.FarmProject(state);
        var existing = state.Buildings.FirstOrDefault(b => b.DefId == "cotton_farm");
        if (existing != null)
            Line(existing.ConstructionWeeks > 0 ? $"Pamuk tarlası · {existing.ConstructionWeeks} hafta kaldı" : "Pamuk tarlası · Hasat yılın 26. haftasında");
        else if (farm.Slot != null)
            Choose("TextileFarm", $"Pamuk tarlası · {farm.Cost:N0}", new("cotton_grant"),
                state.Treasury < farm.Cost ? "Hazine yetersiz." : null);
        else Line("Pamuk tarlası için uygun yatırım alanı bulunamadı.");
        var store = state.Warehouses.FirstOrDefault(w => w.Id == "state_granary");
        if (store != null)
        {
            var selling = store.SellOrders.GetValueOrDefault("cotton") > 0;
            Line($"Ambarda {store.Stock.GetValueOrDefault("cotton"):F1} pamuk · Pazar fiyatı {state.Market["cotton"].Price:F1} akçe");
            Choose("TextileRelease", selling ? "Pamuk satışını durdur" : "Haftada 80 pamuk sat",
                new("warehouse_sell", store.Id, selling ? 0 : 80, "cotton"));
        }

        foreach (var kind in new[] { "cotton_spinner", "weaver" })
        {
            decisions.AddChild(new HSeparator());
            var def = state.Defs.Buildings[kind];
            Line(def.Name, 16);
            var shops = state.Buildings.Where(b => b.DefId == kind).ToArray();
            if (shops.Length == 0)
            {
                var offer = Textiles.Offer(state, kind);
                Line($"İnşaat {def.BuildWeeks} hafta. Hazine inşaatı ve 5.000 akçeyi karşılar. Tüccar 5.000 akçe ekler.");
                Choose("Fund_" + kind, $"Ortaklık kur · {offer.TreasuryCost:N0}", new("textile_partnership", kind), offer.Refusal);
                continue;
            }
            var input = kind == "weaver" ? "cotton_yarn" : "cotton";
            var output = kind == "weaver" ? "cloth" : "cotton_yarn";
            var active = shops.Where(b => b.ConstructionWeeks == 0).ToArray();
            if (shops.Length > active.Length)
                Line($"En yakın açılış · {shops.Where(b => b.ConstructionWeeks > 0).Min(b => b.ConstructionWeeks)} hafta");
            if (active.Length == 0) continue;
            Line($"{active.Length} atölye · {state.Defs.Goods[input].Name} stoku {active.Sum(b => b.Materials.GetValueOrDefault(input)):F1}");
            Line($"Son üretim {active.Sum(b => b.Outputs.GetValueOrDefault(output)):F1} · Kâr {active.Sum(b => b.Profit):+0;-0;0} akçe");
            if (!state.TextileTraining.TryGetValue(kind, out var progress))
                Choose("Train_" + kind, "Usta eğitimi · 1.800 akçe", new("textile_training", kind), Textiles.TrainingBlocker(state, kind));
            else if (progress >= Textiles.RequiredWeeks) Line("Ustalık kazanıldı · %5 daha az girdi");
            else Line($"Eğitim {progress}/13 · Üretim, en az %50 doluluk, ödenmiş ücret ve 50 lonca memnuniyeti gerekli.");
        }

        decisions.AddChild(new HSeparator());
        Line("Bez taahhütleri", 17);
        var order = state.Cloth;
        if (order.LastResult.Length > 0) Line(order.LastResult);
        if (order.Route != "")
        {
            var target = Sim.Trade.ClothOrder.Target(order.Route);
            var transit = Math.Max(0, target - order.Delivered - order.Remaining(state));
            Line($"{(order.Route == "persia" ? "İran" : "Kuzey Afrika")} · {order.Deadline - state.Week} hafta kaldı");
            Line($"Teslim {order.Delivered:F1}/{target} · Yolda {transit:F1} · Teminat 500 akçe");
            return;
        }
        Line("13 haftada teslim. Başarıda 500 akçe teminat geri gelir. Eksik teslimde teminat ve 2 itibar kaybedersin.");
        foreach (var route in new[] { "north_africa", "persia" })
        {
            var name = route == "persia" ? "İran" : "Kuzey Afrika";
            var r = state.Routes.FirstOrDefault(r => r.Id == route);
            if (r == null) continue;
            Line($"Yol {r.DelayWeeks} hafta · En çok +{(route == "persia" ? 3 : 2)} itibar");
            Choose("Order_" + route, $"{name} · {Sim.Trade.ClothOrder.Target(route)} bez", new("cloth_order", route), order.Blocker(state, route));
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
            Line("Şehir istişaresi", 17);
            foreach (var share in works.Shares)
            {
                var source = share.Tax == "tithe" ? "Öşür" : "Gümrük";
                var partner = state.Owners.Single(o => o.Id == share.Partner);
                var status = share.Closed ? "Kapandı" : state.Week < share.Opens
                    ? $"Başlamasına {share.Opens - state.Week} hafta" : $"Son {share.Expires - state.Week} hafta";
                Line($"{partner.Name} · {source} payı {share.Paid:F1}/{share.Limit} · {status}");
                if (!share.Closed)
                    Line($"Tahsil edilmemiş sermaye {Math.Max(0, share.Capital - share.Paid):F1} akçe · Aynı vergi iltizama kapalı.");
            }
            if (works.Outcome != "") Line(works.Outcome);
            if (state.Week < works.ConcessionUntil)
                Line($"{(works.Concession == "tithe" ? "Öşür en çok %5" : "Gümrük en çok %3")} · {works.ConcessionUntil - state.Week} hafta kaldı.");
            foreach (var id in new[] { "grain", "caravan" })
            {
                if (id == "caravan" && !state.Features.Trade) continue;
                var title = Sim.Politics.CityCompact.Name(id);
                var cost = Sim.Politics.CityCompact.Cost(id);
                var weeks = id == "grain" ? 13 : 26;
                Line(id == "grain" ? "Zahire kapanı · Şehir ambarında buğday ve arpa kaybı −%25."
                    : "Kervansaray · Şehirler arası sevkiyat başına kapasite +5.");
                if (works.Built.Contains(id)) Line("Hizmette");
                else if (works.Building == id) Line($"İnşaat · {works.FinishWeek - state.Week} hafta kaldı.");
                else if (works.Approved == id)
                {
                    Line($"Onay {works.ApprovalUntil - state.Week} hafta daha geçerli.");
                    if (Sim.Politics.WorksShare.Offer(state) is { } offer)
                    {
                        var partner = state.Owners.Single(o => o.Id == offer.Partner);
                        var source = offer.Tax == "tithe" ? "öşür" : "gümrük";
                        Line($"Ortak maliyetin yarısını öder. Açılıştan itibaren iki yıl {source} gelirinin %20’sini alır. Üst sınır {offer.Limit} akçe.");
                        Line("Sermayesi geri dönene kadar ortağın nüfuzu artar. Eksik tahsilat borç doğurmaz.");
                        Choice("Partner_" + id, $"{partner.Name} ile kur · {cost - offer.Capital} akçe",
                            new("compact_build", id, Choice: offer.Partner),
                            state.Treasury < cost - offer.Capital ? "Hazine yetersiz." : null);
                    }
                    else Line("Ortak bulunamadı. Nakit, güven, iltizam ve kalan kampanya süresini kontrol et.");
                    Choice("Build_" + id, $"İnşa et · {cost} akçe · {weeks} hafta", new("compact_build", id),
                        state.Treasury < cost ? "Hazine yetersiz." : null);
                }
                else if (works.Project == id)
                {
                    Line($"Destek {works.Support(state, id):F1}/100 · Gereken 60 · Karara {works.DecisionWeek - state.Week} hafta.");
                    if (state.Week >= works.ConcessionUntil)
                    {
                        Line("Tek bir vergi sözü verebilirsin. Karar olumsuz olsa bile 52 hafta bağlayıcıdır.");
                        foreach (var tax in new[] { "tithe", "customs" })
                        {
                            if (tax == "customs" && !state.Features.Trade) continue;
                            if (works.CanPledge(state, tax))
                            {
                                var projected = works.Support(state, id, tax);
                                var source = tax == "tithe" ? "Öşür" : "Gümrük";
                                Line($"{source} sözüyle tahmini destek {projected:F1}/100 · {(projected >= 60 ? "Eşik aşılabilir" : "Şu an yetersiz")}");
                            }
                            Choice("Pledge_" + tax, tax == "tithe" ? "Öşür tavanı %5 · Köylüler ve loncalar +15"
                                : "Gümrük tavanı %3 · Tüccarlar ve konsolosluklar +15", new("compact_pledge", tax),
                                state.TaxFarms.Any(f => f.Tax == tax) ? "İltizam yürürlükte." : null);
                        }
                    }
                }
                else if (works.Project == "" && works.Approved == "" && works.Building == "")
                {
                    Line($"Tahmini destek {works.Support(state, id):F1}/100 · Onay sonrası {cost} akçe.");
                    Choice("Compact_" + id, $"{title} · 4 hafta görüş", new("compact", id),
                        state.Week < works.NextProposal ? $"{works.NextProposal - state.Week} hafta bekle." : null);
                }
            }
            decisions.AddChild(new HSeparator());
        }
        var plan = state.Remittance;
        if (plan.Balance > 0 || state.DeferredRemittance > 0)
        {
            Line("Merkezle ödeme takvimi", 17);
            if (plan.Balance > 0)
                Line($"Taksite bağlı {plan.Balance:N0} akçe · {plan.Remaining} taksit kaldı. {plan.NextWeek - state.Week} hafta sonra {plan.NextAmount():N0} akçe.");
            if (state.DeferredRemittance > 0)
            {
                Line($"Yıl sonuna devreden {state.DeferredRemittance:N0} akçe · Yeni yıllık yükümlülük ayrıca tahsil edilir.");
                var payment = Math.Min(state.DeferredRemittance, state.Treasury);
                if (payment > 500)
                    Choice("PayPart", "500 akçe öde", new("pay_deferred", Value: 500), null);
                if (payment > 0)
                    Choice("PayAvailable", $"Şimdi {payment:N0} akçe öde", new("pay_deferred", Value: payment), null);
                var deposit = plan.Deposit(state);
                if (deposit > 0)
                {
                    Line("Kalan borç 13 haftada bir dört taksitte alınır. Taksit aksarsa kalan borç yıl sonuna döner ve itibar 5 azalır.");
                    Choice("ScheduleRemittance", $"Yapılandır · {deposit:N0} akçe peşin", new("schedule_remittance", Value: deposit),
                        state.Treasury < deposit ? "Peşinat için hazine yetersiz." : null);
                }
                else if (plan.EligibleWeek > state.Week) Line($"Yeni takvim için {plan.EligibleWeek - state.Week} hafta kaldı.");
                else Line("Yapılandırma için aksayan ödeme, en az 500 akçe borç, 30 itibar ve bir yıllık süre gerekir.");
            }
            decisions.AddChild(new HSeparator());
        }
        Line("Kredi sicili", 17);
        var history = state.CreditHistory;
        foreach (var id in new[] { "vakif", "merchant" })
        {
            var name = id == "vakif" ? "Vakıf" : "Tüccarlar";
            Line($"{name} · Güven {history.Standing(id)}/100 · Yeni senet yıllık %{history.AnnualRate(state, id) * 100:F1}");
        }
        Line("Vadeyi aksatmadan kapatılan senet, alacaklının bir sonraki teklifini iyileştirir.");
        if (state.Week < history.DisruptionUntil)
        {
            Line($"Ödeme krizi · {history.DisruptionUntil - state.Week} hafta kaldı. Tüccar kapasitesi −%20, Amsterdam −%10.");
            Choice("RestoreTrade", "Güvence ver · 500 akçe", new("restore_credit"),
                state.Credit != null ? "Önce senedi kapatın." : state.Treasury < 500 ? "Hazine yetersiz." : null);
        }

        decisions.AddChild(new HSeparator());
        Line("Şehir temsilcisi", 17);
        var office = state.Steward;
        if (office.LastResult.Length > 0) Line($"Son dönem · {office.LastResult}");
        if (office.Patron == "")
            Line("Bir yıllık atama · Seçilen zümrenin memnuniyet hedefi +5, diğerinin −5. En az 39 başarılı haftada itibar en çok +3, aksi halde −3.");
        else
            Line($"{state.Defs.Estates[office.Patron].Name} · Başarı {office.SuccessfulWeeks}/39 · Kalan {office.EndWeek - state.Week} hafta");
        foreach (var patron in new[] { "loncalar", "tuccarlar" })
        {
            if (office.Patron != "" && office.Patron != patron) continue;
            Line(patron == "loncalar"
                ? "Loncalar · Un üretimi +%4. İki mahallede de ekmek talebinin en az %90’ını karşıla."
                : "Tüccarlar · Deniz kapasitesi +%8. Haftada en az 75 birim ticaret yap.");
            if (office.Patron == "")
                Choice("Appoint_" + patron, $"{state.Defs.Estates[patron].Name} · 600 akçe",
                    new("appoint_steward", patron), office.Blocker(state, patron));
        }

        if (!MillingPractice.Available(state)) return;
        decisions.AddChild(new HSeparator());
        Line("Su değirmenleri", 17);
        var milling = state.Milling;
        void MillChoice(string action, string title)
        {
            var reason = milling.Blocker(state, action);
            Choice("Mill_" + action, title, new("milling", action), reason);
            if (reason != null) Line(reason);
        }
        if (milling.LearnedWeek == null)
        {
            Line($"Teknik bilgi · {milling.Knowledge}/52. Venedik ve Amsterdam ile gerçekleşen ticaret hat başına haftada 1 puan kazandırır.");
            if (milling.TeacherHired) Line("Usta eğitim veriyor · Haftada +2 puan");
            else MillChoice("teacher", "Usta getir · 1.200 akçe");
        }
        else if (milling.TrialWeeks < MillingPractice.TrialLength)
        {
            Line($"Deneme · {milling.TrialWeeks}/13 üretim haftası. Lonca memnuniyeti en az 50, buğday tedariki en az %50 olmalı.");
            if (!milling.Testing)
            {
                var wait = milling.LearnedWeek.Value + 52 - state.Week;
                if (wait > 0) Line($"{wait} hafta beklersen deneme bedeli 1.500 akçeye iner.");
                MillChoice("trial", $"Denemeyi başlat · {milling.TrialCost(state)} akçe");
            }
        }
        else
        {
            Line($"Aynı un için %5 daha az buğday. Haftalık bakım {MillingPractice.WeeklyCost(state)} akçe. Ödenemezse eski düzene dönülür.");
            if (!milling.Adopted) MillChoice("adopt", "Düzeni kur · 3.600 akçe");
            else
            {
                Line($"Son hafta · Buğday siparişi {milling.LastWheatSaved:F1} birim azaldı · Bakım {milling.LastUpkeep} akçe");
                MillChoice("toggle", milling.Suspended ? "Yeni düzene devam et" : "Bakımı durdur");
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
        decisions.AddChild(Text("İstanbul · İaşe", 17));
        var demand = Sim.Trade.IstanbulMarket.Demand(state);
        var bid = Sim.Trade.IstanbulMarket.Price(state);
        var fixedPrice = state.Defs.Rules["istanbul_iase"].FixedPrices["wheat"];
        Line($"Buğday stoku {state.IstanbulWheatStock:F1} · Haftalık ihtiyaç {demand:F1}");
        Line($"Son açık {state.IstanbulWheatShortfall:F1} · Kota fiyatı {fixedPrice:F2} · Serbest {bid:F2} akçe");
        var petition = state.Petition;
        if (petition.ArrivalWeek is int arrival)
            Line($"Ek yardım yolda · Teslime {Math.Max(0, arrival - state.Week)} hafta");
        else if (petition.Deadline is int deadline)
        {
            Line($"Ek talep · {Sim.Trade.GrainPetition.Quantity} buğday · Son {deadline - state.Week} hafta");
            Line("Teslimde en çok +2 itibar. Tutulmayan söz −3 itibar. Reddetmenin cezası yok.");
            if (petition.Promised)
            {
                var blocked = petition.Blocker(state);
                ActionButton("ShipRelief", "Kamu ambarından gönder", new("ship_relief"), blocked);
                if (blocked != null) Line(blocked);
            }
            else
            {
                ActionButton("PledgeRelief", "Teslim sözü ver", new("grain_petition", "accept"));
                ActionButton("DeclineRelief", "Ek talebi reddet", new("grain_petition", "decline"));
            }
        }

        var port = state.Routes.FirstOrDefault(r => r.Id == "amsterdam");
        if (port == null || !state.Features.Politics) return;
        decisions.AddChild(new HSeparator());
        decisions.AddChild(Text("Amsterdam · Pamuk", 17));
        var market = state.Amsterdam;
        if (Sim.Trade.TradeSystem.IsOpen(state, port))
        {
            var cotton = state.Market["cotton"];
            var offer = market.Bid(port);
            var net = offer * (1 - port.Freight) - cotton.Price * (1 + Sim.Trade.TradeSystem.CustomsRate(state, port));
            Line($"Stok {market.Cotton:F1} · Haftalık ihtiyaç {Sim.Trade.AmsterdamMarket.WeeklyNeed:F0} · Açık {market.Shortfall:F1}");
            Line($"İzmir {cotton.Price:F2} · Amsterdam {offer:F2} · Taşıma ve gümrük sonrası fark {net:+0.00;-0.00;0} akçe");
            Line($"Ticari güven {market.Trust}/100 · Hat kapasitesi {Sim.Trade.TradeSystem.EffectiveCapacity(state, port):F1}");
        }
        else Line(state.Year < port.OpensYear ? $"Hat {port.OpensYear} yılında açılır." : "Hat geçici olarak kapalı.");
        var project = Sim.Trade.AmsterdamMarket.FarmProject(state);
        if (project.Slot != null)
        {
            Line($"Tüccar tarlası · {state.Defs.Buildings["cotton_farm"].BuildWeeks} hafta inşaat. İşletme sermayesi 10.000 akçe dahil.");
            ActionButton("CottonGrant", $"Pamuk ekimini destekle · {project.Cost:N0}", new("cotton_grant"),
                state.Treasury < project.Cost ? "Hazine yetersiz." : null);
        }
        var store = state.Warehouses.FirstOrDefault(w => w.Id == "state_granary");
        if (store != null && state.Features.Storage)
        {
            var selling = store.SellOrders.GetValueOrDefault("cotton") > 0;
            Line($"İzmir ambarı · {store.Stock.GetValueOrDefault("cotton"):F1} pamuk. Hasat sonrası satış tüm açık pazarlara gider.");
            ActionButton("CottonSale", selling ? "Pamuk satışını durdur" : "Haftada 80 pamuk sat",
                new("warehouse_sell", store.Id, selling ? 0 : 80, "cotton"));
        }
        var policy = state.Charter.Active(state.Week);
        if (policy != "open")
        {
            var title = policy == "guild" ? "Lonca önceliği" : "İskele imtiyazı";
            Line($"{title} · {state.Charter.UntilWeek - state.Week} hafta kaldı");
        }
        else
        {
            Line("Bir yıllık karar · Yerli pamuk talebini öncelemek loncalara +6, tüccarlara −6 memnuniyet hedefi verir.");
            ActionButton("GuildPriority", "Yerli iplikçileri koru", new("port_charter", "guild"));
            Line("İmtiyaz tüccarlara +6, loncalara −6 verir. Güvene göre kapasite %15–35 artar. Pamuk açığı güveni düşürür.");
            var reason = state.Charter.Blocker(state, "dutch");
            ActionButton("DutchCharter", "İskele imtiyazı · 400 akçe", new("port_charter", "dutch"), reason);
            if (reason != null && state.Year >= port.OpensYear) Line(reason);
        }
        decisions.AddChild(new HSeparator());
    }

    private string selectedResidents = "";

    private void RefreshDistricts()
    {
        if (!state.Features.Politics) return;
        decisions.AddChild(Text("Mahalle nüfusu", 16));
        foreach (var id in new[] { "port", "inland" })
        {
            var report = Sim.Population.Districts.Census(state, id);
            var name = Sim.Politics.DistrictRelief.Name(id);
            decisions.AddChild(Text($"{name} · {report.Residents:N0} kişi · {report.Workers:N0} iş gücü", 14));
            decisions.AddChild(Text($"Memnuniyet %{report.Satisfaction:N0} · Nakil için boş yer {Math.Max(0, report.Capacity - report.Residents):N0}", 13));
        }
        var groups = state.Pops.Where(p => p.Size > 0).ToList();
        if (groups.Count == 0) return;
        var list = new OptionButton { Name = "Residents", FitToLongestItem = false };
        foreach (var group in groups)
            list.AddItem($"{Sim.Politics.DistrictRelief.Name(group.District)} · {state.Defs.Professions[group.Profession].Name} · {state.Defs.Millets[group.Millet].Name} · {group.Size}");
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
            var reason = Sim.Population.Districts.Blocker(state, group, destination);
            order = new("relocate", group.Id, cost, destination);
            move.Text = $"{Sim.Politics.DistrictRelief.Name(destination)} · {group.Size} kişiyi taşı · −{cost:N0}";
            move.Disabled = reason != null;
            note.Text = reason ?? "Grubun tamamı taşınır. Kişi başı 2 akçe ödenir. Yeni nakil için 13 hafta beklenir.";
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
        decisions.AddChild(Text("Mahalle aşevleri", 16));
        Line($"Haftalık kapasite {relief.WeeklyCapacity()} · Başarılı mahalle {relief.ProvenDistricts.Count}/2");
        Line($"Ekmek ihtiyacının %90 altında kaldığı süre · İskele {relief.PortShortage} hafta · İç Mahalle {relief.InlandShortage} hafta");
        if (relief.LastResult != "") Line(relief.LastResult);
        if (state.Week < relief.Until)
        {
            var patron = relief.Sponsor == "" ? "Hazine" : state.Owners.Single(o => o.Id == relief.Sponsor).Name;
            Line($"{Sim.Politics.DistrictRelief.Name(relief.District)} · {patron} · {relief.Until - state.Week} hafta kaldı");
            Line($"Dağıtım {relief.WeeksServed} hafta · Karşılanan açık {relief.Served:N1}/{relief.UnmetBeforeAid:N1}");
        }
        else
        {
            Line("13 hafta boyunca yalnızca satılmamış ve satışa ayrılmamış kamu buğdayı kullanılır. Dört hafta kıtlık yaşayan mahalle için destekçi bulunabilir.");
            foreach (var district in new[] { "port", "inland" })
            {
                var name = Sim.Politics.DistrictRelief.Name(district);
                foreach (var sponsor in new[] { "", "vakif", "merchant" })
                {
                    if (sponsor != "" && (district == "port" ? relief.PortShortage : relief.InlandShortage) < 4) continue;
                    var blocker = relief.Blocker(state, district, sponsor);
                    var source = sponsor switch { "vakif" => "Vakıf", "merchant" => "Tüccar", _ => "Hazine" };
                    var cost = Sim.Politics.DistrictRelief.Cost - (sponsor == "" ? 0 : Sim.Politics.DistrictRelief.Contribution);
                    var button = Button($"{name} · {source} · −{cost}", () => Act(new("district_relief", district, Choice: sponsor)));
                    button.Name = $"Kitchen_{district}_{sponsor}";
                    button.Disabled = blocker != null;
                    button.TooltipText = blocker ?? (sponsor == "" ? "Masrafın tümü hazineden ödenir."
                        : "Destekçi 200 akçe öder. İlgili zümre 13 hafta boyunca 200 güç kazanır.");
                    decisions.AddChild(button);
                }
            }
        }
        Line("En az dört hafta dağıtım yapıp açığın yarısını karşılamak başarı sayılır. İki mahallede de başarı kapasiteyi 30’a çıkarır. Açığın dörtte birinden azını karşılamak 2 itibara mal olur.");
    }

    private void RefreshDecisions()
    {
        Clear(decisions);decisions.AddChild(Text("ŞEHİR KARARLARI",18));
        RefreshPorts();
        RefreshCouncil();
        RefreshTextiles();
        decisions.AddChild(Text(FormattableString.Invariant($"Kamu maaş borcu: {state.PublicPayrollArrears:N0} akçe\nErtelenen irsaliye: {state.DeferredRemittance:N0} akçe\nTeftiş bulguları: {state.InspectionFindings} · İade: {state.InspectionRestitution:N0} akçe\nGözetim süresi: {Math.Max(0, state.InspectionProbationUntil - state.Week)} hafta"), 13));
        if (state.Week < state.DisasterReliefUntil && state.RemittanceRelief == 0 && !state.PostponeRemittance)
        {
            decisions.AddChild(Button("Afet için yarım irsaliye talep et (itibar −6)", () => Act(new("remittance_relief", Choice: "reduce"))));
            decisions.AddChild(Button("Afet için irsaliyeyi bir yıl ertele (itibar −6)", () => Act(new("remittance_relief", Choice: "postpone"))));
        }
        if (state.InspectionRestitution > 0)
            decisions.AddChild(Button("Teftiş iadesini hazineden öde", () => Act(new("inspection_restitution"))));
        if (state.Week < state.RebuildingUntil)
            decisions.AddChild(Text(FormattableString.Invariant($"İmar: haftada {state.RebuildingWeeklyCost:N0} akçe, {state.RebuildingUntil - state.Week} hafta kaldı"), 13));
        decisions.AddChild(Text($"Mod: {(state.Mode=="iron"?"Demir":"Normal")} · Denetim riski %{state.InspectionRisk*100:F1}\nSon değerlendirme: {state.StartYear+state.LastReviewWeek/52}",13));
        if(state.Week==0)
        {
            decisions.AddChild(Button("Normal mod",()=>Act(new("mode",Choice:"normal"))));
            decisions.AddChild(Button("Demir mod",()=>Act(new("mode",Choice:"iron"))));
        }
        decisions.AddChild(Text("KANUN VE UYGULAMA",18));
        foreach(var r in state.Defs.Rules.Values)
        {
            var id=r.Id;decisions.AddChild(Text(r.Name,15));
            var levels=new OptionButton{TooltipText=r.Description};
            foreach(var label in new[]{"Gevşek","Normal","Sıkı"})levels.AddItem(label);
            levels.Select(Array.IndexOf(new[]{"lax","normal","strict"},state.Enforcement[id]));
            levels.ItemSelected+=i=>Act(new("enforcement",id,Choice:new[]{"lax","normal","strict"}[(int)i]));
            decisions.AddChild(levels);
        }
        if(state.Defs.Rules.TryGetValue("istanbul_iase",out var quota))
        {
            foreach(var (id,target) in quota.AnnualQuota)decisions.AddChild(Text($"İaşe {state.Defs.Goods[id].Name}: {state.Provisioning.GetValueOrDefault(id):F0}/{target:F0}",12));
            if (quota.AnnualQuota.ContainsKey("wheat"))
            {
                var quotaOnly = state.Policies.IstanbulWheatQuotaOnly;
                decisions.AddChild(Text($"İstanbul · Buğday stoku {state.IstanbulWheatStock:F1}",12));
                decisions.AddChild(Text($"Haftalık açık {state.IstanbulWheatShortfall:F1} · Yolda {state.Cargoes.Where(c => c.Export && c.RouteId == "istanbul" && c.GoodId == "wheat").Sum(c => c.Quantity):F1}",12));
                decisions.AddChild(Button(quotaOnly ? "Kota üstü satışı aç" : "Buğdayı kotayla sınırla",
                    () => Act(new("istanbul_quota_only", Value: quotaOnly ? 0 : 1))));
            }
        }
        if (state.CityId == "izmir_1600")
        {
            decisions.AddChild(Text("İzmir · Ekmek dağıtımı", 14));
            string BreadLine(string name, BreadReport report) => report.Requested > 0
                ? $"{name} · {report.Delivered:F1} / {report.Requested:F1}  ({report.Delivered / report.Requested:P0})"
                : $"{name} · Talep yok";
            decisions.AddChild(Text(BreadLine("İskele", state.PortBread), 12));
            decisions.AddChild(Text(BreadLine("İç Mahalle", state.InlandBread), 12));
            var distribution = new OptionButton
            {
                TooltipText = "İlk sayı dağıtılan ekmek, ikincisi taleptir. Kıtlıkta diğer mahallenin yasal payının en fazla %25'i aktarılır."
            };
            string[] priorities = ["equal", "port", "inland"];
            distribution.AddItem("Talebe orantılı");
            distribution.AddItem("İskele’ye öncelik");
            distribution.AddItem("İç Mahalle’ye öncelik");
            distribution.Select(Array.IndexOf(priorities, state.Policies.BreadPriority));
            distribution.ItemSelected += i => Act(new("bread_priority", priorities[(int)i]));
            decisions.AddChild(distribution);
            RefreshDistricts();
            RefreshRelief();
        }
        decisions.AddChild(Text("İSTEĞE BAĞLI HEDEFLER",18));
        foreach(var g in state.Defs.Goals.Values)
        {
            var id=g.Id;
            if(state.CompletedGoals.Contains(id)){decisions.AddChild(Text($"✓ {g.Name}",13));continue;}
            var active=state.ActiveGoals.Contains(id);
            var button=Button($"{(active?"Vazgeç":"Seç")}: {g.Name}",()=>Act(new("goal",id,active?0:1)));
            button.TooltipText=g.Description+$"\nÖdül: {g.TreasuryReward} akçe, {g.ReputationReward} itibar";decisions.AddChild(button);
        }
        decisions.AddChild(Text($"Gümrük %{state.Policies.CustomsRate*100:F0} · Frenk ahidnamesi sabit\nÖşür %{state.Policies.TitheRate*100:F0} · Lonca %{state.Policies.GuildRate*100:F0}",13));
        decisions.AddChild(Button("Gümrüğü %5 yap",()=>Act(new("customs",Value:.05))));
        decisions.AddChild(Button("Gümrüğü %10 yap",()=>Act(new("customs",Value:.10))));
        decisions.AddChild(Button("Öşrü %5 yap",()=>Act(new("tithe",Value:.05))));
        decisions.AddChild(Button("Öşrü %10 yap",()=>Act(new("tithe",Value:.10))));
        foreach(var id in new[]{"bread","flour","olive_oil","soap","coffee"})
        {
            var chosen=id;var capped=state.Policies.PriceCaps.ContainsKey(id);var cap=state.Defs.Goods[id].BasePrice*.8;
            var command=new PlayerCommand("price_cap",id,capped?0:cap);
            var button=Button($"{state.Defs.Goods[id].Name}: {(capped?"narhı kaldır":$"narh {cap:F1}")}",()=>Act(command));
            button.TooltipText="Önizlemeyi görmek için imleci üzerinde tutun.";
            button.MouseEntered+=()=>{try{var p=CommandHandler.Preview(state,command);button.TooltipText=$"Tahmini fiyat farkı {p.PriceDeltas[chosen]:+0.00;-0.00;0}\nLoncalar {p.EstateDeltas["loncalar"]:+0;-0;0} · Köylüler {p.EstateDeltas["koyluler"]:+0;-0;0}";}catch(Exception e){button.TooltipText=e.Message;}};
            decisions.AddChild(button);
        }
        var banned=state.Policies.ExportBans.Contains("wheat");
        decisions.AddChild(Button(banned?"Buğday ihracatını aç":"Buğday ihracatını yasakla",()=>Act(new("export_ban","wheat",banned?0:1))));
        foreach(var w in state.Warehouses)
        {
            decisions.AddChild(Text($"AMBAR · {w.Stock.Values.Sum():N0} / {w.Capacity:N0}",15));
            foreach(var (id,qty) in w.Stock)decisions.AddChild(Text($"{state.Defs.Goods[id].Name}: {qty:N0}",12));
            var wid=w.Id;
            if (w.GrainUpgradeWeek is int ready)
                decisions.AddChild(Text(ready > state.Week
                    ? $"Ambar yenileniyor · {ready - state.Week} hafta kaldı"
                    : "Buğday ve arpa firesi %50 azaldı", 14));
            decisions.AddChild(Button("Ambarı aç (haftalık tahıl)",()=>{Act(new("warehouse_sell",wid,1200,"wheat"));Act(new("warehouse_sell",wid,800,"barley"));}));
            decisions.AddChild(Button("Ambarı kapat",()=>{Act(new("warehouse_sell",wid,0,"wheat"));Act(new("warehouse_sell",wid,0,"barley"));}));
            decisions.AddChild(Button("Buğday doldur (100 / hafta)",()=>Act(new("warehouse_buy",wid,100,"wheat"))));
        }
        decisions.AddChild(Text("İMAR BAŞVURULARI",18));
        if(state.Applications.Count==0)decisions.AddChild(Text("Henüz başvuru yok.",13));
        foreach(var a in state.Applications)
        {
            var id=a.Id;decisions.AddChild(Text($"{state.Defs.Buildings[a.BuildingId].Name}\n{state.Owners.First(o=>o.Id==a.OwnerId).Name}\nMaliyet {a.Cost:N0} · Tahmini kâr {a.ExpectedProfit:F0}",13));
            decisions.AddChild(Button("İzin ver",()=>Act(new("permit",id,Choice:"approve"))));
            decisions.AddChild(Button("1 yıl muafiyetle izin ver",()=>Act(new("permit",id,Choice:"conditional"))));
            decisions.AddChild(Button("Reddet",()=>Act(new("permit",id,Choice:"reject"))));
        }
    }

    private void RefreshDetail()
    {
        Clear(detail);detail.AddChild(Text("ŞEHİR KAYITLARI",18));
        var slot=state.Defs.Slots.First(sl=>sl.Id==selection);
        var b=state.Buildings.FirstOrDefault(b=>b.SlotId==selection);
        if(b is null)
        {
            detail.AddChild(Text($"{slot.Name}\nAlan türü: {slot.Type}"));
            foreach(var d in state.Defs.Buildings.Values.Where(d=>d.PublicWorks&&d.SlotTypes.Contains(slot.Type)))
            {var id=d.Id;detail.AddChild(Button($"{d.Name} kur · {InvestmentSystem.ConstructionCost(state,d):N0}",()=>Act(new("public_build",id,Choice:slot.Id))));}
        }
        else
        {
            var d=state.Defs.Buildings[b.DefId];
            detail.AddChild(Text(d.Name,20));detail.AddChild(Text($"Sahibi: {state.Owners.First(o=>o.Id==b.OwnerId).Name}\nSeviye {b.Level} · Doluluk %{b.Occupancy*100:F0}\nKâr {b.Profit:N0} akçe / hafta\nÜcret {b.Wage:F1} akçe / işçi\nKasa {b.Cash:N0} akçe\nİnşaat: {b.ConstructionWeeks} hafta",13));
            foreach(var (job,count) in b.Employment)detail.AddChild(Text($"{state.Defs.Professions[job].Name}: {count:F1}",12));
            foreach(var method in d.ProductionMethods){var id=method;detail.AddChild(Button(state.Defs.Methods[id].Name,()=>Act(new("method",b.Id,Choice:id))));}
        }
        detail.AddChild(new HSeparator());detail.AddChild(Text(state.Defs.Goods[selectedGood].Name,18));
        var m=state.Market[selectedGood];detail.AddChild(Text($"Fiyat {m.Price:F2} · Serbest {m.FreePrice:F2}\nArz {m.Sell:F0} · Talep {m.Buy:F0}\nKaraborsa {m.BlackMarket:F1}",13));
        detail.AddChild(new HSeparator());detail.AddChild(Text("NÜFUS",18));
        foreach(var p in state.Pops)
        {
            var label=Text($"{state.Defs.Professions[p.Profession].Name} · {state.Defs.Millets[p.Millet].Name}\n{p.Size} kişi · servet {p.Wealth} · memnuniyet {p.Satisfaction:F0}",12);label.AutowrapMode=TextServer.AutowrapMode.WordSmart;detail.AddChild(label);
        }
        detail.AddChild(new HSeparator());detail.AddChild(Text("ZÜMRELER",18));
        foreach(var e in state.Estates.Values)detail.AddChild(Text($"{state.Defs.Estates[e.Id].Name}\nGüç {e.Power:N0} · Memnuniyet {e.Satisfaction:F0}",12));
        detail.AddChild(new HSeparator());detail.AddChild(Text("DIŞ PAZARLAR",18));
        foreach(var r in state.Routes)
        {
            var label=Text($"{r.Name} · {(Sim.Trade.TradeSystem.IsOpen(state,r)?"Açık":"Kapalı")}\nHacim {r.SettledVolumes.Values.Sum(Math.Abs):F1} · Gecikme {r.DelayWeeks} hafta",12);label.AutowrapMode=TextServer.AutowrapMode.WordSmart;detail.AddChild(label);
        }
        detail.AddChild(Text($"Yoldaki yükler: {state.Cargoes.Count}",12));
    }

    private void ShowEnding()
    {
        if(ending is not null){RemoveChild(ending);ending.QueueFree();ending=null;}
        if(!state.GameOver||state.FinalScore is null)return;
        ending=new PanelContainer{ZIndex=30,Position=new(360,190),CustomMinimumSize=new(800,480)};AddChild(ending);
        var box=new VBoxContainer();ending.AddChild(box);var score=state.FinalScore;
        box.AddChild(Text(state.Dismissed?"GÖREV DÖNEMİ SONA ERDİ":"1700 · ŞEHRİN HİKÂYESİ",24));
        var story=Text(state.EndReason+"\n\n"+score.Story);story.AutowrapMode=TextServer.AutowrapMode.WordSmart;story.CustomMinimumSize=new(720,90);box.AddChild(story);
        box.AddChild(Text($"Skor {score.Total:N0}\nNüfus {score.Population:N0} · Toplam servet {score.TotalWealth:N0}\nTicaret {score.TradeVolume:N0} · İtibar {score.Reputation:F0} · Hedef puanı {score.GoalPoints}",18));
        box.AddChild(Text("Yıllara göre nüfus",13));box.AddChild(new Sparkline{Values=state.AnnualHistory.Select(h=>(double)h.Population).ToArray(),CustomMinimumSize=new(0,65)});
        box.AddChild(Text("Yıllara göre itibar",13));box.AddChild(new Sparkline{Values=state.AnnualHistory.Select(h=>h.Reputation).ToArray(),CustomMinimumSize=new(0,55)});
        if(state.Dismissed&&state.Mode=="normal")box.AddChild(Button("Son değerlendirmeden yükle",()=>Act(new("restore_review"))));
        if(state.PeriodFinished&&!state.Dismissed)box.AddChild(Button("1700 sonrası serbest devam",()=>Act(new("free_play"))));
    }

    private void AddGranaryOptions(VBoxContainer box)
    {
        if (GranaryRelief.Available(state) is not { } warehouse) return;
        var stock = warehouse.Stock.GetValueOrDefault("wheat");
        var quota = state.Defs.Rules["istanbul_iase"].AnnualQuota["wheat"];
        var remaining = Math.Max(0, quota - state.Provisioning.GetValueOrDefault("wheat"));
        box.AddChild(new HSeparator());
        box.AddChild(Text($"Buğday stoku {stock:N0} · İstanbul’a kalan kota {remaining:N0}", 14));
        box.AddChild(Text($"Destek + kalıcı yenileme · {GranaryRelief.Cost(state):N0} akçe", 17));
        box.AddChild(Text($"{GranaryRelief.BuildWeeks} hafta sonra buğday ve arpa firesi yarıya iner.", 14));
        void Offer(string source, string label)
        {
            var button = Button(label, () => Act(new("granary_relief", source)));
            button.Name = "Relief_" + source;
            button.Disabled = !GranaryRelief.CanPay(state, source);
            if (button.Disabled) button.TooltipText = "Hazine, finansör veya kefil için yeterli nakit yok.";
            box.AddChild(button);
        }
        Offer("treasury", "Hazineden karşıla");
        if (!state.Features.Politics) return;
        if (state.Credit != null)
        {
            box.AddChild(Text("Yeni kredi için önce açık senedi kapatın.", 14));
            return;
        }
        foreach (var id in new[] { "vakif", "merchant" })
        {
            var quote = Sim.Politics.TermCredit.Quote(state, id);
            var name = id == "vakif" ? "Vakıf" : "Tüccarlar";
            Offer(id, $"{name} · {quote.DueWeek - state.Week} hafta · {quote.LenderClaim:N0} akçe");
        }
        box.AddChild(Text("Vakıf ulemanın, tüccar kredisi tüccarların gücünü artırır.", 14));
        box.AddChild(Text("Gecikmede itibar −5. Kefilin ödediği tutar borç kalır.", 14));
    }

    private void ShowCrisis()
    {
        if(crisis is not null){RemoveChild(crisis);crisis.QueueFree();crisis=null;}
        if(state.PendingEvent is null)return;
        var e=state.Defs.Events[state.PendingEvent];
        crisis=new PanelContainer{ZIndex=20};crisis.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        crisis.Position=Size/2-new Vector2(280,150);crisis.CustomMinimumSize=new(560,300);AddChild(crisis);
        crisis.GrowHorizontal=crisis.GrowVertical=GrowDirection.Both;
        var box=new VBoxContainer();crisis.AddChild(box);box.AddChild(Text("ŞEHİRDE BİR HADİSE",13));box.AddChild(Text(e.Title,26));
        var body=Text(Sim.Events.EventEngine.PendingText(state));body.AutowrapMode=TextServer.AutowrapMode.WordSmart;body.CustomMinimumSize=new(500,70);box.AddChild(body);
        for(var i=0;i<e.Options.Count;i++){var chosen=i;box.AddChild(Button(e.Options[i].Label,()=>Act(new("event_option",Value:chosen))));}
        if (e.Id == "bad_harvest") AddGranaryOptions(box);
    }
}
