using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

internal sealed partial class Port
{
    private static readonly Color LeadGrey=new("8e979b"), Ashlar=new("cfc2a6"), Marble=new("e4ddcd"), Plank=new("8a7458");

    // Round-headed opening on a wall, drawn as a fan.
    private void Arch(Shell s,int side,float u,float y,float w,float h,Color fill,float proud=.02f,Color? rim=null)
    {
        if(rim is Color c)Arch(s,side,u,y,w+.13f,h+.07f,c,proud*.5f);
        // Near-black grey stands for an open arch, browns for its plank doors.
        int layer=w<.75f&&fill.Luminance<.2f&&fill.R-fill.B<.10f?Plaster:0;   // worn plaster would show on a wide gate
        float spring=h-w/2;
        Panel(s,side,u,y,w,spring,proud,fill,layer);
        int mark=mesh.Mark;
        for(int i=0;i<6;i++)
        {
            float a=PI*i/6,b=PI*(i+1)/6,x0=w/2*Cos(a),x1=w/2*Cos(b),h0=w/2*Sin(a),h1=w/2*Sin(b);
            Vector3 P(float t,float v)
            {
                float v2=y+spring+v;
                return side switch{0=>new(s.X+u+t,v2,s.Z+s.D/2+proud),1=>new(s.X-u-t,v2,s.Z-s.D/2-proud),
                    2=>new(s.X+s.W/2+proud,v2,s.Z-u-t),_=>new(s.X-s.W/2-proud,v2,s.Z+u+t)};
            }
            mesh.Face(P(x1,0),P(x0,0),P(x0,h0),P(x1,h1),fill,layer);
        }
        if(proud<.06f)mesh.Flat(mark);
    }
    // Gilt spike: a stack of turned bulbs, with a crescent on Ottoman and Persian domes.
    private void Finial(Vector3 p,float h,bool crescent)
    {
        var gilt=new Color("a98a4a");
        mesh.Lathe(p,gilt,Lead,8,new(h*.10f,-h*.06f),new(h*.05f,h*.08f),new(h*.15f,h*.20f),new(h*.13f,h*.28f),new(h*.035f,h*.37f),new(h*.10f,h*.46f),new(h*.03f,h*.56f),new(h*.06f,h*.63f),new(h*.02f,h*.70f),new(.002f,h*(crescent?.76f:1f)));
        if(!crescent)return;
        for(int i=0;i<8;i++)
        {
            // Open at the top, thick at the foot.
            float a=Mathf.Lerp(-1.25f,PI+1.25f,i/8f),b=Mathf.Lerp(-1.25f,PI+1.25f,(i+1)/8f);
            Vector3 At(float t)=>p+new Vector3(-Cos(t)*h*.13f,h*.89f-Sin(t)*h*.13f,0);
            mesh.Beam(At(a),At(b),h*(.055f-.010f*Abs(i-3.5f)),gilt);
        }
    }
    private void Cupola(float x,float y,float z,float radius,Color metal,int layer=Lead)
    {
        mesh.Lathe(new(x,y,z),Ashlar,Masonry,16,new(radius*1.04f,0),new(radius*1.04f,radius*.26f));
        mesh.Dome(new(x,y+radius*.24f,z),radius,radius*.74f,metal,layer,18,6);
        Finial(new Vector3(x,y+radius*.97f,z),Mathf.Clamp(radius*.42f,.12f,.62f),true);
    }

    private void Minaret(Vector3 p,float height,Color stone,float r=.30f)
    {
        mesh.Box(p.X,p.Y-.9f,p.Z,r*2.5f,2.1f,r*2.5f,stone,Masonry);
        float g=height*.66f;
        mesh.Lathe(p,stone,Masonry,16,new(r*1.25f,1.2f),new(r,1.6f),new(r*.86f,g),new(r*1.05f,g+.10f),new(r*1.75f,g+.36f),new(r*1.75f,g+.66f));
        mesh.Lathe(p,stone,Masonry,16,new(r*1.62f,g+.66f),new(r*1.62f,g+.38f));
        mesh.Lathe(p,stone,Masonry,16,new(r*.72f,g+.36f),new(r*.68f,height*.86f));
        mesh.Lathe(p,LeadGrey,Lead,16,new(r*.86f,height*.86f),new(r*.5f,height*.95f),new(.01f,height*1.05f));
        Finial(p+Vector3.Up*height*1.035f,height*.075f,true);
    }

    private void Mosque(float x,float z,float yaw=-.22f,float size=1)
    {
        mesh.At(Surface(x,z),yaw);
        float w=4.3f*size,h=2.15f*size;
        var hall=new Shell(0,-.9f*size,w,w);
        mesh.Box(0,-1.2f,.5f*size,6.4f*size,1.32f,7.6f*size,Ashlar.Darkened(.06f),Masonry);
        mesh.Box(hall.X,0,hall.Z,w,h,w,Ashlar,Masonry);
        mesh.Box(hall.X,h,hall.Z,w+.12f,.09f,w+.12f,Marble,Masonry);
        // Raised square, octagonal drum and the great dome with its corner turrets.
        mesh.Box(hall.X,h,hall.Z,w*.86f,.44f*size,w*.86f,Ashlar,Masonry);
        foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})
        {
            var t=new Vector3(a*w*.40f,h+.05f,hall.Z+b*w*.40f);
            mesh.Lathe(t,Ashlar,Masonry,8,new(.27f*size,0),new(.25f*size,.72f*size));
            mesh.Dome(t+Vector3.Up*.70f*size,.29f*size,.34f*size,LeadGrey,Lead,12,4);
        }
        var drum=new Vector3(0,h+.42f*size,hall.Z);
        mesh.Lathe(drum,Ashlar,Masonry,24,new(1.80f*size,0),new(1.80f*size,.46f*size),new(1.88f*size,.50f*size));
        for(int i=0;i<16;i++)
        {
            float a=Tau*(i+.5f)/16;var v=new Vector3(Cos(a),0,Sin(a));
            mesh.Beam(drum+v*1.815f*size+Vector3.Up*.10f*size,drum+v*1.815f*size+Vector3.Up*.36f*size,.12f*size,new("2b2f33"));
        }
        mesh.Dome(drum+Vector3.Up*.48f*size,1.84f*size,1.42f*size,LeadGrey,Lead,40,12);
        mesh.Beam(drum+Vector3.Up*1.88f*size,drum+Vector3.Up*2.35f*size,.05f,new("cfae62"));
        for(int side=1;side<4;side++)
        {
            for(int i=-1;i<=1;i++)
            {
                Window(hall,side,i*w*.29f,.32f*size,.28f*size,.62f*size,Marble);
                Arch(hall,side,i*w*.29f,1.28f*size,.24f*size,.50f*size,new("20262b"),.02f,Marble);
            }
        }
        // Portico with five domed bays.
        float front=hall.Z+w/2,span=w*1.12f,bay=span/5;
        mesh.Box(0,1.22f*size,front+.55f*size,span,.32f*size,1.12f*size,Ashlar,Masonry);
        mesh.Box(0,1.54f*size,front+.55f*size,span+.10f,.07f,1.20f*size,Marble,Masonry);
        var fascade=new Shell(0,front+.55f*size,span,1.12f*size);
        for(int i=0;i<5;i++)
        {
            float u=(i-2)*bay;
            mesh.Dome(new(u,1.60f*size,front+.55f*size),bay*.46f,bay*.36f,LeadGrey,Lead,14,5);
            Arch(fascade,0,u,.78f*size,bay*.74f,.60f*size,new("2a2622"),.02f,Marble);
        }
        for(int i=0;i<6;i++)mesh.Lathe(new((i-2.5f)*bay,.10f,front+1.0f*size),Marble,Masonry,8,new(.09f*size,0),new(.07f*size,.08f),new(.065f*size,.98f*size),new(.11f*size,1.12f*size));
        Panel(hall,0,0,.1f,.62f*size,1.02f*size,.03f,new("4c3524"));
        Minaret(new(w*.60f,0,front-.12f*size),6.6f*size,Marble,.27f*size);
        // Fountain in the forecourt.
        var f=new Vector3(0,.10f,front+2.35f*size);
        mesh.Lathe(f,Marble,Masonry,8,new(.42f*size,0),new(.42f*size,.26f*size));
        for(int i=0;i<8;i++){float a=Tau*(i+.5f)/8;var v=new Vector3(Cos(a),0,Sin(a))*.62f*size;mesh.Beam(f+v,f+v+Vector3.Up*.66f*size,.05f,Marble);}
        mesh.Lathe(f,LeadGrey,Lead,8,new(.82f*size,.62f*size),new(.40f*size,.84f*size),new(.01f,1.08f*size));
        Stamp(mask,new(x,z),6*size,2);
    }

    private void Hamam(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);
        var s=new Shell(0,0,5.5f,3.1f);
        mesh.Box(0,-.8f,0,5.5f,2.1f,3.1f,new("bda98a"),Rubble);
        mesh.Box(0,1.30f,0,5.6f,.09f,3.2f,Ashlar,Masonry);
        mesh.Box(-1.35f,1.35f,0,2.7f,.42f,2.8f,new("bda98a"),Rubble);
        Cupola(-1.35f,1.74f,0,1.26f,LeadGrey);
        for(int i=0;i<2;i++)foreach(int q in new[]{-1,1})Cupola(.70f+1.28f*i,1.36f,q*.76f,.58f,LeadGrey);
        for(int i=-3;i<=3;i++)foreach(int side in new[]{0,1})Arch(s,side,i*.74f,.62f,.18f,.36f,new("23282b"),.02f,Ashlar);
        Arch(s,0,-1.35f,-.05f,.62f,1.02f,new("3d2c20"),.04f,Marble);
        mesh.Box(2.45f,1.3f,-1.25f,.30f,1.0f,.30f,new("a5785a"),Brick);
        Stamp(mask,new(x,z),4.4f,2);
    }

    private void Bedesten(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);
        var s=new Shell(0,0,7.7f,2.9f);
        mesh.Box(0,-.7f,0,s.W,2.25f,s.D,Ashlar.Darkened(.05f),Masonry);
        mesh.Box(0,1.55f,0,s.W+.12f,.10f,s.D+.12f,Marble,Masonry);
        for(int i=-2;i<=2;i++)
        {
            foreach(int q in new[]{-1,1})Cupola(i*1.50f,1.64f,q*.71f,.66f,LeadGrey);
            foreach(int side in new[]{0,1})
            {
                Window(s,side,i*1.5f,1.08f,.26f,.22f,Marble);
                // Shops lean against the walls under a tiled pent roof.
                float w0=side==0?1:-1;
                mesh.Box(i*1.5f,-.35f,w0*(s.D/2+.26f),1.40f,1.02f,.5f,Pick(Limewash),Plaster);
            }
        }
        foreach(int q in new[]{-1,1})
        {
            var shops=new Shell(0,q*(s.D/2+.26f),7.5f,.5f);
            for(int i=-4;i<=4;i++)Panel(shops,q>0?0:1,i*.78f,-.02f,.56f,.52f,.02f,i%4==0?Pick(Shutter):new Color("2b2119"));
            var tone=Pick(ClayRoof);float zo=q*(s.D/2+.94f),zi=q*(s.D/2);
            if(q>0)mesh.Face(new(-3.9f,.62f,zo),new(3.9f,.62f,zo),new(3.9f,.98f,zi),new(-3.9f,.98f,zi),tone,Tile);
            else mesh.Face(new(3.9f,.62f,zo),new(-3.9f,.62f,zo),new(-3.9f,.98f,zi),new(3.9f,.98f,zi),tone,Tile);
        }
        foreach(int side in new[]{2,3})Arch(s,side,0,-.05f,.70f,1.15f,new("33261c"),.04f,Marble);
        Stamp(mask,new(x-2,z),4.4f,2);Stamp(mask,new(x+2,z),4.4f,2);
    }

    // Two-storey caravanserai around a paved court.
    private void Han(float x,float z,float yaw,float w,float d,bool domed)
    {
        mesh.At(Surface(x,z),yaw);
        const float t=1.18f,h=1.52f;
        var stone=Pick(StoneTone);var roof=Pick(ClayRoof);
        Shell[] wings=[new(0,d/2-t/2,w,t),new(0,-d/2+t/2,w,t),new(w/2-t/2,0,t,d-2*t),new(-w/2+t/2,0,t,d-2*t)];
        mesh.Box(0,-.4f,0,w-2*t,.46f,d-2*t,new("b5aa95"),Paving);
        for(int i=0;i<4;i++)
        {
            var s=wings[i];
            mesh.Box(s.X,-.8f,s.Z,s.W,h+.8f,s.D,i<2?stone:stone.Lightened(.03f),Rubble);
            int inner=i==0?1:i==1?0:i==2?3:2,outer=i;
            float len=i<2?s.W-2*t:s.D;int n=Math.Max(2,(int)(len/.62f));
            for(int k=0;k<n;k++)
            {
                float u=((k+.5f)/n-.5f)*len;
                Arch(s,inner,u,.05f,.42f,.60f,new("2c231b"),.02f,Ashlar);
                Arch(s,inner,u,.80f,.42f,.60f,new("352a20"),.02f,Ashlar);
            }
            Panel(s,inner,0,.70f,len,.06f,.05f,Marble);
            int m=Math.Max(2,(int)((i<2?s.W:s.D)/.66f));
            for(int k=0;k<m;k++)Window(s,outer,((k+.5f)/m-.5f)*(i<2?s.W:s.D)*.95f,.92f,.14f,.24f,Ashlar);
            bool side=i>1;
            float rise=.30f;
            if(domed)
            {
                mesh.Box(s.X,h,s.Z,s.W+.08f,.07f,s.D+.08f,Marble,Masonry);
                int c=Math.Max(1,(int)((side?s.D:s.W)/.98f));
                for(int k=0;k<c;k++)
                {
                    float u=((k+.5f)/c-.5f)*(side?s.D:s.W);
                    mesh.Dome(new(s.X+(side?0:u),h+.06f,s.Z+(side?u:0)),.43f,.30f,LeadGrey,Lead,14,5);
                }
            }
            else GableRoof(side?s with{D=s.D+t}:s,h,rise/(t/2),.12f,roof,stone,Rubble,side);
            int stacks=(int)((side?s.D:s.W)/1.3f);
            for(int k=0;k<stacks;k++)
            {
                float u=((k+.5f)/stacks-.5f)*(side?s.D:s.W);
                float off=(i==0||i==2?1:-1)*t*.30f;
                Chimney(s.X+(side?off:u),h+.18f,s.Z+(side?u:off),Ashlar,.30f);
            }
        }
        var gate=new Shell(0,d/2+.04f,1.3f,.2f);
        mesh.Box(0,-.7f,d/2+.02f,1.3f,2.5f,.30f,Ashlar,Masonry);
        Arch(gate,0,0,-.05f,.66f,1.08f,new("2a2019"),.09f,Marble);
        // Raised prayer room over the fountain.
        if(w>6)
        {
            foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})mesh.Box(a*.34f,0,b*.34f,.12f,.62f,.12f,Marble,Masonry);
            mesh.Box(0,.60f,0,.92f,.55f,.92f,Ashlar,Masonry);mesh.Dome(new(0,1.14f,0),.47f,.36f,LeadGrey,Lead,16,5);
        }
        for(int k=0;k<9;k++)
        {
            float u=R(-.5f,.5f)*(w-2*t-.6f),v=R(-.5f,.5f)*(d-2*t-.6f);
            if(Abs(u)<.8f&&Abs(v)<.8f)continue;
            Cargo(u,.06f,v);
        }
        Stamp(mask,new(x,z),Max(w,d)*.85f,2);
    }

    private void Cargo(float x,float y,float z)
    {
        float pick=R();
        if(pick<.4f)
        {
            float s=R(.17f,.27f);var tone=Pick([new("8b6f4d"),new("79603f"),new("9a7f5a")]);
            mesh.Box(x,y,z,s,s*.9f,s*1.1f,tone);mesh.Box(x,y+s*.42f,z,s+.012f,.03f,s*1.1f+.012f,tone.Darkened(.3f));
            if(R()<.4f)mesh.Box(x+.02f,y+s*.9f,z,s*.8f,s*.7f,s*.8f,tone.Lightened(.05f));
        }
        else if(pick<.7f)
        {
            var tone=Pick([new("7a5a3c"),new("6b4d33")]);
            mesh.Lathe(new(x,y,z),tone,0,10,new(.085f,0),new(.115f,.14f),new(.085f,.28f),new(.004f,.281f));
            mesh.Lathe(new(x,y+.09f,z),Dark,0,10,new(.113f,0),new(.117f,.03f));
        }
        else
        {
            // Bales and sacks.
            var tone=Pick([new("cdbb95"),new("b9a57d"),new("d6c9a9")]);
            for(int i=0;i<3;i++)mesh.Dome(new(x+(i%2)*.17f-.08f,y,z+(i/2)*.16f),.12f,.15f,tone,Cloth,8,3);
        }
    }

    private void Warehouse(float x,float z,float yaw,float w,float d)
    {
        mesh.At(Surface(x,z),yaw);
        float h=R(1.18f,1.36f);var tone=Pick(StoneTone);var roof=Pick(ClayRoof);
        var s=new Shell(0,0,w,d);
        mesh.Box(0,-.9f,0,w,h+.9f,d,tone,Rubble);
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})mesh.Box(i*(w/2-.07f),-.9f,j*(d/2-.07f),.20f,h+.88f,.20f,Ashlar,Masonry);
        GableRoof(s,h,.52f,.14f,roof,tone,Rubble,d>w);
        foreach(int side in new[]{0,1})
        {
            Arch(s,side,0,-.10f,.78f,1.02f,new("4e3827"),.03f,Ashlar);
            foreach(int q in new[]{-1,1})Window(s,side,q*w*.34f,.62f,.20f,.26f,Ashlar);
        }
        Row(s,2,Math.Max(2,(int)(d/.9f)),.74f,.18f,.20f,Ashlar,null,.1f);Row(s,3,Math.Max(2,(int)(d/.9f)),.74f,.18f,.20f,Ashlar,null,.1f);
        Stamp(mask,new(x,z),Max(w,d)*1.0f,2);
    }

    private void Market()
    {
        Color[] cloth=[new("d8caa8"),new("cbb88f"),new("b98f55"),new("9c4f3a"),new("e2d8c0"),new("7f8a86")];
        for(int row=0;row<3;row++)
        for(int k=0;k<6;k++)
        {
            float x=3.4f+k*1.62f+R(-.2f,.2f),z=7.45f+row*1.25f+R(-.13f,.13f)+.10f*k;
            if(!Fits(x,z,0,1.0f,.7f,.1f)||R()<.12f)continue;
            Claim(x,z,0,1.0f,.7f);
            float w=R(.9f,1.25f),d=R(.62f,.82f),yaw=R(-.16f,.16f),y=R(.52f,.60f);
            mesh.At(Ground(x,z),yaw);
            Stall(w*1.06f,d*1.12f,y,y+.13f,cloth);
        }
    }

    private void Castle(float cx,float cz)
    {
        const int n=14;
        var ring=new Vector3[n];
        for(int i=0;i<n;i++)
        {
            float t=Tau*i/n,k=1+.10f*Sin(t*3+.6f)+.06f*Cos(t*5);
            ring[i]=Ground(cx+8.3f*k*Cos(t),cz+5.3f*k*Sin(t));
        }
        var stone=new Color("b7a583");
        for(int i=0;i<n;i++)
        {
            Vector3 p=ring[i],q=ring[(i+1)%n];
            float len=new Vector2(q.X-p.X,q.Z-p.Z).Length(),yaw=Atan2(p.Z-q.Z,q.X-p.X);
            // Curtain wall climbs with the ground in short steps.
            int steps=Math.Max(2,(int)(len/.8f));
            for(int k=0;k<steps;k++)
            {
                var m=p.Lerp(q,(k+.5f)/steps);float y=Height(m.X,m.Z);
                mesh.At(new(m.X,y,m.Z),yaw);
                float w=len/steps+.02f,h=1.72f+.10f*Sin(i*2.7f+k*.9f);
                mesh.Box(0,-1.6f,0,w,h+1.6f,.46f,stone.Darkened(R(0,.05f)),Rubble);
                mesh.Box(0,h,.19f,w,.14f,.09f,stone,Rubble);
                if(Sin(i*5.1f+k*1.7f)>-.86f)
                    foreach(float u in new[]{-.25f,.25f})mesh.Box(u*w,h+.12f,.19f,w*.27f,.21f,.10f,stone.Lightened(.03f),Rubble);
            }
            mesh.At(p,yaw);
            float th=2.45f+.35f*Sin(i*2.3f);
            if(i%3==0)
            {
                mesh.Lathe(new(0,-1.7f,0),stone,Rubble,18,new(1.10f,0),new(.96f,1.9f),new(.92f,th+1.7f),new(1.02f,th+1.76f));
                mesh.Lathe(new(0,th,0),new("9d8f74"),Paving,18,new(.98f,.02f),new(.01f,.03f));
                for(int k=0;k<12;k++){float a=Tau*k/12;mesh.At(p+new Vector3(.93f*Cos(a),th,.93f*Sin(a)),-a);mesh.Box(0,0,0,.15f,.27f,.26f,stone,Rubble);}
            }
            else
            {
                float b=1.45f;
                mesh.Box(0,-1.7f,0,b,th+1.7f,b,stone.Lightened(.02f),Rubble);
                mesh.Box(0,th,0,b+.10f,.07f,b+.10f,stone,Masonry);
                for(int k=-1;k<=1;k++)foreach(int q2 in new[]{-1,1})
                {
                    mesh.Box(k*b*.4f,th+.06f,q2*b*.47f,.28f,.24f,.13f,stone,Rubble);mesh.Box(q2*b*.47f,th+.06f,k*b*.4f,.13f,.24f,.28f,stone,Rubble);
                }
                var s=new Shell(0,0,b,b);
                for(int side=0;side<4;side++)Panel(s,side,0,th*.55f,.07f,.34f,.02f,Dark);
            }
        }
        // The walls stand on a bare crag: bedrock crowds their feet, thickest on the seaward face.
        for(int i=0;i<260;i++)
        {
            float t=R(0,Tau),front=.5f+.5f*Sin(t),out_=1.10f+R()*R()*(.22f+.42f*front),k=1+.10f*Sin(t*3+.6f)+.06f*Cos(t*5);
            float x=cx+8.3f*k*out_*Cos(t),z=cz+5.3f*k*out_*Sin(t)*1.08f;
            if(R()>.35f+.65f*front||!Cell(x,z,out int at)||plan[at]==Way)continue;
            float size=R(.38f,.80f)*(1.25f-.6f*(out_-1.10f))*(1+.9f*R()*R());
            Boulder(x,Height(x,z)-size*.32f,z,size,.85f);
        }
        // Banners on the round towers.
        for(int i=0;i<n;i+=3)
        {
            mesh.At(ring[i],-.35f);float th=2.45f+.35f*Sin(i*2.3f);
            mesh.Beam(new(0,th,0),new(0,th+1.35f,0),.04f,Wood);
            var red=new Color("9c2a26");
            mesh.Face(new(.02f,th+.92f,0),new(.40f,th+.88f,.07f),new(.40f,th+1.24f,.07f),new(.02f,th+1.30f,0),red,Cloth);
            mesh.Face(new(.40f,th+.88f,.07f),new(.78f,th+1.02f,-.02f),new(.78f,th+1.10f,-.02f),new(.40f,th+1.24f,.07f),red.Darkened(.08f),Cloth);
        }
        // Keep, cistern, a small mosque and the garrison's houses.
        mesh.At(Ground(cx-3.6f,cz-.8f),.3f);
        mesh.Box(0,-1,0,2.1f,4.2f,2.1f,stone.Lightened(.04f),Rubble);mesh.Box(0,3.2f,0,2.24f,.09f,2.24f,stone,Masonry);
        for(int k=-1;k<=1;k++)foreach(int q in new[]{-1,1}){mesh.Box(k*.78f,3.28f,q*1.02f,.42f,.30f,.17f,stone,Rubble);mesh.Box(q*1.02f,3.28f,k*.78f,.17f,.30f,.42f,stone,Rubble);}
        var keep=new Shell(0,0,2.1f,2.1f);for(int side=0;side<4;side++){Arch(keep,side,0,2.1f,.26f,.5f,Dark);Panel(keep,side,.5f,1.2f,.08f,.3f,.02f,Dark);}
        Claim(cx-3.6f,cz-.8f,.3f,2.4f,2.4f);
        Claim(cx+3.4f,cz-1.5f,0,3,3.4f);
        Mosque(cx+3.4f,cz-1.5f,-.22f,.42f);
        for(int i=0;i<60;i++)
        {
            float a=R(0,Tau),r=Sqrt(R());float x=cx+6.2f*r*Cos(a),z=cz+3.6f*r*Sin(a),w=R(1.2f,1.9f),d=R(1.1f,1.5f),yaw=R(-.3f,.3f);
            if(!Fits(x,z,yaw,w+.2f,d+.2f))continue;
            Claim(x,z,yaw,w+.2f,d+.2f);Home(Style.Aegean,x,z,yaw,w,d,.1f);
        }
        Gardens(new(cx,cz),new(6.4f,3.6f),40,(x,z)=>Plant(R()<.4f?Cypress:Orchard,x,z,R(.9f,1.5f)));
    }

    private void Windmill(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);
        mesh.Lathe(new(0,-.4f,0),new("e2d8c4"),Plaster,16,new(.78f,0),new(.66f,1.9f),new(.72f,1.94f));
        mesh.Lathe(new(0,1.52f,0),new("86714f"),Cloth,16,new(.80f,0),new(.45f,.42f),new(.02f,.78f));
        Vector3 hub=new(0,1.66f,.82f);
        mesh.Beam(new(0,1.66f,0),hub,.08f,Wood);
        for(int i=0;i<10;i++)
        {
            float a=Tau*i/10,b=a+.34f;Vector3 V(float t,float r)=>hub+new Vector3(Cos(t)*r,Sin(t)*r,0);
            mesh.Beam(hub,V(a,1.32f),.03f,Wood);mesh.Beam(V(a,1.3f),V(a+Tau/10,1.3f),.012f,Dark);
            if(i%2==0)mesh.Face(V(a,.22f),V(a,1.28f),V(b,.86f),V(b,.86f),new("e3d9bf"),Cloth);
        }
    }

    private void Cemetery(float cx,float cz,float rx,float rz)
    {
        for(int i=0;i<240;i++)
        {
            float a=R(0,Tau),r=Sqrt(R());float x=cx+rx*r*Cos(a),z=cz+rz*r*Sin(a);
            if(!Fits(x,z,0,.3f,.3f))continue;
            if(i%4==0){Claim(x,z,0,.7f,.7f);Plant(Cypress,x,z,R(1.9f,3.1f));continue;}
            Claim(x,z,0,.25f,.25f);
            mesh.At(Surface(x,z),R(-.3f,.3f));
            mesh.Box(0,-.1f,0,.07f,R(.28f,.42f),.03f,Marble);mesh.Box(0,-.05f,.2f,.13f,.10f,.36f,Marble.Darkened(.08f));
        }
    }

    // A patchwork of small holdings. Cells touching a road, house or stream stay fallow.
    private void Farmland(Vector2 corner,Vector2 across,Vector2 along,int cols,int rows,Color[]? palette=null)
    {
        palette??=[new("c9b16c"),new("b9a05e"),new("d3bf80"),new("8d9a4f"),new("7c8c46"),new("a3a35c"),new("94795a"),new("6f8544"),new("d8c791")];
        var grid=new Vector2[cols+1,rows+1];
        for(int i=0;i<=cols;i++)for(int j=0;j<=rows;j++)
            grid[i,j]=corner+across*((i+R(-.16f,.16f))/cols)+along*((j+R(-.16f,.16f))/rows)+new Vector2(.5f*Sin(j*1.3f+corner.X),.5f*Sin(i*1.1f+corner.Y));
        Vector2 Trace(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float u,float v)=>Wander(d.Lerp(c,u).Lerp(a.Lerp(b,u),v));
        for(int i=0;i<cols;i++)for(int j=0;j<rows;j++)
        {
            Vector2 a=grid[i,j+1],b=grid[i+1,j+1],c=grid[i+1,j],d=grid[i,j],m=(a+b+c+d)/4;
            Vector2 In(Vector2 p)=>p.Lerp(m,.10f);
            a=In(a);b=In(b);c=In(c);d=In(d);
            bool clear=true;
            for(int u=0;u<=6&&clear;u++)for(int v=0;v<=6&&clear;v++)
            {
                var p=Trace(a,b,c,d,.03f+.94f*u/6,.03f+.94f*v/6);
                clear=Cell(p.X,p.Y,out int at)&&plan[at]==Open&&DryLand(p.X,p.Y)>.35f;
            }
            var middle=Trace(a,b,c,d,.5f,.5f);
            float steep=Max(Steepness(middle.X,middle.Y,1.4f),Max(Steepness(Wander(a).X,Wander(a).Y,1),Steepness(Wander(c).X,Wander(c).Y,1)));
            // Steep ground stays wild, slopes carry trees and vines, some plots rest as pasture.
            if(!clear||steep>.78f||R()<.06f)continue;
            for(int u=0;u<=30;u++)for(int v=0;v<=30;v++)
            {
                var p=Trace(a,b,c,d,u/30f,v/30f);
                Claim(p.X,p.Y,0,.16f,.16f);
            }
            float kind=steep>.46f?R(0,.42f):R();
            if(kind<(steep>.46f?.26f:.13f))
            {
                // Olive or fruit grove on a grid.
                float wide=c.DistanceTo(d),deep=a.DistanceTo(d);int nu=(int)(wide/1.05f),nv=(int)(deep/1.05f);
                var species=R()<.7f&&Ways is not (Culture.Dutch or Culture.English or Culture.Parisian or Culture.Chinese or Culture.Japanese or Culture.Malaccan or Culture.Philippine or Culture.Mexican)?Olive:Orchard;
                for(int u=0;u<nu;u++)for(int v=0;v<nv;v++)
                {
                    var p=Trace(a,b,c,d,(u+.5f)/nu,(v+.5f)/nv);
                    if(R()<.93f)Plant(species,p.X+R(-.2f,.2f),p.Y+R(-.2f,.2f),R(.68f,1.15f));
                }
            }
            else
            {
                bool vines=kind<(steep>.46f?.42f:.27f);
                CropField(a,b,c,d,palette[random.Next(palette.Length)],vines,R()<.5f);
                if(!vines&&R()<.22f)Stooks(a,b,c,d);
            }
            // Dry-stone boundary or hedge along two sides.
            if(R()<.62f)Hedge(d,c);
            if(R()<.62f)Hedge(d,a);
        }
    }
    // Sheaves set up to dry, with a rick at the edge of the field.
    private void Stooks(Vector2 a,Vector2 b,Vector2 c,Vector2 d)
    {
        var straw=new Color("c8ac68");
        for(int i=random.Next(5,14);i>0;i--)
        {
            var p=Wander(d.Lerp(c,R(.12f,.88f)).Lerp(a.Lerp(b,R(.12f,.88f)),R(.12f,.88f)));
            mesh.At(Surface(p.X,p.Y),R(0,Tau));
            float h=R(.30f,.44f);
            mesh.Lathe(Vector3.Zero,straw.Darkened(R(0,.18f)),Cloth,7,new(.17f,0),new(.09f,h*.62f),new(.14f,h),new(.02f,h+.03f));
        }
        var q=Wander(d.Lerp(a,R(.2f,.8f)));Rick(q.X,q.Y,R(.8f,1.15f));
    }
    private void Rick(float x,float z,float size)
    {
        if(DryLand(x,z)<.3f)return;
        mesh.At(Surface(x,z),R(0,Tau));
        var straw=new Color("bfa262").Darkened(R(0,.2f));
        mesh.Lathe(new(0,-.15f,0),straw,Cloth,11,new(.50f*size,0),new(.60f*size,.55f*size),new(.50f*size,.85f*size),new(.20f*size,1.25f*size),new(.02f,1.42f*size));
        mesh.Beam(new(0,1.2f*size,0),new(.03f,1.62f*size,0),.03f,Wood);
    }
    private void Hedge(Vector2 a,Vector2 b)
    {
        float length=a.DistanceTo(b);
        bool gappy=R()<.4f;
        for(float s=0;s<length;s+=R(.22f,.62f))
        {
            if(gappy&&Noise(s*.6f+a.X,a.Y)<.42f)continue;
            var p=Wander(a.Lerp(b,s/length));
            if(DryLand(p.X,p.Y)<.2f)continue;
            float k=R();
            Plant(k<.30f?Bush:k<.52f?Bramble:k<.70f?Hazel:k<.86f?Scrub:Hedgerow,p.X+R(-.18f,.18f),p.Y+R(-.18f,.18f),k<.86f?R(.30f,.62f):R(.9f,1.9f));
        }
    }
    private void CropField(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color tint,bool vines,bool turned)
    {
        if(turned)(a,b,c,d)=(b,c,d,a);
        tint=tint.Darkened(R(0,.12f));
        float width=Max(a.DistanceTo(b),d.DistanceTo(c)),depth=Max(a.DistanceTo(d),b.DistanceTo(c));
        float gauge=vines?.62f:.34f,crown=vines?.24f:.055f;
        int rows=Math.Max(3,(int)(width/gauge)),steps=Math.Max(4,(int)(depth/.7f));
        if(vines)tint=new Color("6f8240").Darkened(R(0,.15f));
        mesh.At(Vector3.Zero);
        Vector3 P(float u,float v,float lift){var p=Wander(d.Lerp(c,u).Lerp(a.Lerp(b,u),v));return Lay(p.X,p.Y)+Vector3.Up*(.075f+lift);}
        var gap=new Color(tint,0);
        float seed=R(0,99);
        for(int i=0;i<rows;i++)
        {
            float u0=i/(float)rows,u1=(i+.5f)/rows,u2=(i+1f)/rows;
            // No plough stops on the same line twice.
            float from=R(-.018f,.035f),to=1-R(-.018f,.035f);
            float height=crown*R(.75f,1.3f);
            for(int j=0;j<steps;j++)
            {
                float v0=Mathf.Lerp(from,to,j/(float)steps),v1=Mathf.Lerp(from,to,(j+1f)/steps);
                if(vines&&R()<.05f)continue;
                // Thin and lush places run across the rows.
                Color Lush(float u,float v){var p=d.Lerp(c,u).Lerp(a.Lerp(b,u),v);return new Color(tint.Lightened(.13f*Noise(p.X*.7f+seed,p.Y*.7f)).Darkened(.16f*Noise(p.X*.33f,p.Y*.33f+seed)),Mathf.Clamp(1.35f*Noise(p.X*.45f+seed,p.Y*.45f)+.35f,.3f,1));}
                Color near=Lush(u1,v0),far=Lush(u1,v1);
                mesh.Blend(P(u0,v1,0),P(u1,v1,height),P(u1,v0,height),P(u0,v0,0),gap,far,near,gap,Crop);
                mesh.Blend(P(u1,v1,height),P(u2,v1,0),P(u2,v0,0),P(u1,v0,height),far,gap,gap,near,Crop);
            }
        }
    }

    private void Izmir()
    {
        // Public buildings and the player's plots claim their ground before any street house.
        foreach(var p in Plots)Claim(p.X,p.Y,0,2.95f,2.95f);
        Claim(18,-2.6f,-.22f,7.0f,8.6f);Claim(-3.6f,-.6f,-.09f,5.9f,3.5f);Claim(7,4.5f,-.045f,7.9f,4.9f);
        Claim(-3.9f,5.0f,.02f,8.7f,4.7f);Claim(19.6f,5.7f,.03f,7.5f,3.3f);
        foreach(var (x,z,w,d) in new[]{(15.3f,9.7f,3.2f,3.5f),(18.9f,9.6f,3.3f,3.6f),(22.5f,9.4f,3.0f,3.3f)})Claim(x,z,.04f,w+.15f,d+.15f);
        IzmirHarbour();

        Street(.62f,new(-117,-4),new(-91,-7),new(-66,-11),new(-54,-8),new(-43,-4),new(-34,-3),new(-22,-6),new(-14,-5),new(-11,1),new(1,1.55f),new(13.4f,1.9f),new(27,4),new(41,2),new(55,-4),new(72,-6),new(95,-21),new(116,-26));
        Street(.50f,new(-105,27),new(-72,20),new(-58,11),new(-50,7),new(-41,7),new(-29,5),new(-21,5.65f),new(-16,2.6f),new(-13.4f,2.3f),new(-11,1));
        Street(.50f,new(-54,-8),new(-51,-23),new(-41,-29),new(-36,-38),new(-43,-51),new(-60,-62),new(-66,-112));
        Street(.48f,new(41,2),new(45,-6),new(46,-16),new(51,-24),new(64,-28),new(83,-49),new(106,-82));
        Street(.52f,new(2.1f,11),new(1.6f,2),new(2,-10),new(2.7f,-18),new(2.5f,-27),new(8,-39),new(4,-65),new(21,-111));
        Street(.55f,new(12.7f,12),new(12.6f,2),new(12,-9),new(19.5f,-19.5f),new(24,-22.4f));
        Street(.44f,new(-10.4f,1),new(-10,-10),new(-10,-25),new(-12,-36),new(-9,-45),new(8,-39));
        Street(.50f,new(-35,-3),new(-28,-10.7f),new(-19,-10.9f),new(-8,-10.6f),new(12,-10.4f),new(33,-10),new(45,-6));
        Street(.52f,new(-10.5f,1),new(-9.6f,7.2f),new(-3,8.1f),new(2.1f,8.7f));
        Street(.50f,new(24.6f,7.6f),new(27,9.6f),new(34,3));
        // Quay promenade behind the revetment.
        Street(.62f,new(-12.6f,8.9f),new(-8,10),new(0,11.3f),new(7,12.9f),new(13.2f,12.9f),new(20,12.2f),new(25,11.8f));

        for(float z=-113;z<Shore(Stream(9))+.2f;z+=.075f)Stamp(mask,new(Stream(z),z),1.33f+.17f*Sin(.63f*z)+.14f*Cos(.28f*z),1);
        for(float x=-9;x<24;x+=.4f)Stamp(mask,new(x,Shore(x)-1),2.6f,2);
        for(float x=3;x<13;x+=1)for(float z=7.4f;z<11.4f;z+=1)Stamp(mask,new(x,z),2.2f,2);

        Castle(27,-28);
        Mosque(18,-2.9f);
        Hamam(-3.61f,-.62f,-.09f);
        Bedesten(7,4.47f,-.045f);
        Han(-3.9f,5.0f,.02f,8.4f,4.4f,false);
        Han(19.6f,5.7f,.03f,7.2f,3.6f,true);
        Warehouse(15.3f,9.7f,.04f,3.1f,3.4f);Warehouse(18.9f,9.6f,.04f,3.2f,3.5f);Warehouse(22.5f,9.4f,.09f,2.9f,3.2f);
        Market();
        Quarters();

        // Houses along the principal streets, thinning towards the open country.
        var town=new Fabric(Style.Aegean,new(1.35f,2.25f),new(1.35f,1.95f),new(.02f,.30f));
        float Core(Vector2 p)=>Mathf.Clamp(1.03f-Mathf.SmoothStep(.55f,1.05f,new Vector2((p.X-3)/41,(p.Y+5)/20).Length()),0,1);
        // The road from the quay to the castle and the promenade are lined with plane trees; houses stand back behind them.
        var avenue=streets[5].Line;var shore=streets[^1].Line;
        Allee(avenue,.55f,2.1f,true,true,Core);Allee(shore,.62f,2.6f,true,false,Core);
        foreach(var (line,half) in streets.ToArray())Frontage(line,line==avenue?half+.62f:half,town,Core);
        // Old quarters: the bazaar back streets, the Frankish shore, the slope below the castle and the western suburb.
        Quarter(new(1,-5.8f),new(12.5f,5.2f),.03f,3.7f,6.5f,town);
        Quarter(new(24.5f,-14.6f),new(12.5f,6.4f),-.16f,3.6f,6,town);
        Quarter(new(27.5f,1),new(7.5f,9),-.12f,3.8f,6.5f,town,.95f);
        Quarter(new(-23.5f,1.2f),new(8.5f,7.6f),-.17f,3.8f,7,town,.90f);
        Quarter(new(4,-15.4f),new(14,4.6f),.02f,3.8f,7,town);
        Quarter(new(-17,-14.5f),new(8.5f,5.2f),.05f,3.7f,7,town,.92f);
        Quarter(new(-38,3.4f),new(9.5f,6.5f),.15f,3.9f,7.5f,town,.85f);
        Quarter(new(40,2.5f),new(8.5f,8.5f),.1f,3.9f,7.5f,town,.85f);
        Quarter(new(12.5f,-22),new(10,4.6f),-.10f,3.7f,6.5f,town,.9f);
        Quarter(new(-28.5f,-8.5f),new(7.5f,5),-.10f,3.8f,7,town,.8f);
        Quarter(new(41,-10),new(7.5f,5.5f),-.20f,3.8f,7,town,.8f);
        Quarter(new(-5,-22.5f),new(9,4.2f),.05f,3.8f,7,town,.7f);

        void Garden(float x,float z)
        {
            float k=R();
            Plant(k<.16f?Cypress:k<.40f?Orchard:k<.56f?Olive:k<.70f?Plane:k<.82f?OakB:k<.92f?Slender:Spreading,x,z,
                k<.16f?R(1.5f,2.5f):k<.56f?R(.8f,1.2f):R(1.3f,2.0f));
        }
        Gardens(new(3,-4),new(36,19),1500,Garden);
        Gardens(new(-38,3),new(9,8),130,Garden);
        // Great plane trees shade the squares.
        foreach(var (x,z) in new[]{(1.0f,9.9f),(-10.9f,3.6f),(13.6f,-.9f),(14.0f,4.6f),(24.2f,3.9f),(11.6f,-7.2f),(22.7f,-4.9f)})Plant(Plane,x,z,R(1.8f,2.3f));
        foreach(var (x,z) in new[]{(14.7f,-6.4f),(21.3f,-6.8f),(21.7f,.6f),(14.5f,.4f)})Plant(Cypress,x,z,R(2.4f,3.1f));
        Cemetery(14.6f,-22.6f,4.6f,3.6f);
        foreach(var (x,z) in new[]{(40.5f,-24.5f),(43.3f,-22.2f),(38.1f,-27.3f)}){Claim(x,z,0,2,2);Windmill(x,z,.5f);}

        LayGreat();LayEdge(new(3,-5),new(41,20),1.75f);
        Farmland(new(-49,-41),new(33,3),new(-2,27),8,8);
        Farmland(new(-14,-42),new(15,1),new(1,24),4,7);
        Farmland(new(4,-38),new(13,-1),new(1.6f,18),4,5);
        Farmland(new(34,-24),new(38,-6),new(3,30),9,8);
        Farmland(new(-74,-8),new(27,1),new(-2,18),7,5);
        Farmland(new(-76,-36),new(24,1),new(3,24),6,6);
        Farmland(new(-36,-62),new(32,3),new(2,17),7,4);
        Farmland(new(12,-58),new(28,-3),new(2,18),6,5);
        Farmland(new(-48.5f,7.6f),new(18,-1),new(1,8.5f),5,3);
        Farmland(new(38,6),new(24,1),new(1,10),6,3);
        Farmland(new(-34,-20),new(22,1),new(1,12),5,4);Farmland(new(-13,-33),new(24,-1),new(0,13),6,4);Farmland(new(44,-14),new(26,-3),new(2,14),6,4);
        Farmsteads();
        float Town(Vector2 p)=>Max(Core(p),1-Rise(.7f,1.05f,new Vector2((p.X+38)/8,(p.Y-3)/7).Length()));
        Avenues(1.7f,k=>k<.55f?Plane:k<.75f?Cypress:k<.9f?Elm:Olive);
        Kitchen(700,Town);
        Crags(3600,.7f);
        Woods(Town);
        Herds(7,Town,Sheep);Herds(2,Town,Cow,5,10);
        Traffic(26);Caravan(0,28,9);Caravan(0,148,7);
        Quayside(Shore,-8.4f,23.4f,-1,17,2,false,2,1,0,1,2,4,4,5);
        Quayside(Shore,-30,-10,-1,2,0,false,7,5);Quayside(Shore,25,36,-1,3,1,false,5,3,3,0,5);
        Meadow(.46f,.55f,.42f,Town);

        for(int i=0;i<120;i++)
        {
            float x=R(-8.6f,23.6f),z=Shore(x)-R(.55f,1.9f);
            if(R()<.62f)Person(x,z);else if(Free(new(x,z),.2f)){mesh.At(Ground(x,z),R(0,Tau));Cargo(0,.02f,0);}
        }
        for(int i=0;i<90;i++)Person(R(2.6f,13),R(6.9f,11.4f));
        foreach(var (line,_) in streets)
            for(int i=2;i<line.Length-2;i+=random.Next(5,15))
                if(Core(line[i])>.4f)Stroll(line,i,.42f);
    }

    private void Farmsteads()
    {
        foreach(var (cx,cz) in new[]{(-49f,-14f),(-33f,-27f),(-56f,-28f),(52f,-10f),(61f,2f),(-19f,-46f),(12f,-46f),(33f,-44f),(-62f,8f),(57f,-34f)})
        for(int i=0,done=0;i<40&&done<4;i++)
        {
            float x=cx+R(-3,3),z=cz+R(-2.5f,2.5f),yaw=R(-.6f,.6f),w=R(1.3f,2.1f),d=R(1.2f,1.6f);
            if(!Fits(x,z,yaw,w+.3f,d+.3f))continue;
            Claim(x,z,yaw,w+.3f,d+.3f);Home(Style.Aegean,x,z,yaw,w,d,.1f);done++;
        }
    }

    private void Woods(Func<Vector2,float> town)
    {
        TreeKind Mixed(float k,float y)=>k<.36f?Oak:k<.52f?Hedgerow:k<.66f?Pine:k<.76f?Spreading:k<.86f?Elm:k<.94f?Plane:Cypress;
        TreeKind High(float k,float y)=>y>9?(k<.62f?Pine:k<.82f?Oak:Scrub):Mixed(k,y);
        HighForest(p=>town(p)>.05f||new Vector2((p.X-27)/13.5f,(p.Y+28)/10.5f).Length()<1||p.Y>2&&p.X is >-15 and <30?0:.28f+.38f*Rise(40,92,new Vector2(p.X*.8f,p.Y+8).Length()),High);
        foreach(var c in new Vector3[]{new(-50,-19,6),new(-60,3,5),new(-34,15,4),new(-29,-45,7),new(-20,-54,7),new(-1,-50,6),new(42,-34,7),new(56,-14,5),
            new(46,18,5),new(32,21,3),new(72,12,7),new(-76,-22,8),new(62,-50,9),new(-6,-74,10),new(-66,-58,10),new(25,-60,8),new(-41,-74,9),new(85,-20,9),new(45,-72,10),new(-92,-6,8),new(-86,18,7),
            new(16,-41,5),new(37,-21,3.4f),new(20,-33,4),new(-24,-29,4),new(-42,-32,5)})Woodland(new(c.X,c.Y),c.Z,1.45f,High);
        Scatter(6000,new(-104,-84,208,108),.5f,(k,y)=>k<.14f?Scrub:k<.20f?Bramble:k<.44f?Olive:k<.78f?Oak:k<.92f?Pine:Cypress,town);
        Mountains(9000,27,52,(k,y)=>y>12?(k<.7f?Pine:Scrub):(k<.4f?Oak:k<.75f?Pine:Scrub));
    }
}
