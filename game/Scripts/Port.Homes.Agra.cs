using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Houses of Agra: thin brick under lime, footings and brackets of red sandstone, a stone eave over every storey,
// flat roofs on which people sleep in the hot months, and thatch on mud walls at the edge of the town.
internal sealed partial class Port
{
    private static readonly Color[] AgraLime=[new("e0d3bb"),new("d2bf9c"),new("c8a67e"),new("c0916c"),new("e6dcc9"),new("cdae8b"),new("bf9f7d"),new("d6c09c"),new("d3b095"),new("b07d62"),new("dccca9"),new("c4ab88"),new("b9a084"),new("cf9f78")];
    private static readonly Color[] Sikri=[new("9c6450"),new("a87058"),new("8f5a48"),new("b08468"),new("a07560")];
    private static readonly Color[] ThinBrick=[new("a8674a"),new("b4775a"),new("9b5b42"),new("bd8462"),new("ad7050")];
    private static readonly Color[] Khar=[new("a08a5a"),new("8f7a50"),new("b09a68"),new("86744f")];
    private static readonly Color[] MudWall=[new("b0926c"),new("a5855f"),new("bca07a"),new("9c7d5a")];

    // Sloping slabs of stone on brackets that throw shade and rain clear of the wall.
    private void Eave(Shell s,float y,float reach,Color stone,int sides=4,float drop=.10f)
    {
        var t=Vector3.Down*.035f;
        for(int side=0;side<sides;side++)
        {
            float len=side<2?s.W:s.D;
            Vector3 a=On(s,side,-len/2-reach,y-drop,reach),b=On(s,side,len/2+reach,y-drop,reach),c=On(s,side,len/2,y,0),d=On(s,side,-len/2,y,0);
            mesh.Face(a,b,c,d,stone,Masonry);mesh.Face(a+t,b+t,b,a,stone.Darkened(.18f),Masonry);mesh.Face(b+t,a+t,d+t,c+t,stone.Darkened(.45f),Masonry);
            int n=Math.Max(2,(int)(len/.34f));
            for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*len;mesh.Beam(On(s,side,u,y-.24f,.01f),On(s,side,u,y-.075f,reach*.62f),.045f,stone.Darkened(.12f));}
        }
    }
    // Screen of pierced stone in a frame.
    private void Jali(Shell s,int side,float u,float y,float w,float h,Color stone)
    {
        Panel(s,side,u,y,w,h,.010f,new("3a2a20"));
        int n=Math.Max(3,(int)(w/.07f)),m=Math.Max(3,(int)(h/.07f));
        for(int i=0;i<=n;i++)Panel(s,side,u+(i/(float)n-.5f)*(w-.02f),y,.020f,h,.018f,stone);for(int i=0;i<=m;i++)Panel(s,side,u,y+i/(float)m*(h-.02f),w,.020f,.019f,stone);
        Ledge(s,side,u,y-.03f,w+.08f,.035f,.04f,stone.Lightened(.06f));Ledge(s,side,u,y+h,w+.08f,.035f,.05f,stone.Lightened(.06f));
    }
    // Cone or hip of grass over a mud room, thick at the eave.
    private void Chhappar(Shell s,float y,float pitch,Color straw)
    {
        HipRoof(s,y,pitch,.17f,straw,Thatch);HipRoof(s with{W=s.W*.96f,D=s.D*.96f},y+.05f,pitch,.15f,straw.Lightened(.07f),Thatch);
    }

    private void AgraHome(int form,float w,float d,float wealth)
    {
        var lime=Pick(AgraLime,.06f);var red=Pick(Sikri,.05f);var timber=Pick(Teak,.06f);var earth=new Color("b9a688").Darkened(R(0,.14f));var dark=new Color("33241a");var s=new Shell(0,0,w,d);
        void Doorway(Shell o,float u,float b,float h){Panel(o,0,u,-.05f,b+.16f,h+.15f,.012f,red.Lightened(.08f),Masonry);Arch(o,0,u,-.05f,b,h,timber.Darkened(.35f),.028f,red);}
        void Openings(Shell o,int side,int n,float y,float b,float h){float len=side<2?o.W:o.D;for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*len*.92f;if(R()<.14f)continue;if(R()<.28f)Jali(o,side,u,y+.04f,b*1.15f,h*.72f,red.Lightened(.10f));else Arch(o,side,u,y,b,h,dark,.022f,R()<.5f?red.Lightened(.05f):lime.Lightened(.08f));}}
        switch(form)
        {
            case 0:
            {
                // Town house: sandstone to the height of a man, limed storeys above, a stone balcony over the door.
                int floors=wealth>.45f&&R()<.6f?3:2;float each=R(.68f,.76f),h=floors*each+.10f;
                mesh.Box(0,-.8f,0,w,h+.8f,d,lime,Plaster);mesh.Box(0,-.8f,0,w+.05f,1.14f,d+.05f,red,Masonry);
                Doorway(s,-w*.02f,.34f,.60f);foreach(int q in new[]{-1,1})Jali(s,0,q*w*.33f,.42f,.20f,.16f,red.Lightened(.1f));
                int n=w>1.7f?4:3;
                for(int f=1;f<floors;f++)
                {
                    float y=f*each+.06f;Course(s,y-.03f,.045f,.04f,red);Openings(s,1,n,y+.10f,.17f,.42f);Openings(s,2,2,y+.10f,.16f,.40f);Openings(s,3,2,y+.10f,.16f,.40f);
                    if(f==1){Oriel(s,0,0,y+.08f,w*.34f,.50f,.24f,red.Lightened(.06f),R()<.4f?lime:red.Lightened(.12f),true);foreach(int q in new[]{-1,1})Arch(s,0,q*w*.35f,y+.10f,.18f,.42f,dark,.022f,red.Lightened(.05f));}else Openings(s,0,n,y+.10f,.18f,.42f);
                }
                Eave(s,h-.10f,.17f,red.Lightened(.05f),2);Terrace(s,h,lime.Lightened(.03f),Plaster,earth,.20f,wealth>.5f);SuratRoof(s,h,lime,timber,red);
                break;
            }
            case 1:
            {
                // Tall narrow house of a banker, each floor set back for a terrace of its own.
                float each=R(.66f,.72f);int floors=wealth>.3f?4:3;float top=0;float q=R()<.5f?-1:1;
                for(int f=0;f<floors;f++)
                {
                    float shrink=f<2?1:f==2?.72f:.46f;var o=new Shell(0,-(d-d*shrink)/2,w*(f<3?1:.62f),d*shrink);float y=f*each;if(f==3)o=o with{X=q*w*.19f};
                    mesh.Box(o.X,f==0?-.8f:y,o.Z,o.W,each+(f==0?.8f:0),o.D,f%2==0?lime:lime.Lerp(new("efe5d2"),.3f),Plaster);top=y+each;
                    if(f==0){Doorway(o,-w*.18f,.28f,.56f);Pane(o,0,w*.20f,.02f,.42f,.46f,.02f,3,timber);}
                    else{int n=Math.Max(2,(int)(o.W/.42f));Openings(o,0,n,y+.10f,.17f,.40f);Openings(o,1,n,y+.10f,.16f,.38f);Openings(o,2,2,y+.10f,.15f,.36f);Openings(o,3,2,y+.10f,.15f,.36f);Eave(o,y+each-.06f,.13f,red.Lightened(.08f),f==1?1:4,.08f);}
                    if(f==1&&floors>2||f==2&&floors>3){Terrace(o,top,lime,Plaster,earth,.16f);}
                    if(f==floors-1){Terrace(o,top,lime,Plaster,earth,.18f,true);if(wealth>.6f)Chhatri(o.X,top+.02f,o.Z,Min(.62f,o.D*.7f),red.Lightened(.12f),new("e8dfcd"));}
                }
                break;
            }
            case 2:
            {
                // Bazaar house: an arcade of cut stone with shops behind it, lodging and a railed walk above.
                float low=.80f;int up=R()<.55f?2:1;float h=low+up*.66f;const float walk=.34f;int n=Math.Max(2,(int)(w/.52f));
                mesh.Box(0,-.8f,-walk/2,w,h+.8f,d-walk,lime,Plaster);var front=new Shell(0,-walk/2,w,d-walk);
                for(int i=0;i<=n;i++)mesh.Box((i/(float)n-.5f)*(w-.12f),-.5f,d/2-.07f,.12f,.5f+low*.70f,.12f,red.Lightened(.05f),Masonry);
                mesh.Box(0,low*.70f,d/2-.07f,w,.10f,.14f,red.Lightened(.10f),Masonry);mesh.Box(0,low-.14f,d/2-walk/2-.03f,w,.10f,walk+.06f,red,Masonry);
                for(int i=0;i<n;i++)
                {
                    float u=((i+.5f)/n-.5f)*(w-.12f);Pane(front,0,u,.10f,w/n*.72f,.44f,.012f,3,timber);mesh.Box(u,-.05f,d/2-walk*.55f,w/n*.74f,.20f,walk*.6f,timber.Lightened(.1f));
                    for(int k=0;k<3;k++)mesh.Dome(new(u+(k-1)*w/n*.22f,.15f,d/2-walk*.5f),R(.045f,.065f),R(.05f,.09f),Pick(Cottons,.08f),Cloth,7,2);
                    if(R()<.7f){var c=Pick(Cottons,.06f);float a=w/n*.46f,o=d/2+R(.26f,.40f);mesh.Face(new(u-a,low*.52f,o),new(u+a,low*.52f,o),new(u+a,low*.74f,d/2),new(u-a,low*.74f,d/2),c,Cloth);foreach(int q in new[]{-1,1})mesh.Beam(new(u+q*a,-.1f,o-.02f),new(u+q*a,low*.52f,o-.02f),.022f,Wood);}
                }
                for(int f=0;f<up;f++)
                {
                    float y=low+f*.66f;var o=f==0?front:front with{Z=front.Z-.10f,D=front.D-.20f};
                    int m=Math.Max(3,(int)(w/.40f));for(int i=0;i<m;i++)Arch(o,0,((i+.5f)/m-.5f)*w*.94f,y+.03f,.20f,.46f,i%2==0?timber.Darkened(.2f):dark,.02f,red.Lightened(.08f));
                    Openings(front,1,3,y+.12f,.16f,.36f);Openings(front,2,2,y+.12f,.15f,.34f);Openings(front,3,2,y+.12f,.15f,.34f);
                    if(f==0){Rail(0,y,d/2-.05f,w*.98f,red.Lightened(.12f),.16f);Posts(0,d/2-.06f,w*.94f,n+1,y,y+.54f,.045f,red.Lightened(.1f));mesh.Box(0,y+.52f,d/2-walk/2-.02f,w+.04f,.05f,walk+.14f,red.Lightened(.02f),Masonry);}
                }
                Eave(front,h-.06f,.12f,red.Lightened(.06f),2,.07f);Terrace(front,h,lime,Plaster,earth,.18f);SuratRoof(front,h,lime,timber,red);
                break;
            }
            case 3:
            {
                // Mud rooms under grass in a yard fenced with clay.
                var mud=Pick(MudWall,.05f);var straw=Pick(Khar,.06f);float a=w*R(.54f,.68f),b=d*R(.44f,.54f),h=R(.42f,.52f);int q=R()<.5f?-1:1;
                var o=new Shell(q*(w-a)/2*.8f,-d/2+b/2+.04f,a,b);mesh.Box(o.X,-.6f,o.Z,a,h+.6f,b,mud,Clay);Panel(o,0,a*.16f,-.04f,.22f,.40f,.014f,dark);Panel(o,0,-a*.24f,.20f,.10f,.10f,.012f,dark);Chhappar(o,h,R(.62f,.86f),straw);
                if(w>1.2f){var p=new Shell(-q*w*.30f,d*.20f,w*.34f,d*.34f);mesh.Box(p.X,-.6f,p.Z,p.W,.34f+.6f,p.D,mud.Darkened(.05f),Clay);Panel(p,0,0,-.04f,.18f,.30f,.014f,dark);Chhappar(p,.34f,.74f,straw.Darkened(.08f));}
                foreach(int k in new[]{-1,1})mesh.Box(k*(w/2-.04f),-.5f,0,.07f,.74f,d-.05f,mud.Lightened(.04f),Clay);mesh.Box(-w*.27f,-.5f,d/2-.04f,w*.42f,.72f,.07f,mud.Lightened(.04f),Clay);
                mesh.Lathe(new(w*.10f,0,d*.28f),mud.Lightened(.05f),Clay,9,new(.10f,-.1f),new(.12f,.10f),new(.10f,.22f),new(.03f,.27f),new(.01f,.27f));
                break;
            }
            case 4:
            {
                // Haveli: four ranges round a paved court, pavilions on the corners of the roof.
                float t=Min(w,d)*.29f,h=wealth>.4f?1.50f:.86f,hb=h+R(.0f,.62f);bool two=h>1.2f;
                Shell back=new(0,-d/2+t/2,w,t),front=new(0,d/2-t/2,w,t),left=new(-w/2+t/2,0,t,d-2*t),right=new(w/2-t/2,0,t,d-2*t);
                mesh.Box(0,-.8f,back.Z,w,hb+.8f,t,lime,Plaster);mesh.Box(0,-.8f,front.Z,w,h+.8f,t,lime.Lightened(.03f),Plaster);foreach(var o in new[]{left,right})mesh.Box(o.X,-.8f,0,t,h+.8f,o.D,lime.Darkened(.04f),Plaster);
                mesh.Box(0,-.8f,0,w+.05f,1.06f,d+.05f,red,Masonry);mesh.Box(0,-.1f,0,w-2*t,.38f,d-2*t,new("b59a7a"),Paving);mesh.Box(0,.27f,0,.30f,.03f,.30f,new("2f7276"),Pool);
                for(int f=0;f<(two?2:1);f++)
                {
                    float y=f*.72f;foreach(int side in new[]{1,2,3})Openings(side==1?back:side==2?right:left,side,side==1?5:3,y+.34f,.16f,.32f);
                    foreach(int q in new[]{-1,1})for(int k=0;k<2;k++)Arch(front,0,q*w*(.22f+.16f*k),y+.32f,.17f,.36f,dark,.02f,red.Lightened(.05f));
                    int c=Math.Max(3,(int)((w-2*t)/.34f));for(int i=0;i<c;i++){float u=((i+.5f)/c-.5f)*(w-2*t);Arch(back,0,u,y+.29f,(w-2*t)/c*.66f,.40f,dark,.02f,red);Arch(front,1,-u,y+.29f,(w-2*t)/c*.66f,.40f,dark,.02f,red);}
                }
                var gate=new Shell(0,d/2-.10f,w*.26f,.34f);mesh.Box(0,-.8f,gate.Z,gate.W,1.02f+h,gate.D,red.Lightened(.04f),Masonry);Panel(gate,0,0,0,gate.W*.80f,1.0f,.012f,new("e2d6c0"),Masonry);Arch(gate,0,0,-.05f,gate.W*.60f,.86f,timber.Darkened(.3f),.03f,red);if(two)Oriel(gate,0,0,1.02f,gate.W*.8f,.42f,.18f,red.Lightened(.1f),lime,true);
                Eave(back,hb-.06f,.13f,red.Lightened(.06f));Eave(front,h-.06f,.14f,red.Lightened(.06f),2);
                Terrace(back,hb,lime,Plaster,earth,.18f,true);Terrace(front,h,lime,Plaster,earth,.18f,true);Terrace(left,h,lime,Plaster,earth,.12f);Terrace(right,h,lime,Plaster,earth,.12f);
                foreach(int q in new[]{-1,1})Chhatri(q*(w/2-t/2),h+.14f,front.Z,t*.70f,red.Lightened(.12f),R()<.6f?new("e8dfcd"):red.Lightened(.1f));if(R()<.5f)SuratRoof(back,hb,lime,timber,red);
                break;
            }
            case 5:
            {
                // Bare brick with rows of blind arches, a flight of steps up the side to the roof.
                var brick=Pick(ThinBrick,.05f);int floors=R()<.6f?2:1;float each=.70f,h=floors*each+.06f;int n=Math.Max(3,(int)(w/.44f));
                mesh.Box(0,-.8f,0,w,h+.8f,d,brick,Brick);
                for(int f=0;f<floors;f++)
                {
                    for(int side=0;side<4;side++){int m=side<2?n:Math.Max(2,(int)(d/.5f));float len=side<2?w:d;for(int i=0;i<m;i++){float u=((i+.5f)/m-.5f)*len*.94f;bool door=f==0&&side==0&&i==m/2;Arch(s,side,u,f*each+(door?-.05f:.08f),len/m*.62f,door?.58f:.48f,door?timber.Darkened(.3f):R()<.35f?dark:brick.Darkened(.16f),.02f,brick.Lightened(.14f));}}
                    Course(s,(f+1)*each-.05f,.05f,.035f,brick.Lightened(.16f),Brick);
                }
                if(R()<.5f)OuterStair(-w/2-.17f,d*.36f,-1,Min(h,1.0f),brick,Brick);
                Terrace(s,h,brick.Lightened(.05f),Brick,earth,.18f);SuratRoof(s,h,lime,timber,red);
                break;
            }
            case 6:
            {
                // Seat of a great officer: high garden wall, gatehouse, open hall on a terrace and a tower to catch the wind.
                float b=d*.40f,h=1.62f;var hall=new Shell(0,-d/2+b/2,w,b);var wall=lime.Lightened(.05f);
                mesh.Box(0,-.8f,0,w,.98f,d,red,Masonry);mesh.Box(0,.10f,0,w-.1f,.09f,d-.1f,new("a9925f"),Clay);
                mesh.Box(0,.18f,hall.Z-b*.16f,w*.96f,h,b*.68f,wall,Plaster);var rooms=new Shell(0,hall.Z-b*.16f,w*.96f,b*.68f);
                for(int f=0;f<2;f++){Openings(rooms,1,6,.30f+f*.80f,.18f,.44f);Openings(rooms,2,2,.30f+f*.80f,.17f,.42f);Openings(rooms,3,2,.30f+f*.80f,.17f,.42f);for(int i=-2;i<=2;i++)Arch(rooms,0,i*w*.18f,.20f+f*.80f,w*.11f,.58f,dark,.02f,red);}
                float edge=hall.Z+b/2;Posts(0,edge-.06f,w*.90f,7,.18f,.90f,.07f,red.Lightened(.08f));mesh.Box(0,.90f,edge-b*.12f,w*.94f,.08f,b*.32f,red.Lightened(.05f),Masonry);Rail(0,.98f,edge+.02f,w*.92f,red.Lightened(.14f),.16f);
                Eave(rooms,.18f+h-.05f,.18f,red.Lightened(.06f));Terrace(rooms,.18f+h,wall,Plaster,earth,.18f,true);
                foreach(int q in new[]{-1,1})Chhatri(q*w*.40f,.18f+h+.12f,rooms.Z,.62f,red.Lightened(.12f),new("eae2d2"));Baradari(0,.18f+h+.04f,rooms.Z,w*.34f,b*.50f,.52f,3,red.Lightened(.1f),new("e8dfcd"),1);
                float len=d-b;foreach(int q in new[]{-1,1}){mesh.Box(q*(w/2-.06f),0,d/2-len/2,.12f,.80f,len,wall,Plaster);mesh.Box(q*w*.31f,0,d/2-.06f,w*.38f,.80f,.12f,wall,Plaster);Chhatri(q*(w/2-.10f),.78f,d/2-.10f,.44f,red.Lightened(.1f),new("e8dfcd"));}
                var gate=new Shell(0,d/2-.10f,w*.24f,.46f);mesh.Box(0,-.8f,gate.Z,gate.W,2.05f,gate.D,red.Lightened(.05f),Masonry);foreach(int side in new[]{0,1}){Panel(gate,side,0,.05f,gate.W*.80f,1.02f,.012f,new("e6dcc8"),Masonry);Arch(gate,side,0,.05f,gate.W*.58f,.88f,timber.Darkened(.3f),.03f,red);}Crest(gate,0,1.25f,.13f,new("e0d3bc"));Crest(gate,1,1.25f,.13f,new("e0d3bc"));
                mesh.Box(0,.19f,d/2-len*.5f,.30f,.03f,len*.72f,new("cdbda0"),Paving);mesh.Box(0,.21f,d/2-len*.5f,.16f,.025f,len*.68f,new("2f7276"),Pool);
                foreach(int q in new[]{-1,1})foreach(float v in new[]{.24f,.50f,.76f}){var p=mesh.World(new(q*w*.26f,0,d/2-len*v));Plant(R()<.4f?Mango:R()<.5f?Orchard:Cypress,p.X,p.Z,R(1.0f,1.6f));}
                break;
            }
            case 7:
            {
                // Workshops: long low vaults of brick round a yard where cloth and carpets hang to dry.
                var brick=Pick(ThinBrick,.05f);float t=d*.38f,h=.66f;
                foreach(int q in new[]{-1,1}){var o=new Shell(0,q*(d-t)/2,w,t);mesh.Box(0,-.8f,o.Z,w,h+.8f,t,q<0?lime:brick,q<0?Plaster:Brick);int n=Math.Max(3,(int)(w/.42f));for(int i=0;i<n;i++)foreach(int side in new[]{0,1})Arch(o,side,((i+.5f)/n-.5f)*w*.95f,-.03f,w/n*.60f,.50f,dark,.02f,brick.Lightened(.12f));int v=Math.Max(2,(int)(w/.80f));for(int i=0;i<v;i++)Barrel(((i+.5f)/v-.5f)*w,o.Z,h,w/v*.46f,t*.96f,w/v*.30f,new Color("d9c8a8").Darkened(R(0,.1f)),Plaster);}
                for(int k=0;k<2;k++){float x=(k-.5f)*w*.5f;foreach(int q in new[]{-1,1})mesh.Beam(new(x+q*w*.20f,-.1f,0),new(x+q*w*.20f,.66f,0),.026f,Wood);mesh.Beam(new(x-w*.20f,.64f,0),new(x+w*.20f,.64f,0),.014f,Wood);for(int i=0;i<3;i++)mesh.Box(x+(i-1)*w*.13f,.18f,0,w*.11f,.46f,.014f,Pick([new("2c4470"),new("a0352c"),new("d09a3a"),new("e8dfcb"),new("35557e")],.06f),Cloth);}
                break;
            }
            default:
            {
                // Hamlet farm: two or three huts, a grain pit under straw, stacks of dung cakes, bullocks at a trough.
                var mud=Pick(MudWall,.05f);var straw=Pick(Khar,.06f);
                foreach(var (u,v,a,b) in new[]{(-.26f,-.24f,.44f,.36f),(.24f,-.20f,.36f,.44f),(-.28f,.26f,.32f,.28f)}){var o=new Shell(u*w,v*d,a*w,b*d);float h=R(.38f,.48f);mesh.Box(o.X,-.6f,o.Z,o.W,h+.6f,o.D,mud.Darkened(R(0,.08f)),Clay);Panel(o,0,0,-.04f,.20f,.34f,.014f,dark);Chhappar(o,h,R(.66f,.9f),straw.Darkened(R(0,.1f)));}
                foreach(var (u,v,r) in new[]{(.30f,.26f,.20f),(.10f,.36f,.14f)})mesh.Lathe(new(u*w,-.05f,v*d),straw.Lightened(.08f),Thatch,10,new(r,0),new(r*1.08f,r*1.1f),new(r*.7f,r*1.9f),new(.02f,r*2.5f));
                for(int i=0;i<5;i++)mesh.Lathe(new(w*(-.02f+.07f*(i%3)),0,d*(.16f+.05f*(i/3))),new("5e4c36"),Clay,7,new(.05f,0),new(.045f,.05f),new(.02f,.11f),new(.01f,.11f));
                break;
            }
        }
    }

    // Open hall on slender pillars under a stone eave; hip 1 gives it a hipped stone roof, 2 a dome and 0 a terrace.
    private void Baradari(float x,float y,float z,float w,float d,float h,int bays,Color stone,Color cover,int kind)
    {
        int deep=Math.Max(2,(int)Round(bays*d/w));var s=new Shell(x,z,w,d);
        for(int i=0;i<=bays;i++)foreach(int q in new[]{-1,1})Pillar(x+(i/(float)bays-.5f)*(w-.10f),z+q*(d/2-.05f));
        for(int i=1;i<deep;i++)foreach(int q in new[]{-1,1})Pillar(x+q*(w/2-.05f),z+(i/(float)deep-.5f)*(d-.10f));
        void Pillar(float u,float v){mesh.Beam(new(u,y,v),new(u,y+h,v),.055f,stone);mesh.Box(u,y+h*.82f,v,.13f,h*.07f,.13f,stone.Lightened(.05f),Masonry);mesh.Box(u,y,v,.10f,.05f,.10f,stone.Darkened(.05f),Masonry);}
        mesh.Box(x,y+h*.90f,z,w,h*.10f+.02f,d,stone,Masonry);Eave(s,y+h+.02f,.14f,stone.Lightened(.05f),4,.08f);
        if(kind==1)HipRoof(s,y+h+.02f,.62f,-.03f,cover,Masonry);
        else if(kind==2){mesh.Box(x,y+h,z,w,.07f,d,stone,Masonry);Onion(new(x,y+h+.05f,z),Min(w,d)*.34f,cover,stone,14);}
        else Terrace(s,y+h+.02f,stone.Lightened(.04f),Masonry,cover,.09f);
    }
}
