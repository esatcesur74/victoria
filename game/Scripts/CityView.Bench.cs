using Godot;

namespace Victoria;

public partial class CityView
{
    /// --city-bench=<City>: prints the frame time of three views with parts of the scene left out in turn.
    private async void Bench(string city)
    {
        try
        {
            var id=Enum.Parse<CitySite>(city,true);
            await ShowRegion(id);PassSeasons(0,true);
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            for(int i=0;i<90;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            var root=id==CitySite.Izmir?world:(Node3D)model!;
            var view=id==CitySite.Izmir?GetViewport():previewWorld;
            var light=id==CitySite.Izmir?sun:regionalSun!;
            var parts=root.FindChildren("*","GeometryInstance3D",true,false).Cast<GeometryInstance3D>().ToArray();
            GD.Print($"BENCH {id} {view.GetVisibleRect().Size}, {parts.Length} parts");
            async Task<string> Take()
            {
                for(int i=0;i<25;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                var watch=System.Diagnostics.Stopwatch.StartNew();
                for(int i=0;i<90;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                return $"{watch.Elapsed.TotalMilliseconds/90:0.00} ms";
            }
            async Task<string> Without(Func<GeometryInstance3D,bool> pick)
            {
                var hidden=parts.Where(p=>p.Visible&&pick(p)).ToArray();
                foreach(var p in hidden)p.Visible=false;
                var time=await Take();
                foreach(var p in hidden)p.Visible=true;
                return time;
            }
            foreach(var stop in Stops(id).Where(s=>s.Name is "close" or "limit" or "low").Reverse())
            {
                if(id==CitySite.Izmir){focus=stop.Pivot;distance=stop.Range;yaw=stop.Bearing;pitch=stop.Elevation;Settle();}
                else{pivot=stop.Pivot;range=reach=stop.Range;bearing=stop.Bearing;elevation=stop.Elevation;PlaceCamera();}
                var line=$"BENCH {id} {stop.Name}: all {await Take()}";
                line+=$" ({RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)/1000} k, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} calls)";
                light.ShadowEnabled=false;line+=$" | no shadow {await Take()}";light.ShadowEnabled=true;
                view.Msaa3D=Viewport.Msaa.Disabled;line+=$" | no msaa {await Take()}";view.Msaa3D=Viewport.Msaa.Msaa4X;
                line+=$" | no plants {await Without(p=>p.MaterialOverride is ShaderMaterial{Shader:var s}&&s==foliage.Shader)}";
                line+=$" | no sea {await Without(p=>p.MaterialOverride is ShaderMaterial{Shader:var s}&&s==sea.Shader)}";
                line+=$" | no land {await Without(p=>p.MaterialOverride is ShaderMaterial{Shader:var s}&&s==land.Shader)}";
                root.Visible=false;line+=$" | nothing {await Take()}";root.Visible=true;
                GD.Print(line);
            }
            // Down among the people: the longest single frame of the way in, then the steady time there.
            var crowd=(id==CitySite.Izmir?town:visited!).Gathering+Vector3.Up*.3f;double worst=0;
            for(int i=0;i<=60;i++)
            {
                float away=Mathf.Lerp(60,Closest,i/60f);
                if(id==CitySite.Izmir){focus=crowd;distance=away;yaw=.5f;pitch=.5f;Settle();}
                else{pivot=crowd;range=reach=away;bearing=.5f;elevation=.5f;PlaceCamera();}
                var step=System.Diagnostics.Stopwatch.StartNew();
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                worst=Math.Max(worst,step.Elapsed.TotalMilliseconds);
            }
            GD.Print($"BENCH {id} street: all {await Take()} ({RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)/1000} k), longest frame on the way in {worst:0.0} ms");
            GD.Print("CITY BENCH DONE");
            GetTree().Quit();
        }
        catch(Exception error){GD.PushError(error.ToString());GetTree().Quit(2);}
    }
}
