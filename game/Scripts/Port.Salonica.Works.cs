using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Monuments of Salonica: what Rome and Byzantium left standing, with minarets beside the churches,
// and the round tower at the corner of the sea walls.
internal sealed partial class Port
{
    private static readonly Color ByzantineWall=new("b98f6c"), OldBrick=new("a2593f"), Whitewash=new("e6dfcf");

    // Rounded opening through a wall that stands along the x axis of the current frame: both faces and the vault.
    private void ArchedGap(Shell g,float u,float spring,float r,float top,Color stone,int layer=Masonry)
    {
        const int n=9;
        for(int k=0;k<n;k++)
        {
            float a=PI*k/n,b=PI*(k+1)/n;Vector3 P(float t,float z,bool edge)=>new(g.X+u+r*Cos(t),edge?top:spring+r*Sin(t),g.Z+z);
            float f=g.D/2;
            mesh.Face(P(a,f,false),P(a,f,true),P(b,f,true),P(b,f,false),stone,layer);mesh.Face(P(b,-f,false),P(b,-f,true),P(a,-f,true),P(a,-f,false),stone,layer);
            mesh.Face(P(b,f,false),P(b,-f,false),P(a,-f,false),P(a,f,false),stone.Darkened(.22f),layer);
        }
    }

    // The lion's tower where the eastern wall meets the sea, inside its ring of low bastions.
    private void LionTower(float x,float z)
    {
        mesh.At(Surface(x,z));var stone=new Color("cbbb9a");const float r=1.62f,h=4.3f;
        mesh.Lathe(new(0,-1.6f,0),stone.Darkened(.16f),Rubble,40,new(r*1.16f,0),new(r*1.12f,1.9f),new(r*1.02f,2.1f));
        mesh.Lathe(Vector3.Zero,stone,Rubble,40,new(r*1.02f,.45f),new(r,h),new(r*1.05f,h+.05f),new(r*1.05f,h+.16f),new(.01f,h+.17f));
        Crown(r*.97f,h+.14f,20,.19f);
        // Small windows climb with the stair inside.
        for(int i=0;i<26;i++){float a=i*.83f,y=.55f+i*.140f;var v=new Vector3(Cos(a),0,Sin(a))*r*1.005f;mesh.Beam(v+Vector3.Up*y,v+Vector3.Up*(y+.19f),.10f,Night);}
        mesh.Lathe(Vector3.Up*(h+.1f),stone.Lightened(.02f),Rubble,30,new(r*.60f,0),new(r*.58f,1.05f),new(r*.63f,1.10f),new(r*.63f,1.19f),new(.01f,1.2f));Crown(r*.57f,h+1.26f,13,.15f);
        for(int i=0;i<8;i++){float a=Tau*i/8;var v=new Vector3(Cos(a),0,Sin(a))*r*.592f;mesh.Beam(v+Vector3.Up*(h+.45f),v+Vector3.Up*(h+.72f),.11f,Night);}
        var gate=new Shell(0,-r*.98f,.8f,.2f);mesh.Box(0,-.4f,gate.Z,.8f,1.5f,.2f,Marble,Masonry);Arch(gate,1,0,.05f,.42f,.78f,new("33241a"),.02f,Marble);
        void Crown(float reach,float y,int teeth,float s){for(int i=0;i<teeth;i++){float a=Tau*i/teeth;mesh.Box(reach*Cos(a),y,reach*Sin(a),s,.24f,s,stone,Rubble);}}
        // Octagonal outwork with a gun port in every face.
        const float R0=4.0f;var low=stone.Darkened(.08f);var frame=mesh.Frame;
        for(int i=0;i<8;i++)
        {
            float a=Tau*(i+.5f)/8,b=Tau*i/8;var m=frame*new Vector3(Cos(a)*R0*.924f,0,Sin(a)*R0*.924f);
            mesh.At(m,PI/2-a);float len=2*R0*Sin(PI/8)+.1f;var s=new Shell(0,0,len,.42f);
            mesh.Box(0,-2.2f,0,len,3.35f,.42f,low,Rubble);foreach(int q in new[]{-1,1})Arch(s,0,q*len*.24f,.12f,.30f,.34f,Night,.02f,Marble);
            for(int k=0;k<5;k++)mesh.Box((k-2)*len*.21f,1.15f,.08f,len*.12f,.20f,.24f,low,Rubble);
            mesh.Frame=frame;mesh.Lathe(new(Cos(b)*R0,-2.2f,Sin(b)*R0),low.Lightened(.03f),Rubble,14,new(.66f,0),new(.60f,3.85f),new(.66f,3.9f),new(.66f,4.0f),new(.01f,4.02f));
            for(int k=0;k<8;k++){float t=Tau*k/8;mesh.Box(Cos(b)*R0+.54f*Cos(t),1.8f,Sin(b)*R0+.54f*Sin(t),.15f,.16f,.15f,low,Rubble);}
        }
        mesh.Frame=frame;Stamp(mask,new(x,z),6.4f,2);
    }

    // The great round hall of Galerius under its low tiled roof, a mosque since 1591.
    private void Rotunda(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);const float r=2.55f,h=3.0f;var wall=ByzantineWall;
        mesh.Lathe(new(0,-1.4f,0),wall.Darkened(.12f),Rubble,48,new(r*1.08f,0),new(r*1.06f,1.55f),new(r,1.6f));
        mesh.Lathe(Vector3.Zero,wall,Brick,48,new(r,.1f),new(r,h*.62f),new(r*1.03f,h*.63f),new(r*1.03f,h*.67f),new(r*.965f,h*.68f),new(r*.965f,h));
        for(int k=0;k<5;k++)mesh.Lathe(Vector3.Zero,Uludag.Darkened(.06f),Rubble,48,new(r*1.004f,.35f+k*.34f),new(r*1.004f,.47f+k*.34f));
        for(int i=0;i<16;i++)
        {
            float a=Tau*(i+.5f)/16;var v=new Vector3(Cos(a),0,Sin(a));var t=new Vector3(-Sin(a),0,Cos(a));
            mesh.Beam(v*r*1.0f+Vector3.Up*.75f,v*r*1.0f+Vector3.Up*1.45f,.32f,Night);mesh.Beam(v*r*.968f+Vector3.Up*(h*.74f),v*r*.968f+Vector3.Up*(h*.90f),.24f,Night);
            foreach(int q in new[]{-1,1}){mesh.Beam(v*r*1.012f+t*q*.21f+Vector3.Up*.70f,v*r*1.012f+t*q*.21f+Vector3.Up*1.46f,.06f,OldBrick);}
            for(int k=0;k<5;k++){float u=PI*k/5,w=PI*(k+1)/5;mesh.Beam(v*r*1.012f+t*.21f*Cos(u)+Vector3.Up*(1.46f+.2f*Sin(u)),v*r*1.012f+t*.21f*Cos(w)+Vector3.Up*(1.46f+.2f*Sin(w)),.06f,OldBrick);}
        }
        var roof=new Color("a9583c");
        mesh.Lathe(Vector3.Up*h,Marble.Darkened(.06f),Masonry,48,new(r*1.0f,-.04f),new(r*1.02f,.05f));
        mesh.Lathe(Vector3.Up*h,roof,Tile,48,new(r*1.05f,.04f),new(r*.55f,.62f),new(.01f,1.02f));Finial(new(0,h+1.0f,0),.7f,true);
        // Apse towards the east and a porch before the western door.
        mesh.Lathe(new(0,-.8f,-r*.98f),wall,Brick,14,new(.95f,0),new(.95f,2.6f),new(1.02f,2.65f));mesh.Lathe(new(0,1.85f,-r*.98f),roof.Darkened(.05f),Tile,14,new(1.06f,0),new(.01f,.5f));
        var porch=new Shell(0,r*1.12f,1.7f,.9f);mesh.Box(0,-.6f,porch.Z,1.7f,1.75f,.9f,wall.Lightened(.05f),Rubble);Arch(porch,0,0,.02f,.62f,.90f,new("33241a"),.02f,Marble);GableRoof(porch,1.15f,.5f,.10f,roof,wall,Rubble,true);
        Minare(new(-r*.98f,0,r*.72f),7.2f,.17f,1,Marble.Darkened(.05f));
        // Fountain and tomb garden round about.
        for(int i=0;i<8;i++){float a=Tau*i/8+.3f;var c=mesh.World(new Vector3(Cos(a),0,Sin(a))*r*1.62f);if(Free(new(c.X,c.Z),.3f,.0f)||R()<.5f)Plant(R()<.6f?Cypress:Plane,c.X,c.Z,R(1.6f,2.6f));}
        Stamp(mask,new(x,z),r*2.0f,2);
    }

    // Four-square triumphal arch over the high street. Its carved piers have sunk a little, houses lean on what is left.
    private void GaleriusArch(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);var brick=new Color("b5876a");var g=new Shell(0,0,5.0f,1.15f);
        foreach(var (u,w,h) in new[]{(-1.08f,.82f,2.62f),(1.08f,.82f,2.75f),(-2.32f,.62f,1.46f),(2.32f,.62f,1.75f)})
        {
            var s=new Shell(u,0,w,1.15f);mesh.Box(u,-1,0,w,1+1.45f,1.15f,Marble.Darkened(.14f),Masonry);
            mesh.Box(u,1.45f,0,w*.96f,h-1.45f,1.10f,brick,Brick);
            // Bands of carved battles between mouldings.
            if(Abs(u)<2)for(int k=0;k<4;k++){foreach(int side in new[]{0,1,2,3}){Panel(s,side,0,.10f+k*.33f,side<2?w*.90f:1.0f,.24f,.03f,Marble.Darkened(.22f-.03f*(k%2)),Rock);Ledge(s,side,0,.06f+k*.33f,(side<2?w:1.15f)+.04f,.04f,.05f,Marble);}}
        }
        ArchedGap(g,0,1.80f,.67f,2.78f,brick,Brick);
        ArchedGap(g,1.76f,1.22f,.27f,1.72f,brick,Brick);
        mesh.Box(.1f,2.70f,0,2.7f,.20f,1.0f,brick.Darkened(.05f),Brick);
        foreach(var (u,h) in new[]{(-.9f,.10f),(-.3f,.16f),(.35f,.30f),(1.0f,.20f)})mesh.Box(u,2.88f,0,.6f,h,.95f,brick.Darkened(R(0,.1f)),Brick);
        for(int i=0;i<7;i++){var c=mesh.World(new(R(-1.4f,1.4f),3.1f,R(-.4f,.4f)));if(i<3)Plant(Bramble,c.X,c.Z,.01f);}
        Stamp(mask,new(x,z),4.0f,2);
    }

    // Church of brick and stone with a cross of gables and a dome on a tall drum; most served as mosques by now.
    private void Byzantine(float x,float z,float yaw,float w,int domes,bool minaret,bool great=false)
    {
        mesh.At(Surface(x,z),yaw);var wall=ByzantineWall.Darkened(R(-.04f,.06f));var roof=Pick(ClayRoof);
        float d=1.12f*w,low=.36f*w,high=.56f*w;var hall=new Shell(0,0,w,d);
        mesh.Box(0,-1.2f,0,w+.14f,1.32f,d+.14f,Uludag.Darkened(.14f),Rubble);mesh.Box(0,0,0,w,low,d,wall,Rubble);Banded(hall,.14f,low,.20f);
        HipRoof(hall,low,.34f,.09f,roof);
        // The arms of the cross rise above the corners.
        float arm=.40f*w;var nave=new Shell(0,0,arm,d*1.0f);var transept=new Shell(0,0,w*1.0f,arm);
        foreach(var (s,turned) in new[]{(nave,true),(transept,false)})
        {
            mesh.Box(0,0,0,s.W+.02f,high,s.D+.02f,wall.Lightened(.03f),Rubble);Banded(s with{W=s.W+.02f,D=s.D+.02f},low*.2f,high,.20f);GableRoof(s,high,.52f,.07f,roof,wall,Brick,turned);
        }
        void Tower(float u,float v,float y,float r,float h)
        {
            var p=new Vector3(u,y,v);mesh.Lathe(p,wall.Lightened(.05f),Brick,great?20:8,new(r,0),new(r,h),new(r*1.09f,h+.03f),new(r*1.09f,h+.07f));
            int n=great?16:8;
            for(int i=0;i<n;i++){float a=Tau*(i+.5f)/n;var o=new Vector3(Cos(a),0,Sin(a))*r*(great?.99f:.935f);mesh.Beam(p+o+Vector3.Up*h*.20f,p+o+Vector3.Up*h*.82f,Tau*r/n*.36f,Night);}
            if(great){mesh.Dome(p+Vector3.Up*(h+.06f),r*1.04f,r*.72f,WeatheredLead,Lead,30,8);Finial(p+Vector3.Up*(h+.06f+r*.70f),r*.5f,true);}
            else{mesh.Lathe(p+Vector3.Up*(h+.06f),roof.Darkened(.03f),Tile,16,new(r*1.16f,0),new(r*.86f,r*.36f),new(r*.45f,r*.62f),new(.01f,r*.74f));Finial(p+Vector3.Up*(h+.04f+r*.74f),.24f,minaret);}
        }
        if(great){mesh.Box(0,high*.96f,0,.60f*w,.14f*w,.60f*w,wall.Lightened(.04f),Brick);Tower(0,0,high*.96f+.14f*w,.27f*w,.13f*w);}
        else Tower(0,0,high+.05f*w,.155f*w,.26f*w);
        if(domes>1)foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})Tower(a*.345f*w,b*.37f*d,low+.02f*w,.092f*w,.15f*w);
        foreach(int side in new[]{0,2,3})
        {
            foreach(int i in new[]{-1,0,1})Arch(hall,side,i*w*.32f,low*.30f,w*.085f,low*.46f,Night,.03f,OldBrick);
            // A great window in the gable, in three lights.
            var s=side==0?nave:transept;for(int i=-1;i<=1;i++)Arch(s with{W=s.W+.02f,D=s.D+.02f},side,i*arm*.26f,high*(i==0?.60f:.62f),arm*.17f,high*(i==0?.36f:.28f),Night,.03f,OldBrick);
        }
        foreach(var (u,r) in new[]{(0f,.15f),(-.30f,.10f),(.30f,.10f)})
        {
            mesh.Lathe(new(u*w,-.6f,-d/2),wall,Brick,9,new(r*w,0),new(r*w,low*(u==0?1.05f:.8f)+.6f),new(r*w*1.07f,low*(u==0?1.07f:.82f)+.6f));mesh.Lathe(new(u*w,low*(u==0?1.07f:.82f),-d/2),roof,Tile,9,new(r*w*1.12f,0),new(.01f,r*w*.6f));
            for(int k=0;k<3;k++){float a=-PI/2+(k-1)*.7f;var o=new Vector3(u*w+Cos(a)*r*w*.98f,0,-d/2+Sin(a)*r*w*.98f);mesh.Beam(o+Vector3.Up*low*.3f,o+Vector3.Up*low*.64f,r*w*.26f,Night);}
        }
        // Porch across the west front on old columns.
        float t=.20f*w;mesh.Box(0,-.7f,d/2+t/2,w,.76f,t,Uludag,Masonry);Posts(0,d/2+t-.05f,w*.95f,6,.05f,low*.66f,.055f*Max(1,w*.35f),Marble);LeanTo(0,d/2+t/2,w+.1f,t+.08f,low*.66f,low*.90f,roof);
        Arch(hall,0,0,.03f,w*.13f,low*.52f,new("33241a"),.035f,Marble);
        if(minaret)Minare(new(w/2+.10f,0,d/2-.12f*w),2.05f*w,Mathf.Clamp(.040f*w,.10f,.17f),1);
        Stamp(mask,new(x,z),w*1.1f,2);
    }

    // Timber-roofed basilica of the first Christian centuries: a tall nave lit by a clerestory between lower aisles.
    private void Nave(float x,float z,float yaw,float w,float d,bool five,bool minaret)
    {
        mesh.At(Surface(x,z),yaw);var wall=ByzantineWall.Lightened(.05f);var roof=new Color("ab5b3e");
        float h1=.26f*w,h2=.40f*w,h3=.60f*w,n=.38f*w;var outer=new Shell(0,0,w,d);
        mesh.Box(0,-1.4f,0,w+.12f,1.46f,d+.12f,Uludag.Darkened(.12f),Rubble);mesh.Box(0,0,0,w,h1,d,wall,Rubble);Banded(outer,.12f,h1,.24f);GableRoof(outer,h1,five?.30f:.36f,.09f,roof,wall,Rubble,true);
        if(five){var mid=new Shell(0,0,.68f*w,d*.98f);mesh.Box(0,h1,0,mid.W,h2-h1,mid.D,wall,Rubble);GableRoof(mid,h2,.34f,.07f,roof.Darkened(.04f),wall,Rubble,true);Row(mid,h1+.35f*(h2-h1)+.06f,(int)(d/.5f),(h2-h1)*.5f);}
        var nave=new Shell(0,0,n,d*.96f);mesh.Box(0,h1,0,n,h3-h1,nave.D,wall.Lightened(.03f),Rubble);GableRoof(nave,h3,.50f,.09f,roof.Lightened(.03f),wall,Rubble,true);
        Row(nave,h3-.17f*w,(int)(d/.52f),.125f*w);
        void Row(Shell s,float y,int count,float tall){foreach(int side in new[]{2,3})for(int i=0;i<count;i++)Arch(s,side,((i+.5f)/count-.5f)*s.D*.94f,y,s.D/count*.46f,tall,Night,.02f,OldBrick);}
        foreach(int side in new[]{2,3})for(int i=0;i<(int)(d/.7f);i++)Arch(outer,side,((i+.5f)/(int)(d/.7f)-.5f)*d*.94f,h1*.34f,.20f,h1*.42f,Night,.02f,OldBrick);
        foreach(int side in new[]{0,1})for(int row=0;row<2;row++)for(int i=-1;i<=1;i++)Arch(nave,side,i*n*.27f,h1*1.12f+.03f*w+row*.13f*w,n*.17f,.10f*w,Night,.02f,OldBrick);
        if(five)
        {
            var cross=new Shell(0,-d*.33f,w*1.18f,d*.20f);mesh.Box(0,-.8f,cross.Z,cross.W,h2+.8f,cross.D,wall,Rubble);Banded(cross,.12f,h2,.24f);GableRoof(cross,h2,.55f,.08f,roof,wall,Rubble);
            foreach(int side in new[]{2,3})foreach(int q in new[]{-1,1})Arch(cross,side,q*cross.D*.22f,h2*.5f,.24f,h2*.30f,Night,.02f,OldBrick);
        }
        mesh.Lathe(new(0,-.8f,-d/2),wall,Rubble,16,new(n*.46f,0),new(n*.46f,h2+.8f),new(n*.50f,h2+.85f));mesh.Lathe(new(0,h2+.05f,-d/2),roof,Tile,16,new(n*.53f,0),new(.01f,n*.30f));
        for(int k=0;k<5;k++){float a=-PI/2+(k-2)*.5f;var o=new Vector3(Cos(a)*n*.455f,0,-d/2+Sin(a)*n*.455f);mesh.Beam(o+Vector3.Up*h2*.42f,o+Vector3.Up*h2*.78f,n*.13f,Night);}
        float t=.13f*w;var front=new Shell(0,d/2+t/2,w,t);mesh.Box(0,-.8f,front.Z,w,h1*.9f+.8f,t,wall.Lightened(.04f),Rubble);LeanTo(0,d/2+t/2,w+.1f,t+.10f,h1*.90f,h1*1.20f,roof);
        for(int i=-2;i<=2;i++)Arch(front,0,i*w*.18f,.03f,i==0?w*.12f:w*.09f,h1*(i==0?.72f:.52f),i==0?new("33241a"):Night,.02f,Marble);
        if(minaret)Minare(new(w/2+.12f,0,d/2-.1f),1.55f*w,Mathf.Clamp(.032f*w,.11f,.17f),1);
        for(int i=0;i<8;i++){var p=mesh.World(new(R(-.5f,.5f)*w,0,d/2+t+R(.15f,.7f)));Person(p.X,p.Z,.08f);}
        Stamp(mask,new(x,z),Max(w,d)*.9f,2);
    }

    // Monastery behind a wall: a church, a range of cells with a wooden gallery, cisterns and peacocks' cypress garden.
    private void Cloister(float x,float z,float yaw,float w,float d)
    {
        mesh.At(Surface(x,z),yaw);var frame=mesh.Frame;var stone=Uludag.Darkened(.06f);
        foreach(int q in new[]{-1,1}){mesh.Box(q*w/2,-1.3f,0,.2f,2.2f,d,stone,Rubble);mesh.Box(0,-1.3f,q*d/2,w,2.2f,.2f,stone,Rubble);}
        var cells=new Shell(-w/2+.62f,0,1.0f,d-.5f);mesh.Box(cells.X,-.6f,0,1.0f,1.95f,cells.D,Whitewash,Plaster);GableRoof(cells,1.35f,.5f,.14f,Pick(ClayRoof),Whitewash,Plaster,true);
        for(int i=0;i<(int)(d/.6f);i++){float u=((i+.5f)/(int)(d/.6f)-.5f)*cells.D;Arch(cells,2,-u,.05f,.30f,.48f,Night,.02f,Marble);Window(cells,2,-u,.82f,.16f,.26f,Wood);mesh.Beam(new(cells.X+.72f,0,u),new(cells.X+.72f,1.2f,u),.045f,Wood);}
        mesh.Box(cells.X+.62f,.70f,0,.26f,.05f,cells.D,Wood);
        Arch(new(0,d/2,1.2f,.2f),0,w*.2f,-.05f,.55f,.85f,new("33241a"),.02f,Marble);
        var c=mesh.World(new(w*.16f,0,-d*.05f));Byzantine(c.X,c.Z,yaw,Min(w,d)*.46f,1,false);
        mesh.Frame=frame;foreach(var (u,v) in new[]{(.38f,.36f),(.40f,-.36f),(-.05f,.38f),(.05f,-.40f),(.42f,.05f)}){var p=mesh.World(new(u*w,0,v*d));Plant(R()<.7f?Cypress:Plane,p.X,p.Z,R(1.7f,2.6f));}
    }
}
