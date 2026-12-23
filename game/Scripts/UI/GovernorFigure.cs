using Godot;

namespace Victoria.UI;

/// What a person wears and looks like. Alpha 0 in a colour leaves the cloth as it was made.
public record Outfit(int Face, string Hat, Color Robe, Color Kaftan, Color Sash)
{
    public string RobeWeave { get; init; } = "";
    public string KaftanWeave { get; init; } = "";
    public Color Cap { get; init; }
    public Color Wrap { get; init; }
    public Color Fur { get; init; }
    public Color Beard { get; init; }
    public float Grey { get; init; }
    /// -1 fair to 1 dark.
    public float Skin { get; init; }
    public float Build { get; init; } = 1;
}

/// A figure put together from layers: one body, nine faces, headwear that fits them all, and cloth woven to choice.
public partial class GovernorFigure : Control
{
    /// Where each face sits on the 960×1200 body, and the part of its picture for the round button.
    public static readonly (string Name, Rect2 Place, Rect2 Thumb)[] Faces =
    [
        ("Trimmed beard", new(349.14f, 52.72f, 253.79f, 317.24f), new(120, 280, 235, 235)),
        ("Dark brows", new(343.62f, 58.93f, 253.79f, 317.24f), new(135, 268, 235, 235)),
        ("Long greying beard", new(365, 85.85f, 223.03f, 278.79f), new(115, 245, 260, 260)),
        ("Broad face", new(371.33f, 109.93f, 207.91f, 259.89f), new(125, 215, 270, 270)),
        ("Long black beard", new(370.83f, 95.17f, 219.05f, 273.81f), new(110, 235, 260, 260)),
        ("Seafarer", new(357.73f, 98.58f, 223.03f, 278.79f), new(135, 222, 260, 260)),
        ("Elder", new(366.18f, 95.71f, 216.47f, 270.59f), new(110, 235, 270, 270)),
        ("Lined brow", new(354.22f, 62.43f, 238.96f, 298.7f), new(125, 280, 245, 245)),
        ("Moustache", new(365.69f, 60.31f, 253.79f, 317.24f), new(85, 262, 235, 235)),
    ];

    /// File, name, place, light of cap and wrap in the render; a light of 0 means there is nothing to dye.
    public record Headwear(string File, string Name, Rect2 Place, float Cap, float Wrap, Rect2 Thumb);
    private static readonly Rect2 Made = new(354, -20, 240, 320);

    public static readonly Headwear[] Hats =
    [
        new("cap_mucevveze", "Mücevveze with aigrette", Made, .302f, .50f, new(45, 90, 370, 370)),
        new("cap_kallavi", "Kallavi of a vizier", Made, 0, .508f, new(55, 80, 370, 370)),
        new("hat_1", "Red-crowned mücevveze", new(349.14f, 48.79f, 253.79f, 317.24f), .211f, .561f, new(65, 0, 370, 370)),
        new("hat_3", "Turban of the ulema", new(365, 88.16f, 223.03f, 278.79f), 0, .563f, new(60, -20, 380, 380)),
        new("hat_4", "Merchant's turban", new(371.33f, 108.43f, 207.91f, 259.89f), .248f, .574f, new(60, -30, 380, 380)),
        new("hat_6", "Captain's turban", new(357.73f, 94.83f, 223.03f, 278.79f), 0, .208f, new(60, -20, 380, 380)),
        new("cap_shawl", "Shawl turban", Made, .277f, .212f, new(40, 130, 400, 400)),
        new("cap_maghribi", "Striped turban", Made, 0, .341f, new(60, 145, 350, 350)),
        new("cap_yemeni", "Kerchief and red cap", Made, .267f, .294f, new(80, 160, 320, 320)),
        new("cap_kalpak", "Lambskin kalpak", Made, .273f, 0, new(70, 110, 340, 340)),
        new("cap_felt", "White felt cap", Made, 0, .483f, new(80, 160, 320, 320)),
        new("hat_8", "Tall kavuk", new(354.22f, 76.23f, 238.96f, 298.7f), .171f, 0, new(60, -20, 380, 380)),
        new("hat_9", "Janissary börk", new(365.69f, 61.98f, 253.79f, 317.24f), 0, 0, new(20, 0, 380, 380)),
        new("cap_sikke", "Dervish sikke", Made, .364f, .415f, new(55, 80, 370, 370)),
        new("cap_barata", "Gardener's barata", Made, .23f, 0, new(80, 140, 340, 340)),
        // Worn by the Frankish merchants, not offered to the governor.
        new("cap_capotain", "Frankish hat", Made, 0, 0, new(40, 100, 400, 400)),
        new("cap_bonnet", "Venetian bonnet", Made, 0, 0, new(60, 130, 360, 360)),
    ];
    public const int Offered = 15;

    public static readonly (string File, string Name)[] Weaves =
        [("", "Court silk"), ("plain", "Plain"), ("striped", "Striped"), ("sprigs", "Sprigs"), ("ogival", "Tulips"), ("cintamani", "Çintamani"), ("crescents", "Crescents")];

    private readonly TextureRect body, face, hat;
    private readonly ShaderMaterial robe = new(), skin = new(), felt = new();
    private Outfit? worn;
    private static Texture2D? blank;

    public GovernorFigure()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        robe.Shader = GD.Load<Shader>("res://Art/UI/Characters/Governor/robe.gdshader");
        skin.Shader = felt.Shader = GD.Load<Shader>("res://Art/UI/Characters/Governor/dye.gdshader");
        robe.SetShaderParameter("mask", Part("body_mask"));
        robe.SetShaderParameter("cloth", Part("body_cloth"));
        robe.SetShaderParameter("trim", Part("body_trim"));
        skin.SetShaderParameter("face", true);
        body = Layer("body", robe);
        face = Layer("face_1", skin);
        hat = Layer("cap_mucevveze", felt);
        Resized += Arrange;
    }

    private TextureRect Layer(string file, ShaderMaterial material)
    {
        var layer = this.Add(Ui.Image($"Characters/Governor/{file}.png"));
        layer.Material = material;
        layer.TextureFilter = TextureFilterEnum.ParentNode;
        return layer;
    }

    private static Texture2D Part(string file) => Ui.Tex($"Characters/Governor/{file}.png");

    public static Texture2D FaceThumb(int i) => new AtlasTexture { Atlas = Part($"face_{i + 1}"), Region = Faces[i].Thumb };
    public static Texture2D HatThumb(int i) => new AtlasTexture { Atlas = Part(Hats[i].File), Region = Hats[i].Thumb };

    public static Texture2D Weave(string file)
    {
        if (file != "" && file != "plain") return Part("weave_" + file);
        if (blank != null) return blank;
        var image = Image.CreateEmpty(4, 4, false, Image.Format.Rgb8);
        return blank = ImageTexture.CreateFromImage(image);
    }

    public void Show(Outfit o)
    {
        worn = o;
        // Fair skin gains a little blue, dark skin keeps its warmth.
        var tone = o.Skin < 0 ? Vector3.One.Lerp(new(1.13f, 1.17f, 1.24f), -o.Skin) : Vector3.One.Lerp(new(.62f, .53f, .45f), o.Skin);
        robe.SetShaderParameter("robe", o.Robe);
        robe.SetShaderParameter("kaftan", o.Kaftan);
        robe.SetShaderParameter("sash", o.Sash);
        robe.SetShaderParameter("fur", o.Fur);
        robe.SetShaderParameter("skin", tone);
        robe.SetShaderParameter("robe_woven", o.RobeWeave != "");
        robe.SetShaderParameter("kaftan_woven", o.KaftanWeave != "");
        robe.SetShaderParameter("robe_weave", Weave(o.RobeWeave));
        robe.SetShaderParameter("kaftan_weave", Weave(o.KaftanWeave));

        face.Texture = Part($"face_{o.Face + 1}");
        skin.SetShaderParameter("mask", Part($"face_{o.Face + 1}_mask"));
        skin.SetShaderParameter("beard", o.Beard);
        skin.SetShaderParameter("grey", o.Grey);
        skin.SetShaderParameter("skin", tone);

        var piece = Array.Find(Hats, h => h.File == o.Hat) ?? Hats[0];
        hat.Texture = Part(piece.File);
        felt.SetShaderParameter("mask", Part(piece.File + "_mask"));
        felt.SetShaderParameter("cap", piece.Cap > 0 ? o.Cap : new Color(0, 0, 0, 0));
        felt.SetShaderParameter("wrap", piece.Wrap > 0 ? o.Wrap : new Color(0, 0, 0, 0));
        felt.SetShaderParameter("usual", new Vector2(Math.Max(.05f, piece.Cap * 1.45f), Math.Max(.05f, piece.Wrap * 1.1f)));
        Arrange();
    }

    private void Arrange()
    {
        if (worn == null) return;
        var scale = Size.X / 960;
        // A stouter man is wider in the robe; the neck stays under the head.
        body.At(474 * scale * (1 - worn.Build), 0, 960 * scale * worn.Build, 1200 * scale);
        void Set(Control c, Rect2 p) => c.At(p.Position.X * scale, p.Position.Y * scale, p.Size.X * scale, p.Size.Y * scale);
        Set(face, Faces[worn.Face].Place);
        Set(hat, (Array.Find(Hats, h => h.File == worn.Hat) ?? Hats[0]).Place);
    }
}
