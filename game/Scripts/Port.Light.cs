using Godot;
using static System.MathF;
namespace Victoria;

internal sealed partial class Port
{
    // The finished city is read back as a height field. The sky visible from each point darkens lanes,
    // courtyards and the foot of walls, which the fixed sun shadow alone cannot do.
    private const int LightSize=896;
    private const float LightSpan=144;
    private static readonly float[] Reach=[.22f,.45f,.8f,1.3f,2.1f,3.4f,5.4f];

    private ImageTexture OpenSky()
    {
        const int n=LightSize;
        const float cell=LightSpan/n;
        var top=new float[n*n];
        var floor=new float[n*n];
        System.Threading.Tasks.Parallel.For(0,n,z=>
        {
            for(int x=0;x<n;x++)
                top[z*n+x]=floor[z*n+x]=Max(0,Surface((x+.5f)*cell-LightSpan/2,(z+.5f)*cell-LightSpan/2).Y);
        });
        mesh.Raster(top,n,LightSpan);
        foreach(var tree in planted)
        {
            float r=tree.Height*tree.Kind.Spread*.62f;
            int cx=(int)((tree.X+LightSpan/2)/cell),cz=(int)((tree.Z+LightSpan/2)/cell),k=(int)(r/cell)+1;
            for(int z=Math.Max(0,cz-k);z<=Math.Min(n-1,cz+k);z++)
            for(int x=Math.Max(0,cx-k);x<=Math.Min(n-1,cx+k);x++)
            {
                float q=1-((x-cx)*(x-cx)+(z-cz)*(z-cz))*cell*cell/(r*r);
                if(q>0)top[z*n+x]=Max(top[z*n+x],floor[z*n+x]+tree.Height*.55f*Sqrt(q));
            }
        }
        const int rays=12;
        var step=new (int X,int Z,float Inverse)[rays*Reach.Length];
        for(int i=0;i<rays;i++)
        for(int j=0;j<Reach.Length;j++)
        {
            float a=Tau*(i+(j%2)*.5f)/rays;
            step[i*Reach.Length+j]=((int)Round(Cos(a)*Reach[j]/cell),(int)Round(Sin(a)*Reach[j]/cell),1/Reach[j]);
        }
        var open=new byte[n*n*4];
        float[] eye=[.15f,1.1f,2.2f];
        System.Threading.Tasks.Parallel.For(0,n,z=>
        {
            Span<float> horizon=stackalloc float[4];
            Span<float> level=stackalloc float[4];
            Span<float> sum=stackalloc float[4];
            for(int x=0;x<n;x++)
            {
                int at=z*n+x;
                for(int k=0;k<3;k++)level[k]=floor[at]+eye[k];
                level[3]=top[at]+.02f;
                sum.Clear();
                for(int i=0;i<rays;i++)
                {
                    horizon.Clear();
                    for(int j=0;j<Reach.Length;j++)
                    {
                        var (dx,dz,inverse)=step[i*Reach.Length+j];
                        int u=x+dx,v=z+dz;
                        if((uint)u>=n||(uint)v>=n)break;
                        float h=top[v*n+u];
                        for(int k=0;k<4;k++)horizon[k]=Max(horizon[k],(h-level[k])*inverse);
                    }
                    // Cosine weighted: the sky above the horizon angle is 1/(1+tan²).
                    for(int k=0;k<4;k++)sum[k]+=1/(1+horizon[k]*horizon[k]);
                }
                for(int k=0;k<4;k++)open[at*4+k]=(byte)(255*sum[k]/rays);
            }
        });
        using var image=Image.CreateFromData(n,n,false,Image.Format.Rgba8,open);
        return ImageTexture.CreateFromImage(image);
    }

    // Upload the ground mask and sky map once every building and tree is in place.
    private void FinishGround(params ShaderMaterial?[] materials)
    {
        foreach(var tree in planted)Stamp(mask,new(tree.X,tree.Z),tree.Height*tree.Kind.Spread*.95f,3);
        using var field=Image.CreateFromData(MaskSize,MaskSize,false,Image.Format.Rgba8,mask);
        field.GenerateMipmaps();
        var layout=ImageTexture.CreateFromImage(field);
        var sky=OpenSky();
        var relief=Terrain.Relief((x,z)=>Surface(x,z).Y);
        foreach(var m in materials)
        {
            m?.SetShaderParameter("ground",layout);
            m?.SetShaderParameter("skylight",sky);
            m?.SetShaderParameter("country",relief);
            m?.SetShaderParameter("ground_span",(float)MaskSize/SamplesPerUnit);
            m?.SetShaderParameter("light_span",LightSpan);
        }
    }
}
