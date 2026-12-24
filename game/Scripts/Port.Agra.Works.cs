using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// What Akbar built at Agra, and what stood round it in 1600: the red fort on the river, its gates and palaces, the walled gardens
// of the far bank, the officers' houses along the water, domed tombs, the new church of the Jesuits and the wells of the fields.
internal sealed partial class Port
{
    private static readonly Color FortRed=new("9b6450"), FortPale=new("c9a78a"), Marbled=new("e9e2d5"), Umbra=new("2c1c14");
    // The wall of the fort, anticlockwise from its southern corner on the river, seen from above with the river below.
    private static readonly Vector2[] FortLine=[new(-14.6f,5.4f),new(-10,6.2f),new(-5,6.5f),new(0,6.4f),new(4.4f,5.6f),new(6.0f,2.6f),new(5.4f,-1.2f),new(3.4f,-4.6f),new(.5f,-7.0f),new(-4.4f,-8.4f),new(-9.4f,-7.6f),new(-13.2f,-4.8f),new(-15.4f,-.6f),new(-15.8f,2.8f),new(-14.6f,5.4f)];
    private const float FortLevel=2.05f;
    private static readonly Vector2 DelhiAt=new(.9f,-6.8f), AkbariAt=new(-13.4f,-4.6f);

    private static Vector2[] Offset(Vector2[] ring,float by)
    {
        // The line runs with its outside on the left hand of the map's x axis, so the normal is (−dz, dx).
        var o=new Vector2[ring.Length];int n=ring.Length-1;
        for(int i=0;i<=n;i++){var t=(ring[(i+1)%n]-ring[(i-1+n)%n]).Normalized();o[i]=ring[i]+new Vector2(-t.Y,t.X)*by;}
        return o;
    }
    // Great curtain of dressed red stone: battered foot, courses of pale stone, blind arches, a crest of pointed merlons and drum bastions.
    private void RedWall(Vector2[] line,float level,float foot,float h,float thick,float gap,float drum,bool rich)
    {
        var pts=new List<Vector2>();foreach(var p in line)if(pts.Count==0||pts[^1].DistanceTo(p)>1.02f)pts.Add(p);if(pts[^1].DistanceTo(line[^1])>.05f)pts.Add(line[^1]);
        float run=gap*.5f;
        for(int i=1;i<pts.Count;i++)
        {
            Vector2 a=pts[i-1],b=pts[i],m=(a+b)/2;if(m.DistanceTo(DelhiAt)<2.5f+(rich?0:1.0f)||m.DistanceTo(AkbariAt)<2.2f+(rich?0:1.0f)){run=gap*.55f;continue;}
            var t=(b-a).Normalized();float yaw=Atan2(-t.Y,t.X),len=a.DistanceTo(b)+thick*.16f;run+=a.DistanceTo(b);
            mesh.At(new(m.X,level,m.Y),yaw);var s=new Shell(0,0,len,thick);var tone=FortRed.Darkened(R(-.03f,.05f));
            mesh.Box(0,-foot,0,len,foot+h,thick,tone,Brick);mesh.Box(0,-foot,.05f,len,foot+h*.16f,thick+.14f,tone.Darkened(.10f),Masonry);mesh.Box(0,-foot,.10f,len,foot-.25f,thick+.34f,tone.Darkened(.18f),Rubble);
            foreach(float y in rich?new[]{.17f,.56f,.90f}:new[]{.20f,.86f})Ledge(s,0,0,h*y,len,.07f,.05f,FortPale);
            if(rich)for(int k=0;k<2;k++){float u=(k-.5f)*len*.5f;Arch(s,0,u,h*.22f,len*.30f,h*.27f,tone.Darkened(.13f),.02f,FortPale.Darkened(.06f));Panel(s,0,u,h*.64f,len*.10f,h*.16f,.02f,Umbra);}
            else Panel(s,0,0,h*.44f,.10f,h*.22f,.02f,Umbra);
            Crest(s,0,h,rich?.30f:.24f,tone.Darkened(.02f),Brick);mesh.Box(0,h-.06f,-thick*.30f,len,.08f,thick*.40f,new("b59272"),Paving);
            if(run<gap||m.DistanceTo(DelhiAt)<3.6f||m.DistanceTo(AkbariAt)<3.4f)continue;run=0;
            // Drum standing out from the wall, with a gallery and its own crest.
            var c=new Vector3(0,-foot,thick*.30f);float top=foot+h*1.10f;var skin=tone.Lightened(.02f);
            mesh.Lathe(c,skin,Brick,20,new(drum*1.22f,0),new(drum*1.06f,foot),new(drum,foot+h*.95f),new(drum*1.12f,top),new(drum*1.12f,top+.14f),new(drum*.94f,top+.14f),new(drum*.94f,top-.02f),new(.01f,top-.02f));
            foreach(float y in rich?new[]{.17f,.56f,.86f}:new[]{.20f})mesh.Lathe(c,FortPale,Masonry,20,new(drum*1.02f,foot+h*y),new(drum*1.10f,foot+h*y+.02f),new(drum*1.10f,foot+h*y+.08f),new(drum,foot+h*y+.10f));
            var world=mesh.World(new(0,0,thick*.30f));
            for(int k=0;k<12;k++){float q=Tau*k/12;mesh.At(new(world.X+drum*1.03f*Sin(q),level,world.Z+drum*1.03f*Cos(q)),q);var o=new Shell(0,0,drum*.38f,.13f);mesh.Box(0,h*1.10f+.13f,0,drum*.36f,.24f,.13f,tone.Lightened(.05f),Masonry);if(rich&&k%2==0){Panel(new(0,-.05f,drum*.4f,.10f),0,0,h*.62f,.10f,h*.18f,.02f,Umbra);}}
            if(rich&&i%2==0){mesh.At(new(world.X,level,world.Z),yaw);Chhatri(0,h*1.10f,0,drum*1.05f,FortPale,Marbled);}
        }
    }
    // Face k of an eight-sided tower: a frame whose front lies on that face.
    private Shell Eighth(Vector3 at,float yaw,float r,int k){float a=PI/4*(k+.5f);mesh.At(at,yaw+PI/2-a);return new(0,0,2*r*Sin(PI/8),2*r*Cos(PI/8));}
    // Tower of eight sides with tiers of niches and a domed kiosk.
    private void Octagon(Vector3 at,float yaw,float r,float h,float foot,int tiers,Color stone,Color trim,Color dome,bool inlaid)
    {
        mesh.At(at,yaw);mesh.Lathe(new(0,-foot,0),stone,Brick,8,new(r*1.08f,0),new(r*1.02f,foot),new(r,foot+.05f),new(r,foot+h));
        for(int k=0;k<8;k++)
        {
            var s=Eighth(at,yaw,r,k);
            for(int f=0;f<tiers;f++)
            {
                float y=h*(.06f+.90f*f/tiers),e=h*.90f/tiers;if(inlaid)Panel(s,0,0,y+.03f,s.W*.84f,e*.86f,.008f,trim,Masonry);Panel(s,0,0,y+.05f,s.W*.76f,e*.81f,.013f,stone.Darkened(.04f),Masonry);
                Arch(s,0,0,y+.10f,s.W*.50f,e*.62f,f==tiers-1?Umbra:stone.Darkened(.30f),.022f,trim);
            }
        }
        mesh.At(at,yaw);
        for(int f=1;f<=tiers;f++)mesh.Lathe(new(0,h*(.03f+.90f*f/tiers),0),trim,Masonry,8,new(r*1.0f,0),new(r*1.07f,.02f),new(r*1.07f,.08f),new(r*.98f,.10f));
        mesh.Lathe(new(0,h,0),stone.Lightened(.05f),Masonry,8,new(r*1.0f,-.02f),new(r*1.22f,-.12f),new(r*1.22f,-.07f),new(r*1.02f,.05f),new(r*1.02f,.22f),new(r*.90f,.22f),new(r*.90f,.04f),new(.01f,.04f));
        float a2=r*.66f,ph=r*.86f;for(int k=0;k<8;k++){float a=Tau*k/8;mesh.Beam(new(a2*Cos(a),h,a2*Sin(a)),new(a2*Cos(a),h+ph,a2*Sin(a)),r*.12f,trim);}
        mesh.Lathe(new(0,h+ph-.02f,0),stone.Lightened(.10f),Masonry,16,new(r*1.02f,-.10f),new(r*1.02f,-.06f),new(r*.74f,.05f),new(.01f,.06f));
        mesh.Lathe(new(0,h+ph+.03f,0),dome,Plaster,20,new(r*.60f,0),new(r*.66f,r*.16f),new(r*.63f,r*.36f),new(r*.46f,r*.62f),new(r*.18f,r*.80f),new(.01f,r*.86f));Finial(new(0,h+ph+r*.86f,0),r*.62f,false);
    }
    // The gate of the emperor: two inlaid towers of eight sides, the arch between them, a gallery of small domes behind, and a causeway over the ditch.
    private void DelhiGate(Vector2 p,float yaw,float k,bool great)
    {
        var at=new Vector3(p.X,FortLevel,p.Y);float r=1.22f*k,h=(great?4.3f:3.7f)*k,gap=(great?2.15f:1.8f)*k;var stone=FortRed.Lightened(.03f);
        mesh.At(at,yaw);var body=new Shell(0,-.55f*k,2*gap,2.0f*k);mesh.Box(0,-2.4f,body.Z,body.W,2.4f+h*.86f,body.D,stone,Brick);
        foreach(int side in new[]{0,1})
        {
            Panel(body,side,0,-.4f,2.10f*k,h*.82f+.4f,.012f,Marbled,Masonry);Panel(body,side,0,-.4f,1.94f*k,h*.79f+.4f,.018f,stone,Masonry);Panel(body,side,0,h*.60f,1.80f*k,h*.13f,.026f,new("d2b48e"),Masonry);
            for(int i=-3;i<=3;i++){Panel(body,side,i*.25f*k,h*.62f,.12f*k,h*.09f,.032f,i%2==0?new("3b6f78"):Marbled,Masonry);}
            Arch(body,side,0,-.4f,1.20f*k,h*.50f+.4f,Umbra,.036f,Marbled);
        }
        Course(body,h*.84f,.09f,.12f,FortPale,Masonry);Crest(body,0,h*.87f,.24f*k,Marbled.Darkened(.06f));Crest(body,1,h*.87f,.24f*k,Marbled.Darkened(.06f));
        for(int i=-2;i<=2;i++)Chhatri(i*.52f*k,h*.86f,-1.10f*k,.40f*k,FortPale,Marbled);
        foreach(int q in new[]{-1,1}){var o=at+new Vector3(q*gap,0,.1f*k).Rotated(Vector3.Up,yaw);Octagon(o,yaw,r,h,2.4f,great?3:2,stone,great?Marbled:FortPale,Marbled,great);}
        // Causeway with parapets, and the pair of stone elephants with their riders.
        mesh.At(at,yaw);float len=(great?3.6f:3.0f)*k;
        for(int i=0;i<9;i++){float z=(.6f+(i+.5f)/9f*len/k)*k,y=Mathf.Lerp(-.36f,-1.28f,i/8f);mesh.Box(0,-2.6f,z,1.72f*k,2.6f+y,len/9+.02f,new("b0835f"),Paving);foreach(int q in new[]{-1,1})mesh.Box(q*.92f*k,-2.6f,z,.16f,2.6f+y+.26f,len/9+.02f,stone.Darkened(.05f),Masonry);}
        if(great)foreach(int q in new[]{-1,1}){mesh.At(at,yaw);mesh.Box(q*1.62f*k,-2.4f,1.75f*k,.72f,2.10f,1.05f,FortPale,Masonry);StoneElephant(mesh.World(new(q*1.62f*k,-.30f,1.75f*k)),yaw-PI/2);}
        Stamp(mask,p,5,2);
    }
    private void StoneElephant(Vector3 at,float yaw)
    {
        mesh.At(at,yaw);var c=new Color("b9a48c");foreach(float x in new[]{-.26f,.24f})foreach(int s in new[]{-1,1})mesh.Beam(new(x,0,s*.13f),new(x,.44f,s*.12f),.15f,c);
        mesh.Lathe(new(0,.40f,0),c,Masonry,12,new(.24f,0),new(.30f,.12f),new(.26f,.30f),new(.02f,.42f));mesh.Box(0,.42f,0,.74f,.30f,.38f,c,Masonry);mesh.Dome(new(.42f,.52f,0),.19f,.30f,c,Masonry,10,5);
        foreach(var (a,b) in new[]{(new Vector3(.56f,.66f,0),new Vector3(.68f,.34f,0)),(new(.68f,.34f,0),new(.66f,.06f,0))})mesh.Beam(a,b,.10f,c);foreach(int s in new[]{-1,1}){mesh.Beam(new(.52f,.50f,s*.09f),new(.76f,.44f,s*.12f),.035f,Marbled);mesh.Box(.34f,.50f,s*.22f,.18f,.24f,.03f,c.Darkened(.08f),Masonry);}
        foreach(float x in new[]{-.12f,.14f}){mesh.Box(x,.80f,0,.16f,.26f,.16f,Marbled.Darkened(.12f),Masonry);mesh.Dome(new(x,1.06f,0),.07f,.12f,Marbled.Darkened(.08f),Masonry,8,3);}
    }

    // Square palace of red sandstone: a deep arch between blind arcades, octagonal corners with kiosks, a court with bracketed galleries.
    private void SandstonePalace(float x,float z,float yaw,float w,float d,float h,float lift)
    {
        var at=new Vector3(x,FortLevel+lift,z);mesh.At(at,yaw);const float t=1.15f;var red=FortRed.Lightened(.06f);var pale=FortPale;
        mesh.Box(0,-lift-.4f,0,w+.4f,lift+.46f,d+.4f,red.Darkened(.10f),Brick);{var b=new Shell(0,0,w+.4f,d+.4f);for(int side=0;side<4;side++){float len=side<2?w:d;int n=(int)(len/.7f);for(int i=0;i<n;i++)Arch(b,side,((i+.5f)/n-.5f)*len,-lift+.06f,.40f,lift*.68f,Umbra,.02f,pale);Ledge(b,side,0,-.02f,len+.4f,.07f,.05f,pale);}}
        Shell[] ranges=[new(0,(d-t)/2,w,t),new(0,-(d-t)/2,w,t),new((w-t)/2,0,t,d-2*t),new(-(w-t)/2,0,t,d-2*t)];
        for(int i=0;i<4;i++)
        {
            var s=ranges[i];mesh.Box(s.X,0,s.Z,s.W,h,s.D,red,Masonry);int outside=i,inside=i<2?1-i:5-i;float len=i<2?w:d-2*t;int n=(int)(len/.62f);
            for(int k=0;k<n;k++)
            {
                float u=((k+.5f)/n-.5f)*len*.94f;if(i<2&&Abs(u)<.80f)continue;
                Panel(s,outside,u,.10f,len/n*.80f,h*.42f,.010f,pale,Masonry);Arch(s,outside,u,.12f,len/n*.62f,h*.38f,red.Darkened(.18f),.02f,Marbled);
                if(k%2==0)Oriel(s,outside,u,h*.56f,len/n*.78f,h*.26f,.17f,pale,Marbled,true);else Jali(s,outside,u,h*.58f,len/n*.60f,h*.20f,pale);
            }
            float inner=i<2?w-2*t:d-2*t;int m=Math.Max(3,(int)(inner/.48f));for(int f=0;f<2;f++)for(int k=0;k<m;k++)Arch(s,inside,((k+.5f)/m-.5f)*inner,.06f+f*h*.5f,inner/m*.68f,h*.38f,Umbra,.02f,pale);
            Ledge(s,outside,0,h*.50f,len,.05f,.05f,pale);Eave(s,h-.10f,.22f,pale);Terrace(s,h,red.Lightened(.05f),Masonry,new("bfa382"),.14f);
        }
        mesh.Box(0,-.1f,0,w-2*t,.14f,d-2*t,pale,Paving);mesh.Box(0,.03f,0,.8f,.03f,.8f,new("2f7276"),Pool);
        foreach(int q in new[]{-1,1})
        {
            var g=new Shell(0,q*(d/2-.05f),1.62f,.70f);mesh.Box(0,-.2f,g.Z,g.W,h+.62f,g.D,red.Lightened(.04f),Masonry);int side=q>0?0:1;Panel(g,side,0,0,1.34f,h+.10f,.012f,Marbled,Masonry);Panel(g,side,0,0,1.22f,h+.04f,.02f,red,Masonry);Arch(g,side,0,0,.86f,h*.76f,Umbra,.034f,Marbled);Crest(g,0,h+.42f,.12f,pale);Crest(g,1,h+.42f,.12f,pale);
            // Long stone canopies on the roof, hipped like tents.
            Baradari(q*w*.27f,h+.06f,0,.90f,Min(1.8f,d*.44f),.50f,3,pale,red.Lightened(.10f),1);
        }
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})Octagon(at+new Vector3(i*w/2,0,j*d/2).Rotated(Vector3.Up,yaw),yaw,.52f,h*1.10f,lift+.4f,2,red.Lightened(.02f),pale,Marbled,false);
    }
    // Pillared hall where the emperor hears petitions, with the awnings of state before it.
    private void HallOfAudience(float x,float z,float yaw)
    {
        var at=new Vector3(x,FortLevel,z);mesh.At(at,yaw);var red=FortRed.Lightened(.12f);
        mesh.Box(0,-1.2f,0,5.6f,1.42f,2.3f,FortPale.Darkened(.08f),Masonry);
        for(int i=0;i<=8;i++)for(int j=0;j<=3;j++){float u=(i/8f-.5f)*5.0f,v=(j/3f-.5f)*1.8f;mesh.Beam(new(u,.2f,v),new(u,1.42f,v),.10f,red);mesh.Box(u,1.22f,v,.24f,.10f,.24f,red.Lightened(.06f),Masonry);}
        var s=new Shell(0,0,5.3f,2.1f);mesh.Box(0,.2f,-1.0f,5.1f,1.2f,.10f,red.Darkened(.12f),Masonry);mesh.Box(0,1.36f,0,5.3f,.16f,2.1f,red,Masonry);Eave(s,1.52f,.26f,FortPale);Terrace(s,1.52f,red.Lightened(.05f),Masonry,new("c4a888"),.14f,true);
        foreach(int i in new[]{-1,0,1})Chhatri(i*2.36f,1.62f,.84f,.44f,FortPale,Marbled);
        // Throne bay at the back.
        mesh.Box(0,.2f,-.62f,.86f,.50f,.60f,Marbled,Masonry);
        foreach(int i in new[]{-1,0,1}){float u=i*1.75f;var c=i==0?new Color("a3302c"):new Color("c98f35");foreach(int a in new[]{-1,1})foreach(float v in new[]{1.45f,2.85f})mesh.Beam(new(u+a*.78f,-.1f,v),new(u+a*.78f,1.18f-(v>2?.14f:0),v),.045f,new("c9a14a"));for(int k=0;k<4;k++){float a0=-.80f+k*.40f,a1=a0+.40f,g0=-.07f*(1-a0*a0/.64f),g1=-.07f*(1-a1*a1/.64f);mesh.Face(new(u+a0,1.05f+g0,2.88f),new(u+a1,1.05f+g1,2.88f),new(u+a1,1.20f+g1,1.42f),new(u+a0,1.20f+g0,1.42f),k%2==0?c:c.Lightened(.14f),Cloth);mesh.Face(new(u+a0,.88f,2.90f),new(u+a1,.88f,2.90f),new(u+a1,1.05f+g1,2.88f),new(u+a0,1.05f+g0,2.88f),new("e4d3a8"),Cloth);}}
    }
    private void RedFort()
    {
        var ring=Curve(FortLine);
        for(float x=-18.5f;x<9;x+=.12f)for(float z=-11.6f;z<8.4f;z+=.12f)if(Geometry2D.IsPointInPolygon(new(x,z),outer??=Offset(ring,2.1f))&&Cell(x,z,out int at)&&plan[at]!=Way)plan[at]=Built;
        // Raised ground inside the wall: one paved deck cut to its outline.
        mesh.At(Vector3.Zero);var centre=new Vector2(-4.8f,-.8f);for(int i=1;i<ring.Length;i++){Vector3 a=new(ring[i-1].X,FortLevel,ring[i-1].Y),b=new(ring[i].X,FortLevel,ring[i].Y),c=new(centre.X,FortLevel,centre.Y);mesh.Face(a,b,c,c,new("a99468"),Clay);}
        RedWall(Curve(Offset(ring,1.15f).Where((_,i)=>i%2==0||i==ring.Length-1).ToArray()),FortLevel-1.05f,2.6f,1.55f,.42f,4.4f,.70f,false);RedWall(ring,FortLevel,2.4f,3.0f,.62f,4.2f,.92f,true);
        // Ditch on the landward side, filled from the river.
        var far=Offset(ring,2.35f);for(int i=1;i<ring.Length;i++){var m=(far[i-1]+far[i])/2;if(m.Y>4.6f||m.DistanceTo(DelhiAt)<3.2f&&Abs(m.X-DelhiAt.X-1.0f)<1.2f||m.DistanceTo(AkbariAt)<3.4f&&Abs(m.Y-AkbariAt.Y+1.4f)<1.2f)continue;var t=(far[i]-far[i-1]).Normalized();float y=Surface(m.X,m.Y).Y;mesh.At(new(m.X,y,m.Y),Atan2(-t.Y,t.X));float len=far[i-1].DistanceTo(far[i])+.06f;mesh.Box(0,-.6f,0,len,.68f,.72f,new("35564f"),Pool);mesh.Box(0,-.8f,.42f,len,1.0f,.14f,FortRed.Darkened(.12f),Rubble);}
        DelhiGate(DelhiAt,Atan2(.36f,-.93f),1.0f,true);DelhiGate(AkbariAt,Atan2(-.78f,-.62f),.86f,false);
        // Palaces along the river, courts and halls behind them, barracks and stables under the western wall.
        SandstonePalace(-10.2f,2.5f,0,5.4f,4.3f,2.35f,1.7f);SandstonePalace(-4.4f,3.4f,0,4.4f,3.2f,2.0f,1.5f);
        HallOfAudience(-3.6f,-1.6f,0);
        void On3(float x,float z){mesh.At(new(x,FortLevel,z));}
        On3(1.0f,3.9f);{const float up=2.15f;mesh.Box(0,-.4f,0,4.4f,up+.4f,2.2f,FortRed.Lightened(.05f),Brick);var b=new Shell(0,0,4.4f,2.2f);for(int side=0;side<2;side++)for(int i=-2;i<=2;i++)Arch(b,side,i*.84f,.10f,.52f,1.3f,Umbra,.02f,FortPale);foreach(int side in new[]{0,1,2,3})Ledge(b,side,0,up-.05f,side<2?4.5f:2.3f,.08f,.08f,FortPale);Baradari(-1.1f,up,.1f,1.9f,1.5f,.86f,4,FortPale,Marbled,1);Baradari(1.25f,up,.1f,1.6f,1.5f,.80f,3,FortPale,FortRed.Lightened(.1f),1);Chhatri(.12f,up,.72f,.50f,FortPale,Marbled);}
        Octagon(new(3.9f,FortLevel,4.3f),0,.78f,3.5f,2.0f,2,FortRed.Lightened(.05f),FortPale,Marbled,false);
        // Garden of the women's court, vines on trellises in four beds.
        On3(1.1f,.9f);mesh.Box(0,-.1f,0,4.8f,.16f,3.0f,FortPale,Paving);foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){mesh.Box(i*1.25f,.02f,j*.78f,1.9f,.10f,1.0f,new("5d7a38"),Crop);for(int k=0;k<4;k++)mesh.Lathe(new(i*1.25f+(k-1.5f)*.42f,.10f,j*.78f),new("52753a"),CityMesh.Grass,7,new(.13f,0),new(.16f,.10f),new(.10f,.24f),new(.01f,.30f));}mesh.Box(0,.06f,0,.62f,.05f,.62f,new("2f7276"),Pool);foreach(int q in new[]{-1,1}){mesh.Box(q*1.3f,.05f,0,1.9f,.04f,.12f,new("2f7276"),Pool);mesh.Box(0,.05f,q*.9f,.12f,.04f,1.0f,new("2f7276"),Pool);}
        void Range(float x,float z,float yaw,float w,float d,int floors,Color tone){mesh.At(new(x,FortLevel,z),yaw);var s=new Shell(0,0,w,d);float h=floors*.80f;mesh.Box(0,-1,0,w,1+h,d,tone,Masonry);int n=(int)(w/.52f);for(int f=0;f<floors;f++)foreach(int side in new[]{0,1})for(int k=0;k<n;k++)Arch(s,side,((k+.5f)/n-.5f)*w*.96f,.05f+f*.80f,w/n*.64f,.60f,Umbra,.02f,FortPale);foreach(int side in new[]{2,3})Row(s,side,2,.24f,.15f,.32f,FortPale);Eave(s,h-.04f,.17f,FortPale);Terrace(s,h,tone.Lightened(.05f),Masonry,new("bfa382"),.14f);foreach(int q in new[]{-1,1})Chhatri(q*(w/2-.3f),h+.1f,0,.46f,FortPale,Marbled);}
        Range(-6.8f,-6.0f,.05f,5.6f,1.05f,2,FortRed.Lightened(.05f));Range(-11.2f,-1.8f,PI/2-.1f,3.4f,1.05f,1,FortRed.Lightened(.10f));Range(2.9f,-1.8f,-1.05f,3.0f,.95f,2,FortRed.Lightened(.08f));Range(-8.0f,-3.9f,0,3.0f,.9f,1,new("cdae88"));Range(-13.4f,1.0f,PI/2,3.2f,.95f,1,new("cbb08c"));
        foreach(var (x,z,k) in new[]{(-1.0f,-4.6f,1.5f),(.8f,-3.4f,1.3f),(-10.6f,-4.4f,1.4f),(-13.0f,3.8f,1.2f),(-7.4f,-1.4f,1.3f),(3.9f,.8f,1.3f)})Plant(R()<.5f?Mango:OakB,x,z,k);
        for(int i=0;i<90;i++){float x=R(-13.4f,3.6f),z=R(-5.2f,4.8f);if(!Geometry2D.IsPointInPolygon(new(x,z),Offset(ring,-1.0f)))continue;Stand(new(x,FortLevel,z),R(0,Tau));}
        for(int i=0;i<26;i++)Stand(new(-3.6f+R(-2.4f,2.4f),FortLevel+.02f,R(.5f,1.5f)),PI+R(-.4f,.4f));
        foreach(var (x,z,c) in new[]{(-4.6f,3.6f,"3d7a4e"),(-10.2f,2.6f,"b23a2b"),(.9f,-6.6f,"3d7a4e"),(4.1f,4.2f,"d8a03a")}){On3(x,z);Pennon(z>0?4.4f:3.6f,2.3f,new(c));}
        Stamp(mask,new(-5,-1),21,2);
    }
    private Vector2[]? outer;
    // Long tapering standard on a pole, lifted by the wind and falling towards its point.
    private void Pennon(float y,float h,Color tint)
    {
        mesh.Beam(new(0,y,0),new(0,y+h,0),.03f,Wood);mesh.Box(0,y+h,0,.08f,.09f,.08f,new("d2a544"),Masonry);
        Vector3 P(float u,float v)=>new(u,y+h*.97f-(1-v)*.52f*(1-u/1.7f)-.16f*u*u,.10f*Sin(u*4.4f)*u);
        const int n=7;
        for(int i=0;i<n;i++)
        {
            float a=1.68f*i/n,b=1.68f*(i+1)/n;var c=i%2==0?tint:tint.Darkened(.07f);
            mesh.Face(P(a,0),P(b,0),P(b,1),P(a,1),c,Cloth);mesh.Face(P(b,0),P(a,0),P(a,1),P(b,1),c.Darkened(.08f),Cloth);
        }
    }
    // Persian garden in its wall: four quarters parted by water, a pavilion in the middle, towers with kiosks at the corners.
    private void Charbagh(float x,float z,float yaw,float w,float d,int kind)
    {
        Claim(x,z,yaw,w+.6f,d+.6f);var o=Surface(x,z);var red=FortRed.Lightened(.08f);var wall=kind==1?new Color("d8c6a6"):red;
        void Frame()=>mesh.At(o,yaw);
        Vector2 W(float u,float v)=>new(x+u*Cos(yaw)+v*Sin(yaw),z-u*Sin(yaw)+v*Cos(yaw));
        Frame();
        foreach(int side in new[]{0,1,2,3})
        {
            float len=side<2?w:d;var c=side==0?new Vector2(0,d/2):side==1?new(0,-d/2):side==2?new(w/2,0):new(-w/2,0);var s=side<2?new Shell(c.X,c.Y,w,.30f):new Shell(c.X,c.Y,.30f,d);
            mesh.Box(s.X,-1.6f,s.Z,s.W,2.3f,s.D,wall,kind==1?Plaster:Masonry);mesh.Box(s.X,.70f,s.Z,s.W+.06f,.06f,s.D+.06f,FortPale,Masonry);Crest(s,side,.76f,.17f,FortPale);int n=(int)(len/1.0f);for(int k=0;k<n;k++){float u=((k+.5f)/n-.5f)*len;if(Abs(u)>.9f)Arch(s,side,u,.04f,.50f,.50f,wall.Darkened(.16f),.02f,FortPale);}
        }
        foreach(int q in new[]{-1,1}){var g=new Shell(0,q*d/2,1.7f,.95f);mesh.Box(0,-1.4f,g.Z,1.7f,3.0f,.95f,red.Lightened(.03f),Masonry);foreach(int side in new[]{0,1}){Panel(g,side,0,0,1.36f,1.42f,.012f,Marbled,Masonry);Arch(g,side,0,0,.84f,1.20f,Umbra,.03f,FortPale);}Crest(g,0,1.6f,.15f,FortPale);Crest(g,1,1.6f,.15f,FortPale);foreach(int p in new[]{-1,1})Chhatri(p*.62f,1.6f,g.Z,.38f,FortPale,Marbled);}
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){var p=W(i*w/2,j*d/2);Octagon(new(p.X,o.Y,p.Y),yaw,.52f,1.35f,1.4f,1,red,FortPale,Marbled,false);}
        Frame();
        foreach(bool across in new[]{false,true}){float a=across?w-.8f:1.0f,b=across?1.0f:d-.8f;mesh.Box(0,-.3f,0,a,.40f+(across?.005f:0),b,FortPale,Paving);foreach(int q in new[]{-1,1}){float full=across?w:d,m=q*(full/4+.55f);mesh.Box(across?m:0,.05f,across?0:m,across?full/2-1.9f:.34f,.08f,across?.34f:full/2-1.9f,new("2f7276"),Pool);}}
        float bw=w/2-1.0f,bd=d/2-1.0f;
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})
        {
            Frame();mesh.Box(i*(w/4+.15f),-.3f,j*(d/4+.15f),bw,.36f,bd,new Color("5b7a37").Lightened(R(0,.05f)),Crop);
            for(int k=0;k<10;k++){float u=i*(.75f+R(0,bw-.4f)),v=j*(.75f+R(0,bd-.4f));mesh.Lathe(new(u,.05f,v),Pick([new("b8463c"),new("d8a13a"),new("e6d9c4"),new("8a4a6e"),new("4f7a3a")],.05f),CityMesh.Grass,7,new(.16f,0),new(.18f,.05f),new(.06f,.12f),new(.01f,.12f));}
            for(float u=.95f;u<w/2-.5f;u+=1.15f){var p=W(i*u,j*.78f);Plant(Cypress,p.X,p.Y,R(1.6f,2.1f));}for(float v=1.9f;v<d/2-.5f;v+=1.15f){var p=W(i*.78f,j*v);Plant(Cypress,p.X,p.Y,R(1.6f,2.1f));}
            for(float u=1.9f;u<w/2-.6f;u+=1.45f)for(float v=1.9f;v<d/2-.6f;v+=1.45f){var p=W(i*u,j*v);float t=R();Plant(t<.50f?Orchard:t<.72f?Mango:t<.86f?Palm:Banana,p.X,p.Y,t is >.72f and <.86f?R(2.0f,2.7f):R(1.1f,1.6f));}
        }
        Frame();mesh.Lathe(new(0,-.4f,0),red,Masonry,8,new(2.0f,0),new(2.0f,.78f),new(1.9f,.78f),new(1.9f,.84f),new(.01f,.84f));mesh.Box(0,.44f,0,2.3f,.05f,2.3f,FortPale,Paving);
        if(kind==0){Baradari(0,.48f,0,1.7f,1.7f,.86f,3,FortPale,Marbled,2);foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})Chhatri(i*.98f,.46f,j*.98f,.34f,FortPale,Marbled);}
        else{Baradari(0,.48f,0,1.9f,1.5f,.80f,4,FortPale,red.Lightened(.05f),1);}
        for(int i=0;i<14;i++){var p=W(R(-.42f,.42f)*w,R(-.35f,.35f));Person(p.X,p.Y,.1f);}
        for(float u=-w/2;u<=w/2;u+=.7f)for(float v=-d/2;v<=d/2;v+=.7f)Stamp(mask,W(u,v),1.6f,3);
    }

    // House of a grandee on the river: a sandstone terrace standing in the water, towers at both ends, halls above and a garden behind.
    private bool RiverPalace(float x,float w,int kind)
    {
        float z=Yamuna(x),slope=Atan2(-(Yamuna(x+w*.4f)-Yamuna(x-w*.4f)),w*.8f);const float d=4.4f;var at=new Vector2(x,z)-new Vector2(Sin(slope),Cos(slope))*1.75f;
        if(!Fits(at.X-Sin(slope)*.6f,at.Y-Cos(slope)*.6f,slope,w-.2f,d-1.6f,-.2f))return false;Claim(at.X,at.Y,slope,w+.3f,d+.5f);
        var red=FortRed.Lightened(R(.03f,.12f));var lime=Pick([new("e6dccb"),new("dcc9aa"),new("e9e1d2"),new("d6b795")],.04f);float level=Max(1.05f,Surface(at.X-Sin(slope)*1.4f,at.Y-Cos(slope)*1.4f).Y+.14f);var o=new Vector3(at.X,level,at.Y);
        mesh.At(o,slope);var s=new Shell(0,0,w,d);mesh.Box(0,-3.0f,0,w,3.0f,d,red,Masonry);mesh.Box(0,-3.0f,.12f,w+.2f,2.2f,d+.2f,red.Darkened(.16f),Rubble);mesh.Box(0,-.02f,0,w-.1f,.05f,d-.1f,new("bda17f"),Paving);
        int n=(int)(w/.72f);for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*w*.94f;Arch(s,0,u,-.86f,w/n*.66f,.70f,i==n/2?Umbra:red.Darkened(.24f),.02f,FortPale);}Ledge(s,0,0,-.10f,w,.07f,.08f,FortPale);Rail(0,.02f,d/2-.08f,w-.4f,FortPale,.20f);
        // Steps down to the boats.
        for(int i=0;i<6;i++)mesh.Box(0,-3.0f,d/2+.16f+i*.17f,1.5f,2.96f-i*.17f,.19f,FortPale.Darkened(.04f*(i%2)),Masonry);
        if(kind==0)
        {
            var hall=new Shell(0,-.55f,w*.62f,1.7f);mesh.Box(0,0,hall.Z,hall.W,1.55f,hall.D,lime,Plaster);for(int f=0;f<2;f++){int m=Math.Max(3,(int)(hall.W/.52f));for(int i=0;i<m;i++)foreach(int side in new[]{0,1})Arch(hall,side,((i+.5f)/m-.5f)*hall.W*.95f,.06f+f*.76f,hall.W/m*.62f,.56f,Umbra,.02f,red);foreach(int side in new[]{2,3})Row(hall,side,2,.2f+f*.76f,.16f,.34f,red);Course(hall,f*.76f+.74f,.04f,.05f,FortPale);}
            Eave(hall,1.50f,.20f,FortPale);Terrace(hall,1.55f,lime,Plaster,new("c4b08e"),.16f,true);Baradari(0,1.58f,hall.Z,hall.W*.44f,1.0f,.58f,3,FortPale,Marbled,1);foreach(int q in new[]{-1,1}){Chhatri(q*(hall.W/2-.32f),1.66f,hall.Z+.5f,.50f,FortPale,Marbled);var wing=new Shell(q*w*.39f,-1.0f,w*.18f,1.5f);mesh.Box(wing.X,0,wing.Z,wing.W,.86f,wing.D,lime.Darkened(.04f),Plaster);Arch(wing,0,0,.04f,wing.W*.5f,.58f,Umbra,.02f,red);Terrace(wing,.86f,lime,Plaster,new("c4b08e"),.14f);}
        }
        else if(kind==1)
        {
            foreach(int q in new[]{-1,1}){var wing=new Shell(q*w*.33f,-.4f,w*.26f,2.2f);mesh.Box(wing.X,0,wing.Z,wing.W,1.34f,wing.D,lime,Plaster);for(int i=-1;i<=1;i++)Arch(wing,0,i*wing.W*.30f,.05f,wing.W*.20f,.60f,Umbra,.02f,red);Oriel(wing,0,0,.80f,wing.W*.5f,.40f,.18f,red.Lightened(.08f),Marbled,true);foreach(int side in new[]{1,2,3})Row(wing,side,2,.3f,.16f,.36f,red);Eave(wing,1.30f,.17f,FortPale);Terrace(wing,1.34f,lime,Plaster,new("c4b08e"),.15f,true);Chhatri(wing.X,1.38f,wing.Z,.70f,FortPale,Marbled);}
            Baradari(0,.04f,-.2f,w*.32f,1.7f,.92f,4,red.Lightened(.12f),Marbled,2);
        }
        else
        {
            Baradari(0,.04f,-.1f,w*.52f,1.6f,.90f,5,red.Lightened(.10f),FortPale,1);var back=new Shell(0,-1.7f,w*.96f,.8f);mesh.Box(0,0,back.Z,back.W,1.0f,back.D,lime,Plaster);for(int i=-3;i<=3;i++)Arch(back,0,i*back.W*.135f,.05f,back.W*.08f,.66f,Umbra,.02f,red);Terrace(back,1.0f,lime,Plaster,new("c4b08e"),.15f,true);
        }
        foreach(int q in new[]{-1,1})Octagon(o+new Vector3(q*(w/2-.1f),0,d/2-.35f).Rotated(Vector3.Up,slope),slope,.58f,1.25f,3.0f,1,red.Lightened(.02f),FortPale,Marbled,false);
        for(int i=0;i<7;i++){mesh.At(o,slope);Stand(mesh.World(new(R(-.4f,.4f)*w,.04f,R(.9f,1.7f))),R(0,Tau));}
        // Garden to the lane.
        var g=at-new Vector2(Sin(slope),Cos(slope))*(d/2+1.7f);if(Fits(g.X,g.Y,slope,w-.6f,2.6f,.1f)){Claim(g.X,g.Y,slope,w,2.9f);mesh.At(Surface(g.X,g.Y),slope);foreach(int q in new[]{-1,1})mesh.Box(q*(w/2-.06f),-.8f,0,.12f,1.5f,2.9f,lime.Darkened(.05f),Plaster);foreach(int q in new[]{-1,1})mesh.Box(q*w*.30f,-.8f,-1.42f,w*.40f,1.5f,.12f,lime.Darkened(.05f),Plaster);for(int i=0;i<(int)(w*1.6f);i++){var p=mesh.World(new(R(-.44f,.44f)*w,0,R(-1.1f,1.2f)));Plant(R()<.4f?Mango:R()<.4f?Cypress:R()<.6f?Orchard:Palm,p.X,p.Z,R(1.2f,2.0f));}Stamp(mask,g,3,3);}
        Stamp(mask,at,w*.8f,2);return true;
    }

    // Domed tomb of eight sides with a walk of arches round it, as they were built before the Mughals.
    private void LodiTomb(float x,float z,float k,Color stone)
    {
        var at=Surface(x,z);mesh.At(at,PI/8);mesh.Lathe(new(0,-.8f,0),stone.Darkened(.10f),Rubble,8,new(2.05f*k,0),new(2.05f*k,.98f),new(1.95f*k,.98f),new(.01f,.98f));
        mesh.Lathe(new(0,.18f,0),stone,Masonry,8,new(1.55f*k,0),new(1.50f*k,.98f*k));for(int f=0;f<8;f++){var s=Eighth(at,PI/8,1.53f*k,f);foreach(int i in new[]{-1,0,1})Arch(s,0,i*s.W*.30f,.18f,s.W*.24f,.76f*k,Umbra,.03f,stone.Lightened(.12f));Ledge(s,0,0,1.10f*k,s.W*1.1f,.05f,.18f,stone.Lightened(.06f),Masonry);foreach(int q in new[]{-1,1})mesh.Box(s.W*.5f*q,.0f,s.D/2,.12f,1.0f*k,.12f,stone.Darkened(.05f),Masonry);}
        mesh.At(at);mesh.Lathe(new(0,1.14f*k,0),stone.Lightened(.05f),Masonry,8,new(1.62f*k,0),new(1.62f*k,.14f),new(1.5f*k,.14f),new(1.0f*k,.16f),new(.96f*k,.44f*k),new(.01f,.45f*k));Onion(new(0,1.52f*k,0),.92f*k,new("d9ccb4"),stone,12);for(int i=0;i<8;i++){float a=Tau*i/8;Chhatri(1.30f*k*Cos(a),1.24f*k,1.30f*k*Sin(a),.30f*k,stone.Lightened(.1f),new("d9ccb4"));}
        Stamp(mask,new(x,z),4*k,2);
    }
    // Akbar gave the fathers leave to build in 1599: a plain limed church with a bell over its door, a house and a garden.
    private void JesuitChurch(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);var lime=new Color("e9e2d2");var s=new Shell(0,-.3f,1.55f,3.2f);mesh.Box(0,-.8f,s.Z,s.W,2.2f,s.D,lime,Plaster);mesh.Box(0,-.8f,s.Z,s.W+.08f,1.0f,s.D+.08f,FortRed,Masonry);GableRoof(s,1.4f,.62f,.10f,new("a8643f"),lime,Plaster,true);
        foreach(int side in new[]{2,3})for(int i=-2;i<=2;i++)Arch(s,side,i*.58f,.50f,.18f,.52f,Umbra,.02f,lime.Lightened(.1f));
        var f=new Shell(0,s.Z+s.D/2+.10f,1.75f,.24f);mesh.Box(0,-.8f,f.Z,f.W,2.75f,f.D,lime.Lightened(.04f),Plaster);Arch(f,0,0,-.05f,.44f,.86f,new("4a2f20"),.03f,FortRed.Lightened(.1f));Arch(f,0,0,1.16f,.30f,.36f,Umbra,.02f,FortRed.Lightened(.1f));Ledge(f,0,0,1.02f,1.8f,.05f,.06f,FortPale);Ledge(f,0,0,1.92f,1.9f,.06f,.08f,FortPale);
        mesh.Box(0,1.95f,f.Z,.70f,.62f,.22f,lime,Plaster);Arch(new(0,f.Z,.70f,.22f),0,0,2.02f,.30f,.42f,Umbra,.02f,FortPale);mesh.Dome(new(0,2.12f,f.Z+.13f),.09f,.15f,new("8c6d3a"),Lead,8,3);mesh.Face(new(-.42f,2.57f,f.Z+.11f),new(.42f,2.57f,f.Z+.11f),new(0,2.86f,f.Z+.11f),new(0,2.86f,f.Z+.11f),lime,Plaster);mesh.Beam(new(0,2.8f,f.Z),new(0,3.28f,f.Z),.035f,Gilt);mesh.Beam(new(-.13f,3.10f,f.Z),new(.13f,3.10f,f.Z),.035f,Gilt);
        var h=new Shell(1.75f,-.6f,1.5f,2.0f);mesh.Box(h.X,-.8f,h.Z,h.W,2.1f,h.D,lime.Darkened(.05f),Plaster);foreach(int side in new[]{0,1,2})for(int i=0;i<2;i++){Arch(h,side,(i-.5f)*.7f,.02f,.24f,.50f,Umbra,.02f,FortRed);Arch(h,side,(i-.5f)*.7f,.72f,.20f,.38f,Umbra,.02f,FortRed);}Terrace(h,1.3f,lime,Plaster,new("c4b08e"),.15f);
        Stamp(mask,new(x,z),5,2);
    }
    // Well with a ramp: bullocks walk down it and draw a leather bag of water up over a wheel.
    private void OxWell(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);var brick=Pick(ThinBrick,.05f);mesh.Lathe(new(0,-.5f,0),brick,Brick,14,new(.52f,0),new(.52f,.80f),new(.40f,.80f),new(.40f,.70f),new(.01f,.70f));mesh.Lathe(new(0,.18f,0),new("284b4b"),Pool,12,new(.38f,0),new(.01f,.01f));
        foreach(int q in new[]{-1,1})mesh.Beam(new(q*.42f,.2f,.1f),new(q*.22f,1.15f,.1f),.06f,Wood);mesh.Beam(new(-.34f,1.12f,.1f),new(.34f,1.12f,.1f),.05f,Wood);mesh.Beam(new(-.03f,1.06f,.1f),new(.03f,1.06f,.1f),.20f,Wood.Lightened(.1f));
        for(int i=0;i<8;i++)mesh.Box(0,-.6f,.62f+i*.24f,.90f,.88f-i*.09f,.26f,new("a98f68"),Clay);mesh.Beam(new(0,1.0f,.2f),new(0,.50f,2.3f),.018f,new("cdbb95"));mesh.Beam(new(0,1.0f,.05f),new(0,.3f,0),.018f,new("cdbb95"));
        mesh.Box(-.85f,-.3f,-.2f,.70f,.42f,.40f,brick.Lightened(.05f),Brick);mesh.Box(-.85f,.10f,-.2f,.58f,.03f,.28f,new("2f7276"),Pool);mesh.Box(-1.9f,-.2f,-.2f,1.4f,.26f,.16f,new("8c7a58"),Clay);mesh.Box(-1.9f,.05f,-.2f,1.4f,.03f,.08f,new("3d6f6c"),Pool);
        var p=mesh.World(new(-.16f,0,2.5f));Cow(p.X,p.Z);var r=mesh.World(new(.7f,0,.6f));Person(r.X,r.Z);
    }
    // Flat river boat with a straw house amidships, poled or towed, loaded with salt, grain or cotton.
    private void Patela(float x,float z,float yaw,int load,float k=1)
    {
        mesh.At(new(x,.02f,z),yaw);var hull=Pick([new("6b4a32"),new("5a3f2c"),new("7a583c")],.05f);const int n=8;
        Vector3 P(int i,float side,float y){float t=i/(float)n*2-1,b=.40f*(1-.55f*t*t*t*t);return new Vector3(t*1.75f,y+(y>0?.30f*Pow(Abs(t),3):0),side*b)*k;}
        for(int i=0;i<n;i++){foreach(int q in new[]{-1,1}){Vector3 a=P(i,q*.86f,-.22f),b=P(i+1,q*.86f,-.22f),c=P(i+1,q,.26f),e=P(i,q,.26f);if(q>0)mesh.Face(a,b,c,e,hull);else mesh.Face(b,a,e,c,hull);Vector3 f=P(i,q*.88f,.24f),g=P(i+1,q*.88f,.24f);if(q>0)mesh.Face(e,c,g,f,hull.Lightened(.15f));else mesh.Face(c,e,f,g,hull.Lightened(.15f));}mesh.Face(P(i,1*.88f,.14f),P(i+1,1*.88f,.14f),P(i+1,-1*.88f,.14f),P(i,-1*.88f,.14f),hull.Lightened(.10f));}
        var straw=Pick(Khar,.06f);for(int i=0;i<8;i++){float a=PI*i/8,b=PI*(i+1)/8;Vector3 Q(float t,float u)=>new Vector3(u,.18f+.46f*Sin(t),.36f*Cos(t))*k;mesh.Face(Q(a,-.62f),Q(b,-.62f),Q(b,.36f),Q(a,.36f),straw.Darkened(R(0,.1f)),Thatch);mesh.Face(Q(b,-.62f),Q(a,-.62f),Q(a,.36f),Q(b,.36f),straw.Darkened(.4f),Thatch);}
        for(int i=0;i<9;i++){float u=(i%2==0?R(.50f,1.15f):R(-1.2f,-.74f))*k,v=R(-.18f,.18f)*k;if(load==0)mesh.Dome(new(u,.14f*k,v),.14f*k,.16f*k,new("e9e4d8"),Cloth,7,2);else if(load==1)mesh.Box(u,.14f*k,v,.24f*k,.18f*k,.18f*k,new Color("d8ceb4").Darkened(R(0,.12f)),Cloth);else mesh.Dome(new(u,.14f*k,v),.13f*k,.20f*k,new("a68c5c"),Cloth,7,2);}
        mesh.Beam(new Vector3(-1.5f,.40f,0)*k,new Vector3(-2.35f,-.10f,.22f)*k,.05f*k,Wood);mesh.Beam(new Vector3(.62f,.2f,0)*k,new Vector3(.62f,1.75f,0)*k,.05f*k,Wood);mesh.Beam(new Vector3(.62f,1.70f,0)*k,new Vector3(1.6f,.42f,0)*k,.014f,new("cdbb95"));
        foreach(float u in new[]{-1.35f,1.40f})Stand(mesh.World(new Vector3(u,.24f,.05f)*k),yaw+PI/2);
    }
    // Tents of a camp: a screen of red cloth round the great one, small white ones beside it.
    private void Camp(float x,float z,float r)
    {
        var c=Surface(x,z);mesh.At(c);var red=new Color("a63a2e");for(int i=0;i<22;i++){float a=Tau*i/22,b=Tau*(i+1)/22;if(i==5)continue;Vector3 p=new(r*Cos(a),0,r*Sin(a)),q=new(r*Cos(b),0,r*Sin(b));var up=Vector3.Up*.52f;mesh.Face(q-up*.2f,p-up*.2f,p+up,q+up,i%2==0?red:red.Lightened(.12f),Cloth);mesh.Face(p-up*.2f,q-up*.2f,q+up,p+up,red.Darkened(.15f),Cloth);mesh.Beam(p,p+up*1.15f,.03f,Wood);}
        void Tent(float u,float v,float k,Color cloth){mesh.Lathe(new(u,-.05f,v),cloth,Cloth,14,new(k,0),new(k*.98f,.46f*k+.1f));mesh.Lathe(new(u,.46f*k+.05f,v),cloth.Lightened(.08f),Cloth,14,new(k*1.14f,-.05f),new(k*.60f,.34f*k),new(k*.16f,.84f*k),new(.02f,1.02f*k));mesh.Beam(new(u,k*1.4f,v),new(u,k*1.85f,v),.028f,Wood);mesh.Box(u+.12f,k*1.70f,v,.24f,.12f,.012f,new("3d7a4e"),Cloth);}
        Tent(0,0,r*.46f,new("c9963c"));foreach(var (u,v) in new[]{(-.62f,.30f),(.60f,.34f),(.1f,-.70f)})Tent(u*r,v*r,r*.20f,new("e6dcc6"));
    }
}
