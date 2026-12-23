using Godot;
using static System.MathF;
namespace Victoria;

// Relief around a city, eroded by tools/terrain/bake_country.py or measured and turned by bake_survey.py.
internal sealed class Country
{
    public const float Span=720, Reach=352;
    private const int Size=1024;
    private const float Low=-12, High=116;
    private readonly float[] height=new float[Size*Size];
    private readonly float[]? bank;   // Distance to the nearest shore, for measured cities.
    private readonly byte[] flow=new byte[Size*Size], silt=new byte[Size*Size];
    private static readonly Dictionary<CitySite,Country> loaded=[];

    public static Country Of(CitySite site)
    {
        lock(loaded)return loaded.TryGetValue(site,out var c)?c:loaded[site]=new(site);
    }

    private Country(CitySite site)
    {
        using var image=GD.Load<Image>($"res://Art/City/Country/country_{site.ToString().ToLowerInvariant()}.png");
        var data=image.GetData();
        for(int i=0;i<height.Length;i++)
        {
            height[i]=Low+(High-Low)*(data[4*i]*256+data[4*i+1])/65535f;
            flow[i]=data[4*i+2];
            silt[i]=data[4*i+3];
        }
        if(!Recipe.Of(site).Surveyed)return;
        using var shore=GD.Load<Image>($"res://Art/City/Country/shore_{site.ToString().ToLowerInvariant()}.png");
        data=shore.GetData();
        bank=new float[Size*Size];
        for(int i=0;i<bank.Length;i++)bank[i]=64*((data[4*i]*256+data[4*i+1])/65535f-.5f);
    }

    private static (int At,float U,float V) Find(float x,float z)
    {
        float u=Math.Clamp((x/Span+.5f)*Size-.5f,0,Size-1.001f),v=Math.Clamp((z/Span+.5f)*Size-.5f,0,Size-1.001f);
        return ((int)v*Size+(int)u,u-(int)u,v-(int)v);
    }
    private static float Blend(float[] map,float x,float z)
    {
        var (at,u,v)=Find(x,z);
        return (map[at]*(1-u)+map[at+1]*u)*(1-v)+(map[at+Size]*(1-u)+map[at+Size+1]*u)*v;
    }
    public float Height(float x,float z)=>Blend(height,x,z);
    public float Bank(float x,float z)=>Blend(bank!,x,z);
    public float Flow(float x,float z)=>flow[Find(x,z).At]/255f;

    // Slope of the finished ground with running water and sediment, one texel per height sample.
    public Image Relief(Func<float,float,float> ground)
    {
        const float cell=Span/Size;
        var level=new float[Size*Size];
        System.Threading.Tasks.Parallel.For(0,Size,j=>
        {
            for(int i=0;i<Size;i++)level[j*Size+i]=ground((i+.5f)*cell-Span/2,(j+.5f)*cell-Span/2);
        });
        var pixels=new byte[Size*Size*4];
        System.Threading.Tasks.Parallel.For(0,Size,j=>
        {
            int up=Math.Max(0,j-1),down=Math.Min(Size-1,j+1);
            for(int i=0;i<Size;i++)
            {
                int left=Math.Max(0,i-1),right=Math.Min(Size-1,i+1),at=j*Size+i;
                var n=new Vector3(level[j*Size+left]-level[j*Size+right],2*cell,level[up*Size+i]-level[down*Size+i]).Normalized();
                pixels[4*at]=(byte)(127.5f+127.5f*n.X);
                pixels[4*at+1]=(byte)(127.5f+127.5f*n.Z);
                pixels[4*at+2]=flow[at];
                pixels[4*at+3]=silt[at];
            }
        });
        var image=Image.CreateFromData(Size,Size,false,Image.Format.Rgba8,pixels);
        image.GenerateMipmaps();
        return image;
    }
}
