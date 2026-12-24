using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Western Japan about 1600: town houses with latticed fronts under low roofs of boards weighted with stones, tile on the
// richer ones, storehouses in thick white plaster, warrior mansions behind long gatehouses, thatched farms on the plain.
internal sealed partial class Port
{
    private static readonly Color[] Kawara=[new("70767a"),new("7d8283"),new("656b70"),new("888b89"),new("767a79")];
    private static readonly Color[] Shingle=[new("8b8071"),new("7b7163"),new("9a8f7e"),new("6e6558"),new("857660")];
    private static readonly Color[] Cedar=[new("5e4835"),new("6d5540"),new("4c3b2d"),new("7a624a"),new("584a3e")];
    private static readonly Color[] Loam=[new("b18c5e"),new("a48056"),new("bf9d6e"),new("9b7a55"),new("c4a87e")];
    private static readonly Color[] LimePlaster=[new("e4dfd1"),new("dbd4c4"),new("ece8dc")];
    private static readonly Color[] NorenDye=[new("2c4262"),new("35506f"),new("6e2f2a"),new("4a3a2e"),new("d8cfba"),new("3f5a48"),new("8a5a2c")];
    private static readonly Color CharredBoard=new("2f2a27"), StrawBale=new("c2a566"), GoldLeaf=new("d3a13a");

    // Straight gabled roof, y at the wall head. Boards or shingles unless another cover is asked for. Turned, the ridge runs along z.
    private void Gabled(Shell s,float y,float rise,float eave,Color roof,int cover,Color wall,int skin,bool turned=false,float over=.09f,bool weights=false)
    {
        float half=(turned?s.W:s.D)/2,len=(turned?s.D:s.W)/2,run=half+eave,end=len+over,drop=rise*eave/half;
        Vector3 P(float along,float t,float side,float up=0)=>turned?new(s.X+side*run*(1-t),y-drop+(rise+drop)*t+up,s.Z-along):new(s.X+along,y-drop+(rise+drop)*t+up,s.Z+side*run*(1-t));
        const float thick=.05f;var under=Wood.Darkened(.22f);
        foreach(int q in new[]{1,-1})
        {
            mesh.Face(P(-q*end,0,q,thick),P(q*end,0,q,thick),P(q*end,1,q,thick),P(-q*end,1,q,thick),roof,cover);
            mesh.Face(P(-q*end,0,q),P(q*end,0,q),P(q*end,0,q,thick),P(-q*end,0,q,thick),roof.Darkened(.25f));
            mesh.Face(P(q*end,0,q),P(-q*end,0,q),P(-q*end,eave/run,q),P(q*end,eave/run,q),under);
        }
        foreach(int e in new[]{-1,1})
        {
            Vector3 a=P(e*len,eave/run,e),b=P(e*len,eave/run,-e),top=P(e*len,1,0);a.Y=b.Y=y-.02f;mesh.Face(a,b,top,top,wall,skin);
            foreach(int o in new[]{-1,1})mesh.Beam(P(e*(end-.01f),0,o,.01f),P(e*(end-.01f),1,o,.01f),.05f,cover==TubeTile?roof.Darkened(.12f):Wood.Darkened(.10f));
        }
        var ridge=cover==TubeTile?roof.Darkened(.08f):cover==Thatch?roof.Darkened(.2f):Wood;
        if(turned)mesh.Box(s.X,y+rise+thick-.03f,s.Z,.08f,.09f,2*end+.02f,ridge);else mesh.Box(s.X,y+rise+thick-.03f,s.Z,2*end+.02f,.09f,.08f,ridge);
        if(!weights)return;
        // Split bamboo along the slope with river stones on it.
        foreach(int q in new[]{-1,1})foreach(float t in new[]{.20f,.52f,.80f})
        {
            mesh.Beam(P(-end,t,q,thick+.02f),P(end,t,q,thick+.02f),.030f,Khar[0].Darkened(.12f));
            for(float u=-end+R(.06f,.2f);u<end-.05f;u+=R(.24f,.46f)){var p=P(u,t,q,thick);float k=R(.045f,.075f);mesh.Box(p.X,p.Y-.01f,p.Z,k*1.3f,k,k*1.1f,Pick([new("8f8d86"),new("7c7b77"),new("a19c90")],.06f));}
        }
    }
    // Paper screens between posts, some pushed open to a dark room.
    private void Screens(Shell s,int side,float y,float h,int bays,Color wood,float open=.25f)
    {
        float len=side<2?s.W:s.D;
        for(int i=0;i<bays;i++)
        {
            float u=((i+.5f)/bays-.5f)*len,w=len/bays*.86f;if(R()<open){Pane(s,side,u,y+.02f,w,h*.90f,.014f,3,wood);continue;}
            Panel(s,side,u,y+.02f,w,h*.90f,.012f,new Color("ebe4d0").Darkened(R(0,.06f)));Panel(s,side,u,y+.02f,w,h*.24f,.016f,wood);
            foreach(float k in new[]{.46f,.68f})Panel(s,side,u,y+h*k,w,.014f,.018f,wood.Darkened(.1f));for(int k=-1;k<2;k++)Panel(s,side,u+k*w*.27f,y+h*.24f,.014f,h*.68f,.018f,wood.Darkened(.1f));
        }
        for(int i=0;i<=bays;i++){var p=On(s,side,(i/(float)bays-.5f)*(len-.03f),y-.05f,.012f);mesh.Beam(p,p+Vector3.Up*(h+.05f),.045f,wood.Darkened(.12f));}
    }
    // Shop curtain in strips, hung under the eave, with the mark of the house left white in the cloth.
    private void Noren(float x,float y,float z,float w,float h,Color cloth,int strips)
    {
        for(int i=0;i<strips;i++)
        {
            float a=x+((i+.04f)/strips-.5f)*w,b=x+((i+.96f)/strips-.5f)*w,o=R(-.02f,.05f);Vector3 p=new(a,y-h,z+o),q=new(b,y-h,z+o),r=new(b,y,z),t=new(a,y,z);
            mesh.Face(p,q,r,t,cloth,Cloth);mesh.Face(q,p,t,r,cloth.Darkened(.2f),Cloth);
            if(strips<3||i==strips/2){float c=(a+b)/2,k=Min(.045f,(b-a)*.3f);var tone=cloth.Luminance>.5f?new Color("2c4262"):new("e6dfcc");mesh.Face(new(c-k,y-h*.66f,z+o*.6f+.012f),new(c+k,y-h*.66f,z+o*.6f+.012f),new(c+k,y-h*.66f+2*k,z+o*.4f+.012f),new(c-k,y-h*.66f+2*k,z+o*.4f+.012f),tone,Cloth);}
        }
        mesh.Beam(new(x-w/2-.03f,y,z),new(x+w/2+.03f,y,z),.022f,Khar[0]);
    }
    // Straw bales of rice stacked on their sides, broad at the foot.
    private void Bales(float x,float y,float z,int across,int high,bool turned)
    {
        const float r=.085f,l=.27f;
        for(int j=0;j<high;j++)for(int i=0;i<across-j;i++)
        {
            float u=(i-(across-j-1)/2f)*2*r,v=y+r+j*r*1.72f;var tone=StrawBale.Darkened(R(-.05f,.14f));Vector3 a=turned?new(x-l/2,v,z+u):new(x+u,v,z-l/2),b=turned?new(x+l/2,v,z+u):new(x+u,v,z+l/2);
            Drum(a,b,r,tone);foreach(float k in new[]{.22f,.5f,.78f}){var p=a.Lerp(b,k);Drum(p-(b-a)*.018f,p+(b-a)*.018f,r*1.07f,tone.Darkened(.28f),false);}
        }
    }
    private void Drum(Vector3 a,Vector3 b,float r,Color tone,bool ends=true)
    {
        const int n=7;var d=(b-a).Normalized();var u=d.Cross(Vector3.Up).Normalized()*r;var v=u.Cross(d).Normalized()*r;
        Vector3 E(Vector3 c,int i)=>c+u*Cos(Tau*i/n)+v*Sin(Tau*i/n);
        for(int i=0;i<n;i++){mesh.Face(E(a,i+1),E(a,i),E(b,i),E(b,i+1),tone,Thatch);if(!ends)continue;mesh.Face(b,E(b,i+1),E(b,i),E(b,i),tone.Lightened(.10f));mesh.Face(a,E(a,i),E(a,i+1),E(a,i+1),tone.Lightened(.10f));}
    }
    private void Barrel(float x,float y,float z,float r,Color? tone=null){var c=tone??Pick([new("a8855a"),new("8f6f4a"),new("b89566")],.05f);mesh.Lathe(new(x,y,z),c,0,9,new(r*.86f,0),new(r,r*1.1f),new(r*1.04f,r*2.1f),new(r*.92f,r*2.12f),new(.01f,r*2.0f));foreach(float k in new[]{.35f,1.6f})mesh.Ring(new(x,y+r*k,z),r*(.93f+.05f*k),r*(.95f+.05f*k),r*.2f,c.Darkened(.35f),9);}

    // Fireproof store: walls a foot thick, charred boards against the rain, doors like those of a safe.
    private void Storehouse(Shell s,float h,bool turned,Color tile,Color plaster,int front,bool boards=true)
    {
        mesh.Box(s.X,-.7f,s.Z,s.W,h+.7f,s.D,plaster,Plaster);mesh.Box(s.X,-.7f,s.Z,s.W+.08f,.80f,s.D+.08f,new("8f8b82"),Masonry);
        if(boards){mesh.Box(s.X,.10f,s.Z,s.W+.035f,h*.44f,s.D+.035f,CharredBoard.Lightened(R(0,.06f)));for(int side=0;side<4;side++){float len=side<2?s.W:s.D;int n=Math.Max(3,(int)(len/.17f));for(int i=0;i<=n;i++)Panel(s,side,(i/(float)n-.5f)*len,.10f,.022f,h*.44f,.026f,CharredBoard.Lightened(.10f));}}
        Course(s,h-.09f,.09f,.06f,plaster.Lightened(.05f),Plaster);Gabled(s,h,(turned?s.W:s.D)*.32f,.11f,tile,TubeTile,plaster,Plaster,turned,.07f);
        Panel(s,front,0,-.02f,.40f,.62f,.05f,plaster.Lightened(.05f),Plaster);Pane(s,front,0,.02f,.26f,.52f,.058f,2,Cedar[2]);foreach(int q in new[]{-1,1})Panel(s,front,q*.27f,.02f,.13f,.54f,.066f,plaster.Darkened(.05f),Plaster);
        int gable=turned?0:2;foreach(int side in new[]{gable,gable+1}){Panel(s,side,0,h-.02f,.22f,.20f,.03f,plaster.Lightened(.06f),Plaster);Pane(s,side,0,h+.02f,.12f,.12f,.04f,1,plaster);}
        for(int side=0;side<4;side++)if(side/2!=gable/2){float len=side<2?s.W:s.D;int n=(int)(len/1.1f);for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*len*.9f;if(side==front&&Abs(u)<.4f)continue;Pane(s,side,u,h*.66f,.16f,.14f,.02f,1,plaster);}}
    }
    // Wall of clay or plaster under a coping of tile, straight along one side of a lot.
    private void LotWall(float x0,float z0,float x1,float z1,float h,Color wall,Color tile)
    {
        float w=Abs(x1-x0)+.07f,d=Abs(z1-z0)+.07f,x=(x0+x1)/2,z=(z0+z1)/2;bool along=w>d;mesh.Box(x,-.6f,z,w,h+.6f,d,wall,Plaster);mesh.Box(x,-.6f,z,w+.03f,.70f,d+.03f,new("8f8b82"),Masonry);
        Gabled(new(x,z,w,d),h,.06f,.06f,tile,TubeTile,wall,Plaster,!along,.02f);
    }

    private void OsakaHome(int form,float w,float d,float wealth)
    {
        bool tiled=R()<.16f+.62f*wealth;var tile=Pick(Kawara,.08f);var board=Pick(Shingle,.12f);var wood=Pick(Cedar,.10f);var loam=Pick(Loam,.07f);var lime=Pick(LimePlaster,.03f);
        var yard=new Color("a3947a").Darkened(R(0,.12f));
        void Roof(Shell s,float y,float pitch,bool turned=false,bool plain=false){float k=(turned?s.W:s.D)/2*pitch;if(tiled&&!plain)Gabled(s,y,k,.13f,tile,TubeTile,wealth>.4f?lime:loam,Plaster,turned);else Gabled(s,y,k*.86f,.13f,board,Slate,wood,0,turned,.11f,true);}
        // Pent roof over the ground floor.
        void Hood(float z,float y,float len,float deep=.30f){if(tiled)LeanTo(0,z+deep/2,len,deep,y-.10f,y,tile,TubeTile);else LeanTo(0,z+deep/2,len,deep,y-.08f,y,board,Slate);}
        void Block(Shell s,float h,Color c,int layer=Plaster)=>mesh.Box(s.X,-.7f,s.Z,s.W,h+.7f,s.D,c,layer);
        void Frame(Shell s,float y,float h,int side,int bays){float len=side<2?s.W:s.D;for(int i=0;i<=bays;i++)Panel(s,side,(i/(float)bays-.5f)*(len-.05f),y,.045f,h,.012f,wood);foreach(float k in new[]{0f,.94f})Panel(s,side,0,y+h*k,len,.04f,.014f,wood);}
        void Pots(float x,float z,int n){for(int i=0;i<n;i++)if(R()<.5f)Barrel(x+i*.20f,-.02f,z,R(.06f,.085f));else mesh.Lathe(new(x+i*.20f,-.02f,z),Pick([new("6b4a38"),new("7d5a44"),new("4c4038")],.05f),Clay,8,new(.05f,0),new(.09f,.08f),new(.085f,.16f),new(.055f,.20f),new(.065f,.23f),new(.01f,.20f));}
        void Garden(float x,float z,float k=1){var p=mesh.World(new(x,0,z));float a=R();Plant(a<.5f?Pine:a<.75f?Orchard:a<.9f?Elm:Bush,p.X,p.Z,R(.7f,1.25f)*k);}
        // Fixed lattice, a door behind a curtain and plaster between dark posts.
        void Front(Shell s,float h,int bays,int door)
        {
            Frame(s,0,h,0,bays);float b=s.W/bays;
            for(int i=0;i<bays;i++){float u=((i+.5f)/bays-.5f)*s.W;if(i==door){Pane(s,0,u,-.02f,b*.84f,h*.88f,.016f,3,wood);Noren(u,h*.88f,s.Z+s.D/2+.06f,b*.84f,h*.44f,Pick(NorenDye,.05f),2);}else{Panel(s,0,u,.02f,b*.86f,h*.22f,.018f,wood.Lightened(.06f));Pane(s,0,u,h*.24f,b*.84f,h*.64f,.020f,1,wood);}}
        }
        // Low upper floor: a plastered band with narrow slits like the cage of an insect.
        void Loft(Shell s,float y,float h){int n=Math.Max(1,(int)(s.W/.8f));for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*s.W*.92f,b=s.W/n*.62f;Panel(s,0,u,y+h*.24f,b+.05f,h*.52f,.014f,lime.Lightened(.04f),Plaster);int m=Math.Max(3,(int)(b/.075f));for(int k=0;k<m;k++)Panel(s,0,u+((k+.5f)/m-.5f)*b,y+h*.32f,.030f,h*.36f,.020f,new("3a332d"));}}
        void Firewalls(Shell s,float y,float top){foreach(int q in new[]{-1,1}){float x=s.X+q*(s.W/2-.02f),z=s.Z+s.D/2+.10f;mesh.Box(x,y,z,.10f,top-y,.22f,lime,Plaster);Gabled(new(x,z,.10f,.24f),top,.06f,.05f,tile,TubeTile,lime,Plaster,true,.03f);}}
        switch(form)
        {
            case 0:
            {
                // Low town house under boards, the ridge along the street.
                float b=Min(d*.98f,R(1.45f,1.9f)),h=R(.56f,.64f);var s=new Shell(0,d/2-b/2,w,b);Block(s,h,loam);int n=Math.Max(2,(int)(w/.46f));Front(s,h,n,random.Next(n));Frame(s,0,h,1,n);Roof(s,h,.62f);
                Hood(d/2,h*.98f,w,.26f);mesh.Box(R(-.2f,.2f)*w,-.05f,d/2+.12f,w*.34f,.16f,.14f,wood.Lightened(.1f));
                if(d-b>.45f){mesh.Box(0,-.5f,-d/2+(d-b)/2,w-.06f,.51f,d-b,yard,Clay);LotWall(-w/2+.03f,-d/2+.04f,w/2-.03f,-d/2+.04f,.42f,loam,tiled?tile:wood);if(R()<.6f)Garden(R(-.25f,.25f)*w,-d/2+.3f,.8f);}
                break;
            }
            case 1:
            {
                // Merchant's house with a low upper floor; the better ones carry fire walls and tile.
                float b=Min(d*.98f,R(1.6f,2.1f)),g=.58f,h=R(.98f,1.10f);var s=new Shell(0,d/2-b/2,w,b);bool white=R()<.35f+.5f*wealth;Block(s,h,white?lime:loam);int n=Math.Max(2,(int)(w/.46f));Front(s,g,n,random.Next(n));Loft(s,g+.12f,h-g-.10f);
                Frame(s,0,h,1,n);foreach(int side in new[]{2,3})Frame(s,0,h,side,3);Hood(d/2,g+.10f,w);Roof(s,h,.60f);if(tiled&&wealth>.4f&&R()<.6f)Firewalls(s,g+.06f,h+.12f);
                if(d-b>.45f){mesh.Box(0,-.5f,-d/2+(d-b)/2,w-.06f,.51f,d-b,yard,Clay);LotWall(-w/2+.03f,-d/2+.04f,w/2-.03f,-d/2+.04f,.46f,loam,tile);Garden(R(-.25f,.25f)*w,-d/2+.3f,.9f);}
                break;
            }
            case 2:
            {
                // Open shop: shutters folded away, goods on the raised floor and a painted board on the roof.
                float b=Min(d*.98f,R(1.4f,1.9f)),g=.62f;bool up=wealth>.45f&&R()<.6f;float h=up?1.04f:g+.04f;var s=new Shell(0,d/2-b/2,w,b);Block(s,h,up?lime:loam);int n=Math.Max(2,(int)(w/.55f));Frame(s,0,h,1,n);
                for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*w,c=w/n*.86f;Pane(s,0,u,.10f,c,g*.72f,.016f,3,wood);mesh.Box(u,-.1f,d/2+.09f,c,.21f,.20f,wood.Lightened(.12f));
                    int kind=random.Next(4);for(int k=0;k<4;k++){float v=u+(k-1.5f)*c*.23f;if(kind==0)mesh.Box(v,.11f,d/2+.09f,c*.18f,R(.04f,.09f),.13f,Pick(Bolts,.10f),Cloth);else if(kind==1)mesh.Dome(new(v,.11f,d/2+.09f),.045f,.05f,Pick([new("c98a34"),new("8f9a3a"),new("a8402c"),new("d9cfae")],.08f),Cloth,6,2);else if(kind==2)mesh.Lathe(new(v,.11f,d/2+.09f),Pick([new("6b4a38"),new("8a97a0"),new("c9bca0")],.06f),Clay,7,new(.025f,0),new(.045f,.05f),new(.03f,.09f),new(.01f,.08f));else mesh.Box(v,.11f,d/2+.09f,c*.15f,.05f,.15f,Pick(Teak,.08f));}}
                for(int i=0;i<=n;i++){var p=new Vector3((i/(float)n-.5f)*w*.98f,-.1f,d/2+.02f);mesh.Beam(p,p+Vector3.Up*(g+.10f),.05f,wood);}
                Noren(0,g*.98f,d/2+.27f,w*.90f,.15f,Pick(NorenDye,.05f),Math.Max(4,n*2));Hood(d/2,g+.10f,w,.34f);if(up)Loft(s,g+.12f,h-g-.10f);Roof(s,h,.58f);
                if(R()<.7f){float u=R(-.3f,.3f)*w;mesh.Box(u,g+.06f,d/2+.20f,.42f,.24f,.03f,Pick([new("3a2c22"),new("caa45a"),new("6a2f26")],.05f));Panel(new(u,d/2+.20f,.42f,.03f),0,0,g+.10f,.30f,.15f,.006f,new("e0c98a"));}
                if(R()<.6f)Pots(-w*.40f,d/2+.36f,2);if(R()<.3f)Bales(w*.34f,-.04f,d/2+.42f,2,2,true);break;
            }
            case 3:
            {
                // Store behind a board fence, with the yard where the carts turn.
                bool turned=w<d*.9f;float a=Min(w*.86f,turned?1.35f:2.1f),b=Min(d*.72f,turned?2.1f:1.35f);Storehouse(new(0,-d/2+b/2+.06f,a,b),R(.96f,1.16f),turned,tile,lime,0,R()<.7f);mesh.Box(0,-.5f,0,w-.06f,.51f,d-.06f,yard,Clay);
                foreach(int q in new[]{-1,1})mesh.Box(q*w*.33f,-.3f,d/2-.03f,w*.32f,.74f,.05f,wood);if(d-b>.6f){Bales(-w*.25f,.0f,d/2-.32f,3,2,R()<.5f);if(R()<.5f)Pots(w*.12f,d/2-.3f,2);}break;
            }
            case 4:
            {
                // Great house of a wholesaler: two fronts, an inner garden and two stores one behind the other.
                tiled=true;float b=Min(1.85f,d*.45f),h=1.14f;var s=new Shell(0,d/2-b/2,w,b);Block(s,h,lime);int n=Math.Max(3,(int)(w/.48f));Front(s,.62f,n,n/2);Loft(s,.74f,h-.70f);Hood(d/2,.72f,w,.34f);Gabled(s,h,b*.30f,.15f,tile,TubeTile,lime,Plaster);Firewalls(s,.68f,h+.14f);
                mesh.Box(0,-.5f,0,w-.06f,.51f,d-.06f,yard,Clay);foreach(int q in new[]{-1,1})LotWall(q*(w/2-.04f),-d/2+.04f,q*(w/2-.04f),d/2-b,.50f,lime,tile);LotWall(-w/2+.04f,-d/2+.04f,w/2-.04f,-d/2+.04f,.50f,lime,tile);
                float rest=d-b;var living=new Shell(-w*.18f,d/2-b-rest*.24f,w*.56f,rest*.40f);mesh.Box(living.X,-.3f,living.Z,living.W+.16f,.42f,living.D+.16f,wood.Lightened(.1f));mesh.Box(living.X,.1f,living.Z,living.W,.50f,living.D,loam,Plaster);foreach(int side in new[]{1,2})Screens(living,side,.12f,.46f,3,wood);Gabled(living,.60f,living.D*.34f,.14f,tile,TubeTile,lime,Plaster);
                float k=Min(1.3f,rest*.42f);foreach(int q in new[]{-1,1})Storehouse(new(q*w*.24f,-d/2+k/2+.12f,Min(1.5f,w*.42f),k),1.12f,false,tile,lime,0);Garden(w*.30f,d/2-b-rest*.30f,1.1f);Pots(w*.05f,-d/2+k+.42f,3);break;
            }
            case 5:
            {
                // Back-lane tenement: one long roof over four or five rooms, each with a door and a window.
                float b=Min(d*.96f,1.35f),h=.52f;tiled=false;var s=new Shell(0,d/2-b/2,w,b);Block(s,h,R()<.5f?loam:wood.Lightened(.08f),R()<.5f?Plaster:0);int n=Math.Max(3,(int)(w/.62f));Frame(s,0,h,0,n);
                for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*w,c=w/n;Pane(s,0,u-c*.22f,-.02f,c*.36f,h*.86f,.016f,R()<.5f?2:3,wood);Pane(s,0,u+c*.20f,h*.36f,c*.34f,h*.40f,.016f,1,wood);}
                Roof(s,h,.56f,false,true);if(R()<.6f){float y=h+.05f,x=R(-.3f,.3f)*w;foreach(int q in new[]{-1,1})mesh.Beam(new(x+q*.36f,-.1f,d/2+.34f),new(x+q*.36f,y,d/2+.34f),.022f,Khar[0]);mesh.Beam(new(x-.42f,y,d/2+.34f),new(x+.42f,y,d/2+.34f),.018f,Khar[0]);for(int k=0;k<2;k++){var c=Pick(NorenDye,.08f);float a=x-.30f+k*.34f;mesh.Face(new(a,y-.30f,d/2+.36f),new(a+.24f,y-.30f,d/2+.36f),new(a+.24f,y,d/2+.34f),new(a,y,d/2+.34f),c,Cloth);mesh.Face(new(a+.24f,y-.30f,d/2+.36f),new(a,y-.30f,d/2+.36f),new(a,y,d/2+.34f),new(a+.24f,y,d/2+.34f),c,Cloth);}}
                Pots(-w*.42f,d/2+.12f,2);break;
            }
            case 6:
            {
                // Mansion of a lord or of his captain: barracks round the edge, a gate with iron straps, halls joined by galleries.
                bool lord=wealth>2.5f;mesh.Box(0,-.6f,0,w-.04f,.62f,d-.04f,new Color("b5a88e"),Paving);const float t=.62f,h=.66f;
                void Barracks(float x,float z,float l,bool turned,int face){if(l<.5f)return;var s=turned?new Shell(x,z,t,l):new Shell(x,z,l,t);mesh.Box(s.X,-.7f,s.Z,s.W,h+.7f,s.D,lime,Plaster);mesh.Box(s.X,-.7f,s.Z,s.W+.03f,h*.52f+.7f,s.D+.03f,CharredBoard.Lightened(.04f));int n=Math.Max(1,(int)(l/.55f));for(int i=0;i<n;i++)Pane(s,face,((i+.5f)/n-.5f)*l*.94f,h*.60f,.20f,.15f,.020f,1,wood);Gabled(s,h,t*.34f,.10f,tile,TubeTile,lime,Plaster,turned,.05f);}
                float side_=w/2-t/2,gate=lord?1.5f:1.1f,half=(w-gate)/2;foreach(int q in new[]{-1,1}){Barracks(q*(gate/2+half/2),d/2-t/2,half,false,0);Barracks(q*side_,-t/2,d-t-.04f,true,q>0?2:3);}LotWall(-w/2+t,-d/2+.05f,w/2-t,-d/2+.05f,.58f,lime,tile);
                var g=new Shell(0,d/2-t/2,gate,t+.10f);foreach(int q in new[]{-1,1}){mesh.Box(q*(gate/2-.09f),-.3f,g.Z,.18f,h+.52f,g.D,wood);}mesh.Box(0,h-.02f,g.Z,gate,.26f,g.D,wood.Darkened(.1f));Pane(g,0,0,-.04f,gate-.36f,h-.02f,.0f,2,Cedar[2]);for(int k=0;k<3;k++)Panel(g,0,0,.08f+k*.19f,gate-.38f,.03f,.012f,lord?GoldLeaf.Darkened(.1f):new("3a3a3c"));if(lord)foreach(int q in new[]{-1,1})Panel(g,0,q*.26f,h+.03f,.15f,.15f,.012f,GoldLeaf);
                Gabled(new(0,g.Z,gate+.16f,t+.10f),h+.24f,.30f,.17f,tile,TubeTile,lime,Plaster);
                float inner=w-2*t-.5f,back=-d/2+.35f;int halls=d>4.6f?2:1;
                for(int k=0;k<halls;k++){float dd=Min(1.45f,(d-t-1.0f)/halls*.72f),z=back+dd/2+.12f+k*(dd+.42f),ww=inner*(k==0?.92f:.62f),x=k==0?0:-inner*.16f;Reception(new(x,z,ww,dd),0,.52f,lord?3:R()<.5f?3:2);if(k>0){mesh.Box(x+ww*.2f,.0f,z-dd/2-.26f,.46f,.40f,.66f,wood.Lightened(.05f));Gabled(new(x+ww*.2f,z-dd/2-.26f,.46f,.5f),.42f,.16f,.09f,board,Slate,wood,0,true);}}
                if(d>3.4f){float z=d/2-t-.62f;Garden(w*.24f,z,1.3f);Garden(-w*.30f,z,1.1f);Garden(w*.33f,-.1f*d,1.3f);if(lord){mesh.Box(w*.20f,-.2f,0,.9f,.235f,.5f,new("8f8b82"),Masonry);mesh.Box(w*.20f,-.2f,0,.78f,.245f,.40f,new("3f5a50"),Pool);}}break;
            }
            case 7:
            {
                // Rice store of a province on the river: long white halls gable by gable, a stage in front for the lighters.
                int n=Math.Max(1,(int)(w/1.35f));float b=w/n;for(int i=0;i<n;i++)Storehouse(new((i+.5f)*b-w/2,-.18f,b-.10f,d-.42f),1.04f+.02f*(i%2),true,tile,lime,0);for(int i=0;i<n;i++)if(R()<.75f)Bales((i+.5f)*b-w/2+R(-.12f,.12f),-.03f,d/2-.06f,R()<.5f?4:3,R()<.5f?3:2,false);break;
            }
            case 8:
            {
                // Farm: a steep hipped thatch with a comb of bark on the ridge, a byre and sheaves on racks.
                var straw=Pick(Khar,.08f).Darkened(.14f);float b=Min(1.35f,d*.62f),a=Min(w*.84f,2.3f);var s=new Shell(-.05f*w,-d/2+b/2+.12f,a,b);Block(s,.48f,loam);Frame(s,0,.48f,0,4);for(int i=0;i<4;i++)if(i!=2)Pane(s,0,((i+.5f)/4-.5f)*a,.10f,a/4*.74f,.30f,.016f,i==1?3:1,wood);HipRoof(s,.46f,1.28f,.20f,straw,Thatch);
                float comb=.44f+(Min(a,b)/2+.20f)*1.28f;mesh.Box(s.X,comb,s.Z,Max(.4f,a-b*.92f),.10f,.17f,Wood.Darkened(.08f));for(int i=0;i<4;i++){float u=s.X+(i-1.5f)*Max(.3f,a-b)*.30f;mesh.Beam(new(u,comb+.08f,s.Z-.14f),new(u,comb+.18f,s.Z+.02f),.035f,Wood);mesh.Beam(new(u,comb+.08f,s.Z+.14f),new(u,comb+.18f,s.Z-.02f),.035f,Wood);}
                if(d>1.7f){var o=new Shell(w/2-.40f,d*.18f,.62f,.80f);Block(o,.40f,wood.Lightened(.06f),0);tiled=false;Roof(o,.40f,.7f,true,true);float z=d/2-.18f;foreach(int q in new[]{-1,1})mesh.Beam(new(-w*.22f+q*.5f,-.1f,z),new(-w*.22f+q*.5f,.52f,z),.03f,Wood);for(int k=0;k<2;k++)mesh.Box(-w*.22f,.16f+k*.20f,z,1.0f,.15f,.10f,StrawBale.Darkened(R(0,.1f)),Thatch);Garden(-w*.02f,d*.16f,1.15f);}break;
            }
            case 9:
            {
                // Inn or house of pleasure by the water: two open floors with a balcony, reed blinds and paper lanterns.
                float e=.64f;var s=new Shell(0,-.06f,w-.10f,d-.30f);Block(s,e,loam);Front(s,e,Math.Max(3,(int)(w/.5f)),1);Screens(s,1,0,e,3,wood);var under=Wood.Darkened(.2f);var u=new Shell(0,-.06f,s.W-.16f,s.D-.16f);cover=tiled?TubeTile:Slate;Slopes(s,new(s.W/2+.26f,s.D/2+.26f),new(u.W/2,u.D/2),e,.16f,.03f,tiled?tile:board,1,.035f,under);
                mesh.Box(0,e+.16f,-.06f,s.W+.12f,.05f,s.D+.12f,wood);mesh.Box(u.X,e+.18f,u.Z,u.W,e,u.D,lime,Plaster);for(int side=0;side<4;side++)Screens(u,side,e+.20f,e*.90f,side<2?Math.Max(3,(int)(w/.45f)):3,wood,.45f);var rail=new Shell(0,-.06f,s.W+.10f,s.D+.10f);for(int side=0;side<4;side++){float len=side<2?rail.W:rail.D;foreach(float k in new[]{.11f,.20f})mesh.Beam(On(rail,side,-len/2,e+.21f+k,0),On(rail,side,len/2,e+.21f+k,0),.024f,k>.15f?Vermilion:wood);for(int i=0;i<=5;i++){var p=On(rail,side,(i/5f-.5f)*len,e+.20f,0);mesh.Beam(p,p+Vector3.Up*.22f,.022f,wood);}}
                verge=lime;TileRoof(u,2*e+.18f,Min(u.W,u.D)*.42f,.24f,.06f,tiled?tile:board,1,.045f,under);cover=TubeTile;verge=null;for(int i=0;i<4;i++){float x=((i+.5f)/4-.5f)*w*.86f;mesh.Lathe(new(x,e-.14f,d/2+.02f),i%2==0?new("e9dcb8"):new("b8402c"),Cloth,8,new(.03f,0),new(.055f,.03f),new(.058f,.12f),new(.03f,.16f),new(.01f,.165f));}break;
            }
            default:
            {
                // Workshop: a dyer, a cooper, a smith or a timber yard round one low open shed.
                float b=Min(1.2f,d*.52f);tiled=false;var s=new Shell(0,-d/2+b/2,w*.98f,b);Block(s,.60f,loam);int n=Math.Max(2,(int)(w/.6f));for(int i=0;i<n;i++)Pane(s,0,((i+.5f)/n-.5f)*s.W,-.02f,s.W/n*.88f,.52f,.016f,3,wood);Frame(s,0,.60f,0,n);Roof(s,.60f,.62f,false,true);mesh.Box(0,-.5f,0,w-.06f,.50f,d-.06f,yard,Clay);float z0=-d/2+b,z1=d/2;int trade=random.Next(4);
                if(trade==0){for(int k=0;k<3;k++){float z=Mathf.Lerp(z0+.25f,z1-.15f,k/2f);foreach(int q in new[]{-1,1})mesh.Beam(new(q*w*.40f,-.1f,z),new(q*w*.40f,1.05f,z),.03f,Khar[0]);mesh.Beam(new(-w*.42f,1.05f,z),new(w*.42f,1.05f,z),.024f,Khar[0]);for(int i=0;i<5;i++){float x=((i+.5f)/5-.5f)*w*.78f;var c=Pick(NorenDye,.10f);float f=R(.10f,.35f);mesh.Face(new(x-.07f,f,z+.03f),new(x+.07f,f,z+.03f),new(x+.07f,1.04f,z),new(x-.07f,1.04f,z),c,Cloth);mesh.Face(new(x+.07f,f,z+.03f),new(x-.07f,f,z+.03f),new(x-.07f,1.04f,z),new(x+.07f,1.04f,z),c,Cloth);}}}
                else if(trade==1){for(int k=0;k<8;k++)Barrel(R(-.42f,.42f)*w,-.02f,R(z0+.2f,z1-.1f),R(.08f,.17f));}
                else if(trade==2){for(int k=0;k<3;k++){float x=(k-1)*w*.28f;for(int j=0;j<5;j++)mesh.Box(x+R(-.02f,.02f),.0f+j*.055f,(z0+z1)/2+.08f,w*.20f,.045f,(z1-z0)*.74f,Pick([new("b08d60"),new("a07c50"),new("c09f74")],.06f));}for(int k=0;k<5;k++)mesh.Beam(new(w*.44f-.05f*k,-.05f,z0+.12f),new(w*.44f-.05f*k,1.0f,z0+.02f),.035f,Khar[1]);}
                else{mesh.Lathe(new(-w*.22f,0,(z0+z1)/2),Loam[1].Darkened(.2f),Clay,10,new(.26f,0),new(.24f,.22f),new(.13f,.38f),new(.12f,.56f),new(.07f,.56f));Pots(w*.05f,(z0+z1)/2,3);for(int k=0;k<6;k++)mesh.Box(w*R(.1f,.42f),0,z1-R(.1f,.3f),.16f,R(.06f,.16f),.10f,new("3c3a3a"));}
                foreach(int q in new[]{-1,1})mesh.Box(q*(w/2-.03f),-.3f,(z0+z1)/2,.04f,.72f,z1-z0,wood);break;
            }
        }
    }
    // Reception hall on short posts: paper screens on every side, a veranda all round, a hipped and gabled roof of bark.
    private void Reception(Shell s,float y,float h,int form)
    {
        var wood=new Color("86694a");var bark=new Color("6f5d48").Lightened(R(0,.05f));int n=Math.Max(3,(int)(s.W/.5f)),m=Math.Max(2,(int)(s.D/.5f));
        mesh.Box(s.X,y-.3f,s.Z,s.W-.1f,.42f,s.D-.1f,Dark);mesh.Box(s.X,y+.12f,s.Z,s.W+.34f,.045f,s.D+.34f,wood.Lightened(.08f));mesh.Box(s.X,y+.16f,s.Z,s.W,h,s.D,new("e7dfca"),Plaster);for(int side=0;side<4;side++)Screens(s,side,y+.16f,h,side<2?n:m,wood,.12f);
        var rim=new Shell(s.X,s.Z,s.W+.32f,s.D+.32f);for(int side=0;side<4;side++){float len=side<2?rim.W:rim.D;int k=side<2?n:m;for(int i=0;i<=k;i++){var p=On(rim,side,(i/(float)k-.5f)*len,y-.05f,-.02f);mesh.Beam(p,p+Vector3.Up*(h+.16f),.032f,wood);}}
        cover=form==3?Thatch:TubeTile;verge=new("ece6d8");TileRoof(s,y+.16f+h,(Min(s.W,s.D)/2+.36f)*.74f,.36f,.10f,form==3?bark:Pick(Kawara,.05f),1,.055f,wood.Darkened(.25f));cover=TubeTile;verge=null;
    }
}
