using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Further house forms and quarter landmarks of Izmir and Isfahan.
internal sealed partial class Port
{
    private static readonly Color[] KonakPaint=[new("9a5644"),new("c79a58"),new("8796a0"),new("e2d3b4"),new("b9785a"),new("a9a57c"),new("d9b98c")];

    // Tiled coping that keeps the rain off a garden wall.
    private void GardenWall(float x,float z,float w,float d,float h,Color stone,Color roof)
    {
        mesh.Box(x,-.8f,z,w,h+.8f,d,stone,Rubble);
        bool along=w>d;var s=new Shell(x,z,w,d);
        GableRoof(s,h,.55f,.05f,roof,stone,Rubble,!along,Tile,.02f);
    }

    private void AegeanMore(int form,float w,float d,float wealth)
    {
        var wall=R()<.25f?Pick(TintedWash,.06f):Pick(Limewash);var roof=Pick(ClayRoof,.16f);var stone=Pick(StoneTone);
        var wood=Pick([new("5f4632"),new("6f5238"),new("4c3a2c"),new("7c6248")]);
        switch(form)
        {
            case 7:
            {
                // Cube of the islands: whitewash or bare stone under a flat roof of rolled earth.
                bool bare=R()<.38f;var tone=bare?stone:Pick([new("efe9dc"),new("ebe2d0"),new("e6d8bf"),new("dfd2bd")],.05f);int layer=bare?Rubble:Plaster;
                var earth=new Color("a3906e").Lerp(new("8b8a5c"),R(0,.45f));float h=R(.74f,.90f),q=R()<.5f?-1:1;var s=new Shell(0,0,w,d);
                mesh.Box(0,-.8f,0,w,h+.8f,d,tone,layer);Terrace(s,h,tone.Lightened(.03f),layer,earth,.11f);
                Pane(s,0,-q*w*.16f,-.05f,.27f,.58f,.02f,2,wood);Window(s,0,q*w*.24f,.30f,.15f,.22f,wood);Row(s,1,2,.32f,.13f,.2f,wood,null,.4f);Row(s,2,2,.32f,.13f,.2f,wood,null,.4f);Row(s,3,2,.32f,.13f,.2f,wood,null,.4f);
                // Round beam ends carry the roof over the wall.
                for(float u=-w/2+.12f;u<w/2-.06f;u+=.20f)mesh.Beam(On(s,0,u,h-.07f,-.02f),On(s,0,u,h-.07f,.07f),.036f,wood);
                if(R()<.68f)
                {
                    var up=new Shell(q*w*.17f,-d*.19f,w*.62f,d*.58f);float top=h+R(.60f,.70f);
                    mesh.Box(up.X,h,up.Z,up.W,top-h,up.D,tone.Lightened(.02f),layer);Pane(up,0,-up.W*.2f,h+.01f,.23f,.50f,.02f,2,wood);Window(up,0,up.W*.24f,h+.20f,.13f,.24f,wood);
                    Row(up,2,1,h+.22f,.13f,.24f,wood);Row(up,3,1,h+.22f,.13f,.24f,wood);
                    if(R()<.6f)Terrace(up,top,tone.Lightened(.03f),layer,earth,.10f);else HipRoof(up,top,.42f,.12f,roof);
                }
                else
                {
                    // Figs and raisins dry on mats, and the roller waits for the next rain.
                    for(int i=0;i<2;i++)mesh.Box((i-.5f)*w*.40f,h+.035f,-d*.12f,w*.30f,.03f,d*.42f,Pick([new("7a4a35"),new("a8763f"),new("8b5a3c"),new("c2a565")],.08f),Cloth);
                    mesh.Beam(new(-.18f,h+.09f,d*.28f),new(.18f,h+.09f,d*.28f),.10f,Ashlar);
                }
                if(R()<.6f)OuterStair(-q*(w/2+.19f),d*.34f,-q,h,tone,layer);
                if(R()<.4f)Arbour(w,d);
                Chimney(-q*w*.34f,h+.16f,-d*.32f,tone,.30f);
                break;
            }
            case 8:
            {
                // House at the back of a walled court, its rooms opening on a timber gallery.
                float b=d*.50f,low=R(.60f,.68f),high=low+R(.62f,.70f),q=R()<.5f?-1:1;var back=new Shell(0,-(d-b)/2,w,b);
                mesh.Box(0,-.8f,back.Z,w,low+.8f,b,stone,Rubble);var rooms=new Shell(0,back.Z-.13f,w,b-.26f);mesh.Box(0,low,rooms.Z,w,high-low,rooms.D,wall,Plaster);
                float gz=back.Z+b/2-.03f;mesh.Box(0,low-.05f,gz-.10f,w+.04f,.06f,.32f,wood);int n=w>1.9f?5:4;Posts(0,gz,w*.95f,n,low,high,.045f,wood);Rail(0,low,gz,w*.95f,wood.Lightened(.05f));
                for(int i=-1;i<=1;i++)if(i==0)Pane(rooms,0,0,low+.01f,.22f,.48f,.02f,2,wood);else Window(rooms,0,i*w*.30f,low+.18f,.15f,.28f,wood);
                Pane(back,0,-q*w*.28f,-.05f,.28f,.54f,.02f,2,wood);Pane(back,0,q*w*.18f,.0f,.40f,.44f,.02f,3,wood);Row(rooms,1,3,low+.20f,.13f,.26f,wood,null,.3f);
                HipRoof(back,high,.42f,.17f,roof);Chimney(w*.30f,high+.2f,-d*.30f,wall);
                float front=d/2-.05f,len=d-b-.05f;var coping=roof.Darkened(.05f);
                GardenWall(-w*.31f,front,w*.38f,.11f,.50f,stone,coping);GardenWall(w*.31f,front,w*.38f,.11f,.50f,stone,coping);
                foreach(int side in new[]{-1,1})GardenWall(side*(w/2-.055f),front-len/2,.11f,len,.50f,stone,coping);
                var gate=new Shell(0,front,w*.26f,.20f);mesh.Box(0,-.8f,front,gate.W,1.46f,.20f,wall,Plaster);Arch(gate,0,0,-.05f,gate.W*.62f,.54f,wood.Darkened(.2f),.02f,Ashlar);GableRoof(gate,.66f,.8f,.08f,roof,wall,Plaster);
                mesh.Box(0,-.4f,front-len/2,w-.2f,.42f,len,new("ab9d85"),Paving);
                var p=mesh.World(new(q*w*.30f,0,front-len*.5f));Plant(R()<.5f?Orchard:R()<.6f?Olive:Cypress,p.X,p.Z,R(.8f,1.25f));
                break;
            }
            case 9:
            {
                // Merchant's house of the shore: vaulted store at street level, gable and hoist to the lane.
                float low=R(.74f,.84f),high=low+R(.72f,.80f);var s=new Shell(0,0,w,d);bool plaster=R()<.45f;var skin=plaster?wall:stone;int layer=plaster?Plaster:Rubble;
                mesh.Box(0,-.8f,0,w,high+.8f,d,skin,layer);Quoins(s,0,high,Ashlar);Course(s,low-.02f,.045f,.035f,Ashlar,Masonry);
                Arch(s,0,-w*.14f,-.05f,Min(.54f,w*.36f),.70f,wood.Darkened(.2f),.03f,Ashlar);Arch(s,0,w*.28f,-.05f,.24f,.56f,wood,.03f,Ashlar);
                int n=w>1.6f?3:2;for(int i=0;i<n;i++)Window(s,0,((i+.5f)/n-.5f)*w*.86f,low+.18f,.16f,.36f,Ashlar,Pick(Shutter));
                Row(s,2,3,low+.20f,.14f,.30f,Ashlar,null,.2f);Row(s,3,3,low+.20f,.14f,.30f,Ashlar,null,.2f);Row(s,1,2,low+.20f,.14f,.30f,Ashlar);
                float pitch=R(.52f,.62f);GableRoof(s,high,pitch,.12f,roof,skin,layer,true);
                Window(s,0,0,high+w*pitch*.13f,.17f,.22f,Ashlar);mesh.Beam(new(0,high+w*pitch*.42f,d/2),new(0,high+w*pitch*.44f,d/2+.30f),.045f,wood);
                Chimney(w*.24f,high+w*pitch*.22f,-d*.24f,skin,.46f);
                break;
            }
            case 10:
            {
                // Tall painted timber house, each storey pushed further over the street.
                var paint=Pick(KonakPaint,.07f);float y=R(.62f,.70f);var foot=new Shell(0,-.12f,w-.16f,d-.24f);
                mesh.Box(0,-.8f,foot.Z,foot.W,y+.8f,foot.D,stone,Rubble);Arch(foot,0,-.04f*w,-.05f,.36f,.60f,wood.Darkened(.25f),.03f,Ashlar);foreach(int q in new[]{-1,1})Window(foot,0,q*w*.32f,.26f,.14f,.20f,Ashlar);
                var below=foot;Shell s=foot;int floors=wealth>.6f||R()<.4f?2:1;
                for(int f=0;f<floors;f++)
                {
                    float h=f==0?.64f:.70f,jut=.11f*(f+1);s=new Shell(0,(jut-.12f)/2,w-.08f+.08f*f,d-.12f+jut);
                    mesh.Box(0,y,s.Z,s.W,h,s.D,paint,Plaster);Course(s,y-.03f,.06f,.025f,wood);
                    int n=Math.Max(3,(int)(w/.40f));float edge=below.Z+below.D/2;
                    for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*w*.88f;mesh.Beam(new(u,y-.24f,edge),new(u,y-.02f,s.Z+s.D/2-.01f),.045f,wood);}
                    for(int i=0;i<n;i++)Window(s,0,((i+.5f)/n-.5f)*s.W*.90f,y+.14f,.17f,h*.62f,wood);
                    foreach(int side in new[]{1,2,3})Row(s,side,3,y+.16f,.15f,h*.56f,wood,null,.18f);
                    foreach(int side in new[]{0,1})foreach(int q in new[]{-1,1})Panel(s,side,q*(s.W/2-.03f),y,.06f,h,.018f,wood);
                    foreach(int side in new[]{2,3})foreach(int q in new[]{-1,1})Panel(s,side,q*(s.D/2-.03f),y,.06f,h,.018f,wood);
                    y+=h;below=s;
                }
                HipRoof(s,y,.36f,.27f,roof);Chimney(w*.28f,y+.22f,-d*.16f,stone.Lightened(.1f),.46f);if(R()<.5f)Chimney(-w*.30f,y+.22f,-d*.10f,stone.Lightened(.1f),.40f);
                break;
            }
            default:
            {
                // Row of single rooms for porters and journeymen, one hearth to each.
                float h=R(.70f,.80f);int n=Math.Max(3,(int)(w/.62f));var s=new Shell(0,-d*.08f,w,d*.78f);
                mesh.Box(0,-.8f,s.Z,w,h+.8f,s.D,stone,Rubble);float edge=s.Z+s.D/2;
                for(int i=0;i<n;i++)
                {
                    float u=((i+.5f)/n-.5f)*w*.96f;Pane(s,0,u-.10f,-.05f,.22f,.52f,.02f,2,i%2==0?wood:Pick(Shutter));Window(s,0,u+.15f,.26f,.10f,.16f,Ashlar);
                    Chimney(u,h+.20f,s.Z-s.D*.22f,stone.Lightened(.06f),.36f);
                }
                GableRoof(s,h,.46f,.10f,roof,stone,Rubble);Posts(0,d/2-.05f,w*.94f,n+1,-.05f,h*.80f,.045f,wood,false);LeanTo(0,(edge+d/2)/2,w*.98f,d/2-edge+.06f,h*.80f,h*.94f,roof.Darkened(.06f));
                break;
            }
        }
    }

    // Prayer house of a quarter: one room, a porch and a short minaret.
    private void Mescit(float x,float z,float yaw,bool domed)
    {
        mesh.At(Surface(x,z),yaw);
        const float w=1.9f,h=1.16f;var stone=Pick(StoneTone).Lightened(.08f);var s=new Shell(0,-.35f,w,w);var roof=Pick(ClayRoof);
        mesh.Box(0,-.9f,s.Z,w,h+.9f,w,stone,Rubble);Quoins(s,0,h,Ashlar);Course(s,h-.03f,.07f,.06f,Marble,Masonry);
        for(int side=1;side<4;side++)foreach(int q in new[]{-1,1}){Window(s,side,q*w*.24f,.24f,.18f,.34f,Marble);Arch(s,side,q*w*.24f,.74f,.16f,.26f,new("20262b"),.02f,Marble);}
        if(domed)
        {
            mesh.Lathe(new(0,h,s.Z),stone,Masonry,8,new(w*.52f,0),new(w*.50f,.24f));
            mesh.Dome(new(0,h+.22f,s.Z),w*.49f,w*.40f,LeadGrey,Lead,24,7);Finial(new(0,h+.22f+w*.39f,s.Z),.42f,true);
        }
        else{HipRoof(s,h,.46f,.20f,roof);Finial(new(0,h+(w/2+.2f)*.46f,s.Z),.34f,true);}
        float edge=s.Z+w/2;mesh.Box(0,-.7f,edge+.36f,w+.1f,.78f,.76f,Ashlar,Masonry);
        Posts(0,edge+.64f,w*.94f,4,.08f,.82f,.06f,Marble);mesh.Box(0,.80f,edge+.64f,w+.06f,.07f,.09f,Wood);LeanTo(0,edge+.38f,w+.16f,.80f,.86f,1.10f,roof);
        Arch(s,0,0,.06f,.38f,.70f,new("4c3524"),.03f,Marble);
        Minaret(new(w/2+.20f,0,s.Z+w*.28f),R(3.5f,4.1f),R()<.5f?Marble:Ashlar,.155f);
        Stamp(mask,new(x,z),3.0f,2);
    }

    // Low basilica of the Greek quarter behind its court wall.
    private void Basilica(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);
        const float w=1.9f,d=3.3f,h=1.12f;var stone=Pick(StoneTone);var roof=Pick(ClayRoof,.12f);var s=new Shell(0,-.2f,w,d);
        mesh.Box(0,-.9f,s.Z,w,h+.9f,d,stone,Rubble);Quoins(s,0,h,Ashlar);GableRoof(s,h,.52f,.12f,roof,stone,Rubble,true);
        for(int side=2;side<4;side++)for(int i=-2;i<=2;i++)Arch(s,side,i*d*.18f,.42f,.15f,.42f,new("252a2c"),.02f,Ashlar);
        var apse=new Vector3(0,-.8f,s.Z-d/2);mesh.Lathe(apse,stone.Lightened(.04f),Rubble,16,new(.56f,0),new(.56f,1.62f));mesh.Lathe(apse+Vector3.Up*1.60f,roof,Tile,16,new(.66f,0),new(.02f,.34f));
        float edge=s.Z+d/2;Posts(0,edge+.50f,w*.96f,5,.0f,.70f,.055f,Marble);mesh.Box(0,-.7f,edge+.30f,w+.1f,.72f,.62f,Ashlar,Masonry);LeanTo(0,edge+.30f,w+.18f,.66f,.72f,.98f,roof);
        Arch(s,0,0,.0f,.42f,.72f,new("4a3322"),.03f,Marble);Arch(s,0,0,1.10f,.18f,.24f,new("252a2c"),.02f,Ashlar);
        Stamp(mask,new(x,z),3.6f,2);
    }

    // Domed tomb of eight sides with a cypress on either hand.
    private void Tomb(float x,float z)
    {
        mesh.At(Surface(x,z),R(0,.7f));
        var stone=Ashlar;mesh.Lathe(new(0,-.8f,0),stone.Darkened(.06f),Masonry,8,new(1.22f,0),new(1.22f,.84f),new(1.08f,.84f),new(1.08f,.92f),new(.01f,.93f));
        mesh.Lathe(Vector3.Zero,stone,Masonry,8,new(.80f,.06f),new(.80f,1.18f),new(.88f,1.22f),new(.88f,1.28f),new(.70f,1.30f));mesh.Dome(new(0,1.28f,0),.74f,.62f,LeadGrey,Lead,20,6);Finial(new(0,1.88f,0),.36f,true);
        foreach(int q in new[]{-1,1}){var p=mesh.World(new(q*1.35f,0,.2f));Plant(Cypress,p.X,p.Z,R(1.8f,2.6f));}
        Stamp(mask,new(x,z),2.2f,2);
    }

    private void Quarters()
    {
        foreach(var (x,z,domed) in new[]{(-22.5f,.8f,true),(-37.5f,4.2f,false),(26.5f,-13.4f,true),(29.5f,2.6f,false),(3.5f,-15.6f,false),(40.8f,1.4f,true),(-17.5f,-14.8f,false),(41.5f,-10.5f,false)})
            if(Settle(x,z,-.22f,2.9f,3.2f) is Vector2 p){Claim(p.X,p.Y,-.22f,2.9f,3.2f);Mescit(p.X,p.Y,-.22f,domed);}
        foreach(var (x,z,yaw) in new[]{(-6f,-22.6f,1.35f),(31.5f,-3.6f,1.35f)})if(Settle(x,z,yaw,2.4f,4.6f) is Vector2 p){Claim(p.X,p.Y,yaw,2.4f,4.6f);Basilica(p.X,p.Y,yaw);}
        foreach(var (x,z) in new[]{(9.2f,-20.4f),(-9.2f,-6.6f),(-30.5f,-7.4f)})if(Settle(x,z,0,3.2f,2.2f) is Vector2 p){Claim(p.X,p.Y,0,3.2f,2.2f);Tomb(p.X,p.Y);}
    }

    // Half-round vault of brick or clay with open or walled ends, its ridge along z.
    private void Barrel(float x,float z,float y,float r,float d,float rise,Color tone,int layer)
    {
        const int n=9;
        Vector3 P(int i,float e){float a=PI*i/n;return new(x+r*Cos(a),y+rise*Sin(a),z+e*d/2);}
        for(int i=0;i<n;i++)
        {
            mesh.Face(P(i,1),P(i,-1),P(i+1,-1),P(i+1,1),tone.Lightened(.05f*Sin(PI*(i+.5f)/n)),layer);
            Vector3 f=new(x,y,z+d/2),b=new(x,y,z-d/2);
            mesh.Face(f,P(i,1),P(i+1,1),P(i+1,1),tone,layer);mesh.Face(b,P(i+1,-1),P(i,-1),P(i,-1),tone,layer);
        }
    }

    private void PersianMore(int form,float w,float d,float wealth)
    {
        var clay=Pick(MudBrick,.07f);var pale=clay.Lightened(.12f);var timber=new Color("8a6440");var brick=Pick([new("b98a62"),new("a9764f"),new("c49a6e"),new("9c6c4a")],.06f);
        switch(form)
        {
            case 5:
            {
                // One great dome on a square room, small ones on the shoulders.
                float h=R(.92f,1.10f),a=Min(w,d);var s=new Shell(0,0,w,d);FlatBlock(0,0,w,d,h,clay,false);
                mesh.Lathe(new(0,h,0),clay,Clay,8,new(a*.40f,0),new(a*.37f,.20f));
                mesh.Lathe(new(0,h+.18f,0),pale,Clay,18,new(a*.345f,0),new(a*.365f,a*.10f),new(a*.33f,a*.24f),new(a*.22f,a*.38f),new(a*.08f,a*.48f),new(.01f,a*.52f));
                foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})mesh.Dome(new(i*(w/2-.24f),h,j*(d/2-.24f)),.17f,.14f,clay,Clay,10,3);
                for(int side=0;side<4;side++)for(int i=-1;i<=1;i++)Arch(s,side,i*(side<2?w:d)*.30f,.06f,(side<2?w:d)*.20f,h*.68f,i==0&&side==0?new("30241a"):clay.Darkened(.18f),.02f,i==0?blueTile:pale);
                break;
            }
            case 6:
            {
                // Merchant's house of fired brick: storeys of blind arches, a tile band and a covered balcony.
                int floors=wealth>.5f&&R()<.6f?3:2;float each=.70f,h=floors*each+.10f;var s=new Shell(0,0,w,d);
                mesh.Box(0,-.8f,0,w,h+.8f,d,brick,Brick);int n=Math.Max(3,(int)(w/.46f));if(n%2==0)n--;
                for(int f=0;f<floors;f++)
                {
                    foreach(int side in new[]{0,1})for(int i=0;i<n;i++)
                    {
                        float u=((i+.5f)/n-.5f)*w*.94f,y=f*each+.06f;bool door=f==0&&i==n/2;
                        Arch(s,side,u,y-(door?.11f:0),w/n*.62f,.54f,door?new("33241a"):brick.Darkened(.22f),.02f,brick.Lightened(.16f));
                        if(!door&&R()<.75f)Pane(s,side,u,y+.08f,w/n*.34f,.28f,.03f,1,timber);
                    }
                    foreach(int side in new[]{2,3})Row(s,side,2,f*each+.20f,.14f,.28f,timber,null,.3f);
                    Course(s,(f+1)*each-.04f,.05f,.03f,f==floors-1?blueTile:brick.Lightened(.18f),f==floors-1?Faience:Brick);
                }
                Terrace(s,h,brick.Lightened(.08f),Brick,clay,.20f,true);PersianRoof(0,-d*.1f,w*.9f,d*.6f,h,clay);
                Oriel(s,0,0,(floors-1)*each+.06f,Min(.8f,w*.42f),.50f,.24f,timber,new("8e6a45"));
                break;
            }
            case 7:
            {
                // Pavilion at the back of a walled garden with a runnel down the middle.
                float b=d*.42f,h=R(.92f,1.08f),z=-(d-b)/2;FlatBlock(0,z,w,b,h,pale,false);var s=new Shell(0,z,w,b);
                Arch(s,0,0,-.04f,Min(.62f,w*.30f),h*.86f,new("3a2b1f"),.04f,blueTile);foreach(int q in new[]{-1,1}){Arch(s,0,q*w*.30f,.06f,.30f,h*.58f,new("4a3828"),.02f,clay);mesh.Dome(new(q*w*.30f,h,z),b*.34f,b*.24f,clay,Clay,12,4);}
                mesh.Dome(new(0,h,z),b*.42f,b*.40f,clay.Lightened(.04f),Clay,16,5);
                float len=d-b,front=d/2-.05f,mid=front-len/2;const float t=.10f;
                foreach(int q in new[]{-1,1}){mesh.Box(q*(w/2-t/2),-.7f,mid,t,1.26f,len,clay,Clay);mesh.Box(q*w*.31f,-.7f,front,w*.38f,1.26f,t,clay,Clay);}
                mesh.Box(0,-.7f,front,w*.26f,1.50f,.18f,pale,Clay);Arch(new(0,front,w*.26f,.18f),0,0,-.05f,w*.15f,.60f,new("4b3525"),.02f,blueTile);
                mesh.Box(0,-.4f,mid,w-.2f,.42f,len,new("8a7c50"),Clay);mesh.Box(0,-.1f,mid,.26f,.15f,len*.8f,Stone,Masonry);mesh.Box(0,.0f,mid,.17f,.06f,len*.76f,new("2f6f74"),Pool);
                foreach(int q in new[]{-1,1})foreach(float v in new[]{-.22f,.22f}){var p=mesh.World(new(q*w*.28f,0,mid+v*len));Plant(R()<.55f?Orchard:R()<.6f?Cypress:Plane,p.X,p.Z,R(.7f,1.1f));}
                break;
            }
            default:
            {
                // Weavers' sheds: parallel vaults seen end-on from the lane.
                float h=R(.56f,.68f);int n=Math.Max(2,(int)(w/.78f));float r=w/n/2;FlatBlock(0,0,w,d,h,clay,false);var s=new Shell(0,0,w,d);
                for(int i=0;i<n;i++)
                {
                    float u=((i+.5f)/n-.5f)*w;Barrel(u,0,h,r*.94f,d,r*R(.72f,.90f),clay.Lightened(R(-.02f,.08f)),Clay);
                    Arch(s,0,u,-.04f,r*1.2f,h+.20f,new("30241a"),.03f,pale);
                    for(int k=-1;k<=1;k++)mesh.Lathe(new(u,h+r*.80f,k*d*.28f),clay.Darkened(.1f),Clay,6,new(.07f,0),new(.055f,.09f),new(.01f,.09f));
                }
                break;
            }
        }
    }
}
