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

    private (Image Sky,Image Works) OpenSky()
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
        var works=Shoals(top,n,cell);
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
        return(Image.CreateFromData(n,n,false,Image.Format.Rgba8,open),works);
    }

    // How far every point of the water lies from the nearest wall, pile or deck that stands in it.
    private Image Shoals(float[] top,int n,float cell)
    {
        var far=new float[n*n];
        bool izmir=site==CitySite.Izmir;
        System.Threading.Tasks.Parallel.For(0,n,z=>
        {
            for(int x=0;x<n;x++)
            {
                float px=(x+.5f)*cell-LightSpan/2,pz=(z+.5f)*cell-LightSpan/2;
                bool wet=izmir?pz>Shore(px)-.1f:Inland(px,pz)<.1f;
                far[z*n+x]=wet&&top[z*n+x]>.12f?0:99;
            }
        });
        float side=cell,slant=cell*1.4142f;
        for(int z=1;z<n;z++)for(int x=1;x<n-1;x++)
        {
            int at=z*n+x;
            far[at]=Min(far[at],Min(Min(far[at-1],far[at-n])+side,Min(far[at-n-1],far[at-n+1])+slant));
        }
        for(int z=n-2;z>=0;z--)for(int x=n-2;x>0;x--)
        {
            int at=z*n+x;
            far[at]=Min(far[at],Min(Min(far[at+1],far[at+n])+side,Min(far[at+n+1],far[at+n-1])+slant));
        }
        var bytes=new byte[n*n];
        for(int i=0;i<bytes.Length;i++)bytes[i]=(byte)(255*Min(1,far[i]/6));
        return Image.CreateFromData(n,n,false,Image.Format.R8,bytes);
    }

    private void Lantern(Vector3 p,float k,bool footed)
    {
        var iron=new Color("3b3a3c");
        Vector2 V(float r,float y)=>new(r*k,y*k);
        if(Ways==Culture.Japanese)
        {
            // Street light of Japan: a paper lamp in a cedar frame under a little roof of boards.
            var cedar=new Color("4a382b");mesh.Box(p.X,p.Y-.1f,p.Z,.060f*k,.80f*k,.060f*k,cedar);if(footed)mesh.Box(p.X,p.Y-.1f,p.Z,.17f*k,.15f*k,.17f*k,new("9d958a"),CityMesh.Masonry);
            mesh.Box(p.X,p.Y+.70f*k,p.Z,.15f*k,.03f*k,.15f*k,cedar);mesh.Box(p.X,p.Y+.73f*k,p.Z,.115f*k,.18f*k,.115f*k,new("e9dcb8"),CityMesh.Lamp);
            foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})mesh.Beam(p+new Vector3(a*.062f,.72f,b*.062f)*k,p+new Vector3(a*.062f,.92f,b*.062f)*k,.018f*k,cedar);
            mesh.Lathe(p+Vector3.Up*.91f*k,cedar,0,4,V(.175f,0),V(.16f,.02f),V(.012f,.11f));return;
        }
        if(Ways==Culture.Songhay)
        {
            // A clay bowl of shea butter with a wick, set in the fork of an acacia post.
            var post=new Color("6e5f49");mesh.Beam(p+Vector3.Down*.1f,p+new Vector3(.012f,.44f,0)*k,.046f*k,post);foreach(int q in new[]{-1,1})mesh.Beam(p+new Vector3(.012f,.42f,0)*k,p+new Vector3(q*.055f,.53f,q*.02f)*k,.030f*k,post);
            mesh.Lathe(p+Vector3.Up*.50f*k,new("a5603c"),CityMesh.Clay,8,V(.02f,0),V(.062f,.025f),V(.068f,.055f),V(.05f,.045f));mesh.Box(p.X,p.Y+.54f*k,p.Z,.035f*k,.055f*k,.035f*k,new("e9c98a"),CityMesh.Lamp);return;
        }
        if(footed)mesh.Lathe(p,new("9d958a"),CityMesh.Masonry,8,V(.075f,-.2f),V(.070f,.07f),V(.045f,.10f),V(.01f,.105f));
        mesh.Lathe(p,iron,0,8,V(.026f,.08f),V(.020f,.70f),V(.040f,.74f),V(.050f,.775f),V(.01f,.78f));
        mesh.Box(p.X,p.Y+.78f*k,p.Z,.082f*k,.125f*k,.082f*k,Wood,CityMesh.Lamp);
        foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})mesh.Beam(p+new Vector3(a*.043f,.775f,b*.043f)*k,p+new Vector3(a*.050f,.91f,b*.050f)*k,.012f*k,iron);
        mesh.Lathe(p+Vector3.Up*.905f*k,iron,0,4,V(.088f,0),V(.030f,.055f),V(.028f,.075f),V(.008f,.10f));
    }

    // Lanterns line the inhabited streets and stand on the squares and landing stages.
    private readonly List<Vector2> lanterns=[];
    private void HangLanterns()
    {
        var pick=new Random(1669); // Never shares a sequence with the layout.
        bool Near(float x,float z,float r,byte use)
        {
            for(int i=0;i<8;i++){float a=Tau*i/8;if(Cell(x+r*Cos(a),z+r*Sin(a),out int at)&&plan[at]==use)return true;}
            return false;
        }
        void Hang(Vector2 p)
        {
            if(DryLand(p.X,p.Y)<.1f)return;
            foreach(var q in lanterns)if(q.DistanceSquaredTo(p)<6.2f)return;
            lanterns.Add(p);
            mesh.At(Surface(p.X,p.Y));
            Lantern(Vector3.Zero,1,true);
        }
        foreach(var (line,half) in streets)
        {
            int side=1;
            for(int i=3;i<line.Length-1;i+=5)
            {
                var p=line[i];
                if(Max(Abs(p.X),Abs(p.Y))>66||!Near(p.X,p.Y,half+.9f,Built))continue;
                side=-side;Hang(p+(line[i+1]-line[i-1]).Normalized().Orthogonal()*side*half*.86f);
            }
        }
        // Canal cities light their quays as well.
        if(site is CitySite.Venice or CitySite.Amsterdam)
            foreach(var bank in Contour(.55f))for(int i=2;i<bank.Length;i+=9)if(Near(bank[i].X,bank[i].Y,1.7f,Built))Hang(bank[i]);
        for(float x=-50;x<50;x+=site==CitySite.Isfahan?4.4f:3f)for(float z=-40;z<44;z+=site==CitySite.Isfahan?4.4f:3f)
        {
            float u=x+pick.NextSingle(),v=z+pick.NextSingle();
            if(Cell(u,v,out int at)&&plan[at]==Way&&!Near(u,v,1.1f,Open)&&!Near(u,v,.8f,Built))Hang(new(u,v));
        }
    }
    private Image LanternGlow()
    {
        const int n=512;const float cell=LightSpan/n;
        var sum=new float[n*n];
        foreach(var p in lanterns)
        {
            float cx=(p.X+LightSpan/2)/cell-.5f,cz=(p.Y+LightSpan/2)/cell-.5f;int k=(int)(5/cell);
            for(int z=Math.Max(0,(int)cz-k);z<=Math.Min(n-1,(int)cz+k);z++)
            for(int x=Math.Max(0,(int)cx-k);x<=Math.Min(n-1,(int)cx+k);x++)
            {
                float d=((x-cx)*(x-cx)+(z-cz)*(z-cz))*cell*cell;
                sum[z*n+x]+=Max(0,1-d/25)/Pow(1+d/.7f,1.15f);
            }
        }
        var bytes=new byte[n*n];
        for(int i=0;i<bytes.Length;i++)bytes[i]=(byte)(255*(1-Exp(-sum[i]*1.1f)));
        return Image.CreateFromData(n,n,false,Image.Format.R8,bytes);
    }

    // The ground mask and the light maps, once every building and tree is in place. Safe away from the main thread.
    private (Image Ground,Image Sky,Image Works,Image Glow,Image Relief) Bake()
    {
        foreach(var tree in planted)Stamp(mask,new(tree.X,tree.Z),tree.Height*tree.Kind.Spread*.95f,3);
        var field=Image.CreateFromData(MaskSize,MaskSize,false,Image.Format.Rgba8,mask);
        field.GenerateMipmaps();
        HangLanterns();
        Furnish(Here.Lanterns);
        var (sky,works)=OpenSky();
        return(field,sky,works,LanternGlow(),Terrain.Relief((x,z)=>Earth(x,z).Y));
    }

    private static void Upload((Image Ground,Image Sky,Image Works,Image Glow,Image Relief) baked,params ShaderMaterial?[] materials)
    {
        using var field=baked.Ground;using var open=baked.Sky;using var built=baked.Works;using var lit=baked.Glow;using var shape=baked.Relief;
        var layout=ImageTexture.CreateFromImage(field);
        var sky=ImageTexture.CreateFromImage(open);
        var works=ImageTexture.CreateFromImage(built);
        var glow=ImageTexture.CreateFromImage(lit);
        var relief=ImageTexture.CreateFromImage(shape);
        foreach(var m in materials)
        {
            m?.SetShaderParameter("ground",layout);
            m?.SetShaderParameter("skylight",sky);
            m?.SetShaderParameter("landform",relief);
            if(m!=null&&m.Shader.ResourcePath.EndsWith("gulf.gdshader",StringComparison.Ordinal))m.SetShaderParameter("works",works);
            m?.SetShaderParameter("lanterns",glow);
            m?.SetShaderParameter("ground_span",(float)MaskSize/SamplesPerUnit);
            m?.SetShaderParameter("light_span",LightSpan);
        }
    }
}
