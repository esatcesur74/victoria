using Godot;
using static System.MathF;
namespace Victoria;

internal sealed partial class Port
{
    // A distance field lets roads, wheel tracks and streambanks follow the actual
    // triangulated terrain. Its two channels encode proximity to road and water.
    private const int MaskSize=2048;
    private const int SamplesPerUnit=8;
    // Road, water, built-up ground and woodland.
    private byte[]? ground;
    private byte[] mask=>ground??=new byte[MaskSize*MaskSize*4];
    private readonly List<(Vector2 a,Vector2 b)> roads=[];

    private bool NearRoad(Vector2 p,float tolerance)
    {
        foreach(var (a,b) in roads)
        {
            if(p.X<Math.Min(a.X,b.X)-tolerance||p.X>Math.Max(a.X,b.X)+tolerance||p.Y<Math.Min(a.Y,b.Y)-tolerance||p.Y>Math.Max(a.Y,b.Y)+tolerance)continue;
            if(Geometry2D.GetClosestPointToSegment(p,a,b).DistanceSquaredTo(p)<tolerance*tolerance)return true;
        }
        return false;
    }

    private static void Stamp(byte[] mask, Vector2 point,float width,int channel)
    {
        var center=point*SamplesPerUnit+Vector2.One*(MaskSize/2);
        float radius=width*SamplesPerUnit;
        if(radius<.5f)return;
        int y0=Math.Max(0,(int)(center.Y-radius)),y1=Math.Min(MaskSize-1,(int)(center.Y+radius));
        int x0=Math.Max(0,(int)(center.X-radius)),x1=Math.Min(MaskSize-1,(int)(center.X+radius));
        for(int y=y0;y<=y1;y++)
        for(int x=x0;x<=x1;x++)
        {
            float dx=x-center.X,dy=y-center.Y;
            float t=(dx*dx+dy*dy)/(radius*radius);
            if(t>=1)continue;
            int offset=4*(y*MaskSize+x)+channel;
            mask[offset]=Math.Max(mask[offset],(byte)(255*(1-Sqrt(t))));
        }
    }
}
