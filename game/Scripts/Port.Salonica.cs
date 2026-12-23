using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Salonica around 1600, seen from the gulf: the port and the crowded lower town behind the sea wall, Roman and Byzantine
// monuments along the high street, Turkish quarters climbing to the acropolis and the fortress of seven towers.
// The ground is measured and the monuments stand where they stand today; their size is exaggerated against it.
internal sealed partial class Port
{
    private static readonly Vector2[] EastWall=[new(18.4f,16.6f),new(18.6f,8),new(18.6f,-3.4f),new(17.4f,-12),new(14.8f,-24),new(13.4f,-34),new(12.2f,-42.6f)];
    private static readonly Vector2[] WestWall=[new(-42.6f,10.6f),new(-43.6f,5.3f),new(-41.6f,-2.6f),new(-37.6f,-9.3f),new(-33.6f,-18),new(-29.4f,-27.6f),new(-24.4f,-35.8f),new(-14,-43.6f),new(-3,-49.0f),new(1.4f,-50.4f)];
    private static readonly Vector2[] InnerWall=[new(-19.4f,-39.8f),new(-12.6f,-36.6f),new(-5,-35.8f),new(3,-34.6f),new(13.2f,-35.4f)];
    private static readonly Vector2[] Within=[..EastWall,new(9.5f,-50),.. WestWall.Reverse(),new(-42,18),new(18.4f,22)];
    // First water south of the town.
    private float Gulf(float x){for(float z=8;z<40;z+=.25f)if(Inland(x,z)<.1f)return z;return 40;}

    private static float Salonicans(Vector2 p)
    {
        if(!Geometry2D.IsPointInPolygon(p,Within))return new Vector2((p.X+50)/6,(p.Y-6)/6).Length()<1?.55f:0;
        // Crowded by the harbour; gardens and ruins inside the western and the upper wall.
        float upper=Mathf.SmoothStep(-26,-50,p.Y),west=Mathf.SmoothStep(-30,-42,p.X)*Mathf.SmoothStep(6,-10,p.Y);
        return 1-.45f*upper-.45f*west;
    }

    private void Salonica()
    {
        const float qibla=-1.66f,east=-.83f;   // South-east and east by the turn of this map.
        var works=new List<Action>();
        void Ground(float x,float z,float yaw,float w,float d,float lift,Action build)
        {
            Shelf(x,z,yaw,w,d,lift,1.2f);Claim(x,z,yaw,w+.3f,d+.3f);works.Add(()=>{Revetment(x,z,yaw,w,d,Uludag);build();});
        }
        // The round tower on the shore and the fortress at the top of the town.
        Shelf(18.9f,19.0f,0,8.4f,6.6f,.0f,1.4f);Claim(18.9f,19.0f,0,9.0f,8.4f);works.Add(()=>LionTower(18.9f,19.0f));
        // Rotunda, triumphal arch, the great churches turned mosques.
        Ground(12.4f,-8.6f,east,6.6f,7.2f,.1f,()=>Rotunda(12.4f,-8.6f,east));
        Shelf(11.6f,-1.9f,PI/2+.14f,5.4f,2.0f,0,1.6f);Claim(11.6f,-1.9f,PI/2+.14f,5.6f,5.4f,Way);foreach(int q in new[]{-1,1})Claim(11.6f+q*.2f,-1.9f+q*1.7f,PI/2+.14f,1.8f,1.2f);works.Add(()=>GaleriusArch(11.6f,-1.9f,PI/2+.14f));
        Ground(2.2f,8.0f,east,6.2f,7.2f,.1f,()=>Byzantine(2.2f,8.0f,east,4.9f,1,true,true));               // Hagia Sophia
        Ground(-12.0f,-13.0f,east,6.6f,8.6f,.3f,()=>Nave(-12.0f,-13.0f,east,5.2f,7.4f,true,true));          // Hagios Demetrios
        Ground(-1.8f,-5.6f,east,5.0f,7.2f,.1f,()=>Nave(-1.8f,-5.6f,east,4.0f,6.2f,false,true));             // Acheiropoietos
        void Chapel(float x,float z,float w,int domes,bool minaret,float yaw=east)=>Ground(x,z,yaw,w*1.24f,w*1.56f,.1f,()=>Byzantine(x,z,yaw,w,domes,minaret));
        Chapel(-37.2f,-1.8f,2.7f,5,true);Chapel(4.6f,-27.4f,2.3f,1,false);Chapel(-12.8f,4.6f,2.6f,5,true);Chapel(-24.2f,-14.4f,2.3f,1,true);Chapel(9.0f,-18.4f,2.2f,1,true);Chapel(-10.6f,-29.6f,1.9f,1,true);
        Ground(-3.6f,-31.6f,east,6.4f,5.8f,-.5f,()=>Cloister(-3.6f,-31.6f,east,6.2f,5.6f));
        // Ottoman foundations: Hamza Bey by the market, the painted almshouse of Ishak Pasha uphill, baths and inns.
        const float hamza=3.5f;float deep=ImperialDepth(hamza,true,0);
        Ground(-21.0f,-2.6f,qibla,hamza*1.34f,deep+.3f,.1f,()=>Imperial(-21.0f,-2.6f,qibla,hamza,0,[new(-.50f,.50f,1.40f,1)],true,0,new Color("c2ae90")));
        Ground(-4.4f,-22.4f,qibla,4.4f,4.6f,.3f,()=>Lodge(-4.4f,-22.4f,qibla,3.5f,true,true,Uludag.Darkened(.04f),1));
        Ground(-18.4f,6.4f,.10f,7.9f,4.4f,0,()=>Bedesten(-18.4f,6.4f,.10f));
        Ground(-13.2f,-4.6f,.10f,5.7f,3.3f,0,()=>Hamam(-13.2f,-4.6f,.10f));Ground(6.4f,13.6f,.05f,5.7f,3.3f,0,()=>Hamam(6.4f,13.6f,.05f));Ground(-24.6f,-21.6f,.3f,5.7f,3.3f,.1f,()=>Hamam(-24.6f,-21.6f,.3f));
        void Inn(float x,float z,float w,float d,bool domed)=>Ground(x,z,.08f,w,d,0,()=>Han(x,z,.08f,w,d,domed));
        Inn(-26.4f,5.8f,5.4f,4.2f,true);Inn(-26.6f,11.4f,4.8f,3.4f,false);Inn(-10.4f,11.4f,5.0f,3.6f,false);Inn(-33.4f,7.4f,4.4f,3.8f,true);
        void Small(float x,float z,float size){Shelf(x,z,qibla,5.0f*size,6.4f*size,.1f,1.6f);Claim(x,z,qibla,6.0f*size,7.6f*size);works.Add(()=>Mosque(x,z,qibla,size));}
        Small(-30.4f,-6.4f,.46f);Small(-17.6f,-21.6f,.44f);Small(10.8f,5.4f,.44f);Small(1.6f,-14.6f,.42f);Small(-19.4f,-31.2f,.42f);

        // High street from the Vardar gate to the gate of Kassandreia, following the Roman one through the arch.
        Street(.60f,new(-125,16),new(-92,12),new(-68,6.4f),new(-52,6.2f),new(-43.6f,5.0f),new(-36,3.2f),new(-28,2.4f),new(-18,2.2f),new(-8,1.2f),new(2,-.2f),new(11.6f,-1.9f),new(18.8f,-3.4f),new(30,-3.0f),new(46,2),new(66,8),new(92,22),new(125,34));
        Street(.46f,new(-37.6f,-9.3f),new(-31,-10.2f),new(-24,-9.8f),new(-17.6f,-9.6f),new(-15.8f,-7.6f),new(-8.4f,-8.8f),new(-5.8f,-14.6f),new(.4f,-18),new(7.4f,-15.4f),new(16.8f,-15.6f),new(26,-17),new(40,-22),new(62,-24),new(125,-40));
        Street(.42f,new(-37.6f,-9.3f),new(-48,-14),new(-64,-18),new(-92,-30),new(-125,-34));
        // Lanes from the sea gates up the slope.
        Street(.46f,new(-23,Gulf(-23)-.6f),new(-22.6f,10),new(-22.6f,3),new(-25.6f,-3),new(-24,-9.8f),new(-20.4f,-15.6f),new(-19.4f,-20),new(-21,-26),new(-17.4f,-34.8f),new(-15,-39.4f));
        Street(.44f,new(-6.2f,Gulf(-6.2f)-.6f),new(-6.6f,9),new(-7.6f,1.2f),new(-7.6f,-3),new(-8.4f,-8.8f));
        Street(.42f,new(7.2f,-.9f),new(6.8f,5),new(8.4f,10),new(11,15.4f),new(11.4f,Gulf(11.4f)-.6f));
        Street(.42f,new(7.4f,-15.4f),new(6.6f,-9),new(4.6f,-4),new(4.4f,-.5f));
        Street(.40f,new(-34,Gulf(-34)-.6f),new(-36.6f,9),new(-36,3.2f),new(-33.4f,-3),new(-31,-10.2f),new(-28,-18),new(-24,-27),new(-17.4f,-34.8f));
        Street(.40f,new(.4f,-18),new(.6f,-24),new(1.6f,-31),new(6.6f,-32),new(7.6f,-38),new(5.4f,-45.4f));
        Street(.38f,new(-19.4f,-20),new(-12,-20.6f),new(-8.6f,-25.6f),new(-9.6f,-34),new(-3,-39.6f),new(7.6f,-38),new(12.7f,-39.4f),new(22,-42),new(36,-52),new(48,-70),new(70,-100));
        Street(.40f,[..Enumerable.Range(0,14).Select(i=>-36+i*3.7f).Select(x=>new Vector2(x,Gulf(x)-3.7f))]);
        foreach(float x in new[]{-34f,-23f,-14.5f,-6.2f,2.6f,11.4f}){float e=Gulf(x);Claim(x,e-2,0,1.0f,4.0f,Way);}

        // Walls: the long landward ones of Theodosius, those across the acropolis, the low wall along the sea and the fortress.
        var old=new Color("a5967a");
        foreach(var line in Contour(2.2f))
        {
            var run=new List<Vector2>();
            foreach(var p in line)
            {
                if(p.X is >-41.6f and <14.4f&&p.Y is >6 and <26)run.Add(p);else if(run.Count>0){Curtain([..run],1.25f,.42f,old,true,9,.56f);run.Clear();}
            }
            if(run.Count>0)Curtain([..run],1.25f,.42f,old,true,9,.56f);
        }
        Curtain(Curve(EastWall),2.0f,.58f,old.Lightened(.04f),true,6,.72f);Curtain(Curve(WestWall),2.0f,.58f,old.Lightened(.02f),true,6,.72f);Curtain(Curve(InnerWall),1.7f,.50f,old,true,6,.62f);
        // The great tower of the chain at the bend of the eastern wall.
        works.Add(()=>{Claim(12.4f,-43.4f,0,3.6f,3.6f);mesh.At(Surface(12.4f,-43.4f));mesh.Lathe(new(0,-2.4f,0),old.Lightened(.05f),Rubble,30,new(1.62f,0),new(1.5f,5.0f),new(1.6f,5.05f),new(1.6f,5.2f),new(.01f,5.22f));for(int i=0;i<14;i++){float a=Tau*i/14;mesh.Box(1.48f*Cos(a),2.8f,1.48f*Sin(a),.26f,.26f,.26f,old,Rubble);}});
        Shelf(5.4f,-50.6f,.1f,8.6f,6.6f,.6f,2.0f);
        Vector2[] seven=[..Enumerable.Range(0,41).Select(i=>Tau*i/40).Select(a=>new Vector2(5.4f+4.4f*Cos(a)+.4f*Cos(2*a),-50.4f+3.4f*Sin(a)))];
        Curtain(seven,2.7f,.66f,old.Darkened(.04f),true,4,.84f);
        works.Add(()=>OldPalace(5.4f,-50.8f));Claim(5.4f,-50.8f,.1f,4.8f,3.4f);
        foreach(var w in works)w();

        // Port: landing stages, stores and a quay outside the sea gates.
        foreach(float x in new[]{-37.4f,-31.0f,-27.0f,-18.6f,-10.4f,-2.4f,6.6f})Wharf(x,R(2.2f,3.4f),Gulf(x)-.55f);
        foreach(var (x,w) in new[]{(-35.6f,2.6f),(-29.0f,3.2f),(-20.4f,3.0f),(-16.8f,2.6f),(-11.8f,2.8f),(-3.6f,2.6f),(5.0f,2.8f)}){float z=Gulf(x)-1.15f;if(Fits(x,z,0,w,1.2f,.0f)){Claim(x,z,0,w+.1f,1.3f);Warehouse(x,z,0,w,1.2f);}}
        Quayside(Gulf,-38,13,-1,34,4,false,12,8,0,1,2,3,4,5);
        for(int i=0;i<200;i++){float x=R(-39,14),z=Gulf(x)-R(.3f,1.6f);if(Free(new(x,z),.14f,.05f)&&DryLand(x,z)>-.2f)Person(x,z);}
        SetAside();
        foreach(var (x,z) in new[]{(-33f,-13f),(-16f,14.4f),(-1f,14.8f),(14.4f,10f),(-8f,-18f),(12f,-24f),(-26f,-29f),(-14.6f,-25f),(8f,-37f),(-39f,8f),(-28f,-1.6f)})
            if(Settle(x,z,qibla,2.6f,3.4f)is Vector2 m){Claim(m.X,m.Y,qibla,2.7f,3.5f);Mescit(m.X,m.Y,qibla,R()<.4f);}
        // Broadcloth for the janissaries dries on frames in every open space by the walls.
        Color[] cloths=[new("25405e"),new("2f4f73"),new("7a2630"),new("c9bfa6"),new("3c5a46")];
        foreach(var (x,z,a) in new[]{(-39.6f,-4f,1.2f),(-35f,-13f,1.0f),(15f,-13f,1.5f),(14.6f,3.6f,1.55f),(-31f,-19f,1.1f),(24f,8f,.2f),(-48f,1f,.3f)})if(Settle(x,z,a,2.6f,2.4f)is Vector2 s){Claim(s.X,s.Y,a,2.6f,2.4f,Way);SilkLines(s.X,s.Y,a,4,cloths);}

        var timber=new Fabric(Style.Bosphorus,new(1.25f,2.1f),new(1.3f,1.9f),new(.02f,.26f));
        var harbour=new Fabric(Style.Aegean,new(1.2f,2.0f),new(1.3f,1.95f),new(0,.12f));
        bool Low(Vector2 p)=>p.Y>-1;
        foreach(var (line,half) in streets.ToArray())Frontage(line,half,Low(line[line.Length/2])?harbour:timber,Salonicans);
        foreach(var (x,z,rx,rz,a,f) in new[]{(-32f,12f,6f,4f,.05f,1f),(-14f,12.6f,8f,5f,.05f,1f),(-2f,12.6f,7f,5f,.04f,1f),(12f,10f,6f,6f,.04f,1f),(-6f,6f,6f,5f,.06f,1f),(7f,3.6f,5f,4f,.06f,1f),(-33f,-.6f,6f,3.6f,.1f,1f)})Quarter(new(x,z),new(rx,rz),a,3.5f,5.6f,harbour,f,.27f);
        foreach(var (x,z,rx,rz,a,f) in new[]{(-32f,-6f,7f,4f,.15f,.95f),(-10f,-4f,7f,5f,.1f,1f),(5f,-9f,6f,6f,.1f,1f),(-28f,-14f,6f,5f,.3f,.9f),(-19f,-15f,6f,5f,.2f,1f),(2f,-20f,8f,4f,.1f,1f),(11f,-22f,5f,6f,.15f,.95f),(-12f,-23f,7f,5f,.2f,.95f),(-22f,-28f,6f,5f,.35f,.85f),(-14f,-32f,6f,4f,.3f,.85f),(7f,-29f,6f,5f,.1f,.9f),(-6f,-40f,9f,4f,.3f,.65f),(8f,-40f,4f,4f,.1f,.7f)})
            Quarter(new(x,z),new(rx,rz),a,3.9f,6.6f,timber,f,.30f);
        for(int i=0;i<1100;i++)
        {
            float x=R(-42,18),z=R(-48,17),a=R(-.35f,.35f),b=R(1.2f,1.9f),d=R(1.2f,1.8f);
            if(R()>Salonicans(new(x,z))*.85f||z>Gulf(x)-2.8f||!Fits(x,z,a,b+.1f,d+.1f,1.2f))continue;
            Claim(x,z,a,b,d);Home(z>-1?Style.Aegean:Style.Bosphorus,x,z,a,b,d,R(-.2f,.7f));
        }
        LayGreat();LayEdge(new(-12,-14),new(34,36),1.8f);
        Overgrow(.62f,.42f);
        TreeKind Grove(float k)=>k<.30f?Cypress:k<.48f?Plane:k<.68f?Orchard:k<.82f?Olive:OakB;
        void Shade(float x,float z){float k=R();Plant(Grove(k),x,z,k<.30f?R(1.7f,3.0f):R(1.0f,2.0f));}
        Gardens(new(-12,4),new(30,13),900,Shade);Gardens(new(-12,-18),new(28,16),1700,Shade);Gardens(new(-4,-41),new(17,9),600,Shade);
        Cemetery(-52,-2,4,4);Cemetery(26,-10,3.6f,6);Cemetery(28,8,4,4.6f);Cemetery(-36,-24,3,4);
        float Town(Vector2 p)=>Max(Salonicans(p),new Vector2(p.X-18.9f,p.Y-19).Length()<6?.9f:0);
        Color[] crops=[new("8b914c"),new("a39c56"),new("c4ad64"),new("7c8a46"),new("b7a45c"),new("97805a"),new("cdb972")];
        // Wheat on the plain of the Vardar, vines and olives under the eastern wall.
        Farmland(new(-74,-8),new(18,1),new(1,13),6,5,crops);Farmland(new(-100,-6),new(24,1),new(0,16),7,5,crops);Farmland(new(-70,-34),new(26,3),new(-3,13),7,4,crops);Farmland(new(-104,-40),new(28,2),new(0,22),7,5,crops);
        Farmland(new(34,4),new(20,3),new(-2,14),6,5,crops);Farmland(new(32,-18),new(24,0),new(1,11),7,4);Farmland(new(58,16),new(26,4),new(-3,16),7,5);Farmland(new(62,-14),new(28,1),new(0,16),7,5,crops);Farmland(new(24,-34),new(18,-2),new(2,12),6,4);
        for(int i=0;i<900;i++){float x=R(20,80),z=R(-34,30);if(Drift(x,z,12,3.3f)<.52f||!Free(new(x,z),.4f,.15f)||DryLand(x,z)<.8f)continue;Plant(R()<.85f?Olive:Orchard,x,z,R(.9f,1.4f));}
        Avenues(1.9f,k=>k<.42f?Cypress:k<.78f?Plane:Poplar);Kitchen(640,Town);
        TreeKind High(float k,float y)=>k<.28f?Oak:k<.48f?OakA:k<.58f?Pine:k<.74f?Olive:k<.90f?Hedgerow:Cypress;
        HighForest(p=>Town(p)>.05f?0:.05f+.26f*Rise(-44,-90,p.Y)+.12f*Rise(40,90,p.X),High);
        foreach(var c in new Vector3[]{new(-64,2,5),new(30,-28,5),new(44,-34,6),new(-46,-38,6),new(20,-58,6),new(52,-50,7),new(-20,-60,7),new(80,-4,6),new(74,-44,8),new(-60,-52,7),new(36,26,4),new(88,40,7)})Woodland(new(c.X,c.Y),c.Z,1.4f,High);
        Scatter(5600,new(-105,-95,215,150),.40f,(k,y)=>k<.26f?Scrub:k<.40f?Bramble:High((k-.4f)/.6f,y),Town);
        Mountains(3600,40,18,(k,y)=>k<.5f?Oak:k<.75f?Pine:Thicket);
        Crags(1800,.45f);
        Herds(8,Town,Sheep);Herds(2,Town,Cow,5,10);Traffic(32);
        Meadow(.30f,.55f,.46f,Town,.18f);
        Crowd(.85f);
    }
}
