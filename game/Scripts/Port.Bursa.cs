using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Bursa around 1600, seen from the plain towards Uludag: the citadel on its rock, the market of the silk merchants
// around the Great Mosque, and the foundations of the first sultans strung along the foot of the mountain.
// The ground is measured and the monuments keep their order from east (left) to west (right); the river in front is pushed closer
// to the town than it runs in truth.
internal sealed partial class Port
{
    // Gokdere comes out of its gorge, passes under the bridge of shops and crosses the plain to the river.
    private static readonly Vector2[] Gokdere=[new(16,-46),new(9.5f,-34),new(6,-27.5f),new(.5f,-21.5f),new(-5.5f,-16),new(-11,-10.5f),new(-14.2f,-5),new(-15.4f,1),new(-16.4f,7),new(-15.2f,13),new(-16.6f,19),new(-17.5f,27)];
    private static readonly Vector2[] Citadel=[new(8.9f,2.4f),new(8.7f,-3.0f),new(11.4f,-6.6f),new(16.8f,-7.4f),new(22.0f,-6.2f),new(24.4f,-2.0f),new(24.6f,3.6f),new(22.6f,8.0f),new(17.6f,9.4f),new(12.4f,8.6f),new(8.9f,2.4f)];

    private static float Bursalis(Vector2 p)
    {
        float most=0;
        foreach(var (x,z,rx,rz) in new[]{(1f,1f,17f,14f),(-21f,-2f,14f,11f),(-39f,0f,11f,12f),(16.5f,1f,10f,9f),(33f,11f,13f,9f),(29f,-3f,8f,7f)})
            most=Max(most,1-Mathf.SmoothStep(.72f,1.08f,new Vector2((p.X-x)/rx,(p.Y-z)/rz).Length()));
        return most;
    }

    private void Bursa()
    {
        const float qibla=.45f;   // South-south-east by the turn of this map.
        var brook=Curve(Gokdere);beds.Add(new([..Gokdere],.75f,1.15f,1.5f));
        var works=new List<Action>();
        // The citadel rock: level on top, steep towards the plain.
        Shelf(16.4f,1.2f,.08f,13.2f,13.4f,.9f,3.0f);
        void Ground(float x,float z,float yaw,float w,float d,float lift,Action build)
        {
            Shelf(x,z,yaw,w,d,lift,1.2f);Claim(x,z,yaw,w+.3f,d+.3f);works.Add(()=>{Revetment(x,z,yaw,w,d,Uludag);build();});
        }
        const float ulu=6.2f;Ground(2.0f,-4.2f,qibla,ulu+1.5f,ulu*.8f+1.7f,-.1f,()=>UluCami(2.0f,-4.2f,qibla,ulu));
        void Convent(float x,float z,float w,bool porch,bool banded,Color wall,int minarets,float lift=.3f,float yaw=qibla)=>Ground(x,z,yaw,w*1.24f,w*1.26f,lift,()=>Lodge(x,z,yaw,w,porch,banded,wall,minarets));
        Convent(-6.4f,-3.2f,3.5f,true,true,Uludag.Darkened(.04f),1,.1f);              // Orhan
        Convent(-23.4f,-6.6f,4.2f,false,false,Marble.Darkened(.07f),2,.5f);         // Yesil
        Convent(-41.4f,4.2f,4.3f,true,false,Uludag.Lightened(.06f),1,.7f);          // Yildirim
        // Muradiye and its garden of tombs share one terrace.
        Shelf(35.6f,9.2f,.12f,13.0f,7.4f,0,1.6f);
        Claim(32.0f,9.4f,qibla,5.0f,5.2f);works.Add(()=>Lodge(32.0f,9.4f,qibla,3.9f,true,true,Uludag.Darkened(.05f),2));
        Claim(38.8f,9.0f,.12f,6.8f,7.4f);works.Add(()=>PrincesGarden(38.8f,9.0f,.12f,6.6f,7.2f,9));
        Ground(-19.0f,-11.4f,.30f,5.0f,5.0f,1.2f,()=>GreenTomb(-19.0f,-11.4f,.30f,1.30f));
        void School(float x,float z,float yaw,float w,float d)=>Ground(x,z,yaw,w,d,.1f,()=>Medrese(x,z,yaw,w,d));
        School(-28.6f,-9.2f,qibla,3.6f,3.2f);School(-46.6f,.8f,qibla,3.6f,3.0f);School(26.6f,11.6f,qibla,3.2f,2.8f);
        // Emir Sultan above the eastern quarters: one dome, a court and two minarets.
        const float emir=3.5f;float deep=ImperialDepth(emir,true,1);
        Ground(-38.2f,-9.8f,qibla,emir*1.34f,deep+.3f,.4f,()=>Imperial(-38.2f,-9.8f,qibla,emir,0,[new(-.50f,1.24f,1.12f,1),new(.50f,1.24f,1.12f,1)],true,1,new Color("cdbfa4")));
        // The first two sultans lie at the edge of the rock, their palace behind them.
        foreach(float x in new[]{13.4f,17.4f}){float at=x;Claim(at,6.0f,0,3.0f,3.0f);works.Add(()=>{mesh.At(Surface(at,6.0f),.1f);Turbe(0,0,1.16f);Stamp(mask,new(at,6.0f),2.4f,2);});}
        works.Add(()=>OldPalace(18.6f,-3.0f));Claim(18.6f,-3.0f,.1f,4.8f,3.4f);
        // Market halls and the inns of the silk merchants.
        // The whole quarter stands on two broad steps, so its lanes run level from gate to gate.
        Shelf(.8f,4.6f,.06f,15.2f,4.8f,-.45f,1.8f);Shelf(.6f,10.0f,.03f,16.0f,4.0f,.35f,1.6f);
        void Hall(float x,float z,float yaw,float w,float d,Action build){Claim(x,z,yaw,w+.2f,d+.2f);works.Add(build);}
        void Inn(float x,float z,float yaw,float w,float d,bool domed)=>Hall(x,z,yaw,w,d,()=>Han(x,z,yaw,w,d,domed));
        Hall(4.4f,4.7f,.06f,7.9f,4.4f,()=>Bedesten(4.4f,4.7f,.06f));
        Inn(-3.8f,4.4f,.06f,6.2f,4.6f,true);Inn(-4.4f,9.9f,.03f,5.4f,3.8f,true);Inn(1.4f,10.0f,.03f,4.8f,3.7f,true);Inn(-11.4f,4.4f,.10f,4.4f,3.8f,false);Inn(6.6f,10.1f,.02f,4.2f,3.5f,false);
        Ground(-10.8f,-6.0f,.2f,5.7f,3.3f,.05f,()=>Hamam(-10.8f,-6.0f,.2f));Ground(-28.8f,-2.0f,.1f,5.7f,3.3f,.05f,()=>Hamam(-28.8f,-2.0f,.1f));
        Shelf(52.4f,14.6f,-.15f,9.4f,8.4f,0,3.2f);Claim(52.4f,14.6f,-.15f,8.6f,7.8f);works.Add(()=>HotBaths(52.4f,14.6f,-.15f));
        void Small(float x,float z,float size){Shelf(x,z,qibla,5.0f*size,6.4f*size,.1f,1.6f);Claim(x,z,qibla,6.0f*size,7.6f*size);works.Add(()=>Mosque(x,z,qibla,size));}
        Small(-10.4f,10.6f,.46f);Small(27.2f,-1.6f,.44f);Small(-33.8f,2.6f,.44f);Small(11.0f,-9.8f,.42f);Small(43.8f,16.4f,.42f);Small(-17.6f,4.4f,.34f);

        for(int i=1;i<brook.Length;i++){var p=brook[i];Stamp(mask,p,1.15f+.12f*Sin(1.7f*p.Y),1);Claim(p.X,p.Y,0,1.5f,1.5f);}
        // The road along the foot of the mountain, the lane of the market, the way up to the citadel and the roads out.
        Street(.58f,new(125,30),new(96,26),new(74,20),new(60,19.6f),new(48,19.2f),new(40,14.6f),new(33,14.6f),new(26.4f,15.0f),new(18,13.4f),new(10.6f,13.0f),new(4.4f,12.9f),new(-1.6f,12.8f),new(-7.6f,12.4f),new(-8.3f,7.2f),new(-7.9f,1.4f),new(-10.8f,-1.6f),new(-14.6f,-2.8f),new(-19,-2.4f),new(-24,-2.0f),new(-25.2f,1.4f),new(-31.5f,.4f),new(-36.4f,-1.0f),new(-41,-1.4f),new(-50,-3.4f),new(-66,-3),new(-90,-10),new(-125,-6));
        Street(.46f,new(-7.9f,1.4f),new(-3.2f,1.0f),new(.6f,1.5f),new(6.4f,1.6f),new(8.9f,2.4f),new(12.4f,2.0f),new(16.6f,2.2f),new(21.2f,2.0f),new(24.4f,1.0f),new(28,1.6f),new(31.4f,4.8f),new(36.6f,3.6f),new(47,6),new(60,10));
        Street(.42f,new(6.4f,1.6f),new(7.5f,-3.0f),new(6.4f,-8.6f),new(.2f,-10.0f),new(-4.6f,-9.2f),new(-7.6f,-8.6f),new(-8.9f,-2.6f));
        Street(.42f,new(6.4f,-8.6f),new(8.4f,-12.2f),new(14.6f,-12.6f),new(20,-10.4f),new(25.4f,-6.2f),new(28,1.6f));
        Street(.40f,new(-19,-2.4f),new(-19.6f,-7.0f),new(-24.2f,-11.4f),new(-30.6f,-12.8f),new(-34,-12.6f),new(-33.8f,-5.4f),new(-36.4f,-1.0f));
        Street(.42f,new(-31.5f,.4f),new(-36.8f,6.8f),new(-41.6f,8.4f),new(-46.4f,6.8f),new(-50,-3.4f));
        Street(.42f,new(-25.2f,1.4f),new(-24.4f,7.4f),new(-21,12.4f),new(-10.8f,14.4f),new(-1.8f,15.4f),new(8,16.6f),new(18,17.4f),new(26.4f,15.0f));
        // Over the river to the port of Mudanya, and up the gorge to the summer pastures.
        Street(.52f,new(-1.6f,12.8f),new(-1.8f,15.4f),new(-2.8f,21),new(-3.2f,27),new(-3.6f,33),new(-7,46),new(-5,64),new(-12,90),new(-10,125));
        Street(.36f,new(-7.6f,-8.6f),new(-8.6f,-15),new(-6.6f,-20.5f),new(-2.6f,-24.5f),new(-3.4f,-31),new(-8,-37));
        Street(.36f,new(-41,-1.4f),new(-43.6f,-10),new(-42,-18),new(-46,-27));

        // Walls of the citadel, Roman below, patched ever since.
        Curtain(Curve(Citadel),1.9f,.56f,new("b0a389"),false,6,.72f);
        foreach(var w in works)w();
        ShopBridge(new(-11.9f,-2.0f),new(-17.6f,-2.8f),Uludag.Darkened(.06f));
        foreach(var line in streets.ToArray())
        {
            // Stone bridges wherever another road meets the brook, and the long one over the river.
            for(int i=2;i<line.Line.Length-2;i++)
            {
                var p=line.Line[i];float off=Off(Gokdere,p);
                if(off>.45f||off>Off(Gokdere,line.Line[i-1])||off>Off(Gokdere,line.Line[i+1])||p.DistanceTo(new(-14.8f,-2.5f))<3)continue;
                var t=(line.Line[i+1]-line.Line[i-1]).Normalized();Span(p-t*2.1f,p+t*2.1f,line.Half*2+.3f,.24f,Uludag.Darkened(.18f),Rubble);
            }
            BridgeAlong(line.Line,line.Half*2+.35f,Uludag.Darkened(.16f),.8f,Rubble);
        }
        SetAside();
        foreach(var (x,z) in new[]{(-15f,8f),(21f,11.6f),(13.6f,-3.4f),(30.6f,-5.4f),(-31f,6.4f),(-34f,-4f),(-1.4f,-13f),(35.4f,17.6f),(-46f,-7f),(8.4f,14.6f),(-27f,4.6f),(20.4f,-13f)})
            if(Settle(x,z,qibla,2.6f,3.4f)is Vector2 m){Claim(m.X,m.Y,qibla,2.7f,3.5f);Mescit(m.X,m.Y,qibla,R()<.6f);}
        foreach(var (x,z,a) in new[]{(-13.2f,1.4f,1.5f),(-18.2f,9.6f,1.45f),(-13.6f,15.6f,1.5f),(-19.4f,16.6f,1.6f),(-8.8f,-12.4f,.8f)})if(Settle(x,z,a,2.6f,2.4f)is Vector2 s){Claim(s.X,s.Y,a,2.6f,2.4f,Way);SilkLines(s.X,s.Y,a,4);}

        var timber=new Fabric(Style.Bosphorus,new(1.25f,2.1f),new(1.3f,1.9f),new(.02f,.26f));
        foreach(var (line,half) in streets.ToArray())Frontage(line,half,timber,Bursalis);
        foreach(var (x,z,rx,rz,a,f) in new[]{(16.5f,1f,7f,7.5f,.08f,1f),(-12f,8.6f,6f,5f,.05f,1f),(-1f,-12f,8f,4.4f,.12f,.95f),(11f,14.6f,10f,3.4f,.06f,1f),(-22f,3.6f,6f,7f,.1f,1f),(-22f,-14f,8f,3.6f,.2f,.85f),(-31f,-6f,6f,7f,.15f,1f),
            (-32f,6f,6.5f,5f,.1f,1f),(-41f,-4.4f,8f,5f,.1f,.95f),(-47f,4f,4.4f,6f,.1f,.85f),(-38f,11f,8f,3f,.08f,.8f),(29f,1f,6f,7f,.1f,1f),(35f,2.4f,8f,4f,.1f,.95f),(28f,17f,8f,3f,.05f,.9f),(40f,16.6f,6f,4f,.1f,.9f),(24f,-9f,8f,3.6f,-.2f,.85f),(12f,-13f,7f,3f,.05f,.85f),(-14f,-14f,4f,4f,.4f,.8f)})
            Quarter(new(x,z),new(rx,rz),a,3.9f,6.6f,timber,f,.30f);
        for(int i=0;i<900;i++)
        {
            float x=R(-54,48),z=R(-17,20),a=R(-.35f,.35f),b=R(1.2f,1.9f),d=R(1.2f,1.8f);
            if(R()>Bursalis(new(x,z))*.8f||!Fits(x,z,a,b+.1f,d+.1f,1.2f))continue;
            Claim(x,z,a,b,d);Home(Style.Bosphorus,x,z,a,b,d,R(-.3f,.7f));
        }
        LayGreat();LayEdge(new(0,3),new(46,14),1.8f);
        Overgrow(.62f,.45f);
        TreeKind Grove(float k)=>k<.22f?Cypress:k<.48f?Plane:k<.72f?Orchard:k<.84f?OakB:Slender;
        void Shade(float x,float z){float k=R();Plant(Grove(k),x,z,k<.22f?R(1.8f,3.1f):R(1.2f,2.3f));}
        Gardens(new(0,0),new(26,17),1700,Shade);Gardens(new(-36,-1),new(20,15),1300,Shade);Gardens(new(34,7),new(17,13),900,Shade);
        // Old planes shade the squares.
        foreach(var (x,z) in new[]{(-1.6f,1.0f),(9.6f,7.6f),(-19.6f,-3.8f),(26.6f,7.4f),(-8.8f,-4.4f)})if(Free(new(x,z),.5f,.1f))Plant(Plane,x,z,R(3.0f,3.6f));
        Cemetery(-46,-14,4,3);Cemetery(24,-15,4,2.6f);Cemetery(-31.6f,12.6f,3.4f,2.4f);Cemetery(46.6f,9.4f,2.6f,3);
        float Town(Vector2 p)=>Bursalis(p);
        // Mulberries for the silkworms on the near plain, wheat and vines beyond them.
        foreach(var (x,z,w,d,t) in new[]{(-48f,14f,12f,9f,.03f),(-34f,16f,11f,8f,.0f),(4f,19f,13f,5f,.02f),(19f,20f,13f,5f,-.02f),(-66f,8f,14f,13f,.05f),(60f,24f,10f,6f,.05f),(10f,36f,16f,9f,.04f),(-30f,40f,17f,8f,-.04f),(36f,33f,12f,8f,.02f),(-14f,40f,5f,9f,.0f)})
            Mulberries(new(x,z),new Vector2(w,0).Rotated(t),new Vector2(0,d).Rotated(t));
        Color[] crops=[new("7c8c46"),new("8d9a4f"),new("c2ad62"),new("6f8544"),new("b3a75a"),new("94795a"),new("cbb870")];
        Farmland(new(10,48),new(26,2),new(-1,20),7,5,crops);Farmland(new(-44,50),new(28,-1),new(1,22),7,5,crops);Farmland(new(44,44),new(28,3),new(-2,24),7,5,crops);Farmland(new(-84,24),new(22,2),new(0,14),6,4,crops);
        Farmland(new(-88,42),new(34,1),new(0,26),8,5,crops);Farmland(new(70,32),new(30,2),new(0,10),7,3,crops);Farmland(new(-80,-12),new(20,0),new(1,16),5,5,crops);Farmland(new(8,74),new(34,0),new(0,20),8,4,crops);Farmland(new(-50,78),new(30,0),new(0,18),7,4,crops);
        Avenues(1.9f,k=>k<.28f?Cypress:k<.72f?Plane:Poplar);Kitchen(700,Town);
        // Poplars and willows keep to the water.
        for(float x=-104;x<104;x+=.8f)foreach(int q in new[]{-1,1})
        {
            if(R()<.42f)continue;float mid=28.5f;for(float z=20;z<42;z+=.5f)if(Inland(x,z)<-1.6f){mid=z;break;}
            float at=mid;while(Inland(x,at)<.7f&&Abs(at-mid)<9)at+=q*.25f;at+=q*R(0,1.6f);if(Free(new(x,at),.4f,.2f))Plant(R()<.45f?Poplar:R()<.6f?Hazel:Elm,x,at,R(1.3f,2.6f));
        }
        TreeKind High(float k,float y)=>y>34?(k<.8f?Pine:Beech):k<.36f?Beech:k<.62f?Oak:k<.78f?OakA:k<.88f?Hedgerow:Pine;
        HighForest(p=>Town(p)>.05f?0:p.Y>14?.05f:.18f+.75f*Rise(-10,-30,p.Y),High);
        foreach(var c in new Vector3[]{new(-60,-20,8),new(-24,-24,8),new(-40,-26,9),new(12,-22,6),new(26,-22,8),new(44,-8,8),new(54,-2,8),new(66,8,8),new(-70,-26,9),new(76,2,9),new(-90,60,7),new(88,52,8),new(-18,56,5),new(40,62,6),new(-6,-36,7),new(40,-28,9)})Woodland(new(c.X,c.Y),c.Z,1.5f,High);
        Scatter(5200,new(-105,-95,215,195),.40f,(k,y)=>k<.16f?Scrub:k<.28f?Bramble:High((k-.28f)/.72f,y),Town);
        Mountains(9000,72,20,(k,y)=>y>40?(k<.8f?Pine:Beech):k<.45f?Beech:k<.75f?Oak:k<.9f?Pine:Thicket,1.2f);
        Crags(2600,.6f);
        Herds(6,Town,Sheep);Herds(3,Town,Cow,5,10);Traffic(34);
        Meadow(.30f,.55f,.46f,Town,.18f);
        Crowd(.85f);
    }
}
