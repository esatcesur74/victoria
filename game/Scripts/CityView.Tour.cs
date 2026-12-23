using Godot;

namespace Victoria;

public partial class CityView
{
    private readonly record struct Stop(string Name,Vector3 Pivot,float Range,float Bearing,float Elevation);

    private static Stop[] Stops(CitySite id)=>
    [
        new("skyline",new(0,1,-14),124,id==CitySite.Izmir?-.29f:.1f,.24f),
        new("left",new(-26,1,-14),92,.75f,.36f),
        new("right",new(26,1,-14),92,-.75f,.36f),
        new("close",new(-4,1,-22),52,.35f,.42f),
        new("back",new(4,1,-6),104,2.9f,.27f),
        new("low",new(-6,1,-10),62,-.25f,.20f),
        new("harbour",id==CitySite.Izmir?new(9,1,17):new(0,1,12),id==CitySite.Izmir?52:70,-.55f,.50f),
        new("limit",new(-6,1,0),id==CitySite.Izmir?186:135,-.29f,.42f),
        // Last, because the frame time is taken here.
        new("top",new(0,1,-8),135,0,1.0f)
    ];

    /// --city-tour=<folder>[;City,City[;week]]: writes PNGs of each city from several angles and prints the frame time.
    private async void Tour(string request)
    {
        try
        {
            var parts=request.Split(';');
            System.IO.Directory.CreateDirectory(parts[0]);
            if(parts.Length>2)WeekOnShow=int.Parse(parts[2]);
            if(parts.Length>3&&parts[3]=="night"&&!night)ToggleNight();
            async Task Shot(string name)
            {
                for(int i=0;i<4;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                var path=System.IO.Path.Combine(parts[0],name+".png");
                if(GetViewport().GetTexture().GetImage().SavePng(path)!=Error.Ok)throw new IOException(path);
            }
            // The interface would hide most of the picture.
            foreach(var part in GetParent().GetChildren().OfType<Control>())if(part!=this)part.Visible=false;
            foreach(var id in Enum.GetValues<CitySite>())
            {
                if(parts.Length>1&&!parts[1].Split(',').Contains(id.ToString(),StringComparer.OrdinalIgnoreCase))continue;
                var watch=System.Diagnostics.Stopwatch.StartNew();
                await ShowRegion(id);
                PassSeasons(0,true);
                long build=watch.ElapsedMilliseconds;
                await Shot($"{id}-0-default");
                int n=0;
                foreach(var stop in Stops(id))
                {
                    if(id==CitySite.Izmir)
                    {
                        focus=stop.Pivot;distance=stop.Range;yaw=stop.Bearing;pitch=stop.Elevation;Settle();
                    }
                    else{pivot=stop.Pivot;range=reach=stop.Range;bearing=stop.Bearing;elevation=stop.Elevation;PlaceCamera();}
                    await Shot($"{id}-{++n}-{stop.Name}");
                }
                foreach(var (name,range_,bearing_) in new[]{("people",10f,.5f),("people-back",12f,2.6f),("people-side",11f,4.4f)})
                {
                    // Among the people, where most of them stand together.
                    var crowd=(id==CitySite.Izmir?town:visited!).Gathering+Vector3.Up*.3f;
                    if(id==CitySite.Izmir){focus=crowd;distance=range_;yaw=bearing_;pitch=.5f;Settle();}
                    else{pivot=crowd;range=reach=range_;bearing=bearing_;elevation=.5f;PlaceCamera();}
                    await Shot($"{id}-{++n}-{name}");
                }
                DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
                for(int i=0;i<20;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                watch.Restart();
                const int frames=120;
                for(int i=0;i<frames;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                GD.Print($"TOUR {id} build {build} ms, frame {watch.Elapsed.TotalMilliseconds/frames:0.00} ms, "+
                    $"{RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)/1000} k primitives");
            }
            GD.Print("CITY TOUR DONE");
            GetTree().Quit();
        }
        catch(Exception error){GD.PushError(error.ToString());GetTree().Quit(2);}
    }

    /// Whether the bodies of the governor's buildings stand in the city on view.
    public bool Built=>businesses!=null&&businesses.IsInsideTree()&&businesses.IsVisibleInTree();

    /// Sets the camera this far from the middle of the town or from a plot of Izmir, for pictures of the governed city.
    public void Look(float away,Sim.Data.SlotDef? at=null)
    {
        if(at!=null){var plot=Port.Plot(at);focus=new(plot.X,town.PlotAt(at.Id)?.Y??1.5f,plot.Y);}
        if(gallery.Visible){range=reach=away;elevation=.62f;PlaceCamera();}
        else{distance=away;pitch=.62f;Settle();}
    }
}
