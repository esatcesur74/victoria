using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Large buildings of Mexico City about 1600: friars' churches like forts with merlons, nunneries that turn a long side with two
// doors to the street, the low old cathedral beside the first courses of the new one, the viceroy's palace, arcades, aqueducts,
// and the dug-out canoes and mat-roofed markets of the lake people.
internal sealed partial class Port
{
    private static readonly Color Cantera=new("c6bca9"),Tezon=new("85493b"),Plomo=new("7c8486"),Encaladura=new("ddd2bb"),Ladrillo=new("a08671");

    // Two storeys of carved grey stone on a dark red wall.
    private void Retablo(Shell s,float w,float h,Color stone,bool rich)
    {
        Panel(s,0,0,-.04f,w,h,.035f,stone,Masonry);float low=h*.54f;Arch(s,0,0,-.04f,w*.40f,low*.80f,Cedro,.055f,stone.Lightened(.07f));
        foreach(int q in new[]{-1,1})for(int i=0;i<(rich?2:1);i++){var p=On(s,0,q*(w*.30f+i*w*.13f),0,.09f);mesh.Lathe(p,stone.Lightened(.05f),Masonry,8,new(w*.050f,0),new(w*.040f,low*.10f),new(w*.034f,low*.84f),new(w*.056f,low*.92f));mesh.Lathe(p+Vector3.Up*(low+.05f),stone.Lightened(.04f),Masonry,8,new(w*.040f,0),new(w*.030f,h*.30f),new(w*.046f,h*.34f));}
        Ledge(s,0,0,low*.94f,w*1.10f,.07f,.15f,stone,Masonry);Ledge(s,0,0,h*.92f,w*1.06f,.07f,.13f,stone,Masonry);Panel(s,0,0,low+.10f,w*.40f,h*.26f,.05f,stone.Lightened(.08f),Masonry);Panel(s,0,0,low+.13f,w*.26f,h*.20f,.06f,new("4c4038"));
        var c=On(s,0,0,low+.13f,.085f);mesh.Lathe(c,stone.Lightened(.12f),Masonry,6,new(w*.05f,0),new(w*.055f,h*.08f),new(w*.03f,h*.13f),new(w*.035f,h*.16f),new(.004f,h*.18f));
    }
    // Wall pierced for bells, set across a front.
    private void Espadana(float x,float y,float z,float k,Color wall,int layer,bool three=true)
    {
        var s=new Shell(x,z,1.0f*k,.18f*k);mesh.Box(x,y,z,s.W,.56f*k,s.D,wall,layer);foreach(int q in new[]{0,1})foreach(int i in new[]{-1,1})Arch(s,q,i*.25f*k,y+.10f*k,.26f*k,.38f*k,Opened,.012f,Cantera);Course(s,y+.54f*k,.05f*k,.04f*k,Cantera,Masonry);
        foreach(int i in new[]{-1,1}){mesh.Dome(new(x+i*.25f*k,y+.22f*k,z),.075f*k,.13f*k,new("7d6a3c"),0,8,3);Pinnacle(x+i*.44f*k,y+.58f*k,z,.035f*k,.22f*k,Cantera);}
        if(three){var t=new Shell(x,z,.44f*k,.18f*k);mesh.Box(x,y+.58f*k,z,t.W,.42f*k,t.D,wall,layer);foreach(int q in new[]{0,1})Arch(t,q,0,y+.62f*k,.22f*k,.30f*k,Opened,.012f,Cantera);Course(t,y+.98f*k,.05f*k,.04f*k,Cantera,Masonry);mesh.Dome(new(x,y+.72f*k,z),.065f*k,.11f*k,new("7d6a3c"),0,8,3);Finial(new(x,y+1.02f*k,z),.24f*k,false);}else Finial(new(x,y+.58f*k,z),.24f*k,false);
    }
    // Bell tower of two bodies with a small dome.
    private void Campanario(float x,float z,float t,float foot,float up,Color wall,int layer,Color dome)
    {
        var s=new Shell(x,z,t,t);mesh.Box(x,-1.4f,z,t,1.4f+foot,t,wall,layer);Quoins(s,.1f,foot,Cantera);Course(s,foot-.03f,.07f,.07f,Cantera,Masonry);for(int side=0;side<4;side++)Panel(s,side,0,foot*.55f,.10f,.24f,.014f,Dark);
        float y=foot+.04f,a=t*.88f,h=up*.60f;for(int i=0;i<2;i++)
        {
            var b=new Shell(x,z,a,a);mesh.Box(x,y,z,a,h,a,i==0?wall:Cantera,i==0?layer:Masonry);for(int q=0;q<4;q++){Arch(b,q,0,y+h*.14f,a*.42f,h*.66f,Opened,.02f,Cantera);foreach(int j in new[]{-1,1})Panel(b,q,j*a*.40f,y,a*.14f,h*.98f,.03f,Cantera,Masonry);}Course(b,y+h-.03f,.06f,.07f,Cantera,Masonry);foreach(int i0 in new[]{-1,1})foreach(int j0 in new[]{-1,1})Pinnacle(x+i0*a*.45f,y+h+.02f,z+j0*a*.45f,.035f,.18f,Cantera);y+=h+.03f;a*=.74f;h*=.64f;
        }
        mesh.Dome(new(x,y,z),a*.60f,a*.56f,dome,Masonry,12,5);Finial(new(x,y+a*.54f,z),.30f,false);
    }
    // Church of the friars: one high nave, buttresses, merlons round the roof. roof 0 vaults, 1 lead on timber.
    private void FriarsChurch(float x,float z,float yaw,float k,int roof,bool tower,Color wall,int layer,bool rich=true)
    {
        mesh.At(Surface(x,z),yaw);float w=1.70f*k,l=4.5f*k,h=2.75f*k;var nave=new Shell(0,0,w,l);
        mesh.Box(0,-1.6f,0,w+.08f,1.82f,l+.08f,Cantera.Darkened(.14f),Masonry);mesh.Box(0,-1.2f,0,w,1.2f+h,l,wall,layer);Quoins(nave,.2f,h,Cantera);Course(nave,h-.05f,.08f,.08f,Cantera,Masonry);
        mesh.Lathe(new(0,-1.2f,-l/2),wall,layer,8,new(w*.50f,0),new(w*.50f,1.2f+h*.97f),new(w*.54f,1.2f+h*.98f),new(w*.54f,1.25f+h*.98f),new(.02f,1.30f+h*.98f));
        int n=5;for(int i=0;i<=n;i++)foreach(int q in new[]{-1,1})
        {
            float v=(i/(float)n-.5f)*(l-.24f*k),o=q*(w/2+.13f*k);mesh.Box(o,-1.2f,v,.26f*k,1.2f+h*.66f,.24f*k,wall.Darkened(.03f),layer);mesh.Box(o,h*.66f,v,.30f*k,.05f,.28f*k,Cantera,Masonry);mesh.Box(q*(w/2+.06f*k),h*.70f,v,.12f*k,h*.16f,.20f*k,wall,layer);
            if(i<n){float m=((i+.5f)/n-.5f)*(l-.24f*k);int side=q>0?2:3;float u=q>0?-m:m;Panel(nave,side,u,h*.60f,.27f*k,h*.25f,.014f,Cantera,Masonry);Pane(nave,side,u,h*.63f,.17f*k,h*.19f,.026f,0,Cantera);if(i==2&&q>0){Panel(nave,side,u,-.04f,.62f*k,h*.46f,.03f,Cantera,Masonry);Arch(nave,side,u,-.04f,.32f*k,h*.34f,Cedro,.045f,Cantera.Lightened(.06f));}}
        }
        if(roof==1)GableRoof(new(0,-.02f,w-.10f,l-.10f),h,.62f,-.02f,Plomo,wall,layer,true,Lead,.0f);
        else{mesh.Box(0,h,0,w-.06f,.03f,l-.06f,Ladrillo.Darkened(.06f),Paving);for(int i=0;i<n;i++)mesh.Dome(new(0,h+.01f,((i+.5f)/n-.5f)*(l-.2f)),w*.42f,.17f*k,Ladrillo.Lightened(R(-.03f,.07f)),Paving,14,3);}
        Battlement(nave,h+.03f,.20f*k,wall.Lightened(.05f),layer);
        Retablo(nave,w*.62f,h*.60f,Cantera,rich);Panel(nave,0,0,h*.66f,w*.27f,h*.21f,.016f,Cantera,Masonry);Pane(nave,0,0,h*.685f,w*.18f,h*.16f,.028f,0,Cantera);
        if(tower)Campanario(-w/2-.36f*k,l/2-.42f*k,.90f*k,h*1.04f,1.55f*k,wall,layer,Pick([new("9a5a44"),new("8d8a84"),new("5d7f86")]));else Espadana(-w*.12f,h+.02f,l/2-.10f*k,1.15f*k,wall,layer);
        Stamp(mask,new(x,z),l*.6f,2);
    }
    // Church of nuns: the long side on the street, two doors side by side, a grille at the end for the choir.
    private void NunsChurch(float x,float z,float yaw,float k,Color wall,int layer,int hand=1)
    {
        mesh.At(Surface(x,z),yaw);float w=4.0f*k,d=1.44f*k,h=2.25f*k;var s=new Shell(0,0,w,d);mesh.Box(0,-1.5f,0,w+.07f,1.70f,d+.07f,Cantera.Darkened(.14f),Masonry);mesh.Box(0,-1.2f,0,w,1.2f+h,d,wall,layer);Quoins(s,.2f,h,Cantera);Course(s,h-.05f,.08f,.07f,Cantera,Masonry);
        for(int i=0;i<=5;i++)foreach(int side in new[]{0,1}){float u=(i/5f-.5f)*(w-.22f*k);var p=On(s,side,u,0,.10f*k);mesh.Box(p.X,-1.2f,p.Z,.22f*k,1.2f+h*.72f,.20f*k,wall.Darkened(.03f),layer);mesh.Box(p.X,h*.72f,p.Z,.26f*k,.05f,.24f*k,Cantera,Masonry);}
        for(int i=0;i<5;i++)foreach(int side in new[]{0,1}){float u=((i+.5f)/5-.5f)*(w-.22f*k);bool door=side==0&&i is 1 or 2&&side==0;if(door){var f=new Shell(u,0,.7f*k,d);Panel(f,0,0,-.04f,.52f*k,h*.58f,.03f,Cantera,Masonry);Arch(f,0,0,-.04f,.27f*k,h*.38f,Cedro,.045f,Cantera.Lightened(.07f));Ledge(f,0,0,h*.44f,.58f*k,.06f,.12f,Cantera,Masonry);Panel(f,0,0,h*.47f,.15f*k,h*.10f,.045f,new("4c4038"));}Panel(s,side,u,h*.64f,.24f*k,h*.22f,.014f,Cantera,Masonry);Pane(s,side,u,h*.67f,.15f*k,h*.16f,.026f,0,Cantera);}
        mesh.Box(0,h,0,w-.06f,.03f,d-.06f,Ladrillo.Darkened(.05f),Paving);for(int i=0;i<4;i++)mesh.Dome(new(((i+.5f)/4-.5f)*(w-.2f),h+.01f,0),d*.42f,.15f*k,Ladrillo.Lightened(R(-.03f,.07f)),Paving,14,3);for(int side=0;side<4;side++)Ledge(s,side,0,h+.10f,(side<2?w:d)+.05f,.04f,.04f,Cantera);foreach(int q in new[]{-1,1}){mesh.Box(0,h,q*(d/2-.035f),w,.14f,.07f,wall,layer);mesh.Box(q*(w/2-.035f),h,0,.07f,.14f,d,wall,layer);}
        if(k>.82f)Campanario(hand*(w/2-.38f*k),-d/2+.36f*k,.74f*k,h*1.10f,1.35f*k,wall,layer,Pick([new("9a5a44"),new("4f7a86"),new("b8984e")]));else Espadana(hand*(w/2-.52f*k),h+.03f,d/2-.09f*k,.72f*k,wall,layer);
        Stamp(mask,new(x,z),d*.8f,2);
    }
    // Chapel of a ward: white or raw adobe, a bell wall over the door, a yard with a cross.
    private void Ermita(float x,float z,float yaw,float k)
    {
        mesh.At(Surface(x,z),yaw);bool white=R()<.6f;var wall=white?Pick(Encalado,.04f):Pick(Adobes,.05f);int layer=white?Plaster:Clay;float w=1.05f*k,l=2.0f*k,h=1.05f*k;var s=new Shell(0,-.5f*k,w,l);mesh.Box(0,-1,s.Z,w,1+h,l,wall,layer);mesh.Box(0,-1,s.Z,w+.06f,1.16f,l+.06f,Tezon.Darkened(.1f),Rubble);
        foreach(int q in new[]{-1,1}){for(int i=0;i<2;i++)mesh.Box(q*(w/2+.08f*k),-1,s.Z+(i-.5f)*l*.6f,.18f*k,1+h*.6f,.18f*k,wall.Darkened(.04f),layer);Pane(s,q>0?2:3,0,h*.58f,.13f*k,.20f*k,.02f,0,Cantera);}
        mesh.Box(0,h,s.Z,w,.12f*k,l,wall.Darkened(.03f),layer);mesh.Box(0,h+.12f*k,s.Z,w-.12f,.01f,l-.12f,Ladrillo.Darkened(.1f),Paving);Panel(s,0,0,-.04f,.46f*k,h*.72f,.02f,Cantera,Masonry);Arch(s,0,0,-.04f,.28f*k,h*.54f,Cedro,.035f,Cantera.Lightened(.05f));Espadana(0,h+.12f*k,s.Z+l/2-.09f*k,.70f*k,wall,layer,k>.9f);
        AtrioCross(0,l/2+.25f*k,k*.8f);foreach(int q in new[]{-1,1}){LotWall2(q*.85f*k,-.3f*k,q*.85f*k,1.35f*k,.30f,wall,layer);LotWall2(q*.85f*k,1.35f*k,q*.22f*k,1.35f*k,.30f,wall,layer);}
        Stamp(mask,new(x,z),l*.7f,2);
    }
    private void AtrioCross(float x,float z,float k){Square(new(x,-.1f,z),Cantera,Masonry,new(.26f*k,0),new(.26f*k,.20f*k),new(.18f*k,.20f*k),new(.18f*k,.34f*k),new(.10f*k,.36f*k));mesh.Beam(new(x,.2f*k,z),new(x,1.05f*k,z),.07f*k,Cantera.Lightened(.05f));mesh.Beam(new(x-.22f*k,.80f*k,z),new(x+.22f*k,.80f*k,z),.07f*k,Cantera.Lightened(.05f));}
    // Plain yard wall with a rounded coping, no tiles.
    private void LotWall2(float x0,float z0,float x1,float z1,float h,Color wall,int layer,bool merlons=false)
    {
        float w=Abs(x1-x0)+.09f,d=Abs(z1-z0)+.09f,x=(x0+x1)/2,z=(z0+z1)/2;mesh.Box(x,-.7f,z,w,h+.7f,d,wall,layer);mesh.Box(x,h,z,w+.03f,.035f,d+.03f,Cantera.Darkened(.05f));
        if(!merlons)return;bool along=w>d;float len=along?w:d;int n=(int)(len/.36f);for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*len;mesh.Box(along?x+u:x,h+.03f,along?z:z+u,.15f,.13f,.13f*(along?.7f:1),wall.Lightened(.05f),layer);}
    }
    // Walled yard before a church where the Indians heard mass in the open: gate, cross, chapels in the corners, rows of trees.
    private void Atrio(float x,float z,float yaw,float w,float d,Color wall,int layer)
    {
        mesh.At(Surface(x,z),yaw);foreach(int q in new[]{-1,1}){LotWall2(q*w/2,-d/2,q*w/2,d/2,.44f,wall,layer,true);LotWall2(q*w/2,d/2,q*.42f,d/2,.44f,wall,layer,true);}
        var g=new Shell(0,d/2,1.10f,.24f);mesh.Box(0,-.6f,g.Z,1.10f,1.42f,.24f,Cantera,Masonry);foreach(int q in new[]{0,1})Arch(g,q,0,-.05f,.52f,.66f,Opened,.02f,Cantera.Lightened(.06f));Course(g,.80f,.05f,.05f,Cantera,Masonry);foreach(int q in new[]{-1,0,1})Pinnacle(q*.42f,.86f,g.Z,.045f,q==0?.34f:.22f,Cantera);
        AtrioCross(0,d*.12f,1.25f);foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){if(d<3.4f&&j<0)continue;var c=new Shell(i*(w/2-.42f),j*(d/2-.42f),.60f,.60f);mesh.Box(c.X,-.5f,c.Z,.60f,1.16f,.60f,wall,layer);for(int q=0;q<4;q++)Arch(c,q,0,-.05f,.30f,.48f,Opened,.015f,Cantera);Course(c,.63f,.05f,.04f,Cantera,Masonry);Square(new(c.X,.68f,c.Z),Ladrillo,Paving,new(.32f,0),new(.20f,.16f),new(.03f,.34f));Pinnacle(c.X,.98f,c.Z,.03f,.16f,Cantera);}
        foreach(int i in new[]{-1,1})for(int j=0;j<(int)(d/1.1f);j++){var p=mesh.World(new(i*w*.24f,0,-d/2+.8f+j*1.1f));Plant(R()<.5f?Cypress:R()<.6f?Olive:Orchard,p.X,p.Z,R(1.1f,1.8f));}
        for(int i=0;i<16;i++){var p=mesh.World(new(R(-.42f,.42f)*w,0,R(-.40f,.45f)*d));Person(p.X,p.Z);}
    }
    // Court of flat-roofed galleries with a fountain and trees.
    private void Claustro(float x,float z,float yaw,float w,float d,int floors,Color wall,int layer,bool well=true)
    {
        Vector2 At(float u,float v)=>new(x+u*Cos(yaw)+v*Sin(yaw),z-u*Sin(yaw)+v*Cos(yaw));const float t=.95f,each=.72f;
        void Range(Vector2 c,float a,float len){ArcadeRange(c.X,c.Y,a,len,t,floors,each,wall,Cantera,layer,null);var s=new Shell(0,0,len,t);float h=floors*each+.10f;mesh.Box(0,h,0,len-.10f,.015f,t-.10f,Azoteas[random.Next(8)],Paving);for(int side=0;side<4;side++)Ledge(s,side,0,h,(side<2?len:t)+.04f,.13f,.02f,wall.Lightened(.03f),layer);if(R()<.7f){float u=R(-.35f,.35f)*len;mesh.Box(u,h,-t*.2f,.34f,.36f,.34f,wall,layer);mesh.Box(u,h+.36f,-t*.2f,.38f,.04f,.38f,Cantera);}}
        Range(At(0,-d/2+t/2),yaw,w);Range(At(0,d/2-t/2),yaw+PI,w);Range(At(-w/2+t/2,0),yaw+PI/2,d-2*t+.1f);Range(At(w/2-t/2,0),yaw-PI/2,d-2*t+.1f);
        mesh.At(Surface(x,z),yaw);mesh.Face(new(-w/2+t,.03f,d/2-t),new(w/2-t,.03f,d/2-t),new(w/2-t,.03f,-d/2+t),new(-w/2+t,.03f,-d/2+t),new("ab9b80"),Paving);if(!well)return;
        mesh.Lathe(new(0,-.05f,0),Cantera,Masonry,8,new(.30f,0),new(.30f,.24f),new(.24f,.24f),new(.23f,.14f));mesh.Lathe(new(0,.05f,0),Cantera,Masonry,6,new(.05f,0),new(.04f,.36f),new(.15f,.42f),new(.02f,.46f));mesh.Lathe(new(0,.13f,0),new("5c7a76"),Pool,8,new(.23f,0),new(.01f,.005f));
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){var p=At(i*(w/2-t)*.58f,j*(d/2-t)*.58f);Plant(R()<.5f?Orchard:Cypress,p.X,p.Y,R(.8f,1.3f));}
    }

    // The first cathedral: three low naves under timber, chapels leaning on them, one short tower. Its great door faced west.
    private void OldCathedral(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);const float w=1.34f,l=5.6f,h=1.85f,a=.78f;var wall=Encaladura;var nave=new Shell(0,0,w,l);var wide=new Shell(0,0,w+2*a,l);
        mesh.Box(0,-1.4f,0,w+2*a+.10f,1.58f,l+.10f,Tezon,Rubble);mesh.Box(0,-1,0,w+2*a,1+h*.62f,l,wall,Plaster);mesh.Box(0,0,0,w,h,l,wall,Plaster);GableRoof(nave,h,.46f,.05f,new("8b6b52"),wall,Plaster,true,Slate,.02f);Quoins(wide,.2f,h*.62f,Cantera);
        foreach(int q in new[]{-1,1})
        {
            float xo=q*(w/2+a+.06f),xi=q*w/2,y0=h*.62f,y1=h*.82f,e=l/2;if(q>0)mesh.Face(new(xo,y0,e),new(xo,y0,-e),new(xi,y1,-e),new(xi,y1,e),new("876750"),Slate);else mesh.Face(new(xo,y0,-e),new(xo,y0,e),new(xi,y1,e),new(xi,y1,-e),new("876750"),Slate);
            for(int i=0;i<7;i++){int side=q>0?2:3;float u=((i+.5f)/7-.5f)*l*.94f;Pane(nave,side,u,h*.845f,.13f,h*.11f,.02f,0,Cantera);var c=new Shell(q*(w/2+a+.22f),q>0?-u:u,.44f,.66f);mesh.Box(c.X,-1,c.Z,.44f,1+h*.44f,.66f,i%3==1?Tezontle[2]:wall.Darkened(.03f*(i%2)),i%3==1?Rubble:Plaster);mesh.Box(c.X,h*.44f,c.Z,.48f,.05f,.70f,Cantera);Pane(c,side,0,h*.20f,.16f,.20f,.02f,0,Cantera);}
        }
        foreach(int side in new[]{0,1}){Panel(wide,side,0,-.04f,.88f,h*.80f,.03f,Cantera,Masonry);Arch(wide,side,0,-.04f,.44f,h*.54f,Cedro,.045f,Cantera.Lightened(.07f));foreach(int q in new[]{-1,1})Arch(wide,side,q*1.02f,-.04f,.26f,h*.36f,Cedro,.03f,Cantera);Pane(nave,side,0,h*.84f,.24f,.24f,.03f,0,Cantera);}
        Campanario(-w/2-a+.32f,l/2-.36f,.80f,h*1.05f,1.25f,Tezontle[0],Rubble,Ladrillo);Finial(new(0,h+.32f,l/2-.02f),.30f,false);Stamp(mask,new(x,z),3.2f,2);
    }
    // The new cathedral, thirty years in the building: walls between five and fifteen metres, piers, cranes and stone everywhere.
    private void NewCathedral(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);const float w=5.2f,l=7.2f;var stone=Cantera.Lightened(.04f);mesh.Box(0,-1.6f,0,w+.7f,1.78f,l+.7f,Tezon.Darkened(.08f),Rubble);mesh.Box(0,.10f,0,w+.3f,.16f,l+.3f,Cantera.Darkened(.10f),Masonry);mesh.Box(0,.27f,0,w-.1f,.02f,l-.1f,new("a59880"),Paving);
        float High(float u,float v)=>.62f+1.55f*Mathf.SmoothStep(-.1f,1,(-v/(l/2)+.4f)*.72f)+.18f*Sin(u*2.1f+v*1.3f);
        // Outer walls with chapels between buttresses.
        for(int i=0;i<=8;i++)foreach(int q in new[]{-1,1})
        {
            float v=(i/8f-.5f)*(l-.3f),h=High(q*w/2,v);mesh.Box(q*(w/2-.05f),.2f,v,.50f,h,.24f,stone.Darkened(R(0,.06f)),Masonry);mesh.Box(q*(w/2-.55f),.2f,v,.60f,h*.8f,.14f,stone.Darkened(.04f),Masonry);
            if(i<8){float m=((i+.5f)/8-.5f)*(l-.3f),g=High(q*w/2,m)*.86f;var c=new Shell(q*(w/2-.10f),m,.18f,.66f);mesh.Box(c.X,.2f,m,.18f,g,.68f,stone.Darkened(.05f),Masonry);if(g>1.0f)foreach(int side in new[]{2,3})Arch(c,side,0,.62f,.28f,Min(.62f,g*.55f),Opened,.015f,stone);}
        }
        foreach(int q in new[]{-1,1}){float v=q*(l/2-.08f);for(int i=0;i<6;i++){float u=((i+.5f)/6-.5f)*(w-.4f);if(q>0&&i is 2 or 3&&q>0)continue;mesh.Box(u,.2f,v,(w-.4f)/6+.02f,High(u,v)*.9f,.22f,stone.Darkened(.03f*(i%2)),Masonry);}}
        // Bases of the two towers and the walls of the three great doors.
        foreach(int q in new[]{-1,1}){var t=new Shell(q*(w/2-.42f),l/2-.42f,1.18f,1.18f);float h=q<0?1.15f:.80f;mesh.Box(t.X,-.4f,t.Z,1.18f,.4f+h,1.18f,stone,Masonry);Course(t,h-.05f,.05f,.05f,stone.Lightened(.06f),Masonry);mesh.Box(t.X,h,t.Z,.70f,.012f,.70f,new("8f8470"),Rubble);foreach(int j in new[]{-1,1})mesh.Box(j*.52f,.2f,l/2-.10f,.22f,.95f,.30f,stone,Masonry);}
        // Rows of clustered piers in the naves, tallest where work began at the altar end; two bays already carry their arches.
        for(int i=0;i<6;i++)foreach(int q in new[]{-1,1}){float v=(i/5f-.5f)*(l-1.7f),h=High(0,v)*1.12f;foreach(float u in new[]{q*.72f,q*1.62f}){mesh.Lathe(new(u,.26f,v),stone,Masonry,10,new(.20f,0),new(.20f,.12f),new(.15f,.15f),new(.14f,h),new(.18f,h+.04f),new(.01f,h+.05f));}}
        foreach(float v in new[]{-l/2+.85f,-l/2+1.95f}){for(int i=0;i<8;i++){float a=PI*i/8,b=PI*(i+1)/8,y=High(0,v)*1.12f+.24f;mesh.Beam(new(.72f*Cos(a),y+.72f*Sin(a),v),new(.72f*Cos(b),y+.72f*Sin(b),v),.12f,stone.Lightened(.04f));}for(int i=0;i<4;i++)mesh.Beam(new((i/3f-.5f)*1.2f,.3f,v+.18f),new((i/3f-.5f)*1.2f,High(0,v)*1.12f+.5f,v+.18f),.035f,Vigas);}
        // Timber: scaffolds on three sides, ramps, two cranes with a wheel.
        foreach(int side in new[]{0,2,3})Scaffold(new(0,0,w+.1f,l+.1f),side,side==0?1.35f:1.9f,side==0?3.0f:4.6f,side==0?0:side==2?1.0f:-1.0f);
        foreach(var (u,v,r) in new[]{(-.1f,-1.8f,.5f),(1.2f,1.7f,2.4f)}){var o=new Vector3(u,.28f,v);var tip=o+new Vector3(Cos(r)*.9f,3.0f,Sin(r)*.9f);foreach(float a in new[]{0f,2.1f,4.2f})mesh.Beam(o+new Vector3(Cos(a),0,Sin(a))*.42f,o+Vector3.Up*2.1f,.055f,Vigas);mesh.Beam(o+Vector3.Up*1.6f-new Vector3(Cos(r),0,Sin(r))*.5f,tip,.075f,Vigas);mesh.Beam(tip,tip with{Y=1.1f},.016f,Dark);mesh.Box(tip.X,.90f,tip.Z,.24f,.20f,.20f,stone,Masonry);for(int i=0;i<12;i++){float a=Tau*i/12,b=Tau*(i+1)/12;Vector3 W(float t)=>o+new Vector3(-Sin(r)*Cos(t)*.42f,.50f+.42f*Sin(t),Cos(r)*Cos(t)*.42f);mesh.Beam(W(a),W(b),.05f,Vigas);if(i%2==0)mesh.Beam(o+Vector3.Up*.50f,W(a),.025f,Vigas);}}
        for(int i=0;i<52;i++){float u=R(-.46f,.46f)*(w+2.2f),v=R(-.5f,.62f)*(l+1.2f);if(Abs(u)<w/2+.2f&&v<l/2+.25f)continue;float b=R(.14f,.30f);mesh.Box(u,.0f,v,b,R(.10f,.20f),b*R(.6f,1),R()<.55f?stone.Darkened(R(0,.1f)):Pick(Tezontle),R()<.55f?Masonry:Rubble);}
        for(int i=0;i<34;i++){float u=R(-.5f,.5f)*w,v=R(-.5f,.6f)*l;Stand(mesh.World(new(u,.28f,v)),R(0,Tau));}Stamp(mask,new(x,z),5.6f,2);
    }

    // Palace bought from the heirs of Cortes: long low front on the square, towers with loops, courts, a garden.
    private void ViceregalPalace(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);const float w=9.4f,d=7.0f,t=1.05f,low=.86f,each=.86f,h=low+each;var wall=Tezontle[4];var s=new Shell(0,0,w,d);
        foreach(var r in new Shell[]{new(0,d/2-t/2,w,t),new(0,-d/2+t/2,w,t),new(-w/2+t/2,0,t,d-2*t),new(w/2-t/2,0,t,d-2*t),new(0,0,t,d-2*t)}){mesh.Box(r.X,-1.2f,r.Z,r.W,1.2f+h,r.D,wall,Rubble);Terrado(r,h,wall,Rubble,2,.18f);}
        mesh.Box(0,-1.2f,0,w+.08f,1.46f,d+.08f,Cantera.Darkened(.12f),Masonry);Quoins(s,.26f,h,Cantera);Course(s,h-.04f,.07f,.06f,Cantera,Masonry);Course(s,low-.02f,.05f,.04f,Cantera,Masonry);for(int side=0;side<4;side++)Ledge(s,side,0,h+.15f,(side<2?w:d)+.05f,.04f,.04f,Cantera);Battlement(s,h+.17f,.20f,wall.Lightened(.05f),Rubble);
        // Two courts with arcades of stone on both floors.
        foreach(int c in new[]{-1,1})
        {
            float x0=c*(w/4-t*.25f),ix=(w/2-t*1.5f)/2,iz=d/2-t;mesh.Face(new(x0-ix,.27f,iz),new(x0+ix,.27f,iz),new(x0+ix,.27f,-iz),new(x0-ix,.27f,-iz),new("ab9c82"),Paving);
            for(int f=0;f<2;f++){float y=f==0?.26f:low;float g=f==0?low-.26f:each;foreach(int q in new[]{-1,1}){mesh.Box(x0,y,q*(iz-.01f),ix*2,g*.86f,.02f,new("3f342b"));mesh.Box(x0+q*(ix-.01f),y,0,.02f,g*.86f,iz*2,new("3f342b"));var a=new Shell(x0,q*(iz-.30f),ix*2,.10f);int n=6;for(int i=0;i<=n;i++)mesh.Lathe(new(x0+(i/(float)n-.5f)*(ix*2-.1f),y,a.Z),Cantera,Masonry,8,new(.055f,0),new(.045f,.06f),new(.04f,g*.66f),new(.06f,g*.70f));mesh.Box(x0,y+g*.74f,a.Z,ix*2,g*.26f,.12f,Cantera,Masonry);mesh.Box(x0,y+g*.98f,q*(iz-.16f),ix*2,.03f,.32f,Azoteas[random.Next(8)],Paving);int m=9;for(int i=1;i<m;i++)mesh.Lathe(new(x0+q*(ix-.30f),y,(i/(float)m-.5f)*(iz*2-.6f)),Cantera,Masonry,8,new(.055f,0),new(.045f,.06f),new(.04f,g*.66f),new(.06f,g*.70f));mesh.Box(x0+q*(ix-.30f),y+g*.74f,0,.12f,g*.26f,iz*2-.6f,Cantera,Masonry);mesh.Box(x0+q*(ix-.16f),y+g*.98f,0,.32f,.03f,iz*2,Azoteas[random.Next(8)],Paving);}}
            mesh.Lathe(new(x0,.2f,0),Cantera,Masonry,10,new(.34f,0),new(.34f,.26f),new(.27f,.26f),new(.26f,.16f));mesh.Lathe(new(x0,.3f,0),Cantera,Masonry,6,new(.05f,0),new(.045f,.42f),new(.18f,.50f),new(.02f,.56f));for(int i=0;i<7;i++)Stand(mesh.World(new(x0+R(-.6f,.6f)*ix,.27f,R(-.6f,.6f)*iz)),R(0,Tau));
        }
        // Front: two gates with arms, balconies of iron, barred windows; a clock over the southern gate.
        foreach(float u in new[]{-2.3f,2.1f}){Panel(s,0,u,-.05f,1.02f,h*.96f,.03f,Cantera,Masonry);Arch(s,0,u,-.05f,.50f,low*.88f,Cedro,.05f,Cantera.Lightened(.07f));foreach(int q in new[]{-1,1}){var p=On(s,0,u+q*.40f,0,.08f);mesh.Lathe(p,Cantera.Lightened(.05f),Masonry,8,new(.06f,0),new(.045f,.08f),new(.038f,low*.86f),new(.065f,low*.94f));}IronBalcony(s,0,u,low+.05f,.76f,each*.70f,Cedro,Cantera);Panel(s,0,u,h*.97f,.62f,.52f,.0f,Cantera,Masonry);mesh.Box(On(s,0,u,0,-.10f).X,h,On(s,0,u,0,-.10f).Z,.62f,.52f,.20f,Cantera,Masonry);Panel(s,0,u,h+.10f,.26f,.32f,.03f,new("9a3a2a"));Panel(s,0,u,h+.14f,.14f,.18f,.04f,new("c9a24a"));}
        for(int i=0;i<13;i++){float u=((i+.5f)/13-.5f)*(w-1.6f);if(Abs(u+2.3f)<.62f||Abs(u-2.1f)<.62f)continue;Reja(s,0,u,.36f,.22f,.32f,Cedro);if(i%2==0)IronBalcony(s,0,u,low+.05f,.42f,each*.66f,Cedro,Cantera);else{Panel(s,0,u,low+.12f,.30f,each*.58f,.012f,Cantera,Masonry);Pane(s,0,u,low+.17f,.20f,each*.46f,.022f,2,Cedro);}}
        for(int side=1;side<4;side++){int n=side<2?12:9;float len=side<2?w:d;for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*(len-1.0f);Reja(s,side,u,.40f,.19f,.28f,Cedro);Panel(s,side,u,low+.14f,.28f,each*.54f,.012f,Cantera,Masonry);Pane(s,side,u,low+.18f,.18f,each*.44f,.022f,2,Cedro);}}
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){const float m=1.36f;float top=h+(j>0?1.05f:.72f);var c=new Shell(i*(w/2-m/2+.07f),j*(d/2-m/2+.07f),m,m);mesh.Box(c.X,-1.2f,c.Z,m,1.2f+top,m,wall.Darkened(.05f),Rubble);Quoins(c,.2f,top,Cantera);Course(c,top-.04f,.07f,.07f,Cantera,Masonry);for(int side=0;side<4;side++){Panel(c,side,0,h+.36f,.12f,.30f,.016f,Dark);foreach(int q in new[]{-1,1})Panel(c,side,q*.38f,h+.40f,.07f,.22f,.016f,Dark);if(side==(j>0?0:1)||side==(i>0?2:3)){Pane(c,side,0,low+.18f,.24f,.42f,.022f,2,Cedro);Reja(c,side,0,.40f,.22f,.32f,Cedro);}}Terrado(c,top,wall,Rubble,2,.05f);Battlement(c,top+.03f,.20f,wall.Lightened(.05f),Rubble);}
        Banner(2.1f,h+.5f,d/2-.1f,1.5f,new("ece4d2"));Stamp(mask,new(x,z),5.4f,2);
    }
    // Long arcade with rooms of the city or of merchants above, flat roof.
    private void Portales(float x,float z,float yaw,float w,float d,Color wall,int layer,bool arms=false)
    {
        ArcadeRange(x,z,yaw,w,d,2,.84f,wall,Cantera,layer,null);var s=new Shell(0,0,w,d);const float h=1.78f;mesh.Box(0,h,0,w-.10f,.015f,d-.10f,Azoteas[random.Next(8)],Paving);for(int side=0;side<4;side++)Ledge(s,side,0,h,(side<2?w:d)+.04f,.15f,.03f,Cantera,Masonry);if(arms)Battlement(s,h+.14f,.17f,wall.Lightened(.05f),layer);
        for(int i=0;i<(int)(w/2.2f);i++){float u=((i+.5f)/(int)(w/2.2f)-.5f)*w;mesh.Box(u,h,-d*.18f,.36f,.42f,.36f,wall,layer);mesh.Box(u,h+.42f,-d*.18f,.40f,.05f,.40f,Cantera);}if(arms){Panel(s,0,0,1.0f,.36f,.44f,.05f,Cantera,Masonry);Panel(s,0,0,1.06f,.22f,.30f,.06f,new("9a3a2a"));mesh.Box(0,h,d/2-.12f,.9f,.56f,.18f,Cantera,Masonry);var b=new Shell(0,d/2-.12f,.9f,.18f);Arch(b,0,0,h+.10f,.30f,.36f,Opened,.015f,Cantera);Finial(new(0,h+.56f,d/2-.12f),.30f,false);}
    }
    // Poplar walk laid out in 1592: a ditch round it, straight paths crossing at a fountain of bronze and stone.
    private void PoplarWalk(float x,float z,float w,float d)
    {
        var clay=new Color("b7a37c");mesh.At(Surface(x,z)+Vector3.Up*.01f);void Path(float x0,float z0,float x1,float z1,float t){Vector3 a=new(x0,.03f,z0),b=new(x1,.03f,z1),n=(b-a).Normalized().Cross(Vector3.Up)*t;mesh.Face(a+n,b+n,b-n,a-n,clay,Paving);mesh.Face(a-n,b-n,b+n,a+n,clay,Paving);}
        foreach(int q in new[]{-1,1}){Path(-w/2,q*d*.44f,w/2,q*d*.44f,.20f);Path(q*w*.44f,-d/2,q*w*.44f,d/2,.20f);Path(-w*.44f,-q*d*.44f,w*.44f,q*d*.44f,.17f);}Path(-w/2,0,w/2,0,.24f);Path(0,-d/2,0,d/2,.24f);mesh.Lathe(new(0,.025f,0),clay,Paving,20,new(.92f,.02f),new(.01f,.022f));
        mesh.Lathe(new(0,-.05f,0),Cantera,Masonry,16,new(.56f,0),new(.56f,.30f),new(.47f,.31f),new(.46f,.18f));mesh.Lathe(new(0,.18f,0),new("567672"),Pool,16,new(.46f,0),new(.01f,.005f));mesh.Lathe(new(0,.1f,0),Cantera,Masonry,8,new(.09f,0),new(.07f,.42f),new(.27f,.52f),new(.25f,.55f),new(.05f,.55f),new(.045f,.78f),new(.14f,.84f),new(.02f,.88f));mesh.Dome(new(0,.98f,0),.07f,.13f,new("8a7440"),0,8,4);
        // Low fence and four gates.
        foreach(int q in new[]{-1,1})for(int i=0;i<=16;i++){float u=(i/16f-.5f);foreach(var p in new[]{new Vector3(u*w,0,q*d/2),new(q*w/2,0,u*d)}){if(Abs(u)<.05f)continue;mesh.Beam(p-Vector3.Up*.2f,p+Vector3.Up*.26f,.035f,Vigas);}if(i is not(7 or 8)&&i<16){float v=(i+1)/16f-.5f;foreach(float y in new[]{.12f,.23f}){mesh.Beam(new(u*w,y,q*d/2),new(v*w,y,q*d/2),.02f,Vigas);mesh.Beam(new(q*w/2,y,u*d),new(q*w/2,y,v*d),.02f,Vigas);}}}
        void Tree(float u,float v){if(new Vector2(u,v).Length()<1.0f)return;Plant(R()<.82f?Poplar:Willow,x+u,z+v,R(1.7f,2.5f));}
        for(int i=0;i<=11;i++)foreach(int q in new[]{-1,1}){float t=(i/11f-.5f);Tree(t*w*.95f,q*(d*.44f-.34f));Tree(t*w*.95f,q*(d*.44f+.30f));Tree(q*(w*.44f-.34f),t*d*.95f);Tree(t*w*.9f,q*.38f);Tree(q*.38f,t*d*.9f);if(i%2==0){Tree(t*w*.8f+.26f,q*t*d*.8f-.26f*q);Tree(t*w*.8f-.26f,q*t*d*.8f+.26f*q);}}
        for(int i=0;i<44;i++){float u=R(-.46f,.46f)*w,v=R()<.5f?R(-.15f,.15f):(R()<.5f?-1:1)*d*.44f+R(-.1f,.1f);if(R()<.5f)(u,v)=(v,u);Person(x+u,z+v);}
    }
    // University: a merloned court with a hall and a small chapel.
    private void Collegium(float x,float z,float yaw,float w,float d,Color wall,int layer,bool bell)
    {
        Claustro(x,z,yaw,w,d,2,wall,layer);mesh.At(Surface(x,z),yaw);var s=new Shell(0,0,w,d);Retablo(new(0,0,1.2f,d),.84f,1.34f,Cantera,false);for(int i=0;i<6;i++){float u=((i+.5f)/6-.5f)*w*.94f;if(Abs(u)<.5f)continue;IronBalcony(s,0,u,.80f,.40f,.50f,Cedro,Cantera);}Battlement(new(0,0,w-.04f,d-.04f),1.62f,.16f,wall.Lightened(.05f),layer);if(bell)Espadana(0,1.54f,d/2-.10f,.70f,wall,layer,false);
    }

    // One aisle of the great market: a mat on four sticks and everything the lake and the hills yield laid out in heaps.
    private void Tenderete(float x,float z,float yaw,int kind)
    {
        mesh.At(Surface(x,z),yaw);float w=R(.72f,.98f),d=R(.56f,.74f);bool shade=R()<.72f;
        if(shade){var mat=R()<.72f?Pick(Tule,.08f):Pick([new("d9cfb8"),new("b7654a"),new("cdb98e")],.05f);float a=R(.40f,.48f),b=a+R(.05f,.12f);foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})mesh.Beam(new(i*w*.46f,-.1f,j*d*.44f),new(i*w*.46f,j>0?a:b,j*d*.44f),.022f,Vigas);mesh.Face(new(-w*.55f,a,d*.55f),new(w*.55f,a+.02f,d*.55f),new(w*.55f,b,-d*.55f),new(-w*.55f,b+.02f,-d*.55f),mat,Thatch);mesh.Face(new(w*.54f,a-.02f,d*.54f),new(-w*.54f,a-.04f,d*.54f),new(-w*.54f,b-.02f,-d*.54f),new(w*.54f,b-.04f,-d*.54f),mat.Darkened(.35f),Thatch);}
        mesh.Box(0,-.02f,0,w*.92f,.035f,d*.86f,Pick(Tule,.05f),Thatch);Color[] heap=kind switch{0=>[new("d9b44a"),new("e8dcb4"),new("6d5a86")],1=>[new("b8342a"),new("7a2a22"),new("4f7a35"),new("c9542c")],2=>[new("5f8a3c"),new("89a34a"),new("c8513a"),new("d98a3a")],3=>[new("e0a03a"),new("d95f7a"),new("f0e6d0"),new("c43a3a")],_=>[new("a5603c"),new("8f4c32"),new("b9764c")]};
        for(int i=0;i<8;i++)
        {
            float u=((i%4+.5f)/4-.5f)*w*.80f,v=(i/4-.5f)*d*.42f+R(-.02f,.02f);
            if(kind==4)mesh.Lathe(new(u,.01f,v),Pick(heap,.06f),Clay,8,new(.03f,0),new(.065f,.06f),new(.06f,.11f),new(.035f,.14f),new(.045f,.16f));
            else if(kind==5){mesh.Box(u,.015f,v,.15f,.03f+.03f*(i%3),.12f,Pick([new("e8e0cc"),new("b8493a"),new("3f5f86"),new("c9a24a"),new("7a4a6a")],.05f),Cloth);}
            else if(i%3==0)Pannier(u,.0f,v,R(.055f,.075f),Pick(heap,.06f));else mesh.Dome(new(u,.012f,v),R(.055f,.08f),R(.05f,.08f),Pick(heap,.07f),Cloth,7,3);
        }
        if(R()<.9f)Stand(mesh.World(new(R(-.2f,.2f)*w,.02f,-d*.52f)),yaw+R(-.4f,.4f));
    }
    private void Tianguis(Vector2 c,Vector2 half,float yaw,int most)
    {
        var way=new Vector2(Cos(yaw),-Sin(yaw));var over=new Vector2(Sin(yaw),Cos(yaw));int done=0,kind=0;
        for(float v=-half.Y+.5f;v<half.Y&&done<most;v+=1.30f){kind++;for(float u=-half.X+.5f;u<half.X&&done<most;u+=1.06f){var p=c+way*u+over*(v+R(-.05f,.05f));if(R()<.10f||!Free(p,.44f,.1f))continue;Tenderete(p.X,p.Y,yaw+(kind%2==0?PI:0),R()<.75f?kind%6:random.Next(6));Claim(p.X,p.Y,yaw,.8f,.7f);done++;}}
        for(int i=0;i<most*3;i++){var p=c+way*R(-half.X,half.X)+over*R(-half.Y,half.Y);if(Free(p,.13f,.05f))Person(p.X,p.Y);}
    }
    // Flat dug-out with square ends, pushed with a pole. load: 0 maize and greens, 1 flowers, 2 fodder, 3 jars of water, 4 stone or wood, 5 passengers under an awning, 6 empty.
    private void Canoa(float x,float z,float yaw,float k,int load)
    {
        mesh.At(new(x,.0f,z),yaw);var hull=Pick([new("6a5540"),new("7b6349"),new("57463a"),new("876d50")],.07f);const int n=6;float L=1.25f*k,B=.20f*k;
        Vector3 P(int i,float q,float y){float t=i/(float)n*2-1;return new(t*L*(y>.05f?1:.90f),y+.10f*k*Pow(Abs(t),3),q*B*(1-.30f*Pow(Abs(t),3)));}
        for(int i=0;i<n;i++){foreach(int q in new[]{-1,1}){Vector3 a=P(i,q*.86f,-.10f),b=P(i+1,q*.86f,-.10f),c=P(i+1,q,.13f*k),e=P(i,q,.13f*k),f=P(i,q*.82f,.125f*k),g=P(i+1,q*.82f,.125f*k);if(q>0){mesh.Face(a,b,c,e,hull);mesh.Face(e,c,g,f,hull.Lightened(.16f));}else{mesh.Face(b,a,e,c,hull);mesh.Face(c,e,f,g,hull.Lightened(.16f));}}mesh.Face(P(i,.80f,.03f),P(i+1,.80f,.03f),P(i+1,-.80f,.03f),P(i,-.80f,.03f),hull.Darkened(.25f));}
        foreach(int e in new[]{0,n}){Vector3 a=P(e,1,-.10f),b=P(e,-1,-.10f),c=P(e,-1,.13f*k),d=P(e,1,.13f*k);if(e==0)mesh.Face(b,a,d,c,hull.Darkened(.06f));else mesh.Face(a,b,c,d,hull.Darkened(.06f));}
        if(load==5){foreach(float u in new[]{-.45f,.45f})foreach(int q in new[]{-1,1})mesh.Beam(new(u*k,.1f*k,q*.15f*k),new(u*k,.52f*k,q*.15f*k),.02f,Vigas);var c=Pick([new("b8563f"),new("d9cba8"),new("4f6f8a"),new("c9a04a")]);mesh.Dome(new(0,.50f*k,0),.52f*k,.02f,c,Cloth,4,1);mesh.Box(0,.50f*k,0,1.04f*k,.03f,.40f*k,c,Cloth);foreach(float u in new[]{-.22f,.20f})Stand(mesh.World(new(u*k,.05f,0)),yaw+PI/2);}
        else if(load!=6)for(int i=0;i<7;i++)
        {
            float u=((i+.5f)/7-.58f)*1.5f*k,v=R(-.05f,.05f)*k;var at=new Vector3(u,.04f,v);
            if(load==0)mesh.Dome(at,.13f*k,R(.12f,.20f)*k,Pick([new("6f9442"),new("d2ab4a"),new("8aa850"),new("c0552f"),new("5b7f3a")],.06f),Cloth,7,3);else if(load==1)mesh.Dome(at,.14f*k,R(.16f,.24f)*k,Pick([new("e2a03c"),new("d6587a"),new("f0e4cc"),new("c33c3c"),new("e8c24a")],.05f),Cloth,7,3);
            else if(load==2)mesh.Dome(at,.17f*k,.30f*k,Pick([new("9aa250"),new("b2a65c"),new("7f9444")],.06f),Thatch,7,3);else if(load==3)mesh.Lathe(at,Pick(Fired),Clay,7,new(.04f*k,0),new(.085f*k,.09f*k),new(.05f*k,.19f*k),new(.06f*k,.21f*k));else mesh.Box(at.X,at.Y,at.Z,.17f*k,R(.10f,.20f)*k,.22f*k,R()<.6f?Pick(Tezontle):Cantera,Rubble);
        }
        var stern=new Vector3(-L*.86f,.10f*k,0);Stand(mesh.World(stern),yaw+PI/2);mesh.Beam(stern+new Vector3(.05f,.62f,.08f),stern+new Vector3(-.34f,-.30f,.24f),.016f,Vigas);if(R()<.35f)Stand(mesh.World(new(L*.62f,.08f*k,0)),yaw+PI/2);
    }
    // Hut on piles or stakes for ducks and fish traps in the open lake.
    private void DuckNets(float x,float z,float yaw){mesh.At(new(x,0,z),yaw);for(int i=0;i<7;i++){float u=(i-3)*.62f;mesh.Beam(new(u,-.5f,0),new(u,1.15f,0),.026f,Vigas);if(i<6){float g=.16f;for(int j=0;j<4;j++)mesh.Beam(new(u,.30f+j*.26f,0),new(u+.62f,.30f+j*.26f-g*.2f,0),.007f,new("b7ab8c"));for(int j=1;j<4;j++)mesh.Beam(new(u+j*.155f,.28f,0),new(u+j*.155f,1.08f,0),.006f,new("b7ab8c"));}}}

    // One bed of a floating garden: mud heaped between stakes, crops in strips, willows on the edge to hold it.
    private void Chinampa(Vector2 a,Vector2 b,float half,int kind)
    {
        var way=(b-a).Normalized();var over=way.Orthogonal();float len=a.DistanceTo(b);Color[] sets=[new("5f8238"),new("7f9c46"),new("93a24c"),new("4f7434"),new("a8a850"),new("688f4a")];int parts=Math.Max(2,(int)(len/1.9f));
        for(int i=0;i<parts;i++)
        {
            Vector2 c=a+way*len*(i+.06f)/parts,d=a+way*len*(i+.94f)/parts;float r=R();if(Inland(((c+d)/2).X,((c+d)/2).Y)<.15f)continue;
            if(r<.72f)CropField(c-over*half,d-over*half,d+over*half,c+over*half,Pick(sets,.08f),false,R()<.5f);
            else if(r<.90f){Color[] bloom=[new("e39b34"),new("d9527a"),new("efe2c4"),new("c23b38"),new("e6c34c"),new("9a62a8")];var tint=Pick(bloom,.04f);for(int j=0;j<26;j++){var p=c.Lerp(d,R(.04f,.96f))+over*R(-.9f,.9f)*half;mesh.At(Surface(p.X,p.Y),R(0,Tau));mesh.Dome(new(0,-.01f,0),.12f,.15f,new("55783a"),0,6,2);mesh.Dome(new(0,.10f,0),.085f,.07f,tint.Lightened(R(-.05f,.08f)),Cloth,6,2);}}
            else for(int j=0;j<9;j++){var p=c.Lerp(d,(j+.5f)/9)+over*R(-.5f,.5f)*half;Maguey(p.X,p.Y,R(.6f,.9f));}
        }
        for(float s=.4f;s<len;s+=R(.9f,1.6f))foreach(int q in new[]{-1,1}){if(R()<.30f)continue;var p=a+way*s+over*q*(half+.05f);if(Inland(p.X,p.Y)<-.12f)continue;Plant(Poplar,p.X,p.Y,R(1.3f,2.3f));}
    }
    // Sluice in the dyke: a stone gap with boards that can be drawn.
    private void Compuerta(Vector2 p,float yaw){mesh.At(new(p.X,.0f,p.Y),yaw);foreach(int q in new[]{-1,1}){mesh.Box(q*.46f,-1,0,.34f,2.0f,1.9f,Cantera.Darkened(.06f),Masonry);mesh.Beam(new(q*.24f,-.5f,0),new(q*.24f,1.7f,0),.07f,Vigas);}mesh.Box(0,-1,0,.46f,1.62f,.08f,Vigas.Lightened(.05f));mesh.Beam(new(-.42f,1.62f,0),new(.42f,1.62f,0),.09f,Vigas);mesh.Box(0,.80f,-.45f,1.2f,.06f,.62f,Plank);mesh.Box(0,.80f,.55f,1.2f,.06f,.42f,Plank);}
    // Hall of the merchants on the pattern of the Parian: shops under arches on every side, a court of stalls, four small towers.
    private void Parian()
    {
        const float w=6.8f,d=5.0f,h=1.62f,deep=1.35f;var wall=Tezontle[1];
        foreach(var (s,front) in new[]{(new Shell(0,d/2-deep/2-.15f,w,deep),0),(new Shell(0,-d/2+deep/2-.15f,w,deep),1),(new Shell(w/2-deep/2,-.15f,deep,d-2*deep),2),(new Shell(-w/2+deep/2,-.15f,deep,d-2*deep),3)})
        {
            mesh.Box(s.X,-.1f,s.Z,s.W,h+.1f,s.D,wall,Rubble);mesh.Box(s.X,h,s.Z,s.W-.08f,.02f,s.D-.08f,Ladrillo,Paving);Course(s,.86f,.06f,.05f,Cantera,Masonry);Course(s,h-.03f,.07f,.06f,Cantera,Masonry);
            float run=front<2?w:d-2*deep;int n=front<2?11:4,back=front^1;
            for(int i=0;i<n;i++)
            {
                float u=((i+.5f)/n-.5f)*(run-(front<2?1.3f:0));if(front<2&&i==n/2)continue;
                Arch(s,front,u,.02f,.36f,.70f,i%3==1?Cedro:Dark,.03f,Cantera);if(i%2==0)IronBalcony(s,front,u,.92f,.30f,.44f,Cedro,Cantera);else{Panel(s,front,u,.98f,.26f,.40f,.012f,Cantera,Masonry);Pane(s,front,u,1.02f,.17f,.30f,.022f,2,Cedro);}
                Arch(s,back,u,.02f,.34f,.66f,Dark,.02f,Cantera);
                if(front!=1&&i%2==1){var o=On(s,front,u,0,.30f);float a=front switch{0=>0,2=>PI/2,_=>-PI/2};var keep=mesh.Frame;mesh.Frame=keep*new Transform3D(new Basis(Vector3.Up,a),new(o.X,0,o.Z));LeanTo(0,-.26f,.50f,.50f,.56f,.74f,Pick([new("a94f3a"),new("cfc4aa"),new("b7a577")]),Cloth);mesh.Box(0,.02f,0,.36f,.16f,.18f,Pick([new("8c3f52"),new("d9b25c"),new("e3d6b8"),new("3f6d6a")]),Cloth);mesh.Frame=keep;}
            }
            if(front<2)Retablo(new(s.X,s.Z,s.W,s.D),1.0f,h*.98f,Cantera,true);
        }
        Battlement(new(0,-.15f,w,d),h+.02f,.16f,wall.Lightened(.05f),Rubble);
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){var t=new Shell(i*(w/2-.36f),-.15f+j*(d/2-.36f),.84f,.84f);mesh.Box(t.X,-.1f,t.Z,.84f,2.25f,.84f,wall.Darkened(.05f),Rubble);Quoins(t,.1f,2.10f,Cantera);Course(t,2.10f,.07f,.06f,Cantera,Masonry);for(int side=0;side<4;side++)Panel(t,side,0,1.66f,.13f,.28f,.016f,Dark);mesh.Dome(new(t.X,2.18f,t.Z),.36f,.30f,new("4f7a86"),Faience,12,4);Finial(new(t.X,2.46f,t.Z),.22f,false);}
        // The court: stalls of mats round a basin.
        mesh.Lathe(new(0,.02f,-.15f),Cantera,Masonry,8,new(.34f,0),new(.34f,.24f),new(.27f,.24f),new(.26f,.14f));mesh.Lathe(new(0,.18f,-.15f),new("567672"),Pool,8,new(.27f,0),new(.01f,.004f));
        for(int i=0;i<8;i++){float a=Tau*i/8,x=Cos(a)*1.55f,z=-.15f+Sin(a)*.78f;var mat=Pick(Tule,.06f);foreach(int q in new[]{-1,1})foreach(int r in new[]{-1,1})mesh.Beam(new(x+q*.26f,0,z+r*.18f),new(x+q*.26f,.46f,z+r*.18f),.022f,Vigas);Vector3 A=new(x-.32f,.45f,z+.24f),B=new(x+.32f,.46f,z+.24f),C=new(x+.32f,.52f,z-.24f),D=new(x-.32f,.51f,z-.24f);mesh.Face(A,B,C,D,mat,Thatch);mesh.Face(D,C,B,A,mat.Darkened(.35f),Thatch);for(int k=0;k<3;k++)Pannier(x+(k-1)*.17f,.02f,z,.065f,Pick([new("d9b44a"),new("b8342a"),new("5f8a3c"),new("e8dcb4")],.05f));}
        Banner(0,h+.6f,d/2-.3f,1.5f,new("ece4d2"));
    }
    private void MexicoLot(float x,float z,float yaw,float w,float d,int form){mesh.At(Surface(x,z),yaw);glazing=1;MexicoHome(form,w,d,1);}
}
