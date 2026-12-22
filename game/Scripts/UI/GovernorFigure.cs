using Godot;

namespace Victoria.UI;

/// The governor put together from layers: one body, ten heads, and cloth in the chosen colours.
public partial class GovernorFigure : Control
{
    /// Where each head sits on the 960×1200 body, and the part of its picture that holds the face.
    public static readonly (string Name, Rect2 Place, Rect2 Face, bool Cap)[] Heads =
    [
        ("Mücevveze with aigrette", new(380, 40, 200, 332), new(26, 130, 140, 140), true),
        ("Red-crowned turban", new(349.14f, 52.72f, 253.79f, 317.24f), new(120, 255, 270, 270), true),
        ("Blue-crowned turban", new(343.62f, 58.93f, 253.79f, 317.24f), new(125, 240, 270, 270), true),
        ("Ulema turban, grey beard", new(365, 85.85f, 223.03f, 278.79f), new(110, 225, 280, 280), true),
        ("Merchant's turban", new(371.33f, 109.93f, 207.91f, 259.89f), new(110, 195, 290, 290), true),
        ("Wide turban, black beard", new(370.83f, 95.17f, 219.05f, 273.81f), new(105, 215, 280, 280), false),
        ("Captain's turban", new(357.73f, 98.58f, 223.03f, 278.79f), new(120, 200, 290, 290), true),
        ("Elder's turban, white beard", new(366.18f, 95.71f, 216.47f, 270.59f), new(105, 215, 290, 290), true),
        ("Tall kavuk", new(354.22f, 62.43f, 238.96f, 298.7f), new(110, 260, 270, 270), true),
        ("Janissary börk, moustache", new(365.69f, 60.31f, 253.79f, 317.24f), new(75, 235, 270, 270), false),
    ];

    private readonly TextureRect body, head;
    private readonly ShaderMaterial cloth = new(), hair = new();

    public GovernorFigure()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        cloth.Shader = hair.Shader = GD.Load<Shader>("res://Art/UI/Characters/Governor/dye.gdshader");
        cloth.SetShaderParameter("mask", Ui.Tex("Characters/Governor/body_mask.png"));
        body = this.Add(Ui.Image("Characters/Governor/body.png"));
        body.Material = cloth;
        head = this.Add(Ui.Image("Characters/Governor/head_0.png"));
        head.Material = hair;
        body.TextureFilter = head.TextureFilter = TextureFilterEnum.ParentNode;
        Resized += Arrange;
    }

    public static Texture2D Face(int look) => new AtlasTexture { Atlas = Ui.Tex($"Characters/Governor/head_{look}.png"), Region = Heads[look].Face };

    public void Show(int look, Color robe, Color kaftan, Color sash, Color? cap, int age)
    {
        cloth.SetShaderParameter("red_part", robe);
        cloth.SetShaderParameter("green_part", sash);
        cloth.SetShaderParameter("blue_part", kaftan);
        head.Texture = Ui.Tex($"Characters/Governor/head_{look}.png");
        hair.SetShaderParameter("mask", Ui.Tex($"Characters/Governor/head_{look}_mask.png"));
        hair.SetShaderParameter("red_part", cap ?? new Color(0, 0, 0, 0));
        hair.SetShaderParameter("green_part", new Color(0, 0, 0, 0));
        hair.SetShaderParameter("grey", Mathf.Clamp((age - 42) / 28f, 0, 1) * .85f);
        this.look = look;
        Arrange();
    }

    private int look;

    private void Arrange()
    {
        var scale = Size.X / 960;
        body.At(0, 0, 960 * scale, 1200 * scale);
        var place = Heads[look].Place;
        head.At(place.Position.X * scale, place.Position.Y * scale, place.Size.X * scale, place.Size.Y * scale);
    }
}
