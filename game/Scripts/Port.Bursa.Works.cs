using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Monuments of the first Ottoman capital: the mosque of twenty domes, the convent mosques of the early sultans,
// their tombs, the bridge of shops and the hot baths.
internal sealed partial class Port
{
    private static readonly Color Uludag=new("c9bda2"), BrickRed=new("a8664a"), Turquoise=new("2f9aa3");

    // Courses of brick between courses of stone, the masonry of the fourteenth century.
    private void Banded(Shell s,float from,float to,float step=.30f)
    {
        for(float y=from;y<to-.06f;y+=step)for(int side=0;side<4;side++)Panel(s,side,0,y,side<2?s.W:s.D,.085f,.010f,BrickRed.Darkened(R(0,.14f)),Brick);
    }

    // Congregational mosque without a court: rows of equal domes on piers, the one over the fountain open to the sky.
    private void UluCami(float x,float z,float yaw,float w)
    {
        const int across=5,deep=4;
        float bay=w/across,d=bay*deep,h=.27f*w,tall=.052f*w;var stone=Uludag;
        mesh.At(Surface(x,z),yaw);
        mesh.Box(0,-2.6f,0,w+1.5f,2.62f,d+1.7f,stone.Darkened(.16f),Rubble);mesh.Box(0,0,0,w+1.5f,.09f,d+1.7f,new("b6ab96"),Paving);
        var s=new Shell(0,0,w,d);
        mesh.Box(0,-.2f,0,w+.16f,.38f,d+.16f,stone.Darkened(.08f),Masonry);mesh.Box(0,0,0,w,h,d,stone,Masonry);
        Course(s,h-.03f,.08f,.08f,Marble,Masonry);mesh.Box(0,h,0,w-.1f,.05f,d-.1f,WeatheredLead.Darkened(.1f),Lead);
        for(int side=0;side<4;side++)
        {
            int n=side<2?across:deep;
            for(int i=0;i<n;i++)
            {
                if(side==0&&i==across/2)continue;
                // A tall blind arch to every bay, with two windows below and two above.
                float u=(i-(n-1)/2f)*bay;Arch(s,side,u,.22f,bay*.80f,h*.80f,stone.Darkened(.08f),.012f,stone.Lightened(.07f));
                foreach(int q in new[]{-1,1}){Window(s,side,u+q*bay*.19f,.36f,bay*.15f,h*.22f,Marble);Arch(s,side,u+q*bay*.19f,h*.52f,bay*.15f,h*.21f,Night,.03f,Marble);}
            }
            for(int i=0;i<=n;i++){var o=On(s,side,(i-n/2f)*bay*.985f,0,.02f);mesh.Box(o.X,0,o.Z,.13f,h,.13f,stone.Lightened(.04f),Masonry);}
        }
        for(int i=0;i<across;i++)for(int j=0;j<deep;j++)
        {
            // The nave and the bays before the prayer niche stand a little higher than the rest.
            var p=new Vector3((i-(across-1)/2f)*bay,h+.03f,(j-(deep-1)/2f)*bay);float up=tall*(i==across/2?1.75f:i is 1 or 3?1.25f:1),r=bay*.405f;
            if(i==across/2&&j==2)
            {
                mesh.Lathe(p,stone,Masonry,8,new(r*1.06f,0),new(r*1.06f,up),new(r*1.12f,up+.03f));
                mesh.Lathe(p+Vector3.Up*up,new("6f9298"),Pool,12,new(r*1.02f,0),new(r*.72f,r*.42f),new(.01f,r*.60f));
                for(int k=0;k<12;k++){float a=Tau*k/12;var v=new Vector3(Cos(a),0,Sin(a));mesh.Beam(p+Vector3.Up*(up+.02f)+v*r*1.02f,p+Vector3.Up*(up+r*.61f),.03f,WeatheredLead);}
                continue;
            }
            mesh.Lathe(p,stone.Lightened(.02f),Masonry,8,new(r*1.10f,0),new(r*1.10f,up),new(r*1.17f,up+.03f),new(r*1.02f,up+.06f));
            for(int k=0;k<8;k+=2){float a=Tau*(k+.5f)/8;var v=new Vector3(Cos(a),0,Sin(a))*r*1.025f;mesh.Beam(p+v+Vector3.Up*up*.22f,p+v+Vector3.Up*up*.82f,r*.22f,Night);}
            mesh.Dome(p+Vector3.Up*(up+.05f),r,r*.86f,WeatheredLead.Darkened(R(0,.05f)),Lead,26,8);Finial(p+Vector3.Up*(up+.04f+r*.85f),r*.42f,true);
        }
        // Marble gate as high as the roof line, stairs before it, smaller doors in the flanks.
        void Gate(int side,float wide,float high,bool great)
        {
            var o=side switch{0=>new Vector2(0,d/2),2=>new(w/2,0),_=>new Vector2(-w/2,0)};
            bool turned=side>1;float t=great?.42f:.22f;
            var g=new Shell(o.X+(turned?Sign(o.X)*t*.4f:0),o.Y+(turned?0:t*.4f),turned?t:wide,turned?wide:t);
            mesh.Box(g.X,-.1f,g.Z,g.W,high+.1f,g.D,Marble.Darkened(.05f),Masonry);Course(g,high-.02f,.09f,.06f,Marble,Masonry);
            Arch(g,side,0,.10f,wide*.60f,high*.80f,new("6b6152"),.02f,Marble);
            // Stalactites fill the head of the niche.
            for(int row=0;row<4;row++)Panel(g,side,0,high*(.56f+.065f*row),wide*(.52f-.10f*row),high*.05f,.05f+.012f*row,Marble.Darkened(.06f*row),Masonry);
            Arch(g,side,0,.10f,wide*.30f,high*.40f,new("33241a"),.045f,Marble);
            foreach(int q in new[]{-1,1})Panel(g,side,q*wide*.41f,.12f,wide*.07f,high*.80f,.03f,Marble);
            if(great)for(int k=0;k<3;k++)mesh.Box(0,-.02f+k*.05f,o.Y+.95f-k*.16f,wide*1.5f,.09f,.5f,Marble.Darkened(.04f),Masonry);
        }
        Gate(0,bay*1.02f,h*1.22f,true);Gate(2,bay*.72f,h*.98f,false);Gate(3,bay*.72f,h*.98f,false);
        // The older minaret grows out of the corner, the younger stands clear of the wall.
        foreach(int q in new[]{-1,1})
        {
            var p=new Vector3(q*(w/2+(q>0?.30f:.02f)),0,d/2-.02f);float r=.031f*w,base_=h*(q>0?1.05f:1.12f);
            mesh.Box(p.X,-.6f,p.Z,r*3.6f,base_+.6f,r*3.6f,Marble.Darkened(.06f),Masonry);
            Minare(p+Vector3.Up*base_,.80f*w,r,1,BrickRed.Lightened(.18f),Brick);
        }
        var f=new Vector3(w*.36f,.09f,d/2+.62f);mesh.Lathe(f,Marble,Masonry,8,new(.30f,0),new(.30f,.24f),new(.01f,.25f));
        for(int i=0;i<34;i++){var c=mesh.World(new(R(-.55f,.55f)*w,0,d/2+R(.35f,.95f)));Person(c.X,c.Z,.08f);}
        Stamp(mask,new(x,z),w*.95f,2);
    }

    // Mosque and dervish lodge in one, the plan of the early sultans: two domes in line and a lower room on either side.
    private void Lodge(float x,float z,float yaw,float w,bool porch,bool banded,Color wall,int minarets)
    {
        mesh.At(Surface(x,z),yaw);
        float d=1.12f*w,h=.33f*w,c=.46f*w,low=.25f*w,face=d/2-(porch?.18f*w:.02f*w);
        mesh.Box(0,-2.2f,0,w*1.22f,2.2f,d*1.10f,Uludag.Darkened(.18f),Rubble);mesh.Box(0,-.02f,0,w*1.22f,.09f,d*1.10f,new("b9b09d"),Paving);
        var nave=new Shell(0,(face-d/2)/2,c,face+d/2);var wings=new Shell(0,face-.27f*w,w,.52f*w);
        mesh.Box(0,0,nave.Z,c,h,nave.D,wall,banded?Rubble:Masonry);mesh.Box(0,0,wings.Z,w,low,wings.D,wall,banded?Rubble:Masonry);
        if(banded){Banded(nave,.18f,h);Banded(wings,.18f,low);}
        Course(nave,h-.02f,.06f,.06f,Marble,Masonry);Course(wings,low-.02f,.06f,.06f,Marble,Masonry);
        mesh.Box(0,low,wings.Z,w-.08f,.04f,wings.D-.08f,WeatheredLead.Darkened(.1f),Lead);mesh.Box(0,h,nave.Z,c-.08f,.04f,nave.D-.08f,WeatheredLead.Darkened(.1f),Lead);
        foreach(int side in new[]{2,3})
        {
            for(int i=-1;i<=1;i++){Window(wings,side,i*wings.D*.29f,.16f,.055f*w,.075f*w,Marble);Arch(wings,side,i*wings.D*.29f,low*.60f,.045f*w,low*.26f,Night,.02f,Marble);}
            foreach(float v in new[]{-.36f,-.20f}){float u=side==2?-v*nave.D:v*nave.D;Window(nave,side,u,.16f,.06f*w,.08f*w,Marble);Arch(nave,side,u,h*.58f,.055f*w,h*.26f,Night,.02f,Marble);}
        }
        foreach(int q in new[]{-1,1}){Window(nave,1,q*c*.27f,.16f,.06f*w,.08f*w,Marble);Arch(nave,1,q*c*.27f,h*.58f,.055f*w,h*.26f,Night,.02f,Marble);}
        float r1=.205f*w,z1=wings.Z,z2=-d/2+.235f*w;
        DrumDome(new(0,h+.02f,z1),r1,.075f*w,.155f*w,10,wall,0,32);
        // A lantern sheds light on the fountain under the first dome.
        var top=new Vector3(0,h+.02f+.235f*w,z1);mesh.Lathe(top,wall.Lightened(.05f),Masonry,8,new(.045f*w,0),new(.045f*w,.045f*w));mesh.Dome(top+Vector3.Up*.045f*w,.048f*w,.045f*w,WeatheredLead,Lead,12,4);Finial(top+Vector3.Up*.088f*w,.09f*w,true);
        DrumDome(new(0,h+.02f,z2),r1,.050f*w,.150f*w,10,wall,.10f*w,32);
        foreach(int q in new[]{-1,1})Cupola(q*.365f*w,low+.02f,z1,.125f*w,WeatheredLead);
        if(porch)
        {
            // Heavy piers and pointed arches of brick and stone.
            float ph=.24f*w,t=.17f*w,bay=w/5;var s=new Shell(0,face+t/2,w,t);
            mesh.Box(0,ph*.72f,s.Z,w,ph*.36f,t,wall,banded?Rubble:Masonry);if(banded)Banded(s,ph*.78f,ph*1.05f,.16f);
            Course(s,ph*1.07f,.06f,.06f,Marble,Masonry);
            for(int i=0;i<5;i++)
            {
                float u=(i-2)*bay;Arch(s,0,u,.04f,bay*.74f,ph*.86f,new("352c24"),.02f,banded?BrickRed.Lightened(.1f):Marble);
                Cupola(u,ph*1.10f,s.Z,bay*(i==2?.42f:.36f),WeatheredLead);
            }
            for(int i=0;i<=5;i++)mesh.Box((i-2.5f)*bay*.96f,0,s.Z+t/2-.04f,.12f,ph*.74f,.14f,wall.Lightened(.05f),Masonry);
        }
        else
        {
            // The marble front left without its porch, carved like lace.
            var s=new Shell(0,face+.03f,w,.10f);mesh.Box(0,0,s.Z,w,low*1.16f,s.D,Marble,Masonry);Course(s,low*1.14f,.07f,.05f,Marble,Masonry);
            foreach(int i in new[]{-2,-1,1,2})
            {
                float u=i*.185f*w;Panel(s,0,u,.10f,.125f*w,low*.44f,.02f,Marble.Darkened(.10f),Masonry);Window(s,0,u,.16f,.075f*w,low*.30f,Marble);
                Arch(s,0,u,low*.62f,.11f*w,low*.40f,Marble.Darkened(.16f),.02f,Marble);Arch(s,0,u,low*.64f,.07f*w,low*.30f,Night,.03f,Marble);
            }
            var g=new Shell(0,face+.10f,.21f*w,.20f);mesh.Box(0,0,g.Z,g.W,low*1.42f,g.D,Marble.Lightened(.03f),Masonry);Course(g,low*1.40f,.07f,.06f,Marble,Masonry);
            Arch(g,0,0,.02f,g.W*.66f,low*1.18f,new("6f6656"),.02f,Marble);for(int row=0;row<4;row++)Panel(g,0,0,low*(.80f+.085f*row),g.W*(.56f-.11f*row),low*.06f,.05f,Marble.Darkened(.05f*row),Masonry);
            Arch(g,0,0,.02f,g.W*.36f,low*.56f,new("33241a"),.045f,Marble);
        }
        for(int i=0;i<minarets;i++)Minare(new((i==0?1:-1)*(w/2-.02f),0,face-.05f*w),.92f*w,Mathf.Clamp(.030f*w,.10f,.17f),1,banded?BrickRed.Lightened(.16f):null,banded?Brick:Masonry);
        for(int i=0;i<10;i++){var p=mesh.World(new(R(-.5f,.5f)*w,0,d/2+R(.05f,.5f)));Person(p.X,p.Z,.08f);}
        Stamp(mask,new(x,z),w*1.1f,2);
    }

    // The green tomb: eight walls faced with turquoise tiles, on a mound above the road.
    private void GreenTomb(float x,float z,float yaw,float r)
    {
        mesh.At(Surface(x,z),yaw);
        mesh.Lathe(new(0,-1.6f,0),Uludag.Darkened(.12f),Masonry,8,new(r*1.42f,0),new(r*1.34f,1.72f),new(.01f,1.73f));
        float h=r*2.05f;var p=new Vector3(0,.12f,0);
        mesh.Lathe(p,Turquoise,Faience,8,new(r,0),new(r,h));
        for(int i=0;i<8;i++)
        {
            float a=Tau*i/8,b=Tau*(i+.5f)/8;var e=new Vector3(Cos(a),0,Sin(a))*r;var v=new Vector3(Cos(b),0,Sin(b))*r*.924f;var t=new Vector3(-Sin(b),0,Cos(b));
            mesh.Beam(p+e,p+e+Vector3.Up*h,r*.10f,Marble);
            // Each wall is one great blind arch with a window below and another in its head.
            foreach(int q in new[]{-1,1})mesh.Beam(p+v+t*q*r*.27f+Vector3.Up*.02f,p+v+t*q*r*.27f+Vector3.Up*h*.66f,r*.06f,Marble);
            for(int k=0;k<6;k++)
            {
                float u0=PI*k/6,u1=PI*(k+1)/6;Vector3 At(float u)=>p+v*1.01f+t*r*.27f*Cos(u)+Vector3.Up*(h*.66f+r*.36f*Sin(u));
                mesh.Beam(At(u0),At(u1),r*.06f,Marble);
            }
            if(i!=1){mesh.Beam(p+v*1.005f+Vector3.Up*h*.13f,p+v*1.005f+Vector3.Up*h*.40f,r*.26f,Night);}
            mesh.Beam(p+v*1.005f+Vector3.Up*h*.52f,p+v*1.005f+Vector3.Up*h*.70f,r*.20f,Night);
        }
        mesh.Lathe(p+Vector3.Up*h,Marble,Masonry,8,new(r*1.03f,0),new(r*1.09f,r*.07f),new(r*1.09f,r*.14f),new(r*.9f,r*.16f));
        mesh.Lathe(p+Vector3.Up*(h+r*.12f),Uludag,Masonry,8,new(r*.93f,0),new(r*.93f,r*.26f),new(r*.98f,r*.30f),new(r*.9f,r*.33f));
        mesh.Dome(p+Vector3.Up*(h+r*.42f),r*.90f,r*.80f,WeatheredLead,Lead,32,10);Finial(p+Vector3.Up*(h+r*1.20f),r*.42f,true);
        // The gate looks down to the town.
        var g=new Shell(0,r*.98f,r*.86f,r*.30f);mesh.Box(0,0,g.Z,g.W,h*.80f,g.D,Marble,Masonry);Arch(g,0,0,.10f,g.W*.70f,h*.62f,Turquoise.Darkened(.2f),.02f,Marble);Arch(g,0,0,.10f,g.W*.38f,h*.36f,new("33241a"),.04f,Marble);
        for(int k=0;k<4;k++)mesh.Box(0,-.42f+k*.13f,r*1.62f-k*.14f,r*.9f,.14f,.34f,Marble.Darkened(.05f),Masonry);
        for(int i=0;i<9;i++){float a=Tau*i/9+.2f;var c=mesh.World(new Vector3(Cos(a),0,Sin(a))*r*1.85f);if(Sin(a)<.8f)Plant(Cypress,c.X,c.Z,R(1.9f,2.9f));}
        Stamp(mask,new(x,z),r*2.8f,2);
    }

    // Garden of princes: a dozen tombs among cypresses, roses and planes behind a low wall.
    private void PrincesGarden(float x,float z,float yaw,float w,float d,int count)
    {
        var stone=Uludag;mesh.At(Surface(x,z),yaw);var frame=mesh.Frame;
        foreach(int q in new[]{-1,1}){mesh.Box(q*w/2,-1.2f,0,.16f,1.85f,d,stone,Rubble);mesh.Box(0,-1.2f,q*d/2,w,1.85f,.16f,stone,Rubble);mesh.Box(q*w/2,.65f,0,.24f,.07f,d+.1f,BrickRed,Tile);mesh.Box(0,.65f,q*d/2,w+.1f,.07f,.24f,BrickRed,Tile);}
        mesh.Box(0,-.2f,d/2,1.0f,1.35f,.36f,Marble,Masonry);Arch(new(0,d/2,1.0f,.36f),0,0,0,.5f,.86f,new("33241a"),.02f,Marble);
        mesh.Box(0,-.1f,0,.42f,.14f,d-.4f,new("b9b09d"),Paving);mesh.Box(0,-.1f,0,w-.4f,.14f,.36f,new("b9b09d"),Paving);
        var seats=new List<Vector2>();
        for(int i=0;i<600&&seats.Count<count;i++)
        {
            var p=new Vector2(R(-.5f,.5f)*(w-2.3f),R(-.5f,.5f)*(d-2.3f));if(Abs(p.X)<.95f||Abs(p.Y)<.9f)continue;
            bool near=false;foreach(var o in seats)near|=o.DistanceTo(p)<1.95f;if(near)continue;
            seats.Add(p);mesh.Frame=frame;Turbe(p.X,p.Y,R(.66f,.92f),R()<.6f);
        }
        mesh.Frame=frame;
        for(int i=0;i<90;i++)
        {
            var p=new Vector2(R(-.48f,.48f)*w,R(-.48f,.48f)*d);if(Abs(p.X)<.3f||Abs(p.Y)<.3f)continue;
            bool near=false;foreach(var o in seats)near|=o.DistanceTo(p)<1.05f;if(near)continue;
            var c=frame*new Vector3(p.X,0,p.Y);
            if(i<30)Plant(R()<.7f?Cypress:Plane,c.X,c.Z,R(1.5f,3.0f));else if(i<60)Plant(Bush,c.X,c.Z,R(.25f,.42f));
            else{mesh.Box(p.X,0,p.Y,.07f,R(.22f,.34f),.03f,Marble);mesh.Box(p.X,0,p.Y+.16f,.11f,.07f,.30f,Marble.Darkened(.08f));}
        }
        Stamp(mask,new(x,z),Max(w,d)*.4f,2);
    }

    // Bridge of one arch with a row of shops down each side, closed at both ends by a gate.
    private void ShopBridge(Vector2 a,Vector2 b,Color stone)
    {
        const float wide=2.5f,rise=.34f;Span(a,b,wide,rise,stone,Rubble);
        var mid=(a+b)/2;var along=(b-a).Normalized();float length=a.DistanceTo(b),yaw=Atan2(-along.Y,along.X),y=Max(Surface(a.X,a.Y).Y,Surface(b.X,b.Y).Y)+.02f;
        mesh.At(new(mid.X,y,mid.Y),yaw);int n=Math.Max(4,(int)(length/.66f));float bay=length/n;
        foreach(int q in new[]{-1,1})
        {
            for(int i=0;i<n;i++)
            {
                float u=(i+.5f-n/2f)*bay,deck=rise*(1-4*u*u/(length*length)),h=R(.74f,.86f);var s=new Shell(u,q*(wide/2-.26f),bay-.02f,.78f);var tone=Pick(Limewash);
                mesh.Box(u,deck-.10f,s.Z,s.W,h+.10f,s.D,tone,Plaster);int inside=q>0?1:0,out_=q>0?0:1;
                // The shop opens to the lane; its back room leans out over the water on struts.
                Panel(s,inside,0,deck+.06f,bay*.72f,h*.56f,.02f,new("2b2119"));Panel(s,inside,0,deck+.06f,bay*.78f,.10f,.10f,Wood);Panel(s,inside,0,deck+h*.66f,bay*.84f,.05f,.18f,Pick(Shutter));
                Window(s,out_,0,deck+.30f,.16f,.24f,Wood,R()<.5f?Pick(Shutter):null);
                foreach(int e in new[]{-1,1})mesh.Beam(new(u+e*bay*.36f,deck-.42f,q*wide/2),new(u+e*bay*.36f,deck-.04f,q*(wide/2+.13f)),.05f,Wood);
                GableRoof(new Shell(u,s.Z,bay+.02f,.78f),deck+h,.52f,.10f,Pick(ClayRoof),tone,Plaster);
            }
        }
        foreach(int q in new[]{-1,1})
        {
            var g=new Shell(q*(length/2+.06f),0,.30f,wide+.10f);
            foreach(int e in new[]{-1,1})mesh.Box(g.X,-.6f,e*(wide/2-.32f),.30f,1.85f,.72f,stone.Lightened(.04f),Masonry);
            mesh.Box(g.X,.92f,0,.30f,.42f,wide+.10f,stone.Lightened(.04f),Masonry);mesh.Box(g.X,1.34f,0,.40f,.07f,wide+.2f,Marble,Masonry);
        }
    }

    // Skeins of dyed silk drying on lines beside the running water.
    private void SilkLines(float x,float z,float yaw,int rows,Color[]? tones=null)
    {
        Color[] dyes=tones??[new("8f2430"),new("b8862c"),new("274d6e"),new("5b7a3c"),new("c9b98e"),new("6e2a4a"),new("c06a2c")];
        mesh.At(Surface(x,z),yaw);
        for(int r=0;r<rows;r++)
        {
            float v=(r-(rows-1)/2f)*.62f;foreach(int q in new[]{-1,0,1})mesh.Beam(new(q*1.1f,-.3f,v),new(q*1.1f,.86f,v),.045f,Wood);
            mesh.Beam(new(-1.15f,.82f,v),new(1.15f,.82f,v),.035f,Wood);var tone=Pick(dyes);
            for(int i=0;i<13;i++){if(R()<.12f)continue;float u=(i-6)*.17f,l=R(.42f,.58f);mesh.Box(u,.82f-l,v,.12f,l,.05f,tone.Lightened(R(0,.12f)),Cloth);}
        }
        for(int i=0;i<2;i++){var c=mesh.World(new(R(-1,1),0,R(-.5f,.5f)*rows));Person(c.X,c.Z,.08f);}
    }

    // Baths over the hot springs of Cekirge: two great domes, a string of small ones and a pool that steams outside.
    private void HotBaths(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);var wall=new Color("bda98a");
        mesh.Box(0,-1.2f,0,8.0f,1.24f,5.4f,wall.Darkened(.12f),Rubble);
        var hall=new Shell(-2.0f,0,3.5f,3.5f);mesh.Box(-2.0f,0,0,3.5f,1.7f,3.5f,wall,Rubble);Banded(hall,.2f,1.6f);Course(hall,1.68f,.08f,.07f,Marble,Masonry);DrumDome(new(-2.0f,1.72f,0),1.50f,.34f,1.12f,12,wall,.5f);
        var hot=new Shell(1.5f,-.1f,3.0f,3.0f);mesh.Box(1.5f,0,-.1f,3.0f,1.4f,3.0f,wall,Rubble);Banded(hot,.2f,1.3f);Course(hot,1.38f,.08f,.07f,Marble,Masonry);DrumDome(new(1.5f,1.42f,-.1f),1.24f,.24f,.92f,10,wall,.4f);
        foreach(int side in new[]{0,1})foreach(int q in new[]{-1,1}){Window(hall,side,q*.9f,.42f,.22f,.36f,Marble);Arch(hot,side,q*.7f,.7f,.20f,.36f,Night,.02f,Marble);}
        for(int i=0;i<4;i++){Cupola(-3.0f+i*1.7f,.96f,-2.15f,.52f,WeatheredLead);mesh.Box(-3.0f+i*1.7f,0,-2.15f,1.68f,.98f,1.1f,wall,Rubble);}
        // Porch with a timber roof.
        Arch(hall,0,0,0,.72f,1.16f,new("33241a"),.03f,Marble);Posts(-2.0f,2.62f,3.4f,5,0,1.02f,.07f,Wood);LeanTo(-2.0f,2.22f,3.7f,1.1f,1.02f,1.36f,Pick(ClayRoof));
        mesh.Box(2.2f,-.1f,2.6f,3.0f,.26f,1.7f,Marble,Masonry);mesh.Box(2.2f,.02f,2.6f,2.6f,.165f,1.3f,new("4d9490"),Pool);
        for(int i=0;i<9;i++){var c=mesh.World(new(R(-4,4),0,R(2.9f,4.2f)));Person(c.X,c.Z,.08f);}
        Stamp(mask,new(x,z),5.4f,2);
    }

    // Mulberry trees in rows, cut back each spring to feed the silkworms.
    private void Mulberries(Vector2 corner,Vector2 across,Vector2 along,float gap=1.25f)
    {
        int n=(int)(across.Length()/gap),m=(int)(along.Length()/gap);
        for(int i=0;i<=n;i++)for(int j=0;j<=m;j++)
        {
            var p=corner+across*(i/(float)n)+along*(j/(float)m)+new Vector2(R(-.10f,.10f),R(-.10f,.10f));
            if(R()<.06f||!Free(p,.4f,.1f)||DryLand(p.X,p.Y)<.9f)continue;
            Plant(R()<.8f?Orchard:OakB,p.X,p.Y,R(.86f,1.20f));
        }
    }
}
