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
            var arrived = map.Visible;
            TravelMap(false);
            await Frames(60);
            void Press(Vector2 at)
            {
                foreach (var down in new[] { true, false })
                    Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = at, GlobalPosition = at });
            }
            Press(new(512, 905));
            await Film("e-market", 8);
            Press(new(450, 330));
            await Film("f-good", 6);
            Press(new(1571, 389));
            await Film("g-layer", 8);
            city.ToggleNight();
            await Film("h-night", 12);
            GD.Print($"MOTION page {openPage}, layer {city.Overlay}");
            GetTree().Quit(arrived ? 0 : 1);
        }
        catch (Exception e) { GD.PushError(e.ToString()); GetTree().Quit(2); }
    }

    /// --sound-tour, with --audio-driver Dummy: plays every sound and piece once and reports how loud each scene becomes.
    private async void SoundTour()
    {
        async Task<float> Loudest(string bus, double seconds)
        {
            var (peak, index) = (-200f, AudioServer.GetBusIndex(bus));
            for (var end = Time.GetTicksMsec() + seconds * 1000; Time.GetTicksMsec() < end;)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                peak = Mathf.Max(peak, Mathf.Max(AudioServer.GetBusPeakVolumeLeftDb(index, 0), AudioServer.GetBusPeakVolumeRightDb(index, 0)));
            }
            return peak;
        }
        var failed = 0;
        void Report(string what, float peak)
        {
            // Silence and clipping are both faults.
            var good = peak is > -60 and < -.1f;
            if (!good) failed++;
            GD.Print($"SOUND {what}: {peak:0.0} dB{(good ? "" : " FAULT")}");
        }
        try
        {
            Report("title", await Loudest("Master", 4));
            CloseFront();
            Report("city", await Loudest("City", 5));
            foreach (var name in new[] { "click", "tick", "slip", "page_1", "quill", "seal", "coins_2", "hammer", "denied", "bell" })
            {
                Sound.Play(name, -7);
                Report(name, await Loudest("Effects", .5));
            }
            foreach (var name in new[] { "harbour", "caravan", "market", "roads", "night", "vigil", "venice", "amsterdam", "isfahan", "surat" })
            {
                var player = new AudioStreamPlayer { Stream = GD.Load<AudioStream>($"res://Audio/music_{name}.ogg"), Bus = "Music", VolumeDb = -7 };
                AddChild(player);
                player.Play(12);
                Report("music " + name, await Loudest("Music", 1.5));
                player.QueueFree();
            }
            GetTree().Quit(failed == 0 ? 0 : 1);
        }
        catch (Exception e) { GD.PushError(e.ToString()); GetTree().Quit(2); }
    }
}
