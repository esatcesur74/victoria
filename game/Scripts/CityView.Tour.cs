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
                        focus=stop.Pivot;distance=stop.Range;yaw=stop.Bearing;pitch=stop.Elevation;MoveCamera();
                    }
                    else{pivot=stop.Pivot;range=stop.Range;bearing=stop.Bearing;elevation=stop.Elevation;PlaceCamera();}
                    await Shot($"{id}-{++n}-{stop.Name}");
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
}
