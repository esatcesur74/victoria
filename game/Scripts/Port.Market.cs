using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Market stalls and their goods, and the animals of the streets and pastures.
internal sealed partial class Port
{
    // Canvas tied to four poles: it sags between them, the seams run front to back and the edge hangs in tongues.
    // The frame must already stand on the ground, front towards +z.
    private void Awning(float w,float d,float front,float back,Color tint,Color? stripe=null)
    {
        const int across=8,deep=5;
        float sag=R(.05f,.09f),lean=R(-.02f,.02f);
        Vector3 At(float u,float v)
        {
            // Highest at the poles, lowest in the middle of the cloth.
            float a=u*2-1,b=v*2-1,belly=(1-a*a)*(1-b*b)+.45f*(1-a*a)*b*b+.35f*(1-b*b)*a*a;
            return new((u-.5f)*w,Mathf.Lerp(back,front,v)-sag*belly+lean*a+.006f*Sin(u*38+v*5),(v-.5f)*d);
        }
        Vector3 Up(float u,float v)=>(At(u,v+.03f)-At(u,v-.03f)).Cross(At(u+.03f,v)-At(u-.03f,v)).Normalized();
        for(int i=0;i<across;i++)
        {
            var c=stripe is Color s&&i%2==1?s:tint.Darkened(.03f*(i%2));
            float u0=i/(float)across,u1=(i+1f)/across;
            for(int j=0;j<deep;j++)
            {
                float v0=j/(float)deep,v1=(j+1f)/deep;
                mesh.Smooth(At(u0,v1),At(u1,v1),At(u1,v0),At(u0,v0),Up(u0,v1),Up(u1,v1),Up(u1,v0),Up(u0,v0),new(u0,v1),new(u1,v0),c,Cloth);
            }
            foreach(float v in new[]{0f,1f})
            {
                var a=At(u0,v);var b=At(u1,v);var m=(a+b)*.5f+Vector3.Down*R(.075f,.10f);var side=Vector3.Back*(v>.5f?.012f:-.012f);
                var h=Vector3.Down*.045f;
                mesh.Face(a+h+side,b+h+side,b,a,c.Darkened(.07f),Cloth);mesh.Face(a+h+side,m+side,b+h+side,b+h+side,c.Darkened(.10f),Cloth);
            }
        }
        foreach(int i in new[]{0,1})foreach(int j in new[]{0,1})
        {
            var top=At(i,j);var foot=new Vector3(top.X*.97f,-.15f,top.Z*.97f);
            mesh.Beam(foot,top+Vector3.Up*.012f,.026f,Wood);
            if(j==1)mesh.Beam(top,new(top.X*1.10f,0,top.Z*1.55f),.007f,new("a8946c"));
        }
    }
    private void Stall(float w,float d,float front,float back,Color[] cloth)
    {
        var tint=Pick(cloth,.07f);
        Awning(w,d,front,back,tint,R()<.35f?new Color("e6dcc6"):null);
        // Trestle table: loose boards on two legs with a cloth over the front.
        float tw=w*.86f,td=d*.46f;const float top=.165f;
        for(int i=0;i<4;i++)mesh.Box(R(-.006f,.006f),top,(i-1.5f)*td/4,tw,.014f,td/4-.004f,new Color("8a6f4e").Darkened(R(0,.2f)));
        foreach(int s in new[]{-1,1}){mesh.Beam(new(s*tw*.40f,-.1f,td*.36f),new(s*tw*.40f,top,-td*.1f),.022f,Wood);mesh.Beam(new(s*tw*.40f,-.1f,-td*.36f),new(s*tw*.40f,top,td*.1f),.022f,Wood);}
        if(R()<.5f)mesh.Face(new(-tw*.5f,.03f,td*.52f),new(tw*.5f,.03f,td*.52f),new(tw*.5f,top+.015f,td*.51f),new(-tw*.5f,top+.015f,td*.51f),Pick(cloth,.1f).Darkened(.12f),Cloth);
        Wares(tw,td,top+.014f);
        // More goods on the ground in front and at the side.
        for(int i=0;i<3;i++)if(R()<.6f)Pannier(R(-.45f,.45f)*w,0,d*.5f+R(.02f,.10f),R(.055f,.080f));
    }
    private void Wares(float w,float d,float y)
    {
        Color[] fruit=[new("c9702a"),new("a83226"),new("8c9a3a"),new("d2a93c"),new("6d2f4a")],spice=[new("b8481e"),new("d29a2a"),new("7a4a28"),new("a89a5a"),new("5c2a22")];
        int kind=random.Next(5);
        if(kind==0)
        {
            // Spices and grain heaped in open sacks.
            for(int i=0;i<6;i++)
            {
                float x=((i+.5f)/6-.5f)*w,z=R(-.05f,.05f)*d;var sack=Pick([new("cdbb95"),new("b9a57d")]);
                mesh.Lathe(new(x,y,z),sack,Cloth,8,new(.046f,0),new(.055f,.03f),new(.050f,.062f),new(.043f,.066f));
                mesh.Lathe(new(x,y+.055f,z),Pick(spice),Cloth,8,new(.045f,0),new(.030f,.022f),new(.003f,.040f));
            }
        }
        else if(kind==1)
            for(int i=0;i<5;i++)for(int j=0;j<2;j++)
            {
                // Baskets of fruit in one colour each.
                float x=((i+.5f)/5-.5f)*w,z=(j-.5f)*d*.52f;Pannier(x,y,z,.05f,Pick(fruit));
            }
        else if(kind==2)
            for(int i=0;i<9;i++)
            {
                // Bolts of cloth lying side by side, a few on top.
                float x=((i%6+.5f)/6-.5f)*w*.92f+(i>5?.04f:0),h=y+.022f+(i>5?.038f:0);
                Tube(Pick(Ways==Culture.Gujarati?Cottons:Bolts,.08f),Cloth,7,(new(x,h,-d*.42f),.004f,.004f),(new(x,h,-d*.42f),.022f,.022f),(new(x,h,d*.42f),.022f,.022f),(new(x,h,d*.42f),.004f,.004f));
            }
        else if(kind==3)
            for(int i=0;i<8;i++)
            {
                // Jars, jugs and bowls.
                float x=((i+.5f)/8-.5f)*w,z=R(-.25f,.25f)*d,k=R(.7f,1.2f);var clay=Pick([new("a5603c"),new("b97a50"),new("3f6f74"),new("d8cdb4"),new("7d4a34")]);
                mesh.Lathe(new(x,y,z),clay,Cloth,8,new(.016f*k,0),new(.034f*k,.030f*k),new(.030f*k,.056f*k),new(.013f*k,.072f*k),new(.018f*k,.086f*k),new(.012f*k,.086f*k));
            }
        else
            for(int i=0;i<14;i++)
            {
                // Bread and cheeses, or the morning's catch.
                float x=((i%7+.5f)/7-.5f)*w,z=(i/7-.5f)*d*.5f;
                if(Ways is Culture.Venetian or Culture.Dutch)Tube(new("aeb6b4"),Cloth,5,(new(x,y+.010f,z-.045f),.003f,.010f),(new(x+.004f,y+.012f,z-.01f),.013f,.010f),(new(x+.004f,y+.012f,z+.025f),.008f,.007f),(new(x+.004f,y+.012f,z+.040f),.002f,.004f),(new(x+.004f,y+.012f,z+.055f),.002f,.014f));
                else mesh.Lathe(new(x,y,z),Pick([new("c08a4a"),new("d0a05c"),new("e2d6b4")]),Cloth,8,new(.036f,0),new(.038f,.012f),new(.024f,.024f),new(.003f,.027f));
            }
    }
    private static readonly Color[] Bolts=[new("7a2f28"),new("34506c"),new("cdb98a"),new("4f6a44"),new("8f5f2e"),new("5a3450"),new("e0d6be")];
    private void Pannier(float x,float y,float z,float r,Color? fill=null)
    {
        var reed=Pick([new("a5834e"),new("8f7040"),new("b8965e")]);
        mesh.Lathe(new(x,y,z),reed,Cloth,9,new(r*.72f,0),new(r,r*.95f),new(r*1.05f,r*1.0f),new(r*.86f,r*1.0f),new(r*.80f,r*.8f));
        var tone=fill??Pick([new("c9702a"),new("8c9a3a"),new("d2a93c"),new("cdbb95"),new("a83226")]);
        mesh.Dome(new(x,y+r*.72f,z),r*.86f,r*.35f,tone.Darkened(.25f),Cloth,7,2);
        for(int i=0;i<7;i++){float a=i*2.4f,q=r*.24f*Sqrt(i);mesh.Dome(new(x+q*Cos(a),y+r*(1.02f-.05f*i*.5f),z+q*Sin(a)),r*.27f,r*.24f,tone.Darkened(R(0,.18f)),Cloth,5,2);}
    }

    // Four jointed legs under a body; x runs from croup to chest.
    private void Legs(Color hide,Color hoof,float back,float front,float spread,float top,float thick)
    {
        foreach(float x in new[]{back,front})foreach(int s in new[]{-1,1})
        {
            float step=R(-.022f,.022f),knee=x+(x==back?-.016f:.010f)*top/.2f;
            Tube(hide,Cloth,5,(new(x,top,s*spread*.86f),thick*1.35f,thick*1.8f),(new(x,top*.78f,s*spread),thick*1.05f,thick*1.3f),(new(knee+step*.4f,top*.44f,s*spread),thick*.66f,thick*.72f),(new(x+step,top*.10f,s*spread),thick*.50f,thick*.52f));
            Tube(hoof,Cloth,5,(new(x+step,top*.12f,s*spread),thick*.55f,thick*.60f),(new(x+step+.004f,-.012f,s*spread),thick*.72f,thick*.85f));
        }
    }
    private void Tail(Color hide,Color tuft,float x,float y,float length)=>
        Tube(hide,Cloth,4,(new(x,y,0),.007f,.007f),(new(x-.022f,y-length*.35f,.004f),.005f,.005f),(new(x-.020f,y-length*.75f,.008f),.004f,.004f),(new(x-.018f,y-length,.010f),.009f,.009f),(new(x-.016f,y-length*1.15f,.010f),.001f,.001f));

    private void Horse(float x0,float z0,float yaw,Color hide,Action? tack=null)
    {
        var stand=mesh.World(new(x0,0,z0));Onward(stand,yaw,()=>
        {
            var mane=hide.Darkened(.55f);
            Legs(hide,new("2a221c"),-.125f,.115f,.040f,.225f,.019f);
            Tube(hide,Cloth,8,(new(-.180f,.275f,0),.010f,.014f),(new(-.165f,.272f,0),.044f,.050f),(new(-.105f,.268f,0),.057f,.064f),(new(-.01f,.256f,0),.053f,.060f),(new(.085f,.262f,0),.051f,.064f),(new(.140f,.280f,0),.036f,.052f),(new(.160f,.295f,0),.012f,.024f));
            Tube(hide,Cloth,7,(new(.110f,.285f,0),.032f,.052f),(new(.165f,.338f,0),.023f,.038f),(new(.205f,.392f,0),.018f,.026f),(new(.222f,.408f,0),.018f,.022f));
            Tube(hide,Cloth,6,(new(.198f,.412f,0),.012f,.016f),(new(.222f,.406f,0),.019f,.024f),(new(.262f,.370f,0),.014f,.018f),(new(.292f,.342f,0),.012f,.014f),(new(.300f,.334f,0),.004f,.005f));
            foreach(int s in new[]{-1,1})mesh.Beam(new(.205f,.420f,s*.010f),new(.206f,.448f,s*.013f),.009f,hide);
            Tube(mane,Cloth,4,(new(.215f,.434f,0),.004f,.006f),(new(.182f,.402f,0),.007f,.018f),(new(.135f,.352f,0),.008f,.022f),(new(.095f,.318f,0),.004f,.006f));
            Tail(mane,mane,-.180f,.285f,.17f);tack?.Invoke();
        });
    }
    // Runs a drawing in a frame of its own, then returns to the frame before it.
    private void Onward(Vector3 origin,float yaw,Action draw){var before=mesh.Frame;mesh.At(origin,yaw);draw();mesh.Frame=before;}

    private void Sheep(float x,float z)
    {
        mesh.At(Surface(x,z),R(0,Tau));
        bool goat=R()<.22f;var wool=goat?Pick([new("4a3a30"),new("8a6a4a"),new("d9cfbb")],.05f):Pick([new("e2d9c3"),new("d3c7ab"),new("efe8d6"),new("6b5a4a")],.05f);var face=goat?wool.Darkened(.2f):new Color("4a3d33");
        Legs(face,face,-.055f,.055f,.024f,goat?.105f:.085f,.009f);float k=goat?.72f:1;
        Tube(wool,Cloth,8,(new(-.100f,.118f,0),.012f,.014f),(new(-.085f,.118f,0),.038f*k,.036f*k),(new(-.030f,.118f,0),.050f*k,.046f*k),(new(.035f,.118f,0),.047f*k,.045f*k),(new(.080f,.130f,0),.030f*k,.034f*k),(new(.094f,.138f,0),.010f,.012f));
        bool graze=R()<.5f;float hy=graze?.050f:.165f,hx=graze?.135f:.128f;
        Tube(wool,Cloth,6,(new(.066f,.132f,0),.022f*k,.028f*k),(new((.066f+hx)/2+.012f,(.132f+hy)/2+.012f,0),.018f*k,.021f*k),(new(hx,hy,0),.015f,.017f));
        Tube(face,Cloth,6,(new(hx-.012f,hy+.010f,0),.010f,.012f),(new(hx+.004f,hy+.002f,0),.014f,.016f),(new(hx+.034f,hy-.018f,0),.009f,.010f),(new(hx+.040f,hy-.022f,0),.002f,.002f));
        foreach(int s in new[]{-1,1})mesh.Beam(new(hx,hy+.008f,s*.010f),goat?new(hx-.022f,hy+.042f,s*.016f):new(hx-.006f,hy+.002f,s*.030f),goat?.007f:.010f,goat?new("b5a78c"):face);
    }
    private void Cow(float x,float z)
    {
        bool zebu=Ways==Culture.Gujarati;mesh.At(Surface(x,z),R(0,Tau));
        var hide=Pick(zebu?[new("e4dccb"),new("cfc4b0"),new("a08a70")]:[new("3a2f28"),new("7a4a30"),new("cfc4b2"),new("8f6a48")],.05f);
        Legs(hide.Darkened(.08f),new("2a221c"),-.125f,.105f,.040f,.195f,.020f);
        Tube(hide,Cloth,8,(new(-.182f,.240f,0),.014f,.018f),(new(-.168f,.236f,0),.050f,.054f),(new(-.080f,.226f,0),.064f,.068f),(new(.030f,.222f,0),.062f,.068f),(new(.105f,.236f,0),.050f,.062f),(new(.150f,.250f,0),.022f,.034f));
        if(zebu)mesh.Dome(new(.085f,.285f,0),.034f,.045f,hide,Cloth,7,3);
        bool graze=R()<.4f;float hx=graze?.225f:.222f,hy=graze?.085f:.285f;
        Tube(hide,Cloth,7,(new(.105f,.250f,0),.036f,.052f),(new(.172f,(.250f+hy)/2+.010f,0),.026f,.038f),(new(hx-.006f,hy+.008f,0),.021f,.026f));
        Tube(hide,Cloth,6,(new(hx-.022f,hy+.016f,0),.016f,.016f),(new(hx,hy+.006f,0),.025f,.026f),(new(hx+.040f,hy-.022f,0),.017f,.019f),(new(hx+.062f,hy-.038f,0),.015f,.015f),(new(hx+.068f,hy-.042f,0),.004f,.004f));
        foreach(int s in new[]{-1,1}){mesh.Beam(new(hx-.004f,hy+.026f,s*.018f),new(hx+.004f,hy+.046f,s*.044f),.009f,new("d5c8a8"));mesh.Beam(new(hx+.004f,hy+.046f,s*.044f),new(hx+.012f,hy+.072f,s*.038f),.006f,new("d5c8a8"));mesh.Beam(new(hx-.008f,hy+.014f,s*.022f),new(hx-.014f,hy+.006f,s*.050f),.011f,hide);}
        Tail(hide,hide.Darkened(.4f),-.180f,.262f,.15f);
    }
    private void Camel(Vector2 at,float yaw)
    {
        mesh.At(Surface(at.X,at.Y),yaw);
        var hide=Pick([new("b08d5e"),new("a07c50"),new("c09f70")],.05f);
        Legs(hide.Darkened(.06f),hide.Darkened(.35f),-.130f,.125f,.044f,.310f,.021f);
        Tube(hide,Cloth,8,(new(-.190f,.360f,0),.012f,.016f),(new(-.172f,.356f,0),.046f,.052f),(new(-.090f,.360f,0),.066f,.074f),(new(.020f,.362f,0),.068f,.080f),(new(.110f,.352f,0),.054f,.066f),(new(.165f,.350f,0),.030f,.042f));
        mesh.Dome(new(-.01f,.410f,0),.075f,.110f,hide.Darkened(.06f),Cloth,8,4);
        Tube(hide,Cloth,7,(new(.130f,.356f,0),.034f,.046f),(new(.205f,.340f,0),.026f,.034f),(new(.262f,.392f,0),.020f,.026f),(new(.282f,.480f,0),.017f,.020f),(new(.290f,.520f,0),.017f,.019f));
        Tube(hide,Cloth,6,(new(.270f,.532f,0),.013f,.014f),(new(.296f,.528f,0),.020f,.021f),(new(.338f,.508f,0),.013f,.014f),(new(.358f,.498f,0),.011f,.011f),(new(.363f,.494f,0),.003f,.003f));
        Tail(hide,hide.Darkened(.4f),-.186f,.372f,.13f);
        // Two bales slung over a striped blanket and lashed on.
        var load=Pick([new("8c3a30"),new("cdbb95"),new("36506a"),new("a5793c")]);
        foreach(int s in new[]{-1,1})
        {
            Tube(load,Cloth,8,(new(-.120f,.345f,s*.118f),.012f,.020f),(new(-.112f,.345f,s*.118f),.044f,.074f),(new(0,.340f,s*.124f),.050f,.080f),(new(.100f,.345f,s*.118f),.044f,.074f),(new(.108f,.345f,s*.118f),.012f,.020f));
            foreach(float q in new[]{-.06f,.05f}){mesh.Beam(new(q,.262f,s*.13f),new(q,.345f,s*.178f),.007f,Dark);mesh.Beam(new(q,.345f,s*.178f),new(q,.430f,s*.115f),.007f,Dark);mesh.Beam(new(q,.430f,s*.115f),new(q,.485f,0),.007f,Dark);}
        }
        Tube(load.Lightened(.18f),Cloth,8,(new(-.100f,.458f,0),.060f,.012f),(new(0,.520f,0),.070f,.012f),(new(.090f,.448f,0),.060f,.012f));
    }
    private void Elephant(Vector2 at,float yaw,bool howdah)
    {
        mesh.At(Surface(at.X,at.Y),yaw);var hide=new Color("6d655f").Darkened(R(0,.12f));var deep=hide.Darkened(.14f);
        foreach(float x in new[]{-.215f,.200f})foreach(int s in new[]{-1,1})
        {
            float step=R(-.03f,.03f);
            Tube(deep,Cloth,8,(new(x,.400f,s*.100f),.082f,.100f),(new(x,.250f,s*.118f),.062f,.070f),(new(x+step*.5f,.130f,s*.118f),.050f,.054f),(new(x+step,.030f,s*.118f),.054f,.058f),(new(x+step,-.02f,s*.118f),.060f,.064f));
            for(int k=-1;k<=1;k++)mesh.Dome(new(x+step+.055f,.0f,s*.118f+k*.026f),.012f,.018f,new("b9ad98"),Cloth,5,2);
        }
        Tube(hide,Cloth,12,(new(-.350f,.440f,0),.030f,.040f),(new(-.330f,.440f,0),.110f,.125f),(new(-.230f,.455f,0),.172f,.188f),(new(-.060f,.450f,0),.190f,.205f),(new(.110f,.455f,0),.178f,.196f),(new(.230f,.475f,0),.130f,.160f),(new(.280f,.490f,0),.090f,.120f));
        Tube(hide,Cloth,10,(new(.200f,.540f,0),.080f,.080f),(new(.290f,.590f,0),.105f,.112f),(new(.360f,.580f,0),.105f,.110f),(new(.420f,.530f,0),.080f,.084f),(new(.450f,.480f,0),.058f,.058f));
        foreach(int s in new[]{-1,1})mesh.Dome(new(.345f,.655f,s*.042f),.055f,.052f,hide,Cloth,8,3);
        Tube(hide,Cloth,8,(new(.430f,.530f,0),.058f,.064f),(new(.480f,.440f,0),.046f,.048f),(new(.500f,.330f,0),.036f,.036f),(new(.498f,.210f,0),.028f,.028f),(new(.520f,.110f,0),.022f,.022f),(new(.565f,.075f,0),.018f,.018f),(new(.590f,.090f,0),.015f,.015f));
        foreach(int s in new[]{-1,1})
        {
            Tube(new("ece4d0"),Cloth,6,(new(.430f,.455f,s*.052f),.015f,.015f),(new(.510f,.395f,s*.078f),.013f,.013f),(new(.580f,.400f,s*.082f),.008f,.008f),(new(.610f,.425f,s*.078f),.001f,.001f));
            // The ear is a thin fan folded away from the neck.
            Vector3 root=new(.300f,.590f,s*.098f);Vector3[] rim=[new(.330f,.660f,s*.120f),new(.255f,.665f,s*.190f),new(.185f,.590f,s*.225f),new(.190f,.480f,s*.210f),new(.240f,.400f,s*.165f),new(.310f,.470f,s*.110f)];
            for(int i=0;i+1<rim.Length;i++)mesh.Face(root,rim[i],rim[i+1],rim[i+1],hide.Lightened(.04f*(i%2)),Cloth);
            mesh.Dome(new(.405f,.585f,s*.080f),.008f,.008f,Dark,Cloth,5,2);
        }
        Tail(deep,Dark,-.345f,.500f,.26f);
        var cloth=Pick([new("a63a2e"),new("7a3350"),new("2f4c78")]);var gold=new Color("d3a848");
        // Caparison following the back, with a gold hem.
        const int n=9;
        for(int i=0;i<n;i++)
        {
            Vector3 V(int k,float x,float grow){float a=Mathf.Lerp(-1.75f,1.75f,k/(float)n);return new(x,.450f+(.212f+grow)*Cos(a),(.198f+grow)*Sin(a));}
            mesh.Face(V(i,.110f,.006f),V(i,-.200f,.006f),V(i+1,-.200f,.006f),V(i+1,.110f,.006f),cloth,Cloth);
            foreach(float x in new[]{.110f,-.180f})mesh.Face(V(i,x,.009f),V(i,x-.022f,.009f),V(i+1,x-.022f,.009f),V(i+1,x,.009f),gold,Cloth);
        }
        foreach(int s in new[]{-1,1})mesh.Beam(new(-.200f,.408f,s*.203f),new(.110f,.408f,s*.203f),.016f,gold);
        if(!howdah)return;
        mesh.Box(-.04f,.655f,0,.27f,.035f,.24f,gold.Darkened(.2f));
        foreach(int i in new[]{-1,1}){mesh.Box(-.04f+i*.128f,.69f,0,.014f,.055f,.24f,gold);mesh.Box(-.04f,.69f,i*.113f,.27f,.055f,.014f,gold);foreach(int j in new[]{-1,1})mesh.Beam(new(-.04f+i*.125f,.69f,j*.11f),new(-.04f+i*.125f,.94f,j*.11f),.015f,gold);}
        mesh.Lathe(new(-.04f,.93f,0),cloth.Lightened(.08f),Cloth,12,new(.200f,-.035f),new(.190f,.010f),new(.150f,.075f),new(.080f,.125f),new(.015f,.150f),new(.004f,.200f));
        mesh.Lathe(new(-.04f,.90f,0),gold,Cloth,12,new(.200f,-.012f),new(.203f,.004f));
    }
}
