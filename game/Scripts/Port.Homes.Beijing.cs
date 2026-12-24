using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Northern Chinese building: timber halls on stone platforms under sagging tile roofs, and the grey courtyard houses of
// Beijing that turn their backs to the lane. Colour followed rank: yellow glaze for the emperor, green for princes and
// temples, plain grey clay for everybody else.
internal sealed partial class Port
{
    private static readonly Color Yellow=new("d2952a"), Jade=new("3c7a55"), Azure=new("2f5f9c"), Vermilion=new("9c3a2c"), Lacquer=new("8e2f24"),
        WhiteStone=new("ddd8cb"), BeamGreen=new("2d6d5c"), BeamBlue=new("2c4d7e"), PalaceRed=new("a04436"), Charcoal=new("4a4d4c");
    private static readonly Color[] ClayGrey=[new("7d8180"),new("73777a"),new("878a86"),new("6c7070"),new("80827c"),new("787c7e")];
    private static readonly Color[] GreyBrick=[new("7c8288"),new("878c90"),new("70767b"),new("8f9193"),new("777d82")];
    private static readonly Color[] MingLime=[new("bdb7aa"),new("aca698"),new("c9c2b3"),new("a29c8f")];
    private static readonly Color[] SignTone=[new("2a2320"),new("7a2a22"),new("c9973a"),new("2f4b3e"),new("d9cba8")];

    // Point beside one side of a block, u along it and v out from the middle.
    private static Vector3 Rim(Shell s,int side,float u,float y,float v)=>side switch
    {
        0=>new(s.X+u,y,s.Z+v),1=>new(s.X-u,y,s.Z-v),2=>new(s.X+v,y,s.Z-u),_=>new(s.X-v,y,s.Z+u)
    };
    // The curve of the rafters: flat at the eave and steeper towards the ridge.
    private static float Sag(float t)=>.60f*t+.40f*t*t;

    // Bark and shingle borrow the same slopes, and other countries close their gables in another colour.
    private int cover=TubeTile;
    private Color? verge;

    // Four slopes between the eave and a smaller rectangle above it, with corners that lift.
    private void Slopes(Shell s,Vector2 low,Vector2 high,float y,float rise,float curl,Color tile,int rows,float ridge,Color? under=null)
    {
        float[] cols=curl>.09f?[-1,-.88f,-.68f,.68f,.88f,1]:curl>0?[-1,-.74f,.74f,1]:[-1,1];
        Vector3 P(int side,float c,float t)
        {
            var h=low.Lerp(high,t);float u=side<2?h.X:h.Y,v=side<2?h.Y:h.X;
            float k=(1-t)*(1-t),lift=Max(0,(Abs(c)-.66f)/.34f);lift*=lift;
            float tip=Abs(c)>.99f?curl*.35f*k:0;
            return Rim(s,side,c*u+Sign(c)*tip,y+rise*Sag(t)+curl*k*lift,v+tip);
        }
        var fascia=under??tile.Darkened(.45f);var drop=Vector3.Down*Max(.035f,ridge*.7f);
        for(int side=0;side<4;side++)
        {
            for(int j=0;j<rows;j++)for(int i=0;i+1<cols.Length;i++)
            {
                Vector3 a=P(side,cols[i],j/(float)rows),b=P(side,cols[i+1],j/(float)rows),c=P(side,cols[i+1],(j+1f)/rows),d=P(side,cols[i],(j+1f)/rows);
                if(c.DistanceSquaredTo(d)<1e-5f)mesh.Face(a,b,c,c,tile,cover);else mesh.Face(a,b,c,d,tile,cover);
            }
            for(int i=0;i+1<cols.Length;i++)
            {
                Vector3 a=P(side,cols[i],0),b=P(side,cols[i+1],0);
                mesh.Face(a+drop,b+drop,b,a,tile.Darkened(.22f));
                float wu=side<2?s.W/2:s.D/2,wv=side<2?s.D/2:s.W/2;
                Vector3 c=Rim(s,side,cols[i+1]*wu,y+drop.Y,wv-.02f),d=Rim(s,side,cols[i]*wu,y+drop.Y,wv-.02f);
                mesh.Face(b+drop,a+drop,d,c,fascia);
            }
            if(ridge>0)for(int j=0;j<rows;j++)mesh.Beam(P(side,1,j/(float)rows)+Vector3.Up*ridge*.3f,P(side,1,(j+1f)/rows)+Vector3.Up*ridge*.3f,ridge,tile.Lightened(.05f));
        }
    }
    // Main ridge with a dragon's head biting each end.
    private void Spine(Shell s,float y,float half,float size,Color tile)
    {
        mesh.Box(s.X,y-size*.5f,s.Z,2*half,size*1.5f,size*.75f,tile.Lightened(.04f));
        foreach(int q in new[]{-1,1}){mesh.Box(s.X+q*half,y-size*.3f,s.Z,size*1.1f,size*2.5f,size*.9f,tile.Lightened(.08f));mesh.Box(s.X+q*(half-size*.45f),y+size*1.9f,s.Z,size*.7f,size*.7f,size*.7f,tile.Lightened(.08f));}
    }
    // Roof over a block, y at the eave. 0 full hips, 1 hips below and a gable above, 2 a point with a gilded ball.
    private void TileRoof(Shell s,float y,float rise,float eave,float curl,Color tile,int form,float ridge,Color? under=null)
    {
        float w=s.W/2+eave,d=s.D/2+eave;bool turned=d>w;
        if(form==2){Slopes(s,new(w,d),new(.03f,.03f),y,rise,curl,tile,3,ridge,under);mesh.Lathe(new(s.X,y+rise-.02f,s.Z),new("d2a03c"),Masonry,10,new(ridge*1.6f,0),new(ridge*1.0f,ridge*1.2f),new(ridge*2.0f,ridge*2.6f),new(ridge*1.7f,ridge*4.2f),new(ridge*.5f,ridge*5.4f),new(.004f,ridge*6.6f));return;}
        if(form==0)
        {
            var top=turned?new Vector2(.01f,Max(.05f,d-w*.80f)):new Vector2(Max(.05f,w-d*.80f),.01f);
            Slopes(s,new(w,d),top,y,rise,curl,tile,3,ridge,under);
            if(!turned)Spine(s,y+rise,top.X,ridge*1.35f,tile);else mesh.Box(s.X,y+rise-ridge*.6f,s.Z,ridge,ridge*2f,2*top.Y,tile.Lightened(.05f));
            return;
        }
        const float q=.40f;float cut=Min(w,d)*q;var mid=new Vector2(w-cut,d-cut);float y1=y+rise*.27f;
        Slopes(s,new(w,d),mid,y,rise*.27f,curl,tile,2,ridge,under);
        // The gable stands back from the hips and is closed with red boards.
        float len=turned?mid.Y:mid.X,run=turned?mid.X:mid.Y,over=ridge*.9f;
        Vector3 P(float along,float t,float side)=>turned?new(s.X+side*run*(1-t),y1+rise*.73f*Sag(t),s.Z-along):new(s.X+along,y1+rise*.73f*Sag(t),s.Z+side*run*(1-t));
        for(int j=0;j<3;j++)
        {
            float a=j/3f,b=(j+1)/3f;
            mesh.Face(P(-len-over,a,1),P(len+over,a,1),P(len+over,b,1),P(-len-over,b,1),tile,cover);
            mesh.Face(P(len+over,a,-1),P(-len-over,a,-1),P(-len-over,b,-1),P(len+over,b,-1),tile,cover);
            foreach(int e in new[]{-1,1})foreach(int o in new[]{-1,1})mesh.Beam(P(e*(len+over),a,o),P(e*(len+over),b,o),ridge,tile.Lightened(.04f));
            var skin=verge??Lacquer.Lightened(.04f);
            mesh.Face(P(len-.01f,a,1),P(len-.01f,a,-1),P(len-.01f,b,-1),P(len-.01f,b,1),skin);mesh.Face(P(-len+.01f,a,-1),P(-len+.01f,a,1),P(-len+.01f,b,1),P(-len+.01f,b,-1),skin);
        }
        if(!turned)Spine(s,y+rise,len+over,ridge*1.35f,tile);
        else{mesh.Box(s.X,y+rise-ridge*.6f,s.Z,ridge,ridge*2f,2*(len+over),tile.Lightened(.05f));foreach(int e in new[]{-1,1})mesh.Box(s.X,y+rise-ridge*.4f,s.Z+e*(len+over),ridge*1.2f,ridge*3.2f,ridge*1.4f,tile.Lightened(.08f));}
    }
    // Plain gabled roof of a house, walls carried up into the gables. Turned, the ridge runs along z.
    private void Pitched(Shell s,float y,float rise,float eave,Color tile,Color wall,bool turned=false,bool fine=true)
    {
        float half=(turned?s.W:s.D)/2,len=(turned?s.D:s.W)/2+.015f,run=half+eave;
        Vector3 P(float along,float t,float side)=>turned?new(s.X+side*run*(1-t),y+rise*Sag(t),s.Z-along):new(s.X+along,y+rise*Sag(t),s.Z+side*run*(1-t));
        int rows=fine?2:1;
        for(int j=0;j<rows;j++)
        {
            float a=j/(float)rows,b=(j+1f)/rows;
            mesh.Face(P(-len,a,1),P(len,a,1),P(len,b,1),P(-len,b,1),tile,TubeTile);mesh.Face(P(len,a,-1),P(-len,a,-1),P(-len,b,-1),P(len,b,-1),tile,TubeTile);
        }
        var t=Vector3.Down*.045f;
        foreach(int q in new[]{-1,1}){Vector3 a=P(-q*len,0,q),b=P(q*len,0,q);mesh.Face(a+t,b+t,b,a,tile.Darkened(.30f));var inside=new Vector3(turned?-q*eave:0,0,turned?0:-q*eave);mesh.Face(b+t,a+t,a+t+inside,b+t+inside,Wood.Darkened(.25f));}
        float n=half/run;
        foreach(int e in new[]{-1,1})
        {
            // The gable follows the bend of the roof, its edge is trimmed with a course of tile.
            Vector3 a=P(e*(len-.012f),1-n,e),b=P(e*(len-.012f),1-n,-e),c=P(e*(len-.012f),.55f,-e),d=P(e*(len-.012f),.55f,e),top=P(e*(len-.012f),1,0);a.Y=b.Y=y-.02f;
            mesh.Face(a,b,c,d,wall,Brick);mesh.Face(d,c,top,top,wall,Brick);
        }
        if(turned)mesh.Box(s.X,y+rise-.03f,s.Z,.06f,.09f,2*len+.03f,tile.Darkened(.10f));else mesh.Box(s.X,y+rise-.03f,s.Z,2*len+.03f,.09f,.06f,tile.Darkened(.10f));
    }

    // Terraces of white stone with their balustrades; steps run down the middle of the front.
    private void Dais(Shell s,float y,int tiers,float each,float step,bool rail,float stair)
    {
        for(int k=0;k<tiers;k++)
        {
            float g=(tiers-1-k)*step,w=s.W+2*g,d=s.D+2*g,b=y+k*each;var o=new Shell(s.X,s.Z,w,d);
            mesh.Box(s.X,b-(k==0?.7f:0),s.Z,w,each+(k==0?.7f:0),d,WhiteStone.Darkened(.07f),Masonry);Course(o,b+each-.05f,.05f,.04f,WhiteStone,Masonry);mesh.Box(s.X,b+each,s.Z,w-.04f,.012f,d-.04f,new("b3aca0"),Paving);
            if(!rail)continue;
            for(int side=0;side<4;side++)
            {
                float len=side<2?w:d;int n=Math.Max(2,(int)(len/.30f));bool open=side==0&&stair>0;
                for(int i=0;i<n;i++)
                {
                    float u=((i+.5f)/n-.5f)*len;if(open&&Abs(u)<stair*.5f+.06f)continue;
                    var p=On(o,side,u,b+each,-.03f);bool along=side<2;mesh.Box(p.X,p.Y,p.Z,along?len/n:.035f,.10f,along?.035f:len/n,WhiteStone,Masonry);
                    var post=On(o,side,u-len/n*.5f,b+each,-.03f);mesh.Box(post.X,post.Y,post.Z,.05f,.17f,.05f,WhiteStone.Lightened(.05f),Masonry);
                }
            }
        }
        if(stair>0)Flight(s.X,s.Z+s.D/2,y,tiers*each,stair,Max(tiers*each*1.5f,(tiers-1)*step+tiers*each*.9f));
    }
    // Broad steps from the top of a terrace down to the court, between two rails.
    private void Flight(float x,float z,float y,float h,float w,float run)
    {
        int n=Math.Max(3,(int)(h/.075f));
        for(int i=0;i<n;i++){float reach=run*(1-i/(float)n);mesh.Box(x,y-.4f,z+reach/2,w,.4f+h*(i+1f)/n,reach,WhiteStone.Darkened(i%2*.06f),Masonry);}
        foreach(int q in new[]{-1,1})mesh.Beam(new(x+q*w*.5f,y+.10f,z+run),new(x+q*w*.5f,y+h+.12f,z),.07f,WhiteStone.Lightened(.04f));
    }

    // Painted beam and the brackets that carry the eave, in alternating blue and green picked out with gold.
    private void Frieze(Shell s,float y,float h,int beats,int sides=4)
    {
        mesh.Box(s.X,y,s.Z,s.W+.03f,h*.48f,s.D+.03f,BeamGreen);var top=new Shell(s.X,s.Z,s.W+.16f,s.D+.16f);mesh.Box(s.X,y+h*.48f,s.Z,top.W,h*.52f,top.D,BeamBlue.Darkened(.30f));
        var beam=new Shell(s.X,s.Z,s.W+.03f,s.D+.03f);
        for(int side=0;side<sides;side++)
        {
            float len=side<2?beam.W:beam.D;int n=Math.Max(2,(int)Round(beats*len/beam.W));
            for(int i=0;i<n;i++)
            {
                float u=((i+.5f)/n-.5f)*len;Panel(beam,side,u,y+h*.07f,len/n*.62f,h*.32f,.008f,i%2==0?BeamBlue:BeamGreen.Lightened(.10f));Panel(beam,side,u,y+h*.17f,len/n*.24f,h*.12f,.012f,new("cfa545"));
                float g=side<2?top.W:top.D;for(int k=0;k<2;k++){float v=((i+(k+.5f)/2)/n-.5f)*g;var p=On(top,side,v,y+h*.55f,.02f);mesh.Box(p.X,p.Y,p.Z,g/n*.27f,h*.40f,g/n*.27f,(i+k)%2==0?new Color("3d7f6a"):new("3a62a0"));}
            }
        }
    }
    // Timber hall on a level floor at y: red columns, lattice doors in front, plastered walls on the other sides.
    private void HallBody(Shell s,float y,float h,int bays,Color wall,bool through=false,Color? lattice=null)
    {
        var red=lattice??Vermilion;var inner=new Shell(s.X,s.Z,s.W-.10f,s.D-.10f);
        mesh.Box(s.X,y,s.Z,inner.W,h,inner.D,wall,Plaster);
        for(int side=0;side<4;side++)
        {
            float len=side<2?s.W:s.D;int n=side<2?bays:Math.Max(1,(int)Round(bays*s.D/s.W));
            for(int i=0;i<=n;i++){if(side>1&&(i==0||i==n))continue;var p=On(s,side,(i/(float)n-.5f)*(len-.09f),y,-.045f);mesh.Beam(p,p+Vector3.Up*h,.085f,red.Darkened(.06f));}
            if(side==0||through&&side==1)for(int i=0;i<n;i++)
            {
                float u=((i+.5f)/n-.5f)*(len-.09f),w=len/n-.12f;bool door=Abs(i-(n-1)/2f)<1.1f||n<4;float foot=door?.02f:h*.30f;
                Panel(inner,side,u,y,w,h*.96f,.012f,red.Darkened(.12f));Pane(inner,side,u,y+foot,w*.92f,h*.90f-foot,.022f,1,red);
            }
        }
    }
    // Hall under one roof or two.
    private void Hall(Shell s,float y,float h,int bays,int form,Color tile,bool twice,float ridge=.075f,Color? wall=null,bool through=false)
    {
        HallBody(s,y,h,bays,wall??PalaceRed,through);float f=h*.26f,eave=Max(.20f,s.D*.17f);int beats=bays*2;
        Frieze(s,y+h,f,beats);float top=y+h+f;float curl=.10f+ridge*.6f;
        if(twice)
        {
            float lap=Min(s.W,s.D)*.13f;var up=new Shell(s.X,s.Z,s.W-2*lap,s.D-2*lap);
            Slopes(s,new(s.W/2+eave,s.D/2+eave),new(up.W/2,up.D/2),top,(eave+lap)*.52f,curl,tile,2,ridge,BeamGreen.Darkened(.25f));
            float y2=top+(eave+lap)*.52f;mesh.Box(s.X,y2-.10f,s.Z,up.W,.16f+f*.3f,up.D,Lacquer);Frieze(up,y2+.06f,f,beats);s=up;top=y2+.06f+f;
        }
        TileRoof(s,top,(Min(s.W,s.D)/2+eave)*(form==2?1.05f:.84f),eave,curl,tile,form,ridge,BeamGreen.Darkened(.25f));
    }

    // Lintel of stone or wood over a street, on four posts, with a small roof over every opening.
    private void Pailou(float x,float z,float yaw,float w,Color tile)
    {
        mesh.At(Surface(x,z),yaw);float side=w*.27f,mid=w*.23f;float[] posts=[-w/2,-mid,mid,w/2];
        foreach(float p in posts){float h=Abs(p)<mid+.01f?1.72f:1.30f;mesh.Box(p,-.3f,0,.13f,.42f,.40f,WhiteStone,Masonry);mesh.Beam(new(p,.1f,0),new(p,h,0),.10f,Vermilion);foreach(int q in new[]{-1,1})mesh.Beam(new(p,.75f,0),new(p,.05f,q*.42f),.045f,Vermilion.Darkened(.1f));}
        foreach(var (c,b,y) in new[]{(0f,2*mid,1.34f),(-(mid+w/2)/2,w/2-mid,.96f),((mid+w/2)/2,w/2-mid,.96f)})
        {
            var s=new Shell(c,0,b,.10f);mesh.Box(c,y,0,b,.10f,.09f,BeamGreen);mesh.Box(c,y+.10f,0,b*.96f,.16f,.05f,BeamBlue);mesh.Box(c,y+.26f,0,b,.09f,.09f,BeamGreen.Lightened(.08f));
            foreach(int q in new[]{0,1}){Panel(new(c,0,b*.40f,.06f),q,0,y+.115f,b*.40f,.13f,.008f,new("d8b45a"));for(int k=0;k<5;k++)Panel(s,q,((k+.5f)/5-.5f)*b*.94f,y+.02f,b*.09f,.06f,.006f,k%2==0?new("cfa545"):BeamBlue);}
            mesh.Box(c,y+.35f,0,b*.98f,.10f,.20f,BeamBlue.Darkened(.2f));TileRoof(new(c,0,b,.12f),y+.45f,.26f,.15f,.06f,tile,1,.045f,BeamGreen.Darkened(.2f));
        }
    }

    private void Lattices(Shell s,int side,float y,float h,int bays,Color frame,bool door)
    {
        float len=side<2?s.W:s.D;
        for(int i=0;i<bays;i++){float u=((i+.5f)/bays-.5f)*len*.94f,w=len/bays*.80f;bool open=door&&i==bays/2;Pane(s,side,u,y+(open?.0f:h*.34f),w,open?h*.94f:h*.58f,.018f,1,frame);}
        for(int i=0;i<=bays;i++){var p=On(s,side,(i/(float)bays-.5f)*len*.97f,y-.05f,.02f);mesh.Beam(p,p+Vector3.Up*(h+.05f),.05f,frame.Darkened(.08f));}
    }

    private void BeijingHome(int form,float w,float d,float wealth)
    {
        var tile=Pick(ClayGrey,.10f);var brick=Pick(GreyBrick,.07f);var paint=wealth>.55f?Pick([Vermilion,new("7e3527"),new("3f5e4c")],.05f):Pick([new Color("5c4636"),new("6d4a36"),new("4d5a4c"),new("7a3a2c")],.06f);
        var yard=new Color("a79c8a").Darkened(R(0,.14f));
        void Block(Shell s,float h,Color c,int layer=Brick)=>mesh.Box(s.X,-.7f,s.Z,s.W,h+.7f,s.D,c,layer);
        void House(Shell s,float h,float rise,bool turned,int front,int bays,bool door){Block(s,h,brick);if(front>=0)Lattices(s,front,.04f,h-.08f,bays,paint,door);Pitched(s,h,rise,.10f,tile.Darkened(R(-.04f,.06f)),brick.Lightened(.03f),turned);}
        void Gate(float x,float z,float h)
        {
            // Doorway in the south-east corner, under a roof of its own, with drum stones and a pair of red leaves.
            var g=new Shell(x,z,.46f,.44f);mesh.Box(x,-.6f,z,g.W,h+.6f,g.D,brick.Lightened(.05f),Brick);Pane(g,0,0,-.04f,.28f,h*.72f,.02f,2,wealth>.5f?Vermilion:paint);Panel(g,0,0,h*.70f,.30f,.05f,.024f,new("cfa545"));
            foreach(int q in new[]{-1,1})mesh.Box(x+q*.19f,-.1f,z+g.D/2+.05f,.07f,.20f,.09f,WhiteStone,Masonry);Pitched(g,h,.26f,.09f,tile.Lightened(.04f),brick.Lightened(.05f));
        }
        void Garden(float x,float z){float k=R();if(k<.60f){var p=mesh.World(new(x,0,z));Plant(k<.22f?Elm:k<.44f?Orchard:k<.52f?Pine:Willow,p.X,p.Z,R(.9f,1.7f));}else if(k<.82f){mesh.Lathe(new(x,.02f,z),new("6d5a48"),Clay,8,new(.07f,0),new(.11f,.10f),new(.10f,.15f),new(.085f,.14f),new(.01f,.13f));}}
        switch(form)
        {
            case 0:case 1:
            {
                // Four houses round a yard, one yard behind the other when the lot is deep.
                bool two=form==1;float deep=Min(.92f,d*(two?.20f:.27f)),row=Min(.70f,d*(two?.16f:.21f)),wing=Min(.68f,w*.24f),h=R(.60f,.68f);
                mesh.Box(0,-.6f,0,w-.06f,.62f,d-.06f,yard,Paving);
                House(new(0,-d/2+deep/2,w*.98f,deep),h+.10f,deep*.62f,false,0,5,true);
                float z0=-d/2+deep+.10f,z1=d/2-row-.08f;
                if(two){float mid=(z0+z1)/2;House(new(0,mid,w*.80f,deep*.86f),h+.04f,deep*.54f,false,0,3,true);foreach(int q in new[]{-1,1}){Wing(q,z0,mid-deep*.5f);Wing(q,mid+deep*.5f,z1);}Garden(R(-.2f,.2f)*w,(mid+deep*.5f+z1)/2);Garden(R(-.15f,.15f)*w,(z0+mid-deep*.5f)/2);}
                else{foreach(int q in new[]{-1,1})Wing(q,z0,z1);Garden(R(-.12f,.12f)*w,(z0+z1)/2);}
                void Wing(int q,float a,float b){if(b-a<.45f)return;float l=(b-a)*.94f;House(new(q*(w/2-wing/2-.02f),(a+b)/2,wing,l),h-.02f,wing*.60f,true,q>0?3:2,l>1.1f?3:2,false);}
                float gx=w/2-.27f;House(new(-.24f,d/2-row/2-.02f,w-.50f,row),h-.04f,row*.58f,false,-1,3,false);
                for(int i=0;i<3;i++)Pane(new(-.24f,d/2-row/2-.02f,w-.50f,row),0,(i-1)*w*.24f,h*.56f,.13f,.12f,.014f,1,paint);
                Gate(gx,d/2-.25f,h+.10f);
                foreach(int q in new[]{-1,1})mesh.Box(q*(w/2-.025f),-.5f,0,.05f,.96f,d-.1f,brick,Brick);
                break;
            }
            case 2:
            {
                // Shop: open to the street between red posts, the goods on the counter and the sign over the kerb.
                int floors=wealth>.62f&&R()<.65f?2:1;float each=.66f,h=floors*each;var s=new Shell(0,-.02f,w,d);Block(s,h,brick);
                int bays=Math.Max(2,(int)(w/.50f));
                for(int i=0;i<bays;i++){float u=((i+.5f)/bays-.5f)*w*.96f,b=w/bays*.80f;Pane(s,0,u,.12f,b,each*.66f,.014f,3,paint);mesh.Box(u,-.1f,d/2+.05f,b,.24f,.16f,paint.Lightened(.08f));for(int k=0;k<3;k++)mesh.Dome(new(u+(k-1)*b*.30f,.14f,d/2+.06f),R(.035f,.05f),R(.04f,.08f),Pick(Bolts,.08f),Cloth,6,2);}
                for(int i=0;i<=bays;i++){var p=new Vector3((i/(float)bays-.5f)*w*.97f,-.1f,d/2+.03f);mesh.Beam(p,p+Vector3.Up*(each+.08f),.06f,paint);}
                mesh.Box(0,each-.13f,d/2+.03f,w*.98f,.11f,.05f,wealth>.4f?BeamGreen:paint.Darkened(.1f));
                if(floors==2){LeanTo(0,d/2+.10f,w+.04f,.30f,each-.05f,each+.09f,tile,TubeTile);Lattices(s,0,each+.10f,each-.16f,bays+1,paint,false);Rail(0,each+.10f,d/2+.10f,w*.94f,paint.Lightened(.1f),.12f);}
                foreach(int side in new[]{2,3})for(int f=0;f<floors;f++)Pane(s,side,0,f*each+.30f,.16f,.20f,.014f,1,paint);
                Pitched(s,h,Min(.62f,d*.40f),.12f,tile,brick.Lightened(.03f));
                // Boards and cloth signs hang from brackets so that they can be read from both ends of the street.
                for(int i=0;i<2;i++)
                {
                    if(R()<.25f)continue;float u=(i-.5f)*w*R(.55f,.90f),y=each*.98f+(floors-1)*.12f,o=d/2+R(.24f,.36f);var c=Pick(SignTone,.05f);
                    mesh.Beam(new(u,y+.12f,d/2),new(u,y+.12f,o+.05f),.025f,Wood);if(R()<.6f){mesh.Box(u,y-.36f,o,.035f,.44f,.15f,c);foreach(int q in new[]{2,3})Panel(new(u,o,.035f,.15f),q,0,y-.32f,.06f,.36f,.006f,c.Luminance>.5f?new("2a2320"):new("d8b45a"));}
                    else{mesh.Face(new(u,y-.40f,o-.10f),new(u,y-.40f,o+.10f),new(u,y+.10f,o+.10f),new(u,y+.10f,o-.10f),c,Cloth);mesh.Face(new(u,y-.40f,o+.10f),new(u,y-.40f,o-.10f),new(u,y+.10f,o-.10f),new(u,y+.10f,o+.10f),c,Cloth);}
                }
                if(R()<.35f)for(int k=0;k<2;k++)mesh.Lathe(new((k-.5f)*w*.6f,each-.30f,d/2+.14f),new("b8352a"),Cloth,8,new(.02f,0),new(.06f,.04f),new(.065f,.09f),new(.03f,.14f),new(.01f,.15f));
                break;
            }
            case 3:
            {
                // Small household: one house at the back, a brick wall in front of it and a shed.
                float b=Min(.80f,d*.42f),h=R(.50f,.60f);bool clay=R()<.55f;var wall=clay?Pick([new Color("a8926f"),new("b39c79"),new("9a8566")],.05f):brick;
                var s=new Shell(0,-d/2+b/2,w*.98f,b);Block(s,h,wall,clay?Clay:Brick);Lattices(s,0,.04f,h-.08f,3,paint,true);
                if(clay&&R()<.4f){HipRoof(s,h,.72f,.10f,Pick(Khar,.06f).Darkened(.12f),Thatch);}else Pitched(s,h,b*.52f,.09f,tile,wall);
                mesh.Box(0,-.5f,0,w-.06f,.52f,d-.06f,yard.Lerp(new("a08a68"),.5f),Clay);
                foreach(int q in new[]{-1,1})mesh.Box(q*(w/2-.03f),-.5f,b/2,.055f,.88f,d-b,wall,clay?Clay:Brick);mesh.Box(-.16f,-.5f,d/2-.03f,w-.38f,.88f,.055f,wall,clay?Clay:Brick);Pane(new(w/2-.19f,d/2-.03f,.30f,.05f),0,0,-.04f,.22f,.42f,.0f,2,paint);
                mesh.Box(w/2-.19f,.42f,d/2-.03f,.34f,.05f,.14f,tile);
                if(d>1.7f){var o=new Shell(-w/2+.28f,d*.14f,.46f,d*.30f);Block(o,h*.82f,wall,clay?Clay:Brick);Pitched(o,h*.82f,.22f,.06f,tile.Darkened(.05f),wall,true,false);}Garden(w*.12f,d*.16f);
                break;
            }
            case 4:
            {
                // Wine house: two storeys with a gallery all round, a hipped roof with lifted corners and lanterns.
                float each=.74f;var s=new Shell(0,-.04f,w-.10f,d-.14f);HallBody(s,0,each,Math.Max(3,(int)(w/.5f)),brick,false,paint);Frieze(s,each,.12f,5);
                Slopes(s,new(s.W/2+.24f,s.D/2+.24f),new(s.W/2-.10f,s.D/2-.10f),each+.12f,.18f,.07f,tile,2,.045f);var u=new Shell(0,-.04f,s.W-.20f,s.D-.20f);
                foreach(int side in new[]{0,1,2,3}){var g=new Shell(0,-.04f,s.W,s.D);float len=side<2?g.W:g.D;var a=On(g,side,-len/2,each+.46f,0);var b=On(g,side,len/2,each+.46f,0);mesh.Beam(a,b,.035f,paint);mesh.Beam(a-Vector3.Up*.09f,b-Vector3.Up*.09f,.025f,paint);}
                HallBody(u,each+.26f,each*.86f,Math.Max(3,(int)(w/.5f)),brick,true,paint);Frieze(u,each*1.86f+.26f,.12f,5);TileRoof(u,each*1.86f+.38f,Min(u.W,u.D)*.52f+.12f,.22f,.12f,tile,1,.055f);
                foreach(int q in new[]{-1,1})for(int k=0;k<2;k++)mesh.Lathe(new(q*(w*.18f+k*w*.24f),each-.18f,s.D/2+.16f),new("b8352a"),Cloth,8,new(.02f,0),new(.06f,.04f),new(.065f,.09f),new(.03f,.14f),new(.01f,.15f));
                mesh.Beam(new(w*.44f,0,d/2),new(w*.44f,1.55f,d/2),.04f,Wood);mesh.Face(new(w*.44f,.95f,d/2+.02f),new(w*.44f,.95f,d/2+.36f),new(w*.44f,1.5f,d/2+.30f),new(w*.44f,1.5f,d/2+.02f),new("2f5f8c"),Cloth);mesh.Face(new(w*.44f,.95f,d/2+.36f),new(w*.44f,.95f,d/2+.02f),new(w*.44f,1.5f,d/2+.02f),new(w*.44f,1.5f,d/2+.30f),new("2f5f8c"),Cloth);
                break;
            }
            case 5:
            {
                // Workshop or store: two roofs side by side over one deep room, and an open shed.
                float h=.64f,b=d*.36f;foreach(int k in new[]{0,1}){var s=new Shell(0,-d/2+b*(k+.5f),w,b);Block(s,h,brick);Pitched(s,h,b*.50f,.06f,tile.Darkened(k*.04f),brick);}
                Lattices(new(0,-d/2+b,w,2*b),0,.02f,h-.06f,Math.Max(3,(int)(w/.5f)),paint,true);foreach(int q in new[]{-1,1})mesh.Box(q*(w/2-.03f),-.5f,d*.36f,.055f,.9f,d*.28f,brick,Brick);
                LeanTo(-w*.22f,d/2-.24f,w*.5f,.46f,.44f,.58f,tile,TubeTile);foreach(int q in new[]{-1,1})mesh.Beam(new(-w*.22f+q*w*.22f,-.1f,d/2-.04f),new(-w*.22f+q*w*.22f,.46f,d/2-.04f),.04f,Wood);
                for(int k=0;k<3;k++){float u=w*(.12f+.12f*k);if(R()<.5f)mesh.Lathe(new(u,0,d/2-.24f),new("5a4a3c"),Clay,9,new(.07f,0),new(.11f,.10f),new(.10f,.22f),new(.07f,.26f),new(.01f,.26f));else mesh.Box(u,-.05f,d/2-.24f,.16f,.20f,.18f,Pick(Teak,.06f));}
                break;
            }
            case 6:
            {
                // Seat of a prince, a duke or a ministry: halls one behind the other on the axis, side halls, a guarded gate.
                var roof=wealth>2.5f?Jade.Darkened(.05f):tile;mesh.Box(0,-.6f,0,w-.04f,.63f,d-.04f,yard.Lightened(.05f),Paving);
                foreach(int q in new[]{-1,1}){mesh.Box(q*(w/2-.04f),-.6f,0,.08f,1.14f,d,brick,Brick);mesh.Box(q*(w/2-.04f),.54f,0,.14f,.06f,d,tile);mesh.Box(q*w*.32f,-.6f,d/2-.04f,w*.36f,1.14f,.08f,brick,Brick);mesh.Box(q*w*.32f,.54f,d/2-.04f,w*.36f,.06f,.14f,tile);}mesh.Box(0,-.6f,-d/2+.04f,w,1.14f,.08f,brick,Brick);
                Hall(new(0,d/2-.36f,w*.30f,.46f),.05f,.46f,3,1,roof,false,.045f,brick,true);foreach(int q in new[]{-1,1})mesh.Box(q*w*.19f,-.1f,d/2+.12f,.13f,.34f,.18f,WhiteStone,Masonry);
                int halls=d>5?3:2;for(int k=0;k<halls;k++)
                {
                    float z=Mathf.Lerp(d/2-d*.42f,-d/2+.52f,halls==1?1:k/(halls-1f));var s=new Shell(0,z,w*(k==0?.52f:.46f),.72f);Dais(s with{W=s.W+.24f,D=s.D+.30f},.02f,1,.12f,0,false,w*.16f);Hall(s,.14f,.52f,5,1,roof,false,.055f,brick);
                    foreach(int q in new[]{-1,1}){var o=new Shell(q*(w/2-.40f),z+.62f,.50f,Min(1.5f,d*.24f));Block(o,.54f,brick);Lattices(o,q>0?3:2,.04f,.48f,3,Vermilion,true);Pitched(o,.54f,.32f,.10f,roof,brick,true);}
                }
                foreach(int q in new[]{-1,1}){var p=mesh.World(new(q*w*.20f,0,d*.27f));Plant(R()<.5f?Pine:Cypress,p.X,p.Z,R(1.2f,1.9f));}
                break;
            }
            case 7:
            {
                // Imperial granary: thick walls of large brick, one long roof with vents along the ridge.
                float h=.96f;var s=new Shell(0,0,w,d);Block(s,h,brick.Darkened(.03f));Pitched(s,h,d*.42f,.10f,tile,brick);Pane(s,0,0,-.02f,.34f,.60f,.02f,2,new("6b4a34"));for(int i=0;i<4;i++)Pane(s,0,((i+.5f)/4-.5f)*w*.9f,h-.22f,.14f,.10f,.014f,1,paint);
                for(int i=0;i<Math.Max(2,(int)(w/1.1f));i++){float u=((i+.5f)/Math.Max(2,(int)(w/1.1f))-.5f)*w*.9f;var v=new Shell(u,0,.30f,.30f);mesh.Box(u,h+d*.30f,0,.30f,d*.18f+.16f,.30f,brick.Lightened(.04f),Brick);Pitched(v,h+d*.42f+.14f,.12f,.05f,tile,brick,false,false);}
                break;
            }
            default:
            {
                // Farm on the plain: mud walls round a threshing floor, thatch, stacks of millet straw.
                var mud=Pick([new Color("a8906a"),new("b59c76"),new("98805c")],.05f);var straw=Pick(Khar,.06f);
                var s=new Shell(-.04f*w,-d/2+.36f,w*.80f,.64f);Block(s,.50f,mud,Clay);Lattices(s,0,.04f,.42f,3,Wood,true);if(R()<.6f)HipRoof(s,.50f,.80f,.13f,straw,Thatch);else Pitched(s,.50f,.34f,.09f,tile,mud);
                var o=new Shell(w/2-.32f,.06f*d,.50f,d*.34f);Block(o,.40f,mud.Darkened(.05f),Clay);HipRoof(o,.40f,.78f,.10f,straw.Darkened(.06f),Thatch);
                foreach(int q in new[]{-1,1})mesh.Box(q*(w/2-.04f),-.5f,0,.07f,.80f,d,mud,Clay);mesh.Box(-w*.20f,-.5f,d/2-.04f,w*.56f,.80f,.07f,mud,Clay);
                foreach(var (u,v,r) in new[]{(-.30f,.20f,.22f),(-.10f,.30f,.16f)})mesh.Lathe(new(u*w,-.05f,v*d),straw.Lightened(.08f),Thatch,9,new(r,0),new(r*1.06f,r*1.2f),new(r*.6f,r*2.1f),new(.02f,r*2.6f));
                mesh.Lathe(new(w*.12f,0,d*.24f),new("9a948a"),Masonry,10,new(.16f,0),new(.16f,.08f),new(.01f,.08f));mesh.Beam(new(w*.12f-.13f,.13f,d*.24f),new(w*.12f+.13f,.13f,d*.24f),.10f,new("8a857c"));
                break;
            }
        }
    }
}
