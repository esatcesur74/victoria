using Godot;
using Victoria.UI;

namespace Victoria;

public partial class CityView
{
    private readonly CanvasLayer gallery = new() { Layer=7, Visible=false };
    private readonly SubViewport previewWorld = new() {
        OwnWorld3D=true, Msaa3D=Viewport.Msaa.Msaa4X, RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled
    };
    private readonly Camera3D regionalCamera = new() { Fov=35, Near=.55f, Far=350 };
    private readonly Label placeTitle = new();
    private readonly ShaderMaterial regionalAtmosphere = new();
    private static readonly string[] PlaceNames = ["İzmir","Venice","Amsterdam","Isfahan","Surat"];
    private Node3D? model;
    private readonly List<MeshInstance3D> visitingBoats=[];
    private CitySite viewed;
    private float range, bearing, elevation;
    private Vector3 pivot;

    private void InstallGallery()
    {
        AddChild(gallery);
        var panel=new TextureRect { ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
            TextureFilter=TextureFilterEnum.Linear, MouseFilter=MouseFilterEnum.Stop };
        gallery.AddChild(panel);
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        panel.AddChild(previewWorld);
        // Downsample the city without rescaling controls or pointer coordinates.
        void FitPreview()
        {
            var size=panel.Size;
            if(size.X<1 || size.Y<1)return;
            float scale=Mathf.Clamp(2880f/size.X,1f,2f);
            previewWorld.Size=new(Mathf.RoundToInt(size.X*scale),Mathf.RoundToInt(size.Y*scale));
        }
        panel.Resized+=FitPreview;
        FitPreview();
        panel.Texture=previewWorld.GetTexture();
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
            BgColor=new("161914ed"),BorderColor=Ui.Gold,BorderWidthTop=2,
            ContentMarginLeft=24,ContentMarginRight=24,
            ContentMarginTop=8,ContentMarginBottom=8
        });
        var row=new HBoxContainer();
        row.AddThemeConstantOverride("separation",18);
        strip.AddChild(row);
        Ui.Style(placeTitle,"AB",20,Ui.GoldLight);
        row.AddChild(placeTitle);
        for(int i=0;i<PlaceNames.Length;i++)
        {
            var id=(CitySite)i;
            var b=new Button{Text=i==0?"Return to İzmir  [Esc]":PlaceNames[i],Flat=true};
            Ui.Style(b,"AB",17,Ui.Cream);
            b.AddThemeColorOverride("font_hover_color",Ui.Gold);
            b.Pressed+=()=>ShowRegion(id);
            row.AddChild(b);
        }
        row.AddChild(Ui.Text("Light  [N]","AI",16,Ui.Gold));
        strip.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom);
        strip.GrowHorizontal=GrowDirection.Both;
        strip.GrowVertical=GrowDirection.Begin;
        if(OS.GetCmdlineUserArgs().Contains("--regional-preview"))TestRegions();
    }

    private void ShowRegion(CitySite id)
    {
        if(viewed==id)return;
        visitingBoats.Clear();
        regionalSun=null;regionalGround=null;regionalWater=null;
        if(model!=null){previewWorld.RemoveChild(model);model.QueueFree();model=null;}
        viewed=id;
        gallery.Visible=id!=CitySite.Izmir;
        cityBuffer.RenderTargetUpdateMode=gallery.Visible?SubViewport.UpdateMode.Disabled:SubViewport.UpdateMode.WhenVisible;
        previewWorld.RenderTargetUpdateMode=gallery.Visible ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
        if(!gallery.Visible)return;
        model=new Node3D();
        previewWorld.AddChild(model);
        regionalSun=(DirectionalLight3D)sun.Duplicate();
        model.AddChild(regionalSun);
        var ground=(ShaderMaterial)land.Duplicate();
        var water=(ShaderMaterial)sea.Duplicate();
        new Port().BuildRegion(id,model,ground,water,foliage,visitingBoats);
        if(id!=CitySite.Isfahan)
            model.AddChild(new MeshInstance3D { Mesh=new PlaneMesh{Size=new(400,400)},MaterialOverride=water,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
        regionalAtmosphere.SetShaderParameter("basin",id==CitySite.Isfahan);
        regionalGround=ground;regionalWater=water;
        Lighting();
        placeTitle.Text=PlaceNames[(int)id]+"  ·  Preview";
        pivot=new(0,1,id==CitySite.Amsterdam?1:-3);
        range=id==CitySite.Amsterdam?113:105;
        elevation=.65f;
        bearing=id switch {CitySite.Venice=>-.29f,CitySite.Amsterdam=>.27f,CitySite.Surat=>-.18f,_=>.14f};
        PlaceCamera();
    }

    private void PlaceCamera()
    {
        regionalCamera.Position=pivot+new Vector3(0,Mathf.Sin(elevation),Mathf.Cos(elevation)).Rotated(Vector3.Up,bearing)*range;
        regionalCamera.LookAt(pivot);
        regionalAtmosphere.SetShaderParameter("focus_distance",range);
    }

    private void GalleryInput(InputEvent e)
    {
        if(e is InputEventMouseButton {Pressed:true} b)
            range=Mathf.Clamp(range*(b.ButtonIndex==MouseButton.WheelUp?.88f:b.ButtonIndex==MouseButton.WheelDown?1/.88f:1),24,135);
        if(e is InputEventMouseMotion m)
        {
            if(m.ButtonMask.HasFlag(MouseButtonMask.Right))
            {
                bearing-=m.Relative.X*.005f;
                elevation=Mathf.Clamp(elevation+m.Relative.Y*.005f,.49f,1.18f);
            }
            if((m.ButtonMask&(MouseButtonMask.Left|MouseButtonMask.Middle))!=0)
            {
                pivot-=new Vector3(m.Relative.X,0,m.Relative.Y/Mathf.Sin(elevation)).Rotated(Vector3.Up,bearing)*range*.00064f;
                pivot=pivot.Clamp(new Vector3(-35,1,-25),new Vector3(35,1,18));
            }
        }
        PlaceCamera();
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if(e is not InputEventKey {Pressed:true,Echo:false} k || !IsVisibleInTree() || atlas?.Visible==true)return;
        if(k.Keycode==Key.N){
            ambience=(Ambience)(((int)ambience+1)%3);
            Lighting();
        }
        else if(k.Keycode is >=Key.F2 and <=Key.F4)
            ShowRegion((CitySite)((int)k.Keycode-(int)Key.F2+1));
        else if(k.Keycode==Key.F6) ShowRegion(CitySite.Surat);
        else if(!gallery.Visible)return;
        else if(k.Keycode==Key.Escape)ShowRegion(CitySite.Izmir);
        else if(k.Keycode==Key.Right)ShowRegion((CitySite)((int)viewed%4+1));
        else if(k.Keycode==Key.Left)ShowRegion((CitySite)(((int)viewed+2)%4+1));
        else if(k.Keycode!=Key.M)return;
        GetViewport().SetInputAsHandled();
    }

    private async Task CaptureLight(string cityName,Viewport target)
    {
        foreach(var mode in new[]{Ambience.GoldenHour,Ambience.Night}){
            ambience=mode;Lighting();
            for(int i=0;i<4;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            var path=ProjectSettings.GlobalizePath($"res://../.tools/{cityName}-{mode}.png");
            if(target.GetTexture().GetImage().SavePng(path)!=Error.Ok)throw new IOException(path);
        }
        ambience=Ambience.Day;Lighting();
    }

    private async void TestRegions()
    {
        try
        {
            var original=State.CityId;
            if(DisplayServer.GetName()!="headless" && OS.GetCmdlineUserArgs().Contains("--street-preview")){
                for(int i=0;i<10;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                var izmir=ProjectSettings.GlobalizePath("res://../.tools/Izmir.png");
                if(GetViewport().GetTexture().GetImage().SavePng(izmir)!=Error.Ok)throw new IOException(izmir);
                focus=new(13,1.7f,4);distance=33;pitch=.44f;yaw=-.4f;MoveCamera();
                for(int i=0;i<4;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                var street=ProjectSettings.GlobalizePath("res://../.tools/Izmir-street.png");
                if(cityBuffer.GetTexture().GetImage().SavePng(street)!=Error.Ok)throw new IOException(street);
                await CaptureLight("Izmir",cityBuffer);
                focus=new(0,1,-22);distance=99;pitch=.43f;yaw=.08f;MoveCamera();
                for(int i=0;i<5;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                var hills=ProjectSettings.GlobalizePath("res://../.tools/Izmir-hills.png");
                if(GetViewport().GetTexture().GetImage().SavePng(hills)!=Error.Ok)throw new IOException(hills);
                ResetView();
            }
            foreach(var key in new[]{Key.F2,Key.F3,Key.F4,Key.F6,Key.Escape})
            {
                for(int i=0;i<3;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                GetViewport().PushInput(new InputEventKey {Keycode=key,Pressed=true});
                GetViewport().PushInput(new InputEventKey {Keycode=key,Pressed=false});
                for(int i=0;i<4;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                var expected=key switch { Key.F2=>CitySite.Venice, Key.F3=>CitySite.Amsterdam,
                    Key.F4=>CitySite.Isfahan, Key.F6=>CitySite.Surat, _=>CitySite.Izmir };
                if(State.CityId!=original || (key==Key.Escape)==gallery.Visible || viewed!=expected)
                    throw new InvalidOperationException($"Gallery navigation {key}: expected {expected}, got {viewed}");
                if(key==Key.Escape)break;
                if(model==null || model.GetNodeOrNull<MeshInstance3D>(viewed.ToString())==null)
                    throw new InvalidOperationException("Missing city geometry");
                if(DisplayServer.GetName()!="headless")
                {
                    await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    var path=ProjectSettings.GlobalizePath($"res://../.tools/{viewed}.png");
                    if(GetViewport().GetTexture().GetImage().SavePng(path)!=Error.Ok)throw new IOException(path);
                }
                if(DisplayServer.GetName()!="headless" && OS.GetCmdlineUserArgs().Contains("--street-preview"))
                {
                    if(viewed==CitySite.Isfahan || viewed==CitySite.Surat){
                        range=83;elevation=.39f;pivot=new(0,2,-23);
                        PlaceCamera();
                        for(int i=0;i<4;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                        var vista=ProjectSettings.GlobalizePath($"res://../.tools/{viewed}-hills.png");
                        if(GetViewport().GetTexture().GetImage().SavePng(vista)!=Error.Ok)throw new IOException(vista);
                    }
                    if(viewed==CitySite.Amsterdam){
                        pivot=new(-28,2,-14);range=26;bearing=-.21f;elevation=.431f;
                        PlaceCamera();
                        for(int i=0;i<5;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                        var mill=ProjectSettings.GlobalizePath("res://../.tools/Amsterdam-mill.png");
                        if(GetViewport().GetTexture().GetImage().SavePng(mill)!=Error.Ok)throw new IOException(mill);
                        bearing=.27f;
                    }
                    if(viewed==CitySite.Venice){
                        pivot=new(2,2.9f,-7);range=26;bearing=.29f;elevation=.406f;
                        PlaceCamera();
                        for(int i=0;i<6;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                        var square=ProjectSettings.GlobalizePath("res://../.tools/Venice-square.png");
                        if(GetViewport().GetTexture().GetImage().SavePng(square)!=Error.Ok)throw new IOException(square);
                        bearing=-.29f;
                    }
                    range=36; elevation=.48f;
                    pivot=viewed switch{CitySite.Amsterdam=>new(6,1,9),CitySite.Venice=>new(5,1,14),
                        CitySite.Surat=>new(-6,1,0),_=>new(0,1,0)};
                    PlaceCamera();
                    for(int i=0;i<18;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                    await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    var file=ProjectSettings.GlobalizePath($"res://../.tools/{viewed}-street.png");
                    if(GetViewport().GetTexture().GetImage().SavePng(file)!=Error.Ok)throw new IOException(file);
                    await CaptureLight(viewed.ToString(),GetViewport());
                }
                GD.Print(viewed);
            }
            GD.Print("REGIONAL PREVIEW PASS");
            GetTree().Quit();
        }
        catch(Exception error){GD.PushError(error.ToString());GetTree().Quit(2);}
    }
}
