using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Houses of Lisbon before the earthquake: narrow limewashed fronts of three to five storeys with frames of pale limestone,
// lattice balconies, low roofs of rounded tile with a turned-up eave, and in the old quarters upper floors on brackets.
internal sealed partial class Port
{
    private static readonly Color[] Lime=[new("e0d7c5"),new("dccfb7"),new("e6decf"),new("d9c9aa"),new("d6bd90"),new("d2ab76"),new("dccdb4"),new("cf9878"),new("cbba9c"),new("e0d3bb"),new("c98f6c"),new("d9c39e"),new("ccb288"),new("c9a08c")];
    private static readonly Color[] BarrelTile=[new("b0694a"),new("a55f42"),new("bc7a58"),new("9a5a40"),new("c08a68"),new("b57150"),new("8f5a44"),new("ab7a5c"),new("c39877"),new("a06a50"),new("8a6350")];
    private static readonly Color[] LatticeWood=[new("6b4a34"),new("5a4a38"),new("7d5c40"),new("4d5a48"),new("5f6a58"),new("834f38")];
    private static readonly Color Lioz=new("cbc0a9"),LiozOld=new("bfb39b");

    // Low roof of rounded tile over a cornice of two tile courses.
    private void LisbonRoof(Shell s,float y,Color roof,bool gable=false,bool turned=false,float pitch=.42f)
    {
        mesh.Box(s.X,y-.05f,s.Z,s.W+.09f,.05f,s.D+.09f,Lioz);
        if(gable)GableRoof(s,y,pitch,.11f,roof,Lioz,Plaster,turned,verge:.03f);else HipRoof(s,y,pitch,.12f,roof);
    }
    // Balcony closed with lattice panels, or an open one with turned bars. Set on stone brackets.
    private void LisbonBalcony(Shell s,int side,float u,float y,float w,float h,bool closed,Color timber)
    {
        const float deep=.17f;
        foreach(int q in new[]{-1,1}){var p=On(s,side,u+q*w*.38f,y-.13f,0);var r=On(s,side,u+q*w*.38f,y-.04f,deep*.85f);mesh.Beam(p,r,.055f,Lioz);}
        var c=On(s,side,u,y-.05f,deep/2);mesh.Box(c.X,y-.05f,c.Z,side<2?w:deep,.05f,side<2?deep:w,Lioz);
        var box=new Shell(c.X,c.Z,side<2?w-.03f:deep-.02f,side<2?deep-.02f:w-.03f);
        float top=closed?h:.24f;
        if(closed)
        {
            mesh.Box(box.X,y,box.Z,box.W,h,box.D,timber.Darkened(.32f));
            Pane(box,side,0,y+.05f,side<2?box.W-.04f:box.D-.04f,h-.10f,.012f,1,timber);
            int n=Math.Max(2,(int)(w/.20f));for(int i=0;i<=n;i++)Panel(box,side,(i/(float)n-.5f)*(w-.05f),y,.028f,h,.022f,timber);
            Panel(box,side,0,y+h*.44f,w-.03f,.03f,.024f,timber);Panel(box,side,0,y+h-.04f,w-.03f,.045f,.024f,timber);
            foreach(int q in side<2?new[]{2,3}:new[]{0,1})Panel(box,q,0,y+.04f,deep-.05f,h-.08f,.010f,timber.Darkened(.12f));
            LeanToSide(s,side,u,y+h,w+.05f,deep+.06f);
            return;
        }
        int bars=(int)(w/.075f);for(int i=0;i<=bars;i++){var p=On(s,side,u+(i/(float)bars-.5f)*(w-.03f),y,deep-.02f);mesh.Beam(p,p+Vector3.Up*top,.016f,timber);}
        var a=On(s,side,u-w/2+.01f,y+top,deep-.02f);var b=On(s,side,u+w/2-.01f,y+top,deep-.02f);mesh.Beam(a,b,.030f,timber);
        foreach(int q in new[]{-1,1})mesh.Beam(On(s,side,u+q*(w/2-.01f),y+top,0),On(s,side,u+q*(w/2-.01f),y+top,deep-.02f),.026f,timber);
    }
    // Two rows of tile over a balcony.
    private void LeanToSide(Shell s,int side,float u,float y,float w,float deep)
    {
        Vector3 a=On(s,side,u-w/2,y,deep),b=On(s,side,u+w/2,y,deep),c=On(s,side,u+w/2,y+.09f,0),e=On(s,side,u-w/2,y+.09f,0);
        var tint=BarrelTile[2];mesh.Face(a,b,c,e,tint,Tile);var t=Vector3.Down*.03f;mesh.Face(a+t,b+t,b,a,tint.Darkened(.3f));
    }
    // Pair of round lights on a thin column under one frame, as rich houses of the Manueline years had.
    private void TwinLight(Shell s,int side,float u,float y,float w,float h)
    {
        Panel(s,side,u,y-.05f,w+.14f,h+.12f,.016f,Lioz);foreach(int q in new[]{-1,1})Arch(s,side,u+q*w*.25f,y,w*.42f,h,new("2b2d30"),.030f,Lioz.Lightened(.08f));
        Ledge(s,side,u,y-.07f,w+.18f,.035f,.06f,Lioz);Ledge(s,side,u,y+h+.05f,w+.18f,.035f,.05f,Lioz);
    }

    private void LisbonHome(int form,float w,float d,float rich)
    {
        var wall=Pick(Lime,.05f);var roof=Pick(BarrelTile,.12f);var wood=Pick(LatticeWood);var frame=R()<.7f?Lioz:LiozOld;
        float low=R(.68f,.82f),each=R(.58f,.68f);
        // Street floor: a stone arch or two for the shop, a narrow door to the stair.
        void Foot(Shell s,float h,bool shop)
        {
            mesh.Box(s.X,-1.4f,s.Z,s.W+.03f,1.52f,s.D+.03f,LiozOld,Rubble);
            float door=(R()<.5f?-1:1)*(s.W/2-.22f);Panel(s,0,door,-.05f,.30f,h*.80f,.022f,frame);Pane(s,0,door,-.05f,.21f,h*.72f,.030f,2,Pick(LatticeWood));
            float u=-Sign(door)*.16f,room=s.W-.50f;int n=room>1.0f?2:1;
            for(int i=0;i<n;i++)
            {
                float at=u+((i+.5f)/n-.5f)*room;
                if(shop)
                {
                    Arch(s,0,at,-.05f,Min(.46f,room/n*.80f),h*.84f,new("2a2622"),.026f,frame);
                    if(R()<.6f){var c=On(s,0,at,.14f,.10f);mesh.Box(c.X,.10f,c.Z,.34f,.035f,.22f,Plank);for(int k=0;k<3;k++)mesh.Box(c.X+(k-1)*.10f,.135f,c.Z,.08f,R(.05f,.10f),.13f,Pick([new("b9452f"),new("d9b25a"),new("3f6a86"),new("e8dfc8"),new("6f7a3a"),new("d98a3c"),new("7a4a2c")]),CityMesh.Cloth);}
                }
                else{Panel(s,0,at,h*.36f,.26f,.32f,.014f,frame);Pane(s,0,at,h*.38f,.18f,.26f,.024f,R()<.5f?1:2,wood);}
            }
            if(shop&&R()<.28f)LeanTo(s.X+u,s.Z+s.D/2+.18f,room+.1f,.40f,h*.82f,h*.96f,Pick([new("c9b48a"),new("b8563c"),new("d8ccb0"),new("7f8f6a")]),CityMesh.Cloth);
        }
        void Front(Shell s,int side,float y,float h,int bays,int kind)
        {
            float width=side<2?s.W:s.D;
            for(int i=0;i<bays;i++)
            {
                float u=((i+.5f)/bays-.5f)*width*.94f,ow=Min(.24f,width/bays*.52f),oh=h*(kind==0?.52f:.72f),oy=y+(kind==0?h*.26f:.03f);
                Panel(s,side,u,oy-.035f,ow+.08f,oh+.07f,.014f,frame);
                Pane(s,side,u,oy,ow,oh,.026f,R()<.42f?1:R()<.5f?2:0,wood);
                if(kind==0){Ledge(s,side,u,oy-.055f,ow+.12f,.03f,.045f,frame);if(R()<.22f)Panel(s,side,u+ow*.80f,oy,ow*.5f,oh,.030f,wood);if(R()<.16f){var p=On(s,side,u,oy,.06f);mesh.Box(p.X,oy-.02f,p.Z,side<2?ow:.07f,.06f,side<2?.07f:ow,new("a8603f"));mesh.Box(p.X,oy+.03f,p.Z,side<2?ow*.9f:.09f,.07f,side<2?.09f:ow*.9f,R()<.4f?new("c24a3a"):new("5d7a3a"));}}
            }
        }
        // Washing on a line between two windows.
        void Washing(Shell s,float y)
        {
            var a=On(s,0,-s.W*.40f,y,.10f);var b=On(s,0,s.W*.40f,y,.10f);mesh.Beam(a,b,.010f,Dark);
            for(int i=0;i<5;i++)if(R()<.75f){var p=a.Lerp(b,(i+.5f)/5);float t=R(.05f,.08f),l=R(.12f,.22f);mesh.Face(p+new Vector3(-t,-l,0),p+new Vector3(t,-l,0),p+new Vector3(t,0,0),p+new Vector3(-t,0,0),Pick([new("eee6d4"),new("e6dcc4"),new("b9695a"),new("8fa0a8"),new("d9c08a")]),CityMesh.Cloth);}
        }
        int bays=w>1.7f?4:w>1.15f?3:2;
        switch(form)
        {
            case 0:case 1: // Narrow front of three or four storeys, one floor behind lattice balconies.
            {
                int floors=(form==0?2:3)-(Ways is Culture.Malaccan or Culture.Philippine?1:0);var s=new Shell(0,0,w,d);float h=low+floors*each;mesh.Box(0,-1.4f,0,w,1.4f+h,d,wall,Plaster);Foot(s,low,R()<.60f);
                int main=R()<.75f?1:floors;bool closed=R()<.55f;
                for(int f=1;f<=floors;f++)
                {
                    float y=low+(f-1)*each;if(R()<.55f)Course(s,y-.02f,.035f,.025f,frame);
                    if(f==main){Front(s,0,y,each,bays,1);if(closed&&w<1.5f||R()<.35f)LisbonBalcony(s,0,0,y+.02f,w*.80f,each*.86f,closed,wood);else for(int i=0;i<bays;i++)LisbonBalcony(s,0,((i+.5f)/bays-.5f)*w*.94f,y+.02f,w/bays*.80f,each*.80f,closed&&R()<.6f,wood);}
                    else Front(s,0,y,each,bays,0);
                    Front(s,1,y,each,Math.Max(1,bays-1),0);if(R()<.5f)Front(s,2,y,each,1,0);if(R()<.5f)Front(s,3,y,each,1,0);
                }
                if(R()<.24f)Washing(s,low+each*1.94f);
                bool gable=R()<.45f;LisbonRoof(s,h,roof,gable,false,R(.36f,.52f));
                if(R()<.30f){var t=new Shell(0,-d*.05f,w*.46f,d*.44f);mesh.Box(0,h,t.Z,t.W,d*.18f+.32f,t.D,wall,Plaster);float y=h+d*.18f+.32f;Front(t,0,h+d*.18f-.10f,.40f,2,0);HipRoof(t,y,.40f,.07f,roof);}
                Chimney((R()<.5f?-1:1)*w*.30f,h+d*.13f,-d*.16f,wall,R(.34f,.55f));break;
            }
            case 2: // Old quarter: stone foot, two floors stepping out on brackets, a gable to the lane.
            {
                var foot=new Shell(0,-.05f,w-.05f,d-.10f);mesh.Box(0,-1.4f,foot.Z,foot.W,1.4f+low,foot.D,R()<.5f?wall:LiozOld,R()<.5f?Plaster:Rubble);Foot(foot,low,R()<.45f);
                float y=low;int floors=R()<.5f?2:1;Shell s=foot;
                for(int f=1;f<=floors;f++)
                {
                    s=new Shell(0,(f-1)*.05f+.02f,w,d+(f-1)*.10f);mesh.Box(0,y,s.Z,w,each,s.D,wall,Plaster);int n=(int)(w/.26f);
                    for(int i=0;i<=n;i++){var p=On(s,0,(i/(float)n-.5f)*(w-.08f),y-.09f,-.05f);mesh.Box(p.X,y-.09f,p.Z,.06f,.09f,.16f,wood.Darkened(.1f));}
                    Panel(s,0,0,y-.02f,w,.05f,.016f,wood);Front(s,0,y,each,bays,0);Front(s,1,y,each,bays-1,0);if(R()<.6f)Front(s,2,y,each,1,0);if(R()<.6f)Front(s,3,y,each,1,0);y+=each;
                }
                if(R()<.35f)LisbonBalcony(s,0,0,y-each+.02f,w*.72f,each*.84f,true,wood);if(R()<.4f)Washing(s,y-each*1.05f);
                LisbonRoof(s,y,roof,true,R()<.55f,.50f);if(R()<.6f)Chimney(w*.26f,y+.16f,-d*.18f,wall,R(.30f,.46f));break;
            }
            case 3: // Noble house: carved stone at the corners, twin lights and an open gallery under the roof, a tower at one end.
            {
                var s=new Shell(0,0,w,d);float h=low+.10f+each*1.15f;mesh.Box(0,-1.4f,0,w,1.4f+h,d,wall,Plaster);mesh.Box(0,-1.4f,0,w+.05f,1.62f,d+.05f,LiozOld,Masonry);Quoins(s,.1f,h,Lioz);
                Arch(s,0,0,-.05f,.52f,low*.98f,new("4a3424"),.032f,Lioz.Lightened(.06f));Panel(s,0,0,low+.02f,.26f,.22f,.030f,Lioz);foreach(int q in new[]{-1,1})for(int i=0;i<bays/2;i++){float u=q*(.48f+i*.42f);if(Abs(u)<w/2-.15f){Panel(s,0,u,.30f,.22f,.26f,.014f,Lioz);Pane(s,0,u,.32f,.15f,.20f,.024f,3,Dark);}}
                for(int i=0;i<bays;i++)TwinLight(s,0,((i+.5f)/bays-.5f)*w*.94f,low+.26f,.30f,each*.70f);Course(s,low+.08f,.05f,.04f,Lioz,Masonry);for(int side=1;side<4;side++)Front(s,side,low+.10f,each,2,0);
                // Gallery of slim columns.
                float g=.52f;mesh.Box(0,h,-d*.14f,w-.04f,g,d*.72f,wall.Darkened(.08f),Plaster);int cols=(int)(w/.30f);for(int i=0;i<=cols;i++){float x=(i/(float)cols-.5f)*(w-.10f);mesh.Lathe(new(x,h,d/2-.06f),Lioz,Masonry,6,new(.038f,0),new(.026f,.05f),new(.024f,g-.07f),new(.044f,g));}
                mesh.Box(0,h-.02f,0,w+.06f,.05f,d+.06f,Lioz,Masonry);mesh.Box(0,h,d/2-.05f,w,.15f,.05f,Lioz,Masonry);HipRoof(s,h+g,.38f,.12f,roof);
                if(w>1.6f){float t=.72f,top=h+g+.55f;var tw=new Shell((R()<.5f?-1:1)*(w/2-t/2+.05f),-d*.10f,t,t);mesh.Box(tw.X,-1f,tw.Z,t,1f+top,t,wall,Plaster);Quoins(tw,.1f,top,Lioz);for(int side=0;side<4;side++)TwinLight(tw,side,0,top-.46f,.26f,.32f);HipRoof(tw,top,rich>.6f?1.15f:.60f,.09f,roof);}
                Chimney(w*.10f,h+g+.12f,-d*.2f,wall,.55f);break;
            }
            case 4: // Two low storeys with a stair outside and a vine over the door.
            {
                float h=low+each*.92f;var s=new Shell(0,-.10f,w,d-.20f);mesh.Box(0,-1.4f,s.Z,w,1.4f+h,s.D,wall,Plaster);mesh.Box(0,-1.4f,s.Z,w+.03f,1.5f,s.D+.03f,LiozOld,Rubble);
                int steps=6;float x0=-w/2+.10f;for(int i=0;i<steps;i++)mesh.Box(x0+i*.115f,-.6f,s.Z+s.D/2+.13f,.12f,.6f+low*(i+1)/steps,.25f,LiozOld.Lightened(R(0,.05f)),Rubble);float lx=x0+steps*.115f+.10f;mesh.Box(lx,-.6f,s.Z+s.D/2+.13f,.30f,.6f+low,.26f,LiozOld,Rubble);
                Panel(s,0,lx,low,.28f,each*.78f,.016f,frame);Pane(s,0,lx,low,.20f,each*.72f,.026f,2,wood);Pane(s,0,w*.30f,-.05f,.22f,low*.74f,.026f,2,Pick(LatticeWood));if(w>1.2f){Panel(s,0,w*.32f,low+each*.24f,.28f,.34f,.014f,frame);Pane(s,0,w*.32f,low+each*.27f,.20f,.27f,.024f,1,wood);}
                Front(s,1,low,each,bays-1,0);Front(s,2,low,each,1,0);Front(s,3,low,each,1,0);LisbonRoof(s,h,roof,R()<.5f,false,.45f);
                if(R()<.5f){foreach(float q in new[]{.12f,.44f})mesh.Beam(new(q*w,0,d/2+.24f),new(q*w,.66f,d/2+.24f),.03f,Wood);mesh.Box(w*.28f,.66f,d/2+.04f,w*.44f,.05f,.46f,new("6b8240"),0);for(int i=0;i<4;i++)mesh.Box(w*(.12f+.11f*i),.60f,d/2+R(-.1f,.2f),.09f,.13f,.09f,new("56713a"));}
                Chimney(-w*.28f,h+.16f,-d*.2f,wall,.36f);break;
            }
            case 5: // Rua Nova: five floors of merchants over a colonnade of shops.
            {
                int floors=Ways is Culture.Malaccan or Culture.Philippine?2:rich>.5f?4:3;float h=low+floors*each;var up=new Shell(0,0,w,d);float walk=.34f;mesh.Box(0,-1.4f,-walk/2,w,1.4f+low,d-walk,wall.Darkened(.14f),Plaster);mesh.Box(0,low,0,w,h-low,d,wall,Plaster);mesh.Box(0,low-.06f,0,w+.04f,.09f,d+.04f,Lioz,Masonry);
                int cols=Math.Max(2,(int)(w/.46f));for(int i=0;i<=cols;i++){float x=(i/(float)cols-.5f)*(w-.10f);mesh.Box(x,-1.2f,d/2-.07f,.13f,1.28f,.13f,Lioz,Masonry);mesh.Lathe(new(x,.08f,d/2-.07f),Lioz,Masonry,8,new(.050f,0),new(.040f,low-.24f),new(.070f,low-.17f),new(.070f,low-.13f));}
                var shop=new Shell(0,-walk/2,w,d-walk);for(int i=0;i<cols;i++){float u=((i+.5f)/cols-.5f)*w;Arch(shop,0,u,-.04f,.32f,low*.80f,new("2a2622"),.02f,LiozOld);if(R()<.7f)mesh.Box(u,.0f,d/2-walk+.10f,.28f,.20f,.14f,Pick([new("b9452f"),new("2f5a7a"),new("d9b25a"),new("6a2f4a"),new("e6dcc4"),new("3f6a4a"),new("c9793a")]),CityMesh.Cloth);}
                for(int f=1;f<=floors;f++){float y=low+(f-1)*each;Front(up,0,y,each,bays,f==1?1:0);if(f==1)LisbonBalcony(up,0,0,y+.02f,w*.92f,each*.8f,false,wood);else if(f==3&&R()<.5f)LisbonBalcony(up,0,0,y+.02f,w*.7f,each*.86f,true,wood);if(R()<.7f)Course(up,y+each-.03f,.035f,.025f,frame);Front(up,1,y,each,bays-1,0);Front(up,2,y,each,1,0);Front(up,3,y,each,1,0);}
                LisbonRoof(up,h,roof,R()<.3f);Chimney(w*.28f,h+.14f,-d*.18f,wall,.5f);break;
            }
            default: // Farm of the hills: a long low house with a porch and an oven.
            {
                float h=.70f;var s=new Shell(0,-d*.10f,w,d*.72f);mesh.Box(0,-1.2f,s.Z,w,1.2f+h,s.D,Lime[0],Plaster);Panel(s,0,0,-.02f,w,.14f,.012f,R()<.5f?new("6f8aa0"):new("c99a4a"));LisbonRoof(s,h,roof,true,false,.46f);
                Pane(s,0,-w*.12f,-.05f,.24f,.56f,.026f,2,wood);foreach(float u in new[]{-.36f,.16f,.36f}){Panel(s,0,u*w,.26f,.22f,.27f,.014f,Lioz);Pane(s,0,u*w,.28f,.15f,.21f,.024f,1,wood);}
                foreach(int q in new[]{-1,1})mesh.Box(-w*.12f+q*.40f,-.4f,d*.42f,.09f,.92f,.09f,Lime[0],Plaster);LeanTo(-w*.12f,s.Z+s.D/2+.19f,1.0f,.46f,.50f,.66f,roof);
                mesh.Lathe(new(w*.42f,-.2f,d*.38f),Lime[1],Plaster,10,new(.20f,0),new(.20f,.34f),new(.14f,.48f),new(.01f,.54f));Chimney(w*.26f,h+.10f,s.Z,Lime[0],.46f);break;
            }
        }
    }
}
