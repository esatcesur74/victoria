using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Istanbul around 1600, seen from the heights of Galata: the palace point, the sultans' mosques on the ridge,
// the bazaar quarter down to the Golden Horn, the old land walls and the shores across the water.
// The ground is measured and the monuments stand where they stand today; their size is exaggerated against it.
internal sealed partial class Port
{
    // South bank of the Golden Horn: the first water met on the way north from the ridge.
    private float Horn(float x)
    {
        for(float z=x<-16?14:4;z<34;z+=.25f)if(Inland(x,z)<.1f)return z;
        return 34;
    }
    // The land walls run from the Marmara up to the Golden Horn; everything west of them is open country.
    private static readonly Vector2[] LandWalls=[new(27.5f,-73),new(35,-68),new(42,-60),new(48.3f,-53.9f),new(54.5f,-44),new(60.1f,-31.9f),new(60.5f,-19),new(57.4f,-6),new(58.6f,4),new(59.5f,12),new(57.5f,20.5f)];
    private static float WallAt(float z)
    {
        for(int i=1;i<LandWalls.Length;i++)if(z<=LandWalls[i].Y){float t=(z-LandWalls[i-1].Y)/(LandWalls[i].Y-LandWalls[i-1].Y);return Mathf.Lerp(LandWalls[i-1].X,LandWalls[i].X,Mathf.Clamp(t,0,1));}
        return LandWalls[^1].X;
    }
    private float[] horn=[];
    private float HornAt(float x)=>horn[Math.Clamp((int)((x+40)*2),0,horn.Length-1)];
    // Dense along the Golden Horn and the ridge, orchards and market gardens towards the land walls. Galata lies over the water.
    private float Istanbulites(Vector2 p)
    {
        if(p.Y<HornAt(p.X)&&p.X>-34)
        {
            if(p.X>WallAt(p.Y)-1.5f)return 0;
            float far=new Vector2((p.X-6)*.72f,p.Y<-6?(p.Y+6)*1.15f:0).Length();
            return p.X<-15&&p.Y>3?0:1-.93f*Mathf.SmoothStep(24,46,far);
        }
        float town=new Vector2((p.X-4.5f)/11.5f,(p.Y-24)/9).Length();
        return 1-Mathf.SmoothStep(.8f,1.08f,town);
    }

    private void Istanbul()
    {
        horn=new float[220];for(int i=0;i<horn.Length;i++)horn[i]=Horn(i/2f-40);
        const float qibla=1.12f;   // South-east by the turn of this map.
        // Monuments first: each cuts its terrace into the hill and keeps its ground.
        var works=new List<Action>();
        void Sultan(float x,float z,float w,int halves,Spire[] spires,bool court=true,int tombs=1,float lift=.4f,Color? tint=null,float yaw=qibla)
        {
            float deep=ImperialDepth(w,court,tombs);
            Shelf(x,z,yaw,w*1.34f,deep+.3f,lift,1.2f);Claim(x,z,yaw,w*1.36f,deep+.5f);
            works.Add(()=>{Revetment(x,z,yaw,w*1.34f,deep+.3f,Kufeki);Imperial(x,z,yaw,w,halves,spires,court,tombs,tint);});
        }
        void College(float x,float z,float yaw,float w,float d,bool hall=true){Shelf(x,z,yaw,w,d,.1f,1.1f);Claim(x,z,yaw,w+.3f,d+.3f);works.Add(()=>{Revetment(x,z,yaw,w,d,Kufeki);Medrese(x,z,yaw,w,d,hall);});}
        // Suleymaniye crowns the third hill, with its colleges stepping down towards the harbour.
        Sultan(6.6f,-.4f,5.9f,2,[new(-.47f,.52f,1.36f,3),new(.47f,.52f,1.36f,3),new(-.47f,1.28f,1.02f,2),new(.47f,1.28f,1.02f,2)],true,2,-.9f);
        College(4.6f,6.0f,qibla-PI/2,3.7f,2.9f);College(9.6f,-7.0f,qibla+PI/2,3.5f,2.8f);
        // Bayezid's mosque on the old forum, its two minarets far apart.
        Sultan(-4.2f,-10.4f,3.9f,2,[new(-.66f,.50f,1.25f,1),new(.66f,.50f,1.25f,1)],true,1);
        // The Prince's mosque, the Conqueror's on the fourth hill, Selim's above the Golden Horn and Mihrimah's at the Edirne gate.
        Sultan(14.6f,-12.6f,4.0f,4,[new(-.47f,.52f,1.38f,2),new(.47f,.52f,1.38f,2)]);
        Sultan(28.4f,-7.4f,5.0f,1,[new(-.47f,.52f,1.20f,1),new(.47f,.52f,1.20f,1)],true,2);
        College(24.6f,-13.2f,qibla,3.6f,2.6f);College(33.4f,-13.0f,qibla,3.6f,2.6f);College(22.8f,-1.2f,qibla-PI/2,3.4f,2.4f);
        Sultan(35.6f,4.4f,3.9f,0,[new(-.50f,.50f,1.25f,1),new(.50f,.50f,1.25f,1)],true,1,.5f);
        Sultan(52.6f,-4.8f,3.3f,0,[new(.52f,.48f,1.45f,1)],true,0);
        Sultan(21.6f,-34.5f,3.1f,0,[new(.52f,.48f,1.30f,1)],true,1);
        Sultan(-13.6f,-12.6f,2.5f,2,[new(.52f,.48f,1.35f,1)],true,0,.3f);
        // Hagia Sophia and the palace.
        const float sophia=1.45f;
        Shelf(-22.3f,-2.2f,sophia,7.6f,8.2f,.3f,1.2f);Claim(-22.3f,-2.2f,sophia,7.8f,8.4f);works.Add(()=>Revetment(-22.3f,-2.2f,sophia,7.6f,8.2f,new("b9a888")));works.Add(()=>HagiaSophia(-22.3f,-2.2f,sophia,5.7f));
        PalaceGround();works.Add(Palace);
        // The market halls, the racecourse and the aqueduct between the third and the fourth hill.
        Shelf(-6.0f,-3.4f,.12f,7.4f,5.4f,.1f);Claim(-6.0f,-3.4f,.12f,7.5f,5.5f);works.Add(()=>GreatBazaar(-6.0f,-3.4f,.12f,7.2f,5.2f));
        Shelf(-20.6f,-10.6f,.05f,4.4f,7.0f,.1f);Claim(-20.6f,-10.6f,.05f,3.6f,6.8f,Way);works.Add(()=>Racecourse(-20.6f,-10.6f,.05f));
        // Tower of Galata, the maiden's tower and the arsenal.
        Shelf(4.1f,24.6f,0,2.6f,2.6f,.2f,2);Claim(4.1f,24.6f,0,2.9f,2.9f);works.Add(()=>GalataTower(4.1f,24.6f));
        Arsenal(works);
        void Small(float x,float z,float size,float yaw=qibla){Shelf(x,z,yaw,5.0f*size,6.4f*size,.1f,1.6f);Claim(x,z,yaw,6.0f*size,7.6f*size);works.Add(()=>Mosque(x,z,yaw,size));}
        Small(.6f,5.6f,.55f);Small(17.8f,3.2f,.42f);Small(43.4f,8.4f,.46f);Small(-12.8f,1.6f,.46f);Small(9.4f,-20.5f,.55f);Small(40.5f,-15.5f,.5f);Small(28.0f,-25.5f,.55f);Small(3.6f,-19.0f,.42f);
        Small(-7.2f,34.2f,.62f);Small(-48.2f,60.5f,.7f);Small(13.6f,20.8f,.42f);

        // The road of the imperial council, its branches to the gates and the lanes down to the landing stages.
        Street(.60f,new(-18.2f,-6.2f),new(-14.6f,-7.6f),new(-10.8f,-7.4f),new(-8.2f,-7.2f),new(-2.6f,-6.8f),new(.9f,-7.0f),new(5.2f,-8.6f),new(10.8f,-9.3f),new(18.6f,-9.6f),new(22.8f,-10.4f),new(29,-13.2f),new(37.8f,-10.6f),new(45,-8.6f),new(52,-9.6f),new(57.6f,-6.2f),new(66,-6),new(84,-9),new(104,-6),new(125,-10));
        Street(.52f,new(.9f,-7.0f),new(.8f,-13),new(4.2f,-16.6f),new(10,-24.5f),new(18,-30.4f),new(26,-38),new(30,-50),new(31,-62),new(33.4f,-69.2f),new(38,-80),new(44,-100),new(46,-125));
        Street(.46f,new(10,-24.5f),new(20,-22.6f),new(33,-23.6f),new(46,-28),new(60.1f,-31.0f),new(76,-35),new(98,-33),new(125,-38));
        Street(.44f,new(26,-38),new(36,-44),new(48,-53.6f),new(60,-60),new(84,-72));
        Street(.46f,new(-6.4f,-.4f),new(-5.4f,2.8f),new(-3.6f,6.2f),new(-3.2f,HornAt(-3.2f)-1.6f));
        Street(.42f,new(12.8f,-9.2f),new(14.2f,-4),new(13.6f,2),new(13.4f,HornAt(13.4f)-1.5f));
        Street(.40f,new(37.8f,-10.6f),new(40.6f,-3),new(40.4f,4),new(39,HornAt(39)-1.6f));
        Street(.42f,new(-14.6f,-7.6f),new(-15.4f,-2),new(-14.6f,4),new(-10.8f,7),new(-8.6f,HornAt(-8.6f)-1.6f));
        Street(.40f,new(-10.8f,-7.4f),new(-10.2f,-14),new(-8.6f,-19.4f));
        // Along the Golden Horn behind the harbour wall.
        Street(.46f,[..Enumerable.Range(0,17).Select(i=>-12.5f+i*4.2f).Select(x=>new Vector2(x,HornAt(x)-3.9f))]);
        // Galata: down from the tower to the ferries, along the shore, and the road over the vineyards of Pera.
        float GalataShore(float x){for(float z=HornAt(x)+3;z<44;z+=.25f)if(Inland(x,z)>.1f)return z;return 44;}
        Street(.44f,new(5.4f,26.6f),new(5.9f,22),new(5.2f,GalataShore(5.2f)+1.2f));
        Street(.42f,new(-1.6f,GalataShore(-1.6f)+2.4f),new(2.4f,GalataShore(2.4f)+2.0f),new(6.5f,GalataShore(6.5f)+2.0f),new(10.8f,GalataShore(10.8f)+2.0f),new(15.2f,GalataShore(15.2f)+2.6f));
        Street(.42f,new(5.4f,26.6f),new(7.4f,31),new(8.6f,38),new(11,48),new(14,62),new(12,80),new(16,125));
        Street(.38f,new(-1.6f,GalataShore(-1.6f)+2.4f),new(-3.6f,28),new(-5.2f,31),new(-5,40),new(-6.4f,52),new(-9,70));
        Street(.42f,new(-46,56.5f),new(-54,58),new(-66,54),new(-88,58),new(-125,50));
        foreach(var (x,z) in new[]{(-3.2f,0f),(13.4f,0f),(24f,0f),(39f,0f),(48f,0f)}){float e=HornAt(x);if(e<33)Claim(x,e-2,0,1.0f,4.2f,Way);}

        // Walls: battered sea walls near the water, the triple line of Theodosius on the land side, and Galata's own.
        var old=new Color("b3a68c");
        foreach(var line in Contour(2.5f))
        {
            var run=new List<Vector2>();
            foreach(var p in line)
            {
                bool south=p.Y<HornAt(p.X)-.5f&&p.X>-36&&p.X<WallAt(p.Y)&&p.Y>-60;
                if(south)run.Add(p);else if(run.Count>0){Curtain([..run],1.35f,.42f,old,true,11,.52f);run.Clear();}
            }
            if(run.Count>0)Curtain([..run],1.35f,.42f,old,true,11,.52f);
        }
        var inner=Curve(LandWalls);Curtain(inner,2.15f,.58f,old.Lightened(.04f),true,6,.74f);
        Curtain([..inner.Select(p=>p+new Vector2(2.5f,-.4f))],1.35f,.40f,old,true,6,.46f);
        Curtain([..inner.Select(p=>p+new Vector2(4.0f,-.7f))],.55f,.34f,old.Darkened(.05f),false,999,.4f);
        Curtain(Curve([new(-5.6f,23.6f),new(-3.4f,27.4f),new(1.4f,28.8f),new(4.1f,27.0f),new(8.6f,27.6f),new(12.6f,27.6f),new(15.6f,26.4f)]),1.3f,.40f,old.Lightened(.03f),false,8,.56f,false);
        works.Add(()=>Arches(new(23.0f,-5.8f),new(11.0f,-5.6f),Max(GroundAt(23,-5.8f),GroundAt(11.0f,-5.6f))+1.15f,.52f,new("b5a88f")));
        foreach(var w in works)w();
        IstanbulWaterfront(GalataShore);

        // Baths, markets and inns fill the slope between the bazaar and the harbour.
        foreach(var (x,z,w,d,dome) in new[]{(-9.8f,2.6f,4.4f,3.4f,true),(-1.4f,2.2f,4.0f,3.2f,true),(-7.4f,6.4f,3.8f,2.8f,false),(18.4f,-4.6f,3.8f,2.8f,true),(-9.4f,-10.2f,3.6f,2.6f,true),(8.6f,21.4f,3.2f,2.4f,true)})
        {
            if(!Fits(x,z,.06f,w,d,.1f)&&Settle(x,z,.06f,w,d)is not Vector2)continue;
            var at=Fits(x,z,.06f,w,d,.1f)?new Vector2(x,z):Settle(x,z,.06f,w,d)!.Value;Claim(at.X,at.Y,.06f,w+.1f,d+.1f);Han(at.X,at.Y,.06f,w,d,dome);
        }
        foreach(var (x,z,a) in new[]{(-12.4f,-3.6f,.3f),(20.4f,.8f,-.2f),(2.4f,-14.2f,.4f),(31.4f,-17.6f,.1f),(-2.6f,22.4f,.2f)})if(Settle(x,z,a,5.0f,3.0f)is Vector2 t){Claim(t.X,t.Y,a,5.2f,3.2f);Hamam(t.X,t.Y,a);}
        // The old palace of the Conqueror, a walled park behind Suleymaniye.
        if(Settle(1.6f,-3.4f,.1f,4.4f,3.0f)is Vector2 o)OldPalace(o.X,o.Y);
        foreach(var (x,z,k) in new[]{(9.6f,24.2f,.52f),(.4f,24.6f,.46f)})if(Settle(x,z,.4f,3.0f*k,6.4f*k)is Vector2 c)Church(c.X,c.Y,.4f,k,new("cdbd9d"),new("a45f42"),Rubble,new("a0674c"));
        SetAside();
        foreach(var (x,z) in new[]{(16f,-1f),(23f,4.6f),(29f,1f),(45f,1f),(36f,-17.5f),(17f,-17f),(-1f,-16.6f),(-17f,-13.8f),(20f,-27f),(35f,-32f),(47f,-14f),(9f,3.4f),(49f,11f),(30f,-44f)})
            if(Settle(x,z,qibla,2.6f,3.4f)is Vector2 m){Claim(m.X,m.Y,qibla,2.7f,3.5f);Mescit(m.X,m.Y,qibla,R()<.5f);}
        var timber=new Fabric(Style.Bosphorus,new(1.25f,2.15f),new(1.3f,1.95f),new(.02f,.24f));
        var frankish=new Fabric(Style.Aegean,new(1.2f,1.9f),new(1.3f,1.9f),new(0,.12f));
        bool Pera(Vector2 p)=>p.Y>HornAt(p.X)&&p.X is >-10 and <20;
        foreach(var (line,half) in streets.ToArray())Frontage(line,half,Pera(line[line.Length/2])?frankish:timber,Istanbulites);
        foreach(var (x,z,rx,rz,a,f) in new[]{(-8.5f,3.6f,7.5f,4.6f,.05f,1f),(15.5f,2.6f,6.5f,5.4f,.04f,1f),(24.5f,4.4f,7f,5.2f,.12f,1f),(34f,-1.6f,7.5f,4.6f,.08f,1f),(45.5f,4.6f,7.5f,8f,.2f,.95f),(-12f,-7f,6f,5f,-.1f,1f),(-14f,-16f,6.5f,3.6f,-.42f,1f),(-1f,-18f,8f,5f,-.35f,1f),
            (7f,-14f,7f,4.4f,-.1f,1f),(18f,-18f,9f,5f,.05f,.95f),(33f,-18f,9f,5.4f,.05f,.92f),(46f,-16f,8f,6f,.1f,.85f),(9.5f,-29f,7f,4.6f,-.6f,.9f),(22f,-28f,8f,5f,.1f,.85f),(37f,-29f,9f,6f,.1f,.75f),(30f,-42f,8f,7f,.2f,.7f),(47f,-40f,7f,8f,.3f,.55f),(37f,-55f,7f,7f,.2f,.5f)})
            Quarter(new(x,z),new(rx,rz),a,3.9f,6.6f,timber,f,.30f);
        foreach(var (x,z,rx,rz,a) in new[]{(1.5f,22.4f,6f,4.6f,.1f),(9.4f,23f,6.4f,4.4f,.05f)})Quarter(new(x,z),new(rx,rz),a,3.5f,5.4f,frankish,1,.27f);
        // Uskudar, Tophane, Kasimpasa and Eyup, the villages over the water.
        foreach(var (x,z,rx,rz,a,f) in new[]{(-50f,58f,9f,9f,.3f,.9f),(-5.5f,37f,4.4f,7f,.1f,.9f),(24f,31.5f,7.5f,4.2f,.05f,.9f),(76f,24f,6f,6f,.2f,.85f)})Quarter(new(x,z),new(rx,rz),a,4.2f,7.5f,timber,f,.30f);
        for(int i=0;i<900;i++)
        {
            float x=R(-30,58),z=R(-60,14),a=R(-.4f,.4f),b=R(1.2f,1.9f),d=R(1.2f,1.8f);
            if(R()>Istanbulites(new(x,z))*.75f||z>HornAt(x)-2.8f||!Fits(x,z,a,b+.1f,d+.1f,1.4f))continue;
            Claim(x,z,a,b,d);Home(Style.Bosphorus,x,z,a,b,d,R(-.2f,.8f));
        }
        LayGreat();LayEdge(new(30,-26),new(26,26),1.8f);
        Overgrow(.62f,.42f);
        TreeKind Grove(float k)=>k<.30f?Cypress:k<.50f?Plane:k<.64f?Orchard:k<.76f?OakB:k<.88f?Slender:Spreading;
        void Shade(float x,float z){float k=R();Plant(Grove(k),x,z,k<.30f?R(1.7f,3.0f):R(1.1f,2.1f));}
        Gardens(new(10,-6),new(42,20),1900,Shade);Gardens(new(38,-32),new(24,26),900,Shade);Gardens(new(4,25),new(13,8),260,Shade);Gardens(new(-50,58),new(11,11),200,Shade);
        // The point below the palace is a park of cypress and plane down to the sea wall.
        Gardens(new(-23,12),new(9,11),900,(x,z)=>{if(z<2.5f||z>HornAt(x)-1.2f&&x>-15)return;float k=R();Plant(k<.52f?Cypress:k<.72f?Plane:k<.86f?Pine:Orchard,x,z,k<.52f?R(1.8f,2.9f):R(1.4f,2.1f));},.5f);
        Cemetery(63,-22,2.6f,9);Cemetery(66,0,3,6);Cemetery(82,30,5,4);Cemetery(-58,50,6,3.6f);Cemetery(13,42,4,4.5f);
        float Town(Vector2 p)=>Max(Istanbulites(p),new Vector2((p.X+50)/11,(p.Y-58)/11).Length()<1?.9f:p.X<-13&&p.X>-33&&p.Y is >2 and <21?.22f:0);
        Color[] crops=[new("7c8c46"),new("8d9a4f"),new("b9a05e"),new("6f8544"),new("a3a35c"),new("94795a"),new("c2b06e")];
        Farmland(new(27,-61),new(16,8),new(-2,18),6,6,crops);Farmland(new(44,-52),new(13,-3),new(3,20),5,6,crops);Farmland(new(40,-30),new(17,0),new(1,10),5,3,crops);
        Farmland(new(66,-34),new(40,-4),new(-2,26),9,6);Farmland(new(56,-66),new(40,-8),new(4,22),8,5);Farmland(new(68,4),new(34,-3),new(1,16),8,4);
        // Vineyards and orchards of Pera.
        Farmland(new(12,34),new(18,2),new(0,14),6,4,crops);Farmland(new(-2,46),new(12,0),new(1,16),4,5,crops);Farmland(new(-78,62),new(18,2),new(0,20),5,5);
        Avenues(1.8f,k=>k<.42f?Cypress:k<.80f?Plane:Elm);Kitchen(620,Town);
        TreeKind High(float k,float y)=>k<.34f?Oak:k<.52f?OakA:k<.66f?Pine:k<.80f?Hedgerow:k<.90f?Elm:Cypress;
        HighForest(p=>Town(p)>.05f||p.Y<HornAt(p.X)&&p.X>-36&&p.X<WallAt(p.Y)+5?0:.12f+.46f*Rise(46,100,new Vector2(p.X*.8f,p.Y-20).Length()),High);
        foreach(var c in new Vector3[]{new(26,40,6),new(36,34,5),new(48,38,7),new(2,60,6),new(24,56,7),new(-70,70,8),new(-60,78,8),new(72,14,6),new(84,-20,7),new(70,-52,7),new(98,8,8),new(60,52,8),new(-76,40,6)})Woodland(new(c.X,c.Y),c.Z,1.5f,High);
        Scatter(5200,new(-105,-95,215,175),.42f,(k,y)=>k<.20f?Scrub:k<.30f?Bramble:High((k-.3f)/.7f,y),Town);
        Mountains(4200,27,64,(k,y)=>k<.5f?Oak:k<.8f?Pine:Thicket);
        Crags(1500,.45f);
        Herds(7,Town,Sheep);Herds(2,Town,Cow,5,10);Traffic(30);
        Meadow(.30f,.55f,.46f,Town,.18f);
        Crowd(.85f);
    }
}
