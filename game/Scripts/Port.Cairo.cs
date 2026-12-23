using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Cairo around 1600, seen from the west bank of the Nile: fields and palm groves by the river, the port of Bulaq,
// the canal and the pleasure lakes, then the old city between its gates with the citadel on its spur and the desert behind.
// The ground is measured and the monuments stand where they stand today; their size is exaggerated against it.
internal sealed partial class Port
{
    private static readonly Vector2[] OldCairo=[new(-30.4f,-9.0f),new(-30.6f,-26.4f),new(-20,-28.4f),new(-4,-28),new(5,-25.6f),new(12.4f,-24),new(14,-37),new(20,-37),new(28,-29),new(31,-21),new(35.4f,-14),new(36,-3),new(30,3.4f),new(20,3),new(8,-1.6f),new(-2,-6.4f)];
    // First water of the great river west of a point.
    private float Nile(float x){for(float z=x>22?24:28;z<62;z+=.25f)if(Inland(x,z)<.05f&&Inland(x,z+2)<-.8f)return z;return 62;}

    // Share of bare desert: everything out of reach of the flood, east of the city and on the plateau of the pyramids.
    internal static float Arid(float x,float z)
    {
        float wave=3.4f*Sin(x*.06f+1)+2.2f*Sin(x*.15f)+1.4f*Sin(z*.11f+x*.05f);
        float east=(-20+22*Rise(8,74,x)+4*Rise(-60,-130,x))+wave-z,west=(x-96)*.62f+(z-132)*.86f+wave;
        return Max(Rise(-5,9,east),Rise(-8,12,west));
    }

    private static float Cairenes(Vector2 p)
    {
        if(Geometry2D.IsPointInPolygon(p,OldCairo))
        {
            float lake=new Vector2((p.X-21.6f)/9,(p.Y+5)/8).Length();
            return 1-.28f*Mathf.SmoothStep(1.0f,.4f,lake);
        }
        float suburb=.88f*(1-Mathf.SmoothStep(.70f,1.08f,new Vector2((p.X+10)/20,(p.Y-3.5f)/9.5f).Length()));
        float bulaq=1-Mathf.SmoothStep(.80f,1.05f,new Vector2((p.X+21)/17,(p.Y-39.5f+.36f*(p.X+21))/7.6f).Length());
        float south=.72f*(1-Mathf.SmoothStep(.6f,1.05f,new Vector2((p.X-74)/13,(p.Y-8)/7).Length()));
        return Max(suburb,Max(bulaq,south));
    }

    private void Cairo()
    {
        const float qibla=-.54f,street=-.10f;   // South-east by the turn of this map, and the lie of the Fatimid high street.
        var works=new List<Action>();
        void Ground(float x,float z,float yaw,float w,float d,float lift,Action build,Color? wall=null)
        {
            Shelf(x,z,yaw,w,d,lift,1.4f);Claim(x,z,yaw,w+.3f,d+.3f);works.Add(()=>{Revetment(x,z,yaw,w,d,wall??Mamluk.Darkened(.06f));build();});
        }
        // The spur of the citadel is cut into two terraces.
        Shelf(19.8f,-31.6f,-.62f,9.4f,9.8f,.35f,2.2f);Shelf(24.6f,-26.0f,-.62f,8.0f,5.4f,-.10f,2.0f);
        void Upon(float x,float z,float yaw,float w,float d,Action build){Claim(x,z,yaw,w,d);works.Add(build);}
        Upon(21.0f,-29.6f,qibla,5.0f,4.9f,()=>CitadelMosque(21.0f,-29.6f,qibla));Upon(17.2f,-33.4f,-.62f,3.6f,3.6f,()=>GreatIwan(17.2f,-33.4f,-.62f));
        Upon(25.2f,-25.4f,-.62f,5.8f,3.0f,()=>StripedPalace(25.2f,-25.4f,-.62f));Upon(20.6f,-34.8f,qibla,3.6f,4.4f,()=>SuleymanPasha(20.6f,-34.8f,qibla));
        // Below it Sultan Hasan and the parade ground; along the high street the foundations of nine sultans.
        Ground(17.0f,-17.2f,qibla,5.6f,8.6f,.15f,()=>{var c=new Vector2(17.0f,-17.2f)+new Vector2(Sin(qibla),Cos(qibla))*1.1f;SultanHasan(c.X,c.Y,qibla);});
        Ground(30.2f,-8.2f,qibla,8.4f,8.8f,.05f,()=>IbnTulun(30.2f,-8.2f,qibla),new Color("c9b38b"));
        Ground(-9.4f,-22.6f,-.42f,6.9f,7.4f,.05f,()=>Azhar(-9.4f,-22.6f,-.42f));
        Ground(-24.6f,-21.6f,-.22f,7.4f,7.0f,.05f,()=>Hakim(-24.6f,-21.6f,-.22f));
        Ground(-18.4f,-12.5f,street,4.8f,3.7f,.05f,()=>Foundation(-18.4f,-12.5f,street,4.6f,3.5f,2.3f,0,5.6f,true,null));                          // Qalawun
        Ground(-23.8f,-12.3f,street,4.4f,3.6f,.05f,()=>Foundation(-23.8f,-12.3f,street,4.2f,3.4f,2.1f,1,5.0f,false,Mamluk.Lightened(.05f)));          // Barquq
        Ground(-13.0f,-13.0f,street,3.7f,3.2f,.05f,()=>Foundation(-13.0f,-13.0f,street,3.5f,3.0f,2.1f,2,4.6f,true,Nilotic));                          // Barsbay
        Ground(-8.6f,-12.8f,street,3.6f,3.2f,.05f,()=>Foundation(-8.6f,-12.8f,street,3.4f,3.0f,2.3f,1,6.0f,false,Mamluk.Lightened(.03f),true,new("9a4d34")));   // al-Ghuri
        Ground(-3.4f,-11.7f,-.30f,5.0f,4.6f,.05f,()=>{mesh.At(Surface(-3.4f,-11.7f),-.30f);Riwaq(4.8f,4.4f,1.35f,1.5f,.75f,Mamluk,Masonry,.54f);DomedCube(1.75f,-1.55f,1.45f,1.75f,Mamluk.Lightened(.04f),2,true);DomedLantern(-1.7f,1.35f,-1.6f,.5f,Mamluk);Pishtaq(1.2f,2.25f,1.2f,2.0f,.5f,Mamluk.Lightened(.06f));Stamp(mask,new(-3.4f,-11.7f),4.6f,2);});   // al-Muayyad
        Claim(1.0f,-14.7f,PI/2+.12f,3.9f,2.5f);works.Add(()=>Zuweila(1.0f,-14.7f,PI/2+.12f));
        Claim(-30.6f,-17.0f,-PI/2,3.8f,2.2f);works.Add(()=>NorthGate(-30.6f,-17.0f,-PI/2,true));Claim(-30.8f,-24.6f,-PI/2,3.8f,2.2f);works.Add(()=>NorthGate(-30.8f,-24.6f,-PI/2,false));
        // Mosques of emirs south of the gate and round the lakes.
        void Emir(float x,float z,float size,int carving,float tall,bool left,Color? tint=null)=>Ground(x,z,qibla,3.4f*size,3.0f*size,.05f,()=>Foundation(x,z,qibla,3.3f*size,2.9f*size,1.9f*size,carving,tall,left,tint));
        Emir(7.4f,-18.8f,.86f,1,4.4f,true);Emir(9.0f,-9.0f,.90f,0,4.8f,false,Nilotic);Emir(21.8f,-11.4f,1.0f,2,5.0f,true);Emir(13.4f,-4.6f,.82f,1,4.2f,false,Mamluk.Lightened(.06f));Emir(-15.4f,-2.2f,.86f,1,4.5f,true,Nilotic);Emir(26.2f,-16.8f,.80f,1,4.2f,false);
        Emir(-20.6f,4.0f,.86f,2,4.6f,false);Emir(1.6f,3.0f,.84f,0,4.3f,true);
        // Inns of the wholesale trade: coffee and cloth near al-Azhar, grain and rice at the river.
        void Inn(float x,float z,float yaw,float w,float d)=>Ground(x,z,yaw,w,d,0,()=>Wakala(x,z,yaw,w,d));
        Inn(-15.8f,-20.4f,.04f,4.4f,4.2f);Inn(-3.2f,-19.8f,-.12f,4.2f,4.0f);
        Ground(-25.4f,42.0f,.42f,4.6f,4.6f,.1f,()=>Bulaq(-25.4f,42.0f,.42f-.3f),Nilotic);
        Inn(-19.4f,39.6f,.44f,4.4f,4.0f);Inn(-31.6f,43.4f,.30f,4.2f,3.8f);Inn(-13.8f,36.2f,.46f,4.2f,3.8f);
        // Old Cairo: the mosque of Amr, the Coptic fortress and the Nilometer on the tip of Rawda.
        Ground(72.6f,6.4f,qibla,6.6f,6.2f,.05f,()=>{mesh.At(Surface(72.6f,6.4f),qibla);Riwaq(6.4f,6.0f,1.0f,1.9f,.8f,new("cdb894"),Plaster,.56f);MamlukMinaret(new(-2.7f,.3f,2.6f),3.4f,.27f,Mamluk);Stamp(mask,new(72.6f,6.4f),6,2);});

        // Streets: the high street through its three gates and on to Old Cairo.
        Street(.56f,new(-66,-20),new(-50,-17.6f),new(-38,-17),new(-30.6f,-17.0f),new(-24,-16.4f),new(-16,-16.2f),new(-9,-16.4f),new(-3.4f,-15.6f),new(1.0f,-14.7f),new(6.4f,-13.6f),new(12.6f,-12.6f),new(18.4f,-11.4f)
            ,new(24.4f,-13.4f),new(31,-15.2f),new(36.6f,-12),new(43,-6),new(56,-1),new(66,1.6f),new(82,3.4f),new(104,-2),new(126,-8));
        Street(.48f,new(-60,-34),new(-42,-27),new(-30.8f,-24.6f),new(-22,-26.4f),new(-14.6f,-26.6f),new(-13.6f,-20.6f),new(-13.4f,-16.4f));
        Street(.46f,new(3.6f,-14.2f),new(6.0f,-16.4f),new(10.4f,-18.6f),new(12.2f,-21.8f),new(17.2f,-22.0f),new(22.6f,-19.8f),new(27.4f,-18.6f),new(31,-15.2f));
        Street(.44f,new(22.4f,-25.0f),new(23.2f,-22.2f),new(22.6f,-19.8f),new(23.4f,-16.6f),new(24.4f,-13.4f),new(25.2f,-8),new(26.4f,-1),new(25.4f,4),new(27.6f,11),new(34,16),new(45.6f,16));
        Street(.42f,new(-5.4f,-15.8f),new(-5.6f,-22),new(-4.4f,-27),new(-8,-36),new(-14,-47),new(-30,-62));
        // Roads from the city over the canal to the lake and to the river port.
        Vector2[][] crossing=[
            [new(-21.0f,-16.2f),new(-21.2f,-10),new(-21.6f,-6),new(-23.4f,1),new(-26.6f,9),new(-29,18),new(-28,29),new(-28.6f,37),new(-28.8f,Nile(-28.8f)-1.0f)],
            [new(-10.8f,-16.4f),new(-10.8f,-10.4f),new(-10.4f,-6),new(-8.4f,2),new(-7,9.6f),new(-7.4f,16),new(-11,24),new(-15.4f,31.6f),new(-16.4f,38),new(-16.0f,Nile(-16)-1.0f)],
            [new(1.6f,-13.6f),new(2.2f,-8.4f),new(4.0f,-3),new(4.6f,3),new(3.4f,10),new(-1,15),new(-7.4f,16)],
            [new(17.6f,-11.6f),new(17.2f,-6),new(15.8f,-1),new(15.2f,5),new(13,11),new(3.4f,10)]];
        foreach(var c in crossing){Street(.46f,c);BridgeAlong(Curve(c),.95f,Mamluk,.62f);}
        Street(.42f,new(-23.4f,1),new(-17,1.6f),new(-8.4f,2));Street(.42f,new(-26.6f,9),new(-20,13.4f),new(-12.6f,13.2f),new(-7,9.6f));
        Street(.42f,[..Enumerable.Range(0,14).Select(i=>-34+i*2.1f).Select(x=>new Vector2(x,Nile(x)-3.6f))]);
        Street(.36f,new(-28,29),new(-40,27),new(-58,24),new(-90,28),new(-126,22));Street(.36f,new(-1,15),new(10,20),new(24,21),new(34,16));
        Street(.36f,new(66,1.6f),new(68,10),new(74,13),new(84,8),new(82,3.4f));
        Street(.34f,new(-126,84),new(-80,79),new(-30,75),new(10,66),new(40,62),new(78,64),new(120,56));Street(.34f,new(40,62),new(58,86),new(90,118),new(120,136));

        // Walls of Badr al-Jamali and Saladin on the north and east, those of the citadel with their round towers.
        var old=new Color("bda67e");
        Curtain(Curve([new(-30.4f,-9.6f),new(-30.6f,-14.4f),new(-30.8f,-20),new(-31.0f,-27.0f),new(-24,-28.4f),new(-14,-29.2f),new(-4,-28.8f),new(4.4f,-26.6f),new(9.4f,-25.4f)]),1.9f,.56f,old,false,8,.66f);
        Curtain(Curve([new(13.6f,-26.4f),new(17.6f,-23.9f),new(23.2f,-22.2f),new(27.6f,-21.6f),new(30.4f,-24.2f),new(29.4f,-28.4f),new(26.6f,-32),new(23.8f,-36.2f),new(19.4f,-39.0f),new(14.6f,-37.6f),new(12.4f,-32.6f),new(13.0f,-28.4f),new(14.0f,-26.4f)]),1.8f,.70f,old,false,7,.80f,false,rise:1.16f);
        foreach(var w in works)w();
        // Houses, stores and barracks on the citadel.
        var town=new Fabric(Style.Cairene,new(1.3f,2.1f),new(1.4f,2.1f),new(0,.10f));
        for(int i=0;i<500;i++){float x=R(12,31),z=R(-39,-21),a=-.62f+R(-.1f,.1f),b=R(1.2f,1.9f),d=R(1.2f,1.7f);if(!Geometry2D.IsPointInPolygon(new(x,z),[new(14,-26),new(22,-22),new(29,-24),new(28,-29),new(23,-36),new(15,-37),new(13,-31)])||!Fits(x,z,a,b,d))continue;Claim(x,z,a,b,d);Home(Style.Cairene,x,z,a,b-.05f,d,R(-.3f,.6f));}

        // The aqueduct lifts water from its intake by the river to the foot of the citadel.
        Vector2[] duct=[new(47.2f,15.0f),new(50.4f,6),new(51.0f,-2),new(48.6f,-10.4f),new(41.6f,-16.4f),new(32.2f,-22.8f)];
        for(int i=1;i<duct.Length;i++)Arches(duct[i-1],duct[i],4.9f,.46f,Mamluk.Darkened(.03f));
        Claim(46.8f,16.2f,.3f,3.0f,3.0f);mesh.At(Surface(46.8f,16.2f),.3f);mesh.Lathe(new(0,-1.6f,0),Mamluk,Rubble,6,new(1.62f,0),new(1.45f,2.2f),new(1.40f,6.4f),new(1.52f,6.5f),new(1.52f,6.7f),new(1.3f,6.7f),new(.01f,6.5f));
        for(int k=0;k<6;k++){mesh.At(Surface(46.8f,16.2f),.3f+Tau*(k+.5f)/6);var face=new Shell(0,0,2.62f,2.62f);Ogive(face,0,0,1.5f,.80f,2.5f,Mamluk.Darkened(.30f),.03f,Mamluk.Lightened(.05f));Pane(face,0,0,2.3f,.16f,.34f,.05f,1,Mamluk);Crest(face with{W=1.4f},0,5.05f,.2f,Mamluk);}

        // The river port: stairs, stages and heaps of grain.
        foreach(float x in new[]{-32.4f,-23.0f,-12.6f})Ghat(Nile,x,1.9f);foreach(float x in new[]{-35.2f,-20.2f,-9.4f})Wharf(x,R(2.0f,2.8f),Nile(x)-.55f);
        Quayside(Nile,-37,-6,-1,34,3,false,14,8,0,1,2,3,4);
        for(int i=0;i<240;i++){float x=R(-37,-6),z=Nile(x)-R(.3f,2.6f);if(Free(new(x,z),.14f,.05f)&&DryLand(x,z)>-.2f)Person(x,z);}
        foreach(float x in new[]{-58f,-46,-2,8,62})for(int k=0;k<6;k++){float z=Nile(x)-1.3f-k*.4f;if(!Fits(x,z,0,2.4f,2.0f,.1f))continue;Claim(x,z,0,2.4f,2.0f);Sakia(x,z,PI/2+R(-.3f,.3f));break;}
        SetAside();

        // Domes of the dead: Qaitbay, Barquq and Barsbay in the desert east of the wall, the emirs south of the citadel.
        Claim(-11,-43.4f,qibla,5.0f,4.6f);Foundation(-11,-43.4f,qibla,4.0f,3.4f,2.2f,2,6.0f,true,Nilotic);
        Claim(-24,-45.4f,qibla,6.4f,6.4f);mesh.At(Surface(-24,-45.4f),qibla);Riwaq(6.0f,5.6f,1.6f,1.8f,.9f,Mamluk,Masonry,.60f);foreach(int q in new[]{-1,1}){DomedCube(q*2.1f,-1.95f,1.7f,2.1f,Mamluk.Lightened(.03f),2);MamlukMinaret(new(q*2.5f,.5f,2.3f),4.7f,.32f,Mamluk.Lightened(.05f));}Stamp(mask,new(-24,-45.4f),6,2);
        for(int i=0,done=0;i<900&&done<44;i++)
        {
            bool south=i%3==0;float x=south?R(32,62):R(-44,6),z=south?R(-24,-8):R(-60,-32),w=R(.85f,1.45f);
            if(!Fits(x,z,qibla,w*2.3f,w*2.3f,.6f)||Steepness(x,z)>.5f)continue;Mausoleum(x,z,qibla+R(-.12f,.12f),w,R()<.5f?Mamluk.Darkened(R(0,.08f)):Nilotic.Darkened(R(0,.10f)),random.Next(3),R()<.6f);done++;
        }
        for(int i=0;i<900;i++){bool south=i%3==0;float x=south?R(34,60):R(-46,4),z=south?R(-22,-8):R(-62,-32);if(!Fits(x,z,0,.4f,.4f))continue;Claim(x,z,0,.4f,.4f);mesh.At(Surface(x,z),qibla+PI/2+R(-.2f,.2f));mesh.Box(0,-.06f,0,.13f,.15f,.34f,Dust.Lightened(R(0,.25f)));if(R()<.6f)mesh.Box(0,.06f,-.14f,.07f,R(.12f,.24f),.04f,Marble.Darkened(.1f));}

        foreach(var (x,z) in new[]{(-20f,-24f),(-1.4f,-23.6f),(8.4f,-22.4f),(12.2f,-9f),(20.6f,-1.4f),(-26f,-4.4f),(-3f,-1.6f),(-24.4f,12f),(9f,8f),(-34f,39f),(-12f,31.6f),(80f,12f)})
            if(Settle(x,z,qibla,2.0f,1.8f)is Vector2 m){Claim(m.X,m.Y,qibla,2.1f,1.9f);mesh.At(Surface(m.X,m.Y),qibla);float h=R(1.0f,1.3f);var s=Pick(Muqattam,.05f);DomedCube(.35f,0,1.15f,h,s,random.Next(3));MamlukMinaret(new(-.62f,0,.2f),R(3.0f,3.8f),.21f,s.Lightened(.04f));Stamp(mask,m,2.4f,2);}

        // Dense lanes in the old city, looser ones west of the canal.
        foreach(var (line,half) in streets.ToArray())Frontage(line,half,town,Cairenes);
        foreach(var (x,z,rx,rz,a,f) in new[]{(-24f,-15f,6f,3f,0f,1f),(-19f,-24.4f,5f,4f,.05f,1f),(-15f,-11f,8f,4f,0f,1f),(-3f,-23.6f,6f,4f,.05f,1f),(-26f,-9.6f,4f,2.4f,0f,1f),(-8f,-9f,6f,2.6f,.05f,1f),(5f,-20f,6f,5f,.15f,1f),(7f,-9f,6f,5f,.1f,1f),(12f,-6f,5f,4f,.1f,1f),(12f,-15f,5f,4f,.15f,1f),(21f,-14f,4f,3f,.1f,1f),(29f,-1f,6f,4f,.1f,.95f),(33f,-13f,3f,4f,.2f,.95f),(18f,0f,5f,3f,.1f,.95f)})
            Quarter(new(x,z),new(rx,rz),a,3.6f,5.8f,town,f,.27f);
        foreach(var (x,z,rx,rz,a,f) in new[]{(-22f,0f,7f,4f,.05f,.9f),(-12f,-2f,8f,3f,.05f,.95f),(0f,1f,6f,5f,.1f,.9f),(9f,4f,5f,5f,.15f,.85f),(-25f,8f,4f,5f,.1f,.8f),(-4f,9f,4f,4f,.1f,.8f),(-15f,14f,8f,3f,0f,.75f),(-27f,39f,6f,5f,.35f,1f),(-15f,34f,6f,5f,.42f,1f),(-21f,37f,7f,6f,.40f,1f),(74f,10f,8f,5f,-.1f,.8f),(82f,6f,6f,4f,-.1f,.75f)})
            Quarter(new(x,z),new(rx,rz),a,4.0f,6.6f,town,f,.30f);
        for(int i=0;i<3600;i++)
        {
            float x=R(-34,36),z=R(-28,45),a=R(-.25f,.25f),b=R(1.1f,1.8f),d=R(1.1f,1.8f);
            if(z>24)a+=.42f;if(R()>Cairenes(new(x,z))*.9f||z>24&&z>Nile(x)-2.8f||!Fits(x,z,a,b+.06f,d+.06f,.9f))continue;
            Claim(x,z,a,b,d);Home(Style.Cairene,x,z,a,b,d,R(-.3f,.7f));
        }
        // Villages of mud brick on the west bank and among the fields.
        foreach(var (cx,cz,n) in new[]{(-44f,73f,26),(82f,46f,24),(-70f,14f,18),(-96f,46f,20),(18f,72f,18),(-8f,96f,18),(118f,92f,20),(44f,14f,0),(-54f,-6f,14)})
            for(int i=0;i<n*6;i++){var p=new Vector2(cx,cz)+Vector2.FromAngle(R(0,Tau))*4.6f*Sqrt(R());float a=R(-.3f,.3f),b=R(1.1f,1.7f),d=R(1.1f,1.6f);if(!Fits(p.X,p.Y,a,b,d,.6f))continue;Claim(p.X,p.Y,a,b+.2f,d+.2f);Home(Style.Cairene,p.X,p.Y,a,b,d,-1);}
        LayGreat();LayEdge(new(-4,4),new(36,30),1.8f);

        // Lakes ringed with trees; sycamore figs, acacias and dates in every court that has water.
        TreeKind Shady(float k)=>k<.50f?Palm:k<.74f?Spreading:k<.90f?Orchard:Cypress;
        void Shade_(float x,float z){float k=R();if(R()<Arid(x,z)*.7f)return;Plant(Shady(k),x,z,k<.50f?R(1.5f,2.5f):R(1.0f,1.9f));}
        foreach(var c in new[]{new Vector2(-14.6f,7.6f),new(21.6f,-5.6f),new(9.5f,13.5f)})Gardens(c,new(8.4f,6.4f),420,Shade_,.45f);
        Gardens(new(-6,4),new(26,13),1000,Shade_);Gardens(new(2,-16),new(32,11),620,Shade_);Gardens(new(-20,38),new(17,8),520,Shade_);
        float Town(Vector2 p)=>Max(Cairenes(p),new Vector2(p.X-21,p.Y+30).Length()<9?.9f:0);
        Color[] crops=[new("5f8a3a"),new("6f9a42"),new("7ea64a"),new("4f7a34"),new("8fae52"),new("a8b05a"),new("c2b264"),new("5a7f3c")];
        // Clover, wheat, sugar cane and flax on the black land of both banks.
        Farmland(new(-126,-4),new(34,-2),new(2,50),9,13,crops);Farmland(new(-90,0),new(28,-1),new(1,46),8,13,crops);Farmland(new(-60,2),new(24,2),new(2,42),7,12,crops);
        Farmland(new(-24,17),new(18,3),new(-2,14),6,5,crops);Farmland(new(-4,17),new(22,4),new(-1,13),7,5,crops);Farmland(new(20,8),new(20,2),new(-1,14),6,5,crops);Farmland(new(54,6),new(11,0),new(0,8),4,3,crops);
        Farmland(new(-126,76),new(60,-3),new(2,46),14,11,crops);Farmland(new(-64,72),new(62,-10),new(4,50),15,12,crops);Farmland(new(2,62),new(58,-6),new(6,56),14,13,crops);Farmland(new(64,50),new(60,-14),new(8,56),13,12,crops);Farmland(new(84,14),new(40,-6),new(2,12),8,4,crops);
        // Palm groves.
        foreach(var c in new Vector3[]{new(-38,34,5),new(-52,38,6),new(-70,50,6),new(-88,46,7),new(-2,28,4),new(12,28,4),new(30,24,4),new(60,30,5),new(46,31,3.4f),new(-36,16,4),new(-46,6,5),new(-30,70,6),new(-62,76,6),new(8,58,5),new(30,54,5),new(56,56,6),new(90,40,7),new(-90,80,7),new(26,84,7),new(-20,92,7),new(70,84,7),new(94,8,5),new(-100,8,7)})
            Woodland(new(c.X,c.Y),c.Z*.8f,1.5f,(k,y)=>k<.86f?Palm:k<.95f?Spreading:Thicket,1.5f,2.6f);
        for(int i=0;i<1300;i++){float x=R(-125,125),z=R(-14,124);if(Arid(x,z)>.3f||Town(new(x,z))>.3f||!Fits(x,z,0,.4f,.4f,.3f))continue;Claim(x,z,0,.4f,.4f);Plant(R()<.80f?Palm:R()<.7f?Spreading:Scrub,x,z,R(1.3f,2.5f));}
        Avenues(2.2f,k=>k<.62f?Palm:k<.9f?Spreading:Orchard);Kitchen(520,Town);
        Crags(3600,.62f);
        Herds(10,Town,Sheep);Herds(4,Town,Cow,5,10);Traffic(26);
        Caravan(0,2,16);Caravan(0,16,14);Caravan(1,4,14);for(int i=0;i<streets.Count;i++)if(streets[i].Line[^1].X>100&&streets[i].Line[0].X<66)Caravan(i,30,12);
        Meadow(.26f,.30f,.06f,Town,.5f);
        Crowd(1.0f);
        // Pilgrims, horsemen and the bazaar on the parade ground below the citadel.
        for(int i=0;i<160;i++){float x=R(20,30),z=R(-21,-15.6f);if(Free(new(x,z),.14f,.05f))Person(x,z);}
        Pyramid(172,150,.26f,8.6f,11.0f,false);Pyramid(199,170,.26f,8.1f,10.7f,true);Pyramid(225,184,.26f,4.2f,5.2f,false);foreach(int k in new[]{0,1,2})Pyramid(160.5f+k*.8f,146+k*4.4f,.26f,1.7f,1.9f,false);foreach(int k in new[]{0,1,2})Pyramid(222+k*4.2f,193.5f+k*.6f,.26f,1.5f,1.8f,false);
        Sphinx(176,176,-2.6f);
        if(Settle(8.6f,40.2f,0,1.9f,1.9f)is Vector2 gauge){Claim(gauge.X,gauge.Y,0,2,2);Nilometer(gauge.X,gauge.Y);}
    }
}
