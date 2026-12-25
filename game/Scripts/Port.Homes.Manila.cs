using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Houses of Manila around 1600. Inside the walls stone and tile, as the bishop taught the town to build after the fire of 1583;
// round the pond of the Parian the shops of the Chinese; in every village the house of the country, bamboo and palm on tall posts.
internal sealed partial class Port
{
    private static readonly Color[] Adobe=[new("8f8470"),new("9c907a"),new("857b69"),new("aca08a"),new("7c7363")];
    private static readonly Color[] Nipa=[new("9a8560"),new("87764f"),new("a7936c"),new("7d6e50"),new("938063"),new("b09a70")];
    private static readonly Color[] ManilaTile=[new("a0593f"),new("87493a"),new("b06a4c"),new("7a4a3c"),new("965e48"),new("b07a5c"),new("8d6350"),new("a4664c")];
    private static readonly Color[] Bamboo=[new("bfa56c"),new("a9925c"),new("cbb47e"),new("b39a66"),new("9f8957")];

    // Hipped roof of nipa palm: tall and soft, the courses of leaf showing as shadow lines, poles of bamboo tied over the ridge.
    private void NipaRoof(Shell s,float y,float pitch,float eave,Color palm)
    {
        HipRoof(s,y,pitch,eave,palm,Thatch);float w=s.W/2+eave,d=s.D/2+eave,m=Min(w,d),rise=m*pitch;
        foreach(float t in new[]{.16f,.36f,.56f,.76f}){float a=w-m*t+.012f,b=d-m*t+.012f,h=y+rise*t+.012f;foreach(int q in new[]{-1,1}){mesh.Beam(new(s.X-a,h,s.Z+q*b),new(s.X+a,h,s.Z+q*b),.028f,palm.Darkened(.13f));mesh.Beam(new(s.X+q*a,h,s.Z-b),new(s.X+q*a,h,s.Z+b),.028f,palm.Darkened(.13f));}}
        float top=y+rise,l=Max(.10f,Abs(w-d))+.06f;bool along=w>=d;mesh.Beam(along?new(s.X-l,top,s.Z):new(s.X,top,s.Z-l),along?new(s.X+l,top,s.Z):new(s.X,top,s.Z+l),.12f,palm.Lightened(.08f));
        for(int i=0;i<3;i++){float u=(i-1)*l*.72f;foreach(int q in new[]{-1,1}){Vector3 c=along?new(s.X+u,top+.10f,s.Z-q*.05f):new(s.X-q*.05f,top+.10f,s.Z+u);mesh.Beam(c,c+(along?new Vector3(0,-.24f,q*.20f):new Vector3(q*.20f,-.24f,0)),.022f,Bamboo[1]);}}
    }
    // Wall of split bamboo with a window that slides open.
    private void Sawali(Shell s,float y,float h,Color cane,Color post,int door)
    {
        mesh.Box(s.X,y,s.Z,s.W,h,s.D,cane,Thatch);
        for(int side=0;side<4;side++)
        {
            float len=side<2?s.W:s.D;int n=Math.Max(2,(int)Round(len/.46f));for(int i=0;i<=n;i++)Panel(s,side,(i/(float)n-.5f)*(len-.05f),y,.05f,h,.018f,post);
            foreach(float k in new[]{0f,.36f,.94f})Panel(s,side,0,y+h*k,len,.036f,.022f,post);
            for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*len,b=len/n;if(side==door&&i==n/2){Panel(s,side,u,y,b*.74f,h*.88f,.014f,Dark);continue;}if(R()>.6f)continue;Panel(s,side,u,y+h*.42f,b*.72f,h*.44f,.014f,Dark);if(R()<.7f)Panel(s,side,u+(R()<.5f?-1:1)*b*.62f,y+h*.40f,b*.66f,h*.48f,.034f,cane.Lightened(.08f),Thatch);}
        }
    }

    private void ManilaHome(int form,float w,float d,float rich)
    {
        var stone=Pick(Adobe,.05f);var lime=Pick(Chunam,.03f);var tile=Pick(ManilaTile,.10f);var wood=Pick(Merbau,.08f);var palm=Pick(Nipa,.09f);var cane=Pick(Bamboo,.07f);var paint=Pick(ShutterPaint,.07f);const float low=.84f,each=.80f;
        // Ground floor of hewn tuff: an arched gate for carriages, small barred lights, a bench by the door.
        void Foot(Shell s,int bays,int gate){mesh.Box(s.X,-1.2f,s.Z,s.W,1.2f+low,s.D,stone,Masonry);mesh.Box(s.X,-1.2f,s.Z,s.W+.07f,1.36f,s.D+.07f,stone.Darkened(.12f),Masonry);Course(s,low-.06f,.08f,.05f,Adobe[3],Masonry);for(int side=0;side<4;side++){float len=side<2?s.W:s.D;int n=side==0?bays:Math.Max(2,(int)(len/.7f));for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*len*.94f;if(side==0&&i==gate){Arch(s,side,u,-.02f,.42f,.68f,new("4a3424"),.035f,Adobe[3]);continue;}if(side==0&&R()<.35f){Arch(s,side,u,-.02f,.34f,.58f,Dark,.03f,Adobe[3]);continue;}if(R()<.72f)Reja(s,side,u,.30f,.18f,.26f,wood);}}}
        // Upper floor: tall windows with shutters on every side and a balcony over the gate.
        void Upper(Shell s,float y,int bays,int balcony){for(int side=0;side<4;side++){float len=side<2?s.W:s.D;int n=side==0?bays:Math.Max(2,(int)(len/.62f));for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*len*.94f;if(side==0&&i==balcony){Panel(s,side,u,y+.02f,.30f,.60f,.014f,Dark);foreach(int q in new[]{-1,1})Panel(s,side,u+q*.21f,y+.02f,.11f,.58f,.03f,paint);LisbonBalcony(s,side,u,y,.62f,.62f,R()<.35f,wood);continue;}if(R()<.10f)continue;Panel(s,side,u,y+.17f,.27f,.44f,.012f,Adobe[3]);Pane(s,side,u,y+.20f,.20f,.38f,.022f,1,wood);if(R()<.65f)foreach(int q in new[]{-1,1})Panel(s,side,u+q*.155f,y+.19f,.10f,.39f,.030f,paint);}}}
        void Eaves(Shell s,float h,float pitch=.60f){Course(s,h-.05f,.07f,.07f,Adobe[3],Masonry);HipRoof(s,h,pitch,.21f,tile);}
        int bays=Math.Max(2,(int)Round(w/.50f));
        switch(form)
        {
            case 0: // House of a settler: a store below, rooms above under a wide hipped roof.
            {
                float b=d>1.6f?d*.84f:d;var s=new Shell(0,(d-b)/2,w,b);Foot(s,bays,bays/2);mesh.Box(s.X,low,s.Z,s.W,each,s.D,lime,Plaster);if(R()<.55f)Quoins(s,low,low+each,Adobe[3]);Upper(s,low,bays,rich>.35f||R()<.5f?bays/2:-1);Eaves(s,low+each,R(.52f,.66f));if(b<d)Greens(w*.28f,-d*.44f,.8f);break;
            }
            case 1: // House of an encomendero or a galleon merchant: four ranges round a court with a well.
            {
                float deep=Min(.86f,Min(w,d)*.36f),h=low+each;var s=new Shell(0,0,w,d);
                foreach(var (x,z,a,b) in new[]{(0f,d/2-deep/2,w,deep),(0f,-d/2+deep/2,w,deep),(-w/2+deep/2,0f,deep,d-2*deep),(w/2-deep/2,0f,deep,d-2*deep)}){mesh.Box(x,-1.2f,z,a,1.2f+low,b,stone,Masonry);mesh.Box(x,low,z,a,each,b,lime,Plaster);}
                mesh.Box(0,-1.2f,0,w+.07f,1.36f,d+.07f,stone.Darkened(.12f),Masonry);Course(s,low-.06f,.08f,.05f,Adobe[3],Masonry);Quoins(s,low,h,Adobe[3]);
                for(int side=0;side<4;side++){float len=side<2?w:d;int n=side==0?bays:Math.Max(2,(int)(len/.62f));for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*len*.94f;if(side==0&&i==bays/2)Arch(s,side,u,-.02f,.50f,.74f,new("4a3424"),.045f,Adobe[3]);else if(R()<.7f)Reja(s,side,u,.30f,.18f,.26f,wood);}}
                Upper(s,low,bays,bays/2);Course(s,h-.05f,.07f,.07f,Adobe[3],Masonry);CourtRoof(s,deep,h,.60f,tile);
                float cw=w-2*deep,cd=d-2*deep;if(cw>.5f&&cd>.5f){mesh.Box(0,-.1f,0,cw,.16f,cd,new("a8957c"),Paving);foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})mesh.Beam(new(a*cw*.44f,.05f,b*cd*.44f),new(a*cw*.44f,h,b*cd*.44f),.06f,wood);mesh.Lathe(new(-cw*.18f,.05f,0),Adobe[3],Masonry,10,new(.12f,0),new(.12f,.20f),new(.085f,.20f),new(.08f,.08f));Greens(cw*.20f,-cd*.12f,.9f);}break;
            }
            case 2: // Older house: stone only below, the upper floor of timber leaning a hand's breadth over the street.
            {
                float b=d>1.6f?d*.86f:d;var s=new Shell(0,(d-b)/2,w,b);Foot(s,bays,R()<.5f?0:bays-1);var up=new Shell(s.X,s.Z,s.W+.16f,s.D+.14f);var plank=Pick([new Color("8c6a4a"),new("a07c56"),new("77583e"),new("9d8a6c")],.06f);mesh.Box(up.X,low-.02f,up.Z,up.W,each-.04f,up.D,plank);
                for(int side=0;side<4;side++){float len=side<2?up.W:up.D;int n=Math.Max(2,(int)Round(len/.44f));for(int i=0;i<=n;i++)Panel(up,side,(i/(float)n-.5f)*(len-.06f),low,.06f,each-.06f,.02f,wood);Panel(up,side,0,low,len,.05f,.03f,wood);Panel(up,side,0,low+.25f,len,.035f,.026f,wood);for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*len;if(R()<.16f)continue;Panel(up,side,u,low+.29f,len/n*.74f,.34f,.012f,Dark);if(R()<.66f)Panel(up,side,u+(R()<.5f?-1:1)*len/n*.20f,low+.29f,len/n*.36f,.34f,.03f,paint);}}
                HipRoof(up,low+each-.06f,.64f,.24f,tile);if(b<d)Greens(-w*.28f,-d*.44f,.8f);break;
            }
            case 3: // One storey behind a garden wall, for a widow or a craftsman.
            {
                float b=Min(d*.62f,1.15f);var s=new Shell(0,-d/2+b/2+.04f,w,b);mesh.Box(s.X,-1.2f,s.Z,w,1.2f+.88f,b,lime,Plaster);mesh.Box(s.X,-1.2f,s.Z,w+.06f,1.34f,b+.06f,stone,Masonry);for(int side=0;side<4;side++){int n=side<2?bays:2;float len=side<2?w:b;for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*len*.94f;if(side==0&&i==bays/2)Arch(s,0,u,0,.30f,.60f,new("4a3424"),.03f,Adobe[3]);else if(R()<.7f)Pane(s,side,u,.30f,.18f,.34f,.02f,1,wood);}}HipRoof(s,.88f,.62f,.18f,tile);
                foreach(int q in new[]{-1,1}){LotWall(q*(w/2-.05f),s.Z+b/2,q*(w/2-.05f),d/2-.04f,.42f,stone,tile.Darkened(.05f));LotWall(q*.24f,d/2-.04f,q*(w/2-.05f),d/2-.04f,.42f,stone,tile.Darkened(.05f));}Greens(w*.28f,d*.22f,.9f);if(R()<.5f)Jars(-w*.34f,d*.10f,2);break;
            }
            case 4: // Shop of the Parian: Chinese fronts under the red tile of the town.
                MalayHome(4,w,d,rich);break;
            case 5: // House of the country: bamboo and nipa on posts, a ladder that is drawn up at night, a washing floor behind.
            {
                float a=Min(w*.90f,R(1.05f,1.50f)),b=Min(d*.66f,R(1.0f,1.32f)),y=R(.34f,.52f),h=R(.42f,.50f),z=-d/2+b/2+.24f;var s=new Shell(0,z,a,b);Posts(s,y,-.7f,cane.Darkened(.16f),.5f);Sawali(s,y,h,cane,cane.Darkened(.26f),0);NipaRoof(s,y+h,R(1.05f,1.35f),.24f,palm);
                var wash=new Shell(-a*.20f,z-b/2-.17f,a*.52f,.34f);Posts(wash,y-.06f,-.7f,cane.Darkened(.18f),.4f);Jars(wash.X-.10f,wash.Z,1);float p=Min(.34f,d/2-(z+b/2)-.10f);
                if(p>.16f){var porch=new Shell(a*.12f,z+b/2+p/2,a*.56f,p);Posts(porch,y-.05f,-.7f,cane.Darkened(.16f),.5f);Rails(porch,y-.02f,.15f,cane,3);Ladder(porch.X-porch.W*.16f,porch.Z+p/2,y-.04f,.26f,cane);LeanTo(porch.X,porch.Z,porch.W+.14f,p+.14f,y+h*.76f,y+h*1.02f,palm.Lightened(.04f),Thatch);}else Ladder(0,z+b/2,y,.26f,cane);
                if(R()<.4f){float x=a*.5f+.12f;for(int i=0;i<4;i++)mesh.Beam(new(x,-.1f,z-b*.4f+i*b*.26f),new(x,.34f,z-b*.4f+i*b*.26f),.022f,cane);mesh.Beam(new(x,.26f,z-b*.45f),new(x,.26f,z+b*.45f),.02f,cane);}
                if(R()<.8f)Greens(w*.42f,d*.36f,.95f);if(R()<.4f)Greens(-w*.42f,d*.32f,.9f);break;
            }
            case 6: // House of a chief: a long hall on hardwood posts, a gallery along the front, kitchen and granary behind.
            {
                float y=.62f,h=.62f,a=Min(w*.84f,2.6f),b=Min(d*.50f,1.5f);var s=new Shell(0,-d*.05f,a,b);Posts(s,y,-.8f,wood,.6f);Sawali(s,y,h,cane.Lightened(.04f),wood,0);NipaRoof(s,y+h,1.16f,.32f,palm);
                float p=Min(.56f,d*.22f);var front=new Shell(0,s.Z+b/2+p/2,a*.92f,p);Posts(front,y-.06f,-.8f,wood,.6f);Rails(front,y,.20f,wood,2,3);for(int i=0;i<=5;i++){float x=(i/5f-.5f)*(front.W-.08f);mesh.Beam(new(x,y,front.Z+p/2-.03f),new(x,y+h*.72f,front.Z+p/2-.03f),.05f,wood);}LeanTo(0,front.Z+.03f,front.W+.24f,p+.22f,y+h*.62f,y+h*.96f,palm.Lightened(.05f),Thatch);Ladder(-front.W*.22f,front.Z+p/2,y,.40f,wood);
                float k=Min(.92f,d*.24f);var cook=new Shell(a*.20f,s.Z-b/2-k/2-.14f,a*.44f,k);Posts(cook,y-.10f,-.8f,cane.Darkened(.2f),.5f);Sawali(cook,y-.08f,h*.70f,cane.Darkened(.08f),wood,3);NipaRoof(cook,y-.08f+h*.70f,1.05f,.18f,palm.Darkened(.07f));
                Jars(-a*.42f,front.Z+p/2+.18f,3);Greens(w*.45f,d*.34f);Greens(-w*.45f,-d*.36f,1.1f);if(R()<.7f)Greens(w*.44f,-d*.40f,1.1f);break;
            }
            case 7:MalayHome(7,w,d,0);break;
            case 8: // Farm among the paddies: house, rice barn on tall posts, a heap of straw.
            {
                ManilaHome(5,Min(w*.60f,1.5f),Min(d*.76f,1.9f),0);var barn=new Shell(w*.35f,-d*.28f,.60f,.60f);Posts(barn,.50f,-.7f,cane.Darkened(.2f),.6f);mesh.Box(barn.X,.50f,barn.Z,.60f,.32f,.60f,cane,Thatch);NipaRoof(barn,.82f,1.4f,.18f,palm);if(R()<.6f)mesh.Dome(new(w*.34f,-.06f,d*.26f),.30f,.44f,new("b79a56"),Thatch,10,5);
                for(int i=0;i<3;i++)Greens(R(-.5f,.5f)*w,(R()<.5f?-1:1)*d*R(.38f,.52f),1.1f);break;
            }
            default: // Hut over the tide with a landing, nets on a pole and fish drying.
            {
                float y=.56f,h=.42f,a=Min(w*.92f,1.30f),b=Min(d*.60f,1.12f);var deck=new Shell(0,0,w,d);Posts(deck,y,-2.0f,cane.Darkened(.24f),.5f);var s=new Shell(0,-d/2+b/2+.10f,a,b);Sawali(s,y,h,cane.Darkened(.05f),cane.Darkened(.28f),0);NipaRoof(s,y+h,1.15f,.20f,palm.Darkened(.04f));Rails(deck,y,.17f,cane,2,3);Ladder(-w*.22f,d/2,y,.32f,cane);
                if(R()<.6f){float z=d/2-.10f;foreach(int q in new[]{-1,1})mesh.Beam(new(q*a*.40f,y,z),new(q*a*.40f,y+.44f,z),.026f,cane);mesh.Beam(new(-a*.42f,y+.44f,z),new(a*.42f,y+.44f,z),.02f,cane);for(int i=0;i<6;i++){float x=((i+.5f)/6-.5f)*a*.76f,l=R(.10f,.22f);var c=Pick([new("9a9484"),new("7f8a8a"),new("b0a184")],.08f);foreach(int q in new[]{-1,1})mesh.Face(new(x-q*.04f,y+.44f-l,z+.02f),new(x+q*.04f,y+.44f-l,z+.02f),new(x+q*.04f,y+.43f,z),new(x-q*.04f,y+.43f,z),c,Cloth);}}break;
            }
        }
    }
}
