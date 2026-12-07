using Godot;

namespace Victoria;

public partial class Sparkline : Control
{
    public double[] Values { get; set; } = [];
    public override void _Draw()
    {
        if (Values.Length < 2) return;
        var low = Values.Min() * .95; var high = Math.Max(low + .01, Values.Max() * 1.05);
        var points = Values.Select((v, i) => new Vector2(i * Size.X / (Values.Length - 1), Size.Y - (float)((v-low)/(high-low)) * Size.Y)).ToArray();
        DrawPolyline(points, new Color("cdb57a"), 2, true);
    }
}
