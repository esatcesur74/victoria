using Godot;
using Sim.Core;

namespace Victoria;

public partial class CityView : Control
{
    public SimState State { get; set; } = null!;
    public string Overlay { get; set; } = "Şehir";
    public Action<string>? Selected;
    public Action? Leaving;
    public string? Active { get; set; }
    private readonly Port town = new();
    private Port? visited;
    private readonly Camera3D camera = new() { Fov=35, Near=.6f, Far=1100 };
    private readonly DirectionalLight3D sun = new()
    {
        RotationDegrees=new(-38,-58,0), ShadowEnabled=true, DirectionalShadowMaxDistance=230,
        DirectionalShadowMode=DirectionalLight3D.ShadowMode.Parallel2Splits,
        ShadowBias=.05f, ShadowNormalBias=2.2f, ShadowBlur=1.2f, LightAngularDistance=.5f
    };
    // The scene is lit at half exposure, atmosphere.gdshader restores it with a filmic curve.
    private readonly Godot.Environment sky=new()
    {
        BackgroundMode=Godot.Environment.BGMode.Sky, AmbientLightSource=Godot.Environment.AmbientSource.Sky,
        ReflectedLightSource=Godot.Environment.ReflectionSource.Sky, TonemapMode=Godot.Environment.ToneMapper.Linear
    };
    private readonly ShaderMaterial land=new(), sea=new(), foliage=new(), atmosphere=new();
    private readonly Node3D world=new();
    private readonly List<(Node3D ship,Vector3 origin)> boats=[];
    private MeshInstance3D? businesses;
    private string? signature, hover;
    private const float Closest=16;   // near enough to walk the streets with the townspeople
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
        AddChild(world);
        world.AddChild(camera);
        world.AddChild(sun);
        atmosphere.Shader=GD.Load<Shader>("res://Art/atmosphere.gdshader");
        atmosphere.RenderPriority=100;
        camera.AddChild(new MeshInstance3D{
            Mesh=new QuadMesh{Size=new(2,2)}, MaterialOverride=atmosphere,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin=500
        });
        sky.Sky=new Sky{SkyMaterial=new PanoramaSkyMaterial{Panorama=GD.Load<Texture2D>("res://Art/City/sky.hdr")},RadianceSize=Sky.RadianceSizeEnum.Size256};
        sky.SkyRotation=new(0,2.2f,0);
        world.AddChild(new WorldEnvironment{Environment=sky});
        RenderingServer.DirectionalShadowAtlasSetSize(4096,true);
        RenderingServer.DirectionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftMedium);
        GetViewport().Msaa3D=Viewport.Msaa.Msaa4X;
        land.Shader=GD.Load<Shader>("res://Art/port.gdshader");
        sea.Shader=GD.Load<Shader>("res://Art/gulf.gdshader");
        var waves=GD.Load<Texture2D>("res://Art/City/waves.png");
        land.SetShaderParameter("surfaces",GD.Load<TextureLayered>("res://Art/City/surfaces.webp"));
        land.SetShaderParameter("relief",GD.Load<TextureLayered>("res://Art/City/surface_relief.webp"));
        land.SetShaderParameter("waves",waves);
        sea.SetShaderParameter("waves",waves);
        world.AddChild(new MeshInstance3D{ Mesh=new PlaneMesh{Size=new(1500,1500)},MaterialOverride=sea,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
        foliage.Shader=GD.Load<Shader>("res://Art/foliage.gdshader");
        foliage.SetShaderParameter("foliage",GD.Load<Texture2D>("res://Art/City/trees.webp"));
        foliage.SetShaderParameter("relief",GD.Load<Texture2D>("res://Art/City/trees_relief.webp"));
        foliage.SetShaderParameter("winter_foliage",GD.Load<Texture2D>("res://Art/City/trees_winter.webp"));
        foliage.SetShaderParameter("winter_relief",GD.Load<Texture2D>("res://Art/City/trees_winter_relief.webp"));
        foliage.SetShaderParameter("tufts",GD.Load<Texture2D>("res://Art/City/trees_sprays.webp"));
        town.Build(world,land,sea,foliage);
        world.AddChild(lamps);
        foreach(var (x,z) in new[]{(4,6),(10,9),(17,13),(-4,7),(18,1),(-14,6),(27,-25)})
        {
            var lamp=new OmniLight3D{Position=Port.Ground(x,z)+Vector3.Up*2.5f,LightColor=new("ff913e"),
                LightEnergy=1.1f,OmniRange=7,OmniAttenuation=1.24f};
            lamps.AddChild(lamp);
        }
        var contacts=new Vector4[32];
        foreach(var (kind,x,z,angle,size) in new[]{(BoatKind.Lighter,-7f,14.6f,.8f,.77f),(BoatKind.Lateen,6.2f,20.5f,-.3f,.80f),(BoatKind.Dhow,25.5f,25,.83f,.84f),
            (BoatKind.Fluyt,-20,25,1.15f,.92f),(BoatKind.Pinnace,13,33,-.75f,.96f),(BoatKind.Lateen,34,30,1.6f,.74f),(BoatKind.Lighter,17.2f,19,-.2f,.62f),
            (BoatKind.Lighter,1.4f,17.2f,.1f,.6f),(BoatKind.Fluyt,-39,39,-2.1f,.86f),(BoatKind.Pinnace,30,41,.5f,.84f),(BoatKind.Dhow,-9,29,2.2f,.78f),(BoatKind.Lateen,46,38,-1.1f,.7f),(BoatKind.Lighter,-29,20.5f,1.9f,.6f)})
        {
            var ship=Port.MakeBoat(world,land,kind);
            ship.Position=new(x,0,z);
            ship.Rotation=new(0,angle,0);
            ship.Scale=Vector3.One*size;
            contacts[boats.Count]=Port.WaterContact(ship,kind);
            boats.Add((ship,new(x,0,z)));
        }
        sea.SetShaderParameter("moorings",contacts);
        sea.SetShaderParameter("boat_count",boats.Count);
        Lighting();
        ResetView();
        Sync();
        InstallGallery();
        PassSeasons(0,true);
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

    public void ToggleNight(){night=!night;Lighting();}
    private void Lighting()
    {
        lamps.Visible=night;
        Port.Twilight=night?1:0;
        sun.LightEnergy=night?.40f:.92f;
        sun.LightColor=night?new("6f95ee"):new("ffe9cd");
        sky.BackgroundEnergyMultiplier=night?.115f:.50f;
        foreach(var m in new[]{atmosphere,land,sea,foliage,regionalAtmosphere})m.SetShaderParameter("twilight",night?1f:0f);
        foreach(var m in regionalMaterials)m.SetShaderParameter("twilight",night?1f:0f);
        if(regionalSun!=null&&IsInstanceValid(regionalSun)){regionalSun.LightEnergy=sun.LightEnergy;regionalSun.LightColor=sun.LightColor;}
        if(shownWeek>=0)ApplySeason();
    }

    private void MoveCamera()
    {
        focus.X=Mathf.Clamp(focus.X,-39,43);
        focus.Z=Mathf.Clamp(focus.Z,-24,24);
        focus.Y=Mathf.Max(1,Port.Height(focus.X,focus.Z));
        camera.Position=focus+new Vector3(0,Mathf.Sin(pitch),Mathf.Cos(pitch)).Rotated(Vector3.Up,yaw)*distance;
        camera.Position=new(camera.Position.X,Mathf.Max(camera.Position.Y,Port.Height(camera.Position.X,camera.Position.Z)+4),camera.Position.Z);
        camera.LookAt(focus+Vector3.Up*Raise(pitch,8));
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
        focus=new(3,1,-6);distance=103;yaw=2.71f;pitch=.33f;MoveCamera();
    }

    public void ResetView()
    {
        focus=new(-10,1,-6);distance=114;yaw=-.29f;pitch=.33f;MoveCamera();
    }
    public override void _Process(double delta)
    {
        clock+=(float)delta;
        PassSeasons((float)delta);
        if(!gallery.Visible){town.Regard(distance);town.Walk((float)delta);}
        else
        {
            visited?.Regard(range);
            visited?.Walk((float)delta);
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
        return camera.IsPositionBehind(pos)?new(-900,-900):camera.UnprojectPosition(pos)-GlobalPosition;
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
            if(!GetRect().HasPoint(pos))continue;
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
                pitch=Mathf.Clamp(pitch+m.Relative.Y*.004f,.17f,1.28f);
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
            // Drawing back beyond the farthest view opens the map.
            if(mouse.ButtonIndex==MouseButton.WheelDown&&distance>=159.9f){Leaving?.Invoke();return;}
            float next=Mathf.Clamp(distance*(mouse.ButtonIndex==MouseButton.WheelUp?.86f:1/.86f),Closest,160);
            var ray=camera.ProjectRayNormal(mouse.GlobalPosition);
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
