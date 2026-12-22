using Godot;
using Sim.Core;
using static System.MathF;
using static Victoria.CityMesh;

namespace Victoria;

internal sealed partial class Port
{
    private readonly CityMesh mesh = new();
    private readonly Random random = new(1600); // Cosmetic placement never advances the simulation RNG.
    private float R(float a=0,float b=1) => a+(b-a)*random.NextSingle();
    private static readonly Color Wood=new("5f4a37"), Dark=new("2b231d"), Stone=new("c9bda2");

    // The gulf shader uses the same shoreline for depth, foam and light falloff.
    public static float Shore(float x)
    {
        x=Mathf.Clamp(x,-96,96);
        float cape=Mathf.SmoothStep(18,39,Abs(x));
        return 12+3*Sin(x*.115f)+.004f*x*x+.58f*Sin(.51f*x)+.23f*Cos(1.2f*x)
            +cape*(7+1.8f*Sin(.45f*x)+1.2f*Cos(.78f*x)+.37f*Sin(2*x));
    }
    public static float Height(float x,float z)
    {
        float inland=Shore(x)-z;
        var far=Country.Of(CitySite.Izmir);
        if(z>150)return Max(-4,far.Height(x,z));   // the opposite shore of the gulf
        if(inland<0) return Max(-4,inland*.55f);
        var slope=Max(0,-z-7)*.15f;
        var hill=Exp(-((x-27)*(x-27)+(z+28)*(z+28))*.004f);
        var bumps=(Sin(.17f*x+.1f*z)+Cos(.26f*z-.1f*x)+.4f*Sin(.49f*x-.41f*z));
        float headland=Mathf.SmoothStep(26,44,Abs(x))*Mathf.SmoothStep(8,21,z);
        float cliff=headland*(2.2f+1.15f*Sin(x*.37f)+.64f*Cos(z*.61f)+.2f*Sin(x*1.67f+z));
        // The town keeps its own gentle slope, the eroded country takes over beyond the last houses.
        float away=new Vector2(x*.86f,Min(0,z+4)).Length();
        float wild=Mathf.SmoothStep(40,84,away),knolls=Mathf.SmoothStep(22,44,away);
        float town=cliff+.7f+.028f*Min(inland,70)+Min(slope,6)+hill*6.5f+bumps*(.12f+.021f*Min(slope,6));
        return Min(inland*(.56f+headland*.56f),town+far.Height(x,z)*Mathf.Lerp(.5f*knolls,1,wild)*(1-.7f*headland));
    }

    public static Vector3 Ground(float x,float z) => new(x,Height(x,z),z);
    private void Wharf(float x, float len,float? start=null,float yaw=0)
    {
        mesh.At(new(x,.734f,start ?? Shore(x)-1.25f),yaw);
        float width=R(1.18f,1.84f);
        mesh.Box(-width*.46f,.1f,len-.45f,.074f,1.08f,.074f,Dark);
        mesh.Box(-width*.46f,1.04f,len-.45f,.19f,.22f,.19f,Wood,Lamp);
        mesh.Box(-width*.46f,1.27f,len-.45f,.25f,.056f,.25f,Dark);
        for(float z=0;z<len;z+=.19f) mesh.Box(0,-.15f,z,width,.15f,.18f,new Color("8d7a62").Darkened(R(0,.24f)));
        for(float z=0;z<len;z+=1.55f)
        foreach(int side in new[]{-1,1})
        {
            mesh.Box(side*width*.46f,-1,z,.15f,1.36f,.15f,Wood);
            mesh.Box(side*width*.46f,.27f,z,.17f,.052f,.17f,Stone);
            if(R()<.42f)mesh.Box(side*width*.23f,0,z,.43f,R(.31f,.56f),.44f,new("8b6f4d"));
        }
    }

    private static MeshInstance3D Vessel(Node parent,Material material)
    {
        var m=new CityMesh();
        var oak=new Color("6a4c35");
        // Strakes, rail, bowsprit and rigging give a readable silhouette from above.
        for(int i=0;i<14;i++)
        {
            Vector3 Rail(int j)=>new(.89f*Cos(j*Tau/14),.95f,-2.66f*Sin(j*Tau/14));
            m.Beam(Rail(i),Rail(i+1),.055f,oak);
            m.Beam(Rail(i),Rail(i)-Vector3.Up*.24f,.055f,Wood);
        }
        m.Beam(new(0,.68f,-1.69f),new(0,1.26f,-3.65f),.091f,oak);
        m.Beam(new(0,4.46f,0),new(0,1.26f,-3.65f),.022f,Dark);
        m.Ring(new(0,.44f,0),.82f,.848f,.051f,new("a58350"),14,0,3);
        for(int side=-1;side<=1;side+=2)
        for(int i=0;i<3;i++)
            m.Beam(new(0,4.69f,0),new(side*.86f,.92f,(i-1)*.54f),.016f,Wood);
        m.Ring(new(0,-.19f,0),.5f,.9f,.79f,Wood,14,0,3);
        m.Ring(new(0,.6f,0),.91f,.92f,.12f,oak,14,0,3);
        m.Ring(new(0,.72f,0),.925f,0,.01f,new("94795a"),14,0,3);
        m.Box(0,.71f,1.48f,1.16f,.48f,1.08f,Wood);
        m.Box(0,1.19f,1.48f,1.26f,.09f,1.15f,oak);
        m.Box(0,.72f,0,.12f,4.72f,.12f,Dark);
        Vector3 a=new(-.22f,5.12f,1.67f),b=new(.34f,1.36f,-2.38f),c=new(-.38f,1.37f,1.84f);
        m.Beam(a,b,.088f,Wood);
        m.Beam(new(0,5.4f,0),new(0,.75f,-2.58f),.028f,Dark);
        m.Beam(new(0,5.4f,0),new(0,1.1f,2.29f),.028f,Dark);
        var canvas=new Color("ddd0b4");
        m.Face(new(.05f,4.09f,-.62f),new(.05f,1.38f,-3.45f),new(.48f,1.43f,-1.04f),new(.48f,1.43f,-1.04f),canvas,Cloth);
        Vector3 Sail(float f) => a.Lerp(c,f)+new Vector3(-.44f*Sin(f*PI),0,0);
        for(int i=0;i<10;i++)m.Face(Sail(i*.1f),Sail(i*.1f+.1f),b,b,canvas,Cloth);
        m.Face(new(0,5.4f,0),new(0,5.05f,0),new(.13f,5.18f,1.25f),new(.13f,5.18f,1.25f),new("93372c"));
        return m.Finish(parent,material,"Yelkenli");
    }

    private void Bridge(float z, float yaw)
    {
        mesh.At(Ground(Stream(z),z),yaw);
        for(int i=0;i<16;i++)
        {
            float x=(i-8)*.24f;
            Vector3 Deck(float u,float side)=>new(u,.18f+.41f*Cos(u*.8f),side);
            mesh.Face(Deck(x,.99f),Deck(x+.24f,.99f),Deck(x+.24f,-.99f),Deck(x,-.99f),Stone.Darkened(.16f),Paving);
            foreach(int sign in new[]{-1,1})
            {
                var a=Deck(x,sign);var b=Deck(x+.24f,sign);
                var top=Vector3.Up*.27f;
                mesh.Face(a-Vector3.Up*.16f,b-Vector3.Up*.16f,b+top,a+top,Stone,Masonry);
                mesh.Beam(a+top,b+top,.108f,Stone.Darkened(.31f));
            }
        }
    }

    private static float Stream(float z) =>
        Mathf.Lerp(-19.4f+1.05f*Sin(z*.44f)+.31f*Cos(z*.87f)+Mathf.SmoothStep(26,44,-z)*7*Sin(.20f*z),-13.2f+.42f*Sin(z*.66f),Mathf.SmoothStep(-13,4,z));

    private void Waterfront()
    {
        // Keep the decorative shoreline independent from the city layout seed.
        var coast=new Random(1690);
        float Roll()=>coast.NextSingle();
        for(int i=0;i<980;i++)
        {
            float x=(27+Roll()*46)*(i%2==0?1:-1);
            float z=Shore(x)+Roll()*6-4;
            float w=.14f+Roll()*.79f;
            float h=w*(.51f+Roll()*.83f);
            Boulder(x,Height(x,z)-h*.2f,z,w*.8f,.8f);
        }
        // Stone revetment follows the waterline beneath the market and warehouses.
        for(float x=-9;x<24;x+=.5f)
        {
            var a=new Vector3(x,-.24f,Shore(x)+.09f);
            var b=new Vector3(x+.5f,-.24f,Shore(x+.5f)+.09f);
            var cap=Vector3.Up*.91f;
            var back=Vector3.Forward*1.41f;
            mesh.At(Vector3.Zero);
            mesh.Face(a,b,b+cap,a+cap,new Color("a3967d"),Masonry);
            mesh.Face(a+cap,b+cap,b+cap+back,a+cap+back,new Color("a89d88"),7);
            mesh.Beam(a+cap,b+cap,.08f,Stone.Darkened(.25f));
        }
    }

    private void Land()
    {
        mesh.At(Vector3.Zero);
        Horizon(-114,114,-112,72,Height,(x,z)=>z<Shore(x)+8||z>172);
        for(int x=-115;x<115;x++)
        for(int z=-112;z<73;z++)
        {
            if(z>Shore(x)+3)continue;
            bool nearCoast=Abs(x)<60 && Abs(z-Shore(x))<5;
            if(!nearCoast)mesh.TerrainCell(x,z,1);
            else for(int i=0;i<3;i++)for(int j=0;j<3;j++)mesh.TerrainCell(x+i/3f,z+j/3f,1/3f);
        }
        for(float x=-72;x<72;x+=R(.12f,.65f))
        {
            var z=Shore(x)+R(-.55f,.9f);
            Boulder(x,-.1f,z,R(.12f,.5f)*(1+1.5f*Mathf.SmoothStep(23,39,Abs(x))),.8f);
        }
        Waterfront();
        Bridge(-5.41f,-.14f);
        Bridge(-10.74f,-.055f);
        Bridge(2.14f,-.03f);

    }

    // World-space anchors are independent of the original 2D layout and save fingerprint.
    private static readonly Vector2[] Plots = [
        new(-24,-18),new(-14,-18),new(21,-15),new(-15,5),new(5,-1),new(-7,13),new(17,10),
        new(8,-5),new(-4,-19),new(-27,9),new(-21.1f,-2.7f),new(26,7),new(6,-18),
        new(26.8f,13.02f),new(-14,-2.3f),new(-4,-4.35f),new(33,-15),new(-11.7f,7.4f),new(-21.55f,-8.6f),
        new(32.3f,-1.3f),new(41,-6),new(8,12.55f),new(-20.7f,-13.6f),new(25.85f,-3.16f),new(-29,-7)
    ];
    public static Vector2 Plot(Sim.Data.SlotDef slot)
    {
        var id=slot.Id;
        int start=id.StartsWith("slot_",StringComparison.Ordinal)?0:
            id.StartsWith("expansion_",StringComparison.Ordinal)?7:-1;
        if(start>=0 && int.TryParse(id.AsSpan(id.IndexOf('_')+1),out int index) &&
           index>=0 && index<(start==0?7:Plots.Length-7))return Plots[start+index];
        return new((float)slot.X*64-32,(float)slot.Y*36-24);
    }

    public void Build(Node parent,ShaderMaterial material,ShaderMaterial water,ShaderMaterial foliage)
    {
        Izmir();
        Wilderness();
        Land();
        foreach(float x in new[]{-16f,-4f,4f,12f,20f})Wharf(x,R(5,9));
        FinishGround(material,water,foliage);
        FinishNature(parent,foliage,material);
        mesh.Finish(parent,material,"İzmir");
    }

    public MeshInstance3D? Businesses(Node parent,Material material,Material foliage,SimState state)
    {
        bool any=false, grove=false;
        foreach(var b in state.Buildings)
        {
            if(b.SlotId is "slot_0" or "slot_1" or "slot_5" or "slot_6")continue;
            var p=Plot(state.Defs.Slots.First(slot=>slot.Id==b.SlotId));
            float x=p.X,z=p.Y;
            any=true;
            if(b.ConstructionWeeks>0)
            {
                mesh.At(Ground(x,z));
                for(int k=-1;k<=1;k++)foreach(int s in new[]{-1,1})
                    mesh.Box(k,-.4f,s,.1f,2,.1f,Wood);
                for(int k=0;k<3;k++)mesh.Box(0,k*.55f,0,2.4f,.08f,2.4f,Wood);
            }
            else if(b.DefId.EndsWith("_farm",StringComparison.Ordinal) || b.DefId=="olive_grove_press")
            {
                grove=true;
                for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)Plant(b.DefId=="olive_grove_press"?Olive:Orchard,x+i*.95f+R(-.1f,.1f),z+j*.95f+R(-.1f,.1f),R(.85f,1.1f));
            }
            else if(b.DefId is "warehouse" or "bedesten")Warehouse(x,z,-.14f,2.6f,2.4f);
            else
            {
                Home(Style.Aegean,x,z,-.14f,2.3f,1.9f,1);
                if(b.DefId=="water_mill")
                {
                    for(int j=0;j<12;j++)
                    {
                        Vector3 Rim(int i)=>new(.75f+.62f*Cos(Tau*i/12),.42f+.62f*Sin(Tau*i/12),1.28f);
                        mesh.Beam(Rim(j),Rim(j+1),.10f,Wood);
                        mesh.Beam(new(.75f,.42f,1.28f),Rim(j),.05f,Wood);
                    }
                }
            }
        }
        if(!any)return null;
        var group=mesh.Finish(parent,material,"İşletmeler");
        if(grove)FinishNature(group,foliage,material);
        return group;
    }
}
