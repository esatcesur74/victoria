using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Lisbon around 1600, seen from the Tagus: the palace and its tower on the river square, the valley streets between the castle hill
// and the convents of the west, Alfama on its slope, ships of the India run on the stocks. The ground is measured and the monuments
// of the city stand where they stood; Belem really lies three times as far down the river and is drawn nearer.
internal sealed partial class Port
{
    private static readonly Vector2[] LisbonWestWall=[new(-18.6f,9.6f),new(-17.4f,5.6f),new(-16.8f,1.7f),new(-17.4f,-3),new(-18.0f,-8.6f),new(-15.2f,-12.4f),new(-11.4f,-14.2f),new(-7.5f,-15.4f),new(-3,-16.8f),new(1.6f,-16.2f),new(5.2f,-12.6f),new(7.0f,-9.2f),new(8.2f,-6.0f)];
    private static readonly Vector2[] LisbonEastWall=[new(16.0f,-6.4f),new(16.2f,-10.4f),new(19,-14.2f),new(25,-14.8f),new(31,-11),new(35.8f,-5.4f),new(37.0f,.6f),new(36.0f,4.6f)];
    private static readonly Vector2[] LisbonKeepWall=[new(8.0f,-6.0f),new(7.6f,-1),new(8.4f,3.6f),new(11,6.8f),new(15.2f,6.4f),new(17.2f,3),new(17.2f,-2),new(16.0f,-6.2f)];
    private static readonly Vector2[] InsideLisbon=[..LisbonWestWall,new(12,-6),..LisbonEastWall,new(30,14),new(12,20),new(-6,22),new(-20,18)];
    // The waterline of the north bank.
    private float Tagus(float x){float z=24;for(int i=0;i<420&&Inland(x,z)<.05f;i++)z-=.2f;return z;}

    private static float Lisboners(Vector2 p)
    {
        if(Geometry2D.IsPointInPolygon(p,InsideLisbon))return 1;
        float Oval(float x,float z,float rx,float rz,float turn=0){var q=(p-new Vector2(x,z)).Rotated(-turn);return 1-Mathf.SmoothStep(.72f,1.06f,new Vector2(q.X/rx,q.Y/rz).Length());}
        float west=Max(.96f*Oval(-23,-4.6f,6.4f,10),Max(.92f*Oval(-28,8.6f,14,4.4f,.12f),.78f*Oval(-44,4.6f,10,4.4f)));
        float north=Max(.86f*Oval(-9.6f,-21,4.4f,9,.12f),Max(.90f*Oval(8.6f,-18,6,7.4f,-.1f),.74f*Oval(10.4f,-29,3.6f,10,-.1f)));
        float east=Max(.84f*Oval(21.6f,-19.6f,5.4f,7),Max(.86f*Oval(41,1.4f,7,4.6f,.45f),.62f*Oval(54,-8,9,3.4f,.75f)));
        return Max(Max(west,north),Max(east,.50f*Oval(-57,4.6f,6,3)));
    }

    private void Lisbon()
    {
        const float west=-1.81f,south=-.24f;   // Church doors look west and long fronts south by the turn of this map.
        var works=new List<Action>();var wash=new Color("ddd2bc");var limestone=new Color("cbbfa5");var roofs=new Color("a85f42");
        void Ground(float x,float z,float yaw,float w,float d,float lift,Action build){Shelf(x,z,yaw,w,d,lift,1.3f);Claim(x,z,yaw,w+.3f,d+.3f);works.Add(build);}
        void Friars(float x,float z,float yaw,float k,int towers,Color wall,bool stone=false,bool dome=false,int hand=1)
        {
            float u=hand*1.55f*k;var c=new Vector2(x+u*Cos(yaw),z-u*Sin(yaw));Ground(c.X,c.Y,yaw,5.4f*k,4.4f*k,.08f,()=>Friary(x,z,yaw,k,towers,wall,stone,dome,hand));
        }
        void Parish(float x,float z,float yaw,float k,int towers,Color wall)
        {
            if(Settle(x,z,yaw,2.4f*k,4.2f*k)is not Vector2 at||at.DistanceTo(new(x,z))>4.6f)return;Claim(at.X,at.Y,yaw,2.5f*k,4.3f*k);LisbonChurch(at.X,at.Y,yaw,k,towers,wall,Pick(BarrelTile,.05f));
        }
        // The strand before the city was filled up and levelled for the square and the yards.
        void Level(float x,float z,float w,float d,float yaw,float height){Shelf(x,z,yaw,w,d,height-GroundAt(x,z),2.2f);}
        Level(-1.4f,16.2f,8.6f,5.2f,.02f,.98f);Level(6.4f,15.9f,8.4f,2.8f,.10f,.98f);
        // The river square: palace, custom house, corn market.
        Level(-8.2f,14.8f,2.8f,7.8f,0,1.04f);Claim(-8.2f,14.6f,PI/2,7.8f,2.8f);works.Add(()=>RiverPalace(-8.2f,14.0f,PI/2,4.8f));
        Level(-11.2f,12.4f,3.8f,4.4f,0,1.10f);Claim(-11.0f,11.4f,0,3.6f,1.6f);works.Add(()=>ArcadeRange(-11.0f,11.4f,0,3.4f,1.3f,2,.84f,wash,Lioz,Plaster,roofs));
        Claim(4.4f,16.2f,.05f,3.5f,1.9f);works.Add(()=>ArcadeRange(4.4f,16.2f,.05f,3.2f,1.6f,2,.90f,limestone,Lioz,Masonry,roofs,true));
        Claim(8.5f,15.7f,.12f,3.7f,1.6f);works.Add(()=>ArcadeRange(8.5f,15.7f,.12f,3.4f,1.3f,2,.72f,wash,Lioz,Plaster,roofs,true));
        Ground(12.6f,14.9f,.22f,2.2f,1.5f,.08f,()=>DiamondHouse(12.6f,14.9f,.22f));
        Ground(17.0f,13.2f,.32f,3.2f,1.5f,.06f,()=>KingsFountain(17.0f,13.0f,.32f));
        // Castle hill with the old palace of the kings beside the keep.
        Ground(12.3f,-2.7f,0,6.8f,5.6f,.35f,()=>SaoJorge(new(12.3f,-2.7f),0));
        Ground(14.4f,2.9f,-.1f,3.4f,1.6f,.08f,()=>ArcadeRange(14.4f,2.9f,-.1f,3.2f,1.5f,2,.80f,limestone,Lioz,Masonry,roofs));
        // Cathedral and convents.
        Ground(10.2f,10.0f,west,3.8f,6.6f,.12f,()=>LisbonSe(10.2f,10.0f,west));
        Friars(30.6f,-3.4f,west,1.28f,2,limestone,true,true);
        Friars(21.0f,-10.4f,west,.98f,1,wash);
        Ground(-8.8f,-1.4f,west,3.0f,5.6f,.20f,()=>GothicNave(-8.8f,-1.4f,west,4.4f,1.25f,2.9f,new("c3b28e"),true));
        Friars(-10.8f,6.2f,south,.94f,1,wash);
        Friars(-15.0f,-3.4f,west,.72f,1,wash,hand:-1);
        Ground(-15.4f,-9.6f,south,2.6f,4.4f,.08f,()=>LisbonChurch(-15.4f,-9.6f,south,1.02f,0,wash,roofs));
        Ground(2.3f,-7.0f,-PI/2,5.4f,5.0f,.06f,()=>AllSaints(.9f,-7.0f,-PI/2,5.2f));
        Ground(-.2f,-13.4f,0,2.5f,4.0f,.05f,()=>LisbonChurch(-.2f,-13.2f,0,.92f,1,wash,roofs));
        Ground(-4.6f,-12.9f,0,3.9f,1.5f,.05f,()=>{ArcadeRange(-4.6f,-12.9f,0,3.8f,1.4f,2,.86f,wash,Lioz,Plaster,roofs);mesh.At(Surface(-4.6f,-12.9f),0);foreach(int q in new[]{-1,1}){var s=new Shell(q*1.65f,0,.80f,.9f);mesh.Box(s.X,0,0,.80f,2.35f,.9f,wash,Plaster);Quoins(s,0,2.35f,Lioz);for(int side=0;side<4;side++)Aedicule(s,side,0,1.82f,.20f,.32f,false);HipRoof(s,2.35f,.95f,.08f,roofs);}});
        Friars(2.0f,-20.4f,west,.86f,1,wash);Friars(-13.4f,-20.4f,PI/2+south,.80f,0,wash,hand:-1);Friars(41.2f,-2.4f,west,.84f,1,wash);Friars(-24.4f,-13.4f,south,.88f,2,wash);
        Friars(-47.0f,-12.4f,south,1.04f,2,limestone,true);Friars(-55.4f,1.0f,south,.90f,1,wash);Friars(-32.6f,1.2f,south,.78f,1,wash);Friars(66.0f,-22.4f,south+.5f,.94f,1,wash);
        Ground(18.8f,-23.2f,west,1.8f,3.2f,.06f,()=>LisbonChurch(18.8f,-23.2f,west,.70f,0,wash,roofs));
        // Belem, brought nearer along the shore.
        // The real shore there is a flat plain, so the slope behind the city's own terrain is cut back.
        terraces.Add(new(new(-71,-13),-.05f,14,4,5.2f,9));terraces.Add(new(new(-84.5f,-3),-.05f,3,9,3.4f,7));terraces.Add(new(new(-71,-5.5f),-.05f,18,3,3.0f,6));terraces.Add(new(new(-72.5f,2.6f),-.05f,23,7.6f,1.25f,5));terraces.Add(new(new(-73,8.4f),-.06f,25,2.6f,.72f,3.2f));
        Claim(-68.2f,.2f,-.05f,9.0f,9.0f);Claim(-75.4f,2.2f,-.05f,8.6f,3.4f);works.Add(()=>Hieronymites(-68.0f,2.4f,-.05f));
        float tower=Tagus(-80.6f)+2.0f;works.Add(()=>BelemTower(-80.6f,tower,.10f));decks.Add(new(new(-80.6f,tower-2.6f),.10f,.9f,2.4f,.62f));
        // Ships of the India run on the stocks, west of the palace.
        foreach(var (x,len,planked) in new[]{(-13.6f,2.45f,true),(-17.6f,2.25f,false),(-21.6f,2.0f,true)}){float z=Tagus(x)-len-.75f;Level(x,z,len*1.5f,len*2.5f,0,.66f);Claim(x,z,0,len*1.5f,len*2.6f);works.Add(()=>CarrackStocks(x,z,0,len,planked));}
        Ground(-25.6f,12.4f,.24f,2.8f,1.5f,.05f,()=>Warehouse(-25.6f,12.4f,.24f,2.6f,1.3f));

        // Squares: the river square and the Rossio.
        Street(1.45f,new(-5.0f,14.9f),new(-2,15.0f),new(.9f,15.1f));Street(1.35f,new(-4.9f,17.3f),new(-2,17.6f),new(1.0f,17.3f));Claim(-10.6f,15.4f,0,1.6f,6.0f,Way);Street(2.3f,new(-3.5f,-8.7f),new(-3.4f,-7),new(-3.3f,-5.4f));Claim(-.6f,-7,0,1.8f,5.6f,Way);
        // Rua Nova dos Mercadores and the streets of the valley.
        Street(.60f,new(-6.4f,11.4f),new(-3,11.9f),new(.6f,12.4f),new(3.6f,12.8f),new(6.4f,13.0f));
        Street(.42f,new(-3.7f,-3.4f),new(-3.5f,1),new(-2.8f,6),new(-2.0f,11.8f));Street(.38f,new(-.4f,-3.6f),new(.2f,1),new(1.2f,6),new(2.4f,12.4f));Street(.34f,new(-5.6f,-3.4f),new(-5.6f,1.6f),new(-5.0f,6.4f),new(-4.6f,11.4f));Street(.32f,new(3.6f,-3.2f),new(4.0f,2),new(4.6f,7),new(5.6f,12.8f));
        foreach(float z in new[]{-3.4f,-.4f,2.6f,5.6f,8.6f})Street(.28f,new(-6.4f,z),new(-3,z+.2f),new(.6f,z+.3f),new(4.6f,z+.2f));
        Street(.30f,new(-2.2f,12),new(-2.4f,14));
        // Out by the gates: Santo Antao, Mouraria, Santa Catarina, Santo Andre and the river road to the east.
        Street(.42f,new(-5.6f,-9.2f),new(-7.4f,-11.6f),new(-7.5f,-15.4f),new(-8.8f,-22),new(-10.6f,-32),new(-14,-48),new(-20,-72),new(-28,-126));
        Street(.42f,new(-1.9f,-10.4f),new(1.6f,-10.6f),new(5.2f,-12.6f),new(8,-17.4f),new(9.4f,-26),new(12,-42),new(16,-66),new(20,-126));
        Street(.42f,new(-6.4f,11.4f),new(-9.2f,9.7f),new(-12.8f,8.2f),new(-13.4f,4.4f),new(-16.8f,1.7f),new(-21,3.4f),new(-28.4f,5.0f),new(-38,5.8f),new(-47,4.4f),new(-56,4.8f),new(-66,6.4f),new(-80,7.4f),new(-98,6.4f),new(-128,2));
        Street(.34f,new(-13.4f,4.4f),new(-12.4f,1),new(-12.6f,-5),new(-13.0f,-9.4f),new(-12.6f,-12.6f));Street(.34f,new(-12.4f,1.2f),new(-8.6f,1.4f),new(-5.6f,1.6f));
        Street(.36f,new(-12.8f,8.2f),new(-18.6f,9.0f),new(-24,8.8f),new(-31,8.8f),new(-38,7.4f),new(-46,6.2f));
        Street(.38f,new(6.4f,13.0f),new(10.6f,12.7f),new(14.4f,10.6f),new(18.6f,7.4f),new(21.6f,3.6f),new(25.0f,.4f),new(26.6f,-4.4f),new(24.6f,-9),new(19.6f,-14.0f),new(18.0f,-20),new(21,-32),new(27,-50),new(36,-80),new(44,-126));
        Street(.36f,new(10.6f,13.4f),new(15,12.0f),new(20,11.2f),new(25,9.8f),new(30,8.2f),new(36.0f,4.6f),new(42,2.2f),new(48.4f,-1.4f),new(57,-8.6f),new(68,-19),new(82,-32),new(98,-44),new(126,-56));
        Street(.32f,new(14.4f,10.6f),new(12.4f,7.6f),new(11.6f,4.6f),new(12.2f,1.2f));Street(.30f,new(5.0f,4.2f),new(6.4f,.6f),new(6.2f,-4),new(5.6f,-8.6f));
        Street(.28f,new(18.6f,7.4f),new(19.2f,2),new(19.6f,-4),new(20.6f,-7.6f));Street(.26f,new(21.6f,3.6f),new(23.4f,7),new(25,9.8f));Street(.26f,new(26.4f,2.4f),new(29,5.6f),new(30,8.2f));Street(.30f,new(26.6f,-4.4f),new(31,-7.8f),new(35.8f,-5.4f),new(44,-6),new(56,-14),new(70,-32),new(92,-56));
        // Straight lanes of the new quarter outside Santa Catarina, laid out in 1513.
        foreach(float x in new[]{-20.0f,-22.3f,-24.6f,-26.9f})Street(.27f,new(x,-9.8f),new(x-.1f,-4),new(x-.2f,3.4f));foreach(float z in new[]{-9.8f,-6.6f,-3.4f,-.2f})Street(.27f,new(-19.4f,z),new(-24,z+.1f),new(-27.6f,z+.1f));
        Street(.34f,new(-42,5.4f),new(-43.6f,-4),new(-46.4f,-18),new(-54,-44),new(-64,-80),new(-78,-126));Street(.32f,new(-27.6f,-6.6f),new(-36,-9),new(-43.8f,-8),new(-62,-14),new(-90,-22),new(-126,-26));
        Street(.28f,new(9.4f,-26),new(15,-27),new(20,-28));

        // Walls: the keep's outer ring and the long wall of King Ferdinand.
        var wallstone=new Color("b9a681");
        Curtain(Curve(LisbonKeepWall),1.25f,.46f,wallstone,false,7,.46f);Curtain(Curve(LisbonWestWall),1.45f,.46f,wallstone.Darkened(.03f),false,9,.50f);Curtain(Curve(LisbonEastWall),1.45f,.46f,wallstone.Darkened(.03f),false,9,.50f);
        foreach(var w in works)w();
        // Stone quay before the palace and the custom house.
        for(float x=-11.4f;x<14.6f;x+=.5f)
        {
            float z=Tagus(x),yaw=Atan2(-(Tagus(x+.6f)-Tagus(x-.6f)),1.2f);mesh.At(new(x,0,z+.05f),yaw);mesh.Box(0,-1.2f,0,.56f,1.72f,.62f,LiozOld.Darkened(R(0,.06f)),Masonry);mesh.Box(0,.52f,0,.56f,.08f,.70f,Lioz,Masonry);if((int)((x+20)*2)%5==0)mesh.Lathe(new(0,.60f,.16f),LiozOld,Masonry,8,new(.07f,0),new(.09f,.18f),new(.01f,.24f));
        }
        Pillory(-.4f,14.4f,1.1f);Claim(-.4f,14.4f,0,1,1);Pillory(8.4f,13.9f,.7f);
        {var f=new Vector2(-3.2f,-6.2f);mesh.At(Surface(f.X,f.Y),.2f);mesh.Lathe(new(0,-.2f,0),Lioz,Masonry,12,new(.62f,0),new(.62f,.48f),new(.52f,.48f),new(.50f,.34f));mesh.Lathe(new(0,.10f,0),new("4a6a6c"),0,12,new(.50f,.02f),new(.01f,.03f));mesh.Lathe(new(0,.1f,0),Lioz,Masonry,8,new(.12f,0),new(.08f,.60f),new(.30f,.72f),new(.10f,.78f),new(.06f,1.05f),new(.14f,1.12f),new(.01f,1.24f));Claim(f.X,f.Y,0,1.3f,1.3f);}
        // Piers, boats drawn up, cargo of four seas.
        foreach(float x in new[]{-5.0f,1.2f,6.6f,10.4f,15.0f,20.4f,26.0f,31.6f})Wharf(x,R(1.6f,2.6f),Tagus(x)-.3f);foreach(float x in new[]{-24.2f,-29.6f,-36.0f,-43.0f,-50.0f,-66.0f})Wharf(x,R(1.3f,2.0f),Tagus(x)-.3f);
        Quayside(Tagus,-6,14,-1,26,3,true,0,0,0,1,2,3,4);Quayside(Tagus,14,34,-1,14,1,true,6,5,0,1,2);Quayside(Tagus,-50,-24,-1,12,1,false,9,7,0,1,3);Quayside(Tagus,36,50,-1,6,0,false,7,5,0,1);Quayside(Tagus,-68,-54,-1,4,0,false,6,5,0,1);
        SetAside();
        foreach(var (x,z,k,t) in new[]{(-1.6f,3.8f,.66f,1),(4.0f,9.4f,.70f,1),(-4.0f,8.0f,.62f,0),(6.2f,6.4f,.64f,1),(10.4f,3.6f,.62f,0),(16.4f,9.0f,.66f,1),(20.6f,8.6f,.64f,0),(24.4f,5.0f,.68f,1),(23.0f,-1.6f,.66f,1),(18.6f,-.4f,.60f,0),(28.4f,6.6f,.62f,1),(-19.0f,5.0f,.74f,1),(-27.6f,10.4f,.80f,2),(-22.6f,-1.8f,.62f,1),(-36.0f,8.6f,.66f,1),(-41.6f,2.0f,.66f,1),(6.6f,-15.8f,.70f,1),(11.8f,-21.0f,.64f,0),(-7.0f,-19.4f,.64f,1),(23.0f,-17.6f,.64f,0),(44.0f,.6f,.64f,1),(-60.0f,3.2f,.60f,0)})Parish(x,z,west+(k*100%3-1)*.08f,k,t,R()<.7f?wash:Pick(Lime));

        // Houses: tall and narrow in the valley, stepping up the slopes of Alfama and the Mouraria, regular in the west.
        var row=new Fabric(Style.Lusitan,new(.92f,1.40f),new(1.25f,1.75f),new(0,.03f),.03f,true);var slim=new Fabric(Style.Lusitan,new(.74f,1.05f),new(.95f,1.35f),new(0,.05f),.03f,true);var loose=new Fabric(Style.Lusitan,new(1.0f,1.6f),new(1.1f,1.6f),new(.05f,.4f),.07f);var grand=new Fabric(Style.Lusitan,new(1.5f,2.0f),new(1.3f,1.7f),new(0,.03f),.04f,true);
        Frontage(streets[2].Line,streets[2].Half,grand,Lisboners);foreach(var (line,half) in streets.ToArray()){Frontage(line,half,row,Lisboners);Frontage(line,half,slim,Lisboners);}
        foreach(var (x,z,rx,rz,a) in new[]{(-9f,9f,4f,3f,0f),(-1f,4f,6f,8f,0f),(6f,4f,2.4f,8f,0f),(6f,-6f,2.4f,5f,0f),(20f,7f,7f,5f,.35f),(26f,5f,6f,4f,.4f),(22f,-3f,5f,6f,.1f),(28f,-9f,6f,4f,.2f),(-13f,-7f,4f,5f,0f),(-14f,1f,3f,4f,0f),(-10f,-11f,4f,3f,.2f),(12f,8.6f,5f,2.4f,.2f),(1f,-15f,5f,2f,0f),(33f,1f,3f,5f,.2f)})Quarter(new(x,z),new(rx,rz),a,2.5f,1.9f,slim,1,.22f);
        foreach(var (x,z,rx,rz,a,f) in new[]{(-23f,-3f,5f,8f,0f,.95f),(-29f,8f,12f,3.4f,.1f,.9f),(-43f,3f,9f,3.6f,0f,.75f),(9f,-18f,5f,6f,-.1f,.9f),(-10f,-21f,4f,8f,.1f,.8f),(21f,-19f,5f,6f,.1f,.8f),(41f,1f,6f,4f,.45f,.8f)})Quarter(new(x,z),new(rx,rz),a,2.9f,2.2f,loose,f,.24f);
        for(int i=0;i<5600;i++)
        {
            float x=R(-54,60),z=R(-38,17),a=(R()<.5f?0:PI/2)+R(-.3f,.3f),b=R(.80f,1.25f),d=R(.95f,1.45f);
            if(R()>Lisboners(new(x,z))*.95f||!Fits(x,z,a,b+.04f,d+.04f,.7f))continue;Claim(x,z,a,b,d);Home(Style.Lusitan,x,z,a,b,d,R(-.6f,.4f));
        }
        // Villages and farms in the hills.
        foreach(var (cx,cz,n) in new[]{(-58f,-7f,12),(-34f,-26f,10),(-22f,-34f,8),(2f,-40f,14),(16f,-50f,12),(-30f,-56f,10),(44f,-24f,12),(72f,-30f,14),(88f,-44f,12),(-80f,-14f,10),(-94f,2f,14),(-50f,-48f,8),(34f,-64f,10),(-8f,-76f,12),(-70f,-50f,10),(60f,-60f,10),(-100f,-44f,8),(-116f,0f,10)})
            for(int i=0;i<n*5;i++){var p=new Vector2(cx,cz)+Vector2.FromAngle(R(0,Tau))*5.4f*Sqrt(R());float a=R(-.6f,.6f),b=R(1.4f,2.0f),d=R(1.2f,1.6f);if(!Fits(p.X,p.Y,a,b+.4f,d+.4f,.5f))continue;Claim(p.X,p.Y,a,b+.5f,d+.5f);Home(Style.Lusitan,p.X,p.Y,a,b,d,-1);}
        LayGreat();LayEdge(new(-4,-8),new(38,28),1.8f);

        // White mills on every windy ridge.
        foreach(var (x,z) in new[]{(-29.6f,-13.6f),(-32.6f,-16.8f),(-35.4f,-20.0f),(24.6f,-25.6f),(27.4f,-28.6f),(22.6f,-30.4f),(-54.4f,-16.4f),(-58.0f,-19.0f),(-61.6f,-21.4f),(46.0f,-12.4f),(49.4f,-16.0f),(-6.2f,-29.4f),(-3.0f,-33.0f),(-74,-24),(38,-38),(-18,-44)})if(Settle(x,z,0,2.0f,2.0f)is Vector2 m){Claim(m.X,m.Y,0,1.9f,1.9f);Windmill(m.X,m.Y,R(-.7f,.5f));}
        float Town(Vector2 p)=>Lisboners(p);TreeKind Hill(float k)=>k<.44f?Olive:k<.60f?OakA:k<.74f?Pine:k<.86f?Orchard:Cypress;
        // Orange gardens of the convents and in the courts, vines and olives on the hills.
        foreach(var c in new[]{new Vector3(-70,-4,9),new(-47,-10,6),new(30,-6,6),new(-24,-13,5),new(2,-20,5),new(66,-23,6),new(12,2,5)})Gardens(new(c.X,c.Y),new(c.Z,c.Z*.6f),260,(x,z)=>Plant(R()<.62f?Orchard:R()<.5f?Cypress:Pine,x,z,R(.7f,1.5f)),.42f);
        Gardens(new(8,0),new(30,16),900,(x,z)=>Plant(R()<.6f?Orchard:R()<.5f?Olive:Cypress,x,z,R(.55f,1.1f)),.38f);Gardens(new(-30,0),new(22,16),900,(x,z)=>Plant(Hill(R()),x,z,R(.7f,1.4f)));Gardens(new(4,-26),new(26,12),800,(x,z)=>Plant(Hill(R()),x,z,R(.7f,1.4f)));
        Color[] crops=[new("8a934f"),new("a39a58"),new("c0a964"),new("7f8a48"),new("b59a5c"),new("94794f"),new("8c9a52"),new("cbb36c"),new("a5895a")];
        Farmland(new(-124,-70),new(84,6),new(-2,40),14,8,crops);Farmland(new(-36,-72),new(78,-4),new(2,38),14,8,crops);Farmland(new(46,-72),new(74,-4),new(-2,40),13,8,crops);Farmland(new(-122,-26),new(56,2),new(2,28),10,6,crops);Farmland(new(-44,-32),new(30,-2),new(2,20),6,4,crops);Farmland(new(26,-34),new(38,-2),new(2,18),8,4,crops);Farmland(new(-42,-22),new(16,1),new(0,12),4,3,crops);
        foreach(var c in new Vector3[]{new(-40,-28,5),new(-66,-30,7),new(-88,-34,8),new(-52,-60,8),new(-20,-58,7),new(12,-66,7),new(34,-50,6),new(56,-44,7),new(80,-62,8),new(-104,-14,7),new(-90,-64,9),new(30,-84,8),new(-40,-88,9),new(70,-86,9),new(0,-92,8)})Woodland(new(c.X,c.Y),c.Z,1.5f,(k,y)=>k<.46f?Olive:k<.74f?OakA:Pine,1.0f,1.9f);
        HighForest(p=>p.Y>-50?0:.34f*Rise(84,122,-p.Y),(k,y)=>k<.5f?OakA:k<.8f?Pine:Olive,1.2f,2.2f);
        Scatter(5600,new(-124,-122,248,138),.30f,(k,y)=>Hill(k),Town,.8f,1.7f);
        Avenues(2.2f,k=>k<.5f?Olive:k<.8f?Cypress:Pine);Kitchen(460,Town);Herds(12,Town,Sheep,8,20);Herds(6,Town,Cow,4,9);Traffic(26);Overgrow(.9f,.5f);
        Meadow(.30f,.24f,.10f,Town,.5f);
        Crowd(1.05f);
        void Throng(int n,float x0,float x1,float z0,float z1){for(int i=0;i<n;i++){float x=R(x0,x1),z=R(z0,z1);if(Free(new(x,z),.14f,.05f))Person(x,z);}}
        Throng(150,-6.4f,2.4f,13.7f,17.2f);Throng(120,-5.6f,-1.6f,-10.6f,-3.8f);Throng(90,-6,6,11.2f,13.4f);for(int i=0;i<170;i++){float x=R(-12,34),z=Tagus(x)-R(.5f,2.4f);if(Free(new(x,z),.14f,.05f))Person(x,z);}
    }
}
