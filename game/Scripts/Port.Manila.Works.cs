using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Monuments of Manila about 1600: Fort Santiago on the point between river and bay, the walls that governor Dasmarinas raised
// from 1590 with the round tower of Guia, the church of Saint Augustine still in its scaffolding, the blocks of the Parian,
// village churches of palm and timber, outrigger boats and the stake nets of the bay.
internal sealed partial class Port
{
    // Highest ground near a point, so that a wall never sinks into a slope.
    private float Crest(Vector2 p,float h){float g=-1;for(int i=0;i<12;i++){var q=p+Vector2.FromAngle(Tau*i/12)*1.4f;g=Max(g,GroundAt(q.X,q.Y));}return Max(g,.3f)+h;}
    private void RampartGate(Vector2 a,Vector2 b,float t,float top,bool grand){var way=(b-a).Normalized();SeaGate(a.Lerp(b,t),Atan2(-way.Y,way.X),top,grand);}

    // Three curtains, a battery on the point, quarters of the garrison, the tower of the watch and wells of powder within.
    private void FortSantiago(Vector2 tip,Vector2 bay,Vector2 neck,Vector2 gate)
    {
        float tt=Crest(tip,2.5f),tb=Crest(bay,2.4f),tn=Crest(neck,2.4f);Vector2 V(float x,float z)=>new(x,z);
        Scarp(tip+V(1.2f,.9f),bay+V(-1.0f,.5f),tt-.3f,tb-.3f,1.1f);Scarp(bay+V(.1f,-.9f),neck+V(.7f,.8f),tb-.3f,tn-.3f,1.1f,gate);Scarp(neck+V(-.8f,.2f),tip+V(-.2f,-1.2f),tn-.3f,tt-.3f,1.1f);
        var d=(neck-bay).Normalized();SeaGate(gate,Atan2(-d.Y,d.X),tb-.2f,true);
        Baluarte([tip+V(-1.0f,1.6f),tip+V(1.8f,1.7f),tip+V(2.0f,-.6f),tip+V(.4f,-2.0f),tip+V(-2.2f,-.4f)],tt,6,4,true);
        Baluarte([bay+V(-1.6f,1.0f),bay+V(.6f,1.5f),bay+V(1.7f,.1f),bay+V(.8f,-1.5f),bay+V(-1.4f,-.9f)],tb,3,1,false);
        Baluarte([neck+V(-1.1f,1.0f),neck+V(1.2f,.9f),neck+V(1.6f,-.8f),neck+V(.1f,-1.9f),neck+V(-1.6f,-.6f)],tn,3,3,false);
        // Watch tower over the middle, two floors above the wall.
        var c=(tip+bay+neck)/3+V(.2f,-1.0f);mesh.At(Surface(c.X,c.Y),.10f);var s=new Shell(0,0,1.7f,1.7f);const float h=3.7f;mesh.Box(0,-1,0,1.9f,1.5f,1.9f,Adobe[2],Masonry);mesh.Box(0,0,0,1.7f,h,1.7f,Adobe[1],Masonry);Quoins(s,.5f,h,Adobe[3]);
        for(int k=0;k<3;k++){if(k>0)Course(s,k*1.24f,.07f,.05f,Adobe[3],Masonry);for(int side=0;side<4;side++){if(k==0){if(side==0)Arch(s,side,0,0,.44f,.72f,Dark,.03f,Adobe[3]);continue;}Arch(s,side,0,k*1.24f+.34f,.32f,.52f,Opened,.03f,Adobe[3]);}}
        Battlement(new(0,0,1.86f,1.86f),h,.20f,Adobe[3],Masonry);var lamp=new Shell(0,0,.95f,.95f);foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})mesh.Beam(new(a*.42f,h,b*.42f),new(a*.42f,h+.72f,b*.42f),.08f,Merbau[2]);HipRoof(lamp,h+.70f,.95f,.16f,StraitsTile[0]);mesh.Dome(new(0,h+.34f,0),.13f,.16f,new("8f7a3e"),0,10,4);Banner(.5f,h,.5f,2.6f,new("f0ebe0"));
        // Barracks along the bay side, magazine, guns waiting on the square, casks and men at drill.
        var q=(tip+bay)/2+V(1.1f,-1.9f);ArcadeRange(q.X,q.Y,-.10f+PI,4.4f,1.1f,1,.86f,Chunam[1],Adobe[3],Plaster,StraitsTile[1]);
        mesh.At(Surface(c.X-2.6f,c.Y+.8f),.5f);foreach(var (x,z,a) in new[]{(0f,0f,.2f),(.6f,.2f,.1f),(1.2f,.3f,-.1f)})Gun(x,.02f,z,a,.95f);
        for(int i=0;i<16;i++)Person(c.X+R(-2.6f,2.4f),c.Y+R(-.6f,2.0f));
    }

    private void ManilaWalls(Vector2[] k)
    {
        // k: south-west corner, San Diego, San Andres, angle of the Parian, San Gabriel, two bends along the river, north-west corner.
        Vector2 V(float x,float z)=>new(x,z);var top=k.Select(p=>Crest(p,2.0f)).ToArray();int n=k.Length;
        var gates=new Dictionary<int,(float At,bool Grand)[]>{[0]=[(.32f,false),(.66f,true)],[1]=[(.50f,true)],[3]=[(.30f,true)],[5]=[(.46f,true)],[7]=[(.50f,true)]};
        for(int i=0;i<n;i++)
        {
            Vector2 a=k[i],b=k[(i+1)%n];float ta=top[i]-.28f,tb=top[(i+1)%n]-.28f;var holes=gates.TryGetValue(i,out var list)?list:[];Scarp(a,b,ta,tb,1.15f,holes.Select(g=>a.Lerp(b,g.At)).ToArray());
            foreach(var g in holes)RampartGate(a,b,g.At,Mathf.Lerp(ta,tb,g.At),g.Grand);
        }
        Baluarte([k[0]+V(-1.8f,1.2f),k[0]+V(1.2f,1.7f),k[0]+V(1.5f,-1.0f),k[0]+V(-.4f,-1.4f),k[0]+V(-2.0f,-.8f)],top[0],4,0,false);
        // The round tower of Our Lady of Guia, oldest stone work of the town, inside the new rampart of San Diego.
        var guia=k[1]+V(.9f,.5f);DrumTower(guia,2.7f,top[1]+.35f,-1.4f);mesh.At(new(guia.X,top[1]+.35f,guia.Y));mesh.Lathe(Vector3.Zero,Adobe[1],Masonry,18,new(1.2f,0),new(1.15f,.9f),new(1.24f,.94f),new(1.24f,1.02f),new(.01f,1.03f));mesh.Lathe(new(0,1.0f,0),StraitsTile[1],Tile,14,new(1.34f,0),new(.02f,.86f));Banner(0,1.7f,0,1.6f,new("f0ebe0"));
        Baluarte([k[2]+V(-1.2f,2.3f),k[2]+V(1.9f,1.9f),k[2]+V(3.2f,-1.0f),k[2]+V(.6f,-2.8f),k[2]+V(-1.9f,-1.3f)],top[2],6,2,true,"c9a23a");
        Baluarte([k[3]+V(-1.5f,1.0f),k[3]+V(1.4f,.9f),k[3]+V(1.8f,-1.1f),k[3]+V(.2f,-2.2f),k[3]+V(-1.6f,-1.2f)],top[3],4,3,false);
        // San Gabriel, set there to keep the Parian under its guns.
        Baluarte([k[4]+V(-1.6f,1.6f),k[4]+V(1.9f,1.4f),k[4]+V(3.1f,-1.2f),k[4]+V(.6f,-3.0f),k[4]+V(-2.4f,-1.2f)],top[4]+.2f,7,2,true);
        Baluarte([k[6]+V(-1.0f,1.3f),k[6]+V(1.0f,.6f),k[6]+V(.6f,-1.3f),k[6]+V(-1.0f,-1.5f),k[6]+V(-1.8f,.2f)],top[6],3,3,false);
        Baluarte([k[7]+V(-1.0f,1.3f),k[7]+V(1.3f,1.0f),k[7]+V(1.2f,-1.1f),k[7]+V(-.4f,-1.7f),k[7]+V(-1.9f,-.3f)],top[7],4,4,false);
    }

    // Saint Augustine as the friars built it from 1586 to 1607: the choir vaulted and roofed, the nave open to the sky between
    // its buttresses, a front of raw blocks behind poles and planks, a hoist, stone and lime in the yard.
    private void SaintAugustine(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);const float w=2.9f,l=6.6f,h=2.35f;var stone=Adobe[1];var raw=Adobe[3];var s=new Shell(0,0,w,l);
        mesh.Box(0,-1.2f,0,w+.24f,1.34f,l+.24f,Adobe[2],Masonry);mesh.Box(0,.10f,0,w-.6f,.05f,l-.3f,new("b8a88a"),Paving);
        // Side walls step down towards the front, where the work goes on.
        const int bays=7;for(int i=0;i<bays;i++)
        {
            float u=(i+.5f)/bays*l-l/2,top=i<4?h:h*(i==4?.86f:i==5?.70f:.62f),b=l/bays;foreach(int q in new[]{-1,1})
            {
                float x0=q*(w/2-.16f);mesh.Box(x0,0,u,.32f,top,b+.01f,i<4?stone:raw,Masonry);mesh.Box(q*(w/2+.12f),-.8f,u-b/2,.34f,.8f+top*.84f,.26f,stone.Darkened(.06f),Masonry);
                var p=new Shell(x0,u,.32f,b);foreach(int side in new[]{2,3}){Arch(p,side,0,.08f,b*.52f,.72f,side==(q>0?3:2)?Dark:stone.Darkened(.18f),.015f,Adobe[3]);if(i<5)Pane(p,side,0,1.36f,b*.32f,.52f,.02f,1,Adobe[3]);}
                if(i>=4)for(int c=0;c<4;c++)mesh.Box(x0+R(-.03f,.03f),top,u+((c+.5f)/4-.5f)*b,.28f,R(.05f,.18f),b*.20f,raw.Darkened(R(0,.1f)),Masonry);
            }
        }
        // Roofed part and choir.
        float cut=l*4/bays;var done=new Shell(0,-l/2+cut/2,w,cut);GableRoof(done,h,.50f,.12f,StraitsTile[1],stone,Masonry,true,verge:.03f);mesh.Box(0,0,-l/2+cut-.12f,w-.6f,.6f,.10f,Merbau[1]);
        var choir=new Shell(0,-l/2-.72f,w*.72f,1.5f);mesh.Box(0,-1.2f,choir.Z,choir.W,1.2f+h*.86f,choir.D,stone,Masonry);Quoins(choir,.1f,h*.86f,Adobe[3]);foreach(int side in new[]{1,2,3})Pane(choir,side,0,1.1f,.26f,.56f,.02f,1,Adobe[3]);HipRoof(choir,h*.86f,.56f,.12f,StraitsTile[3]);
        // Centring of the next vault: timber ribs standing free over the nave.
        for(int i=4;i<bays;i++){float u=(i+.5f)/bays*l-l/2,y=h*.60f;const int n=9;Vector3 P(int j){float a=PI*j/n;return new(-(w/2-.34f)*Cos(a),y+(w/2-.34f)*Sin(a)*.86f,u);}for(int j=0;j<n;j++)mesh.Beam(P(j),P(j+1),.075f,Bamboo[1]);foreach(int q in new[]{-1,0,1})mesh.Beam(new(q*.55f,.1f,u),new(q*.55f,y+(w/2-.40f)*.80f,u),.05f,Merbau[3]);mesh.Beam(new(-w/2+.3f,y,u),new(w/2-.3f,y,u),.06f,Merbau[3]);}
        // Front: two orders of paired columns begun, the door already in use.
        var f=new Shell(0,l/2+.10f,w+.5f,.44f);mesh.Box(0,-1.2f,f.Z,f.W,1.2f+1.72f,f.D,raw,Masonry);for(int i=0;i<9;i++)mesh.Box((i-4)*f.W/9,1.72f,f.Z,f.W/9-.03f,i is >2 and <6?.62f:R(.05f,.42f),f.D*.9f,raw.Darkened(R(0,.08f)),Masonry);
        Arch(f,0,0,-.02f,.70f,1.16f,new("4c3322"),.06f,Chunam[2]);Ledge(f,0,0,1.42f,f.W+.10f,.09f,.12f,Adobe[3],Masonry);foreach(int q in new[]{-1,1}){foreach(float u in new[]{.62f,.92f,1.40f}){var p=On(f,0,q*u,0,.10f);mesh.Lathe(p,Adobe[3],Masonry,9,new(.12f,0),new(.12f,.10f),new(.085f,.14f),new(.075f,1.28f),new(.11f,1.34f),new(.11f,1.42f));}Aedicule(f,0,q*1.16f,.44f,.22f,.52f,false);}
        // Scaffold of bamboo against the front and one flank, three lifts of planks.
        void Lift(Vector3 a,Vector3 along,Vector3 outward,int n,float tall)
        {
            for(int i=0;i<=n;i++)foreach(float o in new[]{.10f,.46f}){var p=a+along*i+outward*o;mesh.Beam(p-Vector3.Up*.2f,p+Vector3.Up*(tall+R(.1f,.5f)),.042f,Bamboo[i%5]);}
            for(int k=1;k<=3;k++){float y=tall*k/3.1f;var u=Vector3.Up*y;foreach(float o in new[]{.10f,.46f})mesh.Beam(a+u+outward*o,a+u+along*n+outward*o,.036f,Bamboo[k]);for(int i=0;i<n;i++)if(R()<.86f)mesh.Face(a+u+along*i+outward*.08f+Vector3.Up*.03f,a+u+along*(i+1)+outward*.08f+Vector3.Up*.03f,a+u+along*(i+1)+outward*.48f+Vector3.Up*.03f,a+u+along*i+outward*.48f+Vector3.Up*.03f,Pick([new("a98a5e"),new("957650")],.06f));for(int i=0;i<n;i+=2)mesh.Beam(a+along*i+u-Vector3.Up*tall/3.1f+outward*.46f,a+along*(i+1)+u+outward*.46f,.026f,Bamboo[2]);if(R()<.9f){var m=a+u+along*R(.3f,n-.3f)+outward*.28f+Vector3.Up*.03f;Stand(mesh.World(m),yaw);}}
        }
        Lift(new(-f.W/2+.1f,0,f.Z+f.D/2+.10f),new(.56f,0,0),Vector3.Back,6,2.7f);Lift(new(w/2+.36f,0,l/2-.1f),new(0,0,-.56f),Vector3.Right,5,2.3f);
        // Hoist on the wall head, blocks, lime pits and the masons' shed.
        mesh.Beam(new(-.9f,1.7f,f.Z),new(-.9f,3.6f,f.Z),.09f,Merbau[2]);mesh.Beam(new(-1.0f,3.0f,f.Z-.2f),new(-.7f,3.9f,f.Z+1.1f),.08f,Merbau[2]);mesh.Beam(new(-.7f,3.9f,f.Z+1.1f),new(-.7f,1.1f,f.Z+1.1f),.018f,Dark);mesh.Box(-.7f,.86f,f.Z+1.1f,.30f,.24f,.26f,raw,Masonry);
        for(int i=0;i<16;i++)mesh.Box(-w/2-.7f+R(-.4f,.3f),(i%3)*.17f-.03f,R(.2f,l/2),.30f,.17f,.22f,Pick(Adobe,.05f),Masonry);
        foreach(var (px,pz) in new[]{(2.1f,l/2+.8f),(2.7f,l/2+.5f)}){mesh.Dome(new(px,-.05f,pz),.34f,.26f,new("e9e4d6"),Plaster,10,4);}
    }

    // One block of the Parian: tiled ranges of two floors round a yard, shops behind a gallery of posts, boards with gold signs.
    private void Alcaiceria(float x,float z,float yaw,float w,float d)
    {
        mesh.At(Surface(x,z),yaw);const float deep=1.02f,g=.72f,h=1.34f;var s=new Shell(0,0,w,d);var wall=Pick(Chunam,.04f);var tile=Pick(ManilaTile,.07f);var post=new Color("7a3a2c").Darkened(R(0,.12f));
        mesh.Box(0,-.9f,0,w+.7f,.98f,d+.7f,new("a8957c"),Paving);
        foreach(var (px,pz,a,b) in new[]{(0f,d/2-deep/2,w,deep),(0f,-d/2+deep/2,w,deep),(-w/2+deep/2,0f,deep,d-2*deep),(w/2-deep/2,0f,deep,d-2*deep)}){mesh.Box(px,0,pz,a,g,b,wall.Darkened(.06f),Plaster);mesh.Box(px,g,pz,a,h-g,b,Merbau[3].Lightened(.06f));}
        for(int side=0;side<4;side++)
        {
            float len=side<2?w:d;int n=Math.Max(3,(int)Round(len/.78f));Panel(s,side,0,g-.03f,len,.07f,.03f,post);
            for(int i=0;i<n;i++)
            {
                float u=((i+.5f)/n-.5f)*len,b=len/n;if(i==n/2&&side is 0 or 1&&i==n/2){Arch(s,side,u,.02f,b*.70f,.66f,new("3a2a20"),.03f,Adobe[3]);}
                else{Panel(s,side,u,.06f,b*.78f,.52f,.014f,Dark);if(R()<.7f){var p=On(s,side,u,.08f,.10f);Heap(p,side<2);}}
                if(R()<.8f)Panel(s,side,u-b*.42f,.16f,.08f,.40f,.045f,R()<.6f?new("a62f26"):new("28343a"));
                Panel(s,side,u,g+.12f,b*.80f,h-g-.20f,.016f,Dark);for(int k=0;k<5;k++)Panel(s,side,u+(k/4f-.5f)*b*.76f,g+.12f,.022f,h-g-.20f,.028f,Bamboo[1]);Panel(s,side,u,g+.10f,b*.90f,.05f,.05f,post);
                foreach(float e in i==0?new[]{-.5f,.5f}:new[]{.5f}){var p=On(s,side,u+e*b,.04f,.34f);mesh.Beam(p,p+Vector3.Up*(g-.10f),.060f,post);}
                if(R()<.35f)mesh.Lathe(On(s,side,u,g-.26f,.30f),new("c0392b"),Cloth,8,new(.02f,0),new(.06f,.03f),new(.065f,.10f),new(.02f,.14f));
            }
        }
        Slopes(s,new(w/2+.44f,d/2+.44f),new(w/2,d/2),g-.12f,.16f,.0f,tile.Darkened(.05f),1,.05f,post);CourtRoof(s,deep,h,.56f,tile);Claim(x,z,yaw,w+.8f,d+.8f);
        // Doors and barred lights to the yard, a walk of planks before the upper rooms.
        foreach(var (r,side) in new[]{(new Shell(0,d/2-deep/2,w-2*deep,deep),1),(new Shell(0,-d/2+deep/2,w-2*deep,deep),0),(new Shell(-w/2+deep/2,0,deep,d-2*deep),2),(new Shell(w/2-deep/2,0,deep,d-2*deep),3)})
        {
            float len=side<2?r.W:r.D;int n=Math.Max(2,(int)Round(len/.62f));Panel(r,side,0,g-.05f,len,.08f,.16f,post);for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*len,b=len/n;if(i%2==0)Panel(r,side,u,.04f,b*.52f,.56f,.014f,Dark);else{Panel(r,side,u,.24f,b*.56f,.30f,.014f,Dark);Panel(r,side,u,.20f,b*.66f,.05f,.04f,post);}Panel(r,side,u,g+.12f,b*.62f,h-g-.22f,.014f,Dark);if(R()<.4f)Panel(r,side,u+b*.36f,.10f,.07f,.38f,.03f,new("a62f26"));}
        }
        // The yard: jars, bales, washing, a tree.
        float cw=w-2*deep-.3f,cd=d-2*deep-.3f;for(int i=0;i<7;i++)Barrel(R(-.5f,.5f)*cw,.08f,R(-.5f,.5f)*cd,.09f);for(int i=0;i<4;i++)mesh.Box(R(-.42f,.42f)*cw,.05f,R(-.42f,.42f)*cd,R(.24f,.40f),R(.14f,.26f),R(.20f,.30f),Pick([new("cdb98c"),new("b89a66"),new("8e6f4a"),new("c9c0a6")],.06f),Cloth);if(cw>2.2f){float lx=-cw*.10f;foreach(int q in new[]{-1,1})mesh.Beam(new(lx+q*.8f,.05f,-cd*.30f),new(lx+q*.8f,.72f,-cd*.30f),.035f,Bamboo[1]);mesh.Beam(new(lx-.8f,.70f,-cd*.30f),new(lx+.8f,.70f,-cd*.30f),.022f,Bamboo[1]);for(int i=0;i<4;i++){float x0=lx-.6f+i*.38f;var c=Pick([new("35557c"),new("8c2f2a"),new("e2d8bf"),new("3f6b54")],.06f);foreach(int q in new[]{-1,1})mesh.Face(new(x0-q*.15f,.26f,-cd*.30f+.02f),new(x0+q*.15f,.26f,-cd*.30f+.02f),new(x0+q*.15f,.70f,-cd*.30f),new(x0-q*.15f,.70f,-cd*.30f),c,Cloth);}}Jars(-cw*.36f,-cd*.2f,3);Greens(cw*.22f,cd*.1f,.9f);for(int i=0;i<6;i++)Stand(mesh.World(new(R(-.5f,.5f)*cw,.08f,R(-.5f,.5f)*cd)),R(0,Tau));
        for(int i=0;i<(int)(w*1.6f);i++)Stand(mesh.World(new(R(-.5f,.5f)*w,.08f,d/2+R(.10f,.62f))),R(0,Tau));
        void Heap(Vector3 p,bool wide){int kind=random.Next(4);for(int i=0;i<3;i++){float o=(i-1)*.15f;var c=p+(wide?new Vector3(o,0,0):new Vector3(0,0,o));if(kind==0)mesh.Box(c.X,c.Y,c.Z,.12f,.08f+.05f*(i%2),.12f,Pick([new("d8c9a0"),new("b8433a"),new("3e5f8a"),new("e9e2cf")],.06f),Cloth);else if(kind==1)mesh.Lathe(c,Pick([new("dfe4e6"),new("4e6f9a")],.04f),Plaster,8,new(.03f,0),new(.065f,.07f),new(.03f,.14f),new(.04f,.17f));else mesh.Dome(c,.07f,.08f,Pick([new("c98a34"),new("8a3b20"),new("6f8a3a"),new("cbbf95")],.08f),Cloth,7,2);}}
    }

    // Church of a village mission: tall timber posts, walls of palm and plank, one great roof of nipa, bells hung in a frame.
    private void NipaChurch(float x,float z,float yaw,float k)
    {
        mesh.At(Surface(x,z),yaw);float w=1.9f*k,l=4.0f*k,h=1.0f*k;var s=new Shell(0,0,w,l);var palm=Nipa[2];mesh.Box(0,-.8f,0,w+.3f,.92f,l+.3f,Adobe[2],Masonry);mesh.Box(0,0,0,w,h,l,Chunam[1],Plaster);
        for(int side=0;side<4;side++){float len=side<2?w:l;int n=side<2?4:7;for(int i=0;i<=n;i++)Panel(s,side,(i/(float)n-.5f)*(len-.08f),0,.09f,h,.03f,Merbau[1]);Panel(s,side,0,h*.40f,len,.05f,.025f,Merbau[1]);if(side>1)for(int i=0;i<n;i++)if(i%2==1){Panel(s,side,((i+.5f)/n-.5f)*len,h*.50f,.24f*k,h*.36f,.016f,Dark);}}
        Arch(s,0,0,0,.52f*k,.80f*k,new("3c2a1e"),.045f,Merbau[0]);AttapRoof(s,h,1.15f,.36f,palm,Chunam[1],true,false);
        float top=h+w/2*1.15f;mesh.Beam(new(0,top,l/2+.1f),new(0,top+.62f*k,l/2+.1f),.045f,Merbau[0]);mesh.Beam(new(-.17f*k,top+.42f*k,l/2+.1f),new(.17f*k,top+.42f*k,l/2+.1f),.045f,Merbau[0]);
        // Belfry on four posts and a cross on steps in the yard.
        float bx=-w/2-.62f*k;foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})mesh.Beam(new(bx+a*.28f*k,-.2f,l*.34f+b*.28f*k),new(bx+a*.22f*k,1.7f*k,l*.34f+b*.22f*k),.07f,Merbau[2]);mesh.Box(bx,1.10f*k,l*.34f,.56f*k,.05f,.56f*k,Merbau[3]);mesh.Dome(new(bx,1.30f*k,l*.34f),.14f*k,.20f*k,new("7d6a3a"),0,10,4);NipaRoof(new(bx,l*.34f,.60f*k,.60f*k),1.68f*k,1.2f,.14f,palm);
        for(int i=0;i<3;i++)mesh.Box(.2f,-.2f,l/2+1.5f*k,(.80f-.22f*i)*k,.2f+.09f*(i+1),(.80f-.22f*i)*k,Adobe[3],Masonry);mesh.Beam(new(.2f,.2f,l/2+1.5f*k),new(.2f,1.35f*k,l/2+1.5f*k),.07f,Merbau[0]);mesh.Beam(new(.2f-.26f*k,1.02f*k,l/2+1.5f*k),new(.2f+.26f*k,1.02f*k,l/2+1.5f*k),.07f,Merbau[0]);
        for(int i=0;i<10;i++)Person(x+R(-1.6f,1.6f)*k+Sin(yaw)*l*.75f,z+R(-.6f,.6f)*k+Cos(yaw)*l*.75f);
    }

    // The royal foundry: an open shed over the pits, a furnace with its stack, new guns on the ground.
    private void Foundry(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);var s=new Shell(-.4f,0,2.6f,1.7f);mesh.Box(0,-.6f,0,3.8f,.64f,2.4f,new("8f7f68"),Paving);foreach(int a in new[]{-1,0,1})foreach(int b in new[]{-1,1})mesh.Box(s.X+a*1.18f,0,b*.76f,.20f,1.0f,.20f,Adobe[1],Masonry);HipRoof(s,1.0f,.62f,.22f,StraitsTile[2]);
        mesh.Box(1.35f,-.4f,-.2f,1.0f,1.5f,1.1f,Adobe[2],Masonry);var k=new Shell(1.35f,-.2f,1.0f,1.1f);Arch(k,3,0,.05f,.44f,.50f,new("d0632a"),.02f,Adobe[4]);Square(new(1.35f,1.1f,-.2f),Adobe[1],Masonry,new(.34f,0),new(.22f,1.2f),new(.26f,1.26f),new(.26f,1.34f));
        for(int i=0;i<4;i++)mesh.Beam(new(-1.2f+i*.34f,.12f,.2f),new(-1.2f+i*.34f,.14f,1.25f),.14f,i%2==0?new("8a7340"):new("6f6038"));for(int i=0;i<5;i++)Stand(mesh.World(new(R(-1.6f,.8f),.05f,R(-.5f,.9f))),R(0,Tau));Claim(x,z,yaw,4.0f,2.6f);
    }

    // Boat of the islands: a slim hull with a float of bamboo on arms at either side, under a mat sail or bare.
    private void Banca(float x,float z,float yaw,bool sail,float k)
    {
        AsianShip(x,z,yaw,3,sail,k);mesh.At(new(x,0,z),yaw);foreach(int q in new[]{-1,1}){Vector3 a=new Vector3(-.92f,.06f,q*.62f)*k,b=new Vector3(.86f,.10f,q*.62f)*k;mesh.Beam(a,b,.050f*k,Bamboo[0]);mesh.Beam(b,b+new Vector3(.20f,.10f,0)*k,.040f*k,Bamboo[2]);}foreach(float u in new[]{-.52f,.46f})mesh.Beam(new Vector3(u,.30f,-.62f)*k,new Vector3(u,.30f,.62f)*k,.030f*k,Bamboo[1]);foreach(float u in new[]{-.52f,.46f})foreach(int q in new[]{-1,1})mesh.Beam(new Vector3(u,.30f,q*.60f)*k,new Vector3(u,.09f,q*.62f)*k,.030f*k,Bamboo[1]);
    }
    // Corral of stakes in the shallows: two long arms lead the fish into a round pen.
    private void StakeNet(float x,float z,float yaw,float k)
    {
        mesh.At(new(x,0,z),yaw);void Stakes(Vector3 a,Vector3 b){float l=a.DistanceTo(b);int n=Math.Max(2,(int)(l/.24f));for(int i=0;i<=n;i++){var p=a.Lerp(b,i/(float)n);mesh.Beam(p-Vector3.Up*1.2f,p+Vector3.Up*R(.34f,.56f),.034f,Bamboo[i%5]);}mesh.Beam(a+Vector3.Up*.26f,b+Vector3.Up*.26f,.026f,Bamboo[1]);}
        Stakes(new Vector3(-2.6f,0,3.2f)*k,new Vector3(-.28f,0,.5f)*k);Stakes(new Vector3(2.6f,0,3.2f)*k,new Vector3(.28f,0,.5f)*k);const int m=9;for(int i=0;i<m;i++){float a=PI*.62f+Tau*.88f*i/m-PI*.02f,b=PI*.62f+Tau*.88f*(i+1)/m-PI*.02f;Stakes(new Vector3(.95f*Cos(a),0,.95f*Sin(a)-.4f)*k,new Vector3(.95f*Cos(b),0,.95f*Sin(b)-.4f)*k);}
    }
}
