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
    private Task raising=Task.CompletedTask;
    private bool outskirts;   // The land at the edge of Izmir is known only once the town is laid out.
    /// Draws Izmir behind the title screen instead of holding the window back until it stands.
    public bool BehindTitle;
    private Port? visited;
    private readonly Camera3D camera = new() { Fov=35, Near=.6f, Far=1100 };
    private readonly DirectionalLight3D sun = new()
    {
        RotationDegrees=new(-38,-58,0), ShadowEnabled=true, DirectionalShadowMaxDistance=230,
        // The camera never comes nearer than 45 units, so one map serves better than a near and a far one.
        DirectionalShadowMode=DirectionalLight3D.ShadowMode.Orthogonal,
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
    private Task working=Task.CompletedTask;
    // Near the ground the foreground gets a shadow map of its own, fine enough for people and awnings.
    private static void Shade(DirectionalLight3D light,float away)
    {
        var mode=away<36?DirectionalLight3D.ShadowMode.Parallel2Splits:DirectionalLight3D.ShadowMode.Orthogonal;
        if(light.DirectionalShadowMode==mode)return;
        light.DirectionalShadowMode=mode;light.DirectionalShadowSplit1=.17f;light.DirectionalShadowBlendSplits=true;
        light.ShadowNormalBias=mode==DirectionalLight3D.ShadowMode.Orthogonal?2.2f:1.7f;
    }
    private const float Closest=10;   // near enough to walk the streets with the townspeople
    private Vector3 focus;
    private float distance, yaw, pitch, clock;
    // Where the camera is going. The view glides there instead of jumping from step to step.
    private const float Farthest=186;
    private float goal;
    private Vector3 bound;
    /// Clouds gather as the view nears its limit: 0 is a clear sky.
    public Action<float>? Clouds;
    private readonly StyleBoxFlat tag=new() { BgColor=new("1a120cf2"), BorderColor=new("c9a46580") };
    private bool night, showPlots;
    public bool IsNight => night;
    public Action<bool>? PlotsChanged;
    public void TogglePlots(){showPlots=!showPlots;PlotsChanged?.Invoke(showPlots);QueueRedraw();}
    private readonly Node3D lamps=new();
    public override void _Ready()
    {
        tag.SetCornerRadiusAll(2);
        tag.SetBorderWidthAll(1);
        MouseFilter=MouseFilterEnum.Stop;
        MouseExited+=()=>{hover=null; QueueRedraw();};
        Port.PrepareNoise();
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
        raising=town.Build(world,land,sea,foliage,BehindTitle);
        raising.ContinueWith(t=>GD.PushError(t.Exception!.ToString()),TaskContinuationOptions.OnlyOnFaulted);
        world.AddChild(lamps);
        foreach(var (x,z) in new[]{(4,6),(10,9),(17,13),(-4,7),(18,1),(-14,6),(27,-25)})
        {
            var lamp=new OmniLight3D{Position=Port.Ground(x,z)+Vector3.Up*2.5f,LightColor=new("ff913e"),
                LightEnergy=1.1f,OmniRange=7,OmniAttenuation=1.24f};
            lamps.AddChild(lamp);
        }
        var contacts=new Vector4[32];
        foreach(var (kind,x,z,angle,size) in new[]{
            // Merchantmen alongside the moles, lighters between them and the rest at anchor in the roads.
            (BoatKind.Fluyt,11.9f,26f,-.07f,.92f),(BoatKind.Pinnace,5.2f,28.5f,3.07f,.90f),(BoatKind.Dhow,18.0f,21.5f,3.24f,.80f),(BoatKind.Lateen,23.6f,20f,.10f,.80f),
            (BoatKind.Lighter,-3.2f,15.2f,-.22f,.70f),(BoatKind.Lighter,15.0f,18.5f,.9f,.62f),(BoatKind.Lighter,1.6f,21.5f,2.3f,.62f),(BoatKind.Lateen,-14.5f,19.5f,1.2f,.74f),
            (BoatKind.Lighter,25.2f,26.5f,-.5f,.62f),(BoatKind.Lateen,29.8f,24.5f,.4f,.74f),(BoatKind.Pinnace,-20,28,1.15f,.92f),(BoatKind.Fluyt,19.5f,36,-.95f,.90f),(BoatKind.Fluyt,-39,39,-2.1f,.86f),
            (BoatKind.Dhow,-4.5f,34,2.2f,.80f),(BoatKind.Lateen,46,38,-1.1f,.70f),(BoatKind.Lighter,-29,20.5f,1.9f,.60f),(BoatKind.Lighter,-10.5f,33.5f,.6f,.60f),(BoatKind.Pinnace,2,46,.7f,.86f),(BoatKind.Lateen,30,46,2.4f,.74f)})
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
        if(Recipe.SiteOf(State.CityId)!=home)return;   // The scene still belongs to the last game; Enter calls again.
        var key=(home==CitySite.Izmir?Port.EdgeKnown?"":"-":viewed+"|")+string.Join('|',State.Buildings.Select(b=>$"{b.SlotId}:{b.DefId}:{b.ConstructionWeeks>0}"))+string.Concat(Greats().Select(g=>$"!{g.Id}{g.Stage}"));
        if(key!=signature)
        {
            signature=key;
            if(working.IsCompleted)working=DrawWorks();
        }
        QueueRedraw();
    }

    // A great work shows the stage in hand while the masters work, and the last one finished while they wait.
    private Port.Great[] Greats()=>State.Works.Sites.Select(x=>new Port.Great(x.Id,x.DoneWeek>0?4:Math.Clamp(x.Left>0?x.Stage+1:x.Stage,1,3))).ToArray();

    // Bodies are worked out beside the game, so that no week stumbles when a building starts or is done.
    // Orders that come in meanwhile are drawn in the next round.
    private async Task DrawWorks()
    {
        try
        {
            for(string? drawn=null;signature!=null&&drawn!=signature;)
            {
                drawn=signature;
                bool here=home==CitySite.Izmir;
                // Abroad the bodies belong to the scene of the governed city and come with it.
                var stage=here?world:Visiting?null:model;
                var port=here?new Port():visited;
                if(stage==null||port==null){businesses?.QueueFree();businesses=null;continue;}
                var works=State.Buildings.Select(b=>new Building{Id=b.Id,SlotId=b.SlotId,DefId=b.DefId,OwnerId=b.OwnerId,ConstructionWeeks=b.ConstructionWeeks}).ToArray();
                var slots=State.Defs.Slots;var greats=Greats();
                await Task.Run(()=>port.Sketch(works,slots,greats));
                if(!IsInstanceValid(this))return;
                if(!here&&stage!=model){drawn=null;continue;}
                if(drawn!=signature)continue;
                businesses?.QueueFree();
                businesses=port.Raise(stage,here?land:regionalMaterials[0],here?foliage:regionalMaterials[2]);
            }
        }
        catch(Exception error){GD.PushError(error.ToString());}
    }

    public void ToggleNight(){UI.Touch.Dissolve(this,.9);night=!night;Lighting();}
    private void Lighting()
    {
        lamps.Visible=night;
        Port.Twilight=night?1:0;
        sun.LightEnergy=night?.40f:.92f;
        sun.LightColor=night?new("6f95ee"):new("ffe9cd");
        sky.BackgroundEnergyMultiplier=night?.115f:.50f;
        // Walls in the shade are lit by the town around them as well as by the blue of the sky.
        sky.AmbientLightSkyContribution=night?1:.45f;
        sky.AmbientLightColor=new(.37f,.345f,.315f);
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
        camera.LookAt(focus+Vector3.Up*Raise(pitch,8,distance));
        hover=null;
        atmosphere.SetShaderParameter("focus_distance",camera.Position.DistanceTo(focus));
        QueueRedraw();
    }

    internal void InspectHarbour()
    {
        focus=new(5,1,2);distance=67;yaw=-.49f;pitch=.56f;Settle();
    }

    public void HillView()
    {
        focus=new(3,1,-6);distance=103;yaw=2.71f;pitch=.33f;Settle();
    }

    public void ResetView()
    {
        focus=new(-6,1,0);distance=112;yaw=-.29f;pitch=.42f;Settle();
    }

    private void Settle()
    {
        MoveCamera();
        goal=distance;bound=focus;
        Clouds?.Invoke(Shroud);
    }

    private float Shroud=>.62f*Mathf.SmoothStep(138,Farthest,distance);

    /// Comes down out of the clouds onto the city.
    public void Arrive()
    {
        if(gallery.Visible)
        {
            reach=Mathf.Min(reach,102);
            range=UI.Motion.On?128:reach;
            PlaceCamera();
            Clouds?.Invoke(0);
            return;
        }
        goal=Mathf.Min(goal,124);
        if(UI.Motion.On)distance=172;else distance=goal;
        focus=bound;
        MoveCamera();
        Clouds?.Invoke(0);
    }

    private float Aside=>new Vector2(focus.X-bound.X,focus.Z-bound.Z).Length();

    private void Glide(float delta)
    {
        if(Mathf.Abs(distance-goal)<.02f&&Aside<.02f)return;
        float k=UI.Motion.On?1-Mathf.Exp(-6.5f*Mathf.Min(delta,.05f)):1;
        distance=Mathf.Lerp(distance,goal,k);
        focus=focus.Lerp(bound,k);
        MoveCamera();
        Clouds?.Invoke(Shroud);
    }
    public override void _Process(double delta)
    {
        clock+=(float)delta;
        if(!gallery.Visible)Glide((float)delta);else Drift((float)delta);
        PassSeasons((float)delta);
        if(!outskirts&&Port.EdgeKnown&&State!=null){outskirts=true;Sync();}
        if(!gallery.Visible&&raising.IsCompletedSuccessfully){Shade(sun,distance);town.Walk((float)delta);town.Regard(camera);}
        else
        {
            if(regionalSun!=null)Shade(regionalSun,range);
            visited?.Walk((float)delta);
            visited?.Regard(regionalCamera);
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
        if(gallery.Visible)
        {
            if(!plots.TryGetValue(slot.Id,out var plot)||regionalCamera.IsPositionBehind(plot))return new(-900,-900);
            return regionalCamera.UnprojectPosition(plot)*panel.Scale-GlobalPosition;
        }
        var point=Port.Plot(slot);
        var pos=Port.Ground(point.X,point.Y)+Vector3.Up*1.15f;
        return camera.IsPositionBehind(pos)?new(-900,-900):camera.UnprojectPosition(pos)-GlobalPosition;
    }

    private string? Hit(Vector2 point)
    {
        var nearest=State.Defs.Slots.MinBy(s=>Screen(s).DistanceSquaredTo(point));
        return nearest!=null && Screen(nearest).DistanceTo(point)<Mathf.Clamp(2600/(gallery.Visible?range:distance),19,54)?nearest.Id:null;
    }

    public override void _Draw()
    {
        if(State is null || !camera.IsInsideTree() || Visiting)return;
        var labels=new List<(Vector2 Point, string Text, Color Color)>();
        foreach(var slot in State.Defs.Slots)
        {
            var id=slot.Id;
            var pos=Screen(slot);
            if(!GetRect().HasPoint(pos))continue;
            var b=State.Buildings.FirstOrDefault(b=>b.SlotId==id);
            bool highlight=id==hover || id==Active;
            if(!highlight && !showPlots && (b is null || Overlay=="Şehir"))continue;
            var color=new Color(b==null || highlight?"e9d6a6":"f5f7fb");
            if(b!=null&&Overlay!="Şehir")
            {
                if(b.ConstructionWeeks>0&&!highlight)continue;   // Nobody works behind a scaffold yet.
                if(b.ConstructionWeeks==0)color=Reading(b).Tint;
            }
            if(b is null)
            {
                DrawCircle(pos,12,new Color("121a25"));
                DrawArc(pos,11,0,Mathf.Tau,24,color,1.5f,true);
                DrawLine(pos-Vector2.Right*5,pos+Vector2.Right*5,color,2,true);
                DrawLine(pos-Vector2.Up*5,pos+Vector2.Up*5,color,2,true);
                if(!highlight)continue;
            }
            var radius=highlight?9:Overlay=="Şehir"?4:8;
            if(b!=null)Bead(pos,radius,color);
            if(!highlight && Overlay=="Şehir")DrawCircle(pos,2,new Color("2d4052"));
            if(!highlight)continue;
            var label=UI.Names.Of(b==null?slot.Name:State.Defs.Buildings[b.DefId].Name);
            labels.Add((pos,label,color));
        }
        DrawOutskirts();
        foreach(var (pos,label,color) in labels)
        {
            var font=UI.Ui.Font("AB");
            float w=font.GetStringSize(label,fontSize:17).X+26;
            bool aboveClear=pos.Y>128 && !State.Defs.Slots.Any(s=>{
                var p=Screen(s);
                return (showPlots || State.Buildings.Any(b=>b.SlotId==s.Id)) &&
                    Mathf.Abs(p.X-pos.X)<w/2+10 && pos.Y-p.Y is >10 and <59;
            });
            var box=new Rect2(new Vector2(Mathf.Clamp(pos.X-w/2,1,Size.X-w-1),pos.Y+(aboveClear?-50:15)),new(w,31));
            DrawStyleBox(tag,box);
            DrawString(font,box.Position+new Vector2(0,21),label,HorizontalAlignment.Center,w,17,UI.Ui.Cream);
        }
    }

    public override void _GuiInput(InputEvent e)
    {
        if(gallery.Visible)
        {
            GalleryInput(e);
            if(e is InputEventMouse at&&Hit(at.Position) is var under&&under!=hover){hover=under;QueueRedraw();}
            if(e is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left}&&hover is string plot)
            {
                Active=plot;UI.Touch.Ring(GetGlobalMousePosition());Selected?.Invoke(plot);QueueRedraw();
            }
            return;
        }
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
                var shift=new Vector3(m.Relative.X,0,m.Relative.Y/Mathf.Sin(pitch)).Rotated(Vector3.Up,yaw)*distance*.00068f;
                focus-=shift;
                MoveCamera();
                bound=(bound-shift).Clamp(new Vector3(-39,0,-24),new Vector3(43,60,24));
            }
            var next=Hit(m.Position);
            if(next!=hover){hover=next;QueueRedraw();}
        }
        if(e is not InputEventMouseButton {Pressed:true} mouse)return;
        if(mouse.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            // Drawing back beyond the farthest view opens the map.
            if(mouse.ButtonIndex==MouseButton.WheelDown&&goal>=Farthest-.1f&&distance>Farthest-14){Leaving?.Invoke();return;}
            float next=Mathf.Clamp(goal*(mouse.ButtonIndex==MouseButton.WheelUp?.86f:1/.86f),Closest,Farthest);
            var ray=camera.ProjectRayNormal(mouse.GlobalPosition);
            if(ray.Y<-.05f)
            {
                var target=camera.Position+ray*((focus.Y-camera.Position.Y)/ray.Y);
                bound=bound.Lerp(target,1-next/goal).Clamp(new Vector3(-39,0,-24),new Vector3(43,60,24));
            }
            goal=next;
            if(!UI.Motion.On)Glide(1);
            hover=Hit(mouse.Position);
        }
        if(mouse.ButtonIndex==MouseButton.Left && Hit(mouse.Position) is string id)
        {
            Active=id;UI.Touch.Ring(GetGlobalMousePosition());Selected?.Invoke(id);QueueRedraw();
        }
    }
}
