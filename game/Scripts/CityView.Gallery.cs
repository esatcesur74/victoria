using Godot;

namespace Victoria;

public partial class CityView
{
    private ShaderMaterial[] regionalMaterials=[];
    private DirectionalLight3D? regionalSun;
    private readonly CanvasLayer gallery = new() { Layer=7, Visible=false };
    private readonly SubViewport previewWorld = new() {
        OwnWorld3D=true, Msaa3D=Viewport.Msaa.Msaa4X, RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled
    };
    private readonly SubViewportContainer panel = new() { Stretch=true, MouseFilter=MouseFilterEnum.Stop };
    private readonly Camera3D regionalCamera = new() { Fov=35, Near=.6f, Far=1100 };
    private readonly Label placeTitle = new();
    private readonly PanelContainer strip = new();
    private readonly UI.Passage voyage = new();
    private readonly ShaderMaterial regionalAtmosphere = new();
    private Node3D? model;
    private readonly List<Node3D> visitingBoats=[];
    private CitySite viewed;
    // The city that is governed. All but Izmir stand in the regional view, behind the interface.
    private CitySite home;
    private bool entering;
    private readonly Button[] places=new Button[Recipe.All.Length];
    private readonly Dictionary<string,Vector3> plots=[];
    private bool Visiting=>viewed!=home;
    /// The governed city stands complete and can be shown.
    public bool Stands=>!entering&&raising.IsCompleted&&working.IsCompleted;
    private float range, reach, bearing, elevation;
    private Vector3 pivot;
    // A low camera looks above the roofs, which brings the hills and the sky into the frame.
    // Close to the houses it keeps them in the middle.
    private static float Raise(float angle,float most,float away)=>most*(1-Mathf.SmoothStep(.30f,.75f,angle))*Mathf.SmoothStep(20,95,away);

    /// Shows the city of the current game.
    public async void Enter()
    {
        home=Recipe.SiteOf(State.CityId);
        for(int i=0;i<places.Length;i++)
        {
            places[i].Text=i==(int)home?$"Back to {Recipe.All[i].Name}  [Esc]":Recipe.All[i].Name;
            // The view of Izmir is the governor's own; it cannot be visited from elsewhere.
            places[i].Visible=i!=0||home==CitySite.Izmir;
        }
        if(entering)return;
        entering=true;
        try{while(viewed!=home)await ShowRegion(home);Sync();Dress();}
        finally{entering=false;}
    }

    // Behind the interface at home, above it on a visit.
    private void Dress()
    {
        gallery.Layer=Visiting?7:-1;
        strip.Visible=Visiting;
        QueueRedraw();
    }

    private void InstallGallery()
    {
        AddChild(gallery);
        gallery.AddChild(panel);
        panel.AddChild(previewWorld);
        GetViewport().SizeChanged+=FitGallery;
        FitGallery();
        panel.GuiInput+=GalleryInput;
        previewWorld.AddChild(regionalCamera);
        previewWorld.AddChild(new WorldEnvironment { Environment=sky });
        regionalAtmosphere.Shader=atmosphere.Shader;
        regionalAtmosphere.RenderPriority=100;
        regionalCamera.AddChild(new MeshInstance3D {
            Mesh=new QuadMesh{Size=new(2,2)},MaterialOverride=regionalAtmosphere,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin=500
        });
        gallery.AddChild(strip);
        strip.AddThemeStyleboxOverride("panel",new StyleBoxFlat{
            BgColor=new("1d1713ed"),ContentMarginLeft=18,ContentMarginRight=18,
            ContentMarginTop=8,ContentMarginBottom=8
        });
        var row=new HBoxContainer();
        row.AddThemeConstantOverride("separation",18);
        strip.AddChild(row);
        placeTitle.AddThemeColorOverride("font_color",new("f3d596"));
        placeTitle.AddThemeFontSizeOverride("font_size",19);
        row.AddChild(placeTitle);
        for(int i=0;i<Recipe.All.Length;i++)
        {
            var id=(CitySite)i;
            var b=places[i]=new Button{Flat=true};
            b.Pressed+=()=>Travel(id);
            row.AddChild(b);
        }
        var above=new CanvasLayer{Layer=8};
        AddChild(above);
        above.AddChild(voyage);
        voyage.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        VisibilityChanged+=Rest;
        strip.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom);
        strip.GrowHorizontal=GrowDirection.Both;
        strip.GrowVertical=GrowDirection.Begin;
        Enter();
        if(OS.GetCmdlineUserArgs().Contains("--regional-preview"))TestRegions();
        if(OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--city-tour="))is string tour)Tour(tour["--city-tour=".Length..]);
        if(OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--city-bench="))is string bench)Bench(bench["--city-bench=".Length..]);
    }

    /// The other city is built while the view is hidden by the colour of the sea.
    private void Travel(CitySite id)
    {
        if(viewed!=id&&!entering&&(id!=CitySite.Izmir||home==id))voyage.Travel(id!=home,()=>ShowRegion(id));
    }

    // Only the view that can be seen is drawn.
    private void Rest()
    {
        bool shown=IsVisibleInTree();
        world.Visible=shown&&!gallery.Visible;
        GetViewport().Disable3D=!world.Visible;
        previewWorld.RenderTargetUpdateMode=shown&&gallery.Visible ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
        FitGallery();
    }

    // The interface is laid out in its own units. The other cities are drawn in the pixels of the window, as Izmir is.
    private void FitGallery()
    {
        var window=GetWindow();
        float unit=1/Mathf.Max(.01f,window.GetFinalTransform().Scale.X);
        panel.Scale=Vector2.One*unit;
        panel.Size=window.GetVisibleRect().Size/unit;
        previewWorld.Msaa3D=window.Msaa3D;
    }

    /// How near the camera is and what lies in front of it.
    public Sound.Scene Listen()
    {
        if(gallery.Visible)
            return new(false,false,night,Mathf.Clamp((135-range)/85,0,1),viewed==CitySite.Isfahan?.12f:.9f,Mathf.Clamp(1.15f-pivot.Length()/45,.2f,1),viewed!.ToString()!.ToLowerInvariant(),weather.Rain);
        // The gulf lies to the south of the quay, at about z=12; the houses stand around the origin.
        return new(false,false,night,Mathf.Clamp((160-distance)/105,0,1),Mathf.Clamp(1-(8-focus.Z)/42,.05f,1),Mathf.Clamp(1.2f-new Vector2(focus.X,focus.Z).Length()/48,.1f,1),"",weather.Rain);
    }

    // The view on screen stays as it is until the other city stands complete.
    private async Task ShowRegion(CitySite id)
    {
        if(viewed==id)return;
        if(id==CitySite.Izmir)
        {
            Leave();
            viewed=id;
            gallery.Visible=false;
            Dress();
            Rest();
            PassSeasons(0,true);
            Sync();
            return;
        }
        await raising; // one town at a time
        var site=new Node3D();
        var ground=(ShaderMaterial)land.Duplicate();
        var water=(ShaderMaterial)sea.Duplicate();
        var leaf=(ShaderMaterial)foliage.Duplicate();
        var town=new Port();
        var fleet=new List<Node3D>();
        if(id==home)town.Reserve(State.Defs.Slots);
        await town.BuildRegion(id,site,ground,water,leaf,fleet);
        Leave();
        viewed=id;
        visited=town;
        model=site;
        visitingBoats.AddRange(fleet);
        regionalMaterials=[ground,water,leaf];
        model.AddChild(regionalSun=(DirectionalLight3D)sun.Duplicate());
        model.AddChild(new MeshInstance3D { Mesh=new PlaneMesh{Size=new(1500,1500)},MaterialOverride=water,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
        previewWorld.AddChild(model);
        frostFair=model.GetNodeOrNull<Node3D>("FrostFair");
        regionalAtmosphere.SetShaderParameter("twilight",night?1f:0f);
        gallery.Visible=true;
        Dress();
        Rest();
        PassSeasons(0,true);
        placeTitle.Text=Recipe.Of(id).Name+"  ·  Preview";
        (pivot,range,elevation,bearing)=Recipe.Of(id).View;
        reach=range;
        if(UI.Motion.On&&Visiting)range=150;
        plots.Clear();
        if(!Visiting)foreach(var slot in State.Defs.Slots)plots[slot.Id]=town.PlotAt(slot.Id)??Site(town,slot);
        Sync();
        PlaceCamera();
        await working;
    }

    // For a plot the city had no room for: the mark alone moves to the nearest dry ground, or to the shore for a coast plot.
    private static Vector3 Site(Port town,Sim.Data.SlotDef slot)
    {
        var plan=Port.Plot(slot);
        for(float away=0;away<30;away+=1.5f)
            for(int i=0;i<(away==0?1:16);i++)
            {
                var at=plan+Vector2.FromAngle(i*Mathf.Tau/16)*away;
                float height=town.GroundAt(at.X,at.Y);
                if(height<.25f)continue;
                if(slot.Type=="coast"&&Enumerable.Range(0,8).All(k=>{var near=at+Vector2.FromAngle(k*Mathf.Tau/8)*3;return town.GroundAt(near.X,near.Y)>.05f;}))continue;
                return new(at.X,height+1.15f,at.Y);
            }
        return new(plan.X,1.15f,plan.Y);
    }

    private void Leave()
    {
        visitingBoats.Clear();
        visited=null;
        frostFair=null;
        if(model==null)return;
        if(businesses?.GetParent()==model)businesses=null;
        if(home!=CitySite.Izmir)signature=null;
        previewWorld.RemoveChild(model);
        model.QueueFree();
        model=null;
    }

    private void PlaceCamera()
    {
        // Close to a hillside town the view turns about the ground itself, from afar about the level of the plain.
        float hill=0;
        if(range<95&&visited!=null)
            for(int i=0;i<9;i++)hill+=visited.GroundAt(pivot.X+(i%3-1)*3,pivot.Z+(i/3-1)*3)/9;
        var centre=pivot with{Y=Mathf.Lerp(Mathf.Max(pivot.Y,hill+1),pivot.Y,Mathf.SmoothStep(30,95,range))};
        var place=centre+new Vector3(0,Mathf.Sin(elevation),Mathf.Cos(elevation)).Rotated(Vector3.Up,bearing)*range;
        place.Y=Mathf.Max(place.Y,(visited?.GroundAt(place.X,place.Z)??0)+5);
        regionalCamera.Position=place;
        regionalCamera.LookAt(centre+Vector3.Up*Raise(elevation,12,range));
        regionalAtmosphere.SetShaderParameter("focus_distance",range);
        if(Visiting)return;
        if(!entering)Clouds?.Invoke(Veil);
        QueueRedraw();
    }

    private const float Outermost=135;
    private float Veil=>.62f*Mathf.SmoothStep(108,Outermost,range);

    private void Drift(float delta)
    {
        if(Mathf.Abs(range-reach)<.02f)return;
        range=UI.Motion.On?Mathf.Lerp(range,reach,1-Mathf.Exp(-6.5f*Mathf.Min(delta,.05f))):reach;
        PlaceCamera();
    }

    private void GalleryInput(InputEvent e)
    {
        // Drawing back beyond the farthest view of one's own city opens the map.
        if(!Visiting&&e is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.WheelDown}&&reach>=Outermost-.1f&&range>Outermost-10){Leaving?.Invoke();return;}
        // At home the city view passes on what it receives, already in the units of the interface.
        float scale=Visiting?panel.Scale.X:1;
        if(e is InputEventMouseButton {Pressed:true} b)
            reach=Mathf.Clamp(reach*(b.ButtonIndex==MouseButton.WheelUp?.88f:b.ButtonIndex==MouseButton.WheelDown?1/.88f:1),Closest,Outermost);
        if(e is InputEventMouseMotion m)
        {
            if(m.ButtonMask.HasFlag(MouseButtonMask.Right))
            {
                bearing-=m.Relative.X*.005f*scale;
                elevation=Mathf.Clamp(elevation+m.Relative.Y*.005f*scale,.17f,1.18f);
            }
            if((m.ButtonMask&(MouseButtonMask.Left|MouseButtonMask.Middle))!=0)
            {
                pivot-=new Vector3(m.Relative.X,0,m.Relative.Y/Mathf.Sin(elevation)).Rotated(Vector3.Up,bearing)*range*.00064f*scale;
                float side=Recipe.Of(viewed).Surveyed?46:35;pivot=pivot.Clamp(new Vector3(-side,1,-25),new Vector3(side,1,18));
            }
        }
        PlaceCamera();
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if(e is not InputEventKey {Pressed:true,Echo:false} k || atlas?.Visible==true)return;
        int last=Recipe.All.Length-1;
        if(k.Keycode is >=Key.F2 and <=Key.F4)
            Travel((CitySite)((int)k.Keycode-(int)Key.F2+1));
        else if(k.Keycode is >=Key.F6 and <=Key.F8&&(int)k.Keycode-(int)Key.F6+4<=last)
            Travel((CitySite)((int)k.Keycode-(int)Key.F6+4));
        else if(!Visiting)return;
        else if(k.Keycode==Key.Escape)Travel(home);
        else if(k.Keycode==Key.Right)Travel((CitySite)((int)viewed%last+1));
        else if(k.Keycode==Key.Left)Travel((CitySite)(((int)viewed+last-2)%last+1));
        else if(k.Keycode!=Key.M)return;
        GetViewport().SetInputAsHandled();
    }

    private async void TestRegions()
    {
        try
        {
            var original=State.CityId;
            foreach(var key in new[]{Key.F2,Key.F3,Key.F4,Key.F6,Key.F7,Key.F8,Key.Right,Key.Right,Key.Right,Key.Right,Key.Right,Key.Right,Key.Escape})
            {
                for(int i=0;i<3;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                GetViewport().PushInput(new InputEventKey {Keycode=key,Pressed=true});
                do await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);while(voyage.Travelling);
                for(int i=0;i<4;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(State.CityId!=original || (key==Key.Escape)==gallery.Visible)
                    throw new InvalidOperationException("Gallery navigation");
                if(key==Key.Escape)break;
                if(model==null || model.GetNodeOrNull<MeshInstance3D>(viewed.ToString())==null)
                    throw new InvalidOperationException("Missing city geometry");
                if(DisplayServer.GetName()!="headless")
                {
                    await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    var path=ProjectSettings.GlobalizePath($"res://../.tools/{viewed}.png");
                    if(GetViewport().GetTexture().GetImage().SavePng(path)!=Error.Ok)throw new IOException(path);
                }
                GD.Print(viewed);
            }
            GD.Print("REGIONAL PREVIEW PASS");
            GetTree().Quit();
        }
        catch(Exception error){GD.PushError(error.ToString());GetTree().Quit(2);}
    }
}
