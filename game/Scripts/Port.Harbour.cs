using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Working waterfronts: ordered cargo, cranes, nets and boats on the hard.
internal sealed partial class Port
{
    private readonly List<Vector3> stands=[]; // Centre and radius of everything already set down on the quays.
    private bool Free(Vector2 p,float radius,float margin=.12f)
    {
        for(int i=0;i<8;i++)
        {
            float a=Tau*i/8;var q=p+new Vector2(Cos(a),Sin(a))*radius*.8f;
            if(DryLand(q.X,q.Y)<margin||!Cell(q.X,q.Y,out int at)||plan[at]==Built)return false;
        }
        foreach(var s in stands)if(new Vector2(s.X,s.Y).DistanceTo(p)<s.Z+radius)return false;
        stands.Add(new(p.X,p.Y,radius));
        return true;
    }

    private void Cask(float x,float y,float z,Color tone)
    {
        mesh.Lathe(new(x,y,z),tone,0,8,new(.088f,0),new(.116f,.14f),new(.088f,.28f),new(.004f,.281f));
        mesh.Lathe(new(x,y+.045f,z),Dark,0,8,new(.106f,0),new(.110f,.025f));mesh.Lathe(new(x,y+.205f,z),Dark,0,8,new(.112f,0),new(.107f,.025f));
    }
    // A few things waiting on the planks, clear of the walkway.
    private void PierLoad(float x,float z)
    {
        float kind=R();
        if(Ways==Culture.Songhay){for(int i=0;i<5;i++)if(R()<.8f)mesh.Dome(new(x+(i%3-1)*.20f,-.02f+(i/3)*.10f,z+R(-.10f,.10f)),.125f,.17f,Pick([new("b9a57d"),new("a99470")],.08f),Cloth,7,3);return;}
        if(kind<.40f)for(int i=0;i<4;i++){if(R()<.85f)Cask(x+(i%2-.5f)*.235f,0,z+(i/2)*.235f,new Color("7a5a3c").Darkened(R(0,.2f)));}
        else if(kind<.72f)
        {
            var tone=Pick([new("9a7f5a"),new("8b6f4d")],.08f);float w=R(.26f,.36f);
            mesh.Box(x,0,z,w,.27f,w*1.15f,tone);mesh.Box(x,.21f,z,w+.012f,.03f,w*1.15f+.012f,tone.Darkened(.3f));
            mesh.Box(x+R(-.04f,.04f),.27f,z+.03f,w*.86f,.23f,w*.95f,tone.Lightened(.05f));
            if(R()<.6f)mesh.Box(x,0,z+w*1.25f,w*.8f,.22f,w*.8f,tone.Darkened(.1f));
        }
        else if(kind<.90f)for(int t=0;t<2;t++)for(int i=0;i<3-t;i++)mesh.Dome(new(x+R(-.03f,.03f),t*.12f-.02f,z+(i-(2-t)/2f)*.22f),.15f,.18f,new Color("cdbb95").Darkened(R(0,.15f)),Cloth,7,3);
        // Coiled rope.
        else mesh.Ring(new(x,0,z),.14f,.13f,.09f,new("b09a70"),10,Cloth);
    }
    // One consignment, stacked in rows the way porters leave it for the weighmaster.
    private void Consignment(Vector2 p,float yaw,int kind)
    {
        mesh.At(Surface(p.X,p.Y),yaw);
        if(Ways==Culture.Songhay)kind=kind switch{0 or 1=>2,3=>R()<.5f?5:4,_=>kind};   // Nothing here travels in casks or boxes: sacks, bales and jars.
        switch(kind)
        {
            case 0:
            {
                var tone=Pick([new("7a5a3c"),new("6b4d33"),new("86674a")]);
                for(int tier=0;tier<2;tier++)for(int i=0;i<6-tier;i++)for(int j=0;j<3-tier;j++)
                    if(tier==0||R()<.85f)Cask((i-(5-tier)/2f)*.235f,tier*.28f,(j-(2-tier)/2f)*.235f,tone.Darkened(R(0,.15f)));
                break;
            }
            case 1:
            {
                var tone=Pick([new("9a7f5a"),new("8b6f4d"),new("a58a63")]);
                for(int i=0;i<4;i++)for(int j=0;j<2;j++)
                {
                    int tiers=random.Next(1,4);
                    for(int t=0;t<tiers;t++)
                    {
                        float x=(i-1.5f)*.33f+R(-.015f,.015f),z=(j-.5f)*.36f+R(-.015f,.015f),y=t*.26f;var c=tone.Darkened(R(0,.18f));
                        mesh.Box(x,y,z,.30f,.25f,.33f,c);mesh.Box(x,y+.03f,z,.312f,.035f,.342f,c.Darkened(.3f));mesh.Box(x,y+.19f,z,.312f,.035f,.342f,c.Darkened(.3f));
                    }
                }
                break;
            }
            case 2:
            {
                var tone=Pick([new("cdbb95"),new("b9a57d"),new("d6c9a9"),new("a99470")]);
                for(int t=0;t<3;t++)for(int i=0;i<6-t;i++)for(int j=0;j<3-t;j++)
                    mesh.Dome(new((i-(5-t)/2f)*.21f+R(-.02f,.02f),t*.115f-.02f,(j-(2-t)/2f)*.27f),.135f,.17f,tone.Darkened(R(0,.14f)),Cloth,7,3);
                break;
            }
            case 3:
            {
                // Ship timber.
                for(int t=0;t<3;t++)for(int i=0;i<6-t;i++)
                {
                    float z=(i-(5-t)/2f)*.145f,y=.075f+t*.125f,l=R(.8f,1.0f);
                    mesh.Beam(new(-l,y,z),new(l+R(-.1f,.1f),y,z),.125f,Pick([new("a98a62"),new("96764f"),new("b89a72")],.06f));
                }
                foreach(int s in new[]{-1,1})mesh.Beam(new(s*.55f,.03f,-.5f),new(s*.55f,.03f,.5f),.07f,Dark);
                break;
            }
            case 4:
            {
                // Corded bales under a cloth.
                var tone=Pick([new("d8cdb4"),new("c4b28c"),new("a0604c"),new("76808c")]);
                for(int i=0;i<3;i++)for(int j=0;j<2;j++)for(int t=0;t<2;t++)
                {
                    if(t==1&&R()<.3f)continue;
                    float x=(i-1)*.40f,z=(j-.5f)*.34f,y=t*.25f;
                    // A stuffed, rounded block that bulges between its cords.
                    var frame=mesh.Frame;var cloth=(i+j+t)%3==0?new Color("cfc0a0"):tone;
                    mesh.Frame=frame*new Transform3D(new Basis(new(0,-.165f,0),new(.19f,0,0),new(0,0,.215f))*new Basis(Vector3.Up,PI/4),new(x,y+.12f,z));
                    mesh.Lathe(Vector3.Zero,cloth.Darkened(R(0,.12f)),Cloth,4,new(.01f,-.98f),new(.86f,-.96f),new(1.04f,-.80f),new(1.0f,-.50f),new(1.10f,0),new(1.0f,.50f),new(1.04f,.80f),new(.86f,.96f),new(.01f,.98f));
                    foreach(float k in new[]{-.5f,.5f})mesh.Lathe(Vector3.Zero,new("7a6644"),0,4,new(1.05f,k-.05f),new(1.06f,k+.05f));
                    mesh.Frame=frame;
                }
                break;
            }
            default:
                // Jars of oil and wine, bedded in rows.
                for(int i=0;i<6;i++)for(int j=0;j<3;j++)if(R()<.92f)
                    mesh.Lathe(new((i-2.5f)*.21f,0,(j-1)*.22f),Pick([new("a87a58"),new("94694b"),new("b98d68")],.05f),Plaster,8,new(.045f,0),new(.092f,.11f),new(.085f,.20f),new(.04f,.27f),new(.052f,.30f),new(.01f,.301f));
                break;
        }
    }

    // Timber crane worked by men walking inside the wheel.
    private void TreadCrane(Vector2 p,float yaw)
    {
        mesh.At(Surface(p.X,p.Y),yaw);
        var oak=new Color("6d5137");
        mesh.Box(0,-.3f,0,1.1f,.42f,1.1f,Stone,Masonry);
        foreach(int s in new[]{-1,1})foreach(int q in new[]{-1,1})mesh.Beam(new(s*.42f,.1f,q*.36f),new(s*.12f,1.75f,q*.12f),.085f,oak);
        mesh.Box(0,1.70f,0,.42f,.10f,.42f,oak);
        // The jib leans out over the water, held by a stay.
        var tip=new Vector3(0,2.75f,1.75f);
        foreach(int s in new[]{-1,1})mesh.Beam(new(s*.10f,.55f,-.25f),tip+Vector3.Right*s*.03f,.075f,oak);
        mesh.Beam(new(0,1.75f,0),new(0,2.05f,.95f),.06f,oak);mesh.Beam(tip,new(0,1.0f,-.9f),.022f,Dark);
        mesh.Beam(tip,new(0,.62f,1.75f),.018f,Dark);mesh.Box(0,.34f,1.75f,.30f,.28f,.30f,new("9a7f5a"));
        foreach(int s in new[]{-1,1})
        {
            var hub=new Vector3(s*.30f,.82f,-.28f);
            for(int i=0;i<12;i++)
            {
                Vector3 Rim(int k)=>hub+new Vector3(0,Sin(Tau*k/12),Cos(Tau*k/12))*.62f;
                mesh.Beam(Rim(i),Rim(i+1),.06f,oak);
                if(i%3==0)mesh.Beam(hub,Rim(i),.045f,oak);
                if(s>0)mesh.Beam(Rim(i),Rim(i)-Vector3.Right*.60f,.04f,Plank);
            }
        }
        // Weather roof over the machinery.
        foreach(int s in new[]{-1,1})
            mesh.Box(s*.26f,1.86f+.02f*s,-.12f,.60f,.05f,1.0f,new Color("7c6d58").Darkened(s>0?0:.12f));
    }
    // Two legs and a tackle, the crane of smaller ports.
    private void Sheerlegs(Vector2 p,float yaw)
    {
        mesh.At(Surface(p.X,p.Y),yaw);
        var tip=new Vector3(0,2.1f,.85f);
        foreach(int s in new[]{-1,1})mesh.Beam(new(s*.5f,-.1f,.1f),tip,.075f,Wood);
        mesh.Beam(new(0,0,-1.3f),tip,.02f,Dark);mesh.Beam(new(-.27f,.95f,.44f),new(.27f,.95f,.44f),.05f,Wood);
        mesh.Beam(tip,new(0,.55f,.85f),.018f,Dark);mesh.Dome(new(0,.32f,.85f),.16f,.26f,new("cdbb95"),Cloth,8,3);
        mesh.Lathe(new(0,0,-.55f),Wood,0,8,new(.10f,0),new(.08f,.34f),new(.12f,.36f),new(.01f,.37f));
    }
    private void DryingNets(Vector2 p,float yaw)
    {
        mesh.At(Surface(p.X,p.Y),yaw);
        var twine=Pick([new("6d5f4a"),new("574a3b"),new("7c5a45")]);
        for(int i=0;i<4;i++)mesh.Beam(new(i*.62f-.93f,-.1f,0),new(i*.62f-.93f,.72f,0),.04f,Wood);
        for(int i=0;i<3;i++)
        {
            float a=i*.62f-.93f,b=a+.62f,m=(a+b)/2,s=R(.10f,.18f);
            foreach(int q in new[]{-1,1})
            {
                Vector3 V(float x,float y)=>new(x,y,q*(.70f-y)*.42f);
                if(q>0){mesh.Face(V(a,.10f),V(m,.05f),V(m,.68f-s),V(a,.68f),twine,Cloth);mesh.Face(V(m,.05f),V(b,.10f),V(b,.68f),V(m,.68f-s),twine,Cloth);}
                else{mesh.Face(V(m,.05f),V(a,.10f),V(a,.68f),V(m,.68f-s),twine,Cloth);mesh.Face(V(b,.10f),V(m,.05f),V(m,.68f-s),V(b,.68f),twine,Cloth);}
            }
        }
    }
    // Open boat pulled up on the shore, resting on her bilge or keel up.
    private void Skiff(Vector2 p,float yaw,bool keelUp)
    {
        // The boat lies along the slope of the beach.
        Vector3 ahead=new(Sin(yaw),0,Cos(yaw)),abeam=new(Cos(yaw),0,-Sin(yaw));
        float Level(Vector3 o)=>Surface(p.X+o.X,p.Y+o.Z).Y;
        ahead.Y=(Level(ahead*.8f)-Level(-ahead*.8f))/1.6f;abeam.Y=(Level(abeam*.3f)-Level(-abeam*.3f))/.6f;
        ahead=ahead.Normalized();var skyward=ahead.Cross(abeam).Normalized();abeam=skyward.Cross(ahead);
        float rest=(Level(ahead*.8f)+Level(-ahead*.8f)+2*Surface(p.X,p.Y).Y)/4;
        mesh.At(Vector3.Zero);
        mesh.Frame=new(new Basis(abeam,skyward,ahead),new Vector3(p.X,rest,p.Y)+skyward*(keelUp?.36f:.0f));
        var hull=Pick([new("6a4c35"),new("7d5d41"),new("4f5d58"),new("7a4334")],.06f);
        const int n=9;float up=keelUp?-1:1;
        Vector3 Rib(int i,int side,float rise)
        {
            float t=i/(float)n*2-1,w=.36f*Sqrt(Max(0,1-t*t*.98f));
            float y=rise*(.36f+.14f*t*t)+(1-rise)*.16f*t*t*t*t;
            return new(side*w*(rise>.9f?1:rise>.4f?.78f:0),up*y,t*1.05f);
        }
        for(int i=0;i<n;i++)foreach(int s in new[]{-1,1})
        {
            float[] levels=[0,.45f,1];
            for(int k=0;k<2;k++)
            {
                Vector3 a=Rib(i,s,levels[k]),b=Rib(i+1,s,levels[k]),c=Rib(i+1,s,levels[k+1]),d=Rib(i,s,levels[k+1]);
                var tone=k==0?hull.Darkened(.25f):hull;
                mesh.Face(a,b,c,d,tone);mesh.Face(b,a,d,c,tone.Darkened(.2f));
            }
            mesh.Beam(Rib(i,s,1),Rib(i+1,s,1),.04f,hull.Lightened(.12f));
        }
        if(!keelUp)foreach(float z in new[]{-.45f,.05f,.5f})mesh.Box(0,.27f,z,.56f,.03f,.13f,Plank);
    }

    // Fills a strip of shore. The edge gives the waterline, inland is the direction away from it.
    private void Quayside(Func<float,float> edge,float from,float to,int inland,int loads,int cranes,bool stone,int skiffs=0,int nets=0,params int[] goods)
    {
        if(goods.Length==0)goods=[0,1,2,3,4];
        float Slope(float x)=>Atan2(-(edge(x+.4f)-edge(x-.4f)),.8f);
        for(int i=0,done=0;i<cranes*30&&done<cranes;i++)
        {
            float x=from+(to-from)*(done+R(.25f,.75f))/cranes;var p=new Vector2(x,edge(x)+inland*R(.75f,1.1f));
            if(!Free(p,.75f,-.6f))continue;
            float yaw=Slope(x)+(inland<0?0:PI);
            if(stone)TreadCrane(p,yaw);else Sheerlegs(p,yaw);
            done++;Person(p.X+.8f,p.Y);
        }
        // Rows of one kind stand together.
        for(int i=0,done=0;i<loads*14&&done<loads;i++)
        {
            float x=R(from,to),back=R(1.0f,2.8f),yaw=Slope(x);int kind=goods[random.Next(goods.Length)];
            int rows=random.Next(1,4);bool any=false;
            for(int k=0;k<rows;k++)
            {
                var p=new Vector2(x+Sin(yaw)*k*1.12f*inland,edge(x)+inland*(back+k*1.12f));
                if(!Free(p,.62f))break;
                Consignment(p,yaw+R(-.05f,.05f),kind);any=true;
                if(R()<.5f)Person(p.X+R(-.9f,.9f),p.Y+R(.5f,.7f));
            }
            if(any)done++;
        }
        for(int i=0,done=0;i<skiffs*14&&done<skiffs;i++)
        {
            float x=R(from,to);var p=new Vector2(x,edge(x)+inland*R(.7f,1.7f));
            if(!Free(p,.7f,-.4f))continue;
            Skiff(p,Slope(x)+R(-.5f,.5f),R()<.4f);done++;
        }
        for(int i=0,done=0;i<nets*14&&done<nets;i++)
        {
            float x=R(from,to);var p=new Vector2(x,edge(x)+inland*R(1.4f,3.2f));
            if(!Free(p,.9f))continue;
            DryingNets(p,Slope(x)+R(-.3f,.3f));done++;
        }
    }

    // Broad stone steps down to the river between two little pavilions, with dyed cloth spread to dry.
    private void Ghat(Func<float,float> edge,float x,float w)
    {
        float z=edge(x),yaw=Atan2(-(edge(x+.6f)-edge(x-.6f)),1.2f),top=Max(.42f,RegionalHeight(x,z-1.5f)+.05f);
        var stone=new Color("b8a68a");const int steps=8;
        Claim(x,z-.4f,yaw,w+1.6f,4.0f);
        mesh.At(new(x,0,z),yaw);
        mesh.Box(0,-1.2f,-1.75f,w+1.5f,1.2f+top,1.2f,stone.Lightened(.05f),Paving);
        for(int k=0;k<steps;k++)
            mesh.Box(0,-1.2f,-1.0f+k*.34f,w,1.2f+top-(k+1)*(top+.12f)/steps,.36f,stone.Darkened(k>5?.22f:.03f*(k%2)),Masonry);
        foreach(int q in new[]{-1,1})
        {
            float u=q*(w/2+.36f);
            mesh.Box(u,-1.2f,-.35f,.74f,1.2f+top+.10f,2.0f,stone,Masonry);
            var white=new Color("e6dfd1");
            foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})mesh.Beam(new(u+a*.24f,top+.1f,.25f+b*.24f),new(u+a*.24f,top+.82f,.25f+b*.24f),.06f,white);
            mesh.Box(u,top+.80f,.25f,.80f,.07f,.80f,white.Darkened(.05f),Masonry);mesh.Dome(new(u,top+.87f,.25f),.30f,.32f,white,Plaster,12,5);
            mesh.Beam(new(u,top+1.17f,.25f),new(u,top+1.36f,.25f),.03f,new("cfa955"));
        }
        for(int k=0;k<5;k++)
        {
            int at=random.Next(0,5);float y=top-(at+1)*(top+.12f)/steps;
            mesh.Box(R(-.40f,.40f)*w,y,-1.0f+at*.34f,R(.35f,.7f),.02f,.28f,Pick(Cottons,.06f),Cloth);
        }
        for(int k=0;k<6;k++){float u=x+R(-.42f,.42f)*w;Person(u,z-R(1.4f,2.1f));}
    }
    private static readonly Color[] Cottons=[new("2f4c78"),new("a63a2e"),new("d39a34"),new("e6ddc8"),new("7a3350"),new("4f7f6a"),new("c96f3b")];
    // Lengths of printed cotton hung on lines beside the dyers' vats.
    private bool DyeYard(float x,float z,float yaw)
    {
        const float w=2.6f,d=2.0f;
        if(!Fits(x,z,yaw,w,d,.6f))return false;
        Claim(x,z,yaw,w,d);mesh.At(Surface(x,z),yaw);
        for(int row=0;row<3;row++)
        {
            float v=(row-1)*.62f-.1f;
            foreach(float u in new[]{-1.15f,0,1.15f})mesh.Beam(new(u,-.2f,v),new(u,.80f,v),.04f,Wood);
            mesh.Beam(new(-1.15f,.78f,v),new(1.15f,.78f,v),.025f,Wood);
            for(int k=0;k<4;k++)
            {
                float u=-.86f+k*.575f,drop=R(.42f,.62f),sway=R(-.07f,.07f);var dye=Pick(Cottons,.06f);
                mesh.Face(new(u-.25f,.78f-drop,v+sway),new(u+.25f,.78f-drop,v+sway),new(u+.25f,.78f,v),new(u-.25f,.78f,v),dye,Cloth);
                mesh.Face(new(u+.25f,.78f-drop,v+sway-.01f),new(u-.25f,.78f-drop,v+sway-.01f),new(u-.25f,.78f,v-.01f),new(u+.25f,.78f,v-.01f),dye.Darkened(.06f),Cloth);
            }
        }
        for(int k=0;k<3;k++)mesh.Lathe(new(-.7f+k*.7f,0,.82f),new("8a5a40"),Clay,12,new(.20f,0),new(.24f,.22f),new(.19f,.22f),new(.18f,.17f));
        foreach(float u in new[]{-.7f,0,.7f})mesh.Lathe(new(u,0,.82f),Pick(Cottons),Cloth,10,new(.185f,.18f),new(.01f,.181f));
        Person(x+1.2f,z+1.1f);
        return true;
    }
}
