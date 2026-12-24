using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Paris around 1600, seen from the south over the Seine: Our Lady on the island, bridges that are streets, the Louvre half new
// and half castle, the Bastille on the wall of Charles the Fifth and the colleges on the hill of Saint Genevieve.
// Ground, river arms and the places of gates and churches are measured; monuments are drawn larger than they were so that they
// can be read from above. What was only begun in 1600 stands here in scaffolds: the New Bridge, the long gallery, the town hall.
internal sealed partial class Port
{
    private static readonly Vector2[] WallOfCharles=[new(-36.8f,1.6f),new(-37.6f,-2),new(-38,-5.4f),new(-36.2f,-11),new(-32,-17.6f),new(-26,-25.8f),new(-18.6f,-33.6f),new(-10.2f,-39.8f),new(-2.8f,-41.8f),new(6,-43.4f),new(15,-43),new(24.6f,-39.4f),new(32.6f,-31.6f),new(38.6f,-22.4f),new(42.0f,-15.4f),new(44.2f,-9.6f)];
    private static readonly Vector2[] WallOfPhilip=[new(-22.2f,14.4f),new(-19.4f,18.0f),new(-15.7f,21.4f),new(-12.6f,24.5f),new(-9.4f,30.6f),new(-3.6f,37),new(1.2f,40.3f),new(9.6f,40.6f),new(15.4f,38.8f),new(18.1f,36.2f),new(20.6f,31),new(20.8f,26.3f),new(20.9f,22),new(20.4f,19.4f)];
    private static readonly Vector2[] RightBank=[..WallOfCharles,new(45.4f,-1.4f),new(44.6f,4),new(43,9.4f),new(30,6),new(-6,3),new(-36.8f,6.4f)];
    private static readonly Vector2[] LeftBank=[..WallOfPhilip,new(8,18),new(-10,15.6f)];
    private static float Mid(Vector2[] at,float x){if(x<=at[0].X)return at[0].Y;for(int i=1;i<at.Length;i++)if(x<=at[i].X)return Mathf.Lerp(at[i-1].Y,at[i].Y,(x-at[i-1].X)/(at[i].X-at[i-1].X));return at[^1].Y;}
    private static readonly Vector2[] NorthArm=[new(-110,40),new(-90,18.5f),new(-66,11),new(-46,8),new(-30,8.6f),new(-19,6.6f),new(-8,4.8f),new(10,5.1f),new(30,6.4f),new(38,10.3f),new(44,14.8f),new(50,22),new(70,34),new(110,45)];
    private static readonly Vector2[] SouthArm=[new(-110,40),new(-90,18.5f),new(-66,11),new(-46,8.4f),new(-30,9),new(-20,11.2f),new(-14,13.6f),new(-6,16),new(10,17.2f),new(30,16.4f),new(42,18),new(50,22.5f),new(70,34),new(110,45)];
    // Waterlines: the town's northern bank, the university's bank, and both shores of the island.
    private float VilleBank(float x)=>Shoreward(x,Mid(NorthArm,x),-.15f);
    private float UniversityBank(float x)=>Shoreward(x,Mid(SouthArm,x),.15f);
    private float IslandNorth(float x)=>Shoreward(x,Mid(NorthArm,x),.15f);
    private float IslandSouth(float x)=>Shoreward(x,Mid(SouthArm,x),-.15f);
    private float Shoreward(float x,float z,float step){for(int i=0;i<60&&Inland(x,z)<.05f;i++)z+=step;return z;}

    private static float Parisians(Vector2 p)
    {
        float Oval(float x,float z,float rx,float rz,float turn=0){var q=(p-new Vector2(x,z)).Rotated(-turn);return 1-Mathf.SmoothStep(.72f,1.06f,new Vector2(q.X/rx,q.Y/rz).Length());}
        if(p.X is >-13.4f and <16.4f&&p.Y is >6 and <16.4f)return 1;
        // The great villages of the right bank close round the markets; the marsh towards the Temple still has gardens.
        if(Geometry2D.IsPointInPolygon(p,RightBank))return Mathf.Clamp(.46f+.60f*Oval(-3,-15,28,25)-.30f*Oval(32,-26,11,11)-.42f*Oval(-34,-1,3.4f,9),0,1);
        if(Geometry2D.IsPointInPolygon(p,LeftBank))return Mathf.Clamp(.52f+.46f*Oval(0,22,17,9)-.16f*Oval(12,36,8,6),0,1);
        float faubourg=Max(.80f*Oval(-24,29,13,7.4f,.1f),Max(.62f*Oval(-30,18.6f,11,2.6f),.70f*Oval(-47,-11,12,3.2f,.1f)));
        faubourg=Max(faubourg,Max(.72f*Oval(-12.4f,-48,3.4f,9,.1f),.72f*Oval(-2.4f,-50,3.2f,9)));
        faubourg=Max(faubourg,Max(.74f*Oval(61,-9.8f,14,3.8f,.05f),Max(.70f*Oval(25,47,7,12,-.35f),.70f*Oval(2,49,3.6f,9))));
        return Max(faubourg,Max(.62f*Oval(27,31,6,5),Max(.40f*Oval(-31,-26,5,6,.6f),.50f*Oval(18,-50,3.4f,7,-.4f))));
    }

    private void Paris()
    {
        var works=new List<Action>();
        void Ground(float x,float z,float yaw,float w,float d,float lift,Action build){Shelf(x,z,yaw,w,d,lift,1.3f);Claim(x,z,yaw,w+.24f,d+.24f);works.Add(build);}
        void Church(float x,float z,float yaw,Minstrel m,Color stone,Color cover)
        {
            // The tower beside a front of the second kind needs room on the north.
            float wide=m.Nave+2*m.Aisle+.5f,side=m.West==2?Max(.72f,m.Nave*.8f)*.9f:0,fore=m.West==3?.8f:0;var c=new Vector2(-fore/2,-side/2);
            var at=new Vector2(x+c.X*Cos(yaw)+c.Y*Sin(yaw),z-c.X*Sin(yaw)+c.Y*Cos(yaw));Ground(at.X,at.Y,yaw,m.Length+.3f+fore,wide+side,.08f,()=>GothicChurch(x,z,yaw,m,stone,cover));
        }
        void Friars(float x,float z,float yaw,float k,int kind,bool brick=false){float v=.42f*k;Ground(x+v*Sin(yaw),z+v*Cos(yaw),yaw,4.3f*k,5.1f*k,.06f,()=>Convent(x,z,yaw,k,kind,brick));}
        void Mansion(float x,float z,float yaw,float w,float d){if(Fits(x,z,yaw,w,d,.2f)||Settle(x,z,yaw,w,d)is Vector2){var at=Fits(x,z,yaw,w,d,.2f)?new Vector2(x,z):Settle(x,z,yaw,w,d)!.Value;if(at.DistanceTo(new(x,z))>4)return;Claim(at.X,at.Y,yaw,w+.1f,d+.1f);Home(Style.Parisian,at.X,at.Y,yaw,w,d,2);}}
        var stone=new Color("bfb49b");var ash=new Color("5b636a");

        // Bridges first: nothing else may stand on them.
        Crossing change=new(new(-3.3f,1.95f),new(-3.3f,6.75f),1.0f,.98f,5),lady=new(new(.95f,2.6f),new(.95f,6.85f),1.02f,1.0f,5),petit=new(new(1.75f,15.1f),new(1.75f,19.25f),.94f,.96f,3),michel=new(new(-4.1f,14.35f),new(-4.1f,18.35f),.94f,.96f,3);
        Crossing arm=new(new(-15.2f,3.9f),new(-16.24f,8.4f),.98f,1.02f,4),reach=new(new(-16.72f,10.5f),new(-17.6f,14.3f),.98f,1.02f,3);
        foreach(var c in new[]{change,lady,petit,michel})Reserve(c,3.0f);Reserve(reach,2.7f);{var mid=(arm.From+arm.To)/2;Claim(mid.X,mid.Y,Turn(arm),4.9f,2.6f);}
        decks.Add(new(new(-16.48f,9.45f),0,1.96f,2.5f,1.02f));Claim(-16.48f,9.45f,0,2.4f,2.5f);

        // The island: cathedral, bishop's house, palace of the kings.
        Ground(10.0f,11.7f,0,9.5f,4.1f,.22f,()=>NotreDame(10.0f,11.7f));
        Ground(10.6f,14.6f,0,3.6f,.95f,.10f,()=>{mesh.At(Surface(10.6f,14.6f),0);ValoisRange(new(0,0,3.5f,.85f),1.3f,stone,ash,false,[0,1],false,.7f);PepperPot(1.75f,.1f,.34f,1.7f,.9f,stone,ash);});
        Ground(-7.9f,9.6f,0,8.2f,5.4f,.12f,()=>Palais(-7.9f,9.3f));Claim(-8.6f,12.4f,0,4.8f,2.0f);works.Add(()=>SainteChapelle(-8.4f,12.3f));
        // The Louvre, its small and its long gallery, the Tuileries with their garden.
        Ground(-25.7f,-1.0f,0,7.2f,6.9f,.16f,()=>Louvre(-25.7f,-1.0f));
        Ground(-37.6f,3.2f,0,18.6f,1.5f,.10f,()=>GrandeGalerie(-28.4f,-46.9f,3.2f));Claim(-24.6f,3.3f,0,4.8f,1.7f,Way);Ground(-28.4f,2.5f,0,1.1f,.9f,.10f,()=>{mesh.At(Surface(-28.4f,2.5f),0);ValoisRange(new(0,0,1.0f,1.3f),1.45f,new("cfc5ae"),ash,true,[2,3],false,.7f);});
        Ground(-48.6f,-1.4f,PI/2,10.8f,1.9f,.12f,()=>Tuileries(-48.6f,-1.4f,PI/2,10.4f));
        Church(-19.6f,.7f,0,new(3.9f,.86f,1.55f,.46f,2,2.9f,0),stone,ash);   // Saint-Germain-l'Auxerrois
        // Strand Place, the town hall and the parishes of the eastern town.
        Ground(11.4f,-1.0f,0,2.6f,5.0f,.12f,()=>HotelDeVille(11.4f,-1.0f,-PI/2));Church(16.8f,-.5f,0,new(4.6f,.92f,1.95f,.52f,2,3.3f,0),stone,ash);   // Saint-Gervais
        Church(-1.45f,-2.0f,0,new(3.0f,.76f,1.5f,.34f,2,4.4f,0),new("c6bba2"),SeineTile[2]);   // Saint-Jacques of the butchers
        Ground(-3.45f,.1f,0,3.5f,1.8f,.10f,()=>Chatelet(-3.45f,.1f,0,true));
        // Market quarter.
        Church(-16.6f,-15.4f,0,new(6.4f,1.16f,2.65f,.84f,0,0,1.4f,Lead),new("c9bea6"),new("7f898d"));works.Add(()=>{mesh.At(Surface(-16.6f,-15.4f),0);Scaffold(new(-3.2f,0,.3f,2.8f),3,2.7f,2.6f);Gin(-2.9f,2.6f,.9f,1.2f);});   // Saint-Eustache, begun in 1532 and still without its front
        Ground(-12.4f,-9.6f,0,4.6f,1.3f,.05f,()=>MarketHall(-12.4f,-9.6f,0,4.4f,1.15f));Ground(-12.0f,-12.1f,0,4.2f,1.2f,.05f,()=>MarketHall(-12.0f,-12.1f,0,4.0f,1.05f));Ground(-17.2f,-9.2f,PI/2,3.2f,1.2f,.05f,()=>MarketHall(-17.2f,-9.2f,PI/2,3.0f,1.05f));
        Ground(-9.0f,-12.0f,0,1.2f,1.2f,.05f,()=>Pillory(-9.0f,-12.0f));Ground(-7.1f,-8.7f,0,3.9f,3.2f,.12f,()=>Innocents(-7.1f,-8.7f,3.3f,2.7f));
        // Strongholds: the Bastille at the eastern gate, the close of the Temple, Saint Martin in the Fields.
        Ground(45.5f,-4.8f,PI/2,6.6f,3.4f,.15f,()=>Bastille(45.5f,-4.8f,PI/2));Ground(17.2f,-33.2f,0,3.2f,4.0f,.12f,()=>TempleKeep(17.2f,-33.0f));Church(19.9f,-36.0f,0,new(3.0f,.82f,1.35f,.32f,3,2.4f,0,Slate,false,true),new("b7ac94"),ash);
        Friars(4.6f,-32.6f,0,1.12f,1);Ground(36.8f,3.0f,-.12f,6.8f,3.6f,.10f,()=>Arsenal(36.8f,3.0f,-.12f,6.4f));
        Friars(31.0f,.6f,0,.86f,0);Church(29.4f,-3.0f,0,new(3.4f,.80f,1.4f,.36f,2,2.6f,0,Slate,false,true),stone,ash);
        // University: the little fort, abbeys and colleges up the hill.
        Ground(1.75f,21.3f,0,2.8f,1.6f,.08f,()=>Chatelet(1.75f,21.3f,0,false));Ground(-23.6f,13.2f,0,2.1f,2.0f,.20f,()=>TourDeNesle(-23.6f,13.2f));
        Church(-1.05f,21.9f,0,new(3.2f,.74f,1.45f,.40f,2,2.7f,0,Slate,true,true),stone,ash);   // Saint-Séverin
        Friars(-9.2f,18.4f,0,.76f,0);Friars(-7.9f,27.0f,0,.94f,0);Friars(-1.3f,33.4f,0,.80f,0,true);Friars(5.4f,30.6f,.05f,.80f,1);Friars(5.6f,36.4f,0,.78f,0,true);Friars(15.0f,21.6f,.06f,.88f,0);Friars(8.0f,26.2f,.1f,.72f,2);
        Church(12.6f,36.0f,0,new(4.8f,1.0f,1.9f,.48f,2,3.7f,0,Slate,true,true),new("b6ab93"),SeineTile[3]);Church(12.2f,32.6f,0,new(4.4f,.92f,2.1f,.46f,3,3.4f,0),new("c6bba3"),ash);
        Ground(-24.0f,25.0f,0,8.4f,7.4f,.10f,()=>SaintGermain(-24.6f,24.2f));Church(-19.4f,34.2f,0,new(3.6f,.84f,1.35f,.36f,3,2.6f,0,Slate,false,true),stone,ash);
        Friars(28.4f,24.4f,0,1.24f,1);Friars(-7.4f,52.4f,0,1.30f,0);Church(26.0f,46.6f,0,new(3.8f,.84f,1.4f,.36f,3,2.6f,0,Slate,false,true),stone,SeineTile[4]);
        Friars(-55.0f,-81.6f,0,1.16f,1);Friars(66.0f,-14.6f,0,1.06f,1);Ground(11.6f,-72.4f,.2f,3.8f,3.0f,.15f,()=>Montfaucon(11.6f,-72.4f));

        // Strand Place, the churchyard before Our Lady, the maidens' court of the palace, Maubert, the crossing at the Trahoir.
        Street(1.45f,new(6.6f,-1.8f),new(8.2f,-1.6f),new(8.3f,.6f),new(6.8f,.8f));Street(.70f,new(4.5f,10.6f),new(4.5f,12.8f));Street(.62f,new(-3.5f,9.4f),new(-3.6f,11.2f));Street(.80f,new(7.8f,22.4f),new(9.6f,23.2f));Street(.55f,new(-14.8f,-10.9f),new(-9.6f,-10.8f));Street(.5f,new(-14.8f,-10.9f),new(-15.2f,-7.6f),new(-12,-7.4f),new(-9.6f,-7.6f),new(-9.6f,-10.8f));
        // Ground of the horse fair, where the palace of the Tournelles was pulled down.
        Street(1.9f,new(33.6f,-12.0f),new(36,-12.2f),new(38.4f,-12.0f));
        // Quays.
        Vector2[] Along(Func<float,float> edge,float x0,float x1,float back){int n=(int)(Abs(x1-x0)/2)+1;var line=new Vector2[n+1];for(int i=0;i<=n;i++){float x=Mathf.Lerp(x0,x1,i/(float)n);line[i]=new(x,edge(x)+back);}return line;}
        Street(.44f,Along(VilleBank,-22,-17,-1.1f));Street(.44f,Along(VilleBank,-13.4f,-5.4f,-1.0f));Street(.42f,Along(VilleBank,3.4f,42,-1.2f));Street(.40f,Along(VilleBank,-58,-24,-.75f));Street(.42f,Along(UniversityBank,-21.6f,-19,1.2f));Street(.42f,Along(UniversityBank,-15.8f,-12.4f,1.2f));Street(.42f,Along(UniversityBank,4.2f,12,1.0f));Street(.42f,Along(UniversityBank,18.6f,44,1.2f));Street(.36f,Along(UniversityBank,-64,-26,1.2f));
        // The two great ways across the town, north and south.
        Street(.42f,new(-3.4f,1.0f),new(-3.6f,-1),new(-3.9f,-5),new(-4.7f,-12),new(-6.4f,-22),new(-8.6f,-32),new(-10.2f,-39.8f),new(-12.4f,-50),new(-16,-72),new(-20,-96),new(-26,-126));
        Street(.40f,new(.95f,1.4f),new(.8f,-2),new(.5f,-10),new(-.4f,-20),new(-1.4f,-31),new(-2.8f,-41.8f),new(-2.6f,-54),new(1,-74),new(5,-98),new(8,-126));
        Street(.38f,new(1.75f,20.3f),new(1.75f,24),new(1.6f,30),new(1.4f,36),new(1.2f,40.3f),new(1.8f,50),new(3,66),new(6,90),new(8,126));
        Street(.36f,new(-4.1f,19.4f),new(-4.1f,24),new(-3.9f,30),new(-3.6f,37),new(-4.4f,45),new(-9,62),new(-16,86),new(-22,126));
        // Across the island.
        Street(.34f,new(-3.3f,7.9f),new(-3.5f,10),new(-4.0f,13.2f));Street(.34f,new(.95f,8.0f),new(1.2f,10.6f),new(1.7f,14.0f));Street(.32f,new(1.3f,11.7f),new(3.0f,11.7f),new(4.4f,11.7f));Street(.28f,new(1.0f,9.2f),new(4.6f,9.0f),new(9,8.7f),new(14.4f,8.8f));Street(.26f,new(-3.6f,11.8f),new(-1.2f,12.0f),new(1.3f,12.6f));Street(.26f,new(-3.4f,8.8f),new(-1.2f,8.9f),new(1.0f,9.2f));Street(.26f,new(4.5f,12.8f),new(7,14.4f),new(8.2f,14.9f));Street(.40f,new(-10.8f,11.2f),new(-13.6f,10.0f),new(-15.4f,9.6f));
        // From gate to gate: Saint Honoré in the west, Saint Antoine in the east.
        Street(.38f,new(-3.8f,-4.6f),new(-10,-5.4f),new(-19,-5.8f),new(-28,-6.2f),new(-38,-5.4f),new(-47,-9.2f),new(-60,-11.4f),new(-82,-12.6f),new(-104,-9),new(-126,-4));
        Vector2[] east=[new(9,-4.6f),new(14,-4.7f),new(21,-5.0f),new(28,-5.8f),new(36,-8.0f),new(44.2f,-9.6f),new(47.6f,-10.4f),new(52,-10.8f),new(66,-10.0f),new(90,-12),new(126,-15)];Street(.44f,east);Street(.78f,new(27,-5.8f),new(33,-7.0f),new(41.4f,-8.9f));
        Street(.36f,new(7.0f,-3.0f),new(7.8f,-9),new(9.4f,-18),new(11.2f,-28),new(12.4f,-36),new(15,-43),new(19,-54),new(30,-74),new(44,-92),new(58,-112));Street(.32f,new(13.6f,-4.8f),new(15.4f,-12),new(19.4f,-22),new(23.6f,-31),new(24.6f,-39));
        Street(.36f,new(-18.2f,-18.4f),new(-21.6f,-21),new(-26,-25.8f),new(-33,-38),new(-42,-56),new(-48,-68),new(-52.6f,-77));Street(.32f,new(-9.4f,-13.0f),new(-12,-17.6f),new(-18.2f,-18.4f));
        Street(.30f,new(-4.2f,-6.2f),new(.6f,-6.4f),new(7.4f,-6.6f),new(15,-7.8f),new(23,-9.6f),new(31,-11.2f));Street(.28f,new(-5.4f,-15.4f),new(0,-15.8f),new(8.4f,-15.2f),new(16.6f,-15.0f),new(26,-15.6f),new(34,-14.4f));Street(.28f,new(-6.8f,-23.6f),new(-.8f,-23.8f),new(10,-23.4f),new(19.8f,-23.4f),new(30,-23),new(36,-22.6f));
        Street(.28f,new(-6.8f,-23.8f),new(-14,-23.4f),new(-21.6f,-21));Street(.28f,new(-19.8f,-18.4f),new(-25.4f,-15.2f),new(-31.6f,-12.6f),new(-35,-9));Street(.28f,new(-8.2f,-30.6f),new(-14.6f,-29.4f),new(-21.4f,-26.4f));Street(.28f,new(24,-32),new(30,-28),new(34,-20),new(35,-14));
        foreach(var (a,b) in new[]{(new Vector2(-16.4f,2.6f),new Vector2(-15.6f,-5.6f)),(new(-9.8f,1.4f),new(-9.4f,-5.2f)),(new(-12.8f,1.8f),new(-12.4f,-5.4f)),(new(-22,-6.0f),new(-22.8f,-14.8f)),(new(-28.6f,-6.2f),new(-28.4f,-13.8f)),(new(3.2f,-6.4f),new(3.8f,-15.4f)),(new(-1.8f,-6.3f),new(-2.2f,-15.6f)),(new(4.6f,-15.4f),new(5.2f,-23.6f)),(new(13.0f,-15.2f),new(14.2f,-23.4f)),(new(22,-9.4f),new(22.6f,-15.4f)),(new(20.8f,-5.0f),new(20.6f,2.8f)),(new(25.4f,-5.4f),new(25.8f,2.8f)),(new(-3.4f,-15.6f),new(-3.8f,-23.6f)),(new(27.4f,-15.4f),new(28,-23.2f)),(new(9.6f,-28.8f),new(-1.2f,-27.6f)),(new(-15.8f,-23.4f),new(-16.4f,-28.8f))})Street(.25f,a,(a+b)/2+(b-a).Orthogonal().Normalized()*.35f,b);
        // Lanes of the university.
        Street(.32f,new(-4.1f,20.8f),new(-9,21.4f),new(-15.7f,21.4f),new(-20,19.6f),new(-29,18.4f),new(-42,18.0f),new(-60,20.4f),new(-84,28),new(-104,44));Street(.32f,new(-4.0f,24.4f),new(-8,24.0f),new(-12.6f,24.5f),new(-16.6f,29.0f),new(-20,30.6f),new(-28,31.0f),new(-44,33),new(-70,42),new(-98,60));
        Street(.34f,new(1.8f,23.2f),new(5,22.8f),new(9.4f,23.2f),new(12.2f,27.0f),new(15.8f,31.4f),new(18.1f,36.2f),new(21.6f,41.6f),new(24.4f,49),new(28,62),new(32,84),new(38,126));Vector2[] victor=[new(9.4f,23.2f),new(14,25.6f),new(20.8f,26.3f),new(24,28.6f),new(32,31.6f),new(38.4f,34.6f),new(46,39),new(60,47),new(84,58),new(126,72)];Street(.32f,victor);
        Street(.28f,new(-4.0f,30.4f),new(1.6f,29.6f));Street(.28f,new(1.6f,28.0f),new(5,27.8f));Street(.28f,new(1.5f,34.0f),new(8.8f,33.8f),new(9.4f,30.8f),new(12.2f,29.8f),new(14.6f,30));Street(.28f,new(-16.6f,29),new(-16.4f,34),new(-17,40),new(-20,52));Street(.28f,new(1.4f,38.4f),new(8.6f,38.8f));Street(.26f,new(-12.0f,22),new(-12.0f,17.4f));Street(.26f,new(12.0f,23.8f),new(11.6f,19.8f));
        BridgeAlong(Curve(east),1.0f,LutetianOld,.30f);BridgeAlong(Curve(victor),.86f,LutetianOld,.28f);

        Curtain(Curve(WallOfCharles),1.30f,.46f,new("b0a58d"),false,9,.46f);Curtain(Curve([new(45.4f,-1.2f),new(44.8f,3.4f),new(43.4f,8.4f)]),1.30f,.46f,new("b0a58d"),false,9,.46f);Curtain(Curve(WallOfPhilip),1.55f,.40f,new("a79c85"),false,8,.38f,false);
        foreach(var w in works)w();
        Close(17.4f,-34.0f,8.6f,7.6f,.85f,true,LutetianOld);Close(4.6f,-32.2f,6.8f,7.6f,.78f,true,LutetianOld);Close(-23.8f,25.0f,8.8f,8.0f,.85f,true,LutetianOld);Close(28.6f,25.2f,8.0f,8.2f,.65f,false,LutetianOld);Close(-7.4f,53.4f,9.4f,9.6f,.60f,false,LutetianOld);Close(66.0f,-14.4f,7.4f,7.4f,.60f,false,LutetianOld);
        StreetBridge(change,1);StreetBridge(lady,0);StreetBridge(petit,1);StreetBridge(michel,1);
        mesh.At(new(-16.48f,0,9.45f),Turn(reach)-PI/2);mesh.Box(0,-1.4f,0,1.98f,2.40f,2.4f,new("b2a68c"),Paving);Gin(-.2f,1.0f,.5f,1.2f);for(int i=0;i<16;i++){float u=R(-.8f,.8f),v=R(-1.0f,1.0f);mesh.Box(u,1.0f+(i%5==0?.13f:0),v,R(.18f,.30f),.13f,R(.13f,.20f),stone.Lightened(R(0,.14f)),Masonry);}NewBridge(reach,null);NewBridge(arm,i=>i==0);
        // Goods come by water: wine and hay at the Strand, grain below the Châtelet, firewood and stone at the School port.
        Quayside(VilleBank,4.4f,10.6f,-1,16,2,true,0,0,2,2,3,0);Quayside(VilleBank,12,30,-1,16,1,true,0,1,0,1,2,3);Quayside(VilleBank,-21,-5.6f,-1,14,1,true,0,0,1,2,4);Quayside(UniversityBank,5,20,1,9,1,true,0,1,0,2,3);Quayside(UniversityBank,20,44,1,9,0,false,0,2,2,3);Quayside(VilleBank,-60,-24,-1,6,0,false,0,1,3,1);Quayside(UniversityBank,-60,-26,1,6,0,false,0,3,3,1);
        SetAside();
        Mansion(24.4f,-1.2f,PI,2.5f,2.5f);Mansion(18.4f,-18.4f,PI,2.8f,2.9f);Mansion(24.8f,-19.2f,0,2.7f,2.8f);Mansion(31.0f,-18.4f,PI,2.6f,2.7f);Mansion(20.4f,-28.4f,0,2.7f,2.7f);Mansion(11.8f,-12.0f,PI/2,2.5f,2.6f);Mansion(18.6f,-9.8f,0,2.6f,2.6f);Mansion(26.6f,-9.6f,PI,2.5f,2.4f);Mansion(38.6f,-16.8f,PI,2.5f,2.5f);Mansion(-24.4f,-9.6f,0,2.7f,2.7f);Mansion(-31.4f,-9.2f,0,2.7f,2.7f);Mansion(-19.4f,-9.4f,PI,2.5f,2.4f);Mansion(-1.4f,26.6f,PI,2.5f,2.4f);Mansion(-13.4f,19.4f,0,2.3f,2.2f);Mansion(-29.0f,34.4f,PI,2.8f,2.8f);Mansion(-34.6f,21.2f,PI,2.6f,2.6f);Mansion(14.4f,-27.0f,0,2.5f,2.6f);
        foreach(var (x,z,k,t) in new[]{(2.8f,-3.6f,.84f,2),(-6.8f,-18.6f,.80f,3),(-3.4f,-28.6f,.90f,2),(3.0f,-11.2f,.70f,3),(-11.0f,-27.2f,.74f,3),(11.2f,-19.8f,.72f,3),(20.2f,-13.0f,.74f,2),(28.6f,-26.6f,.70f,3),(-22.6f,-18.4f,.70f,3),(-26.6f,-20.2f,.66f,3),(-13.4f,-2.4f,.66f,3),(-1.2f,10.4f,.60f,3),(3.0f,14.2f,.58f,2),(12.6f,7.9f,.52f,3),(-6.8f,22.8f,.72f,2),(11.6f,24.6f,.60f,3),(17.4f,28.8f,.66f,2),(-1.2f,29.8f,.62f,3),(-12.0f,-46.4f,.74f,3),(-4.6f,-49.0f,.74f,2),(57.6f,-7.4f,.78f,3),(24.0f,53.0f,.70f,3),(4.0f,46.4f,.74f,3),(-46.6f,-12.6f,.74f,2),(34.4f,-26.4f,.62f,3),(-16.4f,-34.0f,.60f,3)})
        {
            var m=new Minstrel(3.5f*k,.90f*k,1.62f*k,.42f*k,t,(2.9f+k)*k,0,k*100%4<2?Slate:Tile,false,k*50%3<2);float side=t==2?.9f:0;if(Settle(x,z,0,4.4f*k,2.7f*k+side)is not Vector2 at||at.DistanceTo(new(x,z))>4.2f)continue;
            Claim(at.X,at.Y,0,4.5f*k,2.7f*k+side);GothicChurch(at.X+(t==3?.25f:0),at.Y+side*.4f,0,m,Pick(Liais,.05f).Darkened(.06f),m.Cover==Slate?Pick(Ardoise,.06f):Pick(SeineTile,.06f));
        }

        // Houses: narrow fronts wall to wall along every lane, broader ones with courts between, plaster cottages in the faubourgs.
        var row=new Fabric(Style.Parisian,new(.80f,1.18f),new(1.25f,1.75f),new(0,.02f),.03f,true);var broad=new Fabric(Style.Parisian,new(1.25f,1.75f),new(1.4f,1.9f),new(0,.03f),.03f,true);var slim=new Fabric(Style.Parisian,new(.72f,.98f),new(.95f,1.35f),new(0,.03f),.03f,true);var loose=new Fabric(Style.Parisian,new(1.0f,1.6f),new(1.0f,1.5f),new(.04f,.45f),.06f);
        int nth=0;foreach(var (line,half) in streets.ToArray()){Frontage(line,half,nth++%4==3?broad:row,Parisians);Frontage(line,half,row,Parisians);Frontage(line,half,slim,Parisians);}
        foreach(var (x,z,rx,rz,a) in new[]{(-8f,-20f,7f,6f,.1f),(3f,-10f,5f,5f,0f),(-14f,-2f,5f,4f,0f),(4f,-20f,6f,5f,.1f),(11f,-10f,5f,5f,.1f),(-24f,-12f,6f,4f,.2f),(-2f,-28f,6f,4f,0f),(12f,-20f,5f,6f,.1f),(-15f,-26f,6f,4f,.5f),(22f,-12f,6f,4f,.1f),(22f,-1f,6f,3f,0f),(-8f,24f,5f,4f,0f),(4f,26f,5f,4f,0f),(-2f,11f,6f,3f,0f),(8f,8.6f,7f,1.8f,0f),(14f,29f,5f,5f,.2f),(-6f,-34f,5f,4f,0f),(22f,-24f,6f,5f,.2f)})Quarter(new(x,z),new(rx,rz),a,2.9f,2.6f,R()<.35f?broad:row,1,.21f);
        foreach(var (x,z,rx,rz,a,f) in new[]{(-22f,31f,10f,4f,.1f,.8f),(-46f,-10f,11f,3f,.1f,.75f),(-11f,-47f,4f,7f,.1f,.8f),(-2f,-49f,4f,7f,0f,.8f),(60f,-9f,12f,4f,.05f,.8f),(25f,47f,6f,10f,-.3f,.75f),(30f,-28f,6f,6f,.5f,.55f),(34f,-18f,5f,5f,0f,.55f),(27f,31f,5f,4f,0f,.65f),(16f,34f,4f,5f,.3f,.7f)})Quarter(new(x,z),new(rx,rz),a,3.0f,2.4f,loose,f,.23f);
        for(int i=0;i<7600;i++)
        {
            float x=R(-60,74),z=R(-58,58),a=(R()<.5f?0:PI/2)+R(-.18f,.18f);bool wide=R()<.25f;float b=wide?R(1.3f,1.9f):R(.78f,1.15f),d=wide?R(1.3f,1.9f):R(.95f,1.5f),town=Parisians(new(x,z));
            if(R()>town*.96f||!Fits(x,z,a,b+.03f,d+.03f,.5f))continue;Claim(x,z,a,b,d);Home(Style.Parisian,x,z,a,b,d,R(-.6f,.5f)*town);
        }
        // Villages and farms of the plain of France.
        foreach(var (cx,cz,n) in new[]{(-62f,-74f,8),(-49f,-88f,9),(52f,-92f,10),(66f,-70f,9),(-84f,-36f,9),(-30f,-66f,8),(22f,-88f,9),(38f,-54f,8),(84f,-30f,9),(70f,16f,8),(-52f,40f,9),(-78f,56f,9),(-30f,60f,9),(16f,72f,9),(56f,58f,9),(92f,40f,8),(-98f,-14f,8),(-16f,-92f,8),(94f,-64f,8)})
            for(int i=0;i<n*4;i++){var p=new Vector2(cx,cz)+Vector2.FromAngle(R(0,Tau))*6.2f*Sqrt(R());float a=R(-.6f,.6f)+(R()<.3f?PI/2:0);bool farm=i%4==0;float b=farm?R(2.2f,2.9f):R(1.2f,1.7f),d=farm?R(2.0f,2.6f):R(1.0f,1.4f);if(!Fits(p.X,p.Y,a,b+.3f,d+.3f,.5f))continue;Claim(p.X,p.Y,a,b+.4f,d+.4f);Home(Style.Parisian,p.X,p.Y,a,b,d,farm?-1:-.9f);}
        foreach(var (x,z) in new[]{(-49f,-88f),(52f,-92f),(66f,-70f),(-84f,-36f),(22f,-88f),(84f,-30f),(-52f,40f),(16f,72f),(56f,58f)})if(Settle(x,z,0,2.9f,2.2f)is Vector2 c){Claim(c.X,c.Y,0,2.9f,2.2f);GothicChurch(c.X,c.Y,0,new(2.2f,.66f,1.0f,.26f,3,1.9f,0,Tile,false,true),Liais[2],Pick(SeineTile));}
        LayGreat();LayEdge(new(0,-4),new(44,36),1.8f);

        // Windmills on Montmartre, on the mounds outside the gates and on Belleville.
        foreach(var (x,z) in new[]{(-62f,-80f),(-59f,-85f),(-66f,-83f),(-50f,-80f),(-46f,-84f),(-20f,-44f),(-28f,-36f),(26f,-46f),(34f,-40f),(40f,-86f),(58f,-86f),(-12f,44f),(-18f,46f),(34f,54f),(76f,-20f),(-40f,38f)})if(Settle(x,z,0,2.1f,2.1f)is Vector2 m){Claim(m.X,m.Y,0,2,2);PostMill(m.X,m.Y,R(-.5f,.7f));}
        foreach(var (x,z,a) in new[]{(-6.2f,4.6f,0f),(-8.4f,5.2f,.05f),(3.4f,4.5f,0f),(-1.2f,17.3f,0f),(-7.0f,15.7f,.1f),(5.0f,17.2f,0f),(-11.0f,5.2f,.08f)})if(Inland(x,z)<-.8f)BoatMill(x,z,a);
        // Barges moored in tiers and rafts come down from the Yonne.
        for(int i=0;i<5;i++)Chaland(4.6f+i*1.25f,VilleBank(4.6f+i*1.25f)+1.35f,PI/2+R(-.12f,.12f),i%2,.78f);for(int i=0;i<5;i++)Chaland(13.4f+i*3.4f,VilleBank(13.4f+i*3.4f)+.55f,R(-.06f,.06f),(i*3)%5,.95f);for(int i=0;i<4;i++)Chaland(-21+i*3.1f,VilleBank(-21+i*3.1f)+.55f,R(0,.12f),new[]{4,2,3,1}[i]);
        foreach(var (x,q,l) in new[]{(6.4f,1,3),(10.4f,1,2),(14.8f,1,1),(24f,1,2),(31f,1,0),(39f,1,2),(-28f,1,3),(-36f,1,1),(-46f,1,2),(-24.6f,-1,0),(-33f,-1,1),(-42f,-1,4),(-55f,-1,2),(36.4f,-1,0),(43f,-1,1),(52f,-1,2),(60f,1,3),(68f,-1,1)}){float a=q>0?UniversityBank(x)-.6f:VilleBank(x)+.6f,s=q>0?UniversityBank(x+1)-UniversityBank(x-1):VilleBank(x+1)-VilleBank(x-1);Chaland(x,a,Atan2(-s,2),l);}
        foreach(var (x,z,a,l) in new[]{(-31f,9.2f,-.05f,0),(-51f,8.6f,.1f,3),(9.6f,5.3f,0f,1),(47.6f,18.6f,-.75f,2),(58f,28.2f,-.6f,0),(76f,36f,-.3f,4),(-70f,11.8f,.25f,1),(26f,16.4f,0f,3)})Chaland(x,z,a,l,1.1f);
        TimberRaft(51.6f,23.4f,-.7f,4);TimberRaft(64.4f,31.6f,-.45f,3);TimberRaft(23.6f,5.9f,-.05f,2);TimberRaft(82f,37.6f,-.3f,4);
        HorseFair(36,-12.1f,6.6f,3.2f,34);
        // The meadow islands above the bridges: cows, stacked wood and cloth laid out to bleach.
        for(int i=0;i<12;i++){float x=R(19,39),z=R(9,14);if(Free(new(x,z),.3f,.5f))Cow(x,z);}for(int i=0;i<9;i++){float x=R(19,26.4f),z=R(9,14);if(Fits(x,z,0,1.6f,.5f,.3f)){Claim(x,z,0,1.6f,.5f);mesh.At(Surface(x,z),0);for(int f=0;f<5;f++)for(float u=-.75f;u<=.75f;u+=.085f)mesh.Beam(new(u,.05f+f*.08f,-.22f),new(u,.05f+f*.08f,.22f),.075f,new Color("7d674c").Darkened(R(0,.25f)));}}for(int i=0;i<16;i++){float x=R(28.4f,40),z=R(10.6f,14.4f);if(!Fits(x,z,.1f,2.2f,.42f,.3f))continue;Claim(x,z,.1f,2.2f,.42f);var at=Surface(x,z);mesh.At(at,.1f);mesh.Box(0,.02f,0,2.1f,.03f,.32f,new("e6dfcd"),Cloth);}
        Parterres(-67.5f,-50.4f,-6.4f,4.4f,6,4);Parterres(-14.6f,-11.8f,8.4f,12.0f,1,1);Parterres(-34.6f,-31.6f,-3.8f,1.4f,1,2);

        TreeKind Isle(float k)=>k<.26f?Oak:k<.50f?Elm:k<.70f?Beech:k<.90f?Orchard:Hazel;float Town(Vector2 p)=>Parisians(p);
        // Orchards and vines behind the convents, garden plots of the marsh.
        foreach(var c in new[]{new Vector3(30,-26,9),new(36,-18,6),new(26,-34,6),new(17,-37,5),new(-34,-10,5),new(-31,-24,6),new(-24,36,9),new(-8,31,4),new(12,38,6),new(28,28,7),new(-7,54,8),new(4,-35,5),new(18,30,5),new(66,-15,7),new(-42,-3,4)})Gardens(new(c.X,c.Y),new(c.Z,c.Z*.7f),300,(x,z)=>Plant(R()<.6f?Orchard:R()<.5f?Elm:Bush,x,z,R(.7f,1.3f)),.40f);
        Gardens(new(0,-18),new(40,24),1300,(x,z)=>Plant(R()<.62f?Orchard:Elm,x,z,R(.6f,1.05f)),.38f);Gardens(new(2,29),new(22,12),700,(x,z)=>Plant(R()<.55f?Orchard:Elm,x,z,R(.7f,1.2f)),.38f);
        for(float x=-100;x<100;x+=.9f)foreach(int q in new[]{-1,1}){if(R()<.45f||q<0&&x is >-23 and <43||q>0&&x is >-22 and <22)continue;float z=(q<0?VilleBank(x):UniversityBank(x))+q*R(.5f,1.9f);if(Free(new(x,z),.34f,.05f))Plant(R()<.42f?Willow:R()<.6f?Poplar:Elm,x,z,R(1.1f,2.2f));}
        for(float x=18.6f;x<41;x+=.8f)foreach(int q in new[]{-1,1}){if(R()<.5f)continue;float z=q<0?IslandNorth(x)+.5f:IslandSouth(x)-.5f;if(Free(new(x,z),.3f,.05f))Plant(Willow,x,z,R(.9f,1.6f));}
        Color[] crops=[new("c0a862"),new("b39d58"),new("cdb876"),new("8f9c50"),new("7a8f45"),new("a5a45e"),new("8a7250"),new("6c8541"),new("c9b26c")];
        // Vines on the southern slopes of Montmartre and Belleville, corn on the plain, greens under the walls.
        void Vines(float x,float z,float w,float d,float turn){Vector2 Q(float u,float v)=>new Vector2(x,z)+new Vector2(u*w/2,v*d/2).Rotated(turn);for(float u=-1;u<=1;u+=.1f)for(float v=-1;v<=1;v+=.1f){var p=Q(u,v);if(!Cell(p.X,p.Y,out int at)||plan[at]!=Open||DryLand(p.X,p.Y)<.4f)return;}Claim(x,z,-turn,w,d);CropField(Q(-1,1),Q(1,1),Q(1,-1),Q(-1,-1),crops[0],true,false);}
        for(int i=0;i<210;i++){int k=i%3;var c=k==0?new Vector2(-55,-74):k==1?new(58,-82):new(-2,60);Vines(c.X+R(-17,17),c.Y+R(-9,9),R(3,5.4f),R(2.2f,3.8f),R(-.2f,.2f));}
        Farmland(new(-124,-72),new(96,4),new(-2,48),17,9,crops);Farmland(new(-24,-86),new(92,-4),new(2,38),16,7,crops);Farmland(new(-122,-24),new(68,4),new(0,34),12,7,crops);Farmland(new(42,-50),new(82,-4),new(0,44),14,8,crops);Farmland(new(48,-2),new(76,2),new(0,28),13,6,crops);Farmland(new(-34,-60),new(64,-2),new(4,14),12,3,crops);
        Farmland(new(-92,22),new(62,0),new(2,40),11,8,crops);Farmland(new(-32,40),new(56,2),new(2,42),10,8,crops);Farmland(new(34,38),new(88,16),new(-4,44),14,8,crops);Farmland(new(-100,64),new(70,2),new(0,40),11,7,crops);Farmland(new(-30,84),new(120,4),new(0,34),18,6,crops);
        foreach(var c in new Vector3[]{new(-88,-56,7),new(-104,-76,9),new(-74,-92,8),new(-30,-84,5),new(6,-100,8),new(34,-104,9),new(78,-88,9),new(96,-94,9),new(90,-48,7),new(104,-20,7),new(80,8,5),new(-86,8,7),new(-108,20,8),new(-62,62,7),new(-34,74,7),new(36,76,7),new(72,74,8),new(-96,84,8),new(6,96,8),new(108,60,7)})Woodland(new(c.X,c.Y),c.Z,1.5f,(k,y)=>Isle(k*.88f),1.3f,2.5f);
        HighForest(p=>p.Y>-60?0:.55f*Rise(92,124,-p.Y),(k,y)=>k<.45f?Oak:k<.8f?Beech:Elm,1.5f,2.6f);
        Scatter(4600,new(-124,-122,248,244),.28f,(k,y)=>Isle(k),Town,1.0f,2.0f);
        Avenues(1.8f,k=>k<.66f?Elm:k<.84f?Oak:Poplar);Kitchen(700,Town);Herds(11,Town,Sheep,8,20);Herds(8,Town,Cow,4,10);Traffic(34);
        Meadow(.10f,.30f,.06f,Town,.9f);
        Crowd(1.0f);
        void Throng(int n,float x0,float x1,float z0,float z1){for(int i=0;i<n;i++){float x=R(x0,x1),z=R(z0,z1);if(Free(new(x,z),.13f,.05f))Person(x,z);}}
        Throng(110,5,9.8f,-3.2f,2.2f);Throng(60,3.7f,5.4f,9.8f,13.6f);Throng(80,-15.4f,-9,-11.6f,-7);Throng(30,-4.2f,-2.8f,8.8f,11.8f);Throng(40,6.8f,10.4f,21.6f,24);Throng(40,32,40,-14,-10);for(int i=0;i<150;i++){float x=R(-22,42),z=VilleBank(x)-R(.3f,2.0f);if(Free(new(x,z),.13f,.05f))Person(x,z);}for(int i=0;i<90;i++){float x=R(-24,40),z=UniversityBank(x)+R(.3f,2.0f);if(Free(new(x,z),.13f,.05f))Person(x,z);}
    }
}
