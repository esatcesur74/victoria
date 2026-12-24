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
        // Venice: crimson and black gowns under the round cap, workmen in felt.
        ("patrizi", new(2, "cap_bonnet", new("7c1f24"), new("8c2a2c"), new("2a2320"))
            { RobeWeave = "plain", KaftanWeave = "ogival", Fur = new("d9cfbd"), Grey = .75f, Skin = -.7f }, new("5c3a30"), 92, 266),
        ("mercanti", new(3, "cap_bonnet", new("1d1c20"), new("2c2a2e"), new("6b2a2a"))
            { RobeWeave = "plain", KaftanWeave = "plain", Fur = new("3d2a1e"), Beard = new("5a3a22"), Skin = -.6f, Build = 1.06f }, new("7a6238"), 92, 266),
        ("arsenale", new(7, "cap_barata", new("5d6a72"), new("cbbfa4"), new("4a3626"))
            { RobeWeave = "plain", KaftanWeave = "plain", Cap = new("8c2a26"), Fur = new("55483a"), Beard = new("4a2f1f"), Skin = -.2f }, new("46606a"), 104, 258),
        ("popolani", new(5, "cap_felt", new("6e4a34"), new("c4b48f"), new("3e4a3a"))
            { RobeWeave = "plain", KaftanWeave = "striped", Cap = new("6b5238"), Wrap = new("6b5238"), Fur = new("6e4a34"), Skin = -.3f }, new("6b6a4c"), 112, 248),
        ("chiesa", new(6, "cap_bonnet", new("5a2348"), new("e8e0d0"), new("5a2348"))
            { RobeWeave = "plain", KaftanWeave = "plain", Fur = new("e8e0d0"), Grey = .9f, Skin = -.8f }, new("5a4a5c"), 92, 266),
        // Amsterdam: black cloth, tall felt hats and fair beards.
        ("regentler", new(0, "cap_capotain", new("17171b"), new("222126"), new("17171b"))
            { RobeWeave = "plain", KaftanWeave = "plain", Fur = new("e6dfd0"), Beard = new("8a5a30"), Grey = .35f, Skin = -1 }, new("4f4a40"), 92, 266),
        ("voc", new(3, "cap_capotain", new("2a3346"), new("7a2430"), new("b58a34"))
            { RobeWeave = "plain", KaftanWeave = "striped", Fur = new("5a4030"), Beard = new("9a5a2c"), Skin = -.9f, Build = 1.08f }, new("4a6272"), 92, 266),
        ("gilden", new(7, "cap_barata", new("54452f"), new("b9b19c"), new("33456e"))
            { RobeWeave = "plain", KaftanWeave = "plain", Cap = new("2c3a52"), Fur = new("7a6a50"), Beard = new("a06a38"), Skin = -.8f }, new("6a5a40"), 104, 258),
        ("predikanten", new(4, "cap_bonnet", new("151517"), new("1c1c1f"), new("151517"))
            { RobeWeave = "plain", KaftanWeave = "plain", Fur = new("ece6d8"), Grey = .6f, Skin = -1 }, new("565a58"), 92, 266),
        ("oranjistler", new(8, "cap_capotain", new("8a6a34"), new("b5662a"), new("c9702a"))
            { RobeWeave = "plain", KaftanWeave = "striped", Fur = new("4a3626"), Beard = new("7a4a24"), Skin = -.9f }, new("8a4a24"), 92, 266),
        // London: scarlet gowns of the aldermen, company black, the rochet of the bishop and flat caps in the lanes.
        ("alderman", new(2, "cap_bonnet", new("8e1f22"), new("6e1c1e"), new("b58a34"))
            { RobeWeave = "plain", KaftanWeave = "plain", Fur = new("5a3a24"), Grey = .8f, Skin = -.9f, Build = 1.08f }, new("5a4634"), 92, 266),
        ("kumpanya", new(8, "cap_capotain", new("23262c"), new("6b2430"), new("8a6a34"))
            { RobeWeave = "plain", KaftanWeave = "ogival", Fur = new("e6dfd0"), Beard = new("6b3f22"), Skin = -.8f }, new("46606a"), 92, 266),
        ("livery", new(3, "cap_barata", new("2c4a6a"), new("a8332c"), new("3a2a20"))
            { RobeWeave = "plain", KaftanWeave = "plain", Cap = new("22262e"), Fur = new("6a5138"), Beard = new("8a5a30"), Grey = .15f, Skin = -.7f, Build = 1.05f }, new("6b5a40"), 104, 258),
        ("anglikan", new(6, "cap_bonnet", new("f0eadc"), new("1c1c1f"), new("1c1c1f"))
            { RobeWeave = "plain", KaftanWeave = "plain", Fur = new("1c1c1f"), Grey = .7f, Skin = -.9f }, new("4e5a4c"), 92, 266),
        ("cirak", new(4, "cap_bonnet", new("2f4c78"), new("c4b48f"), new("6b5238"))
            { RobeWeave = "plain", KaftanWeave = "plain", Cap = new("3a4a6a"), Wrap = new("3a4a6a"), Fur = new("2f4c78"), Beard = new("9a6a3a"), Skin = -.6f, Build = .94f }, new("7a6a4c"), 92, 266),
        // Lisbon: Iberian black at the council, the white habit and black mantle of the Dominicans, red caps on the quay.
        ("camara", new(1, "cap_capotain", new("141418"), new("1f1c22"), new("8a6a34"))
            { RobeWeave = "plain", KaftanWeave = "ogival", Fur = new("efe9dc"), Beard = new("2a1c14"), Grey = .35f, Skin = -.25f }, new("6a3a30"), 92, 266),
        ("contratadores", new(4, "cap_capotain", new("3a2a20"), new("a8762c"), new("5a1f22"))
            { RobeWeave = "plain", KaftanWeave = "sprigs", Fur = new("e6dfd0"), Beard = new("1f1612"), Skin = -.1f, Build = 1.06f }, new("3f6470"), 92, 266),
        ("mesteres", new(7, "cap_bonnet", new("6b4a2a"), new("d0c3a2"), new("2f5a4a"))
            { RobeWeave = "plain", KaftanWeave = "plain", Cap = new("4a3322"), Wrap = new("4a3322"), Fur = new("e6dfd0"), Beard = new("3a2618"), Grey = .2f, Skin = .05f }, new("7a6a44"), 92, 266),
        ("igreja", new(6, "cap_bonnet", new("17171a"), new("f0ead9"), new("17171a"))
            { RobeWeave = "plain", KaftanWeave = "plain", Fur = new("f0ead9"), Grey = .55f, Skin = -.3f }, new("5a4a5c"), 92, 266),
        ("ribeira", new(5, "cap_barata", new("2f5674"), new("e0d6bd"), new("a83428"))
            { RobeWeave = "plain", KaftanWeave = "striped", Cap = new("8c2a26"), Fur = new("2f5674"), Beard = new("1f1612"), Skin = .3f, Build = 1.05f }, new("4a6a6a"), 104, 258),
        // Seville: black and gold of the council, a merchant in crimson, silk at the guild table, a canon's fur, a boatman of Triana.
        ("veinticuatros", new(8, "cap_capotain", new("17161a"), new("2a2028"), new("b58a34"))
            { RobeWeave = "ogival", KaftanWeave = "plain", Fur = new("f0eadc"), Beard = new("1f1612"), Grey = .2f, Skin = -.2f, Build = 1.04f }, new("7a3a2a"), 92, 266),
        ("cargadores", new(3, "cap_capotain", new("6b1f28"), new("c49a3c"), new("2a1c18"))
            { RobeWeave = "plain", KaftanWeave = "ogival", Fur = new("efe6d2"), Beard = new("3a2418"), Skin = -.1f, Build = 1.08f }, new("3a5a66"), 92, 266),
        ("gremios", new(4, "cap_barata", new("33466b"), new("c9702a"), new("d6c8a6"))
            { RobeWeave = "plain", KaftanWeave = "sprigs", Cap = new("5a2430"), Fur = new("6a5138"), Beard = new("2a1c14"), Skin = .1f }, new("8a6a3c"), 104, 258),
        ("iglesia", new(2, "cap_bonnet", new("4a2348"), new("efe6d2"), new("8e1f22"))
            { RobeWeave = "plain", KaftanWeave = "plain", Fur = new("e8e0d0"), Grey = .75f, Skin = -.25f }, new("5a4a34"), 92, 266),
        ("collaciones", new(1, "cap_felt", new("8a4a2a"), new("d8ccb0"), new("2f5a4a"))
            { RobeWeave = "plain", KaftanWeave = "striped", Cap = new("4a3424"), Wrap = new("4a3424"), Fur = new("8a4a2a"), Beard = new("1c1410"), Skin = .4f, Build = 1.02f }, new("5f7056"), 112, 248),
        // Paris: the scarlet and ermine of the Parlement, a mercer in blue velvet, a printer's apron, a doctor of the Sorbonne, a boatman of the Grève.
        ("parlement", new(2, "cap_bonnet", new("9c1f24"), new("8a1c20"), new("17161a"))
            { RobeWeave = "plain", KaftanWeave = "plain", Cap = new("17161a"), Wrap = new("17161a"), Fur = new("f2ecde"), Beard = new("8a8278"), Grey = .85f, Skin = -.6f, Build = 1.05f }, new("3f4a5e"), 92, 266),
        ("merciers", new(3, "cap_capotain", new("24385e"), new("c8a24a"), new("2a1c18"))
            { RobeWeave = "ogival", KaftanWeave = "sprigs", Fur = new("4a3222"), Beard = new("6b4224"), Skin = -.5f, Build = 1.06f }, new("7a5a38"), 92, 266),
        ("metiers", new(7, "cap_barata", new("4a5548"), new("d8ccae"), new("5a3a22"))
            { RobeWeave = "plain", KaftanWeave = "plain", Cap = new("23262c"), Fur = new("4a5548"), Beard = new("5a3a22"), Grey = .2f, Skin = -.45f }, new("8a6f45"), 104, 258),
        ("sorbonne", new(6, "cap_bonnet", new("1b1a1e"), new("efe8d8"), new("1b1a1e"))
            { RobeWeave = "plain", KaftanWeave = "plain", Cap = new("1b1a1e"), Wrap = new("1b1a1e"), Fur = new("d8cfbd"), Grey = .6f, Skin = -.7f }, new("5e4a5a"), 92, 266),
        ("quartiers", new(4, "cap_felt", new("7a4630"), new("c9bfa2"), new("2c4258"))
            { RobeWeave = "plain", KaftanWeave = "striped", Cap = new("3a3028"), Wrap = new("3a3028"), Fur = new("7a4630"), Beard = new("a0713a"), Skin = -.35f, Build = 1.08f }, new("56685c"), 112, 248),
        // Isfahan: silk of the court, the red cap of the Qizilbash, shawls of the bazaar.
        ("saray", new(1, "cap_shawl", new("b58a34"), new("7c2f4a"), new("e0c98a"))
            { RobeWeave = "ogival", KaftanWeave = "sprigs", Cap = new("8c2a2c"), Wrap = new("e4dccb"), Fur = new("2a201a"), Beard = new("1c1714") }, new("3f6a6e"), 106, 254),
        ("kizilbas", new(8, "hat_1", new("7a2a24"), new("c49a3c"), new("2f4a6b"))
            { RobeWeave = "striped", KaftanWeave = "sprigs", Cap = new("b3201f"), Fur = new("6a4a2c"), Beard = new("2a1a12"), Skin = .1f }, new("6e3a2a"), 40, 312),
        ("sii_ulema", new(2, "hat_3", new("2c2a28"), new("8a7a5a"), new("3a4a3a"))
            { RobeWeave = "plain", KaftanWeave = "plain", Wrap = new("3a4a40"), Grey = .7f }, new("4a6058"), 92, 266),
        ("esnaf", new(5, "cap_yemeni", new("4a6a6a"), new("c9a86a"), new("8c3b34"))
            { RobeWeave = "plain", KaftanWeave = "striped", Cap = new("6a4a2c"), Wrap = new("b98a4a"), Fur = new("4a6a6a"), Skin = .25f }, new("7a6a48"), 110, 250),
        ("kervan", new(3, "cap_kalpak", new("3a2c4a"), new("a8843c"), new("8f2430"))
            { RobeWeave = "plain", KaftanWeave = "ogival", Cap = new("2c4a4a"), Fur = new("3a2c22"), Beard = new("1c1714"), Build = 1.06f }, new("8a6a3c"), 72, 286),
        // Agra: a mansabdar in gold cloth, a banker in white with a red turban, a master of the workshops, a scholar in green, a headman of the Doab.
        ("mansabdar", new(3, "cap_shawl", new("d9b455"), new("a8322c"), new("2f6a5c"))
            { RobeWeave = "ogival", KaftanWeave = "sprigs", Cap = new("a8322c"), Wrap = new("e8dcc0"), Fur = new("8a5a34"), Beard = new("1c1714"), Skin = .35f, Build = 1.06f }, new("3f5a6e"), 106, 254),
        ("mahajan", new(6, "cap_maghribi", new("f0eadc"), new("f0eadc"), new("8c2a2c"))
            { RobeWeave = "plain", KaftanWeave = "plain", Wrap = new("b5342c"), Fur = new("f0eadc"), Beard = new("3a3430"), Grey = .55f, Skin = .5f, Build = 1.1f }, new("6a7a4e"), 110, 252),
        ("karhane", new(7, "cap_yemeni", new("c98a3a"), new("e6dcc6"), new("2f4c78"))
            { RobeWeave = "plain", KaftanWeave = "sprigs", Cap = new("e6dcc6"), Wrap = new("2f6a6e"), Fur = new("c98a3a"), Beard = new("1c1714"), Grey = .15f, Skin = .6f }, new("7a4a34"), 110, 250),
        ("sadr", new(2, "hat_3", new("3f5e46"), new("e6dcc6"), new("8a6a34"))
            { RobeWeave = "plain", KaftanWeave = "plain", Wrap = new("f0eadc"), Fur = new("d8c9a4"), Grey = .85f, Skin = .3f }, new("5a4a34"), 92, 266),
        ("zemindar", new(5, "cap_shawl", new("efe6d2"), new("d8a63a"), new("7a2430"))
            { RobeWeave = "plain", KaftanWeave = "striped", Cap = new("d8a63a"), Wrap = new("d9772c"), Fur = new("efe6d2"), Beard = new("1a1512"), Skin = .75f, Build = 1.08f }, new("5e6e48"), 106, 254),
        // Surat: white muslin, bright shawls and sun-browned faces.
        ("liman", new(4, "cap_shawl", new("e6dcc6"), new("2f6a5c"), new("b8353a"))
            { RobeWeave = "sprigs", KaftanWeave = "sprigs", Cap = new("d8a63a"), Wrap = new("33544c"), Fur = new("d8c08a"), Beard = new("1c1714"), Skin = .45f }, new("8a5a34"), 106, 254),
        ("tuccar", new(6, "cap_maghribi", new("efe8d8"), new("efe8d8"), new("c9702a"))
            { RobeWeave = "plain", KaftanWeave = "sprigs", Wrap = new("8f3a30"), Fur = new("efe8d8"), Grey = .4f, Skin = .55f, Build = 1.1f }, new("a87a34"), 110, 252),
        ("sarraf", new(0, "hat_4", new("a8843c"), new("efe8d8"), new("7a2430"))
            { RobeWeave = "striped", KaftanWeave = "plain", Cap = new("7a2430"), Wrap = new("b0935a"), Fur = new("a8843c"), Grey = .2f, Skin = .5f }, new("5a4a6a"), 102, 258),
        ("dokumaci", new(7, "cap_yemeni", new("d8ccb0"), new("2f4c78"), new("a63a2e"))
            { RobeWeave = "plain", KaftanWeave = "striped", Cap = new("e6ddc8"), Wrap = new("7d3a30"), Fur = new("d8ccb0"), Beard = new("1c1714"), Skin = .7f }, new("4a6a6a"), 110, 250),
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
