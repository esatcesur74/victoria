using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Houses of the Straits around 1600: timber and plaited palm on posts under steep roofs of attap, tiled town houses of the
// merchants of Upeh with their verandas, the whitewashed shops of the Chinese, and fishermen's huts standing in the tide.
internal sealed partial class Port
{
    private static readonly Color[] Attap=[new("94815f"),new("877555"),new("a08c68"),new("796950"),new("918270"),new("857967")];
    private static readonly Color[] Mat=[new("b99a66"),new("a88a5a"),new("c7ab78"),new("9c7f55"),new("ae9268")];
    private static readonly Color[] Merbau=[new("6e4a32"),new("7d583b"),new("5c4130"),new("8a6546"),new("6a5644")];
    private static readonly Color[] StraitsTile=[new("a65f42"),new("b36c4b"),new("96573e"),new("bd7a57"),new("a87055"),new("8a5a45")];
    private static readonly Color[] Chunam=[new("e6dfce"),new("dcd2bc"),new("ebe5d8"),new("d8c7a4"),new("cfd6cf"),new("dbb98e")];
    private static readonly Color[] ShutterPaint=[new("4d6a55"),new("6b3a2c"),new("45606a"),new("7a5a3a"),new("5b6a48")];

    // Steep palm roof with layered eaves; the boards of the gable cross above the ridge like horns.
    private void AttapRoof(Shell s,float y,float pitch,float eave,Color palm,Color wall,bool turned,bool horns)
    {
        float half=(turned?s.W:s.D)/2,rise=half*pitch,end=(turned?s.D:s.W)/2+.14f;Gabled(s,y,rise,eave,palm,Thatch,wall,Thatch,turned,.14f);
        // Courses of palm leaf show as shadow lines.
        foreach(int q in new[]{-1,1})foreach(float t in new[]{.18f,.40f,.62f,.82f}){float run=(half+eave)*(1-t),up=y-rise*eave/half+(rise+rise*eave/half)*t+.062f;mesh.Beam(turned?new(s.X+q*run,up,s.Z-end):new(s.X-end,up,s.Z+q*run),turned?new(s.X+q*run,up,s.Z+end):new(s.X+end,up,s.Z+q*run),.026f,palm.Darkened(.13f));}
        if(!horns)return;
        foreach(int e in new[]{-1,1})foreach(int q in new[]{-1,1}){Vector3 P(float t)=>turned?new(s.X+q*(half+eave)*(1-t),y-rise*eave/half+(rise+rise*eave/half)*t+.06f,s.Z+e*end):new(s.X+e*end,y-rise*eave/half+(rise+rise*eave/half)*t+.06f,s.Z+q*(half+eave)*(1-t));mesh.Beam(P(0),P(1.16f),.055f,Merbau[0]);}
    }
    private void Posts(Shell s,float y,float foot,Color wood,float gap=.62f)
    {
        int n=Math.Max(1,(int)Round(s.W/gap)),m=Math.Max(1,(int)Round(s.D/gap));
        for(int i=0;i<=n;i++)for(int j=0;j<=m;j++){float x=s.X+(i/(float)n-.5f)*(s.W-.08f),z=s.Z+(j/(float)m-.5f)*(s.D-.08f);mesh.Beam(new(x,foot,z),new(x,y,z),.065f,wood);if(foot>-.6f)mesh.Box(x,-.10f,z,.13f,.14f,.13f,new("a09a8c"));}
        mesh.Box(s.X,y-.05f,s.Z,s.W+.06f,.07f,s.D+.06f,wood.Lightened(.10f));
    }
    // Panels of plaited palm between posts, with openings under a propped shutter.
    private void Woven(Shell s,float y,float h,Color mat,Color wood,int door)
    {
        mesh.Box(s.X,y,s.Z,s.W,h,s.D,mat,Thatch);
        for(int side=0;side<4;side++)
        {
            float len=side<2?s.W:s.D;int n=Math.Max(2,(int)Round(len/.52f));
            for(int i=0;i<=n;i++)Panel(s,side,(i/(float)n-.5f)*(len-.05f),y,.045f,h,.016f,wood);foreach(float k in new[]{0f,.42f,.95f})Panel(s,side,0,y+h*k,len,.035f,.018f,wood);
            for(int i=0;i<n;i++)
            {
                float u=((i+.5f)/n-.5f)*len,b=len/n;if(side==door&&i==n/2){Panel(s,side,u,y,b*.72f,h*.84f,.014f,Dark);continue;}if(R()>.52f)continue;
                Panel(s,side,u,y+h*.44f,b*.70f,h*.40f,.014f,Dark);Vector3 a=On(s,side,u-b*.36f,y+h*.86f,.02f),c=On(s,side,u+b*.36f,y+h*.86f,.02f),d=On(s,side,u+b*.36f,y+h*.60f,.20f),e=On(s,side,u-b*.36f,y+h*.60f,.20f);mesh.Face(e,d,c,a,mat.Lightened(.05f),Thatch);mesh.Face(d,e,a,c,mat.Darkened(.25f),Thatch);
            }
        }
    }
    private void Ladder(float x,float z,float y,float deep,Color wood){foreach(int q in new[]{-1,1})mesh.Beam(new(x+q*.15f,-.08f,z+deep),new(x+q*.15f,y,z),.045f,wood);int n=Math.Max(2,(int)(y/.09f));for(int i=1;i<=n;i++){float t=i/(float)n;mesh.Box(x,y*t-.05f,z+deep*(1-t),.32f,.03f,.10f,wood.Lightened(.12f));}}
    private void Rails(Shell s,float y,float h,Color wood,params int[] sides){foreach(int side in sides){float len=side<2?s.W:s.D;mesh.Beam(On(s,side,-len/2,y+h,-.02f),On(s,side,len/2,y+h,-.02f),.032f,wood);int n=Math.Max(3,(int)(len/.11f));for(int i=0;i<=n;i++){var p=On(s,side,(i/(float)n-.5f)*len,y,-.02f);mesh.Beam(p,p+Vector3.Up*h,.018f,wood.Lightened(.10f));}}}
    private void Jars(float x,float z,int n){for(int i=0;i<n;i++)mesh.Lathe(new(x+i*.19f,-.03f,z+R(-.05f,.05f)),Pick([new("5a4032"),new("8a4f34"),new("6f5a40"),new("47564e")],.06f),Clay,9,new(.05f,0),new(.095f,.10f),new(.085f,.19f),new(.045f,.24f),new(.06f,.27f),new(.01f,.25f));}
    private void Greens(float x,float z,float k=1){var p=mesh.World(new(x,0,z));float a=R();Plant(a<.46f?Banana:a<.70f?Palm:a<.82f?Mango:Bush,p.X,p.Z,(a is >=.46f and <.70f?R(1.7f,2.7f):R(.7f,1.2f))*k);}
    // Low hipped or gabled roof of rounded tile with a white ridge, as the Portuguese taught and the Chinese laid.
    private void StraitsRoof(Shell s,float y,float pitch,Color tile,Color wall,bool hip,bool turned=false)
    {
        if(hip){HipRoof(s,y,pitch,.17f,tile);return;}GableRoof(s,y,pitch,.17f,tile,wall,Plaster,turned,verge:.10f);float half=(turned?s.W:s.D)/2,len=(turned?s.D:s.W)+.16f,top=y+half*pitch;if(turned)mesh.Box(s.X,top-.01f,s.Z,.09f,.07f,len,Chunam[0],Plaster);else mesh.Box(s.X,top-.01f,s.Z,len,.07f,.09f,Chunam[0],Plaster);
    }

    private void MalayHome(int form,float w,float d,float rich)
    {
        var palm=Pick(Attap,.10f);var mat=Pick(Mat,.08f);var wood=Pick(Merbau,.08f);var tile=Pick(StraitsTile,.10f);var white=Pick(Chunam,.03f);var paint=Pick(ShutterPaint,.06f);var earth=new Color("a5764f").Darkened(R(0,.10f));
        void Louvres(Shell s,int side,float y,float h,int n,int door=-1){float len=side<2?s.W:s.D;for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*len,b=len/n;if(i==door){Panel(s,side,u,y-.02f,b*.66f,h*1.02f,.012f,Dark);foreach(int q in new[]{-1,1})Panel(s,side,u+q*b*.40f,y,b*.16f,h*.98f,.03f,paint);continue;}Pane(s,side,u,y+h*.20f,b*.50f,h*.62f,.016f,1,paint);if(R()<.4f)foreach(int q in new[]{-1,1})Panel(s,side,u+q*b*.36f,y+h*.20f,b*.17f,h*.62f,.026f,paint);}}
        void Veranda(float z,float len,float deep,float h,float floor,bool tiled){int n=Math.Max(2,(int)Round(len/.62f));mesh.Box(0,-.5f,z+deep/2,len,.5f+floor,deep,new("b39a7c"),Masonry);for(int i=0;i<=n;i++){float x=(i/(float)n-.5f)*(len-.10f);mesh.Beam(new(x,floor,z+deep-.05f),new(x,h-.06f,z+deep-.05f),.07f,wood);}mesh.Beam(new(-len/2,h-.05f,z+deep-.05f),new(len/2,h-.05f,z+deep-.05f),.07f,wood);LeanTo(0,z+deep/2+.04f,len+.04f,deep+.14f,h-.04f,h+.20f,tiled?tile:palm,tiled?Tile:Thatch);}
        switch(form)
        {
            case 0:
            {
                // Common house: one room of plaited palm a man's half height above the ground, a porch and a ladder.
                bool turned=R()<.45f;float a=Min(w*.92f,R(1.05f,1.5f)),b=Min(d*.70f,R(1.0f,1.35f)),y=R(.26f,.40f),h=R(.46f,.54f),z=-d/2+b/2+.08f;var s=new Shell(0,z,a,b);Posts(s,y,-.7f,wood);Woven(s,y,h,mat,wood,0);AttapRoof(s,y+h,R(.95f,1.2f),.20f,palm,mat.Darkened(.06f),turned,R()<.6f);
                float p=Min(.42f,d/2-(z+b/2)-.08f);if(p>.2f){var porch=new Shell(-a*.18f,z+b/2+p/2,a*.60f,p);Posts(porch,y-.03f,-.7f,wood,.5f);Rails(porch,y,.16f,wood,2);foreach(int q in new[]{-1,1})mesh.Beam(new(porch.X+q*(porch.W/2-.04f),y,porch.Z+p/2-.03f),new(porch.X+q*(porch.W/2-.04f),y+h*.86f,porch.Z+p/2-.03f),.045f,wood);LeanTo(porch.X,porch.Z,porch.W+.12f,p+.16f,y+h*.80f,y+h*1.06f,palm,Thatch);Ladder(porch.X+porch.W*.18f,porch.Z+p/2,y,.26f,wood);}else Ladder(0,z+b/2,y,.24f,wood);
                if(R()<.6f)Jars(a*.30f,z+b/2+.14f,2);if(R()<.8f)Greens(w*.40f,d*.36f,.9f);if(R()<.35f)Greens(-w*.40f,d*.34f,.9f);break;
            }
            case 1:
            {
                // House of a man of standing: the mother house, a long veranda under its own roof and the kitchen behind.
                float y=.46f,h=.62f,a=Min(w*.86f,2.5f),b=Min(d*.46f,1.35f);var s=new Shell(-w*.03f,-d*.06f,a,b);Posts(s,y,-.8f,wood);Woven(s,y,h,mat,wood,0);AttapRoof(s,y+h,1.18f,.24f,palm,mat,false,true);
                float p=Min(.62f,d*.24f);var front=new Shell(s.X,s.Z+b/2+p/2,a,p);Posts(front,y-.07f,-.8f,wood);Rails(front,y,.20f,wood,0,2,3);for(int i=0;i<=4;i++){float x=front.X+(i/4f-.5f)*(a-.08f);mesh.Beam(new(x,y,front.Z+p/2-.03f),new(x,y+h*.74f,front.Z+p/2-.03f),.05f,wood);}LeanTo(front.X,front.Z+.02f,a+.26f,p+.24f,y+h*.66f,y+h*1.0f,palm.Lightened(.04f),Thatch);
                float k=Min(.95f,d*.26f);var cook=new Shell(s.X+a*.16f,s.Z-b/2-k/2,a*.55f,k);Posts(cook,y-.12f,-.8f,wood);Woven(cook,y-.10f,h*.74f,mat.Darkened(.08f),wood,3);AttapRoof(cook,y-.10f+h*.74f,.95f,.15f,palm.Darkened(.08f),mat,true,false);
                foreach(float u in new[]{-.28f}){for(int i=0;i<5;i++)mesh.Box(front.X+u*a,-.3f,front.Z+p/2+.06f+i*.10f,.52f,.3f+y-.08f-i*.085f,.11f,new("c2b49a"),Masonry);}Jars(front.X+a*.24f,front.Z+p/2+.2f,3);
                Greens(w*.44f,d*.34f);Greens(-w*.44f,-d*.36f,1.1f);if(R()<.7f)Greens(w*.42f,-d*.36f,1.1f);break;
            }
            case 2:
            {
                // Tiled town house of the merchants of Upeh: whitewashed below, timber above, a veranda to the street.
                float p=Min(.42f,d*.22f),b=d-p-.04f,g=.70f,h=g+R(.56f,.64f);var s=new Shell(0,d/2-p-b/2,w,b);mesh.Box(0,-.8f,s.Z,w,.8f+g,b,white,Plaster);mesh.Box(0,g,s.Z,w,h-g,b,wood.Lightened(.10f));int n=Math.Max(2,(int)Round(w/.50f));Louvres(s,0,.10f,.50f,n,n/2);var up=s with{D=b};Louvres(up,0,g+.02f,h-g-.04f,n);Louvres(up,1,g+.02f,h-g-.04f,n);Course(s,g-.03f,.06f,.03f,wood);
                Veranda(s.Z+b/2,w,p,g+.02f,.10f,true);StraitsRoof(s,h,R(.62f,.78f),tile,white,false);if(R()<.5f)Stall(Min(.7f,w*.5f),.30f,.40f,.46f,Bolts);break;
            }
            case 3:
            {
                // House of a Keling merchant: two whitewashed floors round a small court, a raised seat by the door, painted posts.
                float p=.40f,b=d-p-.04f,g=.76f,h=1.42f;var s=new Shell(0,d/2-p-b/2,w,b);mesh.Box(0,-.8f,s.Z,w,.8f+h,b,white,Plaster);mesh.Box(0,-.8f,s.Z,w+.05f,.90f,b+.05f,new("8c4f36"),Masonry);int n=Math.Max(3,(int)Round(w/.52f));Louvres(s,0,.12f,.54f,n,n/2);for(int side=0;side<4;side++)Louvres(s,side,g+.06f,.46f,side<2?n:Math.Max(2,(int)(b/.7f)));Course(s,g,.05f,.035f,paint);
                Veranda(s.Z+b/2,w,p,g,.14f,true);StraitsRoof(s,h,.62f,tile,white,true);if(w>1.7f&&b>1.6f){mesh.Box(0,h+.10f,s.Z,.70f,.52f,.60f,white.Darkened(.05f),Plaster);mesh.Box(0,h+.605f,s.Z,.52f,.02f,.42f,Dark);}Jars(w*.30f,d/2-.06f,2);break;
            }
            case 4:
            {
                // Chinese shop: narrow and deep, grey tile, a ridge that rises at both ends, red paper by the door.
                float b=Min(d*.98f,R(1.7f,2.3f)),g=.66f;bool two=rich>.25f||R()<.4f;float h=two?1.22f:g+.10f;var s=new Shell(0,d/2-b/2-.14f,w,b);var grey=Pick(Kawara,.06f).Lerp(new("8d6f5c"),R(.1f,.5f));mesh.Box(0,-.7f,s.Z,w,.7f+h,b,white,Plaster);int n=Math.Max(2,(int)Round(w/.48f));Louvres(s,0,.04f,.52f,n,n/2);foreach(int q in new[]{-1,1})Panel(s,0,q*w*.17f,.18f,.07f,.34f,.028f,new("a62f26"));
                Panel(s,0,0,g-.09f,w*.62f,.12f,.03f,new("7a2620"));Panel(s,0,0,g-.07f,w*.50f,.08f,.036f,GoldLeaf);LeanTo(0,s.Z+b/2+.12f,w,.28f,g+.02f,g+.14f,grey,TubeTile);if(two)Louvres(s,0,g+.14f,h-g-.16f,n);
                float rise=b*.26f;Gabled(s,h,rise,.10f,grey,TubeTile,white,Plaster,false,.02f);foreach(int e in new[]{-1,1}){float top=h+rise+.05f;mesh.Beam(new(e*w*.20f,top,s.Z),new(e*w*.44f,top+.03f,s.Z),.09f,Chunam[2]);mesh.Beam(new(e*w*.42f,top+.02f,s.Z),new(e*w*.52f,top+.17f,s.Z),.07f,Chunam[2]);mesh.Box(e*(w/2-.03f),h-.05f,s.Z,.09f,.10f,b+.06f,white,Plaster);}
                foreach(int q in new[]{-1,1})mesh.Lathe(new(q*w*.30f,g-.22f,s.Z+b/2+.16f),new("c0392b"),Cloth,8,new(.02f,0),new(.06f,.03f),new(.065f,.10f),new(.02f,.14f));if(R()<.5f)Jars(-w*.36f,d/2-.02f,2);else if(R()<.5f)for(int i=0;i<3;i++)Barrel(w*.20f+i*.16f,-.03f,d/2-.02f,.07f);break;
            }
            case 5:
            {
                // Hut of a fisherman: poles, palm to the ground on the weather side, nets and fish drying in front.
                float a=Min(w*.94f,1.25f),b=Min(d*.72f,1.05f),y=.16f,h=.34f;var s=new Shell(0,-d/2+b/2+.06f,a,b);Posts(s,y,-.6f,wood,.6f);Woven(s,y,h,mat.Darkened(.10f),wood,0);AttapRoof(s,y+h,1.15f,.20f,palm.Darkened(.06f),mat.Darkened(.1f),true,false);
                float z=d/2-.10f;foreach(int q in new[]{-1,1})mesh.Beam(new(q*a*.40f,-.1f,z),new(q*a*.40f,.42f,z),.03f,wood);mesh.Beam(new(-a*.44f,.42f,z),new(a*.44f,.42f,z),.026f,wood);for(int i=0;i<7;i++){float x=((i+.5f)/7-.5f)*a*.80f,l=R(.10f,.24f);var c=Pick([new("9a9484"),new("7f8a8a"),new("b0a184")],.08f);mesh.Face(new(x-.04f,.42f-l,z+.02f),new(x+.04f,.42f-l,z+.02f),new(x+.04f,.41f,z),new(x-.04f,.41f,z),c,Cloth);mesh.Face(new(x+.04f,.42f-l,z+.02f),new(x-.04f,.42f-l,z+.02f),new(x-.04f,.41f,z),new(x+.04f,.41f,z),c,Cloth);}
                if(R()<.5f)Greens(w*.46f,-d*.40f,1.05f);break;
            }
            case 6:
            {
                // Garden house of a rich settler or of the headman: walls round fruit trees, a tiled house with galleries on every side.
                mesh.Box(0,-.6f,0,w-.05f,.62f,d-.05f,earth,Paving);var coping=tile.Darkened(.05f);foreach(int q in new[]{-1,1}){LotWall(q*(w/2-.05f),-d/2+.05f,q*(w/2-.05f),d/2-.05f,.44f,white,coping);LotWall(q*.42f,d/2-.05f,q*(w/2-.05f),d/2-.05f,.44f,white,coping);mesh.Box(q*.36f,-.3f,d/2-.05f,.16f,1.08f,.18f,white,Plaster);}LotWall(-w/2+.05f,-d/2+.05f,w/2-.05f,-d/2+.05f,.44f,white,coping);mesh.Box(0,.74f,d/2-.05f,.98f,.10f,.24f,tile,Tile);
                float a=Min(w*.62f,2.7f),b=Min(d*.44f,1.7f),z=-d*.16f,g=.72f,h=1.40f;var s=new Shell(0,z,a,b);mesh.Box(0,-.5f,z,a+.86f,.62f,b+.86f,new("b9a68a"),Masonry);mesh.Box(0,0,z,a,h,b,white,Plaster);for(int side=0;side<4;side++){int n=side<2?5:3;Louvres(s,side,.16f,.48f,n,side==0?2:-1);Louvres(s,side,g+.12f,.44f,n);}
                var ring=new Shell(0,z,a+.80f,b+.80f);for(int side=0;side<4;side++){float len=side<2?ring.W:ring.D;int n=side<2?6:4;for(int i=0;i<=n;i++){var p=On(ring,side,(i/(float)n-.5f)*(len-.06f),.12f,-.03f);mesh.Beam(p,p+Vector3.Up*(g-.08f),.065f,white);}}Slopes(s,new(ring.W/2+.12f,ring.D/2+.12f),new(a/2,b/2),g-.02f,.22f,.0f,tile,1,.05f,wood);cover=TubeTile;HipRoof(s,h,.72f,.22f,tile);
                var k=new Shell(-w*.30f,-d/2+.52f,Min(1.5f,w*.36f),.72f);mesh.Box(k.X,-.2f,k.Z,k.W,.76f,k.D,white.Darkened(.06f),Plaster);StraitsRoof(k,.56f,.7f,tile,white,false);for(int i=0;i<5;i++)Greens(R(-.40f,.40f)*w,d*R(.18f,.36f),1.1f);Greens(w*.38f,-d*.38f,1.3f);break;
            }
            case 7:
            {
                // Godown: thick walls of laterite and lime against fire, small barred lights and a tiled roof.
                int n=Math.Max(1,(int)Round(w/1.5f));float b=w/n;for(int i=0;i<n;i++){var s=new Shell((i+.5f)*b-w/2,-.10f,b-.04f,d-.24f);float h=.96f+.05f*(i%2);mesh.Box(s.X,-.8f,s.Z,s.W,.8f+h,s.D,white.Darkened(.05f),Plaster);mesh.Box(s.X,-.8f,s.Z,s.W+.07f,.98f,s.D+.07f,Laterite[0],Rubble);Arch(s,0,0,-.02f,.46f,.62f,new("4a3426"),.04f,Lioz);for(int side=1;side<4;side++)for(int k=-1;k<2;k+=2)Panel(s,side,k*(side<2?s.W:s.D)*.24f,h*.62f,.16f,.13f,.02f,Dark);StraitsRoof(s,h,.66f,Pick(StraitsTile,.10f),white,false,true);}
                for(int i=0;i<n*2;i++)Cask(R(-.44f,.44f)*w,d/2-.02f,.8f,R()<.4f);break;
            }
            case 8:
            {
                // Fruit farm out in the woods: house, rice barn on its own posts, bananas, coconuts and betel palms.
                MalayHome(0,Min(w*.62f,1.6f),Min(d*.70f,1.8f),0);var barn=new Shell(w*.36f,-d*.30f,.62f,.72f);Posts(barn,.38f,-.7f,wood,.6f);var foot=new Shell(barn.X,barn.Z,.62f,.72f);mesh.Box(foot.X,.38f,foot.Z,foot.W,.40f,foot.D,mat,Thatch);AttapRoof(foot,.78f,1.2f,.16f,palm,mat,true,true);
                for(int i=0;i<4;i++)Greens(R(-.5f,.5f)*w,(R()<.5f?-1:1)*d*R(.36f,.52f),1.15f);if(R()<.5f)for(int i=0;i<5;i++)mesh.Box(-w*.40f+i*.10f,-.05f,d*.30f,.03f,.34f,.03f,wood);break;
            }
            default:
            {
                // House over the mud of the river: long posts, a landing of split palm and a boat made fast below.
                float y=.62f,h=.44f,a=Min(w*.96f,1.35f),b=Min(d*.62f,1.15f);var deck=new Shell(0,0,w,d);Posts(deck,y,-2.0f,wood,.55f);var s=new Shell(0,-d/2+b/2+.08f,a,b);Woven(s,y,h,mat,wood,0);AttapRoof(s,y+h,1.05f,.18f,palm,mat,R()<.5f,false);Rails(deck,y,.18f,wood,2,3);Ladder(w*.22f,d/2,y,.34f,wood);if(R()<.6f){float z=d/2-.10f;foreach(int q in new[]{-1,1})mesh.Beam(new(q*a*.40f,y,z),new(q*a*.40f,y+.46f,z),.026f,wood);mesh.Beam(new(-a*.42f,y+.46f,z),new(a*.42f,y+.46f,z),.02f,wood);for(int i=0;i<3;i++){float x=(i-1)*a*.24f;var c=Pick(Bolts,.08f);mesh.Face(new(x-.10f,y+.12f,z+.01f),new(x+.10f,y+.12f,z+.01f),new(x+.10f,y+.46f,z),new(x-.10f,y+.46f,z),c,Cloth);mesh.Face(new(x+.10f,y+.12f,z+.01f),new(x-.10f,y+.12f,z+.01f),new(x-.10f,y+.46f,z),new(x+.10f,y+.46f,z),c,Cloth);}}break;
            }
        }
    }
}
