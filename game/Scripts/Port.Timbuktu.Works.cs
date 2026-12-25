using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Mosques of clay, the kasbah of the pasha, salt, camels and river boats of Timbuktu.
internal sealed partial class Port
{
    // Rows of acacia poles left in a wall: scaffolding for the masons who plaster it again every year.
    private void Toron(Shell s,float lean,float y,int across,float reach,int sides=15)
    {
        var t=Drawn(s,y,lean);for(int side=0;side<4;side++){if((sides>>side&1)==0)continue;float len=side<2?t.W:t.D;for(int i=0;i<across;i++){float u=((i+.5f)/across-.5f)*len*.86f;mesh.Beam(On(t,side,u,y,-.05f),On(t,side,u+R(-.01f,.01f),y+R(-.01f,.02f),reach*R(.85f,1.1f)),.046f,Acacia.Darkened(R(0,.2f)));}}
    }
    // Tower of clay that narrows as it climbs, in one or more steps, a worn point with an ostrich egg on top.
    private void ClayMinaret(float x,float z,float y,float w,float h,int steps,Color clay,float lean=.10f)
    {
        float at=y,wide=w,left=h;
        for(int k=0;k<steps;k++)
        {
            float tall=k==steps-1?left:left*(steps==2?.72f:.56f);var s=new Shell(x,z,wide,wide);ClayBlock(s,at,tall,clay.Lightened(.02f*k),k==steps-1?.12f:.08f,lean,wide*.16f,k==0?.8f:0);
            var up=mesh.Frame;mesh.Frame=up*new Transform3D(Basis.Identity,new(0,at,0));int rows=Math.Max(1,(int)Round(tall/.62f));for(int i=0;i<rows;i++)Toron(s,lean,(i+.62f)*tall/rows,Math.Max(2,(int)(wide/.30f)),.20f);
            for(int side=0;side<4;side++){Panel(Drawn(s,tall*.80f,lean),side,0,tall*.80f,.11f,.20f,.010f,Dark);if(k==0)Panel(Drawn(s,tall*.42f,lean),side,0,tall*.42f,.09f,.15f,.010f,Dark);}
            foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1}){float e=wide/2-lean*tall-.07f;mesh.Lathe(new(x+a*e,tall+.05f,z+b*e),clay.Lightened(.05f),Clay,7,new(.075f,0),new(.055f,.12f),new(.012f,.22f));}
            mesh.Frame=up;left-=tall;at+=tall;wide=(wide-2*lean*tall)*.66f;
        }
        float r=wide/.66f*.36f;mesh.Lathe(new(x,at,z),clay.Lightened(.04f),Clay,10,new(r,0),new(r*.86f,r*1.1f),new(r*.42f,r*2.2f),new(.035f,r*2.9f));mesh.Dome(new(x,at+r*2.85f,z),.055f,.12f,new("ece6d6"),Plaster,8,4);
    }
    // Hall on rows of clay pillars: buttresses run up its sides and end in worn points above the parapet.
    private void ClayHall(Shell s,float h,Color clay,int sides,float bay,bool doors=true)
    {
        ClayBlock(s,0,h,clay,.15f,.05f,.06f);var pale=clay.Lightened(.06f);
        for(int side=0;side<4;side++)
        {
            if((sides>>side&1)==0)continue;float len=side<2?s.W:s.D;int n=Math.Max(2,(int)Round(len/bay));
            for(int i=0;i<=n;i++)Rib(s,side,(i/(float)n-.5f)*(len-.20f),0,h+.12f,.23f,.20f,pale,.19f,.05f);
            for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*(len-.20f);if(doors&&i%3==1)Arch(Drawn(s,0,.05f),side,u,-.02f,.26f,.60f,Acacia,.016f,Alhor[0]);else if(R()<.6f)Panel(Drawn(s,h*.66f,.05f),side,u,h*.66f,.13f,.13f,.012f,Dark);
                foreach(int q in new[]{-1,1})mesh.Lathe(On(Drawn(s,h,.05f),side,u+q*len/n*.16f,h+.13f,-.06f),pale,Clay,6,new(.05f,0),new(.035f,.06f),new(.008f,.12f));}
        }
        // Clay is laid on the roof in low swells between the beams; pots close the holes that let hot air out.
        var roof=clay.Lerp(new("c2ab84"),.5f);bool along=s.W>=s.D;float a=along?s.D:s.W,l=(along?s.W:s.D)-.42f;int m=(int)(a/.52f);
        for(int i=1;i<m;i++){float v=(i/(float)m-.5f)*(a-.2f);if(along)mesh.Box(s.X,h-.01f,s.Z+v,l,.05f,.10f,roof.Darkened(.05f),Clay);else mesh.Box(s.X+v,h-.01f,s.Z,.10f,.05f,l,roof.Darkened(.05f),Clay);}
        for(int i=0;i<(int)(s.W*s.D*.7f);i++)mesh.Lathe(new(s.X+R(-.42f,.42f)*s.W,h,s.Z+R(-.42f,.42f)*s.D),new("a5603c"),Clay,7,new(.055f,0),new(.045f,.08f),new(.01f,.10f));
        Gutters(s,h,clay);
    }
    private void Arcade(Shell s,int side,float len,float h,Color clay,float bay=.62f){int n=Math.Max(2,(int)Round(len/bay));for(int i=0;i<n;i++)Arch(Drawn(s,0,.05f),side,((i+.5f)/n-.5f)*len,.0f,len/n*.62f,h*.70f,Hollow,.018f,clay.Lightened(.08f));}

    // The great mosque as the qadi al-Aqib enlarged it after 1570: a broad hall of pillars towards Mecca, open courts behind it,
    // the tall tower in the wall of the inner court and a smaller one at the outer gate. Mecca lies on local -z.
    private void Djinguereber(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);var clay=new Color("b59a74");const float h=1.42f;
        ClayHall(new(0,-1.75f,9.0f,3.9f),h,clay,0b1111,.82f);
        ClayHall(new(0,2.95f,9.0f,1.15f),h*.82f,clay.Darkened(.02f),0b0001,.82f);Arcade(new(0,2.95f,9.0f,1.15f),1,5.6f,h*.8f,clay);
        foreach(int q in new[]{-1,1}){var wing=new Shell(q*3.95f,1.28f,1.1f,2.5f);ClayHall(wing,h*.82f,clay.Lightened(.01f),q>0?0b0100:0b1000,.80f);Arcade(wing,q>0?3:2,2.1f,h*.8f,clay);}
        ClayHall(new(1.05f,1.28f,.72f,2.4f),h*.80f,clay.Lightened(.02f),0,.8f);Arcade(new(1.05f,1.28f,.72f,2.4f),2,2.1f,h*.78f,clay);Arcade(new(1.05f,1.28f,.72f,2.4f),3,2.1f,h*.78f,clay);
        Arcade(new(0,-1.75f,9.0f,3.9f),0,6.6f,h*.86f,clay);mesh.Box(0,-.06f,1.28f,6.9f,.09f,2.5f,new("cdb88f"),Clay);
        ClayMinaret(2.35f,.55f,0,1.42f,4.1f,2,clay.Lightened(.03f));ClayMinaret(-3.85f,3.0f,.4f,.86f,1.9f,1,clay);
        // Prayer niche: a half round tower with a cone over it, and two little ones beside it.
        foreach(var (u,k) in new[]{(0f,1f),(-1.5f,.62f),(1.5f,.62f)})mesh.Lathe(new(u,-.4f,-3.72f),clay.Lightened(.04f),Clay,12,new(.50f*k,0),new(.44f*k,.4f+h*.98f),new(.32f*k,.4f+h*(1.05f+.30f*k)),new(.06f*k,.4f+h*(1.10f+.72f*k)),new(.01f,.4f+h*(1.12f+.76f*k)));
        mesh.Dome(new(0,h*1.86f,-3.72f),.05f,.11f,new("ece6d6"),Plaster,8,4);Stamp(mask,new(x,z),9.6f,2);
        for(int i=0;i<16;i++){var p=mesh.World(new(R(-3.1f,3.1f),.04f,R(.3f,2.2f)));Stand(p,yaw+PI+R(-.6f,.6f));}
    }
    // Sankore, whose court has the measure of the Kaaba: four ranges round it and a tower like a pyramid.
    private void Sankore(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);var clay=new Color("bda27c");const float h=1.24f;
        ClayHall(new(0,-2.05f,6.4f,2.3f),h,clay,0b1110,.80f);Arcade(new(0,-2.05f,6.4f,2.3f),0,3.7f,h*.86f,clay);
        ClayHall(new(0,2.6f,6.4f,1.1f),h*.86f,clay.Darkened(.02f),0b0001,.80f);Arcade(new(0,2.6f,6.4f,1.1f),1,3.7f,h*.8f,clay);
        foreach(int q in new[]{-1,1}){var wing=new Shell(q*2.65f,.58f,1.1f,3.1f);ClayHall(wing,h*.86f,clay.Lightened(.01f),q>0?0b0100:0b1000,.78f);Arcade(wing,q>0?3:2,2.6f,h*.8f,clay);}
        mesh.Box(0,-.06f,.58f,4.2f,.09f,3.0f,new("cdb88f"),Clay);
        ClayMinaret(2.45f,-.75f,0,1.95f,3.55f,1,clay.Lightened(.03f),.19f);
        mesh.Lathe(new(0,-.4f,-3.22f),clay.Lightened(.04f),Clay,12,new(.46f,0),new(.40f,.4f+h),new(.28f,.4f+h*1.3f),new(.05f,.4f+h*1.7f),new(.01f,.4f+h*1.75f));Stamp(mask,new(x,z),7.4f,2);
        // Masters sit against the wall with their pupils in a ring before them.
        foreach(var (u,v) in new[]{(-1.1f,.2f),(.6f,1.0f),(-.8f,1.5f)})for(int k=0;k<7;k++){float a=Tau*k/7;var p=mesh.World(new(u+.34f*Cos(a),.04f,v+.34f*Sin(a)));Enrol(Meet(Manner.Sits),p,yaw+Atan2(-Cos(a),-Sin(a)));}
    }
    private void SidiYahya(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);var clay=new Color("ad9470");const float h=1.18f;ClayHall(new(0,-.85f,4.6f,2.2f),h,clay,0b1110,.76f);Arcade(new(0,-.85f,4.6f,2.2f),0,3.8f,h*.86f,clay);
        ClayBlock(new(0,1.95f,4.6f,.18f),0,.72f,clay,.04f,.03f,.04f);foreach(int q in new[]{-1,1})ClayBlock(new(q*2.21f,1.1f,.18f,1.7f),0,.72f,clay,.04f,.03f,.04f);
        ClayMinaret(-1.55f,1.05f,0,1.30f,2.7f,1,clay.Lightened(.05f),.04f);StuddedDoor(new(.4f,1.95f,1.2f,.30f),0,.40f,.66f,Alhor[2]);Stamp(mask,new(x,z),5.2f,2);
    }
    private void MarketMosque(float x,float z,float yaw,float k=1)
    {
        mesh.At(Surface(x,z),yaw);var clay=Pick(Banco,.04f);float h=1.04f;ClayHall(new(0,-.3f*k,2.7f*k,1.7f*k),h,clay,0b1111,.68f);ClayMinaret(.86f*k,.98f*k,0,.80f*k,2.0f*k,1,clay.Lightened(.04f),.09f);
        mesh.Lathe(new(0,-.4f,-1.18f*k),clay,Clay,10,new(.30f,0),new(.26f,.4f+h),new(.05f,.4f+h*1.5f),new(.01f,.4f+h*1.55f));Stamp(mask,new(x,z),3.0f,2);
    }

    // The kasbah of Mahmud Pasha: clay walls with stepped merlons, square towers, the pasha's hall, barracks and a magazine for powder.
    private void Kasbah(float x,float z,float yaw,float w,float d)
    {
        mesh.At(Surface(x,z),yaw);var clay=new Color("b08a63");const float h=1.55f,thick=.42f;var red=new Color("a3231d");
        void Merlons(Shell s,float y){for(int side=0;side<4;side++){float len=side<2?s.W:s.D;int n=(int)(len/.30f);for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*(len-.06f);var p=On(s,side,u,y,-.05f);bool f=side<2;mesh.Box(p.X,p.Y,p.Z,f?.17f:.09f,.11f,f?.09f:.17f,clay.Lightened(.04f),Clay);mesh.Box(p.X,p.Y+.11f,p.Z,f?.08f:.09f,.08f,f?.09f:.08f,clay.Lightened(.06f),Clay);}}}
        void Tower(float u,float v,float t,float a){var s=new Shell(u,v,a,a);ClayBlock(s,0,t,clay.Darkened(.02f),.08f,.05f,.05f,1.0f);Merlons(Drawn(s,t,.05f),t+.08f);for(int side=0;side<4;side++)foreach(int q in new[]{-1,1})Panel(Drawn(s,t*.62f,.05f),side,q*a*.22f,t*.62f,.07f,.22f,.012f,Dark);}
        void Wall(float cx,float cz,float l,bool turned){var s=turned?new Shell(cx,cz,thick,l):new Shell(cx,cz,l,thick);ClayBlock(s,0,h,clay,.05f,.04f,.03f,1.0f);Merlons(Drawn(s,h,.04f),h+.05f);int n=(int)(l/1.5f);for(int i=1;i<n;i++)foreach(int q in new[]{0,1})Rib(s,turned?2+q:q,(i/(float)n-.5f)*l,0,h*.86f,.30f,.16f,clay.Lightened(.03f),0,.04f);}
        const float gate=1.5f;foreach(int q in new[]{-1,1})Wall(q*(w/4+gate/4),d/2,w/2-gate/2,false);Wall(0,-d/2,w,false);Wall(w/2,0,d,true);Wall(-w/2,0,d,true);
        foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})Tower(a*w/2,b*d/2,2.35f,1.35f);foreach(int q in new[]{-1,1}){Tower(q*(gate/2+.30f),d/2,2.15f,.92f);Tower(0+q*w*.0f,-d/2,2.0f,1.0f);}
        var g=new Shell(0,d/2,gate-.1f,.70f);ClayBlock(new(g.X,g.Z,g.W,g.D),1.05f,.75f,clay.Lightened(.03f),.05f,0,.02f,0);Merlons(g,1.85f);Arch(g,0,0,-.05f,.86f,1.12f,Hollow,.02f,Alhor[1]);Panel(g,0,0,1.30f,.95f,.22f,.03f,new("4f6a5c"));foreach(int q in new[]{-1,1}){Arch(g,0,q*.44f,1.0f,.10f,.2f,Hollow,.03f);}
        // The hall of the pasha with an arcade towards the court; barracks along the walls; stables of matting.
        var hall=new Shell(w*.14f,-d*.24f,w*.46f,d*.30f);ClayBlock(hall,0,1.70f,clay.Lightened(.07f),.12f,.03f);Merlons(Drawn(hall,1.7f,.03f),1.82f);int bays=5;for(int i=0;i<bays;i++){float u=((i+.5f)/bays-.5f)*hall.W*.92f;Ogive(Drawn(hall,0,.03f),0,u,.0f,hall.W/bays*.60f,.92f,Hollow,.03f,Alhor[2]);MoorishLight(hall,0,u,1.12f,.17f,.30f,new("4f6a5c"));}Lights(hall,2,1.1f,3,.13f,.22f,0);Lights(hall,3,1.1f,3,.13f,.22f,0);
        var tower=new Shell(w*.31f,-d*.30f,1.1f,1.1f);ClayBlock(tower,0,2.75f,clay.Lightened(.05f),.10f,.04f);Merlons(Drawn(tower,2.75f,.04f),2.85f);Lights(tower,0,2.2f,1,.18f,.3f,0);Lights(tower,2,2.2f,1,.18f,.3f,0);Banner(tower.X,2.8f,tower.Z,1.9f,red);
        foreach(var b in new[]{new Shell(-w/2+.95f,-d*.05f,.95f,d*.66f),new Shell(w/2-.90f,d*.16f,.85f,d*.40f)}){ClayBlock(b,0,.86f,clay.Lightened(.04f),.10f);int side=b.X<0?2:3;int n=(int)(b.D/.7f);for(int i=0;i<n;i++)Panel(Drawn(b,0),side,((i+.5f)/n-.5f)*b.D*.92f,-.02f,.22f,.52f,.012f,Dark);Gutters(b,.86f,clay);}
        mesh.Lathe(new(-w*.16f,-.2f,-d*.30f),clay,Clay,14,new(.62f,0),new(.58f,.9f),new(.46f,1.2f),new(.20f,1.42f),new(.02f,1.48f));Panel(new(-w*.16f,-d*.30f,1.16f,1.16f),0,0,0,.26f,.5f,.02f,Acacia);
        SkinTent(-w*.12f,d*.16f,.2f,1.5f,1.1f,new("ded3b8"));SkinTent(w*.10f,d*.22f,-.1f,1.4f,1.0f,new("d6c8a6"));foreach(float u in new[]{-.34f,-.20f,.20f,.34f})Gun(u*w,0,d/2-.95f,0,.9f);foreach(int q in new[]{-1,1})Gun(q*1.05f,.0f,d/2+.85f,q*.15f,1.0f);
        foreach(int q in new[]{-1,1})Banner(q*(gate/2+.30f),2.2f,d/2,1.25f,q<0?red:new Color("e8e0cc"));
        for(int i=0;i<26;i++)Stand(mesh.World(new(R(-.30f,.34f)*w,.02f,R(-.02f,.40f)*d)),R(0,Tau));Stamp(mask,new(x,z),Max(w,d),2);
    }

    // Slabs of rock salt from Taoudenni, stood on edge in rows and lashed with thongs.
    private void SaltSlabs(float x,float z,float turn,int rows,int each)
    {
        var keep=mesh.Frame;mesh.Frame=keep*new Transform3D(new Basis(Vector3.Up,turn),new(x,0,z));
        for(int r=0;r<rows;r++)for(int i=0;i<each;i++){float u=(i-each*.5f)*.048f,v=(r-(rows-1)*.5f)*.34f;var c=new Color("dcd8d0").Darkened(R(0,.14f));mesh.Box(u,-.02f,v,.034f,R(.13f,.15f),.29f,c,Masonry);if(i%4==0)mesh.Beam(new(u,.135f,v-.10f),new(u+.15f,.135f,v-.10f),.010f,Dark);}
        for(int i=0;i<3;i++)mesh.Box(R(-.1f,.1f),.13f+i*.036f,R(-.1f,.1f),.30f,.032f,.13f,new Color("d6d2ca").Darkened(R(0,.1f)),Masonry);mesh.Frame=keep;
    }
    // Kola, gold dust, books, cloth and copper laid out on mats under low roofs of matting.
    private void MatStall(float x,float z,float yaw,int kind)
    {
        mesh.At(Surface(x,z),yaw);float w=R(1.0f,1.35f),d=R(.62f,.80f);var mat=Pick(Matting,.06f);foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})mesh.Beam(new(a*w*.44f,-.15f,b*d*.40f),new(a*w*.44f,b>0?.44f:.50f,b*d*.40f),.026f,Acacia);
        for(int i=0;i<4;i++){float x0=(i/4f-.5f)*w*1.08f,x1=((i+1)/4f-.5f)*w*1.08f,g=.02f*(i%2);var c=mat.Darkened(.05f*(i%2));mesh.Face(new(x0,.43f+g,d*.5f),new(x1,.45f-g,d*.5f),new(x1,.52f-g,-d*.5f),new(x0,.50f+g,-d*.5f),c,Thatch);mesh.Face(new(x1,.44f-g,d*.5f),new(x0,.42f+g,d*.5f),new(x0,.49f+g,-d*.5f),new(x1,.51f-g,-d*.5f),c.Darkened(.35f),Thatch);}
        mesh.Box(0,-.02f,.05f,w*.86f,.035f,d*.62f,Pick(Matting,.05f),Thatch);
        if(kind==0)SaltSlabs(0,.05f,PI/2,2,7);
        else if(kind==1)for(int i=0;i<8;i++){float u=((i%4+.5f)/4-.5f)*w*.76f,v=(i/4-.3f)*d*.34f;mesh.Box(u,.015f,v,.13f,.035f+.02f*(i%3),.09f,Pick([new("7a3a2a"),new("5a3426"),new("8c6a3a"),new("4a3a30")],.06f),Cloth);mesh.Box(u,.05f+.02f*(i%3),v,.12f,.012f,.08f,new("e2d6b8"),Cloth);}
        else if(kind==2)for(int i=0;i<7;i++){float u=((i+.5f)/7-.5f)*w*.80f;Tube(Pick(Cotton,.06f),Cloth,7,(new(u,.05f,-.16f),.004f,.004f),(new(u,.05f,-.16f),.034f,.034f),(new(u,.05f,.20f),.034f,.034f),(new(u,.05f,.20f),.004f,.004f));}
        else if(kind==3)for(int i=0;i<6;i++)Pannier(((i%3+.5f)/3-.5f)*w*.76f,.01f,(i/3-.35f)*d*.40f,R(.065f,.085f),Pick([new("8a2f34"),new("c99a4a"),new("a8763a"),new("d6c08a"),new("6a4a2a")],.06f));
        else for(int i=0;i<7;i++){float k=R(.8f,1.2f),u=((i+.5f)/7-.5f)*w*.80f;mesh.Lathe(new(u,.01f,R(-.10f,.18f)),Pick([new("a5603c"),new("7d4a34"),new("b9793a"),new("c98a4a")],.05f),Clay,9,new(.03f*k,0),new(.062f*k,.055f*k),new(.05f*k,.10f*k),new(.026f*k,.12f*k),new(.034f*k,.145f*k));}
        var seller=mesh.World(new(R(-.2f,.2f),.0f,-d*.18f));Enrol(Meet(Manner.Sits),seller,yaw+R(-.3f,.3f));
    }
    // Donkeys carry what comes up from the river, for the camels cannot stand the wet ground.
    private void Donkey(Vector2 at,float yaw,bool load)
    {
        mesh.At(Surface(at.X,at.Y),yaw);var hide=Pick([new("8a7a68"),new("6f6054"),new("a3927c"),new("5c4a3e")],.05f);var pale=hide.Lightened(.35f);Legs(hide.Darkened(.05f),Dark,-.090f,.085f,.030f,.155f,.012f);
        Tube(hide,Cloth,8,(new(-.130f,.190f,0),.008f,.010f),(new(-.118f,.188f,0),.032f,.036f),(new(-.070f,.186f,0),.040f,.044f),(new(0,.180f,0),.040f,.044f),(new(.070f,.186f,0),.037f,.044f),(new(.108f,.200f,0),.022f,.032f));
        Tube(hide,Cloth,7,(new(.085f,.196f,0),.024f,.034f),(new(.130f,.248f,0),.018f,.026f),(new(.150f,.282f,0),.017f,.022f));Tube(hide,Cloth,6,(new(.138f,.290f,0),.014f,.016f),(new(.160f,.284f,0),.020f,.022f),(new(.200f,.252f,0),.014f,.016f));Tube(pale,Cloth,6,(new(.198f,.253f,0),.014f,.016f),(new(.214f,.240f,0),.012f,.012f),(new(.218f,.236f,0),.002f,.002f));
        foreach(int q in new[]{-1,1})mesh.Beam(new(.146f,.300f,q*.012f),new(.136f,.350f,q*.026f),.014f,hide.Darkened(.15f));Tail(hide,Dark,-.128f,.190f,.10f);
        if(!load)return;var sack=Pick([new("cdbb95"),new("b9a57d"),new("a08a5e")],.05f);foreach(int q in new[]{-1,1})Tube(sack,Cloth,8,(new(-.085f,.185f,q*.078f),.008f,.014f),(new(-.078f,.185f,q*.078f),.034f,.056f),(new(.055f,.185f,q*.078f),.034f,.056f),(new(.062f,.185f,q*.078f),.008f,.014f));mesh.Box(-.01f,.222f,0,.12f,.022f,.10f,Pick(Cotton,.05f),Cloth);
    }
    // Long boat of the Sorko: planks sewn with cord, both ends drawn out, a cabin of bent mats amidships.
    private void NigerBoat(float x,float z,float yaw,float k,int load)
    {
        mesh.At(new(x,.0f,z),yaw);var hull=Pick([new("4f3d2e"),new("5c4634"),new("40332a"),new("6b513b")],.06f);const int n=16;
        Vector3 P(int i,float side,float y){float t=i/(float)n*2-1,b=.30f*Pow(1-Pow(Abs(t),2.3f),.75f)+.012f;float sheer=.34f*Pow(Abs(t),3.2f);return new Vector3(t*2.35f*(y>0?1:.93f),y+sheer,side*b*(y>0?1:.70f))*k;}
        for(int i=0;i<n;i++)
        {
            foreach(int q in new[]{-1,1}){Vector3 a=P(i,q,-.14f),b=P(i+1,q,-.14f),c=P(i+1,q,.19f),e=P(i,q,.19f),f=P(i,q*.84f,.175f),g=P(i+1,q*.84f,.175f);if(q>0){mesh.Face(a,b,c,e,hull);mesh.Face(e,c,g,f,hull.Lightened(.18f));mesh.Face(f,g,P(i+1,q*.8f,.02f),P(i,q*.8f,.02f),hull.Darkened(.25f));}else{mesh.Face(b,a,e,c,hull);mesh.Face(c,e,f,g,hull.Lightened(.18f));mesh.Face(g,f,P(i,q*.8f,.02f),P(i+1,q*.8f,.02f),hull.Darkened(.25f));}}
            mesh.Face(P(i,.82f,.03f),P(i+1,.82f,.03f),P(i+1,-.82f,.03f),P(i,-.82f,.03f),hull.Darkened(.15f));
            if(i is 3 or 12)foreach(int q in new[]{-1,1}){var m=P(i,q*1.01f,.10f);mesh.Beam(m,m+Vector3.Right*.26f*k,.055f*k,new("a08a5c"));mesh.Beam(m+Vector3.Right*.26f*k,m+Vector3.Right*.40f*k,.055f*k,new("6e3a2c"));}
        }
        if(load!=2)for(int part=0;part<(load==1?2:1);part++)
        {
            float u0=part==0?-.95f:.25f,u1=u0+(load==1?1.0f:1.35f);for(int i=0;i<8;i++){float a=PI*i/8,b=PI*(i+1)/8;Vector3 Q(float t,float u)=>new Vector3(u,.16f+.44f*Sin(t),.31f*Cos(t))*k;var c=Matting[(i+part)%4].Darkened(R(0,.08f));mesh.Face(Q(a,u0),Q(b,u0),Q(b,u1),Q(a,u1),c,Thatch);mesh.Face(Q(b,u0),Q(a,u0),Q(a,u1),Q(b,u1),c.Darkened(.45f),Thatch);}
            foreach(float u in new[]{u0+.02f,(u0+u1)/2,u1-.02f})for(int i=0;i<8;i++){float a=PI*i/8,b=PI*(i+1)/8;mesh.Beam(new Vector3(u,.17f+.445f*Sin(a),.315f*Cos(a))*k,new Vector3(u,.17f+.445f*Sin(b),.315f*Cos(b))*k,.022f*k,Acacia);}
        }
        for(int i=0;i<10;i++){float u=(load==2?R(-1.3f,1.3f):i%2==0?R(.60f,1.35f):R(-1.55f,-1.1f))*k,v=R(-.13f,.13f)*k;if(load==1)mesh.Dome(new(u,.05f*k,v),.12f*k,.18f*k,new("b9a57d"),Cloth,7,3);else if(i%3==0)mesh.Lathe(new(u,.05f*k,v),new("a5603c"),Clay,8,new(.05f*k,0),new(.10f*k,.09f*k),new(.05f*k,.18f*k),new(.06f*k,.20f*k));else mesh.Dome(new(u,.05f*k,v),.12f*k,.15f*k,Pick([new("cdbb95"),new("a08a5e"),new("8c4a32")],.05f),Cloth,7,3);}
        foreach(float u in load==2?new[]{-1.75f,.2f,1.6f}:new[]{-1.80f,1.62f}){float s=PI*0;var p=new Vector3(u,.10f+.34f*Pow(Abs(u/2.35f),3.2f),0)*k;Stand(mesh.World(p),yaw+PI/2+s);mesh.Beam(p+new Vector3(.03f,.20f,.06f),p+new Vector3(.55f*(u<0?-1:1),-.28f,.34f)*k,.018f,Acacia);}
        if(load==0){var foot=new Vector3(.55f,.06f,0)*k;mesh.Beam(foot,foot+Vector3.Up*1.5f*k,.036f*k,Acacia);var c=Pick(Matting,.05f);float l=.42f*k,hy=1.42f*k;for(int i=0;i<4;i++){float y0=hy-i*.24f*k,y1=y0-.24f*k,b0=.05f*Sin(PI*i/4f)*k,b1=.05f*Sin(PI*(i+1)/4f)*k;Vector3 a=new(foot.X-b1-.02f,y1,l),b=new(foot.X-b1-.02f,y1,-l),e=new(foot.X-b0-.02f,y0,l),f=new(foot.X-b0-.02f,y0,-l);mesh.Face(b,a,e,f,c.Darkened(.05f*(i%2)),Thatch);mesh.Face(a,b,f,e,c.Darkened(.12f),Thatch);}mesh.Beam(new(foot.X,hy,-l*1.1f),new(foot.X,hy,l*1.1f),.026f*k,Acacia);}
    }
    // Four ranges of clay shops round a court, deep arcades inside, mats and salt under the open sky.
    private void SahelMarket()
    {
        const float w=6.9f,d=5.0f,h=1.12f;var clay=Banco[4];mesh.Box(0,-.3f,-.1f,w,.34f,d,new("cdb88f"),Clay);
        var back=new Shell(0,-1.95f,w,1.3f);var front=new Shell(0,1.78f,w,1.25f);ClayHall(back,h,clay,0b0010,.76f,false);ClayHall(front,h,clay,0b0001,.76f);Arcade(back,0,w-2.4f,h*.86f,clay);Arcade(front,1,w-2.4f,h*.86f,clay);
        foreach(int q in new[]{-1,1}){var side=new Shell(q*(w/2-.6f),-.08f,1.2f,2.5f);ClayHall(side,h,clay.Lightened(.02f),q>0?0b0100:0b1000,.76f,false);Arcade(side,q>0?3:2,2.2f,h*.86f,clay);}
        foreach(int q in new[]{-1,1})ClayMinaret(q*.86f,2.05f,0,.66f,2.0f,1,clay.Lightened(.05f),.08f);StuddedDoor(new(0,1.78f,w,1.36f),0,.66f,.92f,Alhor[2]);
        for(int i=0;i<4;i++)
        {
            float x=(i-1.5f)*1.05f,z=(i%2-.5f)*.9f;foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})mesh.Beam(new(x+a*.36f,0,z+b*.26f),new(x+a*.36f,.66f,z+b*.26f),.03f,Acacia);
            var mat=Pick(Matting,.05f);Vector3 A=new(x-.44f,.66f,z+.33f),B=new(x+.44f,.68f,z+.33f),C=new(x+.44f,.70f,z-.33f),E=new(x-.44f,.68f,z-.33f);mesh.Face(A,B,C,E,mat,Thatch);mesh.Face(E,C,B,A,mat.Darkened(.3f),Thatch);
            for(int k=0;k<4;k++)if(i%2==0)mesh.Box(x+(k-1.5f)*.17f,.03f,z,.14f,.10f+.05f*(k%2),.34f,new("d9d6cc"),Plaster);else mesh.Dome(new(x+(k-1.5f)*.18f,.02f,z),.10f,.14f,Pick([new("b9a57d"),new("a99470")],.06f),Cloth,7,3);
        }
    }
    // Hall of books after the pattern of Sankore: pillars, a walled court and one tapering tower.
    private void SahelSchool()
    {
        var clay=Banco[2];const float h=1.42f;mesh.Box(0,-.45f,.1f,6.2f,.47f,5.0f,new("cdb88f"),Clay);
        var hall=new Shell(0,-1.15f,5.8f,2.3f);ClayHall(hall,h,clay,0b1110,.78f,false);Arcade(hall,0,4.8f,h*.86f,clay);
        ClayBlock(new(0,2.35f,5.8f,.20f),0,.80f,clay,.04f,.03f,.04f);foreach(int q in new[]{-1,1})ClayBlock(new(q*2.80f,1.15f,.20f,2.3f),0,.80f,clay,.04f,.03f,.04f);
        ClayMinaret(-1.85f,.55f,0,1.36f,3.5f,1,clay.Lightened(.04f),.13f);ClayMinaret(2.45f,2.0f,0,.74f,1.8f,1,clay,.08f);StuddedDoor(new(.3f,2.35f,1.4f,.36f),0,.52f,.82f,Alhor[2]);
    }
    // Rows of bricks drying in the sun beside the pit the clay is dug from.
    private void BrickYard(float x,float z,float yaw,int rows,int each)
    {
        mesh.At(Surface(x,z),yaw);for(int r=0;r<rows;r++){float v=(r-(rows-1)*.5f)*.30f;for(int i=0;i<each;i++)if(R()<.93f)mesh.Box((i-each*.5f)*.125f,-.02f,v+R(-.006f,.006f),.095f,.055f,.17f,Pick(Banco,.05f).Darkened(r>rows/2?.12f:0),Clay);}
        for(int k=0;k<3;k++)for(int j=0;j<4-k;j++)mesh.Box((each*.5f+2.2f)*.125f,-.02f+k*.055f+0*j,(j-(3-k)*.5f)*.20f,.36f,.05f,.18f,Pick(Banco,.05f),Clay);mesh.Dome(new(-(each*.5f+3)*.125f,-.05f,0),.34f,.24f,new("7f6a4c"),Clay,10,4);
    }
}
