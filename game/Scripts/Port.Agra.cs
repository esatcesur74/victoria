using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Agra in 1600, seen from the east bank of the Yamuna: Akbar's red fort in the bend, the houses of his officers along the water,
// the horse market and the bazaars behind, and Babur's gardens on the near bank. There is no Taj yet, and no city wall.
// River and sites are measured; the fort is drawn larger than it is so that it can be read from above.
internal sealed partial class Port
{
    // Waterlines: the town's bank on the west and the bank of the gardens on the east.
    private float Yamuna(float x){float z=x<-6?Mathf.Lerp(8,26,Mathf.Clamp((-6-x)/25,0,1))-3:Mathf.Lerp(6,40,Mathf.Clamp((x+6)/56,0,1))-5;for(;z<100;z+=.15f)if(Inland(x,z)<.05f&&Inland(x,z+1.5f)<-.5f)return z;return 100;}
    private float GardenBank(float x){float z=Yamuna(x)+3;for(;z<110;z+=.15f)if(Inland(x,z)>.05f)return z;return 110;}

    private static float Agrans(Vector2 p)
    {
        float Oval(float x,float z,float rx,float rz,float turn=0){var q=(p-new Vector2(x,z)).Rotated(-turn);return 1-Mathf.SmoothStep(.70f,1.06f,new Vector2(q.X/rx,q.Y/rz).Length());}
        float town=Max(Oval(19,-14,25,16,.12f),Max(.96f*Oval(23,3,17,8,.42f),.90f*Oval(4,-25,14,11)));
        town=Max(town,Max(.82f*Oval(42,-22,15,12,-.4f),.80f*Oval(-23,-9,11,9,-.2f)));
        town=Max(town,Max(.74f*Oval(-39,24,7,13,.1f),.72f*Oval(54,24,12,7,.75f)));
        return Max(town,Max(.78f*Oval(4,28,10,4.6f,.12f),Max(.55f*Oval(58,-42,8,6),.52f*Oval(-34,-24,8,6))));
    }

    private void Agra()
    {
        var works=new List<Action>();
        void Ground(float x,float z,float yaw,float w,float d,float lift,Action build){Shelf(x,z,yaw,w,d,lift,1.3f);Claim(x,z,yaw,w+.24f,d+.24f);works.Add(build);}
        // The fort stands on ground made level for it.
        Shelf(-4.8f,-1.2f,0,20,14,1.0f-Measured(-4.8f,-1.2f),3.2f);Shelf(-4.9f,-1.2f,0,14.0f,9.0f,FortLevel-.06f-Measured(-4.9f,-1.2f),1.3f);
        // Mosques of the quarters, turned to the west; temples of the traders; the church of the fathers.
        void Mosque(float x,float z,float s)=>Ground(x,z,-.31f,6.6f*s,6.6f*s,.10f,()=>MughalMosque(x,z,-.31f,s));
        Mosque(15.4f,-16.6f,.92f);Mosque(33.0f,-8.6f,.72f);Mosque(4.6f,-23.4f,.70f);Mosque(-24.4f,-10.4f,.70f);Mosque(41.6f,-25.0f,.66f);Mosque(6.4f,29.4f,.56f);
        Ground(28.4f,-22.6f,.05f,4.8f,4.6f,.10f,()=>JesuitChurch(27.8f,-22.6f,.05f));
        // Inns of the merchants near the bazaars and at the ferry.
        void Serai(float x,float z,float yaw,float w,float d,int floors)=>Ground(x,z,yaw,w+.4f,d+.4f,.06f,()=>Factory(x,z,yaw,w,d,floors));
        Serai(22.6f,-13.4f,.06f,5.6f,5.0f,2);Serai(39.6f,-14.6f,-.1f,5.4f,4.8f,1);Serai(-3.4f,27.4f,.05f,5.4f,4.8f,1);Serai(-20.6f,-18.6f,.1f,5.2f,4.8f,1);
        // Tombs of the lords of Delhi on the roads out of town.
        foreach(var (x,z,k,c) in new[]{(-30f,-16f,1.0f,"a86a50"),(18f,-34f,1.05f,"b7a07c"),(50f,-34f,.9f,"a86a50"),(-46f,12f,.95f,"b7a07c"),(64f,18f,.9f,"a86a50"),(-12f,-34f,.85f,"b7a07c")})Ground(x,z,0,4.4f*k,4.4f*k,.12f,()=>LodiTomb(x,z,k,new(c)));
        // Gardens over the river, laid out by Babur and his daughter, and one by the raja of Amber on the town's bank.
        Charbagh(-13.6f,33.4f,.0f,12.4f,11.0f,0);Charbagh(17.4f,42.6f,-.10f,12.0f,10.6f,1);Charbagh(-40.6f,40.4f,.02f,8.8f,10.0f,0);Charbagh(1.6f,54.4f,.06f,12.0f,11.4f,1);Charbagh(-18.6f,55.6f,-.04f,11.4f,11.0f,0);Charbagh(41.4f,66.4f,-.35f,12.6f,10.4f,0);

        // Roads: to Sikandra and Delhi, to Fatehpur, to Gwalior, down the river, and from the ferry into the Doab.
        Street(1.9f,new(-3.4f,-13.6f),new(1,-13.4f),new(6.2f,-12.6f));
        Vector2[] delhi=[new(2.5f,-10.6f),new(6.4f,-10.4f),new(13.9f,-10.0f),new(22,-9.6f),new(30,-14.4f),new(37,-19.4f),new(44.5f,-25.3f),new(51,-34.6f),new(56.9f,-41.9f),new(72,-56),new(96,-76),new(126,-96)];Street(.50f,delhi);
        Street(.44f,new(2.4f,-15.4f),new(5.6f,-19.4f),new(8.8f,-24.6f),new(8.4f,-31),new(5,-42),new(-2,-62),new(-6,-90),new(-4,-126));
        Vector2[] gwalior=[new(-3.4f,-13.6f),new(-9,-12.4f),new(-16.6f,-9.0f),new(-22,-14.0f),new(-28,-19.6f),new(-38,-26),new(-56,-34),new(-86,-44),new(-126,-52)];Street(.46f,gwalior);
        Street(.42f,new(-16.6f,-9.0f),new(-20.2f,-3),new(-23.4f,4),new(-28.4f,11.4f),new(-34.6f,18),new(-38.4f,26),new(-46.6f,33),new(-49,44),new(-52,58),new(-60,80),new(-70,126));
        // The lane behind the riverside houses.
        Street(.42f,new(7.6f,-9.8f),new(9.2f,-4),new(12.6f,1.6f),new(18.4f,5.2f),new(25,9.0f),new(31.4f,14.6f),new(37.6f,21.6f),new(43.4f,28.4f),new(50,35),new(60,42.6f),new(76,49.4f),new(98,57),new(126,62));
        Street(.40f,new(13.9f,-10),new(14.8f,-3.6f),new(18.4f,5.2f));Street(.38f,new(22,-9.6f),new(24,-2),new(27.6f,4),new(31.4f,14.6f));Street(.38f,new(30,-14.4f),new(34.6f,-4),new(38.4f,6),new(43,17),new(43.4f,28.4f));Street(.36f,new(44.5f,-25.3f),new(47.6f,-12),new(50.6f,2),new(56,18),new(60,42.6f));
        Street(.38f,new(8.8f,-24.6f),new(16.6f,-24.0f),new(24.6f,-25.4f),new(33,-24.4f),new(44.5f,-25.3f));Street(.36f,new(18.4f,-9.8f),new(19.0f,-17),new(18.2f,-24));Street(.36f,new(5.6f,-19.4f),new(12,-20.6f),new(19,-20.0f),new(30,-18.4f),new(36,-18.8f));Street(.36f,new(8.4f,-31),new(20,-30.6f),new(34,-33),new(51,-34.6f));Street(.34f,new(-22,-14),new(-14,-19),new(-4,-22),new(5.6f,-19.4f));
        // East bank: the ferry stage, the customs street and the ways to Kol and Jaunpur.
        float landing=GardenBank(2.6f);Street(.50f,new(2.6f,landing+.6f),new(2.4f,25),new(1.6f,31.6f),new(-4.6f,41),new(-8,48),new(-9.4f,62),new(-12,80),new(-20,126));
        Street(.42f,new(-26,24+16),new(-22.4f,41.6f),new(-14,41.6f),new(-4.6f,41),new(6,36.6f),new(14,34.6f),new(24,37.4f),new(27.4f,46),new(31,57),new(36,74),new(50,92),new(70,126));Street(.40f,new(1.6f,31.6f),new(8,33.6f),new(14,34.6f));Street(.36f,new(-9.4f,62),new(10,63.4f),new(31,57));

        RedFort();
        // Bare sand under the river wall.
        for(float x=-17;x<7;x+=1.2f)Claim(x,(Yamuna(x)+7.6f)/2,0,1.3f,Max(.4f,Yamuna(x)-7.4f),Way);
        // Nothing grows against the walls.
        foreach(var p in Offset(Curve(FortLine),1.9f))Claim(p.X,p.Y,0,1.5f,1.5f,Way);
        foreach(var w in works)w();
        // Houses of the grandees stand side by side down the bank as far as the turn of the river.
        int nth=0;foreach(var (x,w) in new[]{(11.0f,5.6f),(17.2f,6.0f),(23.6f,5.6f),(29.4f,5.2f),(34.8f,5.0f),(40.2f,5.0f),(46.0f,5.2f),(52.6f,5.4f),(60.4f,5.6f)})RiverPalace(x,w,nth++%3);
        Quayside(Yamuna,7.0f,60,-1,10,0,false,0,0,1,2,3,0);Quayside(GardenBank,-4,12,1,16,0,false,0,0,1,2,2,3,0);Quayside(Yamuna,-30,-18,-1,7,0,false,0,2,3,1);
        SetAside();
        // Seats of officers away from the water.
        void Seat(float x,float z,float yaw,float w,float d){Vector2? at=Fits(x,z,yaw,w,d,.2f)?new(x,z):Settle(x,z,yaw,w,d);if(at is not Vector2 p||p.DistanceTo(new(x,z))>5)return;Claim(p.X,p.Y,yaw,w+.1f,d+.1f);Home(Style.Hindustani,p.X,p.Y,yaw,w,d,2);}
        foreach(var (x,z,a,w,d) in new[]{(12.0f,-6.0f,PI,3.8f,4.0f),(26.6f,-5.6f,0f,4.0f,4.2f),(20.0f,-1.0f,PI,3.6f,3.8f),(37.4f,.4f,.2f,3.8f,4.0f),(11.6f,-27.6f,0f,3.8f,4.0f),(-1.6f,-27.0f,.1f,4.0f,4.2f),(24.0f,-28.4f,0f,3.8f,3.8f),(-27.4f,-5.6f,.3f,3.8f,4.0f),(-19.4f,-24.2f,0f,3.6f,3.8f),(-36.4f,14.0f,.3f,4.0f,4.2f),(-45.0f,24.0f,0f,3.8f,4.0f),(45.4f,8.6f,-.4f,3.8f,4.0f),(53.6f,31.4f,-.6f,3.6f,3.8f),(48.0f,-18.4f,0f,3.8f,3.8f),(10.4f,-16.4f,0f,3.6f,3.6f),(35.6f,-29.0f,0f,3.8f,3.8f)})Seat(x,z,a,w,d);
        foreach(var (x,z,k,c) in new[]{(24.6f,-18.2f,1.0f,"c08e6a"),(10.6f,-2.0f,.86f,"e9e2d4"),(-14.0f,-15.4f,.90f,"b37f60"),(46.4f,-6.0f,.92f,"e9e2d4"),(13.4f,30.4f,.80f,"cdb088"),(-30.6f,2.6f,.84f,"c08e6a")})if(Settle(x,z,0,3.6f*k,4.6f*k)is Vector2 t)Temple(t.X,t.Y,k,new(c));
        // Dyers and workshops of the emperor's stores.
        for(int i=0,done=0;i<160&&done<9;i++){float x=R(6,50),z=R(-30,20);if(Agrans(new(x,z))>.4f&&DyeYard(x,z,R(-.2f,.2f)))done++;}
        foreach(var (x,z,a) in new[]{(17.8f,-28.0f,0f),(30.4f,-28.6f,0f),(29.0f,-1.6f,.3f),(41.0f,-9.6f,0f),(-26.0f,-25.0f,.4f),(3.0f,-33.0f,0f),(36.8f,10.6f,.5f)})if(Settle(x,z,a,3.4f,2.5f)is Vector2 p&&p.DistanceTo(new(x,z))<5){Claim(p.X,p.Y,a,3.5f,2.6f);Home(Style.Hindustani,p.X,p.Y,a,3.4f,2.5f,3);}

        // Bazaars wall to wall along the great streets, lanes of courts and terraces behind, thatch at the edges.
        var shops=new Fabric(Style.Hindustani,new(1.2f,2.2f),new(1.4f,2.1f),new(0,.05f),.05f,true);var lots=new Fabric(Style.Hindustani,new(1.3f,2.7f),new(1.4f,2.6f),new(0,.14f),.08f,true);var loose=new Fabric(Style.Hindustani,new(1.2f,1.9f),new(1.2f,1.8f),new(.1f,.6f),.12f);
        foreach(var (line,half) in streets.ToArray()){Frontage(line,half,half>.41f?shops:lots,Agrans);Frontage(line,half,lots,Agrans);}
        foreach(var (x,z,rx,rz,a,f) in new[]{(16f,-14f,11f,8f,.05f,1f),(27f,-9f,9f,9f,.1f,1f),(36f,-13f,9f,9f,-.1f,.95f),(18f,-1f,8f,6f,.4f,1f),(30f,6f,9f,7f,.6f,.95f),(12f,-24f,10f,7f,.05f,.95f),(26f,-23f,10f,7f,0f,.95f),(0f,-24f,9f,8f,.1f,.9f),(-20f,-10f,8f,8f,-.2f,.85f),(43f,-22f,10f,10f,-.3f,.85f),(41f,16f,7f,8f,.6f,.85f),(-39f,23f,6f,11f,.1f,.75f),(54f,25f,11f,6f,.75f,.75f),(4f,28f,9f,4.4f,.1f,.8f)})
            Quarter(new(x,z),new(rx,rz),a,3.55f,4.6f,R()<.7f?lots:shops,Min(1,f*1.1f),.22f);
        for(int i=0;i<9500;i++)
        {
            float x=R(-50,68),z=R(-52,46),a=(R()<.5f?0:PI/2)+R(-.3f,.3f),town=Agrans(new(x,z));bool wide=R()<.3f;float b=wide?R(1.7f,2.5f):R(.95f,1.6f),d=wide?R(1.6f,2.3f):R(.95f,1.5f);
            if(R()>town*.95f||!Fits(x,z,a,b+.03f,d+.03f,.6f))continue;Claim(x,z,a,b,d);Home(Style.Hindustani,x,z,a,b,d,town>.8f?R(0,.6f):R(-1.0f,.1f)*(1.3f-town));
        }
        // Villages of the plain, mud and grass under neem and mango.
        foreach(var (cx,cz,n) in new[]{(-64f,-20f,10),(-52f,-48f,9),(-22f,-46f,10),(20f,-50f,10),(40f,-58f,9),(76f,-34f,10),(70f,0f,9),(88f,30f,9),(-68f,24f,10),(-78f,52f,9),(-34f,74f,9),(14f,76f,10),(50f,82f,9),(-6f,72f,8),(28f,30f,7),(82f,70f,9),(-92f,-14f,9),(8f,-78f,9),(-46f,-76f,9),(92f,-60f,9)})
            for(int i=0;i<n*4;i++){var p=new Vector2(cx,cz)+Vector2.FromAngle(R(0,Tau))*5.6f*Sqrt(R());float a=R(-.7f,.7f)+(R()<.4f?PI/2:0);bool farm=i%3==0;float b=farm?R(2.0f,2.7f):R(1.1f,1.6f),d=farm?R(1.8f,2.4f):R(1.0f,1.4f);if(!Fits(p.X,p.Y,a,b+.3f,d+.3f,.5f))continue;Claim(p.X,p.Y,a,b+.2f,d+.2f);Home(Style.Hindustani,p.X,p.Y,a,b,d,farm?-1:-.9f);}
        LayGreat();LayEdge(new(17,-12),new(34,22),1.8f);

        // On the river: salt and grain boats at both banks, the ferry with its passengers.
        foreach(var (x,q,l) in new[]{(8.2f,1,0),(14.2f,1,1),(20.4f,1,2),(26.6f,1,0),(32.2f,1,1),(37.6f,1,2),(43.4f,1,1),(49.6f,1,0),(-20f,1,1),(-24f,1,0),(-3f,-1,1),(.2f,-1,2),(5.4f,-1,0),(8.6f,-1,1),(11.8f,-1,2),(16f,-1,1),(24f,-1,0),(-12f,-1,1)}){float a=q>0?Yamuna(x)+1.15f:GardenBank(x)-1.0f,s=q>0?Yamuna(x+1)-Yamuna(x-1):GardenBank(x+1)-GardenBank(x-1);Patela(x,a,Atan2(-s,2)+R(-.08f,.08f),l,.95f);}
        foreach(var (x,z,a,l) in new[]{(1.4f,14.2f,1.4f,1),(4.2f,16.4f,1.7f,2),(-9.0f,13.4f,.1f,0),(17.0f,19.6f,-.4f,1),(30.6f,32.4f,-.75f,0),(-24.6f,27.0f,1.2f,2),(46.4f,48.8f,-.7f,1),(-27.8f,46.0f,1.5f,0),(66.0f,63.4f,-.4f,2)})if(Inland(x,z)<-.4f)Patela(x,z,a,l,1.05f);
        // Behind the gate the horse market; under the walls elephants are set against each other on the sand.
        HorseFair(-1.6f,-13.4f,5.0f,2.4f,22);HorseFair(5.2f,-12.9f,3.4f,2.2f,10);
        foreach(var (x,z,a,h) in new[]{(2.6f,-12.0f,2.4f,true),(3.4f,-14.4f,.4f,true),(-5.0f,-12.2f,.2f,false),(7.6f,-8.6f,1.6f,true),(-15.4f,-10.6f,.9f,true)})if(Free(new(x,z),.5f,.1f))Elephant(new(x,z),a,h);
        float sand=Yamuna(-12.8f)-1.35f;{Elephant(new(-13.55f,sand),0,false);Elephant(new(-12.05f,sand),PI,false);}for(int i=0;i<60;i++){float a=R(0,Tau),r=R(1.3f,2.8f);var p=new Vector2(-12.8f+1.3f*r*Cos(a),sand+.55f*r*Sin(a));if(Free(p,.12f,.05f))Person(p.X,p.Y);}
        foreach(var (x,z,r) in new[]{(-37f,-8f,2.3f),(-31.6f,-10.8f,1.9f),(-41.6f,-13f,1.9f),(-38.4f,-1.6f,1.8f)})if(Settle(x,z,0,2*r,2*r)is Vector2 c){Claim(c.X,c.Y,0,2*r,2*r);Camp(c.X,c.Y,r);}
        for(int i=0;i<30;i++){float x=R(-3.4f,7),z=R(-15,-11.2f);if(!Fits(x,z,0,.9f,.8f,.1f)&&!Free(new(x,z),.5f,.1f))continue;if(R()<.5f){mesh.At(Surface(x,z),R(-.15f,.15f));Stall(.96f,.80f,R(.44f,.49f),R(.54f,.60f),Cottons);}Person(x+R(-.3f,.3f),z+.5f);}
        foreach(var (x,z,a) in new[]{(-1f,-15.4f,.3f),(9.0f,32.0f,1.2f),(3.4f,26.4f,2.0f),(33f,-17f,.8f)})for(int k=0;k<4;k++){var p=new Vector2(x+k*.95f*Cos(a),z-k*.95f*Sin(a));if(Free(p,.3f,.1f))Camel(p,a);}

        TreeKind Doab(float k)=>k<.30f?Mango:k<.50f?OakB:k<.62f?Spreading:k<.72f?Banyan:k<.82f?Palm:k<.92f?Scrub:Orchard;float Town(Vector2 p)=>Agrans(p);
        void Shade(float x,float z){float k=R();Plant(k<.34f?Mango:k<.58f?OakB:k<.74f?Palm:k<.86f?Orchard:Spreading,x,z,k is >.58f and <.74f?R(1.8f,2.6f):R(1.1f,1.9f));}
        Gardens(new(18,-10),new(36,26),1150,Shade,.40f);Gardens(new(-26,-6),new(16,16),300,Shade,.40f);Gardens(new(4,30),new(16,9),260,Shade,.38f);Gardens(new(-42,28),new(12,18),320,Shade,.40f);
        for(float x=-32;x<74;x+=1.0f)foreach(int q in new[]{-1,1}){if(R()<.52f)continue;float z=q<0?Yamuna(x)-R(.7f,1.8f):GardenBank(x)+R(.7f,2.2f);if(Free(new(x,z),.34f,.05f))Plant(R()<.4f?OakB:R()<.5f?Palm:Scrub,x,z,R(1.2f,2.1f));}
        // Wheat, mustard in flower, indigo, cotton and stubble, drawn in small squares round the wells.
        Color[] crops=[new("b9a45c"),new("8f9a48"),new("c4a63e"),new("5f7f45"),new("7d9244"),new("a88f5e"),new("4f6e4c"),new("a5945c"),new("93a052")];
        for(int i=0,done=0;i<240&&done<34;i++){float x=R(-90,96),z=R(-84,88);if(Agrans(new(x,z))>.02f||!Fits(x,z,0,3.4f,3.4f,.6f))continue;Claim(x,z,0,3.0f,3.2f);OxWell(x,z,R(0,Tau));done++;}
        Farmland(new(-126,-66),new(100,2),new(-2,42),20,9,crops);Farmland(new(-26,-92),new(98,-4),new(2,42),18,9,crops);Farmland(new(-124,-22),new(82,4),new(0,40),16,9,crops);Farmland(new(56,-32),new(70,2),new(-2,44),14,10,crops);Farmland(new(-122,22),new(74,2),new(4,48),15,10,crops);Farmland(new(62,14),new(62,8),new(-2,30),12,7,crops);
        Farmland(new(-26,44),new(66,2),new(0,44),14,9,crops);Farmland(new(10,24),new(18,10),new(-2,12),5,3,crops);Farmland(new(40,70),new(84,2),new(0,48),15,8,crops);Farmland(new(-60,88),new(100,2),new(0,34),16,6,crops);Farmland(new(-26,34),new(8,2),new(2,16),3,4,crops);
        foreach(var c in new Vector3[]{new(-58,-8,6),new(-44,-38,6),new(-8,-44,6),new(32,-44,6),new(66,-26,6),new(80,-14,6),new(74,16,5),new(-60,38,6),new(-70,6,6),new(30,50,5),new(10,66,5),new(-32,64,6),new(26,68,5),new(62,76,7),new(-84,-34,8),new(-30,-66,8),new(24,-68,8),new(66,-70,9),new(98,-30,8),new(-96,30,8),new(-86,74,8),new(-6,90,8),new(98,50,7)})Woodland(new(c.X,c.Y),c.Z,1.5f,(k,y)=>Doab(k*.86f),1.3f,2.5f);
        Scatter(4200,new(-124,-122,248,244),.30f,(k,y)=>k<.30f?Scrub:k<.40f?Bramble:Doab((k-.4f)/.6f),Town,1.0f,2.0f);
        Avenues(1.8f,k=>k<.45f?OakB:k<.8f?Mango:Banyan);Kitchen(520,Town);Herds(16,Town,Cow,5,12);Herds(6,Town,Sheep,8,18);Traffic(34);
        Meadow(.34f,.32f,.16f,Town,1.0f);
        Crowd(1.0f);
        void Throng(int n,float x0,float x1,float z0,float z1){for(int i=0;i<n;i++){float x=R(x0,x1),z=R(z0,z1);if(Free(new(x,z),.13f,.05f))Person(x,z);}}
        Throng(170,-4.6f,8.0f,-15.4f,-11.4f);Throng(120,1.0f,5.4f,20,27);Throng(50,8,24,-11,-9);for(int i=0;i<140;i++){float x=R(7,58),z=Yamuna(x)-R(.3f,1.6f);if(Free(new(x,z),.13f,.05f))Person(x,z);}for(int i=0;i<90;i++){float x=R(-14,22),z=GardenBank(x)+R(.3f,2.0f);if(Free(new(x,z),.13f,.05f))Person(x,z);}
        BridgeAlong(Curve(delhi),1.0f,FortPale,.30f);BridgeAlong(Curve(gwalior),.9f,FortPale,.28f);
    }
}
