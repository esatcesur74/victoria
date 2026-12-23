using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Houses of Seville around 1600: limewash and ochre outside, a court with columns and an orange tree within. Iron grilles stand
// before the street windows, washing dries on flat roofs between the tiled ones, and rich houses carry a lookout over the river.
internal sealed partial class Port
{
    private static readonly Color[] Cal=[new("e2d9c7"),new("ded2ba"),new("e5ddcd"),new("d9ccb2"),new("dcd0bb"),new("ccb58e"),new("c8ab7d"),new("d0c09e"),new("c98e68"),new("e0d6c2"),new("cfc3ad"),new("c1ab89"),new("d3bc9c")];
    private static readonly Color[] MoorTile=[new("a9694a"),new("9c5c42"),new("b77a57"),new("c08c66"),new("8f5842"),new("ad7352"),new("a1664c"),new("bd8f6c"),new("96654c")];
    private static readonly Color[] Woodwork=[new("4d5f45"),new("5b4632"),new("6e4b34"),new("3f5a56"),new("74573c"),new("7b3a2c")];
    private static readonly Color Almagra=new("a8523a"),Calamocha=new("c8a46d"),Forged=new("35312d"),Sandstone=new("c1b397"),SandstoneOld=new("ae9f85"),SevilleBrick=new("b07a58");
    private static readonly Color[] Azulejo=[new("3e6f94"),new("4c8a72"),new("cbac69"),new("e4dcc6")];

    // Roof over four ranges round a court: a slope outside, a slope inside and the ridge between them.
    private void CourtRoof(Shell s,float deep,float y,float pitch,Color tint)
    {
        const float eave=.10f;float ox=s.W/2+eave,oz=s.D/2+eave,ix=s.W/2-deep-eave,iz=s.D/2-deep-eave,mx=(ox+ix)/2,mz=(oz+iz)/2,up=(ox-ix)/2*pitch;
        Vector3 P(float x,float h,float z,int k)=>new(s.X+(k is 1 or 2?x:-x),y+h,s.Z+(k<2?z:-z));
        for(int k=0;k<4;k++)
        {
            int n=(k+1)%4;Vector3 a=P(ox,0,oz,k),b=P(ox,0,oz,n),c=P(mx,up,mz,n),d=P(mx,up,mz,k),e=P(ix,0,iz,n),f=P(ix,0,iz,k);var t=Vector3.Down*.05f;
            mesh.Face(a,b,c,d,tint,Tile);mesh.Face(d,c,e,f,tint.Darkened(.04f),Tile);mesh.Face(a+t,b+t,b,a,tint.Darkened(.35f));mesh.Face(e+t,f+t,f,e,tint.Darkened(.35f));
            mesh.Beam(d,c,.05f,tint.Lightened(.08f));mesh.Beam(a,d,.04f,tint.Lightened(.05f));
        }
    }
    // Window behind a cage of iron bars on a stone sill, with a small roof of tile.
    private void Reja(Shell s,int side,float u,float y,float w,float h,Color wood)
    {
        Pane(s,side,u,y,w,h,.012f,R()<.5f?2:0,wood);Ledge(s,side,u,y-.05f,w+.12f,.045f,.10f,Sandstone);Ledge(s,side,u,y+h+.02f,w+.12f,.05f,.11f,MoorTile[2]);
        for(int i=0;i<=3;i++){var p=On(s,side,u+(i/3f-.5f)*w,y-.01f,.085f);mesh.Beam(p,p+Vector3.Up*(h+.02f),.013f,Forged);}
        for(int i=1;i<3;i++)mesh.Beam(On(s,side,u-w/2,y+h*i/3f,.085f),On(s,side,u+w/2,y+h*i/3f,.085f),.012f,Forged);
    }
    private void IronBalcony(Shell s,int side,float u,float y,float w,float h,Color wood,Color trim)
    {
        Panel(s,side,u,y-.02f,w*.62f+.09f,h+.07f,.010f,trim);Pane(s,side,u,y,w*.62f,h,.020f,R()<.6f?2:0,wood);
        Ledge(s,side,u,y-.05f,w,.045f,.15f,Sandstone);int n=(int)(w/.075f);
        for(int i=0;i<=n;i++){var p=On(s,side,u+(i/(float)n-.5f)*(w-.03f),y,.135f);mesh.Beam(p,p+Vector3.Up*.22f,.012f,Forged);}
        mesh.Beam(On(s,side,u-w/2+.01f,y+.22f,.135f),On(s,side,u+w/2-.01f,y+.22f,.135f),.020f,Forged);foreach(int q in new[]{-1,1})mesh.Beam(On(s,side,u+q*(w/2-.01f),y+.22f,0),On(s,side,u+q*(w/2-.01f),y+.22f,.135f),.018f,Forged);
    }
    // Flat roof with a parapet, a stair hut, pots and washing.
    private void Azotea(Shell s,float y,Color wall)
    {
        mesh.Box(s.X,y,s.Z,s.W+.05f,.04f,s.D+.05f,Sandstone);mesh.Face(new(s.X-s.W/2,y+.05f,s.Z+s.D/2),new(s.X+s.W/2,y+.05f,s.Z+s.D/2),new(s.X+s.W/2,y+.05f,s.Z-s.D/2),new(s.X-s.W/2,y+.05f,s.Z-s.D/2),new("b57f60"),Paving);
        foreach(int q in new[]{-1,1}){mesh.Box(s.X,y+.04f,s.Z+q*(s.D/2-.03f),s.W,.20f,.06f,wall,Plaster);mesh.Box(s.X+q*(s.W/2-.03f),y+.04f,s.Z,.06f,.20f,s.D,wall,Plaster);foreach(int r in new[]{-1,1}){mesh.Box(s.X+q*(s.W/2-.05f),y+.24f,s.Z+r*(s.D/2-.05f),.11f,.09f,.11f,wall,Plaster);}}
        float hut=Min(.50f,s.W*.4f);var h=new Shell(s.X+(R()<.5f?-1:1)*(s.W/2-hut/2-.05f),s.Z-s.D/2+hut/2+.05f,hut,hut);mesh.Box(h.X,y,h.Z,hut,.50f,hut,wall,Plaster);Pane(h,0,0,y+.05f,.17f,.36f,.02f,2,Pick(Woodwork));LeanTo(h.X,h.Z,hut+.08f,hut+.08f,y+.50f,y+.62f,Pick(MoorTile,.1f));
        if(R()<.6f&&s.W>.8f)
        {
            Vector3 a=new(s.X-s.W*.38f,y+.46f,s.Z+s.D*.12f),b=new(s.X+s.W*.38f,y+.46f,s.Z+s.D*.20f);foreach(var p in new[]{a,b})mesh.Beam(p with{Y=y},p+Vector3.Up*.03f,.022f,Wood);mesh.Beam(a,b,.010f,Dark);
            for(int i=0;i<5;i++)if(R()<.8f){var p=a.Lerp(b,(i+.5f)/5);float t=s.W*.065f,l=R(.14f,.26f);mesh.Face(p+new Vector3(-t,-l,0),p+new Vector3(t,-l,0),p+new Vector3(t,0,0),p+new Vector3(-t,0,0),Pick([new("eee6d4"),new("e6dcc4"),new("b9695a"),new("7d93a0"),new("d1c09b")]),CityMesh.Cloth);}
        }
        for(int i=0;i<4;i++){float px=s.X+R(-.42f,.42f)*s.W,pz=s.Z+s.D/2-.12f;mesh.Box(px,y+.05f,pz,.07f,.08f,.07f,new("a8603f"));mesh.Box(px,y+.13f,pz,.10f,.10f,.10f,R()<.35f?new("b8443a"):new("55723a"));}
    }
    // Small tree in a court or by a door.
    private void CourtTree(float x,float z,float h)
    {
        mesh.Beam(new(x,-.2f,z),new(x,h*.5f,z),.04f,new("5d4a38"));var p=mesh.World(new(x,0,z));Plant(R()<.7f?Orchard:Cypress,p.X,p.Z,h);
    }
    private void SevilleGate(Shell s,float u,float w,float h,Color trim)
    {
        Panel(s,0,u,-.05f,w+.20f,h+.16f,.020f,trim,Masonry);Arch(s,0,u,-.05f,w,h,new("3b2a1e"),.034f);Ledge(s,0,u,h+.09f,w+.30f,.055f,.09f,trim.Lightened(.05f),Masonry);
        foreach(int q in new[]{-1,1})Panel(s,0,u+q*(w/2+.075f),-.05f,.07f,h+.12f,.036f,trim.Lightened(.06f));for(int i=0;i<3;i++)for(int k=0;k<4;k++){var p=On(s,0,u+(i-1)*w*.28f,.10f+k*h*.18f,.036f);mesh.Box(p.X,p.Y,p.Z,.025f,.025f,.015f,Gilding);}
    }

    private void SevilleHome(int form,float w,float d,float rich)
    {
        var wall=Pick(Cal,.05f);var roof=Pick(MoorTile,.12f);var wood=Pick(Woodwork);var trim=R()<.45f?Calamocha.Lightened(R(0,.15f)):R()<.5f?Almagra.Lightened(R(0,.12f)):Sandstone;
        float low=R(.72f,.86f),each=R(.60f,.72f);int bays=w>1.7f?4:w>1.15f?3:2;
        void Body(Shell s,float h,bool band=true)
        {
            mesh.Box(s.X,-1.4f,s.Z,s.W,1.4f+h,s.D,wall,Plaster);if(!band)return;for(int side=0;side<4;side++)Panel(s,side,0,-.05f,side<2?s.W:s.D,.20f,.010f,trim.Darkened(.06f));if(R()<.4f)Course(s,h-.05f,.045f,.035f,trim);
        }
        void Upper(Shell s,int side,float y,int n,bool balcony)
        {
            float width=side<2?s.W:s.D;for(int i=0;i<n;i++)
            {
                float u=((i+.5f)/n-.5f)*width*.92f,ow=Min(.23f,width/n*.5f);
                if(balcony&&(n==1||i==n/2||R()<.35f)){IronBalcony(s,side,u,y+.04f,ow*1.75f,each*.70f,wood,trim);continue;}
                if(R()<.45f)Panel(s,side,u,y+each*.20f,ow+.08f,each*.58f,.010f,trim);Pane(s,side,u,y+each*.24f,ow,each*.48f,.020f,R()<.55f?2:R()<.6f?1:0,wood);Ledge(s,side,u,y+each*.19f,ow+.10f,.035f,.05f,Sandstone);
            }
        }
        void Street(Shell s,bool shop,float door)
        {
            float dw=Min(.30f,s.W*.28f);
            if(shop)
            {
                float u=-Sign(door)*.18f,room=s.W-.56f;int n=room>1.1f?2:1;for(int i=0;i<n;i++)
                {
                    float at=u+((i+.5f)/n-.5f)*room,sw=Min(.52f,room/n*.82f);Panel(s,0,at,-.05f,sw,low*.86f,.018f,new("2c2620"));var c=On(s,0,at,.10f,.09f);mesh.Box(c.X,.08f,c.Z,sw*.92f,.045f,.20f,Plank);
                    for(int k=0;k<3;k++)mesh.Box(c.X+(k-1)*sw*.28f,.125f,c.Z,sw*.18f,R(.05f,.12f),.13f,Pick([new("b9452f"),new("d1b679"),new("3f6a86"),new("e8dfc8"),new("6f7a3a"),new("d98a3c"),new("7a4a2c")]),CityMesh.Cloth);
                    if(R()<.7f)LeanTo(s.X+at,s.Z+s.D/2+.20f,sw+.14f,.44f,low*.74f,low*.92f,Pick([new("cfc4aa"),new("b8563c"),new("d0c8b5"),new("c2a775")]),CityMesh.Cloth);
                }
            }
            else for(int i=0;i<bays;i++){float u=((i+.5f)/bays-.5f)*s.W*.90f;if(Abs(u-door)>dw*.5f+.20f)Reja(s,0,u,.24f,.22f,.36f,wood);}
            Panel(s,0,door,-.05f,dw+.09f,low*.80f,.014f,trim);Pane(s,0,door,-.05f,dw,low*.75f,.026f,2,wood);if(R()<.30f)Panel(s,0,door+dw*.5f+.13f,.42f,.12f,.15f,.016f,Pick(Azulejo));
        }
        switch(form)
        {
            case 0: // Narrow house of a craftsman: shop, one or two floors, tiled roof.
            {
                int floors=R()<.30f+.3f*rich?2:1;var s=new Shell(0,0,w,d);float h=low+floors*each;Body(s,h);Street(s,R()<.62f,(R()<.5f?-1:1)*(w/2-.24f));
                for(int f=0;f<floors;f++){Upper(s,0,low+f*each,bays,f==0&&R()<.55f);Upper(s,1,low+f*each,Math.Max(1,bays-1),false);if(R()<.75f)Upper(s,2,low+f*each,d>1.35f?2:1,false);if(R()<.75f)Upper(s,3,low+f*each,d>1.35f?2:1,false);}
                if(R()<.5f)GableRoof(s,h,R(.38f,.50f),.10f,roof,wall,Plaster,R()<.35f,verge:.03f);else HipRoof(s,h,R(.36f,.46f),.11f,roof);if(R()<.4f)Chimney(w*.28f,h+.12f,-d*.2f,wall,R(.30f,.45f));break;
            }
            case 1: // House round a court, two floors of slim columns inside.
            {
                var s=new Shell(0,0,w,d);float t=Mathf.Clamp(Min(w,d)*.235f,.40f,.60f),h=low+each,ix=w/2-t,iz=d/2-t;
                foreach(int q in new[]{-1,1}){mesh.Box(0,-1.4f,q*(d/2-t/2),w,1.4f+h,t,wall,Plaster);mesh.Box(q*(w/2-t/2),-1.4f,0,t,1.4f+h,iz*2,wall,Plaster);}
                for(int side=0;side<4;side++)Panel(s,side,0,-.05f,side<2?w:d,.20f,.010f,trim.Darkened(.06f));mesh.Face(new(-ix,.03f,iz),new(ix,.03f,iz),new(ix,.03f,-iz),new(-ix,.03f,-iz),new("c2a78c"),Paving);
                // Galleries along the inner walls.
                var inner=new Color("463a30");for(int f=0;f<2;f++){float y=f*low,g=f==0?low:each;foreach(int q in new[]{-1,1}){mesh.Box(0,y+.04f,q*(iz-.01f),ix*2,g*.78f,.02f,inner);mesh.Box(q*(ix-.01f),y+.04f,0,.02f,g*.78f,iz*2,inner);int n=ix>.55f?3:2,m=iz>.55f?3:2;for(int i=0;i<=n;i++)mesh.Box((i/(float)n-.5f)*(ix*2-.10f),y,q*(iz-.13f),.055f,g*.80f,.055f,Marble);for(int i=1;i<m;i++)mesh.Box(q*(ix-.13f),y,(i/(float)m-.5f)*(iz*2-.10f),.055f,g*.80f,.055f,Marble);mesh.Box(0,y+g*.80f,q*(iz-.10f),ix*2,g*.20f,.16f,wall,Plaster);mesh.Box(q*(ix-.10f),y+g*.80f,0,.16f,g*.20f,iz*2-.2f,wall,Plaster);}}
                if(R()<.5f){mesh.Lathe(new(0,0,0),Marble,Masonry,8,new(.13f,0),new(.13f,.14f),new(.10f,.14f),new(.09f,.09f));mesh.Lathe(new(0,.06f,0),Marble,Masonry,6,new(.03f,0),new(.03f,.20f),new(.09f,.25f),new(.01f,.30f));}else CourtTree(0,0,R(.9f,1.3f));
                Street(s,R()<.22f,0);Upper(s,0,low,bays,true);Upper(s,1,low,bays,false);Upper(s,2,low,2,false);Upper(s,3,low,2,false);CourtRoof(s,t,h,.46f,roof);
                if(rich>.55f&&R()<.7f){float m=t+.02f,top=h+.95f;var l=new Shell((R()<.5f?-1:1)*(w/2-m/2),d/2-m/2-.04f,m,m);mesh.Box(l.X,h-.2f,l.Z,m,top-h+.2f,m,wall,Plaster);for(int side=0;side<4;side++)foreach(int q in new[]{-1,1})Arch(l,side,q*m*.22f,top-.52f,m*.27f,.38f,Opened,.018f,trim);HipRoof(l,top,.55f,.08f,roof);}
                break;
            }
            case 2: // Flat-roofed house.
            {
                var s=new Shell(0,0,w,d);int floors=R()<.45f?2:1;float h=low+floors*each;Body(s,h);Street(s,R()<.45f,(R()<.5f?-1:1)*(w/2-.24f));for(int f=0;f<floors;f++){Upper(s,0,low+f*each,bays,R()<.45f);Upper(s,1,low+f*each,bays-1,false);if(R()<.8f)Upper(s,2,low+f*each,d>1.35f?2:1,false);if(R()<.8f)Upper(s,3,low+f*each,d>1.35f?2:1,false);}
                Azotea(s,h,wall);break;
            }
            case 3: // Palace of a councillor or an Indies merchant: carved door, balconies, open gallery under the roof, a corner tower.
            {
                var s=new Shell(0,0,w,d);float t=Mathf.Clamp(Min(w,d)*.225f,.46f,.66f),h=low+.16f+each*1.12f,ix=w/2-t,iz=d/2-t;foreach(int q in new[]{-1,1}){mesh.Box(0,-1.4f,q*(d/2-t/2),w,1.4f+h,t,wall,Plaster);mesh.Box(q*(w/2-t/2),-1.4f,0,t,1.4f+h,iz*2,wall,Plaster);}
                mesh.Face(new(-ix,.03f,iz),new(ix,.03f,iz),new(ix,.03f,-iz),new(-ix,.03f,-iz),new("d8cbb2"),Paving);var inner=new Color("463a30");
                for(int f=0;f<2;f++){float y=f*(low+.16f),g=f==0?low+.16f:each*1.12f;foreach(int q in new[]{-1,1}){mesh.Box(0,y+.04f,q*(iz-.01f),ix*2,g*.8f,.02f,inner);mesh.Box(q*(ix-.01f),y+.04f,0,.02f,g*.8f,iz*2,inner);int n=Math.Max(2,(int)(ix/.22f)),m=Math.Max(2,(int)(iz/.22f));for(int i=0;i<=n;i++)mesh.Lathe(new((i/(float)n-.5f)*(ix*2-.12f),y,q*(iz-.15f)),Marble,Masonry,6,new(.036f,0),new(.026f,.05f),new(.024f,g*.72f),new(.050f,g*.80f));for(int i=1;i<m;i++)mesh.Lathe(new(q*(ix-.15f),y,(i/(float)m-.5f)*(iz*2-.12f)),Marble,Masonry,6,new(.036f,0),new(.026f,.05f),new(.024f,g*.72f),new(.050f,g*.80f));mesh.Box(0,y+g*.80f,q*(iz-.11f),ix*2,g*.20f,.18f,trim,Plaster);mesh.Box(q*(ix-.11f),y+g*.80f,0,.18f,g*.20f,iz*2-.2f,trim,Plaster);}}
                mesh.Lathe(new(0,0,0),Marble,Masonry,8,new(.20f,0),new(.20f,.16f),new(.16f,.16f),new(.15f,.09f));mesh.Lathe(new(0,.05f,0),Marble,Masonry,8,new(.04f,0),new(.035f,.30f),new(.14f,.36f),new(.03f,.40f),new(.01f,.50f));if(ix>.55f&&iz>.55f)foreach(int q in new[]{-1,1})CourtTree(q*ix*.55f,q*iz*.45f,R(.8f,1.2f));
                Quoins(s,.1f,h,Sandstone);for(int side=0;side<4;side++)Panel(s,side,0,-.05f,side<2?w:d,.24f,.012f,trim.Darkened(.06f));SevilleGate(s,0,.42f,low*.94f,Sandstone);IronBalcony(s,0,0,low+.20f,.62f,each*.80f,wood,Sandstone);foreach(int q in new[]{-1,1})for(int i=0;i<(w>2?2:1);i++){float u=q*(.55f+i*.46f);if(Abs(u)>w/2-.18f)continue;Reja(s,0,u,.30f,.26f,.42f,wood);IronBalcony(s,0,u,low+.20f,.42f,each*.76f,wood,trim);}for(int side=1;side<4;side++)Upper(s,side,low+.16f,3,side!=1&&R()<.5f);
                Course(s,low+.08f,.055f,.045f,Sandstone,Masonry);CourtRoof(s,t,h,.42f,roof);float m2=t+.10f,top=h+1.15f;var l=new Shell((R()<.5f?-1:1)*(w/2-m2/2+.02f),d/2-m2/2+.02f,m2,m2);mesh.Box(l.X,-.6f,l.Z,m2,top+.6f,m2,wall.Lightened(.02f),Plaster);Quoins(l,.1f,top,Sandstone);IronBalcony(l,0,0,low+.20f,.44f,each*.76f,wood,Sandstone);for(int side=0;side<4;side++)foreach(int q in new[]{-1,1})Arch(l,side,q*m2*.22f,top-.62f,m2*.28f,.46f,Opened,.018f,Sandstone);Course(l,top-.04f,.05f,.05f,Sandstone,Masonry);HipRoof(l,top,.62f,.10f,roof);if(R()<.4f)for(int k=0;k<4;k++)Pinnacle(l.X+(k%2*2-1)*m2*.52f,top,l.Z+(k/2*2-1)*m2*.52f,.028f,.24f,Pick(Azulejo));break;
            }
            case 4: // One low storey in the outer parishes, a vine before the door.
            {
                var s=new Shell(0,-.08f,w,d-.16f);float h=low*.92f;Body(s,h);Panel(s,0,w*.18f,-.05f,.28f,low*.72f,.014f,trim);Pane(s,0,w*.18f,-.05f,.21f,low*.68f,.024f,2,wood);Reja(s,0,-w*.24f,.24f,.20f,.32f,wood);GableRoof(s,h,.44f,.11f,roof,wall,Plaster,false,verge:.03f);
                if(R()<.55f){foreach(float q in new[]{-.02f,.42f})mesh.Beam(new(q*w,-.1f,d/2+.26f),new(q*w,.66f,d/2+.26f),.03f,Wood);mesh.Box(w*.20f,.66f,d/2+.05f,w*.52f,.05f,.48f,new("5f7a3c"));for(int i=0;i<4;i++)mesh.Box(w*(.02f+.12f*i),.58f,d/2+R(-.06f,.22f),.09f,.14f,.09f,new("4d6a34"));}
                Chimney(-w*.30f,h+.14f,-d*.18f,wall,.38f);break;
            }
            case 5: // Merchant of the Calle de Francos: three floors, painted, the topmost an open row of arches.
            {
                var s=new Shell(0,0,w,d);float h=low+each*2;Body(s,h);Street(s,true,(R()<.5f?-1:1)*(w/2-.24f));for(int f=0;f<2;f++){Upper(s,0,low+f*each,bays,true);Upper(s,1,low+f*each,bays,false);Upper(s,2,low+f*each,1,false);Upper(s,3,low+f*each,1,false);}Course(s,low-.02f,.045f,.03f,trim);
                float g=.54f;mesh.Box(0,h,-.10f,w-.06f,g,d-.26f,wall.Darkened(.1f),Plaster);int cols=Math.Max(3,(int)(w/.34f));mesh.Box(0,h,d/2-.04f,w,.14f,.07f,wall,Plaster);for(int i=0;i<=cols;i++)mesh.Box((i/(float)cols-.5f)*(w-.10f),h,d/2-.05f,.075f,g,.09f,trim,Plaster);mesh.Box(0,h+g-.12f,d/2-.05f,w,.14f,.10f,wall,Plaster);var back=new Shell(0,-.10f,w-.06f,d-.26f);for(int i=0;i<cols;i++)Arch(back,0,((i+.5f)/cols-.5f)*w,h+.02f,w/cols*.6f,g*.74f,Opened,.012f);
                HipRoof(s,h+g,.40f,.12f,roof);Chimney(w*.26f,h+g+.10f,-d*.2f,wall,.45f);break;
            }
            case 6: // Yard of many households: a gate to the lane, long ranges with wooden galleries.
            {
                var s=new Shell(0,0,w,d);float t=Mathf.Clamp(Min(w,d)*.22f,.40f,.52f),h=low+each,ix=w/2-t,iz=d/2-t;foreach(int q in new[]{-1,1}){mesh.Box(0,-1.4f,q*(d/2-t/2),w,1.4f+h,t,wall,Plaster);mesh.Box(q*(w/2-t/2),-1.4f,0,t,1.4f+h,iz*2,wall,Plaster);}mesh.Face(new(-ix,.02f,iz),new(ix,.02f,iz),new(ix,.02f,-iz),new(-ix,.02f,-iz),new("a38f76"),Paving);
                foreach(int q in new[]{-1,1}){mesh.Box(0,low,q*(iz-.13f),ix*2,.05f,.26f,new("74553c"));mesh.Beam(new(-ix,low+.26f,q*(iz-.25f)),new(ix,low+.26f,q*(iz-.25f)),.03f,new("74553c"));for(int i=0;i<=4;i++)mesh.Beam(new((i/4f-.5f)*(ix*2-.06f),0,q*(iz-.25f)),new((i/4f-.5f)*(ix*2-.06f),h,q*(iz-.25f)),.045f,new("74553c"));for(int i=0;i<3;i++)mesh.Box((i-1)*ix*.6f,.04f,q*(iz-.005f),.18f,low*.66f,.02f,new("54402f"));}
                mesh.Lathe(new(ix*.3f,0,0),Sandstone,Masonry,8,new(.15f,0),new(.15f,.22f),new(.11f,.22f),new(.11f,.05f));Vector3 a=new(-ix+.05f,low+.40f,-iz*.3f),b=new(ix-.05f,low+.40f,iz*.2f);mesh.Beam(a,b,.010f,Dark);for(int i=0;i<6;i++){var p=a.Lerp(b,(i+.5f)/6);float l=R(.16f,.28f);mesh.Face(p+new Vector3(-.09f,-l,0),p+new Vector3(.09f,-l,0),p+new Vector3(.09f,0,0),p+new Vector3(-.09f,0,0),Pick([new("eee6d4"),new("e6dcc4"),new("b9695a"),new("7d93a0"),new("d1c09b")]),CityMesh.Cloth);}
                Panel(s,0,0,-.05f,.46f,low*.86f,.018f,new("2c2620"));Panel(s,0,0,low*.82f,.58f,.08f,.03f,trim);Upper(s,0,low,bays,false);Upper(s,1,low,bays,false);Upper(s,2,low,2,false);Upper(s,3,low,2,false);CourtRoof(s,t,h,.44f,roof);break;
            }
            default: // Cortijo of the plain: a white farm round a yard, an oil mill with its square press tower.
            {
                float t=.62f,h=.74f;var white=Cal[2];var s=new Shell(0,0,w,d);mesh.Box(0,-1.2f,-d/2+t/2,w,1.2f+h+.12f,t,white,Plaster);GableRoof(new(0,-d/2+t/2,w,t),h+.12f,.50f,.09f,roof,white,Plaster,verge:.03f);mesh.Box(-w/2+t/2,-1.2f,t/2,t,1.2f+h,d-t,white,Plaster);GableRoof(new(-w/2+t/2,t/2,t,d-t),h,.50f,.09f,roof,white,Plaster,true,verge:.03f);
                mesh.Box(t/2,-1,d/2-.05f,w-t,1.62f,.10f,white,Plaster);mesh.Box(w/2-.05f,-1,t/2,.10f,1.62f,d-t,white,Plaster);var gate=new Shell(w*.12f,d/2-.05f,.62f,.20f);mesh.Box(gate.X,-1,gate.Z,.62f,2.0f,.20f,white,Plaster);Arch(gate,0,0,-.05f,.36f,.72f,new("3b2a1e"),.02f,Calamocha);GableRoof(gate,1.0f,.6f,.05f,roof,white,Plaster);
                var press=new Shell(w/2-.36f,-d/2+.36f,.66f,.66f);mesh.Box(press.X,-1,press.Z,.66f,2.55f,.66f,white,Plaster);Course(press,1.5f,.05f,.04f,Calamocha);HipRoof(press,1.55f,.8f,.05f,roof);Pane(s,1,0,.3f,.2f,.28f,.02f,2,wood);mesh.Lathe(new(w*.14f,-.1f,.1f),Sandstone,Masonry,8,new(.17f,0),new(.17f,.30f),new(.12f,.30f),new(.12f,.1f));CourtTree(-w*.02f,d*.18f,1.2f);break;
            }
        }
    }
}
