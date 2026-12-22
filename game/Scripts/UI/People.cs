using Godot;

namespace Victoria.UI;

/// The townspeople who speak for the estates, dressed from the same wardrobe as the governor.
public static class People
{
    /// File in Portraits/, outfit, colour behind the figure and the top and width of the picture on the 960×1200 body.
    public static readonly (string File, Outfit Wears, Color Ground, float Top, float Width)[] Townsfolk =
    [
        ("yeniceri", new(8, "hat_9", new("2f4a6b"), new("8c3b34"), new("b58a34"))
            { RobeWeave = "plain", KaftanWeave = "striped", Beard = new("4a2f1f"), Skin = -.2f, Fur = new("1d1a19") }, new("6b3a2c"), 76, 274),
        ("ulema", new(2, "hat_3", new("23382c"), new("e4dccb"), new("d6c8a6"))
            { RobeWeave = "plain", KaftanWeave = "plain", Grey = .5f, Skin = -.1f }, new("48584a"), 92, 266),
        ("tuccarlar", new(3, "cap_shawl", new("4d6636"), new("e4dccb"), new("8f2430"))
            { RobeWeave = "ogival", KaftanWeave = "striped", Cap = new("a32022"), Fur = new("a8602c"), Beard = new("4a2f1f"), Build = 1.08f }, new("8a6a3c"), 106, 254),
        ("loncalar", new(7, "cap_yemeni", new("7a5230"), new("8fa3a0"), new("33456e"))
            { RobeWeave = "plain", KaftanWeave = "plain", Cap = new("a32022"), Fur = new("6a5138"), Skin = .15f, Grey = .2f }, new("5c5546"), 110, 250),
        ("koylu", new(5, "cap_felt", new("6b5a43"), new("b9a883"), new("7a3d1e"))
            { RobeWeave = "plain", KaftanWeave = "plain", Fur = new("8d7a5c"), Skin = .3f }, new("7c7a4e"), 112, 248),
        ("konsolos", new(0, "cap_capotain", new("262a33"), new("3a3634"), new("8f2430"))
            { RobeWeave = "plain", KaftanWeave = "plain", Fur = new("1d1a19"), Beard = new("7a3d1e"), Skin = -.8f }, new("4a6272"), 92, 266),
        ("kethuda", new(6, "hat_4", new("5b3a6b"), new("cdb584"), new("1f6466"))
            { RobeWeave = "sprigs", KaftanWeave = "plain", Cap = new("3a2f2a") }, new("6e5236"), 102, 258),
        ("mutesellim", new(4, "cap_kallavi", new("9c2a2c"), new("e4dccb"), new("b58a34"))
            { RobeWeave = "cintamani", KaftanWeave = "crescents", Beard = new("1c1714"), Fur = new("e9e2d4") }, new("6b3a2c"), 58, 292),
    ];

    /// Head and shoulders in a square, for the round frames.
    public static Control Bust(Outfit wears, float side, float top = 60, float width = 270, Color? ground = null)
    {
        var frame = new Control { ClipContents = true, MouseFilter = Control.MouseFilterEnum.Ignore, Size = new(side, side) };
        var light = new Gradient();
        var tone = ground ?? new Color("6e5236");
        light.SetColor(0, tone.Lightened(.18f));
        light.SetColor(1, tone.Darkened(.62f));
        frame.Add(new TextureRect { Texture = new GradientTexture2D { Gradient = light, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(.36f, .34f), FillTo = new(1.05f, .95f), Width = 128, Height = 128 },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = Control.MouseFilterEnum.Ignore }).At(0, 0, side, side);
        var scale = side / width;
        var figure = frame.Add(new GovernorFigure()).At(-(472 - width / 2) * scale, -top * scale, 960 * scale, 1200 * scale);
        figure.Show(wears);
        // The renders are lit for a dark hall; small frames need a little more light.
        figure.Modulate = new(1.18f, 1.18f, 1.18f);
        return frame;
    }

    /// --portraits=<folder>: draws every townsman into a picture of his own.
    public static async Task Paint(Node host, string folder)
    {
        System.IO.Directory.CreateDirectory(folder);
        foreach (var (file, wears, ground, top, width) in Townsfolk)
        {
            var room = new SubViewport { Size = new(512, 512), RenderTargetUpdateMode = SubViewport.UpdateMode.Always, TransparentBg = false };
            host.AddChild(room);
            room.AddChild(Bust(wears, 512, top, width, ground));
            for (var i = 0; i < 3; i++) await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
            await host.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var image = room.GetTexture().GetImage();
            image.Convert(Image.Format.Rgb8);
            image.Resize(256, 256, Image.Interpolation.Lanczos);
            image.SavePng(System.IO.Path.Combine(folder, file + ".png"));
            room.QueueFree();
        }
        GD.Print("PORTRAITS DONE");
    }
}
