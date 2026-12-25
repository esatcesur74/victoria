using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Timbuktu around 1600, seen from the flood plain of the Niger looking north into the desert. The town is a triangle with its
// broad side to the river and its point at the mosque of Sankore; dunes begin where the last huts end. It has no walls, only the
// kasbah that the men of Marrakesh built in the quarter of the Ghadames merchants after 1591.
// The river is drawn as it stands at the height of the flood and nearer than it is: Kabara lies eight kilometres from the mosques.
internal sealed partial class Port
{
    private static readonly Vector2[] Tombouctou=[new(-25.4f,-3.6f),new(-25,7),new(-20.6f,14.2f),new(-10,16.8f),new(4,17.2f),new(17,16.4f),new(25.6f,12),new(26,3.4f),new(21.4f,-8),new(17,-22),new(12.4f,-29.6f),new(3,-30.4f),new(-4.6f,-24.4f),new(-11.6f,-15.6f),new(-19.4f,-9.6f)];
    // First water south of the town.
    private float NigerBank(float x){for(float z=x>34?20+.6f*(x-34):12;z<90;z+=.25f)if(Inland(x,z)<.05f&&Inland(x,z+2.4f)<-.8f)return z;return 90;}

    // Share of bare sand: everything the flood does not reach, and old dunes standing out of the plain.
    internal static float Sahara(float x,float z)
    {
        float wave=2.8f*Sin(x*.07f+.6f)+1.6f*Sin(x*.17f+z*.05f),edge=x>0?19+.0085f*Min(x,130)*Min(x,130):19+.0040f*Max(x,-200)*Max(x,-200);
        float north=.96f*Rise(-3,9,edge+wave-z),old=.62f*Rise(.35f,.9f,Sin(x*.045f+z*.021f+2)*Sin(z*.050f-x*.013f))*Rise(edge+26,edge+48,z);
        return Max(north,old);
    }
    private static float Beyond(Vector2 p){float near=999;for(int i=0;i<Tombouctou.Length;i++)near=Min(near,Geometry2D.GetClosestPointToSegment(p,Tombouctou[i],Tombouctou[(i+1)%Tombouctou.Length]).DistanceTo(p));return Geometry2D.IsPointInPolygon(p,Tombouctou)?-near:near;}
    private static float Timbuktians(Vector2 p)
    {
        float d=Beyond(p);if(d<=0)return 1;
        float huts=.62f*(1-Mathf.SmoothStep(2.5f,8.5f,d));
        float kabara=.90f*(1-Mathf.SmoothStep(.65f,1.05f,new Vector2((p.X-52)/12,(p.Y-37-.62f*(p.X-52))/5.4f).Length()));
        return Max(huts,kabara);
    }

    private void Timbuktu()
    {
        const float qibla=-1.255f;   // Mecca lies a little north of east on this map; halls turn their back to it.
        var works=new List<Action>();
        void Ground(float x,float z,float yaw,float w,float d,float lift,Action build){Shelf(x,z,yaw,w,d,lift,1.4f);Claim(x,z,yaw,w+.3f,d+.3f);works.Add(build);}
        Ground(-16.6f,4.6f,qibla,9.8f,8.4f,.05f,()=>Djinguereber(-16.6f,4.6f,qibla));
        Ground(7.6f,-22.0f,qibla,7.2f,7.4f,.06f,()=>Sankore(7.6f,-22.0f,qibla));
        Ground(-2.4f,-3.4f,qibla,5.0f,4.6f,.05f,()=>SidiYahya(-2.4f,-3.4f,qibla));
        Ground(9.8f,-12.6f,qibla,3.1f,3.4f,.05f,()=>MarketMosque(9.8f,-12.6f,qibla));
        Ground(18.6f,5.4f,-.16f,10.6f,9.4f,.08f,()=>Kasbah(18.6f,5.4f,-.16f,9.8f,8.6f));
        foreach(var (x,z,k) in new[]{(-8.4f,-9.6f,.86f),(1.8f,9.6f,.92f),(-21.6f,-5.0f,.80f),(13.6f,-4.6f,.80f)})Ground(x,z,qibla,3.0f*k,3.2f*k,.03f,()=>MarketMosque(x,z,qibla,k));
        // Open ground: the market square, the yard of the caravans, the plain before the kasbah.
        Street(2.3f,new(3.4f,-10.6f),new(5.2f,-9.8f));Street(1.2f,new(16.6f,11.4f),new(21.6f,12.2f));

        // Streets of sand wind between the houses; none is straight and few are wide.
        Street(.42f,new(-8.6f,20.6f),new(-9.4f,16),new(-8.4f,11.4f),new(-7.4f,6.4f),new(-6.6f,1.4f),new(-5.4f,-1.2f),new(-4.8f,-6.6f),new(-1.0f,-8.6f),new(3.4f,-10.6f),new(4.2f,-14.6f),new(2.6f,-18.6f),new(2.2f,-24),new(1.0f,-29),new(-1.4f,-36),new(-6,-46),new(-12,-62),new(-14,-84),new(-20,-126));
        Street(.42f,new(8.4f,21.6f),new(9.2f,16.6f),new(8.4f,11),new(9.8f,6),new(8.6f,1),new(8.8f,-4),new(6.0f,-7.4f),new(5.2f,-9.8f));
        Street(.38f,new(-126,-10),new(-84,-4),new(-58,-1),new(-38,-3),new(-28,-2.4f),new(-22.8f,-1.6f),new(-17,-2.6f),new(-11,-1.6f),new(-6.0f,.2f),new(-2,1.2f),new(3.4f,2.4f),new(8.8f,1.6f));
        Street(.40f,new(8.6f,8.6f),new(12,11.8f),new(17,12.2f),new(24,13.0f),new(30,16.4f),new(38,20.6f),new(47,28.6f),new(56,36.4f),new(66,45.6f),new(80,54),new(100,60),new(126,64));
        Street(.34f,new(-24.6f,12.6f),new(-19,13.2f),new(-13,12.6f),new(-8.4f,11.4f),new(-3,12.8f),new(3,12.6f),new(8.4f,11.2f));
        Street(.34f,new(-11,-1.6f),new(-11.8f,-6),new(-10.8f,-11.4f),new(-6.2f,-14.4f),new(-2.2f,-17.6f),new(2.4f,-19.2f));Street(.32f,new(-22.8f,-1.6f),new(-19.6f,-6.4f),new(-15.6f,-9.4f),new(-10.8f,-11.4f));Street(.32f,new(-4.8f,-6.6f),new(-7.0f,-12.2f),new(-6.2f,-14.4f));
        Street(.36f,new(4.2f,-14.6f),new(8,-16.4f),new(12.6f,-17.2f),new(14.4f,-22),new(13.4f,-27.4f),new(8.4f,-28.6f),new(1.0f,-29));Street(.34f,new(8.8f,-4),new(13,-7.6f),new(15.8f,-11.6f),new(12.6f,-17.2f));Street(.32f,new(13,-7.6f),new(18,-6.0f),new(23,-1.6f),new(26.4f,4.4f),new(27.6f,11),new(24,13.0f));
        Street(.30f,new(3.4f,2.4f),new(3.8f,7.4f),new(3,12.6f));Street(.30f,new(-6.6f,1.4f),new(-2.0f,5.6f),new(3.8f,7.4f));Street(.30f,new(-24.6f,12.6f),new(-26.4f,6),new(-24.6f,1.4f),new(-22.8f,-1.6f));
        Street(.34f,new(15.8f,-11.6f),new(24,-15),new(40,-20),new(64,-22),new(96,-30),new(126,-32));
        Street(.36f,[..Enumerable.Range(0,20).Select(i=>-30+i*2.6f).Select(x=>new Vector2(x,NigerBank(x)-3.0f))]);

        foreach(var w in works)w();
        // Jetties of the river people, with bales, jars and slabs waiting for a boat.
        foreach(float x in new[]{-12.6f,-4.0f,6.6f,13.0f,48,55})Wharf(x,R(1.4f,2.2f),NigerBank(x)-.45f);
        Quayside(NigerBank,-24,26,-1,20,0,false,12,10,0,1,3,4);Quayside(NigerBank,40,62,-1,14,0,false,8,6,0,1,3,4);
        foreach(var (x,n) in new[]{(-10.6f,2),(-2.2f,3),(8.8f,3),(15.4f,2),(50f,3),(58f,2)})for(int i=0;i<n;i++){var p=new Vector2(x+i*1.1f,NigerBank(x+i*1.1f)-1.5f);if(!Fits(p.X,p.Y,0,.9f,.8f,.1f))continue;Claim(p.X,p.Y,0,.9f,.8f);mesh.At(Surface(p.X,p.Y),R(-.2f,.2f));SaltSlabs(0,0,0,2,14);}
        // The market: salt on one side, books and cloth on the other, gold weighed out of sight.
        for(int i=0,done=0;i<900&&done<30;i++){var p=new Vector2(4.4f+R(-3.4f,3.4f),-10.2f+R(-2.6f,2.6f));float a=R()<.5f?.2f:.2f+PI;if(!Free(p,.62f,.2f)||afloat.Any(q=>q.DistanceTo(p)<1.35f))continue;afloat.Add(p);MatStall(p.X,p.Y,a+R(-.15f,.15f),done%5);done++;}
        for(int i=0,done=0;i<500&&done<12;i++){var p=new Vector2(R(13.6f,24),R(10.8f,13.8f));if(!Free(p,.62f,.2f)||afloat.Any(q=>q.DistanceTo(p)<1.6f))continue;afloat.Add(p);MatStall(p.X,p.Y,R(-.3f,.3f),done%5);done++;}
        afloat.Clear();SetAside();LayGreat();

        // Clay pits round the town, bricks drying beside them.
        foreach(var (x,z,a) in new[]{(-31.6f,-9.4f,.2f),(-35.4f,-5.0f,-.3f),(15.4f,-32.6f,.4f),(23.4f,-29.0f,-.2f),(34.4f,6.2f,.3f)})if(Settle(x,z,a,2.6f,1.9f)is Vector2 y&&y.DistanceTo(new(x,z))<5){Claim(y.X,y.Y,a,2.7f,2.0f);BrickYard(y.X,y.Y,a,6,14);}

        // Houses of clay fill the triangle; huts of the outskirts and tents follow.
        var town=new Fabric(Style.Sahel,new(1.25f,2.05f),new(1.3f,2.0f),new(0,.08f),.05f);
        void Lot(float x,float z,float w,float d,float wealth,float yaw=0){Vector2? at=Fits(x,z,yaw,w,d,.3f)?new(x,z):Settle(x,z,yaw,w,d);if(at is not Vector2 p||p.DistanceTo(new(x,z))>4)return;Claim(p.X,p.Y,yaw,w+.12f,d+.12f);Home(Style.Sahel,p.X,p.Y,yaw,w,d,wealth);}
        foreach(var (x,z,a) in new[]{(7.0f,3.6f,PI/2),(11.0f,2.4f,-PI/2),(10.8f,9.2f,.1f),(11.6f,-1.6f,-PI/2),(1.0f,-6.0f,PI),(7.8f,-6.2f,.3f),(.6f,-13.0f,PI/2),(6.0f,-16.8f,0f),(-3.2f,8.6f,.4f),(5.4f,14.6f,0f),(20.4f,14.6f,PI),(-5.0f,14.8f,0f)})Lot(x,z,2.5f,2.0f,2,a);
        foreach(var (line,half) in streets.ToArray())if(half<1)Frontage(line,half,town,p=>Beyond(p)<=0?1:Timbuktians(p)>.7f?.8f:0);
        foreach(var (x,z,rx,rz,a) in new[]{(-20f,9f,5f,5f,.1f),(-14f,-7f,6f,4f,-.4f),(-5f,-11f,5f,4f,-.5f),(-2f,4f,6f,5f,.1f),(-3f,14f,8f,3f,.05f),(6f,14f,6f,3f,.1f),(14f,-3f,5f,4f,.4f),(-1f,-21f,4f,6f,-.4f),(13f,-14f,4f,5f,.3f),(6f,6f,4f,5f,.1f),(11f,-26f,4f,4f,.2f),(21f,14f,5f,3f,.1f),(20f,-3f,4f,4f,.5f)})Quarter(new(x,z),new(rx,rz),a,3.6f,5.6f,town,1,.24f);
        for(int i=0;i<5200;i++)
        {
            float x=R(-27,28),z=R(-32,18);var p=new Vector2(x,z);if(Beyond(p)>0)continue;float a=R(-.3f,.3f)+(R()<.5f?PI/2:0),b=R(1.15f,1.9f),d=R(1.15f,1.8f);
            if(!Fits(x,z,a,b+.05f,d+.05f,.8f))continue;Claim(x,z,a,b,d);Home(Style.Sahel,x,z,a,b,d,R(-.5f,.6f));
        }
        for(int i=0;i<2600;i++){float x=R(-40,74),z=R(-44,62);var p=new Vector2(x,z);float t=Timbuktians(p);if(Beyond(p)<=0||R()>t)continue;bool clay=R()<(x>38?.55f:.30f);float a=R(-.5f,.5f),b=clay?R(1.2f,1.7f):R(1.6f,2.3f),d=clay?R(1.3f,1.8f):R(1.7f,2.3f);if(!Fits(x,z,a,b+.3f,d+.3f,.5f))continue;Claim(x,z,a,b,d);Home(Style.Sahel,x,z,a,b,d,clay?R(-.7f,-.1f):-.9f);}

        // Camps of the Tuareg and of the salt caravans north and west of the town.
        foreach(var (cx,cz,n,r) in new[]{(-8f,-37f,9,6.5f),(9f,-40f,7,5.5f),(-24f,-20f,7,5f),(27f,-20f,6,5f),(-40f,-16f,5,5f),(-36f,-46f,6,6f),(44f,-34f,5,6f),(-58f,8f,5,5f),(62f,2f,4,5f),(16f,-62f,5,6f),(-66f,-30f,4,6f)})
            for(int i=0,done=0;i<n*20&&done<n;i++){var p=new Vector2(cx,cz)+Vector2.FromAngle(R(0,Tau))*r*Sqrt(R());float a=R(-.5f,.5f);if(!Fits(p.X,p.Y,a,2.4f,2.2f,.6f)||Steepness(p.X,p.Y)>.5f)continue;Claim(p.X,p.Y,a,2.4f,2.2f);Home(Style.Sahel,p.X,p.Y,a,2.2f,2.0f,3);done++;}
        // Hamlets of farmers and fishers on the rises of the flood plain.
        foreach(var (cx,cz,n) in new[]{(-52f,47f,7),(-20f,56f,8),(34f,58f,7),(-78f,68f,7),(12f,92f,7),(56f,86f,7),(-46f,82f,6),(-104f,30f,6),(90f,40f,6),(96f,108f,6),(-20f,120f,6)})
            for(int i=0;i<n*8;i++){var p=new Vector2(cx,cz)+Vector2.FromAngle(R(0,Tau))*6.0f*Sqrt(R());float a=R(-.6f,.6f);if(!Fits(p.X,p.Y,a,2.2f,2.0f,.6f)||i>n*4)continue;Claim(p.X,p.Y,a,2.4f,2.2f);Home(Style.Sahel,p.X,p.Y,a,2.2f,2.0f,-1);}
        LayEdge(new(0,-6),new(30,26),1.6f);

        // Round ovens stand in the streets themselves; every few houses share one.
        for(int i=0,done=0;i<6000&&done<74;i++){float x=R(-26,27),z=R(-31,17);if(Beyond(new(x,z))>0||!Cell(x,z,out int at)||plan[at]==Built||!Free(new(x,z),.26f,.2f)||afloat.Any(q=>q.DistanceTo(new(x,z))<2.6f))continue;afloat.Add(new(x,z));mesh.At(Surface(x,z),R(0,Tau));StreetOven(0,0,R(.9f,1.15f));if(R()<.7f)Person(x+.3f,z+.2f);done++;}
        afloat.Clear();

        // The azalai: camels kneel and stand in hundreds round the wells north of the town before they go for salt.
        for(int i=0,done=0;i<5000&&done<130;i++){float x=R(-30,24),z=R(-52,-31);if(Beyond(new(x,z))<1.5f||!Free(new(x,z),.42f,.3f)||afloat.Any(q=>q.DistanceTo(new(x,z))<.95f))continue;afloat.Add(new(x,z));Camel(new(x,z),R(-.5f,.5f)+(R()<.5f?PI:0));if(R()<.35f)Person(x+.4f,z+.3f);done++;}
        afloat.Clear();
        foreach(var (street,from,n) in new[]{(2,34f,26),(2,66f,24),(2,100f,22),(4,8f,18),(4,50f,16)})Caravan(street,from,n);for(int i=0;i<streets.Count;i++)if(streets[i].Line[^1].X>110&&streets[i].Line[0].Y<0)Caravan(i,14,20);
        // Strings of donkeys go between Kabara, the landing and the market.
        void Train(int street,float from,int n){var line=streets[street].Line;for(int i=0;i<n;i++){var (p,t)=Along(line,from+i*.62f);if(DryLand(p.X,p.Y)<.1f)continue;p+=t.Orthogonal()*R(-.08f,.08f);Donkey(p,Atan2(-t.Y,t.X),true);if(i%3==0){var q=p+t.Orthogonal()*.24f;Person(q.X,q.Y);}}}
        for(int i=0;i<streets.Count;i++){var l=streets[i].Line;if(l[0].Y>8&&l[^1].X>100){Train(i,16,12);Train(i,30,14);Train(i,46,12);}else if(l[0].Y>19){Train(i,1,7);Train(i,9,6);}}

        // Boats of the Sorko on the arm of the river, in the creeks and off Kabara.
        void Afloat(float x,float z,float a,float room,float apart,Action<float,float,float> boat){if(Inland(x,z)<-room&&Inland(x+Cos(a)*2.1f,z-Sin(a)*2.1f)<-.3f&&Inland(x-Cos(a)*2.1f,z+Sin(a)*2.1f)<-.3f&&afloat.All(p=>p.DistanceTo(new(x,z))>apart)){afloat.Add(new(x,z));boat(x,z,a);}}
        foreach(var m in Moorings())afloat.Add(new(m.X,m.Z));
        foreach(var (x,k) in new[]{(-15f,1.0f),(-10.4f,1.1f),(-6.4f,.92f),(-1.4f,1.05f),(3.6f,.96f),(9.0f,1.12f),(15.4f,1.0f),(46f,1.0f),(50.6f,1.1f),(57.6f,1.0f),(62f,.92f)}){float z=NigerBank(x)+1.5f;Afloat(x,z,Atan2(-(NigerBank(x+1.5f)-NigerBank(x-1.5f)),3)+R(-.25f,.25f),.5f,2.2f,(u,v,b)=>NigerBoat(u,v,b,k,1));}
        for(int i=0;i<2600;i++){float x=R(-112,112),z=NigerBank(Mathf.Clamp(x,-100,100))+R(.8f,14);if(z>88||R()>.05f+.10f*(1-Rise(20,60,Abs(x-8))))continue;Afloat(x,z,R(-.5f,.5f)+(x>30?-.7f:x<-34?.4f:0)+(R()<.5f?PI:0),.55f,2.9f,(u,v,b)=>NigerBoat(u,v,b,R(.70f,1.05f),R()<.45f?2:R()<.5f?0:1));}
        for(int i=0;i<900;i++){float x=R(-100,30),z=R(36,120);if(Inland(x,z)>-.5f||R()>.12f)continue;Afloat(x,z,R(0,Tau),.5f,4.5f,(u,v,b)=>NigerBoat(u,v,b,R(.62f,.78f),2));}

        // Rice and sorghum where the flood falls back, bourgou grass standing in the water, thorn and palms on the edge of the sand.
        float Town(Vector2 p)=>Timbuktians(p);
        Color[] rice=[new("7f9a48"),new("93a855"),new("6f8c40"),new("a7ab5a"),new("b8a862"),new("849f4c")];
        Farmland(new(-60,44),new(58,-8),new(4,30),13,8,rice);Farmland(new(28,50),new(26,10),new(-6,34),6,9,rice);Farmland(new(-96,62),new(34,-6),new(4,34),8,9,rice);Farmland(new(10,96),new(64,2),new(2,30),14,8,rice);Farmland(new(-120,30),new(26,-6),new(6,20),6,5,rice);Farmland(new(62,72),new(44,18),new(-10,34),9,8,rice);Farmland(new(-66,96),new(58,2),new(2,28),12,7,rice);
        TreeKind Thorn(float k,float y)=>k<.46f?Spreading:k<.74f?Scrub:k<.90f?Palm:Thicket;
        foreach(var c in new Vector3[]{new(-34,15,3),new(-46,18,4),new(30,21,3),new(38,14,3),new(-64,22,4),new(66,30,5),new(-30,44,4),new(8,46,4),new(44,68,4),new(-60,66,4),new(26,82,4),new(-88,46,5),new(84,58,5),new(-6,72,4)})Woodland(new(c.X,c.Y),c.Z,1.4f,Thorn,1.0f,2.1f);
        // Few courts have a tree; those that do have water.
        Gardens(new(0,0),new(25,17),260,(x,z)=>Plant(R()<.5f?Palm:Spreading,x,z,R(1.1f,1.9f)),.45f);Gardens(new(6,18),new(26,3),170,(x,z)=>Plant(R()<.58f?Palm:Spreading,x,z,R(1.2f,2.2f)),.5f);Gardens(new(52,36),new(12,7),120,(x,z)=>Plant(R()<.5f?Palm:Spreading,x,z,R(1.2f,2.1f)),.5f);
        for(int i=0;i<900;i++){float x=R(-125,125),z=R(-60,20);if(Town(new(x,z))>.2f||!Fits(x,z,0,.4f,.4f,.3f)||Folds(x+9,z-4,16,2)<.52f)continue;Claim(x,z,0,.4f,.4f);Plant(R()<.44f?Spreading:Scrub,x,z,R(.6f,1.5f));}
        for(int i=0;i<900;i++){float x=R(-125,125),z=R(24,124);if(Town(new(x,z))>.2f||!Fits(x,z,0,.4f,.4f,.3f)||Inland(x,z)<.6f)continue;Claim(x,z,0,.4f,.4f);Plant(Thorn(R(),0),x,z,R(.8f,2.0f));}
        Kitchen(120,p=>p.Y>10?Town(p):0);
        Herds(8,Town,(x,z)=>Sheep(x,z));Herds(5,Town,Cow,6,14);for(int i=0,done=0;i<400&&done<12;i++){var p=new Vector2(R(-90,90),R(40,100));if(Fits(p.X,p.Y,0,2.4f,2,.8f)){Herd(p,random.Next(6,16),Cow);done++;}}
        Meadow(.42f,.12f,.10f,Town,1.6f);Crowd(1.15f);
        for(int i=0;i<150;i++){float x=R(1,8.4f),z=R(-13,-7.6f);if(Free(new(x,z),.14f,.05f))Person(x,z);}for(int i=0;i<150;i++){float x=R(-20,20),z=NigerBank(x)-R(.3f,2.6f);if(Free(new(x,z),.14f,.05f)&&DryLand(x,z)>-.1f)Person(x,z);}
        for(int i=0;i<70;i++){float x=R(44,62),z=NigerBank(x)-R(.3f,2.6f);if(Free(new(x,z),.14f,.05f)&&DryLand(x,z)>-.1f)Person(x,z);}
    }
}
