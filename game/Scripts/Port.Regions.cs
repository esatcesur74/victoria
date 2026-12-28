using Godot;
using static System.MathF;
using static Victoria.CityMesh;

namespace Victoria;

internal enum CitySite { Izmir, Venice, Amsterdam, Isfahan, Surat, Istanbul, Bursa, Salonica, Cairo, London, Lisbon, Seville, Paris, Agra, Beijing, Osaka, Malacca, Manila, Timbuktu, Mexico }

// Shared ground, water and quays of every city but Izmir. Recipe.cs says what sets them apart, each plan has a file of its own.
internal sealed partial class Port
{
    private CitySite site=CitySite.Izmir;
    private Recipe Here=>Recipe.Of(site);
    private Culture Ways=>Here.Culture;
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
        if(Here.Surveyed)return Terrain.Bank(x,z)+.22f*Sin(.83f*x+.4f*z)+.16f*Sin(1.31f*z-.7f*x);
        var p=new Vector2(x,z);
        switch(site)
        {
            case CitySite.Venice:
            {
                float wobble=.7f*Sin(.37f*x)+.5f*Cos(.53f*z)+.3f*Sin(.9f*x+z);
                float body=(1-new Vector2(x/48,(z+6)/27).Length())*25+wobble;
                float giudecca=(1-new Vector2((x+12)/27,(z-37)/4.4f).Length())*4.4f+.4f*wobble;
                float giorgio=(1-new Vector2((x-27)/6.2f,(z-33)/4.6f).Length())*4.6f;
                float lido=(1-new Vector2((x-86)/20,(z+44)/9).Length())*8+wobble,north=(1-new Vector2((x+18)/12,(z+52)/5).Length())*5+wobble;
                // Salt marsh wanders through the open lagoon, and the mainland closes it to the north.
                float away=new Vector2(x/62,(z+4)/40).Length()-1;
                float marsh=away<=0||z>26?-6:Min((Folds(x,z,17,3)-.575f)*30,away*30-6);
                float mainland=-z-86+22*(Folds(x,z,30,3)-.5f);
                float rest=Max(Max(marsh,mainland),Max(Max(giudecca,giorgio),Max(lido,north)));
                // Canals only cut into the city, so the open lagoon need not measure them.
                if(body<=rest)return rest;
                float ring=1e9f;
                float[] rii=[Abs(x+33-.22f*z)-.72f,Abs(x+21+.16f*z+1.2f*Sin(z*.17f))-.72f,Abs(x+6.5f-.1f*z-1.4f*Sin(z*.14f))-.66f,
                    Abs(x-11+.12f*z)+(z>1?30:0)-.66f,Abs(x-24-.15f*z-1.1f*Sin(z*.2f))-.72f,Abs(x-35+.1f*z)-.7f,
                    Abs(z+22-.08f*x-1.2f*Sin(x*.13f))-.66f,Abs(z+4-.10f*x-Sin(x*.16f))+(x is >-14 and <21?30:0)-.66f,Abs(z-12-.9f*Sin(x*.15f))+(x is >-13 and <21.6f?30:0)-.66f];
                foreach(float r in rii)ring=Min(ring,r);
                body=Min(body,Min(ring,Distance(p,channel)-2.7f));
                return Max(body,rest);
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
                return Max(Tapti(x)-7.4f-z,z-FarBank(x))+.43f*Sin(.68f*x)+.19f*Sin(1.48f*x);
        }
    }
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
        var dredged=new List<int>();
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
            if(patch.Count*ShoreCell*ShoreCell<26){foreach(int at in patch)map[at]=-1;dredged.AddRange(patch);}
        }
        // The old banks must go too, or foam would trace islands that are no longer there: measure again from the shore that is left.
        const int reach=14;
        var again=new HashSet<int>();
        foreach(int at in dredged)
        for(int v=-reach;v<=reach;v+=2)for(int u=-reach;u<=reach;u+=2)
        {
            int i=at%ShoreSize+u,j=at/ShoreSize+v;
            if((uint)i<ShoreSize&&(uint)j<ShoreSize)for(int k=0;k<4;k++){int q=Math.Min(j+k/2,ShoreSize-1)*ShoreSize+Math.Min(i+k%2,ShoreSize-1);if(map[q]<=0)again.Add(q);}
        }
        if(again.Count==0)return;
        var away=new float[map.Length];
        for(int i=0;i<map.Length;i++)away[i]=map[i]>0?0:1e6f;
        void Near(int i,int j,int di,int dj)
        {
            if((uint)(i+di)<ShoreSize&&(uint)(j+dj)<ShoreSize)away[j*ShoreSize+i]=Min(away[j*ShoreSize+i],away[(j+dj)*ShoreSize+i+di]+(di!=0&&dj!=0?1.4142f:1)*ShoreCell);
        }
        for(int j=0;j<ShoreSize;j++)for(int i=0;i<ShoreSize;i++){Near(i,j,-1,0);Near(i,j,-1,-1);Near(i,j,0,-1);Near(i,j,1,-1);}
        for(int j=ShoreSize-1;j>=0;j--)for(int i=ShoreSize-1;i>=0;i--){Near(i,j,1,0);Near(i,j,1,1);Near(i,j,0,1);Near(i,j,-1,1);}
        foreach(int at in again)map[at]=Min(map[at],.12f-away[at]);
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

    // Where the flood never reaches: a coarse map of bare desert, the shader breaks up its edge.
    private bool Rainless=>site is CitySite.Cairo or CitySite.Timbuktu;
    private float Bare(float x,float z)=>site switch{CitySite.Cairo=>Arid(x,z),CitySite.Timbuktu=>Sahara(x,z),_=>0};
    private ImageTexture Barrens()
    {
        const int n=256;var share=new byte[n*n];
        for(int j=0;j<n;j++)for(int i=0;i<n;i++)share[j*n+i]=(byte)(255*Bare(((i+.5f)/n-.5f)*Country.Span,((j+.5f)/n-.5f)*Country.Span));
        using var image=Image.CreateFromData(n,n,false,Image.Format.R8,share);
        return ImageTexture.CreateFromImage(image);
    }

    private void Fathom(ShaderMaterial water)
    {
        var depths=new byte[ShoreSize*ShoreSize];
        for(int i=0;i<depths.Length;i++)depths[i]=(byte)Math.Clamp(128+8*shore![i],0,255);
        using var bay=Image.CreateFromData(ShoreSize,ShoreSize,false,Image.Format.R8,depths);
        water.SetShaderParameter("bay",ImageTexture.CreateFromImage(bay));
        water.SetShaderParameter("regional",true);
        water.SetShaderParameter("canals",Walled);
    }

    private void Landscape()
    {
        mesh.At(Vector3.Zero);
        var cells=new List<(float X,float Z,float Step)>();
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
                    if(!Walled||Inland(u+.125f,v+.125f)>-.1f)cells.Add((u,v,.25f));
                }
            }
            else cells.Add((x,z,1));
        }
        mesh.Ground(cells,RegionalHeight);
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
        // Both ends must rest on a bank; a street may start in the water or on a shoal that was dredged away.
        bool Rest(ref Vector2 foot,Vector2 outward)
        {
            for(int i=0;i<9;i++,foot+=outward*.15f)if(Inland(foot.X,foot.Y)>.22f)return true;
            return false;
        }
        var way=(to-from).Normalized();
        if(!Rest(ref from,-way)||!Rest(ref to,way))return;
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

    // Laying out a city takes seconds, so the geometry and the light maps are made away from the main thread.
    public async Task BuildRegion(CitySite id,Node parent,ShaderMaterial land,ShaderMaterial water,ShaderMaterial leaf,List<Node3D> visitingBoats)
    {
        site=id;
        channel=Curve([new(-52,-13),new(-36,-15),new(-21,-19),new(-7,-17),new(2.5f,-9.5f),new(-1,-.5f),new(-12.5f,4.5f),new(-15,12),new(-5,17.5f),new(6,20.5f),new(20,26)]);
        var (soils,tint)=(Here.Soils,Here.Waters);
        foreach(var (name,hex) in new[]{("street",soils.Street),("meadow",soils.Meadow),("straw",soils.Straw),("soil",soils.Soil),("cliff",soils.Cliff)})
            if(hex!=null){land.SetShaderParameter(name,new Color(hex));leaf.SetShaderParameter(name,new Color(hex));}
        land.SetShaderParameter("dryness",soils.Dry);leaf.SetShaderParameter("dryness",soils.Dry);
        land.SetShaderParameter("paved",soils.Paved);
        if(Rainless){land.SetShaderParameter("barrens",Barrens());land.SetShaderParameter("rainless",1f);}
        if(id==CitySite.Mexico)land.SetShaderParameter("timber",1f);
        if(Ways==Culture.Songhay)land.SetShaderParameter("banco",1f);
        if(soils.Strata>0)land.SetShaderParameter("strata",soils.Strata);
        water.SetShaderParameter("deep",new Color(tint.Deep));water.SetShaderParameter("shelf",new Color(tint.Shelf));
        water.SetShaderParameter("bed",new Color(tint.Bed));water.SetShaderParameter("clarity",tint.Clarity);water.SetShaderParameter("swell",tint.Swell);water.SetShaderParameter("surge",tint.Surge);
        land.SetShaderParameter("shore_rise",Here.Strand);
        if(id==CitySite.Amsterdam){water.SetShaderParameter("ice_edge",14f);}
        Action town=id switch{CitySite.Venice=>Venice,CitySite.Amsterdam=>Amsterdam,CitySite.Isfahan=>Isfahan,CitySite.Istanbul=>Istanbul,CitySite.Bursa=>Bursa,CitySite.Salonica=>Salonica,CitySite.Cairo=>Cairo,CitySite.London=>London,CitySite.Lisbon=>Lisbon,CitySite.Seville=>Seville,CitySite.Paris=>Paris,CitySite.Agra=>Agra,CitySite.Beijing=>Beijing,CitySite.Osaka=>Osaka,CitySite.Malacca=>Malacca,CitySite.Manila=>Manila,CitySite.Timbuktu=>Timbuktu,CitySite.Mexico=>Mexico,_=>Surat};
        await Task.Run(()=>{Survey();town();Wilderness();Landscape();});
        Fathom(water);
        var contacts=new Vector4[32];
        int count=0;
        foreach(var (kind,x,z,angle,size) in Moorings().Concat(CanalTraffic()))
        {
            var boat=MakeBoat(parent,land,kind);
            visitingBoats.Add(boat);
            boat.Position=new(x,0,z);
            boat.Scale=Vector3.One*size;
            boat.Rotation=new(0,angle,0);
            if(count<32)contacts[count++]=WaterContact(boat,kind);
        }
        water.SetShaderParameter("moorings",contacts);
        water.SetShaderParameter("boat_count",count);
        Upload(await Task.Run(Bake),land,water,leaf);
        FinishNature(parent,leaf,land);
        FinishLife(parent,Here.Gulls,new(0,4,4),new(36,5,22));
        FinishFolk(parent,land);
        CityMesh.Finish(parent,land,id.ToString(),await Task.Run(()=>mesh.Tiles(Parcel)));
        if(id==CitySite.Amsterdam)FrostFair(parent,land);
    }
}
