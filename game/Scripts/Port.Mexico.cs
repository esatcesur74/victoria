using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Mexico City about 1600, seen from the west over the lake towards Iztaccihuatl and Popocatepetl: the Spanish town laid out with a
// cord inside its canals, the four Indian wards of San Juan Tenochtitlan round it and Tlatelolco to the north, causeways to the
// shore, gardens built in the water. Heights, causeways and the places of convents are measured; the lake is drawn as maps of the
// time show it before the great flood, and churches are larger than the blocks they stand in. A new cathedral grows beside the old.
internal sealed partial class Port
{
    private static bool Traza(Vector2 p)=>p.X is >-28.6f and <24.6f&&p.Y is >-27.2f and <20.4f;
    private static float Mexicans(Vector2 p)
    {
        if(Traza(p))return 1;
        if(p.X is >-70.5f and <45.5f&&p.Y is >-47.5f and <42.5f)
        {
            float rim=Min(Min(p.X+71,46-p.X),Min(p.Y+48,43-p.Y));float far=Max(Max(-28.6f-p.X,p.X-24.6f),Max(-27.2f-p.Y,p.Y-20.4f));
            float tlatelolco=.95f*Oval(p,-57,8,13,19);return Max(tlatelolco,Mathf.SmoothStep(-1,3,rim)*Mathf.Lerp(.92f,.50f,Mathf.Clamp(far/22,0,1)));
        }
        float tacuba=.85f*Oval(p,-50,136,15,12),shore=.6f*Oval(p,-26,100,10,9);return Max(tacuba,Max(shore,.62f*Oval(p,46,96,10,8)));
    }
    private readonly List<(Vector2 From,Vector2 To,float Half)> puentes=[];
    // Straight street that gives way to convents and leaps the canals on bridges.
    private void Calle(float half,params Vector2[] bends)
    {
        var line=Curve(bends);var run=new List<Vector2>();Vector2? last=null;bool wet=false;
        void Flush(){if(run.Count>2)Street(half,[..run]);run.Clear();}
        foreach(var p in line)
        {
            bool water=Inland(p.X,p.Y)<.22f,free=!water&&Cell(p.X,p.Y,out int at)&&plan[at]!=Built;
            if(free){if(run.Count==0&&wet&&last is Vector2 q&&q.DistanceTo(p)<4.2f)puentes.Add((q,p,half));run.Add(p);last=p;wet=false;}else{Flush();if(water)wet=true;else last=null;}
        }
        Flush();
    }

    private void Mexico()
    {
        const float S=PI/2,N=-PI/2,W=0,E=PI;   // Fronts to the south, north, west and east of the real town.
        var works=new List<Action>();
        void Ground(float x,float z,float yaw,float w,float d,float lift,Action build){Shelf(x,z,yaw,w,d,lift,1.2f);Claim(x,z,yaw,w+.24f,d+.24f);works.Add(build);}
        Vector2 At(float x,float z,float yaw,float u,float v)=>new(x+u*Cos(yaw)+v*Sin(yaw),z-u*Sin(yaw)+v*Cos(yaw));
        // Open ground of trodden earth and gravel, kept clear of houses.
        void Esplanade(float x,float z,float w,float d){Claim(x,z,0,w,d,Way);for(float u=-w/2+.3f;u<w/2;u+=.45f)for(float v=-d/2+.3f;v<d/2;v+=.45f)Stamp(mask,new(x+u,z+v),.95f,0);}
        Color Wall(int i)=>i<6?Tezontle[i]:Encalado[(i-6)%Encalado.Length];int Skin(int i)=>i<6?Rubble:Plaster;
        // House of friars or nuns: church, court at one side, wall of the garden behind it.
        void Convent(float x,float z,float yaw,float k,int hand,float cw,float cd,int tone,int roof,bool tower,float back=0)
        {
            float cu=hand*(.98f*k+cw/2+.05f);var c=At(x,z,yaw,cu,-back);Ground(x,z,yaw,2.1f*k,5.0f*k,.05f,()=>FriarsChurch(x,z,yaw,k,roof,tower,Wall(tone),Skin(tone)));Ground(c.X,c.Y,yaw,cw,cd,.05f,()=>Claustro(c.X,c.Y,yaw,cw,cd,2,Wall(tone),Skin(tone)));
        }
        void Nuns(float x,float z,float yaw,float k,int tone,float cd=3.6f,int hand=1)
        {
            var c=At(x,z,yaw,0,-.68f*k-cd/2-.06f);float cw=4.0f*k;Ground(x,z,yaw,4.1f*k,1.5f*k,.05f,()=>NunsChurch(x,z,yaw,k,Wall(tone),Skin(tone),hand));Ground(c.X,c.Y,yaw,cw,cd,.05f,()=>Claustro(c.X,c.Y,yaw,cw,cd,2,Wall(tone),Skin(tone)));
        }
        void Yard(float x,float z,float yaw,float w,float d,int tone){Shelf(x,z,yaw,w,d,.03f,1.0f);Esplanade(x,z,w,d);Claim(x,z,yaw,w+.2f,d+.2f);works.Add(()=>Atrio(x,z,yaw,w,d,Wall(tone),Skin(tone)));}
        void Chapel(float x,float z,float yaw,float k)=>Ground(x,z,yaw,1.9f*k,3.0f*k,.03f,()=>Ermita(x,z,yaw,k));

        // Main square: palace, old and new cathedral, council house, arcade of the merchants, houses of the Marquis.
        Esplanade(-.5f,-3.9f,7.6f,11.6f);Shelf(-.5f,-4.0f,0,8.0f,12.0f,.04f,1.4f);
        Ground(-1.9f,-13.9f,W,9.6f,7.2f,.06f,()=>ViceregalPalace(-1.9f,-13.9f,W));
        Ground(-6.3f,-2.7f,W,3.9f,5.9f,.05f,()=>OldCathedral(-6.3f,-2.7f,W));Ground(-12.4f,-3.4f,S,6.0f,7.8f,.05f,()=>NewCathedral(-12.4f,-3.4f,S));
        Ground(7.7f,-3.0f,N,9.4f,2.0f,.05f,()=>Portales(7.7f,-3.0f,N,9.2f,1.8f,Tezontle[1],Rubble,true));Ground(-.4f,3.9f,E,6.4f,1.8f,.05f,()=>Portales(-.4f,3.9f,E,6.2f,1.6f,Encalado[0],Plaster));
        Ground(-10.4f,5.2f,W,5.4f,3.8f,.05f,()=>MexicoLot(-10.4f,5.2f,W,5.2f,3.7f,2));
        // Franciscans with the great yard, Dominicans and the Inquisition on their square, Augustinians, Jesuits, Mercedarians.
        Ground(-1.2f,12.9f,W,2.0f,4.7f,.06f,()=>FriarsChurch(-1.2f,12.9f,W,.95f,1,false,Encalado[5],Plaster));Ground(1.38f,12.9f,W,2.9f,4.4f,.05f,()=>Claustro(1.38f,12.9f,W,2.9f,4.4f,2,Encalado[5],Plaster));Yard(.4f,17.0f,W,4.6f,3.3f,8);
        Convent(-25.0f,-1.2f,S,.95f,-1,4.0f,4.4f,0,1,true);Street(1.9f,new(-20.6f,-1.6f),new(-19.6f,-1.4f));Ground(-21.4f,-7.2f,W,4.2f,4.0f,.05f,()=>Collegium(-21.4f,-7.2f,W,4.2f,4.0f,Tezontle[3],Rubble,false));
        Convent(12.6f,8.9f,N,1.02f,-1,4.2f,4.4f,2,1,true,.2f);Convent(-7.0f,10.6f,W,.80f,-1,3.0f,3.6f,3,0,false);Convent(-22.8f,-19.6f,S,.86f,-1,3.6f,4.0f,1,0,false);Convent(10.2f,-23.6f,W,.92f,1,3.6f,4.2f,5,0,true);
        // Nunneries.
        Nuns(-14.6f,10.4f,S,.92f,4);Nuns(-24.6f,14.0f,S,1.0f,7,3.4f,-1);Nuns(-22.6f,-14.0f,S,.84f,9,3.2f);Nuns(20.6f,.4f,S,.98f,10,3.6f);Nuns(20.4f,10.4f,S,.90f,2,3.4f,-1);Nuns(-7.0f,-22.0f,S,.80f,6,3.0f);Nuns(15.8f,26.6f,W,.88f,8,3.2f);
        // University and the Volador market before it, hospital of Jesus, Holy Cross, Saint Paul, Saint Sebastian, Saint Mary the Round.
        Ground(13.0f,-14.2f,W,4.6f,4.6f,.05f,()=>Collegium(13.0f,-14.2f,W,4.6f,4.6f,Tezontle[4],Rubble,true));Convent(12.6f,-4.4f,W,.78f,1,3.0f,4.0f,1,0,false);Convent(21.0f,-17.6f,W,.86f,1,2.8f,3.6f,8,0,false);
        Convent(-2.0f,-34.4f,W,.84f,1,2.8f,3.4f,10,0,false);Convent(-36.4f,-20.6f,W,.82f,-1,2.8f,3.4f,7,0,false);Convent(-35.0f,27.0f,W,.82f,1,2.8f,3.4f,11,0,false);Convent(-11.6f,29.6f,S,.70f,-1,2.4f,3.0f,3,0,true);Convent(-20.4f,31.2f,S,.72f,-1,2.6f,3.0f,6,0,false);Convent(-4.4f,36.0f,E,.76f,-1,2.8f,3.2f,9,0,false);
        // Alameda and Tlatelolco with its church, yard, council house and market.
        Shelf(-5.6f,27.8f,0,7.2f,7.2f,.03f,1.2f);Claim(-5.6f,27.8f,0,7.8f,7.8f);works.Add(()=>PoplarWalk(-5.6f,27.8f,7.0f,7.0f));
        Convent(-58.6f,4.4f,W,1.16f,1,4.4f,4.6f,0,0,false);Yard(-58.4f,10.2f,W,5.0f,5.4f,0);Ground(-51.0f,12.6f,N,5.4f,2.0f,.04f,()=>Portales(-51.0f,12.6f,N,5.2f,1.8f,Encalado[2],Plaster,true));
        Esplanade(-56.6f,18.8f,8.4f,8.8f);Shelf(-56.6f,18.8f,0,8.6f,9,.02f,1.2f);Esplanade(8.4f,28.2f,5.4f,8.2f);Shelf(8.4f,28.2f,0,5.6f,8.4f,.02f,1.2f);Esplanade(8.3f,-12.6f,3.2f,5.6f);
        foreach(var (x,z,k) in new[]{(36f,0f,1.0f),(35f,18f,.95f),(34f,-22f,.95f),(16f,-37f,.9f),(3f,-41f,.8f),(-14f,-37f,.95f),(-38f,3f,.95f),(-44f,26f,.9f),(-64f,-8f,.85f),(-52f,-26f,.9f),(30f,33f,.9f),(-52f,34f,.85f),(27f,-39f,.8f),(-30f,-38f,.85f),(-66f,24f,.8f)})Chapel(x,z,W,k);

        // Streets drawn with a cord: east to west and north to south, bank streets along the royal canal.
        foreach(var (x,z0,z1,h) in new[]{(-25.6f,20.2f,-46f,.34f),(-21.4f,20.2f,-27f,.34f),(-17.2f,20.4f,-46f,.46f),(-12.8f,20.2f,2.8f,.36f),(-12.8f,-9.8f,-27f,.36f),(-8.6f,20.2f,2.8f,.36f),(-8.6f,-9.8f,-46f,.36f),(-2.6f,20.4f,4.8f,.44f),(3.25f,20.2f,-46f,.34f),(6.0f,41f,-27f,.34f),(10.4f,20.2f,-46f,.40f),(14.6f,20.2f,-27f,.34f),(18.8f,40f,-46f,.36f),(23.2f,20.2f,-27f,.32f)})Calle(h,new(x,z0),new(x,(z0+z1)/2),new(x,z1));
        foreach(var (z,x0,x1,h) in new[]{(19.2f,-28f,24.2f,.34f),(13.2f,-28f,24.2f,.36f),(7.6f,-28f,45f,.38f),(2.6f,-28f,24.2f,.40f),(-9.6f,-46f,45f,.42f),(-18.4f,-28f,24.2f,.34f),(-23.8f,-46f,45f,.36f),(-29.6f,-28f,24.2f,.36f)})Calle(h,new(x0,z),new((x0+x1)/2,z),new(x1,z));
        // Causeways and the straight ways that lead to them: Tacuba, Chapultepec, Tepeyac, Iztapalapa.
        Calle(.62f,new(-16.6f,20.4f),new(-15.8f,28),new(-15.6f,36),new(-16.6f,50),new(-19.2f,69.8f),new(-31,104),new(-44,127),new(-54.7f,146));Calle(.50f,new(18.8f,21),new(19,34),new(24,47),new(31,68),new(38,90),new(46,110),new(49,117));
        Calle(.56f,new(-28,2.6f),new(-44,3.0f),new(-62,3),new(-90,-5),new(-120,-15),new(-152,-27));Calle(.62f,new(24.4f,-4.6f),new(32,-7),new(40,-9),new(58,-13),new(82,-20),new(120,-33),new(196,-64));Calle(.46f,new(24.2f,7.6f),new(32,12),new(40,16),new(66,23),new(96,28),new(130,31));
        // Lanes of the wards wind; market square and dyke have their own.
        Calle(.40f,new(-28,-9.6f),new(-46,-9),new(-60,-7),new(-68,-4));Calle(.36f,new(-28,13.2f),new(-40,14),new(-52.6f,16));Calle(.34f,new(-60,-40),new(-59,-20),new(-61.6f,-2));Calle(.34f,new(-62.6f,14),new(-64,26),new(-60,38));Calle(.34f,new(-33,38),new(-32,20),new(-33,4),new(-32,-14),new(-33,-34));Calle(.34f,new(-46,36),new(-44,12),new(-45,-10),new(-43,-40));Calle(.36f,new(28,38),new(29,20),new(28,2),new(29,-18),new(28,-42));Calle(.32f,new(39,34),new(40,16),new(39,-2),new(41,-20),new(39,-36));Calle(.34f,new(20,-34),new(2,-37),new(-20,-34),new(-44,-36),new(-62,-34));Calle(.34f,new(24,36),new(8,35),new(-10,39),new(-28,37),new(-50,38));

        foreach(var w in works)w();
        foreach(var (a,b,h) in puentes)Span(a,b,h*2+.24f,.20f,R()<.6f?Cantera.Darkened(.06f):Vigas.Lightened(.1f),Masonry);
        // Drinking water comes in on arches beside two of the causeways and ends in boxes of stone.
        void Aqueduct(Vector2[] way,float off,float level){for(int i=1;i<way.Length;i++){Vector2 t=(way[i]-way[i-1]).Normalized().Orthogonal()*off;Arches(way[i-1]+t,way[i]+t,level,.30f,Tezon.Lightened(.10f));}var e=way[0]+(way[1]-way[0]).Normalized().Orthogonal()*off;mesh.At(new(e.X,GroundAt(e.X,e.Y),e.Y));mesh.Box(0,-.4f,0,.9f,1.0f+level*.8f,.9f,Cantera,Masonry);Square(new(0,.6f+level*.8f,0),Cantera,Masonry,new(.52f,0),new(.52f,.06f),new(.05f,.42f));foreach(int q in new[]{-1,1})mesh.Lathe(new(q*.8f,-.1f,0),Cantera,Masonry,10,new(.36f,0),new(.36f,.30f),new(.29f,.30f),new(.28f,.2f),new(.01f,.2f));for(int i=0;i<9;i++)Person(e.X+R(-1.6f,1.6f),e.Y+R(-1.2f,1.2f));}
        Aqueduct([new(-15.7f,33.6f),new(-15.6f,36),new(-16.6f,50),new(-19.2f,69.8f),new(-31,104),new(-44,127)],-.86f,1.75f);Aqueduct([new(18.9f,24.6f),new(19,34),new(24,47),new(31,68),new(38,90),new(46,110)],-.74f,1.75f);
        // Face of stone and stakes along the dyke of San Lazaro, with sluices for the canoes.
        Vector2[] dyke=Curve([new(-74,-6),new(-62,-26),new(-40,-46),new(-20,-56.6f),new(0,-60.5f),new(20,-55),new(38,-41),new(50,-24),new(57,-13)]);
        for(int i=1;i<dyke.Length;i++){var m=(dyke[i-1]+dyke[i])/2;if(Inland(m.X,m.Y)<.2f)continue;var t=(dyke[i]-dyke[i-1]).Normalized();float yaw=Atan2(-t.Y,t.X);foreach(int q in new[]{-1,1}){float o=0;while(o<1.6f&&Inland(m.X+t.Y*q*-o,m.Y+t.X*q*o)>.0f)o+=.08f;var p=m+new Vector2(-t.Y,t.X)*q*(o+.04f);mesh.At(new(p.X,0,p.Y),yaw);mesh.Box(0,-1,0,.56f,1.0f+R(.22f,.30f),.16f,Pick(Tezontle,.08f).Lerp(Cantera,R(.1f,.5f)),Rubble);if(i%2==0)mesh.Beam(new(0,-.6f,.12f*q),new(0,R(.34f,.5f),.12f*q),.05f,Vigas);}if(i%3==0&&R()<.5f)Person(m.X,m.Y);if(i%4==1)Plant(R()<.6f?Willow:Poplar,m.X+R(-.3f,.3f),m.Y+R(-.3f,.3f),R(1.1f,1.7f));}
        foreach(int i in new[]{16,42,66,92,118}){if(i>=dyke.Length-1)continue;var t=(dyke[i+1]-dyke[i-1]).Normalized();Compuerta(dyke[i],Atan2(-t.Y,t.X));}

        // The royal canal has walls of stone and steps through the middle of the town.
        foreach(int q in new[]{-1,1})
        {
            float Bank(float z){float x=4.6f;while(Abs(x-4.6f)<2&&Inland(x,z)<.12f)x+=q*.06f;return x;}
            for(float z=-26;z<20;z+=.62f)
            {
                // The mason draws a line; the survey is a coast of small steps.
                float x=0;for(int k=-4;k<=4;k++)x+=Mathf.Clamp(Bank(z+k*.62f)-4.6f,-1.25f,1.25f)/9;x+=4.6f;if(puentes.Any(b=>Geometry2D.GetClosestPointToSegment(new(x,z),b.From,b.To).DistanceTo(new(x,z))<.55f))continue;
                float top=0;for(int k=-2;k<=2;k++)top+=Mathf.Clamp(GroundAt(x+q*.40f,z+k*.62f)+.02f,.16f,.62f)/5;var c=Tezontle[2].Lerp(Cantera,R(.35f,.62f)).Darkened(.12f);
                mesh.At(new(x,0,z));mesh.Box(q*.07f,-1.2f,0,.22f,1.2f+top,.64f,c,Rubble);mesh.Box(q*.07f,top,0,.26f,.045f,.64f,Cantera.Darkened(R(.10f,.20f)),Masonry);
                if(R()<.10f)for(int i=0;i<4;i++)mesh.Box(-q*(.12f+i*.11f),-1.2f,0,.12f,1.2f+top-(i+1)*top/4.6f,.56f,c,Masonry);
            }
        }

        // The square: fountain, gallows and pillory, wooden shops in rows, the market of the Indians.
        mesh.At(Surface(-1.0f,-6.0f));mesh.Lathe(new(0,-.05f,0),Cantera,Masonry,8,new(.70f,0),new(.70f,.34f),new(.60f,.35f),new(.59f,.2f));mesh.Lathe(new(0,.22f,0),new("567672"),Pool,8,new(.59f,0),new(.01f,.005f));mesh.Lathe(new(0,.1f,0),Cantera,Masonry,8,new(.12f,0),new(.09f,.5f),new(.34f,.62f),new(.32f,.66f),new(.06f,.66f),new(.05f,.95f),new(.12f,1.05f),new(.01f,1.12f));Claim(-1.0f,-6.0f,0,1.5f,1.5f);
        mesh.At(Surface(1.9f,-7.6f));mesh.Box(0,-.2f,0,1.1f,.55f,.9f,Cantera,Masonry);foreach(int q in new[]{-1,1})mesh.Beam(new(q*.4f,.3f,0),new(q*.4f,1.45f,0),.06f,Vigas);mesh.Beam(new(-.5f,1.45f,0),new(.5f,1.45f,0),.06f,Vigas);Claim(1.9f,-7.6f,0,1.3f,1.1f);mesh.At(Surface(-3.4f,-7.6f));Square(new(0,-.1f,0),Cantera,Masonry,new(.34f,0),new(.34f,.2f),new(.22f,.2f),new(.22f,.36f));mesh.Lathe(new(0,.2f,0),Cantera,Masonry,8,new(.08f,0),new(.07f,.9f),new(.12f,.95f),new(.01f,1.1f));Claim(-3.4f,-7.6f,0,.8f,.8f);
        for(int j=0;j<2;j++)for(int i=0;i<7;i++){float x=-3.4f+i*.98f,z=.9f-j*1.55f;if(!Free(new(x,z),.42f,.05f))continue;mesh.At(Surface(x,z),j==0?E:W);var s=new Shell(0,0,.92f,.62f);var board=Pick(Woodwork,.08f).Lerp(Vigas,.5f);mesh.Box(0,-.1f,0,.92f,.80f,.62f,board,0);Panel(s,0,0,.18f,.72f,.40f,.012f,new("2c2620"));Panel(s,0,0,.14f,.76f,.05f,.05f,Plank);LeanTo(0,.44f,.96f,.34f,.52f,.66f,Pick([new("b7a577"),new("cfc4aa"),new("a94f3a")]),Cloth);GableRoof(s,.70f,.5f,.06f,Pick([new("7d6750"),new("8f7a5e")]),board,0,false,Slate,.03f);Claim(x,z,0,1.0f,.7f);if(R()<.8f)Person(x,z+(j==0?-.62f:.62f));}
        Tianguis(new(.0f,-3.4f),new(3.5f,1.5f),0,16);Tianguis(new(8.3f,-12.6f),new(1.5f,2.6f),0,12);Tianguis(new(8.4f,28.2f),new(2.6f,4.0f),0,30);Tianguis(new(-56.6f,18.8f),new(4.1f,4.3f),0,46);Tianguis(new(-20.2f,-1.5f),new(1.4f,1.2f),0,3);
        SetAside();LayGreat();

        // Houses: wall to wall in the Spanish blocks; in the wards rooms of adobe round yards, each with its strip of water or field.
        var town=new Fabric(Style.Mexican,new(1.15f,1.95f),new(1.5f,2.4f),new(0,.05f),.05f,true);var ward=new Fabric(Style.Mexican,new(1.3f,2.0f),new(1.5f,2.1f),new(.05f,.45f),.10f);
        void Lot(float x,float z,float w,float d,float wealth,float yaw=0){Vector2? at=Fits(x,z,yaw,w,d,.3f)?new(x,z):Settle(x,z,yaw,w,d);if(at is not Vector2 p||p.DistanceTo(new(x,z))>4)return;Claim(p.X,p.Y,yaw,w+.12f,d+.12f);Home(Style.Mexican,p.X,p.Y,yaw,w,d,wealth);}
        foreach(var (x,z,a) in new[]{(-14.8f,5.2f,N),(-4.9f,17.2f,S),(-15f,15.6f,S),(-19.4f,-22f,S),(8.2f,3.6f,S),(8.2f,16.2f,N),(16.6f,4.6f,N),(-10.6f,-14.6f,S),(-15f,-14.6f,N),(-19.2f,4.8f,N),(16.8f,-8.6f,N),(-10.8f,16.4f,S),(12.4f,16.8f,S),(21f,-9f,N)})Lot(x,z,3.0f,2.7f,2,a);foreach(var (x,z,a) in new[]{(16.8f,-22f,S),(-19.4f,16.2f,N),(8.2f,-20.6f,N),(-31f,-26f,W),(28f,14f,W)})Lot(x,z,3.0f,3.0f,3,a);
        foreach(var (line,half) in streets.ToArray())
        {
            if(half>1.5f)continue;Frontage(line,half,town,p=>Traza(p)?1:0);
            Frontage(line,half,ward,p=>Traza(p)?0:Mexicans(p)*.95f);
        }
        for(int i=0;i<9000;i++){float x=R(-28,24),z=R(-27,20);int turn=random.Next(4);float b=R(1.0f,1.9f),d=R(1.1f,2.0f);if(!Traza(new(x,z))||!Fits(x,z,PI/2*turn,b+.05f,d+.05f,.4f))continue;Claim(x,z,PI/2*turn,b,d);Home(Style.Mexican,x,z,PI/2*turn,b,d,R(-.4f,.5f));}
        foreach(var (x,z,rx,rz,a) in new[]{(-38f,-14f,8f,12f,.1f),(-39f,14f,8f,10f,-.08f),(-37f,34f,9f,7f,.1f),(-60f,-22f,9f,14f,.06f),(-62f,32f,8f,7f,-.1f),(33f,8f,8f,9f,.08f),(34f,-30f,9f,11f,-.1f),(10f,-37f,14f,8f,.05f),(-18f,-38f,14f,8f,-.06f),(4f,38f,15f,4f,.03f),(34f,28f,8f,10f,.06f)})Quarter(new(x,z),new(rx,rz),a,4.4f,6.4f,ward,.92f,.26f);
        for(int i=0;i<7600;i++){float x=R(-70,45),z=R(-47,42);var p=new Vector2(x,z);if(Traza(p)||R()>Mexicans(p)*.80f)continue;float a=PI/2*random.Next(4)+R(-.12f,.12f),b=R(1.35f,2.0f),d=R(1.4f,2.1f);if(!Fits(x,z,a,b+.4f,d+.4f,.45f))continue;Claim(x,z,a,b,d);Home(Style.Mexican,x,z,a,b,d,R(-.8f,.2f));}
        // Tacuba and the villages of the western shore, farms with threshing floors.
        for(int i=0;i<2600;i++){float x=R(-66,60),z=R(84,146);var p=new Vector2(x,z);if(R()>Mexicans(p))continue;float a=R(-.4f,.4f)+(R()<.5f?PI/2:0),b=R(1.4f,2.1f),d=R(1.4f,2.0f);if(!Fits(x,z,a,b+.3f,d+.3f,.5f))continue;Claim(x,z,a,b,d);Home(Style.Mexican,x,z,a,b,d,R(-.8f,0));}
        foreach(var (cx,cz) in new[]{(-8f,108f),(14f,100f),(70f,104f),(-72f,112f),(-90f,96f),(88f,92f),(10f,124f),(30f,122f),(104f,112f),(-108f,118f),(-40f,86f)})for(int i=0,n=0;i<40&&n<4;i++){var p=new Vector2(cx,cz)+Vector2.FromAngle(R(0,Tau))*6*Sqrt(R());bool farm=n<2;float a=R(-.5f,.5f),b=farm?R(3.0f,3.6f):1.7f,d=farm?R(3.0f,3.6f):1.7f;if(!Fits(p.X,p.Y,a,b,d,.6f))continue;Claim(p.X,p.Y,a,b+.2f,d+.2f);Home(Style.Mexican,p.X,p.Y,a,b,d,farm?-2:-.6f);n++;}

        // Gardens in the water: strips between ditches, a hut on every third, willows along the edges.
        void Beds(float x0,float x1,float z0,float z1){for(float x=x0;x<=x1+.1f;x+=3.2f){float z=z0+.4f;while(z<z1-3){float len=R(5.5f,9);var a=new Vector2(x,z);var b=new Vector2(x,Min(z+len,z1-.4f));if(R()<.42f){float hz=b.Y-.9f;if(Inland(x,hz)>.35f&&Cell(x,hz,out int at)&&plan[at]==Open){Shelf(x,hz,0,1.7f,1.5f,.02f,.6f);Claim(x,hz,0,1.9f,1.7f);Home(Style.Mexican,x,hz,PI/2*random.Next(4),1.5f,1.4f,-1);b.Y-=1.9f;}}if(b.Y-a.Y>2){Chinampa(a,b,.86f,0);Claim(x,(a.Y+b.Y)/2,0,1.8f,b.Y-a.Y);}z+=len+.25f;}}}
        Beds(-9.6f,16f,45,67);Beds(-42,-26,45,67);Beds(34,53.2f,30,64);Beds(51,73.4f,-12,18);
        LayEdge(new(-14,-2),new(46,40),1.4f);

        // Canoes: a thousand a day bring food, fodder, stone and water; the canals are full of them.
        void Afloat(float x,float z,float a,float room,float apart,Action<float,float,float> boat){if(Inland(x,z)<-room&&Inland(x+Cos(a)*1.1f,z-Sin(a)*1.1f)<-.12f&&Inland(x-Cos(a)*1.1f,z+Sin(a)*1.1f)<-.12f&&!puentes.Any(b=>Geometry2D.GetClosestPointToSegment(new(x,z),b.From,b.To).DistanceTo(new(x,z))<1.0f)&&afloat.All(p=>p.DistanceTo(new(x,z))>apart)){afloat.Add(new(x,z));boat(x,z,a);}}
        int Load(){float k=R();return k<.40f?0:k<.52f?1:k<.66f?2:k<.74f?3:k<.84f?4:k<.90f?5:6;}
        void Canal(Vector2[] line,float gap,float side){var c=Curve(line);float total=0;for(int i=1;i<c.Length;i++)total+=c[i-1].DistanceTo(c[i]);for(float s=1;s<total;s+=R(gap*.7f,gap*1.5f)){var (p,t)=Along(c,s);var n=t.Orthogonal()*R(-side,side);Afloat(p.X+n.X,p.Y+n.Y,Atan2(-t.Y,t.X)+(R()<.5f?PI:0)+R(-.05f,.05f),.16f,1.5f,(u,v,b)=>Canoa(u,v,b,R(.74f,.92f),Load()));}}
        Canal([new(4.6f,46),new(4.6f,0),new(4.6f,-50)],2.3f,.18f);Canal([new(-29,44),new(-29,0),new(-29,-50)],3.0f,.16f);Canal([new(25,44),new(25,0),new(25,-50)],3.0f,.16f);Canal([new(-28,20.9f),new(0,20.9f),new(24,20.8f)],3.0f,.16f);Canal([new(5,-27.6f),new(30,-27.6f),new(66,-27.6f)],2.8f,.16f);Canal([new(-47.5f,44),new(-47.5f,0),new(-47.5f,-48)],3.2f,.16f);
        for(int i=0;i<5200;i++)
        {
            float x=R(-104,96),z=R(-122,82);if(Inland(x,z)>-.35f)continue;float near=Mathf.Clamp(1.2f-Max(Max(-71-x,x-46),Max(-48-z,z-43))/26,.07f,1);if(R()>near*.32f)continue;
            Afloat(x,z,R(0,Tau),.35f,2.5f,(u,v,b)=>Canoa(u,v,b,R(.9f,1.2f),Load()));
        }
        foreach(var (x,z,a) in new[]{(-20f,-78f,.2f),(8f,-84f,-.1f),(34f,-72f,.4f),(-52f,-68f,-.3f),(60f,-54f,.5f),(-84f,24f,1.2f),(-90f,44f,1.0f),(76f,40f,.9f),(84f,8f,.2f),(-8f,-104f,0f)})if(Inland(x,z)<-1.2f&&afloat.All(p=>p.DistanceTo(new(x,z))>3)){afloat.Add(new(x,z));DuckNets(x,z,a);}
        // Canoes drawn up and loads put down where the canal passes the market.
        for(int i=0;i<150;i++){float z=R(-24,19),x=4.6f+(R()<.5f?-1:1)*R(.80f,1.05f);if(!Free(new(x,z),.16f,-.2f))continue;mesh.At(Surface(x,z),R(0,Tau));if(R()<.5f)Pannier(0,0,0,R(.07f,.10f),Pick([new("d2ab4a"),new("6f9442"),new("b8342a"),new("e8dcb4")]));else mesh.Dome(new(0,-.01f,0),.10f,.14f,new("c2ae84"),Cloth,7,3);}

        // Peñon with its hot baths, Chapultepec with the viceroy's lodge among old cypresses.
        if(Fits(-40,-126,0,4,3,.3f))Lot(-40,-126,3.2f,2.6f,1);foreach(var (x,z,k) in new[]{(49.8f,118.7f,1.0f)}){Shelf(x,z,.2f,4.2f,3.4f,.05f,2.2f);Claim(x,z,.2f,4.4f,3.6f);Portales(x,z,.2f,4.0f,2.0f,Encalado[0],Plaster,true);}
        // Trees: ahuehuetes, willows by the water, pepper trees not yet; magueys and prickly pears in every yard.
        TreeKind Water(float k)=>k<.42f?Poplar:k<.74f?Willow:k<.88f?Slender:Elm;TreeKind Plain(float k)=>k<.26f?Spreading:k<.46f?OakB:k<.60f?Elm:k<.74f?Scrub:k<.88f?Poplar:Thicket;TreeKind High(float k,float y)=>y>9?(k<.50f?Cypress:k<.76f?Pine:k<.9f?Oak:OakA):k<.4f?Oak:k<.7f?OakB:k<.88f?Pine:Scrub;
        float Town(Vector2 p)=>Mexicans(p);
        Gardens(new(-2,-4),new(26,24),900,(x,z)=>Plant(R()<.62f?Orchard:R()<.5f?Cypress:Poplar,x,z,R(.9f,1.7f)),.40f);
        for(int i=0;i<5200;i++){float x=R(-71,46),z=R(-48,43);if(Traza(new(x,z))||!Fits(x,z,0,.5f,.5f,.12f))continue;Claim(x,z,0,.55f,.55f);float k=R();if(k<.30f)Maguey(x,z,R(.7f,1.15f));else if(k<.40f)Nopal(x,z,R(.9f,1.3f));else if(k<.66f&&Inland(x,z)<1.6f)Plant(Water(R()),x,z,R(1.2f,2.2f));else if(k<.88f)Plant(R()<.5f?Orchard:Plain(R()),x,z,R(.9f,1.7f));else Plant(Bush,x,z,R(.4f,.7f));}
        for(int i=0;i<2600;i++){float x=R(-86,96),z=R(-62,82),e=Inland(x,z);if(e is <-.35f or >.7f||R()>.42f||Cell(x,z,out int at)&&plan[at]!=Open)continue;Plant(R()<.38f?Bush:Water(R()),x,z,R(.45f,.9f)*(R()<.3f?2:1));}
        Color[] fields=[new("a9a04e"),new("7f9a48"),new("c2ad62"),new("93a24c"),new("b59a58"),new("6f8d42"),new("cdb872")];
        Farmland(new(-20,90),new(30,-2),new(2,34),8,7,fields);Farmland(new(56,86),new(40,4),new(2,36),9,7,fields);Farmland(new(-100,92),new(34,-2),new(2,34),8,7,fields);Farmland(new(12,112),new(28,2),new(0,24),7,5,fields);Farmland(new(-66,96),new(20,0),new(4,16),4,4,fields);
        foreach(var (x,z) in new[]{(-6f,100f),(66f,112f),(-84f,122f),(24f,88f),(96f,122f)})for(int j=0;j<9;j++)for(int i=0;i<7;i++){float u=x+i*.95f+R(-.1f,.1f),v=z+j*.85f;if(!Fits(u,v,0,.5f,.5f,.3f))continue;Claim(u,v,0,.5f,.5f);Maguey(u,v,R(.8f,1.2f));}
        foreach(var c in new Vector3[]{new(44,112,8),new(56,120,9),new(48,126,8),new(-70,88,6),new(8,84,5),new(-104,86,7),new(100,100,7),new(74,122,8),new(-34,116,6),new(-16,122,6),new(-120,104,8),new(118,96,8)})Woodland(new(c.X,c.Y),c.Z,1.2f,(k,y)=>new Vector2(c.X-50,c.Y-118).Length()<14?(k<.8f?Cypress:Elm):Plain(k),1.6f,3.0f);
        Mountains(9000,34,70,High,1.1f);Scatter(3600,new(-124,78,248,46),.30f,(k,y)=>k<.3f?Scrub:k<.42f?Bramble:Plain(R()),Town,.9f,1.9f);
        Kitchen(360,p=>Traza(p)?.1f:Town(p));Herds(7,Town,(x,z)=>Sheep(x,z));for(int i=0,done=0;i<500&&done<12;i++){var p=new Vector2(R(-100,100),R(86,122));if(Fits(p.X,p.Y,0,2.4f,2,.8f)){Herd(p,random.Next(8,20),R()<.5f?Cow:(x,z)=>Sheep(x,z));done++;}}
        Traffic(12);for(int i=0;i<streets.Count;i++){var l=streets[i].Line;float total=l.Length*.5f;if(streets[i].Half<.45f)continue;for(float s=R(1,4);s<total;s+=R(6,14)){int n=random.Next(3,8);for(int j=0;j<n;j++){var (p,t)=Along(l,s+j*.56f);if(!Free(p,.2f,.0f)||p.Length()>150)continue;p+=t.Orthogonal()*R(.08f,.2f);Donkey(p,Atan2(-t.Y,t.X),true);if(j%3==0)Person(p.X+t.Y*.3f,p.Y-t.X*.3f);}}}
        Meadow(.36f,.24f,.16f,Town,1.0f);Crowd(1.25f);
        void Throng(int n,float x0,float x1,float z0,float z1){for(int i=0;i<n;i++){float x=R(x0,x1),z=R(z0,z1);if(Free(new(x,z),.13f,.05f))Person(x,z);}}
        Throng(300,-4.4f,3.2f,-9.8f,1.8f);Throng(90,-23,-18,-4,2);Throng(160,-28,24,-27,20);Throng(160,-61,-52,14,24);Throng(90,5,12,24,33);Throng(260,-70,45,-47,42);
        // Friars, ladies and vendors go over the bridges.
        foreach(var (a,b,h) in puentes)if(R()<.75f){var m=a.Lerp(b,R(.2f,.8f));Stand(new(m.X,Surface(a.X,a.Y).Y+.16f,m.Y),R(0,Tau));}
    }
}
