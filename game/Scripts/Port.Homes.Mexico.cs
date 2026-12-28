using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Houses of Mexico City around 1600. In the Spanish middle two floors of dark red tezontle or limewash framed in pale grey stone,
// flat roofs with parapets and long stone spouts, battlements left over from the years after the conquest. Round it the two Indian
// cities: low rooms of adobe about a yard, reed huts under tule thatch on the beds of mud between the ditches.
internal sealed partial class Port
{
    private static readonly Color[] Tezontle=[new("86493b"),new("7a4236"),new("935747"),new("704036"),new("9c6352"),new("8b5244")];
    private static readonly Color[] Chiluca=[new("c2b8a5"),new("b3a995"),new("cdc4b2")];
    private static readonly Color[] Encalado=[new("ddd3be"),new("d5c8ad"),new("e2dac8"),new("cfb98f"),new("c58d66"),new("d2a684"),new("c9bca2"),new("bf7a5c"),new("d8caa8")];
    private static readonly Color[] Adobes=[new("a58a68"),new("967b5c"),new("b39b78"),new("8b7253"),new("9f8468"),new("c4b494")];
    private static readonly Color[] Tule=[new("a89467"),new("938058"),new("b8a679"),new("86754f"),new("9d8a62")];
    private static readonly Color[] Canes=[new("a8925f"),new("94804f"),new("b7a271")];
    private static readonly Color[] Azoteas=[new("a3907a"),new("b1a58e"),new("94806a"),new("9c7462"),new("bdb39d"),new("8c7a66"),new("a98a72"),new("a2988a")];
    private static readonly Color Cedro=new("5b4031"),Vigas=new("6d5140");

    // Flat roof: parapet, floor of thin bricks, spouts that throw the rain clear of the wall, a stair hut, pots, washing.
    private void Terrado(Shell s,float y,Color wall,int layer,int kind=0,float rail=.20f)
    {
        mesh.Face(new(s.X-s.W/2,y+.03f,s.Z+s.D/2),new(s.X+s.W/2,y+.03f,s.Z+s.D/2),new(s.X+s.W/2,y+.03f,s.Z-s.D/2),new(s.X-s.W/2,y+.03f,s.Z-s.D/2),Pick(Azoteas,.08f),Paving);
        foreach(int q in new[]{-1,1}){mesh.Box(s.X,y,s.Z+q*(s.D/2-.035f),s.W,rail,.07f,wall,layer);mesh.Box(s.X+q*(s.W/2-.035f),y,s.Z,.07f,rail,s.D-.14f,wall,layer);}
        for(int side=0;side<4;side++)
        {
            float len=side<2?s.W:s.D;int n=Math.Max(1,(int)Round(len/.62f));if(kind!=2)Ledge(s,side,0,y+rail-.02f,len+.05f,.035f,.03f,Chiluca[1]);
            for(int i=0;i<n;i++){var p=On(s,side,((i+.5f)/n-.5f)*len+.07f,y-.03f,.11f);mesh.Box(p.X,p.Y,p.Z,side<2?.055f:.22f,.05f,side<2?.22f:.055f,Chiluca[1]);}
        }
        if(kind==1)Battlement(s,y+rail-.02f,.15f,wall.Lightened(.04f),layer);
        if(kind==2||s.W<.9f||s.D<.9f)return;
        if(R()<.55f)
        {
            float hut=Min(.46f,s.W*.34f);var h=new Shell(s.X+(R()<.5f?-1:1)*(s.W/2-hut/2-.09f),s.Z-s.D/2+hut/2+.09f,hut,hut);mesh.Box(h.X,y,h.Z,hut,.50f,hut,wall,layer);Pane(h,0,0,y+.05f,.17f,.34f,.02f,2,Cedro);mesh.Box(h.X,y+.50f,h.Z,hut+.06f,.05f,hut+.06f,Chiluca[1]);
        }
        if(R()<.42f)
        {
            Vector3 a=new(s.X-s.W*.36f,y+.46f,s.Z+s.D*.10f),b=new(s.X+s.W*.36f,y+.46f,s.Z+s.D*.18f);foreach(var p in new[]{a,b})mesh.Beam(p with{Y=y},p+Vector3.Up*.03f,.022f,Wood);mesh.Beam(a,b,.010f,Dark);
            for(int i=0;i<5;i++)if(R()<.8f){var p=a.Lerp(b,(i+.5f)/5);float t=s.W*.06f,l=R(.14f,.26f);mesh.Face(p+new Vector3(-t,-l,0),p+new Vector3(t,-l,0),p+new Vector3(t,0,0),p+new Vector3(-t,0,0),Pick([new("eee6d4"),new("e6dcc4"),new("b9695a"),new("7d93a0"),new("d1c09b")]),CityMesh.Cloth);}
        }
        for(int i=0;i<3;i++)if(R()<.7f){float px=s.X+R(-.40f,.40f)*s.W,pz=s.Z+s.D/2-.14f;mesh.Box(px,y+.03f,pz,.08f,.08f,.08f,new("a8603f"));mesh.Dome(new(px,y+.10f,pz),.075f,.13f,R()<.3f?new("b8443a"):new("55723a"),0,6,3);}
    }
    // Ends of the ceiling beams along the head of a wall.
    private void BeamEnds(Shell s,int side,float y,Color tint){float len=side<2?s.W:s.D;int n=(int)(len/.17f);for(int i=0;i<n;i++){var p=On(s,side,((i+.5f)/n-.5f)*(len-.06f),y,.03f);mesh.Box(p.X,p.Y,p.Z,side<2?.05f:.07f,.05f,side<2?.07f:.05f,tint);}}
    // Rosette of thick grey leaves, planted for its sap wherever nothing else grows.
    private void Maguey(float x,float z,float k)
    {
        mesh.At(Surface(x,z)-Vector3.Up*.02f,R(0,Tau));var leaf=new Color("71856b").Lightened(R(-.08f,.10f));
        for(int i=0;i<9;i++)
        {
            float a=Tau*i/9+(i%2)*.2f,lean=i%3==0?.30f:i%3==1?.62f:.92f;Vector3 way=new(Cos(a),0,Sin(a)),over=new(-Sin(a),0,Cos(a));Vector3 b=way*.03f*k,m=(way*Sin(lean)*.20f+Vector3.Up*Cos(lean)*.20f)*k,t=(way*Sin(lean)*.40f+Vector3.Up*Cos(lean)*.43f)*k;float w=.055f*k;
            mesh.Face(b-over*w,m-over*w*.9f,m,b,leaf);mesh.Face(b,m,m+over*w*.9f,b+over*w,leaf.Darkened(.10f));mesh.Face(m-over*w*.9f,t,t,m,leaf.Lightened(.05f));mesh.Face(m,t,t,m+over*w*.9f,leaf.Darkened(.06f));mesh.Face(b+over*w,m+over*w*.9f,m-over*w*.9f,b-over*w,leaf.Darkened(.20f));mesh.Face(m+over*w*.9f,t,t,m-over*w*.9f,leaf.Darkened(.18f));
        }
    }
    private void Nopal(float x,float z,float k)
    {
        mesh.At(Surface(x,z),R(0,Tau));var pad=new Color("6b8148").Lightened(R(-.06f,.08f));void Pad(Vector3 p,float r,float a,int left)
        {
            Vector3 u=new(Cos(a)*r*.72f,0,Sin(a)*r*.72f),h=Vector3.Up*r;mesh.Face(p,p+u+h,p+h*2,p-u+h,pad);mesh.Face(p,p-u+h,p+h*2,p+u+h,pad.Darkened(.10f));if(left>0)foreach(int q in new[]{-1,1})Pad(p+u*q*.7f+h*1.45f,r*.78f,a+R(-.7f,.7f),left-1);
        }
        for(int i=0;i<3;i++)Pad(new(R(-.1f,.1f)*k,-.03f,R(-.1f,.1f)*k),.12f*k,R(0,Tau),2);
    }

    private void MexicoHome(int form,float w,float d,float rich)
    {
        bool red=form is 0 or 1 or 2 or 6&&R()<.44f;var wall=red?Pick(Tezontle,.06f):Pick(Encalado,.05f);int skin=red?Rubble:Plaster;var trim=Pick(Chiluca,.04f);var wood=Pick(Woodwork);var mud=Pick(Adobes,.06f);var straw=Pick(Tule,.08f);
        float low=R(.76f,.88f),each=R(.66f,.76f);int bays=w>1.8f?4:w>1.2f?3:2;
        void Body(Shell s,float h)
        {
            mesh.Box(s.X,-1.2f,s.Z,s.W,1.2f+h,s.D,wall,skin);mesh.Box(s.X,-1.2f,s.Z,s.W+.05f,1.2f+.20f,s.D+.05f,red?trim.Darkened(.12f):Tezontle[1],red?Masonry:Rubble);if(red||rich>.5f)Quoins(s,.18f,h,trim);Course(s,h-.04f,.05f,.045f,trim,Masonry);
        }
        void Upper(Shell s,int side,float y,int n,bool balcony)
        {
            float len=side<2?s.W:s.D;for(int i=0;i<n;i++)
            {
                float u=((i+.5f)/n-.5f)*len*.92f,ow=Min(.22f,len/n*.48f);if(balcony&&(i==n/2||R()<.4f)){IronBalcony(s,side,u,y+.05f,ow*1.8f,each*.72f,wood,trim);continue;}if(R()<.12f)continue;
                Panel(s,side,u,y+each*.19f,ow+.10f,each*.60f,.012f,trim,Masonry);Pane(s,side,u,y+each*.24f,ow,each*.48f,.022f,R()<.55f?2:1,wood);Ledge(s,side,u,y+each*.17f,ow+.13f,.035f,.05f,trim);
            }
        }
        void Front(Shell s,bool shop,float door)
        {
            float dw=Min(.32f,s.W*.28f);
            if(shop)
            {
                float u=-Sign(door)*.18f,room=s.W-.56f;int n=room>1.1f?2:1;for(int i=0;i<n;i++)
                {
                    float at=u+((i+.5f)/n-.5f)*room,sw=Min(.52f,room/n*.82f);Panel(s,0,at,-.05f,sw+.09f,low*.90f,.014f,trim,Masonry);Panel(s,0,at,-.05f,sw,low*.84f,.022f,new("2c2620"));var c=On(s,0,at,.10f,.09f);mesh.Box(c.X,.08f,c.Z,sw*.92f,.045f,.20f,Plank);
                    for(int k=0;k<3;k++)mesh.Box(c.X+(k-1)*sw*.28f,.125f,c.Z,sw*.18f,R(.05f,.12f),.13f,Pick([new("b9452f"),new("d1b679"),new("3f6a86"),new("e8dfc8"),new("6f7a3a"),new("5a3526"),new("a5313c")]),CityMesh.Cloth);
                    if(R()<.6f)LeanTo(s.X+at,s.Z+s.D/2+.20f,sw+.14f,.44f,low*.72f,low*.90f,R()<.6f?Pick(Tule):Pick([new("cfc4aa"),new("b8563c"),new("c2a775")]),R()<.6f?Thatch:CityMesh.Cloth);
                }
            }
            else for(int i=0;i<bays;i++){float u=((i+.5f)/bays-.5f)*s.W*.90f;if(Abs(u-door)>dw*.5f+.20f)Reja(s,0,u,.26f,.20f,.32f,wood);}
            Panel(s,0,door,-.05f,dw+.12f,low*.88f,.016f,trim,Masonry);Arch(s,0,door,-.05f,dw,low*.80f,Cedro,.028f,trim);
        }
        // Four ranges round a court with a gallery on posts of stone, all under flat roofs.
        void Court(float t,float h,int floors,bool arches,int crest)
        {
            float ix=w/2-t,iz=d/2-t;var s=new Shell(0,0,w,d);foreach(var r in new Shell[]{new(0,d/2-t/2,w,t),new(0,-d/2+t/2,w,t),new(-w/2+t/2,0,t,iz*2),new(w/2-t/2,0,t,iz*2)}){mesh.Box(r.X,-1.2f,r.Z,r.W,1.2f+h,r.D,wall,skin);Terrado(r,h,wall,skin,2,.18f);}
            mesh.Box(0,-1.2f,0,w+.05f,1.2f+.20f,d+.05f,red?trim.Darkened(.12f):Tezontle[1],red?Masonry:Rubble);mesh.Face(new(-ix,.21f,iz),new(ix,.21f,iz),new(ix,.21f,-iz),new(-ix,.21f,-iz),new("b3a48c"),Paving);Quoins(s,.18f,h,trim);Course(s,h-.04f,.05f,.045f,trim,Masonry);for(int side=0;side<4;side++)Ledge(s,side,0,h+.15f,side<2?w+.04f:d+.04f,.035f,.03f,trim);if(crest>0)Battlement(s,h+.16f,.16f,wall.Lightened(.05f),skin);
            var shade=new Color("463a30");for(int f=0;f<floors;f++)
            {
                float y=f==0?.20f:low,g=f==0?low-.2f:each;foreach(int q in new[]{-1,1})
                {
                    mesh.Box(0,y,q*(iz-.01f),ix*2,g*.80f,.02f,shade);mesh.Box(q*(ix-.01f),y,0,.02f,g*.80f,iz*2,shade);int n=Math.Max(2,(int)(ix/.24f)),m=Math.Max(2,(int)(iz/.24f));
                    for(int i=0;i<=n;i++)mesh.Box((i/(float)n-.5f)*(ix*2-.10f),y,q*(iz-.16f),.065f,g*.82f,.065f,arches?trim:Cedro,arches?Masonry:0);for(int i=1;i<m;i++)mesh.Box(q*(ix-.16f),y,(i/(float)m-.5f)*(iz*2-.10f),.065f,g*.82f,.065f,arches?trim:Cedro,arches?Masonry:0);
                    mesh.Box(0,y+g*.80f,q*(iz-.12f),ix*2,g*.20f,.20f,arches?trim:Vigas,arches?Masonry:0);mesh.Box(q*(ix-.12f),y+g*.80f,0,.20f,g*.20f,iz*2-.2f,arches?trim:Vigas,arches?Masonry:0);
                }
            }
        }
        switch(form)
        {
            case 0: // Craftsman or shopkeeper: a store on the street, rooms above, one flat roof.
            {
                int floors=R()<.18f?2:1;var s=new Shell(0,0,w,d);float h=low+floors*each;Body(s,h);Front(s,R()<.66f,(R()<.5f?-1:1)*(w/2-.26f));for(int f=0;f<floors;f++){Upper(s,0,low+f*each,bays,f==0);Upper(s,1,low+f*each,bays,R()<.3f);Upper(s,2,low+f*each,d>1.35f?2:1,false);Upper(s,3,low+f*each,d>1.35f?2:1,false);}
                Course(s,low-.02f,.04f,.03f,trim,Masonry);Terrado(s,h,wall,skin,R()<.12f?1:0);break;
            }
            case 1: // House of a vecino round a court with a fountain and an orange tree.
            {
                float t=Mathf.Clamp(Min(w,d)*.25f,.44f,.62f),h=low+each;Court(t,h,2,rich>.4f,R()<.3f?1:0);var s=new Shell(0,0,w,d);Front(s,R()<.45f,0);Upper(s,0,low,bays,true);Upper(s,1,low,bays,false);Upper(s,2,low,3,false);Upper(s,3,low,3,false);Course(s,low-.02f,.045f,.03f,trim,Masonry);
                if(R()<.6f)mesh.Lathe(new(0,.2f,0),trim,Masonry,8,new(.15f,0),new(.15f,.15f),new(.11f,.15f),new(.10f,.09f));else CourtTree(0,0,R(.9f,1.4f));break;
            }
            case 2: // House of a conqueror's grandson: towers with loops at the corners, battlements, arms over the gate, a stable yard behind.
            {
                float t=Mathf.Clamp(Min(w,d)*.24f,.50f,.70f),h=low+each*1.12f;Court(t,h,2,true,1);var s=new Shell(0,0,w,d);Panel(s,0,0,-.05f,.78f,low*1.02f,.03f,trim,Masonry);Arch(s,0,0,-.05f,.44f,low*.86f,Cedro,.05f,trim);foreach(int q in new[]{-1,1}){var p=On(s,0,q*.33f,0,.06f);mesh.Lathe(p,trim.Lightened(.06f),Masonry,8,new(.05f,0),new(.04f,.08f),new(.034f,low*.84f),new(.06f,low*.94f));}
                Panel(s,0,0,low+.60f*each,.24f,.28f,.04f,trim,Masonry);Panel(s,0,0,low+.64f*each,.15f,.18f,.055f,Pick([new("8f3a2c"),new("3f5f80"),new("c39a3e")]));foreach(int q in new[]{-1,1})for(int i=0;i<(w>2.4f?2:1);i++){float u=q*(.62f+i*.50f);if(Abs(u)>w/2-.3f)continue;Reja(s,0,u,.32f,.24f,.36f,wood);IronBalcony(s,0,u,low+.06f,.44f,each*.80f,wood,trim);}IronBalcony(s,0,0,low+.06f,.56f,each*.62f,wood,trim);Upper(s,1,low,bays,false);Upper(s,2,low,3,true);Upper(s,3,low,3,true);
                float m=t+.12f,top=h+.92f;foreach(int q in new[]{-1,1}){if(q>0&&R()<.4f)continue;var l=new Shell(q*(w/2-m/2+.04f),d/2-m/2+.04f,m,m);mesh.Box(l.X,-.8f,l.Z,m,top+.8f,m,wall.Darkened(.04f),skin);Quoins(l,.1f,top,trim);for(int side=0;side<4;side++){Panel(l,side,0,h+.34f,.10f,.26f,.016f,Dark);if(side is 0 or 2 or 3)Pane(l,side,0,low+.18f,.20f,.36f,.02f,1,wood);}Course(l,top-.03f,.05f,.05f,trim,Masonry);Terrado(l,top,wall,skin,2,.05f);Battlement(l,top+.03f,.16f,wall.Lightened(.05f),skin);}
                CourtTree(-w*.05f,0,1.3f);break;
            }
            case 3: // One storey, the rooms along the street, a yard with hens and a well behind.
            {
                float b=Min(d*.60f,1.2f);var s=new Shell(0,d/2-b/2,w,b);float h=low;Body(s,h);Front(s,R()<.40f,(R()<.5f?-1:1)*w*.20f);for(int side=1;side<4;side++)Reja(s,side,0,.28f,.18f,.30f,wood);Terrado(s,h,wall,skin);foreach(int q in new[]{-1,1})LotWall(q*(w/2-.05f),s.Z-b/2,q*(w/2-.05f),-d/2+.04f,.50f,mud,mud.Lightened(.08f));LotWall(-w/2+.05f,-d/2+.04f,w/2-.05f,-d/2+.04f,.50f,mud,mud.Lightened(.08f));
                mesh.Lathe(new(-w*.22f,-.1f,-d*.26f),trim,Masonry,8,new(.13f,0),new(.13f,.24f),new(.09f,.24f),new(.09f,.1f));if(R()<.7f)CourtTree(w*.24f,-d*.28f,R(.9f,1.4f));break;
            }
            case 4: // Rooms of adobe round an earthen yard: one with a flat roof, one thatched, a sweat bath like an oven.
            {
                bool white=R()<.30f;if(white)mud=Pick(Encalado,.04f);int skn=white?Plaster:Clay;float h=R(.50f,.62f),t=Min(.95f,d*.44f);void Room(Shell s,bool thatch,int door)
                {
                    mesh.Box(s.X,-1,s.Z,s.W,1+h,s.D,mud,skn);Panel(s,door,0,-.05f,.22f,h*.80f,.014f,Vigas);Panel(s,door,0,-.05f,.17f,h*.74f,.024f,Dark);for(int side=0;side<4;side++)if(side!=door&&R()<.4f)Panel(s,side,R(-.2f,.2f),h*.42f,.10f,.12f,.014f,Dark);
                    if(thatch){HipRoof(s,h,.95f,.13f,straw,Thatch);mesh.Beam(new(s.X-Max(.06f,(s.W-s.D)/2),h+(Min(s.W,s.D)/2+.13f)*.95f,s.Z),new(s.X+Max(.06f,(s.W-s.D)/2),h+(Min(s.W,s.D)/2+.13f)*.95f,s.Z),.07f,straw.Lightened(.08f));}
                    else{BeamEnds(s,0,h-.10f,Vigas);BeamEnds(s,1,h-.10f,Vigas);mesh.Box(s.X,h,s.Z,s.W+.03f,.07f,s.D+.03f,mud.Lightened(.05f),skn);mesh.Box(s.X,h+.07f,s.Z,s.W-.10f,.012f,s.D-.10f,mud.Darkened(.10f),Clay);if(R()<.5f)for(int i=0;i<4;i++)mesh.Box(s.X+R(-.36f,.36f)*s.W,h+.08f,s.Z+R(-.3f,.3f)*s.D,.16f,.02f,.12f,Pick([new("c99a3e"),new("a5483a"),new("d9c48e"),new("8a4a35")]),CityMesh.Cloth);}
                }
                Room(new(0,-d/2+t/2,w,t),R()<.35f,0);if(w>1.35f&&d>1.45f)Room(new((R()<.5f?-1:1)*(w/2-t*.42f),d/2-(d-t)*.36f,t*.84f,(d-t)*.62f),R()<.6f,1);
                if(R()<.45f){float x=R(-.12f,.12f)*w,z=d*.32f;mesh.Dome(new(x,-.06f,z),.24f,.32f,mud.Darkened(.06f),Clay,10,4);mesh.Box(x,.0f,z+.22f,.12f,.14f,.05f,Dark);}else Jars(R(-.2f,.2f)*w,d*.28f,2);
                if(R()<.65f)foreach(int q in new[]{-1,1})LotWall(q*.16f,d/2-.03f,q*(w/2-.04f),d/2-.03f,.30f,mud.Darkened(.06f),mud);
                if(R()<.5f){var p=mesh.World(new(R(-.3f,.3f)*w,0,d*.36f));var keep=mesh.Frame;Maguey(p.X,p.Z,R(.8f,1.2f));mesh.Frame=keep;}break;
            }
            case 5: // Hut of the garden beds: walls of reed daubed with mud, a deep roof of tule.
            {
                float a=Min(w*.92f,R(1.0f,1.45f)),b=Min(d*.80f,R(.85f,1.10f)),h=R(.40f,.48f);var s=new Shell(0,-d/2+b/2+.05f,a,b);mesh.Box(s.X,-.6f,s.Z,a,.6f+h,b,R()<.5f?mud:Pick(Canes,.06f),R()<.5f?Clay:Thatch);for(int side=0;side<4;side++){float len=side<2?a:b;int n=(int)(len/.28f);for(int i=0;i<=n;i++)Panel(s,side,(i/(float)n-.5f)*(len-.04f),0,.035f,h,.016f,Vigas);}
                Panel(s,0,0,-.03f,.22f,h*.92f,.022f,Dark);bool long_=R()<.5f;if(long_)GableRoof(s,h,1.15f,.17f,straw,mud,Clay,false,Thatch,verge:.10f);else HipRoof(s,h,1.15f,.17f,straw,Thatch);if(R()<.6f)Jars(a*.36f,s.Z+b/2+.18f,2);if(R()<.4f){foreach(int i in new[]{0,1,2,3})mesh.Beam(new(-a*.45f+i*.14f,-.05f,s.Z+b/2+.34f),new(-a*.45f+i*.14f,.32f,s.Z+b/2+.34f),.02f,Vigas);mesh.Beam(new(-a*.5f,.26f,s.Z+b/2+.34f),new(-a*.5f+.56f,.26f,s.Z+b/2+.34f),.018f,Vigas);}break;
            }
            case 6: // Cloth works or a yard of many households: a shut street front, long galleries inside, wool and dyed cloth on the lines.
            {
                float t=Mathf.Clamp(Min(w,d)*.22f,.42f,.54f),h=low+each;Court(t,h,2,false,0);var s=new Shell(0,0,w,d);Front(s,false,0);Upper(s,0,low,bays,false);Upper(s,1,low,bays,false);Upper(s,2,low,2,false);Upper(s,3,low,2,false);float ix=w/2-t-.12f,iz=d/2-t-.12f;
                for(int k=0;k<2;k++){Vector3 a=new(-ix,.78f,(k-.5f)*iz*.8f),b=new(ix,.78f,(k-.5f)*iz*.8f+.1f);mesh.Beam(a,b,.010f,Dark);for(int i=0;i<5;i++){var p=a.Lerp(b,(i+.5f)/5);float l=R(.26f,.42f),q=ix*.17f;var c=Pick([new("a5313c"),new("35557c"),new("e2d8bf"),new("7a5a3c"),new("c08a3a")]);mesh.Face(p+new Vector3(-q,-l,0),p+new Vector3(q,-l,0),p+new Vector3(q,0,0),p+new Vector3(-q,0,0),c,CityMesh.Cloth);mesh.Face(p+new Vector3(q,-l,-.01f),p+new Vector3(-q,-l,-.01f),p+new Vector3(-q,0,-.01f),p+new Vector3(q,0,-.01f),c.Darkened(.08f),CityMesh.Cloth);}}break;
            }
            case 7: // Farm of the shore: a white house with a gallery, a threshing floor, a granary like a tower.
            {
                float b=Min(d*.42f,1.1f);wall=Encalado[2];skin=Plaster;red=false;var s=new Shell(0,-d/2+b/2,w,b);mesh.Box(0,-1.2f,s.Z,w,1.2f+low,b,wall,Plaster);Terrado(s,low,wall,Plaster);LeanTo(0,s.Z+b/2+.24f,w*.9f,.52f,low*.74f,low*.94f,Pick(MoorTile,.06f));for(int i=0;i<=5;i++)mesh.Beam(new((i/5f-.5f)*w*.86f,-.1f,s.Z+b/2+.44f),new((i/5f-.5f)*w*.86f,low*.76f,s.Z+b/2+.44f),.05f,Cedro);for(int i=0;i<3;i++)Pane(s,0,(i-1)*w*.28f,.02f+(i==1?0:.24f),.20f,i==1?.52f:.30f,.02f,2,wood);
                var g=new Shell(w/2-.36f,d/2-.42f,.66f,.66f);mesh.Box(g.X,-1,g.Z,.66f,2.0f,.66f,mud,Clay);HipRoof(g,1.0f,.9f,.10f,straw,Thatch);foreach(int q in new[]{-1,1})LotWall(q*(w/2-.04f),s.Z+b/2,q*(w/2-.04f),d/2-.03f,.42f,mud,mud.Lightened(.06f));LotWall(-w/2+.04f,d/2-.03f,w/2-.04f,d/2-.03f,.42f,mud,mud.Lightened(.06f));mesh.Lathe(new(-w*.16f,-.04f,d*.18f),new("c2b48c"),Paving,14,new(.46f,0),new(.46f,.07f),new(.01f,.075f));break;
            }
            default: // One long low room of adobe with a flat roof.
            {
                var s=new Shell(0,-.08f,w,d-.16f);float h=R(.54f,.64f);mesh.Box(0,-1,s.Z,w,1+h,s.D,mud,Clay);BeamEnds(s,0,h-.10f,Vigas);BeamEnds(s,1,h-.10f,Vigas);mesh.Box(0,h,s.Z,w+.03f,.08f,s.D+.03f,mud.Lightened(.05f),Clay);mesh.Box(0,h+.08f,s.Z,w-.10f,.012f,s.D-.10f,mud.Darkened(.10f),Clay);for(int i=0;i<2;i++){float u=(i-.5f)*w*.48f;Panel(s,0,u,-.05f,.23f,h*.82f,.014f,Vigas);Panel(s,0,u,-.05f,.17f,h*.76f,.024f,i==0?Cedro:Dark);}for(int side=1;side<4;side++)Panel(s,side,0,h*.42f,.11f,.13f,.014f,Dark);
                if(R()<.35f)LeanTo(0,d/2+.06f,w*.6f,.40f,h*.72f,h*.92f,straw,Thatch);if(R()<.5f)Jars(w*.42f,d/2+.05f,2);break;
            }
        }
    }
}
