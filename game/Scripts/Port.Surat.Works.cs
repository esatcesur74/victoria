using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// The great buildings of Surat: river castle, great mosque, customs house, triple gate, garden tomb and the stone riverfront.
internal sealed partial class Port
{
    private static readonly Color RedStone=new("a8755a"), PaleStone=new("cdb794"), Limed=new("e2dacb"), Gilt=new("cfa955");
    private static readonly Vector2 TombAt=new(58,-.5f), CastleAt=new(13,1.9f);
    private static float FarBank(float x)=>Tapti(x)+13.6f+1.1f*Sin(x*.09f+1);

    // Swelling dome on a drum, with raised ribs, a lotus cap and a gilt spike.
    private void Onion(Vector3 p,float r,Color shell,Color drum,int ribs=16)
    {
        mesh.Lathe(p,drum,Masonry,24,new(r*.98f,0),new(r*.95f,r*.30f),new(r*1.04f,r*.33f),new(r*1.04f,r*.40f));
        Vector2[] line=[new(r*.93f,.38f*r),new(r*1.03f,.60f*r),new(r*1.05f,.82f*r),new(r*.96f,1.10f*r),new(r*.72f,1.38f*r),new(r*.40f,1.60f*r),new(r*.17f,1.74f*r)];
        mesh.Lathe(p,shell,Masonry,24,[.. line,new(.01f,1.80f*r)]);
        for(int i=0;i<ribs;i++)
        {
            float a=Tau*i/ribs;Vector3 At(Vector2 v)=>p+new Vector3(v.X*Cos(a),v.Y,v.X*Sin(a));
            for(int k=1;k<line.Length;k++)mesh.Beam(At(line[k-1]),At(line[k]),r*.045f,shell.Lightened(.05f));
        }
        mesh.Lathe(p+Vector3.Up*r*1.70f,shell.Darkened(.10f),Masonry,12,new(r*.15f,0),new(r*.27f,r*.05f),new(r*.12f,r*.13f),new(.01f,r*.16f));
        Finial(p+Vector3.Up*r*1.84f,r*.62f,false);
    }
    // Merlons cut to a point, set along one side of a block.
    private void Crest(Shell s,int side,float y,float size,Color tint,int layer=Masonry)
    {
        float len=side<2?s.W:s.D;int n=Math.Max(2,(int)(len/(size*1.45f)));
        for(int i=0;i<n;i++)
        {
            float u=((i+.5f)/n-.5f)*len;
            Vector3 P(float a,float h,float o)=>On(s,side,u+a*size/2,y+h*size,o);
            foreach(float o in new[]{0f,-size*.45f})
            {
                float q=o==0?1:-1;
                mesh.Face(P(-q,0,o),P(q,0,o),P(q,.85f,o),P(-q,.85f,o),tint,layer);mesh.Face(P(-q,.85f,o),P(q,.85f,o),P(0,1.45f,o),P(0,1.45f,o),tint,layer);
            }
            foreach(int q in new[]{-1,1})
            {
                Vector3 a=P(q,0,0),b=P(q,0,-size*.45f),c=P(q,.85f,-size*.45f),d=P(q,.85f,0),e=P(0,1.45f,-size*.45f),f=P(0,1.45f,0);
                if(q>0){mesh.Face(a,b,c,d,tint.Darkened(.08f),layer);mesh.Face(d,c,e,f,tint.Lightened(.05f),layer);}
                else{mesh.Face(b,a,d,c,tint.Darkened(.08f),layer);mesh.Face(c,d,f,e,tint.Lightened(.05f),layer);}
            }
        }
    }
    // Slender tower with two balconies under a domed lantern.
    private void MughalMinaret(Vector3 p,float h,float r,Color shaft,Color band,Color dome)
    {
        mesh.Lathe(p,shaft,Masonry,12,new(r*1.5f,-.4f),new(r*1.5f,h*.06f),new(r*1.12f,h*.08f),new(r*.86f,h*.80f));
        foreach(float t in new[]{.40f,.80f})
        {
            float q=r*Mathf.Lerp(1.12f,.86f,t/.8f);
            mesh.Lathe(p,band,Masonry,12,new(q,h*t-.10f),new(q*1.75f,h*t+.04f),new(q*1.75f,h*t+.17f),new(q*1.55f,h*t+.17f),new(q*1.55f,h*t+.06f),new(q*.6f,h*t+.06f));
        }
        for(int i=1;i<5;i++){float t=.08f+i*.145f,q=r*Mathf.Lerp(1.12f,.86f,t/.8f);mesh.Lathe(p,band,Masonry,12,new(q*1.02f,h*t),new(q*1.09f,h*t+.03f),new(q*1.02f,h*t+.06f));}
        for(int i=0;i<8;i++){float a=Tau*i/8;var v=new Vector3(Cos(a),0,Sin(a))*r*.72f;mesh.Beam(p+v+Vector3.Up*h*.80f,p+v+Vector3.Up*h*.935f,r*.20f,shaft);}
        mesh.Lathe(p,band,Masonry,12,new(r*1.25f,h*.93f),new(r*1.25f,h*.945f),new(r*.5f,h*.95f));
        mesh.Lathe(p+Vector3.Up*h*.945f,dome,Masonry,12,new(r*.82f,0),new(r*.95f,r*.45f),new(r*.72f,r*1.0f),new(r*.26f,r*1.42f),new(.01f,r*1.6f));
        Finial(p+Vector3.Up*(h*.945f+r*1.55f),r*1.6f,false);
    }

    // Red sandstone prayer hall under three ribbed marble domes, cloisters round the court and a tall gate over steps.
    private void GreatMosque(float x,float z,float yaw,float s)
    {
        const float w=10.4f,d=9.6f;var dark=new Color("2e2014");
        Claim(x,z,yaw,(w+.8f)*s,(d+2.2f)*s);
        Vector3 at=Surface(x,z);
        mesh.At(at,yaw);
        mesh.Box(0,-1,0,(w+.4f)*s,1.30f,(d+.4f)*s,RedStone.Darkened(.10f),Masonry);mesh.Box(0,.28f,0,(w+.2f)*s,.06f,(d+.2f)*s,new("c79b74"),Paving);
        const float y=.34f;float h=2.35f*s;
        var hall=new Shell(0,-3.0f*s,w*s,2.7f*s);
        mesh.Box(0,y,hall.Z,hall.W,h,hall.D,RedStone,Masonry);
        foreach(int i in new[]{-4,-3,-2,2,3,4})
        {
            Arch(hall,0,i*1.12f*s,y,.74f*s,1.42f*s,dark,.03f,Limed);
            Panel(hall,0,i*1.12f*s,y+1.74f*s,.62f*s,.34f*s,.02f,PaleStone,Masonry);
        }
        for(int side=1;side<4;side++)for(int i=-3;i<=3;i++){float len=side==1?hall.W:hall.D;Arch(hall,side,i*len/7.4f,y+.30f*s,Min(.62f*s,len/9),1.2f*s,new("33241a"),.02f,PaleStone);}
        Course(hall,y+1.58f*s,.05f,.05f,Limed,Masonry);Course(hall,y+h-.10f*s,.10f,.16f,PaleStone,Masonry);
        for(int side=0;side<4;side++)Crest(hall,side,y+h,.17f*s,PaleStone);
        // The great arch stands before the hall and rises above it.
        var front=new Shell(0,hall.Z+.32f*s,2.9f*s,hall.D+.5f*s);
        mesh.Box(0,y,front.Z,front.W,h+.85f*s,front.D,RedStone.Lightened(.05f),Masonry);
        Panel(front,0,0,y+.02f,2.5f*s,h+.42f*s,.015f,Limed,Masonry);Panel(front,0,0,y+.02f,2.26f*s,h+.30f*s,.022f,RedStone,Masonry);
        Arch(front,0,0,y,1.50f*s,2.34f*s,dark,.035f,Limed);
        Course(front,y+h+.78f*s,.09f,.10f,PaleStone,Masonry);Crest(front,0,y+h+.87f*s,.17f*s,PaleStone);Crest(front,1,y+h+.87f*s,.17f*s,PaleStone);
        foreach(int q in new[]{-1,1})Chhatri(q*1.25f*s,y+h+.86f*s,front.Z+front.D/2-.24f*s,.42f*s,PaleStone,Limed);
        Onion(new(0,y+h+.05f,hall.Z-.35f*s),1.32f*s,Limed,PaleStone,20);foreach(int q in new[]{-1,1})Onion(new(q*3.15f*s,y+h+.02f,hall.Z),.98f*s,Limed,PaleStone);
        foreach(int q in new[]{-1,1})MughalMinaret(new(q*(w/2+.02f)*s,y,hall.Z+hall.D/2),6.4f*s,.40f*s,RedStone.Lightened(.04f),Limed,Limed);
        // Cloisters.
        foreach(int q in new[]{-1,1})
        {
            var side=new Shell(q*(w/2-.42f)*s,1.55f*s,.84f*s,6.4f*s);
            mesh.Box(side.X,y,side.Z,side.W,1.05f*s,side.D,RedStone.Lightened(.03f),Masonry);
            for(int i=-4;i<=4;i++){Arch(side,q>0?3:2,i*.70f*s,y,.44f*s,.80f*s,dark,.02f,PaleStone);Arch(side,q>0?2:3,i*.70f*s,y+.1f,.34f*s,.64f*s,new("33241a"),.02f,PaleStone);}
            Course(side,y+.98f*s,.06f,.09f,PaleStone,Masonry);
            for(int i=-3;i<=3;i++)mesh.Dome(new(side.X,y+1.05f*s,side.Z+i*.90f*s),.36f*s,.30f*s,Limed,Masonry,12,4);
            Chhatri(side.X,y+1.05f*s,side.Z+side.D/2-.3f*s,.62f*s,PaleStone,Limed);
        }
        var fore=new Shell(0,(d/2-.35f)*s,(w-.2f)*s,.70f*s);
        mesh.Box(0,y,fore.Z,fore.W,1.05f*s,fore.D,RedStone.Lightened(.03f),Masonry);Course(fore,y+.98f*s,.06f,.09f,PaleStone,Masonry);
        for(int i=-6;i<=6;i++)if(Abs(i)>1)foreach(int side in new[]{0,1})Arch(fore,side,i*.74f*s,y,.44f*s,.80f*s,side==1?dark:new("33241a"),.02f,PaleStone);
        for(int side=0;side<2;side++)Crest(fore,side,y+1.05f*s,.13f*s,PaleStone);
        var gate=new Shell(0,fore.Z,2.1f*s,1.15f*s);
        mesh.Box(0,y,gate.Z,gate.W,2.25f*s,gate.D,RedStone.Lightened(.06f),Masonry);
        foreach(int side in new[]{0,1}){Panel(gate,side,0,y,1.72f*s,1.98f*s,.012f,Limed,Masonry);Panel(gate,side,0,y,1.56f*s,1.90f*s,.02f,RedStone,Masonry);Arch(gate,side,0,y,.98f*s,1.62f*s,dark,.03f,Limed);}
        Course(gate,y+2.18f*s,.08f,.10f,PaleStone,Masonry);for(int side=0;side<4;side++)Crest(gate,side,y+2.26f*s,.14f*s,PaleStone);
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})Chhatri(i*.84f*s,y+2.26f*s,gate.Z+j*.36f*s,.36f*s,PaleStone,Limed);
        for(int i=0;i<4;i++)mesh.Box(0,-.7f,gate.Z+gate.D/2+(.10f+i*.20f)*s,(1.9f+.3f*i)*s,1.04f-.18f*i,.22f*s,PaleStone.Darkened(.05f*(i%2)),Masonry);
        // Basin for the ablutions, paths of pale stone, trees in tubs.
        mesh.Box(0,y-.02f,1.5f*s,2.5f*s,.12f,2.1f*s,Limed,Masonry);mesh.Box(0,y+.06f,1.5f*s,2.2f*s,.06f,1.8f*s,new("2f7276"),Pool);
        mesh.Box(0,y-.05f,1.4f*s,.7f*s,.06f,6.2f*s,Limed.Darkened(.06f),Paving);
        for(int i=0;i<22;i++){var p=mesh.World(new(R(-3.9f,3.9f)*s,y,R(-.9f,3.9f)*s));if(Abs(p.X-at.X)>1.4f*s||Abs(p.Z-at.Z-1.5f*s)>1.2f*s)Stand(new(p.X,at.Y+y,p.Z),R(0,Tau),Attire());}
        Stamp(mask,new(x,z),11*s,2);
    }

    // Four-square river castle: a low gun wall, high curtains between drum towers and the governor's palace within.
    private void RiverCastle()
    {
        float cx=CastleAt.X,cz=CastleAt.Y;const float half=3.9f,rim=5.7f,h=3.3f;
        Claim(cx,cz,0,2*rim+2.2f,2*rim+2.2f);
        var ground=Surface(cx,cz-2);var centre=new Vector3(cx,ground.Y,cz);var stone=new Color("a87c5e");var band=new Color("c9b08a");var dark=new Color("2a1d14");
        for(int i=0;i<4;i++)
        {
            float a=i*PI/2;
            // Outer wall, with guns behind it.
            mesh.At(centre+new Vector3(rim*Sin(a),0,rim*Cos(a)),a);
            var low=new Shell(0,0,2*rim,.62f);
            mesh.Box(0,-2.4f,0,2*rim,3.6f,.62f,stone.Darkened(.10f),Rubble);mesh.Box(0,1.16f,0,2*rim,.08f,.72f,band.Darkened(.08f),Masonry);
            Crest(low,0,1.24f,.26f,stone.Lightened(.03f));
            for(int k=-4;k<=4;k++)if(k!=0||i!=3)Panel(low,0,k*1.12f,.52f,.20f,.20f,.015f,dark,Plaster);
            mesh.Lathe(new(rim,-2.4f,0),stone.Darkened(.05f),Rubble,18,new(1.05f,0),new(.90f,3.9f),new(1.0f,4.0f),new(1.0f,4.16f),new(.78f,4.16f),new(.78f,3.95f),new(.01f,3.95f));
            var knob=centre+new Vector3(rim,0,0).Rotated(Vector3.Up,a)+new Vector3(rim*Sin(a),0,rim*Cos(a));
            for(int k=0;k<9;k++){float t=Tau*k/9;mesh.At(knob+new Vector3(.88f*Cos(t),1.74f,.88f*Sin(t)),-t);mesh.Box(0,0,0,.18f,.30f,.30f,stone.Lightened(.03f),Masonry);}
            // Curtain.
            mesh.At(centre+new Vector3(half*Sin(a),0,half*Cos(a)),a);
            var wall=new Shell(0,0,2*half,.8f);
            mesh.Box(0,-1.4f,0,2*half,h+1.4f,.8f,stone,Rubble);mesh.Box(0,-1.4f,0,2*half,1.9f,1.0f,stone.Darkened(.08f),Rubble);
            foreach(float y in new[]{.52f,1.75f,h-.12f})mesh.Box(0,y,0,2*half,.09f,y>3?1.02f:.92f,band,Masonry);
            for(int k=-3;k<=3;k++)
            {
                Arch(wall,0,k*.86f,.78f,.50f,.80f,stone.Darkened(.16f).Lerp(new("6a4630"),.3f),.02f,band);
                Panel(wall,0,k*.86f+.43f,2.25f,.09f,.40f,.02f,dark,Plaster);
            }
            Crest(wall,0,h-.03f,.32f,stone.Lightened(.06f));
            mesh.Box(0,h-.10f,-.55f,2*half,.08f,.5f,new("b59c7c"),Paving);
            // Drum tower with a gallery and a domed kiosk.
            var foot=new Vector3(half,-1.4f,0);
            mesh.Lathe(foot,stone.Lightened(.03f),Rubble,24,new(1.52f,0),new(1.26f,1.9f),new(1.18f,5.7f),new(1.42f,5.95f),new(1.42f,6.18f),new(1.22f,6.18f),new(1.22f,5.95f),new(.01f,5.96f));
            foreach(float y in new[]{1.95f,3.2f,5.1f})mesh.Lathe(foot,band,Masonry,24,new(1.20f,y),new(1.31f,y+.03f),new(1.31f,y+.12f),new(1.18f,y+.15f));
            for(int k=0;k<8;k++){float t=Tau*k/8+.2f;mesh.Beam(foot+new Vector3(1.17f*Cos(t),5.40f,1.17f*Sin(t)),foot+new Vector3(1.38f*Cos(t),5.92f,1.38f*Sin(t)),.10f,band.Darkened(.1f));}
            var corner=centre+new Vector3(half,0,0).Rotated(Vector3.Up,a)+new Vector3(half*Sin(a),0,half*Cos(a));
            for(int k=0;k<12;k++){float t=Tau*k/12;mesh.At(corner+new Vector3(1.32f*Cos(t),4.76f,1.32f*Sin(t)),-t);mesh.Box(0,0,0,.18f,.34f,.38f,stone.Lightened(.07f),Masonry);}
            mesh.At(corner);
            for(int k=0;k<6;k++){float t=Tau*k/6;mesh.Beam(new(.62f*Cos(t),4.5f,.62f*Sin(t)),new(.62f*Cos(t),5.5f,.62f*Sin(t)),.11f,band);}
            mesh.Lathe(new(0,5.48f,0),band,Masonry,12,new(.95f,0),new(.95f,.07f),new(.4f,.10f));mesh.Lathe(new(0,5.55f,0),Limed,Masonry,16,new(.62f,0),new(.70f,.22f),new(.54f,.56f),new(.20f,.82f),new(.01f,.92f));Finial(new(0,6.44f,0),.62f,false);
        }
        // Governor's palace.
        mesh.At(centre);
        mesh.Box(0,-.3f,0,2*half-.8f,.40f,2*half-.8f,new("b8a081"),Paving);
        var keep=new Shell(-.9f,-1.0f,3.6f,2.7f);
        mesh.Box(keep.X,0,keep.Z,keep.W,4.5f,keep.D,new Color("cfa278"),Plaster);
        for(int f=0;f<3;f++)
        {
            foreach(int side in new[]{0,1,2,3})for(int i=-1;i<=1;i++)Arch(keep,side,i*(side<2?1.08f:.80f),.28f+f*1.45f,.46f,.92f,new("33241a"),.025f,Limed);
            Course(keep,1.38f+f*1.45f,.07f,f==2?.22f:.10f,Limed,Masonry);
        }
        for(int side=0;side<4;side++)Crest(keep,side,4.42f,.20f,Limed);
        Onion(new(keep.X,4.5f,keep.Z),.92f,Limed,band);foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})Chhatri(keep.X+i*1.5f,4.5f,keep.Z+j*1.05f,.56f,band,Limed);
        var wing=new Shell(1.9f,.9f,2.2f,3.4f);
        mesh.Box(wing.X,0,wing.Z,wing.W,2.6f,wing.D,new Color("c86f4a"),Plaster);Row(wing,3,4,1.5f,.22f,.5f,Teak[0],null,0);Row(wing,3,4,.3f,.22f,.6f,Teak[0],null,0);HipRoof(wing,2.6f,.62f,.20f,new("a0583a"));
        var barrack=new Shell(-1.4f,1.9f,3.0f,1.2f);mesh.Box(barrack.X,0,barrack.Z,barrack.W,1.5f,barrack.D,Limed,Plaster);Row(barrack,1,4,.5f,.2f,.5f,Teak[1]);GableRoof(barrack,1.5f,.60f,.16f,new("a8643f"),Limed,Plaster);
        // Water gate towards the quay, land gate towards the green.
        foreach(var (turn,reach) in new[]{(0f,half),(-PI/2,half),(0f,rim),(-PI/2,rim)})
        {
            bool outer=reach==rim;float w=outer?1.7f:2.3f,t=outer?2.0f:4.2f;
            mesh.At(centre+new Vector3(reach*Sin(turn),0,reach*Cos(turn)),turn);var g=new Shell(0,.1f,w,1.2f);
            mesh.Box(0,-1.2f,.1f,w,t+1.2f,1.2f,stone.Lightened(.10f),Masonry);Panel(g,0,0,0,w*.78f,t*.86f,.012f,band,Masonry);Panel(g,0,0,0,w*.70f,t*.82f,.02f,stone.Lightened(.10f),Masonry);
            Arch(g,0,0,0,w*.46f,t*(outer?.68f:.52f),dark,.03f,band);if(!outer)Oriel(g,0,0,2.72f,.95f,.72f,.26f,band,Limed,true);
            Course(g,t-.06f,.08f,.10f,band,Masonry);for(int side=0;side<4;side++)Crest(g,side,t,.18f,band);
            if(!outer)foreach(int q in new[]{-1,1})Chhatri(q*.82f,t,.35f,.52f,band,Limed);
        }
        mesh.At(centre);
        foreach(var (u,v,k,c) in new[]{(keep.X,keep.Z,6.6f,"b23a2b"),(half,half,7.0f,"3d7a4e"),(-half,half,7.0f,"d8a03a"),(half,-half,7.0f,"b23a2b"),(-half,-half,7.0f,"3d7a4e")})Banner(u,k,v,1.5f,new(c));
        Plant(Palm,cx-2.5f,cz+.3f,2.4f);Plant(Mango,cx+.4f,cz+.9f,1.5f);
        for(int i=0;i<16;i++)Stand(centre+new Vector3(R(-2.9f,2.9f),.1f,R(.2f,1.1f)),R(0,Tau),Attire());
        Stamp(mask,CastleAt,15,2);
    }

    // The customs house on its own quay: every bale and purse that lands in the empire passes through it.
    private void Furza(float x,float z,float yaw)
    {
        const float w=8.2f,d=2.7f,h=2.5f;var s=new Shell(0,0,w,d);var wall=new Color("c69a72");var dark=new Color("2e2014");
        mesh.At(Surface(x,z),yaw);
        mesh.Box(0,-.3f,0,w+.5f,.46f,d+.5f,PaleStone.Darkened(.1f),Masonry);mesh.Box(0,.1f,0,w,h,d,wall,Masonry);
        foreach(int side in new[]{0,1})for(int i=-4;i<=4;i++)
        {
            if(Abs(i)<1)continue;
            Arch(s,side,i*.86f,.16f,.58f,1.00f,dark,.02f,Limed);if(i%2!=0)Oriel(s,side,i*.86f,1.52f,.56f,.62f,.22f,Limed,PaleStone,true);else Arch(s,side,i*.86f,1.58f,.36f,.66f,new("33241a"),.02f,Limed);
        }
        foreach(int side in new[]{2,3})for(int i=-1;i<=1;i++){Arch(s,side,i*.80f,.16f,.52f,.95f,dark,.02f,Limed);Arch(s,side,i*.80f,1.58f,.34f,.64f,new("33241a"),.02f,Limed);}
        Course(s,1.30f,.07f,.07f,Limed,Masonry);Course(s,h+.02f,.09f,.24f,PaleStone,Masonry);for(int side=0;side<4;side++)Crest(s,side,h+.10f,.17f,Limed);
        mesh.Box(0,h+.06f,0,w-.2f,.05f,d-.2f,new("b8a488"),Paving);
        var gate=new Shell(0,0,2.1f,d+.7f);mesh.Box(0,.1f,0,gate.W,h+.9f,gate.D,wall.Lightened(.08f),Masonry);
        foreach(int side in new[]{0,1}){Panel(gate,side,0,.16f,1.74f,2.9f,.012f,Limed,Masonry);Panel(gate,side,0,.16f,1.60f,2.82f,.02f,wall,Masonry);Arch(gate,side,0,.14f,1.10f,2.0f,dark,.03f,Limed);Oriel(gate,side,0,2.32f,.9f,.55f,.2f,Limed,PaleStone,true);}
        Course(gate,h+.92f,.08f,.12f,PaleStone,Masonry);for(int side=0;side<4;side++)Crest(gate,side,h+1.0f,.17f,Limed);
        Onion(new(0,h+1.0f,0),.72f,Limed,PaleStone,14);
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){Chhatri(i*.84f,h+1.0f,j*(gate.D/2-.24f),.42f,PaleStone,Limed);Chhatri(i*(w/2-.38f),h+.12f,j*(d/2-.36f),.66f,PaleStone,Limed);}
        foreach(int q in new[]{-1,1})Banner(q*(w/2-.38f),h+1.1f,0,1.7f,q>0?new("b23a2b"):new("3d7a4e"));
        Claim(x,z,yaw,w+.6f,d+1.0f);
    }

    // Three arches across the bazaar street, with kiosks on the walk above them.
    private void TripleGate(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);const float w=5.4f,d=1.15f,h=2.55f;var stone=new Color("bb9068");
        foreach(var (u,b) in new[]{(-2.45f,.5f),(-.98f,.56f),(.98f,.56f),(2.45f,.5f)})
        {
            mesh.Box(u,-.8f,0,b,h+.8f,d,stone,Masonry);var p=mesh.World(new(u,0,0));Claim(p.X,p.Z,yaw,b,d+.3f);
            foreach(int q in new[]{-1,1})mesh.Lathe(new(u,-.2f,q*(d/2)),stone.Lightened(.05f),Masonry,8,new(b*.42f,0),new(b*.36f,.5f),new(b*.32f,h+.1f));
        }
        void Bay(float u,float span,float crown)
        {
            // Pointed arch cut through the depth of the gate.
            float spring=crown-span*.62f;Vector2 L(float t){float a=t*PI;return new(-span/2*Cos(a),spring+span*.62f*Pow(Sin(a),.8f));}
            for(int i=0;i<10;i++)
            {
                Vector2 a=L(i/10f),b=L((i+1)/10f);
                mesh.Face(new(u+a.X,a.Y,d/2),new(u+b.X,b.Y,d/2),new(u+b.X,h,d/2),new(u+a.X,h,d/2),stone,Masonry);
                mesh.Face(new(u+b.X,b.Y,-d/2),new(u+a.X,a.Y,-d/2),new(u+a.X,h,-d/2),new(u+b.X,h,-d/2),stone,Masonry);
                mesh.Face(new(u+b.X,b.Y,d/2),new(u+a.X,a.Y,d/2),new(u+a.X,a.Y,-d/2),new(u+b.X,b.Y,-d/2),stone.Darkened(.12f),Masonry);
                mesh.Beam(new(u+a.X,a.Y,d/2+.02f),new(u+b.X,b.Y,d/2+.02f),.07f,Limed);
            }
        }
        Bay(0,1.40f,2.15f);foreach(int q in new[]{-1,1})Bay(q*1.73f,.94f,1.65f);
        var top=new Shell(0,0,w,d);mesh.Box(0,h,0,w+.2f,.10f,d+.24f,Limed,Masonry);for(int side=0;side<4;side++)Crest(top,side,h+.10f,.18f,Limed);
        foreach(float u in new[]{-1.73f,1.73f})Chhatri(u,h+.1f,0,.84f,stone.Lightened(.1f),Limed);Chhatri(0,h+.1f,0,1.10f,stone.Lightened(.1f),Limed);
        Stamp(mask,new(x,z),5,2);
    }

    // A nobleman's tomb in its walled garden, quartered by channels of water.
    private void GardenTomb(Vector2 at)
    {
        const float half=7.4f;Claim(at.X,at.Y,0,2*half+1,2*half+1);var o=Surface(at.X,at.Y);
        mesh.At(o);
        for(int i=0;i<4;i++)
        {
            float a=i*PI/2;mesh.At(o+new Vector3(half*Sin(a),0,half*Cos(a)),a);var wall=new Shell(0,0,2*half,.34f);
            mesh.Box(0,-1.2f,0,2*half,2.1f,.34f,RedStone,Masonry);mesh.Box(0,.88f,0,2*half,.07f,.46f,PaleStone,Masonry);Crest(wall,0,.95f,.20f,PaleStone);
            for(int k=-7;k<=7;k++)if(k!=0)foreach(int side in new[]{0,1})Arch(wall,side,k*.94f,.12f,.52f,.64f,RedStone.Darkened(.18f),.02f,PaleStone);
            mesh.Box(half,-1.2f,0,1.2f,2.8f,1.2f,RedStone.Lightened(.04f),Masonry);Chhatri(half,1.6f,0,1.15f,PaleStone,Limed);
            var g=new Shell(0,0,1.9f,1.1f);mesh.Box(0,-.8f,0,g.W,2.8f,g.D,RedStone.Lightened(.06f),Masonry);foreach(int side in new[]{0,1}){Panel(g,side,0,0,1.5f,1.75f,.012f,Limed,Masonry);Arch(g,side,0,0,.90f,1.44f,new("2e2014"),.03f,PaleStone);}Crest(g,0,2.0f,.16f,PaleStone);Crest(g,1,2.0f,.16f,PaleStone);
            foreach(int q in new[]{-1,1})Chhatri(q*.70f,2.0f,0,.40f,PaleStone,Limed);
        }
        mesh.At(o);
        foreach(bool across in new[]{false,true})
        {
            float a=across?2*half-1.2f:1.3f,b=across?1.3f:2*half-1.2f;mesh.Box(0,-.1f,0,a,.17f+(across?.005f:0),b,PaleStone,Paving);
            foreach(int q in new[]{-1,1}){float m=q*(half/2+1.1f);mesh.Box(across?m:0,.02f,across?0:m,across?half-2.6f:.46f,.07f,across?.46f:half-2.6f,new("2f7276"),Pool);}
        }
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})
        {
            mesh.Box(i*3.9f,-.1f,j*3.9f,5.2f,.13f,5.2f,new("5d7a38"),Crop);
            for(int k=0;k<6;k++){float t=1.1f+k*1.0f;Plant(Cypress,at.X+i*1.0f,at.Y+j*t,1.7f);Plant(Cypress,at.X+i*t,at.Y+j*1.0f,1.7f);}
            foreach(var (u,v) in new[]{(3.2f,3.2f),(5.6f,3.0f),(3.0f,5.6f),(5.5f,5.5f)})Plant(R()<.5f?Orchard:R()<.5f?Palm:Mango,at.X+i*u,at.Y+j*v,R(1.2f,1.9f));
        }
        mesh.Box(0,-.2f,0,5.6f,.75f,5.6f,RedStone,Masonry);mesh.Box(0,.55f,0,5.7f,.08f,5.7f,PaleStone,Masonry);
        foreach(int side in new[]{0,1,2,3})for(int k=-2;k<=2;k++)Arch(new(0,0,5.6f,5.6f),side,k*1.05f,.0f,.56f,.46f,new("33241a"),.02f,PaleStone);
        var body=new Shell(0,0,3.6f,3.6f);mesh.Box(0,.6f,0,3.6f,2.5f,3.6f,Limed.Darkened(.03f),Masonry);
        for(int side=0;side<4;side++)
        {
            Panel(body,side,0,.6f,1.62f,2.36f,.03f,RedStone,Masonry);Arch(body,side,0,.6f,1.06f,1.82f,new("2e2014"),.05f,Limed);
            foreach(int q in new[]{-1,1})foreach(float y in new[]{.75f,1.90f}){Panel(body,side,q*1.32f,y-.06f,.62f,1.02f,.012f,RedStone,Masonry);Arch(body,side,q*1.32f,y,.42f,.82f,new("33241a"),.03f,Limed);}
            Crest(body,side,3.18f,.18f,PaleStone);
        }
        Course(body,3.08f,.10f,.14f,PaleStone,Masonry);
        Onion(new(0,3.12f,0),1.36f,Limed,PaleStone,20);foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){Chhatri(i*1.42f,3.18f,j*1.42f,.72f,PaleStone,Limed);MughalMinaret(new(i*2.6f,.6f,j*2.6f),3.9f,.20f,Limed.Darkened(.03f),RedStone,Limed);}
        for(int i=0;i<16;i++)Person(at.X+R(-6,6),at.Y+R(-.4f,.4f)+(R()<.5f?-3.6f:3.6f),.06f);
        for(float x=-half;x<=half;x+=.7f)for(float z=-half;z<=half;z+=.7f)Stamp(mask,at+new Vector2(x,z),1.6f,3);
    }

    // Stone quays between the bathing steps, warehouses' landing stages and two piers for the river trade.
    private void SuratRiverfront()
    {
        float Edge(float x)=>Tapti(x)-7.6f;
        foreach(var (x,w) in new[]{(-34.5f,4.4f),(-14.2f,7.0f),(27.6f,5.4f)})Ghat(Edge,x,w);
        foreach(var (from,to) in new[]{(-30.6f,-19.4f),(-9.2f,18.6f),(20.6f,23.8f),(31.6f,40.0f)})
        {
            int n=Math.Max(1,(int)Round((to-from)/3.7f));float step=(to-from)/n;
            for(int i=0;i<n;i++)
            {
                float a=from+i*step,b=a+step,m=(a+b)/2;Vector2 p=new(a,Edge(a)),q=new(b,Edge(b));
                Platform((p+q)/2+new Vector2(0,-.15f),Atan2(-(q-p).Y,b-a),p.DistanceTo(q)+.22f,2.5f,true,.80f);
                stands.Add(new(m,Edge(m)+.72f,.12f));lanterns.Add(new(m,Edge(m)+.72f));mesh.At(new(m,.80f,Edge(m)+.72f));Lantern(Vector3.Zero,1.05f,true);
            }
        }
        float fx=-1.8f,fz=Edge(fx)+2.6f,turn=Atan2(-(Edge(3)-Edge(-7)),10);
        Platform(new(fx,fz),turn,12.4f,5.6f,true);Furza(fx,fz+.1f,turn);
        Mole(new Vector2(fx+3.6f,fz+2.6f),turn+.10f,6.6f,2.3f,4,true,false);
        Mole(new Vector2(-24.6f,Edge(-24.6f)+.6f),.12f,6.4f,2.1f,4,false,true);
        Mole(new Vector2(35.4f,Edge(35.4f)+.6f),-.08f,5.6f,2.0f,3,true,false);
        for(int i=0;i<6;i++){var at=new Vector2(fx+R(-5.6f,5.6f),fz+R(1.9f,2.3f));if(Free(at,.6f))Consignment(at,turn,random.Next(0,6));}
        for(int i=0;i<60;i++){var at=new Vector2(fx+R(-5.8f,5.8f),fz+(R()<.6f?R(1.6f,2.5f):R(-2.5f,-1.9f)));if(Free(at,.12f))Person(at.X,at.Y);}
    }

    // Rander, the older town across the river: thatch and tiles among palms, a small mosque, boats on the sand.
    private void Rander()
    {
        var lots=new Fabric(Style.Gujarati,new(1.3f,2.2f),new(1.4f,2.2f),new(.1f,.5f),.12f);
        float Village(Vector2 p)=>1-Rise(.72f,1.05f,new Vector2((p.X+24)/17,(p.Y-FarBank(p.X)-5.5f)/5.5f).Length());
        MughalMosque(-23,FarBank(-23)+6.6f,PI,.62f);
        Street(.40f,[.. Enumerable.Range(0,9).Select(i=>-44+i*5f).Select(x=>new Vector2(x,FarBank(x)+3.3f+.3f*Sin(x)))]);
        Frontage(streets[^1].Line,.40f,lots,p=>.9f*Village(p));
        for(int i=0;i<420;i++)
        {
            float x=R(-42,-6),z=FarBank(x)+R(1.6f,11),a=R(-.5f,.5f),b=R(1.2f,1.9f),d=R(1.2f,1.8f);
            if(R()>Village(new(x,z))||!Fits(x,z,a,b+.3f,d+.3f,.8f))continue;
            Claim(x,z,a,b,d);Home(Style.Gujarati,x,z,a,b,d,R()<.5f?-.6f:.2f);
        }
        Quayside(FarBank,-42,40,1,6,0,false,11,7,1,2,5);
    }
}
