using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Monuments of Lisbon around 1600. Fronts of churches look towards local +z.
internal sealed partial class Port
{
    private static readonly Color LisbonLead=new("7f8a8c"),Opened=new("26241f");

    // Four-sided body of changing width: domes and spires over square towers. Points give half width and height.
    private void Square(Vector3 p,Color tint,int layer,params Vector2[] profile)
    {
        for(int k=0;k+1<profile.Length;k++)
        {
            float a=profile[k].X,b=profile[k+1].X,y=profile[k].Y,t=profile[k+1].Y;
            Vector3 P(float r,float h,int i)=>p+new Vector3(i is 1 or 2?r:-r,h,i<2?r:-r);
            for(int i=0;i<4;i++){mesh.Face(P(a,y,i),P(a,y,(i+1)%4),P(b,t,(i+1)%4),P(b,t,i),tint,layer);if(a+b>.05f&&t>y)mesh.Beam(P(a,y,i),P(b,t,i),.035f,tint.Lightened(.08f));}
        }
    }
    private void Balustrade(Shell s,float y,Color stone,float h=.17f)
    {
        for(int side=0;side<4;side++)
        {
            float len=side<2?s.W:s.D;int n=Math.Max(3,(int)(len/.13f));
            for(int i=0;i<=n;i++){var p=On(s,side,(i/(float)n-.5f)*(len-.06f),y,-.04f);bool pier=i%5==0;mesh.Box(p.X,y,p.Z,pier?.07f:.030f,h,pier?.07f:.030f,stone);}
            var a=On(s,side,-len/2,y+h,-.04f);var b=On(s,side,len/2,y+h,-.04f);mesh.Beam(a,b,.05f,stone.Lightened(.05f));
        }
    }
    // Window of the new Roman fashion under a small pediment.
    private void Aedicule(Shell s,int side,float u,float y,float w,float h,bool bow)
    {
        Panel(s,side,u,y-.04f,w+.10f,h+.08f,.018f,Lioz);Pane(s,side,u,y,w,h,.030f,0,Lioz);Panel(s,side,u,y,.020f,h,.036f,new("6a5a48"));Panel(s,side,u,y+h*.62f,w,.020f,.036f,new("6a5a48"));
        Ledge(s,side,u,y-.06f,w+.16f,.035f,.055f,Lioz);Ledge(s,side,u,y+h+.04f,w+.18f,.035f,.065f,Lioz);
        if(!bow){Vector3 a=On(s,side,u-w*.5f-.08f,y+h+.075f,.045f),b=On(s,side,u+w*.5f+.08f,y+h+.075f,.045f),c=On(s,side,u,y+h+.075f+w*.36f,.045f);mesh.Face(a,b,c,c,Lioz,Masonry);mesh.Beam(a,c,.03f,Lioz);mesh.Beam(b,c,.03f,Lioz);}
        else for(int i=0;i<5;i++){float p=PI*(i+.5f)/5;var a=On(s,side,u+Cos(PI*i/5)*(w*.5f+.06f),y+h+.075f+Sin(PI*i/5)*w*.26f,.045f);var b=On(s,side,u+Cos(PI*(i+1)/5)*(w*.5f+.06f),y+h+.075f+Sin(PI*(i+1)/5)*w*.26f,.045f);mesh.Beam(a,b,.035f,Lioz);}
    }

    // The river palace: a long arcaded gallery running down to the water and at its end the square tower that Terzi raised
    // for Philip, five storeys under a leaden dome. Local +z faces the square, local -x the river.
    private void RiverPalace(float x,float z,float yaw,float length)
    {
        const float d=1.55f,each=.86f,t=2.5f;var wall=new Color("d8caac");var tile=new Color("a85f42");
        ArcadeRange(x,z,yaw,length,d,3,each,wall,Lioz,Plaster,tile);
        mesh.At(Surface(x,z),yaw);var range=new Shell(0,0,length,d);float h=3*each;
        // Dormers and chimneys over the gallery, a clock over the middle.
        for(int i=0;i<5;i++){float u=((i+.5f)/5-.5f)*length*.92f;var s=new Shell(u,d*.20f,.38f,.44f);mesh.Box(u,h,s.Z,.38f,.40f,.44f,wall,Plaster);Pane(s,0,0,h+.12f,.18f,.22f,.02f,0,Lioz);GableRoof(s,h+.40f,.7f,.05f,tile,wall,Plaster,true,verge:.04f);if(i%2==0)Chimney(u+.5f,h+.26f,-d*.2f,wall,.5f);}
        // The tower.
        float tx=-(length/2+t/2-.10f),tz=.30f;var tower=new Shell(tx,tz,t,t);float f=.90f,top=5*f;
        mesh.Box(tx,-2.4f,tz,t+.30f,2.75f,t+.30f,Lioz.Darkened(.08f),Masonry);mesh.Box(tx,0,tz,t,top,t,wall.Lightened(.02f),Masonry);
        for(int k=0;k<5;k++)
        {
            float y=k*f;Course(tower,y+f-.07f,.07f,.07f,Lioz,Masonry);
            for(int side=0;side<4;side++)
            {
                for(int i=0;i<4;i++)Panel(tower,side,(i/3f-.5f)*(t-.16f),y+.02f,.13f,f-.10f,.030f,Lioz,Masonry);
                for(int i=0;i<3;i++)
                {
                    float u=((i+.5f)/3-.5f)*(t-.16f);
                    if(k==0)Arch(tower,side,u,.32f,.36f,.48f,Opened,.03f,Lioz.Lightened(.05f));else{Aedicule(tower,side,u,y+.20f,.25f,.42f,(k+i)%2==0);if(k is 1 or 3)LisbonBalcony(tower,side,u,y+.17f,.42f,.2f,false,new("4a4a46"));}
                }
            }
        }
        mesh.Box(tx,top,tz,t+.22f,.10f,t+.22f,Lioz.Lightened(.05f),Masonry);Balustrade(new(tx,tz,t+.14f,t+.14f),top+.10f,Lioz,.22f);
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){var p=new Vector3(tx+i*t*.49f,top+.10f,tz+j*t*.49f);mesh.Box(p.X,p.Y,p.Z,.26f,.62f,.26f,Lioz,Masonry);Square(p+Vector3.Up*.62f,LisbonLead,Lead,new(.17f,0),new(.16f,.10f),new(.10f,.22f),new(.02f,.32f));Finial(p+Vector3.Up*.92f,.36f,false);}
        float r=t*.44f;mesh.Box(tx,top+.10f,tz,r*2,.34f,r*2,wall,Masonry);
        Square(new(tx,top+.44f,tz),LisbonLead,Lead,new(r*1.07f,0),new(r*1.05f,.09f),new(r*.99f,.34f),new(r*.86f,.68f),new(r*.66f,.98f),new(r*.42f,1.18f),new(r*.22f,1.27f));
        for(int side=0;side<4;side++){var p=On(tower,side,0,top+.66f,-t*.05f);var s=new Shell(p.X,p.Z,.34f,.34f);mesh.Box(p.X,p.Y-.18f,p.Z,.34f,.46f,.34f,Lioz,Masonry);Arch(s,side,0,p.Y-.10f,.17f,.30f,Opened,.02f);HipRoof(s,p.Y+.28f,.9f,.04f,LisbonLead,Lead);}
        mesh.Lathe(new(tx,top+1.66f,tz),Lioz,Masonry,8,new(r*.24f,0),new(r*.20f,.42f),new(r*.27f,.46f));mesh.Dome(new(tx,top+2.10f,tz),r*.25f,.24f,LisbonLead,Lead,12,4);Finial(new(tx,top+2.32f,tz),.62f,false);
        var flag=new Vector3(tx,top+2.9f,tz);mesh.Beam(flag,flag+Vector3.Up*.7f,.03f,Gilding);
        Stamp(mask,new(x,z),4.5f,2);
    }

    // Parish and convent churches of the city: a limewashed box with stone corners, a portal, high windows, a gable and bell towers with
    // pointed caps. Towers: 0 a bell wall, 1 or 2 towers.
    private void LisbonChurch(float x,float z,float yaw,float k,int towers,Color wall,Color roof,bool stone=false,bool dome=false)
    {
        mesh.At(Surface(x,z),yaw);float w=1.35f*k,l=3.0f*k,h=1.42f*k;int skin=stone?Masonry:Plaster;var nave=new Shell(0,0,w,l);
        mesh.Box(0,-1.5f,0,w+.06f,1.64f,l+.06f,LiozOld,Masonry);mesh.Box(0,-1.2f,0,w,1.2f+h,l,wall,skin);Quoins(nave,.1f,h,Lioz);GableRoof(nave,h,.52f,.09f,roof,wall,skin,true,verge:.0f);
        // Side chapels under a lower roof, high windows over them.
        foreach(int q in new[]{-1,1})
        {
            float a=.42f*k,xo=q*(w/2+a),xi=q*w/2,y0=h*.52f,y1=h*.68f,e=l*.42f;mesh.Box(q*(w/2+a/2),-1.2f,-l*.02f,a,1.2f+y0,e*2,wall,skin);
            if(q>0)mesh.Face(new(xo+.06f,y0-.02f,e),new(xo+.06f,y0-.02f,-e),new(xi,y1,-e),new(xi,y1,e),roof,Tile);else mesh.Face(new(xo-.06f,y0-.02f,-e),new(xo-.06f,y0-.02f,e),new(xi,y1,e),new(xi,y1,-e),roof,Tile);
            var aisle=new Shell(q*(w/2+a/2),-l*.02f,a,e*2);int side=q>0?2:3,n=stone?6:4;
            for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*l*.80f;Panel(nave,side,u,h*.74f,.17f*k,h*.20f,.016f,Lioz);Pane(nave,side,u,h*.76f,.12f*k,h*.16f,.026f,0,Lioz);if(i%2==0){Panel(aisle,side,u,h*.22f,.17f*k,h*.18f,.016f,Lioz);Pane(aisle,side,u,h*.235f,.12f*k,h*.145f,.026f,0,Lioz);}}
            for(int i=0;i<=n;i++){var p=On(aisle,side,(i/(float)n-.5f)*e*2,0,.04f);mesh.Box(p.X,-.6f,p.Z,.10f*k,.6f+y0,.10f*k,Lioz,Masonry);}
        }
        // Choir.
        var choir=new Shell(0,-l/2-.42f*k,w*.74f,.90f*k);mesh.Box(0,-1.2f,choir.Z,choir.W,1.2f+h*.80f,choir.D,wall,skin);Quoins(choir,.1f,h*.80f,Lioz);HipRoof(choir,h*.80f,.52f,.08f,roof);
        // Front.
        float wide=towers==2?w+.96f*k:w;var front=new Shell(0,l/2,wide,.16f);if(stone){mesh.Box(0,-1.2f,front.Z,wide,1.2f+h*1.02f,.20f,wall,Masonry);front=front with{D=.20f};}
        int doors=stone?3:1;for(int i=0;i<doors;i++){float u=(i-(doors-1)/2f)*w*.42f;Arch(front,0,u,-.04f,(doors==3?.24f:.34f)*k,h*.42f,new("4c3322"),.05f,Lioz.Lightened(.05f));Ledge(front,0,u,h*.47f,(doors==3?.36f:.56f)*k,.05f,.09f,Lioz);}
        for(int i=-1;i<=1;i++)Aedicule(front,0,i*w*.30f,h*.58f,.19f*k,h*.22f,i==0);
        for(int i=0;i<(stone?6:4);i++)Panel(front,0,(i/(stone?5f:3f)-.5f)*(wide-.14f*k),.02f,.12f*k,h*.99f,.028f,Lioz,Masonry);
        Ledge(front,0,0,h-.05f,wide+.08f,.08f,.10f,Lioz,Masonry);Ledge(front,0,0,h*.50f,wide,.04f,.05f,Lioz,Masonry);
        if(!stone)
        {
            // Gable with an oculus between scrolls.
            float rise=w*.42f;Vector3 P(float u,float v)=>On(front,0,u,h+.03f+v,.02f);mesh.Face(P(-w*.34f,0),P(w*.34f,0),P(w*.30f,rise*.66f),P(-w*.30f,rise*.66f),wall,skin);mesh.Face(P(-w*.34f,rise*.66f),P(w*.34f,rise*.66f),P(0,rise*1.28f),P(0,rise*1.28f),wall,skin);
            foreach(int q in new[]{-1,1}){mesh.Beam(P(q*w*.36f,rise*.66f),P(0,rise*1.30f),.06f,Lioz);for(int i=0;i<4;i++){float a=i/4f*PI/2,b=(i+1)/4f*PI/2;mesh.Beam(P(q*(w*.50f-w*.18f*Sin(a)),rise*.60f*(1-Cos(a))),P(q*(w*.50f-w*.18f*Sin(b)),rise*.60f*(1-Cos(b))),.06f,Lioz);}}
            var o=P(0,rise*.40f);for(int i=0;i<10;i++){float a=Tau*i/10,b=Tau*(i+1)/10,r=.11f*k;Vector3 C(float t,float m)=>o+new Vector3(Cos(t)*r*m,Sin(t)*r*m,.015f);mesh.Face(C(a,1),C(b,1),C(0,0),C(0,0),Glass);mesh.Beam(C(a,1.1f),C(b,1.1f),.035f,Lioz);}
            var c=P(0,rise*1.30f);mesh.Beam(c,c+Vector3.Up*.30f*k,.035f,Lioz);mesh.Beam(c+new Vector3(-.08f*k,.20f*k,0),c+new Vector3(.08f*k,.20f*k,0),.035f,Lioz);
        }
        else{Balustrade(new(0,l/2,wide,.24f),h+.04f,Lioz,.20f);foreach(float u in new[]{-.30f,-.10f,.10f,.30f}){var p=On(front,0,u*wide,h+.26f,-.05f);mesh.Lathe(p,Lioz,Masonry,6,new(.04f,0),new(.055f,.10f),new(.03f,.20f),new(.045f,.24f),new(.01f,.30f));}}
        void Belfry(float u,float side)
        {
            float t=(stone?.62f:.50f)*k,up=h*(stone?1.62f:1.42f);var s=new Shell(u,l/2-t/2+.05f,t,t);mesh.Box(u,-1.2f,s.Z,t,1.2f+up,t,wall,skin);Quoins(s,.1f,up,Lioz);
            foreach(float y in new[]{h*.99f,up-.05f})Course(s,y,.06f,.06f,Lioz,Masonry);for(int q=0;q<4;q++)Arch(s,q,0,h*1.10f,t*.42f,up-h*1.20f,Opened,.02f,Lioz);
            if(stone){Balustrade(new(u,s.Z,t+.04f,t+.04f),up,Lioz,.12f);mesh.Lathe(new(u,up,s.Z),Lioz,Masonry,8,new(t*.36f,0),new(t*.34f,.22f*k),new(t*.40f,.25f*k));mesh.Dome(new(u,up+.24f*k,s.Z),t*.38f,t*.42f,Lioz,Masonry,12,5);Finial(new(u,up+.24f*k+t*.42f,s.Z),.34f*k,false);}
            else{Square(new(u,up,s.Z),roof,Tile,new(t*.56f,0),new(t*.44f,.10f*k),new(.02f,.62f*k));Finial(new(u,up+.58f*k,s.Z),.26f*k,false);foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})Pinnacle(u+i*t*.44f,up,s.Z+j*t*.44f,.035f*k,.20f*k,Lioz);}
        }
        if(towers==2){Belfry(-w/2-.22f*k,-1);Belfry(w/2+.22f*k,1);}else if(towers==1)Belfry(-w/2-.18f*k,-1);
        else
        {
            var s=new Shell(w*.42f,l*.32f,.52f*k,.16f*k);mesh.Box(s.X,h*.8f,s.Z,s.W,h*.62f,s.D,wall,skin);foreach(int q in new[]{0,1})foreach(int i in new[]{-1,1})Arch(s,q,i*.12f*k,h*1.04f,.14f*k,.26f*k,Opened,.015f,Lioz);GableRoof(s,h*1.42f,.6f,.03f,roof,wall,skin,true,verge:.02f);
        }
        if(dome){float dz=-l*.24f,r=w*.50f;mesh.Lathe(new(0,h*1.05f,dz),wall,Masonry,16,new(r,0),new(r,.62f*k),new(r*1.10f,.66f*k),new(r*1.10f,.72f*k));for(int i=0;i<8;i++){float a=Tau*(i+.5f)/8;mesh.Box(r*1.0f*Cos(a),h*1.05f+.20f*k,dz+r*1.0f*Sin(a),.10f,.34f*k,.10f,Glass);}mesh.Dome(new(0,h*1.05f+.72f*k,dz),r*1.02f,r*.96f,LisbonLead,Lead,20,7);mesh.Lathe(new(0,h*1.05f+.70f*k+r*.96f,dz),Lioz,Masonry,8,new(r*.20f,0),new(r*.18f,.22f*k),new(r*.24f,.24f*k),new(.01f,.40f*k));}
        Stamp(mask,new(x,z),l*.9f,2);
    }
    // House of friars: church, a cloister at its flank and two ranges of cells.
    private void Friary(float x,float z,float yaw,float k,int towers,Color wall,bool stone=false,bool dome=false,int hand=1)
    {
        var roof=Pick(BarrelTile,.06f);LisbonChurch(x,z,yaw,k,towers,wall,roof,stone,dome);FriarsCourt(x,z,yaw,k,wall,roof,hand);
    }
    // Cloister at the flank of a church and the ranges round it.
    private void FriarsCourt(float x,float z,float yaw,float k,Color wall,Color roof,int hand)
    {
        Vector2 At(float u,float v)=>new(x+u*Cos(yaw)+v*Sin(yaw),z-u*Sin(yaw)+v*Cos(yaw));float c=2.3f*k,u0=hand*(.68f+.44f)*k+hand*c/2;
        var a=At(u0,1.05f*k);var b=At(u0,-1.05f*k);var e=At(u0+hand*(c/2+.36f*k),0);
        ArcadeRange(a.X,a.Y,yaw+PI,c,.72f*k,2,.66f,wall,Lioz,Plaster,roof);ArcadeRange(b.X,b.Y,yaw,c,.72f*k,2,.66f,wall,Lioz,Plaster,roof);ArcadeRange(e.X,e.Y,yaw-hand*PI/2,2.8f*k,.72f*k,2,.66f,wall,Lioz,Plaster,roof);
        var m=At(u0,0);mesh.At(Surface(m.X,m.Y),yaw);mesh.Lathe(new(0,-.1f,0),Lioz,Masonry,8,new(.24f,0),new(.24f,.26f),new(.19f,.26f),new(.18f,.16f));mesh.Lathe(new(0,.1f,0),Lioz,Masonry,6,new(.04f,0),new(.04f,.36f),new(.12f,.42f),new(.01f,.52f));
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){var p=At(u0+i*c*.28f,j*.36f*k);Plant(R()<.5f?Cypress:Orchard,p.X,p.Y,R(.9f,1.4f));}
    }

    // Gothic church of the begging orders: a tall nave on buttresses, a pointed portal under a rose, tiled roofs, five-sided choir.
    private void GothicNave(float x,float z,float yaw,float l,float w,float h,Color stone,bool tower)
    {
        mesh.At(Surface(x,z),yaw);var roof=new Color("a4614a");float a=w*.46f,low=h*.56f;var nave=new Shell(0,0,w,l);var wide=new Shell(0,0,w+2*a,l);
        mesh.Box(0,-2.2f,0,w+2*a+.12f,2.36f,l+.12f,stone.Darkened(.10f),Masonry);mesh.Box(0,0,0,w+2*a,low,l,stone,Masonry);mesh.Box(0,low,0,w,h-low,l,stone,Masonry);GableRoof(nave,h,.66f,.04f,roof,stone,Masonry,true,verge:.0f);
        foreach(int q in new[]{-1,1}){float xo=q*(w/2+a),xi=q*w/2,y1=low+a*.46f,e=l/2;if(q>0)mesh.Face(new(xo,low,e),new(xo,low,-e),new(xi,y1,-e),new(xi,y1,e),roof,Tile);else mesh.Face(new(xo,low,-e),new(xo,low,e),new(xi,y1,e),new(xi,y1,-e),roof,Tile);}
        int n=(int)Round(l/.80f);
        for(int i=0;i<=n;i++)foreach(int q in new[]{-1,1})
        {
            int side=q>0?2:3;float v=(i/(float)n-.5f)*l;mesh.Box(q*(w/2+a+.13f),-2.2f,v,.30f,2.2f+low*.96f,.17f,stone.Lightened(.03f),Masonry);Pinnacle(q*(w/2+a+.10f),low*.96f,v,.05f,.38f,stone);mesh.Beam(new(q*(w/2+a),low*1.02f,v),new(q*w/2,h*.86f,v),.08f,stone);mesh.Box(q*(w/2+.02f),low,v,.10f,h-low,.12f,stone.Lightened(.03f),Masonry);
            if(i==n)continue;float m=(i+.5f)/n-.5f;Tracery(wide,side,m*l,low*.26f,.24f,low*.58f,stone);Tracery(nave,side,m*l,low+a*.46f+.05f,.22f,h-low-a*.46f-.14f,stone);
        }
        // Choir of five sides with long lancets.
        mesh.Lathe(new(0,-2.2f,-l/2),stone,Masonry,10,new(w*.52f,0),new(w*.50f,2.2f+h*.92f),new(w*.55f,2.24f+h*.92f));mesh.Lathe(new(0,h*.95f,-l/2),roof,Tile,10,new(w*.56f,0),new(.02f,w*.34f));
        for(int i=0;i<5;i++){float t=PI*(i+.5f)/5;var p=new Vector3(w*.50f*Cos(t),h*.22f,-l/2-w*.50f*Sin(t));mesh.Box(p.X,p.Y,p.Z,.13f,h*.56f,.13f,Glass);float g=PI*i/5;mesh.Box(w*.55f*Cos(g),-2.2f,-l/2-w*.55f*Sin(g),.16f,2.2f+h*.80f,.16f,stone.Lightened(.03f),Masonry);}
        for(int i=0;i<3;i++)Ogive(nave,0,0,-.03f,w*(.52f-.10f*i),h*(.42f-.03f*i),i==2?new("463022"):stone.Darkened(.06f*i),.03f+.012f*i,Caen);
        var hub=On(nave,0,0,h*.72f,.03f);float r=w*.24f;for(int i=0;i<12;i++){float p=Tau*i/12,q=Tau*(i+1)/12;Vector3 A(float t,float k,float o)=>hub+new Vector3(Cos(t)*r*k,Sin(t)*r*k,o);mesh.Face(A(p,1,0),A(q,1,0),A(0,0,0),A(0,0,0),Glass);mesh.Beam(A(p,1.05f,.02f),A(q,1.05f,.02f),.06f,Caen);mesh.Beam(A(p,.18f,.02f),A(p,1,.02f),.028f,Caen);}
        foreach(int q in new[]{-1,1}){Tracery(wide,0,q*(w/2+a*.5f),low*.36f,.22f,low*.46f,stone);mesh.Box(q*w*.52f,-2.2f,l/2+.06f,.20f,2.2f+h*1.02f,.24f,stone.Lightened(.03f),Masonry);Pinnacle(q*w*.52f,h*1.02f,l/2+.06f,.08f,.62f,stone);}
        if(tower){float t=.80f,up=h*1.5f;var s=new Shell(-w/2-a-t*.42f,-l*.28f,t,t);mesh.Box(s.X,-2f,s.Z,t,2f+up,t,stone,Masonry);Quoins(s,.1f,up,Caen);for(int side=0;side<4;side++)Arch(s,side,0,up-.62f,.28f,.46f,Opened,.02f,Caen);Course(s,up-.04f,.07f,.07f,Caen,Masonry);Square(new(s.X,up,s.Z),roof,Tile,new(t*.58f,0),new(.02f,.72f));Finial(new(s.X,up+.68f,s.Z),.30f,false);}
        Stamp(mask,new(x,z),l*.9f,2);
    }

    // The cathedral: a Romanesque fortress with two embattled towers before a low nave and a lantern over the crossing.
    private void LisbonSe(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);const float l=5.0f,w=1.25f,a=.72f,h=2.0f,low=1.30f;var stone=new Color("bfae8c");var roof=new Color("a4634b");var nave=new Shell(0,0,w,l);var wide=new Shell(0,0,w+2*a,l);
        mesh.Box(0,-2.2f,0,w+2*a+.14f,2.35f,l+.14f,stone.Darkened(.10f),Masonry);mesh.Box(0,0,0,w+2*a,low,l,stone,Masonry);mesh.Box(0,low,0,w,h-low,l,stone,Masonry);GableRoof(nave,h,.50f,.02f,roof,stone,Masonry,true,verge:0);
        foreach(int q in new[]{-1,1}){float xo=q*(w/2+a),xi=q*w/2,y1=low+.28f,e=l/2;if(q>0)mesh.Face(new(xo,low,e),new(xo,low,-e),new(xi,y1,-e),new(xi,y1,e),roof,Tile);else mesh.Face(new(xo,low,-e),new(xo,low,e),new(xi,y1,e),new(xi,y1,-e),roof,Tile);
            int side=q>0?2:3;for(int i=0;i<6;i++){float u=((i+.5f)/6-.5f)*l;if(i is 2 or 3)continue;Arch(wide,side,u,low*.34f,.16f,.46f,Glass,.02f,Caen);Arch(nave,side,u,low+.36f,.15f,.30f,Glass,.02f,Caen);}for(int i=0;i<=6;i++){var p=On(wide,side,(i/6f-.5f)*l,0,.05f);mesh.Box(p.X,-1.4f,p.Z,.16f,1.4f+low,.20f,stone.Lightened(.02f),Masonry);}}
        Battlement(wide,low,.13f,stone);
        // Transept, crossing tower with its spire, ring of chapels at the east.
        var arm=new Shell(0,-l*.16f,w+2*a+1.1f,1.15f);mesh.Box(0,-2,arm.Z,arm.W,2+h,arm.D,stone,Masonry);GableRoof(arm,h,.50f,.02f,roof,stone,Masonry,verge:0);foreach(int side in new[]{2,3}){Arch(arm,side,0,h*.42f,.30f,h*.40f,Glass,.02f,Caen);Arch(arm,side,0,-.03f,.34f,.66f,new("463022"),.02f,Caen);}
        var cross=new Shell(0,-l*.16f,1.15f,1.15f);mesh.Box(0,h*.9f,cross.Z,1.15f,1.75f,1.15f,stone,Masonry);for(int side=0;side<4;side++)foreach(int q in new[]{-1,1})Arch(cross,side,q*.26f,h*.9f+.92f,.28f,.60f,Glass,.02f,Caen);Course(cross,h*.9f+1.70f,.07f,.07f,Caen,Masonry);Battlement(cross,h*.9f+1.75f,.13f,stone);Square(new(0,h*.9f+1.75f,cross.Z),roof,Tile,new(.50f,0),new(.02f,.70f));Finial(new(0,h*.9f+2.40f,cross.Z),.34f,false);
        mesh.Lathe(new(0,-2f,-l/2),stone,Masonry,14,new(w*.5f+a,0),new(w*.5f+a,2f+low*.94f),new(w*.5f+a+.05f,2.04f+low*.94f));mesh.Lathe(new(0,low*.98f,-l/2),roof,Tile,14,new(w*.5f+a+.05f,0),new(w*.42f,.30f));mesh.Lathe(new(0,low,-l/2),stone,Masonry,12,new(w*.44f,0),new(w*.44f,h-low));mesh.Lathe(new(0,h,-l/2),roof,Tile,12,new(w*.48f,0),new(.02f,.32f));
        for(int i=0;i<7;i++){float t=PI*(i+.5f)/7;mesh.Box((w*.5f+a)*Cos(t),low*.30f,-l/2-(w*.5f+a)*Sin(t),.14f,.48f,.14f,Glass);}
        // West front.
        foreach(int q in new[]{-1,1})
        {
            const float t=1.12f,up=3.35f;var s=new Shell(q*(w/2+t/2-.04f),l/2-.18f,t,t);mesh.Box(s.X,-2.2f,s.Z,t,2.2f+up,t,stone.Lightened(.02f),Masonry);
            foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})mesh.Box(s.X+i*t*.48f,-2.2f,s.Z+j*t*.48f,.20f,2.2f+up*.94f,.20f,stone.Lightened(.05f),Masonry);
            foreach(float y in new[]{1.15f,2.25f,up-.05f})Course(s,y,.06f,.05f,Caen,Masonry);for(int side=0;side<4;side++){Panel(s,side,0,.55f,.08f,.34f,.02f,Opened);foreach(int i in new[]{-1,1})Arch(s,side,i*.20f,2.40f,.24f,.60f,Opened,.02f,Caen);Arch(s,side,0,1.38f,.16f,.44f,Opened,.02f,Caen);}Battlement(s,up,.16f,stone.Lightened(.02f));mesh.Box(s.X,up-.02f,s.Z,t-.1f,.05f,t-.1f,stone,Paving);
        }
        var gate=new Shell(0,l/2+.16f,w*.96f,.36f);mesh.Box(0,-2.2f,gate.Z,gate.W,2.2f+h*1.02f,gate.D,stone,Masonry);for(int i=0;i<4;i++)Arch(gate,0,0,-.03f,.82f-.12f*i,1.08f-.07f*i,i==3?new("3d2a1e"):stone.Darkened(.05f+.07f*i),.02f+.012f*i,Caen);
        var hub=On(gate,0,0,1.52f,.03f);for(int i=0;i<12;i++){float p=Tau*i/12,b=Tau*(i+1)/12;const float r=.34f;Vector3 A(float t,float k,float o)=>hub+new Vector3(Cos(t)*r*k,Sin(t)*r*k,o);mesh.Face(A(p,1,0),A(b,1,0),A(0,0,0),A(0,0,0),Glass);mesh.Beam(A(p,1.05f,.02f),A(b,1.05f,.02f),.06f,Caen);mesh.Beam(A(p,.2f,.02f),A(p,1,.02f),.026f,Caen);}
        Battlement(gate,h*1.02f,.13f,stone);Stamp(mask,new(x,z),5,2);
    }

    // Keep of the Moors on the hill: ten square towers on a tight ring of walls, a cross wall and a barbican.
    private void SaoJorge(Vector2 c,float turn)
    {
        var stone=new Color("bda983");Vector2[] ring=[new(-2.9f,-2.0f),new(-.9f,-2.5f),new(1.2f,-2.4f),new(2.9f,-1.7f),new(3.1f,.3f),new(2.6f,2.0f),new(.8f,2.4f),new(-1.2f,2.3f),new(-2.8f,1.8f),new(-3.1f,0)];
        Vector2 W(Vector2 p)=>c+p.Rotated(-turn);float level=ring.Max(p=>{var q=W(p);return GroundAt(q.X,q.Y);});
        void Wall(Vector2 a,Vector2 b,float h)
        {
            var m=(a+b)/2;var along=b-a;float yaw=Atan2(-along.Y,along.X),len=along.Length();mesh.At(new(m.X,level,m.Y),yaw);var s=new Shell(0,0,len,.46f);mesh.Box(0,-3.6f,0,len,3.6f+h,.46f,stone.Darkened(R(0,.05f)),Rubble);
            int n=(int)(len/.30f);foreach(int q in new[]{-1,1})for(int i=0;i<n;i++)mesh.Box(((i+.5f)/n-.5f)*len,h,q*.18f,.16f,.20f,.10f,stone.Lightened(.04f),Rubble);
        }
        for(int i=0;i<ring.Length;i++)Wall(W(ring[i]),W(ring[(i+1)%ring.Length]),1.75f);Wall(W(ring[1]),W(ring[7]),1.55f);
        for(int i=0;i<ring.Length;i++)
        {
            var p=W(ring[i]);bool keep=i is 1 or 4;float t=keep?1.15f:.86f,h=keep?3.3f:R(2.35f,2.7f);mesh.At(new(p.X,level,p.Y),turn);var s=new Shell(0,0,t,t);var tone=stone.Darkened(R(-.03f,.05f));
            mesh.Box(0,-4,0,t,4+h,t,tone,Rubble);mesh.Box(0,-4,0,t+.16f,3.9f,t+.16f,tone.Darkened(.05f),Rubble);for(int side=0;side<4;side++){Panel(s,side,0,h*.62f,.07f,.28f,.02f,Dark);if(keep)Arch(s,side,0,h*.76f,.20f,.36f,Opened,.02f,Caen);}Battlement(s,h,.19f,tone,Rubble);mesh.Box(0,h-.02f,0,t-.1f,.05f,t-.1f,stone,Paving);
            if(i==4)Banner(0,h,0,1.5f,new("f0ebe0"));
        }
        for(int i=0;i<9;i++){var p=c+Vector2.FromAngle(R(0,Tau))*R(.4f,1.7f);Person(p.X,p.Y);}
    }

    // All Saints: the great hospital on the Rossio. A long walk of arches on the square, the church door at the top of a wide stair
    // in the middle, and wards laid out as a cross behind.
    private void AllSaints(float x,float z,float yaw,float w)
    {
        var wall=new Color("ddd0b4");var roof=new Color("a55f45");ArcadeRange(x,z,yaw,w,1.1f,2,.76f,wall,Lioz,Plaster,roof);mesh.At(Surface(x,z),yaw);
        foreach(int q in new[]{-1,1}){var arm=new Shell(q*w*.25f,-1.7f,1.05f,2.4f);mesh.Box(arm.X,-1.3f,arm.Z,arm.W,2.7f,arm.D,wall,Plaster);Row(arm,2,4,.55f,.15f,.40f,Lioz,null,0);Row(arm,3,4,.55f,.15f,.40f,Lioz,null,0);GableRoof(arm,1.4f,.5f,.10f,roof,wall,Plaster,true);}
        var back=new Shell(0,-3.1f,w,1.0f);mesh.Box(0,-1.3f,back.Z,w,2.7f,1.0f,wall,Plaster);Row(back,1,8,.55f,.15f,.38f,Lioz,null,0);HipRoof(back,1.4f,.45f,.10f,roof);
        // The church stands forward of the walk.
        var front=new Shell(0,.10f,1.55f,1.5f);const float h=2.5f;mesh.Box(0,-1.3f,front.Z,1.55f,1.3f+h,1.5f,wall,Plaster);var nave=new Shell(0,-1.5f,1.35f,2.2f);mesh.Box(0,-1.3f,nave.Z,1.35f,1.3f+h*.9f,2.2f,wall,Plaster);GableRoof(nave,h*.9f,.55f,.06f,roof,wall,Plaster,true);GableRoof(front,h,.62f,.05f,roof,wall,Plaster,true,verge:.02f);Quoins(front,.1f,h,Lioz);
        // Manueline portal: rope columns, a trefoil arch full of light stone.
        for(int i=0;i<4;i++)Ogive(front,0,0,.42f,.86f-.12f*i,1.32f-.10f*i,i==3?new("43301f"):i%2==0?Lioz.Lightened(.06f):Lioz.Darkened(.10f),.03f+.014f*i,Lioz);foreach(int q in new[]{-1,1}){Pinnacle(q*.52f,.42f,front.Z+.80f,.06f,1.5f,Lioz.Lightened(.04f));Pinnacle(q*.76f,h,front.Z+.74f,.07f,.7f,Lioz);}Arch(front,0,0,1.92f,.36f,.40f,Glass,.03f,Lioz);
        for(int i=0;i<6;i++)mesh.Box(0,-.7f,front.Z+.75f+.10f+i*.10f,1.8f+i*.10f,.7f+.42f-i*.07f,.11f,Lioz.Darkened(R(0,.05f)),Masonry);
        var bell=new Shell(.55f,-2.4f,.55f,.55f);mesh.Box(bell.X,0,bell.Z,.55f,3.5f,.55f,wall,Plaster);Quoins(bell,1.4f,3.5f,Lioz);for(int side=0;side<4;side++)Arch(bell,side,0,2.9f,.22f,.42f,Opened,.02f,Lioz);Square(new(bell.X,3.5f,bell.Z),roof,Tile,new(.34f,0),new(.02f,.60f));Finial(new(bell.X,4.05f,bell.Z),.28f,false);
        for(int i=0;i<16;i++){var p=mesh.World(new(R(-1.4f,1.4f),0,R(1.4f,2.2f)));Person(p.X,p.Z);}Stamp(mask,new(x,z),5,2);
    }

    // House of the diamond points.
    private void DiamondHouse(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);const float w=2.0f,d=1.3f,h=2.9f;var s=new Shell(0,0,w,d);mesh.Box(0,-1.4f,0,w,1.4f+h,d,Lioz,Masonry);int nx=13;float step=w/nx;int ny=(int)(h/step);
        for(int j=0;j<ny;j++)for(int i=0;i<nx;i++)
        {
            float u=(i+.5f)*step-w/2,y=(j+.5f)*step;bool hole=y<.80f?Abs(Abs(u)-.46f)<.24f||Abs(u)<.10f:(y%1.0f is >.22f and <.80f)&&(Abs(u)<.17f||Abs(Abs(u)-.60f)<.17f);if(hole)continue;
            var c=On(s,0,u,y,.085f);float r=step*.47f;Vector3 P(float a,float b)=>On(s,0,u+a*r,y+b*r,.004f);foreach(var (a,b) in new[]{(P(-1,-1),P(1,-1)),(P(1,-1),P(1,1)),(P(1,1),P(-1,1)),(P(-1,1),P(-1,-1))})mesh.Face(a,b,c,c,Lioz.Lightened(.04f));
        }
        foreach(int q in new[]{-1,1})Arch(s,0,q*.46f,-.04f,.38f,.76f,new("463022"),.03f,Lioz.Lightened(.08f));for(int f=0;f<2;f++)foreach(float u in new[]{-.60f,0,.60f})TwinLight(s,0,u,1.26f+f*1.0f,.24f,.42f);HipRoof(s,h,.42f,.14f,new("a85f42"));for(int side=1;side<4;side++)for(int f=1;f<3;f++)Row(s,side,2,f*.98f,.16f,.36f,Lioz);
    }
    // King's fountain by the river: six spouts under pointed arches.
    private void KingsFountain(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);var s=new Shell(0,0,3.0f,.8f);mesh.Box(0,-1.3f,0,3.0f,2.5f,.8f,LiozOld,Masonry);for(int i=0;i<6;i++){float u=((i+.5f)/6-.5f)*2.8f;Ogive(s,0,u,.02f,.34f,.80f,new("3b3a36"),.02f,Lioz);var p=On(s,0,u,.40f,0);mesh.Beam(p,p+new Vector3(0,-.02f,.16f),.04f,new("8a6a3a"));}Battlement(s,1.2f,.14f,LiozOld);
        mesh.Box(0,-.6f,.66f,2.9f,.80f,.50f,Lioz,Masonry);mesh.Box(0,.17f,.66f,2.74f,.045f,.34f,new("46666a"));for(int i=0;i<18;i++){var p=mesh.World(new(R(-1.7f,1.7f),0,R(1.1f,1.9f)));Person(p.X,p.Z);}
        for(int i=0;i<10;i++){var p=mesh.World(new(R(-1.6f,1.6f),0,R(1.05f,1.6f)));Jar(p.X,p.Z,R(.8f,1.2f));}
    }
    private void Pillory(float x,float z,float k)
    {
        mesh.At(Surface(x,z),.2f);for(int i=0;i<4;i++)mesh.Lathe(new(0,-.2f,0),Lioz,Masonry,8,new((.62f-.11f*i)*k,.2f+.07f*i),new((.62f-.11f*i)*k,.27f+.07f*i),new(.01f,.27f+.07f*i));
        for(int i=0;i<14;i++)for(int q=0;q<3;q++){float a=i*.55f+Tau*q/3,b=a+.55f,y=.28f+i*.09f;mesh.Beam(new(.055f*Cos(a),y,.055f*Sin(a)),new(.055f*Cos(b),y+.09f,.055f*Sin(b)),.055f,Lioz);}
        mesh.Lathe(new(0,1.54f,0),Lioz,Masonry,8,new(.07f,0),new(.14f,.06f),new(.12f,.12f),new(.05f,.18f));mesh.Lathe(new(0,1.72f,0),Gilding,Lead,8,new(.02f,0),new(.09f,.06f),new(.10f,.12f),new(.02f,.20f));
    }

    // Belem: the long white church of the Hieronymites with its carved door to the river, a dormitory over an endless arcade and the double cloister.
    private void Hieronymites(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);const float l=6.4f,w=1.9f,h=2.5f;var stone=new Color("c9bd9f");var roof=new Color("ab664a");var s=new Shell(0,0,l,w);
        mesh.Box(0,-2,0,l+.16f,2.16f,w+.16f,stone.Darkened(.10f),Masonry);mesh.Box(0,0,0,l,h,w,stone,Masonry);HipRoof(new(0,0,l-.2f,w-.2f),h+.05f,.36f,0,roof);
        void Lace(Shell b,float y){for(int side=0;side<4;side++){float len=side<2?b.W:b.D;int n=(int)(len/.17f);for(int i=0;i<=n;i++){var p=On(b,side,(i/(float)n-.5f)*len,y,-.03f);mesh.Beam(p,p+Vector3.Up*.17f,.035f,stone);if(i%2==0)mesh.Lathe(p+Vector3.Up*.17f,stone.Lightened(.05f),Masonry,4,new(.05f,0),new(.01f,.13f));}var a=On(b,side,-len/2,y+.10f,-.03f);var c=On(b,side,len/2,y+.10f,-.03f);mesh.Beam(a,c,.035f,stone);Ledge(b,side,0,y-.05f,len+.05f,.07f,.08f,stone.Lightened(.05f),Masonry);}}
        Lace(s,h);
        for(int i=0;i<=6;i++)foreach(int side in new[]{0,1}){float u=(i/6f-.5f)*l;var p=On(s,side,u,0,.09f);mesh.Box(p.X,-1.6f,p.Z,.24f,1.6f+h,.26f,stone.Lightened(.03f),Masonry);Pinnacle(p.X,h,p.Z,.08f,.80f,stone);}
        for(int i=0;i<6;i++)foreach(int side in new[]{0,1}){if(side==0&&i is 2)continue;float u=((i+.5f)/6-.5f)*l*(side==0?1:-1);for(int q=0;q<3;q++)Arch(s,side,u,.78f,.50f-.08f*q,1.30f-.05f*q,q==2?Glass:q==0?stone.Lightened(.08f):stone.Darkened(.12f),.022f+.012f*q);Panel(s,side,u,.80f,.03f,1.1f,.06f,stone);foreach(float y in new[]{1.05f,1.40f,1.72f})Panel(s,side,u,y,.32f,.024f,.06f,stone);}
        // South door: a shrine of canopies rising past the cornice.
        {
            float u=(2.5f/6-.5f)*l;var porch=new Shell(u,w/2+.14f,1.15f,.30f);mesh.Box(u,-1.6f,porch.Z,porch.W,1.6f+h*.98f,porch.D,stone.Lightened(.04f),Masonry);for(int q=0;q<4;q++)Arch(porch,0,0,-.03f,.86f-.11f*q,1.42f-.06f*q,q==3?new("43301f"):q%2==0?stone.Lightened(.10f):stone.Darkened(.14f),.02f+.012f*q);Panel(porch,0,0,-.03f,.07f,.90f,.075f,stone.Lightened(.05f));
            foreach(int q in new[]{-1,0,1}){Arch(porch,0,q*.32f,1.58f,.22f,.62f,q==0?Gilding.Darkened(.1f):Glass,.03f,stone.Lightened(.1f));}
            foreach(var (a,y,t) in new[]{(-.58f,0f,3.1f),(.58f,0f,3.1f),(-.36f,1.4f,1.9f),(.36f,1.4f,1.9f),(0f,2.3f,1.5f)}){var p=On(porch,0,a,y,.05f);Pinnacle(p.X,y,p.Z,.07f,t,stone.Lightened(.05f));for(int q=0;q<3;q++)mesh.Box(p.X,y+t*(.12f+.10f*q),p.Z+.05f,.10f,.16f,.08f,stone.Darkened(.12f));}
        }
        // Transept, choir in the plain new manner, bell tower with a low cap at the west.
        var arm=new Shell(l/2-.95f,0,1.3f,w+1.1f);mesh.Box(arm.X,-2,0,arm.W,2+h,arm.D,stone,Masonry);HipRoof(arm with{W=arm.W-.2f,D=arm.D-.2f},h+.05f,.4f,0,roof);Lace(arm,h);foreach(int side in new[]{0,1}){Arch(arm,side,0,.7f,.56f,1.4f,stone.Lightened(.08f),.02f);Arch(arm,side,0,.74f,.40f,1.28f,Glass,.035f);foreach(int q in new[]{-1,1}){var p=On(arm,side,q*.65f,0,0);Pinnacle(p.X,h,p.Z,.08f,.9f,stone);}}
        var choir=new Shell(l/2+.42f,0,.95f,1.3f);mesh.Box(choir.X,-2,0,choir.W,2+h*.90f,choir.D,stone.Darkened(.03f),Masonry);foreach(int side in new[]{0,1,2})for(int f=0;f<2;f++)Aedicule(choir,side,0,.55f+f*.95f,.24f,.44f,f==0);foreach(int i in new[]{-1,1})mesh.Lathe(new(choir.X+.46f,-2,i*.62f),stone,Masonry,10,new(.20f,0),new(.19f,2+h),new(.23f,2.05f+h),new(.02f,2.35f+h));HipRoof(choir,h*.90f,.5f,.05f,roof);
        var tower=new Shell(-l/2+.55f,.25f,1.25f,1.25f);const float up=3.9f;mesh.Box(tower.X,-2,tower.Z,1.25f,2+up,1.25f,stone.Lightened(.02f),Masonry);foreach(float y in new[]{h*.98f,up-.04f})Course(tower,y,.07f,.07f,stone.Lightened(.06f),Masonry);for(int side=0;side<4;side++)foreach(int q in new[]{-1,1})Arch(tower,side,q*.28f,h+.28f,.30f,.86f,Opened,.02f,stone.Lightened(.1f));Lace(tower,up);foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})Pinnacle(tower.X+i*.60f,up,tower.Z+j*.60f,.09f,1.0f,stone);Square(new(tower.X,up,tower.Z),roof,Tile,new(.56f,0),new(.03f,.95f));Finial(new(tower.X,up+.9f,tower.Z),.42f,false);
        Vector2 At(float u,float v)=>new(x+u*Cos(yaw)+v*Sin(yaw),z-u*Sin(yaw)+v*Cos(yaw));
        // Dormitory to the west and the cloister at the north flank.
        var dorm=At(-l/2-4.1f,.1f);ArcadeRange(dorm.X,dorm.Y,yaw,7.8f,1.25f,2,.94f,stone,stone.Lightened(.06f),Masonry,roof);
        foreach(var (u,v,turn,len) in new[]{(-.6f,-2.0f,PI,4.4f),(-.6f,-5.2f,0f,4.4f),(-2.5f,-3.6f,PI/2,3.0f),(1.3f,-3.6f,-PI/2,3.0f)}){var p=At(u,v);ArcadeRange(p.X,p.Y,yaw+turn,len,.9f,2,.92f,stone,stone.Lightened(.08f),Masonry,null);}
        for(int i=0;i<24;i++){var p=At(R(-l*.8f,l*.5f),R(1.6f,3.4f));Person(p.X,p.Y);}Stamp(mask,new(x,z),6,2);
    }

    // The tower in the water at Belem: a bulwark with ribbed sentry boxes and shields of the Order of Christ, a loggia over the river.
    private void BelemTower(float x,float z,float yaw)
    {
        mesh.At(new(x,0,z),yaw);var stone=new Color("c8bda2");var pale=stone.Lightened(.07f);
        Vector2[] bulwark=[new(-1.45f,-1.2f),new(1.45f,-1.2f),new(1.45f,1.1f),new(.85f,2.3f),new(-.85f,2.3f),new(-1.45f,1.1f)];const float deck=1.35f;
        for(int i=0;i<bulwark.Length;i++)
        {
            Vector2 a=bulwark[i],b=bulwark[(i+1)%bulwark.Length],m=(a+b)/2;float len=a.DistanceTo(b);var n=(b-a).Normalized().Orthogonal();if(n.Dot(m-new Vector2(0,.4f))<0)n=-n;
            Vector3 V(Vector2 p,float y,float o=0)=>new(p.X+n.X*o,y,p.Y+n.Y*o);mesh.Face(V(a,-1.8f,.12f),V(b,-1.8f,.12f),V(b,.45f,.12f),V(a,.45f,.12f),stone.Darkened(.24f),Masonry);mesh.Face(V(a,.45f),V(b,.45f),V(b,deck),V(a,deck),stone,Masonry);mesh.Face(V(a,.45f,.12f),V(b,.45f,.12f),V(b,.50f),V(a,.50f),stone.Darkened(.1f),Masonry);mesh.Beam(V(a,deck,.03f),V(b,deck,.03f),.09f,pale);mesh.Beam(V(a,.98f,.02f),V(b,.98f,.02f),.05f,pale);
            int ports=Math.Max(2,(int)(len/.72f));for(int k=0;k<ports;k++){var p=a.Lerp(b,(k+.5f)/ports);var t=(b-a).Normalized()*.13f;mesh.Face(V(p-t,.62f,.02f),V(p+t,.62f,.02f),V(p+t,.86f,.02f),V(p-t,.86f,.02f),Opened);}
            // Merlons shaped as shields with a red cross.
            int merlons=(int)(len/.30f);for(int k=0;k<merlons;k++){var p=a.Lerp(b,(k+.5f)/merlons);var t=(b-a).Normalized()*.115f;Vector3 S(float u,float y,float o)=>V(p+t*u,y,o);mesh.Face(S(-1,deck+.03f,-.02f),S(1,deck+.03f,-.02f),S(1,deck+.32f,-.02f),S(-1,deck+.32f,-.02f),pale,Masonry);mesh.Face(S(-.18f,deck+.07f,.0f),S(.18f,deck+.07f,.0f),S(.18f,deck+.29f,.0f),S(-.18f,deck+.29f,.0f),new("a83a2c"));mesh.Face(S(-.62f,deck+.15f,.0f),S(.62f,deck+.15f,.0f),S(.62f,deck+.21f,.0f),S(-.62f,deck+.21f,.0f),new("a83a2c"));}
        }
        for(int i=1;i+1<bulwark.Length;i++)mesh.Face(new(bulwark[0].X,deck,bulwark[0].Y),new(bulwark[i].X,deck,bulwark[i].Y),new(bulwark[i+1].X,deck,bulwark[i+1].Y),new(bulwark[i+1].X,deck,bulwark[i+1].Y),stone.Darkened(.06f),Paving);
        void Sentry(float u,float y,float v,float r)
        {
            mesh.Lathe(new(u,y-.30f,v),pale,Masonry,12,new(.02f,0),new(r*.7f,.16f),new(r*1.05f,.28f),new(r,.32f),new(r,.72f),new(r*1.16f,.76f),new(r*1.16f,.82f));for(int i=0;i<6;i++){float a=Tau*(i+.5f)/6;mesh.Box(u+r*Cos(a),y+.12f,v+r*Sin(a),.06f,.20f,.06f,Opened);}
            mesh.Lathe(new(u,y+.52f,v),stone,Masonry,12,new(r*1.06f,0),new(r*1.18f,.12f),new(r*.98f,.30f),new(r*.55f,.44f),new(r*.16f,.52f),new(r*.20f,.58f),new(.01f,.70f));for(int i=0;i<12;i+=2){float a=Tau*i/12;mesh.Beam(new(u+r*1.18f*Cos(a),y+.64f,v+r*1.18f*Sin(a)),new(u+r*.55f*Cos(a),y+.97f,v+r*.55f*Sin(a)),.04f,pale);}
        }
        foreach(var p in bulwark)Sentry(p.X,deck,p.Y,.19f);
        // Tower of four floors.
        var s=new Shell(0,-.62f,1.75f,1.55f);const float top=4.9f;mesh.Box(0,-1.8f,s.Z,s.W,1.8f+top-.75f,s.D,stone,Masonry);foreach(float y in new[]{2.0f,2.95f,3.75f,top-.78f})Course(s,y,.07f,.07f,pale,Masonry);
        // Rope moulding round the middle of the tower.
        for(int side=0;side<4;side++){float len=side<2?s.W:s.D;int n=(int)(len/.09f);for(int i=0;i<n;i++){var a=On(s,side,(i/(float)n-.5f)*len,2.42f,.03f);var b=On(s,side,((i+1f)/n-.5f)*len,2.47f,.03f);mesh.Beam(a,b,.045f,pale);}}
        // Loggia of seven arches to the river, single balconies to the sides.
        {
            var g=new Shell(0,s.Z+s.D/2+.17f,1.56f,.36f);mesh.Box(0,2.02f,g.Z,g.W,.10f,g.D,pale,Masonry);for(int i=0;i<9;i++){var p=On(s,0,(i/8f-.5f)*1.5f,1.86f,0);mesh.Beam(p,p+new Vector3(0,.18f,.30f),.06f,stone);}
            mesh.Box(0,2.12f,g.Z+g.D/2-.03f,g.W,.20f,.05f,pale,Masonry);for(int i=0;i<=7;i++)mesh.Lathe(new((i/7f-.5f)*1.50f,2.32f,g.Z+g.D/2-.03f),pale,Masonry,6,new(.028f,0),new(.024f,.30f),new(.045f,.34f));mesh.Box(0,2.66f,g.Z,g.W+.04f,.16f,g.D+.04f,pale,Masonry);for(int i=0;i<7;i++)Arch(new(0,g.Z,g.W,g.D+.05f),0,((i+.5f)/7-.5f)*1.50f,2.34f,.17f,.36f,Opened,.0f,pale);LeanTo(0,g.Z,g.W+.1f,g.D+.1f,2.82f,2.98f,stone,Masonry);
        }
        foreach(int side in new[]{1,2,3}){Panel(s,side,0,2.05f,.62f,.62f,.02f,pale);foreach(int q in new[]{-1,1})Arch(s,side,q*.13f,2.16f,.20f,.46f,Opened,.035f,pale);var p=On(s,side,0,2.04f,.10f);mesh.Box(p.X,2.02f,p.Z,side<2?.70f:.20f,.16f,side<2?.20f:.70f,pale,Masonry);}
        for(int side=0;side<4;side++){foreach(int q in new[]{-1,1})Arch(s,side,q*.34f,3.16f,.24f,.46f,Opened,.03f,pale);Arch(s,side,0,1.42f,.18f,.40f,Opened,.03f,pale);}
        Panel(s,0,0,3.12f,.30f,.42f,.04f,pale);Panel(s,0,0,3.18f,.20f,.28f,.05f,new("3f6a8c"));
        // Terrace, upper storey set back, sentry boxes on the corners.
        Battlement(s,top-.70f,.17f,pale);foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})Sentry(i*s.W/2,top-.72f,s.Z+j*s.D/2,.17f);
        var crown=new Shell(0,s.Z,1.20f,1.02f);mesh.Box(0,top-.80f,crown.Z,crown.W,1.15f,crown.D,stone,Masonry);for(int side=0;side<4;side++)foreach(int q in new[]{-1,1})Arch(crown,side,q*.26f,top-.42f,.18f,.42f,Opened,.03f,pale);Course(crown,top+.32f,.06f,.06f,pale,Masonry);Battlement(crown,top+.36f,.15f,pale);
        Banner(0,top+.4f,crown.Z,1.4f,new("f2eee4"));
        // Statue of the Virgin under a canopy, towards the river.
        mesh.Lathe(new(0,deck,1.0f),pale,Masonry,8,new(.12f,0),new(.10f,.40f),new(.07f,.44f),new(.09f,.60f),new(.05f,.74f),new(.01f,.80f));
        for(int i=0;i<10;i++){var p=mesh.World(new(R(-1.1f,1.1f),0,R(.3f,1.8f)));Stand(new(p.X,deck,p.Z),R(0,Tau));}
    }

    // Slip with a great ship of the India run on the stocks. Bow to local -z.
    private void CarrackStocks(float x,float z,float yaw,float len,bool planked)
    {
        mesh.At(Surface(x,z),yaw);var oak=new Color("ab8656");
        Vector3 Rib(float u,int side,float v){float beam=len*.36f*Pow(Max(.03f,1-Pow(Abs(u),2.8f)),.55f);float bulge=Sin(v*PI*.58f)/Sin(PI*.58f*.86f);return new(side*beam*Min(1.02f,Pow(Max(0,bulge),.7f)),.40f+len*.52f*v+len*(.10f*Pow(Abs(u),3)+(u>.35f?.30f*(u-.35f)*v:0)),u*len);}
        mesh.Beam(new(0,.34f,-len),new(0,.34f,len),.17f,oak.Darkened(.2f));for(float k=-len;k<=len;k+=.6f)mesh.Box(0,-.4f,k,.6f,.68f,.18f,new("6e5a42"));
        for(int i=0;i<=26;i++)foreach(int q in new[]{-1,1})
        {
            float u=i/13f-1;for(int k=0;k<7;k++)mesh.Beam(Rib(u,q,k/7f),Rib(u,q,(k+1)/7f),.065f,oak);if(i==26)break;float n=u+1/13f;
            for(int k=0;k<10;k++)if(planked?k<8||i%3!=0:k<3||i>18&&k<6)mesh.Face(Rib(u,q,k*.1f),Rib(n,q,k*.1f),Rib(n,q,(k+1)*.1f),Rib(u,q,(k+1)*.1f),oak.Darkened(.04f+.05f*(k%2)+R(0,.05f)));
            foreach(float v in new[]{.55f,.8f,1f})mesh.Beam(Rib(u,q,v),Rib(n,q,v),.075f,oak.Darkened(.14f));
        }
        for(int i=0;i<6;i++)mesh.Beam(Rib(-.6f+i*.24f,-1,.78f),Rib(-.6f+i*.24f,1,.78f),.08f,oak);mesh.Beam(new(0,.34f,-len),Rib(-1,1,1)with{X=0,Z=-len*1.16f},.17f,oak);mesh.Beam(new(0,.34f,len),Rib(1,1,1)with{X=0,Z=len*1.02f},.17f,oak);
        for(float k=-len*.86f;k<=len*.9f;k+=.95f)foreach(int q in new[]{-1,1}){float o=len*.47f;mesh.Beam(new(q*o,-.4f,k),new(q*o*.97f,len*.62f,k),.06f,Wood);if(k<len*.7f)foreach(float y in new[]{len*.24f,len*.46f})mesh.Box(q*o*.94f,y,k+.475f,.34f,.045f,.98f,new("9a7a52"));mesh.Beam(new(q*o,-.2f,k),new(q*len*.30f,len*.26f,k),.05f,Wood);}
        for(int i=0;i<14;i++){var p=mesh.World(new((R()<.5f?-1:1)*R(len*.5f,len*.62f),0,R(-len,len)));Person(p.X,p.Z);}Stamp(mask,new(x,z),len*1.6f,0);
    }
}
