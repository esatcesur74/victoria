using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Houses of Cairo: ground floors of striped limestone, plastered storeys stepping out over the lane on stone corbels,
// oriels of turned wood, and flat roofs with scoops that catch the north wind.
internal sealed partial class Port
{
    private static readonly Color[] Muqattam=[new("cdb892"),new("c3ad86"),new("d6c5a0"),new("b9a47e"),new("c9b08a"),new("bfa988")];
    private static readonly Color[] NilePlaster=[new("c9b08a"),new("bb9f76"),new("d6c4a2"),new("b08f66"),new("c2a47c"),new("a98a63"),new("cdb791"),new("b89a78"),new("c79f78"),new("a8926f")];
    private static readonly Color[] Turned=[new("5a3b26"),new("6a4830"),new("4c3222"),new("74523a"),new("5f4430")];
    private static readonly Color Ablaq=new("94604a");

    // Pointed opening of the Mamluk builders.
    private void Ogive(Shell s,int side,float u,float y,float w,float h,Color fill,float proud=.02f,Color? rim=null)
    {
        if(rim is Color c)Ogive(s,side,u,y,w+.12f,h+.09f,c,proud*.5f);
        int layer=w<.9f&&fill.Luminance<.2f&&fill.R-fill.B<.10f?Plaster:0;
        float a=w/2,rise=Min(a*1.30f,h*.62f),spring=h-rise;
        Panel(s,side,u,y,w,spring,proud,fill,layer);
        float Top(float t)=>rise*Sqrt(Max(0,2.25f-(Abs(t)+.5f)*(Abs(t)+.5f)))/1.4142f;
        int mark=mesh.Mark;
        for(int i=0;i<8;i++)
        {
            float t=-1+i*.25f,v=t+.25f;
            mesh.Face(On(s,side,u+t*a,y+spring,proud),On(s,side,u+v*a,y+spring,proud),On(s,side,u+v*a,y+spring+Top(v),proud),On(s,side,u+t*a,y+spring+Top(t),proud),fill,layer);
        }
        if(proud<.06f)mesh.Flat(mark);
    }
    // Alternating courses of cream and red stone.
    private void Striped(Shell s,float from,float to,Color red,float step=.13f)
    {
        for(float y=from+step;y<to-step*.6f;y+=2*step)
            for(int side=0;side<4;side++)Panel(s,side,0,y,side<2?s.W:s.D,step,.006f,red.Darkened(R(0,.08f)),Masonry);
    }

    // Oriel of turned lattice: tall screens below, a row of small lights above, a cornice and a little bay for the water jars.
    private void Mashrabiya(Shell s,int side,float u,float y,float w,float h,float deep,Color timber)
    {
        Vector3 P(float a,float v,float o)=>On(s,side,u+a*w/2,v,o);
        var dark=timber.Darkened(.25f);var pale=timber.Lightened(.12f);
        int props=w>.8f?3:2;
        for(int i=0;i<props;i++){float a=-.86f+1.72f*i/(props-1);mesh.Beam(P(a,y-.24f,.01f),P(a,y+.01f,deep*.88f),.045f,dark);}
        mesh.Face(P(-1,y,deep),P(1,y,deep),P(1,y+h,deep),P(-1,y+h,deep),timber);
        mesh.Face(P(1,y,deep),P(1,y,0),P(1,y+h,0),P(1,y+h,deep),timber.Darkened(.08f));mesh.Face(P(-1,y,0),P(-1,y,deep),P(-1,y+h,deep),P(-1,y+h,0),timber.Darkened(.08f));
        mesh.Face(P(-1,y,0),P(1,y,0),P(1,y,deep),P(-1,y,deep),timber.Darkened(.45f));
        var front=side<2?new Shell(s.X,s.Z,s.W,s.D+2*deep):new Shell(s.X,s.Z,s.W+2*deep,s.D);
        int n=Math.Max(2,(int)(w/.19f));
        for(int i=0;i<n;i++)
        {
            float t=u+((i+.5f)/n-.5f)*w*.95f;
            Pane(front,side,t,y+h*.20f,w/n*.80f,h*.38f,.012f,1,timber);Pane(front,side,t,y+h*.65f,w/n*.72f,h*.22f,.012f,1,timber);
        }
        var c=On(s,side,u,0,deep/2);var box=new Shell(c.X,c.Z,side<2?w:deep,side<2?deep:w);
        foreach(int f in side<2?new[]{2,3}:new[]{0,1})Pane(box,f,0,y+h*.20f,deep*.66f,h*.60f,.012f,1,timber);
        Ledge(front,side,u,y,w*1.04f,.045f,.035f,pale);Ledge(front,side,u,y+h*.13f,w*1.02f,.025f,.03f,pale);Ledge(front,side,u,y+h*.60f,w*1.02f,.025f,.03f,pale);
        Ledge(front,side,u,y+h-.05f,w*1.12f,.06f,.07f,pale);
        mesh.Face(P(-1.12f,y+h+.01f,deep+.07f),P(1.12f,y+h+.01f,deep+.07f),P(1.08f,y+h+.06f,0),P(-1.08f,y+h+.06f,0),dark);
        if(w>.5f)
        {
            var bay=On(front,side,u,y+h*.22f,.06f);mesh.Box(bay.X,bay.Y,bay.Z,side<2?w*.30f:.12f,h*.20f,side<2?.12f:w*.30f,pale);
        }
    }
    // Sloping scoop on the roof, open towards the north wind. North lies to the left of this map.
    private void Malqaf(float x,float z,float h,float size,Color lime)
    {
        var north=mesh.Frame.Basis.Inverse()*new Vector3(-.966f,0,.259f);
        int f=Abs(north.X)>Abs(north.Z)?north.X>0?2:3:north.Z>0?0:1;
        var s=new Shell(x,z,size,size);float w=size,back=size,low=.24f,high=.24f+size*.95f;
        Vector3 P(float a,float v,float o)=>On(s,f,a*w/2,h+v,o);
        mesh.Face(P(1,0,0),P(1,0,-back),P(1,low,-back),P(1,high,0),lime,Plaster);mesh.Face(P(-1,0,-back),P(-1,0,0),P(-1,high,0),P(-1,low,-back),lime,Plaster);
        mesh.Face(P(1,0,-back),P(-1,0,-back),P(-1,low,-back),P(1,low,-back),lime.Darkened(.05f),Plaster);
        mesh.Face(P(-1,0,-.02f),P(1,0,-.02f),P(1,high,-.02f),P(-1,high,-.02f),new Color("241b14"));
        mesh.Face(P(-1.12f,high+.02f,.09f),P(1.12f,high+.02f,.09f),P(1.12f,low+.02f,-back-.05f),P(-1.12f,low+.02f,-back-.05f),new Color("8a6b4a"));
        foreach(float a in new[]{-1f,0,1f})mesh.Beam(P(a*.96f,0,.01f),P(a*.96f,high,.01f),.035f,Wood);
    }
    private void CaireneRoof(Shell s,float y,Color lime,Color timber,float rich)
    {
        Terrace(s,y,lime,Plaster,new Color("c3ad86").Darkened(R(0,.12f)),R(.14f,.24f));
        float w=s.W,d=s.D,kind=R();
        if(R()<.34f+.3f*rich&&Min(w,d)>1.1f)Malqaf(s.X+(R()<.5f?-1:1)*w*.24f,s.Z-d*.22f,y,R(.40f,.56f),lime.Lightened(.05f));
        if(kind<.26f)
        {
            var hut=new Shell(s.X+(R()<.5f?-1:1)*w*.25f,s.Z+d*.16f,w*.40f,d*.40f);
            mesh.Box(hut.X,y,hut.Z,hut.W,.50f,hut.D,lime.Darkened(.04f),Plaster);Pane(hut,0,0,y+.02f,.18f,.36f,.02f,2,timber);Terrace(hut,y+.50f,lime,Plaster,new("b9a27c"),.07f);
        }
        else if(kind<.48f)
        {
            // Reed matting on poles, where the household sleeps in summer.
            var mat=Pick([new("bfa676"),new("ab9364"),new("cbb588"),new("d9ceb4"),new("8f4a3a")],.06f);float a=w*.30f,b=d*.24f,h=y+.50f;
            foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})mesh.Beam(new(s.X+i*a,y,s.Z+j*b),new(s.X+i*a,h,s.Z+j*b),.028f,Wood);
            for(int i=0;i<4;i++){float u0=-1.1f+i*.55f,u1=u0+.55f,g=.03f*(i%2);mesh.Face(new(s.X+u0*a,h+g,s.Z+b*1.1f),new(s.X+u1*a,h+.03f-g,s.Z+b*1.1f),new(s.X+u1*a,h+.06f-g,s.Z-b*1.1f),new(s.X+u0*a,h+.03f+g,s.Z-b*1.1f),mat.Darkened(.05f*(i%2)),Cloth);}
        }
        else if(kind<.62f&&rich>.25f)
        {
            // Wooden lantern over the hall.
            float r=Min(w,d)*.19f;var p=new Vector3(s.X,y,s.Z+d*.10f);
            mesh.Lathe(p,timber,0,8,new(r,0),new(r,.26f),new(r*1.14f,.28f),new(r*1.14f,.31f));
            for(int i=0;i<8;i++){float a=Tau*(i+.5f)/8;var v=new Vector3(Cos(a),0,Sin(a))*r*.94f;mesh.Beam(p+v+Vector3.Up*.07f,p+v+Vector3.Up*.23f,r*.42f,Night);}
            mesh.Lathe(p+Vector3.Up*.30f,new("9a8a70"),Plaster,8,new(r*1.05f,0),new(r*.72f,.16f),new(r*.2f,.25f),new(.01f,.26f));
        }
        else if(kind<.74f)
            for(int i=0;i<3;i++)mesh.Box(s.X+(i-1)*w*.25f,y+.03f,s.Z+R(-.12f,.12f)*d,w*.16f,.03f,d*.40f,Pick([new("8c2f2a"),new("9c4f3a"),new("2f4f63"),new("a87b3a"),new("d8c8a4")],.08f),Cloth);
        else if(kind<.82f)
        {
            // Pigeon tower, whitewashed, with rows of pots for the nests.
            var p=new Vector3(s.X-w*.22f,y,s.Z+d*.14f);mesh.Lathe(p,new("d9cbb0"),Plaster,10,new(.17f,0),new(.15f,.34f),new(.10f,.58f),new(.03f,.70f),new(.005f,.72f));
            for(int k=0;k<3;k++)for(int i=0;i<6;i++){float a=Tau*(i+.5f*k)/6,r=.165f-.018f*k;mesh.Box(p.X+Cos(a)*r,p.Y+.14f+k*.14f,p.Z+Sin(a)*r,.035f,.035f,.035f,Dark);}
        }
    }

    private void CaireneHome(int form,float w,float d,float rich)
    {
        var stone=Pick(Muqattam,.05f);var lime=Pick(NilePlaster,.05f);var timber=Pick(Turned,.08f);var s=new Shell(0,0,w,d);var red=Ablaq.Lerp(stone,R(.15f,.6f));
        // Ground floor of dressed stone; returns its height.
        void Foot(Shell f,float h,bool striped){mesh.Box(f.X,-.8f,f.Z,f.W,h+.8f,f.D,stone,Masonry);if(striped)Striped(f,.0f,h-.04f,red);}
        // Storey that steps out over the lane on corbels.
        Shell Storey(Shell under,float y,float h,float jut)
        {
            var u=new Shell(under.X,under.Z+jut/2,under.W,under.D+jut);mesh.Box(u.X,y,u.Z,u.W,h,u.D,lime,Plaster);
            Ledge(u,0,0,y-.02f,u.W+.02f,.05f,.03f,stone.Lightened(.06f),Masonry);
            int n=Math.Max(3,(int)(w/.40f));for(int i=0;i<n;i++){float t=((i+.5f)/n-.5f)*w*.94f;var a=On(under,0,t,y-.20f,0);var b=On(under,0,t,y-.01f,jut);mesh.Beam(a,b,.07f,stone.Darkened(.06f));}
            return u;
        }
        void Sides(Shell f,float y,float h)
        {
            Row(f,1,Math.Max(2,(int)(w/.62f)),y+h*.24f,.15f,.28f,timber,null,.22f);Row(f,2,Math.Max(2,(int)(d/.70f)),y+h*.24f,.14f,.26f,timber,null,.35f);Row(f,3,Math.Max(2,(int)(d/.70f)),y+h*.24f,.14f,.26f,timber,null,.35f);
        }
        void Door(Shell f,float u,float h){Ogive(f,0,u,.0f,.34f,h,new("4a3020"),.03f,red);Ledge(f,0,u,-.04f,.44f,.05f,.10f,stone);}
        switch(form)
        {
            case 0:
            {
                // Town house of two or three upper floors with one broad oriel over the other.
                int up=rich>.45f&&R()<.6f?3:2;float low=R(.78f,.90f),each=R(.64f,.72f),jut=R(.10f,.20f);
                Foot(s,low,R()<.35f+.4f*rich);Door(s,-w*.24f,.60f);Pane(s,0,w*.20f,.34f,.24f,.24f,.02f,1,timber);Pane(s,0,w*.02f,.52f,.13f,.13f,.02f,1,timber);
                var f=s;
                for(int i=0;i<up;i++)
                {
                    float y=low+i*each;f=Storey(f,y,each,i==0?jut:R()<.4f?.08f:0);Sides(f,y,each);
                    float at=(i%2==0?1:-1)*w*.18f;Mashrabiya(f,0,at,y+.10f,w*(i==up-1?.44f:.50f),each*.76f,.22f,timber);
                    Window(f,0,-Sign(at)*w*.34f,y+each*.26f,.16f,.30f,timber);
                }
                CaireneRoof(f,low+up*each,lime,timber,rich);break;
            }
            case 1:
            {
                // Merchant's house round a court, with an arched loggia facing north and a palm.
                float low=.84f,each=.72f,h=low+each,side=Min(w,d)*.32f;
                Shell[] wing=[new(0,d/2-side/2,w,side),new(0,-d/2+side/2,w,side),new(w/2-side*.4f,0,side*.8f,d-2*side),new(-w/2+side*.4f,0,side*.8f,d-2*side)];
                float[] tall=[h,h+each*.9f,h,low+.3f];
                for(int i=0;i<4;i++)
                {
                    Foot(wing[i],low,i==0);mesh.Box(wing[i].X,low,wing[i].Z,wing[i].W,tall[i]-low,wing[i].D,lime,Plaster);Course(wing[i],low-.02f,.045f,.03f,stone.Lightened(.05f),Masonry);
                    if(i<2)CaireneRoof(wing[i],tall[i],lime,timber,1);else Terrace(wing[i],tall[i],lime,Plaster,new("bfa882"),.14f);
                }
                Door(wing[0],w*.18f,.66f);foreach(float u in new[]{-.30f,-.02f})Mashrabiya(wing[0],0,u*w,low+.10f,w*.26f,.54f,.24f,timber);Mashrabiya(wing[0],0,w*.32f,low+.10f,w*.20f,.54f,.20f,timber);
                Row(wing[0],1,3,low+.18f,.15f,.3f,timber);foreach(int q in new[]{-1,1})Ogive(wing[1],0,q*w*.11f,low-.02f,w*.18f,.60f,new("33261c"),.02f,stone.Lightened(.08f));Ogive(wing[1],0,0,.02f,w*.30f,.70f,new("33261c"),.02f,red);
                for(int q=2;q<4;q++)Row(wing[q],q,3,low*.45f,.13f,.26f,timber,null,.2f);
                mesh.Box(0,-.05f,0,w-side*1.6f,.08f,d-2*side,new("c9b896"),Paving);mesh.Lathe(new(0,.03f,0),Marble,Masonry,8,new(.16f,0),new(.16f,.10f),new(.01f,.11f));
                var tree=mesh.World(new(w*.10f,0,d*.06f));Plant(R()<.7f?Palm:Orchard,tree.X,tree.Z,R(1.5f,2.1f));break;
            }
            case 2:
            {
                // Tenement over a row of shops.
                int up=rich>.3f?3:2;float low=.78f,each=.60f,h=low+up*each;
                Foot(s,low,false);Shopfront(s,w,low,timber,Pick([new("b98f55"),new("9c4f3a"),new("d8caa8"),new("6f7a58"),new("44606a")],.06f));
                mesh.Box(0,low,.05f,w,h-low,d+.10f,lime,Plaster);var f=new Shell(0,.05f,w,d+.10f);int n=Math.Max(3,(int)(w/.46f));
                Ledge(f,0,0,low-.03f,w+.04f,.05f,.05f,stone,Masonry);
                for(int i=0;i<up;i++)
                {
                    float y=low+i*each;for(int k=0;k<n;k++){float u=((k+.5f)/n-.5f)*w*.94f;if((k+i)%3==0)Mashrabiya(f,0,u,y+.08f,w/n*.82f,each*.74f,.15f,timber);else Pane(f,0,u,y+.12f,.17f,.32f,.02f,1,timber);}
                    Course(f,y+each-.03f,.03f,.02f,stone,Plaster);Sides(f,y,each);
                }
                CaireneRoof(f,h,lime,timber,rich);break;
            }
            case 3:
            {
                // Mud-brick house of the poor.
                var clay=Pick(MudBrick,.06f).Lerp(lime,.35f);float h=R(.70f,.86f)*(R()<.45f?1.85f:1);
                FlatBlock(0,0,w,d,h,clay,true);
                if(R()<.4f){var up=new Shell(-w*.18f,-d*.14f,w*.58f,d*.62f);mesh.Box(up.X,h,up.Z,up.W,.62f,up.D,clay.Lightened(.05f),Clay);Pane(up,0,0,h+.02f,.17f,.38f,.02f,2,timber);Row(up,2,2,h+.24f,.11f,.18f,timber);Terrace(up,h+.62f,clay,Clay,clay.Darkened(.06f),.08f);}
                else for(int i=0;i<4;i++)mesh.Beam(new(R(-.4f,.4f)*w,h+.05f,-d*.3f+i*.07f),new(R(-.4f,.4f)*w,h+.07f,d*.2f+i*.05f),.05f,new("b39c66"));
                break;
            }
            case 4:
            {
                // Tall narrow house, whitewashed, five floors to the parapet.
                int up=3;float low=.80f,each=.62f;Foot(s,low,true);Door(s,0,.62f);var f=s;
                for(int i=0;i<up;i++){float y=low+i*each;f=Storey(f,y,each,i==1?.12f:.04f);Sides(f,y,each);if(i==1)Mashrabiya(f,0,0,y+.06f,w*.66f,each*1.55f,.24f,timber);else if(i==0)foreach(int q in new[]{-1,1})Window(f,0,q*w*.24f,y+.16f,.17f,.32f,timber);}
                CaireneRoof(f,low+up*each,lime,timber,rich);break;
            }
            case 5:
            {
                // Public fountain behind a bronze grille, with an open school for orphans above it.
                float low=1.04f,h=1.76f;Foot(s,low,true);Panel(s,0,-w*.12f,.22f,w*.46f,.62f,.012f,Marble,Masonry);Pane(s,0,-w*.12f,.28f,w*.38f,.50f,.03f,1,new("7a6a3a"));Panel(s,0,-w*.12f,.88f,w*.46f,.10f,.014f,blueTile,Faience);
                Ogive(s,0,w*.32f,0,.30f,.78f,new("3d2a1c"),.03f,red);Ledge(s,0,-w*.12f,.12f,w*.52f,.07f,.16f,Marble,Masonry);
                float back=d*.55f;mesh.Box(0,low,-d/2+back/2,w,h-low,back,lime,Plaster);mesh.Box(0,low,d/2-(d-back)/2,w,.05f,d-back,timber);
                Posts(0,d/2-.05f,w*.92f,4,low,h-.04f,.055f,timber);Rail(0,low+.04f,d/2-.05f,w*.92f,timber,.18f);foreach(int q in new[]{-1,1})mesh.Beam(new(q*w*.46f,low,-d/2+back),new(q*w*.46f,h,-d/2+back),.055f,timber);
                mesh.Box(0,h-.04f,0,w+.02f,.07f,d+.02f,timber);var t=Vector3.Down*.03f;Vector3 a=new(-w/2-.22f,h-.02f,d/2+.32f),b=new(w/2+.22f,h-.02f,d/2+.32f),c=new(w/2+.06f,h+.12f,d/2-.05f),e=new(-w/2-.06f,h+.12f,d/2-.05f);
                mesh.Face(a,b,c,e,timber.Lightened(.1f));mesh.Face(a+t,b+t,b,a,timber.Darkened(.3f));
                Row(s with{Z=-d/2+back/2,D=back},1,2,low+.2f,.14f,.28f,timber);CaireneRoof(s,h+.03f,lime,timber,rich);break;
            }
            case 6:
            {
                // House with a lofty hall: low entrance range, tall block behind with a wind scoop and long oriel.
                float low=.82f,h=1.50f,top=2.35f,front=d*.45f;var a=new Shell(0,d/2-front/2,w,front);var b=new Shell(-w*.08f,-d/2+(d-front)/2,w*.84f,d-front);
                Foot(a,low,true);mesh.Box(a.X,low,a.Z,a.W,h-low,a.D,lime,Plaster);Door(a,w*.26f,.62f);Mashrabiya(a,0,-w*.14f,low+.06f,w*.60f,.56f,.26f,timber);Row(a,2,2,low+.2f,.14f,.28f,timber);Row(a,3,2,low+.2f,.14f,.28f,timber);Terrace(a,h,lime,Plaster,new("bfa882"),.15f);
                mesh.Box(b.X,-.8f,b.Z,b.W,top+.8f,b.D,lime,Plaster);foreach(int q in new[]{-1,1})Ogive(b,0,q*b.W*.22f,h+.22f,.20f,.42f,new("2a211a"),.02f,stone);for(int side=1;side<4;side++)Row(b,side,2,h+.24f,.15f,.34f,timber);Row(b,1,3,.9f,.14f,.28f,timber);
                Terrace(b,top,lime,Plaster,new("bfa882"),.14f,true);Malqaf(b.X-b.W*.2f,b.Z,top,.52f,lime);float r=Min(b.W,b.D)*.20f;var p=new Vector3(b.X+b.W*.20f,top,b.Z);mesh.Lathe(p,timber,0,8,new(r,0),new(r,.24f),new(r*1.12f,.27f));mesh.Dome(p+Vector3.Up*.26f,r*1.02f,r*.7f,new("9a8a70"),Plaster,8,3);break;
            }
            default:
            {
                // Two floors and a roof terrace under matting, a wing standing one floor higher.
                float low=.76f,h=1.46f;Foot(s,low,R()<.3f);mesh.Box(0,low,0,w,h-low,d,lime,Plaster);Ledge(s,0,0,low-.02f,w+.02f,.045f,.03f,stone,Masonry);Door(s,w*.22f,.58f);Pane(s,0,-w*.2f,.36f,.2f,.2f,.02f,1,timber);Sides(s,low,.70f);
                if(R()<.7f)Mashrabiya(s,0,-w*.14f,low+.08f,w*.42f,.52f,.20f,timber);else Row(s,0,3,low+.18f,.16f,.30f,timber);
                var up=new Shell(w*.24f,-d*.1f,w*.52f,d*.80f);mesh.Box(up.X,h,up.Z,up.W,.62f,up.D,lime.Lightened(.05f),Plaster);Row(up,0,2,h+.18f,.13f,.26f,timber);Row(up,2,2,h+.18f,.13f,.26f,timber);Row(up,1,2,h+.18f,.13f,.26f,timber);Pane(up,3,0,h+.03f,.18f,.40f,.02f,2,timber);
                Terrace(up,h+.62f,lime,Plaster,new("bfa882"),.12f);CaireneRoof(s with{X=-w*.26f,W=w*.48f},h,lime,timber,rich);break;
            }
        }
    }
}
