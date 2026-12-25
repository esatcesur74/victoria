using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Manila about 1600, seen from the bay towards the Sierra Madre: the walled Spanish town on the point where the Pasig meets the
// sea, Fort Santiago at its corner, the Parian of the Chinese round its pond under the guns of San Gabriel, Binondo and Tondo
// across the river, Dilao of the Japanese, villages of bamboo along the shore. Shore, river and heights are measured; houses and
// monuments are drawn larger than the walls they stand in. No bridge crosses the river yet, boats do the work.
internal sealed partial class Port
{
    private static readonly Vector2[] ManilaRing=[new(-22.8f,8.6f),new(27,9.4f),new(36,-8.4f),new(15.7f,-17),new(-.4f,-26.3f),new(-12,-22.4f),new(-21.6f,-14.4f),new(-27.4f,-6.8f)];
    private static readonly Vector2[] Pasig=[new(-50,7.6f),new(-42,-.6f),new(-33.6f,-10.6f),new(-25.3f,-19.4f),new(-14.4f,-29.6f),new(-3.3f,-39.4f),new(8,-49.6f),new(20,-57.6f),new(35,-61),new(50,-62.4f),new(60.4f,-72),new(64,-92),new(70,-112)];
    private static readonly Vector2[] Estero=[new(-31,-15),new(-34.6f,-24),new(-35.4f,-34),new(-30,-45),new(-21,-55),new(-14,-68),new(-14.6f,-80),new(-22,-94),new(-34,-108)];
    private static float Oval(Vector2 p,float x,float z,float rx,float rz,float turn=0){var q=(p-new Vector2(x,z)).Rotated(-turn);return 1-Mathf.SmoothStep(.70f,1.08f,new Vector2(q.X/rx,q.Y/rz).Length());}
    // Waterline of the bay, and the town's bank of the river at a given x.
    private float ManilaBay(float x){float z=48;for(int i=0;i<520&&Inland(x,z)<.05f;i++)z-=.2f;return z;}
    private float TownBank(float x){float z=-4;for(int i=0;i<400&&Inland(x,z)>.05f;i++)z-=.15f;return z;}
    // Where the Chinese live: the Parian, the christened of Binondo, a few along the landing.
    private static float Sangleys(Vector2 p)=>Max(Oval(p,17f,-34,20,14),Max(.8f*Oval(p,-41,-37,7.5f,8),.8f*Oval(p,-23,-34,6,13,.72f)));
    private static float Manilans(Vector2 p)
    {
        if(Geometry2D.IsPointInPolygon(p,ManilaRing))return 1;
        float north=Max(.95f*Oval(p,-41,-37,10,11),Max(.92f*Oval(p,-22,-35,8,16,.72f),.82f*Oval(p,-54,-14,17,11,.55f))),tondo=.70f*Oval(p,-91,-42,26,12,.52f);
        float south=Max(.95f*Oval(p,51,-19,16,13),Max(.85f*Oval(p,48,6,14,10),Max(.80f*Oval(p,75,8,14,9),.52f*Oval(p,107,20,12,7,.3f))));
        return Max(Max(Oval(p,17f,-34,20,14),north),Max(Max(tondo,south),.60f*Oval(p,-3,-70,11,8)));
    }

    private void Manila()
    {
        rampart=Adobe;var works=new List<Action>();var white=Chunam[0];var pale=Chunam[1];var tile=StraitsTile[1];
        void Ground(float x,float z,float yaw,float w,float d,float lift,Action build){Shelf(x,z,yaw,w,d,lift,1.4f);Claim(x,z,yaw,w+.3f,d+.3f);works.Add(build);}
        void Friars(float x,float z,float yaw,float k,int towers,Color wall,bool stone=false,int hand=1){float u=hand*1.55f*k;var c=new Vector2(x+u*Cos(yaw),z-u*Sin(yaw));Ground(c.X,c.Y,yaw,5.4f*k,4.4f*k,.08f,()=>Friary(x,z,yaw,k,towers,wall,stone,false,hand));}
        void Mission(float x,float z,float yaw,float k)=>Ground(x+.8f*k*Sin(yaw),z+.8f*k*Cos(yaw),yaw,3.6f*k,6.2f*k,.05f,()=>NipaChurch(x,z,yaw,k));

        // Fort on the point, its moat, and the walls.
        Vector2 tip=new(-40.6f,5.4f),bay=new(-30.4f,7.4f),neck=new(-34.0f,-2.6f),gate=new(-32.0f,2.9f);
        Shelf(-35.2f,3.4f,.0f,8.4f,7.2f,.15f,2.2f);works.Add(()=>FortSantiago(tip,bay,neck,gate));works.Add(()=>ManilaWalls(ManilaRing));
        foreach(var (a,b) in new[]{(tip,bay),(bay,neck),(neck,tip)}){var t=b-a;var m=(a+b)/2;Claim(m.X,m.Y,Atan2(-t.Y,t.X),t.Length()+2,1.9f);}Claim(-35,3,0,6.4f,5.4f);
        for(int i=0;i<ManilaRing.Length;i++){Vector2 a=ManilaRing[i],b=ManilaRing[(i+1)%ManilaRing.Length],t=b-a,m=(a+b)/2;Claim(m.X,m.Y,Atan2(-t.Y,t.X),t.Length(),2.0f);Claim(a.X,a.Y,0,4.4f,4.4f);}
        // Plaza Mayor: cathedral of stone, the royal houses with the Audiencia, the council house with the prison below.
        Ground(-4.9f,-2.0f,-PI/2,4.2f,7.2f,.10f,()=>LisbonChurch(-4.9f,-2.0f,-PI/2,1.62f,1,Adobe[3],tile,true));
        Ground(-14.5f,4.5f,PI,8.4f,2.5f,.06f,()=>{ArcadeRange(-14.5f,4.5f,PI,8.2f,2.2f,2,.94f,white,Adobe[3],Plaster,StraitsTile[3],true);mesh.At(Surface(-14.5f,4.5f),0);Banner(0,2.6f,0,1.8f,new("f0ebe0"));});
        Ground(-14.5f,-8.4f,0,5.8f,2.2f,.05f,()=>{ArcadeRange(-14.5f,-8.4f,0,5.6f,1.9f,2,.90f,pale,Adobe[3],Plaster,tile);mesh.At(Surface(-14.5f,-8.4f),0);var s=new Shell(0,0,.86f,.86f);mesh.Box(0,1.7f,0,.86f,1.4f,.86f,pale,Plaster);for(int q=0;q<4;q++)Arch(s,q,0,2.5f,.36f,.46f,Opened,.02f,Adobe[3]);HipRoof(s,3.1f,.9f,.14f,tile);});
        // Saint Augustine and its cloister; Jesuits, Franciscans, Dominicans, the Misericordia, the royal hospital, Santa Potenciana.
        Ground(7.4f,-2.0f,0,4.4f,8.6f,.08f,()=>SaintAugustine(7.4f,-2.0f,0));Ground(12.0f,-2.2f,0,5.0f,5.0f,.06f,()=>FriarsCourt(7.9f,-2.2f,0,1.42f,white,tile,1));
        Friars(20.9f,-2.0f,0,1.10f,1,white);Friars(7.0f,-13.0f,0,.92f,1,pale);Friars(-16.8f,-12.9f,0,.92f,1,white,true);
        Ground(1.8f,-8.5f,0,1.9f,3.4f,.05f,()=>LisbonChurch(1.8f,-8.5f,0,.76f,1,white,tile));Ground(22.4f,-8.7f,0,6.0f,2.0f,.04f,()=>ArcadeRange(22.4f,-8.7f,0,5.8f,1.7f,2,.80f,pale,Adobe[3],Plaster,StraitsTile[4]));
        Ground(20.4f,4.6f,0,1.7f,3.0f,.05f,()=>LisbonChurch(20.4f,4.6f,0,.62f,0,white,tile));Ground(23.6f,4.5f,0,3.6f,1.8f,.04f,()=>ArcadeRange(23.6f,4.5f,0,3.4f,1.6f,2,.76f,white,Adobe[3],Plaster,tile));
        Shelf(-22.6f,-8.8f,.8f,4.0f,2.6f,.04f,1.2f);works.Add(()=>Foundry(-22.6f,-8.8f,.80f));Claim(-22.6f,-8.8f,.8f,4.0f,2.6f);
        // Four blocks of the Parian round the pond.
        foreach(var (x,z,a,w,d) in new[]{(7.6f,-27.0f,-.06f,6.4f,4.2f),(17.0f,-26.0f,-.10f,7.0f,4.8f),(20.2f,-34.2f,0f,5.2f,7.4f),(14.6f,-42.2f,.10f,7.4f,4.8f),(2.6f,-33.4f,-.20f,4.6f,5.6f),(28.8f,-27.6f,-.10f,6.0f,4.6f),(28.6f,-35.6f,.06f,5.4f,6.0f),(23.0f,-43.6f,.12f,5.0f,4.2f)}){Shelf(x,z,a,w+.8f,d+.8f,.05f,1.0f);Claim(x,z,a,w+.9f,d+.9f);works.Add(()=>Alcaiceria(x,z,a,w,d));}
        // Missions: Binondo and Tondo, Quiapo, Dilao, Ermita, Malate, Santa Ana up the river.
        Ground(-41.4f,-38.6f,.3f,2.2f,3.9f,.05f,()=>LisbonChurch(-41.4f,-38.6f,.3f,.86f,1,white,tile));Friars(-93.0f,-44.0f,.45f,.98f,1,pale);Mission(-3.4f,-70.6f,.2f,.95f);Mission(52.6f,-25.4f,-.05f,1.10f);Mission(76.0f,7.6f,.05f,.86f);Mission(107.4f,20.0f,.15f,.92f);Mission(78.4f,-88.0f,.6f,.95f);

        // Level straight streets inside the walls.
        Street(3.5f,new(-14.6f,-2.5f),new(-14.4f,-1.6f));Street(.62f,new(-14.4f,-6.3f),new(-14.4f,2.4f));
        foreach(var (z,x0,x1,h) in new[]{(6.7f,-20.4f,24.4f,.30f),(2.5f,-23.4f,28.6f,.36f),(-6.4f,-24.6f,32.6f,.36f),(-10.8f,-22.2f,27.0f,.32f),(-15.4f,-17.2f,15.0f,.30f),(-19.8f,-12.0f,7.4f,.28f)})Street(h,new(x0,z),new((x0+x1)/2,z+.04f),new(x1,z));
        foreach(var (x,z0,z1,h) in new[]{(-20.0f,6.7f,-12.8f,.32f),(-9.4f,6.7f,-20.4f,.34f),(-.5f,6.9f,-22.8f,.36f),(4.4f,6.9f,-20.6f,.32f),(12.0f,-6.4f,-17.0f,.30f),(17.9f,7.0f,-13.6f,.34f),(27.4f,6.0f,-10.6f,.32f)})Street(h,new(x,z0),new(x+.04f,(z0+z1)/2),new(x,z1));
        // Through the gates: beach road, the king's way to Ermita and Malate, the way to the Parian, the landing on the river.
        Street(.30f,new(-6.9f,6.8f),new(-6.9f,9.6f),new(-7.4f,11.4f));Street(.36f,new(10.0f,6.7f),new(10.0f,9.4f),new(10.6f,12.2f),new(22,14.4f),new(34,16.6f),new(50,18.0f));Street(.42f,new(27.4f,1.2f),new(31.5f,.5f),new(36,2.6f),new(44,8.2f),new(58,11.6f),new(72,14.4f),new(88,18.4f),new(108,25.6f),new(126,32));
        Street(.46f,new(10.6f,-15.6f),new(10.9f,-19.8f),new(12.2f,-23.4f),new(12.2f,-28.8f));Street(.36f,new(-14.4f,-15.4f),new(-16.4f,-18.7f),new(-17.6f,-20.4f));Street(.34f,new(-29.0f,-9.6f),new(-22.8f,-16.2f),new(-17.6f,-20.4f),new(-10.6f,-25.4f),new(-4.6f,-30.6f));Street(1.7f,new(-35.8f,3.7f),new(-34.6f,3.3f));Street(.34f,new(-23.2f,.9f),new(-25.4f,1.2f),new(-28.4f,2.0f),new(-31.4f,2.7f));
        // Streets of the Parian and out to Dilao and the lake.
        Street(.42f,new(12.2f,-28.8f),new(6.4f,-29.9f),new(6.1f,-33.8f),new(6.2f,-37.0f));Street(.42f,new(12.2f,-29.2f),new(16.6f,-29.8f),new(16.5f,-35.6f),new(12.8f,-38.4f),new(9.6f,-38.0f));Street(.34f,new(12.4f,-23.2f),new(22,-22.4f),new(24.6f,-28),new(24.6f,-38.6f),new(19.4f,-40.6f),new(19.0f,-46.8f));Street(.38f,new(22,-22.2f),new(34,-20.4f),new(46,-20.6f),new(60,-23.0f),new(78,-27),new(100,-31.4f),new(126,-38));Street(.32f,new(46,-20.6f),new(45.4f,-28.4f),new(56,-29.6f),new(60,-23.0f));Street(.36f,new(34,-20.4f),new(33.4f,-30),new(33.2f,-40),new(28,-46),new(19.0f,-46.8f));Street(.30f,new(33.4f,-30),new(45.4f,-28.4f));Street(.30f,new(41,-8),new(52,-9.6f),new(62,-13.4f),new(60,-23.0f));Street(.28f,new(52,-9.6f),new(53,-21.4f));Street(.28f,new(44,8.2f),new(45.6f,-.6f),new(41,-8));Street(.32f,new(36,2.6f),new(41,-8),new(46,-20.6f));
        Street(.32f,new(19.0f,-46.8f),new(30,-52),new(44,-56.6f),new(56,-62.6f),new(69,-78),new(72,-92),new(80,-118));Street(.30f,new(108,25.6f),new(112,4),new(108,-18),new(100,-31.4f));
        // North bank: along the river, Binondo, the fishers' strand, Tondo and the roads of Pampanga.
        Street(.38f,new(-46.6f,.6f),new(-40.4f,-7.4f),new(-34.6f,-14.6f));Street(.38f,new(-28.8f,-20.8f),new(-19.6f,-29.6f),new(-9.6f,-38.6f),new(1.6f,-48.8f),new(14,-59.6f),new(30,-66),new(50,-68.6f));Street(.36f,new(-30.8f,-24),new(-31.4f,-34),new(-25.4f,-44.4f),new(-16.6f,-54.4f),new(-8,-64.6f),new(-3.4f,-67));
        Street(.34f,new(-24.6f,-27.6f),new(-27.6f,-36));Street(.30f,new(-17,-32.8f),new(-22.6f,-42));Street(.30f,new(-8,-41),new(-14.4f,-51));Street(.36f,new(-31.4f,-34),new(-39,-34.4f),new(-46,-35.6f),new(-55.6f,-43.2f),new(-72,-60),new(-84,-92),new(-90,-124));Street(.32f,new(-39,-21.6f),new(-40.6f,-29.6f),new(-41,-35),new(-42.4f,-46),new(-36.6f,-58),new(-30,-76));
        Street(.36f,new(-46.6f,.6f),new(-54,-5.6f),new(-66,-13.6f),new(-79,-24.6f),new(-94,-33.6f),new(-112,-41.6f),new(-126,-47));Street(.32f,new(-39,-21.6f),new(-50,-20.4f),new(-62,-22.6f),new(-76,-31),new(-88,-39.6f),new(-104,-48),new(-124,-58));Street(.30f,new(-52,-4.6f),new(-46,-13),new(-39,-21.6f));Street(.28f,new(-66,-13.6f),new(-62,-22.6f));Street(.28f,new(-79,-24.6f),new(-76,-31));Street(.28f,new(-94,-33.6f),new(-88,-39.6f));Street(.30f,new(-3.4f,-67),new(6,-76),new(12,-96),new(10,-124));

        foreach(var w in works)w();
        BridgeAlong(Curve([new(-31.4f,-34),new(-39,-34.4f)]),1.1f,Adobe[1],.45f);BridgeAlong(Curve([new(-40.6f,-24.0f),new(-40.8f,-31.6f)]),.9f,Adobe[1],.35f);BridgeAlong(Curve([new(-25.0f,1.15f),new(-26.8f,1.5f),new(-28.4f,2.0f),new(-30.2f,2.45f)]),1.0f,Adobe[1],.25f);BridgeAlong(Curve([new(-46,-35.6f),new(-55.6f,-43.2f)]),.8f,Adobe[1],.30f);
        BridgeAlong(Curve([new(6.2f,-36.4f),new(9.6f,-38.0f)]),.9f,Merbau[3],.55f,0);BridgeAlong(Curve([new(78,-27),new(100,-31.4f)]),.9f,Adobe[1],.3f);BridgeAlong(Curve([new(30,-52),new(44,-56.6f)]),.8f,Merbau[3],.3f,0);
        // Landings on the river, strand and beach.
        foreach(var (x,z,l) in new[]{(-17.8f,-21.6f,1.9f),(-11.6f,-26.8f,1.7f),(-3.0f,-33.6f,1.8f),(-24.6f,-15.0f,1.6f)}){float a=Atan2(-.68f,-.73f);float s=0;while(s<4&&Inland(x+s*Sin(a),z+s*Cos(a))>.2f)s+=.1f;Wharf(x+s*Sin(a),l,z+s*Cos(a),a);}
        foreach(var (x,l) in new[]{(-10.4f,2.4f),(19.0f,2.0f),(56,1.8f),(80,1.8f)})Wharf(x,l,ManilaBay(x)-.4f);
        Quayside(TownBank,-27,-6,1,12,1,false,3,0,0,1,2,3,4);Quayside(ManilaBay,-20,24,-1,7,0,false,6,2,0,1,3);Quayside(ManilaBay,40,96,-1,3,0,false,10,12,0,1);

        SetAside();LayGreat();
        // Houses: stone and tile wall to wall inside; shops of the Chinese; bamboo and palm under trees everywhere else.
        var town=new Fabric(Style.Manila,new(1.15f,1.85f),new(1.45f,1.95f),new(0,.06f),.05f,true);var shops=new Fabric(Style.Manila,new(.95f,1.35f),new(1.7f,2.2f),new(0,.05f),.08f,true);var villages=new Fabric(Style.Manila,new(1.35f,2.0f),new(1.7f,2.3f),new(.12f,.7f),.14f);
        bool Inside(Vector2 p)=>Geometry2D.IsPointInPolygon(p,ManilaRing);
        foreach(var (line,half) in streets.ToArray())
        {
            if(Inside(line[line.Length/2])){if(half<3)Frontage(line,half,town,p=>Inside(p)?.97f:0);continue;}
            Frontage(line,half,shops,p=>!Inside(p)&&Sangleys(p)>.35f?Sangleys(p):0);Frontage(line,half,villages,p=>Inside(p)||Sangleys(p)>.35f?0:Manilans(p)*.92f);
        }
        void Lot(float x,float z,float w,float d,float wealth,float yaw=0){Vector2? at=Fits(x,z,yaw,w,d,.3f)?new(x,z):Settle(x,z,yaw,w,d);if(at is not Vector2 p||p.DistanceTo(new(x,z))>5)return;Claim(p.X,p.Y,yaw,w+.12f,d+.12f);Home(Style.Manila,p.X,p.Y,yaw,w,d,wealth);}
        foreach(var (x,z,a) in new[]{(-20.6f,-18.6f,.80f),(-13.2f,-25.2f,.72f),(-7.2f,-30.0f,.72f),(-24.6f,-28.0f,-2.3f),(-13.4f,-38.4f,-2.3f)})Lot(x,z,3.0f,1.7f,3,a);foreach(var (x,z) in new[]{(-60f,-9.4f),(-85f,-37f),(-72f,-26.4f),(44f,-17.4f),(58f,-26.4f),(46f,5.4f),(68f,9f),(-24f,-48f),(-46f,-41f),(2f,-72f)})Lot(x,z,3.4f,3.2f,2.4f);
        for(int i=0;i<11000;i++)
        {
            float x=R(-122,124),z=R(-82,34);var p=new Vector2(x,z);float t=Manilans(p);if(R()>t*.92f)continue;bool inside=Inside(p),sangley=!inside&&Sangleys(p)>.35f;float b=inside?R(1.0f,1.7f):sangley?R(.95f,1.35f):R(1.25f,1.9f),d=inside?R(1.1f,1.8f):sangley?R(1.55f,2.1f):R(1.5f,2.1f),a=inside?PI/2*random.Next(4):R(-.35f,.35f)+(R()<.3f?PI/2:0);
            if(!Fits(x,z,a,b+(inside?.05f:.3f),d+(inside?.05f:.3f),inside?.7f:.45f))continue;Claim(x,z,a,b,d);bool shore=!sangley&&!inside&&Abs(x+15)>30&&z>ManilaBay(x)-4.5f;Home(Style.Manila,x,z,a,b,d,shore?-.90f:R(-.7f,.35f));
        }
        // Huts standing in the creeks and along the river above the town.
        void Tide(Vector2[] line,int tries,float reach,Func<Vector2,bool> where){for(int i=0;i<tries;i++){int k=random.Next(line.Length-1);var c=line[k].Lerp(line[k+1],R());var t=(line[k+1]-line[k]).Normalized();int q=R()<.5f?-1:1;var n=new Vector2(-t.Y,t.X)*q;var p=c;while(Inland(p.X,p.Y)<-.15f&&p.DistanceTo(c)<reach)p+=n*.15f;p-=n*R(0,.5f);if(!where(p)||!Cell(p.X,p.Y,out int at)||plan[at]==Built||afloat.Any(o=>o.DistanceTo(p)<1.8f))continue;float yaw=Atan2(-n.X,-n.Y);afloat.Add(p);Claim(p.X,p.Y,yaw,1.5f,1.8f);mesh.At(new(p.X,.25f,p.Y),yaw+R(-.1f,.1f));var shared=random;random=new(HashCode(p.X,p.Y));ManilaHome(9,R(1.25f,1.55f),R(1.6f,1.95f),0);random=shared;}}
        Tide(Estero,420,3,p=>p.Y is <-20 and >-74);Tide([new(-35,-27),new(-52,-29.6f),new(-64,-41),new(-78,-56),new(-88,-72)],320,3,p=>p.X<-42);Tide(Pasig,500,6,p=>p.Y<-46);Tide([new(33,-61),new(40,-48),new(56,-38.6f),new(74,-37),new(92,-43),new(112,-46)],240,3,p=>p.X>38);
        afloat.Clear();
        // Farms among paddies and orchards.
        foreach(var (cx,cz,n) in new[]{(42f,-38f,8),(70f,-46f,8),(88f,-20f,8),(64f,-10f,8),(92f,4f,8),(118f,-10f,8),(118f,-54f,8),(90f,-62f,8),(48f,-78f,8),(28f,-78f,8),(-22f,-72f,7),(-46f,-62f,8),(-60f,-52f,8),(-66f,-78f,8),(-100f,-62f,8),(-116f,-76f,8),(-44f,-92f,8),(-4f,-92f,8),(26f,-104f,8),(52f,-104f,8),(96f,-88f,8),(-108f,-104f,8),(-70f,-112f,8)})
            for(int i=0;i<n*4;i++){var p=new Vector2(cx,cz)+Vector2.FromAngle(R(0,Tau))*6.5f*Sqrt(R());bool farm=i%4!=0;float a=R(-.6f,.6f),b=farm?R(2.0f,2.7f):R(1.2f,1.7f),d=farm?R(1.9f,2.4f):R(1.5f,2.0f);if(!Fits(p.X,p.Y,a,b,d,.6f))continue;Claim(p.X,p.Y,a,b+.2f,d+.2f);Home(Style.Manila,p.X,p.Y,a,b,d,farm?-1:-.6f);}
        LayEdge(new(12,-6),new(44,28),1.6f);

        // Ships: galleons of Acapulco off the bar, the Macao ship, junks of Fujian by the score, outrigger boats everywhere.
        void Afloat(float x,float z,float a,float room,float apart,Action<float,float,float> boat){if(Inland(x,z)<-room&&Inland(x+Cos(a)*2,z-Sin(a)*2)<-.4f&&Inland(x-Cos(a)*2,z+Sin(a)*2)<-.4f&&afloat.All(p=>p.DistanceTo(new(x,z))>apart)){afloat.Add(new(x,z));boat(x,z,a);}}
        foreach(var m in Moorings())afloat.Add(new(m.X,m.Z));
        foreach(var (x,z,a,s) in new[]{(-52f,18f,.5f,false),(-60f,24f,.35f,true),(-46f,25f,.6f,false),(-68f,14f,.4f,false),(-38f,18.6f,.7f,false),(-76f,24f,.3f,true),(-31f,25f,.5f,false),(-56f,34f,.45f,true),(-84f,8f,.5f,false),(-90f,20f,.2f,true),(34f,26f,-.2f,false),(52f,30f,-.3f,true),(64f,27f,-.1f,false),(-40f,40f,.3f,true),(80f,36f,.1f,true),(-24f,18.4f,.6f,false)})Afloat(x,z,a,1.2f,3.2f,(u,v,b)=>AsianShip(u,v,b,0,s,R(.90f,1.10f)));
        for(int i=0;i<1100;i++){float x=R(-104,104),z=ManilaBay(x)+R(1.2f,1)*R(1,36);if(R()>.06f)continue;bool big=R()<.22f&&z>ManilaBay(x)+5;Afloat(x,z,R(-.7f,.9f)+(R()<.5f?PI:0),big?1.2f:.5f,big?3.0f:1.7f,(u,v,b)=>{if(big)AsianShip(u,v,b,R()<.6f?0:2,true,R(.85f,1.05f));else Banca(u,v,b,R()<(v>24?.8f:.30f),R(.95f,1.15f));});}
        void Stream(Vector2[] line,int tries,float wide,float apart,float share){for(int i=0;i<tries;i++){int k=random.Next(line.Length-1);var t=(line[k+1]-line[k]).Normalized();var p=line[k].Lerp(line[k+1],R())+new Vector2(-t.Y,t.X)*R(-wide,wide);float a=Atan2(-t.Y,t.X)+(R()<.5f?PI:0)+R(-.15f,.15f);if(Inland(p.X,p.Y)>-.42f||afloat.Any(q=>q.DistanceTo(p)<apart))continue;afloat.Add(p);if(R()<share)RiverBoat(p.X,p.Y,a,random.Next(5),.84f);else Banca(p.X,p.Y,a,R()<.12f,.90f);}}
        foreach(var (x,z,a) in new[]{(-29.6f,-13.6f,.80f),(-20.6f,-23.0f,.80f),(-8.4f,-33.8f,.74f),(4.4f,-45.6f,.74f)})Afloat(x,z,a,.6f,3.0f,(u,v,b)=>AsianShip(u,v,b,0,false,.62f));
        Stream(Pasig,420,2.2f,2.1f,.55f);Stream(Estero,120,.4f,1.9f,.8f);for(int i=0;i<10;i++){float x=11.4f+R(-2.4f,2.4f),z=-32.6f+R(-1.2f,1.2f);if(Inland(x,z)<-.35f&&afloat.All(p=>p.DistanceTo(new(x,z))>1.3f)){afloat.Add(new(x,z));RiverBoat(x,z,R(-.4f,.4f),2+i%3,.62f);}}
        foreach(var (x,o,a,k) in new[]{(46f,7f,-.2f,1f),(60f,8.6f,.1f,1.1f),(74f,7.4f,-.1f,.95f),(92f,9f,.3f,1.1f),(-72f,7f,.7f,1f),(-88f,8f,.8f,1.1f),(-104f,8f,.6f,1f)}){float z=ManilaBay(x)+o;if(afloat.All(p=>p.DistanceTo(new(x,z))>3.4f)&&Inland(x,z)<-1.5f){afloat.Add(new(x,z));StakeNet(x,z,a+PI,k*.8f);}}
        for(int i=0;i<340;i++){float x=R()<.6f?R(38,112):R(-112,-52),z=ManilaBay(x)-R(.5f,2.2f);if(R()<.35f&&Fits(x,z,0,1.2f,1.2f,.1f)){Claim(x,z,0,1.6f,1.0f);Beached(x,z,PI/2+R(-.5f,.5f));}}

        // Coconuts on the strand, bamboo and fruit between the houses, nipa in the creeks, paddies on the plain.
        TreeKind Wild(float k)=>k<.28f?Thicket:k<.50f?Mango:k<.62f?Banyan:k<.76f?Spreading:k<.90f?Palm:Banana;void Shade(float x,float z){float k=R();Plant(k<.28f?Palm:k<.50f?Banana:k<.70f?Mango:k<.82f?Orchard:Thicket,x,z,k<.28f?R(1.9f,3.1f):R(.9f,1.7f));}
        for(int i=0;i<4200;i++){float x=R(-124,124),z=ManilaBay(x)-R(.6f,4.2f);bool front=x is >-46 and <36;if(R()>(front?.05f:.34f)||!Fits(x,z,0,.4f,.4f,.05f))continue;Plant(Palm,x,z,R(2.0f,3.3f));}
        Gardens(new(4,-6),new(32,20),1900,(x,z)=>{if(Inside(new(x,z)))Plant(R()<.30f?Palm:R()<.6f?Orchard:R()<.5f?Mango:Banana,x,z,R(.9f,1.7f));},.42f);Gardens(new(17,-34),new(20,14),420,(x,z)=>Plant(R()<.42f?Palm:R()<.6f?Banana:Orchard,x,z,R(.8f,1.7f)),.42f);Gardens(new(-40,-30),new(36,32),2800,Shade,.42f);Gardens(new(-92,-42),new(30,18),2000,Shade,.42f);Gardens(new(56,-16),new(26,16),1900,Shade,.42f);Gardens(new(78,12),new(40,13),1900,Shade,.42f);Gardens(new(-4,-68),new(16,12),700,Shade,.42f);
        for(int i=0;i<5600;i++){float x=R(-118,118),z=R(-122,6),e=Inland(x,z);bool wild=z<-46||x>40||x<-46;if(e is <-.25f or >1.4f||R()>(wild?.34f:.07f)||Cell(x,z,out int at)&&plan[at]!=Open)continue;Plant(wild&&R()<.66f?Thicket:Bush,x,z,wild?R(.6f,1.3f):R(.40f,.8f));}
        Color[] paddy=[new("7da04a"),new("8fae54"),new("6f9444"),new("9ab45e"),new("84a64c"),new("b3b06a")];
        Farmland(new(62,-34),new(40,-8),new(4,20),9,5,paddy);Farmland(new(35,-46),new(14,-4),new(2,12),4,4,paddy);Farmland(new(58,-60),new(50,-4),new(6,16),10,4,paddy);Farmland(new(30,-94),new(28,2),new(4,18),6,5,paddy);Farmland(new(-12,-98),new(24,0),new(2,20),5,5,paddy);Farmland(new(-62,-72),new(28,-6),new(4,18),6,5,paddy);Farmland(new(-104,-74),new(28,-2),new(4,14),6,4,paddy);Farmland(new(-88,-104),new(36,-2),new(4,18),8,5,paddy);Farmland(new(84,-16),new(34,-2),new(4,14),7,4,paddy);Farmland(new(80,-112),new(36,4),new(-2,26),8,6,paddy);
        float Town(Vector2 p)=>Manilans(p);
        foreach(var c in new Vector3[]{new(-110,-20,8),new(-60,-34,6),new(-54,-54,8),new(-34,-70,8),new(-20,-84,9),new(-72,-88,10),new(-110,-92,11),new(-48,-108,12),new(20,-68,8),new(40,-70,7),new(8,-108,11),new(56,-88,10),new(44,-114,12),new(88,-74,10),new(112,-70,12),new(110,-100,12),new(94,-4,9),new(118,6,10),new(86,-46,8),new(112,-28,8)})Woodland(new(c.X,c.Y),c.Z,1.2f,(k,y)=>Wild(k),1.5f,2.9f);
        HighForest(p=>p.Y>-46&&p.X is >-104 and <116?0:.42f*(1-Mathf.Clamp(Town(p)*2,0,1)),(k,y)=>Wild(k),1.5f,3.0f,.56f);
        Scatter(6400,new(-124,-124,248,150),.34f,(k,y)=>k<.24f?Bush:k<.40f?Bramble:Wild(R()),Town,1.0f,2.3f);
        Avenues(2.0f,k=>k<.45f?Palm:k<.75f?Mango:Spreading,1.4f,2.6f,.42f);Kitchen(520,Town);Herds(9,Town,Cow,3,6);Traffic(10);Overgrow(.9f,.6f);Meadow(.20f,.30f,.30f,Town,0);
        Crowd(1.10f);
        void Throng(int n,float x0,float x1,float z0,float z1){for(int i=0;i<n;i++){float x=R(x0,x1),z=R(z0,z1);if(Free(new(x,z),.14f,.05f))Person(x,z);}}
        for(int i=0;i<30;i++){float x=R(-18,-11),z=R(-5.4f,1.2f);if(R()<.4f||!Free(new(x,z),.42f,.05f))continue;mesh.At(Surface(x,z),PI/2*random.Next(4));Stall(.7f,.45f,R(.40f,.46f),R(.48f,.55f),Bolts);}
        Throng(130,-18.2f,-10.6f,-6,2);Throng(90,-28,-4,-31,-14);Throng(260,3,24,-46,-22);Throng(130,-21,32,-20,7);Throng(120,-50,-10,-50,0);for(int i=0;i<150;i++){float x=R(-60,100),z=ManilaBay(x)-R(.6f,2.6f);if(Free(new(x,z),.14f,.05f))Person(x,z);}
    }
}
