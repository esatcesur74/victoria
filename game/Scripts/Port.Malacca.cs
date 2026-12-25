using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Malacca about 1600, seen from the roads: the walled Portuguese town round the hill of the Jesuits, the old castle at the river
// mouth, across the bridge the rich quarter of Upeh behind its stockade, fishermen's Ilher to the east, pile houses upstream,
// and forest on every side. Hills, river and shore are measured; houses and monuments are drawn larger than the walls they stand in.
internal sealed partial class Port
{
    private static readonly Vector2[] MalaccaRing=[new(-8.6f,-1.6f),new(-9.6f,-8),new(-11.2f,-15.4f),new(-12.4f,-22),new(-11.0f,-30),new(-1,-32.6f),new(10,-34.6f),new(19.4f,-29.6f),new(27,-23),new(25.4f,-11),new(23.4f,.2f),new(12,2.6f),new(1.4f,3.2f)];
    // Waterline of the straits.
    private float Strait(float x){float z=44;for(int i=0;i<400&&Inland(x,z)<.05f;i++)z-=.2f;return z;}
    // Middle of the river at a given depth inland, followed bend by bend from the mouth.
    private float[]? course;
    private Vector2 RiverAt(float z)
    {
        if(course==null)
        {
            course=new float[280];float x=-13;
            for(int i=0;i<course.Length;i++)
            {
                float at=5-i*.5f;
                for(int k=0;k<3;k++){float a=x,b=x;while(Inland(a,at)<0&&a>x-5)a-=.2f;while(Inland(b,at)<0&&b<x+5)b+=.2f;if(b-a>.3f)x=(a+b)/2;}
                if(Inland(x,at)>=0)for(float o=.3f;o<4;o+=.3f){if(Inland(x-o,at)<0){x-=o;break;}if(Inland(x+o,at)<0){x+=o;break;}}
                course[i]=x;
            }
        }
        float f=Mathf.Clamp((5-z)*2,0,course.Length-1.01f);int n=(int)f;return new(Mathf.Lerp(course[n],course[n+1],f-n),z);
    }
    private static float Malaccans(Vector2 p)
    {
        if(Geometry2D.IsPointInPolygon(p,MalaccaRing)){float hill=new Vector2((p.X-4.4f)/9.6f,(p.Y+12.8f)/8.4f).Length();return hill<1?.10f:1;}
        float Oval(float x,float z,float rx,float rz,float turn=0){var q=(p-new Vector2(x,z)).Rotated(-turn);return 1-Mathf.SmoothStep(.70f,1.08f,new Vector2(q.X/rx,q.Y/rz).Length());}
        float upeh=Max(1.0f*Oval(-30,-3,17,11),Max(.92f*Oval(-56,-3,22,9),.80f*Oval(-33,-17,15,9,.2f))),sabak=.62f*Oval(-26,-34,6,16,.5f);
        return Max(Max(upeh,sabak),Max(.72f*Oval(42,-7,14,6.4f,.12f),.52f*Oval(72,-14,22,6.6f,.22f)));
    }

    private void MalaccaFortress(Action<Action> later)
    {
        float Top(Vector2 p,float h=2.05f){float g=-1;for(int i=0;i<12;i++){var q=p+Vector2.FromAngle(Tau*i/12)*1.4f;g=Max(g,GroundAt(q.X,q.Y));}return g+h;}
        // Corners in the order of the walk: along the sea to the east, up the land side, back along the river.
        Vector2 pedro=new(-8.0f,-2.0f),iago=new(23.6f,.4f),virgens=new(27.2f,-22.6f),deus=new(10,-34.4f),domingos=new(-10.6f,-30.4f),customs=new(-11.6f,-15.6f);
        Vector2 sea=new(20.2f,1.6f),antonio=new(25.6f,-11.4f);float tp=Top(pedro,2.3f),ti=Top(iago,2.3f),tv=Top(virgens,2.2f),td=Top(deus,2.2f),to=Top(domingos,2.2f),tc=Top(customs);
        later(()=>
        {
            Vector2 mid=new(7,3.0f);Scarp(pedro+new Vector2(1.4f,1.6f),mid,tp-.3f,Top(mid,1.9f),1.2f);Scarp(mid,iago+new Vector2(-1.0f,.9f),Top(mid,1.9f),ti-.3f,1.2f,sea+new Vector2(-1.8f,.55f));
            Scarp(iago,antonio,ti-.3f,Top(antonio,1.9f),1.2f);Scarp(antonio,virgens,Top(antonio,1.9f),tv-.3f,1.2f,antonio+new Vector2(.2f,-1.4f));Scarp(virgens,deus,tv-.3f,td-.3f,1.2f);Scarp(deus,domingos,td-.3f,to-.3f,1.2f);Scarp(domingos,customs,to-.3f,tc-.1f,1.1f,customs+new Vector2(-.05f,-.9f));Scarp(customs,pedro+new Vector2(-.6f,-1.2f),tc-.1f,tp-.3f,1.1f);
            SeaGate(sea+new Vector2(-1.8f,.55f),-.06f,Top(sea,1.9f),true);SeaGate(antonio+new Vector2(.2f,-1.4f),PI/2-.10f,Top(antonio,1.9f),false);SeaGate(customs+new Vector2(-.05f,-.9f),-PI/2+.06f,tc,true);
            // Bastions: a drum by the river, arrowheads on the land side, a broad battery to the sea.
            DrumTower(pedro,2.0f,tp,-1.6f);Vector2 V(float x,float z)=>new(x,z);
            Baluarte([iago+V(-1.9f,1.3f),iago+V(1.0f,2.7f),iago+V(2.9f,.2f),iago+V(1.7f,-2.2f),iago+V(-1.3f,-1.5f)],ti,5,1,true);
            Baluarte([virgens+V(-.4f,1.9f),virgens+V(1.9f,1.3f),virgens+V(3.0f,-1.6f),virgens+V(.2f,-2.5f),virgens+V(-1.7f,-.9f)],tv,4,2,false);
            Baluarte([deus+V(-1.8f,1.2f),deus+V(1.9f,1.0f),deus+V(2.4f,-1.4f),deus+V(.1f,-3.1f),deus+V(-2.2f,-1.3f)],td,4,3,true,"c9a23a");
            Baluarte([domingos+V(-1.5f,1.8f),domingos+V(1.3f,1.2f),domingos+V(1.2f,-1.5f),domingos+V(-1.4f,-2.6f),domingos+V(-2.6f,-.4f)],to,4,3,false);
        });
        foreach(var p in new[]{pedro,iago,virgens,deus,domingos})Claim(p.X,p.Y,0,4.6f,4.6f);
        Vector2[] ring=[pedro,new(7,3),iago,antonio,virgens,deus,domingos,customs,pedro];for(int i=1;i<ring.Length;i++){var m=(ring[i-1]+ring[i])/2;var t=ring[i]-ring[i-1];Claim(m.X,m.Y,Atan2(-t.Y,t.X),t.Length(),2.0f);}
    }

    private void Malacca()
    {
        var works=new List<Action>();var white=Chunam[0];var pale=Chunam[1];var tile=StraitsTile[1];
        void Ground(float x,float z,float yaw,float w,float d,float lift,Action build){Shelf(x,z,yaw,w,d,lift,1.4f);Claim(x,z,yaw,w+.3f,d+.3f);works.Add(build);}
        void Friars(float x,float z,float yaw,float k,int towers,Color wall,int hand=1){float u=hand*1.55f*k;var c=new Vector2(x+u*Cos(yaw),z-u*Sin(yaw));Ground(c.X,c.Y,yaw,5.4f*k,4.4f*k,.08f,()=>Friary(x,z,yaw,k,towers,wall,false,false,hand));}
        void Parish(float x,float z,float yaw,float k,int towers){Ground(x,z,yaw,2.6f*k,4.4f*k,.05f,()=>LisbonChurch(x,z,yaw,k,towers,white,Pick(StraitsTile,.05f)));}
        // The hill of the Jesuits: church and college on the levelled top, where every ship sees them first.
        float crest=4.7f+Measured(4,-13);terraces.Add(new(new(3.9f,-12.6f),0,9.6f,7.0f,crest,7.4f));Claim(4.4f,-12.6f,0,8.2f,6.6f);works.Add(()=>Friary(2.2f,-12.4f,0,1.42f,1,white));
        // A stair climbs to its door from the street by the sea.
        works.Add(()=>{for(int i=0;i<26;i++){float z=-7.6f+i*.22f,y=GroundAt(2.2f,z);mesh.At(new(2.2f,y,z));mesh.Box(0,-.5f,0,1.5f,.56f,.24f,Granite.Darkened(R(0,.06f)),Masonry);foreach(int q in new[]{-1,1})if(i%5==0){mesh.Box(q*.86f,-.4f,0,.20f,.86f,.20f,Chunam[0],Plaster);mesh.Dome(new(q*.86f,.46f,0),.12f,.12f,Chunam[0],Plaster,8,3);}}});Claim(2.2f,-5.0f,0,1.8f,6.0f,Way);
        // The castle by the river and the customs house outside the walls.
        Shelf(-4.0f,-5.6f,.06f,6.4f,5.8f,.10f,2.8f);Claim(-4.0f,-5.6f,.06f,6.7f,6.1f);works.Add(()=>AFamosa(new(-4.0f,-5.6f),.06f));
        // Cathedral, palace of the bishop, council house, house of mercy with its hospital, Dominicans and Augustinians.
        Ground(-5.4f,-25.6f,PI/2,3.7f,6.2f,.06f,()=>LisbonChurch(-5.4f,-25.6f,PI/2,1.36f,2,white,tile));
        Ground(-6.0f,-20.6f,0,4.6f,1.9f,.04f,()=>ArcadeRange(-6.0f,-20.6f,0,4.4f,1.6f,2,.84f,pale,Lioz,Plaster,tile));
        Ground(-7.8f,-11.9f,PI/2,3.4f,1.8f,.04f,()=>ArcadeRange(-7.8f,-11.9f,PI/2,3.2f,1.5f,2,.90f,white,Lioz,Plaster,tile));
        Parish(9.8f,-.8f,0,.80f,1);Ground(13.4f,-1.2f,0,4.2f,2.0f,.04f,()=>ArcadeRange(13.4f,-1.2f,0,4.0f,1.7f,2,.76f,pale,Lioz,Plaster,tile));
        Friars(6.2f,-28.8f,PI/2,.86f,1,pale,-1);Friars(19.2f,-17.6f,-PI/2,.86f,1,white,-1);
        MalaccaFortress(works.Add);
        // Customs terrace on the bank between bridge and river mouth.
        // Friars of Saint Francis on the hill of the Chinese, with the well at its foot.
        works.Add(()=>Friary(23.4f,-89.4f,0,1.10f,1,white));Claim(25.2f,-89.4f,0,7,6);works.Add(()=>HillWell(16.4f,-79.4f));Claim(16.4f,-79.4f,0,3,3);
        // Parishes of the suburbs.
        Parish(-46.0f,-6.6f,0,.82f,1);Parish(-33.4f,-21.6f,0,.70f,0);Parish(46.6f,-10.4f,0,.74f,1);Parish(-24.2f,-41.4f,PI/2,.62f,0);

        // Streets. Inside: the straight street from the bridge to the sea gate, a ring round the hill, lanes between.
        Vector2 west=new(-18.6f,-16.9f),east=new(-11.6f,-16.5f);
        Street(.40f,new(-11.4f,-16.5f),new(-8.6f,-16.2f),new(-6.4f,-15.2f),new(-6.2f,-10.2f),new(-.4f,-1.6f),new(6.6f,1.0f),new(13,1.0f),new(18.4f,1.4f));Street(.34f,new(-8.6f,-16.2f),new(-8.8f,-22.2f),new(-8.6f,-28.2f),new(-1,-30.4f),new(8.6f,-31.6f),new(15.6f,-27.4f),new(22.8f,-22.4f),new(22.8f,-12.8f),new(20.8f,-4),new(18.4f,1.2f));
        Street(.34f,new(25.4f,-12.8f),new(22.8f,-12.8f),new(16.4f,-12.2f),new(14.4f,-6),new(12.0f,1.0f));Street(.28f,new(-8.6f,-22.4f),new(-2,-22.4f),new(6,-23.0f),new(13,-22.4f),new(22.8f,-20.6f));Street(.28f,new(6,-23),new(5.8f,-30.6f));Street(.28f,new(13,-22.4f),new(14.6f,-16.6f),new(15.4f,-12.2f));Street(.26f,new(13.4f,-6.4f),new(21,-6.4f));
        // Across the bridge: the bazaar of the Javanese, two long streets by the sea, the lanes of the Kelings and the Chinese.
        Street(.62f,new(-18.4f,-16.9f),new(-19.6f,-12),new(-19.8f,-6),new(-19.2f,1.4f));
        Street(.42f,new(-19.4f,1.2f),new(-34,1.0f),new(-50,.6f),new(-66,.8f),new(-86,1.4f),new(-104,3.0f),new(-126,10));Street(.42f,new(-19.8f,-5),new(-34,-5.2f),new(-50,-5.0f),new(-66,-4.6f),new(-85,-4.2f));Street(.34f,new(-19.8f,-10.8f),new(-34,-11.4f),new(-50,-11.0f),new(-66,-9.6f));Street(.32f,new(-18.6f,-17),new(-30,-17.2f),new(-42,-17.2f),new(-52,-15.4f));Street(.30f,new(-22,-25),new(-32,-25.2f),new(-42,-23));
        foreach(float x in new[]{-27.0f,-35.4f,-43.0f,-50.6f,-58.4f,-66.6f,-75f})Street(.28f,new(x,2.6f),new(x-.2f,-5),new(x,x>-52?-17.2f:-10));Street(.32f,new(-20.4f,-17),new(-22.4f,-25),new(-28.4f,-36),new(-35.4f,-49),new(-46,-66),new(-60,-104),new(-90,-128));
        // Ways into the country: to Ilher along the beach, to Bukit China, to Naning and Batu Pahat.
        Street(.38f,new(18.4f,1.6f),new(26.8f,3.4f),new(32,-1.4f),new(44,-4.8f),new(56,-7.4f),new(70,-10.6f),new(92,-16),new(126,-28));Street(.34f,new(25.6f,-12.8f),new(33,-13),new(46,-14.2f),new(56.4f,-15.4f),new(70,-19),new(92,-28),new(126,-46));Street(.32f,new(33,-13),new(32,-30),new(26,-50),new(18,-70),new(17.6f,-80),new(20.4f,-85.4f));Street(.30f,new(26,-50),new(44,-66),new(58,-90),new(66,-126));Street(.30f,new(-75,-10),new(-78,-26),new(-90,-52),new(-104,-90));

        foreach(var w in works)w();
        StraitsBridge(west,east,1.7f);BridgeAlong(Curve([new(44,-4.8f),new(56,-7.4f),new(70,-10.6f)]),1.0f,Laterite[3],.25f);BridgeAlong(Curve([new(46,-14.2f),new(56.4f,-15.4f),new(70,-19)]),.9f,Laterite[3],.25f);
        // Terrace of the customs house on the river front below the gate.
        float cu=-15.2f;{while(Inland(cu,-9.4f)<.5f&&cu<-9)cu+=.1f;}
        // The line of Tranqueira: bank and stockade from the beach to the river, with the bastion of the Bendahara at the bend.
        Stockade([new(-88.4f,4.6f),new(-88,-8),new(-84,-19),new(-70,-26.4f),new(-54,-31),new(-42,-37),new(-36.2f,-45.4f)],new(-88.2f,1.6f),new(-88,-4.2f),new(-79.4f,-21.6f));{Vector2 b=new(-86.4f,-16.6f);float t=GroundAt(b.X,b.Y)+1.8f;Baluarte([b+new Vector2(-2.0f,1.6f),b+new Vector2(1.8f,1.4f),b+new Vector2(1.8f,-1.8f),b+new Vector2(-1.2f,-2.2f),b+new Vector2(-2.8f,-.4f)],t,4,4,true);}
        // Works on the water.
        foreach(var (x,l) in new[]{(-22.4f,3.0f),(-31.0f,2.4f),(-40.4f,2.2f),(-54.2f,2.0f),(-70.4f,1.9f),(30.6f,1.9f),(50.4f,1.8f)})Wharf(x,l,Strait(x)-.4f);
        Quayside(Strait,-46,-18,-1,16,2,false,2,0,0,1,2,3,4);Quayside(Strait,-84,-46,-1,8,0,false,8,6,0,1,3);Quayside(Strait,27,86,-1,4,0,false,10,16,0,1);

        SetAside();LayGreat();
        // Houses. Portuguese inside the walls; Keling and Chinese merchants wall to wall by the bridge; palm houses among trees beyond.
        var town=new Fabric(Style.Lusitan,new(.95f,1.45f),new(1.2f,1.7f),new(0,.05f),.05f,true);var rich=new Fabric(Style.Malay,new(1.2f,1.9f),new(1.9f,2.5f),new(0,.05f),.10f,true);var shops=new Fabric(Style.Malay,new(.95f,1.4f),new(1.8f,2.4f),new(0,.04f),.08f,true);var palms=new Fabric(Style.Malay,new(1.4f,2.1f),new(1.7f,2.4f),new(.15f,.7f),.14f);
        foreach(var (line,half) in streets.ToArray()){bool inside=Geometry2D.IsPointInPolygon(line[line.Length/2],MalaccaRing);if(inside)Frontage(line,half,town,p=>Geometry2D.IsPointInPolygon(p,MalaccaRing)?Malaccans(p):0);else{Frontage(line,half,half>.36f?rich:shops,p=>p.X is <-17 and >-60&&p.Y>-20?Malaccans(p):0);Frontage(line,half,palms,p=>Malaccans(p)*.9f);}}
        foreach(var (x,z,rx,rz) in new[]{(16f,-24f,6f,4f),(0f,-28f,6f,3f),(20f,-9f,3f,7f),(-8f,-20f,3f,8f),(8f,-1.4f,6f,2f)})Quarter(new(x,z),new(rx,rz),0,2.8f,2.2f,town,.95f,.22f);
        void Lot(float x,float z,float w,float d,float wealth,float yaw=0){Vector2? at=Fits(x,z,yaw,w,d,.3f)?new(x,z):Settle(x,z,yaw,w,d);if(at is not Vector2 p||p.DistanceTo(new(x,z))>5)return;Claim(p.X,p.Y,yaw,w+.12f,d+.12f);Home(Style.Malay,p.X,p.Y,yaw,w,d,wealth);}
        foreach(var (x,z,a) in new[]{(-30.6f,4.4f,PI),(-38.6f,4.2f,PI),(-46.6f,4.0f,PI),(-24.0f,-14.0f,0f)})Lot(x,z,3.2f,1.8f,3,a);foreach(var (x,z) in new[]{(-62.4f,-1.6f),(-70.6f,-1.4f),(-78.6f,-1.2f),(-54.4f,-8.2f),(-62.4f,-7.4f),(-46.8f,-20.8f),(-71,-8),(36,-18f),(-79f,-8f)})Lot(x,z,4.6f,4.4f,2.4f);
        for(int i=0;i<9000;i++)
        {
            float x=R(-88,96),z=R(-54,8),t=Malaccans(new(x,z));if(R()>t*.92f)continue;bool inside=Geometry2D.IsPointInPolygon(new(x,z),MalaccaRing);float b=inside?R(.85f,1.3f):R(1.15f,1.8f),d=inside?R(1.0f,1.4f):R(1.35f,2.1f),a=inside?PI/2*random.Next(4):R(-.35f,.35f)+(R()<.3f?PI/2:0);
            if(!Fits(x,z,a,b+(inside?.05f:.3f),d+(inside?.05f:.3f),inside?.9f:.45f))continue;Claim(x,z,a,b,d);bool shore=x>26&&z>Strait(x)-4.5f;Home(inside?Style.Lusitan:Style.Malay,x,z,a,b,d,shore?-.95f:R(-.7f,.35f));
        }
        // Pile houses of Sabak over both banks of the river.
        for(int i=0;i<900;i++){float z=R(-86,-19);var c=RiverAt(z);int q=R()<.5f?-1:1;float x=c.X;while(Inland(x,z)<-.15f&&Abs(x-c.X)<7)x+=q*.15f;x-=q*R(.0f,.5f);if(z>-34&&q>0)continue;float yaw=q>0?-PI/2:PI/2;if(!Cell(x,z,out int at)||plan[at]==Built)continue;if(afloat.Any(p=>p.DistanceTo(new(x,z))<1.75f))continue;afloat.Add(new(x,z));Claim(x,z,yaw,1.5f,1.8f);mesh.At(new(x,.25f,z),yaw+R(-.1f,.1f));var shared=random;random=new(HashCode(x,z));MalayHome(9,R(1.3f,1.6f),R(1.7f,2.0f),0);random=shared;}
        afloat.Clear();
        // Orchards with a house in each, the dusuns that the townspeople kept up river and along the roads.
        foreach(var (cx,cz,n) in new[]{(-60f,-34f,8),(-76f,-40f,8),(-50f,-46f,7),(-66f,-58f,8),(-92f,-24f,8),(-104f,-8f,8),(-14f,-46f,7),(-30f,-66f,8),(-16f,-62f,7),(0f,-46f,8),(14f,-46f,8),(40f,-28f,8),(50f,-40f,8),(38f,-52f,7),(66f,-32f,9),(82f,-40f,8),(98f,-24f,8),(110f,-46f,8),(-6f,-78f,7),(-28f,-92f,8),(44f,-78f,8),(70f,-60f,8),(-84f,-76f,8),(-48f,-90f,7),(60f,-104f,8),(-110f,-34f,7),(0f,-106f,8),(94f,-66f,8)})
            for(int i=0;i<n*4;i++){var p=new Vector2(cx,cz)+Vector2.FromAngle(R(0,Tau))*6.5f*Sqrt(R());bool farm=i%4!=0;float a=R(-.6f,.6f),b=farm?R(2.0f,2.7f):R(1.2f,1.7f),d=farm?R(1.9f,2.4f):R(1.4f,1.9f);if(!Fits(p.X,p.Y,a,b,d,.6f))continue;Claim(p.X,p.Y,a,b+.2f,d+.2f);Home(Style.Malay,p.X,p.Y,a,b,d,farm?-1:-.6f);}
        // Fruit trees and brush over the slopes of the church hill.
        for(int i=0;i<900;i++){var p=new Vector2(4.4f,-12.4f)+Vector2.FromAngle(R(0,Tau))*new Vector2(11.5f,10.5f)*Sqrt(R());if(!Fits(p.X,p.Y,0,.5f,.5f,.05f))continue;Claim(p.X,p.Y,0,.62f,.62f);Plant(R()<.62f?Wild(R()):Bush,p.X,p.Y,R(.8f,1.7f));}
        LayEdge(new(-14,-14),new(34,24),1.6f);
        // Chinese graves on the slopes of their hill.
        for(int i=0;i<420;i++){float a=R(0,Tau),r=R(5.5f,17);float x=26+r*Cos(a)*.9f,z=-88+r*Sin(a);if(z<-90||!Fits(x,z,0,1.3f,1.3f,1.4f))continue;Claim(x,z,0,1.4f,1.4f);HorseshoeGrave(x,z,Atan2(GroundAt(x-.6f,z)-GroundAt(x+.6f,z),GroundAt(x,z-.6f)-GroundAt(x,z+.6f)),R(.8f,1.25f));}
        // Isle of the ships: palms, sheds for careening and a guardhouse.
        foreach(var (x,z,a) in new[]{(-1.6f,62.0f,.2f),(2.4f,60.6f,-.2f),(5.6f,63.4f,.4f)})if(Fits(x,z,a,2.0f,2.0f,.4f)){Claim(x,z,a,2,2);Home(Style.Malay,x,z,a,1.8f,1.9f,-.7f);}

        // Ships in the roads and on the river: junks of Fujian, jongs of Java, perahus everywhere.
        void Afloat(float x,float z,float a,float room,float apart,Action<float,float,float> boat){if(Inland(x,z)<-room&&Inland(x+Cos(a)*2,z-Sin(a)*2)<-.4f&&Inland(x-Cos(a)*2,z+Sin(a)*2)<-.4f&&afloat.All(p=>p.DistanceTo(new(x,z))>apart)){afloat.Add(new(x,z));boat(x,z,a);}}
        foreach(var m in Moorings())afloat.Add(new(m.X,m.Z));
        foreach(var (x,z,a,k,s) in new[]{(-32f,17.4f,.5f,0,false),(-41f,21.6f,.35f,0,true),(-52f,16.8f,.6f,0,false),(-25.4f,26.4f,.4f,1,false),(-60f,25f,.3f,1,true),(-36.6f,32f,.55f,0,false),(31f,17.6f,-.3f,1,false),(56f,21f,-.2f,0,true),(-72f,20f,.4f,1,false),(66f,12f,-.35f,1,true),(-86f,30f,.2f,0,true),(80f,30f,.1f,0,true)})Afloat(x,z,a,1.4f,3.2f,(u,v,b)=>AsianShip(u,v,b,k,s,R(.92f,1.08f)));
        for(int i=0;i<900;i++){float x=R(-90,96),z=Strait(x)+R(1.2f,1)*R(1,34);if(R()>.06f)continue;bool big=R()<.34f&&z>Strait(x)+4;Afloat(x,z,R(-.7f,.9f)+(R()<.5f?PI:0),big?1.2f:.5f,big?3.0f:1.7f,(u,v,b)=>AsianShip(u,v,b,big?2:3,R()<(v>24?.8f:.22f),R(.9f,1.1f)));}
        for(int i=0;i<700;i++){float z=R(-90,3);var c=RiverAt(z);float x=c.X+R(-1.6f,1.6f);if(R()>.10f||Abs(z+16.7f)<1.8f)continue;var d=RiverAt(z+.6f)-RiverAt(z-.6f);float a=Atan2(-d.Y,d.X)+(R()<.5f?PI:0);if(Inland(x,z)<-.45f&&afloat.All(p=>p.DistanceTo(new(x,z))>1.35f)){afloat.Add(new(x,z));if(R()<.45f)RiverBoat(x,z,a,random.Next(2)==0?2:4,.78f);else AsianShip(x,z,a,3,false,.86f);}}
        for(int i=0;i<260;i++){float x=R()<.75f?R(28,96):R(-86,-50),z=Strait(x)-R(.5f,2.2f);if(R()<.35f&&Fits(x,z,0,1.2f,1.2f,.1f)){Claim(x,z,0,1.6f,1.0f);Beached(x,z,PI/2+R(-.5f,.5f));}}

        // Coconuts along every beach, fruit trees between the houses, mangrove and nipa on the mud, jungle behind.
        void Shade(float x,float z){float k=R();Plant(k<.30f?Palm:k<.52f?Banana:k<.74f?Mango:k<.86f?Orchard:Thicket,x,z,k<.30f?R(1.9f,3.1f):R(.9f,1.7f));}TreeKind Wild(float k)=>k<.24f?Thicket:k<.46f?Mango:k<.60f?Banyan:k<.74f?Spreading:k<.88f?Palm:Banana;
        for(int i=0;i<3600;i++){float x=R(-124,124),z=Strait(x)-R(.6f,4.4f);bool wall=x is >-17 and <27;if(wall||R()>.34f||!Fits(x,z,0,.4f,.4f,.05f))continue;Plant(Palm,x,z,R(2.0f,3.4f));}
        Gardens(new(-48,-6),new(42,16),2600,Shade,.40f);Gardens(new(58,-12),new(40,13),2400,Shade,.42f);Gardens(new(6,-14),new(19,18),1700,(x,z)=>Plant(R()<.44f?Palm:R()<.5f?Orchard:R()<.5f?Mango:Banana,x,z,R(1.0f,1.9f)),.42f);Gardens(new(-28,-34),new(14,18),1200,Shade,.40f);Gardens(new(2,65),new(11,11),900,(x,z)=>Plant(R()<.62f?Palm:Wild(R()),x,z,R(1.6f,3.0f)),.42f);
        for(int i=0;i<5200;i++){float x=R(-118,118),z=R(-120,10),e=Inland(x,z);bool river=z<-24||x>50;if(e is <-.25f or >1.5f||R()>(river?.42f:.20f)||Cell(x,z,out int at)&&plan[at]!=Open)continue;Plant(river&&R()<.72f?Thicket:Bush,x,z,river?R(.7f,1.4f):R(.45f,.9f));}
        Color[] paddy=[new("7da04a"),new("8fae54"),new("6f9444"),new("9ab45e"),new("84a64c")];Farmland(new(62,-30),new(34,-4),new(4,14),8,4,paddy);Farmland(new(-76,-36),new(22,-8),new(-6,-16),5,4,paddy);Farmland(new(68,-52),new(30,-6),new(4,14),7,4,paddy);Farmland(new(-20,-58),new(18,-2),new(-2,-14),4,4,paddy);
        float Town(Vector2 p)=>Malaccans(p);
        foreach(var c in new Vector3[]{new(-110,-20,12),new(-100,-46,13),new(-76,-66,12),new(-56,-70,9),new(-80,-98,14),new(-112,-80,13),new(-38,-54,7),new(-14,-54,7),new(6,-58,10),new(-4,-92,11),new(-20,-108,12),new(36,-42,8),new(56,-52,10),new(84,-54,11),new(46,-92,12),new(76,-84,14),new(106,-70,14),new(110,-34,9),new(30,-112,12),new(20,-42,6),new(-60,-42,6),new(112,-102,14),new(-46,-112,11)})Woodland(new(c.X,c.Y),c.Z,1.2f,(k,y)=>Wild(k),1.7f,3.1f);
        float Graves(Vector2 p)=>1-Mathf.SmoothStep(.75f,1.05f,new Vector2((p.X-25)/11.5f,(p.Y+79)/9.5f).Length());
        HighForest(p=>p.Y>-34&&p.X is >-92 and <104||Graves(p)>.3f?0:.86f*(1-Mathf.Clamp(Town(p)*2,0,1)),(k,y)=>Wild(k),1.6f,3.2f,.52f);
        Scatter(7000,new(-124,-124,248,138),.42f,(k,y)=>k<.22f?Bush:k<.36f?Bramble:Wild(R()),p=>Max(Town(p),Graves(p)),1.0f,2.4f);
        Avenues(2.0f,k=>k<.5f?Palm:k<.8f?Mango:Spreading,1.4f,2.6f,.55f);Kitchen(520,Town);Herds(5,Town,Cow,3,6);Traffic(8);Overgrow(.9f,.6f);Meadow(.12f,.30f,.34f,Town,0);
        Crowd(1.10f);
        void Throng(int n,float x0,float x1,float z0,float z1){for(int i=0;i<n;i++){float x=R(x0,x1),z=R(z0,z1);if(Free(new(x,z),.14f,.05f))Person(x,z);}}
        for(int i=0;i<34;i++){float z=R(-15.6f,.6f),x=-19.6f+R(-.5f,.5f);if(!Free(new(x,z),.40f,.05f))continue;mesh.At(Surface(x,z),PI/2*(R()<.5f?1:-1));Stall(.7f,.45f,R(.40f,.46f),R(.48f,.55f),Bolts);}
        Throng(190,-20.8f,-18.4f,-17,1.6f);Throng(120,-60,-20,.4f,1.7f);Throng(90,-60,-20,-5.8f,-4.4f);Throng(120,-9,22,-31,2);Throng(70,28,60,-9,1);for(int i=0;i<150;i++){float x=R(-60,60),z=Strait(x)-R(.6f,2.6f);if(Free(new(x,z),.14f,.05f))Person(x,z);}
    }
}
