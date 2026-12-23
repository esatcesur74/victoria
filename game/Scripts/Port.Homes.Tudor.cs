using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Houses of London before the fire: oak frames filled with plaster or brick, every storey leaning out over the one below,
// gables on the street, bands of leaded lights and tall brick stacks.
internal sealed partial class Port
{
    private static readonly Color[] OakFrame=[new("6a5642"),new("7b6853"),new("5a4837"),new("8a7862"),new("938470"),new("544334"),new("766048")];
    private static readonly Color[] Infill=[new("d9cdb4"),new("cfbf9f"),new("ddd3bd"),new("ccb68c"),new("c6a678"),new("bf9a6e"),new("d3c19a"),new("bba680"),new("c9b698"),new("b98f68"),new("c4b7a0")];
    private static readonly Color[] TudorBrick=[new("8f4f3c"),new("a05c45"),new("7f4536"),new("96573f"),new("ab6a4e")];
    private static readonly Color[] PegTile=[new("7f5543"),new("70493a"),new("8d6350"),new("664839"),new("7a5c4b"),new("5e4a3f"),new("8a6a56"),new("6d5a4c"),new("7b4c3a"),new("94725d"),new("675f52"),new("585048")];
    private static readonly Color Ragstone=new("9f9784"),Caen=new("bcb4a2");

    // A bar laid flat on a wall between two points of it.
    private void Bar(Shell s,int side,float u0,float y0,float u1,float y1,float thick,Color tint,float proud=.016f)
    {
        var d=new Vector2(u1-u0,y1-y0).Normalized()*thick/2;int mark=mesh.Mark;
        mesh.Face(On(s,side,u0+d.Y,y0-d.X,proud),On(s,side,u1+d.Y,y1-d.X,proud),On(s,side,u1-d.Y,y1+d.X,proud),On(s,side,u0-d.Y,y0+d.X,proud),tint);
        mesh.Flat(mark);
    }
    // Posts, rails and braces of one storey. Pattern: 0 close studs, 1 square panels, 2 tall panels with curved braces, 3 herringbone.
    private void Frame(Shell s,int side,float y,float h,int pattern,Color oak)
    {
        float w=side<2?s.W:s.D;
        Panel(s,side,0,y,w,.055f,.020f,oak);Panel(s,side,0,y+h-.05f,w,.05f,.020f,oak);
        foreach(int q in new[]{-1,1})Panel(s,side,q*(w/2-.03f),y,.06f,h,.022f,oak);
        int n=Math.Max(2,(int)Round(w/(pattern==0?.17f:pattern==1?.34f:.46f)));
        for(int i=1;i<n;i++)Panel(s,side,(i/(float)n-.5f)*w,y,pattern==0?.040f:.045f,h,.016f,oak);
        if(pattern>0)Panel(s,side,0,y+h*.46f,w,.04f,.018f,oak);
        if(pattern<2)return;
        for(int i=0;i<n;i++)
        {
            float a=(i/(float)n-.5f)*w,b=a+w/n;bool left=i<n/2f;
            if(pattern==2){if(i==0||i==n-1)Bar(s,side,left?a:b,y+h*.92f,left?b:a,y+.06f,.045f,oak);}
            else foreach(float k in new[]{.06f,.24f})Bar(s,side,left?a:b,y+h*k,left?b:a,y+h*(k+.18f),.030f,oak);
        }
    }
    // Lights set side by side under one head, split by mullions.
    private void Lights(Shell s,int side,float u,float y,int n,float w,float h,Color oak,float jut=0)
    {
        float all=n*w;
        if(jut>0)
        {
            // Oriel: a glazed box on brackets under its own little roof.
            var at=On(s,side,u,0,jut/2);var box=new Shell(at.X,at.Z,side<2?all+.08f:jut,side<2?jut:all+.08f);
            mesh.Box(box.X,y-.10f,box.Z,box.W,h+.18f,box.D,oak);
            foreach(int q in new[]{-1,1}){var p=On(s,side,u+q*all*.4f,0,0);var r=On(s,side,u+q*all*.4f,0,jut*.8f);mesh.Beam(new(p.X,y-.26f,p.Z),new(r.X,y-.10f,r.Z),.04f,oak);}
            HipRoof(box,y+h+.08f,.7f,.04f,oak.Lightened(.10f),0);
            Pane(box,side,0,y,all,h,.012f,glazing,oak);
            for(int i=1;i<n;i++)Panel(box,side,(i/(float)n-.5f)*all,y,.022f,h,.030f,oak);Panel(box,side,0,y+h*.62f,all,.02f,.030f,oak);
            return;
        }
        Panel(s,side,u,y-.03f,all+.07f,h+.06f,.024f,oak);Pane(s,side,u,y,all,h,.030f,glazing,oak);
        for(int i=1;i<n;i++)Panel(s,side,u+(i/(float)n-.5f)*all,y,.022f,h,.040f,oak);
        Ledge(s,side,u,y-.045f,all+.10f,.028f,.045f,oak);
    }
    // Two or three shafts of moulded brick on one stack.
    private void Stacks(float x,float y,float z,int n,Color brick,bool along=false,float h=.62f)
    {
        mesh.Box(x,y-.7f,z,along?.18f:.13f+n*.13f,.86f,along?.13f+n*.13f:.18f,brick,Brick);
        for(int i=0;i<n;i++)
        {
            float u=(i-(n-1)/2f)*.14f,px=along?x:x+u,pz=along?z+u:z;
            mesh.Lathe(new(px,y+.14f,pz),brick.Lightened(.04f),Brick,6,new(.052f,0),new(.050f,h-.10f),new(.072f,h-.06f),new(.068f,h),new(.01f,h-.01f));
            if(i==0)Hearth(.30f,px,y+.18f+h,pz);
        }
    }
    // Timbers and barge boards of a gable end; ridge along z.
    private void GableFrame(Shell s,int side,float y,float pitch,Color oak,bool window)
    {
        float half=s.W/2,rise=half*pitch;
        foreach(int q in new[]{-1,1}){Bar(s,side,q*half*.98f,y+.03f,0,y+rise-.02f,.06f,oak);mesh.Beam(On(s,side,q*(half+.09f),y-.09f*pitch,.10f),On(s,side,0,y+rise+.01f,.10f),.05f,oak.Darkened(.1f));}
        Panel(s,side,0,y+rise*.42f,half*1.1f,.045f,.018f,oak);
        foreach(float u in new[]{-.5f,-.25f,0,.25f,.5f})if(!window||Abs(u)>.3f||u==0)Panel(s,side,u*half,y+(u==0&&window?rise*.46f:0),.04f,u==0?(window?rise*.5f:rise*.94f):rise*(1-Abs(u))*.95f,.014f,oak);
        if(window)Lights(s,side,0,y+rise*.10f,half>.55f?3:2,.12f,rise*.28f,oak);
        mesh.Beam(On(s,side,0,y+rise-.05f,.10f),On(s,side,0,y+rise+.20f,.10f),.035f,oak);
    }

    private void TudorHome(int form,float w,float d,float rich)
    {
        var oak=Pick(OakFrame);var fill=Pick(Infill);var brick=Pick(TudorBrick);var roof=Pick(PegTile,.12f);
        bool nogged=R()<.16f;if(nogged)fill=brick.Lightened(.05f);int layer=nogged?Brick:Plaster;
        int pattern=R()<.34f?0:R()<.45f?1:R()<.80f?2:3;
        float low=R(.62f,.72f),each=R(.60f,.70f);
        // The ground floor: brick or timber on a stone sill, with a door and often a shop under a drop shutter.
        void Foot(Shell s,bool shop)
        {
            bool stone=R()<.30f;mesh.Box(s.X,-1.3f,s.Z,s.W,1.3f+low,s.D,stone?brick:fill.Darkened(.06f),stone?Brick:layer);mesh.Box(s.X,-1.3f,s.Z,s.W+.03f,1.40f,s.D+.03f,Ragstone,Rubble);
            if(!stone)for(int side=0;side<4;side++)Frame(s,side,.08f,low-.08f,side==0?0:1,oak);
            float door=(R()<.5f?-1:1)*(s.W/2-.24f);Panel(s,0,door,-.05f,.30f,low*.86f,.028f,oak);Pane(s,0,door,-.05f,.22f,low*.78f,.034f,2,new("5d4330"));
            float u=-Sign(door)*.17f,room=s.W-.56f;
            if(shop)
            {
                Panel(s,0,u,.20f,room,low*.48f,.030f,new Color("2a211a").Lightened(R(0,.04f)));Panel(s,0,u,.20f+low*.48f,room+.06f,.045f,.05f,oak);
                var counter=On(s,0,u,.17f,.12f);mesh.Box(counter.X,.17f,counter.Z,room,.035f,.26f,oak.Lightened(.18f));
                for(int i=0;i<3;i++)mesh.Box(counter.X+(i-1)*room*.30f,.205f,counter.Z,room*.20f,R(.05f,.10f),.16f,Pick([new("a3452f"),new("c9b27a"),new("4f6a7a"),new("d9ccb0"),new("6f7a3a"),new("8a5a34")]),Cloth);
                if(R()<.45f)LeanTo(s.X,s.Z+s.D/2+.19f,s.W+.04f,.42f,low*.80f,low*.96f,R()<.5f?roof:new Color("6f604c"),R()<.5f?Tile:0);
            }
            else Lights(s,0,u,.24f,Math.Max(2,(int)(room/.16f)),.13f,.24f,oak);
            // A painted board hangs out over the lane.
            if(R()<.40f){var p=On(s,0,Sign(door)*(s.W/2-.10f),low*.90f,0);mesh.Beam(p,p+new Vector3(0,.02f,.40f),.025f,Dark);mesh.Box(p.X,p.Y-.22f,p.Z+.29f,.025f,.20f,.18f,Pick([new("9b3a2c"),new("2f4a6a"),new("c79a3a"),new("3f5a3a"),new("d8cdb4")]));}
        }
        void Storey(Shell s,float y,float h,bool grand,bool oriel)
        {
            mesh.Box(s.X,y,s.Z,s.W,h,s.D,fill,layer);
            mesh.Box(s.X,y-.05f,s.Z,s.W+.035f,.07f,s.D+.035f,oak);
            foreach(int side in new[]{0,1})Frame(s,side,y,h,side==0?pattern:1,oak);
            // Side walls mostly stand against the neighbour: corner posts and one rail do.
            foreach(int side in new[]{2,3}){Panel(s,side,0,y+h*.46f,s.D,.045f,.016f,oak);for(int i=0;i<=3;i++)Panel(s,side,(i/3f-.5f)*(s.D-.06f),y,.055f,h,.018f,oak);}
            // Joists show along the jetty.
            int joists=(int)(s.W/.17f);for(int i=0;i<=joists;i++)Panel(s,0,(i/(float)joists-.5f)*(s.W-.06f),y-.085f,.05f,.05f,.030f,oak.Darkened(.22f));
            if(oriel)Lights(s,0,0,y+h*.32f,Math.Max(3,(int)(s.W*.55f/.13f)),.125f,h*.44f,oak,.16f);
            else if(grand)Lights(s,0,0,y+h*.34f,Math.Max(3,(int)(s.W*.80f/.13f)),.125f,h*.42f,oak);
            else for(int i=0,n=s.W>1.25f?2:1;i<n;i++)Lights(s,0,((i+.5f)/n-.5f)*s.W*.9f,y+h*.34f,3,.115f,h*.40f,oak);
            Lights(s,1,0,y+h*.34f,3,.115f,h*.38f,oak);
            for(int side=2;side<4;side++)if(R()<.55f)Lights(s,side,R(-.2f,.2f)*s.D,y+h*.36f,2,.115f,h*.36f,oak);
        }
        float jet=R(.06f,.11f);
        Shell Lean(int storey)=>new(0,storey*jet/2,w,d+storey*jet-.02f);
        void Dormer(float x,float y,float z,float a)
        {
            var s=new Shell(x,z,a,.62f);mesh.Box(x,y-.4f,z,a,.40f+.26f,.62f,fill,layer);Lights(s,0,0,y+.02f,2,.11f,.20f,oak);GableRoof(s,y+.26f,1.0f,.05f,roof,fill,layer,true,verge:.06f);
        }
        switch(form)
        {
            case 0:case 1: // One gable to the street over two or three leaning storeys.
            {
                int floors=form==0?2:rich>.35f?3:2;Foot(new(0,-.02f,w-.06f,d-.04f),R()<.55f);float y=low;bool bay=R()<.35f;
                for(int f=1;f<=floors;f++){Storey(Lean(f),y,each,f==1&&R()<.6f,bay&&f<3);y+=each;}
                var top=Lean(floors);float pitch=R(1.15f,1.45f);GableRoof(top,y,pitch,.07f,roof,fill,layer,true,verge:.11f);foreach(int side in new[]{0,1})GableFrame(top,side,y,pitch,oak,true);
                Stacks(-w*.5f+.12f,y+w*.28f*pitch,-d*.12f,R()<.6f?1:2,brick,true,R(.42f,.62f));break;
            }
            case 2: // Two gables side by side on a broad front.
            {
                float bay=rich>.5f?.14f:0;int floors=rich>.4f||R()<.4f?3:2;Foot(new(0,-.02f,w-.06f,d-.04f),R()<.7f);float y=low;
                for(int f=1;f<=floors;f++){Storey(Lean(f),y,each,f==1,false);y+=each;}
                var top=Lean(floors);float pitch=R(1.2f,1.4f);
                foreach(int q in new[]{-1,1}){var half=new Shell(q*w/4,top.Z,w/2,top.D);GableRoof(half,y,pitch,.02f,roof,fill,layer,true,verge:.11f);foreach(int side in new[]{0,1})GableFrame(half,side,y,pitch,oak,w>1.5f);Lights(Lean(floors),0,q*w/4,y-each+each*.34f,3,.11f,each*.42f,oak,bay);}
                Stacks(0,y+.24f,-d*.10f,2,brick,true,.62f);break;
            }
            case 3: // Eaves to the street, dormers in the slope.
            {
                int floors=R()<.55f?2:1;Foot(new(0,-.02f,w-.06f,d-.04f),R()<.5f);float y=low;
                for(int f=1;f<=floors;f++){Storey(Lean(f),y,each,R()<.5f,R()<.25f);y+=each;}
                var top=Lean(floors);float pitch=R(1.0f,1.2f);GableRoof(top,y,pitch,.10f,roof,fill,layer,verge:.05f);
                int n=w>1.35f?2:1;for(int i=0;i<n;i++)Dormer(((i+.5f)/n-.5f)*w*.94f,y+top.D*.13f*pitch,top.Z+top.D*.32f,.36f);
                Stacks((R()<.5f?-1:1)*w*.36f,y+top.D*.40f*pitch,top.Z-top.D*.10f,2,brick,false,.40f);break;
            }
            case 4: // Brick house with stepped gables and stone dressings.
            {
                float h=low+2*each;var s=new Shell(0,0,w,d);mesh.Box(0,-1.3f,0,w,1.3f+h,d,brick,Brick);mesh.Box(0,-1.3f,0,w+.05f,1.44f,d+.05f,Ragstone,Masonry);Quoins(s,.1f,h,Caen);
                for(int f=1;f<3;f++)Course(s,low+(f-1)*each,.05f,.05f,Caen,Masonry);
                float pitch=1.25f;GableRoof(s,h,pitch,.0f,roof,brick,Brick,true,verge:-.05f);
                foreach(int side in new[]{0,1})
                {
                    const int steps=6;for(int i=0;i<steps;i++)foreach(int q in new[]{-1,1}){float u=q*w/2*(1-(i+.5f)/steps),y=h+w/2*pitch*i/steps;var p=On(s,side,u,y,-.05f);mesh.Box(p.X,y-.12f,p.Z,w/2/steps+.015f,w/2*pitch/steps+.26f,.13f,brick,Brick);mesh.Box(p.X,y+w/2*pitch/steps+.13f,p.Z,w/2/steps+.05f,.035f,.17f,Caen,Masonry);}
                    Lights(s,side,0,h+.12f,2,.13f,.30f,Caen);for(int f=0;f<2;f++)Lights(s,side,0,low+f*each+.16f,Math.Max(3,(int)(w*.62f/.14f)),.135f,each*.52f,Caen);
                }
                Arch(s,0,-w*.24f,-.05f,.30f,low*.82f,new("4a3424"),.03f,Caen);Lights(s,0,w*.16f,.22f,3,.13f,.26f,Caen);for(int side=2;side<4;side++)for(int f=0;f<3;f++)if(R()<.7f)Lights(s,side,R(-.2f,.2f)*d,f==0?.22f:low+(f-1)*each+.16f,2,.13f,.30f,Caen);
                Stacks(w*.5f-.08f,h+.2f,-d*.1f,3,brick,true,.80f);break;
            }
            case 5: // A merchant's range: a row of gables and bay windows over an arched gate.
            {
                int n=w>2.0f?3:2,floors=3;float bw=w/n;Foot(new(0,-.02f,w-.06f,d-.04f),true);float y=low;
                for(int f=1;f<=floors;f++){var s=Lean(f);Storey(s,y,each,false,false);for(int i=0;i<n;i++)Lights(s,0,((i+.5f)/n-.5f)*w,y+each*.28f,4,.115f,each*.52f,oak,f<3?.18f:.0f);y+=each;}
                var top=Lean(floors);float pitch=1.3f;for(int i=0;i<n;i++){var s=new Shell(((i+.5f)/n-.5f)*w,top.Z,bw,top.D);GableRoof(s,y,pitch,.02f,roof,fill,layer,true,verge:.12f);foreach(int side in new[]{0,1})GableFrame(s,side,y,pitch,oak,true);}
                for(int i=1;i<n;i++)Stacks((i/(float)n-.5f)*w,y+.30f,-d*.15f,3,brick,true,.70f);break;
            }
            case 6: // Weatherboarded tenement of the suburbs, one storey and a loft.
            {
                var board=Pick([new("6f6252"),new("857662"),new("5b5046"),new("978872")]);var s=new Shell(0,0,w,d);float h=low+R(.05f,.25f);mesh.Box(0,-1.3f,0,w,1.3f+h,d,board);mesh.Box(0,-1.3f,0,w+.03f,1.38f,d+.03f,brick,Brick);
                for(float y=.10f;y<h-.03f;y+=.10f)for(int side=0;side<4;side++)Panel(s,side,0,y,side<2?w:d,.016f,.007f,board.Darkened(.28f));
                Pane(s,0,-w*.22f,-.05f,.24f,low*.80f,.024f,2,new("4d3a2a"));Lights(s,0,w*.18f,.26f,2,.12f,.22f,oak);Lights(s,2,0,.26f,2,.12f,.22f,oak);Lights(s,3,0,.26f,2,.12f,.22f,oak);
                bool turned=R()<.5f;GableRoof(s,h,1.05f,.08f,R()<.25f?new("9a8358"):roof,board,0,turned);if(turned)Lights(s,0,0,h+.08f,2,.11f,.18f,oak);
                Stacks(w*.30f,h+.30f,-d*.12f,1,brick,false,.55f);break;
            }
            default: // Farmhouse in the fields: a thatched hall with a cross wing.
            {
                float h=.68f;var s=new Shell(0,0,w,d*.62f);mesh.Box(0,-1.2f,0,s.W,1.2f+h,s.D,fill,layer);mesh.Box(0,-1.2f,0,s.W+.04f,1.30f,s.D+.04f,Ragstone,Rubble);for(int side=0;side<4;side++)Frame(s,side,.08f,h-.08f,1,oak);
                var thatch=new Color("94815a").Darkened(R(0,.22f));GableRoof(s,h,1.15f,.14f,thatch,fill,layer,layer:Thatch);
                var wing=new Shell(w*.30f,d*.08f,w*.40f,d*.84f);mesh.Box(wing.X,-1.2f,wing.Z,wing.W,1.2f+h+.35f,wing.D,fill,layer);for(int side=0;side<4;side++)Frame(wing,side,.08f,h+.27f,1,oak);GableRoof(wing,h+.35f,1.2f,.12f,thatch,fill,layer,true,Thatch);GableFrame(wing,0,h+.35f,1.2f,oak,true);
                Lights(wing,0,0,.28f,3,.11f,.26f,oak);Pane(s,0,-.10f*w,-.05f,.24f,.54f,.026f,2,new("4d3a2a"));Lights(s,0,-w*.32f,.28f,2,.12f,.24f,oak);Stacks(-w*.10f,h+.34f,0,2,brick,false,.55f);break;
            }
        }
    }
}
