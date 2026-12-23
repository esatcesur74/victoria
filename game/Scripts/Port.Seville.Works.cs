using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Monuments of Seville around 1600. Fronts look towards local +z.
internal sealed partial class Port
{
    private static readonly Color Bronze=new("6d6a4a"),Whiting=new("ddd0b6");

    // Net of crossing brick arches that covers the upper walls of Moorish towers.
    private void Sebka(Shell s,int side,float u,float y,float w,float h,Color tint,float cell=.17f)
    {
        Panel(s,side,u,y,w,h,.012f,tint.Darkened(.24f),Brick);int nx=Math.Max(2,(int)Round(w/cell)),ny=Math.Max(2,(int)Round(h/(cell*1.35f)));float a=w/nx,b=h/ny;var pale=tint.Lightened(.14f);
        for(int j=0;j<ny;j++)for(int i=0;i<nx;i++)
        {
            float x=u-w/2+a*i,v=y+b*j;bool even=(i+j)%2==0;Vector3 P(float p,float q)=>On(s,side,x+p*a,v+q*b,.022f);
            mesh.Beam(even?P(0,0):P(0,1),even?P(.62f,.38f):P(.62f,.62f),.030f,pale);mesh.Beam(even?P(.62f,.38f):P(.62f,.62f),even?P(1,1):P(1,0),.030f,pale);
        }
        foreach(int q in new[]{-1,1})Panel(s,side,u+q*w/2,y,.035f,h,.03f,pale,Brick);Panel(s,side,u,y+h-.02f,w+.03f,.035f,.03f,pale,Brick);
    }
    // Pair of horseshoe lights on a marble column inside a frame.
    private void Ajimez(Shell s,int side,float u,float y,float w,float h,Color rim)
    {
        Panel(s,side,u,y-.04f,w+.14f,h+.14f,.016f,rim,Brick);foreach(int q in new[]{-1,1})Arch(s,side,u+q*w*.25f,y,w*.40f,h,Opened,.030f,Whiting);var p=On(s,side,u,y,.045f);mesh.Box(p.X,y,p.Z,.030f,h*.66f,.030f,Marble);
    }
    private void SteppedMerlons(Shell s,float y,float size,Color tint,int layer)
    {
        for(int side=0;side<4;side++){float len=side<2?s.W:s.D;int n=Math.Max(2,(int)Round(len/(size*1.7f)));for(int i=0;i<=n;i++)for(int k=0;k<3;k++){float t=size*(1-.30f*k);var p=On(s,side,(i/(float)n-.5f)*(len-size*.7f),y+k*size*.34f,-size*.2f);mesh.Box(p.X,p.Y,p.Z,side<2?t:size*.36f,size*.36f,side<2?size*.36f:t,tint,layer);}}
    }

    // Tower of the great mosque: brick shaft with nets of arches beside the balconies, and on it since 1568 the open bell
    // stage, lilies of bronze at the corners, and the turning figure of Faith on top.
    private void Giralda(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);const float t=1.86f,shaft=6.7f;var brick=new Color("bda083");var pale=new Color("cfbc9f");var s=new Shell(0,0,t,t);
        mesh.Box(0,-2,0,t+.10f,2.62f,t+.10f,SandstoneOld,Masonry);mesh.Box(0,.6f,0,t,shaft-.6f,t,brick,Brick);
        for(int side=0;side<4;side++)
        {
            foreach(int q in new[]{-1,1}){Panel(s,side,q*(t/2-.07f),.62f,.14f,shaft-.66f,.022f,pale,Brick);Sebka(s,side,q*.60f,2.45f,.42f,1.55f,brick,.15f);Sebka(s,side,q*.60f,4.22f,.42f,1.45f,brick,.15f);Panel(s,side,q*.60f,1.10f,.09f,.42f,.02f,Dark);}
            for(int k=0;k<4;k++){float y=1.25f+k*1.18f;Ajimez(s,side,0,y,.46f,.64f,pale);if(k>0){Ledge(s,side,0,y-.06f,.62f,.05f,.13f,Whiting,Masonry);for(int i=0;i<=6;i++){var p=On(s,side,(i/6f-.5f)*.56f,y-.01f,.115f);mesh.Beam(p,p+Vector3.Up*.15f,.022f,Whiting);}mesh.Beam(On(s,side,-.29f,y+.14f,.115f),On(s,side,.29f,y+.14f,.115f),.030f,Whiting);}}
            // Row of blind arches closing the Moorish part.
            for(int i=0;i<9;i++)Arch(s,side,((i+.5f)/9-.5f)*(t-.16f),5.86f,.13f,.48f,brick.Darkened(.34f),.018f,pale);
        }
        Course(s,5.76f,.05f,.04f,pale,Brick);Course(s,shaft-.10f,.10f,.10f,Whiting,Masonry);
        // Bell stage: five openings to a side, the middle one high and round.
        const float bells=1.30f;var b=new Shell(0,0,t-.10f,t-.10f);mesh.Box(0,shaft,0,b.W-.46f,bells,b.D-.46f,new("5a4938"));
        for(int side=0;side<4;side++)
        {
            for(int i=0;i<=5;i++){float[] at=[-.88f,-.60f,-.30f,.30f,.60f,.88f];var p=On(b,side,at[i],shaft,-.08f);mesh.Box(p.X,shaft,p.Z,.15f,bells,.15f,pale,Brick);var c=On(b,side,at[i],shaft,.02f);mesh.Box(c.X,shaft,c.Z,.05f,bells*.72f,.05f,Whiting);}
            Panel(b,side,0,shaft+bells*.80f,b.W,bells*.20f,.0f,pale,Brick);foreach(int q in new[]{-1,1})Panel(b,side,q*.64f,shaft+bells*.60f,.58f,bells*.22f,-.01f,pale,Brick);var bell=On(b,side,0,shaft+.40f,-.20f);mesh.Lathe(bell,Bronze,Lead,10,new(.21f,0),new(.17f,.10f),new(.13f,.32f),new(.05f,.40f));
            foreach(int q in new[]{-1,1}){var o=On(b,side,q*.45f,shaft+.42f,-.14f);mesh.Lathe(o,Bronze,Lead,8,new(.12f,0),new(.09f,.08f),new(.07f,.20f),new(.02f,.25f));}
        }
        mesh.Box(0,shaft+bells,0,t+.16f,.12f,t+.16f,Whiting,Masonry);float y1=shaft+bells+.12f;Balustrade(new(0,0,t+.04f,t+.04f),y1,Whiting,.20f);
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})
        {
            var p=new Vector3(i*t*.49f,y1,j*t*.49f);mesh.Box(p.X,y1,p.Z,.24f,.30f,.24f,Whiting,Masonry);mesh.Lathe(p+Vector3.Up*.30f,Bronze,Lead,8,new(.05f,0),new(.13f,.12f),new(.10f,.26f),new(.05f,.32f));for(int k=0;k<5;k++){float a=Tau*k/5;var top=p+new Vector3(.15f*Cos(a),.68f+.06f*(k%2),.15f*Sin(a));mesh.Beam(p+Vector3.Up*.58f,top,.022f,Bronze);mesh.Lathe(top,Bronze,Lead,5,new(.02f,0),new(.055f,.05f),new(.01f,.10f));}
        }
        void Stage(float w,float y,float h,int n)
        {
            var g=new Shell(0,0,w,w);mesh.Box(0,y,0,w,h,w,pale,Brick);for(int side=0;side<4;side++){for(int i=0;i<n;i++)Arch(g,side,((i+.5f)/n-.5f)*w*.88f,y+.10f,w*.56f/n,h*.70f,Opened,.02f,Whiting);for(int i=0;i<=n;i++)Panel(g,side,(i/(float)n-.5f)*(w-.06f),y,.055f,h,.03f,Whiting);}mesh.Box(0,y+h,0,w+.12f,.07f,w+.12f,Whiting,Masonry);
        }
        Stage(1.22f,y1,.86f,3);float y2=y1+.93f;Balustrade(new(0,0,1.26f,1.26f),y2,Whiting,.13f);foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})Pinnacle(i*.58f,y2,j*.58f,.035f,.42f,Whiting);
        mesh.Lathe(new(0,y2,0),pale,Brick,16,new(.44f,0),new(.44f,.52f),new(.51f,.55f),new(.51f,.62f),new(.36f,.62f),new(.36f,1.00f),new(.42f,1.03f),new(.42f,1.09f));for(int i=0;i<10;i++){float a=Tau*i/10;mesh.Box(.44f*Cos(a),y2+.10f,.44f*Sin(a),.07f,.32f,.07f,Opened);mesh.Box(.36f*Cos(a),y2+.70f,.36f*Sin(a),.05f,.22f,.05f,Opened);}
        mesh.Dome(new(0,y2+1.08f,0),.37f,.34f,new("a96f4c"),Tile,14,5);float y3=y2+1.42f;mesh.Lathe(new(0,y3-.04f,0),Bronze,Lead,10,new(.10f,0),new(.06f,.06f),new(.13f,.16f),new(.13f,.24f),new(.03f,.34f));
        // The figure with its standard like a sail.
        mesh.Lathe(new(0,y3+.28f,0),Gilding,Lead,8,new(.10f,0),new(.075f,.24f),new(.095f,.38f),new(.05f,.45f),new(.055f,.53f),new(.01f,.60f));mesh.Beam(new(.10f,y3+.36f,0),new(.16f,y3+1.02f,0),.022f,Gilding);mesh.Face(new(.12f,y3+.56f,.0f),new(.38f,y3+.60f,.02f),new(.40f,y3+.90f,.02f),new(.15f,y3+.94f,0),Gilding,Lead);
        Stamp(mask,new(x,z),2.6f,2);
    }

    // The cathedral on the ground of the great mosque: five aisles under flat terraces, a wood of buttresses and pinnacles,
    // the royal chapel and the sacristies in the new Roman manner at the east end.
    private void SevilleCathedral(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);const float l=9.0f,nave=1.50f,aisle=.86f,ring=.62f;float w1=nave+2*aisle,w2=nave+4*aisle,w3=w2+2*ring;const float h0=1.62f,h1=2.62f,h2=2.92f,h3=3.92f;var stone=new Color("b8a78a");var pale=new Color("c6b79b");var floor=new Color("a5967c");
        void Block(Shell s,float y0,float y1,float tone=0){mesh.Box(s.X,y0,s.Z,s.W,y1-y0,s.D,stone.Darkened(tone),Masonry);mesh.Box(s.X,y1-.01f,s.Z,s.W-.10f,.03f,s.D-.10f,floor,Paving);}
        void Crest(Shell s,float y,float size=.15f){Balustrade(s,y,pale,size);Course(s,y-.09f,.08f,.06f,pale,Masonry);}
        var chapels=new Shell(0,0,w3,l);var outer=new Shell(0,0,w2,l-.10f);var inner=new Shell(0,0,w1,l-.14f);var mid=new Shell(0,0,nave,l-.18f);
        mesh.Box(0,-1.6f,0,w3+.50f,1.72f,l+.50f,SandstoneOld,Masonry);mesh.Box(0,-1.6f,0,w3+.30f,1.82f,l+.30f,SandstoneOld.Lightened(.04f),Masonry);
        Block(chapels,-1,h0,.04f);Block(outer,h0-.1f,h1,.02f);Block(inner,h1-.1f,h2);Block(mid,h2-.1f,h3);Crest(chapels,h0);Crest(outer,h1);Crest(mid,h3,.18f);
        const int bays=9;
        for(int i=0;i<=bays;i++)
        {
            float v=(i/(float)bays-.5f)*(l-.30f);bool crossing=i is 5 or 6;
            foreach(int q in new[]{-1,1})
            {
                int side=q>0?2:3;
                // Pier of the chapels, pier of the aisle, arches of stone from one to the next.
                mesh.Box(q*(w3/2+.05f),-1.2f,v,.26f,1.2f+h0+.12f,.20f,pale,Masonry);Pinnacle(q*(w3/2+.05f),h0+.10f,v,.055f,.62f,pale);mesh.Box(q*(w2/2-.02f),h0,v,.20f,h1-h0+.20f,.17f,pale,Masonry);Pinnacle(q*(w2/2-.02f),h1+.18f,v,.065f,.95f,pale);
                for(int k=0;k<4;k++){float a=k/4f,b=(k+1)/4f;Vector3 A(float t)=>new(q*Mathf.Lerp(w3/2,w2/2,t),Mathf.Lerp(h0+.10f,h1-.10f,Sin(t*PI/2)),v);mesh.Beam(A(a),A(b),.085f,pale);Vector3 B(float t)=>new(q*Mathf.Lerp(w2/2,nave/2,t),Mathf.Lerp(h1+.22f,h3-.18f,Sin(t*PI/2)),v);if(!crossing)mesh.Beam(B(a),B(b),.095f,pale);}
                if(!crossing){mesh.Box(q*(nave/2+.01f),h2,v,.12f,h3-h2,.14f,pale,Masonry);Pinnacle(q*(nave/2+.02f),h3+.02f,v,.05f,.60f,pale);}
                if(i==bays)continue;float m=(i+.5f)/bays-.5f,u=(q>0?-1:1)*m*(l-.30f);if(!crossing||i==6)Tracery(mid,side,u,h2+.16f,.46f,h3-h2-.30f,stone);Tracery(outer,side,u,h0+.24f,.52f,h1-h0-.38f,stone);if(i!=5)Tracery(chapels,side,u,.52f,.40f,h0-.74f,stone);
            }
        }
        // Transept with tall gables of tracery, and doors under a rose.
        var arm=new Shell(0,-(5.5f/bays-.5f)*0+ (5.5f/bays-.5f)*(l-.30f),w3+.10f,1.02f);Block(arm,-1,h3);Crest(arm,h3,.18f);
        foreach(int side in new[]{2,3})
        {
            for(int i=0;i<4;i++)Ogive(arm,side,0,-.03f,.74f-.12f*i,1.34f-.09f*i,i==3?new("47331f"):stone.Darkened(.05f+.07f*i),.02f+.013f*i,pale);var hub=On(arm,side,0,2.55f,.03f);var along=(On(arm,side,1,0,0)-On(arm,side,0,0,0));const float r=.36f;
            for(int i=0;i<14;i++){float p=Tau*i/14,q=Tau*(i+1)/14;Vector3 A(float t,float k)=>hub+along*(Cos(t)*r*k)+Vector3.Up*(Sin(t)*r*k);mesh.Face(A(p,1),A(q,1),A(0,0),A(0,0),Glass);mesh.Beam(A(p,1.05f),A(q,1.05f),.065f,pale);mesh.Beam(A(p,.2f),A(p,1),.026f,pale);}
            foreach(int q in new[]{-1,1}){var p=On(arm,side,q*.52f,0,.02f);mesh.Box(p.X,-1.2f,p.Z,.24f,1.2f+h3,.24f,pale,Masonry);Pinnacle(p.X,h3,p.Z,.08f,1.10f,pale);}
        }
        // Crossing.
        var cross=new Shell(0,arm.Z,1.46f,1.46f);Block(cross,h3-.1f,h3+.92f);for(int side=0;side<4;side++)foreach(int q in new[]{-1,0,1})Tracery(cross,side,q*.42f,h3+.14f,.26f,.62f,stone);Crest(cross,h3+.92f,.16f);foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){mesh.Box(i*.72f,h3,cross.Z+j*.72f,.20f,1.0f,.20f,pale,Masonry);Pinnacle(i*.72f,h3+.98f,cross.Z+j*.72f,.075f,.95f,pale);foreach(var (a,b) in new[]{(i*1.55f,j*.52f),(i*.52f,j*1.0f)})Pinnacle(a,h3,cross.Z+b,.05f,.60f,pale);}
        // West front: three doors, buttresses running up to spires, a rose over the middle.
        foreach(var (u,wide,top) in new[]{(-w1/2-aisle/2,aisle,h1),(-nave/2-aisle/2,aisle,h2),(0f,nave,h3),(nave/2+aisle/2,aisle,h2),(w1/2+aisle/2,aisle,h1)})
        {
            var f=new Shell(u,l/2+.06f,wide,.20f);mesh.Box(u,-1.2f,f.Z,wide,1.2f+top+.10f,.20f,stone.Lightened(.03f),Masonry);bool door=Abs(u)<.1f||Abs(u)>w1/2;if(Abs(u)<.1f){for(int i=0;i<5;i++)Ogive(f,0,0,-.03f,.98f-.13f*i,1.62f-.09f*i,i==4?new("47331f"):stone.Darkened(.04f+.06f*i),.02f+.013f*i,pale);Rose(f,2.62f,.46f);}
            else{if(door)for(int i=0;i<4;i++)Ogive(f,0,0,-.03f,.60f-.11f*i,1.16f-.08f*i,i==3?new("47331f"):stone.Darkened(.04f+.07f*i),.02f+.013f*i,pale);Tracery(f,0,0,door?1.46f:.90f,.34f,door?.80f:1.30f,stone);}
            Balustrade(f,top+.10f,pale,.16f);
        }
        void Rose(Shell f,float y,float r){var hub=On(f,0,0,y,.03f);for(int i=0;i<16;i++){float p=Tau*i/16,q=Tau*(i+1)/16;Vector3 A(float t,float k)=>hub+new Vector3(Cos(t)*r*k,Sin(t)*r*k,.01f);mesh.Face(A(p,1),A(q,1),A(0,0),A(0,0),Glass);mesh.Beam(A(p,1.05f),A(q,1.05f),.07f,pale);mesh.Beam(A(p,.2f),A(p,1),.026f,pale);}}
        foreach(var (u,top) in new[]{(-w2/2,h1),(-w1/2,h2),(-nave/2,h3),(nave/2,h3),(w1/2,h2),(w2/2,h1)}){mesh.Box(u,-1.2f,l/2+.12f,.24f,1.2f+top+.18f,.36f,pale,Masonry);for(int k=0;k<3;k++)Panel(new(u,l/2+.12f,.24f,.36f),0,0,.35f+k*top*.30f,.13f,top*.22f,.014f,stone.Darkened(.16f));Pinnacle(u,top+.16f,l/2+.14f,.085f,1.15f,pale);}
        foreach(int q in new[]{-1,1}){var f=new Shell(q*(w2/2+ring/2),l/2+.03f,ring,.14f);Tracery(f,0,0,.50f,.26f,.80f,stone);mesh.Box(q*w3/2,-1.2f,l/2+.02f,.26f,1.2f+h0+.2f,.26f,pale,Masonry);Pinnacle(q*w3/2,h0+.18f,l/2+.02f,.07f,.80f,pale);}
        // Royal chapel: a round choir under a coffered dome with a lantern.
        var royal=new Shell(0,-l/2-.55f,2.30f,1.35f);mesh.Box(0,-1.2f,royal.Z,royal.W,1.2f+2.35f,royal.D,pale,Masonry);mesh.Lathe(new(0,-1.2f,-l/2-1.15f),pale,Masonry,18,new(.92f,0),new(.92f,1.2f+2.35f),new(1.0f,3.60f),new(1.0f,3.70f));for(int i=1;i<8;i++){float a=PI*i/8;var p=new Vector3(.92f*Cos(a),0,-l/2-1.15f-.92f*Sin(a));mesh.Box(p.X,-1f,p.Z,.12f,3.3f,.12f,stone.Lightened(.10f),Masonry);}
        for(int side=1;side<4;side++)foreach(float y in new[]{.45f,1.45f})Aedicule(royal,side,side==1?.9f:0,y,.24f,.48f,y>1);Balustrade(royal,2.35f,pale,.18f);mesh.Lathe(new(0,2.30f,-l/2-.72f),pale,Masonry,20,new(1.0f,0),new(1.0f,.50f),new(1.08f,.55f),new(1.08f,.62f));for(int i=0;i<10;i++){float a=Tau*(i+.5f)/10;mesh.Box(Cos(a),2.42f,-l/2-.72f+Sin(a),.13f,.26f,.13f,Glass);}Ribbed(new(0,2.92f,-l/2-.72f),1.0f,.86f,pale);
        // Great sacristy with its lantern and the oval chapter house at the south-east corner.
        var sac=new Shell(w3/2+.62f,-l/2+1.35f,1.62f,1.72f);mesh.Box(sac.X,-1.2f,sac.Z,sac.W,1.2f+1.95f,sac.D,pale,Masonry);for(int side=0;side<4;side++){foreach(int q in new[]{-1,1})Aedicule(sac,side,q*.40f,.85f,.24f,.50f,q>0);for(int i=0;i<4;i++)Panel(sac,side,(i/3f-.5f)*(sac.W-.14f),0,.11f,1.92f,.03f,stone.Lightened(.10f),Masonry);}Balustrade(sac,1.95f,pale,.18f);foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})Pinnacle(sac.X+i*.78f,1.95f,sac.Z+j*.82f,.06f,.60f,pale);mesh.Lathe(new(sac.X,1.90f,sac.Z),pale,Masonry,18,new(.72f,0),new(.72f,.34f),new(.78f,.38f));Ribbed(new(sac.X,2.26f,sac.Z),.73f,.60f,pale);
        var hall=new Shell(w3/2+.52f,-l/2-.30f,1.42f,1.30f);mesh.Box(hall.X,-1.2f,hall.Z,hall.W,1.2f+1.50f,hall.D,pale,Masonry);for(int side=0;side<4;side++)Aedicule(hall,side,0,.70f,.24f,.42f,false);Balustrade(hall,1.50f,pale,.15f);mesh.Dome(new(hall.X,1.52f,hall.Z),.58f,.42f,stone,Masonry,16,5);mesh.Lathe(new(hall.X,1.9f,hall.Z),pale,Masonry,8,new(.12f,0),new(.11f,.20f),new(.15f,.22f),new(.01f,.34f));
        void Ribbed(Vector3 p,float r,float rise,Color c){mesh.Dome(p,r,rise,c.Darkened(.05f),Masonry,20,7);for(int i=0;i<10;i++)for(int k=0;k<5;k++){float a=Tau*i/10,u=PI/2*k/5,v=PI/2*(k+1)/5;Vector3 C(float t)=>p+new Vector3(Cos(a)*Cos(t)*r*1.01f,Sin(t)*rise*1.01f,Sin(a)*Cos(t)*r*1.01f);mesh.Beam(C(u),C(v),.045f,c.Lightened(.06f));}mesh.Lathe(p+Vector3.Up*(rise-.03f),c,Masonry,8,new(r*.22f,0),new(r*.20f,.28f*r+.06f),new(r*.27f,.30f*r+.07f),new(r*.24f,.38f*r+.07f),new(.02f,.62f*r+.07f));Finial(p+Vector3.Up*(rise+.58f*r+.03f),.30f,false);}
        // Marble pillars and chains round the steps.
        for(float v=-l/2-.1f;v<l/2+.6f;v+=.62f)foreach(int q in new[]{1}){float u=q*(w3/2+(v<-l/2+2.4f?1.72f:.62f));mesh.Lathe(new(u,-.3f,v),Marble,Masonry,6,new(.055f,0),new(.045f,.72f),new(.07f,.78f));}for(float u=-w3/2-.3f;u<w3/2+.6f;u+=.62f)mesh.Lathe(new(u,-.3f,l/2+.78f),Marble,Masonry,6,new(.055f,0),new(.045f,.72f),new(.07f,.78f));
        Stamp(mask,new(x,z),6,2);
    }
    // Court of the ablutions: orange trees in rows round a Visigothic basin, embattled walls, the gate of pardon to the north.
    private void OrangeCourt(float x,float z,float yaw,float w,float d)
    {
        var brick=new Color("b4977b");var lime=new Color("ccbc9e");Vector2 At(float u,float v)=>new(x+u*Cos(yaw)+v*Sin(yaw),z-u*Sin(yaw)+v*Cos(yaw));mesh.At(Surface(x,z),yaw);
        mesh.Face(new(-w/2,.05f,d/2),new(w/2,.05f,d/2),new(w/2,.05f,-d/2),new(-w/2,.05f,-d/2),new("b48a64"),Paving);
        void Side(float u,float v,float len,bool along,bool gate)
        {
            const float t=.62f,h=1.22f;var s=along?new Shell(u,v,len,t):new Shell(u,v,t,len);mesh.Box(u,-1.2f,v,s.W,1.2f+h,s.D,lime,Plaster);int outside=along?(v<0?1:0):(u<0?3:2),inside=along?(v<0?0:1):(u<0?2:3);int n=(int)(len/.62f);
            for(int i=0;i<n;i++){float a=((i+.5f)/n-.5f)*len;Arch(s,inside,a,-.02f,.40f,.88f,Opened,.02f,brick);Panel(s,outside,a,.30f,.05f,.40f,.014f,Dark);}for(int i=0;i<=n;i++){var p=On(s,outside,(i/(float)n-.5f)*(len-.1f),0,.05f);mesh.Box(p.X,-1f,p.Z,.17f,1f+h,.17f,brick,Brick);}SteppedMerlons(s,h,.17f,lime.Lightened(.04f),Plaster);
        }
        Side(0,-d/2+.31f,w,true,false);Side(0,d/2-.31f,w,true,false);Side(-w/2+.31f,0,d-1.24f,false,true);
        var g=new Shell(-w/2+.20f,.2f,.95f,1.15f);mesh.Box(g.X,-1.2f,g.Z,g.W,1.2f+1.85f,g.D,lime.Lightened(.04f),Plaster);foreach(int side in new[]{2,3}){Panel(g,side,0,.0f,.92f,1.32f,.02f,brick,Brick);Arch(g,side,0,-.03f,.60f,1.12f,new("3b2a1e"),.03f,Whiting);Panel(g,side,0,1.38f,.62f,.26f,.03f,new("c6b599"),Masonry);}SteppedMerlons(g,1.85f,.15f,lime,Plaster);var bell=new Shell(g.X,g.Z,.18f,.62f);mesh.Box(bell.X,1.85f,bell.Z,.18f,.62f,.62f,lime,Plaster);foreach(int side in new[]{2,3})Arch(bell,side,0,1.92f,.26f,.42f,Opened,.02f,brick);
        mesh.Lathe(new(.35f,0,0),Marble,Masonry,8,new(.42f,0),new(.42f,.20f),new(.36f,.20f),new(.35f,.10f));mesh.Lathe(new(.35f,.08f,0),Marble,Masonry,10,new(.06f,0),new(.05f,.30f),new(.22f,.42f),new(.19f,.40f),new(.03f,.36f),new(.03f,.52f),new(.01f,.60f));
        for(float u=-w/2+1.2f;u<w/2-.3f;u+=.62f)for(float v=-d/2+1.05f;v<d/2-.95f;v+=.62f){if(new Vector2(u-.35f,v).Length()<.62f)continue;var p=At(u,v);Plant(Orchard,p.X,p.Y,R(.62f,.78f));}for(int i=0;i<18;i++){var p=At(R(-w/2+1,w/2-.4f),R(-d/2+.9f,d/2-.9f));Person(p.X,p.Y);}Stamp(mask,new(x,z),3,2);
    }

    // Parish church of the reconquest: brick walls, a stone porch with a wide pointed door, roofs of tile stepping down to the
    // aisles and the old minaret kept as a bell tower. Kind 0 minaret, 1 tower with a spire of glazed tile, 2 bell wall.
    private void MudejarChurch(float x,float z,float yaw,float k,int kind,Color wall)
    {
        mesh.At(Surface(x,z),yaw);float w=1.20f*k,a=.62f*k,l=3.0f*k,h=1.75f*k,low=.98f*k;var brick=new Color("b98660");var roof=Pick(MoorTile,.06f);bool plain=R()<.45f;int skin=plain?Brick:Plaster;if(plain)wall=brick;var nave=new Shell(0,0,w,l);
        mesh.Box(0,-1.4f,0,w+2*a+.08f,1.50f,l+.08f,SandstoneOld,Masonry);mesh.Box(0,-1,0,w,1+h,l,wall,skin);GableRoof(nave,h,.56f,.09f,roof,wall,skin,true,verge:0);
        foreach(int q in new[]{-1,1})
        {
            float xo=q*(w/2+a),xi=q*w/2,y1=low+.26f*k,e=l/2-.05f;mesh.Box(q*(w/2+a/2),-1,0,a,1+low,e*2,wall,skin);if(q>0)mesh.Face(new(xo+.08f,low-.02f,e),new(xo+.08f,low-.02f,-e),new(xi,y1,-e),new(xi,y1,e),roof,Tile);else mesh.Face(new(xo-.08f,low-.02f,-e),new(xo-.08f,low-.02f,e),new(xi,y1,e),new(xi,y1,-e),roof,Tile);
            var side=new Shell(q*(w/2+a/2),0,a,e*2);int f=q>0?2:3;for(int i=0;i<5;i++){float u=((i+.5f)/5-.5f)*l*.90f;Ogive(nave,f,u,y1+.06f*k,.17f*k,h-y1-.14f*k,Glass,.018f,brick.Lightened(.10f));if(i%2==1)Ogive(side,f,u,low*.42f,.15f*k,low*.44f,Glass,.018f,brick.Lightened(.10f));}for(int i=0;i<=5;i++){var p=On(side,f,(i/5f-.5f)*e*2,0,.05f);mesh.Box(p.X,-1,p.Z,.15f*k,1+low*.92f,.15f*k,brick,Brick);}
            Tracery(new(q*(w/2+a/2),0,a,e*2),0,0,low*.44f,.17f*k,low*.36f,Sandstone);
        }
        // Choir of stone with merlons.
        mesh.Lathe(new(0,-1.2f,-l/2),SandstoneOld,Masonry,10,new(w*.52f,0),new(w*.50f,1.2f+h*.94f),new(w*.55f,1.2f+h*.98f));for(int i=0;i<=6;i++){float t=PI*i/6;mesh.Box(w*.52f*Cos(t),h*.98f,-l/2-w*.52f*Sin(t),.12f*k,.16f*k,.12f*k,SandstoneOld,Masonry);if(i<6){float g=PI*(i+.5f)/6;mesh.Box(w*.49f*Cos(g),h*.34f,-l/2-w*.49f*Sin(g),.11f*k,h*.44f,.11f*k,Glass);}}mesh.Lathe(new(0,h*.94f,-l/2),roof,Tile,10,new(w*.46f,0),new(.02f,.30f*k));
        // Porch.
        var porch=new Shell(0,l/2+.10f*k,w*.92f,.28f*k);mesh.Box(0,-1.2f,porch.Z,porch.W,1.2f+h*.72f,porch.D,Sandstone,Masonry);for(int i=0;i<5;i++)Ogive(porch,0,0,-.03f,(.74f-.10f*i)*k,(1.06f-.07f*i)*k,i==4?new("47331f"):SandstoneOld.Darkened(.05f*i),.016f+.012f*i,Sandstone.Lightened(.06f));Ledge(porch,0,0,h*.70f,porch.W+.08f,.07f*k,.10f,Sandstone.Lightened(.05f),Masonry);for(int i=0;i<9;i++){var p=On(porch,0,(i/8f-.5f)*porch.W*.9f,h*.645f,.03f);mesh.Box(p.X,p.Y,p.Z,.045f*k,.06f*k,.07f,SandstoneOld);}
        var hub=On(nave,0,0,h*.98f,.03f);float r=.22f*k;for(int i=0;i<10;i++){float p=Tau*i/10,q=Tau*(i+1)/10;Vector3 A(float t,float m)=>hub+new Vector3(Cos(t)*r*m,Sin(t)*r*m,0);mesh.Face(A(p,1),A(q,1),A(0,0),A(0,0),Glass);mesh.Beam(A(p,1.06f),A(q,1.06f),.045f,Sandstone);}
        float tw=(kind==2?.0f:.66f)*k,tx=-(w/2+a-tw*.30f),tz=l/2-tw*.35f;
        if(kind==2){var s=new Shell(w*.44f,l*.34f,.72f*k,.18f*k);mesh.Box(s.X,h*.8f,s.Z,s.W,h*.60f,s.D,wall,skin);foreach(int q in new[]{0,1}){foreach(int i in new[]{-1,1})Arch(s,q,i*.17f*k,h*1.05f,.18f*k,.30f*k,Opened,.015f,brick.Lightened(.1f));}var t=new Shell(s.X,s.Z,.34f*k,.18f*k);mesh.Box(t.X,h*1.4f,t.Z,t.W,.32f*k,t.D,wall,skin);Arch(t,0,0,h*1.42f,.14f*k,.22f*k,Opened,.015f,brick.Lightened(.1f));GableRoof(t,h*1.4f+.32f*k,.7f,.04f,roof,wall,skin,true,verge:.02f);}
        else
        {
            float up=h*1.42f,bell=.62f*k;var s=new Shell(tx,tz,tw,tw);mesh.Box(tx,-1.2f,tz,tw,1.2f+up,tw,brick.Lightened(.04f),Brick);for(int side=0;side<4;side++){Ajimez(s,side,0,up*.40f,.26f*k,.36f*k,brick.Lightened(.14f));Sebka(s,side,0,up*.66f,tw*.72f,up*.26f,brick,.13f*k);}
            Course(s,up-.03f,.06f,.06f,brick.Lightened(.16f),Brick);var b=new Shell(tx,tz,tw*.92f,tw*.92f);mesh.Box(tx,up,tz,b.W,bell,b.D,wall.Lightened(.02f),skin);for(int side=0;side<4;side++)foreach(int q in new[]{-1,1})Arch(b,side,q*tw*.22f,up+.08f*k,tw*.26f,bell*.74f,Opened,.018f,brick.Lightened(.14f));Course(b,up+bell-.03f,.05f,.06f,brick.Lightened(.16f),Brick);
            if(kind==0){SteppedMerlons(b,up+bell,.12f*k,brick.Lightened(.05f),Brick);Square(new(tx,up+bell,tz),roof,Tile,new(tw*.34f,0),new(tw*.30f,.06f),new(.02f,.30f*k));}
            else{var tone=R()<.5f?new Color("4b7d94"):new Color("5f8a70");foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})Pinnacle(tx+i*tw*.42f,up+bell,tz+j*tw*.42f,.030f*k,.26f*k,Whiting);mesh.Lathe(new(tx,up+bell,tz),tone,Faience,8,new(tw*.44f,0),new(tw*.36f,.12f*k),new(.02f,.86f*k));Finial(new(tx,up+bell+.80f*k,tz),.30f*k,false);}
        }
        Stamp(mask,new(x,z),l*.9f,2);
    }

    // Convent: church, a cloister at its flank and ranges of cells.
    private void SevilleConvent(float x,float z,float yaw,float k,int kind,int hand,bool roman=false)
    {
        var roof=Pick(MoorTile,.06f);if(roman)LisbonChurch(x,z,yaw,k,kind==2?0:1,Whiting,roof,false,true);else MudejarChurch(x,z,yaw,k,kind,Pick(Cal,.04f));FriarsCourt(x,z,yaw,k*(roman?1:1.10f),Whiting,roof,hand);
    }

    // Exchange of the Indies merchants: one square block of brick and stone round a court, obelisks at the corners.
    private void Lonja(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);const float w=3.7f,t=.98f,each=1.12f;var brick=new Color("ad6a4c");var stone=new Color("c4b69a");var s=new Shell(0,0,w,w);float h=2*each,i0=w/2-t;
        for(int k=0;k<3;k++)mesh.Box(0,-1.4f,0,w+.90f-.22f*k,1.46f+.07f*k,w+.90f-.22f*k,stone.Darkened(.10f-.03f*k),Masonry);
        foreach(int q in new[]{-1,1}){mesh.Box(0,0,q*(w/2-t/2),w,h,t,brick,Brick);mesh.Box(q*(w/2-t/2),0,0,t,h,i0*2,brick,Brick);mesh.Box(0,h,q*(w/2-t/2),w-.1f,.04f,t-.1f,new("b88a68"),Paving);mesh.Box(q*(w/2-t/2),h,0,t-.1f,.04f,i0*2,new("b88a68"),Paving);}
        mesh.Face(new(-i0,.2f,i0),new(i0,.2f,i0),new(i0,.2f,-i0),new(-i0,.2f,-i0),new("d8cdb8"),Paving);
        for(int side=0;side<4;side++)
        {
            const int n=11;for(int i=0;i<=n;i++)for(int f=0;f<2;f++)Panel(s,side,(i/(float)n-.5f)*(w-.12f),.18f+f*each,.10f,each-.24f,.030f,stone,Masonry);
            for(int i=0;i<n;i++)for(int f=0;f<2;f++){float u=((i+.5f)/n-.5f)*(w-.12f);if(f==0&&i is 1 or 5 or 9&&f==0){Panel(s,side,u,.16f,.24f,.72f,.024f,stone,Masonry);Pane(s,side,u,.16f,.17f,.64f,.034f,2,new("4f3a29"));Ledge(s,side,u,.90f,.30f,.05f,.07f,stone);continue;}Panel(s,side,u,.40f+f*each,.21f,.48f,.018f,stone,Masonry);Pane(s,side,u,.43f+f*each,.14f,.42f,.030f,0,stone);if(f==1)Ledge(s,side,u,.94f+f*each,.24f,.035f,.05f,stone);}
        }
        Course(s,each-.06f,.10f,.07f,stone,Masonry);Course(s,h-.10f,.13f,.11f,stone.Lightened(.05f),Masonry);Balustrade(s,h+.03f,stone,.20f);
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){var p=new Vector3(i*(w/2-.10f),h,j*(w/2-.10f));mesh.Box(p.X,h,p.Z,.26f,.34f,.26f,stone,Masonry);Square(p+Vector3.Up*.34f,stone.Lightened(.05f),Masonry,new(.10f,0),new(.03f,.72f),new(.01f,.76f));mesh.Lathe(p+Vector3.Up*1.08f,stone,Masonry,8,new(.03f,0),new(.06f,.06f),new(.02f,.13f));}
        // Court of two orders.
        foreach(int side in new[]{0,1,2,3}){var c=new Shell(0,0,i0*2,i0*2);int opposite=side switch{0=>1,1=>0,2=>3,_=>2};for(int f=0;f<2;f++){for(int i=0;i<4;i++){float u=((i+.5f)/4-.5f)*i0*2*.94f;var p=On(c,side,u,.24f+f*each,-.012f);Vector3 al=On(c,side,1,0,0)-On(c,side,0,0,0);mesh.Face(p-al*.15f,p+al*.15f,p+al*.15f+Vector3.Up*.70f,p-al*.15f+Vector3.Up*.70f,Opened);}for(int i=0;i<=4;i++){var p=On(c,side,(i/4f-.5f)*i0*1.92f,.2f+f*each,-.04f);mesh.Box(p.X,p.Y,p.Z,.09f,each-.12f,.09f,stone,Masonry);}var e=On(c,side,0,(f+1)*each-.05f,-.04f);mesh.Box(e.X,e.Y,e.Z,side<2?i0*2:.10f,.10f,side<2?.10f:i0*2,stone.Lightened(.05f),Masonry);}}
        mesh.Lathe(new(0,.2f,0),Marble,Masonry,8,new(.24f,0),new(.24f,.18f),new(.18f,.18f),new(.17f,.10f));mesh.Lathe(new(0,.3f,0),Marble,Masonry,6,new(.03f,0),new(.03f,.26f),new(.12f,.32f),new(.01f,.40f));
        Vector2 At(float u,float v)=>new(x+u*Cos(yaw)+v*Sin(yaw),z-u*Sin(yaw)+v*Cos(yaw));for(int i=0;i<26;i++){float a=R(0,Tau),r=R(2.5f,3.0f);var p=At(r*Cos(a),r*Sin(a));Person(p.X,p.Y);}Stamp(mask,new(x,z),3.4f,2);
    }

    // Tower of Gold at the water: twelve sides of tapia and stone, merlons, a smaller body above. The chain across the river began here.
    private void TorreDelOro(float x,float z)
    {
        mesh.At(Surface(x,z),PI/12);var stone=new Color("c6b494");var pale=new Color("d1c4a7");const float r=1.10f,h=3.15f;
        mesh.Lathe(new(0,-2.4f,0),SandstoneOld,Masonry,12,new(r*1.24f,0),new(r*1.14f,2.5f),new(r*1.02f,2.62f));mesh.Lathe(new(0,0,0),stone,Plaster,12,new(r,0),new(r,h),new(r*1.05f,h+.03f),new(r*1.05f,h+.12f),new(.1f,h+.12f));
        for(int i=0;i<12;i++)
        {
            float a=Tau*i/12,m=Tau*(i+.5f)/12,face=r*Cos(PI/12);Vector3 E(float t,float y,float k)=>new(k*Cos(t),y,k*Sin(t));mesh.Beam(E(a,0,r),E(a,h,r),.11f,pale);
            foreach(float y in new[]{.75f,1.62f,2.40f})mesh.Beam(E(a,y,r*1.005f),E(a+Tau/12,y,r*1.005f),.05f,pale);foreach(float y in new[]{1.02f,1.90f}){var p=E(m,y,face);mesh.Box(p.X,y,p.Z,.11f,.30f,.11f,Opened);}
            for(int k=0;k<2;k++){var p=E(a+Tau/12*(k+.5f)/2,h+.12f,r*.98f);mesh.Box(p.X,p.Y,p.Z,.15f,.20f,.15f,stone,Plaster);mesh.Lathe(p+Vector3.Up*.20f,pale,Plaster,4,new(.10f,0),new(.01f,.11f));}
        }
        const float r2=.56f,h2=1.20f;mesh.Lathe(new(0,h+.12f,0),pale,Plaster,12,new(r2,0),new(r2,h2),new(r2*1.08f,h2+.04f),new(r2*1.08f,h2+.12f),new(.05f,h2+.12f));
        for(int i=0;i<12;i++){float a=Tau*i/12,m=Tau*(i+.5f)/12;var p=new Vector3(r2*.965f*Cos(m),h+.40f,r2*.965f*Sin(m));mesh.Box(p.X,p.Y,p.Z,.15f,.46f,.15f,i%2==0?Opened:stone.Darkened(.2f));mesh.Beam(new(r2*Cos(a),h+.12f,r2*Sin(a)),new(r2*Cos(a),h+.12f+h2,r2*Sin(a)),.06f,Whiting);var c=new Vector3(r2*.98f*Cos(a),h+.24f+h2,r2*.98f*Sin(a));mesh.Box(c.X,c.Y,c.Z,.11f,.14f,.11f,pale,Plaster);mesh.Lathe(c+Vector3.Up*.14f,pale,Plaster,4,new(.075f,0),new(.01f,.09f));}
        // Band of green and white tile under the upper cornice.
        for(int i=0;i<24;i++){float a=Tau*i/24,b=Tau*(i+1)/24;float k=r2*1.01f;mesh.Face(new(k*Cos(b),h+1.02f,k*Sin(b)),new(k*Cos(a),h+1.02f,k*Sin(a)),new(k*Cos(a),h+1.14f,k*Sin(a)),new(k*Cos(b),h+1.14f,k*Sin(b)),i%2==0?new("4c8a72"):new("e4dcc6"));}
        Banner(0,h+h2+.24f,0,1.2f,new("e6dcc4"));mesh.Lathe(new(0,h+h2+.24f,0),stone,Plaster,8,new(.16f,0),new(.14f,.20f),new(.02f,.30f));Stamp(mask,new(x,z),2.2f,2);
    }
    private void TorreDeLaPlata(float x,float z)
    {
        mesh.At(Surface(x,z),PI/8);var tapia=new Color("bdaa88");const float r=.78f,h=2.25f;mesh.Lathe(new(0,-1.6f,0),tapia,Rubble,8,new(r*1.10f,0),new(r,1.7f),new(r,1.6f+h),new(r*1.05f,1.63f+h),new(r*1.05f,1.72f+h),new(.05f,1.72f+h));for(int i=0;i<8;i++){float a=Tau*i/8,m=Tau*(i+.5f)/8;mesh.Beam(new(r*Cos(a),0,r*Sin(a)),new(r*Cos(a),h,r*Sin(a)),.08f,Sandstone);mesh.Box(r*.93f*Cos(m),1.32f,r*.93f*Sin(m),.12f,.36f,.12f,Opened);for(int k=0;k<2;k++){float t=a+Tau/8*(k+.5f)/2;mesh.Box(r*.97f*Cos(t),h+.12f,r*.97f*Sin(t),.14f,.20f,.14f,tapia.Lightened(.05f),Rubble);}}
    }

    // Royal dockyard: long vaulted halls of brick side by side, open to the strand under pointed arches.
    private void Atarazanas(float x,float z,float yaw,int halls,float wide,float deep)
    {
        mesh.At(Surface(x,z),yaw);var brick=new Color("b3805c");var roof=new Color("a1664c");const float h=1.18f;float total=halls*wide;mesh.Box(0,-1.3f,0,total+.1f,1.36f,deep+.1f,SandstoneOld,Masonry);
        for(int i=0;i<halls;i++)
        {
            float u=(i+.5f)*wide-total/2;var tone=brick.Darkened(R(-.03f,.07f));var s=new Shell(u,0,wide-.02f,deep);mesh.Box(u,0,-.10f,wide-.02f,h,deep-.20f,tone,Brick);var f=new Shell(u,0,wide-.02f,deep);foreach(int q in new[]{-1,1})mesh.Box(u+q*(wide/2-.06f),0,deep/2-.10f,.13f,h,.20f,tone,Brick);mesh.Box(u,h-.18f,deep/2-.10f,wide,.18f,.20f,tone,Brick);
            Ogive(new(u,-.10f,wide,deep-.20f),0,0,-.02f,wide*.72f,h*.90f,new("2b241d"),.012f);Ogive(f,0,0,-.02f,wide*.70f,h*.90f,new("2b241d"),.004f,tone.Lightened(.16f));GableRoof(new(u,0,wide,deep),h,.58f,.02f,roof.Darkened(R(-.04f,.08f)),tone,Brick,true,verge:.05f);if(i%2==0)Pane(f,0,0,h+.04f,.10f,.10f,.02f,3,Dark);
            if(R()<.6f){var c=mesh.World(new(u,0,deep/2+.36f));if(R()<.5f)Person(c.X,c.Z);else for(int k=0;k<3;k++)mesh.Lathe(new(u+R(-.2f,.2f),-.06f,deep/2+R(.2f,.5f)),new("8a6a46"),0,8,new(.08f,0),new(.10f,.09f),new(.08f,.19f),new(.01f,.19f));}
        }
        Stamp(mask,new(x,z),total*.5f,2);
    }

    // Bridge of boats to Triana: a causeway of planks on moored hulls, chained to stone landings.
    private void BoatBridge(float x,float z0,float z1,float top)
    {
        const float wide=1.02f;var plank=new Color("8f7452");var tar=new Color("3a2c22");
        int n=(int)Round((z1-z0)/1.12f);float step=(z1-z0)/n;
        for(int i=0;i<n;i++)
        {
            // Hull lying up and down the river, nose to the stream at -x.
            float z=z0+(i+.5f)*step;mesh.At(new(x+R(-.12f,.12f),0,z),0);const float len=1.55f,beam=.40f;
            Vector3 H(float u,int q,float y){float b=beam*Pow(Max(.02f,1-Pow(Abs(u),2.4f)),.6f)*(.72f+.28f*Mathf.Clamp((y+.3f)/.6f,0,1));return new(u*len,y+.16f*Pow(Abs(u),3),q*b);}
            for(int k=0;k<12;k++){float a=-1+k/6f,b=-1+(k+1)/6f;foreach(int q in new[]{-1,1}){mesh.Face(H(a,q,-.35f),H(b,q,-.35f),H(b,q,.34f),H(a,q,.34f),tar.Lightened(.05f*(k%2)));mesh.Beam(H(a,q,.34f),H(b,q,.34f),.055f,plank.Darkened(.15f));}mesh.Face(H(a,-1,.10f),H(b,-1,.10f),H(b,1,.10f),H(a,1,.10f),new("5b4732"));}
            foreach(float u in new[]{-.42f,0,.42f})mesh.Box(u,.30f,0,.10f,top-.36f,beam*1.5f,plank.Darkened(.2f));mesh.Beam(new(-len*.98f,.42f,0),new(-len*1.7f,-.1f,.1f),.025f,tar);
        }
        mesh.At(new(x,0,(z0+z1)/2),0);float d=z1-z0+1.5f;foreach(float u in new[]{-.40f,0,.40f})mesh.Box(u,top-.12f,0,.11f,.08f,d,plank.Darkened(.25f));int boards=(int)(d/.17f);for(int i=0;i<boards;i++)mesh.Box(0,top-.05f,((i+.5f)/boards-.5f)*d,wide,.05f,.150f,plank.Darkened(R(0,.16f)));
        foreach(int q in new[]{-1,1}){int posts=(int)(d/.55f);for(int i=0;i<=posts;i++)mesh.Box(q*(wide/2-.03f),top,(i/(float)posts-.5f)*d,.055f,.34f,.055f,plank.Darkened(.2f));foreach(float y in new[]{.18f,.33f})mesh.Beam(new(q*(wide/2-.03f),top+y,-d/2),new(q*(wide/2-.03f),top+y,d/2),.035f,plank.Darkened(.1f));
            // Landings.
            foreach(int e in new[]{-1,1}){mesh.Box(q*.70f,-1.4f,e*(d/2+.05f),.36f,1.4f+top+.44f,.62f,Sandstone,Masonry);mesh.Lathe(new(q*.70f,top+.44f,e*(d/2+.05f)),Sandstone,Masonry,8,new(.16f,0),new(.18f,.08f),new(.02f,.24f));}}
        foreach(int e in new[]{-1,1})mesh.Box(0,-1.4f,e*(d/2+.35f),1.3f,1.36f+top,1.2f,SandstoneOld,Masonry);
    }

    // Castle of Saint George at the head of the bridge, house and prison of the Inquisition.
    private void SanJorge(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);var tapia=new Color("b39d7d");const float w=6.6f,d=3.6f,h=1.35f;
        foreach(int q in new[]{-1,1}){var a=new Shell(0,q*d/2,w,.42f);mesh.Box(0,-1.8f,a.Z,w,1.8f+h,.42f,tapia,Rubble);SteppedMerlons(a,h,.17f,tapia.Lightened(.05f),Rubble);var b=new Shell(q*w/2,0,.42f,d);mesh.Box(b.X,-1.8f,0,.42f,1.8f+h,d,tapia,Rubble);SteppedMerlons(b,h,.17f,tapia.Lightened(.05f),Rubble);}
        for(int i=0;i<4;i++)foreach(int q in new[]{-1,1}){float u=(i/3f-.5f)*w,t=i is 1 or 2?.74f:.92f,up=i is 1 or 2?1.95f:2.35f;var s=new Shell(u,q*d/2,t,t);mesh.Box(u,-1.9f,s.Z,t,1.9f+up,t,tapia.Lightened(R(-.04f,.05f)),Rubble);Course(s,up-.03f,.05f,.05f,Sandstone,Masonry);SteppedMerlons(s,up,.17f,tapia.Lightened(.05f),Rubble);for(int side=0;side<4;side++)Panel(s,side,0,up*.60f,.08f,.30f,.02f,Dark);if(i==0&&q<0)HipRoof(s with{W=t-.2f,D=t-.2f},up+.05f,.7f,.02f,new("a1664c"));}
        // Gate to the bridge, church and the cells inside.
        var g=new Shell(0,-d/2-.10f,.95f,.62f);mesh.Box(0,-1.8f,g.Z,.95f,1.8f+1.75f,.62f,Sandstone,Masonry);Arch(g,1,0,-.04f,.52f,1.02f,new("3b2a1e"),.03f,Sandstone.Lightened(.08f));Panel(g,1,0,1.16f,.34f,.36f,.03f,Whiting);Panel(g,1,0,1.22f,.05f,.24f,.045f,new("4d6a3a"));Panel(g,1,0,1.35f,.18f,.05f,.045f,new("4d6a3a"));SteppedMerlons(g,1.75f,.15f,Sandstone,Masonry);
        var roof=new Color("a9694a");foreach(var (u,v,a,b,t) in new[]{(-1.9f,.2f,1.9f,.92f,1.35f),(1.9f,-.9f,2.0f,.80f,1.45f),(2.3f,.7f,.90f,1.5f,1.35f)}){var s=new Shell(u,v,a,b);mesh.Box(u,-.6f,v,a,.6f+t,b,Whiting,Plaster);for(int side=0;side<4;side++)Row(s,side,side<2?4:2,.72f,.13f,.26f,Sandstone,null,0);HipRoof(s,t,.45f,.09f,roof);}
        var c=mesh.World(new(.15f,0,.35f));MudejarChurch(c.X,c.Z,yaw+PI/2,.62f,2,Whiting);Stamp(mask,new(x,z),4,2);
    }

    // Town hall in the silversmiths' manner: a low rich front of pilasters, medallions and garlands to the square.
    private void Cabildo(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);const float w=4.4f,d=1.7f,each=1.05f;var stone=new Color("c2b498");var s=new Shell(0,0,w,d);float h=2*each;mesh.Box(0,-1.3f,0,w,1.3f+h,d,stone,Masonry);const int n=8;
        for(int f=0;f<2;f++)foreach(int side in new[]{0,1})
        {
            for(int i=0;i<=n;i++){float u=(i/(float)n-.5f)*(w-.16f);Panel(s,side,u,.04f+f*each,.13f,each-.14f,.040f,stone.Lightened(.07f),Masonry);for(int k=0;k<4;k++){var p=On(s,side,u,.20f+f*each+k*.18f,.045f);mesh.Box(p.X,p.Y,p.Z,.06f,.07f,.05f,k%2==0?stone.Darkened(.18f):stone.Lightened(.14f));}var c=On(s,side,u,(f+1)*each-.16f,.05f);mesh.Box(c.X,c.Y,c.Z,.18f,.07f,.09f,stone.Lightened(.10f));}
            for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*(w-.16f);if(f==0&&i is 2 or 5&&f==0){Arch(s,side,u,-.03f,.32f,.78f,new("463022"),.03f,stone.Lightened(.1f));continue;}Aedicule(s,side,u,.24f+f*each,.22f,.46f,(i+f)%2==0);var m=On(s,side,u,.82f+f*each,.03f);mesh.Lathe(m-Vector3.Up*.05f,stone.Darkened(.12f),Masonry,8,new(.02f,0),new(.075f,.05f),new(.02f,.10f));}
        }
        for(int side=2;side<4;side++)for(int f=0;f<2;f++)foreach(int q in new[]{-1,1})Aedicule(s,side,q*.40f,.24f+f*each,.22f,.46f,f==0);Course(s,each-.07f,.09f,.08f,stone.Lightened(.08f),Masonry);Course(s,h-.08f,.12f,.11f,stone.Lightened(.10f),Masonry);Balustrade(s,h+.04f,stone.Lightened(.06f),.18f);for(int i=0;i<=n;i+=2)foreach(int q in new[]{-1,1})Pinnacle((i/(float)n-.5f)*(w-.10f),h+.04f,q*(d/2-.05f),.040f,.46f,stone.Lightened(.08f));HipRoof(new(0,0,w-.5f,d-.5f),h+.05f,.34f,0,new("a9694a"));Stamp(mask,new(x,z),3,2);
    }

    // Alcazar: palaces of three kinds of masters behind one ring of walls, courts with pools, and gardens of palm and myrtle.
    private void RealAlcazar(float x,float z,float yaw)
    {
        Vector2 At(float u,float v)=>new(x+u*Cos(yaw)+v*Sin(yaw),z-u*Sin(yaw)+v*Cos(yaw));void Base(float u,float v){var p=At(u,v);mesh.At(Surface(p.X,p.Y),yaw);}
        var lime=new Color("d4c8ad");var roof=new Color("a9694a");var tapia=new Color("b8a280");
        void Range(float u,float v,float turn,float len,float deep,int floors,float each,Color wall,Color rim){var p=At(u,v);ArcadeRange(p.X,p.Y,yaw+turn,len,deep,floors,each,wall,rim,Plaster,roof);}
        // Court of the Maidens round its sunken garden.
        Range(-.2f,-1.75f,0,3.6f,1.05f,2,.86f,lime,Whiting);Range(-.2f,2.15f,PI,3.6f,1.05f,2,.86f,lime,Whiting);Range(-2.15f,.2f,PI/2,2.9f,1.05f,2,.86f,lime,Whiting);Range(1.75f,.2f,-PI/2,2.9f,1.05f,2,.86f,lime,Whiting);
        Base(-.2f,.2f);mesh.Box(0,.04f,0,2.6f,.03f,2.6f,new("cbc0ab"),Paving);mesh.Box(0,.08f,0,.44f,.02f,2.1f,new("4d7470"),Pool);foreach(int q in new[]{-1,1}){mesh.Box(q*.62f,.05f,0,.62f,.05f,1.9f,new("6b7c3e"),0);foreach(float v in new[]{-.6f,.05f,.7f}){var p=At(-.2f+q*.62f,.2f+v);Plant(Orchard,p.X,p.Y,R(.6f,.8f));}}
        // Hall of the Ambassadors under its cedar dome.
        Base(-2.75f,.2f);var amb=new Shell(0,0,1.45f,1.45f);mesh.Box(0,-1,0,1.45f,3.55f,1.45f,lime,Plaster);for(int side=0;side<4;side++)foreach(int q in new[]{-1,0,1})Ajimez(amb,side,q*.42f,2.0f,.24f,.32f,Whiting);SteppedMerlons(amb,2.55f,.15f,lime,Plaster);mesh.Lathe(new(0,2.55f,0),roof,Tile,8,new(.70f,0),new(.66f,.05f),new(.02f,.52f));Finial(new(0,3.02f,0),.34f,false);
        // Palace of King Peter: a wide carved front with a deep eave on the hunting court.
        Base(-.2f,3.55f);var front=new Shell(0,0,3.9f,1.0f);mesh.Box(0,-1,0,3.9f,1+1.72f,1.0f,lime,Plaster);foreach(int q in new[]{-1,1}){for(int i=0;i<3;i++)Arch(front,0,q*(.98f+i*.36f),.98f,.24f,.52f,Opened,.02f,Whiting);Panel(front,0,q*1.34f,.02f,1.0f,.70f,.02f,Sandstone,Masonry);Arch(front,0,q*1.34f,.10f,.28f,.52f,Opened,.03f,Whiting);}
        var portal=new Shell(0,.10f,1.30f,1.05f);mesh.Box(0,-1,portal.Z,1.30f,1+2.10f,1.05f,Sandstone,Masonry);Panel(portal,0,0,-.03f,.44f,.92f,.03f,new("5a3d26"));foreach(int q in new[]{-1,1})Arch(portal,0,q*.42f,.02f,.26f,.80f,Sandstone.Darkened(.2f),.02f,Whiting);for(int i=0;i<3;i++)Ajimez(portal,0,(i-1)*.40f,1.16f,.26f,.36f,Whiting);Panel(portal,0,0,1.62f,1.16f,.20f,.02f,new("41719a"),Faience);Sebka(portal,0,0,1.82f,1.16f,.20f,Sandstone,.12f);LeanTo(0,portal.Z+portal.D/2+.10f,1.75f,.56f,2.02f,2.24f,roof);for(int i=0;i<9;i++)mesh.Beam(new((i/8f-.5f)*1.6f,1.94f,portal.Z+portal.D/2),new((i/8f-.5f)*1.6f,2.03f,portal.Z+portal.D/2+.34f),.05f,new("6b4a2e"));HipRoof(front,1.72f,.42f,.12f,roof);HipRoof(new(0,-.2f,1.3f,.7f),2.10f,.42f,.10f,roof);
        // Gothic palace, the house of trade beside it.
        Base(3.75f,.6f);var gothic=new Shell(0,0,1.5f,3.4f);mesh.Box(0,-1,0,1.5f,2.95f,3.4f,Sandstone,Masonry);foreach(int side in new[]{2,3})for(int i=0;i<4;i++){Tracery(gothic,side,((i+.5f)/4-.5f)*3.2f,.55f,.40f,1.05f,Sandstone);}for(int i=0;i<=4;i++)foreach(int q in new[]{-1,1}){mesh.Box(q*.80f,-1,(i/4f-.5f)*3.3f,.18f,2.9f,.18f,Sandstone.Lightened(.05f),Masonry);Pinnacle(q*.80f,1.9f,(i/4f-.5f)*3.3f,.045f,.40f,Sandstone);}Balustrade(gothic,1.95f,Sandstone,.15f);HipRoof(gothic with{W=1.2f,D=3.1f},1.97f,.4f,0,roof);
        Range(-3.7f,3.0f,PI/2,3.0f,1.1f,2,.88f,new("cbb08b"),Whiting);
        // Ring of walls towards the square, with the Lion Gate.
        foreach(var (u,v,len,along) in new[]{(-.4f,5.15f,9.2f,true),(-5.0f,2.4f,5.6f,false)}){Base(u,v);var s=along?new Shell(0,0,len,.40f):new Shell(0,0,.40f,len);mesh.Box(0,-1.4f,0,s.W,1.4f+1.42f,s.D,tapia,Rubble);SteppedMerlons(s,1.42f,.17f,tapia.Lightened(.05f),Rubble);}
        foreach(var (u,v,t,up) in new[]{(-5.0f,5.15f,.95f,2.4f),(-2.5f,5.2f,.72f,2.0f),(2.0f,5.2f,.72f,2.0f),(4.2f,5.15f,.95f,2.5f),(-5.0f,1.8f,.76f,2.0f),(-5.0f,-.4f,.90f,2.3f)}){Base(u,v);var s=new Shell(0,0,t,t);mesh.Box(0,-1.5f,0,t,1.5f+up,t,tapia.Lightened(R(-.03f,.05f)),Rubble);Course(s,up-.3f,.05f,.04f,Sandstone,Masonry);SteppedMerlons(s,up,.17f,tapia.Lightened(.06f),Rubble);}
        Base(-.3f,5.2f);var lion=new Shell(0,0,1.25f,.72f);mesh.Box(0,-1.4f,0,1.25f,1.4f+1.90f,.72f,new("a9553b"),Plaster);Arch(lion,0,0,-.04f,.62f,1.10f,new("33271d"),.03f,Whiting);Panel(lion,0,0,1.24f,.40f,.34f,.03f,new("e4dcc6"));mesh.Beam(On(lion,0,-.12f,1.30f,.05f),On(lion,0,.10f,1.52f,.05f),.05f,new("b0852e"));SteppedMerlons(lion,1.90f,.17f,new("a9553b"),Plaster);
        // Gardens at the back: terraces, a pool with Mercury, a long gallery on the old wall, palms.
        Base(.4f,-3.4f);mesh.Box(-2.0f,-.2f,0,1.9f,.62f,1.5f,Sandstone,Masonry);mesh.Box(-2.0f,.36f,0,1.7f,.08f,1.3f,new("47706c"),Pool);mesh.Lathe(new(-2.0f,.3f,0),Bronze,Lead,8,new(.10f,0),new(.05f,.30f),new(.14f,.40f),new(.05f,.62f),new(.07f,.80f),new(.01f,.92f));
        var wall=At(.6f,-7.9f);ArcadeRange(wall.X,wall.Y,yaw,9.4f,.72f,2,.74f,new("c98e68"),Whiting,Plaster,null);
        for(int i=0;i<4;i++)for(int j=0;j<2;j++){float u=-2.4f+i*1.75f,v=-4.9f-j*1.55f;Base(u,v);foreach(int q in new[]{-1,1}){mesh.Box(0,-.1f,q*.62f,1.40f,.34f,.12f,new("4f6b34"));mesh.Box(q*.66f,-.1f,0,.12f,.34f,1.14f,new("4f6b34"));}mesh.Lathe(new(0,-.1f,0),Marble,Masonry,8,new(.18f,0),new(.18f,.20f),new(.03f,.20f),new(.03f,.42f),new(.01f,.5f));foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1}){var p=At(u+a*.38f,v+b*.34f);Plant((i+j)%2==0?Orchard:Cypress,p.X,p.Y,(i+j)%2==0?R(.6f,.8f):R(1.2f,1.8f));}}
        for(int i=0;i<14;i++){var p=At(R(-3.6f,4.4f),R(-7.0f,-2.9f));if(Hypot(p.X-At(-1.6f,-3.4f).X,p.Y-At(-1.6f,-3.4f).Y)<1.4f)continue;Plant(Palm,p.X,p.Y,R(1.9f,3.2f));}for(int i=0;i<34;i++){var p=At(R(-4.4f,4.8f),R(5.6f,7.2f));Person(p.X,p.Y);}
        Stamp(mask,At(-.2f,1),6,2);
        static float Hypot(float a,float b)=>Sqrt(a*a+b*b);
    }

    // Hospital of the Five Wounds outside the Macarena: a long front of two orders with towers at its corners, wards round four
    // courts, and a church standing free in the middle.
    private void FiveWounds(float x,float z,float yaw)
    {
        var stone=new Color("c4b69a");var roof=new Color("a9694a");const float w=9.2f,d=6.4f,each=.98f;Vector2 At(float u,float v)=>new(x+u*Cos(yaw)+v*Sin(yaw),z-u*Sin(yaw)+v*Cos(yaw));
        mesh.At(Surface(x,z),yaw);mesh.Box(0,-1.3f,d/2,w,1.3f+2*each,1.05f,Whiting,Plaster);var front=new Shell(0,d/2,w,1.05f);
        foreach(int side in new[]{0,1})for(int f=0;f<2;f++)for(int i=0;i<15;i++){float u=((i+.5f)/15-.5f)*(w-.4f);if(side==0&&i==7)continue;Aedicule(front,side,u,.26f+f*each,.20f,.44f,f==0);Panel(front,side,u+(w-.4f)/30,.04f+f*each,.08f,each-.12f,.028f,stone,Masonry);}Course(front,each-.06f,.08f,.07f,stone,Masonry);Course(front,2*each-.08f,.10f,.10f,stone,Masonry);HipRoof(front,2*each,.42f,.10f,roof);
        var gate=new Shell(0,d/2+.10f,1.15f,1.1f);mesh.Box(0,-1.3f,gate.Z,1.15f,1.3f+2*each+.30f,1.1f,stone.Lightened(.05f),Masonry);foreach(int q in new[]{-1,1})for(int f=0;f<2;f++)mesh.Lathe(On(gate,0,q*.42f,f*each,.06f),stone.Lightened(.1f),Masonry,8,new(.07f,0),new(.055f,.10f),new(.050f,each-.20f),new(.075f,each-.12f));Arch(gate,0,0,-.03f,.44f,.84f,new("463022"),.03f,stone);Aedicule(gate,0,0,1.18f,.30f,.52f,true);GableRoof(gate,2*each+.30f,.5f,.06f,stone,stone,Masonry,true,Masonry,verge:.02f);
        foreach(var (u,v,len,turn) in new[]{(-w/2+.45f,-.1f,d-1.0f,true),(w/2-.45f,-.1f,d-1.0f,true),(0f,-d/2,w,false),(-w*.22f,.0f,d-1.2f,true),(w*.22f,.0f,d-1.2f,true)}){var s=turn?new Shell(u,v,.85f,len):new Shell(u,v,len,.95f);mesh.Box(u,-1.3f,v,s.W,1.3f+2*each-.08f,s.D,Whiting,Plaster);foreach(int side in turn?new[]{2,3}:new[]{0,1})for(int f=0;f<2;f++)Row(s,side,(int)(len/.60f),.22f+f*each,.16f,.44f,stone,null,.05f);HipRoof(s,2*each-.08f,.42f,.09f,roof);}
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){var s=new Shell(i*(w/2-.30f),j*(d/2-.02f),1.10f,1.10f);const float up=2.95f;mesh.Box(s.X,-1.3f,s.Z,1.10f,1.3f+up,1.10f,Whiting,Plaster);Quoins(s,.1f,up,stone);for(int side=0;side<4;side++)foreach(int q in new[]{-1,1})Arch(s,side,q*.24f,2.22f,.24f,.50f,Opened,.02f,stone);Course(s,up-.04f,.06f,.06f,stone,Masonry);mesh.Lathe(new(s.X,up,s.Z),new("4b7d94"),Faience,8,new(.60f,0),new(.50f,.12f),new(.02f,.82f));Finial(new(s.X,up+.76f,s.Z),.34f,false);}
        var c=At(0,.4f);mesh.At(Surface(c.X,c.Y),yaw);var ch=new Shell(0,0,1.45f,2.7f);const float hc=2.75f;mesh.Box(0,-1.3f,0,1.45f,1.3f+hc,2.7f,stone,Masonry);for(int side=0;side<4;side++)for(int f=0;f<2;f++)for(int i=0;i<(side<2?1:3);i++)Aedicule(ch,side,side<2?0:(i-1)*.80f,.35f+f*1.25f,.26f,.60f,f==1);foreach(float y in new[]{1.35f,hc-.05f})Course(ch,y,.09f,.08f,stone.Lightened(.08f),Masonry);Balustrade(ch,hc+.04f,stone,.18f);HipRoof(ch with{W=1.2f,D=2.45f},hc+.05f,.45f,0,roof);
        foreach(float u in new[]{-w*.34f,-w*.11f,w*.11f,w*.34f}){var p=At(u,-1.7f);Plant(Orchard,p.X,p.Y,.9f);var q=At(u,1.7f);Plant(Cypress,q.X,q.Y,1.6f);}Stamp(mask,new(x,z),6,2);
    }

    // The two Roman columns that open the new promenade, with Hercules and Caesar, and three fountains between poplars.
    private void Alameda(Vector2 a,Vector2 b)
    {
        var along=(b-a).Normalized();var across=along.Orthogonal();float len=a.DistanceTo(b);
        for(float t=.5f;t<len-1.4f;t+=1.45f)foreach(float q in new[]{-1.75f,-.80f,.80f,1.75f}){var p=a+along*(t+(Abs(q)<1?.72f:0))+across*q;if(Free(p,.12f,-.4f))Plant(Poplar,p.X,p.Y,R(1.7f,2.3f));}
        for(int i=0;i<3;i++){var p=a+along*len*(.25f+.25f*i);mesh.At(Surface(p.X,p.Y),0);mesh.Lathe(new(0,-.2f,0),Marble,Masonry,10,new(.44f,0),new(.44f,.44f),new(.36f,.44f),new(.35f,.32f));mesh.Lathe(new(0,.1f,0),Marble,Masonry,8,new(.08f,0),new(.06f,.46f),new(.22f,.56f),new(.05f,.60f),new(.10f,.78f),new(.01f,.86f));}
        foreach(int q in new[]{-1,1}){var p=b+across*q*.92f+along*.3f;mesh.At(Surface(p.X,p.Y),0);mesh.Box(0,-.3f,0,.56f,.98f,.56f,Marble,Masonry);mesh.Lathe(new(0,.68f,0),new("b9b2a4"),Masonry,12,new(.19f,0),new(.16f,.10f),new(.13f,2.30f),new(.22f,2.52f),new(.24f,2.60f));mesh.Lathe(new(0,3.28f,0),Sandstone,Masonry,8,new(.12f,0),new(.08f,.26f),new(.11f,.42f),new(.05f,.50f),new(.06f,.60f),new(.01f,.67f));}
        for(int i=0;i<70;i++){var p=a+along*R(0,len)+across*R(-2.0f,2.0f);if(Free(p,.12f,-.6f))Person(p.X,p.Y);}
    }

    // Potter's kiln of Triana with jars and tiles set out to dry.
    private void Kiln(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);var brick=new Color("a5694a");mesh.Lathe(new(0,-.4f,0),brick,Brick,14,new(.56f,0),new(.56f,.95f),new(.48f,1.15f),new(.26f,1.48f),new(.17f,1.60f),new(.17f,1.86f));var s=new Shell(0,0,1.02f,1.10f);Arch(s,0,0,-.03f,.28f,.46f,new("2a1c14"),.03f,brick.Lightened(.1f));mesh.Box(.95f,-.4f,-.2f,.9f,1.0f,.9f,Whiting,Plaster);LeanTo(.95f,-.2f,1.05f,1.1f,.58f,.84f,Pick(MoorTile,.05f));
        for(int i=0;i<5;i++){mesh.Box(-.55f+i*.17f,0,.95f,.14f,.02f,.42f,Pick(Azulejo));}for(int i=0;i<9;i++){var p=mesh.World(new(R(.3f,1.5f),0,R(.5f,1.2f)));Jar(p.X,p.Z,R(.8f,1.5f));}var w=mesh.World(new(-.8f,0,.4f));Person(w.X,w.Z);w=mesh.World(new(.2f,0,1.3f));Person(w.X,w.Z);
    }
}
