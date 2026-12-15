using Godot;
using static System.MathF;
using static Victoria.CityMesh;

namespace Victoria;

internal enum CitySite { Izmir, Venice, Amsterdam, Isfahan, Surat }

internal sealed partial class Port
{
    private CitySite site;
    private readonly List<Rect2> reserved = [];
    private readonly List<(Vector2 a, Vector2 b, float radius)> avenues = [];
    private readonly Color blueTile = new("287a89"), sandstone = new("dcc29a");
    private bool Lagoon => site == CitySite.Venice;
    private bool Dutch => site == CitySite.Amsterdam;
    private bool Persian => site == CitySite.Isfahan;
    private bool Flat => Lagoon || Dutch;
    private static float Grand(float x) => 2 + 6*Sin(x*.104f);
    private static float River(float x) => 13 + .16f*x + 2.2f*Sin(x*.13f);

    // Signed distance to the nearest bank. The same field drives foam and lot placement.
    private float Inland(float x,float z)
    {
        if(Lagoon)
        {
            float edge=Min(21-z+1.9f*Sin(.19f*x),z+32+3*Sin(.24f*x));
            edge+=.53f*Sin(.79f*x)+.28f*Cos(1.36f*x);
            float island=Min(edge,46-Abs(x)+2*Sin(z*.38f));
            float channels=Min(Abs(z-Grand(x))-3.4f,Abs(x+17+.26f*z)-1.53f);
            return Min(island,Min(channels,Abs(x-21-.19f*z)-1.61f));
        }
        if(Dutch)
        {
            float canals=Min(Abs(x+17),Min(Abs(x+2),Abs(x-15)))-2.18f;
            return Min(15+.06f*x-z,Min(canals,Abs(z+10)-1.78f));
        }
        return Persian ? 40 : Abs(z-River(x))-7.7f+.43f*Sin(.68f*x)+.19f*Sin(1.48f*x);
    }

    private float RegionalHeight(float x,float z)
    {
        float baseY=Flat?.76f:1.05f;
        float edge=Max(Abs(x),Abs(z));
        float hills=Mathf.SmoothStep(39,86,edge);
        float folds=Sin(x*.31f+z*.19f)+.57f*Cos(z*.39f-x*.11f)+.19f*Sin(x*1.14f+.31f*z);
        if(Dutch)baseY+=.14f*folds+hills*1.9f*(1+.42f*folds);
        if(!Flat)
        {
            float ridge=1+.51f*Sin(.116f*x+.05f*z)+.32f*Cos(.23f*z)+.31f*folds;
            baseY+=.22f*Sin(.23f*x)*Cos(.26f*z)+hills*(Persian?10:5)*Max(.19f,ridge);
            baseY+=Mathf.SmoothStep(14,35,edge)*(.93f+.45f*folds);
        }
        return Max(-3,Min(baseY,Inland(x,z)*(Flat?2.5f:.61f)));
    }
    private Vector3 Surface(float x,float z) => site==CitySite.Izmir ? Ground(x,z) : new(x,RegionalHeight(x,z),z);
    private void Reserve(float x,float z,float w,float d) => reserved.Add(new(x-w/2,z-d/2,w,d));
    private void Avenue(float radius,params Vector2[] points)
    {
        for(int i=1;i<points.Length;i++) avenues.Add((points[i-1],points[i],radius));
    }
    private bool Available(Vector2 p,float w,float d)
    {
        var box=new Rect2(p-new Vector2(w,d)*.5f,new(w,d));
        if(reserved.Any(r=>r.Intersects(box)) || Inland(p.X,p.Y)<Max(w,d)*.57f+.48f)return false;
        return !avenues.Any(a=>Geometry2D.GetClosestPointToSegment(p,a.a,a.b).DistanceTo(p)<a.radius*.56f+Min(w,d)*.39f);
    }

    private void Landscape(ShaderMaterial land,ShaderMaterial water)
    {
        const int n=1024;
        byte[] depths=new byte[n*n];
        for(int j=0;j<n;j++)
        for(int i=0;i<n;i++)
            depths[j*n+i]=(byte)Math.Clamp(128+8*Inland((i+.5f)*.25f-128,(j+.5f)*.25f-128),0,255);
        using var bay=Image.CreateFromData(n,n,false,Image.Format.R8,depths);
        water.SetShaderParameter("bay",ImageTexture.CreateFromImage(bay));
        water.SetShaderParameter("regional",true);
        var mask=new byte[MaskSize*MaskSize*2];
        foreach(var (a,b,radius) in avenues)
        {
            int steps=(int)(a.DistanceTo(b)*10)+1;
            for(int i=0;i<=steps;i++)Stamp(mask,a.Lerp(b,(float)i/steps),radius,0);
        }
        using var field=Image.CreateFromData(MaskSize,MaskSize,false,Image.Format.Rg8,mask);
        field.GenerateMipmaps();
        land.SetShaderParameter("paths",ImageTexture.CreateFromImage(field));
        land.SetShaderParameter("path_span",(float)MaskSize/SamplesPerUnit);
        land.SetShaderParameter("regional",true);
        land.SetShaderParameter("region_id",(int)site);
        land.SetShaderParameter("city_tint",Persian?new Vector3(1.52f,1.13f,.88f):Dutch?new Vector3(.78f,1,.95f):Vector3.One);
        mesh.At(Vector3.Zero);
        for(int x=-144;x<144;x++)
        for(int z=-144;z<144;z++)
        {
            float dist=Inland(x,z);
            if(dist< -2)continue;
            if(Abs(dist)<2.1f)
            {
                for(int i=0;i<3;i++)for(int j=0;j<3;j++)
                    mesh.TerrainCell(x+i/3f,z+j/3f,1/3f,RegionalHeight);
            }
            else mesh.TerrainCell(x,z,1,RegionalHeight);
        }
    }

    private void Crossing(float x,float z,float length,float angle)
    {
        mesh.At(new(x,Flat?.8f:1.1f,z),angle);
        Reserve(x,z,angle==0?2:length,angle==0?length:2);
        float Deck(float u)=>1.06f*(1-4*u*u/(length*length));
        for(int i=0;i<18;i++)
        {
            float a=length*(i/18f-.5f), b=a+length/18;
            var l=new Vector3(-.84f,Deck(a),a);
            var r=new Vector3(-.84f,Deck(b),b);
            var w=Vector3.Right*1.68f;
            mesh.Face(l,r,r+w,l+w,Stone,Masonry);
            foreach(int sign in new[]{-1,1})
            {
                Vector3 Edge(float u,float h)=>new(.8f*sign,Deck(u)+h,u);
                mesh.Face(Edge(a,-.35f),Edge(a,.29f),Edge(b,.29f),Edge(b,-.35f),Stone,Masonry);
                mesh.Beam(Edge(a,.31f),Edge(b,.31f),.09f,Dark);
            }
        }
    }

    private void Belfry(float x,float z,float height,bool spire)
    {
        mesh.At(Surface(x,z));
        Reserve(x,z,4,4);
        mesh.Box(0,-.32f,0,2.1f,height,2.1f,new("a75e44"),Plaster);
        foreach(int sign in new[]{-1,1})
        for(int i=0;i<4;i++)mesh.Box(0,1+i*1.32f,sign*1.06f,.25f,.71f,.04f,Dark);
        mesh.Box(0,height-.42f,0,2.47f,.35f,2.47f,Stone,Masonry);
        mesh.Box(0,height-.07f,0,1.93f,1.68f,1.93f,Dark);
        for(int i=-2;i<=2;i++)foreach(int sign in new[]{-1,1})
        {
            mesh.Box(i*.52f,height-.08f,sign*1.04f,.17f,1.74f,.19f,Stone);
            mesh.Box(sign*1.04f,height-.08f,i*.52f,.19f,1.74f,.17f,Stone);
        }
        mesh.Box(0,height+1.52f,0,2.56f,.35f,2.56f,Stone);
        mesh.At(Surface(x,z),PI/4);
        mesh.Ring(new(0,height+1.86f,0),1.72f,.09f,spire?4.1f:2.9f,new("42746e"),4);
        mesh.Beam(new(0,height+4.6f,0),new(0,height+(spire?6.7f:5.6f),0),.076f,Colors.Gold);
    }

    private void Facade(float x,float z,float w,float d,float angle)
    {
        mesh.At(Surface(x,z),angle);
        float h=Dutch?R(2.5f,4.1f):R(2.15f,3.45f);
        Color wall=Dutch?new Color("99563e").Darkened(R(0,.42f)):Tints[random.Next(Tints.Length)];
        if(Dutch && x+z>0 && Sin(x*z)>.62f)wall=new("c39a78");
        mesh.Box(0,-.55f,0,w,h+.55f,d,wall,Dutch?10:Plaster);
        mesh.Box(0,-.27f,0,w+.04f,.57f,d+.05f,Stone,Masonry);
        mesh.Box(0,h-.16f,0,w+.17f,.15f,d+.21f,Dark);
        for(int i=0;i<3;i++)
        {
            mesh.Box(0,h*(i+1)/3-.083f,0,w+.08f,.073f,d+.08f,Stone);
            for(int j=-1;j<=1;j++)
            foreach(int sign in new[]{-1,1})
            {
                float u=w*.298f*j;
                float sill=i*h/3+.18f;
                mesh.Box(u,sill,sign*d/2,w*.17f,h*.19f,.08f,Dark);
                mesh.Box(u,sill-.05f,sign*(d/2+.04f),w*.22f,.068f,.14f,Stone);
                mesh.Box(u,sill+h*.127f,sign*(d/2+.05f),w*.17f,.035f,.06f,Wood);
                if(R()<.47f)mesh.Box(u,i*h/3+.15f,sign*(d/2+.04f),w*.12f,h*.14f,.03f,Wood,Lamp);
            }
            foreach(int side in new[]{-1,1})
            for(int j=-1;j<=1;j++)
                mesh.Box(side*w/2,i*h/3+.19f,j*d*.31f,.04f,h*.18f,.36f,Dark);
        }
        mesh.Box(-w*.29f,-.07f,d/2+.06f,.49f,.94f,.11f,Wood);
        mesh.Box(-w*.29f,.86f,d/2+.08f,.63f,.095f,.21f,Stone);
        if(Cos(x*3+z)>.03f)
        {
            float side=Cos(x)>0?.24f:-.24f;
            mesh.Box(w*side,h,d*.24f,.27f,1.18f,.28f,wall,10);
            mesh.Box(w*side,h+1.16f,d*.24f,.36f,.13f,.35f,Stone);
        }
        if(!Dutch && Sin(x+z)>.08f)
        {
            mesh.Box(0,h/3+.05f,d/2+.21f,w*.84f,.09f,.45f,Stone);
            mesh.Box(0,h/3+.47f,d/2+.41f,w*.84f,.05f,.06f,Dark);
            for(int i=-4;i<=4;i++)mesh.Box(w*i*.1f,h/3+.09f,d/2+.41f,.046f,.39f,.052f,Dark);
        }
        if(Dutch)
        {
            for(int i=0;i<4;i++)
                foreach(int side in new[]{-1,1})
                    mesh.Box(0,h+i*.23f,side*d*.49f,w*(1-i*.24f),.24f,.105f,wall,Plaster);
            foreach(int sign in new[]{-1,1})
            {
                float a=sign*w*.53f;
                mesh.Face(new(a,h,d*.49f),new(a,h,-d*.49f),new(0,h+1,-d*.49f),new(0,h+1,d*.49f),
                    x%4>0 ? new("95604a") : new("5b7384"),Tile);
            }
        }
        else Roof(w+.13f,d+.16f,h);
    }

    private void Mill(float x,float z)
    {
        Reserve(x,z,6,6);
        mesh.At(Surface(x,z),-.24f);
        mesh.Ring(Vector3.Zero,1.73f,1.02f,4.3f,Stone,12,Masonry);
        mesh.Ring(new(0,4.3f,0),1.38f,0,1.18f,Dark,8);
        Vector3 hub=new(0,3.82f,1.62f);
        for(int i=0;i<4;i++)
        {
            var axis=Vector3.Up.Rotated(Vector3.Back,.57f+i*PI/2);
            var across=axis.Cross(Vector3.Back)*.54f;
            var tip=hub+axis*3.67f;
            mesh.Beam(hub,tip,.12f,Wood);
            mesh.Face(hub+axis,tip,tip+across,hub+axis+across,new("ead7ad"));
            for(int j=0;j<6;j++)mesh.Beam(tip-axis*(j*.49f),tip-axis*(j*.49f)+across,.044f,Dark);
        }
    }

    private void Arcade(float x,float z,int count,float yaw,Color wall,bool domes)
    {
        for(int i=0;i<count;i++)
        {
            float u=(i-(count-1)*.5f)*1.65f;
            float a=x+u*Cos(yaw), b=z-u*Sin(yaw);
            mesh.At(Surface(a,b),yaw);
            mesh.Box(0,-.5f,0,1.68f,2.43f,2.1f,wall,Plaster);
            mesh.Box(0,.1f,1.06f,1.12f,1.31f,.06f,Dark);
            mesh.Box(0,1.65f,1.06f,1.66f,.17f,.12f,domes?blueTile:Stone);
            for(int j=0;j<7;j++)
            {
                float t=j*PI/7;
                Vector3 Rim(float alpha)=>new(.57f*Cos(alpha),1.14f+.52f*Sin(alpha),1.11f);
                mesh.Beam(Rim(t),Rim(t+PI/7),.107f,Stone);
            }
            mesh.Box(0,1.92f,0,1.72f,.18f,2.34f,Stone);
            if(domes)Cupola(0,2.08f,0,.71f,sandstone);
            else Roof(1.7f,2.45f,2.13f);
        }
    }

    private void Square()
    {
        Reserve(0,-3,23,39);
        for(int sign=-1;sign<=1;sign+=2)
        {
            Arcade(sign*8,-3,18,-sign*PI/2,sandstone,true);
            Arcade(sign*5.7f,12,4,PI,sandstone,true);
            mesh.At(Surface(sign*9,0));
            mesh.Box(0,-.57f,0,4.7f,4.2f,5,sandstone,Plaster);
            Cupola(0,3.64f,0,2.3f,sign==1?new("bb914c"):blueTile);
            for(int i=-5;i<=5;i++)Tree(sign*5.65f,i*2.1f,R(.64f,.88f));
        }
        mesh.At(Surface(0,-17));
        mesh.Box(0,-1,0,9,4.5f,7,sandstone,Masonry);
        mesh.Ring(new(0,3.5f,0),2.79f,2.79f,1.6f,blueTile,24);
        for(int k=0;k<12;k++)
        {
            float Radius(int j)=>3.15f*Cos((j-3)*PI/18);
            mesh.Ring(new(0,5.1f+.363f*k,0),Radius(k),Radius(k+1),.365f,blueTile.Lightened(.025f*k),32);
        }
        mesh.Box(0,0,3.54f,5.4f,5.7f,.86f,blueTile);
        mesh.Box(0,0,4,3.55f,3.13f,.07f,Dark);
        for(int j=0;j<18;j++)
        {
            float u=j/18f;
            mesh.Box(0,3.1f+u*1.68f,4,3.55f*Sqrt(1-u*u),.103f,.07f,Dark);
            foreach(int sign in new[]{-1,1})
                mesh.Box(sign*2.21f,.16f+j*.29f,4.03f,.83f,.036f,.04f,new("b9a667"));
        }
        foreach(int sign in new[]{-1,1})
        {
            mesh.Ring(new(sign*3.75f,0,3.11f),.56f,.32f,8.5f,blueTile,12);
            for(int i=0;i<7;i++)mesh.Ring(new(sign*3.75f,1+i,3.11f),.56f-i*.03f,.56f-i*.03f,.11f,sandstone,12);
            Cupola(sign*3.75f,8.48f,3.11f,.52f,Colors.Gold);
        }
        for(int j=-4;j<5;j++)
        {
            mesh.At(Surface(0,j*2));
            mesh.Box(0,-.12f,0,2.76f,.33f,2.1f,Stone);
            mesh.Box(0,.2f,0,2.36f,.06f,2.08f,blueTile);
        }
        for(int i=-4;i<=4;i++)
        foreach(int sign in new[]{-1,1})
        {
            if(i==0)continue;
            mesh.At(Surface(sign*4.1f,i*2.28f),sign*PI/2);
            mesh.Box(0,0,0,1.51f,.54f,.81f,Wood);
            foreach(int end in new[]{-1,1})
                mesh.Box(end*.7f,0,0,.06f,1.4f,.06f,Wood);
            mesh.Box(0,1.38f,0,1.68f,.085f,1.37f,i%3==0?new("99432d"):new("e9c794"));
            for(int k=-2;k<=2;k++)
                mesh.Ring(new(k*.26f,.54f,0),.113f,.14f,.21f,new("cc8f41"),7);
        }
        Avenue(4,new(-3.8f,-12),new(-3.8f,13));
        Avenue(4,new(3.8f,-12),new(3.8f,13));
    }

    private void RiverFort()
    {
        Reserve(12,-3,15,14);
        for(int i=0;i<4;i++)
        {
            float a=i*PI/2;
            float x=12+5*Sin(a),z=-3+5*Cos(a);
            mesh.At(Surface(x,z),a);
            mesh.Box(0,-1,0,10,4.6f,1.35f,new("be8860"),Masonry);
            for(int j=-7;j<=7;j++)mesh.Box(j*.68f,3.6f,0,.4f,.45f,1.2f,sandstone);
            mesh.Ring(new(5,-1,0),1.95f,1.62f,5.54f,new("b17f5a"),16,Masonry);
            mesh.Ring(new(5,4.52f,0),1.77f,1.77f,.36f,Stone,16);
            Cupola(5,4.88f,0,1.44f,sandstone);
        }
        mesh.At(Surface(12,2));
        mesh.Box(0,0,.69f,2.1f,2.84f,.14f,Dark);
        mesh.Box(0,2.83f,.72f,3,.25f,.83f,Stone);
        for(int i=-4;i<=4;i++)
        {
            float x=i*5.35f-5;
            float z=River(x)-9.05f;
            Wharf(x,R(4.3f,7.8f),z);
            Reserve(x,z-1.42f,4.85f,3.9f);
            if(x<5)House(x,z-1.85f,-.14f,4.12f,2.75f,false,true);
        }
        Mosque(-15,-12);
        Reserve(-15,-12,8,9);
    }

    private void Landmarks()
    {
        if(Lagoon)
        {
            Reserve(5,-10,21,13);
            Avenue(7,new(-3,-7),new(13,-7));
            Arcade(4,-13,10,0,Stone,false);
            Arcade(13,-9,5,-PI/2,Stone,false);
            Belfry(9,-4.6f,9,false);
            mesh.At(Surface(0,-9));
            mesh.Box(0,-.6f,0,7.5f,4.15f,4.6f,Stone,Masonry);
            Cupola(0,3.6f,0,2.13f,new("659087"));
            foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})
                Cupola(2.77f*a,3.61f,1.46f*b,1.04f,new("829790"));
            Arcade(0,-6.6f,5,0,White,false);
            foreach(float x in new[]{-29f,-5f,13f,32f})Crossing(x,Grand(x),10.4f,0);
            foreach(float z in new[]{-20f,12f})
            {
                Crossing(-17-.26f*z,z,5.43f,PI/2);
                Crossing(21+.19f*z,z,5.37f,PI/2);
            }
            foreach(float x in new[]{-36,-29,-17,-9,1,10,18,31})Wharf(x,4.3f,19.54f+1.9f*Sin(.19f*x));
        }
        else if(Dutch)
        {
            foreach(float x in new[]{-17f,-2f,15f})foreach(float z in new[]{-20f,0f,10f})Crossing(x,z,6.6f,PI/2);
            foreach(float x in new[]{-24f,-9f,8f,26f})Crossing(x,-10,6,0);
            Belfry(5,-5,7,true);
            Reserve(8,-5,8,5);
            House(9,-5,0,5.8f,3.72f,true,true);
            Mill(-29,-17); Mill(-39,-9); Mill(27,-21);
            foreach(float x in new[]{-34,-24,-11,4,11,21,31})Wharf(x,6.8f,14+.06f*x);
        }
        else if(Persian)Square();
        else RiverFort();
    }

    private void Neighbourhoods()
    {
        float width=Flat?2.49f:3.1f, depth=Flat?3.55f:3.89f;
        for(int row=-9;row<=6;row++)
        for(int col=-17;col<=17;col++)
        {
            float x=col*width+R(-.12f,.12f),z=row*depth+R(-.24f,.24f);
            if(Lagoon)z+=.68f*Sin(x*.2f);
            if(!Flat){x+=.6f*Sin(row*.76f);z+=.67f*Cos(col*.68f);}
            if(Abs(x)>43 || z>20 || (site==CitySite.Surat && z>River(x)-10))continue;
            var p=new Vector2(x,z);
            float radius=new Vector2(x/43,(z+5)/33).Length();
            if(radius>1.14f || !Available(p,width-.24f,depth-.68f))continue;
            if(R()<.06f+Max(0,radius-.67f)*(Flat?.83f:1.58f))
            {
                if(!Lagoon || R()<.35f)Tree(x,z,R(.72f,1.31f));
                continue;
            }
            float yaw=Flat?R(-.065f,.065f):R(-.18f,.18f);
            if(Flat)Facade(x,z,width-R(.21f,.43f),depth-R(.79f,1.15f),yaw);
            else if(Persian)
            {
                mesh.At(Surface(x,z),yaw);
                float h=R(1.15f,2.85f);
                Color clay=sandstone.Darkened(R(0,.33f));
                mesh.Box(0,-.51f,0,2.64f,h+.51f,2.69f,clay,Plaster);
                mesh.Box(0,h,0,2.72f,.14f,2.78f,clay);
                for(int j=-1;j<=1;j+=2)
                {
                    mesh.Box(0,h+.11f,j*1.31f,2.71f,.21f,.12f,clay);
                    mesh.Box(j*1.3f,h+.11f,0,.12f,.21f,2.57f,clay);
                }
                mesh.Box(0,0,1.36f,.62f,1.12f,.05f,Dark);
                mesh.Box(0,1.15f,1.45f,.98f,.083f,.46f,Wood);
                if(h>1.92f)foreach(int side in new[]{-1,1})
                    mesh.Box(side*1.33f,1.04f,0,.045f,.52f,.37f,Dark);
                if(Sin(x+z)>.37f)mesh.Box(.78f,h+.08f,-.79f,.69f,.71f,.73f,clay,Plaster);
                for(int i=-1;i<=1;i+=2)mesh.Box(i*.86f,.62f,1.36f,.36f,.51f,.06f,Wood,Lamp);
                if(R()<.34f)Cupola(0,h+.11f,0,.87f,clay);
            }
            else House(x,z,yaw,2.45f,2.72f,R()<.62f);
            Reserve(x,z,width-.3f,depth-.8f);
        }
        if(Lagoon)return;
        for(int i=0;i<640;i++)
        {
            float x=R(-68,68),z=R(-56,37);
            if(z< -34 && (x< -20 || x>14) || z>26 && !Flat)continue;
            if(Available(new(x,z),1.45f,1.45f) && (!Persian || R()<.51f))Tree(x,z,R(.52f,1.41f));
        }
        for(int i=0;i<28;i++)
        {
            float x=R(-63,63),z=R(-55,-14);
            if(Abs(x)<36 && z> -31)continue;
            for(int j=0;j<22;j++)
            {
                var p=new Vector2(x+R(-5,5),z+R(-3,3));
                if(Available(p,1,1) && !(p.Y< -34 && p.X is >-37 and <34))
                    Tree(p.X,p.Y,R(.47f,1.25f));
            }
        }
    }

    public void BuildRegion(CitySite id,Node parent,ShaderMaterial land,ShaderMaterial water,Material leaf,
        List<MeshInstance3D> visitingBoats)
    {
        site=id;
        Landmarks();
        if(!Lagoon)
        {
            foreach(float x in new[]{-24f,-10f,10f,24f})
                Avenue(1.48f,new(x-6,-90),new(x,-26),new(x,11),new(x+7,75));
            foreach(float z in new[]{-25f,-10f,1f,14f})
                Avenue(1.6f,new(-85,z-5),new(-28,z),new(29,z),new(89,z+6));
        }
        Landscape(land,water);
        Neighbourhoods();
        if(!Flat)
        {
            Cropland(-36,-22,-41,-35,1);
            Cropland(16,34,-44,-36,3);
            Cropland(-42,-31,28,38,2);
            Cropland(-28,-12,28,38,4);
            Cropland(6,22,29,38,0);
        }
        if(!Persian)
        {
            var contacts=new Vector4[12];
            int count=0;
            void Moor(BoatKind kind,float x,float z,float angle,float size)
            {
                var boat=MakeBoat(parent,land,kind);
                visitingBoats.Add(boat);
                boat.Position=new(x,0,z);
                boat.Scale=Vector3.One*size;
                boat.Rotation=new(0,angle,0);
                contacts[count++]=WaterContact(boat,kind);
            }
            if(Lagoon)
            {
                Moor(BoatKind.Fluyt,17,29,.79f,.84f);
                Moor(BoatKind.Lateen,-9,28,1.8f,1);
                Moor(BoatKind.Lighter,1,26,1.18f,.92f);
                Moor(BoatKind.Gondola,-12,Grand(-12),1.42f,.87f);
                Moor(BoatKind.Gondola,4,Grand(4),1.03f,1);
                Moor(BoatKind.Gondola,25,Grand(25),2.05f,.78f);
                Moor(BoatKind.Gondola,19.1f,-10,.17f,.8f);
            }
            else if(Dutch)
            {
                Moor(BoatKind.Fluyt,-14,23,1.03f,.95f);
                Moor(BoatKind.Fluyt,9,27,.36f,.74f);
                Moor(BoatKind.Lateen,-31,22,1.71f,.98f);
                Moor(BoatKind.Lighter,-2,4,.04f,.85f);
                Moor(BoatKind.Lighter,15,-5,.01f,.92f);
                Moor(BoatKind.Lighter,-16,-14,0,.74f);
            }
            else
            {
                Moor(BoatKind.Dhow,-26,River(-26)+2.5f,1.49f,.77f);
                Moor(BoatKind.Lighter,-17,River(-17)-1,1.65f,.84f);
                Moor(BoatKind.Dhow,-4,River(-4)+2,1.14f,1.03f);
                Moor(BoatKind.Lateen,9,River(9)+3,1.23f,.74f);
                Moor(BoatKind.Lighter,19,River(19),.41f,.82f);
                Moor(BoatKind.Dhow,32,River(32),1.93f,.85f);
            }
            water.SetShaderParameter("moorings",contacts);
            water.SetShaderParameter("boat_count",count);
            water.SetShaderParameter("canals",Flat);
        }
        mesh.Finish(parent,land,id.ToString());
        leaves.Finish(parent,leaf,"Trees");
    }
}
