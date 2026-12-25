using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Houses of Timbuktu around 1600: sun-dried brick under a skin of clay that is renewed by hand every year, so no edge is sharp
// and every wall leans a little inwards. Better fronts carry pilasters, small Moorish lattices and doors studded with iron;
// round huts of clay and thatch stand at the edge of the town, tents of leather and mats out on the sand.
internal sealed partial class Port
{
    private static readonly Color[] Banco=[new("b49b78"),new("a98f6d"),new("bfa684"),new("a08763"),new("c6af8d"),new("ad9676"),new("b8a07f"),new("9b8465")];
    private static readonly Color[] Alhor=[new("d2c4a4"),new("c8b995"),new("dccfb2"),new("c0b08c")];
    private static readonly Color[] Cotton=[new("e2d8c2"),new("36486a"),new("2a3550"),new("8c4a32"),new("c79a4a"),new("d9cbb0")];
    private static readonly Color[] Matting=[new("bfa676"),new("ab9364"),new("cbb588"),new("a08a5e")];
    private static readonly Color[] DryThatch=[new("a5905f"),new("937f54"),new("b39d6c"),new("8a7850")];
    private static readonly Color Acacia=new("6e5f49"),Hollow=new("35210f");
    private const float Lean=.045f;   // How far a wall of clay draws in for every unit of its height.

    private static Shell Drawn(Shell s,float y,float lean=Lean)=>s with{W=s.W-2*lean*Max(0,y),D=s.D-2*lean*Max(0,y)};
    // Block of clay: leaning walls, corners worn round, a soft parapet round a flat roof.
    private void ClayBlock(Shell s,float y,float h,Color tint,float parapet=.13f,float lean=Lean,float round=.07f,float root=.8f)
    {
        float top=y+h+parapet;
        Vector3[] Ring(float at,float draw,float cut)
        {
            float a=s.W/2-lean*Max(0,at-y)-draw,b=s.D/2-lean*Max(0,at-y)-draw,c=Min(cut,Min(a,b)*.8f),k=c*.29f;
            return[new(s.X-a+c,at,s.Z+b),new(s.X+a-c,at,s.Z+b),new(s.X+a-k,at,s.Z+b-k),new(s.X+a,at,s.Z+b-c),new(s.X+a,at,s.Z-b+c),new(s.X+a-k,at,s.Z-b+k),
                new(s.X+a-c,at,s.Z-b),new(s.X-a+c,at,s.Z-b),new(s.X-a+k,at,s.Z-b+k),new(s.X-a,at,s.Z-b+c),new(s.X-a,at,s.Z+b-c),new(s.X-a+k,at,s.Z+b-k)];
        }
        void Skin(Vector3[] low,Vector3[] high,Color c){for(int i=0;i<12;i++){int j=(i+1)%12;mesh.Face(low[i],low[j],high[j],high[i],c,Clay);}}
        var foot=Ring(y,0,round);var brim=Ring(top-.035f,0,round);var crown=Ring(top,.035f,round);var lip=Ring(top,.075f,round);var floor=Ring(y+h,.075f,round);
        if(root>0)Skin(Ring(y-root,-.03f,round),foot,tint.Darkened(.06f));
        Skin(foot,brim,tint);Skin(brim,crown,tint.Lightened(.05f));Skin(crown,lip,tint.Lightened(.07f));Skin(lip,floor,tint.Darkened(.05f));
        var bed=tint.Lerp(new("c2ab84"),.5f);
        mesh.Face(floor[0],floor[1],floor[2],floor[11],bed,Clay);mesh.Face(floor[11],floor[2],floor[3],floor[10],bed,Clay);mesh.Face(floor[10],floor[3],floor[4],floor[9],bed,Clay);mesh.Face(floor[9],floor[4],floor[5],floor[8],bed,Clay);mesh.Face(floor[8],floor[5],floor[6],floor[7],bed,Clay);
    }
    // Buttress of clay growing out of a wall and narrowing upwards, with a worn point above the parapet when it is a proud one.
    private void Rib(Shell s,int side,float u,float y0,float y1,float w,float deep,Color tint,float point=0,float lean=Lean)
    {
        Vector3 P(float a,float y,float o){float back=lean*Max(0,y);return On(s,side,u+a*w/2,y,o-back);}
        float slim=.62f;var up=tint.Lightened(.04f);
        Vector3 a0=P(-1,y0-.5f,deep),b0=P(1,y0-.5f,deep),a1=P(-slim,y1,deep*.42f),b1=P(slim,y1,deep*.42f),c0=P(1.25f,y0-.5f,-.03f),d0=P(-1.25f,y0-.5f,-.03f),c1=P(slim*1.15f,y1,-.05f),d1=P(-slim*1.15f,y1,-.05f);
        mesh.Face(a0,b0,b1,a1,tint,Clay);mesh.Face(b0,c0,c1,b1,tint,Clay);mesh.Face(d0,a0,a1,d1,tint,Clay);
        if(point<=0){mesh.Face(a1,b1,c1,d1,up,Clay);return;}
        var tip=P(0,y1+point,-.02f);mesh.Face(a1,b1,tip,tip,up,Clay);mesh.Face(b1,c1,tip,tip,up,Clay);mesh.Face(d1,a1,tip,tip,up,Clay);mesh.Face(c1,d1,tip,tip,up,Clay);
    }
    // Drain spouts throw the rare rain clear of the wall.
    private void Gutters(Shell s,float h,Color tint)
    {
        for(int side=0;side<4;side++){float len=side<2?s.W:s.D;int n=len>1.5f?2:R()<.7f?1:0;for(int i=0;i<n;i++){float u=(n==1?R(-.3f,.3f):(i-.5f)*.56f)*len;var t=Drawn(s,h);mesh.Beam(On(t,side,u,h+.03f,-.06f),On(t,side,u,h-.02f,.20f),.040f,R()<.6f?Acacia:tint.Darkened(.18f));}}
    }
    private void Lights(Shell s,int side,float y,int n,float w,float h,float skip=.3f){float len=side<2?s.W:s.D;for(int i=0;i<n;i++){if(R()<skip)continue;Pane(Drawn(s,y),side,((i+.5f)/n-.5f)*len*.80f+R(-.03f,.03f),y,w,h,.012f,3,Banco[2]);}}
    // Door of acacia planks held by rows of iron studs, in a frame of paler clay or limestone.
    private void StuddedDoor(Shell s,float u,float w,float h,Color frame)
    {
        var t=Drawn(s,0);Panel(t,0,u,-.03f,w+.13f,h+.10f,.018f,frame,Clay);Panel(t,0,u,-.03f,w,h,.030f,Acacia);Panel(t,0,u,-.03f,.012f,h,.034f,Dark);
        for(int k=0;k<4;k++)for(int i=0;i<6;i++){if(i is 2 or 3&&w<.3f)continue;Panel(t,0,u+(i-2.5f)*w*.16f,h*(.12f+.22f*k),.018f,.018f,.042f,new("a39a86"));}
        foreach(float q in new[]{-1f,1})Panel(t,0,u+q*w*.10f,h*.46f,.035f,.035f,.044f,new("c9b06a"));
    }
    // Window in the manner of Marrakesh: a small arch over a lattice, set in a painted board.
    private void MoorishLight(Shell s,int side,float u,float y,float w,float h,Color board)
    {
        var t=Drawn(s,y);Panel(t,side,u,y-.05f,w+.16f,h+.17f,.016f,board);Arch(t,side,u,y,w,h,Hollow,.026f,board.Lightened(.18f));Pane(t,side,u,y+.02f,w*.80f,h*.52f,.036f,1,board);
        Ledge(t,side,u,y-.075f,w+.22f,.035f,.05f,board.Lightened(.10f));
    }
    private void StreetOven(float x,float z,float k=1){var c=Pick(Banco,.06f);mesh.Lathe(new(x,-.06f,z),c,Clay,10,new(.17f*k,0),new(.175f*k,.10f),new(.15f*k,.20f*k),new(.10f*k,.27f*k),new(.055f*k,.29f*k),new(.045f*k,.25f*k),new(.01f,.22f*k));mesh.Box(x,.03f*k,z+.155f*k,.10f*k,.10f*k,.03f*k,Dark);Hearth(.6f,x,.32f*k,z);}
    // Round hut: a drum of clay or mats under a cap of thatch tied in rings.
    private void RoundHut(float x,float z,float r,float h,bool mats)
    {
        var wall=mats?Pick(Matting,.07f):Pick(Banco,.06f);var straw=Pick(DryThatch,.08f);mesh.Lathe(new(x,-.5f,z),wall,mats?Thatch:Clay,14,new(r*1.03f,0),new(r,.5f),new(r*.97f,.5f+h));
        float e=r*1.30f,rise=r*1.05f,low=h-.13f;for(int k=0;k<4;k++){float a=1-k*.25f,b=1-(k+1)*.25f;mesh.Lathe(new(x,low,z),straw.Darkened(.03f*(k%2)),Thatch,16,new(e*a+.02f,rise*(1-a)-(k==0?.03f:.015f)),new(Max(.02f,e*b),rise*(1-b)+.015f));}
        mesh.Lathe(new(x,low+rise-.03f,z),straw.Lightened(.06f),Thatch,7,new(.06f,-.03f),new(.045f,.08f),new(.01f,.13f));mesh.Beam(new(x,low+rise,z),new(x,low+rise+.17f,z),.018f,Acacia);
        var s=new Shell(x,z,2*r*.93f,2*r*.93f);Panel(s,0,0,-.03f,.22f,h*.84f,.075f,Dark);
    }
    // Clay granary like a great jar on stones, under its own little hat.
    private void GranaryJar(float x,float z,float k){var c=Pick(Banco,.06f);for(int i=0;i<4;i++)mesh.Box(x+(i%2-.5f)*.22f*k,-.08f,z+(i/2-.5f)*.22f*k,.08f,.14f,.08f,Muqattam[0],Rubble);mesh.Lathe(new(x,.05f,z),c,Clay,12,new(.13f*k,0),new(.23f*k,.12f*k),new(.25f*k,.30f*k),new(.20f*k,.48f*k),new(.13f*k,.54f*k));mesh.Lathe(new(x,.05f+.50f*k,z),Pick(DryThatch,.06f),Thatch,12,new(.27f*k,0),new(.12f*k,.16f*k),new(.01f,.27f*k));}
    // Fence of woven mats on stakes.
    private void MatFence(Vector2 a,Vector2 b,float h){var c=Pick(Matting,.07f);float l=a.DistanceTo(b);int n=Math.Max(2,(int)(l/.34f));var t=(b-a)/n;var side=new Vector3(-t.Y,0,t.X).Normalized()*.012f;for(int i=0;i<n;i++){Vector2 p=a+t*i,q=p+t;Vector3 p0=new(p.X,-.12f,p.Y),q0=new(q.X,-.12f,q.Y);var u=Vector3.Up*(h+.12f+R(-.03f,.03f));mesh.Face(p0+side,q0+side,q0+u+side,p0+u+side,c.Darkened(.05f*(i%2)),Thatch);mesh.Face(q0-side,p0-side,p0+u-side,q0+u-side,c.Darkened(.08f),Thatch);mesh.Beam(p0,p0+u+Vector3.Up*.06f,.024f,Acacia);}}
    // Tent of the nomads: skins or mats drawn low over a ridge of poles, open under the edge for the wind.
    private void SkinTent(float x,float z,float turn,float w,float d,Color hide)
    {
        var keep=mesh.Frame;mesh.Frame=keep*new Transform3D(new Basis(Vector3.Up,turn),new(x,0,z));const int n=10,m=8;
        Vector3 At(float u,float v){float a=u*2-1,b=v*2-1;float y=.13f+.44f*(1-Pow(Abs(b),1.5f))*(1-.42f*a*a)+.05f*Cos(a*PI*2)*(1-b*b)-.07f*a*a*b*b;return new(a*w/2*(1-.10f*b*b),y,b*d/2*(1-.10f*a*a));}
        Vector3 Up(float u,float v)=>(At(u,v+.03f)-At(u,v-.03f)).Cross(At(u+.03f,v)-At(u-.03f,v)).Normalized();
        for(int i=0;i<n;i++)for(int j=0;j<m;j++){float u0=i/(float)n,u1=(i+1f)/n,v0=j/(float)m,v1=(j+1f)/m;var c=hide.Darkened(.05f*((i/2)%2));mesh.Smooth(At(u0,v1),At(u1,v1),At(u1,v0),At(u0,v0),Up(u0,v1),Up(u1,v1),Up(u1,v0),Up(u0,v0),new(u0,v1),new(u1,v0),c,Cloth);var dn=Vector3.Down*.012f;mesh.Face(At(u0,v0)+dn,At(u1,v0)+dn,At(u1,v1)+dn,At(u0,v1)+dn,c.Darkened(.35f),Cloth);}
        for(int i=0;i<5;i++){float u=i/4f;foreach(float v in new[]{0f,1f}){var p=At(u,v);mesh.Beam(new(p.X,-.1f,p.Z),p+Vector3.Up*.04f,.022f,Acacia);var o=new Vector3(p.X*1.08f,-.02f,p.Z+(v>.5f?.22f:-.22f));mesh.Beam(p,o,.007f,new("a8946c"));}}
        foreach(float u in new[]{.3f,.7f}){var p=At(u,.5f);mesh.Beam(new(p.X,-.1f,p.Z),p+Vector3.Up*.03f,.035f,Acacia);}
        // Bed boards, cushions and leather sacks stand under the cover, a mat closes the windward side.
        MatFence(new(-w*.36f,-d*.40f),new(w*.36f,-d*.40f),.20f);for(int i=0;i<4;i++)mesh.Dome(new(R(-.32f,.32f)*w,-.02f,-d*.24f+R(-.05f,.05f)),R(.06f,.09f),R(.09f,.13f),Pick([new("7a3a2a"),new("9a6a42"),new("36486a"),new("c2a874")],.08f),Cloth,8,3);
        mesh.Frame=keep;
    }

    private void TimbuktuHome(int form,float w,float d,float rich)
    {
        var clay=Pick(Banco,.06f);var pale=clay.Lerp(Alhor[2],.42f);var board=Pick([new Color("6a4a32"),new("58695a"),new("7a5638"),new("59636c"),new("5c4330")],.07f);
        // What the family keeps on the roof: beds under a mat, millet drying, pots of water.
        void RoofLife(Shell s,float h){float k=R();if(k<.30f){float a=s.W*.28f,b=s.D*.24f,y=h+.46f;var mat=Pick(Matting,.06f);foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})mesh.Beam(new(s.X+i*a,h,s.Z+j*b),new(s.X+i*a,y,s.Z+j*b),.026f,Acacia);for(int i=0;i<4;i++){float u0=-1.12f+i*.56f,u1=u0+.56f,g=.025f*(i%2);mesh.Face(new(s.X+u0*a,y+g,s.Z+b*1.15f),new(s.X+u1*a,y+.025f-g,s.Z+b*1.15f),new(s.X+u1*a,y+.05f-g,s.Z-b*1.15f),new(s.X+u0*a,y+.025f+g,s.Z-b*1.15f),mat.Darkened(.05f*(i%2)),Thatch);}}
            else if(k<.48f)mesh.Box(s.X+R(-.1f,.1f)*s.W,h+.005f,s.Z,s.W*.40f,.018f,s.D*.44f,Pick([new("c99a4a"),new("b5763c"),new("d6c08a")],.06f),Cloth);else if(k<.62f)for(int i=0;i<3;i++)mesh.Box(s.X+(i-1)*s.W*.24f,h+.012f,s.Z+R(-.12f,.12f)*s.D,s.W*.17f,.02f,s.D*.40f,Pick(Cotton,.06f),Cloth);
            if(R()<.4f){var keep=mesh.Frame;mesh.Frame=keep*new Transform3D(Basis.Identity,new(s.X-s.W*.30f,h+.03f,s.Z-s.D*.28f));Jars(0,0,1+random.Next(3));mesh.Frame=keep;}}
        void Front(Shell s,float h,int ribs,float proud){for(int i=0;i<ribs;i++){float u=(i/(ribs-1f)-.5f)*(s.W-.16f);Rib(s,0,u,0,h,.17f,proud,pale,0);}}
        void Stair(Shell s,float h,int q){int n=Math.Max(4,(int)(h/.12f));for(int i=0;i<n;i++)mesh.Box(s.X+q*(s.W/2+.13f),-.5f,s.Z-s.D*.38f+i*.13f,.24f,.5f+h*(n-i)/n,.135f,clay.Darkened(.04f*(i%2)),Clay);}
        switch(form)
        {
            case 0: // Two floors behind a front of pilasters, the great door in the middle bay and a lattice over it.
            {
                float low=.80f,each=R(.66f,.76f),h=low+each;var s=new Shell(0,0,w,d);ClayBlock(s,0,h,clay,R(.13f,.20f));int ribs=w>1.55f?4:3;if(ribs==3)ribs=4;Front(s,h+.05f,ribs,.10f);var up=Drawn(s,low);Ledge(up,0,0,low-.02f,w*.90f,.05f,.055f,pale,Clay);
                StuddedDoor(s,0,.29f,.58f,pale);MoorishLight(s,0,0,low+.18f,.24f,.34f,board);foreach(int q in new[]{-1,1}){if(R()<.7f)MoorishLight(s,0,q*w*.31f,low+.22f,.15f,.24f,board);Panel(Drawn(s,.34f),0,q*w*.31f,.36f,.12f,.14f,.012f,Dark);}
                foreach(float y in new[]{h-.12f})for(float u=-w*.40f;u<w*.41f;u+=.12f)Panel(Drawn(s,y),0,u,y,.055f,.07f,.012f,clay.Darkened(.40f));
                Lights(s,1,low+.24f,3,.12f,.18f);Lights(s,2,low+.24f,3,.12f,.18f);Lights(s,3,low+.24f,3,.12f,.18f);Lights(s,2,.40f,2,.10f,.12f,.5f);Lights(s,3,.40f,2,.10f,.12f,.5f);Gutters(s,h,clay);RoofLife(Drawn(s,h),h+.01f);break;
            }
            case 1: // House of a scholar or a trader: rooms round a sandy court, an upper chamber over the entrance hall.
            {
                float low=.78f,h=1.46f,side=Min(w,d)*.33f;Shell[] wing=[new(0,d/2-side/2,w,side),new(0,-d/2+side/2,w,side),new(w/2-side*.36f,0,side*.72f,d-2*side+.1f),new(-w/2+side*.36f,0,side*.72f,d-2*side+.1f)];
                ClayBlock(wing[0],0,h,clay,.15f);ClayBlock(wing[1],0,low+(R()<.5f?.62f:0),clay.Darkened(.02f),.13f);ClayBlock(wing[2],0,low,clay.Lightened(.02f),.12f);ClayBlock(wing[3],0,low,clay,.12f);
                var s=wing[0];Front(s,h+.05f,w>1.9f?5:4,.10f);StuddedDoor(s,w>1.9f?w*.13f:0,.31f,.60f,Alhor[0]);foreach(float u in w>1.9f?new[]{-.36f,-.12f,.12f,.36f}:new[]{-.30f,0f,.30f})MoorishLight(s,0,u*w,.98f,.17f,.28f,board);
                int n=Math.Max(2,(int)(w*.5f/.42f));for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*(w-2*side*.8f);Arch(Drawn(wing[1],0),0,u,.02f,.24f,.56f,Hollow,.015f,pale);Arch(Drawn(s,.9f),1,u,.94f,.22f,.38f,Hollow,.015f,pale);}
                for(int q=1;q<4;q++)Lights(wing[q],q,.42f,3,.11f,.14f,.35f);Lights(s,2,1.0f,1,.12f,.2f,0);Lights(s,3,1.0f,1,.12f,.2f,0);foreach(var a in wing)Gutters(a,a==s?h:low,clay);RoofLife(Drawn(s,h),h+.01f);RoofLife(wing[2],low+.01f);
                mesh.Box(0,-.08f,0,w-side*1.5f,.10f,d-2*side,new("cbb58c"),Clay);var tree=mesh.World(new(w*.08f,0,-d*.04f));if(R()<.55f)Plant(R()<.6f?Palm:Spreading,tree.X,tree.Z,R(1.2f,1.7f));Jars(-w*.10f,d*.06f,2);break;
            }
            case 2: // One floor, a stair of clay up to the roof and a sleeping room on it.
            {
                float h=R(.76f,.88f);var s=new Shell(-.12f,0,w-.26f,d);ClayBlock(s,0,h,clay,.14f);Stair(s,h,1);var t=Drawn(s,0);StuddedDoor(s,-s.W*.14f+s.X,.25f,.54f,pale);if(R()<.5f)foreach(int q in new[]{-1,1})Rib(s,0,q*(s.W/2-.10f),0,h+.10f,.18f,.10f,pale,.10f);
                Lights(s,0,.40f,3,.11f,.15f,.45f);for(int q=1;q<4;q++)Lights(s,q,.42f,2,.11f,.14f,.35f);Gutters(s,h,clay);var hut=new Shell(s.X-s.W*.20f,-d*.18f,s.W*.48f,d*.50f);if(R()<.62f){ClayBlock(hut,h,.52f,clay.Lightened(.03f),.09f,root:0);Panel(hut,0,0,h+.02f,.19f,.40f,.004f,Dark);Lights(hut,2,h+.24f,1,.10f,.14f,.2f);}RoofLife(Drawn(s with{Z=d*.22f,D=d*.50f},h),h+.01f);break;
            }
            case 3: // Rich house of a Ghadames merchant: limestone from the desert below, clay above, and corners drawn up into points.
            {
                float low=.88f,each=.78f,h=low+each;var s=new Shell(0,0,w,d);ClayBlock(s,0,h,clay,.16f,.03f);var stone=Pick(Alhor,.04f);foreach(int side in new[]{0,2,3}){float len=side<2?w:d;var t=Drawn(s,low*.5f,.03f);Panel(t,side,0,-.05f,len-.05f,low,.020f,stone,Masonry);Ledge(Drawn(s,low,.03f),side,0,low-.05f,len,.06f,.05f,stone.Lightened(.08f),Masonry);}
                int bays=w>2.2f?5:w>1.6f?3:3;for(int i=0;i<=bays;i++)Rib(s,0,(i/(float)bays-.5f)*(w-.16f),0,h+.12f,.17f,.12f,pale,i==0||i==bays?.16f:.07f,.03f);
                StuddedDoor(s,0,.33f,.64f,stone.Lightened(.1f));Panel(Drawn(s,.7f),0,0,.70f,.46f,.09f,.034f,board);for(int i=0;i<bays;i++){float u=((i+.5f)/bays-.5f)*(w-.16f);MoorishLight(s,0,u,low+.20f,.19f,.36f,board);if(i!=bays/2)Pane(Drawn(s,.3f),0,u,.36f,.16f,.18f,.03f,1,board);}
                foreach(int q in new[]{2,3}){Lights(s,q,low+.24f,3,.13f,.22f,.2f);Rib(s,q,d*.42f,0,h+.12f,.17f,.10f,pale,.10f,.03f);Rib(s,q,-d*.42f,0,h+.12f,.17f,.10f,pale,.10f,.03f);}Lights(s,1,low+.24f,3,.13f,.2f);Gutters(s,h,clay);
                var hut=new Shell(-w*.20f,-d*.16f,w*.46f,d*.48f);ClayBlock(hut,h,.56f,clay.Lightened(.04f),.12f,root:0);Panel(hut,0,.0f,h+.02f,.20f,.42f,.004f,Dark);RoofLife(Drawn(s with{X=w*.20f,W=w*.5f},h),h+.01f);break;
            }
            case 4: // Poor house: one low room, a yard behind a wall, the oven by the gate.
            {
                float h=R(.58f,.68f),b=Min(d*.58f,1.2f);var s=new Shell(0,-d/2+b/2,w,b);ClayBlock(s,0,h,clay,.09f);Panel(Drawn(s,0),0,R(-.2f,.2f)*w,-.02f,.22f,.46f,.012f,Dark);Lights(s,0,.34f,3,.09f,.11f,.5f);Lights(s,1,.34f,2,.09f,.11f,.4f);Gutters(s,h,clay);RoofLife(Drawn(s,h),h+.01f);
                float z0=-d/2+b,z1=d/2-.05f;foreach(int q in new[]{-1,1}){ClayBlock(new(q*(w/2-.05f),(z0+z1)/2,.10f,z1-z0+.06f),0,.40f,clay.Darkened(.03f),0,.02f,.03f);ClayBlock(new(q*(w*.31f),z1,w*.36f,.10f),0,.40f,clay.Darkened(.03f),0,.02f,.03f);}if(z1-z0>.45f){if(R()<.6f)StreetOven(-w*.26f,(z0+z1)/2,.8f);Jars(w*.20f,(z0+z1)/2,2);}break;
            }
            case 5: // Compound at the edge of the town: thatched huts inside a fence of mats or thorn.
            {
                float a=Min(w,d)*.27f;RoundHut(-w*.20f,-d*.20f,Min(a,.52f),.46f,R()<.35f);if(w>1.5f)RoundHut(w*.26f,-d*.10f,Min(a*.85f,.42f),.40f,R()<.5f);if(d>1.7f&&R()<.6f)RoundHut(-w*.12f,d*.27f,Min(a*.75f,.36f),.36f,true);if(R()<.55f)GranaryJar(w*.30f,d*.28f,.9f);
                MatFence(new(-w/2,-d/2),new(-w/2,d/2),.32f);MatFence(new(w/2,d/2),new(w/2,-d/2),.32f);MatFence(new(w/2,-d/2),new(-w/2,-d/2),.32f);MatFence(new(-w/2,d/2),new(-w*.10f,d/2),.32f);if(R()<.5f){var t=mesh.World(new(w*.36f,0,d*.10f));Plant(Spreading,t.X,t.Z,R(1.0f,1.5f));}break;
            }
            case 6: // Workshop of tailors: a master and his apprentices sit sewing under a long awning of mats.
            {
                float h=.82f,deep=Min(.62f,d*.34f);var s=new Shell(0,-deep/2,w,d-deep);ClayBlock(s,0,h,clay,.13f);StuddedDoor(s,-w*.30f,.24f,.52f,pale);Panel(Drawn(s,.2f),0,w*.12f,.20f,w*.46f,.40f,.012f,Dark);for(int q=1;q<4;q++)Lights(s,q,.42f,2,.11f,.14f);Gutters(s,h,clay);RoofLife(Drawn(s,h),h+.01f);
                float z=d/2-deep/2;var mat=Pick(Matting,.05f);int n=Math.Max(3,(int)(w/.42f));for(int i=0;i<n;i++){float x0=(i/(float)n-.5f)*w,x1=((i+1f)/n-.5f)*w;var c=mat.Darkened(.05f*(i%2));mesh.Face(new(x0,.60f,z+deep/2),new(x1,.60f,z+deep/2),new(x1,.70f,z-deep/2+.03f),new(x0,.70f,z-deep/2+.03f),c,Thatch);mesh.Face(new(x1,.59f,z+deep/2),new(x0,.59f,z+deep/2),new(x0,.69f,z-deep/2+.03f),new(x1,.69f,z-deep/2+.03f),c.Darkened(.3f),Thatch);}
                for(int i=0;i<=n;i++)mesh.Beam(new((i/(float)n-.5f)*(w-.05f),-.2f,z+deep/2-.03f),new((i/(float)n-.5f)*(w-.05f),.61f,z+deep/2-.03f),.030f,Acacia);mesh.Box(0,-.10f,z,w*.92f,.14f,deep*.72f,Matting[2],Thatch);
                for(int i=0;i<5;i++){float x=((i+.5f)/5-.5f)*w*.84f;Tube(Pick(Cotton,.06f),Cloth,7,(new(x,.07f,z-.13f),.004f,.004f),(new(x,.07f,z-.13f),.030f,.030f),(new(x,.07f,z+.10f),.030f,.030f),(new(x,.07f,z+.10f),.004f,.004f));}for(int i=0;i<3;i++){float x=(i-1)*w*.27f+.05f;mesh.Face(new(x-.09f,.24f,z+deep/2-.01f),new(x+.09f,.24f,z+deep/2-.01f),new(x+.09f,.58f,z+deep/2-.02f),new(x-.09f,.58f,z+deep/2-.02f),Pick(Cotton,.05f),Cloth);}break;
            }
            case 7: // Camp of the nomads.
            {
                SkinTent(0,-d*.12f,R(-.15f,.15f),Min(w,2.2f),Min(d*.66f,1.4f),Pick([new("8a4a34"),new("7a4030"),new("a0623f"),new("b39a6c"),new("6b3a2c")],.07f));Jars(w*.30f,d*.36f,1);if(R()<.5f)for(int i=0;i<4;i++)mesh.Beam(new(-w*.3f+R(-.1f,.1f),.01f,d*.38f),new(-w*.3f+R(-.1f,.1f),.05f,d*.30f),.022f,Dark);break;
            }
            default: // Hamlet on the flood plain: huts of thatch, jars of grain, a kraal.
            {
                RoundHut(-w*.22f,-d*.14f,.44f,.42f,false);RoundHut(w*.24f,-d*.22f,.38f,.38f,R()<.6f);GranaryJar(w*.10f,d*.28f,1.0f);if(R()<.6f)GranaryJar(w*.36f,d*.20f,.85f);if(R()<.6f)mesh.Dome(new(-w*.32f,-.05f,d*.34f),.24f,.32f,DryThatch[2],Thatch,9,4);
                for(int i=0;i<3;i++){var t=mesh.World(new(R(-.5f,.5f)*w,0,(R()<.5f?-1:1)*d*R(.42f,.55f)));Plant(R()<.7f?Spreading:Palm,t.X,t.Z,R(1.0f,1.9f));}break;
            }
        }
    }
}
