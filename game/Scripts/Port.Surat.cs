using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Surat on the Tapti: castle and green, brick walls, bazaar streets, temples, mosques and the great stepped tank.
internal sealed partial class Port
{
    private void MughalMosque(float x,float z,float yaw,float s)
    {
        var white=new Color("e6dfd1");var red=new Color("b07a5c");
        Claim(x,z,yaw,6.6f*s,6.4f*s);mesh.At(Surface(x,z),yaw);
        mesh.Box(0,-.6f,.4f*s,6.2f*s,.85f,6.0f*s,red.Lightened(.1f),Masonry);
        var hall=new Shell(0,-1.5f*s,5.2f*s,2.0f*s);
        mesh.Box(0,.2f,hall.Z,hall.W,1.75f*s,hall.D,white,Plaster);mesh.Box(0,.2f+1.75f*s,hall.Z,hall.W+.14f,.10f,hall.D+.14f,white.Lightened(.05f),Masonry);
        for(int i=-2;i<=2;i++)Arch(hall,0,i*.98f*s,.24f,(i==0?.84f:.62f)*s,(i==0?1.40f:1.08f)*s,new("3a2d24"),.03f,red);
        foreach(var (u,r) in new[]{(0f,.88f),(-1.65f,.64f),(1.65f,.64f)})
        {
            float y=.3f+1.75f*s,q=r*s;
            mesh.Lathe(new(u*s,y,hall.Z),white,Plaster,24,new(q*.92f,0),new(q*.90f,q*.30f),new(q*1.03f,q*.52f),new(q*1.06f,q*.78f),new(q*.95f,q*1.08f),new(q*.68f,q*1.36f),new(q*.32f,q*1.58f),new(.02f,q*1.78f));
            mesh.Beam(new(u*s,y+q*1.75f,hall.Z),new(u*s,y+q*2.1f,hall.Z),.05f,new("cfa955"));
        }
        foreach(int q in new[]{-1,1})
        {
            var p=new Vector3(q*2.75f*s,.2f,-.45f*s);
            mesh.Lathe(p,white,Plaster,12,new(.30f*s,0),new(.24f*s,3.1f*s),new(.38f*s,3.2f*s),new(.38f*s,3.3f*s));
            for(int i=0;i<6;i++){float a=Tau*i/6;var v=new Vector3(Cos(a),0,Sin(a))*.24f*s;mesh.Beam(p+v+Vector3.Up*3.3f*s,p+v+Vector3.Up*3.8f*s,.05f,white);}
            mesh.Dome(p+Vector3.Up*3.8f*s,.34f*s,.36f*s,white,Plaster,12,5);
        }
        mesh.Box(0,.22f,1.4f*s,1.5f*s,.06f,1.3f*s,new("3f7f80"),Lead);
        foreach(int q in new[]{-1,1})mesh.Box(q*3.05f*s,.2f,.6f*s,.12f,.7f,5.2f*s,white,Plaster);
        // Red sandstone bands, a crest of merlons and kiosks on the corners of the court.
        for(int side=0;side<4;side++){Ledge(hall with{},side,0,.2f+1.52f*s,(side<2?hall.W:hall.D),.05f,.03f,red);}
        for(int i=0;i<(int)(hall.W/.2f);i++)mesh.Box((i+.5f)*.2f-hall.W/2,.3f+1.75f*s,hall.Z+hall.D/2+.02f,.11f,.13f,.06f,white);
        foreach(int q in new[]{-1,1})for(int i=-2;i<2;i++)Panel(hall,0,(i+.5f)*.98f*s,.34f,.10f,1.0f*s,.02f,red.Lightened(.1f),Masonry);
        foreach(int q in new[]{-1,1})Chhatri(q*3.0f*s,.9f,3.1f*s,.52f*s,red.Lightened(.2f),white);
        mesh.Box(0,.2f,3.35f*s,6.1f*s,.62f,.12f,white,Plaster);
        mesh.Box(0,-.4f,3.4f*s,1.5f*s,2.0f*s,.6f*s,red.Lightened(.12f),Masonry);Arch(new(0,3.4f*s,1.5f*s,.6f*s),0,0,.0f,.70f*s,1.15f*s,new("33261c"),.03f,white);
        foreach(int q in new[]{-1,1})Chhatri(q*.52f*s,2.0f*s-.4f,3.4f*s,.40f*s,white,white);
        Stamp(mask,new(x,z),6*s,2);
    }

    private void Surat()
    {
        var red=new Color("a68468");var white=new Color("e4dccb");
        // Castle on the river with four round bastions.
        const float cx=13,cz=-1.4f,half=4.1f;
        Claim(cx,cz,0,2*half+3.4f,2*half+3.4f);
        for(int i=0;i<4;i++)
        {
            float a=i*PI/2;mesh.At(Surface(cx+half*Sin(a),cz+half*Cos(a)),a);
            var wall=new Shell(0,0,2*half,.9f);
            mesh.Box(0,-1.4f,0,2*half,4.1f,.9f,red,Rubble);mesh.Box(0,2.7f,0,2*half,.08f,1.0f,red.Lightened(.1f),Masonry);
            for(int k=-8;k<=8;k++)mesh.Box(k*.46f,2.76f,.36f,.28f,.32f,.16f,red.Lightened(.05f),Rubble);
            for(int k=-3;k<=3;k++)Panel(wall,0,k*1.0f,1.5f,.10f,.36f,.02f,Dark);
            var tower=new Vector3(half,-1.4f,0);
            mesh.Lathe(tower,red.Lightened(.03f),Rubble,24,new(1.62f,0),new(1.42f,4.8f),new(1.52f,4.9f),new(1.52f,5.0f));
            mesh.Lathe(tower+Vector3.Up*5.0f,new("b59c7c"),Paving,20,new(1.45f,0),new(.01f,.01f));
            mesh.Lathe(tower,red.Lightened(.1f),Masonry,24,new(1.52f,3.2f),new(1.55f,3.24f),new(1.55f,3.34f));
            var here=Surface(cx+half*Sin(a),cz+half*Cos(a));var corner=here+new Vector3(half,0,0).Rotated(Vector3.Up,a);
            for(int k=0;k<14;k++){float t=Tau*k/14;mesh.At(corner+new Vector3(1.42f*Cos(t),3.6f,1.42f*Sin(t)),-t);mesh.Box(0,0,0,.18f,.36f,.32f,red.Lightened(.05f),Rubble);}
        }
        mesh.At(Surface(cx,cz));
        FlatBlock(-1.2f,-.8f,2.6f,2.6f,3.0f,red.Lightened(.18f),true);mesh.Dome(new(-1.2f,3.0f,-.8f),.95f,.85f,white,Plaster,20,7);
        FlatBlock(1.5f,1.0f,2.4f,1.7f,1.4f,white,true);HipRoof(new(1.5f,1.0f,2.4f,1.7f),1.42f,.5f,.12f,new("a0654a"));FlatBlock(1.6f,-1.8f,2.0f,1.5f,1.6f,white.Darkened(.06f),true);
        mesh.At(Surface(cx,cz+half));mesh.Box(0,-.6f,.35f,2.0f,4.0f,.7f,red.Lightened(.06f),Masonry);Arch(new(0,.35f,2.0f,.7f),0,0,-.1f,1.0f,1.9f,new("2c1f17"),.03f,white);
        Plant(OakB,cx+2.8f,cz-.1f,1.6f);Plant(Palm,cx-2.7f,cz+2.2f,2.1f);
        MughalMosque(-14,-11.5f,-.1f,1.12f);
        MughalMosque(15.5f,-14.8f,.06f,.78f);
        // Trading factories and the travellers' inn: arcaded courts with terraces on top.
        foreach(var (x,z,a,b,floors) in new[]{(-21.4f,-1.6f,5.6f,4.6f,2),(23.4f,-1.6f,4.9f,4.6f,2),(-2.6f,-13.6f,7.0f,5.8f,2),(-36.5f,-11.5f,6.2f,5.2f,1)})Factory(x,z,-.04f,a,b,floors);
        Tank(TankAt,5.4f);
        // The green before the castle.
        Claim(3.5f,-1.8f,0,7.2f,8.6f,Way);
        for(float x=.8f;x<6.6f;x+=.7f)for(float z=-5.4f;z<2.2f;z+=.7f){Stamp(mask,new(x,z),1.5f,0);Stamp(mask,new(x,z),1.5f,2);}

        Street(.52f,new(-86,-6),new(-58,-7),new(-40,-6.4f),new(-24,-5.6f),new(-8,-6.2f),new(6,-7.6f),new(20,-8.4f),new(34,-7),new(52,-9),new(86,-14));
        Street(.46f,new(-52,1.4f),new(-38,2.0f),new(-24,2.4f),new(-10,3.0f),new(-2,3.6f),new(5.6f,4.0f));
        Street(.44f,new(19.6f,4.4f),new(28,4.4f),new(38,7));
        Street(.46f,new(-8,2.8f),new(-8,-6.2f),new(-9,-18),new(-7,-30),new(-12,-52),new(-10,-90));
        Street(.42f,new(6,3.8f),new(5.4f,-7.6f),new(7,-20),new(11,-32),new(24,-54),new(30,-96));
        Street(.40f,new(-27,2.2f),new(-27.6f,-5.6f),new(-26,-18),new(-29,-30));
        Street(.40f,new(28,4.4f),new(28,-7.6f),new(25,-13),new(24.4f,-21),new(27,-31),new(30,-46));
        Street(.40f,new(-38,-17),new(-26,-18),new(-9,-18.4f),new(7,-20),new(16,-21),new(24.4f,-20.5f));
        Street(.42f,new(-90,30),new(-50,29),new(-20,28),new(10,29.4f),new(40,32),new(90,34));
        Rampart(new(-1,-8),new(48,28.5f));
        // Temples of the Hindu and Jain merchants stand among the houses.
        foreach(var (x,z,k,white2) in new[]{(-15f,-20.5f,1.15f,true),(4f,-25f,1.0f,false),(-31f,-20f,1.0f,false),(36.5f,-9f,1.05f,true),(-41f,-4f,.85f,false),(18f,-27f,.9f,true)})
            if(Settle(x,z,0,3.6f*k,4.6f*k) is Vector2 t)Temple(t.X,t.Y,k,white2?new("e9e2d4"):Pick([new("c9a071"),new("bd8d62"),new("d2b48a")]));
        foreach(var (x,w) in new[]{(-31f,3.6f),(-13.6f,4.2f),(26f,3.8f)})Ghat(u=>Tapti(u)-7.6f,x,w);
        for(int i=0,done=0;i<60&&done<7;i++){float x=R(-40,38);if(Abs(x-13)>7&&DyeYard(x,Tapti(x)-7.6f-R(2.4f,4.6f),R(-.12f,.12f)))done++;}
        var lots=new Fabric(Style.Gujarati,new(1.4f,2.2f),new(1.6f,2.4f),new(0,.12f),.10f,true);
        float City(Vector2 p)=>p.Y>12?0:1-Mathf.SmoothStep(.78f,1.05f,new Vector2((p.X+1)/43,(p.Y+9)/24).Length());
        foreach(var (line,half2) in streets.ToArray())Frontage(line,half2,lots,City);
        foreach(var (x,z,rx,rz,a,f) in new[]{(-32f,-10f,12f,13f,.05f,.95f),(-17f,-22f,13f,8f,-.06f,.9f),(0f,-22f,12f,9f,.05f,.95f),(18f,-17f,12f,9f,.03f,1f),(32f,-9f,11f,14f,-.06f,.9f),(-15f,-2f,8f,6f,.02f,1f),(-1f,-12f,8f,7f,0f,1f),(-36f,-1f,9f,6f,.06f,.8f),(30f,3f,8f,5f,.1f,.9f)})
            Quarter(new(x,z),new(rx,rz),a,4.3f,7,lots,f,.30f);
        for(int i=0;i<1100;i++)
        {
            float x=R(-46,46),z=R(-34,8),a=R(-.4f,.4f),b=R(1.1f,1.7f),d=R(1.1f,1.6f);
            if(R()>City(new(x,z))*.7f||!Fits(x,z,a,b+.2f,d+.2f,.7f))continue;
            Claim(x,z,a,b,d);Home(Style.Gujarati,x,z,a,b,d,-.6f);
        }
        void Shade(float x,float z){float k=R();Plant(k<.44f?Palm:k<.60f?Mango:k<.70f?OakB:k<.80f?Banana:k<.92f?Orchard:Spreading,x,z,k<.50f?R(1.6f,2.6f):R(1.1f,1.9f));}
        Gardens(new(-1,-9),new(45,25),1700,Shade);
        Gardens(new(0,31),new(80,8),360,Shade);
        var crops=new Color[]{new("7d9244"),new("93a052"),new("6c863c"),new("b3a45e"),new("a08a5c"),new("85994a")};
        Farmland(new(-80,34),new(74,-1),new(0,24),12,4,crops);Farmland(new(-2,36),new(78,3),new(0,22),12,4,crops);
        Farmland(new(-84,-34),new(38,2),new(2,24),7,5,crops);Farmland(new(46,-40),new(34,2),new(-2,26),6,5,crops);
        Farmland(new(-44,-62),new(34,2),new(0,20),6,4,crops);Farmland(new(4,-66),new(40,-2),new(0,22),7,4,crops);
        TreeKind Tropic(float k,float y)=>y>9?(k<.55f?Mango:k<.85f?Oak:Scrub):k<.26f?Palm:k<.52f?Mango:k<.64f?OakB:k<.74f?Banyan:k<.86f?Spreading:k<.94f?Banana:Plane;
        Avenues(1.9f,k=>k<.4f?Palm:k<.75f?Mango:OakB);
        Kitchen(240,City);
        HighForest(p=>City(p)>.02f?0:.30f+.40f*Rise(44,88,new Vector2(p.X*.8f,p.Y+6).Length()),Tropic,1.3f,2.6f);
        foreach(var c in new Vector3[]{new(-54,-8,5),new(-50,-40,6),new(-20,-46,6),new(20,-46,6),new(54,-22,5),new(56,6,4),new(-58,40,5),new(-10,46,5),new(34,48,6),new(74,-44,8),new(-76,-50,8),new(0,-72,9),new(44,-70,9),new(-44,-76,9)})Woodland(new(c.X,c.Y),c.Z,1.5f,Tropic,1.2f,2.4f);
        Scatter(6200,new(-105,-95,210,157),.6f,(k,y)=>k<.18f?Scrub:k<.26f?Bramble:Tropic((k-.26f)/.74f,y),City);
        Mountains(6500,30,58,Tropic);
        Crags(2400,.6f);
        Herds(9,City,Cow,5,12);Traffic(24);
        Meadow(.30f,.40f,.22f,City,1.1f);
        foreach(float x in new[]{-35f,-27f,-17.5f,-10f,-1.5f,4.5f,22f,30f})
        {
            float z=Tapti(x)-7.6f;Wharf(x,R(2.8f,4.6f),z-.3f);
            for(int k=0;k<7;k++){float u=x+R(-2,2),v=z-R(.5f,2);if(DryLand(u,v)<.2f)continue;if(R()<.5f)Person(u,v);else{mesh.At(Surface(u,v),R(0,Tau));Cargo(0,.02f,0);}}
        }
        for(int i=0;i<170;i++)
        {
            float x=R(-60,60),q=R()<.5f?-1:1,z=Tapti(x)+q*(7.5f+R(-.4f,.6f));
            Boulder(x,RegionalHeight(x,z)-.03f,z,R(.08f,.26f),.7f);
        }
        Quayside(x=>Tapti(x)-7.6f,-40,34,-1,26,3,false,9,5,1,2,2,4,4,5);
        Crowd(.80f);Green();
    }

    // Market day on the green: booths, tents, elephants waiting for a procession.
    private void Green()
    {
        foreach(var (x,z,h) in new[]{(1.0f,-4.9f,2.3f),(6.4f,1.9f,2.0f)}){Plant(Banyan,x,z,h);}
        foreach(var (x,z,r) in new[]{(5.6f,-4.7f,.85f),(1.0f,1.5f,.80f)})
        {
            mesh.At(Surface(x,z),R(0,Tau));var cloth=Pick([new("b8563c"),new("cfa24c"),new("e2d8c0")]);
            mesh.Lathe(Vector3.Zero,cloth,Cloth,14,new(r,0),new(r*.97f,.46f));mesh.Lathe(new(0,.46f,0),cloth.Lightened(.10f),Cloth,14,new(r*1.12f,-.05f),new(r*.55f,.38f),new(r*.10f,.86f),new(.02f,1.0f));
            mesh.Beam(new(0,1.4f,0),new(0,1.85f,0),.03f,Wood);mesh.Box(.14f,1.70f,0,.26f,.13f,.015f,new("9c2f2a"),Cloth);
        }
        for(int i=0;i<14;i++)
        {
            float x=1.4f+(i%5)*1.05f+R(-.1f,.1f),z=-2.9f+(i/5)*1.35f+R(-.1f,.1f);if(i%5==2&&i>4)continue;
            mesh.At(Surface(x,z),R(-.15f,.15f));foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})mesh.Box(a*.36f,0,b*.28f,.03f,.48f,.03f,Wood);
            LeanTo(0,0,.92f,.76f,.44f,.54f,Pick(Cottons,.06f),Cloth);mesh.Box(0,0,0,.7f,.15f,.4f,Wood);
            for(int k=0;k<5;k++)mesh.Dome(new(R(-.28f,.28f),.15f,R(-.14f,.14f)),R(.04f,.07f),R(.04f,.08f),Pick(Cottons,.1f),Cloth,7,2);
            Person(x+R(-.3f,.3f),z+.5f);
        }
        Elephant(new(2.0f,.9f),.3f,true);Elephant(new(3.2f,1.5f),.1f,true);Elephant(new(4.5f,.9f),-.25f,false);
        for(int i=0;i<64;i++)Person(R(.3f,6.8f),R(-5.8f,2.5f));
        for(int i=0;i<5;i++)Cow(R(.6f,6.4f),R(-5.4f,2.2f));
        for(int i=0;i<26;i++){float a=R(0,Tau),r=R(6.3f,7.4f);Person(TankAt.X+r*Cos(a),TankAt.Y+r*Sin(a));}
    }
    private static readonly Vector2 TankAt=new(33.5f,-20.5f);

    private void Factory(float x,float z,float yaw,float w,float d,int floors)
    {
        const float t=1.15f;var wall=Pick(SuratPaint,.05f);var rim=new Color("e6dccb");float h=floors*.76f;
        Claim(x,z,yaw,w+.5f,d+.5f);
        var turn=new Vector2(0,1).Rotated(-yaw);var side=new Vector2(1,0).Rotated(-yaw);
        void Range(Vector2 at,float turned,float len){var p=new Vector2(x,z)+side*at.X+turn*at.Y;ArcadeRange(p.X,p.Y,yaw+turned,len,t,floors,.76f,wall,rim,Plaster,null);Terrace(new(0,0,len,t),h+.10f,rim,Plaster,new("b9a688"),.16f,true);}
        Range(new(0,-d/2+t/2),0,w);Range(new(0,d/2-t/2),PI,w);Range(new(-w/2+t/2,0),PI/2,d-2*t);Range(new(w/2-t/2,0),-PI/2,d-2*t);
        mesh.At(Surface(x,z),yaw);
        mesh.Box(0,-.4f,0,w-2*t,.44f,d-2*t,new("b5a68a"),Paving);
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})Chhatri(i*(w/2-.32f),h+.12f,j*(d/2-.32f),.50f,rim,rim);
        var gate=new Shell(0,d/2+.03f,1.35f,.34f);mesh.Box(0,-.8f,gate.Z,1.35f,h+1.35f,.34f,wall.Lightened(.10f),Plaster);
        Arch(gate,0,0,-.05f,.66f,1.16f,new("33251b"),.03f,rim);Ledge(gate,0,0,h+.36f,1.45f,.07f,.09f,rim);Oriel(gate,0,0,1.24f,.60f,.44f,.18f,Pick(Teak),rim,true);
        mesh.Beam(new(w/2-.32f,h+.9f,d/2-.32f),new(w/2-.32f,h+2.1f,d/2-.32f),.035f,Wood);mesh.Box(w/2-.10f,h+1.80f,d/2-.32f,.44f,.24f,.015f,Pick([new("a63a2e"),new("d39a34"),new("2f4c78")]),Cloth);
        for(int k=0;k<10;k++)Cargo(R(-.4f,.4f)*(w-2*t),.05f,R(-.4f,.4f)*(d-2*t));
        for(int k=0;k<6;k++)Person(x+R(-.3f,.3f)*(w-2*t),z+R(-.3f,.3f)*(d-2*t),.05f);
        Stamp(mask,new(x,z),Max(w,d)*.85f,2);
    }

    // Many-sided reservoir with steps down to the water and a pavilion on an island.
    private void Tank(Vector2 at,float r)
    {
        var stone=new Color("c2a988");
        for(float x=-r-1.6f;x<=r+1.6f;x+=.12f)for(float z=-r-1.6f;z<=r+1.6f;z+=.12f)
            if(x*x+z*z<(r+1.6f)*(r+1.6f)&&Cell(at.X+x,at.Y+z,out int cell))plan[cell]=Built;
        float top=1.36f;mesh.At(new(at.X,0,at.Y));
        var rows=new List<Vector2>{new(r+1.0f,.2f),new(r+1.0f,top),new(r+.05f,top)};
        for(int i=0;i<6;i++){rows.Add(new(r-i*.30f,top-(i+1)*.155f));rows.Add(new(r-(i+1)*.30f,top-(i+1)*.155f));}
        mesh.Lathe(Vector3.Zero,stone,Masonry,16,[.. rows]);
        for(int i=0;i<16;i++)
        {
            float a=Tau*(i+.5f)/16;var p=new Vector3(Cos(a),0,-Sin(a));
            if(i%4==1){mesh.At(new Vector3(at.X,0,at.Y)+p*(r+.45f),a);Chhatri(0,top,0,.80f,stone.Lightened(.2f),new("e9e2d4"));}
            else if(i%4==3){mesh.At(new Vector3(at.X,0,at.Y)+p*(r-.7f),a);mesh.Box(0,.2f,0,2.5f,top-.2f,.9f,stone.Lightened(.05f),Masonry);}
            else if(R()<.8f)Plant(R()<.5f?Palm:Mango,at.X+p.X*(r+1.7f),at.Y+p.Z*(r+1.7f),R(1.5f,2.2f));
        }
        for(float x=-r;x<=r;x+=.5f)for(float z=-r;z<=r;z+=.5f)if(x*x+z*z<(r-1.5f)*(r-1.5f))Stamp(mask,at+new Vector2(x,z),1.7f,1);
        mesh.At(new(at.X,0,at.Y));
        mesh.Lathe(Vector3.Zero,stone.Lightened(.05f),Masonry,8,new(1.45f,0),new(1.45f,.62f),new(1.25f,.62f),new(1.25f,.80f),new(.01f,.80f));
        for(int i=0;i<8;i++){float a=Tau*i/8;mesh.Beam(new(.95f*Cos(a),.80f,.95f*Sin(a)),new(.95f*Cos(a),1.62f,.95f*Sin(a)),.10f,new("e9e2d4"));}
        mesh.Lathe(new(0,1.60f,0),new("d8c9ae"),Masonry,8,new(1.32f,0),new(1.32f,.07f),new(.01f,.08f));mesh.Dome(new(0,1.67f,0),.80f,.72f,new("e9e2d4"),Plaster,16,6);mesh.Beam(new(0,2.35f,0),new(0,2.75f,0),.04f,new("cfa955"));
        Stamp(mask,at,r+2.2f,2);
    }

    // Brick curtain wall with round towers and a gate wherever a road passes.
    private void Rampart(Vector2 centre,Vector2 radius)
    {
        var brick=new Color("b98a66");var cope=new Color("d3bd9a");
        var line=new List<Vector2>();
        for(float a=.30f;a>-PI-.30f;a-=.0035f)
        {
            var p=centre+new Vector2(radius.X*Cos(a),radius.Y*Sin(a))*(1+.035f*Sin(a*7));
            if(DryLand(p.X,p.Y)>.8f&&(line.Count==0||line[^1].DistanceTo(p)>.5f))line.Add(p);
        }
        bool Road(Vector2 p)=>Cell(p.X,p.Y,out int at)&&plan[at]==Way;
        var open=new bool[line.Count];
        for(int i=0;i<line.Count;i++)open[i]=Road(line[i]);
        void Tower(Vector2 p,float r,float h)
        {
            Claim(p.X,p.Y,0,2*r+.3f,2*r+.3f);mesh.At(Surface(p.X,p.Y));
            mesh.Lathe(new(0,-1.4f,0),brick.Lightened(.03f),Brick,16,new(r*1.16f,0),new(r,1.4f+h),new(r*1.08f,1.45f+h),new(r*1.08f,1.60f+h),new(r*.9f,1.60f+h),new(r*.9f,1.45f+h),new(.01f,1.46f+h));
            mesh.Lathe(Vector3.Zero,cope,Plaster,16,new(r*1.06f,h-.30f),new(r*1.06f,h-.22f));
            for(int k=0;k<10;k++){float t=Tau*k/10;mesh.Box(r*.98f*Cos(t),h+.20f,r*.98f*Sin(t),.17f,.19f,.17f,brick.Lightened(.06f),Brick);}
        }
        for(int i=1;i<line.Count;i++)
        {
            Vector2 a=line[i-1],b=line[i],m=(a+b)/2;
            if(open[i]||open[i-1])
            {
                if(!open[i]||i+1==line.Count||open[i-1])continue;
                int e=i;while(e+1<line.Count&&open[e+1])e++;
                var c=(line[i]+line[e])/2;var along=(line[e]-line[Math.Max(0,i-1)]).Normalized();
                foreach(int q in new[]{-1,1})Tower(c+along*q*1.25f,.62f,2.0f);
                mesh.At(Surface(c.X,c.Y),Atan2(-along.Y,along.X));
                foreach(int q in new[]{-1,1})mesh.Box(q*.72f,-.6f,0,.36f,2.0f,.9f,brick,Brick);
                mesh.Box(0,1.15f,0,1.8f,.75f,.9f,brick,Brick);mesh.Box(0,1.90f,0,1.9f,.07f,1.0f,cope,Masonry);
                var arch=new Shell(0,0,1.8f,.9f);foreach(int s in new[]{0,1})for(int k=0;k<6;k++){float u=PI*k/6,v=PI*(k+1)/6;var f=On(arch,s,0,.86f,.0f);float g=s==0?1:-1;mesh.Face(f+new Vector3(g*.54f*Cos(u),.30f*Sin(u),0),f+new Vector3(g*.54f*Cos(u),.34f,0),f+new Vector3(g*.54f*Cos(v),.34f,0),f+new Vector3(g*.54f*Cos(v),.30f*Sin(v),0),cope,Plaster);}
                foreach(int q in new[]{-1,0,1})Chhatri(q*.56f,1.95f,0,.46f,cope,new("e9e2d4"));
                continue;
            }
            float yaw=Atan2(-(b-a).Y,(b-a).X),len=a.DistanceTo(b)+.03f;
            Claim(m.X,m.Y,yaw,len,1.0f);
            mesh.At(Surface(m.X,m.Y),yaw);
            mesh.Box(0,-1.2f,0,len,2.45f,.46f,brick,Brick);mesh.Box(0,1.25f,0,len,.06f,.56f,cope,Masonry);mesh.Box(0,-1.2f,0,len,1.5f,.60f,brick.Darkened(.10f),Rubble);
            foreach(int q in new[]{-1,1})mesh.Box(q*len*.25f,1.30f,-.18f,len*.30f,.20f,.13f,brick.Lightened(.05f),Brick);
            if(i%13==6)Tower(m,.80f,1.75f);
        }
    }

    // Nagara temple: a porch, a hall under a stepped roof and the curved spire over the shrine.
    private void Temple(float x,float z,float k,Color stone)
    {
        Claim(x,z,0,3.7f*k,4.7f*k);mesh.At(Surface(x,z));
        var gold=new Color("d3a848");
        mesh.Box(0,-.8f,0,3.4f*k,1.14f,4.4f*k,stone.Darkened(.12f),Masonry);mesh.Box(0,.34f,0,3.2f*k,.10f,4.2f*k,stone,Masonry);
        for(int i=0;i<4;i++)mesh.Box(0,-.6f,(2.2f+.13f*i)*k,1.2f*k,.94f-.2f*i,.16f*k,stone.Darkened(.06f),Masonry);
        void Spire(float u,float v,float w,float h,float y)
        {
            const int n=13;
            for(int i=0;i<n;i++)
            {
                float t=i/(float)n,q=w*(1-.80f*Pow(t,2.1f)),hh=h/n;
                mesh.Box(u,y+i*hh,v,q,hh*.78f,q,stone.Lightened(.02f*(i%2)),Masonry);mesh.Box(u,y+i*hh,v,q*1.14f,hh*.52f,q*.52f,stone.Lightened(.05f),Masonry);mesh.Box(u,y+i*hh,v,q*.52f,hh*.52f,q*1.14f,stone.Lightened(.05f),Masonry);
            }
            mesh.Lathe(new(u,y+h,v),stone.Lightened(.08f),Masonry,14,new(w*.12f,0),new(w*.24f,w*.06f),new(w*.24f,w*.13f),new(w*.09f,w*.19f));mesh.Lathe(new(u,y+h+w*.18f,v),gold,0,8,new(w*.08f,0),new(w*.10f,w*.10f),new(.01f,w*.30f));
        }
        float top=.44f+.95f*k;
        var shrine=new Shell(0,-1.15f*k,1.5f*k,1.5f*k);mesh.Box(0,.44f,shrine.Z,shrine.W,.95f*k,shrine.D,stone,Masonry);
        for(int side=1;side<4;side++){Panel(shrine,side,0,.62f,.40f*k,.62f*k,.03f,stone.Lightened(.1f),Masonry);Arch(shrine,side,0,.66f,.24f*k,.50f*k,new("3a2a20"),.05f);foreach(int q in new[]{-1,1})Ledge(shrine,side,q*.5f*k,.60f,.18f*k,.60f*k,.05f,stone.Lightened(.05f),Masonry);}
        Course(shrine,top-.06f,.08f,.07f,stone.Lightened(.05f),Masonry);
        Spire(0,shrine.Z,1.42f*k,2.7f*k,top);foreach(int q in new[]{-1,1})Spire(q*.62f*k,shrine.Z+.34f*k,.50f*k,1.15f*k,top);Spire(0,shrine.Z+.66f*k,.62f*k,1.5f*k,top);
        // Hall and porch.
        var hall=new Shell(0,.45f*k,2.1f*k,1.7f*k);mesh.Box(0,.44f,hall.Z,hall.W,.30f,hall.D,stone,Masonry);
        foreach(float u in new[]{-1f,-.34f,.34f,1f})foreach(float v in new[]{-1f,-.34f,.34f,1f})if(Abs(u)>.9f||Abs(v)>.9f)mesh.Beam(new(u*hall.W*.45f,.5f,hall.Z+v*hall.D*.45f),new(u*hall.W*.45f,top-.05f,hall.Z+v*hall.D*.45f),.13f*k,stone.Lightened(.04f));
        mesh.Box(0,.5f,hall.Z,hall.W*.62f,top-.5f,hall.D*.62f,new("4a372a"),Masonry);
        for(int i=0;i<6;i++){float q=1.12f-.17f*i;mesh.Box(0,top-.04f+i*.13f*k,hall.Z,hall.W*q,.10f*k,hall.D*q,stone.Lightened(.02f*(i%2)),Masonry);}
        mesh.Dome(new(0,top+.72f*k,hall.Z),.22f*k,.18f*k,stone.Lightened(.1f),Masonry,10,3);mesh.Beam(new(0,top+.86f*k,hall.Z),new(0,top+1.1f*k,hall.Z),.05f,gold);
        foreach(int q in new[]{-1,1})mesh.Beam(new(q*.42f*k,.44f,1.72f*k),new(q*.42f*k,top-.10f,1.72f*k),.12f*k,stone.Lightened(.06f));
        mesh.Box(0,top-.12f,1.55f*k,1.2f*k,.09f,.8f*k,stone,Masonry);for(int i=0;i<3;i++)mesh.Box(0,top-.03f+i*.09f,1.55f*k,(1.05f-.3f*i)*k,.09f,(.70f-.2f*i)*k,stone,Masonry);
        float peak=top+2.7f*k+.45f*k;mesh.Beam(new(.05f,top+2.5f*k,shrine.Z),new(.05f,peak+.75f,shrine.Z),.028f,Wood);
        mesh.Face(new(.06f,peak+.45f,shrine.Z),new(.62f,peak+.56f,shrine.Z+.05f),new(.06f,peak+.73f,shrine.Z),new(.06f,peak+.73f,shrine.Z),new("c8452c"),Cloth);
        for(int i=0;i<7;i++)Person(x+R(-1.5f,1.5f)*k,z+R(1.9f,3.2f)*k,i<3?.44f:0);
        Stamp(mask,new(x,z),4.2f*k,2);
    }

    private void Elephant(Vector2 at,float yaw,bool howdah)
    {
        mesh.At(Surface(at.X,at.Y),yaw);var hide=new Color("6d655f").Darkened(R(0,.12f));
        mesh.Box(0,.30f,0,.52f,.20f,.32f,hide,Cloth);foreach(float u in new[]{-.17f,0,.17f})mesh.Dome(new(u,.42f,0),.20f,.24f,hide,Cloth,10,4);
        foreach(int q in new[]{-1,1})foreach(int s in new[]{-1,1})mesh.Lathe(new(q*.19f,-.03f,s*.11f),hide.Darkened(.1f),Cloth,7,new(.062f,0),new(.068f,.38f));
        mesh.Dome(new(.38f,.44f,0),.145f,.20f,hide,Cloth,10,4);mesh.Box(.38f,.34f,0,.20f,.14f,.18f,hide,Cloth);
        mesh.Beam(new(.50f,.46f,0),new(.58f,.22f,0),.075f,hide);mesh.Beam(new(.58f,.22f,0),new(.55f,.04f,0),.050f,hide);
        foreach(int s in new[]{-1,1}){mesh.Face(new(.32f,.32f,s*.13f),new(.42f,.34f,s*.13f),new(.38f,.58f,s*.15f),new(.24f,.52f,s*.25f),hide.Lightened(.05f),Cloth);mesh.Beam(new(.48f,.34f,s*.06f),new(.62f,.30f,s*.08f),.022f,new("eee6d2"));}
        var cloth=Pick([new("a63a2e"),new("7a3350"),new("2f4c78")]);mesh.Box(-.02f,.40f,0,.36f,.27f,.43f,cloth,Cloth);mesh.Box(-.02f,.40f,0,.38f,.04f,.45f,new("d3a848"),Cloth);
        if(howdah){foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})mesh.Beam(new(-.02f+i*.13f,.66f,j*.11f),new(-.02f+i*.13f,.98f,j*.11f),.025f,new("d3a848"));mesh.Box(-.02f,.66f,0,.32f,.08f,.27f,new("d3a848"));mesh.Dome(new(-.02f,.97f,0),.19f,.17f,cloth.Lightened(.08f),Cloth,10,4);}
        else{mesh.Dome(new(.16f,.64f,0),.05f,.17f,new("ece2cc"),Cloth,6,3);}
    }
}
