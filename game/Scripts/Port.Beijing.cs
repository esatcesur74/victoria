using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Beijing in 1600 from the south: the walled commercial town in front, the great gate behind it, then the ministries, the palace
// and its hill on one line up to the drum tower, with the lakes on the left and the grey courts of the inner town all round.
// Walls, gates, lakes and streets stand where they stood; the palace is drawn larger than its share so that it can be read.
internal sealed partial class Port
{
    private const float InnerS=12.6f, InnerN=-80.4f, InnerE=57.2f, InnerW=-60.6f, OuterE=75.2f, OuterW=-73.6f;
    private static float OuterS(float x)=>70.9f+(x-OuterW)*.0175f;
    // How closely built the ground is: full inside the inner wall, thinning out to gardens at the corners of the outer town.
    private static float Pekinese(Vector2 p)
    {
        if(p.X is >InnerW and <InnerE&&p.Y is >InnerN and <InnerS)return p.X is >-26.5f and <17&&p.Y is >-46.5f and <.4f?0:1;
        if(p.X is >OuterW and <OuterE&&p.Y>19&&p.Y<OuterS(p.X))
        {
            float side=Abs(p.X+2);float a=(1-Mathf.SmoothStep(30f,60f,side))*(1-Mathf.SmoothStep(34f,56f,p.Y)),axis=(1-Mathf.SmoothStep(3f,9f,Abs(p.X)))*(1-Mathf.SmoothStep(44f,66f,p.Y)),ways=.8f*(1-Mathf.SmoothStep(2.5f,7f,Abs(p.Y-31.5f)));
            return Max(.04f,Max(a,Max(axis,ways)));
        }
        // Suburbs before the gates.
        float Knot(float x,float z,float rx,float rz)=>1-Mathf.SmoothStep(.6f,1.05f,new Vector2((p.X-x)/rx,(p.Y-z)/rz).Length());
        return .8f*Max(Max(Knot(70,-31,9,5),Knot(69,-64,8,4)),Max(Max(Knot(19,-91,4.6f,7),Knot(-24,-92,4.6f,8)),Max(Knot(-73,-34,8,4.4f),Knot(-73,-68,7,4))));
    }

    private void Beijing()
    {
        var works=new List<Action>();
        void Ground(float x,float z,float w,float d,float lift,Action build){Shelf(x,z,0,w,d,lift,1.3f);Claim(x,z,0,w+.24f,d+.24f);works.Add(build);}
        // The plain is levelled under the palace; the earth of its moat was heaped into the hill behind it.
        Shelf(0,-20.8f,0,21.0f,25.5f,0,2.2f);Shelf(0,2.6f,0,17,19,Measured(0,-20.8f)-Measured(0,2.6f),2.0f);Shelf(0,-38.4f,0,3.4f,.4f,2.7f,4.3f);
        Shelf(21.7f,50.4f,0,10,12,.25f,2.0f);

        // Avenues of the inner town.
        Vector2[] east=[new(30.6f,11.6f),new(30.6f,2.4f),new(30.6f,-14),new(30.6f,-32),new(30.6f,-48),new(30.6f,-64)],west=[new(-35,11.6f),new(-35,2.4f),new(-34.6f,-16),new(-34.6f,-34),new(-34.8f,-50),new(-35,-68)];
        Street(.74f,east);Street(.74f,west);Street(.80f,new(7.9f,3.5f),new(18,3.0f),new(30.6f,2.6f),new(44,2.6f),new(55.6f,2.6f));Street(.80f,new(-7.9f,3.5f),new(-20,3.0f),new(-35,2.6f),new(-46,2.6f),new(-59,2.6f));
        Vector2[] chaoyang=[new(30.6f,-31.4f),new(44,-31.2f),new(56,-31),new(64,-31),new(78,-31.4f),new(98,-34),new(126,-40)],fucheng=[new(-34.6f,-34),new(-48,-34),new(-59,-34),new(-68,-34),new(-84,-36),new(-104,-44),new(-126,-54)];
        Vector2[] dongzhi=[new(0,-61.6f),new(12,-63.2f),new(30.6f,-64),new(44,-64),new(56,-64),new(64,-64),new(80,-66),new(100,-74),new(126,-86)],xizhi=[new(-35,-68),new(-48,-68),new(-59,-68),new(-68,-68),new(-84,-72),new(-104,-84),new(-126,-98)];
        Vector2[] anding=[new(19,-63.6f),new(19,-72),new(19,-79),new(19,-88),new(20,-102),new(24,-126)],desheng=[new(-23.4f,-69.4f),new(-24,-74),new(-24,-79),new(-24,-88),new(-26,-102),new(-34,-126)];
        foreach(var way in new[]{chaoyang,fucheng,dongzhi,xizhi,anding,desheng})Street(.56f,way);
        Vector2[] drum=[new(0,-47.4f),new(0,-54),new(0,-61.6f)];Street(.62f,drum);Street(.46f,new(-2.6f,-61.6f),new(-6,-61.4f),new(-11.4f,-61.6f),new(-21.6f,-69.6f),new(-23.4f,-69.4f),new(-29,-70),new(-35,-68));
        Street(.40f,new(17.9f,-16),new(24,-16),new(30.6f,-16));Street(.40f,new(-27.4f,-33),new(-31,-33.4f),new(-34.6f,-34));Street(.42f,new(44,2.6f),new(44,-14),new(44,-31.2f),new(44.4f,-48),new(44,-64),new(44,-78));Street(.40f,new(-48,2.6f),new(-48,-16),new(-48,-34),new(-47.6f,-52),new(-48,-68),new(-48,-78));
        Street(.40f,new(19,-63.6f),new(19.2f,-54),new(18.8f,-47.6f),new(18.6f,-30),new(18.6f,-16),new(18.6f,3));Street(.36f,new(-28,3),new(-28,-14),new(-28,-33),new(-28,-46),new(-28.6f,-58));Street(.40f,new(-28,-47.9f),new(-14,-47.9f),new(0,-47.9f),new(10,-47.9f),new(18.8f,-47.6f));
        // Streets of the outer town: the emperor's road, the slanting lanes of the shops beside it, and the way from gate to gate.
        Vector2[] axis=[new(0,16.9f),new(0,24),new(0,34),new(0,46),new(0,58),new(0,70),new(0,78),new(-1,94),new(-6,126)];Street(.92f,axis);
        Vector2[] cross=[new(-126,40),new(-98,36),new(-82,33.4f),new(-72,33),new(-50,32),new(-24,31.4f),new(0,31.2f),new(24,30.8f),new(50,30.2f),new(74,30),new(84,30),new(104,33),new(126,40)];Street(.56f,cross);
        Vector2[] chong=[new(30.6f,16.9f),new(30.6f,24),new(30.4f,30.8f),new(30,40),new(38,42)],xuan=[new(-35,16.9f),new(-35,24),new(-35,31.6f),new(-35.4f,44)];Street(.60f,chong);Street(.60f,xuan);
        Vector2[] zuo=[new(50,30.2f),new(52,46),new(55,60),new(55,71),new(55,80),new(58,98),new(66,126)],you=[new(-50,32),new(-49,48),new(-50,60),new(-50,70),new(-50,79),new(-54,98),new(-62,126)];Street(.42f,zuo);Street(.42f,you);
        Vector2[] bian=[new(66,30.2f),new(66,24),new(66,14),new(68,2),new(70,-12),new(70,-31)],xibian=[new(-67,33),new(-67,24),new(-67,14),new(-69,0),new(-71,-18),new(-72,-34)];Street(.40f,bian);Street(.40f,xibian);
        Street(.34f,new(-1,21.4f),new(-6,24.6f),new(-12,27),new(-20,29.6f),new(-24,31.2f));Street(.34f,new(-1,25.4f),new(-7,28),new(-12,31.0f));Street(.34f,new(1,22),new(8,24.6f),new(16,26),new(24,30.6f));Street(.36f,new(-10,20.8f),new(-22,20.8f),new(-34,20.8f));Street(.36f,new(4,20.8f),new(16,20.8f),new(29.6f,20.8f));
        Street(.34f,new(-35,38),new(-24,39.4f),new(-12,40),new(-1,40));Street(.34f,new(1,39.6f),new(12,39.4f),new(30,38.6f));

        // The wall of the inner town with its nine gates, and the lower wall thrown round the southern suburb in 1553.
        var south=new Vector2[]{new(-35,InnerS),new(0,InnerS),new(30.6f,InnerS)};var north=new Vector2[]{new(19,InnerN),new(-24,InnerN)};var morning=new Vector2[]{new(InnerE,-31),new(InnerE,-64)};var evening=new Vector2[]{new(InnerW,-68),new(InnerW,-34)};
        MingWall(new(InnerW,InnerS),new(InnerE,InnerS),RampartH,RampartW,5.2f,MingRampart,south);MingWall(new(InnerE,InnerS),new(InnerE,InnerN),RampartH,RampartW,5.2f,MingRampart,morning);MingWall(new(InnerE,InnerN),new(-55.6f,InnerN),RampartH,RampartW,5.2f,MingRampart,north);
        MingWall(new(-55.6f,InnerN),new(InnerW,-73.4f),RampartH,RampartW,5.2f,MingRampart);MingWall(new(InnerW,-73.4f),new(InnerW,InnerS),RampartH,RampartW,5.2f,MingRampart,evening);
        foreach(var g in south)Citygate(g,0,g.X==0?1.18f:1,false);foreach(var g in north)Citygate(g,PI,.94f,false);foreach(var g in morning)Citygate(g,PI/2,.94f,false);foreach(var g in evening)Citygate(g,-PI/2,.94f,false);
        foreach(var (x,z) in new[]{(InnerW,InnerS),(InnerE,InnerS),(InnerE,InnerN),(-55.6f,InnerN)})ArrowTower(new(x,z),z>0?0:PI,2.5f,2.5f,RampartH+.02f);
        const float low=1.18f,thin=.86f;var tone=MingRampart.Lightened(.04f);
        MingWall(new(OuterW,OuterS(OuterW)),new(OuterE,OuterS(OuterE)),low,thin,6.4f,tone,new(-50,OuterS(-50)),new(0,OuterS(0)),new(55,OuterS(55)));MingWall(new(OuterE,OuterS(OuterE)),new(OuterE,22.2f),low,thin,6.4f,tone,new Vector2(OuterE,30));MingWall(new(OuterE,22.2f),new(60,22.2f),low,thin,6.4f,tone,new Vector2(66,22.2f));
        MingWall(new(-62.4f,23),new(OuterW,23),low,thin,6.4f,tone,new Vector2(-67,23));MingWall(new(OuterW,23),new(OuterW,OuterS(OuterW)),low,thin,6.4f,tone,new Vector2(OuterW,33));
        foreach(var (x,z,a) in new[]{(-50f,OuterS(-50),0f),(0f,OuterS(0),0f),(55f,OuterS(55),0f),(OuterE,30f,PI/2),(OuterW,33f,-PI/2),(66f,22.2f,PI),(-67f,23f,PI)})Citygate(new(x,z),a,x==0?1.2f:1,true);
        foreach(var (x,z) in new[]{(OuterE,OuterS(OuterE)),(OuterW,OuterS(OuterW)),(OuterE,22.2f),(OuterW,23f)})ArrowTower(new(x,z),0,1.4f,1.4f,low+.02f,true);

        // The palace, its square and the red wall of the imperial city round parks, lakes and stores.
        ForbiddenCity();ImperialSquare();
        var gold=Yellow.Darkened(.06f);const float red=.74f;
        ScarletWall(new(3.2f,0),new(17,0),red,gold);ScarletWall(new(17,0),new(17,-14.6f),red,gold);ScarletWall(new(17,-17.4f),new(17,-46.5f),red,gold);ScarletWall(new(17,-46.5f),new(1.4f,-46.5f),red,gold);ScarletWall(new(-1.4f,-46.5f),new(-26.5f,-46.5f),red,gold);
        ScarletWall(new(-26.5f,-46.5f),new(-26.5f,-34.4f),red,gold);ScarletWall(new(-26.5f,-31.6f),new(-26.5f,0),red,gold);ScarletWall(new(-26.5f,0),new(-3.2f,0),red,gold);
        foreach(var (x,z,a) in new[]{(17f,-16f,PI/2),(-26.5f,-33f,-PI/2),(0f,-46.5f,PI)}){Claim(x,z,a,2.8f,1.2f);mesh.At(Surface(x,z),a);var o=new Shell(0,0,2.7f,.72f);HallBody(o,.02f,.66f,7,PalaceRed,true);Frieze(o,.68f,.13f,7);TileRoof(o,.81f,.56f,.22f,.12f,Yellow,1,.055f,BeamGreen.Darkened(.25f));}
        ScarletCourt(0,-38.2f,13.6f,9.6f,gold,.56f);

        // Halls of heaven, of the ancestors of farming, of learning and of prayer.
        works.Add(()=>TempleOfHeaven(21.7f,50.4f));Claim(21.7f,50.4f,0,9.0f,9.0f);works.Add(()=>VaultOfHeaven(21.7f,58.4f));Claim(21.7f,58.4f,0,5.2f,5.0f);works.Add(()=>RoundAltar(21.7f,65.2f));Claim(21.7f,65.2f,0,9.2f,9.2f);
        ScarletWall(new(15.9f,45.2f),new(15.9f,55.6f),.62f,Azure);ScarletWall(new(27.5f,45.2f),new(27.5f,55.6f),.62f,Azure);ScarletWall(new(15.9f,55.6f),new(20.7f,55.6f),.62f,Azure);ScarletWall(new(22.7f,55.6f),new(27.5f,55.6f),.62f,Azure);
        Vector2[] ring=[new(8.6f,69.8f),new(8.6f,48),new(10.6f,43.4f),new(15.4f,40.8f),new(21.7f,40.2f),new(28,40.8f),new(33,43.6f),new(35.4f,48),new(35.4f,69.8f),new(8.6f,69.8f)];for(int i=1;i<ring.Length;i++)ScarletWall(ring[i-1],ring[i],.56f,Pick(ClayGrey,.04f));
        Ground(21.7f,43.6f,4.4f,1.8f,.10f,()=>{mesh.At(Surface(21.7f,43.6f),0);Dais(new(0,0,3.6f,1.4f),.02f,1,.16f,0,true,.6f);Hall(new(0,0,3.2f,1.0f),.19f,.48f,5,0,Azure,false,.06f,null,true);});
        Vector2[] farm=[new(-6.6f,69.6f),new(-6.6f,47),new(-10,44),new(-18,44),new(-21.4f,47),new(-21.4f,69.4f),new(-6.6f,69.6f)];for(int i=1;i<farm.Length;i++)ScarletWall(farm[i-1],farm[i],.56f,Pick(ClayGrey,.04f));
        works.Add(()=>Shrine(-14,51.6f,6.0f,7.2f,2,Jade.Darkened(.10f)));works.Add(()=>Shrine(-14,62.8f,5.6f,6.4f,2,Jade));works.Add(()=>Shrine(12.6f,53.0f,4.0f,4.8f,2,Jade));
        works.Add(()=>Shrine(34.4f,-73.4f,6.6f,8.0f,3,Jade));works.Add(()=>Shrine(24.6f,-33.4f,5.4f,9.4f,3,Charcoal.Lightened(.14f)));works.Add(()=>Shrine(71.6f,-37.6f,5.6f,6.8f,3,Jade));works.Add(()=>Shrine(-43.5f,43.8f,5.2f,8.0f,3,Charcoal.Lightened(.16f),false));
        works.Add(()=>Shrine(-54.4f,-42.2f,5.4f,6.4f,2,Charcoal.Lightened(.14f)));works.Add(()=>Shrine(-20.4f,-55.6f,5.0f,6.6f,2,Charcoal.Lightened(.18f),false));works.Add(()=>Shrine(-6.0f,-71.6f,5.4f,5.8f,2,Jade.Darkened(.08f)));works.Add(()=>Shrine(-81.0f,15.6f,5.0f,6.4f,2,Charcoal.Lightened(.14f)));works.Add(()=>Shrine(43.6f,24.6f,4.6f,5.0f,2,Charcoal.Lightened(.14f)));
        works.Add(()=>Shrine(-55.4f,43.0f,4.6f,5.0f,2,Charcoal.Lightened(.18f),false));works.Add(()=>Shrine(25.4f,-90.6f,5.0f,5.6f,2,Jade));
        WhiteDagoba(-54.4f,-49.4f);TianningPagoda(-80.6f,24.6f);DrumTower(0,-64.6f);BellTower(0,-70.2f);Observatory(55.4f,5.6f);
        foreach(var w in works)w();

        // Arches over the crossings.
        void Four(float x,float z,float w,float o){foreach(var (u,v,a) in new[]{(0f,o,0f),(0f,-o,0f),(o,0f,PI/2),(-o,0f,PI/2)})Pailou(x+u,z+v,a,w,Charcoal.Lightened(.10f));}
        Four(30.6f,-31.4f,2.0f,2.4f);Four(-34.6f,-34,2.0f,2.4f);Pailou(0,21.4f,0,3.0f,Jade);Pailou(30.6f,-2.0f,0,2.0f,Charcoal.Lightened(.10f));Pailou(-35,-2.0f,0,2.0f,Charcoal.Lightened(.10f));Pailou(24,2.8f,PI/2,1.9f,Jade.Darkened(.05f));Pailou(-24,2.9f,PI/2,1.9f,Jade.Darkened(.05f));Pailou(0,-50.4f,0,1.9f,Jade.Darkened(.05f));

        // Bridges over the moats, the canal of the palace and the narrows between the lakes.
        foreach(var way in new[]{chaoyang,fucheng,dongzhi,xizhi,anding,desheng,cross,chong,xuan,zuo,you,bian,xibian})BridgeAlong(Curve(way),1.15f,WhiteStone.Darkened(.10f),.34f);BridgeAlong(Curve(axis),2.2f,WhiteStone,.40f);
        foreach(var (a,b) in new[]{(new Vector2(18,3.0f),new Vector2(9.4f,3.5f)),(new(17.4f,-16),new(10.8f,-16)),(new(-4,-54.8f),new(-13.6f,-53.6f)),(new(-9.6f,-31.9f),new(-21.4f,-31.9f)),(new(9,-63.0f),new(15,-63.4f)),(new(18,-47.8f),new(8,-47.8f)),(new(-14,-13.4f),new(-24.6f,-13.4f))})BridgeAlong(Curve([a,b]),1.0f,WhiteStone,.42f);

        SetAside();LayGreat();
        // Imperial granaries by the eastern gate, the yamens south and west of the palace and the seats of princes.
        void Lot(float x,float z,float w,float d,float wealth,float yaw=0){Vector2? at=Fits(x,z,yaw,w,d,.2f)?new(x,z):Settle(x,z,yaw,w,d);if(at is not Vector2 p||p.DistanceTo(new(x,z))>4)return;Claim(p.X,p.Y,yaw,w+.12f,d+.12f);Home(Style.Ming,p.X,p.Y,yaw,w,d,wealth);}
        for(int i=0;i<3;i++)for(int j=0;j<4;j++){Lot(47.4f+i*3.6f,-34.4f-j*2.0f,3.3f,1.45f,3);if(j<3)Lot(47.4f+i*3.6f,-58.4f+j*2.0f,3.3f,1.45f,3);}
        foreach(var (x,z,w,d) in new[]{(10.6f,8.4f,4.4f,5.4f),(16.0f,8.4f,4.4f,5.4f),(21.6f,8.0f,4.6f,5.6f),(-10.6f,8.4f,4.4f,5.4f),(-16.0f,8.4f,4.4f,5.4f),(-21.6f,8.0f,4.6f,5.6f)})Lot(x,z,w,d,2);
        foreach(var (x,z,w,d,k) in new[]{(24.6f,-8.4f,5.4f,7.6f,3f),(37.4f,-20.0f,5.2f,7.2f,2f),(38.0f,-56.4f,5.6f,7.8f,3f),(-31.2f,-22.0f,4.6f,7.0f,2f),(-41.6f,-26.0f,5.6f,7.8f,3f),(-41.2f,-8.4f,5.2f,7.2f,2f),(-9.6f,-75.0f,5.0f,6.6f,2f),(12.0f,-56.0f,4.6f,6.8f,2f),(50.6f,-14.4f,5.0f,6.8f,2f),(-54.2f,-14.0f,5.0f,7.0f,2f),(-41.4f,-60.4f,5.2f,7.2f,2f)})Lot(x,z,w,d,k==3?2.8f:2);
        // Stores and workshops of the palace inside the red wall.
        for(int i=0;i<9;i++)Lot(12.2f,-3.0f-i*4.7f,2.0f,4.2f,.7f);for(int i=0;i<9;i++)Lot(15.6f,-3.0f-i*4.7f,1.9f,4.2f,.7f);for(int i=0;i<4;i++)Lot(-24.4f,-17.0f-i*3.6f,2.6f,3.2f,.9f);for(int i=0;i<4;i++){Lot(-22.6f+i*5.2f,-2.2f,4.6f,2.6f,.9f);Lot(-24.0f+i*4.2f,-44.6f,3.8f,2.6f,.9f);}
        void Kiosk(float x,float z,float k,int kind,Color tile){if(!Free(new(x,z),k*.7f,-.8f))return;Claim(x,z,0,k*1.6f,k*1.6f);float b=Max(.12f,Surface(x,z).Y);mesh.At(new(x,b,z),0);mesh.Box(0,-1.2f,0,k*1.5f,1.28f,k*1.5f,WhiteStone,Masonry);var s=new Shell(0,0,k*1.05f,k*1.05f);HallBody(s,.08f,.42f,3,new("c9b694"),true);Frieze(s,.50f,.10f,4);TileRoof(s,.60f,k*.62f,.18f,.10f,tile,kind,.045f);}
        foreach(var (x,z,k,t) in new[]{(-17.6f,-43.6f,.80f,Jade),(-16.0f,-44.0f,.80f,Jade),(-14.4f,-44.2f,.95f,Yellow),(-12.8f,-44.0f,.80f,Jade),(-11.2f,-43.6f,.80f,Jade),(-21.6f,-12.4f,.8f,Yellow),(-15.6f,-19.6f,.8f,Jade),(-22.4f,-20.0f,.9f,Yellow),(-7.0f,-52.4f,.7f,Charcoal),(-19.8f,-62.8f,.7f,Charcoal),(-35.8f,-74.6f,.8f,Charcoal)})Kiosk(x,z,k,t==Yellow?1:2,t);

        // Shops wall to wall along the avenues.
        var shops=new Fabric(Style.Ming,new(1.25f,2.3f),new(1.5f,2.1f),new(0,.06f),.10f,true);var loose=new Fabric(Style.Ming,new(1.5f,2.6f),new(1.6f,2.7f),new(0,.2f),.08f,true);
        foreach(var (line,half) in streets.ToArray())if(half>.45f)Frontage(line,half,shops,p=>Pekinese(p)*(half>.7f?1:.9f));
        // Lanes from east to west, the courts between them opening to the south.
        void Hutongs(float x0,float z0,float x1,float z1,float rich,float full=.97f)
        {
            int rows=Math.Max(1,(int)Round((z1-z0)/4.9f));float step=(z1-z0)/rows;
            for(int j=0;j<=rows;j++)
            {
                float z=z0+j*step;var run=new List<Vector2>();void Flush(){if(run.Count>7)Street(.24f,[..run]);run.Clear();}
                for(float x=x0;x<=x1;x+=.5f)
                {
                    var p=new Vector2(x,z+.10f*Sin(x*.31f+j*2.1f));bool free=Pekinese(p)>.3f&&DryLand(p.X,p.Y)>.6f;
                    for(int k=0;k<5&&free;k++)free=Cell(p.X+(k-2)*.16f,p.Y+(k%2==0?.42f:-.42f),out int c)&&plan[c]!=Built;if(free)run.Add(p);else Flush();
                }
                Flush();
            }
            for(int j=0;j<rows;j++)
            {
                float zc=z0+(j+.5f)*step,d=step-.72f;
                for(float x=x0+.2f;x<x1-1.0f;)
                {
                    float w=R(2.3f,3.5f)+rich*R(0,.9f);if(x+w>x1)w=x1-x;float town=Pekinese(new(x+w/2,zc));if(w<1.4f)break;if(R()>full*town){x+=R(.8f,2.2f);continue;}
                    float c=x+w/2;
                    if(Fits(c,zc,0,w-.10f,d-.08f,.15f)){Claim(c,zc,0,w-.02f,d);Home(Style.Ming,c,zc,0,w-.03f,d-.02f,Mathf.Clamp(rich*R(.5f,1.4f),0,1));x+=w+(R()<.16f?R(.2f,.5f):.01f);continue;}
                    bool any=false;w=Min(w,R(1.7f,2.4f));foreach(int q in new[]{-1,1}){float zz=zc+q*d*.25f;if(!Fits(x+w/2,zz,0,w-.08f,d/2-.10f,.15f))continue;Claim(x+w/2,zz,0,w-.02f,d/2-.04f);Home(Style.Ming,x+w/2,zz,q>0?0:PI,w-.03f,d/2-.06f,rich*R(.2f,1));any=true;}
                    x+=any?w+.02f:.4f;
                }
            }
        }
        // East of the palace live officials and merchants, west of it soldiers and craftsmen, in the north the garrison.
        Hutongs(19.2f,-45,29.6f,1.6f,.8f);Hutongs(31.6f,-30.2f,43.4f,1.6f,.85f);Hutongs(44.7f,-30.2f,55.6f,1.6f,.6f);Hutongs(31.6f,-63.2f,43.4f,-32.6f,.75f);Hutongs(44.9f,-63.2f,55.6f,-32.4f,.45f);Hutongs(0.9f,-62.4f,18.4f,-48.8f,.6f);Hutongs(19.8f,-63.0f,29.6f,-46.6f,.7f);
        Hutongs(-59.0f,-32.9f,-48.6f,1.6f,.45f);Hutongs(-47.4f,-32.9f,-36.0f,1.6f,.65f);Hutongs(-33.6f,-32.4f,-28.6f,1.6f,.65f);Hutongs(-59.0f,-67.0f,-48.6f,-35.2f,.35f);Hutongs(-47.4f,-67.0f,-36.2f,-35.2f,.5f);Hutongs(-33.6f,-66.4f,-29.2f,-34.8f,.55f);Hutongs(-27.6f,-60.4f,-1,-48.8f,.6f);
        Hutongs(19.6f,-79.0f,43.4f,-65.0f,.4f);Hutongs(44.7f,-79.0f,55.6f,-65.0f,.3f);Hutongs(-22.8f,-79.0f,18.4f,-63.6f,.45f);Hutongs(-47.4f,-79.0f,-24.8f,-69.4f,.35f);Hutongs(-59,-78,-48.6f,-69,.25f);Hutongs(8.4f,4.4f,29.6f,11.4f,.7f);Hutongs(31.8f,4.0f,55,11.4f,.5f);Hutongs(-33.8f,4.4f,-8.4f,11.4f,.6f);Hutongs(-59,4.0f,-36.2f,11.4f,.4f);
        // The outer town grew by itself: crooked lanes, small lots, theatres and inns close to the great gate.
        foreach(var (x,z,rx,rz,a,f) in new[]{(-13f,25.5f,12f,6f,.35f,1f),(13f,25.5f,12f,6f,-.30f,1f),(-26f,25.5f,10f,6f,.05f,.95f),(25f,26f,8f,6f,-.1f,.95f),(-13f,36f,13f,6f,.10f,.95f),(14f,35f,14f,5.4f,-.08f,.95f),(-44f,26f,10f,6f,0f,.75f),(42f,26f,10f,5.4f,0f,.8f),(-32f,38f,10f,6f,.12f,.75f),(34f,36f,10f,5f,.05f,.75f),(-52f,38f,9f,6f,.05f,.55f),(48f,36f,9f,5f,0f,.55f)})
            Quarter(new(x,z),new(rx,rz),a,4.1f,5.2f,R()<.55f?loose:shops,f,.24f);
        foreach(var (x,z,rx,rz) in new[]{(70f,-31f,9f,5f),(69f,-64f,7f,4f),(19f,-91f,4.6f,6f),(-24f,-92f,4.6f,7f),(-73f,-34f,8f,4.4f),(-73f,-68f,7f,4f)})Quarter(new(x,z),new(rx,rz),.05f,4.2f,5.4f,loose,.7f,.26f);
        for(int i=0;i<15000;i++)
        {
            float x=R(-72,74),z=R(-79,64),town=Pekinese(new(x,z));if(town<.03f||R()>town)continue;bool wide=R()<.45f;float b=wide?R(1.7f,2.5f):R(1.1f,1.6f),d=wide?R(1.7f,2.6f):R(1.1f,1.6f),a=(R()<.75f?0:R()<.5f?PI/2:-PI/2)+(z>15?R(-.12f,.12f):0);
            if(!Fits(x,z,a,b+.03f,d+.03f,.4f))continue;Claim(x,z,a,b,d);Home(Style.Ming,x,z,a,b,d,town>.6f?R(.1f,.6f):R(-.99f,.2f));
        }
        // Villages of the plain.
        foreach(var (cx,cz,n) in new[]{(88f,-12f,10),(92f,-54f,10),(100f,12f,9),(94f,48f,10),(62f,90f,10),(26f,92f,10),(-22f,94f,10),(-62f,88f,9),(-94f,56f,10),(-92f,14f,9),(-96f,-18f,10),(-94f,-60f,9),(-60f,-100f,10),(0f,-102f,10),(48f,-98f,10),(84f,-92f,9),(108f,-22f,8),(-112f,34f,8)})
            for(int i=0;i<n*4;i++){var p=new Vector2(cx,cz)+Vector2.FromAngle(R(0,Tau))*6.4f*Sqrt(R());bool farm_=i%3!=0;float a=R(-.25f,.25f),b=farm_?R(2.1f,2.8f):R(1.2f,1.7f),d=farm_?R(1.9f,2.5f):R(1.1f,1.6f);if(!Fits(p.X,p.Y,a,b,d,.5f))continue;Claim(p.X,p.Y,a,b+.1f,d+.1f);Home(Style.Ming,p.X,p.Y,a,b,d,farm_?-1:-.9f);}
        LayEdge(new(2,48),new(44,20),1.35f);

        // The canal below the south-east corner: boats of the rice fleet and lighters, and the quay where they unload.
        float Tonghui(float x)=>19-(x-61)*.10f;
        for(int i=0;i<13;i++){float x=68+i*4.2f+R(-.5f,.5f),z=Tonghui(x);float a=.07f;for(int k=0;k<14&&Inland(x,z)>-.9f;k++)z+=(k%2==0?1:-1)*.22f*k;if(Inland(x,z)<-.7f)GrainBoat(x,z+(i%2==0?.34f:-.34f),a+(i%3==0?PI:0)+R(-.05f,.05f),i%4==1,.92f);}
        foreach(var (x,z,a) in new[]{(-13.0f,-38.6f,.6f),(-15.4f,-35.4f,1.3f),(-15.2f,-65.8f,.4f),(-9.4f,-56.6f,1.1f),(-28.6f,-76.6f,.2f),(-20.4f,-8.6f,.5f)})if(Inland(x,z)<-.8f)GrainBoat(x,z,a,false,.62f);
        // Camels bring coal from the Western Hills; elephants of the guard are led to the moat to bathe.
        foreach(var (x,z,a,n) in new[]{(-52f,-34f,0f,7),(-78f,-34.9f,.1f,8),(-34.7f,-22f,PI/2,6),(-44f,31.8f,.03f,6),(-23.9f,-84.4f,PI/2,5)})for(int k=0;k<n;k++){var p=new Vector2(x+k*.95f*Cos(a),z-k*.95f*Sin(a)+.18f);if(Free(p,.22f,.05f))Camel(p,a);}
        foreach(var (x,z,a) in new[]{(-39.4f,15.9f,1.4f),(-40.9f,15.8f,1.7f),(-3.6f,1.1f,0f),(3.6f,1.1f,PI)})Elephant(new(x,z),a,false);
        HorseFair(-28.6f,-74.0f,3.2f,1.6f,10);
        for(int i=0;i<150;i++){float x=R(-5,5),z=i%3==0?R(18.8f,23.6f):R(23,46);if(Abs(x)<.55f||Abs(x)>1.05f||!Free(new(x,z),.34f,.05f))continue;mesh.At(Surface(x,z),PI/2+R(-.15f,.15f));if(R()<.5f)Stall(.8f,.5f,R(.40f,.46f),R(.48f,.55f),Cottons);Person(x+.3f,z);}

        // Elms and pagoda trees in the courts, willows by the water, pines and cypress round the altars.
        void Court(float x,float z){float k=R();Plant(k<.38f?Elm:k<.60f?Orchard:k<.74f?Slender:k<.86f?Poplar:Pine,x,z,R(1.1f,2.0f));}void Bank_(float x,float z)=>Plant(R()<.74f?Willow:Elm,x,z,R(1.2f,1.9f));void Grove_(float x,float z)=>Plant(R()<.72f?Cypress:Pine,x,z,R(1.5f,2.5f));
        Gardens(new(22,57),new(16,17),1500,Grove_,.42f);Gardens(new(-14,57),new(9,14),560,Grove_,.44f);for(int i=0;i<330;i++){float a=R(0,Tau),k=Sqrt(R()),x=6.4f*k*Cos(a),z=-38.3f+4.4f*k*Sin(a);if(Abs(x)<.28f&&z>-38||z>-34.6f)continue;if(R()<.75f)Grove_(x,z);else Plant(Elm,x,z,R(1.0f,1.7f));}Gardens(new(14.4f,-23),new(2.6f,23),420,Bank_,.36f);Gardens(new(-18,-27),new(9,20),900,(x,z)=>{if(R()<.5f)Bank_(x,z);else Grove_(x,z);},.40f);
        foreach(var (x,z,rx,rz) in new[]{(-20f,-8.4f,6f,5f),(-18.4f,-18.4f,4.6f,7.4f),(-13.8f,-37.4f,7.4f,8f),(-8.6f,-56f,5f,5.4f),(-15.6f,-66f,6.6f,5.2f),(-29.4f,-76.4f,7.6f,5.6f)})Gardens(new(x,z),new(rx,rz),260,Bank_,.34f);
        Gardens(new(0,-34),new(58,46),2600,Court,.42f);Gardens(new(0,30),new(66,16),1100,Court,.42f);Gardens(new(-44,54),new(26,14),420,Court,.44f);Gardens(new(54,54),new(20,16),420,Court,.44f);
        for(float t=-64;t<61;t+=1.05f)foreach(var (x,z) in new[]{(t,20.0f),(t,-86.4f)})if(R()<.7f&&Free(new(x,z),.3f,.05f))Bank_(x,z);for(float t=-82;t<16;t+=1.05f)foreach(var (x,z) in new[]{(63.2f,t),(-67.0f,t)})if(R()<.7f&&Free(new(x,z),.3f,.05f))Bank_(x,z);for(float x=64;x<124;x+=1.1f)foreach(int q in new[]{-1,1})if(R()<.6f){float z=Tonghui(x)+q*3.0f;if(Free(new(x,z),.3f,.05f))Bank_(x,z);}
        // Millet, sorghum, wheat and cotton on the plain; market gardens in the empty corners of the outer town.
        Color[] crops=[new("b49a58"),new("93944c"),new("a67f4a"),new("7d8d46"),new("c2a862"),new("8a7550"),new("9c8f58"),new("6f8544")];Color[] beds=[new("5f7f45"),new("6f8a4a"),new("7d6a4c"),new("88934e"),new("567543")];
        Farmland(new(38,46),new(16,1),new(0,24),6,8,beds);Farmland(new(57,36),new(17,0),new(0,34),6,10,beds);Farmland(new(-73,40),new(20,0),new(0,28),7,9,beds);Farmland(new(-48,50),new(25,0),new(0,19),8,6,beds);Farmland(new(36.6f,60),new(17,0),new(0,11),6,4,beds);
        Farmland(new(78,-126),new(48,0),new(0,92),10,18,crops);Farmland(new(64,-28),new(62,0),new(0,40),14,9,crops);Farmland(new(80,22),new(46,0),new(0,104),10,20,crops);Farmland(new(-126,78),new(204,2),new(0,48),36,9,crops);Farmland(new(-126,-30),new(50,0),new(0,106),10,20,crops);Farmland(new(-126,-126),new(56,0),new(0,96),11,18,crops);Farmland(new(-70,-126),new(148,0),new(0,38),28,8,crops);
        foreach(var c in new Vector3[]{new(88,-20,5),new(92,-46,5),new(-94,-10,6),new(-92,-52,6),new(-56,-94,5),new(8,-98,5),new(52,-92,5),new(94,56,6),new(22,98,5),new(-26,98,5),new(-96,62,6),new(108,24,6),new(-108,-92,7),new(108,-86,6)})Woodland(new(c.X,c.Y),c.Z,1.3f,(k,y)=>k<.4f?Elm:k<.65f?Poplar:k<.85f?Pine:Willow,1.2f,2.2f);
        float Town(Vector2 p)=>p.X is >OuterW-3 and <OuterE+3&&p.Y is >InnerN-6 and <78?1:0;
        Scatter(3000,new(-124,-124,248,248),.26f,(k,y)=>k<.3f?Scrub:k<.4f?Bramble:k<.62f?Elm:k<.80f?Poplar:k<.92f?Willow:Pine,Town,1.0f,2.0f);
        Avenues(1.7f,k=>k<.5f?Elm:k<.8f?Willow:Poplar,1.1f,1.8f,.5f);Kitchen(500,Pekinese);Herds(14,Town,Sheep,8,22);Herds(8,Town,Cow,3,8);Traffic(38);
        Meadow(.36f,.24f,.16f,Town,.8f);
        Crowd(1.1f);
        void Throng(int n,float x0,float x1,float z0,float z1){for(int i=0;i<n;i++){float x=R(x0,x1),z=R(z0,z1);if(Free(new(x,z),.13f,.05f))Person(x,z);}}
        Throng(230,-1.2f,1.2f,18.6f,48);Throng(70,28.6f,32.6f,-34,-29);Throng(70,-36.6f,-32.6f,-36,-31);Throng(40,-1,1,-60,-48);
        // Officials on their way to the morning audience.
        void On3(float x,float z,float up)=>Stand(new(x,Measured(0,-20.8f)+up,z),R(0,Tau));for(int i=0;i<60;i++)On3(R(-6.8f,6.8f),R(2.8f,5.0f),.03f);for(int i=0;i<46;i++)On3(R(-1.4f,1.4f),R(5.8f,11),.03f);for(int i=0;i<70;i++){float x=R(-5.6f,5.6f);if(Abs(x)<.5f)continue;On3(x,R(-16.2f,-15.2f),.03f);}for(int i=0;i<24;i++)On3(R(-1.9f,1.9f),R(-8.0f,-6.4f),.03f);
    }
}
