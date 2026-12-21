using Godot;
using Sim.Core;
using static System.MathF;
using static Victoria.CityMesh;

namespace Victoria;

internal sealed partial class Port
{
    private readonly CityMesh mesh = new(), leaves = new();
    private readonly Random random = new(1600); // Cosmetic placement never advances the simulation RNG.
    private float R(float a=0,float b=1) => a+(b-a)*random.NextSingle();
    private static readonly Color Wood=new("603a25"), Dark=new("372422"), Stone=new("decec0"), White=Colors.White;
    private static readonly Color[] Tints=[new("fffdf6"),new("e0e3e6"),new("f4e8cb"),new("cc927c"),new("efc691"),new("adbfbc")];

    // The gulf shader uses the same shoreline for depth, foam and light falloff.
    public static float Shore(float x)
    {
        x=Mathf.Clamp(x,-96,96);
        float cape=Mathf.SmoothStep(18,39,Abs(x));
        return 12+3*Sin(x*.115f)+.004f*x*x+.58f*Sin(.51f*x)+.23f*Cos(1.2f*x)
            +cape*(7+1.8f*Sin(.45f*x)+1.2f*Cos(.78f*x)+.37f*Sin(2*x));
    }
    public static float Height(float x,float z)
    {
        float inland=Shore(x)-z;
        if(inland<0) return Max(-4,inland*.55f);
        z=Max(-108,z);
        var slope=Max(0,-z-7)*.15f;
        var hill=Exp(-((x-27)*(x-27)+(z+28)*(z+28))*.004f);
        var bumps=(Sin(.17f*x+.1f*z)+Cos(.26f*z-.1f*x)+.4f*Sin(.49f*x-.41f*z));
        float headland=Mathf.SmoothStep(26,44,Abs(x))*Mathf.SmoothStep(8,21,z);
        float cliff=headland*(2.2f+1.15f*Sin(x*.37f)+.64f*Cos(z*.61f)+.2f*Sin(x*1.67f+z));
        float rim=Mathf.SmoothStep(39,66,Max(Abs(x)-5,-z));
        if(rim>0 && inland>0)
            slope+=rim*RangeHeight(x,z)*.86f*Mathf.SmoothStep(1.55f,9,Abs(x-Stream(z)));
        return Min(inland*(.56f+headland*.56f), cliff+.7f+.028f*inland+slope+hill*6.5f+bumps*(.12f+.021f*slope)+Max(0,-z-45)*(.25f+.13f*Sin(x*.13f)));
    }

    public static Vector3 Ground(float x,float z) => new(x,Height(x,z),z);
    private void Roof(float w,float d,float y)
    {
        var tint=RoofPalette[random.Next(RoofPalette.Length)].Darkened(R(0,.12f));
        var a=new Vector3(-w/2,y,d/2);
        var b=new Vector3(w/2,y,d/2);
        var c=new Vector3(w/2,y,-d/2);
        var e=new Vector3(-w/2,y,-d/2);
        var ridge=new Vector3(Max(.06f,(w-d*R(.26f,.89f))/2),y+d*R(.19f,.30f),0);
        var left=new Vector3(-ridge.X,ridge.Y,0);
        mesh.Face(a,b,ridge,left,tint,Tile);
        mesh.Face(b,c,ridge,ridge,tint,Tile);
        mesh.Face(c,e,left,ridge,tint,Tile);
        mesh.Face(e,a,left,left,tint,Tile);
        mesh.Box(0,y-.085f,0,w,.086f,d,Dark);
        mesh.Beam(left,ridge,.07f,new("9a5539"));
        foreach(var corner in new[]{a,b,c,e}) mesh.Beam(corner,corner.X>0?ridge:left,.045f,new("945038"));
    }

    private void House(float x,float z,float yaw,float w,float d,bool tall,bool store=false)
    {
        mesh.At(Surface(x,z),yaw);
        var h=store?R(1.73f,2.12f):tall?R(1.59f,2.03f):R(.96f,1.24f);
        var tint=Tints[random.Next(Tints.Length)].Darkened(R(.0f,.08f));
        bool timber=tall && !store && Sin(x*37.8f+z*8.2f)>.15f;
        mesh.Box(0,-.68f,0,w,.98f,d,Stone,Masonry);
        mesh.Box(0,.28f,0,w,h-.28f,d,tint,store?Masonry:Plaster);
        if(tall && !store)
        {
            mesh.Box(0,.9f,0,w+.11f,h-.9f,d+.014f,tint,Plaster);
            mesh.Box(0,h-.14f,0,w+.17f,.058f,d+.135f,Stone);
            foreach(float sign in new[]{-1f,1f})
            {
                mesh.Box(sign*w*.325f,.4f,d*.5f,.22f,.316f,.032f,Dark);
                mesh.Box(sign*w*.325f,.44f,d*.5f+.02f,.158f,.225f,.015f,Wood,sign<0?Lamp:0);
            }
        }
        mesh.Box(0,.23f,0,w+.04f,.075f,d+.04f,Wood);
        if(tall) mesh.Box(0,.88f,0,w+.07f,.082f,d+.07f,Wood);
        if(timber)
        {
            mesh.Box(0,h-.08f,0,w+.18f,.06f,d+.12f,Wood);
            mesh.Box(0,h-.68f,0,w+.14f,.048f,d+.11f,Wood);
            for(int j=-1;j<2;j+=2)
            {
                mesh.Box(j*w*.125f,.91f,d/2,.038f,h-.95f,.072f,Dark);
                mesh.Box(j*w*.125f,.91f,-d/2,.038f,h-.95f,.072f,Dark);
            }
        }
        foreach(int sign in new[]{-1,1})
        {
            foreach(int side in new[]{-1,1}) mesh.Box(sign*(w/2-.025f),.24f,side*(d/2-.025f),.085f,h-.24f,.085f,Wood);
            var step=w/(store?6:4);
            for(int i=-1;i<=1;i++)
            {
                var pane=R()<.62f?Lamp:0;
                float y=h-.64f;
                if((!tall || store) && i==0) continue;
                Window(i*step,y,sign*(d/2+.009f),.32f,.408f,pane==Lamp);
            }
            for(int i=-1;i<=1;i+=2) mesh.Box(sign*(w/2+(tall?.056f:0)),h-.64f,i*d*.21f,.04f,.39f,.24f,Dark,tall&&sign==i?Lamp:0);
        }
        mesh.Box(0,-.14f,d/2,store?1.14f:.43f,store?1.21f:.88f,.085f,Dark);
        Entry(0,d/2+.071f,store?1:.374f,store?1.03f:.73f,Wood);
        if(tall && !store && R()<.63f)
        {
            Bay(w,d,h,tint);
        }
        if(!store && tall && w>1.7f && R()<.48f)
        {
            // Projecting upper storey, facing the alley.
            mesh.Box(0,.94f,-d/2-.14f,w*.69f,h-.94f,.36f,tint,Plaster);
            mesh.Box(0,.88f,-d/2-.14f,w*.73f,.09f,.4f,Dark);
            mesh.Box(0,h-.12f,-d/2-.17f,w*.78f,.14f,.53f,Wood);
            for(int j=-1;j<=1;j++)
                mesh.Box(j*w*.22f,h-.56f,-d/2-.33f,.24f,.36f,.044f,Dark,j==0?Lamp:0);
        }
        if(store)
        {
            for(int i=-1;i<=1;i+=2)
            {
                mesh.Box(i*.97f,.29f,d/2,.29f,.53f,.076f,Dark);
                mesh.Box(i*.97f,.34f,d/2+.05f,.19f,.41f,.064f,Wood,Lamp);
                mesh.Box(i*.66f,-.13f,d/2+.07f,.16f,1.28f,.17f,Stone,Masonry);
                mesh.Box(i*.41f,.09f,d/2+.08f,.056f,.88f,.042f,Dark);
            }
            mesh.Box(0,1.09f,d/2+.075f,1.52f,.14f,.21f,Stone,Masonry);
            for(int i=-1;i<=1;i++)mesh.Box(0,.12f+i*.34f+.31f,d/2+.089f,1,.051f,.028f,Dark);
        }
        Shopfront(x,z,w,d,h,false,store);
        if(store){
            // Keep subsequent procedural placement independent of the new roof profile.
            random.Next(RoofPalette.Length);R();R();R();
            Warehouse(w,d,h,Sin(x*1.37f+z),tint);
        }
        else Roof(w+.26f,d+.27f,h);
        if(!store && R()<.74f)
        {
            mesh.Box(.28f*w,h,.1f,w*.09f,.76f,.17f,Stone,Masonry);
            if(fires.Count<16 && Cos(x*2+z)>.28f)
                fires.Add(Surface(x,z)+new Vector3(.28f*w,h+.82f,.1f).Rotated(Vector3.Up,yaw));
            mesh.Box(.28f*w,h+.76f,.1f,w*.12f,.055f,.23f,Dark);
        }
    }

    private void Mosque(float x,float z)
    {
        mesh.At(Surface(x,z),-.22f);
        var lead=new Color("637676");
        mesh.Box(0,-.9f,.5f,6,1.18f,6,Stone,Masonry);
        mesh.Box(0,.27f,0,4.5f,2.85f,4.5f,White,Masonry);
        mesh.Box(0,3,0,4.75f,.17f,4.75f,Stone);
        mesh.Box(0,2.94f,0,4.72f,.07f,4.72f,Wood);
        mesh.Ring(new(0,3.17f,0),2.24f,2.24f,.44f,White,16,Masonry);
        mesh.Dome(new(0,3.61f,0),2.24f,1.82f,lead);
        for(int j=0;j<16;j++)
        {
            Vector3 Rib(float t) => new(2.25f*Cos(t)*Cos(j*PI/8),3.61f+1.84f*Sin(t),2.25f*Cos(t)*Sin(j*PI/8));
            for(int k=0;k<9;k++)mesh.Beam(Rib(k*PI/18),Rib((k+1)*PI/18),.038f,new("53545a"));
        }
        mesh.Ring(new(0,5.39f,0),.11f,0,.65f,Colors.Gold);
        for(int i=0;i<16;i++)
        {
            float a=Tau*i/16;
            var v=new Vector3(Cos(a),0,Sin(a));
            mesh.Beam(v*2.27f+Vector3.Up*3.23f,v*2.27f+Vector3.Up*3.48f,.144f,Dark);
        }
        for(int i=-2;i<=2;i++)
        {
            mesh.Box(i*.84f,1,2.248f,.34f,1,.05f,Dark);
            Window(i*.84f,2.31f,2.263f,.283f,.362f,false,true);
            mesh.Box(i*.84f,2.38f,-2.248f,.25f,.39f,.05f,Dark);
            mesh.Box(i*.84f,1,-2.248f,.34f,1,.05f,Dark);
            mesh.Box(i*.84f,1.09f,-2.283f,.22f,.82f,.03f,Wood,Lamp);
            mesh.Box(i*.84f,1.09f,2.283f,.22f,.82f,.03f,Wood,Lamp);
            foreach(int side in new[]{-1,1})mesh.Box(side*2.25f,1.2f,i*.84f,.05f,1,.34f,Dark);
            mesh.Ring(new(i*1.13f,.27f,3.3f),.12f,.1f,1.94f,White,10,Masonry);
            mesh.Dome(new(i*1.13f,2.28f,2.87f),.55f,.47f,lead);
        }
        for(int i=-2;i<2;i++)
        {
            float center=(i+.5f)*1.13f;
            for(int k=0;k<10;k++)
            {
                float a=k*PI/10,b=(k+1)*PI/10;
                Vector3 Arch(float t)=>new(center+.51f*Cos(t),1.64f+.48f*Sin(t),3.39f);
                var p=Arch(a);var q=Arch(b);
                mesh.Face(p,new(p.X,2.18f,p.Z),new(q.X,2.18f,q.Z),q,Stone,Masonry);
            }
        }
        mesh.Box(0,2.1f,2.85f,5.7f,.22f,1.4f,Stone,Masonry);
        var basePoint=new Vector3(2.69f,0,1.5f);
        void Spire(float y,float a,float b,float h,Color col,int layer=0) =>
            mesh.Ring(basePoint+Vector3.Up*y,a,b,h,col,16,layer);
        Spire(0,.53f,.41f,2,White,Masonry);
        Spire(2,.4f,.29f,4.46f,White,Plaster);
        Spire(6.45f,.31f,.61f,.41f,White,Masonry);
        Spire(6.86f,.61f,.61f,.32f,Stone,Masonry);
        Spire(7.18f,.6f,.24f,.02f,Stone);
        Spire(7.2f,.25f,.25f,1.18f,White,Plaster);
        Spire(8.38f,.36f,.03f,1.82f,lead);
        Spire(10.2f,.065f,0,.42f,Colors.Gold);
    }

    private void Fortress()
    {
        for(int i=0;i<12;i++)
        {
            float t=Tau*i/12;
            var p=Ground(27+8*Cos(t),-28+5*Sin(t));
            var q=Ground(27+8*Cos(t+PI/6),-28+5*Sin(t+PI/6));
            float w=p.DistanceTo(q);
            mesh.At((p+q)*.5f,Atan2(p.Z-q.Z,q.X-p.X));
            mesh.Box(0,-2,0,w,4.6f,.68f,Stone,Masonry);
            for(float j=-w/2;j<w/2;j+=.65f)mesh.Box(j,2.57f,0,.36f,.41f,.68f,Stone,Masonry);
            if(i%2!=0)continue;
            mesh.At(p,t);
            mesh.Box(0,-1.5f,0,2.1f,5.36f,2.1f,White,Masonry);
            mesh.Box(0,3.77f,0,2.26f,.23f,2.26f,Stone,Masonry);
            for(int j=-1;j<=1;j++)foreach(var s in new[]{-1,1})
            {
                mesh.Box(j*.9f,4,s*.92f,.45f,.41f,.4f,White,Masonry);
                mesh.Box(s*.92f,4,j*.9f,.4f,.41f,.45f,White,Masonry);
                mesh.Box(j*.61f,2.3f,s*1.05f,.12f,.63f,.05f,Dark);
            }
        }
    }

    private void Tree(float x,float z,float scale)
    {
        canopies.Add((new(x,z),scale));
        mesh.At(Surface(x,z),R(0,Tau));
        mesh.Box(0,-.18f,0,.13f,1.43f*scale,.13f,Wood);
        if(Sin(x*3.1f+z)>.05f)
            for(int i=0;i<5;i++){
                float u=Cos(i*2.4f)*.48f,v=Sin(i*2.4f)*.48f;
                mesh.Ring(new(u,-.14f,v),.29f,.12f,.34f+.18f*Abs(u),i%2==0?new("627c35"):new("87943e"),6);
            }
        bool cypress=R()<.26f;
        int cell=cypress?3:random.Next(3);
        var tint=White.Darkened(R(.03f,.24f))*new Color(.78f+.31f*Noise(x*.35f,z*.38f),1,.78f+.22f*Noise(z*.4f,x*.5f));
        leaves.At(Surface(x,z),R(0,Tau));
        for(int j=0;j<9;j++)
        {
            var dir=Vector3.Right.Rotated(Vector3.Up,j*2.4f);
            float height=cypress?1.16f+j*.285f:1.26f+R(-.32f,.69f);
            float spread=cell==0?.69f:cell==1?.44f:.58f;
            if(!cypress)height+=cell==1?.33f:cell==2?-.18f:0f;
            var center=(dir*(cypress?.04f:spread)+Vector3.Up*height)*scale;
            var radius=(cypress?.56f-.041f*j:R(.77f,1.16f))*scale;
            var side=dir.Rotated(Vector3.Up,PI/2)*radius+Vector3.Up*R(-.15f,.15f);
            var up=(Vector3.Up*(cypress?1.1f:.77f)+dir*(cypress?.09f:.47f))*scale;
            var shade=tint.Darkened(.31f*(1-Mathf.SmoothStep(.86f,2.18f,height)));
            leaves.Branch(center,side,up,cell,shade);
            if(j%2==0 && !cypress)leaves.Branch(center,side,dir*radius+Vector3.Up*.37f*scale,cell,shade);
            if(!cypress && j%2==0)mesh.Beam(Vector3.Up*.72f*scale,center,.086f,Wood);
        }
    }

    private void Wharf(float x, float len,float? start=null,float yaw=0)
    {
        mesh.At(new(x,.734f,start ?? Shore(x)-1.25f),yaw);
        float width=R(1.18f,1.84f);
        var startPoint=new Vector3(x,.74f,start ?? Shore(x)-1.25f);
        var forward=Vector3.Back.Rotated(Vector3.Up,yaw);
        if(len>2.1f)lanes.Add((startPoint+forward*.45f,startPoint+forward*(len-.65f),true));
        Landing(width,len);
        pools.Add((startPoint+forward*(len-.45f)+Vector3.Up*1.14f+Vector3.Left.Rotated(Vector3.Up,yaw)*width*.46f,2.68f));
        Pennant(width*.44f,.29f,len-1);
        mesh.Box(-width*.46f,.1f,len-.45f,.074f,1.08f,.074f,Dark);
        mesh.Box(-width*.46f,1.04f,len-.45f,.19f,.22f,.19f,Wood,Lamp);
        mesh.Box(-width*.46f,1.27f,len-.45f,.25f,.056f,.25f,Dark);
        for(float z=0;z<len;z+=.19f) mesh.Box(0,-.15f,z,width,.15f,.18f,new Color("946741").Darkened(R(0,.28f)),29);
        for(float z=0;z<len;z+=1.55f)
        foreach(int side in new[]{-1,1})
        {
            mesh.Ring(new(side*width*.46f,-1,z),.104f,.09f,1.36f,Wood,10);
            mesh.Box(side*width*.46f,.27f,z,.17f,.052f,.17f,Stone);
            if(R()<.42f)Cargo(side*width*.23f,z,R(.31f,.56f));
        }
    }

    public static MeshInstance3D Vessel(Node parent,Material material)
    {
        var m=new CityMesh();
        var oak=new Color("864c2b");
        // Strakes, rail, bowsprit and rigging give a readable silhouette from above.
        for(int i=0;i<14;i++)
        {
            Vector3 Rail(int j)=>new(.89f*Cos(j*Tau/14),.95f,-2.66f*Sin(j*Tau/14));
            m.Beam(Rail(i),Rail(i+1),.055f,oak);
            m.Beam(Rail(i),Rail(i)-Vector3.Up*.24f,.055f,Wood);
        }
        m.Beam(new(0,.68f,-1.69f),new(0,1.26f,-3.65f),.091f,oak);
        m.Beam(new(0,4.46f,0),new(0,1.26f,-3.65f),.022f,Dark);
        m.Ring(new(0,.44f,0),.82f,.848f,.051f,new("d9a658"),14,0,3);
        for(int side=-1;side<=1;side+=2)
        for(int i=0;i<3;i++)
            m.Beam(new(0,4.69f,0),new(side*.86f,.92f,(i-1)*.54f),.016f,Wood);
        m.Ring(new(0,-.19f,0),.5f,.9f,.79f,Wood,14,0,3);
        m.Ring(new(0,.6f,0),.91f,.92f,.12f,oak,14,0,3);
        m.Ring(new(0,.72f,0),.925f,0,.01f,new("b68752"),14,0,3);
        m.Box(0,.71f,1.48f,1.16f,.48f,1.08f,Wood);
        m.Box(0,1.19f,1.48f,1.26f,.09f,1.15f,oak);
        m.Box(0,.72f,0,.12f,4.72f,.12f,Dark);
        Vector3 a=new(-.22f,5.12f,1.67f),b=new(.34f,1.36f,-2.38f),c=new(-.38f,1.37f,1.84f);
        m.Beam(a,b,.088f,Wood);
        m.Beam(new(0,5.4f,0),new(0,.75f,-2.58f),.028f,Dark);
        m.Beam(new(0,5.4f,0),new(0,1.1f,2.29f),.028f,Dark);
        var canvas=new Color("e5d1ab");
        m.Face(new(.05f,4.09f,-.62f),new(.05f,1.38f,-3.45f),new(.48f,1.43f,-1.04f),new(.48f,1.43f,-1.04f),canvas,Plaster);
        Vector3 Sail(float f) => a.Lerp(c,f)+new Vector3(-.44f*Sin(f*PI),0,0);
        for(int i=0;i<10;i++)m.Face(Sail(i*.1f),Sail(i*.1f+.1f),b,b,canvas,Plaster);
        m.Face(new(0,5.4f,0),new(0,5.05f,0),new(.13f,5.18f,1.25f),new(.13f,5.18f,1.25f),new("aa291f"));
        return m.Finish(parent,material,"Yelkenli");
    }

    private void Inn()
    {
        House(-4,4,.01f,6.2f,2.42f,true);
        House(-8,5.25f,-PI/2,4.92f,1.88f,true);
        House(-.5f,5.6f,PI/2,3.42f,1.75f,true);
        mesh.At(Ground(-4,4));
        // A covered gallery frames the courtyard on three sides.
        for(int i=-3;i<=3;i++)
        {
            mesh.Box(i,-.39f,1.96f,.15f,1.46f,.15f,Stone,Masonry);
            mesh.Box(i,.88f,1.96f,.21f,.16f,.21f,Wood);
            mesh.Box(i,.97f,1.96f,.09f,.95f,.09f,Dark);
            mesh.Box(i,.98f,1.96f,.98f,.15f,.09f,Wood);
            mesh.Box(i,.12f,1.243f,.58f,.72f,.07f,Dark);
            mesh.Box(i,.62f,1.29f,.23f,.18f,.054f,Wood,Lamp);
        }
        mesh.Box(0,.91f,1.58f,6.62f,.095f,.96f,Wood);
        mesh.Box(0,1.31f,1.99f,6.32f,.075f,.09f,Dark);
        mesh.Face(new(-3.34f,1.65f,2.13f),new(3.34f,1.65f,2.13f),new(3.34f,2,1.03f),new(-3.34f,2,1.03f),Stone,Tile);
        mesh.Ring(new(0,-.32f,3.25f),.58f,.58f,.49f,Stone,12,Masonry);
        mesh.Ring(new(0,.17f,3.25f),.61f,.48f,.08f,White,12,Plaster);
        mesh.Ring(new(0,.21f,3.25f),.51f,0,.02f,new("417977"),12);
        Tree(-6.35f,7.1f,1.05f);
    }

    private void Market()
    {
        Color[] cloth=[new("9e4f32"),new("c69362"),new("ddc6a8"),new("8c795e")];
        for(int row=0;row<3;row++)
        for(int k=0;k<5;k++)
        {
            if(row==0 || k==2 && row==1)continue;
            float x=3.8f+k*2.05f+R(-.18f,.18f),z=5+row*2.46f+R(-.23f,.23f)+.52f*Sin(k*.94f)-.15f;
            mesh.At(Ground(x,z),R(-.25f,.25f));
            for(int i=0;i<4;i++)mesh.Box((i%2-.5f)*1.58f,-.2f,(i/2-.5f)*1.19f,.055f,1.35f,.055f,Wood);
            mesh.Box(0,0,.42f,1.48f,.4f,.48f,Wood);
            mesh.Box(.63f,.72f,.53f,.12f,.17f,.12f,Wood,Lamp);
            var tint=cloth[random.Next(cloth.Length)];
            for(int i=0;i<6;i++)
            {
                var a=new Vector3(-.9f+i*.3f,1.09f,.76f);
                var b=a+Vector3.Right*.3f;
                var h=new Vector3(0,.34f,-.79f);
                var back=Vector3.Forward*1.58f;
                var col=i%2==0?tint:tint.Lightened(.16f);
                mesh.Face(a,b,b+h,a+h,col);
                mesh.Face(a+h,b+h,b+back,a+back,col);
                mesh.Box(a.X+.15f,.9f,.76f,.3f,.19f,.02f,col);
                float fill=R(.08f,.23f);
                int kind=random.Next(3);
                Wares(a.X+.15f,.405f,.47f,i+kind+k*3,fill);
            }
        }
    }

    private void Bridge(float z, float yaw)
    {
        mesh.At(Ground(Stream(z),z),yaw);
        for(int i=0;i<16;i++)
        {
            float x=(i-8)*.24f;
            Vector3 Deck(float u,float side)=>new(u,.18f+.41f*Cos(u*.8f),side);
            mesh.Face(Deck(x,.99f),Deck(x+.24f,.99f),Deck(x+.24f,-.99f),Deck(x,-.99f),Stone.Darkened(.16f),Paving);
            foreach(int sign in new[]{-1,1})
            {
                var a=Deck(x,sign);var b=Deck(x+.24f,sign);
                var top=Vector3.Up*.27f;
                mesh.Face(a-Vector3.Up*.16f,b-Vector3.Up*.16f,b+top,a+top,Stone,Masonry);
                mesh.Beam(a+top,b+top,.108f,Stone.Darkened(.31f));
            }
        }
    }

    private static float Stream(float z) =>
        Mathf.Lerp(-19.4f+1.05f*Sin(z*.44f)+.31f*Cos(z*.87f)+Mathf.SmoothStep(26,44,-z)*7*Sin(.20f*z),-13.2f+.42f*Sin(z*.66f),Mathf.SmoothStep(-13,4,z));

    private void Waterfront()
    {
        // Keep the decorative shoreline independent from the city layout seed.
        var coast=new Random(1690);
        float Roll()=>coast.NextSingle();
        for(int i=0;i<980;i++)
        {
            float x=(27+Roll()*46)*(i%2==0?1:-1);
            float z=Shore(x)+Roll()*6-4;
            float w=.14f+Roll()*.79f;
            float h=w*(.51f+Roll()*.83f);
            mesh.At(Ground(x,z)-Vector3.Up*h*.28f,Roll()*Tau);
            var tint=Stone.Darkened(.15f+Roll()*.32f);
            mesh.Boulder(w,h*.73f,1.09f+.36f*Cos(z*3),x+z,tint);
        }
        // Stone revetment follows the waterline beneath the market and warehouses.
        for(float x=-9;x<24;x+=.5f)
        {
            var a=new Vector3(x,-.24f,Shore(x)+.09f);
            var b=new Vector3(x+.5f,-.24f,Shore(x+.5f)+.09f);
            var cap=Vector3.Up*.91f;
            var back=Vector3.Forward*1.41f;
            mesh.At(Vector3.Zero);
            mesh.Face(a,b,b+cap,a+cap,Stone.Darkened(.22f),Masonry);
            mesh.Face(a+cap,b+cap,b+cap+back,a+cap+back,Stone.Darkened(.09f),7);
            mesh.Beam(a+cap,b+cap,.08f,Stone.Darkened(.25f));
        }
    }

    private void Land()
    {
        for(int x=-200;x<200;x+=4)
        for(int z=-200;z<84;z+=4)
        {
            if(x>=-108 && x<108 && z>=-104 || z>Shore(x)+8)continue;
            mesh.TerrainCell(x,z,4);
        }
        for(int x=-115;x<115;x++)
        for(int z=-112;z<73;z++)
        {
            if(z>Shore(x)+3)continue;
            bool nearCoast=Abs(x)<60 && Abs(z-Shore(x))<5;
            if(!nearCoast)mesh.TerrainCell(x,z,1);
            else for(int i=0;i<3;i++)for(int j=0;j<3;j++)mesh.TerrainCell(x+i/3f,z+j/3f,1/3f);
        }
        for(float x=-72;x<72;x+=R(.12f,.65f))
        {
            var z=Shore(x)+R(-.55f,.9f);
            var s=R(.12f,.55f)*(1+2.3f*Mathf.SmoothStep(23,39,Abs(x)));
            mesh.At(new(x,-.12f,z),R(0,Tau));
            float rise=s*(.36f+.21f*Cos(x*7.2f));
            float stretch=1.12f+.48f*Sin(x*4.17f);
            Color rock=Stone.Darkened(.18f+.13f*Sin(2.54f*x));
            mesh.Boulder(s,rise,stretch,x*4.83f,rock);
            if(Abs(x)>23)
            {
                mesh.At(new(x+.23f,-.045f,z+s*1.24f),x);
                mesh.Boulder(s*.39f,rise*.51f,1.24f,x*1.68f,rock);
            }
        }
        Waterfront();
        Bridge(-5.41f,-.14f);
        Bridge(-10.74f,-.055f);
        Bridge(2.14f,-.03f);

        Cropland(-29.1f,-20.1f,-27,-13.3f,0);
        Cropland(-18.65f,-10.9f,-25.7f,-14,1);
        Cropland(-9.2f,-2.5f,-27,-16.2f,2);
        Cropland(-1.8f,2.1f,-24,-13.1f,3);
        Cropland(3.5f,10.9f,-26.5f,-14.8f,4);
        Cropland(-33,-20.3f,-38,-28,1);
        Cropland(-44,-34,-23,-13,2);
        Cropland(-46,-37,9,14,4);
        Cropland(33,40,-23,-16.2f,3);
        Cropland(22,28,-16,-12,2);
        Cropland(11.6f,17.2f,-32,-23.1f,2);
        Cropland(30.2f,38.4f,-15.6f,-9.8f,0);
    }

    private void Cropland(float left,float right,float high,float low,int kind)
    {
        Color[] crops=[new("d6bc7a"),new("b5a671"),new("919e73"),new("a69869"),new("849659")];
        mesh.At(Vector3.Zero);
        int rows=(int)((right-left)/.38f);
        Vector3 Point(float u,float v)
        {
            float x=Mathf.Lerp(left,right,u)+.43f*Sin(5*v+.9f*kind)+.82f*(v-.5f);
            float z=Mathf.Lerp(high,low,v)+.63f*Sin(2.6f*u+kind)+.61f*(u-.5f);
            if(right is <=-20 and >-21)x=Mathf.Lerp(x,Stream(z)-.78f,u*u*u);
            if(left is >-19 and <-18)x=Mathf.Lerp(x,Stream(z)+.78f,Pow(1-u,3));
            return Surface(x,z)+Vector3.Up*.115f;
        }
        for(int k=0;k<rows;k++)
        {
            var tint=crops[kind].Darkened(R(0,.14f));
            float u=k/(float)rows, end=(k+1f)/rows;
            for(int i=0;i<24;i++)
            {
                float v=i/24f,next=(i+1)/24f;
                var a=Point(u,next);var b=Point(end,next);
                var c=Point(end,v);var d=Point(u,v);
                mesh.Face(a,b,c,d,tint,Crop);
                if(kind!=2 && kind!=4)continue;
                var lift=Vector3.Up*.21f;
                mesh.Face(a,d,d+lift,a+lift,tint.Darkened(.15f),Crop);
                mesh.Face(a+lift,a.Lerp(b,.47f)+lift,d.Lerp(c,.47f)+lift,d+lift,tint,Crop);
            }
        }
        for(int i=0;i<=rows;i++)
        {
            var p=Point(i/(float)rows,1);
            if(i%7==0)Tree(p.X,p.Z+.44f,R(.45f,.94f));
        }
    }

    // World-space anchors are independent of the original 2D layout and save fingerprint.
    private static readonly Vector2[] Plots = [
        new(-24,-18),new(-14,-18),new(21,-15),new(-15,5),new(5,-1),new(-7,13),new(17,10),
        new(8,-5),new(-4,-19),new(-27,9),new(-21.1f,-2.7f),new(26,7),new(6,-18),
        new(26.8f,13.02f),new(-14,-2.3f),new(-4,-4.35f),new(33,-15),new(-11.7f,7.4f),new(-21.55f,-8.6f),
        new(32.3f,-1.3f),new(41,-6),new(8,12.55f),new(-20.7f,-13.6f),new(25.85f,-3.16f),new(-29,-7)
    ];
    public static Vector2 Plot(Sim.Data.SlotDef slot)
    {
        var id=slot.Id;
        int start=id.StartsWith("slot_",StringComparison.Ordinal)?0:
            id.StartsWith("expansion_",StringComparison.Ordinal)?7:-1;
        if(start>=0 && int.TryParse(id.AsSpan(id.IndexOf('_')+1),out int index) &&
           index>=0 && index<(start==0?7:Plots.Length-7))return Plots[start+index];
        return new((float)slot.X*64-32,(float)slot.Y*36-24);
    }

    public void Build(Node parent,ShaderMaterial material,Material foliage,ShaderMaterial sea)
    {
        MakePaths(material);
        Land();
        Fortress();
        Mosque(18,-3);
        Market();
        CoveredBazaar();
        // Keep the quayside open for moving cargo.
        for(int i=0;i<64;i++)
        {
            float x=R(-11,24),z=Shore(x)-R(1.48f,2.36f);
            mesh.At(Ground(x,z),R(-.45f,.45f));
            if(i%2==0)
            {
                mesh.Box(0,-.06f,0,.39f,.45f,.41f,new("92592d"));
                for(int j=0;j<2;j++)mesh.Box(j*.28f-.14f,-.06f,0,.034f,.46f,.43f,Dark);
            }
            else
            {
                mesh.Ring(new(0,-.05f,0),.17f,.21f,.29f,Wood);
                mesh.Ring(new(0,.24f,0),.21f,.17f,.26f,Wood);
                mesh.Ring(new(0,.5f,0),.17f,0,.019f,new("a97e50"));
                mesh.Ring(new(0,.21f,0),.22f,.22f,.056f,Dark);
            }
        }
        for(int i=0;i<85;i++)
        {
            float x=R(-10,24),z=R(1.5f,2.48f);
            if(i>26){x=R(2.8f,12.6f);z=6.22f+random.Next(3)*2.46f+R(-.22f,.22f);}
            if(z>2 && z<6.4f && x<10.7f)continue;
            mesh.At(Ground(x,z),R(0,Tau));
            Townsfolk.Body(mesh,i,false);
        }
        foreach(float x in new[]{-16f,-4f,4f,12f,20f})Wharf(x,R(5,9));
        House(15.36f,10,.04f,3.39f,4.18f,false,true);
        House(19.23f,10.13f,.04f,3.65f,4.45f,false,true);
        House(22.97f,9.76f,.09f,3.2f,3.49f,false,true);
        Inn();
        Districts(material);
        House(26,-28,-.28f,3,2.1f,true);
        House(30,-29,-.15f,2.62f,1.73f,false);
        Groves();
        CourtyardWalls();
        for(int j=0;j<27;j++)
        {
            float z=R(-38,-14);
            Tree(Stream(z)+(j%2==0?1:-1)*1.1f,z,R(.23f,.56f));
        }
        Wildlands();
        StreetLighting();
        LampMap(material,sea);
        leaves.Finish(parent,foliage,"Korular");
        mesh.Finish(parent,material,"İzmir");
        ApplyDistrictMap(material);
        Traffic(parent,material);
        Smoke(parent);
    }

    public MeshInstance3D? Businesses(Node parent,Material material,Material foliage,SimState state)
    {
        bool any=false, grove=false;
        foreach(var b in state.Buildings)
        {
            if(b.SlotId is "slot_0" or "slot_1" or "slot_5" or "slot_6")continue;
            var p=Plot(state.Defs.Slots.First(slot=>slot.Id==b.SlotId));
            float x=p.X,z=p.Y;
            any=true;
            if(b.ConstructionWeeks>0)
            {
                mesh.At(Ground(x,z));
                for(int k=-1;k<=1;k++)foreach(int s in new[]{-1,1})
                    mesh.Box(k,-.4f,s,.1f,2,.1f,Wood);
                for(int k=0;k<3;k++)mesh.Box(0,k*.55f,0,2.4f,.08f,2.4f,Wood);
            }
            else if(b.DefId.EndsWith("_farm",StringComparison.Ordinal) || b.DefId=="olive_grove_press")
            {
                grove=true;
                for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)Tree(x+i*1.36f,z+j*1.36f,.71f);
            }
            else
            {
                House(x,z,-.14f,2.84f,2.53f,true,b.DefId is "warehouse" or "bedesten");
                if(b.DefId=="water_mill")
                {
                    mesh.At(Ground(x,z));
                    for(int j=0;j<12;j++)
                    {
                        Vector3 Rim(int i)=>new(.85f+.82f*Cos(Tau*i/12),.72f+.82f*Sin(Tau*i/12),1.66f);
                        mesh.Beam(Rim(j),Rim(j+1),.14f,Wood);
                        mesh.Beam(new(.85f,.72f,1.66f),Rim(j),.075f,Wood);
                    }
                }
            }
        }
        if(!any)return null;
        var group=mesh.Finish(parent,material,"İşletmeler");
        if(grove)leaves.Finish(group,foliage,"Bahçeler");
        return group;
    }
}
