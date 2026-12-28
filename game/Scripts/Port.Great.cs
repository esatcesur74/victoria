using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// The great works. Each city keeps a place for them from the start; the body rises there stage by stage:
// 1 foundations, 2 walls, 3 the last stones, 4 done.
internal sealed partial class Port
{
    public readonly record struct Great(string Id,int Stage);
    // Two broad lots, two long ones and the root of the great mole.
    private sealed record Grounds(Holding? Craft,Holding? Name,Holding? Gate,Holding? Water,Holding? Mole,bool Afloat,float[] Ways);
    private const float BroadW=7.8f,BroadD=6.4f,GateLong=16.5f,WaterLong=18.6f;
    private Grounds? grounds;
    private static Grounds? izmirGrounds;
    private bool Oriental=>Ways is Culture.Chinese or Culture.Japanese;
    private bool Domed=>Ways is not (Culture.Venetian or Culture.Dutch or Culture.English or Culture.Lusitan or Culture.Castilian or Culture.Parisian or Culture.Chinese or Culture.Japanese or Culture.Malaccan or Culture.Philippine or Culture.Mexican);

    private void LayGreat()
    {
        if(wanted==null&&site!=CitySite.Izmir)return;
        // Wishes: where each city has room and the governor can see it. The search takes the nearest place that is free.
        (Vector2 At,float Yaw) craft,name,gate,water,mole;
        switch(site)
        {
            case CitySite.Venice:
                craft=(new(40.6f,19.6f),-.16f);name=(new(-31.5f,17.8f),.04f);gate=(new(-53,14),-.5f);water=(new(50.6f,-33.8f),PI+.3f);mole=(new(45.2f,1),PI/2);break;
            case CitySite.Amsterdam:
                craft=(new(47,6),-.28f);name=(new(-48,-4.5f),-.28f);gate=(new(-42,-14),1.05f);water=(new(20,-33),-.28f);mole=(new(-33,12.6f),-.10f);break;
            case CitySite.Isfahan:
                craft=(new(-44,17),0);name=(new(47,4),0);gate=(new(40,-27),-.55f);water=(new(27,29),PI/2);mole=(new(0,0),0);break;
            case CitySite.Istanbul:
                craft=(new(33,-22),.1f);name=(new(43,-8),.1f);gate=(new(52,-22),PI/2);water=(new(40,-38),.1f);mole=(new(-4.5f,-23.2f),PI);break;
            case CitySite.Bursa:
                craft=(new(-27,6),.1f);name=(new(28.5f,3),.1f);gate=(new(47,13),PI/2);water=(new(-30,-15),.1f);mole=(new(0,0),0);break;
            case CitySite.Salonica:
                craft=(new(-28,-3),.1f);name=(new(-15,-26),.1f);gate=(new(27,-12),PI/2);water=(new(-24,-46),.1f);mole=(new(-33,15.6f),0);break;
            case CitySite.Cairo:
                craft=(new(0,19),.1f);name=(new(-34,10),.1f);gate=(new(-40,-20),PI/2);water=(new(-38,24),.1f);mole=(new(-4,36),.3f);break;
            case CitySite.London:
                craft=(new(15,-34),.1f);name=(new(-24,28),.1f);gate=(new(33,-30),PI/2-.3f);water=(new(-20,-44),.2f);mole=(new(50.6f,8.6f),.1f);break;
            case CitySite.Lisbon:
                craft=(new(-34,-5),.1f);name=(new(-31,-12),.1f);gate=(new(46,-9),PI/2-.4f);water=(new(30,-24),.2f);mole=(new(28,11),.3f);break;
            case CitySite.Seville:
                craft=(new(38,-9),.1f);name=(new(-58,-13),.1f);gate=(new(40,-28),PI/2-.4f);water=(new(-12,-44),.2f);mole=(new(45.6f,Arenal(45.6f)-.6f),.05f);break;
            case CitySite.Paris:
                craft=(new(54,-22),.1f);name=(new(-48,-17),.1f);gate=(new(28,-44),PI/2-.4f);water=(new(-26,-46),.2f);mole=(new(54,VilleBank(54)-.6f),-.5f);break;
            case CitySite.Agra:
                craft=(new(56,-16),.1f);name=(new(-28,4),.1f);gate=(new(47,-38),PI/2-.4f);water=(new(-16,-28),.2f);mole=(new(-28,Yamuna(-28)-.6f),.08f);break;
            case CitySite.Timbuktu:
                craft=(new(-34,2),.1f);name=(new(25,-12),-.2f);gate=(new(-31,-14),PI/2-.3f);water=(new(33,-2),PI/2);mole=(new(1.6f,NigerBank(1.6f)-.6f),0);break;
            case CitySite.Manila:
                craft=(new(-70,-22),.6f);name=(new(47,-9),.1f);gate=(new(42,-14),PI/2-.3f);water=(new(30,-44),.2f);mole=(new(16,ManilaBay(16)-.6f),0);break;
            case CitySite.Mexico:
                craft=(new(29,-14),.0f);name=(new(-37,-6),PI/2);gate=(new(29.6f,20),PI/2);water=(new(-36,30),PI/2);mole=(new(-8,-45.4f),PI);break;
            case CitySite.Malacca:
                craft=(new(-66,-14),.1f);name=(new(37,-24),.1f);gate=(new(33,-20),PI/2);water=(new(42,-38),.1f);mole=(new(-29,Strait(-29)-.6f),0);break;
            case CitySite.Osaka:
                craft=(new(43,15),0);name=(new(-38,17),.05f);gate=(new(41,-20),PI/2);water=(new(56,-26),PI/2-.1f);mole=(new(-14.4f,54.4f),-PI/2);break;
            case CitySite.Beijing:
                craft=(new(42,56),.05f);name=(new(-32,56),.05f);gate=(new(54,48),PI/2-.2f);water=(new(-58,56),PI/2-.1f);mole=(new(0,0),0);break;
            case CitySite.Surat:
                craft=(new(47,-6),0);name=(new(-49,-9),0);gate=(new(50,-24),-.9f);water=(new(-3,-37),.05f);mole=(new(-49,2),.0f);break;
            default:
                craft=(new(33,14),-.12f);name=(new(-30,14.5f),.12f);gate=(new(-45,-2),PI/2);water=(new(-20,-26),.06f);mole=(new(-25.1f,16.4f),-.05f);break;
        }
        bool afloat=site==CitySite.Venice;
        Holding? Broad((Vector2 At,float Yaw) wish)
        {
            if(afloat)return new(wish.At,wish.Yaw,1);
            // Near the wish, but level ground counts for more: every step of the slope has to be walled up.
            Holding? best=null;float least=float.MaxValue;
            for(float away=0;away<15&&away*.10f<least;away+=.8f)
            {
                int turns=away==0?1:10+(int)away;
                for(int i=0;i<turns;i++)foreach(float turn in new[]{0,.25f,-.25f,.6f,-.6f})
                {
                    var h=new Holding(wish.At+Vector2.FromAngle(i*Tau/turns)*away,wish.Yaw+turn,1,true);
                    float low=float.MaxValue,high=float.MinValue;
                    for(int u=-1;u<=1;u++)for(int v=-1;v<=1;v++){float y=Along(h,u*BroadW/2,v*BroadD/2);low=Min(low,y);high=Max(high,y);}
                    float cost=away*.10f+(high-low)+Abs(turn)*.3f;
                    if(cost<least&&Fits(h.At.X,h.At.Y,h.Yaw,BroadW,BroadD,.3f)){least=cost;best=h;}
                }
            }
            if(best is Holding found)Claim(found.At.X,found.At.Y,found.Yaw,BroadW,BroadD);
            return best;
        }
        // A long lot may cross roads, ditches and water, but no house.
        Holding? Long((Vector2 At,float Yaw) wish,float length,float wide,bool wet)
        {
            Holding? best=null;float least=float.MaxValue;
            for(float away=0;away<13;away+=.8f)
            {
                int turns=away==0?1:10+(int)away;
                for(int i=0;i<turns;i++)foreach(float turn in new[]{0,.2f,-.2f,.45f,-.45f})
                {
                    var at=wish.At+Vector2.FromAngle(i*Tau/turns)*away;float yaw=wish.Yaw+turn;var along=new Vector2(Cos(yaw),-Sin(yaw));
                    float cost=away*.4f+Abs(turn);
                    for(float t=-length/2;t<=length/2;t+=.4f)for(float q=-wide/2;q<=wide/2;q+=.3f)
                    {
                        var p=at+along*t+new Vector2(-along.Y,along.X)*q;
                        if(!Cell(p.X,p.Y,out int cell)||plan[cell]==Built)cost+=.35f;
                        else if(!wet&&GroundAt(p.X,p.Y)<.1f)cost+=.35f;
                    }
                    // Arches may span a valley, not a gorge.
                    if(wet){float low=float.MaxValue,high=float.MinValue;for(float t=-length/2;t<=length/2;t+=1){float y=GroundAt((at+along*t).X,(at+along*t).Y);low=Min(low,Max(y,-1));high=Max(high,y);}cost+=Max(0,high-low-3.2f)*1.4f;}
                    if(cost<least){least=cost;best=new(at,yaw,1);}
                }
                if(least<away*.4f)break;
            }
            if(best is Holding h)
            {
                // Roads stay roads where the work crosses them.
                var along=new Vector2(Cos(h.Yaw),-Sin(h.Yaw));
                for(float t=-length/2;t<=length/2;t+=.1f)for(float q=-wide/2;q<=wide/2;q+=.1f)
                {var p=h.At+along*t+new Vector2(-along.Y,along.X)*q;if(Cell(p.X,p.Y,out int cell)&&plan[cell]==Open)plan[cell]=Built;}
            }
            return best;
        }
        var g=Long(gate,GateLong,1.9f,afloat);
        var ways=new List<float>();
        if(g is Holding line)for(float t=-GateLong/2+1.5f;t<GateLong/2-1.5f;t+=.25f)
        {
            var p=line.At+new Vector2(Cos(line.Yaw),-Sin(line.Yaw))*t;
            if(Cell(p.X,p.Y,out int cell)&&plan[cell]==Way&&(ways.Count==0||t-ways[^1]>3))ways.Add(t+.35f);
        }
        if(ways.Count==0)ways.Add(0);
        var w=Long(water,WaterLong,1.2f,true);
        grounds=new(Broad(craft),Broad(name),g,w,site is CitySite.Isfahan or CitySite.Bursa or CitySite.Beijing?null:new(mole.At,mole.Yaw,1),afloat,[..ways]);
        if(site==CitySite.Izmir)izmirGrounds=grounds;
    }

    private void DrawGreats(IReadOnlyList<Great> greats)
    {
        if(site==CitySite.Izmir)grounds=izmirGrounds;
        if(grounds==null)return;
        bool craft=false,name=false;
        foreach(var work in greats)
        {
            float rise=work.Stage switch{1=>.16f,2=>.55f,_=>1};bool done=work.Stage>3;
            random=new(work.Id.Length*977+(int)site);
            switch(work.Id)
            {
                case "harbour":if(grounds.Mole is Holding m)DeepHarbour(m,work.Stage);else if(grounds.Gate is Holding r)CaravanRoad(r,work.Stage);break;
                case "walls":if(grounds.Gate is Holding l)GreatWalls(l,rise,done);break;
                case "waters":if(grounds.Water is Holding a)Aqueduct(a,work.Stage);break;
                case "bazaar":if(grounds.Craft is Holding b){craft=true;CoveredBazaar(b,rise,done);}break;
                case "mills":if(grounds.Craft is Holding f){craft=true;GreatMills(f,rise,done);}break;
                case "library":if(grounds.Name is Holding n){name=true;GreatLibrary(n,rise,done);}break;
            }
        }
        // Until the first stone is laid the lots are kitchen gardens like the rest.
        if(grounds.Afloat)return;
        foreach(var (lot,taken) in new[]{(grounds.Craft,craft),(grounds.Name,name)})
            if(!taken&&lot is Holding h)foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})Spare(h with{At=Spot(h,i*1.86f,j*1.52f)});
    }

    private readonly record struct Stuff(Color Wall,int Layer,Color Trim,Color Roof,int RoofLayer,Color Dome,int DomeLayer);
    private Stuff Fine=>Ways switch
    {
        Culture.Venetian=>new(new("c4b394"),Masonry,new("d3cab7"),new("a9583c"),Tile,LeadGrey,Lead),
        Culture.Dutch=>new(new("8a503d"),Brick,Marble,new("5b5552"),Slate,new("7f9f90"),Lead),
        Culture.English=>new(new("9a5641"),Brick,Caen,new("62696c"),Slate,WeatheredLead,Lead),
        Culture.Castilian=>new(new("cbb68c"),Masonry,Sandstone,new("a9694a"),Tile,new("4f7f94"),Faience),
        Culture.Parisian=>new(new("cbc0a8"),Masonry,Lutetian,new("5c656c"),Slate,new("7f898d"),Lead),
        Culture.Philippine=>new(Chunam[2],Plaster,Adobe[1],StraitsTile[1],Tile,Chunam[0],Plaster),
        Culture.Mexican=>new(Tezontle[2],Rubble,Cantera,Ladrillo,Tile,new("4f7a86"),Faience),
        Culture.Malaccan=>new(Chunam[1],Plaster,Granite,StraitsTile[1],Tile,Chunam[0],Plaster),
        Culture.Japanese=>new(new("9c968a"),Rubble,new("a9a497"),new("5b6066"),TubeTile,new("5b6066"),TubeTile),
        Culture.Chinese=>new(new("8f8c86"),Brick,WhiteStone,new("73797b"),TubeTile,Jade,TubeTile),
        Culture.Lusitan=>new(new("d6caaf"),Masonry,Lioz,new("a85f42"),Tile,LisbonLead,Lead),
        Culture.Persian=>new(new("cbb088"),Clay,new("e2d3ae"),new("c6a57a"),Clay,new("4a989f"),Faience),
        Culture.Cairene=>new(new("cbb58c"),Masonry,new("ddceae"),new("c3ad86"),Clay,new("d6c6a2"),Masonry),
        Culture.Songhay=>new(Banco[2],Clay,Alhor[2],Banco[4],Clay,Banco[4],Clay),
        Culture.Gujarati=>new(new("b98a66"),Brick,new("d3bd9a"),new("a8674a"),Tile,new("d2c6b0"),Plaster),
        _=>new(new("b9aa8d"),Masonry,new("cbc1ab"),new("a9583c"),Tile,LeadGrey,Lead)
    };
    // Venice keeps its white stone for churches and libraries.
    private Stuff Plain=>Ways==Culture.Venetian?Fine with{Wall=new("ab6d55"),Layer=Brick}:Fine;
    private void Crown(float x,float y,float z,float r,bool humble=false)
    {
        if(humble&&Ways==Culture.Persian)mesh.Dome(new(x,y-.02f,z),r*1.08f,r*.78f,Fine.Roof.Darkened(R(0,.06f)),Clay,16,5);
        else if(Ways==Culture.Persian)PersianDome(new(x,y,z),r,r*.34f,Fine.Dome,Fine.Wall);else if(Domed)Cupola(x,y,z,r,Fine.Dome,Fine.DomeLayer);
        else
        {
            // Christian cities end their domes in a lantern, not in a crescent.
            mesh.Lathe(new(x,y,z),Fine.Trim,Masonry,16,new(r*1.04f,0),new(r*1.04f,r*.26f));mesh.Dome(new(x,y+r*.24f,z),r,r*.80f,Fine.Dome,Fine.DomeLayer,20,6);
            mesh.Lathe(new(x,y+r*1.0f,z),Fine.Trim,Masonry,8,new(r*.20f,0),new(r*.20f,r*.30f),new(r*.25f,r*.33f));mesh.Dome(new(x,y+r*1.33f,z),r*.23f,r*.24f,Fine.Dome,Fine.DomeLayer,10,4);Finial(new(x,y+r*1.55f,z),r*.30f,false);
        }
    }

    // Levels the lot and sets the pen on its floor. On a slope the terrace shows as a retaining wall.
    private void Terrace(Holding h,float w,float d)
    {
        float top=grounds!.Afloat?DeckTop:float.MinValue;
        if(!grounds.Afloat)for(int i=-2;i<=2;i++)for(int j=-2;j<=2;j++){var p=Spot(h,i*w/4,j*d/4);top=Max(top,Surface(p.X,p.Y).Y);}
        top+=.14f;   // clear of the grass
        if(grounds.Afloat)
        {
            // The lagoon gives no building ground: it is made of piles, brick and Istrian stone.
            mesh.At(new(h.At.X,0,h.At.Y),h.Yaw);
            mesh.Box(0,-2,0,w+.3f,2.16f,d+.3f,WetStone,Rubble);mesh.Box(0,.1f,0,w,top-.12f,d,QuayStone,Masonry);
            for(float u=-w/2;u<=w/2+.01f;u+=w/9)foreach(int q in new[]{-1,1})mesh.Beam(new(u,-1.4f,q*(d/2+.22f)),new(u,top+R(.02f,.3f),q*(d/2+.22f)),.12f,Wood.Darkened(R(0,.25f)));
        }
        mesh.At(new(h.At.X,top,h.At.Y),h.Yaw);
        if(!grounds.Afloat)mesh.Box(0,-3,0,w,3,d,Ways==Culture.Songhay?new Color("a08763"):new Color("a3967d"),Rubble);
        if(Ways==Culture.Songhay){mesh.Box(0,-.06f,0,w+.12f,.10f,d+.12f,new("c2a97f"),Clay);return;}
        mesh.Box(0,-.06f,0,w+.12f,.09f,d+.12f,QuayStone.Lightened(.12f),Masonry);
        mesh.Box(0,.02f,0,w-.2f,.02f,d-.2f,new("a39a88"),Paving);
    }

    // Open shell of a building in hand: outer walls that rise unevenly and the cross walls inside.
    private void Rising(Shell s,float h,Color tone,int layer,int bays)
    {
        const float t=.20f;int n=Math.Max(3,(int)(s.W/.9f)),m=Math.Max(3,(int)(s.D/.9f));
        for(int i=0;i<n;i++)foreach(int q in new[]{-1,1})mesh.Box(s.X+((i+.5f)/n-.5f)*s.W,-.1f,s.Z+q*(s.D-t)/2,s.W/n,.1f+h*R(.82f,1.04f),t,tone,layer);
        for(int i=0;i<m;i++)foreach(int q in new[]{-1,1})mesh.Box(s.X+q*(s.W-t)/2,-.1f,s.Z+((i+.5f)/m-.5f)*s.D,t,.1f+h*R(.82f,1.04f),s.D/m,tone,layer);
        for(int i=1;i<bays;i++)mesh.Box(s.X+(i/(float)bays-.5f)*s.W,-.1f,s.Z,.16f,.1f+h*R(.6f,.9f),s.D-.3f,tone.Darkened(.06f),layer);
    }
    private void Scaffolding(Shell s,float h)
    {
        void Side(Vector3 a,Vector3 b)
        {
            int n=Math.Max(2,(int)(a.DistanceTo(b)/.95f));var along=(b-a).Normalized();var into=along.Cross(Vector3.Up)*.24f;
            for(int i=0;i<=n;i++)
            {
                var p=a.Lerp(b,i/(float)n);
                foreach(var o in new[]{Vector3.Zero,into})mesh.Beam(p+o+Vector3.Down*.3f,p+o+Vector3.Up*(h+.45f+R(-.1f,.2f)),.05f,Wood);
            }
            for(float y=.55f;y<h+.3f;y+=.62f)
            {
                mesh.Beam(a+Vector3.Up*y,b+Vector3.Up*y,.04f,Wood);
                for(int i=0;i<n;i++)
                {
                    if(R()<.12f)continue;
                    Vector3 p=a.Lerp(b,i/(float)n)+Vector3.Up*(y+.03f),q=a.Lerp(b,(i+1f)/n)+Vector3.Up*(y+.03f);
                    mesh.Face(p,q,q+into,p+into,Plank.Darkened(R(0,.2f)));mesh.Face(q,p,p+into,q+into,Wood);
                    if(R()<.22f)mesh.Beam(p,q+Vector3.Up*.58f,.035f,Wood);
                }
            }
        }
        float w=s.W/2+.42f,d=s.D/2+.42f;Vector3 P(float x,float z)=>new(s.X+x,0,s.Z+z);
        Side(P(-w,d),P(w,d));Side(P(w,d),P(w,-d));Side(P(w,-d),P(-w,-d));Side(P(-w,-d),P(-w,d));
    }
    // Stone, timber and the tackle that lifts them.
    private void Yard(float x,float z)
    {
        Blocks(x,z,11);Planks(x+1.25f,z+.05f);Hoist(x-1.0f,z);
    }
    private void Column(float x,float y,float z,float h,float r,Color tone)
    {
        mesh.Lathe(new(x,y,z),tone,Masonry,12,new(r*1.5f,0),new(r*1.5f,.06f),new(r*1.1f,.10f),new(r,.14f),new(r*.86f,h-.14f),new(r*1.2f,h-.10f),new(r*1.6f,h-.03f),new(r*1.6f,h));
    }

    // Four hundred shops under one roof: arcades outside, a cross of high streets, and a dome where they meet.
    private void CoveredBazaar(Holding h,float rise,bool done)
    {
        Terrace(h,BroadW-.3f,BroadD-.3f);var f=Plain;
        const float w=6.7f,d=4.9f,tall=1.42f;var s=new Shell(0,-.15f,w,d);
        if(!done)
        {
            Rising(s,tall*rise+.15f,f.Wall,f.Layer,6);
            if(rise>.3f){Scaffolding(s,tall*rise);foreach(int side in new[]{0,1})for(int i=0;i<7;i++)if(i!=3)Arch(s,side,((i+.5f)/7-.5f)*w*.96f,0,.52f,Min(.86f,tall*rise*.95f),Dark,.03f,f.Trim);}
            if(rise>.9f&&!Oriental)foreach(int i in new[]{-2,-1})foreach(int j in new[]{-1,1})Crown(i*1.12f,tall+.05f,-.15f+j*1.55f,.46f,true);
            Yard(1.9f,2.7f);return;
        }
        if(Ways==Culture.Chinese){MingMarket();return;}
        if(Ways==Culture.Japanese){NaniwaMarket();return;}
        if(Ways is Culture.Malaccan or Culture.Philippine){StraitsMarket();return;}
        if(Ways==Culture.Songhay){SahelMarket();return;}
        if(Ways==Culture.Mexican){Parian();return;}
        mesh.Box(0,-.1f,s.Z,w,tall+.1f,d,f.Wall,f.Layer);mesh.Box(0,tall,s.Z,w+.14f,.09f,d+.14f,f.Trim,Masonry);
        for(int side=0;side<4;side++)
        {
            int n=side<2?9:6;float run=side<2?w:d;
            for(int i=0;i<n;i++)
            {
                float u=((i+.5f)/n-.5f)*run*.97f;if(Abs(u)<(side<2?.95f:.75f))continue;
                Arch(s,side,u,.02f,.46f,.80f,i%3==1?new Color("4b3625"):Dark,.03f,f.Trim);
                Panel(s,side,u,1.06f,.24f,.16f,.02f,Dark);
                if(side!=1&&R()<.75f)
                {
                    // Cloth awnings over the goods laid out before the shops.
                    var tint=Pick([new("b8493a"),new("d9b25c"),new("e3d6b8"),new("3f6d6a"),new("8c3f52")]);
                    Vector3 On(float a,float y,float o)=>side switch{0=>new(s.X+a,y,s.Z+d/2+o),2=>new(s.X+w/2+o,y,s.Z-a),_=>new(s.X-w/2-o,y,s.Z+a)};
                    Vector3 a0=On(u-.27f,.72f,.42f),b0=On(u+.27f,.72f,.42f),c0=On(u+.27f,.93f,.03f),e0=On(u-.27f,.93f,.03f);
                    mesh.Face(a0,b0,c0,e0,tint,Cloth);mesh.Face(b0,a0,e0,c0,tint.Darkened(.2f),Cloth);
                    foreach(var foot in new[]{a0,b0})mesh.Beam(new(foot.X,0,foot.Z),foot,.025f,Wood);
                    var stall=On(u,0,.30f);mesh.Box(stall.X,.02f,stall.Z,side<2?.40f:.20f,.20f,side<2?.20f:.40f,Pick(Cottons),Cloth);
                }
            }
        }
        if(Domed)
        {
            for(int i=-3;i<=3;i++)for(int j=-2;j<=2;j++)
            {
                if(i==0||j==0)continue;
                Crown(i*.96f-Sign(i)*.05f,tall+.06f,s.Z+j*1.0f,.40f,true);
            }
        }
        else foreach(int q in new[]{-1,1})for(int i=0;i<3;i++)
        {
            float bay=(w/2-.62f)/3,x=q*(.62f+bay*(i+.5f));
            GableRoof(new(x,s.Z,bay,d),tall+.06f,.95f,.05f,f.Roof.Darkened(i%2*.06f),f.Wall,f.Layer,true,f.RoofLayer);
        }
        // The high streets stand above the shops and take their light from a row of glass.
        foreach(bool turned in new[]{false,true})
        {
            var street=turned?new Shell(0,s.Z,1.12f,d+.1f):new(0,s.Z,w+.1f,1.02f);
            if(!turned&&!Domed)continue;
            mesh.Box(0,tall,s.Z,street.W,.62f,street.D,f.Wall,f.Layer);
            foreach(int side in turned?new[]{2,3}:new[]{0,1})for(int i=0;i<8;i++){float u=((i+.5f)/8-.5f)*(turned?d:w)*.96f;if(Abs(u)>.7f)Panel(street,side,u,tall+.16f,.26f,.30f,.02f,new(.21f,.19f,.02f,.8f),Opening);}
            if(Domed)
            {
                // A barrel of lead over the vault.
                float half=(turned?street.W:street.D)/2+.06f,len=(turned?street.D:street.W)/2+.04f;
                for(int k=0;k<8;k++)
                {
                    float a=PI*k/8,b=PI*(k+1)/8;
                    Vector3 P(float l,float t)=>turned?new(half*Cos(t),tall+.62f+half*.72f*Sin(t),s.Z-l):new(l,tall+.62f+half*.72f*Sin(t),s.Z+half*Cos(t));
                    mesh.Face(P(-len,a),P(len,a),P(len,b),P(-len,b),(Ways==Culture.Persian?f.Roof:f.Dome).Darkened(k%2*.03f),Ways==Culture.Persian?Clay:f.DomeLayer);
                    foreach(int q in new[]{-1,1}){var m=P(q*len,0)with{Y=tall+.62f};var c=turned?new Vector3(0,tall+.62f,m.Z):new(m.X,tall+.62f,s.Z);if(q>0)mesh.Face(P(len,a),c,c,P(len,b),f.Wall,f.Layer);else mesh.Face(c,P(-len,a),P(-len,b),P(-len,b),f.Wall,f.Layer);}
                }
            }
            else GableRoof(street,tall+.62f,.9f,.08f,f.Roof,f.Wall,f.Layer,true,f.RoofLayer);
        }
        // Gates at the ends of the streets.
        foreach(int q in new[]{-1,1})
        {
            var gate=new Shell(0,s.Z+q*(d/2+.10f),1.65f,.55f);
            mesh.Box(0,-.1f,gate.Z,gate.W,2.55f,gate.D,f.Wall.Lightened(.06f),f.Layer);mesh.Box(0,2.42f,gate.Z,gate.W+.14f,.10f,gate.D+.12f,f.Trim,Masonry);
            Arch(gate,q>0?0:1,0,0,.98f,1.62f,Dark,.03f,f.Trim);Panel(gate,q>0?0:1,0,1.86f,1.10f,.34f,.03f,OfBrick?new("ddd3bf"):new Color("2f6a70"),OfBrick?0:Faience);
            foreach(int p in new[]{-1,1})if(Domed)Crown(p*.58f,2.50f,gate.Z,.21f);else mesh.Lathe(new(p*.62f,2.5f,gate.Z),f.Trim,Masonry,10,new(.12f,0),new(.06f,.18f),new(.13f,.34f),new(.01f,.50f));
        }
        if(Domed){mesh.Lathe(new(0,tall+.5f,s.Z),f.Wall.Lightened(.05f),f.Layer,8,new(1.02f,0),new(1.02f,.95f),new(1.08f,1.0f));for(int k=0;k<8;k++){float a=Tau*(k+.5f)/8;mesh.Box(.93f*Cos(a),tall+.85f,s.Z+.93f*Sin(a),.20f,.34f,.20f,Dark);}Crown(0,tall+1.48f,s.Z,.92f);}
        else
        {
            var tower=new Shell(0,s.Z,1.15f,1.15f);mesh.Box(0,tall,s.Z,1.15f,3.0f,1.15f,f.Wall.Lightened(.03f),f.Layer);
            for(int side=0;side<4;side++){Arch(tower,side,0,tall+1.98f,.50f,.74f,Dark,.02f,f.Trim);Window(tower,side,0,tall+1.30f,.24f,.36f,f.Trim);}
            foreach(float y in new[]{1.80f,3.0f})mesh.Box(0,tall+y,s.Z,1.32f,.10f,1.32f,f.Trim,Masonry);
            mesh.Lathe(new(0,tall+3.1f,s.Z),f.Wall,f.Layer,8,new(.50f,0),new(.50f,.55f));Crown(0,tall+3.6f,s.Z,.50f);
        }
        Banner(-w/2+.1f,tall+.1f,s.Z+d/2-.1f,1.4f,new("9c2a26"));Banner(w/2-.1f,tall+.1f,s.Z+d/2-.1f,1.4f,new("9c2a26"));
        Bales(-2.6f,2.85f);SackPile(2.3f,2.82f);CaskRow(3.0f,2.75f,3);
    }

    // Three hundred people under one roof, one bell, one owner.
    private void GreatMills(Holding h,float rise,bool done)
    {
        Terrace(h,BroadW-.3f,BroadD-.3f);var f=Plain;bool flat=Ways==Culture.Persian;
        const float tall=3.0f;var hall=new Shell(.35f,-1.35f,6.2f,2.25f);var wing=new Shell(-2.35f,1.05f,1.9f,2.6f);const float low=1.65f;
        if(!done)
        {
            Rising(hall,tall*rise,f.Wall,f.Layer,5);Rising(wing,low*rise,f.Wall,f.Layer,2);
            if(rise>.3f){Scaffolding(hall,tall*rise);foreach(int side in new[]{0,1})for(int k=0;k<3*rise;k++)for(int i=0;i<9;i++)Panel(hall,side,((i+.5f)/9-.5f)*hall.W*.95f,.28f+k*.72f,.24f,.36f,.03f,Dark);}
            if(rise>.9f)for(int i=0;i<=8;i++){float x=hall.X+(i/8f-.5f)*hall.W;foreach(int q in new[]{-1,1})mesh.Beam(new(x,tall,hall.Z+q*1.15f),new(x,tall+.85f,hall.Z),.055f,Wood);}
            Yard(1.6f,1.6f);return;
        }
        void Block(Shell s,float t,int floors,int across,int deep)
        {
            mesh.Box(s.X,-.1f,s.Z,s.W,t+.1f,s.D,f.Wall,f.Layer);
            for(int k=1;k<floors;k++)mesh.Box(s.X,k*t/floors-.02f,s.Z,s.W+.05f,.05f,s.D+.05f,f.Trim,Masonry);
            for(int k=0;k<floors;k++)for(int side=0;side<4;side++)
            {
                int n=side<2?across:deep;
                for(int i=0;i<n;i++)Window(s,side,((i+.5f)/n-.5f)*(side<2?s.W:s.D)*.95f,k*t/floors+.22f,.25f,.38f,f.Trim);
            }
            if(flat)
            {
                // A flat roof behind a parapet.
                foreach(int q in new[]{-1,1}){mesh.Box(s.X,t,s.Z+q*(s.D/2-.05f),s.W+.04f,.22f,.12f,f.Trim,f.Layer);mesh.Box(s.X+q*(s.W/2-.05f),t,s.Z,.12f,.22f,s.D+.04f,f.Trim,f.Layer);}
            }
            else GableRoof(s,t,.72f,.14f,f.Roof,f.Wall,f.Layer,s.D>s.W,f.RoofLayer);
        }
        Block(hall,tall,4,10,3);Block(wing,low,2,3,4);
        // The gate under the bell.
        var gate=new Shell(hall.X,hall.Z+hall.D/2+.05f,1.25f,.34f);
        mesh.Box(gate.X,-.1f,gate.Z,gate.W,tall+.85f,gate.D,f.Wall.Lightened(.05f),f.Layer);mesh.Box(gate.X,tall+.70f,gate.Z,gate.W+.12f,.09f,gate.D+.12f,f.Trim,Masonry);
        Arch(gate,0,0,0,.78f,1.15f,new("4b3625"),.03f,f.Trim);Window(gate,0,0,1.55f,.40f,.55f,f.Trim);Window(gate,0,0,2.45f,.40f,.55f,f.Trim);
        mesh.Lathe(new(gate.X,tall+.78f,gate.Z),f.Trim,Masonry,16,new(.01f,0),new(.30f,0),new(.30f,.05f));
        foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})mesh.Box(gate.X+a*.28f,tall+.75f,gate.Z+b*.12f,.08f,.62f,.08f,f.Trim,Masonry);
        mesh.Lathe(new(gate.X,tall+.95f,gate.Z),new("a98a4a"),Lead,10,new(.17f,0),new(.13f,.10f),new(.09f,.22f),new(.01f,.26f));
        mesh.Lathe(new(gate.X,tall+1.36f,gate.Z),f.Dome,f.DomeLayer,8,new(.48f,0),new(.26f,.22f),new(.10f,.42f),new(.01f,.70f));
        // Two stacks for the boilers of the dye house.
        foreach(int i in new[]{0,1})
        {
            float x=-2.75f+i*.85f;
            mesh.Lathe(new(x,0,-.35f),new("9a5b45"),Brick,14,new(.27f,0),new(.24f,1.2f),new(.18f,4.5f),new(.24f,4.58f),new(.24f,4.75f),new(.13f,4.76f));
            Hearth(1.1f,x,4.8f,-.35f);
        }
        // The great wheel turns in its race at the end of the hall.
        float wx=hall.X+hall.W/2+.34f;var hub=new Vector3(wx,1.05f,hall.Z);
        mesh.Box(wx,-.02f,hall.Z+.4f,.72f,.12f,4.2f,f.Trim.Darkened(.2f),Masonry);mesh.Box(wx,.10f,hall.Z+.4f,.50f,.012f,4.1f,new("3d6a6c"),Pool);
        foreach(int q in new[]{-1,1})for(int i=0;i<20;i++)
        {
            Vector3 Rim(int k,float r)=>hub+new Vector3(q*.17f,Sin(Tau*k/20)*r,Cos(Tau*k/20)*r);
            mesh.Beam(Rim(i,1.32f),Rim(i+1,1.32f),.075f,Wood);mesh.Beam(Rim(i,1.06f),Rim(i+1,1.06f),.045f,Wood);
            if(i%2==0)mesh.Beam(hub+Vector3.Right*q*.17f,Rim(i,1.32f),.05f,Wood);
            if(q>0){var a=Rim(i,1.06f);var b=Rim(i,1.40f);var o=Vector3.Left*.34f;mesh.Face(a,b,b+o,a+o,Plank);mesh.Face(b,a,a+o,b+o,Plank);}
        }
        mesh.Beam(hub+Vector3.Left*.5f,hub+Vector3.Right*.32f,.15f,Wood);
        // The yard: bolts drying, bales going out.
        for(int i=0;i<3;i++)
        {
            float z=.75f+i*.72f;foreach(float x in new[]{-.4f,1.2f,2.8f})mesh.Beam(new(x,-.1f,z),new(x,.86f,z),.045f,Wood);
            mesh.Beam(new(-.4f,.84f,z),new(2.8f,.84f,z),.018f,Wood);
            for(int k=0;k<5;k++){float x=-.12f+k*.62f;var c=Pick(Bolts);float drop=R(.18f,.32f);Vector3 a=new(x,drop,z+.03f),b=new(x+.48f,drop,z+.03f),e=new(x+.48f,.84f,z),g=new(x,.84f,z);mesh.Face(a,b,e,g,c,Cloth);mesh.Face(b,a,g,e,c.Darkened(.1f),Cloth);}
        }
        Bales(-.9f,.35f);Bales(-1.0f,2.5f);LogPile(-3.2f,2.75f,.9f);CaskRow(3.0f,2.7f,3);
    }

    // Ten thousand books under a dome, behind a porch of columns.
    private void GreatLibrary(Holding h,float rise,bool done)
    {
        Terrace(h,BroadW-.3f,BroadD-.3f);var f=Fine;
        const float foot=.42f,tall=1.75f;var hall=new Shell(0,-.75f,5.0f,3.3f);
        for(int i=0;i<4;i++)mesh.Box(0,-.02f,1.15f+i*.13f,3.6f-i*.0f,foot-i*.105f,.70f,f.Trim.Darkened(.04f),Masonry);
        mesh.Box(0,-.05f,-.55f,5.7f,foot+.05f,4.2f,f.Trim.Darkened(.06f),Masonry);
        var keep=mesh.Frame;mesh.Frame=keep*new Transform3D(Basis.Identity,Vector3.Up*foot);
        if(!done)
        {
            Rising(hall,tall*rise,f.Wall,f.Layer,3);
            for(int i=0;i<6;i++)Column((i-2.5f)*.86f,0,1.16f,1.45f*rise*(rise<1&&i%2==1?.6f:1),.11f,f.Trim);
            if(rise>.3f)Scaffolding(hall,tall*rise);
            if(rise>.9f&&!Oriental)mesh.Lathe(new(0,tall-.1f,hall.Z),f.Wall,f.Layer,20,new(1.42f,0),new(1.42f,.55f));
            mesh.Frame=keep;Yard(-1.6f,2.45f);return;
        }
        if(Oriental){if(Ways==Culture.Chinese)MingLibrary(hall);else NaniwaSchool(hall);mesh.Frame=keep;return;}
        if(Ways==Culture.Songhay){SahelSchool();mesh.Frame=keep;return;}
        mesh.Box(0,0,hall.Z,hall.W,tall,hall.D,f.Wall,f.Layer);mesh.Box(0,tall,hall.Z,hall.W+.18f,.11f,hall.D+.18f,f.Trim,Masonry);
        foreach(int side in new[]{1,2,3})for(int i=0;i<(side==1?6:4);i++){float u=((i+.5f)/(side==1?6:4)-.5f)*(side==1?hall.W:hall.D)*.92f;Arch(hall,side,u,.42f,.34f,.92f,new("3a3f42"),.03f,f.Trim);}
        foreach(int q in new[]{-1,1})for(int i=0;i<2;i++)Arch(hall,0,q*(.95f+i*.85f),.30f,.36f,.92f,new("3a3f42"),.03f,f.Trim);
        Arch(hall,0,0,0,.72f,1.30f,new("54351f"),.03f,f.Trim);
        // The porch.
        for(int i=0;i<6;i++)Column((i-2.5f)*.86f,0,1.16f,1.45f,.11f,f.Trim);
        mesh.Box(0,1.45f,1.05f,4.75f,.20f,.62f,f.Trim,Masonry);
        if(Domed)for(int i=0;i<5;i++)Crown((i-2)*.86f,1.65f,1.05f,.34f);
        else
        {
            // A pediment over the middle columns.
            Vector3 a=new(-2.42f,1.65f,1.39f),b=new(2.42f,1.65f,1.39f),c=new(0,2.36f,1.39f);var back=Vector3.Forward*.72f;
            mesh.Face(a,b,c,c,f.Trim,Masonry);mesh.Face(b,b+back,c+back,c,f.Roof,f.RoofLayer);mesh.Face(a+back,a,c,c+back,f.Roof,f.RoofLayer);
            foreach(var (p,q) in new[]{(a,c),(b,c),(a,b)})mesh.Beam(p,q,.07f,f.Trim);
            mesh.Lathe(new(0,1.80f,1.40f),new("c2a24e"),Lead,14,new(.01f,0),new(.16f,0),new(.16f,.02f));
            foreach(int q in new[]{-1,1})HipRoof(new(q*1.85f,hall.Z,1.35f,hall.D+.1f),tall+.10f,.55f,.05f,f.Roof,f.RoofLayer);
        }
        // Drum and dome over the reading room; smaller domes light the book halls.
        const float r=1.32f;
        mesh.Box(0,tall+.1f,hall.Z,2.95f,.30f,2.95f,f.Wall.Lightened(.03f),f.Layer);
        mesh.Lathe(new(0,tall+.38f,hall.Z),f.Wall.Lightened(.05f),f.Layer,24,new(r+.08f,0),new(r+.08f,.66f),new(r+.16f,.70f),new(r+.16f,.78f),new(r,.79f));
        for(int i=0;i<12;i++)
        {
            float a=Tau*(i+.5f)/12;var o=new Vector3(Cos(a),0,Sin(a));var side=new Vector3(-Sin(a),0,Cos(a))*.10f;var p=new Vector3(0,tall+.50f,hall.Z)+o*(r+.10f);
            mesh.Face(p+side,p-side,p-side+Vector3.Up*.42f,p+side+Vector3.Up*.42f,new("3a3f42"));
            var post=new Vector3(0,tall+.38f,hall.Z)+new Vector3(Cos(Tau*i/12),0,Sin(Tau*i/12))*(r+.10f);mesh.Beam(post,post+Vector3.Up*.68f,.09f,f.Trim);
        }
        Crown(0,tall+1.10f,hall.Z,r);
        if(Domed)foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})Crown(a*1.98f,tall+.12f,hall.Z+b*1.05f,.48f);
        mesh.Frame=keep;
        // Slender towers mark it from the sea.
        if(Ways==Culture.Persian)foreach(int q in new[]{-1,1})TileMinaret(new(q*3.05f,foot,-2.1f),5.2f,f.Dome);
        else if(Domed)foreach(int q in new[]{-1,1})Minaret(new(q*3.05f,.1f,-2.1f),5.0f,f.Trim,.22f);
        else foreach(int q in new[]{-1,1})
        {
            var t=new Shell(q*2.95f,-2.05f,.72f,.72f);mesh.Box(t.X,-.1f,t.Z,.72f,3.5f,.72f,f.Wall,f.Layer);mesh.Box(t.X,3.36f,t.Z,.88f,.10f,.88f,f.Trim,Masonry);
            for(int side=0;side<4;side++)Arch(t,side,0,2.55f,.32f,.62f,Dark,.02f,f.Trim);Crown(t.X,3.45f,t.Z,.34f);
        }
        foreach(int q in new[]{-1,1})
        {
            mesh.Box(q*2.75f,.02f,2.15f,1.15f,.14f,.95f,f.Trim,Masonry);mesh.Box(q*2.75f,.155f,2.15f,.95f,.015f,.75f,new("3d6a6c"),Pool);
        }
    }

    // One arch of a bridge or an aqueduct, open all the way through.
    private void Vault(float x0,float x1,float spring,float top,float half,Color tone,int layer)
    {
        float r=(x1-x0)/2,c=(x0+x1)/2;const int n=8;
        for(int i=0;i<n;i++)
        {
            float a=PI*i/n,b=PI*(i+1)/n;
            float xa=c-r*Cos(a),xb=c-r*Cos(b),ya=spring+r*Sin(a),yb=spring+r*Sin(b);
            mesh.Face(new(xa,ya,half),new(xb,yb,half),new(xb,top,half),new(xa,top,half),tone,layer);
            mesh.Face(new(xb,yb,-half),new(xa,ya,-half),new(xa,top,-half),new(xb,top,-half),tone,layer);
            mesh.Face(new(xa,ya,-half),new(xb,yb,-half),new(xb,yb,half),new(xa,ya,half),tone.Darkened(.22f),layer);
        }
    }
    // Ground along a long lot, at t from its middle.
    private float Along(Holding h,float t,float aside=0){var p=Spot(h,t,aside);return Max(GroundAt(p.X,p.Y),-1.4f);}

    // Two tiers of arches from the hills to the first fountain.
    private void Aqueduct(Holding h,int stage)
    {
        const int spans=11;const float bay=WaterLong/spans,pier=.46f,deep=.40f,r=(bay-pier)/2;
        var f=Fine;var stone=Ways switch{Culture.Dutch or Culture.English=>f.Wall,Culture.Venetian=>new Color("cdbfa2"),_=>f.Wall.Darkened(.04f)};
        float high=float.MinValue;for(float t=-WaterLong/2;t<=WaterLong/2;t+=.6f)high=Max(high,Along(h,t));
        float mid=Max(high+1.25f,2.2f),top=mid+1.42f;
        mesh.At(new(h.At.X,0,h.At.Y),h.Yaw);
        for(int i=0;i<=spans;i++)
        {
            float x=(i-spans/2f)*bay,g=Along(h,x);
            float up=stage==1?g+R(.35f,1.0f):mid;
            mesh.Box(x,g-1.4f,0,pier+.16f,1.4f+.28f,deep*2+.20f,stone.Darkened(.10f),f.Layer);
            mesh.Box(x,g-.2f,0,pier,up-g+.2f,deep*2,stone,f.Layer);
            // Cutwaters where the piers stand in a stream.
            if(g<.1f)foreach(int q in new[]{-1,1})mesh.Lathe(new(x,-1.6f,q*deep),stone.Darkened(.18f),f.Layer,8,new(pier*.55f,0),new(pier*.55f,2.2f),new(.02f,2.5f));
            if(stage==1&&i<spans){foreach(int q in new[]{-1,1})foreach(int e in new[]{-1,1})mesh.Beam(new(x+e*.36f,g-.2f,q*.62f),new(x+e*.36f,g+1.5f,q*.62f),.05f,Wood);if(g>.1f&&i%3==1)Blocks(x+bay/2,.95f,6);}
        }
        if(stage==1)return;
        for(int i=0;i<spans;i++){float x=(i-spans/2f)*bay;Vault(x+pier/2,x+bay-pier/2,mid-.20f-r,mid,deep,stone,f.Layer);}
        // Tall piers are tied by further arches lower down.
        for(float tie=mid-2.3f;tie>-1;tie-=2.3f)for(int i=0;i<spans;i++)
        {
            float x=(i-spans/2f)*bay;if(Max(Along(h,x),Along(h,x+bay))>tie-1.25f)continue;
            Vault(x+pier/2,x+bay-pier/2,tie-.16f-r,tie,deep,stone.Darkened(.03f),f.Layer);
            mesh.Box(x+bay/2,tie,0,bay+pier+.06f,.08f,deep*2+.12f,f.Trim.Darkened(.06f),Masonry);
        }
        mesh.Box(0,mid,0,WaterLong+pier+.1f,.10f,deep*2+.16f,f.Trim.Darkened(.06f),Masonry);
        int ready=stage==2?0:stage==3?6:spans;const float slim=.34f,thin=.29f,small=(bay-slim)/2;
        for(int i=0;i<=spans;i++)
        {
            float x=(i-spans/2f)*bay;
            if(i<=ready&&ready>0)mesh.Box(x,mid+.08f,0,slim,top-mid-.08f,thin*2,stone.Lightened(.03f),f.Layer);
            if(i<ready)Vault(x+slim/2,x+bay-slim/2,top-.14f-small,top,thin,stone.Lightened(.03f),f.Layer);
            if(stage<4&&i>=ready)
            {
                // Masons at work on the open end.
                foreach(int q in new[]{-1,1})mesh.Beam(new(x,mid+.05f,q*.38f),new(x,top+.25f,q*.38f),.05f,Wood);
                if(i<spans)foreach(int q in new[]{-1,1}){mesh.Beam(new(x,mid+.85f,q*.38f),new(x+bay,mid+.85f,q*.38f),.04f,Wood);mesh.Box(x+bay/2,mid+.86f,q*.30f,bay,.03f,.18f,Plank);}
            }
        }
        float end=(ready-spans/2f)*bay,start=-WaterLong/2;
        if(ready>0)
        {
            float l=end-start+slim,c=(start+end)/2;
            mesh.Box(c,top,0,l,.09f,thin*2+.16f,f.Trim,Masonry);
            foreach(int q in new[]{-1,1})mesh.Box(c,top+.08f,q*(thin-.02f),l,.24f,.13f,stone.Lightened(.05f),f.Layer);
            if(stage>3)mesh.Box(c,top+.22f,0,l,.012f,thin*2-.14f,new("3d6a6c"),Pool);
        }
        if(stage<4){float x=(ready-spans/2f)*bay+.5f;if(ready==0)x=0;mesh.Beam(new(x,mid,-.3f),new(x+.5f,top+1.3f,0),.07f,Wood);mesh.Beam(new(x+1.0f,mid,.3f),new(x+.5f,top+1.3f,0),.07f,Wood);mesh.Beam(new(x+.5f,top+1.3f,0),new(x+.5f,mid+.6f,.7f),.02f,new("a8946c"));mesh.Box(x+.5f,mid+.35f,.7f,.32f,.28f,.26f,stone,Masonry);return;}
        // The water house at the town end, with a basin on each side.
        float hx=WaterLong/2+.1f,hy=Max(Along(h,hx),.1f);var house=new Shell(hx,0,1.5f,1.5f);
        mesh.Box(hx,hy-1.5f,0,1.5f,top+1.85f-hy,1.5f,f.Wall.Lightened(.05f),f.Layer);mesh.Box(hx,top+.34f,0,1.68f,.10f,1.68f,f.Trim,Masonry);
        for(int side=0;side<4;side++)
        {
            Arch(house,side,0,hy+.05f,.74f,1.25f,new("4a6f74"),.03f,f.Trim);Arch(house,side,0,mid+.45f,.40f,.72f,Dark,.02f,f.Trim);
        }
        foreach(int q in new[]{-1,1}){mesh.Box(hx,hy-.5f,q*1.05f,1.3f,.80f,.62f,f.Trim,Masonry);mesh.Box(hx,hy+.305f,q*1.05f,1.12f,.012f,.44f,new("3d6a6c"),Pool);}
        Crown(hx,top+.42f,0,.62f);
    }

    // Curtain walls, round towers with guns, and a gatehouse on every road they cross.
    private void GreatWalls(Holding h,float rise,bool done)
    {
        var f=Fine;var stone=Ways switch{Culture.Dutch or Culture.English=>f.Wall,Culture.Persian or Culture.Gujarati=>f.Wall.Darkened(.05f),Culture.Chinese=>MingRampart,Culture.Japanese=>MoatStone[1],Culture.Malaccan=>Laterite[1],Culture.Philippine=>Adobe[0],Culture.Songhay=>new Color("b08a63"),Culture.Mexican=>Tezontle[1].Lerp(Cantera,.18f),_=>new Color("bcae90")};int layer=Ways is Culture.Dutch or Culture.English or Culture.Persian or Culture.Gujarati or Culture.Chinese or Culture.Songhay?f.Layer:Rubble;
        const float half=GateLong/2,wide=.86f,tall=2.0f;const int steps=14;
        mesh.At(new(h.At.X,0,h.At.Y),h.Yaw);
        float Low(float t)=>Max(Min(Along(h,t,.6f),Along(h,t,-.6f)),-1.4f);
        float Top(float t)=>Max(Along(h,t),.1f);
        for(int i=0;i<steps;i++)
        {
            float l=GateLong/steps,x=-half+(i+.5f)*l,g=Max(Top(x-l/2),Top(x+l/2)),low=Low(x)-1.2f;
            float up=g+tall*rise*(done?1:R(.82f,1.02f));
            mesh.Box(x,low,0,l+.02f,up-low,wide,stone.Darkened(R(0,.05f)),layer);
            mesh.Box(x,low,0,l+.02f,g+.35f-low,wide+.26f,stone.Darkened(.10f),layer);
            if(!done)
            {
                if(rise>.3f)foreach(int q in new[]{-1,1}){mesh.Beam(new(x,g-.2f,q*.78f),new(x,up+.5f,q*.78f),.05f,Wood);for(float y=.6f;y<tall*rise;y+=.7f){mesh.Beam(new(x-l/2,g+y,q*.78f),new(x+l/2,g+y,q*.78f),.04f,Wood);mesh.Box(x,g+y+.02f,q*.62f,l,.03f,.26f,Plank);}}
                else if(i%4==2)Blocks(x,1.35f,8);
                continue;
            }
            mesh.Box(x,up-.02f,0,l+.02f,.05f,wide+.10f,stone.Lightened(.10f),Paving);
            if(Ways==Culture.Japanese){NaniwaParapet(x,up,l+.02f);continue;}
            foreach(int q in new[]{-1,1})for(int k=0;k<3;k++)mesh.Box(x+(k-1)*l/3,up,q*(wide/2-.06f),l/3*.62f,.34f,.15f,stone.Lightened(.03f),layer);
        }
        foreach(float t in new[]{-half,-half/3,half/3,half})
        {
            if(grounds!.Ways.Any(way=>Abs(way-t)<1.7f))continue;
            float g=Top(t),low=Low(t)-1.4f,up=tall+.75f,y=g+up*rise;const float r=1.02f;
            if(Oriental){if(Ways==Culture.Chinese)MingBastion(t,low,g,tall*rise,done);else NaniwaBastion(t,low,g,tall*rise,done);continue;}
            mesh.Lathe(new(t,0,0),stone.Lightened(.02f),layer,20,new(r+.26f,low),new(r+.06f,g+.7f*Min(1,rise*2)),new(r,y));
            mesh.Lathe(new(t,0,0),stone.Darkened(.1f),Paving,20,new(r,y),new(.01f,y+.01f));
            if(!done)continue;
            mesh.Lathe(new(t,0,0),stone.Lightened(.08f),layer,20,new(r,y-.30f),new(r+.16f,y-.10f),new(r+.16f,y+.02f),new(r-.10f,y+.03f));
            for(int k=0;k<12;k++){float a=Tau*k/12;var keep=mesh.Frame;mesh.Frame=keep*new Transform3D(new Basis(Vector3.Up,-a),new(t+(r+.04f)*Cos(a),y,(r+.04f)*Sin(a)));mesh.Box(0,0,0,.18f,.34f,.30f,stone.Lightened(.04f),layer);if(k%3==0)mesh.Beam(new(-.55f,.16f,.27f),new(.34f,.18f,.27f),.12f,new("2f2d2b"));mesh.Frame=keep;}
            for(int k=0;k<5;k++){float a=Tau*k/5+.3f;var o=new Vector3(Cos(a),0,Sin(a));var side=new Vector3(-Sin(a),0,Cos(a))*.05f;var p=new Vector3(t,g+1.25f,0)+o*(r+.05f);mesh.Face(p+side,p-side,p-side+Vector3.Up*.36f,p+side+Vector3.Up*.36f,Dark);}
            Banner(t,y,0,1.7f,new("9c2a26"));
        }
        foreach(float t in grounds!.Ways)
        {
            float g=Top(t),low=Low(t)-1.2f,up=g+(tall+1.05f)*rise;var s=new Shell(t,0,2.3f,1.7f);
            if(Oriental&&done){if(Ways==Culture.Chinese)MingPassage(t,low,g,tall);else NaniwaPassage(t,low,g,tall);continue;}
            if(!done){mesh.Box(t-.8f,low,0,.7f,up-low,1.7f,stone,layer);mesh.Box(t+.8f,low,0,.7f,up-low,1.7f,stone,layer);if(rise>.3f){Scaffolding(s,0);}continue;}
            mesh.Box(t,low,0,2.3f,up-low,1.7f,stone.Lightened(.05f),Ways==Culture.Songhay?Clay:Masonry);mesh.Box(t,up,0,2.46f,.10f,1.86f,f.Trim,Masonry);
            foreach(int side in new[]{0,1})
            {
                Arch(s,side,0,g,1.06f,1.62f,Dark,.04f,f.Trim);Panel(s,side,0,g+1.92f,1.0f,.36f,.03f,OfBrick?new("ddd3bf"):new Color("2f6a70"),OfBrick?0:Faience);
                foreach(int q in new[]{-1,1})Panel(s,side,q*.82f,g+1.3f,.09f,.38f,.02f,Dark);
            }
            foreach(int q in new[]{-1,1})for(int k=0;k<6;k++)mesh.Box(t+(k-2.5f)*.40f,up+.08f,q*.80f,.25f,.32f,.15f,stone.Lightened(.05f),layer);
            foreach(int q in new[]{-1,1}){mesh.Box(t+q*1.0f,up,0,.62f,.75f,.62f,stone.Lightened(.05f),Ways==Culture.Songhay?Clay:Masonry);if(Ways!=Culture.Songhay)Crown(t+q*1.0f,up+.74f,0,.34f);}
            Banner(t,up+.1f,0,1.9f,new("9c2a26"));
        }
    }

    // Inland the gate of the city is a road: raised above the mud, with a khan gate half way.
    private void CaravanRoad(Holding h,int stage)
    {
        var f=Fine;const int spans=9;const float bay=GateLong/spans,pier=.50f,half=.82f,r=(bay-pier)/2;
        mesh.At(new(h.At.X,0,h.At.Y),h.Yaw);
        float high=float.MinValue;for(float t=-GateLong/2;t<=GateLong/2;t+=.6f)high=Max(high,Along(h,t));
        float deck=high+1.02f;int ready=stage==1?0:stage==2?5:spans;
        for(int i=0;i<=spans;i++)
        {
            float x=(i-spans/2f)*bay,g=Along(h,x);float up=stage==1?g+R(.2f,.7f):deck;
            mesh.Box(x,g-1.4f,0,pier,up-g+1.4f,half*2,f.Wall.Darkened(.05f),f.Layer);
            if(i<ready)Vault(x+pier/2,x+bay-pier/2,deck-.16f-r,deck,half,f.Wall,f.Layer);
            else if(stage<4&&i<spans)Blocks(x+bay/2,1.2f,5);
        }
        if(ready==0)return;
        float l=ready*bay+pier,c=-GateLong/2+ready*bay/2;
        mesh.Box(c,deck,0,l,.07f,half*2+.12f,new("b8a689"),Paving);
        foreach(int q in new[]{-1,1})for(int i=0;i<ready*2;i++){float x=-GateLong/2+(i+.5f)*bay/2;mesh.Box(x,deck+.05f,q*half,bay/2*.94f,.30f,.13f,f.Wall.Lightened(.06f),f.Layer);if(i%4==1)Lantern(new(x+bay/4,deck+.30f,q*half),.9f,false);}
        if(stage<4)return;
        if(Oriental){MingShelter(deck);return;}
        var s=new Shell(0,0,2.1f,2.3f);float t0=deck;
        foreach(int q in new[]{-1,1})
        {
            mesh.Box(0,Along(h,0)-1.2f,q*1.12f,2.1f,t0+2.7f-Along(h,0)+1.2f,.62f,f.Wall.Lightened(.04f),f.Layer);
            Panel(new(0,0,2.1f,2.86f),q>0?0:1,0,t0+1.9f,1.7f,.42f,.03f,new("2f6a70"),Faience);
            foreach(int e in new[]{-1,1}){Arch(new(0,0,2.1f,2.86f),q>0?0:1,e*.55f,t0+.55f,.52f,1.05f,new("3a281c"),.03f,f.Trim);TileMinaret(new(e*.95f,t0+2.3f,q*1.15f),2.0f,f.Dome);}
        }
        mesh.Box(0,t0+1.75f,0,2.1f,.95f,1.7f,f.Wall,f.Layer);PersianDome(new(0,t0+2.68f,0),.86f,.45f,f.Dome,f.Wall);
        foreach(int side in new[]{2,3})Panel(s,side,0,t0+1.95f,1.4f,.5f,.03f,new("2f6a70"),Faience);
    }

    // Forty ships lie safe behind it in winter: a mole of dressed stone with an arm, a light at its head and a stone bank to seaward.
    private void DeepHarbour(Holding h,int stage)
    {
        bool narrow=site is CitySite.Seville or CitySite.Osaka,river=narrow||site is CitySite.Surat or CitySite.Mexico;   // The Guadalquivir is no wider than two ships: the quay follows the bank.
        float first=narrow?2.9f:river?5.2f:site==CitySite.Izmir?14.7f:12.5f,second=narrow?6.6f:river?8.5f:8,bend=river?1.35f:.78f;const float w=2.1f;
        var ahead=new Vector2(Sin(h.Yaw),Cos(h.Yaw));var turn=h.Yaw+bend;var on=new Vector2(Sin(turn),Cos(turn));
        var corner=h.At+ahead*first;var tip=corner+on*second;
        // Tipped stone comes first, and stays as a bank against the swell.
        foreach(var (a,b,yaw) in new[]{(h.At,corner,h.Yaw),(corner,tip,turn)})
        {
            var side=new Vector2(-Cos(yaw),Sin(yaw));float l=a.DistanceTo(b);
            for(float t=1.5f;t<l;t+=.34f)for(int k=0;k<(stage==1?4:3);k++)
            {
                float u=stage==1?R(-1.1f,1.1f):w/2+R(.15f,1.15f);var p=a.Lerp(b,t/l)+side*u;float size=R(.34f,.68f);
                float y=(stage==1?.10f-.45f*Abs(u):.18f-.55f*(u-w/2))-size*.3f;
                Boulder(p.X,y,p.Y,size,.82f);
            }
        }
        void Pier(Vector2 a,Vector2 b,float yaw,float share)
        {
            float l=a.DistanceTo(b)*share;var m=a+(b-a).Normalized()*l/2;const float top=DeckTop;
            mesh.At(new(m.X,0,m.Y),yaw);
            mesh.Box(0,-2,0,w+.22f,2.16f,l+.22f,WetStone,Rubble);mesh.Box(0,.10f,0,w,top-.24f,l,QuayStone,Masonry);
            mesh.Box(0,top-.16f,0,w+.10f,.13f,l+.10f,QuayStone.Lightened(.10f),Masonry);mesh.Box(0,top-.05f,0,w-.22f,.05f,l-.22f,new("857c6c"),Paving);
            for(float v=-l/2+.4f;v<l/2;v+=.95f){float lean=R(-.02f,.02f);mesh.Beam(new(w/2+.17f+lean,-1.4f,v),new(w/2+.17f,top+R(-.05f,.12f),v),.12f,Wood.Darkened(R(0,.25f)));}
            // A parapet keeps the spray off the quay.
            if(stage>2)mesh.Box(-w/2+.14f,top,0,.26f,.52f,l,QuayStone.Lightened(.05f),Masonry);
            if(stage>3)for(float v=-l/2+1.2f;v<l/2-.6f;v+=2.6f)Lantern(new(-w/2+.42f,top,v),1.05f,true);
        }
        void Pen(Vector2 p,float yaw)=>mesh.At(new(p.X,DeckTop,p.Y),yaw);
        void Crane(Vector2 p,float yaw){var keep=decks.Count;decks.Add(new(p,yaw,2,2,DeckTop));TreadCrane(p,yaw);decks.RemoveRange(keep,decks.Count-keep);}
        if(stage==1)
        {
            for(float t=1;t<first;t+=1.3f)foreach(int q in new[]{-1,1}){var p=h.At+ahead*t+new Vector2(Cos(h.Yaw),-Sin(h.Yaw))*q*1.35f;mesh.At(new(p.X,0,p.Y));mesh.Beam(new(0,-1.4f,0),new(R(-.05f,.05f),R(.7f,1.1f),0),.13f,Wood);}
            return;
        }
        Pier(h.At,corner,h.Yaw,1);if(stage>2)Pier(corner,tip,turn,1);
        mesh.At(new(corner.X,0,corner.Y));mesh.Lathe(Vector3.Zero,QuayStone,Masonry,20,new(w*.62f,-2),new(w*.60f,DeckTop-.02f),new(.02f,DeckTop));
        if(stage<4)
        {
            Crane(corner,turn);Pen(h.At+ahead*first*.5f,h.Yaw);Blocks(0,0,9);Pen(h.At+ahead*first*.25f,h.Yaw);Planks(0,0,true);
            if(stage==2)return;
        }
        // The light.
        mesh.At(new(tip.X,0,tip.Y),turn);
        mesh.Lathe(Vector3.Zero,QuayStone,Masonry,24,new(1.95f,-2),new(1.80f,.92f),new(1.90f,.96f),new(1.90f,1.08f),new(.02f,1.09f));
        float up=stage==3?2.2f:4.4f;var f=Fine;var wall=OfBrick?f.Wall:new Color("cdc2ab");int layer=OfBrick?Brick:Masonry;
        mesh.Lathe(Vector3.Up*1.08f,wall,layer,8,new(1.02f,0),new(1.02f,.55f),new(.92f,.62f),new(.68f,up));
        if(stage==3){Scaffolding(new(0,0,2.0f,2.0f),3.1f);return;}
        mesh.Lathe(Vector3.Up*(1.08f+up),f.Trim,Masonry,8,new(.68f,-.08f),new(.98f,.10f),new(.98f,.24f),new(.60f,.25f));
        for(int k=0;k<8;k++){float a=Tau*(k+.5f)/8;var p=new Vector3(Cos(a)*.90f,1.32f+up,Sin(a)*.90f);var q=new Vector3(Cos(a+Tau/8)*.90f,1.32f+up,Sin(a+Tau/8)*.90f);mesh.Beam(p,p+Vector3.Up*.34f,.045f,new("3b3a3c"));mesh.Beam(p+Vector3.Up*.33f,q+Vector3.Up*.33f,.035f,new("3b3a3c"));}
        mesh.Lathe(Vector3.Up*(1.32f+up),Wood,Lamp,8,new(.42f,0),new(.42f,.72f));
        for(int k=0;k<8;k++){float a=Tau*(k+.5f)/8;var p=new Vector3(Cos(a)*.45f,1.32f+up,Sin(a)*.45f);mesh.Beam(p,p+Vector3.Up*.74f,.05f,new("3b3a3c"));}
        mesh.Dome(new(0,2.04f+up,0),.58f,.50f,f.Dome,f.DomeLayer,16,5);Finial(new(0,2.50f+up,0),.34f,Domed);
        Arch(new(0,0,1.9f,1.9f),1,0,1.10f,.46f,.88f,new("4b3625"),.0f,f.Trim);
        for(int k=0;k<4;k++)mesh.Box(0,1.95f+k*.85f,0,.16f,.30f,1.94f-k*.13f,Dark);
        // Cargo, cranes and a guard house along the quay.
        Crane(h.At+ahead*first*.72f+new Vector2(Cos(h.Yaw),-Sin(h.Yaw))*.35f,h.Yaw+PI/2);if(!river)Crane(corner+on*second*.45f+new Vector2(Cos(turn),-Sin(turn))*.35f,turn+PI/2);
        for(float t=1.6f;t<first*.62f;t+=1.7f){Pen(h.At+ahead*t,h.Yaw);if((int)(t*3)%2==0)Bales(-.25f,0);else CaskRow(-.2f,0,4);}
        Pen(corner,h.Yaw);var guard=new Shell(-.1f,0,1.15f,1.15f);
        mesh.Box(guard.X,0,0,1.15f,1.05f,1.15f,wall,layer);HipRoof(guard,1.05f,.75f,.12f,f.Roof,f.RoofLayer);foreach(int side in new[]{0,2})Arch(guard,side,0,0,.40f,.74f,Dark,.02f,f.Trim);
        Pen(corner+on*second*.22f,turn);SackPile(-.2f,0);
        for(int i=0;i<3;i++){Pen(h.At+ahead*first*(.2f+.3f*i)+new Vector2(-Cos(h.Yaw),Sin(h.Yaw))*(w/2-.16f),h.Yaw);Banner(0,.5f,0,1.5f,new("9c2a26"));}
    }
}
