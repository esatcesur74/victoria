using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// London around 1600, seen from Southwark: playhouses and inns on the near bank, the bridge with its houses, the city between
// the Tower and St Paul's inside the old wall, palaces along the Strand, windmills and cloth frames in the fields behind.
// The ground is measured and the monuments stand where they stood; their size is exaggerated against it.
internal sealed partial class Port
{
    private static readonly Vector2[] CityWall=[new(-27.2f,-1.6f),new(-26.2f,-6),new(-25.2f,-10.4f),new(-24.8f,-13.4f),new(-24.4f,-16.6f),new(-23.6f,-20),new(-19,-21.0f),new(-14.2f,-21.1f),new(-13.2f,-24),new(-12.4f,-27),new(-8.5f,-26.6f),new(-3.4f,-28.8f),new(1.9f,-30.2f),new(10,-28.4f),new(17.7f,-25.3f),new(24.4f,-22.4f),new(29.3f,-18.1f),new(31.8f,-12),new(32.8f,-7.8f)];
    private static readonly Vector2[] InsideWall=[..CityWall,new(29,-4),new(28,3),new(-26,2)];
    private static readonly Vector2[] Midstream=[new(-58,26),new(-54,15.6f),new(-45,8.6f),new(-30.2f,5),new(-14.4f,4.6f),new(-1.5f,5.2f),new(9.3f,6.6f),new(25.5f,9.6f),new(37.5f,11.8f),new(52,16),new(69.1f,17.4f),new(88.8f,7),new(108,-6)];
    private static float Thames(float x)
    {
        if(x<=Midstream[0].X)return Midstream[0].Y;
        for(int i=1;i<Midstream.Length;i++)if(x<=Midstream[i].X)return Mathf.Lerp(Midstream[i-1].Y,Midstream[i].Y,(x-Midstream[i-1].X)/(Midstream[i].X-Midstream[i-1].X));
        return Midstream[^1].Y;
    }
    // First land north and south of midstream.
    private float CityBank(float x){float z=Thames(x);for(int i=0;i<60&&Inland(x,z)<.05f;i++)z-=.2f;return z;}
    private float SurreyBank(float x){float z=Thames(x);for(int i=0;i<60&&Inland(x,z)<.05f;i++)z+=.2f;return z;}

    private static float Londoners(Vector2 p)
    {
        if(Geometry2D.IsPointInPolygon(p,InsideWall))return 1;
        float Oval(float x,float z,float rx,float rz,float turn=0){var q=(p-new Vector2(x,z)).Rotated(-turn);return 1-Mathf.SmoothStep(.72f,1.06f,new Vector2(q.X/rx,q.Y/rz).Length());}
        float suburb=Max(.95f*Oval(-34,-9,13,8),Max(.80f*Oval(-50,-7,11,7,-.5f),.72f*Oval(-38,-18.6f,17,4.2f)));
        suburb=Max(suburb,Max(.88f*Oval(-10,-31.5f,9,6.5f),Max(.82f*Oval(20.4f,-33,4.6f,11,-.2f),.80f*Oval(37,-20,10,4.6f,.35f))));
        suburb=Max(suburb,Max(.74f*Oval(46,-1,9,4.6f,.3f),Max(.60f*Oval(62,6,11,2.6f,.25f),.75f*Oval(-17.5f,-31,3.6f,9,.1f))));
        float south=Max(.90f*Oval(9,24,10,8),Max(.80f*Oval(4,33,5,13,.12f),Max(.72f*Oval(-7,14.4f,15,3.2f),.74f*Oval(25,19.6f,15,4,.22f))));
        return Max(Max(suburb,south),.66f*Oval(-68,38,6,14));
    }

    private void London()
    {
        const float east=.14f;   // Churches look to the east by the turn of this map.
        var rag=new Color("a39b88");var works=new List<Action>();
        void Ground(float x,float z,float yaw,float w,float d,float lift,Action build){Shelf(x,z,yaw,w,d,lift,1.3f);Claim(x,z,yaw,w+.3f,d+.3f);works.Add(build);}
        // The bridge comes first: nothing else may stand on it.
        {
            var mid=(BridgeSouth+BridgeNorth)/2;var way=BridgeNorth-BridgeSouth;float yaw=Atan2(-way.Y,way.X),l=way.Length();
            decks.Add(new(mid,yaw,l,2.0f,BridgeDeck));Claim(mid.X,mid.Y,yaw,l+.6f,4.4f);
        }
        Ground(-16.0f,-11.2f,east,11.2f,5.4f,.25f,()=>Cathedral(-16.0f,-11.2f,east,new(10.0f,1.75f,2.35f,6.3f,.3f,.72f),new("aca491"),true,true));
        Ground(-3.7f,-19.4f,east,5.4f,2.9f,.05f,()=>GreatHall(-3.7f,-19.8f,east,4.8f,1.7f,1.65f,Caen,Masonry,new("6d7274"),Slate));
        Ground(7.2f,-16.2f,.08f,4.8f,4.4f,.05f,()=>RoyalExchange(7.2f,-16.2f,.08f));
        // The Tower stands on its own mound inside the ditch.
        var tower=new Vector2(33.9f,-.1f);Shelf(33.6f,-.3f,0,5.6f,5.0f,.35f,1.6f);
        Claim(33.4f,-.5f,east,4.4f,4.2f);works.Add(()=>WhiteTower(33.4f,-.5f,east));Claim(31.9f,-2.3f,east,2.2f,1.0f);
        Ground(5.2f,15.6f,east,6.4f,3.6f,.05f,()=>Cathedral(5.2f,15.6f,east,new(5.6f,1.25f,1.65f,4.5f,.2f,.50f),new("a59d8a"),false,false));   // St Mary Overy
        Ground(-18.6f,CityBank(-18.6f)-1.9f,0,4.4f,3.0f,.10f,()=>TudorPalace(-18.6f,CityBank(-18.6f)-1.9f,0,4.2f,2.8f,2.0f,rag,Rubble,true));          // Baynard's Castle
        Ground(-27.0f-3.6f,-3.2f,-.05f,4.2f,3.6f,.05f,()=>TudorPalace(-30.6f,-3.2f,-.05f,4.0f,3.4f,1.45f,TudorBrick[0],Brick));                         // Bridewell
        // Lawyers and lords between the river and the Strand.
        Ground(-37.6f,-3.2f,east,3.4f,1.9f,.05f,()=>GreatHall(-37.6f,-3.4f,east,3.0f,1.25f,1.25f,TudorBrick[1],Brick,PegTile[1],Tile));
        void Lord(float x,float w,float d,Color wall,int layer){float z=CityBank(x)-2.6f-d/2,yaw=Atan2(-(CityBank(x+1)-CityBank(x-1)),2);Ground(x,z,yaw,w,d,.05f,()=>TudorPalace(x,z,yaw,w,d,1.45f,wall,layer));}
        Lord(-43.4f,3.6f,3.2f,TudorBrick[3],Brick);Lord(-48.6f,4.2f,3.6f,new("b9b09d"),Masonry);Lord(-53.6f,3.4f,3.2f,TudorBrick[1],Brick);
        // Westminster: abbey, hall and the old palace by the water.
        Ground(-70.6f,45.0f,east,8.8f,4.6f,.10f,()=>Cathedral(-70.6f,45.0f,east,new(8.2f,1.35f,2.5f,3.7f,.8f,.50f),new("b3ab99"),true,false));
        Ground(-64.8f,40.6f,PI/2+east,3.8f,2.4f,.05f,()=>GreatHall(-64.8f,40.6f,PI/2+east,3.6f,1.5f,1.5f,Caen,Masonry,new("6f7577"),Lead));
        Ground(-68.4f,30.4f,.1f,5.4f,4.2f,.05f,()=>TudorPalace(-68.4f,30.4f,.1f,5.2f,4.0f,1.55f,TudorBrick[0],Brick));                                 // Whitehall
        if(Settle(-50.6f,53.6f,.2f,4.4f,3.6f)is Vector2 see)Ground(see.X,see.Y,.2f,4.2f,3.4f,.05f,()=>TudorPalace(see.X,see.Y,.2f,4.0f,3.2f,1.4f,TudorBrick[1],Brick)); // Lambeth
        Ground(-22.6f,-31.4f,east,4.4f,3.8f,.05f,()=>TudorPalace(-22.6f,-31.4f,east,4.2f,3.6f,1.35f,rag,Rubble));                                     // Charterhouse
        // Bankside: the Globe, the Rose, the Swan further up and the bear garden between them.
        void Play(float x,float z,float r,float h,string flag,bool thatch){Shelf(x,z,0,r*2,r*2,0,1);Claim(x,z,0,r*2.1f,r*2.1f);Claim(x,z,PI/4,r*1.9f,r*1.9f);works.Add(()=>Playhouse(x,z,0,r,h,new(flag),thatch));}
        Play(-5.0f,18.0f,1.95f,2.15f,"c8b98e",true);Play(-10.6f,15.8f,1.60f,1.95f,"a83a2c",true);Play(-15.8f,17.2f,1.35f,1.35f,"3f5f8a",false);Play(-27.4f,16.4f,1.85f,2.05f,"e2d8bd",false);

        // Cheapside and Cornhill, the long way from Newgate to Aldgate.
        Street(.62f,new(-13.2f,-15.2f),new(-9,-14.4f),new(-3,-13.6f),new(2.0f,-13.2f));
        Street(.46f,new(-128,-30),new(-96,-23),new(-62,-19.4f),new(-44,-18.8f),new(-32,-17.4f),new(-24.4f,-16.6f),new(-19,-15.7f),new(-13.2f,-15.2f));
        Street(.46f,new(2.0f,-13.2f),new(7,-13.1f),new(13.6f,-14.1f),new(21,-15.6f),new(29.3f,-18.1f),new(37,-20.6f),new(54,-26.4f),new(84,-37),new(126,-50));
        // Bridge foot, Fish Street Hill, Gracechurch Street, Bishopsgate.
        Street(.46f,BridgeNorth+(BridgeNorth-BridgeSouth).Normalized()*.4f,new(10.8f,-3.4f),new(12.0f,-8.6f),new(13.6f,-14.1f),new(16.0f,-20),new(17.7f,-25.3f),new(20.2f,-32),new(23.4f,-46),new(29,-70),new(33,-126));
        Street(.46f,BridgeSouth-(BridgeNorth-BridgeSouth).Normalized()*.4f,new(7.7f,14.6f),new(8.4f,19),new(7.6f,25),new(5.2f,33),new(2,45),new(-3,62),new(-14,92),new(-22,124));
        // Ludgate, Fleet Street and the Strand to Charing Cross and Westminster.
        Street(.46f,new(-13.2f,-15.2f),new(-21.8f,-13.4f),new(-22.8f,-10.8f),new(-25.2f,-10.4f),new(-31,-9.6f),new(-39,-8.8f),new(-47,-5.4f),new(-55,.6f),new(-62.4f,8),new(-67.4f,15.6f),new(-70.4f,24),new(-72.4f,34),new(-76.4f,43),new(-80,56),new(-90,84),new(-104,124));
        Street(.42f,new(-67.4f,15.6f),new(-78,12),new(-98,10),new(-128,14));
        // Watling Street, Candlewick Street, Eastcheap and Tower Street.
        Street(.40f,new(-9.6f,-9.6f),new(-3,-8.4f),new(4,-7.6f),new(12.0f,-7.6f),new(18,-6.0f),new(23.4f,-4.6f),new(28.0f,-4.4f));
        Street(.42f,[..Enumerable.Range(0,26).Select(i=>-25f+i*2.05f).Where(x=>x is <-21.4f or >-15.6f).Select(x=>new Vector2(x,CityBank(x)-2.7f))]);
        // Lanes down to the wharves and up to the gates.
        Street(.38f,new(-8.6f,-14.3f),new(-8.2f,-20),new(-8.5f,-26.6f),new(-9.4f,-33),new(-10.6f,-44),new(-16,-66),new(-22,-92),new(-24,-126));
        Street(.38f,new(-13.2f,-15.2f),new(-13.6f,-18.2f),new(-14.2f,-21.1f),new(-16,-28),new(-18.4f,-38),new(-26,-58),new(-37,-88),new(-60,-126));
        Street(.36f,new(1.4f,-13.3f),new(1.6f,-21),new(1.9f,-30.2f),new(1.0f,-38),new(-10.6f,-44));Street(.34f,new(-4.6f,-13.8f),new(-4.2f,-17.2f));
        foreach(var (a,b) in new[]{(-11.4f,-9.9f),(-6.4f,-9.0f),(-1.0f,-8.2f),(4.6f,-7.6f),(15.6f,-6.8f),(20.6f,-5.4f),(25.4f,-4.5f)})Street(.30f,new(a,b),new(a+.3f,(b+CityBank(a))/2),new(a+.2f,CityBank(a)-.8f));
        Street(.32f,new(-5.4f,-8.8f),new(-5.6f,-13.9f));Street(.32f,new(4.4f,-7.6f),new(4.0f,-13.2f));Street(.32f,new(18.4f,-6.0f),new(18.8f,-10),new(19.6f,-15.2f));Street(.32f,new(24.4f,-4.6f),new(24.8f,-10),new(26.0f,-16.8f));
        Street(.32f,new(8.0f,-19.0f),new(8.6f,-24),new(9.6f,-27.4f));Street(.32f,new(20.6f,-15.6f),new(21.6f,-19),new(23.4f,-21.6f));
        foreach(float x in new[]{-37f,-46.4f,-55.4f})Street(.28f,new(x,x>-40?-8.9f:x>-50?-5.6f:1.0f),new(x+.1f,CityBank(x)-.7f));
        // Beyond Aldgate Postern to St Katharine's, Ratcliff and Limehouse.
        Street(.40f,new(37,-20.6f),new(38.8f,-13),new(41.6f,-7),new(44.4f,-1.4f),new(50,2.4f),new(60,6),new(74,7.4f),new(92,-8),new(126,-22));Street(.34f,[..Enumerable.Range(0,12).Select(i=>43.6f+i*2.2f).Select(x=>new Vector2(x,CityBank(x)-1.9f))]);
        // Southwark: Bankside, Tooley Street and Long Lane.
        Street(.42f,[..Enumerable.Range(0,21).Select(i=>5.0f-i*2.0f).Select(x=>new Vector2(x,SurreyBank(x)+1.9f))]);Street(.42f,[new(7.7f,14.6f),..Enumerable.Range(0,19).Select(i=>12f+i*2.4f).Select(x=>new Vector2(x,SurreyBank(x)+2.4f))]);
        Street(.36f,new(5.2f,33),new(14,34.4f),new(24,37),new(38,40),new(60,38),new(90,44),new(124,58));Street(.34f,new(7.6f,25),new(-2,24.6f),new(-14,24),new(-28,24.8f),new(-44,30),new(-50,50),new(-60,84));Street(.32f,new(-5.4f,14.6f),new(-7.6f,19.4f),new(-8.4f,24.3f));
        foreach(var line in new[]{streets[1].Line,streets[5].Line,streets[7].Line})BridgeAlong(line,1.1f,rag,.55f,Rubble);

        // Wall and ditch, each gate in the colour of its stone.
        foreach(var (x,z,yaw,tall,round) in new[]{(-25.2f,-10.4f,-PI/2+.1f,2.7f,false),(-24.4f,-16.6f,-PI/2+.05f,2.9f,true),(-14.2f,-21.1f,PI-.1f,2.8f,false),(-8.5f,-26.6f,PI,2.5f,false),(1.9f,-30.2f,PI,2.2f,false),(17.7f,-25.3f,PI-.4f,2.7f,true),(29.3f,-18.1f,PI-1.25f,2.8f,true)})
        {
            // The road runs on beneath the arch.
            Claim(x,z,yaw,2.1f,1.3f);works.Add(()=>LondonGate(x,z,yaw,tall,round,rag.Darkened(tall%.2f)));
        }
        Curtain(Curve(CityWall),1.65f,.50f,rag,true,8,.55f,false,.4f,1.22f);
        TowerOfLondon(tower);
        foreach(var w in works)w();LondonBridge();
        ParishChurch(31.9f,-2.3f,east,.68f,0,rag);
        QueensCross(-6.6f,-14.0f,1.0f,true);Claim(-6.6f,-14.0f,0,.9f,.9f);Conduit(-.4f,-13.4f,.05f);Claim(-.4f,-13.4f,0,1.1f,.8f);QueensCross(-66.0f,14.0f,1.15f,false);Claim(-66.0f,14.0f,0,1.2f,1.2f);

        // The river front: stairs, cranes at the Vintry, wool and cloth at the Custom House.
        foreach(float x in new[]{-13.4f,-8.8f,1.4f,15.8f,21.4f,24.8f,47.0f,56.0f})Wharf(x,R(1.3f,2.0f),CityBank(x)-.35f);foreach(float x in new[]{-3.6f,-12.6f,16.4f,27.0f,38.0f})Wharf(x,R(1.2f,1.8f),SurreyBank(x)+.35f,PI);
        foreach(float x in new[]{-41.0f,-46.2f,-51.2f,-55.6f,-23.6f})Wharf(x,1.5f,CityBank(x)-.3f);
        foreach(var (x,w) in new[]{(21.6f,4.6f),(-8.8f,3.0f)})if(Settle(x,CityBank(x)-1.6f,0,w,1.5f)is Vector2 q){Claim(q.X,q.Y,0,w,1.5f);ArcadeRange(q.X,q.Y,0,w,1.4f,2,.78f,TudorBrick[1],Caen,Brick,PegTile[2]);foreach(int e in new[]{-1,1})Turret(e*w/2,.6f,.20f,2.0f,TudorBrick[1],Brick);}
        Quayside(CityBank,-14,8,-1,14,3,true,0,0,0,1,4,3);Quayside(CityBank,12,28,-1,20,3,true,0,0,0,1,4,2);Quayside(CityBank,42,72,-1,16,2,false,8,4,0,1,3);Quayside(SurreyBank,12,44,1,12,1,false,8,5,0,1,2,3);Quayside(SurreyBank,-30,3,1,5,0,false,9,4,0,1);
        SetAside();

        // Parish churches, close as chimneys inside the wall. St Mary-le-Bow has the arched lantern.
        ParishChurches();
        void ParishChurches()
        {
            int n=0;
            foreach(var (x,z,k,kind) in new[]{(-5.0f,-11.0f,1.0f,3),(-10.6f,-17.4f,.86f,0),(-11.6f,-6.4f,.88f,1),(-20.4f,-6.6f,.86f,0),(-1.4f,-10.6f,.84f,2),(-6.8f,-6.4f,.86f,0),(1.4f,-6.0f,.84f,1),(6.8f,-9.8f,.92f,0),(9.0f,-5.2f,.92f,2),(14.4f,-3.8f,.90f,1),(15.6f,-10.6f,.88f,0),(21.4f,-7.8f,.94f,2),(27.0f,-7.2f,.92f,0),(23.0f,-12.6f,.86f,1),(13.6f,-19.6f,.90f,0),(12.4f,-24.0f,.84f,2),(20.4f,-21.0f,.86f,0),(4.4f,-23.4f,.84f,0),(-6.4f,-22.6f,.86f,1),(-18.4f,-18.4f,.94f,0),(-8.8f,-29.6f,1.02f,0),(-20.6f,-24.4f,.96f,0),(-28.4f,-18.6f,.96f,0),(-31.4f,-7.0f,.98f,2),(-42.2f,-9.6f,.92f,0),(-49.2f,-7.2f,.90f,1),(-70.4f,12.2f,.86f,0),(19.4f,-29.2f,.98f,0),(33.2f,-20.4f,.96f,2),(24.6f,-41.0f,.9f,1),(11.0f,18.6f,.96f,2),(3.4f,27.6f,.92f,0),(30.6f,24.6f,.94f,0),(47.4f,-3.6f,.92f,0),(66.0f,4.2f,.9f,2),(-9.4f,-91,1.0f,2),(-36.0f,-86,1.0f,0),(56,-42,1.0f,0),(-72.4f,48.8f,.76f,0),(-86,-19,1.0f,2)})
            {
                n++;if(Settle(x,z,east,3.2f*k,1.9f*k)is not Vector2 at||at.DistanceTo(new(x,z))>4.8f)continue;
                Claim(at.X,at.Y,east,3.4f*k,2.1f*k);ParishChurch(at.X,at.Y,east,k,kind,n%3==0?Caen:n%3==1?rag:rag.Darkened(.08f));
            }
        }
        // Halls of the companies behind the shops, storehouses near the river.
        foreach(var (x,z) in new[]{(-6.4f,-16.8f),(1.0f,-17.4f),(9.6f,-11.0f),(-1.8f,-5.8f),(17.2f,-16.8f),(-16.0f,-16.8f),(24.0f,-17.6f),(11.2f,-21.4f)})if(Settle(x,z,east,3.0f,1.7f)is Vector2 h&&h.DistanceTo(new(x,z))<4){Claim(h.X,h.Y,east,3.1f,2.0f);GreatHall(h.X,h.Y-.2f,east,2.5f,1.05f,1.15f,R()<.5f?TudorBrick[random.Next(4)]:Caen,R()<.5f?Brick:Masonry,Pick(PegTile),Tile);}

        // Houses: tall and narrow, wall to wall along the streets, a second row in the yards.
        var row=new Fabric(Style.Tudor,new(.95f,1.45f),new(1.35f,1.9f),new(0,.03f),.03f,true);var slim=new Fabric(Style.Tudor,new(.80f,1.10f),new(1.05f,1.45f),new(0,.05f),.03f,true);var loose=new Fabric(Style.Tudor,new(1.0f,1.6f),new(1.2f,1.7f),new(.05f,.5f),.08f);
        foreach(var (line,half) in streets.ToArray()){Frontage(line,half,row,Londoners);Frontage(line,half,slim,Londoners);}
        foreach(var (x,z,rx,rz,a) in new[]{(-20f,-5.4f,5f,3.4f,0f),(-11f,-6f,5f,3.4f,.05f),(-2.4f,-6f,5f,3.2f,.05f),(4f,-5f,5f,2.6f,.1f),(16f,-3.4f,5f,2.4f,.1f),(23f,-7.6f,6f,3.4f,.1f),(16f,-10f,5f,4f,.1f),(8f,-10f,4f,3f,.05f),(0f,-10.6f,5f,2.4f,.05f),(-6f,-11f,4f,2.4f,.05f),(-19f,-18.4f,5f,2.6f,.05f),(-11f,-18.6f,4f,4f,.1f),(-10f,-23.6f,4f,3f,.1f),(-3f,-24.4f,5f,4f,.1f),(5.4f,-22.6f,5f,5f,.1f),(12.4f,-19f,4f,5f,.1f),(12f,-25f,5f,3f,.1f),(22f,-19.4f,6f,3f,.2f),(27f,-12.6f,4f,5f,.1f)})Quarter(new(x,z),new(rx,rz),a,3.2f,4.8f,row,1,.25f);
        foreach(var (x,z,rx,rz,a,f) in new[]{(-34f,-6.4f,7f,2.6f,.05f,.9f),(-34f,-13f,8f,3f,.05f,.9f),(-46f,-11f,7f,3f,.3f,.75f),(-38f,-21f,12f,2.6f,.05f,.7f),(-10f,-31f,7f,5f,.1f,.85f),(20f,-33f,4f,8f,-.2f,.8f),(37f,-18f,8f,4f,-.3f,.8f),(46f,-2f,7f,3.4f,-.3f,.8f),(9f,20f,8f,6f,.1f,.9f),(5f,31f,4f,9f,.1f,.75f),(-8f,20.6f,9f,3f,0f,.6f),(24f,20f,11f,3f,-.2f,.75f),(-73f,37f,4f,9f,.1f,.65f)})Quarter(new(x,z),new(rx,rz),a,3.6f,5.4f,row,f,.27f);
        for(int i=0;i<5200;i++)
        {
            float x=R(-58,58),z=R(-42,42),a=(R()<.5f?0:PI/2)+east+R(-.12f,.12f),b=R(.85f,1.35f),d=R(1.0f,1.6f);
            if(R()>Londoners(new(x,z))*.95f||!Fits(x,z,a,b+.04f,d+.04f,.7f))continue;Claim(x,z,a,b,d);Home(Style.Tudor,x,z,a,b,d,R(-.6f,.4f));
        }
        // Villages in the fields: Islington, Hoxton, Stepney, Bermondsey, Lambeth Marsh, Kensington way.
        foreach(var (cx,cz,n) in new[]{(-37f,-84f,20),(-9f,-88f,12),(56f,-40f,16),(24f,-58f,14),(31f,41f,18),(72f,2f,14),(-40f,34f,10),(-86f,-20f,14),(-98f,9f,10),(-8f,72f,14),(60f,40f,12),(92f,-10f,14),(-62f,-46f,8),(94f,46f,12),(-26f,-108f,12),(-84f,80f,12)})
            for(int i=0;i<n*5;i++){var p=new Vector2(cx,cz)+Vector2.FromAngle(R(0,Tau))*5.2f*Sqrt(R());float a=R(-.6f,.6f),b=R(1.3f,1.9f),d=R(1.2f,1.6f);if(!Fits(p.X,p.Y,a,b+.4f,d+.4f,.5f))continue;Claim(p.X,p.Y,a,b+.5f,d+.5f);Home(Style.Tudor,p.X,p.Y,a,b,d,R()<.6f?-1:.2f);}
        LayGreat();LayEdge(new(-2,-4),new(38,34),1.7f);

        // Windmills on the mounds of Finsbury, in St George's Fields and on the way to the marshes.
        foreach(var (x,z) in new[]{(-2.6f,-40f),(3.6f,-43f),(8.4f,-39f),(-26f,34f),(-34f,42f),(66f,-8f),(20f,52f),(-54f,-34f),(44f,-44f)})if(Settle(x,z,0,2.2f,2.2f)is Vector2 m){Claim(m.X,m.Y,0,2,2);PostMill(m.X,m.Y,R(-.4f,.8f));}
        // Cloth on the tenters of Moorfields, Spitalfields and Southwark.
        for(int i=0,done=0;i<900&&done<26;i++){int k=i%4;float x=k==0?R(-2,14):k==1?R(26,44):k==2?R(-30,0):R(12,40),z=k==0?R(-38,-31):k==1?R(-46,-28):k==2?R(26,40):R(26,38);if(Londoners(new(x,z))<.3f&&Tenters(x,z,R(-.3f,.3f),random.Next(2,6)))done++;}
        TreeKind Shire(float k)=>k<.32f?Oak:k<.56f?Elm:k<.74f?Beech:k<.88f?Orchard:Hazel;
        float Town(Vector2 p)=>Londoners(p);
        // Walled gardens of the great houses and orchards behind the lanes.
        foreach(var c in new[]{new Vector3(-48,-1,9),new(-38,-1,5),new(-70,36,8),new(-24,-34,7),new(-20,21,10),new(32,-1,5)})Gardens(new(c.X,c.Y),new(c.Z,c.Z*.6f),260,(x,z)=>Plant(R()<.6f?Orchard:R()<.5f?Elm:Bush,x,z,R(.7f,1.3f)),.42f);
        Gardens(new(0,-10),new(32,20),900,(x,z)=>Plant(R()<.6f?Orchard:Elm,x,z,R(.6f,1.05f)),.40f);Gardens(new(6,22),new(26,14),800,(x,z)=>Plant(Shire(R()),x,z,R(.8f,1.5f)));Gardens(new(-40,-12),new(24,14),900,(x,z)=>Plant(Shire(R()),x,z,R(.8f,1.5f)));
        Color[] crops=[new("6f8a44"),new("7f9a4e"),new("8fa254"),new("a9a35c"),new("c2ab66"),new("5f7a3c"),new("8a7452"),new("9aa85a"),new("b8a45e")];
        // Hedged closes and strips north of the wall, meadows and market gardens south of the river.
        Farmland(new(-124,-76),new(94,8),new(-2,46),17,9,crops);Farmland(new(-20,-84),new(82,-4),new(2,46),15,9,crops);Farmland(new(-122,-28),new(62,3),new(0,30),11,6,crops);Farmland(new(40,-46),new(84,-6),new(-2,40),14,7,crops);
        Farmland(new(-4,-44),new(22,1),new(0,9),5,3,crops);Farmland(new(-48,26),new(48,-1),new(2,36),9,7,crops);Farmland(new(10,38),new(64,-2),new(2,44),12,8,crops);Farmland(new(-46,64),new(56,2),new(2,44),10,8,crops);Farmland(new(34,24),new(50,2),new(2,16),9,3,crops);Farmland(new(-126,24),new(46,0),new(2,60),8,10,crops);Farmland(new(66,50),new(56,2),new(0,46),9,7,crops);
        foreach(var c in new Vector3[]{new(-48,-44,5),new(-24,-52,4),new(10,-60,5),new(40,-62,6),new(-70,-62,7),new(-94,-48,6),new(72,-58,7),new(-60,-90,8),new(0,-100,8),new(40,-96,9),new(84,-86,9),new(-100,-86,9),new(-92,30,6),new(-36,54,5),new(24,68,7),new(56,62,6),new(-70,72,7),new(92,68,7),new(100,-30,6),new(-110,56,8),new(4,88,8),new(48,96,8)})Woodland(new(c.X,c.Y),c.Z,1.5f,(k,y)=>Shire(k*.86f),1.3f,2.4f);
        HighForest(p=>p.Y>-46?0:.62f*Rise(84,122,-p.Y),(k,y)=>k<.45f?Oak:k<.8f?Beech:Elm,1.5f,2.6f);
        Scatter(5200,new(-124,-122,248,244),.30f,(k,y)=>Shire(k),Town,1.0f,2.1f);
        Avenues(1.8f,k=>k<.62f?Elm:k<.86f?Oak:Poplar);Kitchen(420,Town);
        Herds(12,Town,Sheep,8,20);Herds(9,Town,Cow,5,11);Traffic(26);
        Meadow(.07f,.32f,.06f,Town,1.0f);
        Crowd(1.0f);
        for(int i=0;i<120;i++){float x=R(-12.6f,2),z=-14.2f+R(-.6f,1.1f);if(Free(new(x,z),.14f,.05f))Person(x,z);}
        for(int i=0;i<90;i++){float x=R(-30,28),z=SurreyBank(x)+R(.5f,2.6f);if(Free(new(x,z),.14f,.05f))Person(x,z);}
        for(int i=0;i<160;i++){float x=R(-14,28),z=CityBank(x)-R(.4f,2.4f);if(Free(new(x,z),.14f,.05f))Person(x,z);}
    }
}
