using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// The fortress of Malacca and what lay round it about 1600: scarped walls of laterite with bastions, the old tower of Albuquerque,
// the bridge with its sentry house, the earthwork of Tranqueira, the friars' hill, and the ships of the Straits.
internal sealed partial class Port
{
    private static readonly Color[] Laterite=[new("80614c"),new("866852"),new("7a5e4c"),new("93775f"),new("735a4a")];
    private static readonly Color Granite=new("a89c86");

    // Stone of the ramparts in hand: laterite in the Straits, volcanic tuff at Manila.
    private Color[] rampart=Laterite;

    // Scarped wall between two points: battered outside, a paved walk behind a parapet cut for guns. Outside lies to the left hand of
    // z pointing south: going east, the front looks south.
    private void Scarp(Vector2 a,Vector2 b,float ta,float tb,float thick,params Vector2[] gates)
    {
        var way=(b-a).Normalized();var face=new Vector2(-way.Y,way.X);float len=a.DistanceTo(b);int n=Math.Max(2,(int)Round(len/.70f));float yaw=Atan2(-way.Y,way.X);
        for(int i=0;i<n;i++)
        {
            float u0=len*i/n,u1=len*(i+1)/n;var m=a+way*(u0+u1)/2;if(gates.Any(g=>g.DistanceTo(m)<1.05f))continue;
            float top=Mathf.Lerp(ta,tb,(i+.5f)/n),low=Min(GroundAt(m.X+face.X*.8f,m.Y+face.Y*.8f),GroundAt(m.X,m.Y))-1.3f,l=len/n+.01f;var tone=rampart[0].Darkened(R(-.02f,.03f));
            mesh.At(new(m.X,0,m.Y),yaw);float z0=thick/2+.34f,z1=thick/2;Vector3 P(int q,float y,float z)=>new(q*l/2,y,z);
            mesh.Face(P(-1,low,z0),P(1,low,z0),P(1,top-.42f,z1),P(-1,top-.42f,z1),tone,Rubble);mesh.Box(0,low,-.02f,l,top-.42f-low,thick-.02f,tone.Darkened(.05f),Rubble);
            mesh.Beam(new(-l/2,top-.42f,z1+.03f),new(l/2,top-.42f,z1+.03f),.09f,Granite);mesh.Box(0,top-.44f,-.06f,l,.05f,thick-.10f,new("b09a7e"),Paving);
            if(i%2==0)mesh.Box(0,top-.42f,z1-.17f,l*1.42f,.42f,.32f,tone.Lightened(.04f),Rubble);else mesh.Box(0,top-.42f,z1-.17f,l,.17f,.32f,tone.Lightened(.04f),Rubble);
            if(i%2==1&&i%6==3)Gun(0,top-.40f,z1-.30f,0,.80f);
        }
        Claim((a.X+b.X)/2,(a.Y+b.Y)/2,yaw,len,thick+.5f);
    }
    // Iron gun on a ship's carriage, its muzzle towards local +z turned by the given angle.
    private void Gun(float x,float y,float z,float turn,float k=1)
    {
        var keep=mesh.Frame;mesh.Frame=keep*new Transform3D(new Basis(Vector3.Up,turn),new(x,y,z));var iron=new Color("33353a");var oak=new Color("6d4c33");
        mesh.Box(0,.07f*k,-.05f*k,.20f*k,.10f*k,.46f*k,oak);foreach(int q in new[]{-1,1}){mesh.Box(q*.10f*k,.10f*k,-.02f*k,.05f*k,.15f*k,.36f*k,oak.Lightened(.05f));foreach(float w in new[]{-.18f,.12f}){var c=new Vector3(q*.13f,.06f,w)*k;mesh.Beam(c,c+new Vector3(q*.05f*k,0,0),.13f*k,oak.Darkened(.2f));}}
        mesh.Beam(new Vector3(0,.23f,-.30f)*k,new Vector3(0,.25f,.10f)*k,.15f*k,iron);mesh.Beam(new Vector3(0,.25f,.08f)*k,new Vector3(0,.27f,.56f)*k,.105f*k,iron);mesh.Beam(new Vector3(0,.269f,.53f)*k,new Vector3(0,.272f,.60f)*k,.14f*k,iron.Lightened(.08f));mesh.Frame=keep;
    }
    // Sentry box of stone on the point of a bastion.
    private void Guerite(Vector3 p,float k=1)
    {
        mesh.At(p);mesh.Lathe(new(0,-.62f*k,0),rampart[1],Masonry,10,new(.02f,0),new(.25f*k,.42f*k),new(.29f*k,.46f*k),new(.25f*k,.50f*k),new(.25f*k,1.34f*k),new(.31f*k,1.38f*k),new(.31f*k,1.45f*k));mesh.Dome(new(0,.83f*k,0),.27f*k,.30f*k,Chunam[0],Plaster,12,5);mesh.Dome(new(0,1.12f*k,0),.06f*k,.09f*k,Granite,Masonry,6,3);
        for(int i=0;i<5;i++){float a=Tau*i/5;var o=new Vector3(Cos(a),0,Sin(a));var s=new Vector3(-Sin(a),0,Cos(a))*.045f*k;var c=o*.262f*k+Vector3.Up*.20f*k;mesh.Face(c+s,c-s,c-s+Vector3.Up*.30f*k,c+s+Vector3.Up*.30f*k,Dark);}
    }
    // Solid bastion on any plan. The ring runs like the walls, outside on the south when going east.
    private void Baluarte(Vector2[] ring,float top,int guns,int point,bool flag,string cloth="f0ebe0")
    {
        int n=ring.Length;var c=ring.Aggregate(Vector2.Zero,(s,p)=>s+p)/n;var tone=rampart[1];float low=ring.Min(p=>GroundAt(p.X,p.Y))-1.4f;mesh.At(Vector3.Zero);
        for(int i=0;i<n;i++)
        {
            Vector2 a=ring[i],b=ring[(i+1)%n],oa=(a-c).Normalized()*.42f,ob=(b-c).Normalized()*.42f;Vector3 V(Vector2 p,float y)=>new(p.X,y,p.Y);var t=(b-a).Normalized();var face=new Vector2(-t.Y,t.X);float len=a.DistanceTo(b);
            mesh.Face(V(a+oa,low),V(b+ob,low),V(b,top),V(a,top),tone.Darkened(R(0,.07f)),Rubble);mesh.Face(V(a,top-.02f),V(b,top-.02f),V(c,top-.02f),V(c,top-.02f),new("b09a7e"),Paving);mesh.Beam(V(a+oa*.12f,top-.02f),V(b+ob*.12f,top-.02f),.10f,Granite);mesh.Beam(V(a+oa,low+1.2f),V(a,top),.13f,Granite.Darkened(.06f));
            int m=Math.Max(1,(int)Round(len/.62f));float yaw=Atan2(-t.Y,t.X);
            for(int k=0;k<m;k++){var p=a+t*len*((k+.5f)/m)-face*.17f;mesh.At(new(p.X,top,p.Y),yaw);bool cut=m>2&&k%2==1;mesh.Box(0,-.05f,0,len/m+.02f,cut?.20f:.47f,.34f,tone.Lightened(.04f),Rubble);if(cut&&guns-->0)Gun(0,0,-.32f,0,1.05f);}
            mesh.At(Vector3.Zero);
        }
        for(int i=0;i<n;i++){var a=ring[i];var b=ring[(i+1)%n];var m=(a+b)/2;Claim((m.X+c.X)/2,(m.Y+c.Y)/2,Atan2(-(b-a).Y,(b-a).X),a.DistanceTo(b),m.DistanceTo(c)+.4f);}
        decks.Add(new(c,0,1.6f,1.6f,top));for(int i=0;i<3;i++)Stand(new(c.X+R(-.7f,.7f),top,c.Y+R(-.7f,.7f)),R(0,Tau));
        if(point>=0){var p=ring[point];Guerite(new(p.X,top+.28f,p.Y),1.05f);}if(flag){mesh.At(new(c.X,top,c.Y));Banner(0,0,0,2.6f,new(cloth));}
    }
    // Drum of the oldest work, by the mouth of the river.
    private void DrumTower(Vector2 p,float r,float top,float low)
    {
        mesh.At(new(p.X,0,p.Y));var tone=rampart[2];mesh.Lathe(Vector3.Zero,tone,Rubble,24,new(r+.36f,low),new(r,top));mesh.Lathe(Vector3.Zero,Granite,Masonry,24,new(r,top-.06f),new(r+.08f,top-.03f),new(r+.08f,top+.04f),new(r,top+.05f));mesh.Lathe(Vector3.Zero,new("b09a7e"),Paving,24,new(r,top),new(.01f,top+.01f));
        for(int i=0;i<16;i++){float a=Tau*i/16;var keep=mesh.Frame;mesh.Frame=keep*new Transform3D(new Basis(Vector3.Up,PI/2-a),new((r-.17f)*Cos(a),top,(r-.17f)*Sin(a)));bool cut=i%2==1;mesh.Box(0,-.05f,0,Tau*r/16+.03f,cut?.20f:.48f,.34f,tone.Lightened(.05f),Rubble);if(cut)Gun(0,0,-.30f,0,.95f);mesh.Frame=keep;}
        Claim(p.X,p.Y,0,2*r,2*r);
    }
    // Gate of the fortress: rusticated piers, a round arch and over it the arms of the king between two ships in relief.
    private void SeaGate(Vector2 p,float yaw,float top,bool grand)
    {
        float g=GroundAt(p.X,p.Y);mesh.At(new(p.X,g,p.Y),yaw);float w=grand?2.7f:2.2f,h=top-g+(grand?.55f:.25f),d=1.7f;var s=new Shell(0,0,w,d);mesh.Box(0,-1.2f,0,w,1.2f+h,d,rampart[3],Masonry);Course(s,h-.10f,.12f,.12f,Granite,Masonry);
        foreach(int side in new[]{0,1}){Arch(s,side,0,-.02f,1.02f,1.42f,Dark,.03f,Granite);foreach(int q in new[]{-1,1}){Panel(s,side,q*(w/2-.17f),0,.24f,h-.10f,.08f,Granite,Masonry);for(float y=.1f;y<1.4f;y+=.32f)Panel(s,side,q*.66f,y,.16f,.17f,.055f,Granite.Darkened(.06f),Masonry);}Ledge(s,side,0,1.60f,w-.4f,.07f,.10f,Granite,Masonry);if(grand){Panel(s,side,0,1.74f,.52f,.50f,.05f,Lioz,Masonry);Panel(s,side,0,1.80f,.30f,.36f,.075f,new("8a2a26"));foreach(int q in new[]{-1,1})Panel(s,side,q*.58f,1.80f,.34f,.30f,.045f,Lioz.Darkened(.05f),Masonry);}}
        Battlement(s,h,.20f,rampart[3],Masonry);if(grand){Vector3 a=new(-.7f,h+.18f,d/2-.1f),b=new(.7f,h+.18f,d/2-.1f),c=new(0,h+.62f,d/2-.1f);mesh.Face(a,b,c,c,Granite,Masonry);mesh.Face(b,a,c,c,Granite,Masonry);mesh.Lathe(new(0,h+.58f,d/2-.1f),Lioz,Masonry,6,new(.07f,0),new(.02f,.14f),new(.10f,.20f),new(.01f,.32f));Banner(0,h,-.4f,1.9f,new("f0ebe0"));}
        foreach(int q in new[]{-1,1})Stand(mesh.World(new(q*.75f,0,d/2+.45f)),yaw);
    }

    // A Famosa, the castle that Albuquerque set by the river in 1511: a court with round corners and a tower of five floors.
    private void AFamosa(Vector2 c,float turn)
    {
        const float w=5.6f,d=5.0f;var stone=rampart[1];float g=GroundAt(c.X,c.Y);var seat=new Vector3(c.X,g,c.Y);mesh.At(seat,turn);var court=new Shell(0,0,w,d);mesh.Box(0,-1.2f,0,w,1.26f,d,new("a8957c"),Paving);const float h=1.75f;
        foreach(var (x,z,l,t) in new[]{(0f,d/2-.22f,w,.44f),(0f,-d/2+.22f,w,.44f),(-w/2+.22f,0f,.44f,d),(w/2-.22f,0f,.44f,d)}){mesh.Box(x,-1.4f,z,l,1.4f+h,t,stone.Darkened(R(0,.05f)),Rubble);bool along=l>t;float run=along?l:t;int n=(int)(run/.36f);for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*run;mesh.Box(along?x+u:x+Sign(x)*.12f,h,along?z+Sign(z)*.12f:z+u,along?.20f:.13f,.24f,along?.13f:.20f,stone.Lightened(.05f),Rubble);}}
        foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1}){mesh.Lathe(new(a*(w/2-.1f),0,b*(d/2-.1f)),stone.Darkened(.03f),Rubble,16,new(.80f,-1.4f),new(.62f,.3f),new(.60f,2.2f),new(.70f,2.32f),new(.70f,2.42f),new(.01f,2.43f));for(int k=0;k<8;k++){float t=Tau*k/8;mesh.Box(a*(w/2-.1f)+.58f*Cos(t),2.42f,b*(d/2-.1f)+.58f*Sin(t),.20f,.22f,.20f,stone.Lightened(.05f),Rubble);}}
        Arch(court,0,-1.35f,-.02f,.86f,1.20f,Dark,.03f,Granite);
        // Quarters of the captain along the back wall.
        var hall=new Shell(1.15f,-d/2+1.0f,2.7f,1.15f);mesh.Box(hall.X,0,hall.Z,hall.W,1.36f,hall.D,Chunam[1],Plaster);for(int i=0;i<4;i++){Arch(hall,0,((i+.5f)/4-.5f)*hall.W*.94f,0,.40f,.54f,Opened,.02f,Lioz);Pane(hall,0,((i+.5f)/4-.5f)*hall.W*.94f,.80f,.22f,.34f,.02f,1,Lioz);}HipRoof(hall,1.36f,.62f,.14f,Pick(StraitsTile,.05f));
        // The keep, forty paces high when the town was young.
        var s=new Shell(-.95f,-.35f,2.25f,2.25f);const float each=1.16f;float top=5*each;mesh.Box(s.X,-1.2f,s.Z,s.W+.24f,1.9f,s.D+.24f,stone.Darkened(.08f),Rubble);mesh.Box(s.X,0,s.Z,s.W,top,s.D,stone,Rubble);Quoins(s,.7f,top,Granite);
        for(int k=0;k<5;k++){float y=k*each;if(k>0)Course(s,y-.04f,.07f,.05f,Granite,Masonry);for(int side=0;side<4;side++){if(k==0){if(side==0)Arch(s,side,0,0,.52f,.84f,Dark,.03f,Granite);continue;}for(int i=0;i<(k>2?2:1);i++){float u=k>2?(i-.5f)*1.0f:0;if(k==4)Arch(s,side,u,y+.26f,.34f,.60f,Opened,.03f,Lioz);else if(k==3)Pane(s,side,u,y+.30f,.28f,.42f,.02f,1,Lioz);else Panel(s,side,u,y+.34f,.12f,.42f,.02f,Dark);}}}
        // Machicoulis, battlements, four pepper pots and a small tiled lantern house.
        for(int side=0;side<4;side++)for(int i=0;i<8;i++){var p=On(s,side,((i+.5f)/8-.5f)*s.W,top-.22f,.06f);mesh.Box(p.X,p.Y,p.Z,.13f,.24f,.13f,Granite,Masonry);}var crown=new Shell(s.X,s.Z,s.W+.30f,s.D+.30f);mesh.Box(s.X,top,s.Z,crown.W,.14f,crown.D,stone.Lightened(.06f),Masonry);Battlement(crown,top+.14f,.24f,stone.Lightened(.04f),Rubble);
        foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1}){var p=new Vector3(s.X+a*crown.W/2,0,s.Z+b*crown.D/2);mesh.Lathe(p,Chunam[0],Plaster,10,new(.02f,top-.55f),new(.27f,top-.10f),new(.27f,top+.72f),new(.33f,top+.76f),new(.33f,top+.82f));mesh.Lathe(p,StraitsTile[1],Tile,10,new(.35f,top+.80f),new(.02f,top+1.32f));}
        var lamp=new Shell(s.X,s.Z,1.15f,1.15f);mesh.Box(s.X,top+.1f,s.Z,1.15f,.78f,1.15f,Chunam[0],Plaster);for(int side=0;side<4;side++)Arch(lamp,side,0,top+.24f,.34f,.46f,Opened,.02f,Lioz);HipRoof(lamp,top+.88f,.95f,.12f,StraitsTile[0]);Banner(s.X,top+1.4f,s.Z,2.2f,new("f0ebe0"));
        foreach(var (x,z,a) in new[]{(1.0f,1.3f,.3f),(1.7f,1.0f,-.4f)})Gun(x,.06f,z,a,1.1f);for(int i=0;i<4;i++)Cask(R(.4f,2.0f),R(.4f,1.0f),.8f);for(int i=0;i<9;i++)Stand(mesh.World(new(R(-.2f,2.0f),.07f,R(0,1.8f))),R(0,Tau));
        Claim(c.X,c.Y,turn,w+1.2f,d+1.2f);
    }

    // Stone bridge of the Customs Gate: low arches, a parapet and in the middle a sentry house with a tiled roof.
    private void StraitsBridge(Vector2 a,Vector2 b,float w)
    {
        var way=(b-a).Normalized();float len=a.DistanceTo(b),yaw=Atan2(-way.Y,way.X);var m=(a+b)/2;float deck=1.22f;var stone=rampart[3];mesh.At(new(m.X,0,m.Y),yaw);const int n=4;float bay=len/n;
        for(int i=0;i<=n;i++){float u=(i-n/2f)*bay;mesh.Box(u,-2.2f,0,.46f,2.2f+deck-.2f,w,stone.Darkened(.06f),Masonry);foreach(int q in new[]{-1,1})mesh.Lathe(new(u,-2.2f,q*w/2),stone.Darkened(.04f),Masonry,8,new(.23f,0),new(.23f,2.6f),new(.02f,2.9f));}
        for(int i=0;i<n;i++)Vault((i-n/2f)*bay+.22f,(i+1-n/2f)*bay-.22f,.25f,deck-.02f,w/2,stone,Masonry);
        mesh.Box(0,deck-.03f,0,len+.8f,.07f,w,new("b09a7e"),Paving);foreach(int q in new[]{-1,1}){mesh.Box(0,deck,q*(w/2-.07f),len+.8f,.30f,.14f,stone.Lightened(.05f),Masonry);mesh.Box(0,deck+.29f,q*(w/2-.07f),len+.84f,.05f,.19f,Granite,Masonry);}
        var s=new Shell(0,0,1.5f,w+.36f);foreach(int e in new[]{-1,1})mesh.Box(0,deck-1.0f,e*(s.D/2-.12f),s.W,1.0f+1.30f,.24f,Chunam[0],Plaster);mesh.Box(0,deck+1.22f,0,s.W,.62f,s.D,Chunam[0],Plaster);foreach(int side in new[]{2,3})Arch(s,side,0,deck,w-.5f,1.18f,Dark,.02f,Granite);foreach(int side in new[]{0,1})for(int i=-1;i<2;i+=2)Pane(s,side,i*.36f,deck+1.34f,.22f,.30f,.02f,1,Lioz);foreach(int side in new[]{2,3})Pane(s,side,0,deck+1.36f,.24f,.30f,.02f,1,Lioz);HipRoof(s,deck+1.84f,.80f,.18f,StraitsTile[1]);Banner(0,deck+2.4f,0,1.2f,new("f0ebe0"));
        decks.Add(new(m,yaw,len+.9f,w,deck+.04f));for(int i=0;i<16;i++){float u=R(-.5f,.5f)*len;if(Abs(u)<.9f)continue;Stand(mesh.World(new(u,deck+.05f,R(-.32f,.32f)*w)),yaw+(R()<.5f?PI/2:-PI/2));}
        for(float t=0;t<=len;t+=.5f){var p=a+way*t;Claim(p.X,p.Y,yaw,.7f,w,Way);}
    }

    // Earth bank with a stockade of trunks, as it closed the quarter of Upeh on the landward side.
    private void Stockade(Vector2[] line,params Vector2[] gates)
    {
        var pts=Curve(line);for(int i=1;i<pts.Length;i++)
        {
            Vector2 a=pts[i-1],b=pts[i],m=(a+b)/2;var t=(b-a).Normalized();float len=a.DistanceTo(b)+.02f,yaw=Atan2(-t.Y,t.X);if(Inland(m.X,m.Y)<.4f)continue;if(gates.Any(g=>g.DistanceTo(m)<.9f))continue;float g0=GroundAt(m.X,m.Y);mesh.At(new(m.X,g0,m.Y),yaw);var bank=new Color("8a7048").Darkened(R(0,.08f));const float h=.62f;
            foreach(int q in new[]{-1,1})mesh.Face(new(-q*len/2,-.5f,q*1.05f),new(q*len/2,-.5f,q*1.05f),new(q*len/2,h,q*.42f),new(-q*len/2,h,q*.42f),q>0?bank:new("768a48"),q>0?Clay:CityMesh.Grass);mesh.Box(0,h-.06f,0,len,.07f,.86f,new("a5764f"),Paving);
            int n=Math.Max(2,(int)Round(len/.13f));for(int k=0;k<n;k++){float u=((k+.5f)/n-.5f)*len,y=h+R(.50f,.62f);var wood=Pick(Merbau,.10f);mesh.Beam(new(u,h-.4f,.36f),new(u,y,.36f),.115f,wood);}mesh.Beam(new(-len/2,h+.36f,.30f),new(len/2,h+.36f,.30f),.05f,Merbau[2]);Claim(m.X,m.Y,yaw,len+.1f,2.1f);if(i%9==0)Stand(new(m.X,g0+h,m.Y),yaw);
        }
        foreach(var g in gates){int at=0;for(int i=1;i<pts.Length;i++)if(pts[i].DistanceTo(g)<pts[at].DistanceTo(g))at=i;var t=(pts[Math.Min(at+1,pts.Length-1)]-pts[Math.Max(0,at-1)]).Normalized();mesh.At(Surface(g.X,g.Y),Atan2(-t.Y,t.X));foreach(int q in new[]{-1,1})mesh.Box(q*.86f,-.6f,0,.42f,2.4f,1.3f,rampart[1],Rubble);mesh.Box(0,1.36f,0,1.34f,.50f,1.2f,Merbau[1]);HipRoof(new(0,0,2.2f,1.3f),1.84f,.62f,.16f,StraitsTile[2]);Claim(g.X,g.Y,0,1.0f,1.0f,Way);}
    }

    // Grave of a Chinese family: a curved wall like the arms of a chair set in the slope.
    private void HorseshoeGrave(float x,float z,float yaw,float k)
    {
        mesh.At(Surface(x,z),yaw);var stone=new Color("c8bfa8").Darkened(R(0,.12f));for(int i=0;i<9;i++){float a=PI*(i-.6f)/7.8f,b=PI*(i+.4f)/7.8f;Vector3 P(float t)=>new(.52f*k*Cos(t),0,-.52f*k*Sin(t)+.05f);float h=(.20f+.20f*Sin(PI*(i+.5f)/9))*k;var m=(P(a)+P(b))/2;var keep=mesh.Frame;mesh.Frame=keep*new Transform3D(new Basis(Vector3.Up,(a+b)/2+PI/2),m);mesh.Box(0,-.3f,0,.22f*k,.3f+h,.10f*k,stone,Plaster);mesh.Frame=keep;}
        mesh.Dome(new(0,-.05f,-.10f*k),.36f*k,.26f*k,new("6f8a42"),CityMesh.Grass,12,4);mesh.Box(0,-.1f,.30f*k,.20f*k,.10f+.34f*k,.06f*k,stone.Darkened(.12f),Masonry);mesh.Box(0,-.1f,.44f*k,.72f*k,.13f,.30f*k,stone,Paving);
    }
    // Well of the hill, never dry, inside a low round wall.
    private void HillWell(float x,float z){mesh.At(Surface(x,z));mesh.Lathe(Vector3.Zero,rampart[3],Masonry,20,new(1.15f,-.4f),new(1.15f,.62f),new(.98f,.66f),new(.98f,.05f));mesh.Lathe(new(0,.06f,0),new("a8957c"),Paving,20,new(.98f,0),new(.01f,.005f));mesh.Lathe(new(0,0,0),Granite,Masonry,14,new(.42f,0),new(.42f,.36f),new(.32f,.36f),new(.31f,.12f));mesh.Lathe(new(0,.13f,0),new("2f4a48"),Pool,14,new(.31f,0),new(.001f,.001f));Claim(x,z,0,2.4f,2.4f);for(int i=0;i<6;i++)Stand(mesh.World(new(R(-.8f,.8f),.07f,R(.5f,.8f))),R(0,Tau));}

    // Ships of Asia. 0: junk of Fujian with battened sails; 1: great jong of Java with three canted sails; 2: trading perahu; 3: fishing perahu.
    private void AsianShip(float x,float z,float yaw,int kind,bool sail,float k)
    {
        mesh.At(new(x,0,z),yaw);var hull=kind switch{0=>new Color("7a5438"),1=>new("6a4e38"),2=>new("80603f"),_=>new("8f6f4a")};hull=hull.Darkened(R(-.06f,.06f));const int n=11;
        float half=kind switch{0=>2.6f,1=>3.0f,2=>1.9f,_=>1.15f},beam=kind switch{0=>.80f,1=>.86f,2=>.46f,_=>.24f},side_=kind switch{0=>.66f,1=>.72f,2=>.36f,_=>.18f},aft=kind switch{0=>1.30f,1=>.72f,2=>.52f,_=>.40f},fore=kind switch{0=>.72f,1=>.70f,2=>.66f,_=>.52f};
        Vector3 P(int i,float q,float y){float t=i/(float)n*2-1,b=beam*(t>0?1-(kind==0?.62f:.94f)*Pow(t,2.6f):1-(kind==0?.34f:.90f)*Pow(-t,2.6f)),up=y>0?(t<0?aft:fore)*Pow(Abs(t),2.3f)*(y/side_):.10f*t*t;return new Vector3(t*half+(y>0?.14f*half*Pow(Abs(t),3)*Sign(t)*(y/side_):0),y+up,q*b)*k;}
        for(int i=0;i<n;i++)
        {
            foreach(int q in new[]{-1,1}){foreach(var (y0,y1,s0,s1,c) in new[]{(-.45f,.10f,.55f,.92f,hull.Darkened(.22f)),(.10f,side_,.92f,1f,kind==0&&i>8?new Color("a8483a"):hull)}){Vector3 a=P(i,q*s0,y0),b=P(i+1,q*s0,y0),d=P(i+1,q*s1,y1),e=P(i,q*s1,y1);if(q>0)mesh.Face(a,b,d,e,c);else mesh.Face(b,a,e,d,c);}mesh.Beam(P(i,q,side_),P(i+1,q,side_),.07f*k,hull.Lightened(.16f));if(kind<3)mesh.Beam(P(i,q*1.02f,side_*.6f),P(i+1,q*1.02f,side_*.6f),.05f*k,kind==0?new("d8cdb4"):hull.Darkened(.28f));}
            float v=side_*.72f;mesh.Face(P(i,.95f,v),P(i+1,.95f,v),P(i+1,-.95f,v),P(i,-.95f,v),hull.Lightened(.22f));
        }
        foreach(int e in new[]{0,n}){Vector3 a=P(e,.55f,-.45f),b=P(e,-.55f,-.45f),c=P(e,-1,side_),d=P(e,1,side_);var tone=kind==0?new Color(e==0?"8c3a2e":"b04a38"):hull.Darkened(.1f);if(e==0)mesh.Face(b,a,d,c,tone);else mesh.Face(a,b,c,d,tone);}
        if(kind==0)foreach(int q in new[]{-1,1}){var p=P(n-1,q*1.0f,side_*.74f)+new Vector3(0,0,q*.03f*k);mesh.Lathe(p,new("efe8d8"),0,8,new(.001f,-.09f*k),new(.10f*k,0),new(.001f,.09f*k));mesh.Lathe(p+new Vector3(0,0,q*.05f*k),Dark,0,6,new(.001f,-.045f*k),new(.055f*k,0),new(.001f,.045f*k));}
        float floor=side_*.72f*k;
        void MatSail(float mx,float foot,float tall,float wide,float turn,Color tint)
        {
            // Battened lug sail: five panels that spread upwards like a fan.
            mesh.Beam(new(mx,floor-.3f,0),new(mx,(foot+tall+.45f)*k,0),.12f*k,Merbau[1]);if(!sail){for(int i=0;i<5;i++)mesh.Beam(new(mx-wide*.55f*k,(foot+.10f+i*.07f)*k,.10f*k),new(mx+wide*.45f*k,(foot+.12f+i*.07f)*k,.10f*k),.075f*k,tint.Darkened(.05f*(i%2)));return;}
            float c=Cos(turn),s=Sin(turn);Vector3 Q(float u,float v){float a=-.30f*wide*(1+.10f*v),b=.70f*wide*(1+.30f*Sin(v*2.4f));float r=Mathf.Lerp(a,b,u),bow=.18f*wide*Sin(PI*u)*(.4f+.6f*v);return new Vector3(mx/k-r*c+bow*s,foot+tall*v+.22f*tall*(1-u)*v*v*0+.16f*tall*u*v,.12f+r*s+bow*c)*k;}
            const int rows=6;for(int j=0;j<rows;j++)for(int i=0;i<3;i++){Vector3 a=Q(i/3f,j/(float)rows),b=Q((i+1)/3f,j/(float)rows),d=Q((i+1)/3f,(j+1f)/rows),e=Q(i/3f,(j+1f)/rows);var t=tint.Darkened(.05f*(j%2));mesh.Face(a,b,d,e,t,Cloth);mesh.Face(b,a,e,d,t.Darkened(.14f),Cloth);if(i==0)for(int r=0;r<3;r++)mesh.Beam(Q(r/3f,j/(float)rows),Q((r+1)/3f,j/(float)rows),.035f*k,Khar[1].Darkened(.2f));}for(int r=0;r<3;r++)mesh.Beam(Q(r/3f,1),Q((r+1)/3f,1),.06f*k,Merbau[1]);
        }
        void Tanja(float mx,float tall,float wide,Color tint)
        {
            // Canted oblong sail of the islands between two yards, on a mast of three legs.
            foreach(float q in new[]{-.16f,.16f})mesh.Beam(new(mx-.12f*k,floor-.1f,q*k),new(mx,(tall+.5f)*k,0),.06f*k,Khar[1].Darkened(.12f));mesh.Beam(new(mx+.42f*k,floor-.1f,0),new(mx,(tall+.5f)*k,0),.05f*k,Khar[1].Darkened(.12f));
            Vector3 Q(float u,float v){float a=(u-.42f)*wide,b=(v-.45f)*tall*.80f,t=.42f,bow=.16f*wide*Sin(PI*u)*Sin(PI*(.15f+.7f*v));return new Vector3(mx/k+a*Cos(t)-b*Sin(t)*.55f,tall*.62f+a*Sin(t)+b*Cos(t)*.95f,.16f+bow)*k;}
            if(sail)for(int j=0;j<4;j++)for(int i=0;i<5;i++){Vector3 a=Q(i/5f,j/4f),b=Q((i+1)/5f,j/4f),d=Q((i+1)/5f,(j+1)/4f),e=Q(i/5f,(j+1)/4f);var t=tint.Darkened(.06f*(i%2));mesh.Face(a,b,d,e,t,Cloth);mesh.Face(b,a,e,d,t.Darkened(.14f),Cloth);}
            if(sail)foreach(float v in new[]{0f,1f})for(int i=0;i<5;i++)mesh.Beam(Q(i/5f,v),Q((i+1)/5f,v),.05f*k,Khar[0]);else foreach(float o in new[]{.10f,.17f,.24f})mesh.Beam(new Vector3(mx/k-wide*.45f,side_+.55f+o,.12f)*k,new Vector3(mx/k+wide*.5f,side_+.85f+o,.12f)*k,.09f*k,tint.Darkened(.08f));
        }
        void Awning(float cx,float l,float w,float h){foreach(int e in new[]{-1,1})foreach(int q in new[]{-1,1})mesh.Beam(new((cx+e*l*.45f)*k,floor,q*w*.45f*k),new((cx+e*l*.45f)*k,floor+h*k,q*w*.45f*k),.035f*k,Khar[1]);Gabled(new(cx*k,0,l*k,w*k),floor+h*k,.20f*k,.06f,Pick(Attap,.05f),Thatch,Mat[1],Thatch,false,.06f);}
        var matting=Pick([new Color("b8965a"),new("a8854e"),new("c4a468")],.05f);
        switch(kind)
        {
            case 0:{var castle=new Shell(-half*.70f*k,0,half*.46f*k,beam*1.18f*k);mesh.Box(castle.X,floor,0,castle.W,.86f*k,castle.D,hull.Lightened(.08f));for(int q=0;q<2;q++)for(int i=0;i<3;i++)Pane(castle,q,((i+.5f)/3-.5f)*castle.W,floor+.40f*k,.18f*k,.22f*k,.02f,1,new("a8483a"));Gabled(castle,floor+.86f*k,.18f*k,.07f,Kawara[1],TubeTile,hull,0,false,.06f);MatSail(.05f*k,1.0f,3.7f,2.1f,.22f,matting);MatSail(half*.62f*k,1.35f,2.4f,1.35f,.16f,matting.Darkened(.05f));MatSail(-half*.84f*k,2.3f,1.5f,.95f,.10f,matting.Lightened(.04f));mesh.Box(-half*1.08f*k,-.5f*k,0,.36f*k,1.5f*k,.07f*k,hull.Darkened(.25f));break;}
            case 1:{var castle=new Shell(-half*.62f*k,0,half*.44f*k,beam*1.3f*k);mesh.Box(castle.X,floor,0,castle.W,.60f*k,castle.D,Mat[1],Thatch);Gabled(castle,floor+.60f*k,.34f*k,.10f,Attap[1],Thatch,Mat[2],Thatch,false,.10f);Awning(half*.02f,half*.40f,beam*1.2f,.52f);Tanja(-half*.12f*k,3.6f,2.7f,matting);Tanja(half*.44f*k,3.1f,2.3f,matting.Darkened(.06f));Tanja(-half*.74f*k,2.7f,1.6f,matting.Lightened(.05f));mesh.Beam(new Vector3(half*.95f,side_+fore*.8f,0)*k,new Vector3(half*1.45f,side_+fore+.55f,0)*k,.09f*k,hull);foreach(int q in new[]{-1,1})mesh.Beam(new Vector3(-half*.92f,side_+.5f,q*beam*.5f)*k,new Vector3(-half*1.02f,-.6f,q*beam*.62f)*k,.09f*k,hull.Darkened(.2f));break;}
            case 2:Awning(-half*.34f,half*.62f,beam*1.5f,.34f);Tanja(half*.16f*k,2.3f,1.8f,matting);break;
            default:if(sail)Tanja(.10f*k,1.5f,1.2f,matting.Lightened(R(0,.1f)));else if(R()<.4f)Awning(-half*.25f,half*.6f,beam*1.5f,.26f);else for(int i=0;i<2;i++)mesh.Dome(new Vector3((i-.5f)*.44f,side_*.7f,0)*k,.13f*k,.10f*k,Pick([new("8a8474"),new("6f7a72"),new("9c7f55")],.08f),Cloth,7,2);break;
        }
        int crew=kind switch{0=>6,1=>7,2=>3,_=>1};for(int i=0;i<crew;i++)Stand(mesh.World(new(R(-.35f,.62f)*half*k,floor,R(-.35f,.35f)*beam*k)),R(0,Tau));
    }
    // Perahu hauled up on the sand.
    private void Beached(float x,float z,float yaw){mesh.At(Surface(x,z)+Vector3.Up*.02f,yaw);var hull=Pick([new Color("8a6a46"),new("6f5540"),new("4f6a64"),new("8a4a3a")],.06f);const int n=6;Vector3 P(int i,float q,float y){float t=i/(float)n*2-1;return new(t*.98f,y+(y>.1f?.20f*t*t:.03f*t*t),q*.20f*(1-.90f*Pow(Abs(t),2.6f)));}for(int i=0;i<n;i++){foreach(int q in new[]{-1,1}){Vector3 a=P(i,q*.55f,0),b=P(i+1,q*.55f,0),c=P(i+1,q,.22f),d=P(i,q,.22f);if(q>0)mesh.Face(a,b,c,d,hull);else mesh.Face(b,a,d,c,hull);mesh.Beam(d,c,.035f,hull.Lightened(.18f));}mesh.Face(P(i,.8f,.10f),P(i+1,.8f,.10f),P(i+1,-.8f,.10f),P(i,-.8f,.10f),hull.Darkened(.18f));}foreach(float t in new[]{-.4f,.1f,.5f})mesh.Box(t,.17f,0,.08f,.025f,.34f,hull.Lightened(.2f));}

    // Market hall of the Straits: tiled sheds on posts round an open floor.
    private void StraitsMarket()
    {
        const float w=6.9f,d=5.4f;mesh.Box(0,-.3f,0,w,.32f,d,new("b39a7c"),Paving);var tile=StraitsTile[1];
        void Shed(float x,float z,float l,float t,bool turned){int n=(int)(l/.8f);for(int i=0;i<=n;i++)foreach(int q in new[]{-1,1}){float u=(i/(float)n-.5f)*(l-.12f);var p=turned?new Vector3(x+q*(t/2-.06f),0,z+u):new(x+u,0,z+q*(t/2-.06f));mesh.Box(p.X,0,p.Z,.13f,.96f,.13f,Chunam[0],Plaster);}StraitsRoof(turned?new(x,z,t,l):new(x,z,l,t),.94f,.66f,tile,Chunam[1],true);}
        Shed(0,-d/2+.85f,w-.3f,1.5f,false);foreach(int q in new[]{-1,1})Shed(q*(w/2-.80f),.72f,d-2.0f,1.3f,true);var s=new Shell(0,-.05f,1.5f,1.5f);foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})mesh.Box(a*.66f,0,s.Z+b*.66f,.18f,1.5f,.18f,Chunam[2],Plaster);HipRoof(s,1.48f,.95f,.26f,tile);var lamp=new Shell(0,s.Z,.62f,.62f);mesh.Box(0,1.95f,s.Z,.62f,.46f,.62f,Chunam[2],Plaster);HipRoof(lamp,2.38f,1.0f,.14f,tile);
        for(int i=0;i<7;i++){float x=(i-3)*.86f;mesh.Box(x,0,-d/2+1.0f,.66f,.34f,.42f,Merbau[3]);for(int k=0;k<4;k++)mesh.Dome(new(x+(k-1.5f)*.15f,.34f,-d/2+1.0f),.06f,.06f,Pick([new("8a3b20"),new("c98a34"),new("4c3a2a"),new("d9cfae"),new("6f8a3a")],.06f),Cloth,6,2);}Jars(-1.9f,1.9f,5);for(int i=0;i<5;i++)Barrel(1.0f+i*.22f,.02f,2.0f,.09f);
    }
}
