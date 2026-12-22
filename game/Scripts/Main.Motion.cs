using Godot;
using Victoria.UI;

namespace Victoria;

public partial class Main
{
    /// --motion-tour=<folder>, with --fixed-fps 25: pictures of the movements between screens, two frames apart.
    private async void MotionTour(string folder)
    {
        Motion.On = true;
        System.IO.Directory.CreateDirectory(folder);
        async Task Frames(int count)
        {
            for (var i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Film(string name, int shots)
        {
            for (var i = 0; i < shots; i++)
            {
                await Frames(2);
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                var frame = GetViewport().GetTexture().GetImage();
                frame.Resize(800, 480, Image.Interpolation.Bilinear);
                frame.SavePng(System.IO.Path.Combine(folder, $"{name}-{i:00}.png"));
            }
        }
        try
        {
            await Frames(30);
            ShowCharacter();
            await Film("a-character", 12);
            ShowTitle();
            await Film("b-back", 12);
            loading = true;
            CloseFront();
            await Film("c-descent", 12);
            await Frames(30);
            for (var i = 0; i < 8 && !passage.Travelling; i++)
            {
                city._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.WheelDown, Pressed = true, Position = new(900, 480), GlobalPosition = new(900, 480) });
                for (var k = 0; k < 8 && !passage.Travelling; k++) await Frames(1);
            }
            GD.Print($"MOTION travelling {passage.Travelling}, map {map.Visible}");
            if (!passage.Travelling && !map.Visible) TravelMap(true);
            await Film("d-map", 26);
            GD.Print($"MOTION travelling {passage.Travelling}, map {map.Visible}");
            GetTree().Quit(map.Visible ? 0 : 1);
        }
        catch (Exception e) { GD.PushError(e.ToString()); GetTree().Quit(2); }
    }
}
