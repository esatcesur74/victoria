using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Seville around 1600, seen over the potters' roofs of Triana: the bridge of boats, the strand of the Arenal where the Indies fleet
// lies, the cathedral with the Giralda over the lanes, and the old Moorish wall round it all. Ground, river bed and the
// places of gates and churches are measured; monuments are drawn larger than they were so that they can be read from above.
internal sealed partial class Port
{
    private static readonly Vector2[] SevilleWall=[new(8.8f,2.2f),new(8.2f,4.6f),new(5.4f,6.9f),new(1,9.2f),new(-4.3f,10.7f),new(-9,11.0f),new(-14.3f,10.7f),new(-22,9.4f),new(-30,6.2f),new(-37.3f,1.8f),new(-43,-4.6f),new(-45.4f,-15),new(-43.6f,-25.4f),new(-41,-32.6f),new(-36.3f,-36.2f),new(-27,-37.8f),new(-17.7f,-36.4f),new(-10.6f,-33.6f),new(-4.1f,-30.6f),new(5.2f,-27.2f),new(10.8f,-24.8f),new(15.6f,-21.6f),new(21.4f,-19.0f),new(26.4f,-14.6f),new(27.2f,-7),new(26.4f,-1),new(25.0f,2.6f),new(22.2f,4.8f),new(18.0f,5.2f),new(17.6f,1.4f),new(13,1.0f),new(8.8f,2.2f)];
    // The waterlines of the river, on the city side and at Triana.
    private float RiverMiddle(float x)
    {
        Vector2[] at=[new(-110,-34),new(-76,-3),new(-62,8),new(-53,14),new(-29,16),new(-8,18),new(7,18),new(21.6f,13),new(41,7.6f),new(55,5),new(70,6.5f),new(86,15)];for(int i=1;i<at.Length;i++)if(x<at[i].X)return Mathf.Lerp(at[i-1].Y,at[i].Y,Mathf.Clamp((x-at[i-1].X)/(at[i].X-at[i-1].X),0,1));return at[^1].Y;
    }
    private float Arenal(float x){float z=RiverMiddle(x);for(int i=0;i<80&&Inland(x,z)<.05f;i++)z-=.15f;return z;}
    private float Triana(float x){float z=RiverMiddle(x);for(int i=0;i<80&&Inland(x,z)<.05f;i++)z+=.15f;return z;}

    private static float Sevillians(Vector2 p)
    {
        float Oval(float x,float z,float rx,float rz,float turn=0){var q=(p-new Vector2(x,z)).Rotated(-turn);return 1-Mathf.SmoothStep(.72f,1.06f,new Vector2(q.X/rx,q.Y/rz).Length());}
        if(Geometry2D.IsPointInPolygon(p,SevilleWall))
        {
            // Close round the markets; gardens and convents fill the north and the edge along the wall.
            float core=Oval(-4,-9,26,20,.1f);return Mathf.Clamp(.42f+.62f*core-.34f*Oval(-37,-22,10,14),0,1);
        }
        float triana=Max(.95f*Oval(6,30,17,6.0f),.70f*Oval(24,27,9,4,-.25f));
        return Max(Max(triana,.80f*Oval(34.6f,-20,6,5)),Max(.66f*Oval(-51,-20,5,6,.3f),Max(.60f*Oval(-3,-36,6,3.2f,.4f),.72f*Oval(-9,12.6f,7,1.4f))));
    }

    private void Seville()
    {
        const float west=-.18f;
        var works=new List<Action>();
        void Ground(float x,float z,float yaw,float w,float d,float lift,Action build){Shelf(x,z,yaw,w,d,lift,1.4f);Claim(x,z,yaw,w+.3f,d+.3f);works.Add(build);}
        void Friars(float x,float z,float yaw,float k,int kind,int hand,bool roman=false)
        {
            float u=hand*1.55f*k;var c=new Vector2(x+u*Cos(yaw),z-u*Sin(yaw));Ground(c.X,c.Y,yaw,5.7f*k,4.5f*k,.06f,()=>SevilleConvent(x,z,yaw,k,kind,hand,roman));
        }
        void Parish(float x,float z,float yaw,float k,int kind)
        {
            if(Settle(x,z,yaw,2.9f*k,4.2f*k)is not Vector2 at||at.DistanceTo(new(x,z))>4.8f)return;Claim(at.X,at.Y,yaw,3.0f*k,4.3f*k);MudejarChurch(at.X,at.Y,yaw,k,kind,Pick(Cal,.04f));
        }
        // Cathedral, the court of orange trees, the tower, the archbishop's house, the exchange and the royal palaces.
        Ground(12.4f,-3.8f,0,8.6f,11.6f,.12f,()=>SevilleCathedral(12.4f,-3.4f,0));
        Ground(6.4f,-3.2f,0,4.4f,5.6f,.10f,()=>OrangeCourt(6.6f,-3.2f,0,4.1f,5.4f));
        Ground(7.7f,-7.3f,0,2.1f,2.1f,.10f,()=>Giralda(7.7f,-7.3f,0));
        Ground(5.6f,-11.8f,0,3.6f,3.0f,.06f,()=>{ArcadeRange(5.6f,-10.7f,PI,3.4f,.9f,2,.84f,new("c98e68"),Whiting,Plaster,new("a9694a"));ArcadeRange(5.6f,-12.7f,0,3.4f,.9f,2,.84f,new("c98e68"),Whiting,Plaster,new("a9694a"));foreach(int q in new[]{-1,1})ArcadeRange(5.6f+q*1.35f,-11.7f,-q*PI/2,1.9f,.8f,2,.84f,new("c98e68"),Whiting,Plaster,new("a9694a"));Plant(Orchard,5.4f,-11.7f,.9f);Plant(Cypress,5.9f,-11.6f,1.7f);});
        Ground(19.6f,-.6f,0,4.8f,4.8f,.06f,()=>Lonja(19.6f,-.6f,0));
        Ground(21.8f,-10.4f,0,10.4f,15.6f,.08f,()=>RealAlcazar(21.6f,-9.4f,0));
        Ground(-.6f,-.2f,PI,4.7f,2.0f,.06f,()=>Cabildo(-.6f,-.2f,PI));
        Friars(-1.6f,4.0f,west,.96f,0,-1);
        Ground(1.6f,-6.0f,PI,3.8f,1.5f,.05f,()=>ArcadeRange(1.6f,-6.0f,0,3.6f,1.3f,2,.86f,new("cbb08b"),Whiting,Plaster,new("a9694a")));
        // Dockyard halls, mint and the towers between wall and water.
        Ground(12.9f,4.1f,0,8.0f,4.0f,.10f,()=>Atarazanas(12.9f,3.9f,0,11,.70f,3.7f));
        Ground(21.4f,3.0f,0,3.2f,2.2f,.06f,()=>{foreach(int q in new[]{-1,1}){ArcadeRange(21.4f,3.0f+q*.72f,q>0?PI:0,3.0f,.62f,2,.68f,Whiting,Sandstone,Plaster,new("a9694a"));}mesh.At(Surface(21.4f,3),0);foreach(int q in new[]{-1,1})for(int i=0;i<3;i++){mesh.Lathe(new(q*(.5f+i*.36f),1.3f,-.72f),new("8f5a42"),Brick,6,new(.08f,0),new(.06f,.62f),new(.08f,.66f));}});
        float gold=Arenal(23.4f)-1.7f;Ground(23.4f,gold,0,2.8f,2.8f,.12f,()=>TorreDelOro(23.4f,gold));Ground(18.6f,6.2f,0,1.7f,1.7f,.05f,()=>TorreDeLaPlata(18.6f,6.2f));
        // Convents within the walls and before them.
        Friars(-9.4f,-5.6f,west,.90f,1,-1,true);Friars(-8.4f,6.2f,west,.98f,0,-1);Friars(-19.6f,3.6f,west,1.04f,2,-1,true);Friars(-34.6f,-2.6f,west,.98f,0,1);Friars(-37.4f,-29.4f,west,.94f,2,1);Friars(-19.2f,-31.6f,west,.90f,0,1);Friars(10.6f,-17.4f,west,.92f,1,1,true);Friars(1.8f,-21.2f,west,.84f,1,-1);
        Friars(32.6f,-3.6f,-.4f,.98f,2,1);Friars(-24.6f,-42.6f,west,1.0f,2,1);Friars(38.6f,-32.4f,west,.90f,0,1);Friars(-49.4f,3.6f,.7f,.86f,2,-1);
        Ground(-55.4f,-30.4f,.12f,11.6f,9.0f,.06f,()=>FiveWounds(-55.4f,-30.4f,.12f));
        // Triana: castle, parish of Saint Anne, kilns; and the Charterhouse in its orange groves upstream.
        float head=Triana(4.6f);Ground(6.4f,head+3.5f,0,7.6f,4.8f,.10f,()=>SanJorge(6.4f,head+3.6f,0));
        Ground(15.2f,head+6.4f,west,3.6f,5.2f,.08f,()=>MudejarChurch(15.2f,head+6.4f,west,1.16f,1,new("b07a58")));
        Friars(-42.6f,31.4f,west,1.12f,0,1);Friars(-1.0f,head+13.0f,west,.86f,2,-1);
        foreach(var (x,z,a) in new[]{(-4.4f,3.4f,.2f),(-6.8f,4.8f,-.1f),(-9.6f,3.6f,.3f),(20.4f,4.4f,.1f),(23.0f,5.8f,-.3f),(-2.0f,6.8f,.4f)})Ground(x,head+z,a,2.6f,2.4f,.04f,()=>Kiln(x-.3f,head+z,a));

        // Squares: San Francisco, the cathedral steps, El Salvador, the Duke's square, Alfalfa.
        Street(1.15f,new(-2.6f,-3.0f),new(-.4f,-3.1f),new(1.8f,-3.2f));Street(1.0f,new(4.4f,1.2f),new(6,1.3f),new(7.4f,1.6f));Street(.75f,new(7.2f,1.7f),new(12,1.9f),new(16.6f,1.8f));Street(.95f,new(-13.8f,-.6f),new(-12.0f,-.8f));Street(.70f,new(-4.6f,-11.2f),new(-2.6f,-11.2f));
        // The strand: sand trodden by carters from the bridge to the Tower of Gold.
        Street(1.05f,new(-3.6f,Arenal(-3.6f)-1.1f),new(1,Arenal(1)-1.4f),new(4.6f,Arenal(4.6f)-1.5f),new(9,Arenal(9)-1.6f),new(14,Arenal(14)-1.5f),new(19,Arenal(19)-1.5f),new(21,Arenal(21)-1.3f));Street(.80f,new(6.4f,8.4f),new(11,8.0f),new(16,7.6f));
        Street(.42f,new(5.4f,6.9f),new(5.0f,9.4f),new(4.6f,Arenal(4.6f)-1.0f));
        // Sierpes and the way of the processions, then the long lanes to every gate.
        Street(.34f,new(-2.6f,-3.4f),new(-5.6f,-3.2f),new(-8.6f,-2.4f),new(-12.4f,-1.2f));Street(.36f,new(2.0f,-3.0f),new(3.4f,-.4f),new(5.0f,2.8f));Street(.34f,new(3.4f,-.4f),new(3.6f,-5.6f),new(3.2f,-8.6f),new(4.8f,-9.4f),new(9.4f,-9.2f),new(9.6f,-11.4f));
        Street(.34f,new(5.0f,2.8f),new(4.8f,4.8f),new(5.4f,6.9f),new(5.6f,8.6f));Street(.32f,new(-2.6f,-2.6f),new(-4.0f,.6f),new(-4.6f,4.0f),new(-4.4f,7.6f),new(-4.3f,10.7f),new(-3.8f,12.0f));
        Street(.34f,new(-12.4f,-1.0f),new(-13.4f,3.0f),new(-14.0f,7),new(-14.3f,10.7f),new(-15.2f,13.0f));Street(.34f,new(-12.4f,-1.2f),new(-14.6f,-5.2f),new(-18.4f,-10.2f),new(-24.6f,-15.0f),new(-31,-19.4f),new(-37.4f,-22.8f),new(-43.6f,-25.4f),new(-50,-24.4f),new(-60,-22.6f),new(-78,-26),new(-100,-36),new(-126,-46));
        Street(.32f,new(-14,-.4f),new(-20.4f,-.6f),new(-26.6f,.4f),new(-32,1.2f),new(-37.3f,1.8f),new(-41,5.6f));Street(.30f,new(-13.6f,3.2f),new(-18,5.8f),new(-24,6.4f),new(-29.8f,4.4f));Street(.30f,new(-18.4f,-10.2f),new(-24,-6.6f),new(-26.6f,.4f));Street(.28f,new(-26.6f,.4f),new(-26.2f,4.6f),new(-26.8f,7.4f));
        Street(.32f,new(-2.6f,-3.8f),new(-3.4f,-7.4f),new(-3.6f,-11.0f),new(-6.0f,-16.2f),new(-9.4f,-21.0f),new(-13.6f,-27.0f),new(-16.4f,-32),new(-17.7f,-36.4f),new(-19.4f,-46),new(-24,-66),new(-30,-90),new(-36,-126));
        Street(.32f,new(3.2f,-8.6f),new(1.0f,-11.6f),new(-3.6f,-11.2f));Street(.32f,new(1.0f,-11.6f),new(.8f,-15.6f),new(3.0f,-18.4f),new(4.6f,-23.4f),new(5.2f,-27.2f),new(6.4f,-34),new(8.6f,-48),new(11.6f,-70),new(15,-96),new(18,-126));
        Street(.30f,new(-9.4f,-21.0f),new(-7.0f,-25.6f),new(-4.1f,-30.6f),new(-2.0f,-37.4f));Street(.30f,new(-9.4f,-21.0f),new(-15.8f,-20.4f),new(-22.4f,-22.4f),new(-28.4f,-27.6f),new(-33.4f,-32.4f),new(-36.3f,-36.2f),new(-42,-46),new(-56,-66),new(-72,-90),new(-86,-126));
        Street(.30f,new(9.6f,-11.4f),new(11.2f,-13.8f),new(13.6f,-17.4f),new(15.6f,-21.6f),new(17.4f,-25.4f),new(26,-26.6f),new(33,-23.8f),new(46,-28),new(66,-42),new(92,-58),new(126,-74));Street(.28f,new(3.0f,-18.4f),new(8,-15.4f),new(11.2f,-13.8f));Street(.28f,new(-6.0f,-16.2f),new(-1.4f,-15.8f),new(.8f,-15.6f));
        Street(.34f,new(17.0f,2.6f),new(18.6f,3.4f),new(23.2f,1.0f),new(25.0f,2.6f),new(27.6f,4.0f),new(33,1.4f),new(42,-2.2f),new(54,-5),new(72,-4.6f),new(96,-2),new(126,4));Street(.30f,new(26.8f,3.4f),new(30.6f,-3.4f),new(32.6f,-12),new(33,-23.8f));Street(.28f,new(17.2f,1.8f),new(16.9f,-2.6f),new(16.6f,-9.6f),new(13.6f,-11.6f),new(9.6f,-11.4f));
        foreach(var (a,b) in new[]{(new Vector2(-9.8f,-2.2f),new Vector2(-11.0f,-10.6f)),(new(-14.6f,-5.2f),new(-8.2f,-8.8f)),(new(-18.4f,-10.2f),new(-12.4f,-14.6f)),(new(-24.6f,-15.0f),new(-18.0f,-20.6f)),(new(-31,-19.4f),new(-27.6f,-26.8f)),(new(-6.0f,-16.2f),new(-12.4f,-14.6f)),(new(-29.0f,-7.0f),new(-31,-19.4f)),(new(-33.6f,-7.4f),new(-41.6f,-15.6f)),(new(-20.4f,-.6f),new(-20.0f,5.8f)),(new(-9,1.0f),new(-13.6f,3.2f)),(new(-9,1.0f),new(-8.6f,-2.4f)),(new(1.0f,-11.6f),new(6,-14.4f))})Street(.26f,a,(a+b)/2+(b-a).Orthogonal().Normalized()*.7f,b);
        Street(1.9f,new(-39.2f,-11.9f),new(-34,-10.2f),new(-28.8f,-8.5f));
        // Triana and the roads of the Aljarafe.
        Street(.55f,new(4.6f,head+.6f),new(2.2f,head+1.6f),new(1.6f,head+4.4f),new(1.8f,head+8.0f),new(.4f,head+15),new(-3,head+28),new(-9,head+48),new(-16,head+72),new(-22,head+100));Street(.42f,new(-13,head+1.6f),new(-6,head+1.7f),new(2.2f,head+1.6f));Street(.40f,new(2.2f,head+7.2f),new(9,head+7.0f),new(12.2f,head+4.8f),new(17,head+2.6f),new(24,head-.6f),new(33,head-4.4f),new(46,head-6),new(64,head-6),new(82,head+4),new(104,head+24));
        Street(.32f,new(11.8f,head+6.6f),new(12.4f,head+10.4f),new(12,head+15),new(16,head+26),new(24,head+44));Street(.30f,new(1.8f,head+10.0f),new(8,head+10.4f),new(12.4f,head+10.4f),new(19,head+8.2f),new(24.6f,head+4.0f));Street(.30f,new(1.6f,head+4.4f),new(-5,head+7.6f),new(-14,head+8.0f),new(-26,head+9.6f),new(-39,head+13.0f),new(-60,head+16),new(-92,head+20),new(-126,head+20));

        var tapia=new Color("b8a584");Curtain(Curve(SevilleWall),1.42f,.50f,tapia,false,8,.52f);Curtain([new(22.2f,4.8f),new(22.8f,5.8f),new(23.2f,gold-1.0f)],1.25f,.42f,tapia,false,9,.42f);
        foreach(var w in works)w();
        Alameda(new(-39.6f,-12.0f),new(-28.4f,-8.4f));Claim(-34,-10.2f,-.31f,12.6f,4.4f);
        // Water for the town: the Moorish arches from the Carmona gate, built over by the road.
        Arches(new(7.4f,-28.4f),new(13.8f,-72),2.7f,.34f,new("a58a6c"));
        // Bridge of boats. Its deck carries people too.
        {
            float a=Arenal(4.6f),b=head;const float top=.86f;BoatBridge(4.6f,a+.5f,b-.5f,top);decks.Add(new(new(4.6f,(a+b)/2),0,.84f,b-a+2.4f,top));for(int i=0;i<34;i++)Person(4.6f+R(-.32f,.32f),R(a-.4f,b+.4f));
        }
        // The strand: cranes, goods of two worlds, caulkers' boats, stages for lading, and rubbish heaped before the gate.
        foreach(float x in new[]{8.6f,12.2f,15.8f,19.6f,27.6f,31.4f})Wharf(x,R(1.3f,1.9f),Arenal(x)-.3f);foreach(float x in new[]{-8.4f,-14.0f,-21.0f})Wharf(x,R(.9f,1.4f),Arenal(x)-.3f);
        Quayside(Arenal,6.6f,22,-1,30,3,true,3,0,0,1,2,3,4);Quayside(Arenal,-12,3,-1,10,0,false,5,3,0,1,3);Quayside(Arenal,26,44,-1,8,0,false,6,3,0,1);Quayside(Arenal,-44,-16,-1,5,0,false,6,5,0,1);Quayside(Triana,8,34,1,10,0,false,9,7,0,1,3);Quayside(Triana,-34,0,1,7,0,false,7,6,0,1,3);
        {float z=Triana(20.4f)+3.2f;if(Fits(20.4f,z,PI/2,3.0f,5.0f,.1f)){Claim(20.4f,z,PI/2,3.0f,5.2f);CarrackStocks(20.4f,z,PI/2,1.9f,false);}z=Triana(28.6f)+3.0f;if(Fits(28.6f,z,PI/2,2.8f,4.6f,.1f)){Claim(28.6f,z,PI/2,2.8f,4.8f);CarrackStocks(28.6f,z,PI/2,1.7f,true);}}
        SetAside();
        foreach(var (x,z,k,t) in new[]{(-1.4f,-8.6f,.84f,1),(5.6f,-19.4f,.66f,0),(11.6f,-20.8f,.60f,0),(-7.6f,-18.4f,.72f,0),(-13.4f,-23.6f,.64f,2),(-22.4f,-26.8f,.76f,0),(-18.0f,-16.2f,.62f,0),(-32.6f,-23.4f,.74f,0),(-28.0f,-12.6f,.60f,2),(-39.6f,-20.0f,.66f,0),(-28.6f,3.6f,.74f,1),(-22.6f,7.4f,.72f,1),(-12.4f,-8.8f,.60f,2),(-6.8f,1.8f,.62f,1),(-2.6f,-26.0f,.60f,0),(15.4f,-14.2f,.66f,1),(-23.6f,-33.6f,.60f,2),(35.4f,-20.8f,.68f,1),(-51.0f,-17.0f,.58f,2),(-3.4f,-35.0f,.54f,2),(.8f,-17.8f,.56f,0),(24.6f,head+3.0f,.58f,2)})Parish(x,z,west+(k*100%3-1)*.10f,k,t);

        // Houses: tight round the markets, wide courts further out, low white rows in Triana and the suburbs.
        var row=new Fabric(Style.Andalusian,new(1.0f,1.55f),new(1.3f,1.7f),new(0,.03f),.03f,true);var courts=new Fabric(Style.Andalusian,new(1.75f,2.5f),new(1.75f,2.4f),new(0,.05f),.04f,true);var slim=new Fabric(Style.Andalusian,new(.80f,1.15f),new(1.0f,1.4f),new(0,.05f),.03f,true);var loose=new Fabric(Style.Andalusian,new(1.05f,1.7f),new(1.1f,1.6f),new(.05f,.5f),.07f);
        int nth=0;foreach(var (line,half) in streets.ToArray()){Frontage(line,half,nth++%2==0?courts:row,Sevillians);Frontage(line,half,row,Sevillians);Frontage(line,half,slim,Sevillians);}
        foreach(var (x,z,rx,rz,a) in new[]{(-9f,-13f,6f,6f,.2f),(-1f,-13.6f,5f,3f,0f),(-16f,-6f,6f,5f,.3f),(-6f,3f,5f,5f,0f),(-19f,1f,6f,4f,0f),(12f,-14f,4f,5f,.2f),(6f,-16f,4f,4f,0f),(-24f,-20f,6f,5f,.3f),(-22f,-9f,5f,4f,.2f),(1f,2.6f,3f,4f,0f),(-13f,-18f,6f,5f,.2f),(-3f,-21f,5f,4f,0f),(-28f,-1f,5f,4f,0f)})Quarter(new(x,z),new(rx,rz),a,3.2f,2.6f,R()<.5f?courts:row,1,.23f);
        foreach(var (x,z,rx,rz,a,f) in new[]{(7f,30f,14f,5f,0f,.95f),(-8f,28f,6f,4f,0f,.85f),(22f,27f,8f,4f,-.2f,.8f),(35f,-20f,6f,5f,.2f,.8f),(-51f,-19f,5f,6f,.2f,.75f),(-38f,-18f,6f,7f,.1f,.55f),(-29f,-30f,7f,5f,.2f,.6f),(-9f,-28f,6f,4f,.3f,.7f),(-3f,-36f,5f,3f,.4f,.7f)})Quarter(new(x,z),new(rx,rz),a,3.1f,2.4f,loose,f,.24f);
        for(int i=0;i<6400;i++)
        {
            float x=R(-56,42),z=R(-40,38),a=(R()<.5f?0:PI/2)+R(-.3f,.3f);bool wide=R()<.34f;float b=wide?R(1.7f,2.3f):R(.85f,1.35f),d=wide?R(1.7f,2.2f):R(1.0f,1.5f);
            if(R()>Sevillians(new(x,z))*.95f||!Fits(x,z,a,b+.04f,d+.04f,.7f))continue;Claim(x,z,a,b,d);Home(Style.Andalusian,x,z,a,b,d,R(-.6f,.5f));
        }
        // White farms and villages of the plain and the Aljarafe.
        foreach(var (cx,cz,n) in new[]{(-74f,-14f,10),(-66f,-46f,9),(-34f,-58f,9),(2f,-54f,8),(24f,-48f,10),(48f,-46f,10),(62f,-22f,10),(56f,-62f,9),(84f,-34f,10),(-96f,-24f,9),(-16f,-78f,11),(34f,-80f,10),(-60f,-82f,9),(-26f,42f,10),(20f,46f,12),(40f,34f,9),(-60f,36f,9),(60f,20f,8),(84f,40f,9),(-86f,26f,8),(4f,62f,10),(-44f,58f,10),(48f,60f,10),(70f,-90f,9)})
            for(int i=0;i<n*4;i++){var p=new Vector2(cx,cz)+Vector2.FromAngle(R(0,Tau))*6.4f*Sqrt(R());float a=R(-.7f,.7f),b=R(1.9f,2.7f),d=R(1.8f,2.4f);bool farm=i%3==0;if(!farm){b=R(1.2f,1.7f);d=R(1.1f,1.5f);}if(!Fits(p.X,p.Y,a,b+.4f,d+.4f,.5f))continue;Claim(p.X,p.Y,a,b+.5f,d+.5f);Home(Style.Andalusian,p.X,p.Y,a,b,d,farm?-1:-.9f);}
        LayGreat();LayEdge(new(-8,-12),new(44,30),1.8f);

        foreach(var (x,z) in new[]{(44f,-14f),(47.6f,-17f),(-62f,-8f),(-66f,-4f),(30f,-36f),(-46f,-50f),(26f,40f),(-18f,46f)})if(Settle(x,z,0,2.0f,2.0f)is Vector2 m){Claim(m.X,m.Y,0,1.9f,1.9f);Windmill(m.X,m.Y,R(-.7f,.5f));}
        float Town(Vector2 p)=>Sevillians(p);TreeKind Grove(float k)=>k<.58f?Olive:k<.74f?Orchard:k<.84f?Cypress:k<.92f?OakA:Pine;
        // Orange gardens behind convent walls and round the Charterhouse; poplars on the banks.
        foreach(var c in new[]{new Vector3(-38,-24,8),new(-30,-33,6),new(-40,-8,5),new(-16,-28,5),new(20,-15,5),new(-46,33,9),new(-34,28,7),new(-22,-24,5),new(8,-22,5),new(-24,3,5),new(32,-8,5)})Gardens(new(c.X,c.Y),new(c.Z,c.Z*.7f),340,(x,z)=>Plant(R()<.72f?Orchard:R()<.5f?Cypress:R()<.6f?Palm:Pine,x,z,R(.7f,1.5f)),.42f);
        Gardens(new(-9,-13),new(38,26),1500,(x,z)=>{float k=R();Plant(k<.62f?Orchard:k<.80f?Cypress:k<.90f?Palm:Olive,x,z,k is >.8f and <.9f?R(1.6f,2.6f):R(.55f,1.2f));},.36f);
        Gardens(new(6,31),new(26,9),700,(x,z)=>Plant(R()<.55f?Orchard:R()<.6f?Olive:Cypress,x,z,R(.6f,1.3f)),.38f);
        for(float x=-90;x<84;x+=.9f)foreach(int q in new[]{-1,1}){if(R()<.50f||q<0&&x is >-14 and <30||q>0&&x is >-9 and <27)continue;float z=(q<0?Arenal(x):Triana(x))+q*R(.4f,1.8f);if(Free(new(x,z),.35f,.05f))Plant(R()<.55f?Poplar:R()<.6f?Thicket:Elm,x,z,R(1.2f,2.5f));}
        Color[] crops=[new("b9a257"),new("c9b066"),new("8f964c"),new("a99a55"),new("9c7c50"),new("c4a75e"),new("808a45"),new("b18d5a"),new("d0b873")];
        Farmland(new(-124,-70),new(80,4),new(-2,40),13,8,crops);Farmland(new(-42,-76),new(80,-4),new(2,32),13,7,crops);Farmland(new(40,-74),new(80,-2),new(-2,40),13,8,crops);Farmland(new(38,-30),new(82,2),new(1,24),13,5,crops);Farmland(new(-122,-22),new(48,4),new(2,22),8,4,crops);Farmland(new(-80,36),new(52,4),new(0,26),9,5,crops);Farmland(new(-24,44),new(50,0),new(0,26),9,5,crops);Farmland(new(34,24),new(56,8),new(-4,34),9,6,crops);
        // Olives in rows on the plain and up to the Aljarafe.
        void Olives(Vector2 c,float w,float d,float turn){for(float u=-w/2;u<w/2;u+=1.25f)for(float v=-d/2;v<d/2;v+=1.25f){var p=c+new Vector2(u,v).Rotated(turn);if(R()<.93f&&Free(p,.34f,.6f)&&Sevillians(p)<.2f)Plant(Olive,p.X+R(-.1f,.1f),p.Y+R(-.1f,.1f),R(.85f,1.25f));}}
        foreach(var (x,z,w,d,a) in new[]{(-70f,-34f,16f,14f,.3f),(-36f,-48f,14f,9f,.1f),(14f,-40f,10f,10f,-.2f),(34f,-56f,20f,13f,.2f),(60f,-36f,18f,12f,-.1f),(50f,8f,12f,8f,.1f),(-88f,-8f,14f,12f,.4f),(-10f,-64f,18f,12f,.1f),(-20f,36f,18f,10f,.1f),(14f,52f,24f,14f,0f),(-52f,46f,20f,14f,.2f),(42f,46f,18f,16f,-.2f),(-70f,20f,14f,10f,.1f),(76f,-62f,18f,16f,.3f)})Olives(new(x,z),w,d,a);
        foreach(var c in new Vector3[]{new(-84,-52,8),new(-44,-84,8),new(8,-88,8),new(54,-84,9),new(88,-58,8),new(-104,-48,8),new(-78,60,8),new(30,72,8),new(-14,78,8),new(72,64,8)})Woodland(new(c.X,c.Y),c.Z,1.6f,(k,y)=>k<.55f?Olive:k<.82f?OakA:Pine,1.0f,1.9f);
        Scatter(3800,new(-124,-122,248,210),.26f,(k,y)=>Grove(k),Town,.8f,1.6f);
        Avenues(2.1f,k=>k<.45f?Olive:k<.75f?Poplar:Cypress);Kitchen(620,Town);Herds(9,Town,Sheep,8,18);Herds(10,Town,Cow,4,10);Traffic(34);
        Meadow(.30f,.26f,.06f,Town,.5f);
        Crowd(1.05f);
        void Throng(int n,float x0,float x1,float z0,float z1){for(int i=0;i<n;i++){float x=R(x0,x1),z=R(z0,z1);if(Free(new(x,z),.14f,.05f))Person(x,z);}}
        Throng(90,-3.2f,2.2f,-4.2f,-1.8f);Throng(90,8,16.4f,1.8f,3.4f);Throng(60,-4.8f,-2.4f,-12,-10.4f);for(int i=0;i<230;i++){float x=R(-6,24),z=Arenal(x)-R(.4f,4.0f);if(Free(new(x,z),.14f,.05f))Person(x,z);}for(int i=0;i<90;i++){float x=R(-10,26),z=Triana(x)+R(.4f,3.0f);if(Free(new(x,z),.14f,.05f))Person(x,z);}
    }
}
