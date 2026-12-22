using Godot;
using static System.MathF;
using static Victoria.CityMesh;

namespace Victoria;

internal enum CitySite { Izmir, Venice, Amsterdam, Isfahan, Surat }

// Shared ground, water and quays of the four foreign cities. Their plans are in Port.Cities.cs.
internal sealed partial class Port
{
    private CitySite site=CitySite.Izmir;
    private readonly Color blueTile = new("2b7f92"), sandstone = new("cdb48a");
    private const int ShoreSize=1024;
    private const float ShoreCell=.25f;
    private float[]? shore;
    private Vector2[] channel=[];

    private static float Distance(Vector2 p,Vector2[] line)
    {
        float best=1e9f;
        for(int i=1;i<line.Length;i++)
        {
            Vector2 a=line[i-1],d=line[i]-a,q=p-a;
            float t=Mathf.Clamp(q.Dot(d)/Max(1e-6f,d.LengthSquared()),0,1);
            best=Min(best,(q-d*t).LengthSquared());
        }
        return Sqrt(best);
    }
    private static float Tapti(float x)=>14+.10f*x+2.4f*Sin(x*.11f);
    private static float Zayandeh(float x)=>31+1.7f*Sin(x*.12f)-.03f*x;
    private static float Harbour(float x)=>15+.04f*x+.9f*Sin(x*.07f);

    // Signed distance to the nearest bank, positive on land.
    private float Bank(float x,float z)
    {
        var p=new Vector2(x,z);
        switch(site)
        {
            case CitySite.Venice:
            {
                float wobble=.7f*Sin(.37f*x)+.5f*Cos(.53f*z)+.3f*Sin(.9f*x+z);
                bool town=Abs(x)<62&&z>-46&&z<48;
                float body=town?(1-new Vector2(x/48,(z+6)/27).Length())*25+wobble:-12;
                float ring=1e9f;
                float[] rii=[Abs(x+33-.22f*z)-.72f,Abs(x+21+.16f*z+1.2f*Sin(z*.17f))-.72f,Abs(x+6.5f-.1f*z-1.4f*Sin(z*.14f))-.66f,
                    Abs(x-11+.12f*z)+(z>1?30:0)-.66f,Abs(x-24-.15f*z-1.1f*Sin(z*.2f))-.72f,Abs(x-35+.1f*z)-.7f,
                    Abs(z+22-.08f*x-1.2f*Sin(x*.13f))-.66f,Abs(z+4-.10f*x-Sin(x*.16f))+(x is >-14 and <21?30:0)-.66f,Abs(z-12-.9f*Sin(x*.15f))+(x is >-13 and <21.6f?30:0)-.66f];
                foreach(float r in rii)ring=Min(ring,r);
                if(town)body=Min(body,Min(ring,Distance(p,channel)-2.7f));
                float giudecca=(1-new Vector2((x+12)/27,(z-37)/4.4f).Length())*4.4f+.4f*wobble;
                float giorgio=(1-new Vector2((x-27)/6.2f,(z-33)/4.6f).Length())*4.6f;
                float lido=(1-new Vector2((x-86)/20,(z+44)/9).Length())*8+wobble,north=(1-new Vector2((x+18)/12,(z+52)/5).Length())*5+wobble;
                // Salt marsh in the northern lagoon and the mainland under the Alps.
                float mainland=-z-178+9*Sin(x*.031f+1)+4*Sin(x*.083f)+1.5f*Sin(x*.21f);
                return Max(Max(body,Marsh(x,z)),Max(Max(Max(giudecca,giorgio),Max(lido,north)),mainland));
            }
            case CitySite.Amsterdam:
            {
                float r=p.DistanceTo(new(0,15));
                float water=Harbour(x)-z;
                foreach(float ring in new[]{9f,18f,27f})water=Min(water,Abs(r-ring)-1.05f);
                water=Min(water,Abs(r-36.5f-1.3f*Max(0,Cos(Atan2(x,15-z)*11)))-1.55f);
                if(z>4)water=Min(water,Abs(x-.4f)-.95f);
                float a=Atan2(x,15-z);
                foreach(float spoke in new[]{-1.02f,-.30f,.42f,1.08f})
                    if(r is >9 and <37)water=Min(water,r*Abs(a-spoke)-.85f);
                return water;
            }
            case CitySite.Isfahan:
                return Abs(z-Zayandeh(x))-3.9f+.5f*Sin(.7f*x)+.25f*Sin(1.9f*x);
            default:
                return Abs(z-Tapti(x))-7.4f+.43f*Sin(.68f*x)+.19f*Sin(1.48f*x);
        }
    }
    // Low islands cut by winding creeks.
    private static float Marsh(float x,float z)
    {
        float best=-20;
        foreach(var (cx,cz,rx,rz) in new[]{(-74f,-52f,22f,9f),(-52f,-84f,26f,10f),(18f,-78f,24f,8f),(56f,-96f,28f,10f),(-104f,-104f,24f,12f),(4f,-122f,30f,9f),(106f,-74f,15f,8f),(-88f,8f,13f,15f),(92f,14f,13f,17f)})
            best=Max(best,(1-new Vector2((x-cx)/rx,(z-cz)/rz).Length())*Min(rx,rz));
        if(best<-6)return best;
        float edge=1.9f*Sin(.31f*x+1.7f*Sin(.23f*z))+1.3f*Cos(.47f*z-.19f*x)+.5f*Sin(1.1f*x+.7f*z);
        float creek=Abs(Sin(.16f*x+1.4f*Sin(.13f*z+.09f*x))*3.4f+1.1f*Sin(.37f*z))-.42f;
        return Min(best+edge,creek*1.6f);
    }
    private Country Terrain=>Country.Of(site);
    private void Survey()
    {
        var map=new float[ShoreSize*ShoreSize];
        System.Threading.Tasks.Parallel.For(0,ShoreSize,j=>
        {
            for(int i=0;i<ShoreSize;i++)map[j*ShoreSize+i]=Bank((i+.5f)*ShoreCell-128,(j+.5f)*ShoreCell-128);
        });
        Sweep(map);
        shore=map;
    }
    // Slivers of land between two canals would read as rubble, so they are dredged away.
    private static void Sweep(float[] map)
    {
        var seen=new bool[map.Length];var stack=new Stack<int>();var patch=new List<int>();
        for(int start=0;start<map.Length;start++)
        {
            if(seen[start]||map[start]<=0)continue;
            patch.Clear();stack.Push(start);seen[start]=true;
            while(stack.TryPop(out int at))
            {
                patch.Add(at);
                int i=at%ShoreSize,j=at/ShoreSize;
                void Visit(int u,int v){if((uint)u<ShoreSize&&(uint)v<ShoreSize&&!seen[v*ShoreSize+u]&&map[v*ShoreSize+u]>0){seen[v*ShoreSize+u]=true;stack.Push(v*ShoreSize+u);}}
                Visit(i-1,j);Visit(i+1,j);Visit(i,j-1);Visit(i,j+1);
            }
            if(patch.Count*ShoreCell*ShoreCell<26)foreach(int at in patch)map[at]=-.6f-map[at];
        }
    }
    private float Inland(float x,float z)
    {
        if(shore is null)return Bank(x,z);
        if(Max(Abs(x),Abs(z))>127)return Bank(x,z);
        float u=Mathf.Clamp((x+128)/ShoreCell-.5f,0,ShoreSize-1.001f),v=Mathf.Clamp((z+128)/ShoreCell-.5f,0,ShoreSize-1.001f);
        int i=(int)u,j=(int)v;u-=i;v-=j;
        float Q(int a,int b)=>shore[(j+b)*ShoreSize+i+a];
        return (Q(0,0)*(1-u)+Q(1,0)*u)*(1-v)+(Q(0,1)*(1-u)+Q(1,1)*u)*v;
    }

    private bool Walled=>site is CitySite.Venice or CitySite.Amsterdam;
    private float QuayTop=>site==CitySite.Venice?.42f:.52f;
    private float RegionalHeight(float x,float z)
    {
        float inland=Inland(x,z);
        if(site==CitySite.Venice)
        {
            if(z<-150)return inland<0?Max(-1.2f,inland*.4f):Min(.1f+inland*.3f,.5f+Terrain.Height(x,z));
            bool open=Abs(x)>50||z<-45;
            if(!open)return inland<.12f?-1.2f:Min(QuayTop+.10f*Mathf.SmoothStep(1,4,inland),z>30&&x<20?.12f+inland*.5f:9);
            // Marsh stays a hand above the tide, the wooded islands rise in low mounds.
            float mound=x>62&&z<-32&&z>-56||Abs(x+18)<14&&Abs(z+52)<7?2.3f:.34f;
            return inland<-.3f?-1.2f:Min(-.12f+.42f*(inland+.3f),mound*Mathf.SmoothStep(-1,7,inland)*(.75f+.3f*Sin(.4f*x)*Cos(.33f*z)));
        }
        if(site==CitySite.Amsterdam)
        {
            float far=new Vector2(x,z-15).Length();
            float open=Terrain.Height(x,z)*Mathf.SmoothStep(44,74,far);
            return far>40&&inland>-.3f?Min(open,Max(0,inland*.35f))+Mathf.Lerp(-.25f,.34f,Mathf.SmoothStep(-.2f,.5f,inland))+.05f*Sin(x*.3f)*Cos(z*.21f):inland<.12f?-1.2f:QuayTop;
        }
        float edge=new Vector2(x*.92f,z+4).Length();
        float folds=Sin(x*.31f+z*.19f)+.57f*Cos(z*.39f-x*.11f)+.19f*Sin(x*1.14f+.31f*z);
        // Knolls begin among the outer fields and grow into the eroded country.
        float wild=Mathf.SmoothStep(site==CitySite.Isfahan?44:34,site==CitySite.Isfahan?82:72,edge);
        float y=1.05f+.10f*folds*Mathf.SmoothStep(14,35,edge)+.12f*Sin(.13f*x)*Cos(.16f*z)+wild*Terrain.Height(x,z);
        return Max(-3,Min(y,inland*.55f));
    }
    public float GroundAt(float x,float z)=>Surface(x,z).Y;
    private Vector3 Surface(float x,float z)=>site==CitySite.Izmir?Ground(x,z):new(x,RegionalHeight(x,z),z);

    private void Landscape(ShaderMaterial water)
    {
        var depths=new byte[ShoreSize*ShoreSize];
        for(int i=0;i<depths.Length;i++)depths[i]=(byte)Math.Clamp(128+8*shore![i],0,255);
        using var bay=Image.CreateFromData(ShoreSize,ShoreSize,false,Image.Format.R8,depths);
        water.SetShaderParameter("bay",ImageTexture.CreateFromImage(bay));
        water.SetShaderParameter("regional",true);
        water.SetShaderParameter("canals",Walled);
        mesh.At(Vector3.Zero);
        for(int x=-140;x<140;x++)
        for(int z=-140;z<80;z++)
        {
            float dist=Inland(x+.5f,z+.5f);
            if(dist<-2.2f)continue;
            if(Abs(dist)<1.5f&&Abs(x)<64&&Abs(z)<52)
            {
                for(int i=0;i<4;i++)for(int j=0;j<4;j++)
                {
                    float u=x+i*.25f,v=z+j*.25f;
                    if(!Walled||Inland(u+.125f,v+.125f)>-.1f)mesh.TerrainCell(u,v,.25f,RegionalHeight);
                }
            }
            else mesh.TerrainCell(x,z,1,RegionalHeight);
        }
        // Coarse country beyond the detailed ground, so that no view meets the edge of the map.
        Horizon(-140,140,-140,80,RegionalHeight,(x,z)=>Bank(x,z)>-9);
        if(Walled)Embankment(new(site==CitySite.Venice?"b5ac9b":"9c8f7d"),site==CitySite.Venice?Masonry:Brick);
    }

    // Upright quay walls with a stone coping, traced along the waterline.
    private void Embankment(Color stone,int layer)
    {
        const float s=.5f;
        float y=QuayTop+.03f;
        for(float z=-46;z<44;z+=s)
        for(float x=-60;x<60;x+=s)
        {
            if(site==CitySite.Amsterdam&&new Vector2(x,z-15).Length()>39.6f&&Harbour(x)-z>1.2f)continue;
            float a=Inland(x,z),b=Inland(x+s,z),c=Inland(x+s,z+s),d=Inland(x,z+s);
            int code=(a>0?1:0)|(b>0?2:0)|(c>0?4:0)|(d>0?8:0);
            if(code is 0 or 15)continue;
            var cuts=new List<Vector2>();
            void Edge(float p,float q,Vector2 from,Vector2 to){if(p>0!=q>0)cuts.Add(from.Lerp(to,p/(p-q)));}
            Edge(a,b,new(x,z),new(x+s,z));Edge(b,c,new(x+s,z),new(x+s,z+s));Edge(c,d,new(x+s,z+s),new(x,z+s));Edge(d,a,new(x,z+s),new(x,z));
            for(int k=0;k+1<cuts.Count;k+=2)
            {
                Vector2 p=cuts[k],q=cuts[k+1],m=(p+q)/2;
                var inward=new Vector2(Inland(m.X+.2f,m.Y)-Inland(m.X-.2f,m.Y),Inland(m.X,m.Y+.2f)-Inland(m.X,m.Y-.2f)).Normalized();
                // Keep the land on the left so that the wall faces the water.
                if((q-p).Orthogonal().Dot(inward)<0)(p,q)=(q,p);
                Vector2 ip=p+inward*.42f,iq=q+inward*.42f;
                Vector3 V(Vector2 v,float h)=>new(v.X,h,v.Y);
                mesh.Face(V(p,-.5f),V(q,-.5f),V(q,y),V(p,y),stone.Darkened(.12f),layer);
                mesh.Face(V(p,y),V(q,y),V(iq,y),V(ip,y),stone.Lightened(.05f),Masonry);
            }
        }
    }

    // Hump-backed bridge between two points on opposite quays.
    private void Span(Vector2 from,Vector2 to,float width,float rise,Color stone,int layer=Masonry)
    {
        var mid=(from+to)/2;float length=from.DistanceTo(to);var dir=(to-from)/length;
        float yaw=Atan2(-dir.Y,dir.X),y0=Max(Surface(from.X,from.Y).Y,Surface(to.X,to.Y).Y)+.02f;
        mesh.At(new(mid.X,y0,mid.Y),yaw);
        const int n=14;
        float Deck(float u)=>rise*(1-4*u*u/(length*length));
        float opening=length*.36f;
        for(int i=0;i<n;i++)
        {
            float a=length*(i/(float)n-.5f),b=a+length/n;
            float da=Deck(a),db=Deck(b);
            mesh.Face(new(a,da,width/2),new(b,db,width/2),new(b,db,-width/2),new(a,da,-width/2),stone.Lightened(.03f),Paving);
            float Under(float u)=>Abs(u)<opening?-y0-.1f+(y0+rise-.02f)*Sqrt(Max(0,1-u*u/(opening*opening))):-y0-.5f;
            foreach(int q in new[]{-1,1})
            {
                float w=q*width/2;
                Vector3 p0=new(a,Min(Under(a),da-.10f),w),p1=new(b,Min(Under(b),db-.10f),w),p2=new(b,db+.17f,w),p3=new(a,da+.17f,w);
                if(q>0)mesh.Face(p0,p1,p2,p3,stone,layer);else mesh.Face(p1,p0,p3,p2,stone,layer);
                mesh.Beam(p3,p2,.07f,stone.Lightened(.08f));
            }
        }
        for(float t=-length/2;t<=length/2;t+=.3f)Claim(mid.X+dir.X*t,mid.Y+dir.Y*t,yaw,.5f,width+.3f,Way);
    }

    // Bridges wherever a street polyline meets a narrow channel.
    private void BridgeAlong(Vector2[] line,float width,Color stone,float rise,int layer=Masonry)
    {
        bool wet=false;Vector2 start=default;
        for(int i=0;i<line.Length;i++)
        {
            bool now=Inland(line[i].X,line[i].Y)<.25f;
            if(now&&!wet)start=line[Math.Max(0,i-1)];
            if(!now&&wet&&start.DistanceTo(line[i])<9)Span(start,line[i],width,rise,stone,layer);
            wet=now;
        }
    }

    public void BuildRegion(CitySite id,Node parent,ShaderMaterial land,ShaderMaterial water,ShaderMaterial leaf,List<Node3D> visitingBoats)
    {
        site=id;
        channel=Curve([new(-52,-13),new(-36,-15),new(-21,-19),new(-7,-17),new(2.5f,-9.5f),new(-1,-.5f),new(-12.5f,4.5f),new(-15,12),new(-5,17.5f),new(6,20.5f),new(20,26)]);
        Survey();
        void Tone(string name,string hex)=>land.SetShaderParameter(name,new Color(hex));
        void Water(string deep,string shelf,string bed,float clarity,float swell)
        {
            water.SetShaderParameter("deep",new Color(deep));water.SetShaderParameter("shelf",new Color(shelf));
            water.SetShaderParameter("bed",new Color(bed));water.SetShaderParameter("clarity",clarity);water.SetShaderParameter("swell",swell);
        }
        switch(id)
        {
            case CitySite.Venice:
                Tone("street","9d9384");Tone("meadow","5f6a42");Tone("straw","8d8a62");Tone("soil","8b7d68");
                land.SetShaderParameter("paved",1.2f);land.SetShaderParameter("dryness",.3f);
                Water("24474a","3e6e68","6d745c",.8f,.55f);
                land.SetShaderParameter("snow_line",42f);land.SetShaderParameter("shore_rise",.22f);land.SetShaderParameter("cliff",new Color("8d8a86"));Venice();break;
            case CitySite.Amsterdam:
                Tone("street","8f8374");Tone("meadow","5a6b41");Tone("straw","77874c");Tone("soil","74664f");
                land.SetShaderParameter("paved",.95f);land.SetShaderParameter("dryness",.10f);land.SetShaderParameter("shore_rise",.3f);Tone("cliff","bfa980");
                Water("2a3a3b","465750","5d5a48",.6f,.7f);
                Amsterdam();break;
            case CitySite.Isfahan:
                Tone("street","b59f7d");Tone("meadow","8a8756");Tone("straw","b7a077");Tone("soil","b49874");Tone("cliff","a48c72");
                land.SetShaderParameter("paved",0f);land.SetShaderParameter("dryness",.86f);land.SetShaderParameter("strata",1f);
                Water("4a6a62","76897a","a89a78",.7f,.5f);
                Isfahan();break;
            default:
                Tone("street","a18b6d");Tone("meadow","64763c");Tone("straw","a39a63");Tone("soil","94785a");
                land.SetShaderParameter("paved",0f);land.SetShaderParameter("dryness",.30f);land.SetShaderParameter("strata",.35f);
                Water("5b5f4c","7f7a60","93835f",.5f,.6f);
                Surat();break;
        }
        Wilderness();
        Landscape(water);
        var contacts=new Vector4[16];
        int count=0;
        foreach(var (kind,x,z,angle,size) in Moorings())
        {
            var boat=MakeBoat(parent,land,kind);
            visitingBoats.Add(boat);
            boat.Position=new(x,0,z);
            boat.Scale=Vector3.One*size;
            boat.Rotation=new(0,angle,0);
            if(count<16)contacts[count++]=WaterContact(boat,kind);
        }
        water.SetShaderParameter("moorings",contacts);
        water.SetShaderParameter("boat_count",count);
        FinishGround(land,water,leaf);
        FinishNature(parent,leaf,land);
        mesh.Finish(parent,land,id.ToString());
    }
}
