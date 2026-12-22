using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

internal enum Style { Aegean, Venetian, Dutch, Persian, Gujarati }

// Dwellings. One unit is roughly four metres, a storey is .7 to .8.
internal sealed partial class Port
{
    private static readonly Color[] Limewash=[new("efe7d8"),new("e9dfca"),new("e6d3b0"),new("dcc49c"),new("d9b08a"),
        new("e2d6c0"),new("cfc3ab"),new("d3a184"),new("ebe3d3"),new("c9b593")];
    private static readonly Color[] ClayRoof=[new("a4603f"),new("95553a"),new("b0714d"),new("8a4e36"),new("a86a4a"),new("b98363"),new("9d6448"),new("7f4a36")];
    private static readonly Color[] VeniceWall=[new("c98a62"),new("b8654a"),new("d8b283"),new("dcc9a4"),new("c47a5a"),new("e0d3ba"),new("a85a45"),new("cfa06e")];
    private static readonly Color[] DutchBrick=[new("9c5a43"),new("8a4c3a"),new("ab7053"),new("7d4a3b"),new("b57c5e"),new("965e49"),new("c9a27c"),new("d2c2a2")];
    private static readonly Color[] DutchRoof=[new("a4593c"),new("b0694a"),new("5c5858"),new("67605b"),new("944f38"),new("4e5257"),new("a86244")];
    private static readonly Color[] MudBrick=[new("c9ab80"),new("bd9d72"),new("d3b78e"),new("b6956b"),new("c6a57a"),new("d8c19c")];
    private static readonly Color[] SuratWall=[new("e4d8c0"),new("d9bf95"),new("c99f74"),new("b98a68"),new("e8dfcd"),new("cfae88")];
    private static readonly Color[] Shutter=[new("6a4a34"),new("5a4030"),new("7b5a40"),new("4e5a4c"),new("48606a")];
    private Color Pick(Color[] set,float vary=.10f)
    {
        var c=set[random.Next(set.Length)];
        float k=1+R(-vary,vary);
        return new(Mathf.Clamp(c.R*k,0,1),Mathf.Clamp(c.G*k,0,1),Mathf.Clamp(c.B*k*(1+R(-.04f,.04f)),0,1));
    }

    private readonly record struct Shell(float X,float Z,float W,float D);

    // Opening on one side of a block: 0 front, 1 back, 2 right, 3 left. Built from flat, slightly proud quads.
    private void Panel(Shell s,int side,float u,float y,float w,float h,float proud,Color tint,int layer=0)
    {
        Vector3 origin,along;
        switch(side)
        {
            case 0:origin=new(s.X+u,y,s.Z+s.D/2+proud);along=Vector3.Right;break;
            case 1:origin=new(s.X-u,y,s.Z-s.D/2-proud);along=Vector3.Left;break;
            case 2:origin=new(s.X+s.W/2+proud,y,s.Z-u);along=Vector3.Forward;break;
            default:origin=new(s.X-s.W/2-proud,y,s.Z+u);along=Vector3.Back;break;
        }
        var a=origin-along*w/2;var b=origin+along*w/2;var top=Vector3.Up*h;
        mesh.Face(a,b,b+top,a+top,tint,layer);
    }
    private void Window(Shell s,int side,float u,float y,float w,float h,Color frame,Color? shutter=null)
    {
        Panel(s,side,u,y-.03f,w+.07f,h+.07f,.012f,frame);
        Panel(s,side,u,y,w,h,.024f,Dark,Lamp);
        if(shutter is Color c)
        {
            Panel(s,side,u-w*.78f,y,w*.5f,h,.03f,c);
            Panel(s,side,u+w*.78f,y,w*.5f,h,.03f,c);
        }
    }
    private void Row(Shell s,int side,int count,float y,float w,float h,Color frame,Color? shutter=null,float skip=.12f)
    {
        float length=side<2?s.W:s.D;
        for(int i=0;i<count;i++)
            if(R()>skip)Window(s,side,((i+.5f)/count-.5f)*length*.92f,y,w,h,frame,shutter);
    }

    private void HipRoof(Shell s,float y,float pitch,float eave,Color tint,int layer=Tile)
    {
        float w=s.W/2+eave,d=s.D/2+eave,rise=Min(w,d)*pitch;
        float rx=Max(.02f,w-d),rz=Max(.02f,d-w);
        Vector3 P(float x,float h,float z)=>new(s.X+x,y+h,s.Z+z);
        Vector3 a=P(-w,0,d),b=P(w,0,d),c=P(w,0,-d),e=P(-w,0,-d);
        Vector3 f=P(-rx,rise,rz),g=P(rx,rise,rz),h2=P(rx,rise,-rz),k=P(-rx,rise,-rz);
        if(w>=d){f=k=P(-rx,rise,0);g=h2=P(rx,rise,0);mesh.Face(a,b,g,f,tint,layer);mesh.Face(b,c,g,g,tint,layer);mesh.Face(c,e,f,g,tint,layer);mesh.Face(e,a,f,f,tint,layer);}
        else{f=g=P(0,rise,rz);h2=k=P(0,rise,-rz);mesh.Face(a,b,f,f,tint,layer);mesh.Face(b,c,h2,f,tint,layer);mesh.Face(c,e,h2,h2,tint,layer);mesh.Face(e,a,f,h2,tint,layer);}
        // Fascia and shaded soffit.
        var drop=Vector3.Down*.05f;var edge=tint.Darkened(.35f);
        mesh.Face(a+drop,b+drop,b,a,edge);mesh.Face(b+drop,c+drop,c,b,edge);mesh.Face(c+drop,e+drop,e,c,edge);mesh.Face(e+drop,a+drop,a,e,edge);
        mesh.Face(e+drop,c+drop,b+drop,a+drop,Wood);
        var cap=tint.Lightened(.07f);
        var r0=w>=d?f:f;var r1=w>=d?g:h2;
        mesh.Beam(r0,r1,.055f,cap);
        foreach(var (corner,ridge) in w>=d?new[]{(a,f),(b,g),(c,g),(e,f)}:new[]{(a,f),(b,f),(c,h2),(e,h2)})mesh.Beam(corner,ridge,.04f,cap);
    }

    // Ridge along x, or along z when turned. Gable ends are closed with the wall colour.
    private void GableRoof(Shell s,float y,float pitch,float eave,Color tint,Color wall,int wallLayer,bool turned=false,int layer=Tile,float verge=.07f)
    {
        float half=(turned?s.W:s.D)/2,len=(turned?s.D:s.W)/2,rise=half*pitch,run=half+eave,low=y-eave*pitch;
        Vector3 P(float along,float h,float across)=>turned?new(s.X+across,h,s.Z-along):new(s.X+along,h,s.Z+across);
        float l=len+verge;
        Vector3 a=P(-l,low,run),b=P(l,low,run),c=P(l,low,-run),e=P(-l,low,-run),f=P(-l,y+rise,0),g=P(l,y+rise,0);
        mesh.Face(a,b,g,f,tint,layer);mesh.Face(c,e,f,g,tint,layer);
        var t=Vector3.Down*.05f;var edge=tint.Darkened(.35f);
        mesh.Face(a+t,b+t,b,a,edge);mesh.Face(c+t,e+t,e,c,edge);
        mesh.Face(b+t,g+t,g,b,edge);mesh.Face(g+t,c+t,c,g,edge);mesh.Face(e+t,f+t,f,e,edge);mesh.Face(f+t,a+t,a,f,edge);
        mesh.Face(b+t,a+t,f+t,g+t,Wood);mesh.Face(e+t,c+t,g+t,f+t,Wood);
        mesh.Face(P(len,y,half),P(len,y,-half),P(len,y+rise,0),P(len,y+rise,0),wall,wallLayer);
        mesh.Face(P(-len,y,-half),P(-len,y,half),P(-len,y+rise,0),P(-len,y+rise,0),wall,wallLayer);
        mesh.Beam(f,g,.05f,tint.Lightened(.07f));
    }
    private void LeanTo(float x,float z,float w,float d,float low,float high,Color tint,int layer=Tile)
    {
        Vector3 a=new(x-w/2,low,z+d/2),b=new(x+w/2,low,z+d/2),c=new(x+w/2,high,z-d/2),e=new(x-w/2,high,z-d/2),t=Vector3.Down*.04f;
        mesh.Face(a,b,c,e,tint,layer);mesh.Face(a+t,b+t,b,a,tint.Darkened(.35f));mesh.Face(b+t,c+t,c,b,tint.Darkened(.35f));
        mesh.Face(e+t,a+t,a,e,tint.Darkened(.35f));mesh.Face(e+t,c+t,b+t,a+t,Wood);
    }
    private void Chimney(float x,float y,float z,Color tint,float h=.42f)
    {
        mesh.Box(x,y-.25f,z,.15f,h+.25f,.17f,tint,Plaster);
        mesh.Box(x,y+h,z,.20f,.045f,.22f,tint.Darkened(.25f));
        mesh.Box(x,y+h+.04f,z,.13f,.06f,.15f,new("8a5a40"));
        Hearth(.5f,x,y+h+.1f,z);
    }

    private void AegeanHome(float w,float d,float wealth)
    {
        // Most fronts are limewashed; better houses are tinted with ochre, madder or indigo.
        var wall=R()<.24f?Pick(TintedWash,.06f):Pick(Limewash);var roof=Pick(ClayRoof,.16f);var wood=Pick(Shutter);
        bool stone=R()<.30f;
        if(R()<.16f)Arbour(w,d);
        if(R()<.34f+wealth*.62f)
        {
            // Rubble ground floor, plastered storey jettied over the lane.
            float low=R(.66f,.80f),high=low+R(.70f,.84f),jut=R(.08f,.22f);
            var foot=new Shell(0,-.04f,w-.10f,d-.12f);
            mesh.Box(foot.X,-.8f,foot.Z,foot.W,low+.8f,foot.D,stone?Pick(StoneTone):wall.Darkened(.07f),stone?Rubble:Plaster);
            var upper=new Shell(0,jut/2,w,d-.05f+jut);
            mesh.Box(0,low,upper.Z,upper.W,high-low,upper.D,wall,Plaster);
            mesh.Box(0,low-.05f,upper.Z,upper.W+.03f,.07f,upper.D+.03f,Wood);
            int n=w>2?4:3;
            var brace=Wood.Darkened(.2f);
            for(int i=0;i<n;i++)
            {
                float u=((i+.5f)/n-.5f)*w*.9f;
                mesh.Beam(new(u,low-.24f,foot.D/2+foot.Z),new(u,low-.02f,upper.D/2+upper.Z-.02f),.05f,brace);
            }
            bool shutters=R()<.5f;
            Row(upper,0,n,low+.19f,.15f,.33f,Wood,shutters&&n<4?wood:null,.05f);
            Row(upper,1,n-1,low+.19f,.15f,.31f,Wood,null,.25f);
            Row(upper,2,2,low+.19f,.15f,.31f,Wood,null,.2f);Row(upper,3,2,low+.19f,.15f,.31f,Wood,null,.2f);
            if(R()<.45f)
            {
                // Bay window on brackets.
                float bw=w*R(.34f,.5f);float z=upper.Z+upper.D/2;
                mesh.Box(0,low+.03f,z+.10f,bw,high-low-.10f,.22f,R()<.5f?wood:wall,R()<.5f?0:Plaster);
                Row(new(0,z+.10f,bw,.22f),0,2,low+.20f,.14f,.32f,Wood,null,0);
                LeanTo(0,z+.13f,bw+.12f,.34f,high-.06f,high+.03f,roof);
            }
            if(R()<.35f)
            {
                // Exposed timber frame.
                for(int i=0;i<=n;i++)Panel(upper,0,(i/(float)n-.5f)*w*.97f,low,.045f,high-low,.018f,Wood);
                Panel(upper,0,0,high-.12f,w,.05f,.018f,Wood);
            }
            Panel(foot,0,R(-.25f,.25f)*w,-.05f,.30f,.56f,.02f,wood.Darkened(.2f));
            Window(foot,0,.36f*w,.26f,.13f,.18f,Stone);
            Row(foot,2,1,.28f,.12f,.17f,Stone);
            HipRoof(upper,high,R(.40f,.52f),R(.13f,.21f),roof);
            Chimney(R(-.3f,.3f)*w,high+.24f,-d*.18f,wall.Darkened(.06f));
            if(R()<.35f)
            {
                float sw=w*R(.4f,.7f);
                mesh.Box(-w*.1f,-.6f,-d/2-.22f,sw,1.14f,.5f,Pick(StoneTone),Rubble);
                mesh.Face(new(-w*.1f+sw/2+.06f,.50f,-d/2-.55f),new(-w*.1f-sw/2-.06f,.50f,-d/2-.55f),new(-w*.1f-sw/2-.06f,.72f,-d/2),new(-w*.1f+sw/2+.06f,.72f,-d/2),roof.Darkened(.1f),Tile);
            }
        }
        else
        {
            float h=R(.72f,.98f);
            var s=new Shell(0,0,w,d);
            mesh.Box(0,-.8f,0,w,h+.8f,d,stone?Pick(StoneTone):wall,stone?Rubble:Plaster);
            Panel(s,0,-.12f*w,-.05f,.28f,.60f,.02f,wood.Darkened(.15f));
            Window(s,0,.27f*w,.30f,.15f,.23f,Wood,R()<.5f?wood:null);
            if(w>1.7f)Window(s,0,-.37f*w,.30f,.15f,.23f,Wood);
            Row(s,1,2,.32f,.14f,.21f,Wood,null,.4f);Row(s,2,2,.32f,.14f,.21f,Wood,null,.45f);Row(s,3,1,.32f,.14f,.21f,Wood,null,.4f);
            float pick=R();
            if(pick<.52f)HipRoof(s,h,R(.38f,.5f),R(.09f,.16f),roof);
            else if(pick<.90f||w>2.2f)GableRoof(s,h,R(.42f,.55f),R(.09f,.15f),roof,stone?Stone:wall,Plaster);
            else
            {
                // Flat earthen roof with a parapet.
                mesh.Box(0,h,0,w,.05f,d,new("b09a78"),Clay);
                foreach(int q in new[]{-1,1}){mesh.Box(0,h,q*(d/2-.04f),w,.14f,.08f,wall,Plaster);mesh.Box(q*(w/2-.04f),h,0,.08f,.14f,d,wall,Plaster);}
            }
            if(pick<.9f&&R()<.75f)Chimney(R(-.3f,.3f)*w,h+.18f,-d*.2f,wall.Darkened(.08f),.34f);
            if(R()<.4f)
            {
                // Vine-covered porch.
                float z=d/2+.26f;
                LeanTo(0,z,w*.8f,.55f,h*.70f,h*.84f,R()<.5f?roof:new Color("7d6a4c"),R()<.5f?Tile:0);
                foreach(int q in new[]{-1,1})mesh.Box(q*w*.37f,-.2f,z+.22f,.05f,h*.70f+.2f,.05f,Wood);
            }
        }
    }

    private static readonly Color[] TintedWash=[new("c98f5a"),new("d6ab6c"),new("bd7f68"),new("ad6a58"),new("9aa9a8"),new("c7b98f"),new("d9b9a0")];
    // Vines on a light frame at the door, with a mat and a few pots underneath.
    private void Arbour(float w,float d)
    {
        float a=w*.38f,z0=d/2+.12f,z1=d/2+.92f,y=.66f;
        foreach(int q in new[]{-1,1}){mesh.Beam(new(q*a,-.3f,z1),new(q*a,y,z1),.04f,Wood);mesh.Beam(new(q*a,y,z0),new(q*a,y,z1),.035f,Wood);}
        mesh.Beam(new(-a,y,z1),new(a,y,z1),.035f,Wood);
        for(int i=0;i<9;i++){var leaf=Pick([new("5d7336"),new("6f8440"),new("4d642f")],.08f);mesh.Dome(new(R(-a,a),y-.04f,R(z0,z1)),R(.13f,.22f),R(.08f,.15f),leaf,Cloth,7,2);}
        mesh.Box(0,.01f,(z0+z1)/2,a*.9f,.02f,.42f,Pick([new("8c2f2a"),new("9c4f3a"),new("36506a")]),Cloth);
        for(int i=0;i<3;i++)mesh.Lathe(new(-a+.1f+i*.15f,0,z1-.05f),new("b0693f"),Clay,7,new(.035f,0),new(.055f,.09f),new(.01f,.10f));
    }

    private static readonly Color[] StoneTone=[new("b5a68a"),new("a89a80"),new("bfae90"),new("9f927b")];

    // A walled yard behind or beside the house, with a shed and a fruit tree.
    private void Yard(float x,float z,float yaw,float w,float d)
    {
        var tone=Pick(StoneTone);
        mesh.At(Surface(x,z),yaw);
        foreach(int q in new[]{-1,1})
        {
            mesh.Box(q*w/2,-.6f,0,.09f,1.02f,d,tone,Rubble);
            mesh.Box(q*w/2,.42f,0,.14f,.04f,d+.05f,new("9a6a4c"));
        }
        mesh.Box(0,-.6f,-d/2,w,1.02f,.09f,tone,Rubble);
        mesh.Box(0,.42f,-d/2,w+.05f,.04f,.14f,new("9a6a4c"));
    }

    private void VenetianHome(float w,float d,float wealth)
    {
        var wall=Pick(VeniceWall);var trim=new Color("ddd6c6");var roof=Pick(ClayRoof,.14f);
        int floors=R()<.35f+wealth*.5f?4:3;
        float each=R(.60f,.70f),h=floors*each+.1f;
        var s=new Shell(0,0,w,d);
        bool brick=R()<.22f;
        mesh.Box(0,-.9f,0,w,h+.9f,d,brick?new Color("a5654c"):wall,brick?Brick:Plaster);
        mesh.Box(0,-.9f,0,w+.03f,1.02f,d+.03f,trim.Darkened(.12f),Masonry);
        mesh.Box(0,h-.07f,0,w+.10f,.07f,d+.10f,trim);
        int n=Math.Max(2,(int)(w/.42f));
        for(int f=0;f<floors;f++)
        {
            float y=f*each+(f==0?.18f:.16f),wh=f==floors-1?.24f:.36f;
            bool noble=f==1&&wealth>.35f;
            if(f>0){Panel(s,0,0,f*each+.05f,w,.035f,.02f,trim);Panel(s,1,0,f*each+.05f,w,.035f,.02f,trim);}
            foreach(int side in new[]{0,1})
            {
                Row(s,side,n,y,noble?.17f:.14f,noble?.42f:wh,trim,!noble&&f>0&&R()<.4f?Pick(Shutter):null,f==0?.25f:.04f);
                if(noble)
                {
                    // Loggia of pointed lights over a shallow balcony.
                    for(int i=-1;i<=1;i++)Window(s,side,i*.21f,y-.03f,.17f,.48f,trim);
                    float z=(side==0?1:-1)*(d/2+.09f);
                    mesh.Box(0,y-.09f,z,.86f,.04f,.17f,trim);mesh.Box(0,y-.05f,z+(side==0?.07f:-.07f),.86f,.13f,.03f,trim);
                }
            }
            Row(s,2,Math.Max(1,(int)(d/.75f)),y,.14f,wh,trim,null,.35f);Row(s,3,Math.Max(1,(int)(d/.75f)),y,.14f,wh,trim,null,.35f);
        }
        Panel(s,0,-.3f*w,-.1f,.26f,.56f,.03f,new("4d3a2c"));
        HipRoof(s,h,R(.34f,.44f),.09f,roof);
        // Flared Venetian chimney pots.
        for(int i=0;i<(R()<.4f?2:1);i++)
        {
            float cx=R(-.38f,.38f)*w,cz=R(-.3f,.3f)*d;
            mesh.Box(cx,h,cz,.13f,.52f,.13f,wall,Plaster);
            mesh.Ring(new(cx,h+.50f,cz),.07f,.16f,.17f,wall.Lightened(.05f),8,Plaster);
            mesh.Ring(new(cx,h+.67f,cz),.16f,.02f,.05f,roof,8);
            Hearth(.24f,cx,h+.72f,cz);
        }
        if(R()<.24f)
        {
            // Altana, the timber roof deck, often with an awning or the washing out.
            mesh.Box(0,h+.42f,0,w*.5f,.04f,d*.36f,Wood);
            foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})mesh.Box(i*w*.23f,h+.05f,j*d*.16f,.04f,.62f,.04f,Wood);
            foreach(int j in new[]{-1,1})mesh.Box(0,h+.64f,j*d*.16f,w*.5f,.03f,.03f,Wood);
            float use=R();
            if(use<.4f)
            {
                var cloth=Pick([new("e2d8c0"),new("b8563c"),new("cfa24c"),new("5b7f86")],.05f);float a=w*.24f,b=d*.17f,y=h+1.02f;
                foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})mesh.Beam(new(i*a,h+.45f,j*b),new(i*a,y,j*b),.03f,Wood);
                mesh.Face(new(-a,y,b),new(a,y,b),new(a,y+.10f,-b),new(-a,y+.10f,-b),cloth,Cloth);
            }
            else if(use<.75f)for(int i=0;i<4;i++)mesh.Box((i-1.5f)*w*.11f,h+.70f,0,w*.08f,.20f,.012f,Pick([new("e6dfcf"),new("d8cdb4"),new("a9574a"),new("6f8792")]),Cloth);
            else for(int i=0;i<4;i++)mesh.Dome(new((i-1.5f)*w*.12f,h+.46f,d*.12f),.07f,.13f,new Color("5d7336").Darkened(R(0,.2f)),Cloth,7,2);
        }
    }

    private void DutchHome(float w,float d,float wealth)
    {
        var wall=Pick(DutchBrick);var trim=new Color("ddd3bf");var roof=Pick(DutchRoof);
        int floors=wealth>.45f&&R()<.6f?3:2;
        float each=R(.62f,.72f),h=floors*each+.05f,pitch=R(1.25f,1.6f),rise=w/2*pitch;
        var s=new Shell(0,0,w,d);
        bool pale=R()<.12f;
        if(pale)wall=new("cdb894");
        mesh.Box(0,-.9f,0,w,h+.9f,d,wall,pale?Plaster:Brick);
        mesh.Box(0,-.9f,0,w+.03f,.98f,d+.03f,new("8f8a80"),Masonry);
        GableRoof(s,h,pitch,.05f,roof,wall,Brick,true,roof.R>roof.B*1.35f?DarkTile:Slate,-.02f);
        // Stepped or straight parapet gable to the street.
        int type=random.Next(3);
        for(int side=0;side<2;side++)
        {
            float z=(side==0?1:-1)*(d/2+.005f);
            if(type<2)
            {
                int steps=type==0?6:4;
                for(int i=0;i<steps;i++)
                {
                    float sw=w*(1-i/(float)steps)+.05f,sh=rise/steps;
                    mesh.Box(0,h+i*sh,z,sw,sh+.10f,.12f,wall,pale?Plaster:Brick);
                    foreach(int q in new[]{-1,1})mesh.Box(q*(sw/2-.04f),h+(i+1)*sh+.09f,z,.12f,.035f,.15f,trim);
                }
                mesh.Box(0,h+rise+.02f,z,.16f,.20f,.13f,wall,Brick);mesh.Box(0,h+rise+.22f,z,.20f,.04f,.16f,trim);Hearth(.26f,0,h+rise+.28f,z);
            }
            else
            {
                float neck=w*.46f;
                mesh.Box(0,h-.02f,z,w+.02f,.10f,.13f,trim);
                mesh.Box(0,h,z,neck,rise+.10f,.12f,wall,Brick);
                foreach(int q in new[]{-1,1})
                    for(int i=0;i<4;i++)mesh.Box(q*(neck/2+(w-neck)/2*(1-i/4f)*.5f),h+.08f+i*.13f,z,(w-neck)/2*(1-i/4f),.13f,.10f,trim);
                mesh.Box(0,h+rise+.10f,z,neck+.10f,.06f,.16f,trim);
            }
        }
        int n=w>1.35f?3:2;
        for(int f=0;f<floors;f++)foreach(int side in new[]{0,1})
        {
            float y=f*each+(f==0?.12f:.16f);
            for(int i=0;i<n;i++)
            {
                float u=((i+.5f)/n-.5f)*w*.88f;
                if(f==0&&i==0){Panel(s,side,u,-.05f,.26f,.60f,.02f,new("3f4a3c"));Panel(s,side,u,.55f,.30f,.05f,.03f,trim);continue;}
                Window(s,side,u,y,.21f,f==0?.40f:.36f,trim);
                Panel(s,side,u,y+.2f,.22f,.022f,.03f,trim);Panel(s,side,u,y,.022f,.36f,.03f,trim);
            }
            if(f>0)Panel(s,side,0,f*each+.03f,w,.05f,.015f,trim);
        }
        foreach(int side in new[]{0,1})
        {
            var gable=new Shell(0,0,w,d+.13f);
            Window(gable,side,0,h+rise*.22f,.19f,.26f,trim);Window(gable,side,0,h+rise*.58f,.13f,.17f,trim);
        }
        Row(s,2,2,.2f,.14f,.26f,trim,null,.6f);Row(s,3,2,.2f,.14f,.26f,trim,null,.6f);
        mesh.Box(0,h+rise-.12f,-d*R(.12f,.3f),.20f,.44f,.26f,wall,Brick);
        if(R()<.4f)mesh.Beam(new(0,h+rise*.86f,d/2),new(0,h+rise*.88f,d/2+.28f),.04f,Wood);
    }

    // Rooms around a court with a pool. Vaults and small domes show on the flat earthen roofs.
    private void PersianHome(float w,float d,float wealth)
    {
        var clay=Pick(MudBrick,.07f);
        float h=R(.78f,1.0f),side=Min(w,d)*R(.27f,.33f);
        if(w<2.3f||d<2.3f)
        {
            float two=R()<.35f?h*1.75f:h;
            FlatBlock(0,0,w,d,two,clay,true);
            if(R()<.34f)mesh.Dome(new(0,two,0),Min(w,d)*.30f,Min(w,d)*.24f,clay.Darkened(.03f),Clay,14,5);
            else PersianRoof(0,0,w,d,two,clay);
            return;
        }
        float tall=wealth>.4f&&R()<.6f?h*1.8f:h*1.15f;
        Hearth(.22f,.2f,h*.5f,.1f);
        FlatBlock(0,-d/2+side/2,w,side,tall,clay,true);
        FlatBlock(0,d/2-side*.4f,w,side*.8f,h,clay,true);
        FlatBlock(-w/2+side*.38f,.05f,side*.76f,d-side*1.8f,h*.96f,clay,false);
        FlatBlock(w/2-side*.38f,.05f,side*.76f,d-side*1.8f,h*R(.8f,1.02f),clay,false);
        // Deep-set porch facing the court.
        var court=new Shell(0,-d/2+side/2,w*.34f,side);
        Panel(court,0,0,0,.42f,tall*.74f,.02f,new("3a2c20"));
        Panel(court,0,0,tall*.76f,.5f,.08f,.03f,blueTile,Faience);
        float cw=w-side*1.6f,cd=d-side*1.9f;
        mesh.Box(0,-.05f,.06f,cw,.08f,cd,new("b7a07c"),Paving);
        mesh.Box(0,.03f,.08f,cw*.30f,.05f,cd*.42f,Stone);
        mesh.Box(0,.045f,.08f,cw*.24f,.045f,cd*.36f,new("2f6f74"),Lead);
        // Pomegranates, mulberries and cypresses fill the beds beside the pool.
        foreach(int q in new[]{-1,1})
        {
            float bx=q*cw*.32f;
            mesh.Box(bx,.02f,.08f,cw*.17f,.04f,cd*.62f,new("6f6a3e"),Cloth);
            foreach(float v in new[]{-.2f,.2f})if(R()<.72f){var p=mesh.World(new(bx,0,.08f+v*cd));Plant(R()<.62f?Orchard:R()<.6f?Plane:Cypress,p.X,p.Z,R(.62f,1.15f));}
        }
        PersianRoof(0,d/2-side*.4f,w,side*.8f,h,clay);
        if(R()<.42f)Windcatcher((R()<.5f?-1:1)*w*.34f,-d/2+side*.5f,tall,clay);
        if(R()<.55f)
        {
            float z=-d/2+side/2;
            mesh.Dome(new(0,tall,z),side*.42f,side*.34f,clay.Lightened(.03f),Clay,14,5);
        }
        else for(int i=-1;i<=1;i++)mesh.Dome(new(i*w*.30f,tall,-d/2+side/2),side*.29f,side*.2f,clay,Clay,10,4);
        for(int i=-1;i<=1;i+=2)if(R()<.6f)mesh.Dome(new(i*w*.27f,h,d/2-side*.4f),side*.26f,side*.17f,clay,Clay,10,4);
    }
    // Life on the flat roofs: carpets out to air, sleeping mats, a shade of cloth, a stair room.
    private void PersianRoof(float x,float z,float w,float d,float h,Color clay)
    {
        float kind=R();
        if(kind<.20f)
            for(int i=0;i<3;i++)mesh.Box(x+(i-1)*w*.26f,h+.015f,z+R(-.12f,.12f)*d,w*.17f,.03f,d*.42f,Pick([new("8c2f2a"),new("9c4f3a"),new("2f4f63"),new("a87b3a"),new("5d2a35")],.08f),Cloth);
        else if(kind<.36f)
        {
            var cloth=Pick([new("d8caa8"),new("b98f55"),new("9c4f3a"),new("44707a"),new("e2d8c0")],.05f);float a=w*.30f,b=Min(d*.34f,.7f),y=h+.50f;
            foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})mesh.Beam(new(x+i*a,h,z+j*b),new(x+i*a,y+(j<0?.10f:0),z+j*b),.03f,Wood);
            mesh.Face(new(x-a,y,z+b),new(x,y-.08f,z+b),new(x,y+.02f,z-b),new(x-a,y+.10f,z-b),cloth,Cloth);mesh.Face(new(x,y-.08f,z+b),new(x+a,y,z+b),new(x+a,y+.10f,z-b),new(x,y+.02f,z-b),cloth.Darkened(.05f),Cloth);
        }
        else if(kind<.52f)
        {
            float u=x+(R()<.5f?-1:1)*w*.26f;var hut=new Shell(u,z,Min(.8f,w*.36f),Min(.8f,d*.5f));
            mesh.Box(hut.X,h,hut.Z,hut.W,.50f,hut.D,clay.Lightened(.04f),Clay);Panel(hut,0,0,h+.02f,.20f,.38f,.02f,new("4b3525"));
        }
        else if(kind<.62f&&Min(w,d)>1.2f)Windcatcher(x+w*.28f,z-d*.18f,h,clay);
    }
    private void Windcatcher(float x,float z,float h,Color clay)
    {
        float top=h+R(1.0f,1.55f);const float a=.46f;var s=new Shell(x,z,a,a);
        mesh.Box(x,h,z,a,top-h,a,clay.Lightened(.03f),Clay);mesh.Box(x,top,z,a+.12f,.07f,a+.12f,clay.Lightened(.08f),Clay);
        for(int side=0;side<4;side++)for(int i=-1;i<=1;i++)Panel(s,side,i*.13f,top-.52f,.07f,.44f,.012f,new("33271d"));
        for(int side=0;side<4;side++)Panel(s,side,0,top-.62f,a,.05f,.015f,blueTile,Faience);
        foreach(int q in new[]{-1,1})mesh.Beam(new(x-.34f,top-.30f*(q+1)-.1f,z+q*.1f),new(x+.34f,top-.30f*(q+1)-.1f,z+q*.1f),.03f,Wood);
    }
    private void FlatBlock(float x,float z,float w,float d,float h,Color clay,bool windows)
    {
        mesh.Box(x,-.8f,z,w,h+.8f,d,clay,Clay);
        var top=clay.Lightened(.05f);
        foreach(int q in new[]{-1,1})
        {
            mesh.Box(x,h,z+q*(d/2-.035f),w,.13f,.07f,top,Clay);
            mesh.Box(x+q*(w/2-.035f),h,z,.07f,.13f,d,top,Clay);
        }
        if(!windows)return;
        var s=new Shell(x,z,w,d);
        int n=Math.Max(2,(int)(w/.62f));
        foreach(int side in new[]{0,1})
        {
            for(int i=0;i<n;i++)
            {
                float u=((i+.5f)/n-.5f)*w*.88f;
                if(i==n/2)Panel(s,side,u,-.05f,.26f,.55f,.02f,new("4b3525"));
                else if(R()<.45f)Panel(s,side,u,.34f,.11f,.18f,.02f,new("2c241c"));
                if(h>1.2f&&R()<.8f)Window(s,side,u,h*.60f,.15f,.28f,Wood);
            }
        }
    }

    private void GujaratiHome(float w,float d,float wealth)
    {
        var roof=Pick(ClayRoof,.18f);
        if(R()<.22f-wealth*.3f)
        {
            // Mud walls under deep thatch.
            var mud=Pick(MudBrick);var s0=new Shell(0,0,w*.86f,d*.86f);
            mesh.Box(0,-.7f,0,s0.W,1.32f,s0.D,mud,Clay);
            Panel(s0,0,0,-.05f,.26f,.5f,.02f,new("3e2c20"));
            HipRoof(s0,.60f,.78f,.20f,Pick([new("a08a5c"),new("8d7a54"),new("b19a68")]),Cloth);
            return;
        }
        var wall=Pick(SuratWall);var wood=Pick([new("6d4a30"),new("5b3c28"),new("7d5638"),new("3f5a55")]);
        int floors=wealth>.4f&&R()<.6f?3:2;
        float each=.68f,h=floors*each;
        var s=new Shell(0,0,w,d);
        Hearth(.12f,w*.2f,h+.3f,-d*.2f);
        mesh.Box(0,-.8f,0,w+.10f,.90f,d+.10f,new("a8957a"),Masonry);
        mesh.Box(0,0,0,w,h,d,wall,Plaster);
        for(int f=0;f<floors;f++)
        {
            int n=w>1.9f?4:3;float y=f*each;
            Row(s,0,n,y+.14f,.17f,.38f,wood,f>0&&R()<.4f?wood:null,.05f);Row(s,1,n-1,y+.17f,.15f,.32f,wood,null,.2f);
            Row(s,2,2,y+.17f,.14f,.3f,wood,null,.3f);Row(s,3,2,y+.17f,.14f,.3f,wood,null,.3f);
            if(f==0)continue;
            // Carved timber gallery on posts.
            float z=d/2+.17f;
            mesh.Box(0,y-.03f,z,w*.94f,.05f,.36f,wood);
            mesh.Box(0,y+.02f,z+.16f,w*.94f,.20f,.03f,wood.Lightened(.08f));
            for(int i=0;i<=n;i++)mesh.Box((i/(float)n-.5f)*w*.9f,f==1?-.1f:y-each,z+.15f,.045f,f==1?each+.1f:each,.045f,wood);
        }
        mesh.Box(0,0,d/2+.22f,w,.06f,.44f,new("b7a387"),Masonry);
        bool terrace=R()<.36f;
        LeanTo(0,d/2+.20f,w+.08f,.48f,terrace?h-.24f:h-.10f,terrace?h-.08f:h+.06f,roof);
        for(int i=0;i<=3;i++)mesh.Box((i/3f-.5f)*w*.9f,h-each,d/2+.32f,.045f,each-(terrace?.22f:.08f),.045f,wood);
        if(terrace)
        {
            // Limewashed roof terrace, where the household sleeps in the hot months.
            var lime=wall.Lightened(.06f);
            mesh.Box(0,h,0,w,.03f,d,new Color("b9a688").Darkened(R(0,.12f)),Clay);
            foreach(int q in new[]{-1,1}){mesh.Box(0,h,q*(d/2-.04f),w,.20f,.08f,lime,Plaster);mesh.Box(q*(w/2-.04f),h,0,.08f,.20f,d,lime,Plaster);}
            float kind=R();
            if(kind<.34f)
            {
                // Stair room under its own little roof.
                float sx=(R()<.5f?-1:1)*w*.26f;var hut=new Shell(sx,-d*.24f,w*.36f,d*.36f);
                mesh.Box(hut.X,h,hut.Z,hut.W,.52f,hut.D,lime,Plaster);Panel(hut,0,0,h+.02f,.18f,.40f,.02f,wood);HipRoof(hut,h+.52f,.5f,.08f,roof);
            }
            else if(kind<.52f)
            {
                foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})mesh.Box(a*.26f,h,-d*.12f+b*.26f,.05f,.50f,.05f,Marble,Masonry);
                mesh.Box(0,h+.50f,-d*.12f,.72f,.05f,.72f,Marble,Masonry);mesh.Dome(new(0,h+.55f,-d*.12f),.29f,.27f,lime,Plaster,12,5);
            }
            else if(kind<.80f)
            {
                // Cloth stretched for shade, washing and bedding along the parapet.
                var cloth=Pick([new("d8caa8"),new("b98f55"),new("9c4f3a"),new("4f6f7a"),new("c7a14e"),new("e2d8c0")]);float a=w*.34f,b=d*.28f,y=h+.52f;
                foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})mesh.Beam(new(i*a,h,j*b),new(i*a,y+(j<0?.08f:0),j*b),.03f,Wood);
                mesh.Face(new(-a,y,b),new(0,y-.07f,b),new(0,y+.01f,-b),new(-a,y+.08f,-b),cloth,Cloth);mesh.Face(new(0,y-.07f,b),new(a,y,b),new(a,y+.08f,-b),new(0,y+.01f,-b),cloth.Darkened(.05f),Cloth);
            }
            else for(int i=0;i<4;i++)mesh.Box(R(-.3f,.3f)*w,h+.03f,R(-.3f,.3f)*d,R(.2f,.4f),.05f,R(.2f,.35f),Pick([new("9c4f3a"),new("d8caa8"),new("4f6f7a"),new("c7a14e")]),Cloth);
            return;
        }
        if(R()<.6f)GableRoof(s,h,R(.55f,.7f),.10f,roof,wall,Plaster);
        else HipRoof(s,h,R(.5f,.62f),.14f,roof);
    }

    private void Home(Style style,float x,float z,float yaw,float w,float d,float wealth)
    {
        mesh.At(Surface(x,z),yaw);
        switch(style)
        {
            case Style.Aegean:AegeanHome(w,d,wealth);break;
            case Style.Venetian:VenetianHome(w,d,wealth);break;
            case Style.Dutch:DutchHome(w,d,wealth);break;
            case Style.Persian:PersianHome(w,d,wealth);break;
            default:GujaratiHome(w,d,wealth);break;
        }
        Stamp(mask,new(x,z),Max(w,d)*1.05f,2);
    }
}
