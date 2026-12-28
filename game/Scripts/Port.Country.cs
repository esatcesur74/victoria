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
    private void Wild(float near,float far,float spacing,Func<float,float,float> chance,Action<float,float> plant)
    {
        for(float x=-far;x<far;x+=spacing)
        for(float z=-far;z<far;z+=spacing)
        {
            float u=x+R(0,spacing),v=z+R(0,spacing),reach=Max(Abs(u),Abs(v));
            if(reach<near||reach>far)continue;
            float share=chance(u,v);
            if(share<=0||R()>share)continue;
            // The far ground is coarser, on its steep faces a trunk would hang in the air.
            if(DryLand(u,v)<.5f||Steep(u,v)>(reach>220?.62f:.85f)*(site==CitySite.Mexico?2:1)||Crest(u,v)||site==CitySite.Mexico&&Surface(u,v).Y>19)continue;
            plant(u,v);
        }
    }

    // Broken ledges on the steep far slopes.
    private void Outcrops(int tries,float reach,float share,float size)
    {
        for(int i=0;i<tries;i++)
        {
            float x=R(-reach,reach),z=R(-reach,reach);
            if(Max(Abs(x),Abs(z))<118||DryLand(x,z)<.8f||R()>share*Rise(.35f,.9f,Steep(x,z)))continue;
            int parts=random.Next(3,7);
            for(int k=0;k<parts;k++)
            {
                float u=x+R(-1.6f,1.6f)*size,v=z+R(-1.1f,1.1f)*size,w=size*(k==0?R(.8f,1.3f):R(.15f,.6f));
                Boulder(u,Surface(u,v).Y-w*.26f,v,w,.75f);
            }
        }
    }

    private void Wilderness()
    {
        // Woods of the far slopes, denser where the haze is still thin.
        void Far(Func<float,float,float> cover,Action<float,float> plant)
        {
            bool lush=site is CitySite.Amsterdam or CitySite.Mexico;Wild(125,190,lush?1.45f:2.0f,cover,plant);
            Wild(190,346,lush?2.4f:3.1f,cover,plant);
        }
        float Size(float x,float z,float low,float high)=>R(low,high)*(1+.45f*Rise(180,300,Max(Abs(x),Abs(z))));
        switch(site)
        {
            case CitySite.Izmir:
                // Red pine and oak on the slopes, bare limestone on the summits.
                Far((x,z)=>
                {
                    float y=Surface(x,z).Y;
                    return y<.8f?0:Mathf.Clamp((Drift(x,z,31,2.1f)-.44f+.45f*Terrain.Flow(x,z))*2.9f,0,1)*(1-Rise(36,56,y));
                },(x,z)=>{float k=R();Plant(k<.34f?Pine:k<.6f?Oak:k<.85f?OakA:Thicket,x,z,Size(x,z,1.3f,2.3f));});
                Outcrops(900,240,.5f,1.5f);
                break;
            case CitySite.Isfahan:
                // Dry steppe. Green gathers only where winter water runs.
                Far((x,z)=>Surface(x,z).Y>46?0:.10f+.6f*Rise(.35f,.75f,Terrain.Flow(x,z)),(x,z)=>Plant(R()<.6f?Scrub:R()<.7f?Bush:Olive,x,z,R(.5f,1.1f)));
                Outcrops(1300,240,.55f,1.6f);
                break;
            case CitySite.Istanbul:
                // Open downs of Thrace, oak and chestnut on the heights above the Bosphorus.
                Far((x,z)=>
                {
                    float y=Surface(x,z).Y;
                    return y<.8f?0:Mathf.Clamp((Drift(x,z,29,4.1f)-.50f+.35f*Terrain.Flow(x,z)+.35f*Rise(60,220,z))*2.6f,0,1);
                },(x,z)=>{float k=R();Plant(k<.34f?Oak:k<.60f?OakA:k<.74f?Pine:Thicket,x,z,Size(x,z,1.1f,2.1f));});
                break;
            case CitySite.Bursa:
                // Beech and chestnut on the flanks of Uludag, firs over them, bare stone and snow at the top.
                Far((x,z)=>
                {
                    float y=Surface(x,z).Y;
                    if(z>24)return y<.5f?0:Mathf.Clamp((Drift(x,z,30,6.2f)-.56f)*2.4f,0,1);
                    return Mathf.Clamp((Drift(x,z,27,2.7f)-.22f+.35f*Terrain.Flow(x,z))*3.2f+.35f*Rise(10,26,y),0,1)*(1-Rise(62,84,y+10*Drift(x,z,11,4)));
                },(x,z)=>{float y=Surface(x,z).Y,k=R();Plant(y>40&&k<.8f||k<.12f?Pine:k<.50f?Beech:k<.78f?Oak:Thicket,x,z,Size(x,z,1.3f,2.3f));});
                Outcrops(700,250,.45f,1.7f);
                break;
            case CitySite.Salonica:
                // Kermes oak and thorn on grazed hills, oak woods only on the flanks of Chortiatis.
                Far((x,z)=>
                {
                    float y=Surface(x,z).Y;
                    return y<.8f?0:Mathf.Clamp((Drift(x,z,28,8.3f)-.52f+.40f*Terrain.Flow(x,z)+.55f*Rise(18,40,y))*2.6f,0,1);
                },(x,z)=>{float k=R();Plant(k<.26f?Oak:k<.48f?OakA:k<.60f?Pine:k<.76f?Olive:Thicket,x,z,Size(x,z,1.0f,1.9f));});
                Outcrops(600,240,.42f,1.4f);
                break;
            case CitySite.Cairo:
                // Nothing grows out of reach of the flood; below it palms stand along every ditch.
                Far((x,z)=>Arid(x,z)>.25f?0:Mathf.Clamp((Drift(x,z,22,3.4f)-.46f)*1.7f,0,.6f),(x,z)=>Plant(R()<.84f?Palm:R()<.6f?Spreading:Thicket,x,z,Size(x,z,1.6f,2.6f)));
                Outcrops(1500,260,.60f,1.6f);
                break;
            case CitySite.Mexico:
                // Dry meadows and thorn round the lake, oak on the foothills, dark pine and fir on the volcanoes up to the grass below the snow.
                Far((x,z)=>
                {
                    float y=Surface(x,z).Y;if(y<.8f)return 0;
                    float woods=Rise(3.5f,9,y)*(1-Rise(27,34,y+3*Drift(x,z,14,5.1f)));
                    return Mathf.Clamp((Drift(x,z,27,6.2f)-.50f+.62f*woods+.25f*Terrain.Flow(x,z))*2.4f,0,1);
                },(x,z)=>{float y=Surface(x,z).Y,k=R();Plant(y>9?(k<.62f?Cypress:k<.84f?Pine:Oak):y>4?(k<.34f?Oak:k<.58f?OakA:k<.86f?Pine:Scrub):k<.34f?Spreading:k<.62f?Scrub:k<.8f?OakB:Poplar,x,z,R(1.1f,2.0f));});
                break;
            case CitySite.Timbuktu:
                // Open sand to the north with a thorn tree here and there; south of the river dry woodland of acacia and doum palm.
                Far((x,z)=>Sahara(x,z)>.5f?Mathf.Clamp((Drift(x,z,26,4.4f)-.60f)*.8f,0,.10f):Mathf.Clamp((Drift(x,z,23,3.1f)-.47f)*1.6f,0,.55f),(x,z)=>Plant(R()<.52f?Spreading:R()<.6f?Scrub:R()<.6f?Palm:Thicket,x,z,Size(x,z,1.1f,2.0f)));
                break;
            case CitySite.Paris:
            case CitySite.London:
                // Oak and hornbeam on the northern heights, elms in the hedges of the valley.
                Far((x,z)=>
                {
                    float y=Surface(x,z).Y;
                    return y<.6f?0:Mathf.Clamp((Drift(x,z,27,5.6f)-.47f+.25f*Terrain.Flow(x,z)+.30f*Rise(5,10,y))*2.8f,0,1);
                },(x,z)=>{float k=R();Plant(k<.40f?Oak:k<.66f?Elm:k<.86f?Beech:Thicket,x,z,Size(x,z,1.3f,2.4f));});
                break;
            case CitySite.Seville:
                // Olive groves of the Aljarafe and the plain, holm oak on the higher ground, poplars where it is damp.
                Far((x,z)=>
                {
                    float y=Surface(x,z).Y;
                    return y<.6f?0:Mathf.Clamp((Drift(x,z,30,6.2f)-.46f+.22f*Terrain.Flow(x,z)+.24f*Rise(6,14,y))*2.6f,0,.9f);
                },(x,z)=>{float k=R();Plant(k<.66f?Olive:k<.84f?OakA:k<.93f?Pine:Thicket,x,z,Size(x,z,1.0f,1.8f));});
                break;
            case CitySite.Lisbon:
                // Olive and cork oak on the hills behind the city, stone pine towards the sea.
                Far((x,z)=>
                {
                    float y=Surface(x,z).Y;
                    return y<.6f?0:Mathf.Clamp((Drift(x,z,27,7.4f)-.50f+.28f*Terrain.Flow(x,z))*2.6f,0,.9f);
                },(x,z)=>{float k=R();Plant(k<.40f?Olive:k<.66f?OakA:k<.86f?Pine:Thicket,x,z,Size(x,z,1.0f,1.9f));});
                Outcrops(500,240,.42f,1.3f);
                break;
            case CitySite.Agra:
                // A bare plain: mango groves round the villages, thorn on the ravines of the river.
                Far((x,z)=>Surface(x,z).Y<.6f?0:Mathf.Clamp((Drift(x,z,21,4.7f)-.52f)*2.0f,0,.8f),(x,z)=>{float k=R();Plant(k<.42f?Mango:k<.66f?OakB:k<.74f?Palm:k<.84f?Spreading:Scrub,x,z,Size(x,z,1.2f,2.2f));});
                break;
            case CitySite.Manila:
                // Rice plain with bamboo, mango and palm; forest closes in only on the foothills of the Sierra.
                Far((x,z)=>
                {
                    float y=Surface(x,z).Y;
                    return y<.6f?0:Mathf.Clamp((Drift(x,z,24,6.1f)-.42f)*2.4f+.95f*Rise(3.5f,10,y),0,1);
                },(x,z)=>{float k=R();Plant(k<.26f?Mango:k<.46f?Thicket:k<.60f?Banyan:k<.78f?Spreading:Palm,x,z,Size(x,z,1.4f,2.8f));});
                break;
            case CitySite.Malacca:
                // Unbroken forest up to the foot of Mount Ophir, palms by the water.
                Far((x,z)=>
                {
                    float y=Surface(x,z).Y;
                    return y<.6f?0:Mathf.Clamp(.55f+(Drift(x,z,26,3.8f)-.40f)*1.6f+.4f*Rise(3,9,y),0,1);
                },(x,z)=>{float k=R();Plant(k<.30f?Mango:k<.50f?Thicket:k<.68f?Banyan:k<.84f?Spreading:Palm,x,z,Size(x,z,k is >=.50f and <.68f?1.1f:1.5f,2.9f));});
                break;
            case CitySite.Osaka:
                // Pine and evergreen oak on the Ikoma hills and the northern range, shrine groves on the plain.
                Far((x,z)=>
                {
                    float y=Surface(x,z).Y;
                    return y<.6f?0:Mathf.Clamp((Drift(x,z,23,4.3f)-.60f)*1.8f+.95f*Rise(4,11,y)*(.5f+.8f*Terrain.Flow(x,z)),0,.95f);
                },(x,z)=>{float k=R();bool hill=Surface(x,z).Y>5;Plant(hill?k<.44f?Pine:k<.70f?OakA:k<.84f?Thicket:k<.93f?Cypress:Beech:k<.55f?Pine:k<.75f?Elm:Thicket,x,z,Size(x,z,1.1f,2.1f));});
                Outcrops(260,240,.55f,1.4f);
                break;
            case CitySite.Beijing:
                // Groves round villages and graves on the plain; oak, pine and thorn on the shaded sides of the Western Hills.
                Far((x,z)=>
                {
                    float y=Surface(x,z).Y;
                    return y<.6f?0:Mathf.Clamp((Drift(x,z,24,5.1f)-.56f)*1.8f+.55f*Rise(5,16,y)*(.4f+.9f*Terrain.Flow(x,z)),0,.85f);
                },(x,z)=>{float k=R();bool hill=Surface(x,z).Y>6;Plant(hill?k<.34f?Pine:k<.70f?OakA:k<.80f?Beech:Thicket:k<.40f?Elm:k<.66f?Poplar:k<.82f?Willow:Scrub,x,z,Size(x,z,1.1f,2.1f));});
                Outcrops(700,250,.55f,1.4f);
                break;
            case CitySite.Surat:
                Far((x,z)=>Mathf.Clamp((Drift(x,z,34,5.3f)-.22f+.4f*Terrain.Flow(x,z))*2.4f+.35f*Rise(8,24,Surface(x,z).Y),0,1),
                    (x,z)=>{float k=R();Plant(k<.30f?Mango:k<.55f?Oak:k<.72f?Spreading:k<.80f?Palm:Thicket,x,z,Size(x,z,1.3f,2.4f));});
                Outcrops(400,220,.5f,1.3f);
                break;
            case CitySite.Amsterdam:
                Far((x,z)=>Mathf.Clamp((Drift(x,z,27,1.4f)-.16f)*3.4f,0,1),(x,z)=>{float k=R();Plant(k<.4f?Beech:k<.75f?Oak:k<.9f?Elm:Thicket,x,z,Size(x,z,1.3f,2.3f));});
                break;
            default:
                // Spruce and beech climb the foot of the Alps to the tree line.
                Far((x,z)=>
                {
                    if(z>-120)return 0;
                    float y=Surface(x,z).Y;
                    return y<.6f?0:Mathf.Clamp((Drift(x,z,24,3.7f)-.30f+.4f*Terrain.Flow(x,z))*2.2f+.4f*Rise(5,16,y),0,1)*(1-Rise(34,50,y+9*Drift(x,z,9,8)));
                },(x,z)=>{float y=Surface(x,z).Y,k=R();Plant(y>14&&k<.7f?Poplar:k<.5f?Beech:Oak,x,z,Size(x,z,1.2f,2.2f));});
                break;
        }
    }
}
