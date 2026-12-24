using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Houses of Paris around 1600: narrow and tall, timber frames under coats of plaster, gables or dormers on the street,
// steep roofs of brown tile and grey slate, broad chimney slabs between neighbours, and the courts of the rich in brick and stone.
internal sealed partial class Port
{
    private static readonly Color[] Gypsum=[new("d3c9b5"),new("ddd3bf"),new("c9bda4"),new("d8cbb0"),new("cbbb9b"),new("e0d8c7"),new("c2b397"),new("d1c1a2"),new("bfb19b"),new("d9c7a5"),new("c8b08a"),new("cfc6b6")];
    private static readonly Color[] SeineTile=[new("84543f"),new("754a39"),new("926049"),new("6b4a3c"),new("8a5b46"),new("7d5a49"),new("9a6a50"),new("654c40"),new("785142")];
    private static readonly Color[] Ardoise=[new("5a626a"),new("505861"),new("666e75"),new("5c6168"),new("6f7478")];
    private static readonly Color[] Liais=[new("c9bfa8"),new("d1c8b3"),new("beb39b"),new("c4b89d")];
    private static readonly Color RoseBrick=new("a5604a");

    // Tall casement with a cross of stone or oak, its sill and perhaps leaves folded back against the wall.
    private void Croisee(Shell s,int side,float u,float y,float w,float h,Color trim,Color? leaf=null)
    {
        Panel(s,side,u,y-.02f,w+.07f,h+.055f,.018f,trim);Pane(s,side,u,y,w,h,.026f,glazing,trim);
        Panel(s,side,u,y,.022f,h,.036f,trim);Panel(s,side,u,y+h*.60f,w,.020f,.036f,trim);
        Ledge(s,side,u,y-.045f,w+.11f,.030f,.042f,trim.Lightened(.05f));
        if(leaf is Color c)foreach(int q in new[]{-1,1})Panel(s,side,u+q*w*.80f,y,w*.46f,h,.032f,c);
    }
    // Chimney slab with its flues, standing on the party wall.
    private void Souche(float x,float y,float z,bool along,float len,float h,Color tint,int layer=Plaster)
    {
        mesh.Box(x,y-.8f,z,along?.15f:len,.8f+h,along?len:.15f,tint,layer);mesh.Box(x,y+h-.05f,z,along?.20f:len+.05f,.05f,along?len+.05f:.20f,tint.Darkened(.16f),layer);
        // Open flues between small brick tongues; clay pots came later.
        int n=Math.Max(2,(int)(len/.16f));for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*len;mesh.Box(along?x:x+u,y+h+.001f,along?z+u:z,along?.09f:len/n*.62f,.012f,along?len/n*.62f:.09f,Dark);}
        Hearth(.26f,x,y+h+.05f,z);
    }
    // Dormer standing on the wall head or in the slope.
    private void Lucarne(float x,float y,float z,float a,float h,Color wall,int layer,Color roof,int cover,Color trim,bool round=false)
    {
        var s=new Shell(x,z,a,.60f);mesh.Box(x,y-.35f,z,a,.35f+h,.60f,wall,layer);Croisee(s,0,0,y+.03f,a*.58f,h-.07f,trim);
        if(round)
        {
            Ledge(s,0,0,y+h-.02f,a+.08f,.035f,.05f,trim,Masonry);var p=On(s,0,0,y+h,.0f);for(int i=0;i<6;i++){float u=PI*i/6,v=PI*(i+1)/6;mesh.Face(new(p.X,p.Y,p.Z),new(p.X+a*.5f*Cos(u),p.Y+a*.42f*Sin(u),p.Z),new(p.X+a*.5f*Cos(v),p.Y+a*.42f*Sin(v),p.Z),new(p.X,p.Y,p.Z),trim,Masonry);}
            GableRoof(s,y+h,.72f,.02f,roof,wall,layer,true,cover,-.02f);return;
        }
        GableRoof(s,y+h,1.05f,.05f,roof,wall,layer,true,cover,.05f);
    }

    private void ParisHome(int form,float w,float d,float rich)
    {
        var fill=Pick(Gypsum,.06f);var oak=Pick(OakFrame);var stone=Pick(Liais,.04f);bool slated=R()<.16f+.45f*rich;
        var roof=slated?Pick(Ardoise,.08f):Pick(SeineTile,.12f);int cover=slated?Slate:Tile;var trim=R()<.6f?stone.Lightened(.04f):oak.Lightened(.10f);
        Color? leaf=R()<.30f?Pick(Shutter):null;float low=R(.54f,.62f),each=R(.42f,.49f);bool bare=R()<.24f;int pattern=R()<.5f?1:2;
        // Ground floor: freestone piers or posts, a shop open to the street under its board, and the alley door beside it.
        void Foot(Shell s,bool shop)
        {
            var wall=R()<.55f?stone.Darkened(R(.02f,.12f)):fill.Darkened(.08f);int layer=wall==fill.Darkened(.08f)?Plaster:Masonry;
            mesh.Box(s.X,-1.3f,s.Z,s.W,1.3f+low,s.D,wall,layer);mesh.Box(s.X,-1.3f,s.Z,s.W+.04f,1.38f,s.D+.04f,stone.Darkened(.18f),Masonry);
            float hand=R()<.5f?-1:1,door=hand*(s.W/2-.20f),u=-hand*.15f,room=s.W-.50f;
            Arch(s,0,door,-.05f,.20f,low*.80f,Pick([new("5a4030"),new("4a3a2c"),new("6a4a34"),new("41493f")]),.03f,stone);
            if(shop)
            {
                Panel(s,0,u,.17f,room,low*.56f,.022f,new Color("2b231c").Lightened(R(0,.05f)));foreach(float q in new[]{-.5f,0,.5f})Panel(s,0,u+q*room,.02f,.05f,low*.84f,.045f,oak);
                Panel(s,0,u,low*.82f,room+.08f,.09f,.05f,oak.Lightened(R(0,.12f)));var counter=On(s,0,u,.17f,.11f);mesh.Box(counter.X,.16f,counter.Z,room,.035f,.24f,oak.Lightened(.2f));
                for(int i=0;i<3;i++)mesh.Box(counter.X+(i-1)*room*.30f,.195f,counter.Z,room*.20f,R(.05f,.11f),.15f,Pick([new("9b3f2f"),new("c9b27a"),new("3f5a78"),new("ddd0b4"),new("6f7a3a"),new("8a5a34"),new("5a3a56")]),Cloth);
                if(R()<.42f)LeanTo(s.X,s.Z+s.D/2+.17f,s.W+.02f,.36f,low*.80f,low*.97f,R()<.4f?roof:Pick([new("7a6a54"),new("8a4a38"),new("5a6a58"),new("a08a62")]),R()<.4f?cover:Cloth);
                if(R()<.45f){var p=On(s,0,-door*.9f,low*1.02f,0);mesh.Beam(p,p+new Vector3(0,.02f,.38f),.022f,Dark);mesh.Box(p.X,p.Y-.21f,p.Z+.27f,.022f,.19f,.17f,Pick([new("9b3a2c"),new("2f4a6a"),new("c79a3a"),new("3f5a3a"),new("d8cdb4")]));}
            }
            else for(int i=0,n=room>.9f?2:1;i<n;i++)Croisee(s,0,u+((i+.5f)/n-.5f)*room,.24f,.17f,low*.46f,trim);
        }
        void Storey(Shell s,float y,float h,int n)
        {
            mesh.Box(s.X,y,s.Z,s.W,h,s.D,fill,Plaster);if(bare)Frame(s,0,y,h,pattern,oak);else Ledge(s,0,0,y-.02f,s.W+.02f,.035f,.030f,fill.Lightened(.05f));
            for(int i=0;i<n;i++)Croisee(s,0,((i+.5f)/n-.5f)*s.W*.92f,y+h*.24f,.165f,h*.60f,bare?oak:trim,n<3?leaf:null);
            for(int i=0;i<(s.W>1.2f?2:1);i++)if(R()<.85f)Window(s,1,s.W>1.2f?(i-.5f)*s.W*.5f:0,y+h*.28f,.15f,h*.52f,trim);
            for(int side=2;side<4;side++)if(R()<.38f)Window(s,side,R(-.25f,.25f)*s.D,y+h*.28f,.14f,h*.48f,trim);
        }
        int bays=w<.92f?2:w<1.45f?3:4;float lean=R()<.4f?R(.03f,.06f):0;
        Shell Up(int f)=>new(0,f*lean/2,w,d+f*lean);
        switch(form)
        {
            case 0:case 1: // The common house of the lanes: three or four floors and a pointed gable.
            {
                int floors=form==0?3:rich>.25f?5:4;if(form==1)each*=.94f;Foot(new(0,0,w,d),R()<.72f);float y=low;for(int f=1;f<=floors;f++){Storey(Up(f),y,each,bays);y+=each*(1-.03f*f);}
                var top=Up(floors);float pitch=R(1.25f,1.65f);GableRoof(top,y,pitch,.07f,roof,fill,Plaster,true,cover,.09f);float rise=w/2*pitch;
                foreach(int side in new[]{0,1}){if(bare)GableFrame(top,side,y,pitch,oak,false);foreach(int q in new[]{-1,1})mesh.Beam(On(top,side,q*(w/2+.07f),y-.07f*pitch,.08f),On(top,side,0,y+rise,.08f),.045f,oak);Croisee(top,side,0,y+rise*.12f,.16f,rise*.30f,bare?oak:trim);if(rise>.6f)Panel(top,side,0,y+rise*.58f,.09f,.12f,.02f,Dark);}
                Souche((R()<.5f?-1:1)*(w/2-.09f),y+rise*.55f,R(-.25f,.05f)*d,true,R(.32f,.55f),rise*.45f+R(.16f,.34f),fill.Darkened(.05f));break;
            }
            case 2:case 3: // Eaves to the street under a high roof with dormers.
            {
                int floors=form==2?3:4;Foot(new(0,0,w,d),R()<.68f);float y=low;for(int f=1;f<=floors;f++){Storey(Up(f),y,each,bays);y+=each*(1-.03f*f);}
                var top=Up(floors);float pitch=R(1.15f,1.45f),rise=top.D/2*pitch;GableRoof(top,y,pitch,.09f,roof,fill,Plaster,false,cover,.03f);Ledge(top,0,0,y-.05f,w+.03f,.05f,.06f,trim);
                int n=w>1.3f?2:1;for(int i=0;i<n;i++)Lucarne(((i+.5f)/n-.5f)*w*.94f,y+rise*.18f,top.Z+top.D*.33f,.34f,.30f,fill,Plaster,roof,cover,trim);
                foreach(int q in new[]{-1,1})if(q<0||R()<.6f)Souche(q*(w/2-.08f),y+rise*.72f,top.Z+R(-.12f,.12f)*d,true,R(.30f,.48f),rise*.28f+R(.16f,.28f),R()<.7f?fill.Darkened(.05f):RoseBrick,R()<.7f?Plaster:Brick);break;
            }
            case 4: // Two gables over one broad front.
            {
                int floors=rich>.4f?4:3;Foot(new(0,0,w,d),true);float y=low;for(int f=1;f<=floors;f++){Storey(Up(f),y,each,bays);y+=each;}
                var top=Up(floors);float pitch=R(1.35f,1.6f),rise=w/4*pitch;foreach(int q in new[]{-1,1}){var half=new Shell(q*w/4,top.Z,w/2,top.D);GableRoof(half,y,pitch,.02f,roof,fill,Plaster,true,cover,.09f);foreach(int side in new[]{0,1}){if(bare)GableFrame(half,side,y,pitch,oak,false);Croisee(half,side,0,y+rise*.14f,.14f,rise*.34f,bare?oak:trim);foreach(int e in new[]{-1,1})mesh.Beam(On(half,side,e*w/4,y,.08f),On(half,side,0,y+rise,.08f),.042f,oak);}}
                Souche(0,y+.2f,-d*.12f,true,R(.4f,.6f),rise+R(.12f,.26f),fill.Darkened(.06f));break;
            }
            case 5: // Freestone front of a merchant or a councillor, corners toothed, slate hipped to a short ridge.
            {
                int floors=3;var s=new Shell(0,0,w,d);float h=low+floors*each;bool brick=R()<.40f;var wall=brick?RoseBrick.Lightened(R(0,.08f)):stone;mesh.Box(0,-1.3f,0,w,1.3f+h,d,wall,brick?Brick:Masonry);mesh.Box(0,-1.3f,0,w+.05f,1.42f,d+.05f,stone.Darkened(.12f),Masonry);Quoins(s,.12f,h,stone.Lightened(.07f));
                Arch(s,0,0,-.05f,.38f,low*.92f,new("4a3424"),.03f,stone.Lightened(.08f));foreach(int q in new[]{-1,1})Croisee(s,0,q*w*.32f,.20f,.17f,low*.55f,stone.Lightened(.08f));
                for(int f=1;f<=floors;f++){float y=low+(f-1)*each;Course(s,y-.03f,.05f,.05f,stone.Lightened(.05f),Masonry);foreach(int side in new[]{0,1})for(int i=0;i<bays;i++){float u=((i+.5f)/bays-.5f)*w*.9f;Croisee(s,side,u,y+each*.20f,.18f,each*.62f,stone.Lightened(.08f));if(side==0&&f==1)Ledge(s,0,u,y+each*.88f,.28f,.035f,.06f,stone.Lightened(.08f),Masonry);}for(int side=2;side<4;side++)if(R()<.5f)Croisee(s,side,0,y+each*.2f,.17f,each*.58f,stone.Lightened(.08f));}
                Course(s,h-.03f,.07f,.08f,stone.Lightened(.05f),Masonry);var slate=Pick(Ardoise,.08f);HipRoof(s,h,1.45f,.07f,slate,Slate);float rise=Min(w,d)/2*1.45f;
                for(int i=0,n=w>1.4f?2:1;i<n;i++)Lucarne(((i+.5f)/n-.5f)*w*.80f,h+.05f,d*.36f,.32f,.32f,stone,Masonry,slate,Slate,stone.Lightened(.08f),true);
                foreach(int q in new[]{-1,1})Souche(q*w*.34f,h+rise*.45f,-d*.08f,true,.34f,rise*.5f+.22f,RoseBrick,Brick);break;
            }
            case 6: // Hôtel between court and garden: the main house behind, wings of brick and stone, a wall with a carriage gate.
            {
                float wing=Min(.80f,w*.27f),back=Min(1.05f,d*.40f),h=low+each*1.9f;bool brick=R()<.55f;var wall=brick?RoseBrick.Lightened(R(0,.08f)):stone;int layer=brick?Brick:Masonry;var white=stone.Lightened(.07f);var slate=Pick(Ardoise,.08f);
                mesh.Box(0,-1.3f,0,w,1.36f,d,new("b3a68d"),Paving);
                void Range(Shell s,float top,bool turned,int face)
                {
                    mesh.Box(s.X,-1.3f,s.Z,s.W,1.3f+top,s.D,wall,layer);if(brick)Quoins(s,.05f,top,white);foreach(float y in new[]{low-.02f,top-.05f})Course(s,y,.05f,.045f,white,Masonry);
                    foreach(int side in new[]{0,1,2,3}){float len=side<2?s.W:s.D;int n=(int)(len/.46f);for(int f=0;f<2;f++)for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*len*.94f;if(f==0&&side==face&&i==n/2)Arch(s,side,u,-.02f,.24f,low*.80f,new("4a3424"),.03f,white);else if(side==face||R()<.6f)Croisee(s,side,u,f==0?.18f:low+each*.24f,.18f,f==0?low*.60f:each*.84f,white);}}
                    float pitch=1.35f,run=turned?s.W:s.D;HipRoof(s,top,pitch,.05f,slate,Slate);
                }
                var main=new Shell(0,-d/2+back/2,w,back);Range(main,h,false,0);foreach(int q in new[]{-1,1})Range(new(q*(w/2-wing/2),back/2-.10f,wing,d-back-.20f),h*.80f,true,q>0?3:2);
                for(int i=0,n=w>2.3f?3:2;i<n;i++)Lucarne(((i+.5f)/n-.5f)*(w-2*wing)*.96f,h+.04f,main.Z+back*.36f,.32f,.34f,stone,Masonry,slate,Slate,white,true);
                float open=w-2*wing;mesh.Box(0,-1.2f,d/2-.14f,open+.1f,1.2f+low*.92f,.16f,wall,layer);var front=new Shell(0,d/2-.14f,open+.1f,.22f);mesh.Box(0,-.6f,d/2-.14f,.72f,.6f+low*1.25f,.26f,white,Masonry);Arch(new(0,d/2-.14f,.72f,.26f),0,0,-.05f,.46f,low*.98f,new("4a3426"),.02f,white.Lightened(.05f));Ledge(new(0,d/2-.14f,.72f,.26f),0,0,low*1.22f,.84f,.06f,.07f,white,Masonry);
                foreach(int q in new[]{-1,1})Souche(q*w*.36f,h+.45f,main.Z,true,.36f,.55f,RoseBrick,Brick);break;
            }
            case 7: // Low house of the faubourgs, plaster and tile, a loft under the roof.
            {
                float h=low+(R()<.4f?each:R(.04f,.16f));var s=new Shell(0,0,w,d);mesh.Box(0,-1.3f,0,w,1.3f+h,d,fill.Darkened(R(0,.06f)),Plaster);mesh.Box(0,-1.3f,0,w+.04f,1.38f,d+.04f,stone.Darkened(.16f),Rubble);
                Pane(s,0,-w*.18f,-.05f,.24f,low*.80f,.026f,2,new("4d3a2a"));foreach(float u in new[]{.12f,.36f})Croisee(s,0,u*w,.24f,.16f,low*.46f,trim,leaf);if(h>low+.2f)for(int i=0;i<bays;i++)Croisee(s,0,((i+.5f)/bays-.5f)*w*.9f,low+each*.22f,.15f,each*.5f,trim);Window(s,1,0,.26f,.16f,.26f,trim);foreach(int side in new[]{2,3})Window(s,side,0,.26f,.15f,.26f,trim);
                bool turned=R()<.3f;float pitch=R(1.0f,1.25f);GableRoof(s,h,pitch,.08f,roof,fill,Plaster,turned,cover);if(!turned&&R()<.6f)Lucarne(w*.18f,h+.10f,d*.30f,.30f,.24f,fill,Plaster,roof,cover,trim);
                Souche((R()<.5f?-1:1)*(w/2-.08f),h+(turned?.12f:d*.30f*pitch),0,true,.26f,.55f,fill.Darkened(.06f));break;
            }
            default: // Farm of the plain: rubble walls round a yard, a long house and a barn under tile or thatch.
            {
                var rubble=new Color("b9ad93").Darkened(R(0,.12f));var straw=new Color("94815a").Darkened(R(0,.2f));bool thatch=R()<.4f;var top=thatch?straw:Pick(SeineTile,.1f);int skin=thatch?Thatch:Tile;
                var house=new Shell(0,-d*.32f,w,d*.32f);mesh.Box(house.X,-1.2f,house.Z,house.W,1.2f+.78f,house.D,fill,Plaster);GableRoof(house,.78f,1.15f,.10f,top,fill,Plaster,layer:skin);Pane(house,0,-w*.12f,-.05f,.24f,.56f,.026f,2,new("4d3a2a"));foreach(float u in new[]{-.36f,.10f,.32f})Croisee(house,0,u*w,.26f,.16f,.30f,trim);foreach(float u in new[]{-.3f,0,.3f})Window(house,1,u*w,.28f,.14f,.24f,trim);
                var barn=new Shell(w*.36f,d*.14f,w*.28f,d*.60f);mesh.Box(barn.X,-1.2f,barn.Z,barn.W,1.2f+.95f,barn.D,rubble,Rubble);GableRoof(barn,.95f,1.2f,.09f,top,rubble,Rubble,true,skin);Panel(barn,3,0,-.05f,.52f,.80f,.02f,new("3a2c20"));Panel(barn,0,0,.98f,.16f,.20f,.02f,Dark);
                foreach(var (cx,cz,a,b) in new[]{(-w/2,d*.10f,.12f,d*.56f),(-w*.14f,d*.42f,w*.72f,.12f)})mesh.Box(cx,-.8f,cz,a,1.3f,b,rubble,Rubble);mesh.Lathe(new(-w*.22f,-.05f,d*.12f),new("b59a5c"),Thatch,9,new(.34f,0),new(.40f,.30f),new(.02f,.78f));Souche(-w*.24f,.78f+d*.16f,-d*.32f,true,.26f,.45f,fill.Darkened(.06f));break;
            }
        }
    }
}
