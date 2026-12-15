using Godot;
using static System.MathF;
namespace Victoria;

internal sealed partial class Port
{
    // A distance field lets roads, wheel tracks and streambanks follow the actual
    // triangulated terrain. Its two channels encode proximity to road and water.
    private const int MaskSize=2048;
    private const int SamplesPerUnit=8;
    private readonly List<(Vector2 a,Vector2 b)> roads=[];

    private bool NearRoad(Vector2 p,float tolerance)
    {
        foreach(var (a,b) in roads)
            if(Geometry2D.GetClosestPointToSegment(p,a,b).DistanceSquaredTo(p)<tolerance*tolerance)return true;
        return false;
    }

    private static void Stamp(byte[] mask, Vector2 point,float width,int channel)
    {
        var center=point*SamplesPerUnit+Vector2.One*(MaskSize/2);
        float radius=width*SamplesPerUnit;
        int y0=Math.Max(0,(int)(center.Y-radius)),y1=Math.Min(MaskSize-1,(int)(center.Y+radius));
        int x0=Math.Max(0,(int)(center.X-radius)),x1=Math.Min(MaskSize-1,(int)(center.X+radius));
        for(int y=y0;y<=y1;y++)
        for(int x=x0;x<=x1;x++)
        {
            float dx=x-center.X,dy=y-center.Y;
            float t=(dx*dx+dy*dy)/(radius*radius);
            if(t>=1)continue;
            int offset=2*(y*MaskSize+x)+channel;
            mask[offset]=Math.Max(mask[offset],(byte)(255*(1-Sqrt(t))));
        }
    }

    private void MakePaths(ShaderMaterial surface)
    {
        var mask=new byte[MaskSize*MaskSize*2];
        void Path(float width,params Vector2[] bends)
        {
            for(int i=1;i<bends.Length;i++)
            {
                var a=bends[i-1];var b=bends[i];
                roads.Add((a,b));
                int steps=(int)(a.DistanceTo(b)*12)+1;
                for(int k=0;k<steps;k++)
                {
                    var p=a.CubicInterpolate(b,bends[Math.Max(0,i-2)],bends[Math.Min(i+1,bends.Length-1)],k/(float)steps);
                    float variation=1+.064f*Cos(p.X*1.37f+p.Y*.46f)+.05f*Sin(p.Y*1.85f);
                    Stamp(mask,p,width*variation,0);
                }
            }
        }

        Path(1.65f,new(-117,-4),new(-91,-7),new(-66,-11),new(-54,-8),new(-43,-4),
            new(-34,-3),new(-22,-6),new(-14,-5),new(-11,1),new(1,2),new(15,2),new(27,4),
            new(41,2),new(55,-4),new(72,-6),new(95,-21),new(116,-26));
        Path(1.14f,new(-105,27),new(-72,20),new(-58,11),new(-50,7),new(-41,7),new(-29,5),new(-21,5.65f),new(-16,2.28f),new(-13.4f,2.14f),new(-11,1));
        Path(1.38f,new(-54,-8),new(-51,-23),new(-41,-29),new(-36,-38),new(-43,-51),new(-60,-62),new(-66,-112));
        Path(1.33f,new(41,2),new(45,-6),new(46,-16),new(51,-24),new(64,-28),new(83,-49),new(106,-82));
        Path(1.26f,new(1,11),new(1,2),new(2,-10),new(2.7f,-18),new(2.5f,-27),new(8,-39),new(4,-65),new(21,-111));
        Path(1.48f,new(13,14),new(13,2),new(12,-9),new(24,-21),new(27,-23));
        Path(1.12f,new(-11,1),new(-10,-10),new(-10,-25),new(-12,-36),new(-9,-45),new(8,-39));
        Path(1.26f,new(-35,-3),new(-28,-10),new(-19,-10.7f),new(-8,-10),new(12,-9),new(33,-10),new(45,-6));
        Path(1.1f,new(-11,1),new(-10.51f,6.5f),new(-3,8),new(12,12),new(27,10),new(34,3));
        for(float z=-113;z<Shore(Stream(9))+.2f;z+=.075f)
            Stamp(mask,new(Stream(z),z),1.33f+.17f*Sin(.63f*z)+.14f*Cos(.28f*z),1);
        using var field=Image.CreateFromData(MaskSize,MaskSize,false,Image.Format.Rg8,mask);
        field.GenerateMipmaps();
        surface.SetShaderParameter("paths",ImageTexture.CreateFromImage(field));
        surface.SetShaderParameter("path_span",(float)MaskSize/SamplesPerUnit);
    }
}
