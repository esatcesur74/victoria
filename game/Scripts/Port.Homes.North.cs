using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Further house forms and harbour works of Venice and Amsterdam.
internal sealed partial class Port
{
    private static readonly Color[] VeniceRoof=[new("8f5a40"),new("7d4f3a"),new("a06a48"),new("94694c"),new("6f4a3a"),new("a87c58"),new("8a6248"),new("9b5a42"),new("7a5a46")];

    // Notched merlons on one side of a block, as on the old exchange houses.
    private void Swallowtails(Shell s,int side,float y,float size,Color tint)
    {
        float len=side<2?s.W:s.D;int n=Math.Max(2,(int)(len/(size*1.7f)));
        for(int i=0;i<n;i++)
        {
            var p=On(s,side,((i+.5f)/n-.5f)*len,y,-.03f);
            mesh.Box(p.X,y,p.Z,side<2?size*.9f:.07f,size*.9f,side<2?.07f:size*.9f,tint,Masonry);
            foreach(int q in new[]{-1,1})mesh.Box(p.X+(side<2?q*size*.3f:0),y+size*.9f,p.Z+(side<2?0:q*size*.3f),side<2?size*.28f:.07f,size*.4f,side<2?.07f:size*.28f,tint,Masonry);
        }
    }

    // ---- Venice ----
    private void VenetianMore(int form,float w,float d,float wealth)
    {
        var wall=Pick(VeniceWall);var trim=new Color("ddd6c6");var istria=Pick([new("d9d1c0"),new("cfc6b4"),new("e0d8c8")],.03f);var roof=Pick(VeniceRoof,.12f);var s=new Shell(0,0,w,d);
        void Stack(float x,float y,float z){mesh.Box(x,y-.2f,z,.14f,.62f,.14f,wall,Plaster);mesh.Ring(new(x,y+.40f,z),.075f,.17f,.18f,wall.Lightened(.05f),8,Plaster);mesh.Ring(new(x,y+.58f,z),.17f,.02f,.05f,roof,8);Hearth(.3f,x,y+.64f,z);}
        switch(form)
        {
            case 6:
            {
                // Merchants' exchange house: water arcade, long loggia above it, a tower at each corner.
                float g=.66f,h=g+1.42f;
                mesh.Box(0,-.9f,-.06f,w,h+.9f,d-.12f,istria,Masonry);
                foreach(int side in new[]{0,1})
                {
                    int n=Math.Max(5,(int)(w/.34f));
                    for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*w*.74f;Arch(s,side,u,-.05f,w*.74f/n*.72f,.52f,new("221d1a"),.02f,istria.Lightened(.05f));Arch(s,side,u,g+.10f,w*.74f/n*.60f,.46f,new("2a2420"),.02f,istria.Lightened(.05f));}
                    for(int i=0;i<n/2;i++)Window(s,side,((i+.5f)/(n/2)-.5f)*w*.70f,g+.84f,.13f,.28f,trim);
                    foreach(int q in new[]{-1,1}){Window(s,side,q*w*.43f,g+.14f,.15f,.36f,trim);Window(s,side,q*w*.43f,g+.82f,.15f,.30f,trim);}
                }
                foreach(float y in new[]{g,g+.72f})Course(s,y,.05f,.05f,trim,Masonry);
                Course(s,h-.03f,.06f,.07f,trim,Masonry);
                foreach(int q in new[]{-1,1})
                {
                    var tower=new Shell(q*(w/2-w*.09f),0,w*.18f,d+.03f);
                    mesh.Box(tower.X,h-.1f,0,tower.W,.52f,d*.98f,istria,Masonry);Row(tower,0,1,h+.10f,.13f,.24f,trim,null,0);Row(tower,1,1,h+.10f,.13f,.24f,trim,null,0);
                    foreach(int side in new[]{0,1,2,3})Swallowtails(new(tower.X,0,tower.W,d*.98f),side,h+.42f,.15f,istria.Lightened(.04f));
                }
                foreach(int side in new[]{0,1})Swallowtails(new(0,0,w*.64f,d*.92f),side,h+.03f,.15f,istria.Lightened(.04f));
                HipRoof(new(0,0,w*.64f,d*.86f),h+.02f,.36f,-.02f,roof);
                for(int side=2;side<4;side++){Row(s,side,3,.2f,.13f,.24f,trim);Row(s,side,3,g+.14f,.13f,.34f,trim);}
                break;
            }
            case 7:
            {
                // Confraternity house: pale stone front that ends in a round gable with a rose window.
                float h=1.72f;var body=Pick([new("a5654c"),new("b98a6a"),new("cdbb9c")]);
                mesh.Box(0,-.9f,0,w,h+.9f,d,body,body.R-body.B>.3f?Brick:Plaster);GableRoof(s,h,.72f,.08f,roof,body,Plaster,true);
                foreach(int side in new[]{0,1})
                {
                    var f=new Shell(0,0,w,d+.05f);
                    Panel(f,side,0,-.1f,w,h+.16f,.01f,istria,Masonry);
                    const int seg=12;float r=w/2;
                    for(int i=0;i<seg;i++)
                    {
                        float a=PI*i/seg,b=PI*(i+1)/seg;Vector3 A(float t,float k,float o)=>On(f,side,-r*k*Cos(t),h+.05f+r*.86f*k*Sin(t),o);
                        mesh.Face(A(b,1,.012f),A(a,1,.012f),A(a,0,.012f),A(a,0,.012f),istria,Masonry);
                        mesh.Face(A(a,.9f,.05f),A(b,.9f,.05f),A(b,1.05f,.05f),A(a,1.05f,.05f),istria.Lightened(.06f),Masonry);
                        mesh.Face(A(a,1.05f,.05f),A(b,1.05f,.05f),A(b,1.05f,-.16f),A(a,1.05f,-.16f),istria.Darkened(.08f),Masonry);
                        mesh.Face(A(a,1,-.15f),A(b,1,-.15f),A(b,0,-.15f),A(b,0,-.15f),istria.Darkened(.1f),Masonry);
                    }
                    Panel(f,side,0,h+.12f,.26f,.26f,.03f,new("29303a"));
                    Arch(f,side,0,-.08f,.34f,.66f,new("3a291d"),.04f,trim);
                    foreach(int q in new[]{-1,1}){Arch(f,side,q*w*.30f,.12f,.18f,.44f,new("2a2420"),.03f,trim);Arch(f,side,q*w*.30f,.94f,.20f,.48f,new("2a2420"),.03f,trim);for(float y=0;y<h;y+=.88f)Panel(f,side,q*(w/2-.06f),y,.09f,.84f,.045f,istria.Lightened(.05f),Masonry);}
                    Arch(f,side,0,.94f,.24f,.52f,new("2a2420"),.03f,trim);
                    Ledge(f,side,0,.82f,w,.06f,.07f,istria.Lightened(.05f),Masonry);Ledge(f,side,0,h,w+.06f,.07f,.09f,istria.Lightened(.05f),Masonry);
                }
                Row(s,2,3,.98f,.14f,.34f,trim);Row(s,3,3,.98f,.14f,.34f,trim);Row(s,2,3,.22f,.12f,.2f,trim);Row(s,3,3,.22f,.12f,.2f,trim);
                break;
            }
            case 8:
            {
                // Renaissance palace: pilasters, round-headed lights in pairs, a deep cornice and two obelisks.
                float each=.76f,h=.60f+2*each+.10f;var stone=R()<.65f?istria:Pick([new("c9b08c"),new("b98f76")]);
                mesh.Box(0,-.9f,0,w,h+.9f,d,stone,R()<.6f?Masonry:Plaster);mesh.Box(0,-.9f,0,w+.06f,1.46f,d+.06f,istria.Darkened(.05f),Masonry);
                foreach(int side in new[]{0,1})
                {
                    var foot=new Shell(0,0,w+.06f,d+.06f);int n=w>1.9f?4:3;
                    Arch(foot,side,0,-.1f,.34f,.60f,new("231c18"),.02f,trim);foreach(int q in new[]{-1,1})Window(foot,side,q*w*.32f,.16f,.16f,.22f,trim);
                    for(int f=0;f<2;f++)
                    {
                        float y=.60f+f*each;
                        for(int i=0;i<n;i++)
                        {
                            float u=((i+.5f)/n-.5f)*w*.92f;
                            foreach(int q in new[]{-1,1})Arch(s,side,u+q*.075f,y+.10f,.12f,.48f,new("2a2420"),.03f,trim);
                            Panel(s,side,u,y+.60f,.09f,.09f,.035f,trim);
                        }
                        for(int i=0;i<=n;i++)Panel(s,side,(i/(float)n-.5f)*w*.94f,y+.04f,.06f,each-.06f,.045f,trim,Masonry);
                    }
                }
                foreach(float y in new[]{.58f,.58f+each})Course(s,y,.06f,.07f,trim,Masonry);
                for(int side=2;side<4;side++)for(int f=0;f<2;f++)Row(s,side,Math.Max(2,(int)(d/.6f)),.74f+f*each,.14f,.40f,trim,null,.2f);
                Course(s,h-.02f,.10f,.14f,trim,Masonry);HipRoof(s,h+.08f,.34f,.06f,roof);
                foreach(int q in new[]{-1,1}){mesh.Box(q*w*.40f,h+.08f,d*.44f,.10f,.12f,.10f,trim,Masonry);mesh.Lathe(new(q*w*.40f,h+.20f,d*.44f),trim,Masonry,4,new(.05f,0),new(.005f,.36f));}
                Stack(w*.24f,h+.30f,-d*.18f);
                break;
            }
            case 9:
            {
                // Flat roofed house with a parapet, potted trees and a pergola on top.
                int floors=R()<.5f?3:2;float each=.62f,h=floors*each+.1f;
                mesh.Box(0,-.9f,0,w,h+.9f,d,wall,Plaster);mesh.Box(0,-.9f,0,w+.03f,1.02f,d+.03f,trim.Darkened(.14f),Masonry);
                for(int f=0;f<floors;f++)foreach(int side in new[]{0,1})
                {
                    int n=Math.Max(2,(int)(w/.44f));var leaf=Pick(Shutter);
                    for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*w*.92f;if(f==0&&i==0){Pane(s,side,u,-.05f,.26f,.54f,.03f,2,Wood);continue;}Window(s,side,u,f*each+.16f,.14f,.34f,trim,f>0?leaf:null);}
                }
                Row(s,2,2,each+.16f,.14f,.32f,trim);Row(s,3,2,each+.16f,.14f,.32f,trim);
                Terrace(s,h,trim,Masonry,new("a08d74"),.20f);
                float a=w*.28f,b=d*.26f;foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})mesh.Box(i*a,h,j*b,.05f,.62f,.05f,Wood);
                for(int i=0;i<6;i++)mesh.Box(((i+.5f)/6-.5f)*a*2.2f,h+.62f,0,.035f,.035f,b*2.3f,Wood);
                for(int i=0;i<9;i++)mesh.Dome(new(R(-a,a),h+.62f,R(-b,b)),R(.10f,.19f),R(.08f,.14f),new Color("5d7336").Darkened(R(0,.25f)),Cloth,7,2);
                foreach(int q in new[]{-1,1}){mesh.Lathe(new(q*w*.38f,h,d*.36f),new("a0603f"),Clay,8,new(.06f,0),new(.09f,.12f));mesh.Dome(new(q*w*.38f,h+.12f,d*.36f),.12f,.22f,new("4f6a35"),Cloth,7,3);}
                break;
            }
            default:
            {
                // Store house on the water: blind brick walls, great arched doors and a broad gable.
                float h=R(1.0f,1.25f);var brick=Pick([new("a5654c"),new("96583f"),new("b37a5c")]);
                mesh.Box(0,-.9f,0,w,h+.9f,d,brick,Brick);mesh.Box(0,-.9f,0,w+.04f,.98f,d+.04f,trim.Darkened(.15f),Masonry);GableRoof(s,h,.55f,.10f,roof,brick,Brick,true);
                int n=w>1.6f?3:2;
                foreach(int side in new[]{0,1})
                {
                    for(int i=0;i<n;i++)Arch(s,side,((i+.5f)/n-.5f)*w*.94f,-.08f,w/n*.62f,.72f,R()<.5f?new("4a3525"):new("2a221c"),.03f,trim);
                    Panel(s,side,0,h+.06f,.24f,.24f,.03f,Dark);Ledge(s,side,0,h-.06f,w,.05f,.05f,trim);
                }
                for(int side=2;side<4;side++){int m=Math.Max(2,(int)(d/.6f));for(int i=0;i<=m;i++)Panel(s,side,(i/(float)m-.5f)*d*.96f,-.1f,.09f,h+.05f,.05f,brick.Lightened(.05f),Brick);Row(s,side,m,.52f,.14f,.18f,trim,null,.2f);}
                break;
            }
        }
    }

    // The arsenal: a crenellated court of long ship sheds with a gate between two towers.
    private void Arsenal(float x,float z,float yaw)
    {
        var brick=new Color("9c5f48");var stone=new Color("ddd6c6");
        Claim(x,z,yaw,8.6f,8.4f);mesh.At(Surface(x,z),yaw);
        for(int i=0;i<4;i++)
        {
            var hall=new Shell((i-1.5f)*2.0f,-.5f,1.96f,5.6f);var c=brick.Lightened(.05f*(i%2));
            mesh.Box(hall.X,-.8f,hall.Z,hall.W,2.1f,hall.D,c,Brick);GableRoof(hall,1.3f,.62f,.06f,VeniceRoof[i*2%VeniceRoof.Length],c,Brick,true);
            foreach(int side in new[]{0,1}){Arch(hall,side,0,-.05f,1.30f,1.10f,new("241d19"),.03f,stone);Panel(hall,side,0,1.42f,.24f,.24f,.03f,Dark);}
        }
        void Wall(float ax,float az,float bx,float bz)
        {
            float l=Abs(bx-ax)+Abs(bz-az);bool along=ax!=bx;var s=new Shell((ax+bx)/2,(az+bz)/2,along?l:.24f,along?.24f:l);
            mesh.Box(s.X,-.8f,s.Z,s.W,1.75f,s.D,brick,Brick);Swallowtails(s,along?0:2,.95f,.15f,stone);
        }
        Wall(-4.2f,4.1f,-1.2f,4.1f);Wall(1.2f,4.1f,4.2f,4.1f);Wall(-4.2f,-4.0f,-4.2f,4.1f);Wall(4.2f,-4.0f,4.2f,4.1f);
        foreach(int q in new[]{-1,1})
        {
            var t=new Shell(q*1.0f,4.1f,.86f,.86f);mesh.Box(t.X,-.8f,t.Z,.86f,3.3f,.86f,brick,Brick);Course(t,2.42f,.08f,.06f,stone,Masonry);
            for(int side=0;side<4;side++){Swallowtails(t,side,2.5f,.16f,stone);Window(t,side,0,1.6f,.14f,.3f,stone);}
        }
        var gate=new Shell(0,4.1f,1.2f,.34f);mesh.Box(0,-.8f,4.1f,1.2f,2.3f,.34f,stone,Masonry);foreach(int side in new[]{0,1})Arch(gate,side,0,-.05f,.66f,1.05f,new("3a291d"),.03f,stone.Lightened(.05f));GableRoof(gate,1.5f,.9f,.05f,stone,stone,Masonry,true,Lead);
        // Timber and a hull on the stocks in the yard.
        for(int i=0;i<10;i++)mesh.Box(-2.6f+R(-.7f,.7f),i/4*.12f,3.0f+(i%4)*.14f,1.4f,.10f,.11f,Pick([new("9a7a52"),new("83633f"),new("b08d60")]));
        Stamp(mask,new(x,z),5,2);
    }

    // ---- Amsterdam ----
    private void DutchMore(int form,float w,float d,float wealth)
    {
        var wall=Pick(DutchBrick);var trim=new Color("ddd3bf");var roof=Pick(DutchRoof);var s=new Shell(0,0,w,d);int tile=roof.R>roof.B*1.35f?DarkTile:Slate;
        void Casement(Shell t,int side,float u,float y,float a,float h,Color? leaf=null)
        {
            Window(t,side,u,y,a,h,trim);Panel(t,side,u,y+h*.56f,a+.02f,.026f,.03f,trim);Panel(t,side,u,y,.024f,h,.03f,trim);
            if(leaf is Color c)foreach(int q in new[]{-1,1})Panel(t,side,u+q*a*.76f,y,a*.48f,h*.52f,.03f,c);
            Ledge(t,side,u,y-.045f,a+.10f,.035f,.045f,trim);
        }
        Color? Leaves()=>R()<.6f?Pick([new("7c3328"),new("3f5a4a"),new("2f4a5c"),new("6a5a3a")]):null;
        switch(form)
        {
            case 5:
            {
                // Banded front: brick laced with white stone, a stepped gable under a small pediment.
                int floors=wealth>.4f||R()<.4f?3:2;float each=.70f,h=floors*each+.04f,pitch=1.45f,rise=w/2*pitch;var leaf=Leaves();
                mesh.Box(0,-.9f,0,w,h+.9f,d,wall,Brick);mesh.Box(0,-.9f,0,w+.03f,.98f,d+.03f,new("8f8a80"),Masonry);GableRoof(s,h,pitch,.05f,roof,wall,Brick,true,tile,-.02f);
                foreach(int side in new[]{0,1})
                {
                    float z=(side==0?1:-1)*(d/2+.005f);const int steps=5;
                    for(int i=0;i<steps;i++)
                    {
                        float sw=w*(1-i/(steps+.6f))+.05f,sh=rise/steps;mesh.Box(0,h+i*sh,z,sw,sh+.06f,.12f,wall,Brick);mesh.Box(0,h+i*sh+sh*.45f,z,sw+.01f,.045f,.13f,trim);
                        foreach(int q in new[]{-1,1})mesh.Lathe(new(q*(sw/2-.05f),h+(i+1)*sh+.05f,z),trim,Masonry,6,new(.05f,0),new(.055f,.06f),new(.01f,.15f));
                    }
                    var top=new Shell(0,0,w,d+.13f);
                    foreach(int q in new[]{-1,1})mesh.Beam(new(q*w*.17f,h+rise+.05f,z),new(0,h+rise+.22f,z),.07f,trim);
                    Casement(top,side,0,h+rise*.10f,.21f,.30f,leaf);Casement(top,side,0,h+rise*.52f,.15f,.20f);
                    int n=w>1.3f?3:2;
                    for(int f=0;f<floors;f++)
                    {
                        foreach(float k in new[]{.22f,.46f,.70f})Panel(s,side,0,f*each+k*each,w,.04f,.010f,trim);
                        Ledge(s,side,0,f*each+each-.03f,w,.05f,.045f,trim);
                        for(int i=0;i<n;i++)
                        {
                            float u=((i+.5f)/n-.5f)*w*.90f;
                            if(f==0&&i==n-1){Arch(s,side,u,-.05f,.28f,.56f,new("3a4a3c"),.03f,trim);continue;}
                            Casement(s,side,u,f*each+.14f,.19f,.38f,leaf);
                        }
                    }
                }
                Row(s,2,2,.2f,.14f,.26f,trim,null,.6f);Row(s,3,2,.2f,.14f,.26f,trim,null,.6f);mesh.Box(0,h+rise-.12f,-d*.2f,.20f,.44f,.26f,wall,Brick);Hearth(.3f,0,h+rise+.36f,-d*.2f);
                break;
            }
            case 6:
            {
                // A low row under one long roof, a door and a chimney for every tenant.
                float h=R(.72f,.84f),pitch=R(1.05f,1.25f),rise=d/2*pitch;var face=R()<.4f?new Color("d6c8aa"):wall;int n=Math.Max(2,(int)(w/.62f));var leaf=Leaves()??new("3f5a4a");
                mesh.Box(0,-.9f,0,w,h+.9f,d,face,face==wall?Brick:Plaster);GableRoof(s,h,pitch,.10f,roof,wall,Brick,false,tile);
                for(int i=0;i<n;i++)
                {
                    float u=((i+.5f)/n-.5f)*w;
                    foreach(int side in new[]{0,1}){Pane(s,side,u-.15f,-.05f,.20f,.50f,.025f,2,leaf);Casement(s,side,u+.12f,.16f,.18f,.30f,leaf);}
                    foreach(int q in new[]{1,-1}){var box=new Shell(u,q*d*.29f,.30f,d*.30f);mesh.Box(u,h,box.Z,.30f,.42f,box.D,wall,Brick);Casement(box,q>0?0:1,0,h+.16f,.16f,.20f);GableRoof(box,h+.42f,.9f,.04f,roof,wall,Brick,true,tile);}
                    if(i<n-1||n==2){float c=((i+1f)/n-.5f)*w;if(Abs(c)<w/2-.05f){mesh.Box(c,h+rise-.18f,0,.17f,.46f,.22f,wall.Darkened(.1f),Brick);Hearth(.35f,c,h+rise+.34f,0);}}
                }
                break;
            }
            case 7:
            {
                // Brewery: a broad block under a hipped roof with a louvre, tall stacks and cart doors.
                float each=.62f,h=2*each+.1f;var dark=wall.Darkened(.10f);
                mesh.Box(0,-.9f,0,w,h+.9f,d,dark,Brick);mesh.Box(0,-.9f,0,w+.04f,1.0f,d+.04f,new("8f8a80"),Masonry);HipRoof(s,h,1.05f,.10f,roof,tile);
                float rise=(Min(w,d)/2+.1f)*1.05f;int n=Math.Max(3,(int)(w/.5f));
                foreach(int side in new[]{0,1})for(int i=0;i<n;i++)
                {
                    float u=((i+.5f)/n-.5f)*w*.94f;
                    if(i==n/2)Arch(s,side,u,-.06f,.42f,.62f,new("4a3525"),.03f,trim);else Arch(s,side,u,.16f,.22f,.32f,Dark,.02f,trim);
                    Casement(s,side,u,each+.16f,.18f,.28f);
                }
                for(int side=2;side<4;side++)Row(s,side,3,each+.16f,.15f,.28f,trim);
                Course(s,each+.02f,.05f,.04f,trim);Course(s,h-.04f,.06f,.06f,trim);
                var cap=new Shell(0,0,.44f,.34f);mesh.Box(0,h+rise-.18f,0,.44f,.36f,.34f,Wood);for(int side=0;side<2;side++)for(int k=0;k<3;k++)Ledge(cap,side,0,h+rise-.02f+k*.07f,.40f,.02f,.03f,trim);HipRoof(cap,h+rise+.18f,.8f,.05f,roof,tile);
                foreach(int q in new[]{-1,1}){mesh.Box(q*w*.36f,h-.1f,-d*.24f,.26f,1.25f,.28f,dark,Brick);mesh.Box(q*w*.36f,h+1.15f,-d*.24f,.33f,.07f,.35f,trim);Hearth(.9f,q*w*.36f,h+1.26f,-d*.24f);}
                break;
            }
            default:
            {
                // Corner house with an eight-sided stair tower under a lead cap.
                float each=.70f,h=2*each+.05f,pitch=1.3f,rise=w/2*pitch;var leaf=Leaves();float e=R()<.5f?-1:1;
                mesh.Box(0,-.9f,0,w,h+.9f,d,wall,Brick);mesh.Box(0,-.9f,0,w+.03f,.98f,d+.03f,new("8f8a80"),Masonry);GableRoof(s,h,pitch,.05f,roof,wall,Brick,true,tile,-.02f);
                foreach(int side in new[]{0,1})
                {
                    float z=(side==0?1:-1)*(d/2+.005f);const int steps=6;
                    for(int i=0;i<steps;i++){float sw=w*(1-i/(float)steps)+.05f,sh=rise/steps;mesh.Box(0,h+i*sh,z,sw,sh+.10f,.12f,wall,Brick);mesh.Box(0,h+(i+1)*sh+.09f,z,sw+.03f,.03f,.15f,trim);}
                    for(int f=0;f<2;f++)for(int i=0;i<2;i++)Casement(s,side,(i-.5f)*w*.42f,f*each+.15f,.20f,.38f,leaf);
                    Casement(new(0,0,w,d+.13f),side,0,h+.14f,.20f,.28f,leaf);Ledge(s,side,0,each+.02f,w,.045f,.035f,trim);
                }
                var foot=new Vector3(e*w*.44f,-.8f,d*.44f);float tall=h+rise*.62f+.8f;
                mesh.Lathe(foot,wall.Lightened(.05f),Brick,8,new(.29f,0),new(.29f,tall));foreach(float y in new[]{each+.8f,h+.8f,tall})mesh.Lathe(foot,trim,Masonry,8,new(.29f,y-.05f),new(.33f,y-.03f),new(.33f,y+.02f),new(.29f,y+.03f));
                mesh.Lathe(foot+Vector3.Up*tall,new("77868a"),Lead,8,new(.34f,0),new(.32f,.12f),new(.20f,.28f),new(.16f,.40f),new(.20f,.48f),new(.10f,.62f),new(.01f,.90f));Finial(foot+Vector3.Up*(tall+.86f),.26f,false);
                for(int k=0;k<4;k++){float a=e>0?PI*(.1f+.13f*k):PI*(.9f-.13f*k);var v=new Vector3(Cos(a),0,Sin(a))*.285f;mesh.Beam(foot+v+Vector3.Up*(1.0f+k*.42f),foot+v+Vector3.Up*(1.26f+k*.42f),.10f,Dark);}
                mesh.Box(0,h+rise-.12f,-d*.2f,.20f,.44f,.26f,wall,Brick);Hearth(.3f,0,h+rise+.36f,-d*.2f);
                break;
            }
        }
    }

    // Round harbour tower of the old town wall under a steep slate cone.
    private void WeepersTower(float x,float z)
    {
        var brick=new Color("8a5141");var stone=new Color("cfc4ae");
        Claim(x,z,0,3.0f,3.0f);mesh.At(Surface(x,z));
        mesh.Lathe(new(0,-1.6f,0),new("8f8a80"),Rubble,20,new(1.42f,0),new(1.34f,1.9f));
        mesh.Lathe(new(0,.2f,0),brick,Brick,20,new(1.30f,0),new(1.24f,2.5f));
        foreach(float y in new[]{1.05f,1.95f,2.70f})mesh.Lathe(new(0,y,0),stone,Masonry,20,new(1.24f,0),new(1.32f,.02f),new(1.32f,.09f),new(1.24f,.11f));
        for(int i=0;i<16;i++)foreach(var (y,h) in new[]{(1.30f,.34f),(2.18f,.30f)}){float a=Tau*i/16;var v=new Vector3(Cos(a),0,Sin(a))*1.265f;if((i+(int)y)%2==0)mesh.Beam(v+Vector3.Up*y,v+Vector3.Up*(y+h),.17f,Dark);}
        mesh.Lathe(new(0,2.80f,0),new("565c60"),Slate,20,new(1.42f,0),new(1.05f,.62f),new(.02f,2.5f));Finial(new(0,5.2f,0),.5f,false);
        for(int i=0;i<4;i++){float a=Tau*i/4+.4f;var v=new Vector3(Cos(a),0,Sin(a));mesh.Box(v.X*.98f,3.15f,v.Z*.98f,.30f,.34f,.30f,stone,Masonry);mesh.Lathe(new(v.X*.98f,3.49f,v.Z*.98f),new("565c60"),Slate,4,new(.26f,0),new(.01f,.34f));}
        Stamp(mask,new(x,z),2.2f,2);
    }

    // A ship on the stocks: keel, frames, half her planking, and the scaffold round her.
    private void Shipyard(float x,float z,float yaw)
    {
        Claim(x,z,yaw,5.0f,9.0f);var at=Surface(x,z);mesh.At(at,yaw);
        var oak=new Color("a88455");const float len=3.2f;
        Vector3 Rib(float u,int side,float v){float beam=1.05f*Pow(Max(.02f,1-Pow(Abs(u),2.6f)),.6f);return new(side*beam*Pow(Sin(v*PI/2),.62f),.42f+1.45f*v*v+.30f*Pow(Abs(u),3),u*len);}
        mesh.Beam(new(0,.36f,-len),new(0,.36f,len),.16f,oak.Darkened(.2f));
        for(float k=-len;k<=len;k+=.55f)mesh.Box(0,-.3f,k,.44f,.60f,.16f,new("6e5a42"));
        for(int i=0;i<=22;i++)foreach(int q in new[]{-1,1})
        {
            float u=i/11f-1;for(int k=0;k<6;k++)mesh.Beam(Rib(u,q,k/6f),Rib(u,q,(k+1)/6f),.06f,oak);
            if(i<22)for(int k=0;k<4;k++){float n=u+1/11f;if(k<3||i>8)mesh.Face(Rib(u,q,k*.16f),Rib(n,q,k*.16f),Rib(n,q,(k+1)*.16f),Rib(u,q,(k+1)*.16f),oak.Darkened(.05f+.05f*(k%2)));}
            if(i<22)mesh.Beam(Rib(u,q,1),Rib(u+1/11f,q,1),.07f,oak.Darkened(.1f));
        }
        mesh.Beam(new(0,.36f,-len),new(0,2.4f,-len-.55f),.14f,oak);mesh.Beam(new(0,.36f,len),new(0,2.3f,len+.2f),.14f,oak);
        for(float k=-2.8f;k<=2.9f;k+=1.1f)foreach(int q in new[]{-1,1})
        {
            mesh.Beam(new(q*1.5f,-.2f,k),new(q*1.45f,2.1f,k),.06f,Wood);if(k<2)foreach(float y in new[]{.9f,1.7f})mesh.Box(q*1.42f,y,k+.55f,.34f,.05f,1.12f,new("9a7a52"));
            mesh.Beam(new(q*1.5f,-.1f,k),new(q*.9f,.95f,k),.05f,Wood);
        }
        for(int stack=0;stack<3;stack++)for(int i=0;i<9;i++)mesh.Box(-2.1f+(i%3)*.17f,i/3*.13f,-3+stack*2.6f,.15f,.12f,R(1.4f,2.0f),Pick([new("b08d60"),new("9a7a52"),new("8a6844")]));
        var shed=new Shell(2.1f,-2.4f,.95f,3.2f);foreach(int i in new[]{-1,1})for(int j=0;j<4;j++)mesh.Box(shed.X+i*.44f,-.2f,shed.Z+(j-1.5f)*1.0f,.07f,1.1f,.07f,Wood);GableRoof(shed,.9f,.8f,.12f,new("8a5a42"),Wood,0,true,DarkTile);
        Stamp(mask,new(x,z),4.5f,0);
        for(int i=0;i<16;i++){var p=new Vector2(R(-2.2f,2.2f),R(-4,4)).Rotated(-yaw);Person(x+p.X,z+p.Y);}
    }
}
