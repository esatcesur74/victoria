using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// The great buildings of the Ottoman cities: sultans' mosques, colleges, tombs and city walls.
// Every size follows from the width of the hall, so one design serves large and small foundations alike.
internal sealed partial class Port
{
    private static readonly Color Kufeki=new("cdc4b0"), Night=new("23292d"), WeatheredLead=new("8a9499");

    // Slender minaret with one to three balconies on stalactite corbels.
    private void Minare(Vector3 p,float height,float r,int balconies,Color? stone=null,int layer=Masonry)
    {
        var tone=stone??Kufeki.Lightened(.10f);
        mesh.Box(p.X,p.Y-1.4f,p.Z,r*2.7f,1.4f+height*.16f,r*2.7f,tone.Darkened(.03f),layer);
        mesh.Lathe(p,tone,layer,14,new(r*1.42f,height*.16f),new(r,height*.21f));
        float from=height*.21f,top=height*.84f,here=r;
        for(int i=0;i<balconies;i++)
        {
            float y=Mathf.Lerp(height*.44f,height*.72f,balconies==1?1:i/(balconies-1f)),next=here*.86f;
            mesh.Lathe(p,tone,layer,14,new(here,from),new(here*.95f,y),new(here*1.25f,y+r*.42f),new(here*1.95f,y+r*1.0f),new(here*2.0f,y+r*1.75f),new(here*1.8f,y+r*1.75f),new(here*1.8f,y+r*1.1f),new(next,y+r*1.1f));
            // A dark door and the shade under the corbels.
            mesh.Lathe(p,tone.Darkened(.28f),layer,14,new(here*1.27f,y+r*.44f),new(here*1.70f,y+r*.80f));
            here=next;from=y+r*1.1f;
        }
        mesh.Lathe(p,tone,layer,14,new(here,from),new(here*.95f,top),new(here*1.18f,top+r*.12f));
        mesh.Lathe(p,WeatheredLead.Darkened(.12f),Lead,14,new(here*1.22f,top+r*.10f),new(here*.80f,height*.915f),new(.01f,height));
        Finial(p+Vector3.Up*height*.985f,Mathf.Clamp(height*.07f,.2f,.55f),true);
    }

    // Ring of windows between small buttresses, with the dome on top.
    private void DrumDome(Vector3 p,float r,float drum,float rise,int lights,Color stone,float finial,int sides=36)
    {
        mesh.Lathe(p,stone,Masonry,sides,new(r*1.02f,0),new(r*1.02f,drum),new(r*1.07f,drum+r*.025f),new(r*1.0f,drum+r*.07f));
        for(int i=0;i<lights;i++)
        {
            float a=Tau*(i+.5f)/lights,b=Tau*i/lights;
            var v=new Vector3(Cos(a),0,Sin(a));var u=new Vector3(Cos(b),0,Sin(b));
            mesh.Beam(p+v*r*1.025f+Vector3.Up*drum*.18f,p+v*r*1.025f+Vector3.Up*drum*.82f,Tau*r/lights*.40f,Night);
            mesh.Beam(p+u*r*1.05f,p+u*r*1.05f+Vector3.Up*drum*.96f,Tau*r/lights*.24f,stone.Lightened(.05f));
        }
        mesh.Dome(p+Vector3.Up*(drum+r*.05f),r,rise,WeatheredLead,Lead,sides,11);
        if(finial>0)Finial(p+Vector3.Up*(drum+rise+r*.03f),finial,true);
    }

    // Eight-sided tomb with a porch.
    private void Turbe(float x,float z,float r,bool porch=true)
    {
        var at=mesh.World(new(x,0,z));Claim(at.X,at.Z,0,2.3f*r,2.3f*r);
        var p=new Vector3(x,0,z);var stone=Kufeki.Lightened(.07f);
        mesh.Lathe(p+Vector3.Down*.8f,stone.Darkened(.06f),Masonry,8,new(r*1.12f,0),new(r*1.12f,.92f),new(.01f,.93f));
        mesh.Lathe(p,stone,Masonry,8,new(r,.1f),new(r,r*1.45f),new(r*1.09f,r*1.5f),new(r*1.09f,r*1.6f),new(r*.9f,r*1.62f));
        for(int i=0;i<8;i++)
        {
            float a=Tau*(i+.5f)/8;var v=new Vector3(Cos(a),0,Sin(a))*r*.935f;
            mesh.Beam(p+v+Vector3.Up*r*.42f,p+v+Vector3.Up*r*.80f,r*.22f,Night);mesh.Beam(p+v+Vector3.Up*r*1.0f,p+v+Vector3.Up*r*1.28f,r*.20f,Night);
        }
        DrumDome(p+Vector3.Up*r*1.58f,r*.84f,r*.22f,r*.62f,8,stone,r*.5f,20);
        if(!porch)return;
        mesh.Box(x,-.5f,z+r*1.22f,r*1.2f,.62f,r*.6f,stone,Masonry);mesh.Box(x,r*1.0f,z+r*1.2f,r*1.26f,r*.14f,r*.66f,stone,Masonry);
        foreach(int q in new[]{-1,1})mesh.Beam(new(x+q*r*.52f,.1f,z+r*1.44f),new(x+q*r*.52f,r*1.0f,z+r*1.44f),r*.09f,Marble);
    }

    // Four ranges of cells under small lead domes around a court with a fountain. The lecture hall stands out of one side.
    private void Medrese(float x,float z,float yaw,float w,float d,bool hall=true)
    {
        Claim(x,z,yaw,w+.3f,d+.3f);mesh.At(Surface(x,z),yaw);
        const float t=.92f,h=.78f;var stone=Kufeki.Darkened(R(0,.06f));
        mesh.Box(0,-1.6f,0,w+.16f,1.66f,d+.16f,stone.Darkened(.08f),Rubble);mesh.Box(0,-.2f,0,w-2*t,.30f,d-2*t,new("b8ae9a"),Paving);
        Shell[] sides=[new(0,d/2-t/2,w,t),new(0,-d/2+t/2,w,t),new(w/2-t/2,0,t,d-2*t),new(-w/2+t/2,0,t,d-2*t)];
        for(int i=0;i<4;i++)
        {
            var s=sides[i];int inner=i==0?1:i==1?0:i==2?3:2;float len=i<2?w:d-2*t;
            mesh.Box(s.X,0,s.Z,s.W,h,s.D,stone,Masonry);mesh.Box(s.X,h,s.Z,s.W+.07f,.05f,s.D+.07f,Marble,Masonry);
            int n=Math.Max(2,(int)Round(len/.62f));
            for(int k=0;k<n;k++)
            {
                float u=((k+.5f)/n-.5f)*len;float cx=i<2?u:s.X,cz=i<2?s.Z:u;
                Arch(s,inner,i is 1 or 2?u:-u,.10f,.36f,.52f,new("2c251e"),.02f,Marble);
                Window(s,i,i is 1 or 2?-u:u,.30f,.13f,.24f,Marble);
                mesh.Dome(new(cx,h+.04f,cz),len/n*.44f,len/n*.32f,WeatheredLead.Darkened(R(0,.05f)),Lead,12,4);
                if(k%2==0){float o=(i%2==0?1:-1)*(t/2-.10f);mesh.Box(i<2?u+len/n/2:s.X+(i==2?1:-1)*(t/2-.1f),h,i<2?s.Z+o:u+len/n/2,.10f,.42f,.10f,stone.Lightened(.05f),Masonry);}
            }
        }
        if(hall)
        {
            var s=new Shell(0,-d/2+t*.45f,1.55f,1.55f);mesh.Box(0,-.6f,s.Z,s.W,.6f+1.35f,s.D,stone.Lightened(.04f),Masonry);
            for(int k=0;k<4;k++)foreach(int q in new[]{-1,1})Window(s,k,q*.36f,.92f,.16f,.26f,Marble);
            Cupola(0,1.35f,s.Z,.72f,WeatheredLead);
        }
        mesh.Lathe(new(0,.1f,0),Marble,Masonry,8,new(.30f,0),new(.30f,.20f),new(.01f,.21f));
        foreach(var (u,v) in new[]{(-.5f,.5f),(.5f,-.5f)}){var tree=mesh.World(new(u*(w-2*t)*.6f,0,v*(d-2*t)*.6f));Plant(R()<.6f?Plane:Cypress,tree.X,tree.Z,R(1.3f,1.9f));}
        Stamp(mask,new(x,z),Max(w,d)*.8f,2);
    }

    private readonly record struct Spire(float U,float V,float Height,int Balconies);
    // How deep the ground of a foundation runs from its forecourt to the garden of tombs, for the terrace under it.
    private static float ImperialDepth(float w,bool court,int tombs)=>w*(1+(court?.80f:.24f)+(tombs>0?.46f:.06f));

    // A sultan's mosque: a central dome borne up by half domes, a domed court before it and tombs in a garden behind.
    // half domes: 0 none, 1 over the prayer niche, 2 front and back, 4 all round.
    private void Imperial(float x,float z,float yaw,float w,int halves,Spire[] spires,bool court=true,int tombs=1,Color? tint=null)
    {
        mesh.At(Surface(x,z),yaw);
        var stone=tint??Kufeki;float deep=court?.80f*w:.24f*w,back=tombs>0?.46f*w:.06f*w,whole=w+deep+back;
        const float p=.28f;float z0=whole/2-deep-w/2,front=z0+w/2;
        // The terrace is walled up where the slope falls away from it.
        mesh.Box(0,-3.2f,0,w*1.30f,3.2f,whole,stone.Darkened(.14f),Rubble);mesh.Box(0,-.02f,0,w*1.30f,.10f,whole,new("b9b09d"),Paving);
        mesh.Box(0,-.3f,z0,w+.24f,.3f+p,w+.24f,stone.Darkened(.05f),Masonry);
        float h1=.35f*w,h2=.55f*w,y1=p+h1,y2=p+h2;
        var hall=new Shell(0,z0,w,w);
        mesh.Box(0,p,z0,w,h1,w,stone,Masonry);Course(hall,y1-.02f,.07f,.07f,Marble,Masonry);Course(hall,p+h1*.52f,.04f,.03f,stone.Lightened(.08f),Masonry);
        int n=Math.Max(4,(int)(w/.62f));
        for(int side=1;side<4;side++)for(int i=0;i<n;i++)
        {
            float u=((i+.5f)/n-.5f)*w*.94f;
            Window(hall,side,u,p+h1*.12f,w/n*.30f,h1*.26f,Marble);Arch(hall,side,u,p+h1*.60f,w/n*.34f,h1*.28f,Night,.02f,Marble);
        }
        // Buttresses carry the thrust of the great arches down the flanks.
        foreach(int q in new[]{-1,1})foreach(float v in new[]{-.27f,.27f})
        {
            mesh.Box(q*(w/2+.03f*w),p,z0+v*w,.09f*w,h1*1.02f,.075f*w,stone.Lightened(.03f),Masonry);
            mesh.Box(q*.40f*w,y1,z0+v*w,.16f*w,.085f*w,.06f*w,stone,Masonry);mesh.Box(q*.35f*w,y1,z0+v*w,.10f*w,.15f*w,.06f*w,stone,Masonry);
        }
        float core=.60f*w;var upper=new Shell(0,z0,core,core);
        mesh.Box(0,y1,z0,core,h2-h1,core,stone,Masonry);mesh.Box(0,y2,z0,core*.94f,.03f*w,core*.94f,WeatheredLead,Lead);
        for(int side=0;side<4;side++)
        {
            bool half=side switch{1=>halves>0,0=>halves>=2,_=>halves==4};
            var o=side switch{0=>new Vector2(0,1),1=>new(0,-1),2=>new(1,0),_=>new Vector2(-1,0)};var c=new Vector2(-o.Y,o.X);
            if(half)
            {
                float r=.268f*w;var at=new Vector3(o.X*core/2,y1,z0+o.Y*core/2);
                mesh.Lathe(at,stone,Masonry,32,new(r*1.02f,0),new(r*1.02f,.062f*w),new(r*1.06f,.068f*w),new(r,.075f*w));
                for(int k=0;k<11;k++)
                {
                    float a=PI*(k+.5f)/11;var v=o*Sin(a)+c*Cos(a);
                    mesh.Beam(at+new Vector3(v.X,0,v.Y)*r*1.025f+Vector3.Up*.012f*w,at+new Vector3(v.X,0,v.Y)*r*1.025f+Vector3.Up*.052f*w,.032f*w,Night);
                }
                mesh.Dome(at+Vector3.Up*.07f*w,r,.172f*w,WeatheredLead,Lead,32,8);
                // Two smaller ones swell out of it at the corners.
                foreach(int q in new[]{-1,1})
                {
                    var v=(o+c*q*.95f).Normalized()*.215f*w;var e=at+new Vector3(v.X,-.0f,v.Y);
                    if(Max(Abs(e.X),Abs(e.Z-z0))>.47f*w)e=new(Mathf.Clamp(e.X,-.43f*w,.43f*w),e.Y,z0+Mathf.Clamp(e.Z-z0,-.43f*w,.43f*w));
                    mesh.Lathe(e,stone,Masonry,18,new(.105f*w,0),new(.105f*w,.035f*w));mesh.Dome(e+Vector3.Up*.035f*w,.105f*w,.082f*w,WeatheredLead,Lead,18,6);
                }
            }
            else
            {
                // Screen wall full of windows under the great arch, whose steps climb to the drum.
                for(int row=0;row<3;row++)for(int k=-2+row/2;k<=2-row/2;k++)Arch(upper,side,k*core*.135f,y1+(h2-h1)*(.10f+.27f*row),core*.070f,(h2-h1)*.21f,Night,.02f,Marble);
                for(int k=0;k<4;k++)
                {
                    float wide=core*(.98f-.20f*k),y=y2-.005f+k*.028f*w;var at=o*(core/2-.02f*w);
                    mesh.Box(at.X,y,z0+at.Y,Abs(o.X)>0?.09f*w:wide,.030f*w,Abs(o.X)>0?wide:.09f*w,k%2==0?stone.Lightened(.03f):stone,Masonry);
                }
            }
        }
        foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})
        {
            var t=new Vector3(a*.292f*w,y1,z0+b*.292f*w);
            mesh.Lathe(t,stone.Lightened(.03f),Masonry,8,new(.056f*w,0),new(.052f*w,h2-h1+.085f*w),new(.060f*w,h2-h1+.095f*w));
            mesh.Dome(t+Vector3.Up*(h2-h1+.095f*w),.055f*w,.062f*w,WeatheredLead,Lead,12,4);
            Cupola(a*.415f*w,y1,z0+b*.415f*w,.074f*w,WeatheredLead);
        }
        if(halves!=4)foreach(int q in new[]{-1,1})for(int k=-1;k<=1;k++)Cupola(q*.415f*w,y1,z0+k*.165f*w,(k==0?.078f:.056f)*w,WeatheredLead);
        DrumDome(new(0,y2+.02f*w,z0),.262f*w,.070f*w,.196f*w,24,stone,.105f*w,44);
        // Porch of the last comers, then the court.
        float bay=w/7,ph=.265f*w;int bays=7;var porch=new Shell(0,front+bay*.48f,w,bay*.96f);
        mesh.Box(0,p*.4f,front+bay*.5f,w,p*.6f,bay,Marble,Paving);
        mesh.Box(0,p+ph*.80f,porch.Z,w,ph*.20f,porch.D,stone,Masonry);mesh.Box(0,p+ph,porch.Z,w+.07f,.05f,porch.D+.07f,Marble,Masonry);
        for(int i=0;i<bays;i++)
        {
            float u=(i-3)*bay;mesh.Dome(new(u,p+ph+.03f,porch.Z),bay*.44f,bay*(i==3?.46f:.34f),WeatheredLead,Lead,16,5);
            Arch(porch,0,u,p+ph*.18f,bay*.80f,ph*.72f,new("3a332b"),.015f,Marble);
        }
        for(int i=0;i<=bays;i++)mesh.Beam(new((i-3.5f)*bay*.985f,p*.6f,porch.Z+porch.D/2),new((i-3.5f)*bay*.985f,p+ph*.7f,porch.Z+porch.D/2),bay*.10f,Marble);
        Arch(hall,0,0,p,bay*.62f,h1*.62f,new("3f2e20"),.03f,Marble);
        if(court)
        {
            float far=front+deep-.03f*w,t=bay*.92f,ch=.205f*w,inner=far-front-bay;
            Shell[] ranges=[new(0,far-t/2,w,t),new(w/2-t/2,front+bay+inner/2-t/2,t,inner-t),new(-w/2+t/2,front+bay+inner/2-t/2,t,inner-t)];
            for(int i=0;i<3;i++)
            {
                var s=ranges[i];int inside=i==0?1:i==1?3:2,outside=i==0?0:i==1?2:3;float len=i==0?w:s.D;int m=(int)Round(len/bay);
                mesh.Box(s.X,-.1f,s.Z,s.W,p+ch+.1f,s.D,stone,Masonry);mesh.Box(s.X,p+ch,s.Z,s.W+.07f,.05f,s.D+.07f,Marble,Masonry);
                for(int k=0;k<m;k++)
                {
                    float u=((k+.5f)/m-.5f)*len;
                    mesh.Dome(new(i==0?u:s.X,p+ch+.03f,i==0?s.Z:s.Z+u),bay*.42f,bay*.32f,WeatheredLead,Lead,14,5);
                    Arch(s,inside,i==1?u:-u,p*.6f,bay*.74f,ch*.86f,new("352d25"),.015f,Marble);
                    Window(s,outside,i==1?-u:u,p+ch*.10f,bay*.24f,ch*.32f,Marble);Window(s,outside,i==1?-u:u,p+ch*.58f,bay*.20f,ch*.20f,Marble);
                }
            }
            mesh.Box(0,-.05f,front+bay+inner/2,w-2*t,p*.6f+.05f,inner,new("cfc6b3"),Paving);
            var gate=new Shell(0,far-t/2,bay*1.35f,t*1.16f);mesh.Box(0,-.1f,gate.Z,gate.W,p+ch*1.42f+.1f,gate.D,stone.Lightened(.06f),Masonry);
            Course(gate,p+ch*1.40f,.06f,.05f,Marble,Masonry);foreach(int q in new[]{0,1}){Arch(gate,q,0,.05f,bay*.68f,ch*1.16f,new("4a4138"),.02f,Marble);Arch(gate,q,0,.05f,bay*.40f,ch*.72f,new("2f2419"),.04f);}
            var f=new Vector3(0,p*.6f,front+bay+inner/2-t*.4f);mesh.Lathe(f,Marble,Masonry,8,new(bay*.40f,0),new(bay*.40f,ch*.42f));
            for(int i=0;i<8;i++){float a=Tau*(i+.5f)/8;var v=new Vector3(Cos(a),0,Sin(a))*bay*.56f;mesh.Beam(f+v,f+v+Vector3.Up*ch*.55f,.05f,Marble);}
            mesh.Lathe(f,WeatheredLead,Lead,8,new(bay*.80f,ch*.50f),new(bay*.42f,ch*.70f),new(.01f,ch*.98f));
        }
        foreach(var m in spires)Minare(new(m.U*w,p*.5f,z0+m.V*w),m.Height*w,Mathf.Clamp(.026f*w,.11f,.2f),m.Balconies);
        if(tombs>0)
        {
            float v=z0-w/2-back*.52f;
            Turbe(-.16f*w,v,.115f*w);if(tombs>1)Turbe(.20f*w,v+.02f*w,.085f*w);
            foreach(int q in new[]{-1,1})mesh.Box(q*.63f*w,-.1f,v,.07f,.62f,back,stone,Masonry);mesh.Box(0,-.1f,z0-w/2-back+.04f,w*1.28f,.62f,.07f,stone,Masonry);
            for(int i=0;i<26;i++)
            {
                float a=R(-.58f,.58f)*w,b=v+R(-.42f,.42f)*back;if(Abs(a+.16f*w)<.2f*w&&Abs(b-v)<.2f*w||tombs>1&&Abs(a-.2f*w)<.16f*w)continue;
                if(i<9){var c=mesh.World(new(a,0,b));Plant(Cypress,c.X,c.Z,R(1.6f,2.6f));}
                else{mesh.Box(a,.05f,b,.07f,R(.22f,.36f),.03f,Marble);mesh.Box(a,.05f,b+.17f,.12f,.08f,.32f,Marble.Darkened(.08f));}
            }
        }
        foreach(int q in new[]{-1,1})for(int i=0;i<3;i++){var c=mesh.World(new(q*w*.585f,0,z0+(i-.4f)*w*.42f));if(R()<.75f)Plant(R()<.7f?Plane:Cypress,c.X,c.Z,R(1.1f,1.7f));}
        for(int i=0;i<16;i++){var c=mesh.World(new(R(-.6f,.6f)*w,0,whole/2-R(.05f,court?.10f:.2f)*w));Person(c.X,c.Z,.08f);}
        Stamp(mask,new(x,z),whole*.62f,2);
    }

    // City wall along a line: battlements, towers, and a gate wherever a road passes. Courses of brick mark the older walls of the Greeks.
    // Holds up a terrace cut by Shelf: a buttressed wall wherever the ground beside it lies lower or higher.
    private void Revetment(float x,float z,float yaw,float w,float d,Color stone)
    {
        float level=GroundAt(x,z);var tone=stone.Darkened(.10f);
        for(int side=0;side<4;side++)
        {
            float len=side<2?w:d;int n=Math.Max(2,(int)(len/.8f));float bay=(len+(side<2?1.9f:0))/n;
            for(int k=0;k<n;k++)
            {
                float u=(k+.5f-n/2f)*bay,reach=(side<2?d:w)/2;int q=side%2==0?1:-1;
                Vector2 Place(float beyond){var p=side<2?new Vector2(u,q*(reach+beyond)):new Vector2(q*(reach+beyond),u);return new(x+p.X*Cos(yaw)+p.Y*Sin(yaw),z-p.X*Sin(yaw)+p.Y*Cos(yaw));}
                var mid=Place(.5f);var far=Place(1.25f);float drop=level-GroundAt(far.X,far.Y);
                if(Abs(drop)<.32f||DryLand(far.X,far.Y)<.3f)continue;
                bool road=false;foreach(float b in new[]{.1f,.5f,.9f}){var p=Place(b);road|=Cell(p.X,p.Y,out int at)&&plan[at]==Way;}
                if(road)continue;
                Claim(mid.X,mid.Y,yaw,side<2?bay:1.0f,side<2?1.0f:bay);
                float low=Min(level,level-drop)-.5f,top=Max(level,level-drop)+.05f;mesh.At(new(x,0,z),yaw);
                float U=side<2?u:q*(reach+.47f),V=side<2?q*(reach+.47f):u,W=side<2?bay+.02f:.95f,D=side<2?.95f:bay+.02f;
                mesh.Box(U,low-1.4f,V,W,top-low+1.4f,D,tone,Rubble);
                if(drop>0)
                {
                    float U1=side<2?u:q*(reach+.90f),V1=side<2?q*(reach+.90f):u;mesh.Box(U1,top,V1,side<2?W:.14f,.22f,side<2?.14f:D,stone,Masonry);
                    // Vaulted shops at the foot of a tall wall, blind arches in the tier over them.
                    if(drop>1.0f)
                    {
                        var face=side<2?new Shell(0,0,w+1.9f,2*(reach+.945f)):new Shell(0,0,2*(reach+.945f),d+1.9f);float foot=low+.45f;
                        for(float y=foot;y<top-.75f;y+=1.15f)Arch(face,side,side is 0 or 3?u:-u,y,bay*.62f,Min(.86f,top-y-.12f),y==foot?new("2a221b"):tone.Darkened(.20f),.015f,stone);
                        for(float y=foot+1.0f;y<top-.3f;y+=1.15f)Ledge(face,side,side is 0 or 3?u:-u,y,bay+.02f,.05f,.06f,stone);
                    }
                    else if(k%2==0&&drop>.8f)mesh.Box(side<2?u:q*(reach+1.0f),low,side<2?q*(reach+1.0f):u,side<2?.24f:.30f,(top-low)*.82f,side<2?.30f:.24f,stone.Darkened(.04f),Masonry);
                }
            }
        }
    }
    // A leafy town: banks too steep for a house go back to grass and brush.
    private void Overgrow(float steep,float share)
    {
        for(float z=-80;z<50;z+=.25f)for(float x=-70;x<72;x+=.25f)
        {
            if(!Cell(x,z,out int at)||plan[at]!=Open||mask[at*4+2]==0||DryLand(x,z)<.8f)continue;
            float wild=Max(Rise(steep*.5f,steep,Steepness(x,z)),Rise(1-share,1.15f-share,Folds(x+20,z-9,4.5f,2)));
            for(int i=0;i<4;i++)if(Cell(x+(i&1)*.12f,z+(i>>1)*.12f,out int b)&&plan[b]==Open)mask[b*4+2]=(byte)(mask[b*4+2]*(1-.85f*wild));
        }
    }

    private void Curtain(Vector2[] line,float h,float thick,Color stone,bool brick,int gap,float tower,bool square=true,float dry=.5f,float rise=1.38f)
    {
        var red=new Color("a0674c");
        var points=new List<Vector2>();
        foreach(var p in line)if(points.Count==0||points[^1].DistanceTo(p)>.62f)points.Add(p);
        bool Road(Vector2 p)=>Cell(p.X,p.Y,out int at)&&plan[at]==Way;
        bool Bad(Vector2 p)=>DryLand(p.X,p.Y)<dry||Cell(p.X,p.Y,out int at)&&plan[at]==Built;
        void Bands(Shell s,float from,float to)
        {
            if(!brick)return;
            for(float y=from;y<to-.12f;y+=.46f)for(int side=0;side<4;side++)Panel(s,side,0,y,side<2?s.W:s.D,.13f,.012f,red.Darkened(R(0,.12f)),Brick);
        }
        void Tower(Vector2 p,float yaw,float top)
        {
            if(Bad(p))return;
            Claim(p.X,p.Y,yaw,2*tower+.2f,2*tower+.2f);mesh.At(Surface(p.X,p.Y),yaw);
            var tone=stone.Darkened(R(-.03f,.06f));
            if(square)
            {
                var s=new Shell(0,0,2*tower,2*tower);mesh.Box(0,-1.8f,0,s.W,1.8f+top,s.D,tone,Rubble);Bands(s,.35f,top);
                mesh.Box(0,top,0,s.W+.10f,.07f,s.D+.10f,stone.Lightened(.06f),Masonry);
                for(int side=0;side<4;side++){Panel(s,side,0,top*.62f,.09f,.30f,.02f,Dark);for(int k=-1;k<=1;k++){var o=On(s,side,k*tower*.72f,top+.07f,-.05f);mesh.Box(o.X,o.Y,o.Z,tower*.42f,.20f,tower*.42f*.5f+.05f,tone,Rubble);}}
            }
            else
            {
                mesh.Lathe(new(0,-1.8f,0),tone,Rubble,14,new(tower*1.30f,0),new(tower*1.06f,1.9f),new(tower,1.8f+top),new(tower*1.08f,1.85f+top),new(tower*1.08f,1.95f+top),new(.01f,1.96f+top));
                for(int k=0;k<9;k++){float a=Tau*k/9;mesh.Box(tower*.92f*Cos(a),top+.14f,tower*.92f*Sin(a),.18f,.20f,.18f,tone,Rubble);}
            }
        }
        for(int i=1;i<points.Count;i++)
        {
            Vector2 a=points[i-1],b=points[i],m=(a+b)/2;var along=(b-a).Normalized();float yaw=Atan2(-along.Y,along.X),len=a.DistanceTo(b)+.04f;
            if(Road(b)||Road(a))
            {
                if(!Road(b)||Road(a))continue;
                int e=i;while(e+1<points.Count&&Road(points[e+1])&&e<i+5)e++;
                var c=(points[i]+points[e])/2;foreach(int q in new[]{-1,1})Tower(c+along*q*(.62f+tower),yaw,h*1.32f);
                mesh.At(Surface(c.X,c.Y),yaw);var g=new Shell(0,0,1.36f,thick*1.5f);
                foreach(int q in new[]{-1,1})mesh.Box(q*.55f,-.8f,0,.26f,.8f+h*1.12f,g.D,stone.Lightened(.05f),Masonry);
                mesh.Box(0,.98f,0,1.36f,h*1.12f-.98f,g.D,stone.Lightened(.05f),Masonry);
                foreach(int side in new[]{0,1})for(int k=0;k<6;k++)
                {
                    float u=PI*k/6,v=PI*(k+1)/6,s=side==0?1:-1;var f=On(g,side,0,.66f,0);
                    mesh.Face(f+new Vector3(s*.42f*Cos(u),.32f*Sin(u),0),f+new Vector3(s*.42f*Cos(u),.36f,0),f+new Vector3(s*.42f*Cos(v),.36f,0),f+new Vector3(s*.42f*Cos(v),.32f*Sin(v),0),Marble,Masonry);
                }
                mesh.Box(0,h*1.12f,0,1.5f,.07f,g.D+.1f,Marble,Masonry);foreach(int q in new[]{-1,0,1})mesh.Box(q*.5f,h*1.12f+.07f,0,.26f,.2f,g.D,stone,Rubble);
                continue;
            }
            if(i%gap==gap/2){Tower(m,yaw,h*rise);continue;}
            if(Bad(m))continue;
            Claim(m.X,m.Y,yaw,len,thick+.35f);mesh.At(Surface(m.X,m.Y),yaw);
            var wall=new Shell(0,0,len,thick);var tint=stone.Darkened(R(0,.05f));
            mesh.Box(0,-1.5f,0,len,1.5f+h,thick,tint,Rubble);
            if(brick)for(float y=.35f;y<h-.1f;y+=.46f)foreach(int side in new[]{0,1})Panel(wall,side,0,y,len,.13f,.012f,red.Darkened(R(0,.12f)),Brick);
            foreach(int q in new[]{-1,1})mesh.Box(q*len*.25f,h,thick*.30f,len*.28f,.20f,thick*.36f,tint.Lightened(.04f),Rubble);
        }
    }

    // Street of arches carrying water over a dip: a lower row where the ground is deep and an upper one throughout.
    private void Arches(Vector2 from,Vector2 to,float level,float thick,Color stone)
    {
        float length=from.DistanceTo(to);var along=(to-from)/length;float yaw=Atan2(-along.Y,along.X);int n=(int)Round(length/.92f);float bay=length/n;
        // Roads are noted first: the bays below are claimed as passages themselves.
        var road=new bool[n+1];for(int i=0;i<=n;i++){var p=from+along*bay*i;road[i]=Cell(p.X,p.Y,out int at)&&plan[at]==Way;}
        for(int i=0;i<=n;i++)
        {
            var p=from+along*bay*i;float y=GroundAt(p.X,p.Y);bool way=road[i];
            float tall=level-y;
            if(!way){mesh.At(new(p.X,y,p.Y),yaw);mesh.Box(0,-.8f,0,bay*.30f,.8f+tall-.25f,thick,stone.Darkened(R(0,.07f)),Rubble);if(tall>1.6f)mesh.Box(0,-.5f,0,bay*.38f,.5f+tall*.42f,thick*1.35f,stone.Darkened(.06f),Rubble);Claim(p.X,p.Y,yaw,bay*.36f,thick);}
            if(i==n)continue;
            var q=from+along*bay*(i+.5f);float g=GroundAt(q.X,q.Y);
            void Row(float top,float wide)
            {
                if(top-g<.75f)return;
                mesh.At(new(q.X,top,q.Y),yaw);var s=new Shell(0,0,bay,wide);float r=bay*.35f;
                for(int side=0;side<2;side++)for(int k=0;k<7;k++)
                {
                    float u=PI*k/7,v=PI*(k+1)/7,d=side==0?1:-1;var f=On(s,side,0,-.16f-r,0);
                    mesh.Face(f+new Vector3(d*r*Cos(u),r*Sin(u),0),f+new Vector3(d*r*Cos(u),r+.17f,0),f+new Vector3(d*r*Cos(v),r+.17f,0),f+new Vector3(d*r*Cos(v),r*Sin(v),0),stone.Lightened(.03f),Rubble);
                    if(side==0)mesh.Face(new(r*Cos(v),f.Y+r*Sin(v),wide/2),new(r*Cos(u),f.Y+r*Sin(u),wide/2),new(r*Cos(u),f.Y+r*Sin(u),-wide/2),new(r*Cos(v),f.Y+r*Sin(v),-wide/2),stone.Darkened(.25f),Rubble);
                }
                mesh.Box(0,-.02f,0,bay+.02f,.07f,wide+.06f,stone.Lightened(.05f),Masonry);
            }
            Row(level,thick);if(level-g>2.3f)Row(g+(level-g)*.47f,thick*1.3f);
            Claim(q.X,q.Y,yaw,bay,thick,Way);
        }
        var mid=(from+to)/2;mesh.At(new(mid.X,level,mid.Y),yaw);mesh.Box(0,-.03f,0,length+.4f,.22f,thick*.92f,stone,Rubble);
    }
}
