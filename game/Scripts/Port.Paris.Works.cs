using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Monuments of Paris around 1600. In every church the choir lies towards local +x, which on this map is close to the true east.
internal sealed partial class Port
{
    private static readonly Color Lutetian=new("c4b99f"),LutetianOld=new("aca28a"),SlateBlue=new("596169");

    // Draws in a frame moved and turned within the present one.
    private void Nested(Vector3 at,float turn,Action draw){var before=mesh.Frame;mesh.Frame=before*new Transform3D(new Basis(Vector3.Up,turn),at);draw();mesh.Frame=before;}
    // Wheel of glass between stone spokes.
    private void Rose(Shell s,int side,float u,float y,float r,Color stone)
    {
        int n=r>.35f?16:10;Vector3 A(float t,float k,float o)=>On(s,side,u+Cos(t)*r*k,y+Sin(t)*r*k,o);
        for(int i=0;i<n;i++)
        {
            float p=Tau*i/n,q=Tau*(i+1)/n;mesh.Face(A(p,1,.03f),A(q,1,.03f),A(0,0,.03f),A(0,0,.03f),Glass);
            mesh.Beam(A(p,1.03f,.03f),A(q,1.03f,.03f),r*.16f,stone.Lightened(.06f));mesh.Beam(A(p,.14f,.045f),A(p,1,.045f),r*.06f,stone.Lightened(.05f));mesh.Beam(A(p,.58f,.045f),A(q,.58f,.045f),r*.05f,stone);
        }
    }
    // Needle of lead or slate over an open lantern.
    private void Fleche(float x,float y,float z,float r,float h,Color skin,int layer=Lead)
    {
        for(int i=0;i<8;i++){float a=Tau*(i+.5f)/8;mesh.Beam(new(x+r*Cos(a),y-.2f,z+r*Sin(a)),new(x+r*Cos(a),y+h*.22f,z+r*Sin(a)),r*.26f,skin.Darkened(.12f));}
        mesh.Lathe(new(x,y-.3f,z),skin,layer,8,new(r*1.15f,0),new(r*1.15f,.34f),new(r*.5f,.36f));mesh.Lathe(new(x,y+h*.20f,z),skin,layer,8,new(r*1.18f,0),new(r*1.20f,h*.03f),new(r*.62f,h*.16f),new(.012f,h*.80f));
        for(int i=0;i<8;i++){float a=Tau*(i+.5f)/8;Pinnacle(x+r*1.02f*Cos(a),y+h*.22f,z+r*1.02f*Sin(a),r*.10f,h*.16f,skin);}
        mesh.Beam(new(x,y+h*.98f,z),new(x,y+h*1.12f,z),.022f,Gilding);mesh.Beam(new(x-.06f,y+h*1.07f,z),new(x+.06f,y+h*1.07f,z),.022f,Gilding);
    }

    // West: 0 gable with a rose, 1 a pair of great towers, 2 one tower at the corner, 3 a tower before the nave.
    private readonly record struct Minstrel(float Length,float Nave,float Height,float Aisle,int West,float Tower,float Fleche=0,int Cover=Slate,bool Fly=true,bool Spire=false);
    // French church: aisles, clerestory, round choir with its ring of buttresses, steep roof.
    private void GothicChurch(float x,float z,float yaw,Minstrel m,Color stone,Color cover)
    {
        mesh.At(Surface(x,z),yaw);
        float l=m.Length,w=m.Nave,h=m.Height,a=m.Aisle,low=a>0?h*.50f:h,r=w/2,pitch=1.35f,rise=r*pitch;int skin=m.Cover;
        float head=a>0?a*.86f:0,cx=l/2-r-head,x0=-l/2,span=cx-x0,mid=(cx+x0)/2,out0=r+a;
        var nave=new Shell(mid,0,span,w);var wide=new Shell(mid,0,span,w+2*a);var rim=stone.Lightened(.05f);
        mesh.Box(mid,-1.6f,0,span+.16f,1.74f,w+2*a+.2f,stone.Darkened(.12f),Masonry);if(a>0)mesh.Box(mid,0,0,span,low,w+2*a,stone,Masonry);mesh.Box(mid,0,0,span,h,w,stone,Masonry);
        // Main roof runs into a half cone over the choir.
        foreach(int q in new[]{-1,1})
        {
            Vector3 e0=new(x0,h-.03f,q*(r+.05f)),e1=new(cx,h-.03f,q*(r+.05f)),t0=new(x0,h+rise,0),t1=new(cx,h+rise,0);if(q>0)mesh.Face(e0,e1,t1,t0,cover,skin);else mesh.Face(e1,e0,t0,t1,cover,skin);
            if(a<=0)continue;float y1=low+a*.46f;Vector3 f0=new(x0,low,q*(out0+.04f)),f1=new(cx,low,q*(out0+.04f)),g0=new(x0,y1,q*r),g1=new(cx,y1,q*r);if(q>0)mesh.Face(f0,f1,g1,g0,cover,skin);else mesh.Face(f1,f0,g0,g1,cover,skin);
        }
        mesh.Beam(new(x0,h+rise,0),new(cx,h+rise,0),.06f,cover.Lightened(.10f));mesh.Face(new(x0,h,-r),new(x0,h,r),new(x0,h+rise,0),new(x0,h+rise,0),stone,Masonry);
        const int sides=6;Vector3 P(int i,float q,float y){float t=PI*i/sides-PI/2;return new(cx+q*Cos(t),y,q*Sin(t));}
        for(int i=0;i<sides;i++)
        {
            float half=PI/sides/2;mesh.Face(P(i+1,r,low-.1f),P(i,r,low-.1f),P(i,r,h),P(i+1,r,h),stone,Masonry);mesh.Face(P(i+1,r+.05f,h-.03f),P(i,r+.05f,h-.03f),new(cx,h+rise,0),new(cx,h+rise,0),cover,skin);
            if(a>0){mesh.Face(P(i+1,out0,-1.5f),P(i,out0,-1.5f),P(i,out0,low),P(i+1,out0,low),stone,Masonry);mesh.Face(P(i+1,out0+.04f,low),P(i,out0+.04f,low),P(i,r,low+a*.46f),P(i+1,r,low+a*.46f),cover,skin);}else mesh.Face(P(i+1,r,-1.5f),P(i,r,-1.5f),P(i,r,low),P(i+1,r,low),stone,Masonry);
            float at=PI*(i+.5f)/sides-PI/2;
            Nested(new(cx,0,0),PI/2-at,()=>
            {
                var inner=new Shell(0,0,2*r*Sin(half),2*r*Cos(half));float from=a>0?low+a*.46f+.05f:h*.22f;Tracery(inner,0,0,from,inner.W*.56f,h-from-.10f,stone);Ledge(inner,0,0,h-.05f,inner.W+.04f,.05f,.05f,rim,Masonry);
                if(a>0){var outer=new Shell(0,0,2*out0*Sin(half),2*out0*Cos(half));Tracery(outer,0,0,low*.26f,Min(.42f,outer.W*.50f),low*.60f,stone);Ledge(outer,0,0,low-.05f,outer.W+.04f,.05f,.05f,rim,Masonry);}
            });
        }
        for(int i=0;i<=sides;i++){float at=PI*i/sides-PI/2;Nested(new(cx,0,0),PI/2-at,()=>Buttress(0));}
        // Local z runs outwards from the axis here.
        void Buttress(float u)
        {
            if(a<=0){mesh.Box(u,-1.4f,r+.07f,.12f,1.4f+h*.94f,.20f,rim,Masonry);Pinnacle(u,h*.94f,r+.08f,.05f,.52f,stone);return;}
            float zo=out0+.10f;mesh.Box(u,-1.5f,zo,.14f,1.5f+low*1.05f,.30f,rim,Masonry);
            if(m.Fly){mesh.Box(u,low*1.05f,zo-.03f,.12f,low*.42f,.20f,stone,Masonry);Pinnacle(u,low*1.47f,zo-.03f,.055f,.44f,stone);mesh.Beam(new(u,low*1.40f,zo-.06f),new(u,h*.90f,r),.070f,rim);if(h>2.4f)mesh.Beam(new(u,low*1.16f,zo-.06f),new(u,h*.72f,r),.055f,stone);}
            else Pinnacle(u,low*1.05f,zo-.03f,.045f,.30f,stone);
        }
        // Transept a third of the way from the choir.
        float cross=cx-span*.24f,tw=w*.94f;bool arms=a>0&&l>4.2f;
        if(arms)
        {
            var arm=new Shell(cross,0,tw,w+2*a+.34f);mesh.Box(cross,-1.5f,0,tw,1.5f+h,arm.D,stone,Masonry);GableRoof(arm,h,pitch,.03f,cover,stone,Masonry,true,skin,0);
            foreach(int side in new[]{0,1})
            {
                Rose(arm,side,0,h*.74f,tw*.33f,stone);for(int i=-1;i<=1;i++)Tracery(arm,side,i*tw*.26f,h*.34f,tw*.20f,h*.20f,stone);Ogive(arm,side,0,-.02f,tw*.34f,low*.56f,new("3f2f22"),.04f,rim);Panel(arm,side,0,h+rise*.22f,tw*.12f,tw*.16f,.03f,Glass);
                foreach(int q in new[]{-1,1}){var p=On(arm,side,q*tw*.5f,0,0);mesh.Box(p.X,-.8f,p.Z,.17f,.8f+h,.17f,rim,Masonry);Pinnacle(p.X,h,p.Z,.075f,.66f,stone);}
            }
        }
        int bays=Math.Max(2,(int)Round(span/.62f));float bay=span/bays;
        for(int i=0;i<=bays;i++)
        {
            float u=x0+i*bay;bool Hit(float v)=>arms&&Abs(v-cross)<tw/2+.09f;
            if(!Hit(u)&&i<bays&&(i>0||m.West!=1)){Buttress(u);Nested(Vector3.Zero,PI,()=>Buttress(-u));}
            float c=u+bay/2;if(i==bays||Hit(c)||m.West==1&&i<2)continue;
            foreach(int side in new[]{0,1}){float at=(side==0?1:-1)*(c-mid);if(a>0){Tracery(wide,side,at,low*.24f,bay*.52f,low*.62f,stone);float from=low+a*.46f+.05f;Tracery(nave,side,at,from,bay*.48f,h-from-.10f,stone);}else Tracery(nave,side,at,h*.20f,bay*.58f,h*.70f,stone);}
        }
        foreach(int side in new[]{0,1}){if(a>0)Ledge(wide,side,0,low-.05f,span,.05f,.05f,rim,Masonry);Ledge(nave,side,0,h-.05f,span,.05f,.06f,rim,Masonry);}
        if(m.Fleche>0)Fleche(arms?cross:mid,h+rise-.05f,0,.13f+.02f*m.Fleche,m.Fleche,cover.Lightened(.05f));
        var gate=new Color("43301f");
        if(m.West==1)
        {
            // Two square towers, the gallery of kings and the west rose between them.
            float t=(w+2*a)*.40f,full=w+2*a+.10f,deep=t*1.02f,top=m.Tower,bx=x0+deep/2-.05f;var front=new Shell(bx,0,deep,full);mesh.Box(bx,-1.6f,0,deep,1.6f+h*1.02f,full,stone,Masonry);
            var middle=new Shell(bx,0,deep,full-2*t);
            for(int k=-1;k<=1;k++){float u=k*(full-t)/2,pw=t*(k==0?.60f:.50f);for(int j=0;j<3;j++)Ogive(front,3,u,-.02f,pw-j*.09f,h*.40f-j*.07f,j==2?gate:stone.Darkened(.06f+.10f*j),.05f+.004f*j,j==0?rim:null);}
            Ledge(front,3,0,h*.43f,full,.05f,.10f,rim,Masonry);for(int i=0;i<24;i++)Panel(front,3,((i+.5f)/24-.5f)*full*.96f,h*.45f,.035f,h*.095f,.05f,i%2==0?rim:stone.Darkened(.42f));Ledge(front,3,0,h*.55f,full,.05f,.11f,rim,Masonry);
            Rose(front,3,0,h*.745f,h*.155f,stone);foreach(int q in new[]{-1,1}){float u=q*(full-t)/2;Ogive(front,3,u,h*.59f,t*.70f,h*.33f,stone.Darkened(.10f),.03f,rim);foreach(int e in new[]{-1,1})Tracery(front,3,u+e*t*.16f,h*.60f,t*.24f,h*.26f,stone);}
            Ledge(front,3,0,h*.95f,full,.05f,.10f,rim,Masonry);for(int i=0;i<=22;i++){float u=(i/22f-.5f)*full*.97f;var p=On(front,3,u,h*.97f,.02f);mesh.Beam(new(p.X,h*.97f,p.Z),new(p.X,h*1.17f,p.Z),.030f,rim);}
            mesh.Box(bx,h*1.17f,0,deep+.12f,.07f,full+.10f,rim,Masonry);
            foreach(int q in new[]{-1,1})
            {
                var tower=new Shell(bx,q*(full-t)/2,deep,t);mesh.Box(bx,h,tower.Z,deep*.98f,top-h,t*.98f,stone,Masonry);foreach(int side in new[]{0,1,2,3})
                {
                    float len=side<2?deep:t;foreach(int e in new[]{-1,1}){Ogive(tower,side,e*len*.18f,h*1.24f,len*.24f,(top-h*1.24f)*.86f,stone.Darkened(.62f),.02f,rim);Panel(tower,side,e*len*.18f,h*1.24f,.022f,(top-h*1.24f)*.70f,.03f,stone);}
                    if(side<2&&(side==0)==(q>0))foreach(float y in new[]{.18f,.58f})foreach(int e in new[]{-1,1})Tracery(tower,side,e*len*.20f,h*y,len*.22f,h*.26f,stone);
                }
                foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){mesh.Box(bx+i*deep*.48f,-1,tower.Z+j*t*.48f,.17f,1+top,.17f,rim,Masonry);mesh.Box(bx+i*deep*.48f,top,tower.Z+j*t*.48f,.13f,.16f,.13f,rim,Masonry);}
                Course(tower,top-.04f,.07f,.09f,rim,Masonry);Battlement(tower,top+.03f,.09f,rim);mesh.Box(bx,top,tower.Z,deep-.1f,.05f,t-.1f,WeatheredLead,Lead);
            }
        }
        else
        {
            var front=new Shell(mid,0,span,w);Rose(front,3,0,h*.80f,w*.27f,stone);Tracery(front,3,0,h*.40f,w*.44f,h*.20f,stone);for(int j=0;j<2;j++)Ogive(front,3,0,-.02f,w*.42f-j*.09f,h*.34f-j*.06f,j==1?gate:stone.Darkened(.12f),.04f+.004f*j,j==0?rim:null);Panel(front,3,0,h+rise*.30f,w*.10f,w*.14f,.03f,Glass);
            if(a>0)foreach(int q in new[]{-1,1})Ogive(wide,3,q*(r+a*.5f),-.02f,a*.46f,low*.62f,gate,.03f,rim);foreach(int q in new[]{-1,1}){mesh.Box(x0,-.8f,q*r,.17f,.8f+h,.17f,rim,Masonry);Pinnacle(x0,h,q*r,.07f,.60f,stone);}
            if(m.West>=2)
            {
                float t=Max(.72f,w*.80f),top=m.Tower;var tower=m.West==2?new Shell(x0+t*.4f,-(out0+t*.42f),t,t):new Shell(x0-t*.42f,0,t,t);mesh.Box(tower.X,-1.5f,tower.Z,t,1.5f+top,t,stone,Masonry);
                foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){mesh.Box(tower.X+i*t*.48f,-1,tower.Z+j*t*.48f,.16f,1+top*.98f,.16f,rim,Masonry);Pinnacle(tower.X+i*t*.48f,top*.98f,tower.Z+j*t*.48f,.055f,.46f,stone);}
                foreach(float y in new[]{top*.34f,top*.66f,top-.04f})Course(tower,y,.05f,.06f,rim,Masonry);for(int side=0;side<4;side++){foreach(int e in new[]{-1,1})Ogive(tower,side,e*t*.18f,top*.71f,t*.20f,top*.23f,stone.Darkened(.60f),.02f,rim);Tracery(tower,side,0,top*.40f,t*.24f,top*.20f,stone);}
                if(m.West==3)Ogive(tower,3,0,-.02f,t*.42f,top*.24f,gate,.04f,rim);
                if(m.Spire)mesh.Lathe(new(tower.X,top,tower.Z),cover,skin,8,new(t*.50f,0),new(t*.44f,.10f),new(.012f,t*2.1f));else{Battlement(tower,top+.01f,.09f,rim);mesh.Lathe(new(tower.X,top+.01f,tower.Z),cover,skin,4,new(t*.60f,0),new(.01f,t*.30f));}
            }
        }
        Stamp(mask,new(x,z),l*.8f,2);
    }

    // Pavilion in the French manner: a tall block under a steep slate hood with a lead ridge and dormers.
    private void Pavilion(Shell s,float h,float roof,Color stone,Color slate,int floors,int bays,bool dome=false)
    {
        var trim=stone.Lightened(.06f);mesh.Box(s.X,-1.4f,s.Z,s.W,1.4f+h,s.D,stone,Masonry);Quoins(s,.05f,h,trim);float each=h/floors;
        for(int f=0;f<floors;f++){if(f>0)Course(s,f*each-.03f,.06f,.06f,trim,Masonry);for(int side=0;side<4;side++){int n=Math.Max(1,(int)Round(bays*(side<2?s.W:s.D)/Max(s.W,s.D)));for(int i=0;i<n;i++)Croisee(s,side,((i+.5f)/n-.5f)*(side<2?s.W:s.D)*.86f,f*each+each*.20f,.20f,each*.60f,trim);}}
        Course(s,h-.05f,.09f,.11f,trim,Masonry);
        if(dome){mesh.Lathe(new(s.X,h,s.Z),slate,Slate,4,new(s.W*.70f,0),new(s.W*.69f,roof*.30f),new(s.W*.56f,roof*.62f),new(s.W*.30f,roof*.88f),new(s.W*.16f,roof));mesh.Lathe(new(s.X,h+roof,s.Z),trim,Masonry,8,new(s.W*.13f,0),new(s.W*.13f,.30f),new(s.W*.17f,.32f));mesh.Lathe(new(s.X,h+roof+.32f,s.Z),WeatheredLead,Lead,8,new(s.W*.17f,0),new(s.W*.12f,.14f),new(.01f,.40f));return;}
        float cut=.80f;Vector3 V(float u,float v,float y)=>new(s.X+u*s.W/2,y,s.Z+v*s.D/2);float k=1-cut;
        Vector3[] foot=[V(-1.06f,1.06f,h),V(1.06f,1.06f,h),V(1.06f,-1.06f,h),V(-1.06f,-1.06f,h)];Vector3[] top=[V(-k,k,h+roof),V(k,k,h+roof),V(k,-k,h+roof),V(-k,-k,h+roof)];
        for(int i=0;i<4;i++){int j=(i+1)%4;mesh.Face(foot[i],foot[j],top[j],top[i],slate,Slate);mesh.Beam(foot[i],top[i],.05f,WeatheredLead);mesh.Beam(top[i],top[j],.07f,WeatheredLead);}
        mesh.Face(top[0],top[1],top[2],top[3],WeatheredLead,Lead);foreach(int q in new[]{-1,1})mesh.Lathe(V(q*k*.8f,0,h+roof),Gilding,Lead,6,new(.03f,0),new(.055f,.10f),new(.01f,.30f));
        foreach(int side in new[]{0,1})for(int i=0,n=Math.Max(1,bays-1);i<n;i++){var p=On(s,side,((i+.5f)/n-.5f)*s.W*.7f,0,-.26f);if(side==0)Lucarne(p.X,h+.06f,p.Z,.32f,.34f,stone,Masonry,slate,Slate,trim,true);else Nested(new(p.X,0,p.Z),PI,()=>Lucarne(0,h+.06f,0,.32f,.34f,stone,Masonry,slate,Slate,trim,true));}
        foreach(int q in new[]{-1,1})Souche(s.X+q*s.W*.34f,h+roof*.62f,s.Z,true,.40f,roof*.52f,stone.Darkened(.06f),Masonry);
    }
    // Range in the taste of the Valois kings: arches below, tall lights between pilasters, attic, dormers and a slate roof.
    private void ValoisRange(Shell s,float h,Color stone,Color slate,bool turned,int[] faces,bool attic=true,float roof=1.0f)
    {
        var trim=stone.Lightened(.07f);mesh.Box(s.X,-1.4f,s.Z,s.W,1.4f+h,s.D,stone,Masonry);float a=h*(attic?.42f:.50f),b=h*(attic?.80f:.98f);
        foreach(int side in faces)
        {
            float len=side<2?s.W:s.D;int n=Math.Max(2,(int)Round(len/.52f));
            for(int i=0;i<n;i++)
            {
                float u=((i+.5f)/n-.5f)*len;Arch(s,side,u,.04f,.27f,a*.80f,i%4==1?new("4a3828"):Glass,.022f,trim);Croisee(s,side,u,a+(b-a)*.16f,.19f,(b-a)*.62f,trim);
                if(i%2==0){foreach(int q in new[]{-1,1})Bar(s,side,u+q*.17f,b-(b-a)*.13f,u,b-(b-a)*.03f,.03f,trim,.05f);}else Ledge(s,side,u,b-(b-a)*.13f,.30f,.035f,.06f,trim,Masonry);
                if(attic)Croisee(s,side,u,b+(h-b)*.18f,.17f,(h-b)*.52f,trim);
            }
            for(int i=0;i<=n;i++){float u=(i/(float)n-.5f)*(len-.06f);Panel(s,side,u,.02f,.055f,a-.06f,.034f,trim,Masonry);Panel(s,side,u,a+.02f,.055f,b-a-.06f,.034f,trim,Masonry);}
            Ledge(s,side,0,a-.05f,len+.04f,.07f,.07f,trim,Masonry);Ledge(s,side,0,b-.05f,len+.04f,.06f,.07f,trim,Masonry);Ledge(s,side,0,h-.05f,len+.06f,.08f,.10f,trim,Masonry);
        }
        float run=turned?s.W:s.D,pitch=2*roof/run;GableRoof(s,h,pitch,.03f,slate,stone,Masonry,turned,Slate,.0f);float span=turned?s.D:s.W;
        for(float u=-span/2+.7f;u<span/2-.3f;u+=1.04f)foreach(int q in new[]{-1,1})
        {
            float off=q*(run/2-.26f);if(turned)Nested(new(s.X+off,0,s.Z+u),q*PI/2,()=>Lucarne(0,h+.03f,0,.29f,.30f,stone,Masonry,slate,Slate,trim,true));else Nested(new(s.X+u,0,s.Z+off),q>0?0:PI,()=>Lucarne(0,h+.03f,0,.29f,.30f,stone,Masonry,slate,Slate,trim,true));
        }
        for(float u=-span/2+1.6f;u<span/2-1;u+=3.1f)Souche(turned?s.X:s.X+u,h+roof*.8f,turned?s.Z+u:s.Z,!turned,.42f,.52f,RoseBrick,Brick);
        if(span>3)mesh.Beam(turned?new(s.X,h+roof+.03f,s.Z-span/2):new(s.X-span/2,h+roof+.03f,s.Z),turned?new(s.X,h+roof+.03f,s.Z+span/2):new(s.X+span/2,h+roof+.03f,s.Z),.075f,WeatheredLead);
    }
    // Round tower with machicolation and a tall slate cone.
    private void PepperPot(float x,float z,float r,float h,float cone,Color stone,Color slate,bool crown=true)
    {
        mesh.Lathe(new(x,-1.6f,z),stone,Masonry,16,new(r*1.18f,0),new(r*1.02f,1.9f),new(r,1.6f+h));var ring=new Shell(x,z,2*r,2*r);
        if(crown){mesh.Lathe(new(x,h-.04f,z),stone.Lightened(.04f),Masonry,16,new(r,0),new(r*1.16f,.14f),new(r*1.16f,.36f),new(r*1.05f,.37f));for(int i=0;i<12;i++){float a=Tau*i/12;mesh.Beam(new(x+r*1.0f*Cos(a),h-.12f,z+r*1.0f*Sin(a)),new(x+r*1.13f*Cos(a),h+.06f,z+r*1.13f*Sin(a)),.05f,stone.Darkened(.12f));}}
        for(int side=0;side<4;side++)for(int k=0;k<3;k++)Panel(ring,side,0,h*(.24f+.24f*k),.09f,.22f,.012f,Glass);
        float y=crown?h+.32f:h;mesh.Lathe(new(x,y,z),slate,Slate,16,new(r*1.18f,0),new(r*1.08f,.05f),new(r*.52f,cone*.55f),new(.012f,cone));mesh.Beam(new(x,y+cone-.05f,z),new(x,y+cone+.30f,z),.022f,Gilding);
    }

    // Our Lady of Paris on the eastern end of the island.
    private void NotreDame(float x,float z)
    {
        GothicChurch(x,z,0,new(9.0f,1.24f,2.95f,.98f,1,5.7f,2.5f,Lead),new("beb39a"),new Color("7f898d"));
    }
    // Chapel of the relics: a cage of glass on a tall base, with a gilded needle.
    private void SainteChapelle(float x,float z)
    {
        GothicChurch(x,z,0,new(3.5f,1.06f,2.75f,0,0,0,2.1f),new("cdc3ad"),SlateBlue);mesh.At(Surface(x,z),0);
        var porch=new Shell(-1.98f,0,.50f,1.02f);mesh.Box(porch.X,-1,0,porch.W,1+1.5f,porch.D,new("cdc3ad"),Masonry);foreach(float y in new[]{-.02f,.78f})for(int j=0;j<2;j++)Ogive(porch,3,0,y,.50f-j*.1f,.68f-j*.07f,j==1?new("2f2a24"):new("a99f88"),.03f+.004f*j,Lutetian);Battlement(porch,1.5f,.08f,Lutetian);
    }
    // The old royal palace: four towers on the northern arm, the hall of the lost steps under twin roofs, and the inner ranges.
    private void Palais(float x,float z)
    {
        mesh.At(Surface(x,z),0);var stone=new Color("bdb29a");var slate=SlateBlue;
        void Hall(Shell s,float h,float pitch,bool turned,params int[] faces)
        {
            mesh.Box(s.X,-1.6f,s.Z,s.W,1.6f+h,s.D,stone,Masonry);GableRoof(s,h,pitch,.05f,slate,stone,Masonry,turned,Slate,.02f);
            foreach(int side in faces){float len=side<2?s.W:s.D;int n=Math.Max(1,(int)(len/.52f));for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*len*.95f;Tracery(s,side,u,h*.52f,.22f,h*.38f,stone);if(i%2==0)Croisee(s,side,u,h*.16f,.16f,h*.22f,stone.Lightened(.05f));}for(int i=0;i<=n;i++){var p=On(s,side,(i/(float)n-.5f)*len,0,.05f);mesh.Box(p.X,-1.2f,p.Z,.12f,1.2f+h*.84f,.12f,stone.Lightened(.04f),Masonry);}Ledge(s,side,0,h-.05f,len,.05f,.05f,stone.Lightened(.06f),Masonry);}
        }
        Hall(new(.2f,-1.35f,6.4f,1.15f),1.55f,1.35f,false,0,1);foreach(int q in new[]{0,1})Hall(new(1.7f,-.15f+q*.92f,3.5f,.92f),1.9f,1.3f,false,q==1?[0,3]:[3]);foreach(int q in new[]{0,1})Tracery(new(1.7f,.31f,3.5f,1.84f),2,(q-.5f)*.92f,.8f,.5f,1.0f,stone);
        Hall(new(-2.6f,.8f,1.1f,3.4f),1.5f,1.4f,true,2,3);Hall(new(-.7f,2.95f,4.6f,.9f),1.35f,1.4f,false,0,1);Hall(new(3.05f,2.5f,.8f,1.7f),1.3f,1.4f,true,2,3);
        PepperPot(-3.05f,-1.75f,.46f,1.9f,1.25f,stone,slate);PepperPot(-.75f,-1.95f,.44f,2.2f,1.35f,stone,slate);PepperPot(.45f,-1.95f,.44f,2.2f,1.35f,stone,slate);
        // Clock tower of Charles the Fifth, square, with the gilded dial on the side of the bridge.
        var t=new Shell(3.35f,-1.75f,.98f,.98f);mesh.Box(t.X,-1.6f,t.Z,t.W,1.6f+3.5f,t.D,stone.Lightened(.02f),Masonry);Quoins(t,0,3.5f,stone.Lightened(.07f));Course(t,3.10f,.10f,.10f,stone.Lightened(.05f),Masonry);Battlement(t,3.5f,.11f,stone);for(int side=0;side<4;side++){Croisee(t,side,0,1.6f,.18f,.34f,stone.Lightened(.05f));Croisee(t,side,0,2.4f,.18f,.36f,stone.Lightened(.05f));Panel(t,side,0,3.2f,.09f,.18f,.02f,Dark);}
        var dial=On(t,2,0,2.05f,.03f);Panel(t,2,0,1.66f,.62f,.80f,.02f,new("35507c"));for(int i=0;i<12;i++){float a=Tau*i/12,b=Tau*(i+1)/12;Vector3 D(float q,float r,float o)=>dial+new Vector3(o,r*Sin(q),-r*Cos(q));mesh.Face(D(a,.25f,.01f),D(b,.25f,.01f),dial+Vector3.Right*.01f,dial+Vector3.Right*.01f,Gilding,Lead);}LeanTo(t.X+.62f,t.Z,.01f,.01f,2.5f,2.6f,slate);
        HipRoof(t,3.62f,1.3f,-.12f,slate,Slate);mesh.Lathe(new(t.X,4.16f,t.Z),Lutetian,Masonry,6,new(.14f,0),new(.14f,.30f),new(.18f,.32f));mesh.Lathe(new(t.X,4.48f,t.Z),slate,Slate,6,new(.19f,0),new(.01f,.55f));
        foreach(var (u,v) in new[]{(-1.6f,0f),(1.2f,-.7f),(2.6f,-.7f)})Souche(u,2.2f,v==0?-1.35f:-.15f,true,.34f,.6f,stone.Darkened(.06f),Masonry);
        Stamp(mask,new(x,z),6,2);
    }

    // The Louvre with one half in the new manner and the other still the castle of Charles the Fifth.
    private void Louvre(float x,float z)
    {
        mesh.At(Surface(x,z),0);const float w=6.4f,d=6.2f,t=1.06f,h=2.15f;var stone=new Color("cfc5ae");var old=new Color("a9a08b");var slate=SlateBlue;
        mesh.Box(0,-1,0,w-2*t,1.05f,d-2*t,new("aaa08c"),Paving);
        ValoisRange(new(-w/2+t/2,-.45f,t,d-2.0f),h,stone,slate,true,[2,3]);ValoisRange(new(.3f,d/2-t/2,w-2.2f,t),h,stone,slate,false,[0,1]);
        Pavilion(new(-w/2+.62f,d/2-.62f,1.5f,1.5f),3.0f,1.25f,stone,slate,4,3);
        // Medieval ranges north and east, their towers without the moat's old menace.
        void Keep(Shell s,bool turned)
        {
            mesh.Box(s.X,-1.6f,s.Z,s.W,1.6f+h*.92f,s.D,old,Masonry);GableRoof(s,h*.92f,1.5f,.05f,Pick(Ardoise,.05f),old,Masonry,turned,Slate,.0f);foreach(int side in turned?new[]{2,3}:new[]{0,1}){float len=turned?s.D:s.W;int n=(int)(len/.62f);for(int i=0;i<n;i++)for(int f=0;f<2;f++)Croisee(s,side,((i+.5f)/n-.5f)*len*.94f,.44f+f*.76f,.18f,.42f,old.Lightened(.12f));Ledge(s,side,0,h*.92f-.05f,len,.06f,.08f,old.Lightened(.06f),Masonry);}
        }
        Keep(new(.1f,-d/2+t/2,w-1.2f,t*.92f),false);Keep(new(w/2-t/2,0,t*.92f,d-1.2f),true);
        foreach(var (u,v,r) in new[]{(-w/2+.35f,-d/2+.35f,.60f),(w/2-.35f,-d/2+.35f,.62f),(w/2-.35f,d/2-.35f,.60f),(0f,-d/2+.12f,.46f),(1.6f,-d/2+.12f,.40f)})PepperPot(u,v,r,h*1.16f,1.6f,old,slate);
        foreach(int q in new[]{-1,1})PepperPot(w/2-.02f,q*.52f,.38f,h*1.12f,1.25f,old,slate);var gate=new Shell(w/2+.02f,0,.5f,.8f);mesh.Box(gate.X,-1,0,gate.W,1+h*.9f,gate.D,old,Masonry);Arch(gate,2,0,-.02f,.42f,.82f,new("2f241b"),.02f,old.Lightened(.1f));
        for(int i=0;i<26;i++){var p=mesh.World(new(R(-1,1)*(w/2-t-.2f),0,R(-1,1)*(d/2-t-.2f)));Person(p.X,p.Z,.05f);}
        Stamp(mask,new(x,z),6,2);
    }
    // Scaffold of poles, putlogs and planks before a wall that is still rising.
    private void Scaffold(Shell s,int side,float h,float len,float at=0)
    {
        var pole=new Color("8c7350");int n=Math.Max(2,(int)(len/.46f));
        for(int i=0;i<=n;i++){float u=at+(i/(float)n-.5f)*len;foreach(float o in new[]{.14f,.44f}){var p=On(s,side,u,0,o);mesh.Beam(new(p.X,-.3f,p.Z),new(p.X,h+R(.1f,.5f),p.Z),.035f,pole.Darkened(R(0,.2f)));}}
        for(float y=.5f;y<h+.1f;y+=.52f){var a=On(s,side,at-len/2,y,.29f);var b=On(s,side,at+len/2,y,.29f);mesh.Beam(a+Vector3.Up*.02f,b+Vector3.Up*.02f,.030f,pole);var m=(a+b)/2;mesh.Box(m.X,y,m.Z,side<2?len:.32f,.03f,side<2?.32f:len,new Color("a08a64").Darkened(R(0,.15f)));}
        for(int i=0;i<n;i+=2){var a=On(s,side,at+(i/(float)n-.5f)*len,0,.46f);var b=On(s,side,at+(Min(n,i+2)/(float)n-.5f)*len,h,.46f);mesh.Beam(a,b,.028f,pole);}
    }
    // Lifting beam of the masons with a block in the slings.
    private void Gin(float x,float y,float z,float h)
    {
        var oak=new Color("7b6446");var top=new Vector3(x,y+h,z);foreach(var (u,v) in new[]{(-.42f,.3f),(.42f,.3f),(0f,-.5f)})mesh.Beam(new(x+u,y,z+v),top,.06f,oak);mesh.Beam(top,new(x,y+h*.42f,z),.018f,new("5a4c3a"));mesh.Box(x,y+h*.28f,z,.24f,.16f,.18f,Lutetian,Masonry);
    }
    // The long gallery by the water, from the Louvre towards the Tuileries, finished in the east and in scaffolds in the west.
    private void GrandeGalerie(float from,float to,float z)
    {
        var stone=new Color("cdc3ac");float mid=(from+to)/2,len=from-to;float built=len*.62f;const float h=1.75f,d=.92f;
        float x1=from-built/2;mesh.At(Surface(x1,z),0);ValoisRange(new(0,0,built,d),h,stone,SlateBlue,false,[0,1],false,.82f);
        float x2=from-built-(len-built)/2;mesh.At(Surface(x2,z),0);var s=new Shell(0,0,len-built,d);mesh.Box(0,-1.4f,0,s.W,1.4f+h*.50f,d,stone,Masonry);
        int n=(int)(s.W/.52f);for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*s.W,up=h*.50f+(h*.46f)*Mathf.Clamp(u/s.W+.5f+R(-.12f,.1f),0,1);foreach(int side in new[]{0,1})Arch(s,side,(side==0?1:-1)*u,.04f,.27f,h*.38f,Glass,.022f,stone.Lightened(.07f));foreach(int q in new[]{-1,1})mesh.Box(u,h*.48f,q*(d/2-.08f),.52f,up-h*.48f,.16f,stone.Lightened(.03f),Masonry);}
        Scaffold(s,0,h*.95f,s.W*.94f);Scaffold(s,1,h*.95f,s.W*.94f);Gin(-s.W*.2f,h*.50f,0,1.5f);Gin(s.W*.30f,h*.50f,0,1.3f);
        for(int i=0;i<16;i++){var p=mesh.World(new(R(-.5f,.5f)*s.W,0,R(.7f,1.0f)));if(DryLand(p.X,p.Z)>.4f){Onward(new(p.X,Surface(p.X,p.Z).Y,p.Z),R(0,3),()=>mesh.Box(0,0,0,.24f,.14f,.17f,stone.Darkened(R(0,.1f)),Masonry));Person(p.X+.2f,p.Z+.1f);}}
    }
    // Palace of Queen Catherine at the tile kilns, a low long front with a domed stair in the middle.
    private void Tuileries(float x,float z,float yaw,float w)
    {
        mesh.At(Surface(x,z),yaw);var stone=new Color("d2c8b2");foreach(int q in new[]{-1,1}){ValoisRange(new(q*w*.21f,0,w*.24f,1.05f),1.25f,stone,SlateBlue,false,[0,1],false,.78f);Pavilion(new(q*w*.41f,0,w*.17f,1.35f),1.95f,1.0f,stone,SlateBlue,2,3);}
        Pavilion(new(0,0,w*.19f,1.5f),2.1f,1.35f,stone,SlateBlue,2,3,true);Stamp(mask,new(x,z),w*.7f,2);
    }
    // Town hall by the river port, one pavilion up and the belfry still only drawn.
    private void HotelDeVille(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);const float w=4.7f,d=2.3f;var stone=new Color("d0c6af");var trim=stone.Lightened(.07f);
        ValoisRange(new(0,0,w-2.1f,d*.80f),1.55f,stone,SlateBlue,false,[0,1],false,.95f);
        Pavilion(new(w/2-.60f,0,1.15f,d),2.35f,1.15f,stone,SlateBlue,3,2);
        // The northern pavilion waits for money: walls to the first floor, poles and a lifting beam.
        var s=new Shell(-w/2+.60f,0,1.15f,d);mesh.Box(s.X,-1.4f,0,s.W,1.4f+1.20f,s.D,stone,Masonry);foreach(int side in new[]{0,1,3})for(int i=0,n=side<2?2:4;i<n;i++)Croisee(s,side,((i+.5f)/n-.5f)*(side<2?s.W:s.D)*.86f,.22f,.20f,.54f,trim);for(int i=0;i<7;i++)mesh.Box(s.X+R(-.5f,.5f)*.9f,1.2f,R(-.5f,.5f)*2,.26f,R(.1f,.42f),.24f,stone,Masonry);Scaffold(s,0,1.9f,1.1f);Scaffold(s,3,1.9f,2.2f);Gin(s.X,1.2f,0,1.4f);
        var bell=new Shell(0,0,.62f,.62f);mesh.Box(0,1.55f,0,.62f,1.35f,.62f,stone,Masonry);for(int side=0;side<4;side++)Arch(bell,side,0,2.46f,.26f,.36f,Dark,.02f,trim);Course(bell,2.88f,.05f,.06f,trim,Masonry);mesh.Lathe(new(0,2.93f,0),SlateBlue,Slate,8,new(.40f,0),new(.36f,.22f),new(.14f,.46f),new(.12f,.62f),new(.15f,.64f),new(.01f,1.0f));Finial(new(0,3.9f,0),.4f,false);
        for(int i=0;i<4;i++)mesh.Box(.1f,-.3f,d*.40f+.10f+.10f*i,1.3f+.16f*(3-i),.44f-.08f*i,.12f,stone.Darkened(.06f),Masonry);
        Stamp(mask,new(x,z),4,2);
    }
    // Eight towers of one height joined by walls as tall as themselves.
    private void Bastille(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);const float w=5.0f,d=2.1f,h=3.0f,r=.56f;var stone=new Color("a69c85");var top=stone.Lightened(.05f);
        foreach(int q in new[]{-1,1}){mesh.Box(0,-1.8f,q*d/2,w,1.8f+h,.44f,stone,Masonry);mesh.Box(q*w/2,-1.8f,0,.44f,1.8f+h,d,stone,Masonry);}mesh.Box(0,-1.8f,0,.40f,1.8f+h,d,stone,Masonry);mesh.Box(0,-1,0,w,1.1f,d,new("8f8672"),Paving);
        void Teeth(Vector3 a,Vector3 b){int n=(int)(a.DistanceTo(b)/.26f);for(int i=0;i<n;i++){var p=a.Lerp(b,(i+.5f)/n);mesh.Box(p.X,h+.06f,p.Z,.15f,.20f,.15f,top,Masonry);}}
        foreach(int q in new[]{-1,1}){mesh.Box(0,h,q*d/2,w,.07f,.62f,top,Masonry);mesh.Box(q*w/2,h,0,.62f,.07f,d,top,Masonry);Teeth(new(-w/2,0,q*(d/2+.24f)),new(w/2,0,q*(d/2+.24f)));Teeth(new(q*(w/2+.24f),0,-d/2),new(q*(w/2+.24f),0,d/2));}
        for(int i=0;i<4;i++)foreach(int q in new[]{-1,1})
        {
            float u=(i/3f-.5f)*w,v=q*(d/2+.12f);mesh.Lathe(new(u,-1.8f,v),stone.Darkened(R(0,.05f)),Masonry,18,new(r*1.28f,0),new(r*1.08f,2.0f),new(r,1.8f+h-.10f),new(r*1.17f,1.8f+h+.06f),new(r*1.17f,1.8f+h+.20f),new(.01f,1.8f+h+.21f));
            for(int k=0;k<11;k++){float a=Tau*k/11;mesh.Box(u+r*1.05f*Cos(a),h+.20f,v+r*1.05f*Sin(a),.17f,.18f,.17f,top,Masonry);mesh.Beam(new(u+r*.98f*Cos(a),h-.20f,v+r*.98f*Sin(a)),new(u+r*1.15f*Cos(a),h+.02f,v+r*1.15f*Sin(a)),.05f,stone.Darkened(.14f));}
            var s=new Shell(u,v,2*r,2*r);foreach(float y in new[]{.55f,1.25f,1.95f})Panel(s,q>0?0:1,0,y,.07f,.22f,.015f,Glass);
            mesh.Lathe(new(u,h+.20f,v),new("7d7260"),Masonry,8,new(.16f,0),new(.16f,.26f));mesh.Lathe(new(u,h+.44f,v),SlateBlue,Slate,8,new(.21f,0),new(.01f,.26f));
        }
        for(int k=0;k<3;k++)foreach(int q in new[]{-1,1}){float u=(k-1)*w/3;var s=new Shell(0,0,w,d+.44f);foreach(float y in new[]{.7f,1.5f,2.2f})Croisee(s,q>0?0:1,q*u,y,.12f,.24f,top);}
        Banner(w/2,h+.6f,d/2+.12f,1.4f,new("d8dde6"));Stamp(mask,new(x,z),6,2);
    }
    // Keep of the Templars with its corner turrets, inside the walled close.
    private void TempleKeep(float x,float z)
    {
        mesh.At(Surface(x,z),0);const float w=1.9f,h=4.3f;var stone=new Color("ada38c");var s=new Shell(0,0,w,w);mesh.Box(0,-1.5f,0,w,1.5f+h,w,stone,Masonry);
        for(int side=0;side<4;side++){for(int f=0;f<4;f++)foreach(int q in new[]{-1,1})Croisee(s,side,q*.34f,.50f+f*.95f,.17f,.42f,stone.Lightened(.1f));foreach(float y in new[]{1.32f,2.28f,3.24f})Ledge(s,side,0,y,w,.05f,.05f,stone.Lightened(.06f),Masonry);}
        Course(s,h-.05f,.10f,.14f,stone.Lightened(.05f),Masonry);Battlement(s,h+.05f,.13f,stone);HipRoof(s,h+.05f,1.75f,-.18f,SlateBlue,Slate);foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})PepperPot(i*w*.52f,j*w*.52f,.36f,h*1.02f,1.5f,stone,SlateBlue);
        var annex=new Shell(0,-w/2-.42f,1.4f,.9f);mesh.Box(0,-1.3f,annex.Z,annex.W,1.3f+2.0f,annex.D,stone,Masonry);GableRoof(annex,2.0f,1.3f,.05f,SlateBlue,stone,Masonry,true,Slate);foreach(int side in new[]{1,2,3})foreach(float y in new[]{.4f,1.2f})Croisee(annex,side,0,y,.17f,.4f,stone.Lightened(.1f));Stamp(mask,new(x,z),4,2);
    }
    // Fort at the head of a bridge: two round towers and a block of rooms over the passage.
    private void Chatelet(float x,float z,float yaw,bool great)
    {
        mesh.At(Surface(x,z),yaw);float w=great?2.7f:2.3f,d=great?1.7f:1.4f,h=great?2.2f:2.5f;var stone=new Color("a89e88");var s=new Shell(0,0,w,d);foreach(int q in new[]{-1,1})mesh.Box(q*(w/4+.17f),-1.3f,0,w/2-.34f,1.3f+h,d,stone,Masonry);mesh.Box(0,.92f,0,w,h-.92f,d,stone,Masonry);
        foreach(int side in new[]{0,1}){Panel(s,side,0,-.05f,.66f,.70f,.012f,new("251d17"));for(int k=0;k<8;k++){float u=PI*k/8,v=PI*(k+1)/8;var f=On(s,side,0,.60f,.02f);float g=side==0?1:-1;mesh.Face(f+new Vector3(g*.34f*Cos(u),.32f*Sin(u),0),f+new Vector3(g*.34f*Cos(u),.36f,0),f+new Vector3(g*.34f*Cos(v),.36f,0),f+new Vector3(g*.34f*Cos(v),.32f*Sin(v),0),stone.Lightened(.06f),Masonry);}for(int f=0;f<2;f++)foreach(float u in new[]{-.36f,-.12f,.12f,.36f})Croisee(s,side,u*w,1.06f+f*.56f,.15f,.32f,stone.Lightened(.1f));}
        foreach(int side in new[]{2,3})foreach(float y in new[]{.4f,1.1f,1.7f})Croisee(s,side,0,y,.15f,.30f,stone.Lightened(.1f));Course(s,h-.04f,.06f,.08f,stone.Lightened(.05f),Masonry);
        if(great){HipRoof(s,h,1.25f,.05f,SlateBlue,Slate);foreach(int q in new[]{-1,1})PepperPot(q*(w/2+.02f),-d/2,.46f,h*1.10f,1.2f,stone,SlateBlue);Souche(.5f,h+.6f,0,true,.36f,.6f,stone,Masonry);mesh.Lathe(new(0,h+.90f,0),Lutetian,Masonry,6,new(.13f,0),new(.13f,.34f));mesh.Lathe(new(0,h+1.24f,0),SlateBlue,Slate,6,new(.19f,0),new(.01f,.40f));}
        else{Battlement(s,h,.14f,stone);mesh.Box(0,h,0,w-.1f,.05f,d-.1f,new("8e8570"),Paving);foreach(int q in new[]{-1,1}){mesh.Lathe(new(q*w*.44f,-1.3f,d/2),stone,Masonry,14,new(.46f,0),new(.40f,1.6f),new(.38f,1.3f+h));mesh.Lathe(new(q*w*.44f,h,d/2),stone.Lightened(.05f),Masonry,14,new(.38f,-.06f),new(.45f,.06f),new(.45f,.26f),new(.36f,.27f));}}
        Stamp(mask,new(x,z),3,2);
    }
    // Tower at the end of the old southern wall, with the stair turret beside it.
    private void TourDeNesle(float x,float z)
    {
        mesh.At(Surface(x,z),0);var stone=new Color("a59b84");mesh.Lathe(new(0,-2,0),stone,Masonry,18,new(.92f,0),new(.76f,2.2f),new(.70f,2+2.7f),new(.82f,2+2.86f),new(.82f,2+3.06f),new(.01f,2+3.08f));for(int k=0;k<14;k++){float a=Tau*k/14;mesh.Box(.74f*Cos(a),3.04f,.74f*Sin(a),.17f,.20f,.17f,stone.Lightened(.05f),Masonry);}
        mesh.Lathe(new(.62f,-2,.42f),stone.Lightened(.03f),Masonry,12,new(.34f,0),new(.30f,2+3.5f),new(.37f,2+3.6f),new(.37f,2+3.8f),new(.01f,2+3.82f));var s=new Shell(0,0,1.45f,1.45f);for(int side=0;side<4;side++)foreach(float y in new[]{.6f,1.4f,2.1f})Croisee(s,side,0,y,.13f,.28f,stone.Lightened(.1f));
        Stamp(mask,new(x,z),2,2);
    }

    // Deck of arches between two banks. Returns nothing; local x runs along it, the roadway lies at the given height.
    private void ArchedDeck(float length,int spans,float half,float top,Color stone,Func<int,bool>? open=null,bool bastions=false)
    {
        float bay=length/spans,pier=Min(.17f,bay*.15f);
        for(int i=1;i<spans;i++)
        {
            float u=-length/2+i*bay;mesh.Box(u,-1.6f,0,2*pier,1.6f+top-.20f,2*half,stone,Masonry);foreach(int q in new[]{-1,1}){Vector3 V(float a,float y,float b)=>new(u+a,y,q*(half+b));float up=bastions?top-.02f:top*.72f;
                if(q>0){mesh.Face(V(-pier,-1.6f,0),V(0,-1.6f,.30f),V(0,up,.30f),V(-pier,up,0),stone,Masonry);mesh.Face(V(0,-1.6f,.30f),V(pier,-1.6f,0),V(pier,up,0),V(0,up,.30f),stone,Masonry);mesh.Face(V(-pier,up,0),V(0,up,.30f),V(pier,up,0),V(pier,up,0),stone.Lightened(.05f),Masonry);}
                else{mesh.Face(V(0,-1.6f,.30f),V(-pier,-1.6f,0),V(-pier,up,0),V(0,up,.30f),stone,Masonry);mesh.Face(V(pier,-1.6f,0),V(0,-1.6f,.30f),V(0,up,.30f),V(pier,up,0),stone,Masonry);mesh.Face(V(0,up,.30f),V(-pier,up,0),V(pier,up,0),V(pier,up,0),stone.Lightened(.05f),Masonry);}
                if(bastions)mesh.Lathe(new(u,top-.16f,q*half),stone.Lightened(.04f),Masonry,14,new(.16f,-.20f),new(.36f,.10f),new(.36f,.34f),new(.29f,.34f),new(.29f,.17f),new(.01f,.17f));}
        }
        for(int i=0;i<spans;i++)
        {
            float u=-length/2+(i+.5f)*bay,r=bay/2-pier,spring=.24f;bool done=open?.Invoke(i)??true;var s=new Shell(u,0,bay,2*half);
            Vector3 A(int side,float t)=>On(s,side,r*Cos(t),spring+Sin(t)*(top-spring-.16f),0);
            if(!done)
            {
                // Centring of timber waits for the ring of stones.
                for(int k=0;k<8;k++){float a=PI*k/8,b=PI*(k+1)/8;foreach(float v in new[]{-half*.8f,0,half*.8f})mesh.Beam(new(u+r*Cos(a),spring+Sin(a)*(top-spring-.2f),v),new(u+r*Cos(b),spring+Sin(b)*(top-spring-.2f),v),.06f,new("8a6f4c"));}foreach(float v in new[]{-half*.8f,0,half*.8f}){mesh.Beam(new(u-r,spring,v),new(u+r,spring,v),.06f,new("7d6445"));mesh.Beam(new(u,spring,v),new(u,top-.2f,v),.05f,new("7d6445"));}
                mesh.Box(u,top-.14f,half*.35f,bay,.04f,half*.55f,new("a08a64"));continue;
            }
            foreach(int side in new[]{0,1})for(int k=0;k<8;k++)
            {
                float a=PI*k/8,b=PI*(k+1)/8;Vector3 T(float t)=>On(s,side,k==0&&t==a?bay/2:k==7&&t==b?-bay/2:r*Cos(t),top,0);
                mesh.Face(A(side,b),A(side,a),T(a),T(b),stone,Masonry);if(side==0)mesh.Face(new(u+r*Cos(b),A(0,b).Y,half),new(u+r*Cos(a),A(0,a).Y,half),new(u+r*Cos(a),A(0,a).Y,-half),new(u+r*Cos(b),A(0,b).Y,-half),stone.Darkened(.30f),Rubble);
            }
            mesh.Box(u,top-.05f,0,bay+.01f,.05f,2*half,new("a39985"),Paving);foreach(int side in new[]{0,1}){Ledge(s,side,0,top-.07f,bay+.01f,.06f,.06f,stone.Lightened(.06f),Masonry);if(bastions){float v=side==0?1:-1;mesh.Box(u,top,v*(half-.05f),bay+.01f,.20f,.10f,stone.Lightened(.04f),Masonry);}}
        }
    }
    private void Ramp(float x0,float x1,float top,float half,float y,Color stone)
    {
        Vector3 a=new(x0,top,half),b=new(x1,y,half),c=new(x1,y,-half),d=new(x0,top,-half),down=Vector3.Down*1.3f;if(x1>x0)mesh.Face(a,b,c,d,new("a39985"),Paving);else mesh.Face(b,a,d,c,new("a39985"),Paving);
        if(x1>x0){mesh.Face(a+down,b+down,b,a,stone,Masonry);mesh.Face(c+down,d+down,d,c,stone,Masonry);}else{mesh.Face(b+down,a+down,a,b,stone,Masonry);mesh.Face(d+down,c+down,c,d,stone,Masonry);}
    }
    private readonly record struct Crossing(Vector2 From,Vector2 To,float Half,float Top,int Spans);
    private float Turn(Crossing c){var way=c.To-c.From;return Atan2(-way.Y,way.X);}
    private void Reserve(Crossing c,float wide)
    {
        var mid=(c.From+c.To)/2;float l=c.From.DistanceTo(c.To);decks.Add(new(mid,Turn(c),l,2*c.Half,c.Top));Claim(mid.X,mid.Y,Turn(c),l+.3f,wide);
    }
    // Bridge that is a street: two rows of houses over the water. Kind 0: equal brick fronts of the city, 1: old timber houses.
    private void StreetBridge(Crossing c,int kind,float ends=1.1f)
    {
        var mid=(c.From+c.To)/2;float l=c.From.DistanceTo(c.To),yaw=Turn(c);var stone=new Color("b3a992");mesh.At(new(mid.X,0,mid.Y),yaw);var way=(c.To-c.From)/l;
        if(kind==0)ArchedDeck(l,c.Spans,c.Half,c.Top,stone);
        else
        {
            // Rows of oak piles under a plank road.
            var oak=new Color("5b4a38");int n=c.Spans*2;for(int i=0;i<=n;i++){float u=(i/(float)n-.5f)*l;for(int k=0;k<5;k++)mesh.Beam(new(u,-1.4f,(k/4f-.5f)*2.3f*c.Half),new(u,c.Top-.10f,(k/4f-.5f)*2*c.Half),.10f,oak.Darkened(R(0,.15f)));mesh.Beam(new(u,c.Top-.14f,-c.Half*1.1f),new(u,c.Top-.14f,c.Half*1.1f),.10f,oak);mesh.Beam(new(u,.1f,-c.Half),new(u,c.Top-.2f,c.Half),.06f,oak);}
            mesh.Box(0,c.Top-.09f,0,l,.09f,2*c.Half,new("8d7a60"));
        }
        foreach(var (end,q) in new[]{(c.From,-1),(c.To,1)}){var foot=end+way*q*ends;Ramp(q*l/2,q*(l/2+ends),c.Top,c.Half*.62f,GroundAt(foot.X,foot.Y)+.03f,stone);}
        int houses=Math.Max(3,(int)Round((l+.3f)/(kind==0?.62f:.74f)));float w=(l+.2f)/houses;const float road=.31f;
        for(int i=0;i<houses;i++)foreach(int q in new[]{-1,1})
        {
            float u=((i+.5f)/houses-.5f)*(l+.2f),reach=c.Half+(kind==0?.14f:R(.18f,.34f)),z=q*(road+reach)/2;int floors=kind==0?3:random.Next(3,5);float each=.52f;var s=new Shell(u,z,w-.012f,reach-road);int outer=q>0?0:1;
            var fill=kind==0?RoseBrick.Lightened(.04f):Pick(Gypsum,.06f);var oak=Pick(OakFrame);var trim=kind==0?Lutetian.Lightened(.08f):oak;float h=.60f+floors*each;mesh.Box(u,c.Top,z,s.W,h,s.D,fill,kind==0?Brick:Plaster);if(kind==0)Quoins(s,c.Top,c.Top+h,trim);
            for(int f=0;f<=floors;f++){float y=c.Top+(f==0?0:.60f+(f-1)*each);if(kind==1&&f>0)Frame(s,outer,y,each,2,oak);foreach(int side in new[]{outer,1-outer}){if(f==0&&side!=outer){Arch(s,side,0,-.0f+y,.36f,.50f,new("2b2219"),.02f,trim);continue;}foreach(int e in new[]{-1,1})Croisee(s,side,e*w*.22f,y+.14f,.14f,.30f,trim);}if(f>0)Ledge(s,outer,0,y-.02f,s.W,.035f,.035f,trim);}
            for(int k=-1;k<=1;k+=2)mesh.Beam(new(u+k*w*.36f,c.Top-.46f,q*(c.Half-.03f)),new(u+k*w*.36f,c.Top-.02f,q*(reach-.03f)),.05f,new("4c3b2d"));
            var tile=kind==0?new Color("7a5241").Darkened(R(0,.06f)):Pick(SeineTile,.12f);var hull=new Shell(u,z,s.W,s.D);float pitch=kind==0?1.5f:R(1.3f,1.7f);GableRoof(hull,c.Top+h,pitch,.02f,tile,fill,kind==0?Brick:Plaster,true,Tile,.08f);Croisee(hull,outer,0,c.Top+h+.06f,.13f,.20f,trim);if(kind==1)GableFrame(hull,outer,c.Top+h,pitch,oak,false);
            if(i%2==0)Souche(u-w/2+.05f,c.Top+h+.30f,z,true,.34f,.50f,fill.Darkened(.06f),kind==0?Brick:Plaster);
        }
        for(int i=0;i<l*5;i++){var p=mid+way*R(-.5f,.5f)*l+way.Orthogonal()*R(-.24f,.24f);Person(p.X,p.Y);}
    }
    // The new bridge without houses. One arm carries people, the other still stands on its centring.
    private void NewBridge(Crossing c,Func<int,bool>? open)
    {
        var mid=(c.From+c.To)/2;float l=c.From.DistanceTo(c.To);var stone=new Color("b9ad92");mesh.At(new(mid.X,0,mid.Y),Turn(c));ArchedDeck(l,c.Spans,c.Half,c.Top,stone,open,true);var way=(c.To-c.From)/l;
        foreach(var (end,q) in new[]{(c.From,-1),(c.To,1)}){var foot=end+way*q*1.3f;Ramp(q*l/2,q*(l/2+1.3f),c.Top,c.Half,GroundAt(foot.X,foot.Y)+.03f,stone);}
        if(open is null)for(int i=0;i<l*7;i++){var p=mid+way*R(-.5f,.5f)*l+way.Orthogonal()*R(-.8f,.8f)*c.Half;Person(p.X,p.Y);}
        else{Gin(-l*.1f,c.Top,0,1.5f);Gin(l*.30f,c.Top,-.2f,1.3f);for(int i=0;i<c.Spans;i++)if(!open(i)){var s=new Shell(-l/2+(i+.5f)*l/c.Spans,0,l/c.Spans,2*c.Half);foreach(int side in new[]{0,1})for(int k=0;k<=2;k++){var p=On(s,side,(k/2f-.5f)*s.W,0,.3f);mesh.Beam(new(p.X,-1.2f,p.Z),new(p.X,c.Top+.5f,p.Z),.05f,new("7d6445"));}}}
    }

    // Mill between two hulls, its wheel turned by the stream.
    private void BoatMill(float x,float z,float yaw)
    {
        mesh.At(new(x,0,z),yaw);var tar=new Color("4b3b2d");foreach(var (v,b) in new[]{(-.42f,.40f),(.52f,.22f)}){mesh.Box(0,-.10f,v,1.9f,.30f,b,tar);foreach(int q in new[]{-1,1})mesh.Box(q*1.02f,-.02f,v,.22f,.22f,b*.7f,tar);mesh.Box(0,.20f,v,1.95f,.03f,b+.05f,new("8b7455"));}
        var s=new Shell(0,-.42f,1.25f,.56f);mesh.Box(0,.22f,s.Z,s.W,.62f,s.D,new("8a7459"));for(float y=.30f;y<.80f;y+=.11f)foreach(int side in new[]{0,1})Panel(s,side,0,y,s.W,.015f,.008f,new("5a4a38"));GableRoof(s,.84f,1.1f,.06f,Pick(SeineTile),new("8a7459"),0);Pane(s,1,.2f,.30f,.16f,.30f,.02f,2,new("4d3a2a"));
        for(int i=0;i<12;i++){float a=Tau*i/12;Vector3 V(float r,float o)=>new(r*Cos(a),.22f+r*Sin(a),.20f+o);mesh.Beam(V(.05f,0),V(.46f,0),.035f,new("6d5841"));mesh.Face(V(.24f,-.17f),V(.50f,-.17f),V(.50f,.17f),V(.24f,.17f),new("7a6448"));}mesh.Beam(new(0,.22f,-.2f),new(0,.22f,.55f),.07f,new("4b3b2d"));
        mesh.Beam(new(-1.0f,.2f,-.4f),new(-1.9f,-.1f,-.2f),.025f,new("6b5c46"));
    }
    // Flat river barge with its load: 0 casks, 1 hay, 2 firewood, 3 grain under cloth, 4 stone.
    private void Chaland(float x,float z,float yaw,int load,float k=1)
    {
        if(Inland(x,z)>-.45f)return;mesh.At(new(x,0,z),yaw);var hull=Pick([new("5b4938"),new("4b3d31"),new("6b5641")],.08f);float l=2.7f*k,b=.40f*k;
        Vector3[] Ring(float q,float y)=>[new(-l/2*q,y+.08f,0),new(-l*.36f*q,y,b*q),new(l*.36f*q,y,b*q),new(l/2*q,y+.08f,0),new(l*.36f*q,y,-b*q),new(-l*.36f*q,y,-b*q)];
        var lo=Ring(.86f,-.16f);var hi=Ring(1,.20f);var lip=Ring(.92f,.20f);var bed=Ring(.88f,.04f);
        for(int i=0;i<6;i++){int j=(i+1)%6;mesh.Face(lo[i],lo[j],hi[j],hi[i],hull);mesh.Face(hi[i],hi[j],lip[j],lip[i],hull.Lightened(.18f));mesh.Face(lip[i],lip[j],bed[j],bed[i],hull.Darkened(.25f));mesh.Face(bed[i],bed[j],new(0,.04f,0),new(0,.04f,0),hull.Lightened(.10f));}
        float room=l*.62f;
        switch(load)
        {
            case 0:for(float u=-room/2;u<room/2;u+=.20f)foreach(float v in new[]{-.17f,.03f,.22f})Cask(u,v*k,.78f,R()<.3f);break;
            case 1:mesh.Lathe(new(-.05f,.02f,0),new Color("a99a5c").Darkened(R(0,.12f)),Thatch,8,new(room*.44f,0),new(room*.46f,.22f),new(room*.26f,.52f),new(.05f,.62f));break;
            case 2:for(int f=0;f<4;f++)for(float u=-room/2;u<room/2;u+=.27f)for(float v=-.24f;v<=.24f;v+=.095f)mesh.Beam(new(u-.12f,.09f+f*.08f,v*k),new(u+.12f,.09f+f*.08f,v*k),.075f,new Color("7d674c").Darkened(R(0,.25f)));break;
            case 3:mesh.Box(0,.04f,0,room,.22f,b*1.3f,new("b5a078"),Cloth);GableRoof(new(0,0,room,b*1.3f),.24f,.7f,.03f,new("c3b189"),new("b5a078"),Cloth,layer:Cloth);break;
            default:for(int i=0;i<11;i++)mesh.Box(R(-.5f,.5f)*room,.04f,R(-.5f,.5f)*b,.26f,R(.12f,.26f),.19f,Lutetian.Darkened(R(0,.14f)),Masonry);break;
        }
        if(R()<.55f)mesh.Beam(new(l*.22f,.1f,0),new(l*.22f,1.5f*k,0),.045f,new("6d5740"));mesh.Beam(new(-l*.44f,.24f,0),new(-l*.72f,.02f,.12f),.04f,new("6d5740"));foreach(int q in new[]{-1,1})if(R()<.7f){var p=mesh.World(new(q*l*.36f,0,0));Enrol(Meet(Manner.Stands,Manner.Either),new(p.X,.24f,p.Z),R(0,Tau));}
    }
    // Floated timber from the Morvan, bound with withies.
    private void TimberRaft(float x,float z,float yaw,int parts)
    {
        if(Inland(x,z)>-.45f)return;for(int k=0;k<parts;k++){float o=(k-(parts-1)/2f)*1.65f;mesh.At(new(x+o*Cos(yaw),0,z-o*Sin(yaw)),yaw+R(-.03f,.03f));for(float v=-.42f;v<=.42f;v+=.10f)mesh.Beam(new(-.78f+R(-.06f,.06f),.03f,v),new(.78f+R(-.06f,.06f),.03f,v),.10f,new Color("8b7250").Darkened(R(0,.28f)));foreach(int q in new[]{-1,1})mesh.Beam(new(q*.5f,.10f,-.46f),new(q*.5f,.10f,.46f),.05f,new("6b563c"));}
        Enrol(Meet(Manner.Stands,Manner.Either),new(x,.09f,z),yaw);
    }

    // Covered market on oak posts, open on all sides, a steep tiled roof above.
    private void MarketHall(float x,float z,float yaw,float w,float d)
    {
        mesh.At(Surface(x,z),yaw);var s=new Shell(0,0,w,d);var oak=new Color("6a543d");int n=(int)(w/.62f);for(int i=0;i<=n;i++)foreach(int q in new[]{-1,1}){float u=(i/(float)n-.5f)*(w-.1f);mesh.Box(u,-.6f,q*(d/2-.06f),.11f,.6f+.95f,.11f,Lutetian.Darkened(.1f),Masonry);if(i<n){float v=u+(w-.1f)/n/2;mesh.Beam(new(u,.72f,q*(d/2-.06f)),new(v,.95f,q*(d/2-.06f)),.04f,oak);}}
        mesh.Box(0,-.5f,0,w-.1f,.52f,d-.1f,new("9b907b"),Paving);mesh.Box(0,.93f,0,w,.08f,d,oak);GableRoof(s,1.0f,1.25f,.10f,Pick(SeineTile,.06f),oak.Lightened(.12f),0);for(int i=0,k=(int)(w/1.1f);i<k;i++)foreach(int q in new[]{-1,1})Nested(new(((i+.5f)/k-.5f)*w,0,q*d*.26f),q>0?0:PI,()=>Lucarne(0,1.0f+d*.17f,0,.26f,.22f,oak.Lightened(.2f),0,new("7a5241"),Tile,oak));
        for(float u=-w/2+.4f;u<w/2-.3f;u+=.62f){Nested(new(u,.02f,0),0,()=>Wares(.5f,.4f,.0f));if(R()<.8f){var p=mesh.World(new(u+.25f,0,R(-.3f,.3f)*d));Person(p.X,p.Z,.03f);}}
        Stamp(mask,new(x,z),w*.7f,2);
    }
    // Turning cage of the pillory over its round tower by the market.
    private void Pillory(float x,float z)
    {
        mesh.At(Surface(x,z),0);mesh.Lathe(new(0,-.6f,0),Lutetian.Darkened(.08f),Masonry,8,new(.46f,0),new(.44f,1.7f),new(.52f,1.74f),new(.52f,1.80f),new(.01f,1.81f));for(int i=0;i<8;i++){float a=Tau*(i+.5f)/8;mesh.Beam(new(.40f*Cos(a),1.2f,.40f*Sin(a)),new(.40f*Cos(a),1.75f,.40f*Sin(a)),.045f,new("6a543d"));}mesh.Lathe(new(0,1.74f,0),SlateBlue,Slate,8,new(.52f,0),new(.44f,.06f),new(.01f,.72f));
    }
    // Churchyard of the Innocents: charnel galleries round the graves, the preaching cross and the lantern of the dead.
    private void Innocents(float x,float z,float w,float d)
    {
        foreach(var (u,v,turn,len) in new[]{(0f,-d/2,0f,w),(0f,d/2,PI,w),(-w/2,0f,PI/2,d-.9f),(w/2,0f,-PI/2,d-.9f)})
        {
            mesh.At(Surface(x+u,z+v),turn);var s=new Shell(0,0,len,.74f);mesh.Box(0,-1,-.14f,len,1.92f,.46f,LutetianOld,Masonry);int n=(int)(len/.50f);for(int i=0;i<n;i++)Ogive(new(0,-.14f,len,.46f),0,((i+.5f)/n-.5f)*len,0,.32f,.72f,new("2e2820"),.02f,Lutetian);for(int i=0;i<=n;i++)mesh.Box((i/(float)n-.5f)*len,-.6f,.30f,.09f,1.5f,.10f,Lutetian,Masonry);GableRoof(s,.90f,1.15f,.05f,Pick(SeineTile,.08f),LutetianOld,Masonry);for(int i=0;i<n;i+=2)Panel(new(0,-.14f,len,.46f),1,((i+.5f)/n-.5f)*len,.5f,.12f,.16f,.02f,Dark);
        }
        mesh.At(Surface(x,z),0);for(int i=0;i<70;i++){float u=R(-.40f,.40f)*w,v=R(-.36f,.36f)*d;mesh.Box(u,-.1f,v,.045f,R(.22f,.38f),.10f,Lutetian.Darkened(R(0,.25f)),Masonry);}
        mesh.Lathe(new(w*.18f,0,0),Lutetian,Masonry,8,new(.26f,0),new(.26f,.14f),new(.10f,.16f),new(.09f,1.5f),new(.16f,1.55f),new(.16f,1.75f),new(.01f,2.1f));mesh.Beam(new(-w*.15f,0,.2f),new(-w*.15f,.95f,.2f),.06f,Lutetian);mesh.Beam(new(-w*.15f,.74f,0),new(-w*.15f,.74f,.4f),.06f,Lutetian);Stamp(mask,new(x,z),w*.6f,2);
    }
    // Religious house or college: church on the north side of a square walk, ranges with dormers, trees within the wall.
    private void Convent(float x,float z,float yaw,float k,int kind,bool brick=false)
    {
        var tone=Pick([new("c0b59c"),new("b3a88f"),new("c9bfa9")],.03f);Vector2 At(float u,float v)=>new(x+u*Cos(yaw)+v*Sin(yaw),z-u*Sin(yaw)+v*Cos(yaw));
        var c=At(0,-1.25f*k);GothicChurch(c.X,c.Y,yaw,kind switch{0=>new(4.2f*k,.92f*k,1.55f*k,0,0,0,1.0f*k),1=>new(4.2f*k,.86f*k,1.7f*k,.42f*k,2,2.7f*k,0,Slate,false,true),_=>new(3.8f*k,.84f*k,1.5f*k,.36f*k,3,2.4f*k,0,Tile,false,true)},tone,kind==2?Pick(SeineTile,.06f):Pick(Ardoise,.06f));
        mesh.At(Surface(x,z),yaw);var wall=brick?RoseBrick:tone.Lightened(.02f);int layer=brick?Brick:Masonry;var roof=Pick(brick?Ardoise:SeineTile,.06f);int cover=brick?Slate:Tile;float w=3.3f*k,d=2.5f*k,t=.72f,h=1.25f,mid=.55f*k;
        foreach(var (s,turned) in new[]{(new Shell(0,mid+d/2-t/2,w,t),false),(new Shell(-w/2+t/2,mid,t,d-2*t+.1f),true),(new Shell(w/2-t/2,mid,t,d-2*t+.1f),true)})
        {
            mesh.Box(s.X,-1.3f,s.Z,s.W,1.3f+h,s.D,wall,layer);GableRoof(s,h,1.3f,.05f,roof,wall,layer,turned,cover,turned?0:.02f);foreach(int side in turned?new[]{2,3}:new[]{0,1}){float len=turned?s.D:s.W;int n=Math.Max(1,(int)(len/.46f));for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*len*.95f;Croisee(s,side,u,h*.60f,.15f,h*.28f,tone.Lightened(.1f));Arch(s,side,u,0,.26f,h*.44f,Dark.Lightened(.05f),.02f,tone.Lightened(.08f));}Ledge(s,side,0,h*.53f,len,.04f,.05f,tone.Lightened(.08f),Masonry);}
        }
        Souche(-w*.2f,h+.5f,mid+d/2-t/2,false,.34f,.5f,wall.Darkened(.06f),layer);mesh.Box(0,-.4f,mid,w-2*t,.42f,d-2*t,new("7f8a55"),CityMesh.Grass);var tree=mesh.World(new(0,0,mid));Plant(R()<.6f?Orchard:Elm,tree.X,tree.Z,R(.9f,1.3f));Stamp(mask,new(x,z),4*k,2);
    }
    // Abbey of Saint-Germain in its meadows: three towers, slate over the oldest nave, the brick house of the abbot and a ditch wall.
    private void SaintGermain(float x,float z)
    {
        var stone=new Color("b8ad95");GothicChurch(x,z,0,new(5.6f,1.02f,1.9f,.50f,3,3.7f,0,Slate,true,true),stone,SlateBlue);mesh.At(Surface(x,z),0);
        foreach(int q in new[]{-1,1}){var s=new Shell(.92f,q*1.30f,.74f,.74f);mesh.Box(s.X,-1.4f,s.Z,.74f,1.4f+3.0f,.74f,stone,Masonry);for(int side=0;side<4;side++){foreach(int e in new[]{-1,1})Arch(s,side,e*.15f,2.35f,.17f,.42f,Dark,.02f,stone.Lightened(.06f));Arch(s,side,0,1.6f,.18f,.40f,Dark,.02f,stone.Lightened(.06f));}foreach(float y in new[]{1.5f,2.2f,2.95f})Course(s,y,.05f,.05f,stone.Lightened(.06f),Masonry);mesh.Lathe(new(s.X,3.0f,s.Z),SlateBlue,Slate,4,new(.56f,0),new(.01f,1.25f));}
        Vector2 At(float u,float v)=>new(x+u,z+v);void Low(float u,float v,float w,float d,bool turned,Color wall,int layer,Color roof,int cover,float h){var p=At(u,v);mesh.At(Surface(p.X,p.Y),0);var s=new Shell(0,0,w,d);mesh.Box(0,-1.3f,0,w,1.3f+h,d,wall,layer);if(layer==Brick)Quoins(s,0,h,Lutetian);GableRoof(s,h,1.3f,.05f,roof,wall,layer,turned,cover);foreach(int side in turned?new[]{2,3}:new[]{0,1}){float len=turned?d:w;int n=(int)(len/.5f);for(int f=0;f<2;f++)for(int i=0;i<n;i++)Croisee(s,side,((i+.5f)/n-.5f)*len*.94f,.18f+f*h*.5f,.17f,h*.32f,Lutetian.Lightened(.06f));}}
        Low(-.8f,2.4f,3.6f,.8f,false,stone,Masonry,SeineTile[1],Tile,1.35f);Low(-2.4f,1.7f,.8f,1.0f,true,stone,Masonry,SeineTile[1],Tile,1.35f);Low(3.6f,.2f,1.1f,2.9f,true,RoseBrick,Brick,SlateBlue,Slate,1.6f);Low(1.6f,3.7f,.8f,1.5f,true,stone,Masonry,SeineTile[4],Tile,1.2f);
    }
    // Wall round a close, with little round turrets at the corners when it is a strong one.
    private void Close(float x,float z,float w,float d,float h,bool turrets,Color stone)
    {
        foreach(var (a,b) in new[]{(new Vector2(-w/2,-d/2),new Vector2(w/2,-d/2)),(new(w/2,-d/2),new(w/2,d/2)),(new(w/2,d/2),new(-w/2,d/2)),(new(-w/2,d/2),new(-w/2,-d/2))})
        {
            int n=(int)(a.DistanceTo(b)/.6f);for(int i=0;i<n;i++){var p=new Vector2(x,z)+a.Lerp(b,(i+.5f)/n);if(!Cell(p.X,p.Y,out int at)||plan[at]==Way||DryLand(p.X,p.Y)<.2f)continue;var t=(b-a)/n;mesh.At(Surface(p.X,p.Y),Atan2(-t.Y,t.X));mesh.Box(0,-1,0,t.Length()+.02f,1+h,.16f,stone.Darkened(R(0,.05f)),Rubble);mesh.Box(0,h,0,t.Length()+.02f,.05f,.22f,stone.Lightened(.06f),Masonry);Claim(p.X,p.Y,Atan2(-t.Y,t.X),t.Length(),.2f);}
            if(turrets&&DryLand(x+a.X,z+a.Y)>.3f){mesh.At(Surface(x+a.X,z+a.Y),0);PepperPot(0,0,.36f,h*1.35f,.9f,stone,Pick(SeineTile),false);Claim(x+a.X,z+a.Y,0,.8f,.8f);}
        }
    }
    // Royal storehouses by the water with cannon and shot in the yard.
    private void Arsenal(float x,float z,float yaw,float w)
    {
        for(int r=0;r<2;r++){float v=(r-.5f)*2.4f;var p=new Vector2(x+v*Sin(yaw),z+v*Cos(yaw));mesh.At(Surface(p.X,p.Y),yaw);var s=new Shell(0,0,w,1.05f);var wall=Lutetian.Darkened(.06f*r);mesh.Box(0,-1.3f,0,w,1.3f+1.1f,1.05f,wall,Masonry);GableRoof(s,1.1f,1.25f,.06f,r==0?SlateBlue:SeineTile[2],wall,Masonry,layer:r==0?Slate:Tile);int n=(int)(w/.62f);foreach(int side in new[]{0,1})for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*w*.96f;Arch(s,side,u,-.02f,.36f,.62f,i%3==0?new("4a3828"):Dark,.02f,Lutetian.Lightened(.06f));Croisee(s,side,u,.74f,.14f,.24f,Lutetian.Lightened(.06f));}}
        mesh.At(Surface(x,z),yaw);for(int i=0;i<7;i++){float u=(i-3)*w*.12f;mesh.Beam(new(u,.14f,-.32f),new(u,.18f,.34f),.10f,Bronze);foreach(int q in new[]{-1,1})mesh.Lathe(new(u+q*.09f,.02f,-.02f),new("5a4634"),0,8,new(.02f,0),new(.09f,.02f),new(.09f,.05f),new(.01f,.06f));}
        for(int i=0;i<12;i++){var p=mesh.World(new(R(-.5f,.5f)*w,0,R(-.6f,.6f)));Person(p.X,p.Z);}
    }
    // Beds of clipped box and gravel walks behind the Tuileries.
    private void Parterres(float x0,float x1,float z0,float z1,int cols,int rows)
    {
        float w=(x1-x0)/cols,d=(z1-z0)/rows;var box=new Color("4f6b38");
        for(int i=0;i<cols;i++)for(int j=0;j<rows;j++)
        {
            float x=x0+(i+.5f)*w,z=z0+(j+.5f)*d;if(!Fits(x,z,0,w-.8f,d-.8f,.2f))continue;Claim(x,z,0,w-.8f,d-.8f);int kind=(i*2+j)%4;float a=w-.9f,b=d-.9f;mesh.At(Surface(x,z),0);
            void Trim(float u,float v,float p,float q){mesh.Box(u,-.2f,v,p,.36f,q,box.Lightened(R(0,.08f)),CityMesh.Grass);}
            foreach(int q in new[]{-1,1}){Trim(0,q*b/2,a,.10f);Trim(q*a/2,0,.10f,b);}
            if(kind==0){Trim(0,0,a,.09f);Trim(0,0,.09f,b);for(int q=0;q<4;q++)mesh.Lathe(new((q%2-.5f)*a*.5f,0,(q/2-.5f)*b*.5f),box,CityMesh.Grass,8,new(.20f,0),new(.16f,.30f),new(.01f,.55f));mesh.Lathe(new(0,0,0),Lutetian,Masonry,10,new(.30f,0),new(.30f,.14f),new(.24f,.14f),new(.24f,.08f),new(.01f,.08f));}
            else if(kind==1){foreach(float k in new[]{.66f,.34f})foreach(int q in new[]{-1,1}){Trim(0,q*b/2*k,a*k,.08f);Trim(q*a/2*k,0,.08f,b*k);}}
            else for(float u=-a/2+.35f;u<a/2;u+=.62f)for(float v=-b/2+.35f;v<b/2;v+=.62f)Plant(kind==2?Orchard:Elm,x+u,z+v,kind==2?R(.7f,.95f):R(1.2f,1.6f));
        }
    }
    // Stone frame on the road to the north, long out of use.
    private void Montfaucon(float x,float z)
    {
        mesh.At(Surface(x,z),.2f);mesh.Box(0,-.8f,0,3.4f,1.2f,2.6f,LutetianOld,Rubble);for(int i=0;i<=5;i++)foreach(int q in new[]{-1,1}){float u=(i/5f-.5f)*3.1f;mesh.Box(u,.4f,q*1.15f,.20f,1.9f,.20f,LutetianOld.Darkened(.06f),Masonry);}foreach(int q in new[]{-1,1})foreach(float y in new[]{1.2f,2.25f})mesh.Beam(new(-1.55f,y,q*1.15f),new(1.55f,y,q*1.15f),.07f,new("5a4838"));
    }
    // Horses for sale on the ground of the vanished palace of the Tournelles.
    private void HorseFair(float x,float z,float w,float d,int count)
    {
        for(int i=0;i<count;i++)
        {
            float px=x+R(-.5f,.5f)*w,pz=z+R(-.5f,.5f)*d;if(!Free(new(px,pz),.3f,.1f))continue;mesh.At(Surface(px,pz),0);Horse(0,0,R(0,Tau),Pick([new("6a4a32"),new("4a3526"),new("8a6a4a"),new("b5a690"),new("3a2f28")],.08f));if(R()<.8f)Person(px+R(-.3f,.3f),pz+.22f);
        }
        foreach(int q in new[]{-1,1}){mesh.At(Surface(x,z+q*d/2),0);for(float u=-w/2;u<w/2;u+=.7f){var p=new Vector2(x+u,z+q*d/2);if(!Free(p,.1f,.1f))continue;var y=Surface(p.X,p.Y);mesh.At(y,0);mesh.Box(0,-.2f,0,.05f,.55f,.05f,Wood);mesh.Beam(new(0,.28f,0),new(.7f,.28f,0),.035f,Wood);}}
    }
}
