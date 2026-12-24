using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Osaka in the spring of 1600, seen from the sea: the merchants' town of Senba with its ruler-straight streets between two canals
// in front, the quarter of the warriors behind it, and Hideyoshi's castle over all of them on the end of the Uemachi ridge.
// Rivers, moats, canals, streets and temples stand where they stood; the keep is drawn larger than its share so that it can be read.
internal sealed partial class Port
{
    private const float WardW=-15.4f, WardE=17.4f, WardS=-18.6f, WardN=-52.1f;
    private static readonly Vector2 Bailey=new(-.6f,-35.4f);
    private readonly List<Vector2> afloat=[];
    // How closely built the ground is.
    private static float Naniwa(Vector2 p)
    {
        if(p.X is >-18.4f and <20.4f&&p.Y is >-55.2f and <-16)return 0;
        float Edge(float v,float from,float to)=>1-Mathf.SmoothStep(from,to,v);
        if(p.Y is >-16.4f and <31.6f&&p.X>-18){if(p.X<34.4f)return 1;float s=Edge(p.X,34,42)*.45f;return p.Y is >-14 and <4?Max(s,.42f*Edge(p.X,58,70)):s;}
        if(p.Y>=31.6f&&p.Y<58&&p.X>-17)return Edge(p.Y,44,57)*Edge(p.X,16,33)*.95f;
        if(p.X<-18.4f&&p.Y is >-26 and <24)return Edge(-p.X,32,46)*Edge(Abs(p.Y+1),15,24)*.95f;
        if(p.X is >-25 and <-18&&p.Y<51)return .8f;
        if(p.Y<=-16&&p.X>19&&p.X<33)return .55f*Edge(-p.Y,30,54);
        if(new Vector2((p.X-90)/14,(p.Y+10)/13).Length()<1)return .55f;
        return 0;
    }

    private void OsakaCastle()
    {
        var c=Bailey;float half=9.1f,foot=-1.0f;var sand=new Color("c2b59a");
        Vector2 ote=new(3.2f,WardS),tama=new(WardE,-48),kyo=new(WardW,-22);
        // Outer ward: walls out of the water, a strip of ground behind the parapet, turrets at the bends.
        Ishigaki(new(WardW,WardS),new(WardE,WardS),foot,WardLevel,.85f,true,ote);Ishigaki(new(WardE,WardS),new(WardE,WardN),foot,WardLevel,.85f,true,tama);
        Ishigaki(new(WardE,WardN),new(WardW,WardN),foot,WardLevel,.85f);Ishigaki(new(WardW,WardN),new(WardW,WardS),foot,WardLevel,.85f,true,kyo);
        mesh.At(Vector3.Zero);float mx=(WardW+WardE)/2,mz=(WardS+WardN)/2,lx=WardE-WardW,lz=WardS-WardN;
        foreach(var (x,z,w,d) in new[]{(mx,WardS-.62f,lx,1.2f),(mx,WardN+.62f,lx,1.2f),(WardW+.62f,mz,1.2f,lz),(WardE-.62f,mz,1.2f,lz)}){mesh.Box(x,-1.0f,z,w,WardLevel+1.0f,d,sand,Paving);decks.Add(new(new(x,z),0,w,d,WardLevel));}
        foreach(var (x,z,a,w,f) in new[]{(WardW,WardS,0f,2.6f,3),(WardE,WardS,0f,2.6f,3),(WardE,WardN,PI,2.3f,2),(WardW,WardN,PI,2.3f,3),(-8.6f,WardS,0f,2.2f,2),(10.4f,WardS,0f,2.2f,2),(WardE,-29.0f,PI/2,2.1f,2),(WardE,-39.6f,PI/2,2.1f,2),(-4.6f,WardN,PI,2.1f,2),(7.4f,WardN,PI,2.1f,2),(WardW,-33.4f,-PI/2,2.1f,2),(WardW,-43.6f,-PI/2,2.1f,2)})
            Yagura(new(x+(x==WardW?.86f:x==WardE?-.86f:0),z+(z==WardS?-.74f:z==WardN?.74f:0)),a,WardLevel,w,w*.80f,f);
        // The far banks of the moats are faced with stone as well.
        StoneQuays(new(-13.5f,-48.5f,26,26),(x,z)=>Max(Abs(x+.25f-c.X),Abs(z+.25f-c.Y))>half+1.0f,WardLevel+.01f,1.25f);foreach(int q in new[]{-1,1}){Claim(c.X,c.Y+q*(half+2.3f),0,23.4f,1.3f);if(q<0)Claim(c.X-half-2.3f,c.Y,0,1.3f,23.4f);else foreach(float v in new[]{-6.6f,6.6f})Claim(c.X+half+2.3f,c.Y+v,0,1.3f,9.6f);}StoneQuays(new(-19.5f,-56,41,41),(x,z)=>(x<WardW-1||x>WardE+1||z<WardN-1||z>WardS+1)&&(x>-19||z<-26),.80f,.7f);
        // Causeways of earth and stone; a square court between two gates breaks the rush of an enemy.
        void Causeway(Vector2 a,Vector2 b,float w,float top)
        {
            var m=(a+b)/2;float l=a.DistanceTo(b),yaw=Atan2(-(b-a).Y,(b-a).X);mesh.At(new(m.X,0,m.Y),yaw);mesh.Box(0,-1.4f,0,l,1.4f+top,w,MoatStone[1],Rubble);mesh.Box(0,top-.06f,0,l+.02f,.08f,w-.18f,sand,Paving);foreach(int q in new[]{-1,1})mesh.Box(0,top,q*(w/2-.07f),l,.10f,.14f,MoatStone[3],Masonry);
            decks.Add(new(m,yaw,l,w,top+.02f));Claim(m.X,m.Y,yaw,l,w);for(int i=0;i<7;i++){var p=m+new Vector2(R(-.45f,.45f)*l,0).Rotated(-yaw)+new Vector2(0,R(-.4f,.4f)*w).Rotated(-yaw);Stand(new(p.X,top+.02f,p.Y),R(0,Tau));}
        }
        Causeway(ote+new Vector2(0,-.4f),ote+new Vector2(0,2.9f),2.6f,WardLevel-.06f);Causeway(tama+new Vector2(-.4f,0),tama+new Vector2(3.1f,0),2.3f,WardLevel-.06f);Causeway(kyo+new Vector2(.4f,0),kyo+new Vector2(-3.0f,0),2.3f,WardLevel-.06f);
        // Ramps down to the streets of the town.
        void Descent(Vector2 a,Vector2 b,float w)
        {
            var m=(a+b)/2;var t=(b-a).Normalized();float l=a.DistanceTo(b)/2,low=Surface(b.X,b.Y).Y+.02f,high=WardLevel-.04f;mesh.At(new(m.X,0,m.Y),Atan2(-t.Y,t.X));Vector3 P(int u,float y,int v)=>new(u*l,y,v*w/2);
            mesh.Face(P(-1,high,1),P(1,low,1),P(1,low,-1),P(-1,high,-1),sand,Paving);mesh.Face(P(-1,-1,1),P(1,-1,1),P(1,low,1),P(-1,high,1),MoatStone[1],Rubble);mesh.Face(P(1,-1,-1),P(-1,-1,-1),P(-1,high,-1),P(1,low,-1),MoatStone[1],Rubble);
            for(int i=0;i<9;i++){float k=(i+.5f)/9;mesh.Box((k*2-1)*l,Mathf.Lerp(high,low,k)-.03f,0,.07f,.045f,w-.1f,MoatStone[3],Masonry);}foreach(int q in new[]{-1,1})for(int i=0;i<4;i++){float k=(i+.5f)/4;mesh.Box((k*2-1)*l,Mathf.Lerp(high,low,k)-.25f,q*(w/2-.07f),l/2+.02f,.38f,.14f,MoatStone[3],Masonry);}
            Claim(m.X,m.Y,Atan2(-t.Y,t.X),l*2,w);for(int i=0;i<8;i++){float k=R(.05f,.95f);Stand(mesh.World(new((k*2-1)*l,Mathf.Lerp(high,low,k)+.01f,R(-.36f,.36f)*w)),R(0,Tau));}
        }
        Descent(ote+new Vector2(0,2.88f),ote+new Vector2(0,5.7f),2.6f);Descent(tama+new Vector2(3.08f,0),tama+new Vector2(5.4f,0),2.3f);Descent(kyo+new Vector2(-2.98f,0),kyo+new Vector2(-4.4f,0),2.3f);
        CastleGate(ote+new Vector2(0,-.80f),0,WardLevel,4.8f);CastleGate(tama+new Vector2(-.80f,0),PI/2,WardLevel,4.2f);CastleGate(kyo+new Vector2(.80f,0),-PI/2,WardLevel,4.2f);
        CastleGate(new(6.4f,-21.4f),PI/2,WardLevel,3.6f);Yagura(new(3.0f,-24.0f),0,WardLevel,3.6f,1.4f,2,.5f);
        // Inner bailey, twice as high again.
        float x0=c.X-half,x1=c.X+half,z0=c.Y+half,z1=c.Y-half;var sakura=new Vector2(x1,c.Y+.2f);var paradise=new Vector2(x0,c.Y+2.6f);
        Ishigaki(new(x0,z0),new(x1,z0),foot,BaileyTop,.80f);Ishigaki(new(x1,z0),new(x1,z1),foot,BaileyTop,.80f,true,sakura);Ishigaki(new(x1,z1),new(x0,z1),foot,BaileyTop,.80f);Ishigaki(new(x0,z1),new(x0,z0),foot,BaileyTop,.80f,true,paradise);
        mesh.At(Vector3.Zero);mesh.Box(c.X,BaileyTop-1.5f,c.Y,half*2-.05f,1.5f,half*2-.05f,sand.Lightened(.05f),Paving);decks.Add(new(c,0,half*2,half*2,BaileyTop));
        foreach(var (u,v,a,f) in new[]{(x0,z0,0f,3),(x1,z0,0f,3),(x1,z1,PI,2),(x0,z1,PI,2),(c.X-1.6f,z0,0f,2),(c.X+4.0f,z0,0f,2)})Yagura(new(u+(u==x0?.80f:u==x1?-.80f:0),v+(v==z0?-.66f:.66f)),a,BaileyTop,2.2f,1.7f,f);
        // Cherry Gate with its ramp; the roofed Bridge of Paradise on the other side, all lacquer and gold.
        {
            var m=sakura+new Vector2(1.9f,0);const float w=2.5f;mesh.At(new(m.X,0,m.Y));Vector3 a=new(-2.0f,BaileyTop,w/2),b=new(2.0f,WardLevel+.02f,w/2),d=new(2.0f,WardLevel+.02f,-w/2),e=new(-2.0f,BaileyTop,-w/2);mesh.Face(a,b,d,e,sand,Paving);
            mesh.Face(new(-2,-1,w/2),new(2,-1,w/2),b,a,MoatStone[1],Rubble);mesh.Face(new(2,-1,-w/2),new(-2,-1,-w/2),e,d,MoatStone[1],Rubble);for(int i=0;i<9;i++)mesh.Box(-1.8f+i*.45f,Mathf.Lerp(BaileyTop,WardLevel,(i+.5f)/9)-.03f,0,.07f,.05f,w-.1f,MoatStone[3],Masonry);
            for(float t=-2;t<2.4f;t+=.3f)Claim(m.X+t,m.Y,0,.5f,w,Way);CastleGate(sakura+new Vector2(-.80f,0),PI/2,BaileyTop,4.0f);for(int i=0;i<7;i++){float t=R(-1.7f,1.8f);Stand(new(m.X+t,Mathf.Lerp(BaileyTop,WardLevel,(t+2)/4)+.02f,m.Y+R(-.9f,.9f)),PI/2+(i%2)*PI);}
        }
        {
            CastleGate(paradise+new Vector2(.80f,0),-PI/2,BaileyTop,3.6f);const int n=6;float from=paradise.X-.1f,to=-13.0f;var red=new Color("8f2e20");
            for(int i=0;i<n;i++)
            {
                float a=Mathf.Lerp(from,to,i/(float)n),b=Mathf.Lerp(from,to,(i+1f)/n),y=Mathf.Lerp(BaileyTop,WardLevel,(i+.5f)/n)+.10f,l=Abs(a-b);var s=new Shell(0,0,l+.02f,1.36f);mesh.At(new((a+b)/2,0,paradise.Y));
                mesh.Box(0,y-.16f,0,l+.02f,.16f,1.3f,Wood.Darkened(.2f));foreach(int q in new[]{-1,1}){mesh.Beam(new(0,-1.2f,q*.52f),new(0,y-.1f,q*.52f),.13f,Wood.Darkened(.35f));mesh.Beam(new(-l/2,y,q*.60f),new(-l/2,y+.86f,q*.60f),.09f,red);mesh.Beam(new(-l/2,y+.26f,q*.60f),new(l/2,y+.26f,q*.60f),.05f,red);mesh.Beam(new(-l/2,y+.80f,q*.60f),new(l/2,y+.80f,q*.60f),.09f,GoldLeaf);}
                Gabled(s,y+.86f,.44f,.26f,Kawara[2],TubeTile,GoldLeaf,0,false,i is 0 or n-1?.14f:.02f);
            }
            Claim((from+to)/2,paradise.Y,0,Abs(from-to),1.6f);
        }
        Tenshu(c.X-3.9f,c.Y-4.2f,0);
        // Palace of the regent: halls set corner to corner like geese in flight, a garden with a pond on the south.
        void Palace(float u,float v,float w,float d,float yaw,float h,int form){Claim(c.X+u,c.Y+v,yaw,w+.3f,d+.3f);mesh.At(new(c.X+u,BaileyTop,c.Y+v),yaw);Reception(new(0,0,w,d),0,h,form);}
        Palace(-5.2f,4.4f,4.2f,2.9f,0,.62f,1);Palace(-1.2f,2.4f,4.0f,2.9f,0,.70f,1);Palace(2.6f,4.6f,3.8f,2.7f,0,.60f,1);Palace(3.9f,-3.4f,3.2f,3.0f,PI/2,.60f,1);Palace(6.6f,5.0f,2.2f,3.0f,0,.50f,1);
        mesh.At(new(c.X,BaileyTop,c.Y));mesh.Lathe(new(2.4f,.03f,-6.4f),new("3f5a50"),Pool,20,new(1.25f,0),new(.001f,.002f));Claim(c.X+2.4f,c.Y-6.4f,0,2.4f,2.4f);for(int i=0;i<16;i++){float a=Tau*i/16;mesh.Dome(new(2.4f+1.28f*Cos(a),-.03f,-6.4f+1.28f*Sin(a)),R(.12f,.24f),R(.08f,.2f),Pick(MoatStone,.05f),Rock,6,2);}
        Gardens(c+new Vector2(3.6f,-6.0f),new(5,2.8f),160,(x,z)=>Plant(R()<.62f?Pine:R()<.5f?Orchard:Elm,x,z,R(.9f,1.7f)),.40f);Gardens(c,new(8.4f,8.4f),44,(x,z)=>Plant(R()<.5f?Pine:Orchard,x,z,R(.9f,1.5f)),.46f);
        for(int i=0;i<60;i++){float x=c.X+R(-8.2f,8.2f),z=c.Y+R(-8.2f,8.2f);if(Free(new(x,z),.16f,.05f))Stand(new(x,BaileyTop,z),R(0,Tau));}
    }

    // Shitennoji, founded in 593 and raised again in 1600: gate, pagoda and halls in one line from the south.
    private void Shitennoji(float x,float z)
    {
        const float w=11.6f,d=17.0f;Claim(x,z,PI/2,w+.3f,d+.3f);var paint=new Color("8c3526");float y=0;for(int i=-6;i<=6;i++)for(int j=-6;j<=6;j++)y=Max(y,Surface(x+i*d/12,z+j*w/12).Y);var seat=new Vector3(x,y+.03f,z);mesh.At(seat,PI/2);mesh.Box(0,-1.8f,0,w,1.82f,d,new("c1b498"),Paving);var lime=LimePlaster[0];var tile=Kawara[2];
        foreach(int q in new[]{-1,1}){if(q>0)LotWall(w/2,-d/2,w/2,d/2,.62f,lime,tile);else{LotWall(-w/2,-d/2,-w/2,-1.1f,.62f,lime,tile);LotWall(-w/2,1.1f,-w/2,d/2,.62f,lime,tile);}LotWall(q*1.4f,d/2,q*w/2,d/2,.62f,lime,tile);LotWall(q*3.5f,-3.0f,q*3.5f,5.4f,.70f,lime,tile);LotWall(q*1.0f,5.4f,q*3.5f,5.4f,.70f,lime,tile);LotWall(q*1.9f,-3.0f,q*3.5f,-3.0f,.70f,lime,tile);}LotWall(-w/2,-d/2,w/2,-d/2,.62f,lime,tile);
        TempleGate(d/2,2.4f,paint,true);TempleGate(5.4f,2.0f,paint,true);Hondo(new(0,-.6f,3.0f,2.4f),.02f,.80f,paint,true);Hondo(new(0,-4.4f,4.6f,2.1f),.02f,.72f,paint,false);Hondo(new(-3.9f,-6.6f,2.0f,1.6f),.02f,.5f,paint,false);Hondo(new(4.0f,-6.4f,2.0f,1.6f),.02f,.5f,paint,false);
        decks.Add(new(new(x,z),PI/2,w,d,seat.Y+.02f));FiveRoofs(x+3.2f,z,PI/2,1.45f,paint);mesh.At(new(x,seat.Y,z+w/2),0);TempleGate(0,2.0f,paint,false);mesh.At(seat,PI/2);mesh.Lathe(new(-4.6f,.04f,1.2f),new("3f5a50"),Pool,20,new(.62f,0),new(.001f,.002f));
        for(int i=0;i<46;i++){float u=R(-.47f,.47f)*w,v=R(-.47f,.47f)*d;if(Abs(u)<3.8f&&v>-6)continue;var p=mesh.World(new(u,0,v));Plant(R()<.6f?Pine:R()<.5f?Elm:Orchard,p.X,p.Z,R(1.1f,2.1f));}
        for(int i=0;i<40;i++){float u=R(-.44f,.44f)*w,v=R(-.44f,.46f)*d;if(Abs(u)<2.6f&&v<4.4f)continue;Stand(mesh.World(new(u,.03f,v)),R(0,Tau));}
        Torii(x,z+d*.0f+w/2+1.4f,0,1.9f,new("8f8b82"));
    }

    private void Osaka()
    {
        void Level(float x,float z,float w,float d)=>Shelf(x,z,0,w,d,WardLevel-Measured(x,z),.25f);
        Level(1,-21.5f,30.6f,3.6f);Level(1,-49.2f,30.6f,3.6f);Level(-13.3f,-35.4f,2.0f,31);Level(13.8f,-35.4f,5.0f,31);Shelf(90.3f,-10.8f,PI/2,12.4f,18,.06f,2.4f);Shelf(18.6f,25.1f,0,20,8.8f,.06f,1.6f);
        // Streets of the merchants run from the castle to the sea, the cross streets from the river to the south: every block forty paces square.
        const float main=.34f,side=.28f;var over=new List<Vector2[]>();
        void Road(float half,bool bridged,params Vector2[] way){Street(half,way);if(bridged)over.Add(way);}
        Vector2[] Row(float x,float a,float b)=>[new(x,a),new(x,(a+b)/2),new(x,b)];Vector2[] Line(float z,float a,float b)=>[new(a,z),new((a+b)/2,z),new(b,z)];
        Road(.52f,true,new(3.2f,-15.6f),new(3.2f,-4),new(3.2f,8),new(3.2f,20),new(3.2f,32),new(3.2f,47));
        foreach(float x in new[]{-7.2f,8.2f,18.6f,29})Road(main,true,Row(x,-15.0f,x>20?40:47));
        foreach(float x in new[]{-12.2f,-2,13.4f,23.8f,33.6f}){Road(side,false,Row(x,-15.0f,5.8f));Road(side,false,Row(x,10,x is 13.4f or 23.8f?20.4f:29.8f));if(x<20)Road(side,false,Row(x,33.8f,x>10?44:50));}
        foreach(var (z,h) in new[]{(-15.2f,.46f),(-10.8f,.40f),(-5.6f,main),(-.3f,main),(5.6f,side),(10.2f,main),(15.2f,side),(20.4f,.40f),(29.8f,side),(33.8f,side),(38.6f,main),(43.8f,side)})Road(h,false,Line(z,-14.6f,z>30?26:34));
        Road(side,false,Line(25.6f,-14.6f,8.2f));Road(side,false,Line(25.6f,29,34));Road(side,false,Line(49.4f,-14,12));
        Claim(-8.2f,-16.0f,0,20,1.0f);Claim(12.6f,-16.0f,0,16,1.0f);
        // Bridges to Tenma and the streets there.
        Vector2[] tenma=[new(-14.6f,-10.8f),new(-24,-10.8f),new(-35,-10.8f),new(-46,-10.8f)],tenjin=[new(-14.6f,-.3f),new(-22,-.3f),new(-30,-.3f),new(-46,-.3f)],nani=[new(-14.6f,10.2f),new(-22,10.2f),new(-30,10.2f),new(-46,10.2f)];
        Street(.40f,tenma);Street(main,tenjin);Street(main,nani);foreach(float x in new[]{-35.6f,-40.6f})Road(side,true,Line2(x,-24,20));Road(side,true,Line2(-29.4f,-1,20));
        Vector2[] Line2(float x,float a,float b)=>[new(x,a),new(x,(a+b)/2),new(x,b)];
        // Highways: to Kyoto along the river, over the hills to Nara, to Shitennoji and Kumano, to Sakai by the shore, and west to Hyogo.
        Vector2[] kyoto=[new(-18.4f,-22),new(-20,-23),new(-26,-24.4f),new(-33,-34),new(-44,-58),new(-60,-90),new(-78,-126)],nara=[new(20.6f,-48),new(26,-49),new(34,-53),new(48,-58),new(76,-74),new(126,-98)];
        Vector2[] kumano=[new(34,-5.6f),new(48,-6.2f),new(62,-7.0f),new(76,-8.2f),new(83.6f,-9.8f)],shimo=[new(88,-1.2f),new(96,1.6f),new(110,6),new(126,12)],sakai=[new(34,20.4f),new(50,20),new(74,22),new(100,28),new(126,34)],hyogo=[new(-46,10.2f),new(-52,24),new(-56,46),new(-66,80),new(-74,126)];
        Vector2[] ike=[new(-46,-.3f),new(-62,-4),new(-86,-6),new(-126,-14)],moat=[new(3.2f,-15.6f),new(3.2f,-15.7f)];
        Street(.46f,kyoto);Street(.40f,nara);Street(.42f,kumano);Street(.34f,shimo);Street(.40f,sakai);Street(.36f,hyogo);Street(.32f,ike);
        Street(.32f,new(19.9f,-15.2f),new(20.8f,-26),new(20.8f,-38),new(20.6f,-48));Street(.32f,new(-14.6f,-15.2f),new(-18.4f,-16.4f),new(-18.6f,-22));Street(.34f,new(83.6f,-9.8f),new(83.4f,-1.4f),new(88,-1.2f),new(99,-1.4f));

        OsakaCastle();
        Shitennoji(90.3f,-10.8f);
        Tera(13.4f,25.1f,PI,9.0f,8.4f,true);Tera(23.8f,25.1f,PI,9.0f,8.4f,true);
        Jinja(-26.6f,-5.4f,PI/2,6.6f,4.6f,Vermilion.Darkened(.12f));Tera(-31.4f,-17.8f,PI/2,7.4f,7.6f,true);Jinja(45.0f,-1.8f,PI,6.0f,7.0f,Cedar[1]);Jinja(60.6f,-2.6f,PI,7.0f,8.0f,Vermilion.Darkened(.15f));Jinja(29.0f,45.6f,0,5.4f,6.4f,Vermilion.Darkened(.1f));Jinja(24.0f,-24.0f,PI,4.8f,5.8f,Cedar[0]);
        // Hideyoshi moved the temples to the edges, where their walls would serve in a siege.
        for(int i=0;i<6;i++){Tera(38.4f+i*4.5f,-10.2f,0,4.1f,5.6f);if(i is not(1 or 4 or 5))Tera(38.4f+i*4.5f,-2.4f,PI,4.1f,5.6f);}for(int i=0;i<5;i++)Tera(39.6f+i*4.6f,3.9f,0,4.2f,5.0f);for(int i=0;i<4;i++)Tera(-43.8f,-18+i*4.8f,PI/2,4.3f,5.0f);Tera(68.6f,-11.0f,0,4.6f,5.8f);Tera(74.0f,-4.6f,PI,4.6f,5.8f);
        // Outer line of defence of 1594: a dry moat over the ridge from canal to river, with a wall behind it.
        Dobei(new(35.6f,8.4f),new(34.9f,-14),.10f,new Vector2(35.2f,-5.6f));Dobei(new(34.9f,-14),new(33.4f,-34),.10f);Dobei(new(33.4f,-34),new(32.4f,-54),.10f,new Vector2(32.6f,-52.3f));
        foreach(var (x,z) in new[]{(35.0f,-14f),(33.4f,-34f),(35.6f,7.6f)})if(Inland(x,z)>.4f)Yagura(new(x,z),PI/2,Surface(x,z).Y+.05f,1.8f,1.5f,2,.45f);

        foreach(var way in over)SoribashiAlong(way,Abs(way[0].X-3.2f)<.1f?1.15f:.86f,.26f,false,6);
        SoribashiAlong(tenma,1.25f,.55f,true,17);SoribashiAlong(tenjin,1.15f,.50f,true,14);SoribashiAlong(nani,1.15f,.50f,true,14);SoribashiAlong(kyoto,1.1f,.42f,true,12);foreach(var way in new[]{nara,kumano,shimo,sakai,hyogo,ike})SoribashiAlong(way,.9f,.26f,false,14);
        SoribashiAlong([new(-13,29.8f),new(-19,29.8f),new(-24,29.8f)],.9f,.30f,false,9);SoribashiAlong([new(-13,20.4f),new(-19,20.4f),new(-24,20.4f)],.9f,.30f,false,9);

        SetAside();LayGreat();
        void Lot(float x,float z,float w,float d,float wealth,float yaw=0,float near=3){Vector2? at=Fits(x,z,yaw,w,d,.2f)?new(x,z):Settle(x,z,yaw,w,d);if(at is not Vector2 p||p.DistanceTo(new(x,z))>near)return;Claim(p.X,p.Y,yaw,w+.12f,d+.12f);Home(Style.Naniwa,p.X,p.Y,yaw,w,d,wealth);}
        // Seats of the great lords in the outer ward and before the main gate.
        foreach(var (x,z,w,d,a) in new[]{(-10.8f,-22.0f,5.2f,3.8f,0f),(-5.0f,-22.0f,5.0f,3.8f,0f),(10.8f,-22.0f,5.0f,3.8f,PI),(14.0f,-28.8f,4.6f,4.6f,PI/2),(14.0f,-34.6f,4.6f,4.6f,PI/2),(14.0f,-41.0f,4.6f,4.6f,PI/2),(-8.4f,-49.0f,5.2f,3.6f,0f),(-2.6f,-49.0f,5.2f,3.6f,0f),(3.4f,-49.0f,5.2f,3.6f,0f),(9.4f,-49.0f,5.0f,3.6f,0f),(-13.0f,-28.4f,4.6f,2.6f,-PI/2),(-13.0f,-39.4f,4.6f,2.6f,-PI/2)})Lot(x,z,w,d,2.8f,a,2);
        (float X,float Half)[] cut=[(-12.2f,.28f),(-7.2f,.34f),(-2,.28f),(3.2f,.52f),(8.2f,.34f),(13.4f,.28f),(18.6f,.34f),(23.8f,.28f),(29,.34f),(33.6f,.28f)];
        for(int i=0;i+1<cut.Length;i++){float a=cut[i].X+(i==3?1.4f:cut[i].Half),b=cut[i+1].X-(i==2?1.4f:cut[i+1].Half);Lot((a+b)/2,-12.95f,b-a-.26f,3.2f,2.8f,PI,1.2f);a=cut[i].X+cut[i].Half;b=cut[i+1].X-cut[i+1].Half;if(i!=4)Lot((a+b)/2,-8.15f,b-a-.26f,4.0f,2.3f,0,1.2f);}
        for(int i=0;i<4;i++){Lot(24.4f,-31.0f-i*5.2f,4.6f,4.4f,2.3f,-PI/2,3);Lot(29.4f,-19.0f-i*5.2f,4.6f,4.2f,2.2f,PI/2,3);}
        // Rice stores with their white ends to the water: along the Tosabori, on the island and by the canals.
        for(float z=18.4f;z<49;z+=3.1f){Lot(-13.7f,z,2.9f,1.9f,3,-PI/2,.8f);Lot(-21.3f,z,2.9f,1.8f,3,z%2<1?-PI/2:PI/2,1.2f);}for(float x=-14;x<32;x+=3.2f){Lot(x,9.0f,2.9f,1.5f,3,PI,.3f);Lot(x,29.2f,2.6f,1.3f,3,0,.3f);}for(float z=-13;z<6;z+=3.3f)Lot(-15.1f,z,2.9f,1.8f,3,-PI/2,.8f);
        // Shops wall to wall, the finest on the two streets of the castle.
        var fine=new Fabric(Style.Naniwa,new(1.35f,2.3f),new(1.9f,2.25f),new(0,.04f),.05f,true);var plain=new Fabric(Style.Naniwa,new(1.0f,1.8f),new(1.6f,2.2f),new(0,.06f),.05f,true);
        foreach(var (line,half) in streets.ToArray())Frontage(line,half,half>.38f?fine:plain,p=>Naniwa(p)*(half>.33f?1:.96f));
        foreach(var (x,z,rx,rz,a,f) in new[]{(-24f,-41f,3f,8f,.1f,.6f),(-30f,-27f,4f,3f,.3f,.7f),(-31f,16f,7f,5f,.1f,.75f),(40f,14f,6f,6f,.05f,.5f),(80f,-2f,5f,5f,.1f,.7f),(-49f,12f,4f,7f,.2f,.5f),(92f,3.6f,8f,3f,.05f,.6f)})Quarter(new(x,z),new(rx,rz),a,4.2f,5.0f,plain,f,.24f);
        for(int i=0;i<16000;i++)
        {
            float x=R(-47,72),z=R(-54,58),town=Naniwa(new(x,z));if(town<.03f||R()>town)continue;bool wide=R()<.45f;float b=wide?R(1.5f,2.3f):R(.95f,1.4f),d=wide?R(1.6f,2.3f):R(1.0f,1.5f),a=PI/2*random.Next(4);
            if(!Fits(x,z,a,b+.03f,d+.03f,.4f))continue;Claim(x,z,a,b,d);Home(Style.Naniwa,x,z,a,b,d,town>.6f?R(.0f,.6f):R(-.99f,.2f));
        }
        // Villages of the delta, each on its own mound among the paddies.
        foreach(var (cx,cz,n) in new[]{(52f,38f,9),(34f,58f,8),(60f,62f,9),(84f,46f,9),(108f,18f,9),(110f,-20f,9),(74f,-34f,10),(52f,-34f,9),(50f,-72f,9),(20f,-72f,10),(-8f,-72f,9),(-36f,-70f,8),(-62f,-46f,10),(-66f,-14f,9),(-72f,22f,10),(-44f,36f,9),(-46f,62f,9),(-74f,54f,9),(-30f,88f,8),(8f,82f,8),(92f,-60f,9),(-94f,-60f,9),(-98f,4f,9),(-30f,-104f,9),(40f,-106f,9),(20f,40f,6)})
            for(int i=0;i<n*4;i++){var p=new Vector2(cx,cz)+Vector2.FromAngle(R(0,Tau))*6.0f*Sqrt(R());bool farm=i%3!=0;float a=R(-.25f,.25f)+(R()<.3f?PI/2:0),b=farm?R(2.0f,2.7f):R(1.1f,1.6f),d=farm?R(1.8f,2.3f):R(1.0f,1.5f);if(!Fits(p.X,p.Y,a,b,d,.5f))continue;Claim(p.X,p.Y,a,b+.1f,d+.1f);Home(Style.Naniwa,p.X,p.Y,a,b,d,farm?-1:-.9f);}
        LayEdge(new(30,30),new(4,14),1.35f);

        // Stone facings where the town meets its canals and the river, with steps for the lighters.
        StoneQuays(new(-28,-24,66,82),(x,z)=>z>-15.4f&&(x>-26||z<14)&&(x>-19.5f?x<34:z is >-24 and <52),.30f,.34f);

        // Traffic on the water: lighters with rice, passengers' boats to Fushimi, coasters at the river mouth, a lord's roofed barge.
        void Afloat(float x,float z,float a,float room,Action<float,float,float> boat){if(Inland(x,z)<-room&&Inland(x+Cos(a)*1.3f,z-Sin(a)*1.3f)<-.3f&&Inland(x-Cos(a)*1.3f,z+Sin(a)*1.3f)<-.3f&&afloat.All(p=>p.DistanceTo(new(x,z))>1.5f)){afloat.Add(new(x,z));boat(x,z,a);}}
        for(int i=0;i<620;i++){float x=R(-34,-15),z=R(-24,54);if(Inland(x,z)>-.6f)continue;var g=new Vector2(Inland(x+.4f,z)-Inland(x-.4f,z),Inland(x,z+.4f)-Inland(x,z-.4f));if(g.Length()<.01f)continue;float a=Atan2(g.X,g.Y)+(R()<.5f?PI:0)+R(-.12f,.12f);if(R()<.17f)Afloat(x,z,a,.6f,(u,v,b)=>RiverBoat(u,v,b,R()<.5f?0:random.Next(1,3)));}
        for(int i=0;i<520;i++){float x=R(-15,36),z=R()<.5f?R(6.6f,9.6f):R(30,34.4f);if(R()<.12f)Afloat(x,z,R()<.5f?0:PI,.5f,(u,v,b)=>RiverBoat(u,v,b,R()<.6f?0:random.Next(1,3),.80f));}for(int i=0;i<120;i++){float z=R(34,60);if(R()<.10f)Afloat(R(4.4f,6.0f),z,PI/2,.5f,(u,v,b)=>RiverBoat(u,v,b,i%3,.8f));}
        Afloat(-21.0f,2.6f,PI/2+.05f,.8f,(u,v,b)=>RiverBoat(u,v,b,3,1.5f));Afloat(-20.4f,-6.0f,PI/2-.2f,.8f,(u,v,b)=>RiverBoat(u,v,b,3,1.3f));
        for(int i=0;i<900;i++){float x=R(-30,96),z=R(50,124);if(Inland(x,z)>-1.1f||R()>.05f)continue;var g=new Vector2(Inland(x+.5f,z)-Inland(x-.5f,z),Inland(x,z+.5f)-Inland(x,z-.5f));float a=Atan2(g.X,g.Y)+R(-.2f,.2f)+(R()<.5f?PI:0);if(z<70||R()<.6f)Afloat(x,z,a,1.1f,(u,v,b)=>Coaster(u,v,b,v>66&&R()<.7f,R(.9f,1.1f)));}
        foreach(var (x,z,a) in new[]{(-20.0f,51.2f,.3f),(-18.2f,53.6f,.4f),(-21.8f,54.0f,.35f),(-14.0f,56.6f,.6f)})Afloat(x,z,a,.8f,(u,v,b)=>Coaster(u,v,b,false,.95f));

        // Pines on the banks and the moats, cherries, camphor and maples round the shrines, bamboo and persimmon by the farms.
        void Court(float x,float z){float k=R();Plant(k<.44f?Pine:k<.68f?Orchard:k<.84f?Elm:Thicket,x,z,R(.9f,1.6f));}void Bank_(float x,float z)=>Plant(R()<.60f?Pine:R()<.6f?Willow:Orchard,x,z,R(1.0f,1.8f));
        Gardens(new(1,-35.4f),new(17,17),900,(x,z)=>{if(Max(Abs(x-Bailey.X),Abs(z-Bailey.Y))>9.4f)Plant(R()<.7f?Pine:Orchard,x,z,R(1.1f,2.0f));},.40f);for(float t=-20;t<21;t+=.9f){if(R()<.75f&&Abs(t-3.2f)>2.7f)Plant(Pine,t,-16.0f+R(-.1f,.1f),R(1.2f,1.9f));if(R()<.7f&&Free(new(20.9f,t-36),.25f,.05f))Bank_(20.9f,t-36);if(R()<.7f&&Free(new(-18.5f,t-36),.25f,.05f))Bank_(-18.5f,t-36);if(R()<.7f&&Free(new(t,-55.4f),.25f,.05f))Bank_(t,-55.4f);}
        Gardens(new(10,8),new(28,28),1500,Court,.34f);Gardens(new(50,-3),new(17,12),1000,(x,z)=>Plant(R()<.45f?Pine:R()<.5f?Elm:R()<.5f?Cypress:Thicket,x,z,R(1.3f,2.4f)),.40f);Gardens(new(-34,0),new(12,24),700,Court,.38f);Gardens(new(4,44),new(18,12),420,Court,.40f);Gardens(new(90,-8),new(15,14),500,Court,.42f);
        for(int i=0;i<2400;i++){float x=R(-40,70),z=R(-60,70),e=Inland(x,z);if(e is >.35f and <1.3f&&R()<.30f&&Fits(x,z,0,.4f,.4f,.05f))Bank_(x,z);}
        // Rice first of all; cotton, barley, rape and vegetables on the drier ridges.
        Color[] paddy=[new("7f9a4c"),new("8ea653"),new("74914a"),new("98a95c"),new("86a050"),new("a3a85e"),new("6f8c48")];Color[] ridge=[new("93944c"),new("7d8d46"),new("b9b25a"),new("8a7550"),new("6f8544"),new("a89a5c")];
        Farmland(new(36,-54),new(90,0),new(0,40),22,12,paddy);Farmland(new(36,6),new(34,0),new(0,60),10,16,paddy);Farmland(new(72,4),new(54,0),new(0,86),14,20,paddy);Farmland(new(-14,54),new(50,4),new(0,44),14,12,paddy);Farmland(new(-126,24),new(94,2),new(0,100),24,24,paddy);Farmland(new(-126,-126),new(94,0),new(0,150),24,34,paddy);Farmland(new(-30,-126),new(156,0),new(0,68),38,16,paddy);Farmland(new(62,-22),new(64,0),new(0,24),16,8,ridge);
        foreach(var c in new Vector3[]{new(70,-20,6),new(46,-20,5),new(104,-34,7),new(66,-46,5),new(24,-82,5),new(-52,-28,5),new(-80,-34,6),new(-60,40,5),new(-86,70,6),new(60,46,4),new(96,60,5),new(-54,-98,6),new(80,-90,7),new(112,-70,7)})Woodland(new(c.X,c.Y),c.Z,1.3f,(k,y)=>k<.5f?Pine:k<.7f?OakA:k<.86f?Thicket:Cypress,1.2f,2.2f);
        float Town(Vector2 p)=>Naniwa(p)>.3f||p.X is >-19 and <21&&p.Y is >-56 and <-16?1:0;
        Scatter(2800,new(-124,-124,248,240),.24f,(k,y)=>k<.3f?Scrub:k<.4f?Bramble:k<.70f?Pine:k<.80f?Elm:k<.90f?Thicket:Orchard,Town,1.0f,2.0f);
        Avenues(1.8f,k=>k<.75f?Pine:k<.9f?Elm:Cypress,1.1f,1.9f,.55f);Kitchen(420,Naniwa);Herds(6,Town,Cow,2,5);Traffic(30);
        Meadow(.36f,.24f,.16f,Town,.8f);
        // Market of the rice brokers on the bank, porters and shoppers.
        for(int i=0;i<90;i++){float x=R(-15.6f,34),z=R(-15,47);bool onMain=Abs(x-3.2f)<1.0f||Abs(z-20.4f)<.9f&&x<34;if(!onMain||!Free(new(x,z),.32f,.05f))continue;mesh.At(Surface(x,z),PI/2*random.Next(4));if(R()<.5f)Stall(.7f,.45f,R(.40f,.46f),R(.48f,.55f),NorenDye);else Bales(0,0,0,random.Next(2,4),random.Next(1,3),true);}
        Crowd(1.1f);
        void Throng(int n,float x0,float x1,float z0,float z1){for(int i=0;i<n;i++){float x=R(x0,x1),z=R(z0,z1);if(Free(new(x,z),.12f,.05f))Person(x,z);}}
        Throng(260,2.6f,3.8f,-15,47);Throng(110,-14,33,20.0f,20.8f);Throng(120,-7.6f,-6.8f,-14,46);Throng(80,7.9f,8.5f,-14,46);Throng(60,-14,33,-15.8f,-14.8f);Throng(60,-15.6f,-14.4f,16,48);
    }
}
