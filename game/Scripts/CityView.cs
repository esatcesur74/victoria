using Godot;
using Sim.Core;

namespace Victoria;

public partial class CityView : Control
{
    public SimState State { get; set; } = null!;
    public string Overlay { get; set; } = "Şehir";
    public Action<string>? Selected;
    public string? Active { get; set; }
    internal Camera3D? ViewCamera => cityBuffer.GetCamera3D();
    private readonly Camera3D camera = new() { Fov=35, Near=.55f, Far=350 };
    private readonly DirectionalLight3D sun = new()
    {
        RotationDegrees=new(-33,-54,0), ShadowEnabled=true, DirectionalShadowMaxDistance=222,
        ShadowBias=.024f, ShadowNormalBias=.78f, LightAngularDistance=.62f, LightColor=new("ffe0b1")
    };
    private readonly Godot.Environment sky=new()
    {
        BackgroundMode=Godot.Environment.BGMode.Color, BackgroundColor=new("a3b5c9"),
        AmbientLightSource=Godot.Environment.AmbientSource.Color, AmbientLightColor=new("d2dbf8"),
        FogEnabled=true, FogDensity=.00055f, FogLightColor=new("b3bac4"), FogSkyAffect=0,
        TonemapMode=Godot.Environment.ToneMapper.Linear
    };
    private readonly ShaderMaterial land=new(), sea=new(), foliage=new(), atmosphere=new();
    private readonly Node3D world=new();
    private readonly SubViewport cityBuffer=new(){OwnWorld3D=true,Msaa3D=Viewport.Msaa.Msaa4X};
    private Vector2 PixelRatio=Vector2.One;
    private readonly List<(MeshInstance3D ship,Vector3 origin)> boats=[];
    private MeshInstance3D? businesses;
    private string? signature, hover;
    private Vector3 focus;
    private float distance, yaw, pitch, clock;
    private readonly StyleBoxFlat tag=new() { BgColor=new("121a25f7"), BorderColor=new("ffffff36") };
    private bool night, showPlots;
    public bool IsNight => night;
    public Action<bool>? PlotsChanged;
    public void TogglePlots(){showPlots=!showPlots;PlotsChanged?.Invoke(showPlots);QueueRedraw();}
    private readonly Node3D lamps=new();
    public override void _Ready()
    {
        tag.SetCornerRadiusAll(7);
        tag.SetBorderWidthAll(1);
        MouseFilter=MouseFilterEnum.Stop;
        MouseExited+=()=>{hover=null; QueueRedraw();};
        var display=new TextureRect{ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
            TextureFilter=TextureFilterEnum.Linear,MouseFilter=MouseFilterEnum.Ignore,ShowBehindParent=true};
        AddChild(display);
        display.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        display.AddChild(cityBuffer);
        cityBuffer.AddChild(world);
        display.Texture=cityBuffer.GetTexture();
        void FitCity()
        {
            if(Size.X<1 || Size.Y<1)return;
            float scale=Mathf.Clamp(2320f/Size.X,1,2);
            cityBuffer.Size=new(Mathf.RoundToInt(Size.X*scale),Mathf.RoundToInt(Size.Y*scale));
            PixelRatio=(Vector2)cityBuffer.Size/Size;
            float fraction=Size.Y/GetViewportRect().Size.Y;
            camera.Fov=Mathf.RadToDeg(2*Mathf.Atan(Mathf.Tan(Mathf.DegToRad(17.5f))*fraction));
            QueueRedraw();
        }
        Resized+=FitCity;
        FitCity();
        world.AddChild(camera);
        world.AddChild(sun);
        atmosphere.Shader=GD.Load<Shader>("res://Art/atmosphere.gdshader");
        atmosphere.RenderPriority=100;
        camera.AddChild(new MeshInstance3D{
            Mesh=new QuadMesh{Size=new(2,2)}, MaterialOverride=atmosphere,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin=500
        });
        world.AddChild(new WorldEnvironment{Environment=sky});
        // Only the 3D view needs multisampling.
        land.Shader=GD.Load<Shader>("res://Art/port.gdshader");
        sea.Shader=GD.Load<Shader>("res://Art/gulf.gdshader");
        land.SetShaderParameter("atlas",GD.Load<Texture2D>("res://Art/materials.png"));
        foreach(string surface in new[]{"aerial_grass_rock","brick_wall_02","clay_roof_tiles",
            "grassy_cobblestone","rock_face_03","rough_plaster_03"})
            land.SetShaderParameter(surface,GD.Load<Texture2D>($"res://Art/Surfaces/{surface}.jpg"));
        world.AddChild(new MeshInstance3D{ Mesh=new PlaneMesh{Size=new(500,500)},MaterialOverride=sea,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
        foliage.Shader=GD.Load<Shader>("res://Art/foliage.gdshader");
        foliage.SetShaderParameter("foliage",GD.Load<Texture2D>("res://Art/foliage.png"));
        new Port().Build(world,land,foliage,sea);
        world.AddChild(lamps);
        foreach(var (x,z) in new[]{(4,6),(10,9),(17,13),(-4,7),(18,1),(-14,6),(27,-25)})
        {
            var lamp=new OmniLight3D{Position=Port.Ground(x,z)+Vector3.Up*2.5f,LightColor=new("ff913e"),
                LightEnergy=1.48f,OmniRange=7,OmniAttenuation=1.24f};
            lamps.AddChild(lamp);
        }
        BoatKind[] fleet=[BoatKind.Lighter,BoatKind.Lateen,BoatKind.Dhow,BoatKind.Fluyt,BoatKind.Lateen];
        var contacts=new Vector4[12];
        foreach(var (x,z,angle) in new[]{(-7,14,.8f),(6,20,-.3f),(25,26,.83f),(-20,24,1.1f),(34,31,1.6f)})
        {
            var kind=fleet[boats.Count];
            var ship=Port.MakeBoat(world,land,kind);
            ship.Position=new(x,0,z);
            ship.Rotation=new(0,angle,0);
            ship.Scale=Vector3.One*new[]{.77f,.77f,.86f,.90f,.74f}[boats.Count];
            contacts[boats.Count]=Port.WaterContact(ship,kind);
            boats.Add((ship,new(x,0,z)));
        }
        sea.SetShaderParameter("moorings",contacts);
        sea.SetShaderParameter("boat_count",boats.Count);
        Lighting();
        ResetView();
        Sync();
        InstallGallery();
    }

    public void Sync()
    {
        var key=string.Join('|',State.Buildings.Select(b=>$"{b.SlotId}:{b.DefId}:{b.ConstructionWeeks>0}"));
        if(key!=signature)
        {
            businesses?.QueueFree();
            businesses=new Port().Businesses(world,land,foliage,State);
            signature=key;
        }
        QueueRedraw();
    }

    private enum Ambience { Day, GoldenHour, Night }
    private Ambience ambience;
    private DirectionalLight3D? regionalSun;
    private ShaderMaterial? regionalGround, regionalWater;
    public void ToggleNight(){ambience=night?Ambience.Day:Ambience.Night;Lighting();}
    private void Lighting()
    {
        night=ambience==Ambience.Night;
        bool evening=ambience==Ambience.GoldenHour;
        float darkness=night?1:evening?.36f:0;
        foreach(var material in new[]{atmosphere,land,sea,regionalAtmosphere,regionalGround,regionalWater}){
            if(material?.Shader==null)continue;
            material.SetShaderParameter("twilight",darkness);
        }
        lamps.Visible=night;
        foreach(var light in new[]{sun,regionalSun}){
            if(!GodotObject.IsInstanceValid(light))continue;
            light!.RotationDegrees=night?new(-49,36,0):evening?new(-18,-62,0):new(-33,-54,0);
            light.LightEnergy=night?.315f:evening?1.19f:1.025f;
            light.LightColor=night?new("94b2ea"):evening?new("ffb273"):new("ffe4bd");
        }
        sky.AmbientLightColor=night?new("97afdb"):evening?new("d9c2c1"):new("d2dbf8");
        sky.AmbientLightEnergy=night?.22f:evening?.39f:.49f;
        sky.FogLightColor=night?new("2f4365"):evening?new("dd9565"):new("aeb7c0");
        sky.BackgroundColor=night?new("18263c"):evening?new("e7ad84"):new("a3b5c9");
        sky.FogDensity=night?.00081f:evening?.00108f:.00055f;
    }

    private void MoveCamera()
    {
        focus.X=Mathf.Clamp(focus.X,-39,43);
        focus.Z=Mathf.Clamp(focus.Z,-24,24);
        focus.Y=Mathf.Max(1,Port.Height(focus.X,focus.Z));
        camera.Position=focus+new Vector3(0,Mathf.Sin(pitch),Mathf.Cos(pitch)).Rotated(Vector3.Up,yaw)*distance;
        camera.Position=new(camera.Position.X,Mathf.Max(camera.Position.Y,Port.Height(camera.Position.X,camera.Position.Z)+4),camera.Position.Z);
        camera.LookAt(focus);
        hover=null;
        atmosphere.SetShaderParameter("focus_distance",camera.Position.DistanceTo(focus));
        QueueRedraw();
    }

    internal void InspectHarbour()
    {
        focus=new(5,1,2);distance=67;yaw=-.49f;pitch=.56f;MoveCamera();
    }

    public void HillView()
    {
        focus=new(3,1,-6);distance=103;yaw=2.71f;pitch=.545f;MoveCamera();
    }

    public void ResetView()
    {
        focus=new(-10,1,-6);distance=112;yaw=-.29f;pitch=.55f;MoveCamera();
    }
    public override void _Process(double delta)
    {
        clock+=(float)delta;
        if(gallery.Visible)
        {
            for(int i=0;i<visitingBoats.Count;i++)
            {
                var vessel=visitingBoats[i];
                var wave=Mathf.Sin(clock*1.18f+i*1.73f);
                vessel.Position=new(vessel.Position.X,.032f*wave,vessel.Position.Z);
                vessel.Rotation=new(.009f*wave,vessel.Rotation.Y,.021f*Mathf.Cos(clock+i));
            }
        }
        for(int i=0;i<boats.Count;i++)
        {
            var (ship,origin)=boats[i];
            ship.Position=origin+Vector3.Up*.045f*Mathf.Sin(clock*1.35f+i);
            ship.Rotation=new(.016f*Mathf.Cos(clock+i),ship.Rotation.Y,.032f*Mathf.Sin(clock*1.1f+i));
        }
    }

    internal Vector2 Screen(Sim.Data.SlotDef slot)
    {
        var point=Port.Plot(slot);
        var pos=Port.Ground(point.X,point.Y)+Vector3.Up*1.15f;
        return camera.IsPositionBehind(pos)?new(-900,-900):camera.UnprojectPosition(pos)/PixelRatio;
    }

    private string? Hit(Vector2 point)
    {
        var nearest=State.Defs.Slots.MinBy(s=>Screen(s).DistanceSquaredTo(point));
        return nearest!=null && Screen(nearest).DistanceTo(point)<Mathf.Clamp(2600/distance,19,54)?nearest.Id:null;
    }

    public override void _Draw()
    {
        if(State is null || !camera.IsInsideTree())return;
        var labels=new List<(Vector2 Point, string Text, Color Color)>();
        foreach(var slot in State.Defs.Slots)
        {
            var id=slot.Id;
            var pos=Screen(slot);
            if(!new Rect2(Vector2.Zero,Size).HasPoint(pos))continue;
            var b=State.Buildings.FirstOrDefault(b=>b.SlotId==id);
            bool highlight=id==hover || id==Active;
            if(!highlight && !showPlots && (b is null || Overlay=="Şehir"))continue;
            var color=new Color(b==null || highlight?"72e5c7":"f5f7fb");
            if(b!=null)color=Overlay switch
            {
                "Mülkiyet"=>b.OwnerId=="state"?new("73c8fc"):b.OwnerId=="vakif"?new("88ce83"):new("ffbc69"),
                "Memnuniyet"=>Colors.IndianRed.Lerp(Colors.YellowGreen,(float)State.Pops.Average(p=>p.Satisfaction)/100),
                "Topluluk"=>State.Owners.First(o=>o.Id==b.OwnerId).Millet=="muslim"?new("64cfc1"):new("d992dd"),
                "Kârlılık"=>b.Profit>=0?new("9bdd73"):new("f28368"),
                _=>color
            };
            if(b is null)
            {
                DrawCircle(pos,12,new Color("121a25"));
                DrawArc(pos,11,0,Mathf.Tau,24,color,1.5f,true);
                DrawLine(pos-Vector2.Right*5,pos+Vector2.Right*5,color,2,true);
                DrawLine(pos-Vector2.Up*5,pos+Vector2.Up*5,color,2,true);
                if(!highlight)continue;
            }
            var radius=highlight?9:Overlay=="Şehir"?4:8;
            if(b!=null)
            {
                DrawCircle(pos,radius+2,new Color("121a25"));
                DrawCircle(pos,radius,color);
            }
            if(!highlight && Overlay=="Şehir")DrawCircle(pos,2,new Color("2d4052"));
            if(!highlight)continue;
            var label=b==null?slot.Name:State.Defs.Buildings[b.DefId].Name;
            labels.Add((pos,label,color));
        }
        foreach(var (pos,label,color) in labels)
        {
            var font=GetThemeDefaultFont();
            float w=font.GetStringSize(label,fontSize:17).X+26;
            bool aboveClear=pos.Y>128 && !State.Defs.Slots.Any(s=>{
                var p=Screen(s);
                return (showPlots || State.Buildings.Any(b=>b.SlotId==s.Id)) &&
                    Mathf.Abs(p.X-pos.X)<w/2+10 && pos.Y-p.Y is >10 and <59;
            });
            var box=new Rect2(new Vector2(Mathf.Clamp(pos.X-w/2,1,Size.X-w-1),pos.Y+(aboveClear?-50:15)),new(w,31));
            DrawStyleBox(tag,box);
            DrawString(font,box.Position+new Vector2(0,21),label,HorizontalAlignment.Center,w,17,new Color("f6f8fc"));
        }
    }

    public override void _GuiInput(InputEvent e)
    {
        if(e is InputEventMouseMotion m)
        {
            if(m.ButtonMask.HasFlag(MouseButtonMask.Right))
            {
                yaw-=m.Relative.X*.005f;
                pitch=Mathf.Clamp(pitch+m.Relative.Y*.004f,.43f,1.28f);
                MoveCamera();
            }
            if(m.ButtonMask.HasFlag(MouseButtonMask.Middle))
            {
                focus-=new Vector3(m.Relative.X,0,m.Relative.Y/Mathf.Sin(pitch)).Rotated(Vector3.Up,yaw)*distance*.00068f;
                MoveCamera();
            }
            var next=Hit(m.Position);
            if(next!=hover){hover=next;QueueRedraw();}
        }
        if(e is not InputEventMouseButton {Pressed:true} mouse)return;
        if(mouse.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            float next=Mathf.Clamp(distance*(mouse.ButtonIndex==MouseButton.WheelUp?.86f:1/.86f),26,160);
            var ray=camera.ProjectRayNormal(mouse.Position*PixelRatio);
            if(ray.Y<-.05f)
            {
                var target=camera.Position+ray*((focus.Y-camera.Position.Y)/ray.Y);
                focus=focus.Lerp(target,1-next/distance);
            }
            distance=next;
            MoveCamera();
            hover=Hit(mouse.Position);
        }
        if(mouse.ButtonIndex==MouseButton.Left && Hit(mouse.Position) is string id)
        {
            Active=id;Selected?.Invoke(id);QueueRedraw();
        }
    }
}
