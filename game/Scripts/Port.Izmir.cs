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
        float spring=h-w/2;
        Panel(s,side,u,y,w,spring,proud,fill);
        for(int i=0;i<6;i++)
        {
            float a=PI*i/6,b=PI*(i+1)/6,x0=w/2*Cos(a),x1=w/2*Cos(b),h0=w/2*Sin(a),h1=w/2*Sin(b);
            Vector3 P(float t,float v)
            {
                float v2=y+spring+v;
                return side switch{0=>new(s.X+u+t,v2,s.Z+s.D/2+proud),1=>new(s.X-u-t,v2,s.Z-s.D/2-proud),
                    2=>new(s.X+s.W/2+proud,v2,s.Z-u-t),_=>new(s.X-s.W/2-proud,v2,s.Z+u+t)};
            }
            mesh.Face(P(x1,0),P(x0,0),P(x0,h0),P(x1,h1),fill);
        }
    }
    private void Cupola(float x,float y,float z,float radius,Color metal,int layer=Lead)
    {
        mesh.Lathe(new(x,y,z),Ashlar,Masonry,16,new(radius*1.04f,0),new(radius*1.04f,radius*.26f));
        mesh.Dome(new(x,y+radius*.24f,z),radius,radius*.74f,metal,layer,18,6);
        mesh.Beam(new(x,y+radius*.95f,z),new(x,y+radius*1.28f,z),.035f,new("b79a55"));
    }

    private void Minaret(Vector3 p,float height,Color stone,float r=.30f)
    {
        mesh.Box(p.X,p.Y-.9f,p.Z,r*2.5f,2.1f,r*2.5f,stone,Masonry);
        float g=height*.66f;
        mesh.Lathe(p,stone,Masonry,16,new(r*1.25f,1.2f),new(r,1.6f),new(r*.86f,g),new(r*1.05f,g+.10f),new(r*1.75f,g+.36f),new(r*1.75f,g+.66f));
        mesh.Lathe(p,stone,Masonry,16,new(r*1.62f,g+.66f),new(r*1.62f,g+.38f));
        mesh.Lathe(p,stone,Masonry,16,new(r*.72f,g+.36f),new(r*.68f,height*.86f));
        mesh.Lathe(p,LeadGrey,Lead,16,new(r*.86f,height*.86f),new(r*.5f,height*.95f),new(.01f,height*1.05f));
        mesh.Beam(p+Vector3.Up*height*1.04f,p+Vector3.Up*height*1.10f,.04f,new("c8a860"));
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

    private void Person(float x,float z,float y=0)
    {
        var p=Surface(x,z)+Vector3.Up*y;
        var robe=Pick([new("7a3a2c"),new("36506a"),new("5b4a34"),new("8a7446"),new("3f5a42"),new("b9a988"),new("6a2f3a")]);
        mesh.At(p,R(0,Tau));
        mesh.Lathe(Vector3.Zero,robe,Cloth,7,new(.085f,-.05f),new(.062f,.17f),new(.075f,.30f),new(.03f,.345f));
        mesh.Dome(new(0,.335f,0),.040f,.06f,new("b98a66"),Cloth,6,3);
        mesh.Dome(new(0,.375f,0),.058f,.055f,Pick([new("e6dfcf"),new("d8cdb4"),new("8c3a30")]),Cloth,7,3);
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
            foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})mesh.Box(i*w*.45f,-.2f,j*d*.45f,.03f,y+.2f+(j<0?.12f:0),.03f,Wood);
            mesh.Box(0,0,0,w*.86f,.20f,d*.5f,Plank);
            var tint=cloth[random.Next(cloth.Length)];
            const int folds=5;
            for(int i=0;i<folds;i++)
            {
                float a=(i/(float)folds-.5f)*w*1.08f,b=((i+1)/(float)folds-.5f)*w*1.08f;
                float sa=-.045f*Sin(PI*i/folds),sb=-.045f*Sin(PI*(i+1)/folds);
                var c=i%2==0?tint:tint.Darkened(.05f);
                mesh.Face(new(a,y+sa,d*.6f),new(b,y+sb,d*.6f),new(b,y+.13f+sb,-d*.55f),new(a,y+.13f+sa,-d*.55f),c,Cloth);
                mesh.Face(new(a,y-.09f+sa,d*.6f),new(b,y-.09f+sb,d*.6f),new(b,y+sb,d*.6f),new(a,y+sa,d*.6f),c.Darkened(.08f),Cloth);
                mesh.Dome(new((a+b)/2,.20f,R(-.1f,.1f)),.07f,.07f,Pick([new("a4632f"),new("7c8a3f"),new("9a3a2c"),new("c2a24e")]),Cloth,6,2);
            }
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
            mesh.At(Ground(x,z),R(-.3f,.3f));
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
        for(int i=0;i<cols;i++)for(int j=0;j<rows;j++)
        {
            Vector2 a=grid[i,j+1],b=grid[i+1,j+1],c=grid[i+1,j],d=grid[i,j],m=(a+b+c+d)/4;
            Vector2 In(Vector2 p)=>p.Lerp(m,.075f);
            a=In(a);b=In(b);c=In(c);d=In(d);
            bool clear=true;
            for(int u=0;u<=6&&clear;u++)for(int v=0;v<=6&&clear;v++)
            {
                var p=d.Lerp(c,u/6f).Lerp(a.Lerp(b,u/6f),v/6f);
                p=p.Lerp(m,.06f);
                clear=Cell(p.X,p.Y,out int at)&&plan[at]==Open&&DryLand(p.X,p.Y)>.35f;
            }
            if(!clear)continue;
            for(int u=0;u<=30;u++)for(int v=0;v<=30;v++)
            {
                var p=d.Lerp(c,u/30f).Lerp(a.Lerp(b,u/30f),v/30f);
                Claim(p.X,p.Y,0,.16f,.16f);
            }
            float kind=R();
            if(kind<.13f)
            {
                // Olive or fruit grove on a grid.
                float wide=c.DistanceTo(d),deep=a.DistanceTo(d);int nu=(int)(wide/1.05f),nv=(int)(deep/1.05f);
                var species=R()<.7f?Olive:Orchard;
                for(int u=0;u<nu;u++)for(int v=0;v<nv;v++)
                {
                    var p=d.Lerp(c,(u+.5f)/nu).Lerp(a.Lerp(b,(u+.5f)/nu),(v+.5f)/nv);
                    Plant(species,p.X+R(-.12f,.12f),p.Y+R(-.12f,.12f),R(.75f,1.05f));
                }
            }
            else CropField(a,b,c,d,palette[random.Next(palette.Length)],kind<.30f,R()<.5f);
            // Dry-stone boundary or hedge along two sides.
            if(R()<.55f)Hedge(d,c);
            if(R()<.55f)Hedge(d,a);
        }
    }
    private void Hedge(Vector2 a,Vector2 b)
    {
        float length=a.DistanceTo(b);
        for(float s=0;s<length;s+=R(.35f,.9f))
        {
            var p=a.Lerp(b,s/length);
            Plant(R()<.62f?Scrub:R()<.5f?Orchard:OakA,p.X+R(-.1f,.1f),p.Y+R(-.1f,.1f),R(.38f,.62f)*(R()<.08f?2.2f:1));
        }
    }
    private void CropField(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color tint,bool vines,bool turned)
    {
        if(turned)(a,b,c,d)=(b,c,d,a);
        tint=tint.Darkened(R(0,.12f));
        float width=Max(a.DistanceTo(b),d.DistanceTo(c)),depth=Max(a.DistanceTo(d),b.DistanceTo(c));
        float gauge=vines?.62f:.34f,crown=vines?.24f:.055f;
        int rows=Math.Max(3,(int)(width/gauge)),steps=Math.Max(3,(int)(depth/.8f));
        if(vines)tint=new Color("6f8240").Darkened(R(0,.15f));
        mesh.At(Vector3.Zero);
        Vector3 P(float u,float v,float lift){var p=d.Lerp(c,u).Lerp(a.Lerp(b,u),v);return Surface(p.X,p.Y)+Vector3.Up*(.085f+lift);}
        var gap=new Color(tint,0);var full=new Color(tint,1);
        for(int i=0;i<rows;i++)
        {
            float u0=i/(float)rows,u1=(i+.5f)/rows,u2=(i+1f)/rows;
            for(int j=0;j<steps;j++)
            {
                float v0=j/(float)steps,v1=(j+1f)/steps;
                mesh.Blend(P(u0,v1-.0f,0),P(u1,v1,crown),P(u1,v0,crown),P(u0,v0,0),gap,full,full,gap,Crop);
                mesh.Blend(P(u1,v1,crown),P(u2,v1,0),P(u2,v0,0),P(u1,v0,crown),full,gap,gap,full,Crop);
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
        for(int i=0;i<40;i++){float t=Tau*i/40;for(float k=.1f;k<1;k+=.09f){}}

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

        // Houses along the principal streets, thinning towards the open country.
        var town=new Fabric(Style.Aegean,new(1.35f,2.25f),new(1.35f,1.95f),new(.02f,.30f));
        float Core(Vector2 p)=>Mathf.Clamp(1.03f-Mathf.SmoothStep(.55f,1.05f,new Vector2((p.X-4)/36,(p.Y+4)/17).Length()),0,1);
        foreach(var (line,half) in streets.ToArray())Frontage(line,half,town,Core);
        // Old quarters: the bazaar back streets, the Frankish shore, the slope below the castle and the western suburb.
        Quarter(new(1,-5.8f),new(12.5f,5.2f),.03f,3.7f,6.5f,town);
        Quarter(new(24.5f,-14.6f),new(12.5f,6.4f),-.16f,3.6f,6,town);
        Quarter(new(27.5f,1),new(7.5f,9),-.12f,3.8f,6.5f,town,.95f);
        Quarter(new(-23.5f,1.2f),new(8.5f,7.6f),-.17f,3.8f,7,town,.90f);
        Quarter(new(4,-15.4f),new(14,4.6f),.02f,3.8f,7,town,.85f);
        Quarter(new(-17,-14.5f),new(7,3.8f),.05f,3.8f,7,town,.65f);
        Quarter(new(-38,3.4f),new(6.5f,5.5f),.15f,4.2f,8,town,.65f);
        Quarter(new(40,2.5f),new(6,6.5f),.1f,4.2f,8,town,.6f);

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
        Farmsteads();
        Woods();

        for(int i=0;i<120;i++)
        {
            float x=R(-8.6f,23.6f),z=Shore(x)-R(.55f,1.9f);
            if(R()<.5f)Person(x,z);else{mesh.At(Ground(x,z),R(0,Tau));Cargo(0,.02f,0);}
        }
        for(int i=0;i<90;i++)Person(R(2.6f,13),R(6.9f,11.4f));
        foreach(var (line,_) in streets)
            for(int i=2;i<line.Length-2;i+=random.Next(5,15))
                if(Core(line[i])>.4f)Person(line[i].X+R(-.35f,.35f),line[i].Y+R(-.35f,.35f));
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

    private void Woods()
    {
        var clusters=new Vector3[]{new(-52,-20,7),new(-60,3,6),new(-34,15,5),new(-29,-45,8),new(-22,-52,7),new(-2,-49,7),new(41,-33,7),new(57,-14,6),
            new(46,18,6),new(32,21,4),new(72,12,8),new(-76,-22,9),new(62,-50,10),new(-6,-74,11),new(-66,-58,11),new(25,-62,9),new(-41,-74,10),new(85,-20,10),new(45,-72,11),new(-92,-6,9),new(-86,18,8),new(15,-44,5),new(36,-19.5f,4)};
        foreach(var c in clusters)
        {
            float turn=R(0,PI);
            int n=(int)(c.Z*c.Z*4.2f);
            for(int i=0;i<n;i++)
            {
                float a=R(0,Tau),r=Sqrt(R())*(1+.35f*Sin(a*3+c.X));
                var p=new Vector2(c.X,c.Y)+new Vector2(Cos(a)*c.Z*1.5f,Sin(a)*c.Z*.85f).Rotated(turn)*r;
                if(!Fits(p.X,p.Y,0,.45f,.45f,.5f))continue;
                Claim(p.X,p.Y,0,.5f,.5f);
                float k=R();
                Plant(k<.34f?OakA:k<.60f?OakB:k<.74f?Pine:k<.84f?Spreading:k<.93f?Plane:Cypress,p.X,p.Y,(1-r*.25f)*R(1.2f,2.1f));
            }
        }
        // Maquis over the hills.
        for(int i=0;i<5200;i++)
        {
            var p=new Vector2(R(-112,112),R(-108,24));
            float cover=.5f+.5f*Sin(p.X*.13f+1.7f*Sin(p.Y*.09f))*Cos(p.Y*.17f+p.X*.05f);
            if(R()>cover*cover||!Fits(p.X,p.Y,0,.35f,.35f,.4f))continue;
            float k=R();
            Plant(k<.46f?Scrub:k<.60f?Olive:k<.80f?OakA:k<.92f?OakB:Pine,p.X,p.Y,k<.46f?R(.4f,.75f):R(.75f,1.45f));
        }
    }
}
