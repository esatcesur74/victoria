using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Monuments of Cairo as they stood around 1600: Fatimid and Tulunid court mosques, the stone domes and three-tiered
// minarets of the Mamluks, the citadel of Saladin and, across the river, the pyramids.
internal sealed partial class Port
{
    private static readonly Color Mamluk=new("cbb58c"), Nilotic=new("d8c49c"), Dust=new("c6b087"), Shade=new("2b221a");

    // Square shaft, octagon, cylinder and an open lantern under a stone bulb, with a balcony at every change.
    private void MamlukMinaret(Vector3 p,float h,float r,Color stone,bool twin=false,Color? tile=null)
    {
        float a=h*.30f,b=h*.56f,c=h*.77f;var pale=stone.Lightened(.07f);
        mesh.Box(p.X,p.Y-1.2f,p.Z,2.3f*r,1.2f+a,2.3f*r,stone,Masonry);var foot=new Shell(p.X,p.Z,2.3f*r,2.3f*r);
        for(int side=0;side<4;side++){Ogive(foot,side,0,p.Y+a*.46f,r*1.1f,a*.42f,stone.Darkened(.16f),.012f,pale);Ogive(foot,side,0,p.Y+a*.50f,r*.42f,a*.26f,Night,.03f);}
        Striped(foot,p.Y+a*.05f,p.Y+a*.40f,Ablaq.Lerp(stone,.35f),.11f);
        void Gallery(float y,float half,bool square)
        {
            // Three courses of stalactites carry a pierced parapet.
            for(int k=0;k<3;k++)
            {
                float w=half*(1.06f+.17f*k);
                if(square)mesh.Box(p.X,p.Y+y+k*r*.13f,p.Z,2*w,r*.14f,2*w,k%2==0?stone.Darkened(.10f):pale,Masonry);
                else mesh.Lathe(p,k%2==0?stone.Darkened(.10f):pale,Masonry,k<2?12:16,new(w,y+k*r*.13f),new(w*1.05f,y+(k+1)*r*.13f));
            }
            float top=y+r*.39f,edge=half*1.42f;
            if(square)foreach(int q in new[]{-1,1}){mesh.Box(p.X,p.Y+top,p.Z+q*edge*.98f,2*edge,r*.30f,r*.10f,pale,Masonry);mesh.Box(p.X+q*edge*.98f,p.Y+top,p.Z,r*.10f,r*.30f,2*edge,pale,Masonry);}
            else mesh.Lathe(p,pale,Masonry,16,new(half*.5f,top),new(edge,top),new(edge,top+r*.30f),new(edge*.93f,top+r*.30f),new(edge*.93f,top+.01f));
        }
        Gallery(a,1.15f*r,true);
        mesh.Lathe(p,pale,Masonry,8,new(r*1.06f,a+r*.3f),new(r*1.02f,b));
        for(int i=0;i<8;i++)
        {
            float t=Tau*(i+.5f)/8;var v=new Vector3(Cos(t),0,Sin(t));var u=new Vector3(Cos(t-PI/8),0,Sin(t-PI/8));
            mesh.Beam(p+v*r*.97f+Vector3.Up*(a+(b-a)*.42f),p+v*r*.97f+Vector3.Up*(a+(b-a)*.80f),r*.22f,i%2==0?Night:stone.Darkened(.2f));mesh.Beam(p+u*r*1.05f+Vector3.Up*(a+r*.7f),p+u*r*1.03f+Vector3.Up*(b-.05f),r*.11f,stone);
        }
        Gallery(b,1.02f*r,false);
        if(twin)
        {
            // The last sultans gave the shaft two or four heads.
            foreach(int q in new[]{-1,1}){var e=p+new Vector3(q*r*.62f,0,0);mesh.Box(e.X,p.Y+b+r*.4f,e.Z,r*.72f,c-b+.2f,r*.72f,stone,Masonry);Bulb(e+Vector3.Up*(c+.18f+r*.3f),r*.62f);}
            return;
        }
        mesh.Lathe(p,stone,Masonry,16,new(r*.80f,b+r*.4f),new(r*.76f,c));
        for(int k=0;k<5;k++){float y=Mathf.Lerp(b+r*.9f,c-r*.3f,k/4f);mesh.Lathe(p,tile is Color g?g:k%2==0?pale:Ablaq.Lerp(stone,.4f),tile is null?Masonry:Faience,16,new(r*.80f,y),new(r*.83f,y+r*.10f),new(r*.80f,y+r*.20f));}
        Gallery(c,.76f*r,false);
        float d=h*.885f;
        for(int i=0;i<8;i++){float t=Tau*i/8;var v=new Vector3(Cos(t),0,Sin(t))*r*.56f;mesh.Beam(p+v+Vector3.Up*(c+r*.35f),p+v+Vector3.Up*d,r*.17f,Marble);}
        mesh.Lathe(p,stone,Masonry,8,new(r*.22f,c+r*.3f),new(r*.22f,d));
        mesh.Lathe(p,pale,Masonry,12,new(r*.60f,d-r*.05f),new(r*.86f,d+r*.18f),new(r*.86f,d+r*.28f),new(r*.4f,d+r*.32f));
        Bulb(p+Vector3.Up*(d+r*.30f),r);
        void Bulb(Vector3 at,float s)
        {
            mesh.Lathe(at,tile??pale,tile is null?Masonry:Faience,14,new(s*.36f,0),new(s*.34f,s*.18f),new(s*.60f,s*.55f),new(s*.58f,s*.85f),new(s*.32f,s*1.25f),new(s*.10f,s*1.48f),new(.01f,s*1.55f));
            Finial(at+Vector3.Up*s*1.5f,Mathf.Clamp(s*1.0f,.2f,.5f),true);
        }
    }

    // High pointed dome of cut stone on a drum of windows. carving: 0 plain, 1 ribs, 2 zigzag.
    private void StoneDome(Vector3 p,float r,Color stone,int carving,float drum=.46f,Color? skin=null,int layer=Masonry)
    {
        var shell=skin??stone.Lightened(.05f);float y0=r*drum;
        mesh.Lathe(p,stone,Masonry,24,new(r*1.02f,0),new(r*1.02f,y0),new(r*1.08f,y0+r*.05f),new(r*1.0f,y0+r*.09f));
        for(int i=0;i<16;i++){float a=Tau*(i+.5f)/16;var v=new Vector3(Cos(a),0,Sin(a))*r*1.01f;mesh.Beam(p+v+Vector3.Up*y0*.20f,p+v+Vector3.Up*y0*.82f,r*.15f,i%2==0?Night:stone.Lightened(.10f));}
        Vector2[] line=[new(r*.985f,y0+r*.06f),new(r*1.0f,y0+r*.28f),new(r*.96f,y0+r*.54f),new(r*.85f,y0+r*.82f),new(r*.66f,y0+r*1.08f),new(r*.42f,y0+r*1.28f),new(r*.18f,y0+r*1.41f)];
        mesh.Lathe(p,shell,layer,28,[..line,new(.01f,y0+r*1.47f)]);
        Vector3 At(float a,int k,float o=1.012f){var q=line[Math.Min(k,line.Length-1)];return p+new Vector3(q.X*o*Cos(a),q.Y,q.X*o*Sin(a));}
        var raised=shell.Lightened(.10f);
        if(carving==1){int n=20;for(int i=0;i<n;i++)for(int k=1;k<line.Length;k++)mesh.Beam(At(Tau*i/n,k-1),At(Tau*i/n,k),r*.060f*(1.1f-.10f*k),raised);}
        if(carving==2){int n=16;for(int i=0;i<n;i++)for(int k=1;k<line.Length;k++){float a=Tau*(i+(k%2)*.5f)/n,b=Tau*(i+.5f-(k%2)*.5f)/n,c=Tau*(i+1-(k%2)*.5f)/n;mesh.Beam(At(a,k-1),At(b,k),r*.045f,raised);if(k%2==1)mesh.Beam(At(a,k-1),At(b+Tau/n,k),r*.045f,raised);else mesh.Beam(At(a,k-1),At(c-Tau/n,k),r*.045f,raised);}}
        Finial(p+Vector3.Up*(y0+r*1.42f),Mathf.Clamp(r*.55f,.22f,.7f),true);
    }

    // Tall cube with recessed windows; the corners step back to carry a stone dome. Drawn in the current frame.
    private void DomedCube(float x,float z,float w,float h,Color stone,int carving,bool striped=false,Color? skin=null,int layer=Masonry)
    {
        var s=new Shell(x,z,w,w);mesh.Box(x,-1.2f,z,w,1.2f+h,w,stone,Masonry);if(striped)Striped(s,.10f,h*.92f,Ablaq.Lerp(stone,.30f),.15f);
        for(int side=0;side<4;side++)
        {
            foreach(int q in new[]{-1,1}){Ogive(s,side,q*w*.25f,h*.10f,w*.26f,h*.74f,stone.Darkened(.13f),.012f);Pane(s,side,q*w*.25f,h*.14f,w*.15f,h*.24f,.03f,1,stone);Ogive(s,side,q*w*.25f,h*.54f,w*.12f,h*.20f,Night,.03f);}
            Crest(s,side,h,w*.085f,stone.Lightened(.05f));
        }
        Course(s,h-.07f,.07f,.07f,stone.Lightened(.08f),Masonry);
        for(int k=0;k<3;k++){float t=w*(.92f-.05f*k);mesh.Lathe(new(x,h+k*w*.055f,z),k%2==0?stone:stone.Darkened(.06f),Masonry,8,new(t*.53f,0),new(t*.53f,w*.056f),new(.01f,w*.057f));}
        StoneDome(new(x,h+w*.16f,z),w*.42f,stone,carving,.42f,skin,layer);
    }
    private void Mausoleum(float x,float z,float yaw,float w,Color stone,int carving,bool wall=true)
    {
        if(wall)Claim(x,z,yaw,w*2.0f,w*2.0f);else Claim(x,z,yaw,w*1.15f,w*1.15f);mesh.At(Surface(x,z),yaw);
        DomedCube(0,0,w,w*R(.95f,1.15f),stone,carving);
        if(!wall)return;
        // Enclosure with graves and a gate towards the road.
        float a=w*.95f;foreach(int q in new[]{-1,1}){mesh.Box(q*a,-1,0,.10f,1.5f,2*a,stone.Darkened(.08f),Rubble);mesh.Box(q*a*.60f,-1,a,a*.80f,1.5f,.10f,stone.Darkened(.08f),Rubble);}mesh.Box(0,-1,-a,2*a,1.5f,.10f,stone.Darkened(.08f),Rubble);
        for(int i=0;i<9;i++){float u=R(-.85f,.85f)*a,v=R(-.85f,.85f)*a;if(Max(Abs(u),Abs(v))<w*.62f)continue;mesh.Box(u,-.05f,v,.13f,.16f,.32f,Marble.Darkened(R(.02f,.16f)));mesh.Box(u,.08f,v-.13f,.06f,.18f,.04f,Marble);}
    }

    // Four arcaded ranges under flat roofs round an open court, the deepest towards Mecca (-z). Current frame, floor at 0.
    private void Riwaq(float w,float d,float h,float hall,float side,Color stone,int layer,float bay,bool crest=true)
    {
        mesh.Box(0,-1.6f,0,w+.14f,1.62f,d+.14f,stone.Darkened(.12f),Rubble);
        Shell[] range=[new(0,d/2-side/2,w,side),new(0,-d/2+hall/2,w,hall),new(w/2-side/2,(hall-side)/2,side,d-hall-side),new(-w/2+side/2,(hall-side)/2,side,d-hall-side)];
        var roof=stone.Lerp(new("cdbb98"),.6f);
        for(int i=0;i<4;i++)
        {
            var s=range[i];mesh.Box(s.X,0,s.Z,s.W,h,s.D,stone,layer);mesh.Box(s.X,h,s.Z,s.W-.10f,.02f,s.D-.10f,roof,Clay);
            int inner=i==0?1:i==1?0:i==2?3:2;float len=i<2?w-2*side:s.D;int n=Math.Max(2,(int)Round(len/bay));
            for(int k=0;k<n;k++)
            {
                float u=((k+.5f)/n-.5f)*len;Ogive(s,inner,u,.02f,len/n*.70f,h*.72f,Shade,.02f,stone.Lightened(.10f));
                if(k>0){float t=(k/(float)n-.5f)*len;Ogive(s,inner,t,h*.62f,len/n*.18f,h*.16f,Night,.02f);}
            }
            // Parapet towards the court and low ridges over the aisles.
            Ledge(s,inner,0,h-.05f,len,.06f,.05f,stone.Lightened(.10f),layer);
            if(crest)Crest(s,inner,h,.13f,stone.Lightened(.06f),layer);
            if(i==1)for(float v=-hall/2+bay*.9f;v<hall/2-.2f;v+=bay)mesh.Box(0,h,s.Z+v,w-.3f,.05f,.07f,roof.Darkened(.10f),Clay);
        }
        var outer=new Shell(0,0,w,d);
        for(int side_=0;side_<4;side_++)
        {
            float len=side_<2?w:d;int n=(int)(len/(bay*1.1f));
            for(int k=0;k<n;k++){float u=((k+.5f)/n-.5f)*len*.96f;if(side_==0&&Abs(u)<bay)continue;Ogive(outer,side_,u,h*.52f,bay*.34f,h*.30f,Night,.02f,stone.Lightened(.07f));if(k%2==0)Panel(outer,side_,u,h*.12f,bay*.42f,h*.20f,.012f,stone.Darkened(.10f),layer);}
            Ledge(outer,side_,0,h-.05f,len+.08f,.06f,.05f,stone.Lightened(.08f),layer);if(crest)Crest(outer,side_,h,.17f,stone.Lightened(.05f),layer);
        }
        mesh.Box(0,-.02f,(hall-side)/2,w-2*side,.05f,d-hall-side,new("d3c5a8"),Paving);
    }
    // Projecting gate with a deep recess under a honeycomb vault.
    private void Pishtaq(float x,float z,float w,float h,float deep,Color stone)
    {
        var s=new Shell(x,z,w,deep);mesh.Box(x,-1,z,w,1+h,deep,stone,Masonry);Striped(s,.12f,h*.55f,Ablaq.Lerp(stone,.3f));
        Ogive(s,0,0,.02f,w*.52f,h*.84f,stone.Darkened(.22f),.02f,stone.Lightened(.12f));Ogive(s,0,0,.02f,w*.24f,h*.36f,new("3a281a"),.04f,Marble);
        for(int k=0;k<4;k++)Panel(s,0,0,h*(.50f+.055f*k),w*(.46f-.085f*k),h*.03f,.045f,k%2==0?stone.Lightened(.12f):stone.Darkened(.1f),Masonry);
        Course(s,h-.07f,.07f,.07f,stone.Lightened(.10f),Masonry);for(int side=0;side<4;side++)Crest(s,side,h,.15f,stone.Lightened(.06f));
        for(int i=0;i<3;i++)mesh.Box(x,-.6f,z+deep/2+.10f+i*.16f,w*(.9f+.1f*i),.62f-.13f*i,.18f,Marble.Darkened(.06f*(i%2)),Masonry);
    }
    private void CourtFountain(float x,float z,float r,Color dome)
    {
        mesh.Lathe(new(x,.02f,z),Marble,Masonry,8,new(r*.9f,0),new(r*.9f,r*.45f),new(.01f,r*.46f));
        for(int i=0;i<8;i++){float a=Tau*(i+.5f)/8;var v=new Vector3(x+Cos(a)*r*1.1f,0,z+Sin(a)*r*1.1f);mesh.Beam(v,v+Vector3.Up*r*1.6f,r*.14f,Marble);}
        mesh.Lathe(new(x,r*1.55f,z),Wood,0,8,new(r*1.5f,0),new(r*1.1f,r*.2f),new(.01f,r*.21f));mesh.Dome(new(x,r*1.75f,z),r*.95f,r*.95f,dome,Plaster,18,6);
    }

    private void SultanHasan(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);
        // Walls of a fortress around four lofty halls, the domed tomb between two minarets on the side of the citadel.
        const float w=5.2f,d=6.2f,h=3.5f,t=1.55f;var stone=Nilotic.Darkened(.05f);
        Shell[] block=[new(0,d/2-t/2,w,t),new(0,-d/2+t/2,w,t),new(w/2-t/2,0,t,d-2*t),new(-w/2+t/2,0,t,d-2*t)];
        for(int i=0;i<4;i++)
        {
            var s=block[i];mesh.Box(s.X,-1.6f,s.Z,s.W,1.6f+h,s.D,stone,Masonry);mesh.Box(s.X,h,s.Z,s.W-.1f,.03f,s.D-.1f,new("cdbb98"),Clay);
            int inner=i==0?1:i==1?0:i==2?3:2;Ogive(s,inner,0,.05f,1.5f,2.9f,Shade,.03f,stone.Lightened(.10f));Ledge(s,inner,0,h-.05f,i<2?w-2*t:s.D,.07f,.06f,stone.Lightened(.1f),Masonry);
        }
        var o=new Shell(0,0,w,d);
        for(int side=0;side<4;side++)
        {
            // Long slots with a pair of windows on every floor.
            float len=side<2?w:d;int n=side<2?5:7;
            for(int k=0;k<n;k++)
            {
                float u=((k+.5f)/n-.5f)*len*.94f;if(side==0&&k==4)continue;
                Panel(o,side,u,.35f,len/n*.52f,h*.80f,.010f,stone.Darkened(.15f),Masonry);
                for(int f=0;f<5;f++)foreach(int q in new[]{-1,1})Pane(o,side,u+q*len/n*.13f,.50f+f*.54f,.10f,.26f,.026f,3,stone);
            }
            for(int k=0;k<3;k++)Ledge(o,side,0,h-.32f+k*.10f,len+.10f+.08f*k,.10f,.05f+.055f*k,k%2==0?stone.Darkened(.06f):stone.Lightened(.10f),Masonry);
            Crest(o with{W=w+.3f,D=d+.3f},side,h,.24f,stone.Lightened(.06f));
        }
        var gate=new Shell(w/2-.62f,d/2+.08f,1.30f,.5f);mesh.Box(gate.X,-1,gate.Z,gate.W,1+h+.36f,gate.D,stone.Lightened(.04f),Masonry);
        Ogive(gate,0,0,.05f,.78f,h*.94f,stone.Darkened(.24f),.02f,stone.Lightened(.14f));Ogive(gate,0,0,.05f,.36f,1.0f,new("4a3420"),.04f,Marble);for(int k=0;k<5;k++)Panel(gate,0,0,h*.60f+k*.16f,.70f-.12f*k,.09f,.045f,k%2==0?stone.Lightened(.14f):stone.Darkened(.1f),Masonry);
        Course(gate,h+.28f,.08f,.07f,stone.Lightened(.1f),Masonry);for(int i=0;i<4;i++)mesh.Box(gate.X,-1,gate.Z+.32f+i*.16f,1.3f+.16f*i,1.02f-.13f*i,.18f,Marble.Darkened(.05f*(i%2)),Masonry);
        float zq=-d/2-.95f;var tomb=new Shell(0,zq,2.5f,2.2f);mesh.Box(0,-1.6f,zq,tomb.W,1.6f+h,tomb.D,stone,Masonry);
        for(int side=1;side<4;side++)foreach(int q in new[]{-1,1}){Panel(tomb,side,q*.55f,.35f,.44f,h*.80f,.010f,stone.Darkened(.15f),Masonry);for(int f=0;f<3;f++)Pane(tomb,side,q*.55f,.55f+f*.85f,.22f,.42f,.026f,1,stone);}
        for(int k=0;k<3;k++)Course(tomb,h-.32f+k*.10f,.10f,.05f+.055f*k,k%2==0?stone.Darkened(.06f):stone.Lightened(.10f),Masonry);for(int side=0;side<4;side++)Crest(tomb,side,h,.22f,stone.Lightened(.06f));
        StoneDome(new(0,h+.02f,zq+.1f),1.05f,stone,0,.55f,new("8f8b80"),Lead);
        MamlukMinaret(new(-1.75f,h*.55f,zq+.55f),6.4f,.42f,stone.Lightened(.03f));MamlukMinaret(new(1.75f,h*.55f,zq+.55f),4.9f,.36f,stone.Lightened(.03f));
        mesh.Box(0,.0f,0,w-2*t,.06f,d-2*t,new("d9cdb4"),Paving);CourtFountain(0,0,.36f,new("9a8a6a"));
        Stamp(mask,new(x,z),7.4f,2);
    }

    // Brick court mosque of 879 inside a second wall, with its winding tower.
    private void IbnTulun(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);
        const float w=6.4f,d=6.4f,h=1.15f;var lime=new Color("c9b38b");
        var yard=new Shell(0,.55f,w+1.7f,d+2.0f);
        foreach(int q in new[]{-1,1}){mesh.Box(q*yard.W/2,-1.4f,yard.Z,.16f,2.15f,yard.D,lime.Darkened(.06f),Plaster);var s=new Shell(q*yard.W/2,yard.Z,.16f,yard.D);for(int side=2;side<4;side++)Crest(s,side,.75f,.15f,lime,Plaster);}
        var face=new Shell(0,yard.Z+yard.D/2,yard.W,.16f);mesh.Box(0,-1.4f,face.Z,face.W,2.15f,.16f,lime.Darkened(.06f),Plaster);foreach(int side in new[]{0,1})Crest(face,side,.75f,.15f,lime,Plaster);foreach(int k in new[]{-2,0,2}){Ogive(face,0,k*1.3f,.0f,.42f,.62f,new("3a2a1c"),.02f,lime.Lightened(.1f));}
        Riwaq(w,d,h,2.0f,.92f,lime,Plaster,.56f);
        // Domed fountain of Sultan Lajin in the middle of the court.
        var c=new Vector3(0,.02f,.54f);var kiosk=new Shell(0,c.Z,1.05f,1.05f);mesh.Box(0,0,c.Z,1.05f,1.0f,1.05f,lime.Lightened(.05f),Plaster);for(int side=0;side<4;side++){Ogive(kiosk,side,0,.0f,.56f,.80f,Shade,.02f,lime.Lightened(.12f));Crest(kiosk,side,1.0f,.10f,lime,Plaster);}
        mesh.Lathe(new(0,1.0f,c.Z),lime,Plaster,8,new(.54f,0),new(.50f,.22f));StoneDome(new(0,1.20f,c.Z),.46f,lime,0,.25f,lime.Lightened(.06f),Plaster);
        DomedLantern(0,h,-w/2+.55f,.36f,lime);
        // Square foot, round shaft with the stair wound about it, small pavilion.
        float zt=d/2+.95f,xt=-.9f;var stone=new Color("cbb68e");var foot=new Shell(xt,zt,1.35f,1.35f);
        mesh.Box(xt,-1.2f,zt,1.35f,1.2f+2.1f,1.35f,stone,Masonry);for(int side=0;side<4;side++)foreach(int q in new[]{-1,1})Ogive(foot,side,q*.30f,1.05f,.30f,.62f,stone.Darkened(.2f),.02f,stone.Lightened(.08f));
        for(int side=0;side<4;side++)for(int k=0;k<9;k++){float u=(k/8f-.5f)*1.35f;var q=On(foot,side,u,(side+k/8f)*.525f-.25f,.13f);mesh.Box(q.X,q.Y,q.Z,.20f,.28f,.20f,stone.Lightened(.04f),Masonry);}
        mesh.Lathe(new(xt,2.1f,zt),stone,Masonry,18,new(.44f,0),new(.41f,1.25f));
        for(int k=0;k<=22;k++){float a=-PI/2+Tau*k/22f*1.02f;mesh.At(Surface(x,z),yaw);mesh.Box(xt+Cos(a)*.52f,2.06f+k*.052f,zt+Sin(a)*.52f,.22f,.20f,.22f,stone.Lightened(.05f),Masonry);}
        mesh.Lathe(new(xt,3.32f,zt),stone.Lightened(.05f),Masonry,8,new(.30f,0),new(.28f,.46f),new(.38f,.52f),new(.38f,.58f),new(.24f,.60f),new(.22f,.92f),new(.27f,.96f));
        mesh.Lathe(new(xt,4.28f,zt),stone,Masonry,12,new(.24f,0),new(.26f,.12f),new(.17f,.32f),new(.01f,.42f));Finial(new(xt,4.66f,zt),.3f,true);
        Stamp(mask,new(x,z),8,2);
    }
    private void DomedLantern(float x,float y,float z,float r,Color tone)
    {
        mesh.Box(x,y,z,r*2.1f,r*.55f,r*2.1f,tone,Plaster);StoneDome(new(x,y+r*.55f,z),r*.95f,tone,0,.35f,tone.Lightened(.05f),Plaster);
    }

    private void Azhar(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);var stone=new Color("d6c4a0");Riwaq(6.6f,6.8f,1.2f,2.5f,.9f,stone,Plaster,.54f);
        DomedLantern(0,1.2f,-.72f,.42f,stone.Lightened(.05f));DomedLantern(0,1.2f,-2.9f,.46f,stone.Lightened(.05f));
        Pishtaq(0,3.25f,1.9f,2.0f,.9f,Mamluk.Lightened(.05f));DomedCube(-2.35f,3.0f,1.45f,1.55f,Mamluk,1,true);
        MamlukMinaret(new(1.30f,1.0f,2.75f),5.2f,.33f,Mamluk.Lightened(.03f));MamlukMinaret(new(2.75f,.6f,2.9f),6.4f,.42f,Mamluk,true,new("2f7f8e"));MamlukMinaret(new(-1.25f,1.0f,2.75f),3.9f,.28f,Mamluk);
        for(int i=0;i<16;i++){var p=mesh.World(new(R(-2,2),0,R(-.6f,2)));Stand(new(p.X,Surface(x,z).Y+.05f,p.Z),R(0,Tau));}
        Stamp(mask,new(x,z),7,2);
    }
    private void Hakim(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);var stone=new Color("c8b48e");const float w=6.6f,d=6.2f;Riwaq(w,d,1.15f,1.9f,.85f,stone,Rubble,.60f);DomedLantern(0,1.15f,-d/2+.7f,.38f,stone);
        Pishtaq(0,d/2+.1f,1.5f,1.55f,.7f,stone.Lightened(.05f));
        // The minarets stand in later casings like two great salients.
        foreach(int q in new[]{-1,1})
        {
            var p=new Vector3(q*(w/2-.45f),0,d/2-.25f);
            for(int k=0;k<2;k++){float t=1.7f-.34f*k;var s=new Shell(p.X,p.Z,t,t);mesh.Box(p.X,k==0?-1.4f:1.35f,p.Z,t,k==0?2.75f:1.0f,t,stone.Darkened(.03f*k),Rubble);for(int side=0;side<4;side++)Crest(s,side,k==0?1.35f:2.35f,.14f,stone);}
            mesh.Lathe(p+Vector3.Up*2.3f,stone.Lightened(.05f),Masonry,8,new(.42f,0),new(.40f,1.0f),new(.54f,1.12f),new(.54f,1.22f),new(.34f,1.24f),new(.32f,1.62f),new(.40f,1.70f));
            mesh.Lathe(p+Vector3.Up*4.0f,stone,Masonry,14,new(.33f,0),new(.36f,.20f),new(.28f,.46f),new(.12f,.64f),new(.01f,.68f));Finial(p+Vector3.Up*4.64f,.36f,true);
        }
        Stamp(mask,new(x,z),7,2);
    }
    // Sultan's foundation along the high street: college, tomb and minaret in one long front.
    private void Foundation(float x,float z,float yaw,float w,float d,float h,int carving,float minaret,bool leftTomb,Color? tint=null,bool twin=false,Color? tile=null)
    {
        mesh.At(Surface(x,z),yaw);var stone=tint??Mamluk;int q=leftTomb?-1:1;float cube=Min(d*.62f,w*.42f);
        var s=new Shell(-q*cube*.42f,0,w-cube*.84f,d);mesh.Box(s.X,-1.2f,s.Z,s.W,1.2f+h,s.D,stone,Masonry);
        // Open court sunk in the block.
        mesh.Box(s.X,h+.005f,s.Z,s.W*.42f,.02f,s.D*.42f,new("6b5a44"),Paving);Course(new Shell(s.X,s.Z,s.W*.42f,s.D*.42f),h,.14f,.06f,stone.Lightened(.05f),Masonry);
        mesh.Box(s.X,h,s.Z,s.W-.1f,.012f,s.D-.1f,new("cdbb98"),Clay);Striped(s,.10f,h*.50f,Ablaq.Lerp(stone,.35f),.14f);
        for(int side=0;side<4;side++)
        {
            float len=side<2?s.W:s.D;int n=Math.Max(2,(int)(len/.62f));
            for(int k=0;k<n;k++){float u=((k+.5f)/n-.5f)*len*.95f;Panel(s,side,u,h*.14f,len/n*.50f,h*.70f,.010f,stone.Darkened(.13f),Masonry);Pane(s,side,u,h*.18f,len/n*.30f,h*.24f,.026f,1,stone);Ogive(s,side,u,h*.56f,len/n*.28f,h*.22f,Night,.026f);}
            Ledge(s,side,0,h-.08f,len+.12f,.08f,.07f,stone.Lightened(.09f),Masonry);Crest(s,side,h,.17f,stone.Lightened(.05f));
        }
        Pishtaq(s.X-q*s.W*.28f,d/2+.05f,1.05f,h+.32f,.5f,stone.Lightened(.04f));
        DomedCube(q*(w/2-cube/2),d/2-cube/2,cube,h+.25f,stone.Lightened(.03f),carving,true);
        MamlukMinaret(new(s.X-q*(s.W/2-.55f),h*.55f,-d/2+.55f),minaret,Mathf.Clamp(minaret*.062f,.24f,.42f),stone.Lightened(.04f),twin,tile);
        Stamp(mask,new(x,z),Max(w,d)*.95f,2);
    }
    // Southern gate of the Fatimid city, crowned by the two minarets of the mosque behind it.
    private void Zuweila(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);var stone=Mamluk.Lightened(.02f);const float h=2.3f;
        foreach(int q in new[]{-1,1})
        {
            mesh.Box(q*1.12f,-1.2f,-.15f,1.30f,1.2f+h,1.9f,stone,Masonry);mesh.Lathe(new(q*1.12f,-1.2f,.80f),stone,Masonry,24,new(.70f,0),new(.66f,1.2f+h),new(.72f,1.24f+h),new(.72f,1.38f+h),new(.01f,1.39f+h));
            for(int k=0;k<7;k++){float a=PI*(k+.5f)/7;mesh.Box(q*1.12f+Cos(a)*.62f,h+.18f,.80f+Sin(a)*.62f,.15f,.20f,.15f,stone.Lightened(.05f),Masonry);}
            for(int k=0;k<3;k++){float a=PI*(k+1)/4;var v=new Vector3(q*1.12f+Cos(a)*.68f,0,.80f+Sin(a)*.68f);mesh.Beam(v+Vector3.Up*1.2f,v+Vector3.Up*1.62f,.07f,Night);}
            MamlukMinaret(new(q*1.12f,h*.72f,.62f),5.0f,.30f,stone.Lightened(.05f));
        }
        mesh.Box(0,1.30f,.05f,1.1f,h-1.30f,1.5f,stone,Masonry);var g=new Shell(0,.05f,1.1f,1.5f);
        foreach(int side in new[]{0,1}){Arch(g,side,0,.0f,.92f,1.46f,new("1e1813"),.02f,stone.Lightened(.12f));Course(g,h-.10f,.07f,.05f,stone.Lightened(.08f),Masonry);Crest(g,side,h,.17f,stone.Lightened(.05f));}
        Stamp(mask,new(x,z),3.2f,2);
    }
    private void NorthGate(float x,float z,float yaw,bool round)
    {
        mesh.At(Surface(x,z),yaw);var stone=Mamluk.Darkened(.04f);const float h=2.2f;
        foreach(int q in new[]{-1,1})
        {
            if(round)mesh.Lathe(new(q*1.02f,-1.2f,.35f),stone,Masonry,24,new(.74f,0),new(.70f,1.2f+h),new(.76f,1.24f+h),new(.76f,1.36f+h),new(.01f,1.37f+h));
            else{var t=new Shell(q*1.06f,.25f,1.22f,1.5f);mesh.Box(t.X,-1.2f,t.Z,t.W,1.2f+h,t.D,stone,Masonry);Course(t,h*.62f,.07f,.04f,stone.Lightened(.1f),Masonry);Course(t,h,.08f,.05f,stone.Lightened(.1f),Masonry);mesh.Dome(new(t.X,h*.40f,t.Z+t.D/2-.02f),.20f,.20f,stone.Lightened(.10f),Masonry,12,3);}
            for(int k=0;k<8;k++){float a=Tau*k/8;mesh.Box(q*1.04f+Cos(a)*(round?.64f:.50f),h+.12f,.32f+Sin(a)*.62f,.17f,.24f,.17f,stone.Lightened(.04f),Masonry);}
        }
        mesh.Box(0,1.28f,.05f,1.0f,h-1.28f,1.2f,stone,Masonry);var g=new Shell(0,.05f,1.0f,1.2f);foreach(int side in new[]{0,1}){Arch(g,side,0,0,.80f,1.38f,new("1e1813"),.02f,stone.Lightened(.12f));Crest(g,side,h,.17f,stone);}
        Stamp(mask,new(x,z),3,2);
    }
    // Stone inn for wholesale trade: vaulted stores round a court, tenements with oriels above.
    private void Wakala(float x,float z,float yaw,float w,float d)
    {
        mesh.At(Surface(x,z),yaw);const float t=1.10f;float low=.92f,h=low+1.24f;var stone=Pick(Muqattam,.05f);var lime=Pick(NilePlaster,.05f);var timber=Pick(Turned,.06f);
        Shell[] wings=[new(0,d/2-t/2,w,t),new(0,-d/2+t/2,w,t),new(w/2-t/2,0,t,d-2*t),new(-w/2+t/2,0,t,d-2*t)];mesh.Box(0,-.5f,0,w-2*t,.56f,d-2*t,new("bfb090"),Paving);
        for(int i=0;i<4;i++)
        {
            var s=wings[i];int inner=i==0?1:i==1?0:i==2?3:2;float full=i<2?w:s.D,len=i<2?w-2*t:s.D;mesh.Box(s.X,-1,s.Z,s.W,1+low,s.D,stone,Masonry);mesh.Box(s.X,low,s.Z,s.W,h-low,s.D,lime,Plaster);
            int n=Math.Max(2,(int)(len/.60f));for(int k=0;k<n;k++){float u=((k+.5f)/n-.5f)*len;Ogive(s,inner,u,.05f,len/n*.66f,.70f,Shade,.02f,stone.Lightened(.1f));for(int f=0;f<2;f++)Pane(s,inner,u,low+.14f+f*.60f,.17f,.32f,.02f,1,timber);}
            int m=Math.Max(3,(int)(full/.66f));
            for(int k=0;k<m;k++)
            {
                float u=((k+.5f)/m-.5f)*full*.96f;if(i!=0||Abs(u)>.6f)Pane(s,i,u,.40f,.18f,.22f,.02f,1,stone);
                if(k%2==0)Mashrabiya(s,i,u,low+.12f,full/m*.80f,1.0f,.20f,timber);else for(int f=0;f<2;f++)Pane(s,i,u,low+.16f+f*.58f,.18f,.32f,.02f,1,timber);
            }
            Ledge(s,i,0,low-.02f,full+.04f,.05f,.04f,stone.Lightened(.06f),Masonry);Terrace(s,h,lime,Plaster,new Color("bfa882").Darkened(R(0,.08f)),.18f);
        }
        for(int k=0;k<3;k++)Malqaf(R(-.4f,.4f)*w,(k%2==0?1:-1)*(d/2-t*.5f),h,.44f,lime);
        Pishtaq(0,d/2+.02f,1.25f,1.65f,.30f,stone.Lightened(.05f));for(int k=0;k<10;k++)Cargo(R(-.42f,.42f)*(w-2*t),.06f,R(-.42f,.42f)*(d-2*t));
        Stamp(mask,new(x,z),Max(w,d)*.85f,2);
    }
    // Sinan Pasha's mosque at the river port: one broad dome, a domed arcade round three sides, a pencil minaret.
    private void Bulaq(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);const float w=3.0f,h=1.9f,b=.86f;var stone=Nilotic;var s=new Shell(0,-.35f,w,w);
        mesh.Box(0,-1.2f,0,w+2*b+.3f,1.24f,w+b+.9f,stone.Darkened(.1f),Masonry);mesh.Box(0,0,s.Z,w,h,w,stone,Masonry);Course(s,h-.08f,.09f,.07f,Marble,Masonry);
        for(int side=1;side<4;side++)foreach(int q in new[]{-1,0,1}){Ogive(s,side,q*.9f,1.05f,.34f,.60f,Night,.02f,Marble);if(side==1)Window(s,side,q*.9f,.22f,.28f,.46f,Marble);}
        void Bay(float u,float v){mesh.Dome(new(u,.98f,v),.38f,.32f,WeatheredLead,Lead,14,5);foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})mesh.Beam(new(u+i*b*.47f,0,v+j*b*.47f),new(u+i*b*.47f,.86f,v+j*b*.47f),.085f,Marble);mesh.Box(u,.84f,v,b,.14f,b,stone,Masonry);}
        for(int k=0;k<4;k++)foreach(int q in new[]{-1,1})Bay(q*(w/2+b/2),s.Z-w/2+b*(k+.5f)*.99f);for(int k=0;k<5;k++)Bay((k-2)*b*1.08f,s.Z+w/2+b/2);
        DrumDome(new(0,h,s.Z),1.36f,.42f,1.02f,16,stone,.5f,40);for(int k=0;k<8;k++){float a=Tau*(k+.5f)/8;Cupola(1.44f*Cos(a),h,s.Z+1.44f*Sin(a),.13f,WeatheredLead);}
        Minare(new(w/2+.2f,0,s.Z-w/2+.2f),4.6f,.19f,1,stone.Lightened(.05f));Stamp(mask,new(x,z),4.6f,2);
    }

    // On the ridge: the sultan's mosque with its green dome, the hall of columns, the striped palace and the pasha's houses.
    private void CitadelMosque(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);var stone=Mamluk;var green=new Color("4f8a68");const float w=4.4f,d=4.2f;Riwaq(w,d,1.35f,1.5f,.72f,stone,Masonry,.52f);
        mesh.Box(0,1.35f,-d/2+.78f,1.35f,.34f,1.35f,stone,Masonry);StoneDome(new(0,1.68f,-d/2+.78f),.64f,stone,1,.40f,green,Faience);
        MamlukMinaret(new(-w/2+.35f,.4f,d/2-.3f),4.4f,.28f,stone.Lightened(.05f),false,green);MamlukMinaret(new(w/2-.35f,.4f,-d/2+.35f),4.9f,.30f,stone.Lightened(.05f),false,green);Stamp(mask,new(x,z),4.4f,2);
    }
    private void GreatIwan(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);var stone=Mamluk.Lightened(.04f);const float w=3.0f;mesh.Box(0,-1,0,w+.3f,1.08f,w+.3f,stone.Darkened(.1f),Masonry);
        for(int i=0;i<4;i++)for(int j=0;j<4;j++)if(i is 0 or 3||j is 0 or 3)mesh.Lathe(new((i/3f-.5f)*w*.90f,.08f,(j/3f-.5f)*w*.90f),new("9c6a58"),Masonry,10,new(.13f,0),new(.11f,1.5f),new(.17f,1.62f));
        for(int side=0;side<4;side++){var s=new Shell(0,0,w,w);var o=On(s,side,0,1.70f,-.16f);mesh.Box(o.X,1.68f,o.Z,side<2?w:.32f,.62f,side<2?.32f:w,stone,Masonry);for(int k=-1;k<=1;k++)Ogive(s,side,k*w*.30f,1.72f,w*.22f,.44f,Night,.02f,stone.Lightened(.1f));Crest(s,side,2.30f,.17f,stone.Lightened(.06f));}
        mesh.Box(0,2.26f,0,w-.3f,.05f,w-.3f,new("cdbb98"),Clay);StoneDome(new(0,2.30f,0),1.02f,stone,1,.38f,new("4f8a68"),Faience);Stamp(mask,new(x,z),3,2);
    }
    private void StripedPalace(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);var pale=new Color("d9cbae");var dark=new Color("6a5a4c");
        foreach(var (u,v,w,d,h) in new[]{(0f,0f,3.0f,1.8f,2.5f),(-1.9f,.3f,1.5f,2.4f,1.7f),(1.8f,.2f,1.3f,2.0f,2.0f)})
        {
            var s=new Shell(u,v,w,d);mesh.Box(u,-1.4f,v,w,1.4f+h,d,pale,Masonry);Striped(s,.0f,h-.1f,dark,.16f);int n=Math.Max(2,(int)(w/.7f));for(int side=0;side<4;side++)for(int k=0;k<n;k++){float len=side<2?w:d,t=((k+.5f)/n-.5f)*len*.9f;Mashrabiya(s,side,t,h*.52f,Min(.6f,len/n*.7f),h*.30f,.16f,Turned[0]);Ogive(s,side,t,.15f,.24f,h*.28f,Night,.02f);}
            Course(s,h-.06f,.07f,.07f,pale,Masonry);Terrace(s,h,pale,Plaster,new("c3ad86"),.16f,true);
        }
        Malqaf(-.6f,-.2f,2.5f,.7f,pale);mesh.Dome(new(.7f,2.5f,0),.42f,.38f,new("4f8a68"),Faience,18,6);Stamp(mask,new(x,z),3.4f,2);
    }
    private void SuleymanPasha(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);var stone=Nilotic;var green=new Color("5a8d70");const float w=2.2f;var s=new Shell(0,0,w,w);mesh.Box(0,-1,0,w,2.2f,w,stone,Masonry);for(int side=0;side<4;side++)foreach(int q in new[]{-1,1}){Window(s,side,q*w*.26f,.2f,.2f,.36f,Marble);Ogive(s,side,q*w*.26f,.78f,.18f,.30f,Night,.02f,Marble);}
        Course(s,1.14f,.07f,.06f,Marble,Masonry);StoneDome(new(0,1.2f,0),.70f,stone,0,.30f,green,Faience);foreach(var (u,v) in new[]{(0f,-1f),(-1f,0f),(1f,0f)})mesh.Dome(new(u*.62f,1.2f,v*.62f),.46f,.40f,green,Faience,18,6);
        for(int k=0;k<5;k++)foreach(int q in new[]{-1,1}){mesh.Box(q*1.45f,0,w/2+.2f+k*.5f,.5f,.7f,.5f,stone,Masonry);mesh.Dome(new(q*1.45f,.70f,w/2+.2f+k*.5f),.22f,.18f,green,Faience,10,4);}
        Minare(new(w/2+.15f,0,-w/2+.2f),4.0f,.15f,2,stone.Lightened(.06f));Stamp(mask,new(x,z),3,2);
    }

    // Faced once with white stone, long since quarried for the city; the second keeps a cap of it. Four times their true size.
    private void Pyramid(float x,float z,float yaw,float half,float h,bool cap)
    {
        float y=0;foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})y+=Surface(x+i*half*.9f,z+j*half*.9f).Y/4;
        mesh.At(new(x,y,z),yaw);mesh.Box(0,-5,0,2*half,5.05f,2*half,Dust.Darkened(.08f),Rubble);int n=(int)(half*4.4f);
        for(int i=0;i<n;i++)
        {
            float t=i/(float)n,a=half*(1-t)+.02f;bool smooth=cap&&t>.74f;var tone=(smooth?new Color("dfd2b4"):Dust).Darkened(R(0,.16f));
            if(smooth){var top=new Vector3(0,h,0);float b=h*t,r=a*1.04f;Vector3[] c=[new(-r,b,r),new(r,b,r),new(r,b,-r),new(-r,b,-r)];for(int k=0;k<4;k++)mesh.Face(c[k],c[(k+1)%4],top,top,tone.Darkened(.05f*(k%2)),Rubble);mesh.Face(c[3],c[2],c[1],c[0],tone.Darkened(.4f),Rubble);break;}
            mesh.Box(R(-.05f,.05f),h*t,R(-.05f,.05f),2*a,h/n+.02f,2*a,tone,Masonry);
            // Quarried blocks lie loose along the edges of the courses.
            for(int k=0;k<(int)(a*2.6f);k++){float u=R(-a,a),v=a+.02f;int q=random.Next(4);var o=q==0?new Vector3(u,0,v):q==1?new(u,0,-v):q==2?new(v,0,u):new(-v,0,u);mesh.Box(o.X,h*t,o.Z,R(.10f,.26f),h/n*R(.35f,.80f),R(.10f,.26f),tone.Darkened(R(.02f,.16f)),Rubble);}
        }
    }
    private void Sphinx(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);var s=Dust.Darkened(.06f);mesh.Box(0,-.5f,-1.4f,1.3f,1.7f,3.4f,s,Rock);mesh.Box(0,-.5f,.9f,1.5f,1.0f,1.6f,s,Rock);
        mesh.Lathe(new(0,1.0f,.35f),s.Lightened(.05f),Rock,14,new(.62f,0),new(.70f,.35f),new(.74f,.70f),new(.52f,1.05f),new(.01f,1.16f));mesh.Box(0,1.15f,.88f,.52f,.66f,.30f,s.Lightened(.09f),Masonry);
    }
    // Water-raising wheel turned by an ox, on the bank of the river.
    private void Sakia(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);var clay=Pick(MudBrick);mesh.Lathe(new(0,-.6f,0),clay,Clay,14,new(1.0f,0),new(.95f,.78f),new(.01f,.79f));
        for(int i=0;i<10;i++){float a=Tau*i/10,b=Tau*(i+1)/10;Vector3 V(float t)=>new(.55f*Cos(t),.62f+.02f,.55f*Sin(t));mesh.Beam(V(a),V(b),.05f,Wood);if(i%2==0)mesh.Beam(new(0,.64f,0),V(a),.035f,Wood);Vector3 W(float t)=>new(1.02f,.35f+.52f*Sin(t),.52f*Cos(t));mesh.Beam(W(a),W(b),.05f,Wood);mesh.Beam(new(1.02f,.35f,0),W(a),.03f,Wood);mesh.Box(W(a).X+.06f,W(a).Y-.05f,W(a).Z,.09f,.10f,.09f,new("a5633f"));}
        foreach(int q in new[]{-1,1})mesh.Box(q*.92f,-.1f,0,.12f,1.2f,.16f,clay,Clay);mesh.Beam(new(-.92f,1.06f,0),new(.92f,1.06f,0),.08f,Wood);mesh.Beam(new(0,.1f,0),new(0,1.06f,0),.07f,Wood);
        Stamp(mask,new(x,z),1.6f,2);
    }
    private void Nilometer(float x,float z)
    {
        mesh.At(Surface(x,z));var s=new Shell(0,0,1.7f,1.7f);mesh.Box(0,-1.2f,0,1.7f,2.1f,1.7f,Nilotic,Masonry);for(int side=0;side<4;side++)foreach(int q in new[]{-1,1})Ogive(s,side,q*.42f,.15f,.36f,.60f,Shade,.02f,Marble);Course(s,.86f,.07f,.07f,Marble,Masonry);
        mesh.Lathe(new(0,.92f,0),Nilotic,Masonry,8,new(.62f,0),new(.60f,.34f));mesh.Lathe(new(0,1.24f,0),WeatheredLead,Lead,16,new(.74f,0),new(.40f,.70f),new(.01f,1.45f));Finial(new(0,2.6f,0),.34f,true);Stamp(mask,new(x,z),2,2);
    }
}
