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
    private readonly UI.Passage voyage = new();
    private readonly ShaderMaterial regionalAtmosphere = new();
    private static readonly string[] PlaceNames = ["Izmir","Venice","Amsterdam","Isfahan","Surat"];
    private Node3D? model;
    private readonly List<Node3D> visitingBoats=[];
    private CitySite viewed;
    private float range, reach, bearing, elevation;
    private Vector3 pivot;
    // A low camera looks above the roofs, which brings the hills and the sky into the frame.
    // Close to the houses it keeps them in the middle.
    private static float Raise(float angle,float most,float away)=>most*(1-Mathf.SmoothStep(.30f,.75f,angle))*Mathf.SmoothStep(20,95,away);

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
        var strip=new PanelContainer();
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
        for(int i=0;i<PlaceNames.Length;i++)
        {
            var id=(CitySite)i;
            var b=new Button{Text=i==0?"Back to Izmir  [Esc]":PlaceNames[i],Flat=true};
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
        if(OS.GetCmdlineUserArgs().Contains("--regional-preview"))TestRegions();
        if(OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--city-tour="))is string tour)Tour(tour["--city-tour=".Length..]);
    }

    /// The other city is built while the view is hidden by the colour of the sea.
    private void Travel(CitySite id)
    {
        if(viewed!=id)voyage.Travel(id!=CitySite.Izmir,()=>ShowRegion(id));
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
            Rest();
            PassSeasons(0,true);
            return;
        }
        var site=new Node3D();
        var ground=(ShaderMaterial)land.Duplicate();
        var water=(ShaderMaterial)sea.Duplicate();
        var leaf=(ShaderMaterial)foliage.Duplicate();
        var town=new Port();
        var fleet=new List<Node3D>();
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
        Rest();
        PassSeasons(0,true);
        placeTitle.Text=PlaceNames[(int)id]+"  ·  Preview";
        pivot=id==CitySite.Surat?new(1,1,0):new(0,1,id==CitySite.Amsterdam?1:-3);
        range=reach=id switch{CitySite.Amsterdam=>102,CitySite.Surat=>95,_=>110};
        if(UI.Motion.On)range=150;
        elevation=id==CitySite.Surat?.47f:.33f;
        bearing=id switch {CitySite.Venice=>-.29f,CitySite.Amsterdam=>.27f,CitySite.Surat=>-.18f,_=>.14f};
        PlaceCamera();
    }

    private void Leave()
    {
        visitingBoats.Clear();
        visited=null;
        frostFair=null;
        if(model==null)return;
        previewWorld.RemoveChild(model);
        model.QueueFree();
        model=null;
    }

    private void PlaceCamera()
    {
        var place=pivot+new Vector3(0,Mathf.Sin(elevation),Mathf.Cos(elevation)).Rotated(Vector3.Up,bearing)*range;
        place.Y=Mathf.Max(place.Y,(visited?.GroundAt(place.X,place.Z)??0)+5);
        regionalCamera.Position=place;
        regionalCamera.LookAt(pivot+Vector3.Up*Raise(elevation,12,range));
        regionalAtmosphere.SetShaderParameter("focus_distance",range);
    }

    private void Drift(float delta)
    {
        if(Mathf.Abs(range-reach)<.02f)return;
        range=UI.Motion.On?Mathf.Lerp(range,reach,1-Mathf.Exp(-6.5f*Mathf.Min(delta,.05f))):reach;
        PlaceCamera();
    }

    private void GalleryInput(InputEvent e)
    {
        if(e is InputEventMouseButton {Pressed:true} b)
            reach=Mathf.Clamp(reach*(b.ButtonIndex==MouseButton.WheelUp?.88f:b.ButtonIndex==MouseButton.WheelDown?1/.88f:1),Closest,135);
        if(e is InputEventMouseMotion m)
        {
            if(m.ButtonMask.HasFlag(MouseButtonMask.Right))
            {
                bearing-=m.Relative.X*.005f*panel.Scale.X;
                elevation=Mathf.Clamp(elevation+m.Relative.Y*.005f*panel.Scale.X,.17f,1.18f);
            }
            if((m.ButtonMask&(MouseButtonMask.Left|MouseButtonMask.Middle))!=0)
            {
                pivot-=new Vector3(m.Relative.X,0,m.Relative.Y/Mathf.Sin(elevation)).Rotated(Vector3.Up,bearing)*range*.00064f*panel.Scale.X;
                pivot=pivot.Clamp(new Vector3(-35,1,-25),new Vector3(35,1,18));
            }
        }
        PlaceCamera();
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if(e is not InputEventKey {Pressed:true,Echo:false} k || atlas?.Visible==true)return;
        if(k.Keycode is >=Key.F2 and <=Key.F4)
            Travel((CitySite)((int)k.Keycode-(int)Key.F2+1));
        else if(k.Keycode==Key.F6) Travel(CitySite.Surat);
        else if(!gallery.Visible)return;
        else if(k.Keycode==Key.Escape)Travel(CitySite.Izmir);
        else if(k.Keycode==Key.Right)Travel((CitySite)((int)viewed%4+1));
        else if(k.Keycode==Key.Left)Travel((CitySite)(((int)viewed+2)%4+1));
        else if(k.Keycode!=Key.M)return;
        GetViewport().SetInputAsHandled();
    }

    private async void TestRegions()
    {
        try
        {
            var original=State.CityId;
            foreach(var key in new[]{Key.F2,Key.F3,Key.F4,Key.F6,Key.Escape})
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
