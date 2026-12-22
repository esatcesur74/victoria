using Godot;
using static System.MathF;
namespace Victoria;

// Hills, mountains, forest and scrub between the last houses and the horizon.
internal sealed partial class Port
{

    // Two coarser rings continue the detailed ground out to the horizon. Skirts hide the seams between them.
    private void Horizon(float left,float right,float back,float front,Func<float,float,float> ground,Func<float,float,bool>? open=null)
    {
        Ring(new(left,back),new(right,front),224,2);
        Ring(new(-224,-224),new(224,224),Country.Reach,4);
        void Ring(Vector2 from,Vector2 to,float reach,float step)
        {
            int n=(int)(2*reach/step);
            var level=new float[(n+1)*(n+1)];
            System.Threading.Tasks.Parallel.For(0,n+1,j=>
            {
                for(int i=0;i<=n;i++)level[j*(n+1)+i]=ground(i*step-reach,j*step-reach);
            });
            mesh.At(Vector3.Zero);
            mesh.Sheet(level,n,step,reach,(x,z)=>
                x>=from.X&&x+step<=to.X&&z>=from.Y&&z+step<=to.Y||open?.Invoke(x+step/2,z+step/2)==false);
        }
    }

    private float Steep(float x,float z)
    {
        float y=Surface(x,z).Y;
        return new Vector2(Surface(x+.8f,z).Y-y,Surface(x,z+.8f).Y-y).Length()/.8f;
    }

    // Slow noise in 0..1, shared by the woods so that glades and thickets follow each other.
    private static float Drift(float x,float z,float scale,float seed)
    {
        x=x/scale+seed;z=z/scale-seed*.7f;
        return .5f+.25f*(Sin(1.7f*x+1.3f*Sin(.9f*z+seed))+Cos(1.9f*z+1.1f*Sin(1.3f*x)))*.8f+.1f*Sin(4.3f*x+2*z)*Cos(3.7f*z-x);
    }

    private bool Crest(float x,float z)=>Surface(x,z).Y-Min(Min(Surface(x-3,z).Y,Surface(x+3,z).Y),Min(Surface(x,z-3).Y,Surface(x,z+3).Y))>2.1f;

    // Plants on a jittered grid whose cells grow with distance. chance returns the share of cells that carry a tree.
    private void Wild(float near,float far,float spacing,Func<float,float,float> chance,Action<float,float> plant,float room=.5f)
    {
        for(float x=-far;x<far;x+=spacing)
        for(float z=-far;z<far;z+=spacing)
        {
            float u=x+R(0,spacing),v=z+R(0,spacing),reach=Max(Abs(u),Abs(v));
            if(reach<near||reach>far)continue;
            float share=chance(u,v);
            if(share<=0||R()>share)continue;
            if(reach<126)
            {
                if(!Fits(u,v,0,room,room,.3f))continue;
                Claim(u,v,0,room*.8f,room*.8f);
            }
            // The far ground is coarser, on its steep faces a trunk would hang in the air.
            else if(DryLand(u,v)<.5f||Steep(u,v)>(reach>220?.62f:.85f)||Crest(u,v))continue;
            plant(u,v);
        }
    }

    // Broken ledges, with smaller stones scattered below them.
    private void Crags(int tries,float reach,Func<float,float,float> chance,float size)
    {
        for(int i=0;i<tries;i++)
        {
            float x=R(-reach,reach),z=R(-reach,reach);
            if(R()>chance(x,z)||DryLand(x,z)<.8f||Max(Abs(x),Abs(z))<126&&!Fits(x,z,0,1.2f,1.2f))continue;
            int parts=random.Next(3,8);
            for(int k=0;k<parts;k++)
            {
                float u=x+R(-1.6f,1.6f)*size,v=z+R(-1.1f,1.1f)*size,w=size*(k==0?R(.8f,1.3f):R(.15f,.6f));
                if(Max(Abs(u),Abs(v))<126&&!Fits(u,v,0,.4f,.4f))continue;
                Boulder(u,Surface(u,v).Y-w*.22f,v,w,.75f);
            }
        }
    }

    private void Wilderness()
    {
        switch(site)
        {
            case CitySite.Izmir:
            {
                // Red pine and oak on the slopes, maquis between them, bare limestone on the summits.
                float Cover(float x,float z)
                {
                    float s=Steep(x,z),y=Surface(x,z).Y;
                    if(y<.8f||s>1.1f)return 0;
                    float moist=.45f*Terrain.Flow(x,z);
                    return Mathf.Clamp((Drift(x,z,31,2.1f)-.50f+moist)*2.9f,0,1)*(1-Mathf.SmoothStep(38,56,y))*(1-.6f*Mathf.SmoothStep(.7f,1.1f,s));
                }
                Wild(44,126,1.45f,(x,z)=>.85f*Cover(x,z),(x,z)=>{float k=R();Plant(k<.42f?Pine:k<.60f?OakA:k<.78f?OakB:k<.84f?Cypress:k<.92f?Olive:Thicket,x,z,k<.42f?R(1.3f,2.3f):R(1,1.8f));});
                Wild(126,344,3.0f,Cover,(x,z)=>Plant(R()<.35f?Thicket:R()<.6f?Pine:OakA,x,z,R(1.6f,2.7f)));
                Wild(34,150,1.9f,(x,z)=>.42f-.25f*Cover(x,z),(x,z)=>Plant(R()<.8f?Scrub:Olive,x,z,R(.28f,.62f)),.35f);
                Crags(900,170,(x,z)=>Mathf.SmoothStep(.35f,.8f,Steep(x,z))*.5f+.03f,1.1f);
                break;
            }
            case CitySite.Isfahan:
            {
                // Dry steppe. Green gathers only where winter water runs.
                float Bush(float x,float z)=>Surface(x,z).Y>46||Steep(x,z)>1.2f?0:.16f+.8f*Mathf.SmoothStep(.35f,.75f,Terrain.Flow(x,z));
                Wild(46,150,2.2f,(x,z)=>.55f*Bush(x,z),(x,z)=>Plant(R()<.86f?Scrub:Olive,x,z,R(.25f,.6f)),.35f);
                Wild(150,330,4.4f,(x,z)=>.6f*Bush(x,z),(x,z)=>Plant(R()<.7f?Scrub:Thicket,x,z,R(.6f,1.2f)));
                Wild(40,240,3.1f,(x,z)=>Terrain.Flow(x,z)>.62f&&Surface(x,z).Y<14?.6f:0,(x,z)=>Plant(R()<.55f?Poplar:R()<.6f?Orchard:Slender,x,z,R(1,1.9f)));
                Crags(1500,190,(x,z)=>Mathf.SmoothStep(.4f,.9f,Steep(x,z))*.55f+.05f,1.25f);
                break;
            }
            case CitySite.Surat:
            {
                float Cover(float x,float z)=>Steep(x,z)>1.1f?0:Mathf.Clamp((Drift(x,z,34,5.3f)-.40f+.4f*Terrain.Flow(x,z))*2.4f+.35f*Mathf.SmoothStep(8,24,Surface(x,z).Y),0,1);
                Wild(44,126,1.7f,(x,z)=>.62f*Cover(x,z),(x,z)=>{float k=R();Plant(k<.16f?Palm:k<.48f?OakB:k<.70f?OakA:k<.84f?Spreading:Thicket,x,z,k<.16f?R(1.7f,2.6f):R(1.1f,2.1f));});
                Wild(126,344,3.1f,(x,z)=>.95f*Cover(x,z),(x,z)=>Plant(R()<.5f?Thicket:R()<.6f?OakB:OakA,x,z,R(1.7f,2.8f)));
                Wild(36,140,2.0f,(x,z)=>.36f,(x,z)=>Plant(Scrub,x,z,R(.25f,.6f)),.35f);
                Crags(260,150,(x,z)=>Mathf.SmoothStep(.3f,.7f,Steep(x,z))*.5f+.03f,.95f);
                break;
            }
            case CitySite.Amsterdam:
            {
                // Marram and scrub on the dunes, beech and oak behind them.
                float Wood(float x,float z)=>Mathf.SmoothStep(78,118,new Vector2(x,z-15).Length())*Mathf.Clamp((Drift(x,z,27,1.4f)-.36f)*3,0,1);
                Wild(48,126,1.6f,(x,z)=>.75f*Wood(x,z),(x,z)=>{float k=R();Plant(k<.40f?Elm:k<.66f?OakB:k<.86f?OakA:Slender,x,z,R(1.2f,2.2f));});
                Wild(126,344,3.0f,(x,z)=>Mathf.Clamp(Wood(x,z)*1.1f,0,1),(x,z)=>Plant(R()<.55f?Thicket:R()<.5f?Elm:OakA,x,z,R(1.7f,2.7f)));
                Wild(50,140,1.9f,(x,z)=>new Vector2(x,z-15).Length()<60?0:.4f,(x,z)=>Plant(Scrub,x,z,R(.25f,.65f)),.35f);
                break;
            }
            default:
            {
                // Reed and sea lavender on the marsh.
                Wild(0,126,.95f,(x,z)=>Marsh(x,z)>.5f?.55f*Drift(x,z,13,2)+.12f:0,(x,z)=>Plant(Scrub,x,z,R(.16f,.42f)),.2f);
                // Spruce and beech climb the foot of the Alps to the tree line.
                Wild(126,350,2.7f,(x,z)=>
                {
                    if(z>-150)return 0;
                    float y=Surface(x,z).Y,s=Steep(x,z);
                    return y<.6f||s>1.4f?0:Mathf.Clamp((Drift(x,z,24,3.7f)-.30f+.4f*Terrain.Flow(x,z))*2.2f+.4f*Mathf.SmoothStep(5,16,y),0,1)*(1-Mathf.SmoothStep(36,52,y+9*Drift(x,z,9,8)));
                },(x,z)=>{float y=Surface(x,z).Y;Plant(y>14&&R()<.75f?Poplar:R()<.5f?Thicket:OakA,x,z,R(1.5f,2.6f));});
                break;
            }
        }
    }
}
