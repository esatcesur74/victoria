using Godot;

namespace Victoria;

internal sealed partial class Port
{
    private static bool noiseReady;

    /// Paints the value noise of coast.gdshaderinc once into two tiling maps, so that the shaders look it up instead of hashing it for every pixel.
    public static void PrepareNoise()
    {
        if(noiseReady)return;
        noiseReady=true;
        RenderingServer.GlobalShaderParameterSet("noise_map",Paint(1024,[1],[1f]));
        RenderingServer.GlobalShaderParameterSet("fractal_map",Paint(2048,[1,2,4,8],[.5f,.27f,.15f,.08f]));
    }

    // One tile spans 64 cells of the coarsest octave.
    private static ImageTexture Paint(int size,int[] octaves,float[] weights)
    {
        const int cells=64;
        var lattices=octaves.Select((o,k)=>{var dice=new Random(1600+k);var some=new float[cells*o*cells*o];for(int i=0;i<some.Length;i++)some[i]=dice.NextSingle();return some;}).ToArray();
        var data=new byte[size*size*2];
        System.Threading.Tasks.Parallel.For(0,size,y=>
        {
            for(int x=0;x<size;x++)
            {
                float sum=0;
                for(int k=0;k<octaves.Length;k++)
                {
                    int n=cells*octaves[k];var grid=lattices[k];
                    float u=(x+.5f)*n/size,v=(y+.5f)*n/size;int i=(int)u,j=(int)v;
                    float a=u-i,b=v-j;a=a*a*(3-2*a);b=b*b*(3-2*b);
                    int p=(i+1)%n,q=(j+1)%n;
                    sum+=weights[k]*Mathf.Lerp(Mathf.Lerp(grid[j*n+i],grid[j*n+p],a),Mathf.Lerp(grid[q*n+i],grid[q*n+p],a),b);
                }
                BitConverter.TryWriteBytes(data.AsSpan((y*size+x)*2),(Half)sum);
            }
        });
        var image=Image.CreateFromData(size,size,false,Image.Format.Rh,data);
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }
}
