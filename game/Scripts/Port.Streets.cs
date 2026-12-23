using Godot;
using static System.MathF;
namespace Victoria;

// Streets come first, houses then line both sides and share the space that is left.
internal sealed partial class Port
{
    private const byte Open=0, Way=1, Built=2;
    private byte[]? lots;
    private byte[] plan=>lots??=new byte[MaskSize*MaskSize];
    private readonly List<(Vector2[] Line,float Half)> streets=[];

    private static bool Cell(float x,float z,out int at)
    {
        int u=(int)Floor(x*SamplesPerUnit)+MaskSize/2,v=(int)Floor(z*SamplesPerUnit)+MaskSize/2;
        at=v*MaskSize+u;
        return (uint)u<MaskSize&&(uint)v<MaskSize;
    }
    private float DryLand(float x,float z)=>OnDeck(x,z,out _)?1:site==CitySite.Izmir?z>150?Height(x,z)-.4f:Min(Shore(x)-z-1.0f,Abs(x-Stream(z))-.75f):Inland(x,z)-.35f;

    private bool Fits(float x,float z,float yaw,float w,float d,float margin=.4f)
    {
        float c=Cos(yaw),s=Sin(yaw);
        int nu=(int)(w/.22f)+1,nv=(int)(d/.22f)+1;
        for(int i=0;i<=nu;i++)
        for(int j=0;j<=nv;j++)
        {
            float u=(i/(float)nu-.5f)*w,v=(j/(float)nv-.5f)*d;
            float px=x+u*c+v*s,pz=z-u*s+v*c;
            if(!Cell(px,pz,out int at)||plan[at]!=Open)return false;
            if((i==0||i==nu)&&(j==0||j==nv||j==nv/2)&&DryLand(px,pz)<margin)return false;
        }
        return true;
    }
    private void Claim(float x,float z,float yaw,float w,float d,byte use=Built)
    {
        float c=Cos(yaw),s=Sin(yaw);
        int nu=(int)(w/.09f)+1,nv=(int)(d/.09f)+1;
        for(int i=0;i<=nu;i++)
        for(int j=0;j<=nv;j++)
        {
            float u=(i/(float)nu-.5f)*w,v=(j/(float)nv-.5f)*d;
            if(Cell(x+u*c+v*s,z-u*s+v*c,out int at))plan[at]=use;
        }
    }
    private void ClaimLine(Vector2[] line,float half)
    {
        for(int i=1;i<line.Length;i++)
        {
            int n=(int)(line[i-1].DistanceTo(line[i])/.1f)+1;
            for(int k=0;k<=n;k++)
            {
                var p=line[i-1].Lerp(line[i],k/(float)n);
                int r=(int)Ceiling(half*SamplesPerUnit);
                for(int v=-r;v<=r;v++)for(int u=-r;u<=r;u++)
                    if(u*u+v*v<=half*half*SamplesPerUnit*SamplesPerUnit&&
                       Cell(p.X+u/(float)SamplesPerUnit,p.Y+v/(float)SamplesPerUnit,out int at)&&plan[at]==Open)plan[at]=Way;
            }
        }
    }

    private static Vector2[] Curve(Vector2[] bends)
    {
        var points=new List<Vector2>();
        for(int i=1;i<bends.Length;i++)
        {
            int n=Math.Max(1,(int)(bends[i-1].DistanceTo(bends[i])/.5f));
            for(int k=0;k<n;k++)
                points.Add(bends[i-1].CubicInterpolate(bends[i],bends[Math.Max(0,i-2)],bends[Math.Min(i+1,bends.Length-1)],k/(float)n));
        }
        points.Add(bends[^1]);
        return [.. points];
    }

    // half is the clear width to each side; the ground mask fades out just beyond it.
    private void Street(float half,params Vector2[] bends)
    {
        var line=Curve(bends);
        streets.Add((line,half));
        for(int i=1;i<line.Length;i++)
        {
            roads.Add((line[i-1],line[i]));
            int n=(int)(line[i-1].DistanceTo(line[i])/.09f)+1;
            for(int k=0;k<n;k++)
            {
                var p=line[i-1].Lerp(line[i],k/(float)n);
                Stamp(mask,p,(half+.10f)*1.42f*(1+.07f*Cos(p.X*1.37f+p.Y*.46f)),0);
            }
        }
        ClaimLine(line,half);
    }

    private readonly record struct Fabric(Style Style,Vector2 Width,Vector2 Depth,Vector2 Gap,float Setback=.06f,bool Rows=false);

    private void Frontage(Vector2[] line,float half,Fabric f,Func<Vector2,float> density)
    {
        foreach(int side in new[]{-1,1})
        {
            float total=0;
            for(int i=1;i<line.Length;i++)total+=line[i-1].DistanceTo(line[i]);
            float s=R(0,.6f);
            while(s<total-.6f)
            {
                float w=R(f.Width.X,f.Width.Y),d=R(f.Depth.X,f.Depth.Y);
                var (p,t)=Along(line,s+w/2);
                var n=t.Orthogonal()*side;
                float chance=density(p);
                if(R()>chance*1.05f){s+=chance<.02f?1.5f:w*R(.6f,1.2f);continue;}
                float back=half+f.Setback+(f.Rows?0:R(0,.16f));
                bool placed=false;
                for(int attempt=0;attempt<3&&!placed;attempt++)
                {
                    var c=p+n*(back+d/2);
                    float yaw=Atan2(-n.X,-n.Y)+(f.Rows?0:R(-.05f,.05f));
                    // Terraces share walls, so their test footprint is a grid cell smaller.
                    if(f.Rows?Fits(c.X,c.Y,yaw,w-.24f,d-.16f,.1f):Fits(c.X,c.Y,yaw,w,d))
                    {
                        Claim(c.X,c.Y,yaw,f.Rows?w-.04f:w+.04f,d+.04f);
                        Home(f.Style,c.X,c.Y,yaw,f.Rows?w-.01f:w-.05f,d,Mathf.Clamp(chance*R(.5f,1.25f),0,1));
                        if(f.Style==Style.Aegean&&R()<.45f)
                        {
                            float yd=R(1,1.7f);var y=p+n*(back+d+yd/2+.02f);
                            if(Fits(y.X,y.Y,yaw,w,yd))
                            {
                                Claim(y.X,y.Y,yaw,w,yd);Yard(y.X,y.Y,yaw,w,yd);
                                if(R()<.7f)Plant(R()<.6f?Orchard:Olive,y.X,y.Y,R(.8f,1.25f));
                            }
                        }
                        placed=true;
                    }
                    else{w=Max(f.Width.X*.8f,w*.84f);d=Max(f.Depth.X*.8f,d*.84f);}
                }
                s+=placed?w+R(f.Gap.X,f.Gap.Y):f.Rows?.15f:.45f;
            }
        }
    }
    private static (Vector2 Point,Vector2 Heading) Along(Vector2[] line,float s)
    {
        for(int i=1;i<line.Length;i++)
        {
            float l=line[i-1].DistanceTo(line[i]);
            if(s<=l||i==line.Length-1)return(line[i-1].Lerp(line[i],Min(1,s/Max(l,1e-3f))),(line[i]-line[i-1]).Normalized());
            s-=l;
        }
        return(line[0],Vector2.Right);
    }

    // Winding parallel lanes with cross alleys, clipped wherever something already stands.
    private void Quarter(Vector2 centre,Vector2 radius,float angle,float spacing,float alley,Fabric f,float fullness=1,float half=.32f)
    {
        var axis=Vector2.Right.Rotated(angle);var across=axis.Orthogonal();
        float phase=R(0,Tau);
        float Density(Vector2 p)
        {
            var q=p-centre;
            float r=new Vector2(q.Dot(axis)/radius.X,q.Dot(across)/radius.Y).Length();
            return fullness*(1-Mathf.SmoothStep(.74f,1.06f,r));
        }
        var fresh=new List<Vector2[]>();
        void Lane(Func<float,Vector2> at,float reach)
        {
            var run=new List<Vector2>();
            void Flush()
            {
                if(run.Count>5)
                {
                    var line=run.ToArray();fresh.Add(line);
                }
                run.Clear();
            }
            for(float u=-reach;u<=reach;u+=.5f)
            {
                var p=at(u);
                bool free=Density(p)>.05f&&DryLand(p.X,p.Y)>.5f&&Cell(p.X,p.Y,out int c)&&plan[c]!=Built&&
                    Cell(p.X+.4f,p.Y,out int a)&&plan[a]!=Built&&Cell(p.X-.4f,p.Y,out int b)&&plan[b]!=Built&&
                    Cell(p.X,p.Y+.4f,out int d)&&plan[d]!=Built&&Cell(p.X,p.Y-.4f,out int e)&&plan[e]!=Built;
                if(free)run.Add(p);else Flush();
            }
            Flush();
        }
        for(float v=-radius.Y+spacing*.5f;v<radius.Y;v+=spacing)
        {
            float row=v;
            Lane(u=>centre+axis*u+across*(row+.55f*Sin(u*.23f+phase+row)+.25f*Sin(u*.61f+row*2)),radius.X);
        }
        for(float u=-radius.X+alley*.5f;u<radius.X;u+=alley)
        {
            float col=u+R(-.8f,.8f);
            Lane(v=>centre+across*v+axis*(col+.4f*Sin(v*.33f+phase*2+col)),radius.Y);
        }
        foreach(var line in fresh)Street(half,line);
        foreach(var line in fresh)Frontage(line,half,f,Density);
    }

    // Trees in even rows on one or both sides of a street.
    private void Allee(Vector2[] line,float half,float gap,bool left,bool right,Func<Vector2,float> density)
    {
        float total=0;
        for(int i=1;i<line.Length;i++)total+=line[i-1].DistanceTo(line[i]);
        for(float s=gap*.5f;s<total;s+=gap)foreach(int side in new[]{-1,1})
        {
            if(side<0?!left:!right)continue;
            var (p,t)=Along(line,s);if(density(p)<.12f)continue;
            var q=p+t.Orthogonal()*side*(half+.32f);
            if(!Fits(q.X,q.Y,0,.3f,.3f,.2f))continue;
            Claim(q.X,q.Y,0,.55f,.55f);
            Plant(Plane,q.X,q.Y,R(1.25f,1.55f));
        }
    }

    // Trees in the gaps behind the houses.
    private void Gardens(Vector2 centre,Vector2 radius,int tries,Action<float,float> plant,float room=.55f)
    {
        for(int i=0;i<tries;i++)
        {
            float a=R(0,Tau),r=Sqrt(R());
            float x=centre.X+radius.X*r*Cos(a),z=centre.Y+radius.Y*r*Sin(a);
            if(!Fits(x,z,0,room,room,.2f))continue;
            Claim(x,z,0,room*1.5f,room*1.5f);
            plant(x,z);
        }
    }
}
