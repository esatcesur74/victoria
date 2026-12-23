using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Further house forms of the five cities, and the choice between them. Neighbours never share a form.
internal sealed partial class Port
{
    private readonly List<(float X,float Z,int Form)> neighbours=[];
    private int Form(float x,float z,params float[] weights)
    {
        for(int i=neighbours.Count-1,near=0;i>=0&&near<3&&i>neighbours.Count-60;i--)
        {
            var (a,b,form)=neighbours[i];
            if((a-x)*(a-x)+(b-z)*(b-z)>14||form>=weights.Length)continue;
            weights[form]*=near==0?0:.35f;near++;
        }
        float pick=R(0,weights.Sum());int k=0;
        while(k<weights.Length-1&&(pick-=weights[k])>0)k++;
        neighbours.Add((x,z,k));
        return k;
    }

    // Point on one side of a block, the given distance in front of the wall.
    private static Vector3 On(Shell s,int side,float u,float y,float proud)=>side switch
    {
        0=>new(s.X+u,y,s.Z+s.D/2+proud),1=>new(s.X-u,y,s.Z-s.D/2-proud),
        2=>new(s.X+s.W/2+proud,y,s.Z-u),_=>new(s.X-s.W/2-proud,y,s.Z+u)
    };
    // Sills, string courses and cornices throw a real shadow on the wall.
    private void Ledge(Shell s,int side,float u,float y,float w,float thick,float deep,Color tint,int layer=0)
    {
        Vector3 P(float a,float h,float o)=>On(s,side,u+a*w/2,y+h,o);int mark=mesh.Mark;
        mesh.Face(P(-1,0,deep),P(1,0,deep),P(1,thick,deep),P(-1,thick,deep),tint,layer);
        mesh.Face(P(-1,thick,deep),P(1,thick,deep),P(1,thick,0),P(-1,thick,0),tint.Lightened(.05f),layer);
        mesh.Face(P(-1,0,0),P(1,0,0),P(1,0,deep),P(-1,0,deep),tint.Darkened(.3f),layer);
        if(deep<.06f)mesh.Flat(mark);
    }
    private void Course(Shell s,float y,float thick,float deep,Color tint,int layer=0)
    {
        for(int side=0;side<4;side++)Ledge(s,side,0,y,(side<2?s.W:s.D)+2*deep,thick,deep,tint,layer);
    }
    private void Posts(float x,float z,float w,int n,float y0,float y1,float thick,Color tint,bool capital=true)
    {
        for(int i=0;i<n;i++)
        {
            float u=x+(n==1?0:(i/(n-1f)-.5f)*w);
            mesh.Beam(new(u,y0,z),new(u,y1,z),thick,tint);
            if(capital)mesh.Beam(new(u-thick*2.3f,y1-thick*.6f,z),new(u+thick*2.3f,y1-thick*.6f,z),thick*.9f,tint);
        }
    }
    private void Rail(float x,float y,float z,float w,Color tint,float h=.18f)
    {
        mesh.Box(x,y+h-.03f,z,w,.035f,.04f,tint);
        int n=Math.Max(3,(int)(w/.10f));
        for(int i=0;i<=n;i++)mesh.Beam(new(x+(i/(float)n-.5f)*w,y,z),new(x+(i/(float)n-.5f)*w,y+h,z),.018f,tint);
    }
    // Flat roof inside a parapet, with drain spouts and now and then a crest of merlons.
    private void Terrace(Shell s,float y,Color parapet,int layer,Color floor,float height=.18f,bool crest=false)
    {
        mesh.Box(s.X,y,s.Z,s.W,.025f,s.D,floor,Clay);
        foreach(int q in new[]{-1,1})
        {
            mesh.Box(s.X,y,s.Z+q*(s.D/2-.04f),s.W,height,.08f,parapet,layer);
            mesh.Box(s.X+q*(s.W/2-.04f),y,s.Z,.08f,height,s.D-.16f,parapet,layer);
        }
        if(crest)
            for(int side=0;side<2;side++)
            {
                int n=(int)(s.W/.17f);
                for(int i=0;i<n;i++){var p=On(s,side,((i+.5f)/n-.5f)*s.W,y+height,-.04f);mesh.Box(p.X,p.Y,p.Z,.09f,.085f,.05f,parapet.Lightened(.04f),layer);}
            }
        for(int i=0;i<2;i++){var p=On(s,R()<.5f?1:0,R(-.4f,.4f)*s.W,y+.02f,.06f);mesh.Box(p.X,p.Y,p.Z,.05f,.05f,.16f,new("8a7458"));}
    }
    private void Chhatri(float x,float y,float z,float size,Color stone,Color dome)
    {
        float a=size*.40f,h=size*.86f;
        mesh.Box(x,y,z,size,.05f,size,stone,Masonry);
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})mesh.Beam(new(x+i*a,y,z+j*a),new(x+i*a,y+h,z+j*a),size*.11f,stone);
        mesh.Box(x,y+h,z,size*1.22f,.045f,size*1.22f,stone.Darkened(.06f),Masonry);
        mesh.Lathe(new(x,y+h+.04f,z),dome,Masonry,12,new(size*.42f,0),new(size*.47f,size*.16f),new(size*.36f,size*.38f),new(size*.14f,size*.54f),new(.01f,size*.66f));
        mesh.Beam(new(x,y+h+size*.66f,z),new(x,y+h+size*.90f,z),.025f,new("cfa955"));
    }
    // Carved timber oriel on brackets under its own little roof.
    private void Oriel(Shell s,int side,float u,float y,float w,float h,float deep,Color timber,Color roof,bool domed=false)
    {
        Vector3 P(float a,float v,float o)=>On(s,side,u+a*w/2,v,o);
        foreach(int q in new[]{-1,1})mesh.Beam(P(q*.86f,y-.26f,.01f),P(q*.86f,y,deep-.02f),.05f,timber.Darkened(.2f));
        mesh.Face(P(-1,y,deep),P(1,y,deep),P(1,y+h,deep),P(-1,y+h,deep),timber);
        mesh.Face(P(1,y,deep),P(1,y,0),P(1,y+h,0),P(1,y+h,deep),timber.Darkened(.06f));
        mesh.Face(P(-1,y,0),P(-1,y,deep),P(-1,y+h,deep),P(-1,y+h,0),timber.Darkened(.06f));
        mesh.Face(P(-1,y,0),P(1,y,0),P(1,y,deep),P(-1,y,deep),timber.Darkened(.4f));
        var front=side<2?new Shell(s.X,s.Z,s.W,s.D+2*deep):new Shell(s.X,s.Z,s.W+2*deep,s.D);
        int n=Math.Max(2,(int)(w/.21f));
        for(int i=0;i<n;i++)Pane(front,side,u+((i+.5f)/n-.5f)*w*.94f,y+h*.30f,w/n*.74f,h*.56f,.012f,1,timber);
        Ledge(front,side,u,y+h*.22f,w*1.04f,.03f,.03f,timber.Lightened(.12f));Ledge(front,side,u,y,w*1.04f,.035f,.03f,timber.Lightened(.12f));
        if(domed)
        {
            Ledge(s,side,u,y+h,w*1.25f,.035f,deep+.08f,timber.Lightened(.15f));
            var c=P(0,y+h+.03f,deep*.42f);
            mesh.Lathe(c,roof,Plaster,12,new(w*.40f,0),new(w*.42f,w*.12f),new(w*.28f,w*.30f),new(.01f,w*.46f));
            mesh.Beam(c+Vector3.Up*w*.45f,c+Vector3.Up*w*.62f,.02f,new("cfa955"));
        }
        else
        {
            var t=Vector3.Down*.03f;Vector3 a=P(-1.16f,y+h-.02f,deep+.10f),b=P(1.16f,y+h-.02f,deep+.10f),c=P(1.04f,y+h+.13f,0),d=P(-1.04f,y+h+.13f,0);
            mesh.Face(a,b,c,d,roof,Tile);mesh.Face(a+t,b+t,b,a,roof.Darkened(.35f));mesh.Face(b+t,c+t,c,b,roof.Darkened(.3f));mesh.Face(d+t,a+t,a,d,roof.Darkened(.3f));
        }
    }
    // Cloth or matting stretched over a shop front, with the goods set out underneath.
    private void Shopfront(Shell s,float w,float h,Color timber,Color cloth)
    {
        int n=Math.Max(2,(int)(w/.62f));
        for(int i=0;i<n;i++)
        {
            float u=((i+.5f)/n-.5f)*w*.96f,b=w/n*.80f;
            Pane(s,0,u,.10f,b,h-.24f,.016f,3,timber);
            foreach(int q in new[]{-1,1})Ledge(s,0,u+q*(b/2+.025f),.0f,.05f,h-.1f,.035f,timber);
            float z=s.Z+s.D/2+.17f;
            mesh.Box(u,-.05f,z,b,.19f,.30f,timber.Lightened(.08f),0);
            for(int k=0;k<3;k++)
            {
                var ware=Pick(Cottons,.08f);float x=u+(k-1)*b*.30f;
                if(R()<.5f)mesh.Dome(new(x,.14f,z+R(-.04f,.05f)),R(.045f,.07f),R(.05f,.09f),ware,Cloth,7,2);else mesh.Box(x,.14f,z,.12f,R(.04f,.11f),.16f,ware,Cloth);
            }
        }
        Vector3 A(float a,float y,float o)=>On(s,0,a*w/2,y,o);
        float sag=h-.30f,reach=R(.46f,.62f);
        for(int i=0;i<4;i++)
        {
            float a=-1+i*.5f,b=a+.5f;
            mesh.Face(A(a,sag-.03f*(i%2),reach),A(b,sag-.03f*((i+1)%2),reach),A(b,h-.05f,0),A(a,h-.05f,0),i%2==0?cloth:cloth.Lerp(new("e8dfcc"),.55f),Cloth);
        }
        foreach(float a in new[]{-.97f,0,.97f})mesh.Beam(A(a,-.1f,reach-.02f),A(a,sag,reach-.02f),.026f,timber);
    }
    private void OuterStair(float x,float z,float yawSide,float top,Color tint,int layer)
    {
        // Rises along z from the street towards the back.
        const int n=7;for(int i=0;i<n;i++)mesh.Box(x,-.3f,z-i*.15f,.34f,.3f+top*(i+1)/n,.16f,tint,layer);
        mesh.Beam(new(x+yawSide*.16f,.35f,z),new(x+yawSide*.16f,top+.3f,z-.15f*(n-1)),.03f,Wood);
    }
    private void Quoins(Shell s,float y0,float y1,Color tint)
    {
        for(float y=y0;y<y1-.1f;y+=.17f)
            foreach(int side in new[]{0,1})foreach(int q in new[]{-1,1})
            {
                float w=((int)(y/.17f)&1)==0?.15f:.10f;Panel(s,side,q*(s.W/2-w/2),y,w,.13f,.014f,tint,Masonry);
            }
    }

    // ---- Aegean ----
    private void AegeanForm(int form,float w,float d,float wealth)
    {
        var wall=R()<.34f?Pick(TintedWash,.06f):Pick(Limewash);var roof=Pick(ClayRoof,.16f);var stone=Pick(StoneTone);
        var wood=Pick([new("5f4632"),new("6f5238"),new("4c3a2c"),new("7c6248")]);
        switch(form)
        {
            case 2:
            {
                // Mansion with a deep oriel hall between two wings, all under broad eaves.
                float low=R(.70f,.80f),high=low+R(.78f,.88f);var foot=new Shell(0,-.06f,w,d-.12f);
                mesh.Box(0,-.8f,foot.Z,w,low+.8f,foot.D,stone,Rubble);
                var top=new Shell(0,-.02f,w+.10f,d);mesh.Box(0,low,top.Z,top.W,high-low,d,wall,Plaster);
                Course(top,low-.03f,.06f,.03f,wood);
                float bw=w*.44f,bz=d/2-.02f+.20f;var hall=new Shell(0,bz-.10f,bw,.44f);
                mesh.Box(0,low-.02f,hall.Z,bw,high-low+.02f,.44f,wall.Lightened(.04f),Plaster);
                foreach(int q in new[]{-1,0,1})mesh.Beam(new(q*bw*.42f,low-.36f,foot.D/2+foot.Z),new(q*bw*.42f,low-.02f,hall.Z+.20f),.06f,wood);
                Row(hall,0,3,low+.20f,bw*.19f,.40f,wood,null,0);Row(hall,2,1,low+.20f,.15f,.40f,wood,null,0);Row(hall,3,1,low+.20f,.15f,.40f,wood,null,0);
                foreach(int q in new[]{-1,1})for(int k=0;k<(w>2?2:1);k++)Window(top,0,q*(bw/2+(w-bw)/2*(w>2?.28f+.46f*k:.5f)),low+.20f,.15f,.38f,wood);
                Row(top,1,4,low+.20f,.15f,.34f,wood,null,.1f);Row(top,2,3,low+.20f,.15f,.34f,wood,null,.1f);Row(top,3,3,low+.20f,.15f,.34f,wood,null,.1f);
                Arch(foot,0,0,-.05f,.46f,.62f,wood.Darkened(.3f),.03f,Ashlar);
                foreach(int q in new[]{-1,1})Window(foot,0,q*w*.36f,.26f,.14f,.20f,Ashlar);
                HipRoof(top,high,.40f,.24f,roof);GableRoof(hall with{Z=hall.Z-.1f,D=.64f},high+.02f,.62f,.16f,roof,wall,Plaster,true);
                Chimney(w*.30f,high+.22f,-d*.18f,wall);Chimney(-w*.32f,high+.22f,-d*.12f,wall);
                break;
            }
            case 3:
            {
                // Open timber gallery along the upper floor.
                float low=R(.62f,.72f),high=low+.74f;var foot=new Shell(0,0,w,d);
                mesh.Box(0,-.8f,0,w,low+.8f,d,stone,Rubble);
                var rooms=new Shell(0,-.21f,w,d-.42f);mesh.Box(0,low,rooms.Z,w,high-low,rooms.D,wall,Plaster);
                mesh.Box(0,low-.05f,d/2-.14f,w+.06f,.06f,.50f,wood);
                int n=w>1.8f?5:4;Posts(0,d/2+.06f,w*.95f,n,low,high,.05f,wood);Rail(0,low,d/2+.06f,w*.95f,wood.Lightened(.05f));
                Pane(rooms,0,-w*.18f,low+.01f,.24f,.54f,.02f,2,wood);Window(rooms,0,w*.10f,low+.20f,.16f,.30f,wood);Window(rooms,0,w*.34f,low+.20f,.16f,.30f,wood);
                Row(rooms,1,3,low+.22f,.14f,.28f,wood,null,.25f);
                Pane(foot,0,w*.2f,-.05f,.42f,.56f,.02f,2,wood);Window(foot,0,-w*.25f,.24f,.14f,.18f,Ashlar);
                OuterStair(-w/2-.19f,d/2,-1,low,stone,Rubble);
                HipRoof(foot,high,.42f,.18f,roof);Chimney(w*.28f,high+.2f,-d*.25f,wall);
                break;
            }
            case 4:
            {
                // Shops below, a low lodging above.
                float low=.66f,high=low+R(.46f,.62f);var s=new Shell(0,-.04f,w,d-.08f);
                mesh.Box(0,-.8f,s.Z,w,high+.8f,s.D,wall,Plaster);Course(s,low,.05f,.03f,wood);
                Shopfront(s,w,low,wood,Pick([new("b8a27a"),new("a5653f"),new("c9b68c"),new("6f7f5a"),new("9b4a38")]));
                Row(s,0,Math.Max(2,(int)(w/.5f)),low+.13f,.14f,.26f,wood,wood.Lightened(.1f),.08f);Row(s,1,3,low+.10f,.13f,.24f,wood,null,.2f);
                GableRoof(s,high,R(.42f,.52f),.13f,roof,wall,Plaster);Chimney(w*.3f,high+.16f,-d*.2f,wall,.32f);
                break;
            }
            case 5:
            {
                // Two unequal wings around a paved corner with a pergola.
                float a=w*R(.46f,.56f),b=d*R(.50f,.60f),h1=R(1.30f,1.52f),h2=R(.72f,.84f);bool flip=R()<.5f;float q=flip?-1:1;
                var tower=new Shell(q*(w-a)/2,0,a,d);var wing=new Shell(-q*a/2,-(d-b)/2,w-a,b);
                mesh.Box(tower.X,-.8f,0,a,h1+.8f,d,wall,Plaster);mesh.Box(wing.X,-.8f,wing.Z,wing.W,h2+.8f,b,stone,Rubble);
                Course(tower,.70f,.045f,.025f,wood);
                Row(tower,0,2,.88f,.15f,.32f,wood,wood,.0f);Pane(tower,0,0,-.05f,.28f,.56f,.02f,2,wood);Row(tower,2,2,.88f,.14f,.3f,wood,null,.2f);Row(tower,3,2,.88f,.14f,.3f,wood,null,.2f);Row(tower,1,2,.88f,.14f,.3f,wood,null,.2f);
                Pane(wing,0,0,-.05f,.26f,.54f,.02f,2,wood);Row(wing,1,2,.3f,.13f,.2f,wood);
                HipRoof(tower,h1,.46f,.15f,roof);GableRoof(wing with{X=wing.X+q*.08f,W=wing.W+.16f},h2,.46f,.10f,roof.Darkened(.06f),stone,Rubble);
                float cz=b-d/2+(d-b)/2,cx=wing.X;
                mesh.Box(cx,-.4f,cz,wing.W,.42f,d-b,new("ab9d85"),Paving);
                Posts(cx,d/2-.06f,wing.W*.86f,3,0,.62f,.035f,wood,false);
                for(int i=0;i<5;i++)mesh.Beam(new(cx+(i/4f-.5f)*wing.W*.86f,.63f,d/2),new(cx+(i/4f-.5f)*wing.W*.86f,.66f,wing.Z+b/2),.025f,wood);
                for(int i=0;i<7;i++)mesh.Dome(new(cx+R(-.4f,.4f)*wing.W,.62f,cz+R(-.35f,.35f)*(d-b)),R(.10f,.17f),R(.06f,.11f),Pick([new("5d7336"),new("6f8440"),new("4d642f")],.08f),Cloth,7,2);
                Chimney(tower.X,h1+.22f,-d*.2f,wall);
                break;
            }
            default:
            {
                // Tall stone house: rubble walls, dressed corners, arched door, timber cabin on the top floor.
                float h=R(1.55f,1.80f);var s=new Shell(0,0,w*.92f,d*.92f);
                mesh.Box(0,-.8f,0,s.W,h+.8f,s.D,stone,Rubble);Quoins(s,.0f,h,Ashlar);
                Arch(s,0,-.05f*w,-.05f,.34f,.62f,wood.Darkened(.25f),.03f,Ashlar);
                Row(s,0,2,.80f,.14f,.26f,Ashlar);Row(s,2,2,.80f,.13f,.24f,Ashlar);Row(s,3,2,.80f,.13f,.24f,Ashlar);Row(s,1,2,.80f,.13f,.24f,Ashlar);
                Oriel(s,0,0,h-.58f,s.W*.55f,.50f,.24f,wood.Lightened(.05f),roof);
                HipRoof(s,h,.46f,.13f,roof);Chimney(s.W*.28f,h+.2f,-s.D*.15f,stone.Lightened(.05f));
                break;
            }
        }
    }

    // ---- Venice ----
    private void VenetianForm(int form,float w,float d,float wealth)
    {
        var wall=Pick(VeniceWall);var trim=new Color("ddd6c6");var roof=Pick(VeniceRoof,.14f);var s=new Shell(0,0,w,d);
        void Stack(float x,float y,float z)
        {
            mesh.Box(x,y-.2f,z,.14f,.62f,.14f,wall,Plaster);mesh.Ring(new(x,y+.40f,z),.075f,.17f,.18f,wall.Lightened(.05f),8,Plaster);mesh.Ring(new(x,y+.58f,z),.17f,.02f,.05f,roof,8);Hearth(.3f,x,y+.64f,z);
        }
        switch(form)
        {
            case 1:
            {
                // Palace: water gate, two piani nobili with a many-lighted hall window in the middle.
                float each=.78f,h=.62f+2*each+.46f;bool gothic=R()<.6f;
                mesh.Box(0,-.9f,0,w,h+.9f,d,wall,Plaster);mesh.Box(0,-.9f,0,w+.05f,1.42f,d+.05f,trim.Darkened(.06f),Masonry);
                Quoins(s,.55f,h-.1f,trim);
                foreach(int side in new[]{0,1})
                {
                    var foot=new Shell(0,0,w+.05f,d+.05f);
                    Arch(foot,side,0,-.1f,.42f,.58f,new("231c18"),.02f,trim);foreach(int q in new[]{-1,1})Window(foot,side,q*w*.34f,.18f,.15f,.20f,trim);
                    for(int f=0;f<2;f++)
                    {
                        float y=.62f+f*each;int n=w>2?5:4;float lw=.19f,span=n*lw;
                        Panel(s,side,0,y+.06f,span+.10f,.62f,.012f,trim,Masonry);
                        for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*span;Arch(s,side,u,y+.08f,lw*.74f,gothic?.56f:.52f,new("2a2320"),.03f);if(gothic)Panel(s,side,u,y+.62f,.035f,.09f,.032f,trim);}
                        Ledge(s,side,0,y+.02f,span+.26f,.05f,.20f,trim,Masonry);
                        for(int i=0;i<=n*2;i++){var p=On(s,side,(i/(n*2f)-.5f)*(span+.2f),y+.07f,.18f);mesh.Beam(p,p+Vector3.Up*.13f,.022f,trim);}
                        Ledge(s,side,0,y+.20f,span+.24f,.025f,.20f,trim);
                        foreach(int q in new[]{-1,1}){float u=q*(span/2+(w-span)/4+.04f);Panel(s,side,u,y+.05f,.23f,.56f,.012f,trim,Masonry);Arch(s,side,u,y+.08f,.15f,.48f,new("2a2320"),.03f);Ledge(s,side,u,y+.03f,.28f,.04f,.07f,trim);}
                        Ledge(s,side,0,y-.06f,w,.045f,.04f,trim);
                    }
                    for(int i=0;i<4;i++)Window(s,side,((i+.5f)/4-.5f)*w*.9f,h-.36f,.15f,.20f,trim);
                }
                Row(s,2,3,.90f,.15f,.36f,trim,Pick(Shutter),.2f);Row(s,3,3,.90f,.15f,.36f,trim,null,.2f);Row(s,2,3,1.68f,.15f,.36f,trim,null,.2f);Row(s,3,3,1.68f,.15f,.36f,trim,Pick(Shutter),.2f);
                Course(s,h-.06f,.08f,.08f,trim,Masonry);HipRoof(s,h,.36f,.10f,roof);
                Stack(w*.30f,h+.2f,d*.2f);Stack(-w*.32f,h+.2f,-d*.12f);
                // Loft lantern in the middle of the roof.
                if(R()<.7f){var loft=new Shell(0,d*.12f,.62f,d*.52f);mesh.Box(0,h,loft.Z,.62f,.56f,loft.D,wall,Plaster);foreach(int i in new[]{-1,1})Window(loft,0,i*.14f,h+.24f,.13f,.22f,trim);GableRoof(loft,h+.56f,.5f,.06f,roof,wall,Plaster,true);}
                if(R()<.5f)foreach(int q in new[]{-1,1})mesh.Ring(new(q*(w/2-.06f),h+.03f,d/2-.06f),.05f,.008f,.34f,trim,4,Masonry);
                break;
            }
            case 2:
            {
                // Houses carried over a covered walk.
                float g=.66f;int floors=R()<.5f?3:2;float h=g+floors*.60f;
                mesh.Box(0,-.9f,-.20f,w,.9f+g,d-.40f,wall.Darkened(.1f),Plaster);mesh.Box(0,g,0,w,h-g,d,wall,Plaster);
                int n=Math.Max(2,(int)(w/.55f));var walk=new Shell(0,0,w,d);
                mesh.Box(0,-.9f,d/2-.06f,w,.9f+.02f,.12f,trim,Masonry);
                for(int i=0;i<=n;i++)mesh.Box((i/(float)n-.5f)*(w-.10f),0,d/2-.05f,.10f,g,.10f,trim,Masonry);
                for(int i=0;i<n;i++)
                {
                    // Low arches between the pillars.
                    float u0=(i/(float)n-.5f)*(w-.10f)+.05f,u1=((i+1)/(float)n-.5f)*(w-.10f)-.05f,m=(u0+u1)/2,r=(u1-u0)/2;
                    for(int k=0;k<6;k++){float a=PI*k/6,b=PI*(k+1)/6;mesh.Face(new(m-r*Cos(a),g-.20f+.18f*Sin(a),d/2),new(m-r*Cos(b),g-.20f+.18f*Sin(b),d/2),new(m-r*Cos(b),g+.02f,d/2),new(m-r*Cos(a),g+.02f,d/2),wall,Plaster);}
                }
                Shell back=new(0,-.20f,w,d-.40f);Row(back,0,n,.05f,.26f,.44f,Wood,null,.2f);
                Ledge(walk,0,0,g,w,.05f,.04f,trim);
                for(int f=0;f<floors;f++)foreach(int side in new[]{0,1})
                {
                    int m=Math.Max(2,(int)(w/.46f));var leaf=R()<.6f?Pick(Shutter):(Color?)null;
                    for(int i=0;i<m;i++){float u=((i+.5f)/m-.5f)*w*.92f;Window(s,side,u,g+.14f+f*.60f,.14f,.32f,trim,leaf);Ledge(s,side,u,g+.10f+f*.60f,.22f,.03f,.04f,trim);}
                }
                Row(s,2,2,g+.16f,.14f,.3f,trim);Row(s,3,2,g+.76f,.14f,.3f,trim);
                Course(s,h-.05f,.05f,.05f,trim);HipRoof(s,h,.38f,.10f,roof);Stack(R(-.3f,.3f)*w,h+.18f,d*.18f);
                break;
            }
            case 3:
            {
                // Narrow tower of a house with a gabled dormer over the street.
                int floors=R()<.5f?5:4;float each=.56f,h=floors*each+.12f;bool brick=R()<.5f;
                mesh.Box(0,-.9f,0,w,h+.9f,d,brick?new("a5654c"):wall,brick?Brick:Plaster);mesh.Box(0,-.9f,0,w+.04f,1.1f,d+.04f,trim.Darkened(.1f),Masonry);
                for(int f=0;f<floors;f++)
                {
                    foreach(int side in new[]{0,1})
                    {
                        if(f==0){Pane(s,side,-.2f*w,-.05f,.26f,.54f,.03f,2,Wood);Window(s,side,.26f*w,.20f,.13f,.16f,trim);continue;}
                        if(f%2==0)foreach(int q in new[]{-1,1})Arch(s,side,q*w*.22f,f*each+.10f,.16f,.38f,new("2a2320"),.03f,trim);
                        else for(int i=-1;i<=1;i++)Window(s,side,i*w*.30f,f*each+.12f,.13f,.30f,trim,i==0?null:Pick(Shutter));
                        Ledge(s,side,0,f*each+.04f,w,.03f,.03f,trim);
                    }
                    if(f>0&&f<floors-1){Row(s,2,2,f*each+.14f,.13f,.28f,trim,null,.35f);Row(s,3,2,f*each+.14f,.13f,.28f,trim,null,.35f);}
                }
                Oriel(s,0,0,each*2+.05f,w*.42f,.44f,.18f,trim.Darkened(.05f),roof);
                HipRoof(s,h,.42f,.10f,roof);
                var dormer=new Shell(0,d*.24f,.44f,d*.46f);mesh.Box(0,h,dormer.Z,.44f,.40f,dormer.D,wall,Plaster);Window(dormer,0,0,h+.13f,.16f,.22f,trim);GableRoof(dormer,h+.40f,.62f,.05f,roof,wall,Plaster,true);
                Stack(-w*.30f,h+.16f,-d*.15f);
                break;
            }
            case 4:
            {
                // Plain terrace of workmen's houses with stout chimneys running up the front.
                float h=R(1.05f,1.25f);mesh.Box(0,-.9f,0,w,h+.9f,d,wall,Plaster);mesh.Box(0,-.9f,0,w+.03f,1.0f,d+.03f,trim.Darkened(.15f),Masonry);
                int n=Math.Max(1,(int)(w/.85f));
                for(int i=0;i<n;i++)
                {
                    float u=((i+.5f)/n-.5f)*w;
                    foreach(int side in new[]{0,1}){Pane(s,side,u-.16f,-.05f,.22f,.52f,.025f,2,Wood);Window(s,side,u+.14f,.18f,.14f,.20f,trim);Window(s,side,u-.14f,.70f,.13f,.24f,trim,Pick(Shutter));Window(s,side,u+.18f,.70f,.13f,.24f,trim);}
                    mesh.Box(u+.36f*w/n,-.4f,d/2+.05f,.20f,h+.75f,.12f,wall.Lightened(.05f),Plaster);mesh.Ring(new(u+.36f*w/n,h+.34f,d/2+.05f),.09f,.18f,.16f,wall,8,Plaster);mesh.Ring(new(u+.36f*w/n,h+.50f,d/2+.05f),.18f,.02f,.05f,roof,8);
                    Hearth(.3f,u+.36f*w/n,h+.56f,d/2);
                }
                GableRoof(s,h,.46f,.08f,roof,wall,Plaster);
                break;
            }
            default:
            {
                // Two wings around a walled court with a well and an outside stair.
                float a=w*.56f,h1=R(1.75f,2.0f),h2=R(1.15f,1.35f);float q=R()<.5f?-1:1;
                var main=new Shell(q*(w-a)/2,0,a,d);var wing=new Shell(-q*a/2,-d*.24f,w-a,d*.52f);
                mesh.Box(main.X,-.9f,0,a,h1+.9f,d,wall,Plaster);mesh.Box(wing.X,-.9f,wing.Z,wing.W,h2+.9f,wing.D,wall.Darkened(.08f),Plaster);
                for(int f=0;f<3;f++)foreach(int side in new[]{0,1,2,3})for(int i=0;i<2;i++)if(f>0||side<2){float u=(i-.5f)*(side<2?a:d)*.5f;Window(main,side,u,f*.60f+.18f,.14f,f==1?.36f:.26f,trim,f==1&&R()<.5f?Pick(Shutter):null);}
                Row(wing,0,1,.70f,.16f,.32f,trim,null,0);Row(wing,1,2,.70f,.14f,.3f,trim);
                foreach(float y in new[]{.60f,1.20f})Course(main,y,.035f,.03f,trim);Course(main,h1-.05f,.05f,.05f,trim);
                HipRoof(main,h1,.40f,.10f,roof);HipRoof(wing with{X=wing.X+q*.08f,W=wing.W+.16f},h2,.36f,.08f,roof.Darkened(.05f));
                float cz=d*.26f;mesh.Box(wing.X,-.6f,cz,wing.W,.64f,d*.48f,new("a59a88"),Paving);mesh.Box(wing.X,-.6f,d/2-.04f,wing.W,1.10f,.09f,wall.Darkened(.12f),Brick);
                mesh.Lathe(new(wing.X,.03f,cz),trim,Masonry,8,new(.13f,0),new(.15f,.18f),new(.10f,.18f),new(.09f,.10f));
                Stack(main.X,h1+.2f,-d*.2f);
                break;
            }
        }
    }

    // ---- Amsterdam ----
    private void DutchForm(int form,float w,float d,float wealth)
    {
        var wall=Pick(DutchBrick);var trim=new Color("ddd3bf");var roof=Pick(DutchRoof);var s=new Shell(0,0,w,d);
        int tile=roof.R>roof.B*1.35f?DarkTile:Slate;
        void Casement(Shell t,int side,float u,float y,float a,float h,Color? leaf=null)
        {
            Window(t,side,u,y,a,h,trim);Panel(t,side,u,y+h*.56f,a+.02f,.026f,.03f,trim);Panel(t,side,u,y,.024f,h,.03f,trim);
            if(leaf is Color c)foreach(int q in new[]{-1,1})Panel(t,side,u+q*a*.76f,y,a*.48f,h*.52f,.03f,c);
            Ledge(t,side,u,y-.045f,a+.10f,.035f,.045f,trim);
            Panel(t,side,u,y+h+.03f,a+.10f,.05f,.018f,trim.Darkened(.1f));
        }
        void Stoop(float u){mesh.Box(u,-.2f,d/2+.15f,.36f,.26f,.30f,new("8f8a80"),Masonry);mesh.Box(u,-.2f,d/2+.36f,.36f,.20f,.14f,new("8f8a80"),Masonry);}
        switch(form)
        {
            case 1:
            {
                // Warehouse: spout gable, a column of loading doors and a hoist beam.
                int floors=R()<.5f?4:3;float each=.58f,h=floors*each,pitch=R(1.25f,1.5f),rise=w/2*pitch;var leaf=Pick([new("6b3a2c"),new("3f5a4a"),new("2f4a5c"),new("7a5232")]);
                mesh.Box(0,-.9f,0,w,h+.9f,d,wall.Darkened(.08f),Brick);GableRoof(s,h,pitch,.05f,roof,wall.Darkened(.08f),Brick,true,tile,-.02f);
                foreach(int side in new[]{0,1})
                {
                    float z=(side==0?1:-1)*(d/2-.03f);
                    foreach(int q in new[]{-1,1})mesh.Beam(new(q*(w/2+.02f),h-.02f,z),new(q*.10f,h+rise*.86f,z),.10f,trim);
                    mesh.Box(0,h+rise*.80f,z,.30f,rise*.24f+.12f,.12f,wall.Darkened(.05f),Brick);mesh.Box(0,h+rise*1.04f+.12f,z,.36f,.045f,.16f,trim);
                    for(int f=0;f<=floors;f++)
                    {
                        float y=f*each+.08f,hh=f==floors?.36f:.42f;var face=f==floors?new Shell(0,0,w,d+.02f):s;
                        Pane(face,side,0,y,.30f,hh,.02f,2,leaf);Panel(face,side,0,y-.05f,.40f,.045f,.03f,trim);
                        if(f<floors)foreach(int q in new[]{-1,1}){Pane(face,side,q*w*.33f,y+.05f,.19f,.30f,.02f,2,leaf);Panel(face,side,q*w*.33f,y+.36f,.25f,.04f,.018f,trim);}
                    }
                    for(int f=1;f<floors;f++)foreach(int q in new[]{-1,1})Panel(s,side,q*w*.17f,f*each-.05f,.03f,.14f,.025f,Dark);
                }
                mesh.Beam(new(0,h+rise*.74f,d/2-.2f),new(0,h+rise*.76f,d/2+.36f),.06f,Wood);mesh.Beam(new(0,h+rise*.74f,d/2+.32f),new(0,h*.6f,d/2+.32f),.012f,new("b9a477"));
                break;
            }
            case 2:
            {
                // Ridge along the street, dormers in the roof, tall stacks at the ends.
                float each=.66f,h=(R()<.5f?2:3)*each,pitch=R(1.0f,1.2f),rise=d/2*pitch;
                mesh.Box(0,-.9f,0,w,h+.9f,d,wall,Brick);mesh.Box(0,-.9f,0,w+.03f,.98f,d+.03f,new("8f8a80"),Masonry);GableRoof(s,h,pitch,.09f,roof,wall,Brick,false,tile,-.02f);
                int n=Math.Max(2,(int)(w/.48f));var leaf=R()<.6f?Pick([new("7c3328"),new("3f5a4a"),new("2f4a5c")]):(Color?)null;
                for(float y=0;y<h-.2f;y+=each)foreach(int side in new[]{0,1})for(int i=0;i<n;i++)
                {
                    float u=((i+.5f)/n-.5f)*w*.94f;
                    if(y==0&&i==n/2){Pane(s,side,u,-.02f,.25f,.52f,.025f,2,new("3f4a3c"));Panel(s,side,u,.53f,.30f,.05f,.03f,trim);if(side==0)Stoop(u);continue;}
                    Casement(s,side,u,y+.15f,.20f,.36f,leaf);
                }
                Course(s,h-.06f,.07f,.06f,trim);
                int dn=w>1.7f?2:1;
                for(int i=0;i<dn;i++)foreach(int q in new[]{1,-1})
                {
                    float x=dn==1?0:(i-.5f)*w*.48f;var box=new Shell(x,q*d*.27f,.36f,d*.32f);
                    mesh.Box(x,h,box.Z,.36f,.52f,box.D,wall.Lightened(.04f),Brick);Casement(box,q>0?0:1,0,h+.20f,.18f,.26f);GableRoof(box,h+.52f,.95f,.04f,roof,wall,Brick,true,tile);
                }
                foreach(int q in new[]{-1,1}){mesh.Box(q*(w/2-.12f),h+rise-.25f,0,.20f,.62f,.30f,wall,Brick);mesh.Box(q*(w/2-.12f),h+rise+.37f,0,.25f,.05f,.35f,trim);Hearth(.2f,q*(w/2-.12f),h+rise+.45f,0);}
                break;
            }
            case 3:
            {
                // Old timber house: every floor steps out over the one below, boarded gable.
                var board=Pick([new("5d4a38"),new("6b5a45"),new("3f4a45"),new("74583c"),new("4a3a30")]);float each=.62f;int floors=2;
                for(int f=0;f<floors;f++)
                {
                    float jut=f*.10f;var t=new Shell(0,jut/2,w,d+jut);
                    mesh.Box(0,f==0?-.9f:f*each,t.Z,w,f==0?each+.9f:each,t.D,board,0);
                    int n=w>1.35f?4:3;for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*w*.92f;if(f==0&&i==0){Pane(t,0,u,-.03f,.24f,.50f,.02f,2,new("6b3a2c"));continue;}Casement(t,0,u,f*each+.16f,w/n*.62f,.34f);}
                    Row(t,1,2,f*each+.18f,.17f,.28f,trim);Row(t,2,2,f*each+.18f,.14f,.24f,trim,null,.4f);Row(t,3,2,f*each+.18f,.14f,.24f,trim,null,.4f);
                    if(f>0){Ledge(t,0,0,f*each-.03f,w+.04f,.06f,.03f,board.Lightened(.2f));for(int i=0;i<4;i++)mesh.Beam(new((i/3f-.5f)*w*.92f,f*each-.22f,d/2),new((i/3f-.5f)*w*.92f,f*each-.03f,d/2+.10f),.05f,board.Lightened(.1f));}
                }
                float h=floors*each,pitch=1.45f,rise=w/2*pitch;var top=new Shell(0,.08f,w,d+.16f);
                GableRoof(top,h,pitch,.10f,Pick([new("a4593c"),new("8f7a52"),new("944f38")]),board.Lightened(.05f),0,true,DarkTile,.10f);
                Casement(top,0,0,h+rise*.14f,.24f,.28f);Pane(top,0,0,h+rise*.54f,.16f,.20f,.02f,2,new("6b3a2c"));
                mesh.Beam(new(0,h+rise*.9f,d/2+.1f),new(0,h+rise+.22f,d/2+.22f),.035f,trim);
                mesh.Box(w*.18f,h+rise*.4f,-d*.2f,.22f,rise*.6f+.3f,.24f,wall,Brick);Hearth(.3f,w*.18f,h+rise+.35f,-d*.2f);
                break;
            }
            default:
            {
                // Merchant's double house: two stepped or scrolled gables over a broad front with a stone doorway.
                float each=R(.68f,.74f),h=3*each,pitch=1.3f,rise=w/4*pitch;bool scroll=R()<.5f;
                mesh.Box(0,-.9f,0,w,h+.9f,d,wall,Brick);mesh.Box(0,-.9f,0,w+.05f,1.02f,d+.05f,new("a39b8b"),Masonry);
                foreach(int q in new[]{-1,1})
                {
                    var half=new Shell(q*w/4,0,w/2,d);GableRoof(half,h,pitch,.03f,roof,wall,Brick,true,tile,-.02f);
                    foreach(int side in new[]{0,1})
                    {
                        float z=(side==0?1:-1)*(d/2+.005f);const int steps=5;
                        for(int i=0;i<steps;i++)
                        {
                            float sw=w/2*(1-i/(float)steps)+.03f,sh=rise/steps;mesh.Box(q*w/4,h+i*sh,z,sw,sh+.08f,.12f,wall,Brick);
                            if(scroll)foreach(int e in new[]{-1,1})mesh.Dome(new(q*w/4+e*(sw/2-.03f),h+(i+1)*sh+.05f,z),.055f,.07f,trim,Masonry,7,2);
                            else foreach(int e in new[]{-1,1})mesh.Box(q*w/4+e*(sw/2-.04f),h+(i+1)*sh+.07f,z,.11f,.03f,.15f,trim);
                        }
                        mesh.Ring(new(q*w/4,h+rise+.08f,z),.07f,.01f,.26f,trim,4,Masonry);
                        var gable=new Shell(q*w/4,0,w/2,d+.13f);Casement(gable,side,0,h+.12f,.18f,.26f);
                    }
                }
                for(int f=0;f<3;f++)foreach(int side in new[]{0,1})
                {
                    int n=w>2?5:4;
                    for(int i=0;i<n;i++)
                    {
                        float u=((i+.5f)/n-.5f)*w*.94f;
                        if(f==0&&i==n/2){Panel(s,side,u,.0f,.40f,.66f,.02f,trim,Masonry);Pane(s,side,u,.02f,.24f,.52f,.035f,2,new("3a4a3c"));if(side==0)Stoop(u);continue;}
                        Casement(s,side,u,f*each+.17f,.19f,.38f);
                    }
                    if(f>0){Ledge(s,side,0,f*each+.02f,w,.04f,.035f,trim);Panel(s,side,0,f*each-.10f,w,.04f,.012f,trim);}
                }
                Course(s,h-.05f,.06f,.05f,trim);mesh.Box(0,h+rise*.2f,-d*.1f,.24f,rise+.35f,.40f,wall,Brick);Hearth(.4f,0,h+rise*1.25f+.4f,-d*.1f);
                break;
            }
        }
    }

    // ---- Isfahan ----
    private void PersianForm(int form,float w,float d,float wealth)
    {
        var clay=Pick(MudBrick,.07f);var pale=clay.Lightened(.12f);var timber=new Color("8a6440");
        switch(form)
        {
            case 1:
            {
                // Summer room: a tall arched porch between two-storey side rooms.
                float h=R(1.45f,1.65f);var s=new Shell(0,0,w,d);FlatBlock(0,0,w,d,h,clay,false);
                float iw=Min(.95f,w*.40f);mesh.Box(0,h,d/2-.14f,iw+.26f,.36f,.28f,clay,Clay);
                var front=new Shell(0,0,w,d+.0f);Panel(front,0,0,-.05f,iw+.22f,h+.34f,.03f,pale,Plaster);Arch(front,0,0,-.02f,iw,h+.16f,new("33271d"),.045f,blueTile);
                foreach(int q in new[]{-1,1})for(int f=0;f<2;f++)
                {
                    float u=q*(iw/2+.11f+(w-iw-.22f)/4),y=f*.74f+.06f;Arch(front,0,u,y,Min(.34f,(w-iw)*.30f),.52f,new("4a3828"),.02f,pale);Pane(front,0,u,y+.02f,.20f,.30f,.03f,1,timber);
                }
                Row(s,1,3,.92f,.14f,.26f,timber,null,.3f);PersianRoof(0,-d*.12f,w,d*.7f,h,clay);
                if(R()<.6f)Windcatcher((R()<.5f?-1:1)*w*.32f,-d*.28f,h,clay);
                break;
            }
            case 2:
            {
                // Columned timber porch in front of a painted room.
                float h=R(.95f,1.15f),porch=Min(.8f,d*.36f);var room=new Shell(0,-porch/2,w,d-porch);
                FlatBlock(0,room.Z,w,room.D,h,clay,false);mesh.Box(0,-.7f,d/2-porch/2,w,.88f,porch,pale,Clay);
                Posts(0,d/2-.10f,w*.88f,w>2.2f?5:4,.16f,h+.06f,.06f,timber);
                mesh.Box(0,h+.04f,d/2-porch/2+.03f,w+.10f,.10f,porch+.12f,new("9a7650"));mesh.Box(0,h+.14f,d/2-porch/2,w,.05f,porch,clay,Clay);
                for(int i=0;i<3;i++){float u=(i-1)*w*.30f;Arch(room,0,u,.18f,.28f,h*.66f,new("4a3322"),.02f,i==1?blueTile:pale);}
                mesh.Box(0,.17f,d/2-porch*.45f,w*.5f,.02f,porch*.55f,Pick([new("8c2f2a"),new("9c4f3a"),new("2f4f63"),new("5d2a35")]),Cloth);
                PersianRoof(0,room.Z,w,room.D,h,clay);if(R()<.4f)mesh.Dome(new(-w*.24f,h,room.Z),Min(.5f,room.D*.34f),.32f,clay,Clay,14,5);
                break;
            }
            case 3:
            {
                // Vaulted workshops: a close grid of low domes over thick walls.
                float h=R(.70f,.85f);FlatBlock(0,0,w,d,h,clay,false);var s=new Shell(0,0,w,d);
                int nx=Math.Max(2,(int)(w/.72f)),nz=Math.Max(2,(int)(d/.72f));float rr=Min(w/nx,d/nz)*.44f;
                for(int i=0;i<nx;i++)for(int j=0;j<nz;j++)
                {
                    var p=new Vector3(((i+.5f)/nx-.5f)*w*.96f,h,((j+.5f)/nz-.5f)*d*.96f);mesh.Dome(p,rr,rr*R(.60f,.85f),clay.Lightened(R(-.02f,.07f)),Clay,12,4);
                    if(R()<.5f)mesh.Lathe(p+Vector3.Up*rr*.66f,clay.Darkened(.05f),Clay,6,new(.06f,0),new(.05f,.10f),new(.01f,.10f));
                }
                for(int i=0;i<nx;i++)Arch(s,0,((i+.5f)/nx-.5f)*w*.96f,-.02f,w/nx*.62f,h*.78f,new("30241a"),.02f,pale);
                break;
            }
            default:
            {
                // Low house with an upper room, a latticed screen round the terrace and an outside stair.
                float h=R(.78f,.90f),q=R()<.5f?-1:1;FlatBlock(0,0,w,d,h,clay,true);
                var up=new Shell(q*w*.20f,-d*.14f,w*.56f,d*.62f);FlatBlock(up.X,up.Z,up.W,up.D,h+.76f,clay.Lightened(.05f),false);
                for(int i=-1;i<=1;i++)Arch(up,0,i*up.W*.29f,h+.08f,up.W*.20f,.50f,i==0?new("3a2b1f"):new("55402c"),.02f,i==0?blueTile:pale);
                Row(up,1,2,h+.22f,.13f,.26f,timber);Row(up,2,1,h+.22f,.13f,.26f,timber);Row(up,3,1,h+.22f,.13f,.26f,timber);
                for(int i=0;i<9;i++)mesh.Box((i/8f-.5f)*w*.92f,h+.13f,d/2-.04f,.06f,.16f,.05f,pale,Clay);mesh.Box(0,h+.29f,d/2-.04f,w*.96f,.04f,.06f,pale,Clay);
                OuterStair(-q*(w/2-.20f),d*.30f,-q,h,clay,Clay);
                if(R()<.5f)mesh.Dome(new(up.X,h+.76f,up.Z),up.D*.34f,up.D*.26f,clay,Clay,14,5);else PersianRoof(up.X,up.Z,up.W,up.D,h+.76f,clay);
                break;
            }
        }
    }

    // ---- Surat ----
    private static readonly Color[] SuratPaint=[new("e6dcc8"),new("e2cda0"),new("d8b27c"),new("c99566"),new("b8765a"),new("d6ab94"),new("a4b8b6"),new("8aa3b2"),new("c2c4a2"),new("d6bb96"),new("a3604c"),new("e0d6c4"),new("c48c72"),new("e2caa8"),new("cbb9a4"),new("ddc9a6")];
    private static readonly Color[] Teak=[new("5b3a26"),new("6a452c"),new("4b3022"),new("7a5232"),new("3f5e58"),new("44606f"),new("6b3328")];
    // The roof is the summer bedroom: stair rooms, tents, bedding, water jars, washing.
    private void SuratRoof(Shell s,float y,Color lime,Color timber,Color roof)
    {
        float kind=R(),w=s.W,d=s.D;
        if(kind<.30f)
        {
            float u=s.X+(R()<.5f?-1:1)*w*.24f;var hut=new Shell(u,s.Z-d*.22f,w*.42f,d*.42f);
            mesh.Box(u,y,hut.Z,hut.W,.52f,hut.D,lime,Plaster);Pane(hut,0,0,y+.02f,.18f,.38f,.02f,2,timber);Course(hut,y+.48f,.04f,.06f,lime.Lightened(.05f));Terrace(hut,y+.52f,lime,Plaster,new("b9a688"),.08f);
        }
        else if(kind<.62f)
        {
            var cloth=Pick(Cottons,.06f);float a=w*.32f,b=d*.28f,h=y+.54f;
            foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})mesh.Beam(new(s.X+i*a,y,s.Z+j*b),new(s.X+i*a,h+(j<0?.10f:0),s.Z+j*b),.028f,Wood);
            for(int i=0;i<4;i++)
            {
                float u0=-a+i*a/2,u1=u0+a/2,g0=-.06f*(1-Pow(u0/a,2)),g1=-.06f*(1-Pow(u1/a,2));
                mesh.Face(new(s.X+u0,h+g0,s.Z+b),new(s.X+u1,h+g1,s.Z+b),new(s.X+u1,h+.10f+g1,s.Z-b),new(s.X+u0,h+.10f+g0,s.Z-b),i%2==0?cloth:cloth.Lerp(new("ece2cc"),.6f),Cloth);
            }
            mesh.Box(s.X,y+.03f,s.Z,a*1.2f,.04f,b*1.2f,Pick(Cottons),Cloth);
        }
        else if(kind<.82f)
        {
            float z=s.Z+R(-.15f,.15f)*d;foreach(int q in new[]{-1,1})mesh.Beam(new(s.X+q*w*.38f,y,z),new(s.X+q*w*.38f,y+.52f,z),.026f,Wood);mesh.Beam(new(s.X-w*.38f,y+.50f,z),new(s.X+w*.38f,y+.50f,z),.014f,new("cdbb95"));
            int n=(int)(w/.24f);for(int i=0;i<n;i++){float u=s.X+((i+.5f)/n-.5f)*w*.72f,h=R(.20f,.36f);mesh.Box(u,y+.50f-h,z,w/n*.62f,h,.012f,Pick(Cottons,.08f),Cloth);}
        }
        for(int i=0;i<3;i++)if(R()<.6f)mesh.Lathe(new(s.X+w*(.30f+.05f*i),y+.02f,s.Z-d*.36f),Pick([new("a5623f"),new("8a4e36")]),Clay,7,new(.04f,0),new(.06f,.06f),new(.03f,.11f),new(.04f,.13f));
    }
    private void SuratForm(int form,float w,float d,float wealth)
    {
        var wall=Pick(SuratPaint,.06f);var timber=Pick(Teak,.06f);var lime=wall.Lerp(new("ece0c8"),R()<.4f?.55f:.12f);var roof=Pick(ClayRoof,.16f).Darkened(.04f);var s=new Shell(0,0,w,d);
        var earth=new Color("b9a688").Darkened(R(0,.14f));var plinth=new Color("a8957a");
        switch(form)
        {
            case 0:
            {
                // Row house with a carved timber front that steps out floor by floor.
                int floors=wealth>.35f&&R()<.65f?3:2;float each=R(.66f,.74f),h=floors*each+.12f;
                mesh.Box(0,-.8f,-.10f,w,h+.8f,d-.20f,wall,Plaster);mesh.Box(0,-.8f,d/2-.02f,w,.90f,.44f,plinth,Masonry);
                Posts(0,d/2+.10f,w*.92f,w>1.7f?4:3,.10f,each+.06f,.065f,timber);
                var back=new Shell(0,-.10f,w,d-.20f);Pane(back,0,-w*.2f,.10f,.26f,.52f,.02f,2,timber);Pane(back,0,w*.2f,.26f,.22f,.30f,.02f,1,timber);
                for(int f=1;f<floors;f++)
                {
                    float jut=.20f+f*.07f,y=f*each+.10f;var room=new Shell(0,d/2-.10f+jut/2-.10f,w,jut+.20f);
                    mesh.Box(0,y,room.Z,w,each,room.D,timber.Lightened(.06f),0);
                    int n=Math.Max(3,(int)(w/.34f));
                    for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*w*.94f;Pane(room,0,u,y+.22f,w/n*.70f,each*.52f,.014f,1,timber);}
                    for(int i=0;i<=n;i++)Panel(room,0,(i/(float)n-.5f)*w*.95f,y,.05f,each,.03f,timber.Darkened(.12f));
                    Ledge(room,0,0,y,w+.04f,.05f,.05f,timber.Lightened(.18f));Ledge(room,0,0,y+.17f,w,.03f,.035f,timber.Lightened(.18f));Ledge(room,0,0,y+each-.06f,w,.04f,.05f,timber.Lightened(.10f));
                    for(int i=0;i<4;i++){float u=(i/3f-.5f)*w*.92f;mesh.Beam(new(u,y-.22f,room.Z+room.D/2-.16f),new(u,y,room.Z+room.D/2-.01f),.05f,timber.Darkened(.1f));}
                }
                for(int f=0;f<floors;f++){Row(back,1,3,f*each+.24f,.14f,.30f,timber,null,.15f);Row(back,2,2,f*each+.24f,.13f,.28f,timber,null,.35f);Row(back,3,2,f*each+.24f,.13f,.28f,timber,null,.35f);}
                var over=new Shell(0,.06f,w,d+.12f);
                if(R()<.72f){GableRoof(over,h,R(.50f,.62f),.16f,roof,wall,Plaster);}
                else{Ledge(over,0,0,h-.03f,w+.1f,.05f,.18f,timber);Terrace(over,h,lime,Plaster,earth,.20f);SuratRoof(over,h,lime,timber,roof);}
                break;
            }
            case 1:
            {
                // Merchant's haveli: limewashed, a domed oriel over the gate, pavilions on the corners of the roof.
                int floors=wealth>.5f?3:2;float each=.76f,h=floors*each+.12f;
                mesh.Box(0,-.8f,0,w+.10f,.94f,d+.10f,plinth,Masonry);mesh.Box(0,0,0,w,h,d,lime,Plaster);
                Arch(s,0,0,.10f,.40f,.58f,timber.Darkened(.35f),.035f,wall.Darkened(.12f));foreach(int q in new[]{-1,1})Pane(s,0,q*w*.32f,.26f,.18f,.32f,.02f,1,timber);
                for(int f=1;f<floors;f++)
                {
                    float y=f*each+.12f;foreach(int q in new[]{-1,1})
                    {
                        Arch(s,0,q*w*.34f,y+.12f,.20f,.46f,new("3a2a20"),.03f,wall.Darkened(.10f));Ledge(s,0,q*w*.34f,y+.62f,.34f,.03f,.10f,wall);Ledge(s,0,q*w*.34f,y+.08f,.30f,.03f,.06f,wall);
                    }
                    Course(s,y-.04f,.045f,.04f,wall.Darkened(.12f));
                    foreach(int side in new[]{1,2,3})for(int i=0;i<3;i++){float len=side==1?w:d;Arch(s,side,((i+.5f)/3-.5f)*len*.92f,y+.14f,.17f,.40f,new("3a2a20"),.025f,wall.Darkened(.08f));}
                }
                Oriel(s,0,0,each+.16f,w*.36f,.52f,.24f,R()<.5f?timber:wall.Lightened(.05f),lime,true);
                Course(s,h-.05f,.05f,.12f,lime.Darkened(.05f));Terrace(s,h,lime,Plaster,earth,.18f,true);
                foreach(int q in new[]{-1,1})Chhatri(q*(w/2-.20f),h+.16f,d/2-.20f,.34f,lime,R()<.5f?lime:wall);
                if(R()<.5f)Chhatri(0,h+.02f,-d*.20f,.62f,lime,lime);else SuratRoof(s with{Z=-d*.12f,D=d*.7f,W=w*.8f},h,lime,timber,roof);
                break;
            }
            case 2:
            {
                // Bazaar house.
                float low=.78f;int up=R()<.6f?1:2;float h=low+up*.66f;
                mesh.Box(0,-.8f,0,w,h+.8f,d,wall,Plaster);Shopfront(s,w,low,timber,Pick(Cottons,.06f));
                for(int f=0;f<up;f++)
                {
                    float y=low+f*.66f;mesh.Box(0,y-.03f,d/2+.12f,w*.98f,.045f,.26f,timber);Rail(0,y,d/2+.23f,w*.96f,timber.Lightened(.1f),.17f);Posts(0,d/2+.23f,w*.94f,4,y,y+.62f,.035f,timber);
                    int n=Math.Max(3,(int)(w/.42f));for(int i=0;i<n;i++)Pane(s,0,((i+.5f)/n-.5f)*w*.9f,y+.03f,.20f,.48f,.02f,i%2==0?1:2,timber);
                    Row(s,1,3,y+.16f,.14f,.3f,timber,null,.2f);Row(s,2,2,y+.16f,.14f,.3f,timber,null,.3f);Row(s,3,2,y+.16f,.14f,.3f,timber,null,.3f);
                }
                LeanTo(0,d/2+.13f,w+.06f,.38f,h-.08f,h+.06f,R()<.5f?roof:timber.Lightened(.2f),R()<.5f?Tile:0);
                if(R()<.45f)GableRoof(s,h,R(.50f,.60f),.12f,roof,wall,Plaster);else{Terrace(s,h,lime,Plaster,earth);SuratRoof(s,h,lime,timber,roof);}
                break;
            }
            case 3:
            {
                // Two unequal blocks with terraces on different levels and a stair between them.
                float q=R()<.5f?-1:1,a=w*R(.50f,.60f),h1=R(1.75f,2.15f),h2=R(.80f,1.25f);
                var tall=new Shell(q*(w-a)/2,-d*.05f,a,d*.90f);var low=new Shell(-q*a/2,0,w-a,d);var second=Pick(SuratPaint,.06f);
                mesh.Box(tall.X,-.8f,tall.Z,a,h1+.8f,tall.D,wall,Plaster);mesh.Box(low.X,-.8f,0,low.W,h2+.8f,d,second,Plaster);
                Pane(low,0,0,-.02f,.26f,.54f,.02f,2,timber);if(h2>1.1f)Row(low,0,2,.80f,.14f,.28f,timber,null,0);
                Row(tall,0,2,.18f,.16f,.32f,timber,null,.1f);Oriel(tall,0,0,.92f,a*.62f,.50f,.22f,timber,roof);Row(tall,2,2,.92f,.14f,.30f,timber);Row(tall,3,2,.92f,.14f,.30f,timber);Row(tall,1,2,.92f,.14f,.30f,timber);
                Course(tall,h1-.05f,.045f,.05f,lime);bool tiled=R()<.5f;if(tiled)HipRoof(tall,h1,R(.55f,.70f),.15f,roof);else Terrace(tall,h1,lime,Plaster,earth,.16f,R()<.4f);Terrace(low,h2,second.Lightened(.1f),Plaster,earth);if(!tiled)SuratRoof(tall,h1,lime,timber,roof);
                if(R()<.5f)LeanTo(low.X,d*.2f,low.W*.9f,d*.4f,h2+.50f,h2+.62f,new("a08a5c"),Cloth);
                Pane(tall,q>0?3:2,0,h2+.02f,.20f,.42f,.02f,2,timber);
                break;
            }
            case 4:
            {
                // Rooms round a court with a tree.
                float t=Min(w,d)*.30f,h=R(.80f,.95f),h1=h+R(.62f,.72f);
                Shell back=new(0,-d/2+t/2,w,t),front=new(0,d/2-t/2,w,t),left=new(-w/2+t/2,0,t,d-2*t),right=new(w/2-t/2,0,t,d-2*t);
                mesh.Box(0,-.8f,back.Z,w,h1+.8f,t,wall,Plaster);mesh.Box(0,-.8f,front.Z,w,h+.8f,t,lime,Plaster);foreach(var side in new[]{left,right})mesh.Box(side.X,-.8f,0,t,h+.8f,side.D,wall.Darkened(.05f),Plaster);
                mesh.Box(0,-.1f,0,w-2*t,.12f,d-2*t,plinth,Paving);
                Arch(front,0,0,-.03f,.36f,.60f,timber.Darkened(.3f),.03f,wall);foreach(int q in new[]{-1,1})Pane(front,0,q*w*.32f,.26f,.16f,.30f,.02f,1,timber);
                Row(back,0,3,h+.12f,.18f,.40f,timber,null,0);Row(back,1,4,h+.14f,.14f,.3f,timber);Row(back,1,4,.2f,.14f,.3f,timber,null,.3f);Row(back,0,2,.14f,.18f,.42f,timber,null,0);
                LeanTo(0,back.Z+t/2+.13f,w-2*t+.1f,.30f,h-.10f,h+.02f,roof);Posts(0,back.Z+t/2+.24f,(w-2*t)*.9f,3,0,h-.10f,.04f,timber,false);
                if(R()<.85f)GableRoof(back,h1,.62f,.12f,roof,wall,Plaster);else{Terrace(back,h1,lime,Plaster,earth);}
                Terrace(front,h,lime,Plaster,earth);Terrace(left,h,lime,Plaster,earth,.12f);Terrace(right,h,lime,Plaster,earth,.12f);
                var c=mesh.World(new(w*.04f,0,d*.04f));Plant(R()<.5f?Orchard:R()<.5f?Mango:Palm,c.X,c.Z,R(1.1f,1.7f));
                break;
            }
            case 5:
            {
                // Old form: a deep verandah all round under a two-tiered tiled roof.
                float h=.62f;var core=new Shell(0,0,w*.66f,d*.66f);mesh.Box(0,-.7f,0,w,.82f,d,plinth,Masonry);mesh.Box(0,0,0,core.W,h+.55f,core.D,wall,Plaster);
                Pane(core,0,0,.12f,.24f,.46f,.02f,2,timber);foreach(int side in new[]{0,1,2,3})foreach(int q in new[]{-1,1})Pane(core,side,q*(side<2?core.W:core.D)*.32f,.24f,.14f,.28f,.02f,1,timber);
                foreach(int q in new[]{-1,1}){Posts(0,q*d*.45f,w*.9f,4,.10f,h,.045f,timber);Posts(q*w*.45f,0,.01f,1,.10f,h,.045f,timber);}
                Vector3 V(float a,float y,float b)=>new(a,y,b);float x0=w/2+.10f,z0=d/2+.10f,x1=core.W/2,z1=core.D/2,y0=h-.04f,y1=h+.30f;
                mesh.Face(V(-x0,y0,z0),V(x0,y0,z0),V(x1,y1,z1),V(-x1,y1,z1),roof,Tile);mesh.Face(V(x0,y0,z0),V(x0,y0,-z0),V(x1,y1,-z1),V(x1,y1,z1),roof,Tile);
                mesh.Face(V(x0,y0,-z0),V(-x0,y0,-z0),V(-x1,y1,-z1),V(x1,y1,-z1),roof,Tile);mesh.Face(V(-x0,y0,-z0),V(-x0,y0,z0),V(-x1,y1,z1),V(-x1,y1,-z1),roof,Tile);
                mesh.Face(V(-x0,y0-.01f,-z0),V(x0,y0-.01f,-z0),V(x0,y0-.01f,z0),V(-x0,y0-.01f,z0),Wood);
                HipRoof(core,h+.55f,.62f,.14f,roof);
                break;
            }
            case 6:
            {
                // Mud walls under deep thatch, with a lean-to for the cow.
                var mud=Pick(MudBrick);var straw=Pick([new("a08a5c"),new("8d7a54"),new("b19a68")]);var hut=new Shell(-w*.05f,0,w*.76f,d*.80f);
                mesh.Box(hut.X,-.7f,0,hut.W,1.30f,hut.D,mud,Clay);Pane(hut,0,0,-.05f,.24f,.48f,.02f,3,timber);Panel(hut,0,0,.0f,hut.W,.16f,.012f,new("d9cbb0"),Plaster);
                HipRoof(hut,.58f,.82f,.22f,straw,Thatch);LeanTo(w*.40f,0,w*.24f,d*.6f,.36f,.50f,straw.Darkened(.1f),Thatch);foreach(int q in new[]{-1,1})mesh.Beam(new(w*.48f,-.2f,q*d*.25f),new(w*.48f,.40f,q*d*.25f),.035f,Wood);
                break;
            }
            case 8:
            {
                // Tall merchant house: an open timber gallery on every floor under one deep tiled roof.
                int floors=wealth>.4f&&R()<.6f?4:3;float each=R(.62f,.70f),h=floors*each+.10f;var room=new Shell(0,-.16f,w,d-.32f);var paint=timber.Lerp(wall,.25f);
                mesh.Box(0,-.8f,room.Z,w,h+.8f,room.D,wall,Plaster);mesh.Box(0,-.8f,0,w+.06f,.90f,d+.06f,plinth,Masonry);
                int n=Math.Max(3,(int)(w/.42f));
                for(int f=0;f<floors;f++)
                {
                    float y=f*each+.10f;Posts(0,d/2-.05f,w*.95f,n+1,y,y+each-.03f,.05f,paint);
                    if(f>0){mesh.Box(0,y-.03f,d/2-.14f,w+.03f,.05f,.36f,paint.Darkened(.1f));Rail(0,y+.02f,d/2-.03f,w*.96f,paint.Lightened(.12f),.17f);}
                    for(int i=0;i<n;i++)Pane(room,0,((i+.5f)/n-.5f)*w*.92f,y+.02f,.20f,each*.72f,.02f,(i+f)%3==0?1:2,timber);
                    foreach(int side in new[]{1,2,3})Row(room,side,side==1?3:2,y+.16f,.15f,.30f,timber,f%2==0?Pick(Teak):null,.25f);
                    if(f>0&&R()<.5f)mesh.Box(R(-.3f,.3f)*w,y+.02f,d/2+.01f,.24f,.18f,.012f,Pick(Cottons,.08f),Cloth);
                }
                HipRoof(new(0,0,w,d),h,R(.52f,.66f),.20f,roof);
                if(R()<.5f){float k=w*.34f;mesh.Box(0,h,0,k,Min(w,d)*.36f,k,wall,Plaster);HipRoof(new(0,0,k,k),h+Min(w,d)*.36f,.62f,.12f,roof);Row(new(0,0,k,k),0,2,h+Min(w,d)*.20f,.12f,.16f,timber,null,0);}
                break;
            }
            case 9:
            {
                // Two gables side by side, one of them turned to the street, with a lean-to shop between.
                float a=w*R(.44f,.56f),h1=R(1.35f,1.75f),h2=R(1.0f,1.45f);int q=R()<.5f?1:-1;var one=new Shell(q*(w-a)/2,0,a,d);var two=new Shell(-q*a/2,-d*.06f,w-a,d*.88f);var other=Pick(SuratPaint,.06f);
                mesh.Box(one.X,-.8f,0,a,h1+.8f,d,wall,Plaster);mesh.Box(two.X,-.8f,two.Z,two.W,h2+.8f,two.D,other,Plaster);mesh.Box(0,-.8f,0,w+.05f,.88f,d+.05f,plinth,Masonry);
                GableRoof(one,h1,R(.70f,.85f),.14f,roof,wall,Plaster,true);GableRoof(two,h2,R(.50f,.62f),.14f,Pick(ClayRoof,.16f),other,Plaster);
                Pane(one,0,0,.08f,.26f,.52f,.02f,2,timber);Oriel(one,0,0,.86f,a*.60f,.46f,.20f,timber,roof);Row(two,0,2,.18f,.18f,.34f,timber,Pick(Teak),0);if(h2>1.2f)Row(two,0,2,.80f,.16f,.28f,timber,null,.1f);
                foreach(int side in new[]{1,2,3}){Row(one,side,2,.86f,.15f,.28f,timber,null,.2f);Row(two,side,2,.30f,.15f,.28f,timber,null,.3f);}
                LeanTo(two.X,two.D/2+.10f,two.W*.96f,.42f,.62f,.76f,R()<.5f?roof:Pick(Cottons),R()<.5f?Tile:Cloth);
                break;
            }
            case 10:
            {
                // Banker's mansion: a tower room over the stair, arcaded top floor, kiosks and a painted frieze.
                float each=.74f,h=2*each+.12f,q=R()<.5f?1:-1,t=w*.40f;mesh.Box(0,-.8f,0,w+.10f,.94f,d+.10f,plinth,Masonry);mesh.Box(0,0,0,w,h,d,wall,Plaster);
                int n=Math.Max(3,(int)(w/.48f));
                for(int i=0;i<n;i++)
                {
                    float u=((i+.5f)/n-.5f)*w*.94f,b=w/n*.62f;if(i!=n/2)Pane(s,0,u,.24f,.18f,.36f,.02f,1,timber);Arch(s,0,u,each+.16f,b,each*.68f,new("33241a"),.025f,lime);Ledge(s,0,u,each+.12f,b+.10f,.035f,.07f,lime);
                }
                Arch(s,0,0,.10f,.38f,.56f,timber.Darkened(.3f),.035f,lime);foreach(int side in new[]{1,2,3}){Row(s,side,3,.24f,.15f,.30f,timber,null,.2f);for(int i=-1;i<=1;i++)Arch(s,side,i*(side==1?w:d)*.30f,each+.18f,.20f,.42f,new("33241a"),.02f,lime);}
                Course(s,each+.03f,.06f,.05f,lime);Course(s,h-.10f,.06f,.14f,lime);Terrace(s,h,lime,Plaster,earth,.18f,true);
                var tower=new Shell(q*(w-t)/2,-d*.18f,t,d*.5f);mesh.Box(tower.X,h,tower.Z,t,.78f,tower.D,wall.Lightened(.04f),Plaster);for(int side=0;side<4;side++)foreach(int k in new[]{-1,1})Arch(tower,side,k*(side<2?t:tower.D)*.23f,h+.16f,.18f,.42f,new("33241a"),.02f,lime);
                Course(tower,h+.74f,.05f,.12f,lime);HipRoof(tower,h+.80f,.50f,.14f,roof);
                Chhatri(-q*(w/2-.24f),h+.17f,d/2-.24f,.42f,lime,R()<.5f?Limed:wall);
                break;
            }
            default:
            {
                // Godown: thick brick walls, small high openings, a row of low vaults for a roof.
                float h=R(1.05f,1.25f);var brick=Pick([new("b0785a"),new("a56c50"),new("bd8a68")]);mesh.Box(0,-.8f,0,w,h+.8f,d,brick,Brick);Course(s,h-.10f,.08f,.05f,lime,Plaster);
                int n=Math.Max(2,(int)(w/.62f));
                for(int i=0;i<n;i++)
                {
                    float u=((i+.5f)/n-.5f)*w,r=w/n*.48f;Arch(s,0,u,-.05f,r*1.1f,.74f,timber.Darkened(.2f),.03f,lime);Pane(s,1,u,.62f,.13f,.18f,.02f,1,timber);
                    for(int k=0;k<6;k++){float a=PI*k/6,b=PI*(k+1)/6;mesh.Face(new(u+r*Cos(a),h+.34f*Sin(a),d/2),new(u+r*Cos(a),h+.34f*Sin(a),-d/2),new(u+r*Cos(b),h+.34f*Sin(b),-d/2),new(u+r*Cos(b),h+.34f*Sin(b),d/2),lime.Darkened(.06f),Plaster);
                        mesh.Face(new(u,h,d/2),new(u+r*Cos(a),h+.34f*Sin(a),d/2),new(u+r*Cos(b),h+.34f*Sin(b),d/2),new(u+r*Cos(b),h+.34f*Sin(b),d/2),lime,Plaster);}
                }
                for(int k=0;k<4;k++)Cargo(R(-.4f,.4f)*w,.0f,d/2+.22f);
                break;
            }
        }
    }
}
