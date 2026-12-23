using Godot;
using static System.MathF;
namespace Victoria;

// Carrack of the India run: a deep round hull, castles piled up fore and aft, and on the great square sails
// the red cross of the Order of Christ. The bow points along -z like every other ship.
internal sealed partial class Port
{
    private static Node3D IndiaShip(Node parent,Material material,bool castile=false,bool furled=false)
    {
        var m=new CityMesh();const float len=3.5f,wide=1.12f;
        Color tar=new("3f3026"),oak=new("5d4430"),pale=new("745638"),red=new("7d2f24"),gilt=new("8f7040"),canvas=new("e9dfc6"),cross=new("a92f24");
        // Height of the rail: low in the waist, stepping up at both ends.
        float Top(float u)=>1.10f+.10f*u*u+(u<-.50f?.62f:0)+(u>.16f?.42f:0)+(u>.46f?.46f:0)+(u>.76f?.34f:0);
        Vector3 Hull(float u,int side,float y)
        {
            float beam=wide*Pow(Max(.01f,1-Pow(Abs(u),u<0?2.3f:4.2f)),.52f);if(u>.6f)beam=Max(beam,.62f);
            float v=Mathf.Clamp((y+.45f)/1.25f,0,1),shape=.50f+.50f*Sin(v*PI/2);if(y>.8f)shape-=.15f*(y-.8f);
            float rake=u<-.6f?-(y+.2f)*.30f*(-u-.6f)/.4f:u>.6f?(y+.2f)*.14f*(u-.6f)/.4f:0;
            return new(side*beam*shape,y,u*len+rake);
        }
        const int n=34;
        for(int i=0;i<n;i++)
        {
            float a=-1+2f*i/n,b=-1+2f*(i+1)/n,mid=(a+b)/2,top=Top(mid);
            foreach(int q in new[]{-1,1})
            {
                const int rows=9;
                for(int k=0;k<rows;k++)
                {
                    float y0=Mathf.Lerp(-.45f,top,k/(float)rows),y1=Mathf.Lerp(-.45f,top,(k+1f)/rows);
                    var tone=y1<.25f?tar:y1<1.12f?oak.Darkened(k%2*.08f):mid>.16f||mid<-.5f?(k%2==0?pale:oak):oak;
                    m.Face(Hull(a,q,y0),Hull(b,q,y0),Hull(b,q,y1),Hull(a,q,y1),tone);
                }
                foreach(float y in new[]{.30f,.62f,.92f})m.Beam(Hull(a,q,y)*new Vector3(1.02f,1,1),Hull(b,q,y)*new Vector3(1.02f,1,1),.070f,tar);
                m.Beam(Hull(a,q,top),Hull(b,q,top),.075f,mid>.16f||mid<-.5f?gilt:pale);
                if(i%3==1&&mid>-.62f){var p=Hull(mid,q,.76f);m.Box(p.X,.70f,p.Z,.10f,.13f,.15f,new("1a1613"));}
                if(i%2==0&&(mid>.2f||mid<-.52f)){var p=Hull(mid,q,top-.20f);m.Box(p.X,top-.27f,p.Z,.07f,.14f,.13f,mid>.46f?red:new("241d18"));}
                if(i%2==0){var p=Hull(mid,q,.4f)*new Vector3(1.03f,1,1);var r=Hull(mid,q,top-.03f)*new Vector3(1.03f,1,1);m.Beam(p,r,.045f,tar);}
            }
            // Deck a hand below the rail.
            float d=top-.16f;m.Face(Hull(a,-1,d),Hull(b,-1,d),Hull(b,1,d),Hull(a,1,d),new("85704f"));
        }
        // Bulkheads where the castles step up, with doors and rails.
        foreach(var (u,front) in new[]{(-.50f,1),(.16f,-1),(.46f,-1),(.76f,-1)})
        {
            float hi=Top(u+(front>0?-.02f:.02f)),lo=Top(u+(front>0?.02f:-.02f))-.16f;var a=Hull(u,-1,hi-.16f);float half=Abs(a.X)*.96f,z=u*len;m.Box(0,lo,z,half*2,hi-lo,.06f,oak);
            foreach(int q in new[]{-1,1})m.Box(q*half*.5f,lo,z+front*.04f,.16f,.30f,.03f,red);for(int i=0;i<=6;i++)m.Beam(new((i/3f-1)*half,hi-.16f,z),new((i/3f-1)*half,hi+.06f,z),.03f,gilt);m.Beam(new(-half,hi+.06f,z),new(half,hi+.06f,z),.045f,gilt);
        }
        // Flat stern with a gallery, lights and the arms of the crown.
        {
            float top=Top(1);var a=Hull(1,-1,-.45f);var b=Hull(1,1,-.45f);var c=Hull(1,1,top);var d=Hull(1,-1,top);m.Face(a,b,c,d,oak);
            float z=Hull(1,1,1.6f).Z+.06f,w=Abs(Hull(1,1,1.6f).X);foreach(float y in new[]{1.05f,1.62f})m.Box(0,y,z+.06f,w*2.05f,.07f,.26f,gilt);for(int k=0;k<2;k++)for(int i=0;i<4;i++)m.Box((i-1.5f)*w*.46f,1.18f+k*.56f,z-.01f,w*.28f,.28f,.05f,new("d6b978"));
            m.Box(0,2.08f,z+.02f,.34f,.32f,.06f,new("d9d2bf"));m.Box(0,2.13f,z+.06f,.20f,.20f,.03f,new("33558a"));foreach(int q in new[]{-1,0,1}){m.Beam(new(q*w*.8f,top,z),new(q*w*.8f,top+.26f,z+.10f),.035f,tar);m.Lathe(new(q*w*.8f,top+.26f,z+.10f),new("d9b566"),0,8,new(.05f,0),new(.08f,.10f),new(.05f,.20f),new(.01f,.26f));}
            m.Box(0,-.45f,z+.02f,.07f,1.3f,.28f,tar);
        }
        // Beak and bowsprit.
        var stem=new Vector3(0,Top(-1)-.10f,Hull(-1,1,1.5f).Z);m.Beam(stem+new Vector3(0,-.3f,.6f),stem+new Vector3(0,.80f,-1.55f),.11f,oak);var sprit=stem+new Vector3(0,.80f,-1.55f);
        void Sail(Vector3 head,float yard,float drop,float foot,bool sign)
        {
            if(furled)
            {
                // Rolled up on the yard, gathered thick in the middle.
                Vector3 l=head+new Vector3(-yard*1.08f,0,0),r=head+new Vector3(yard*1.08f,0,0);m.Beam(l,r,.075f,tar);
                for(int i=0;i<10;i++){float s=i/10f,t=(i+1)/10f,fat=.07f+.10f*Sin(PI*(s+t)/2);var o=new Vector3(0,-.02f-fat*.45f,-.05f);m.Beam(l.Lerp(r,.05f+s*.9f)+o,l.Lerp(r,.05f+t*.9f)+o,fat,canvas.Darkened(.24f+i%3*.03f));}
                return;
            }
            const int cols=8,rows=6;Vector3 P(float u,float v)=>new(head.X+(u-.5f)*2*Mathf.Lerp(yard,foot,v),head.Y-drop*v,head.Z-.10f-.62f*Sin(PI*Mathf.Clamp(v*.92f+.04f,0,1))*(.55f+.45f*Sin(PI*u)));
            m.Beam(P(-.06f,0)+Vector3.Back*.06f,P(1.06f,0)+Vector3.Back*.06f,.075f,tar);
            for(int j=0;j<rows;j++)for(int i=0;i<cols;i++)
            {
                float u=(i+.5f)/cols,v=(j+.5f)/rows;m.Face(P(i/(float)cols,j/(float)rows),P((i+1f)/cols,j/(float)rows),P((i+1f)/cols,(j+1f)/rows),P(i/(float)cols,(j+1f)/rows),canvas.Darkened(i%2*.045f+(j==0?.05f:0)),CityMesh.Cloth);
            }
            if(!sign)return;
            // The cross flares at its ends; drawn a finger's width off the cloth on both sides.
            float tall=drop*.36f,k=yard*2;foreach(float o in new[]{-.022f,.022f})
            {
                Vector3 C(float x,float y)=>P(.5f+x*tall/k,.50f+y*tall/drop)+Vector3.Back*o;
                // Castile sails under the ragged cross of Burgundy, two rough staves laid across each other.
                if(castile)
                {
                    foreach(int q in new[]{-1,1})for(int s=0;s<8;s++)
                    {
                        float r0=-1.15f+s*2.3f/8,r1=r0+2.3f/8;Vector3 T(float r,float w)=>C(r*.92f-q*w*.7f,q*r*.92f+w*.7f);m.Face(T(r0,-.10f),T(r1,-.10f),T(r1,.10f),T(r0,.10f),cross,CityMesh.Cloth);
                        if(s%2==1)m.Face(T(r0,.08f),T(r0+.10f,.08f),T(r0+.16f,.30f),T(r0+.10f,.30f),cross,CityMesh.Cloth);else m.Face(T(r0+.10f,-.30f),T(r0+.16f,-.30f),T(r0+.10f,-.08f),T(r0,-.08f),cross,CityMesh.Cloth);
                    }
                    continue;
                }
                for(int arm=0;arm<4;arm++)for(int s=0;s<3;s++){float r0=.0f+s/3f,r1=(s+1f)/3,w0=.12f+.16f*r0*r0,w1=.12f+.16f*r1*r1;Vector3 T(float r,float w)=>arm switch{0=>C(r,w),1=>C(-r,w),2=>C(w,r),_=>C(w,-r)};m.Face(T(r0,-w0),T(r1,-w1),T(r1,w1),T(r0,w0),cross,CityMesh.Cloth);}
            }
        }
        void Mast(float u,float height,float r,float y0)
        {
            float z=u*len;m.Lathe(new(0,y0,z),oak,0,8,new(r,0),new(r*.86f,height*.58f));m.Lathe(new(0,y0+height*.58f,z),oak,0,8,new(r*.62f,0),new(r*.30f,height*.42f));
            // Round top.
            m.Lathe(new(0,y0+height*.56f,z),pale,0,10,new(r*1.2f,0),new(r*3.4f,.14f),new(r*3.6f,.34f),new(r*3.3f,.34f),new(r*3.0f,.16f));
            foreach(int q in new[]{-1,1})for(int i=0;i<4;i++){var foot=Hull(Mathf.Clamp(u+.03f+i*.035f,-1,1),q,Top(u)-.10f)*new Vector3(1.06f,1,1);m.Beam(new(q*.05f,y0+height*.56f,z),foot,.018f,tar);}
        }
        Mast(-.62f,5.0f,.085f,1.3f);Mast(-.04f,6.7f,.12f,.9f);Mast(.55f,4.2f,.07f,1.9f);Mast(.90f,2.7f,.05f,2.2f);
        Sail(new(0,5.35f,-.62f*len-.10f),1.30f,2.25f,1.42f,true);Sail(new(0,6.62f,-.04f*len-.10f),1.85f,3.7f,2.05f,true);Sail(new(0,7.55f,-.04f*len-.06f),.80f,.86f,1.45f,false);Sail(new(0,6.12f,-.62f*len-.06f),.55f,.62f,1.0f,false);
        // Lateen sails on the two after masts.
        foreach(var (u,peak,size) in new[]{(.55f,5.7f,1.7f),(.90f,4.6f,1.15f)})
        {
            float z=u*len;Vector3 a=new(.10f,peak,z+size*.62f),b=new(.10f,peak-size*1.35f,z-size*.95f),c=new(-.30f,peak-size*1.45f,z+size*.75f);m.Beam(a,b,.05f,tar);
            if(furled){m.Beam(a.Lerp(b,.1f),a.Lerp(b,.9f),.11f,canvas.Darkened(.26f));continue;}
            for(int i=0;i<6;i++){float s=i/6f,t=(i+1)/6f;Vector3 B(float k)=>a.Lerp(b,k);Vector3 F(float k)=>a.Lerp(c,k)+new Vector3(-.16f*Sin(PI*k),0,0);m.Face(B(s),B(t),F(t),F(s),canvas.Darkened(i%2*.05f),CityMesh.Cloth);}m.Face(b,c,c,a.Lerp(b,1),canvas,CityMesh.Cloth);
        }
        // Stays and streamers.
        m.Beam(new(0,1.3f+5.0f*.58f,-.62f*len),sprit,.020f,tar);m.Beam(new(0,.9f+6.7f*.60f,-.04f*len),new(0,2.0f,-.62f*len),.020f,tar);m.Beam(new(0,1.9f+2.4f,.55f*len),new(0,1.5f,-.02f*len),.018f,tar);
        foreach(var (z,y,l,tone) in new[]{(-.62f*len,6.3f,1.1f,castile?new Color("c79a3a"):new Color("e8e2d2")),(-.04f*len,7.6f,1.7f,new Color("b23a2b")),(.55f*len,6.1f,.9f,new Color("e8e2d2"))})for(int i=0;i<6;i++){Vector3 S(float t,float h)=>new(.16f*Sin(t*7),y+h*(1-t)*.24f-.12f*t,z-t*l);float s=i/6f,t2=(i+1)/6f;m.Face(S(s,-.5f),S(t2,-.5f),S(t2,.5f),S(s,.5f),i%2==0?tone:tone.Darkened(.08f),CityMesh.Cloth);}
        return m.Finish(parent,material,"Nau");
    }
}
