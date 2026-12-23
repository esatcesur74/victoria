using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Smoke, birds, herds and traffic. Everything moves in shaders or stands still, nothing touches the simulation.
internal sealed partial class Port
{
    private readonly List<Vector3> hearths=[];
    private readonly Random embers=new(1601); // Kept apart so that smoke never moves a house.
    private void Hearth(float chance,float x,float y,float z)
    {
        if(embers.NextSingle()<chance)hearths.Add(mesh.World(new(x,y,z)));
    }

    // Skaters, sledges and a tent selling hot drinks on the frozen canals. Shown only while the ice holds.
    private void FrostFair(Node parent,ShaderMaterial land)
    {
        var city=mesh;mesh=new CityMesh();random=new(1608);
        Color[] coats=[new("7a2f28"),new("2f3f58"),new("2b2622"),new("6d5a3c"),new("8c6a3a"),new("4a3444"),new("39503f"),new("a34a30")];
        void Skater(Vector2 p,float yaw,bool child=false)
        {
            float k=child?.72f:1;mesh.At(new(p.X,.03f,p.Y),yaw);var coat=Pick(coats);
            foreach(int q in new[]{-1,1})mesh.Beam(new(q*.05f*k,0,q*.06f*k),new(0,.17f*k,0),.032f,new("2b2622"));
            mesh.Lathe(new(.015f,.13f*k,0),coat,Cloth,7,new(.070f*k,0),new(.058f*k,.08f*k),new(.070f*k,.19f*k),new(.024f*k,.235f*k));
            foreach(int q in new[]{-1,1})mesh.Beam(new(.015f,.32f*k,q*.05f*k),new(.03f+q*.07f*k,.22f*k,q*.13f*k),.026f*k,coat);
            mesh.Dome(new(.02f,.36f*k,0),.038f*k,.055f*k,new("d2a684"),Cloth,6,3);mesh.Lathe(new(.02f,.395f*k,0),new("2b2622"),Cloth,8,new(.062f*k,0),new(.040f*k,.012f*k),new(.034f*k,.055f*k),new(.01f,.06f*k));
        }
        int done=0;
        for(int i=0;i<9000&&done<260;i++)
        {
            float a=R(-1.45f,1.45f),r=new[]{9f,18f,27f,36.5f}[random.Next(4)]+R(-.8f,.8f);var p=new Vector2(r*Sin(a),15-r*Cos(a));
            if(Inland(p.X,p.Y)>-.22f||p.Y>Harbour(p.X)-1.5f)continue;
            Skater(p,-a+(R()<.5f?0:PI)+R(-.4f,.4f),R()<.25f);done++;
            if(done%14==0)
            {
                // A sledge pushed over the ice.
                mesh.At(new(p.X,.02f,p.Y),-a);foreach(int q in new[]{-1,1})mesh.Beam(new(.12f,.03f,q*.08f),new(.52f,.03f,q*.08f),.022f,Wood);
                mesh.Box(.32f,.07f,0,.34f,.05f,.19f,new("7a3a2c"));mesh.Box(.44f,.10f,0,.05f,.17f,.19f,new("7a3a2c"));mesh.Dome(new(.30f,.12f,0),.06f,.18f,Pick(coats),Cloth,7,3);
            }
        }
        for(int i=0,tents=0;i<4000&&tents<4;i++)
        {
            float a=R(-1.2f,1.2f),r=new[]{18f,27f,36.5f}[random.Next(3)];var p=new Vector2(r*Sin(a),15-r*Cos(a));
            if(Inland(p.X,p.Y)>-.85f||p.Y>Harbour(p.X)-3)continue;
            var cloth=Pick([new("d8caa8"),new("b98f55"),new("9c4f3a")]);mesh.At(new(p.X,.02f,p.Y),-a);
            mesh.Face(new(-.36f,0,.34f),new(.36f,0,.34f),new(.36f,.52f,0),new(-.36f,.52f,0),cloth,Cloth);mesh.Face(new(.36f,0,-.34f),new(-.36f,0,-.34f),new(-.36f,.52f,0),new(.36f,.52f,0),cloth.Darkened(.06f),Cloth);
            mesh.Beam(new(-.36f,.5f,0),new(-.36f,1.0f,0),.025f,Wood);mesh.Box(-.22f,.84f,0,.26f,.13f,.012f,new("c8632c"),Cloth);mesh.Lathe(new(.56f,0,.1f),new("6b4d33"),0,9,new(.08f,0),new(.10f,.12f),new(.08f,.24f),new(.01f,.24f));
            for(int k=0;k<5;k++)Skater(p+new Vector2(R(.3f,.7f),R(-.5f,.5f)),R(0,Tau));tents++;
        }
        var fair=new Node3D{Name="FrostFair",Visible=false};parent.AddChild(fair);mesh.Finish(fair,land,"Skaters");mesh=city;
    }

    // Loaded camels nose to tail behind their driver.
    private void Caravan(int street,float from,int count)
    {
        var line=streets[street].Line;
        for(int i=0;i<count;i++)
        {
            var (p,t)=Along(line,from+i*.82f);
            if(DryLand(p.X,p.Y)<0)continue;
            Camel(p,Atan2(-t.Y,t.X));
            if(i%4==0){var q=p+t.Orthogonal()*.26f;Person(q.X,q.Y);}
        }
    }
    // Grazing animals drift in loose groups with someone watching them.
    private void Herd(Vector2 centre,int count,Action<float,float> beast,float spread=2.2f)
    {
        for(int i=0;i<count;i++)
        {
            float a=R(0,Tau),r=spread*Sqrt(R())*(R()<.15f?1.7f:1);
            var p=centre+new Vector2(Cos(a)*1.5f,Sin(a))*r;
            if(Fits(p.X,p.Y,0,.3f,.3f,.3f)&&Steepness(p.X,p.Y)<.8f)beast(p.X,p.Y);
        }
        var s=centre+new Vector2(spread*1.4f,.4f);
        if(Fits(s.X,s.Y,0,.3f,.3f,.3f))Person(s.X,s.Y);
    }
    private void Herds(int groups,Func<Vector2,float> town,Action<float,float> beast,int low=9,int high=26)
    {
        for(int i=0,done=0;i<groups*40&&done<groups;i++)
        {
            var p=new Vector2(R(-62,62),R(-58,34));
            if(town(p)>.05f||!Fits(p.X,p.Y,0,2.4f,2,.8f)||Steepness(p.X,p.Y)>.55f)continue;
            Herd(p,random.Next(low,high),beast);done++;
        }
    }
    private void Cart(Vector2 at,float yaw)
    {
        mesh.At(Surface(at.X,at.Y),yaw);
        var timber=Pick([new("7a5f43"),new("6a5138"),new("8a6e4e")]);
        mesh.Box(0,.16f,0,.52f,.035f,.30f,timber);
        foreach(int s in new[]{-1,1})
        {
            mesh.Box(0,.19f,s*.145f,.52f,.09f,.02f,timber);
            mesh.Beam(new(.24f,.17f,s*.10f),new(.74f,.265f,s*.062f),.018f,timber);
            for(int i=0;i<8;i++)
            {
                float a=Tau*i/8,b=Tau*(i+1)/8;Vector3 V(float t)=>new(-.04f+.15f*Cos(t),.13f+.15f*Sin(t),s*.185f);
                mesh.Beam(V(a),V(b),.026f,Dark);if(i%2==0)mesh.Beam(new(-.04f,.13f,s*.185f),V(a),.015f,timber);
            }
        }
        if(R()<.5f)mesh.Dome(new(0,.18f,0),.21f,.24f,new("bfa262"),Cloth,8,3);
        else for(int i=0;i<4;i++)Cargo((i%2)*.2f-.1f,.19f,(i/2)*.12f-.06f);
        Horse(.62f,0,yaw,Pick([new("5d4a3a"),new("7a4a30"),new("8f7c66"),new("3a2f2a")]),()=>
            Tube(Dark,Cloth,7,(new(.118f,.285f,0),.050f,.070f),(new(.132f,.292f,0),.050f,.068f)));
    }
    private void Traffic(int carts,float reach=52)
    {
        for(int i=0,done=0;i<carts*12&&done<carts;i++)
        {
            var (line,half)=streets[random.Next(streets.Count)];
            if(half<.40f||line.Length<12)continue;
            int k=random.Next(4,line.Length-4);var p=line[k];var t=(line[k+1]-line[k-1]).Normalized();
            if(p.Length()>reach||DryLand(p.X,p.Y)<.2f)continue;
            p+=t.Orthogonal()*R(-.22f,.22f);if(R()<.5f)t=-t;
            Cart(p,Atan2(-t.Y,t.X));Person(p.X-t.Y*.32f,p.Y+t.X*.32f);done++;
        }
    }
    // Small plots of greens, bean poles and a well behind the houses.
    private void Kitchen(int tries,Func<Vector2,float> town)
    {
        var greens=new Color[]{new("5f7a3a"),new("7a8f45"),new("4f6b34"),new("8a9a50"),new("6f7f4f")};
        for(int i=0;i<tries;i++)
        {
            var p=new Vector2(R(-48,48),R(-34,34));float yaw=R(-.4f,.4f),w=R(.9f,1.7f),d=R(.8f,1.3f);
            if(town(p)<.12f||!Fits(p.X,p.Y,yaw,w,d,.3f))continue;
            Claim(p.X,p.Y,yaw,w,d);mesh.At(Surface(p.X,p.Y),yaw);
            if(R()<.12f)
            {
                mesh.Lathe(new(0,-.2f,0),Stone,Rubble,10,new(.24f,0),new(.24f,.46f),new(.17f,.46f),new(.17f,.30f),new(.01f,.30f));
                foreach(int s in new[]{-1,1})mesh.Beam(new(s*.22f,.2f,0),new(s*.22f,.75f,0),.04f,Wood);mesh.Beam(new(-.22f,.75f,0),new(.22f,.75f,0),.05f,Wood);
                continue;
            }
            int beds=Math.Max(2,(int)(d/.30f));
            for(int k=0;k<beds;k++)
            {
                float z=((k+.5f)/beds-.5f)*d;var tone=Pick(greens,.08f);
                mesh.Box(0,-.12f,z,w*.94f,.16f,.19f,new("6b543c"),Cloth);
                if(R()<.25f)for(float x=-w*.42f;x<w*.42f;x+=.22f){mesh.Beam(new(x,0,z),new(x+R(-.04f,.04f),R(.34f,.48f),z),.018f,Wood);mesh.Dome(new(x,.04f,z),.07f,.30f,tone,Cloth,6,3);}
                else for(float x=-w*.42f;x<w*.42f;x+=.135f)if(R()<.92f)mesh.Dome(new(x,.03f,z),R(.045f,.07f),R(.05f,.10f),tone,Cloth,6,2);
            }
        }
    }

    private void FinishLife(Node parent,int birds,Vector3 centre,Vector3 reach)
    {
        if(hearths.Count>0)
        {
            const int puffs=9;
            int n=Math.Min(170,hearths.Count),stride=hearths.Count/n;
            var many=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseCustomData=true,Mesh=new QuadMesh{Size=new(2,2)},InstanceCount=n*puffs};
            for(int i=0;i<n;i++)
            {
                float phase=R(),strength=.18f+.82f*Pow(R(),1.7f);
                for(int k=0;k<puffs;k++)
                {
                    many.SetInstanceTransform(i*puffs+k,new(Basis.Identity,hearths[i*stride]));
                    many.SetInstanceCustomData(i*puffs+k,new((phase+k/(float)puffs)%1,strength,R(),0));
                }
            }
            // Drawn after the display transform, so the smoke is mixed in screen colours.
            parent.AddChild(new MultiMeshInstance3D{Name="Smoke",Multimesh=many,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
                MaterialOverride=Drifting("res://Art/smoke.gdshader",101),CustomAabb=new(new(-80,-5,-80),new(160,60,160))});
        }
        if(birds<=0)return;
        var wings=new SurfaceTool();
        wings.Begin(Mesh.PrimitiveType.Triangles);
        void Feather(Vector3 p,float tip,float part){wings.SetNormal(Vector3.Up);wings.SetUV(new(tip,part));wings.AddVertex(p);}
        // Wing: leading edge, trailing edge and reach along the span; swept back at the wrist, narrow at the tip.
        (float X,float Front,float Back,float Tip)[] span=[(.012f,.055f,-.045f,0),(.075f,.074f,-.036f,.28f),(.150f,.070f,-.024f,.55f),(.225f,.036f,-.026f,.80f),(.300f,-.030f,-.042f,1)];
        foreach(int side in new[]{-1,1})for(int i=0;i+1<span.Length;i++)
        {
            var a=span[i];var b=span[i+1];
            Vector3 af=new(a.X*side,.004f,a.Front),ab=new(a.X*side,0,a.Back),bf=new(b.X*side,.004f,b.Front),bb=new(b.X*side,0,b.Back);
            Feather(af,a.Tip,0);Feather(bf,b.Tip,0);Feather(bb,b.Tip,0);Feather(af,a.Tip,0);Feather(bb,b.Tip,0);Feather(ab,a.Tip,0);
        }
        // Body: tail fan, breast, head and bill.
        (float Z,float R,float Part)[] body=[(-.135f,.004f,1),(-.075f,.013f,1),(-.01f,.024f,1),(.045f,.022f,1),(.080f,.014f,1),(.100f,.015f,1),(.118f,.007f,2),(.142f,.001f,2)];
        for(int i=0;i+1<body.Length;i++)for(int k=0;k<6;k++)
        {
            Vector3 P(int n,int q)=>new(Cos(Tau*q/6)*body[n].R,Sin(Tau*q/6)*body[n].R*.85f,body[n].Z);
            Feather(P(i,k),0,body[i].Part);Feather(P(i+1,k),0,body[i+1].Part);Feather(P(i+1,k+1),0,body[i+1].Part);
            Feather(P(i,k),0,body[i].Part);Feather(P(i+1,k+1),0,body[i+1].Part);Feather(P(i,k+1),0,body[i].Part);
        }
        Feather(new(-.010f,.002f,-.085f),0,1);Feather(new(-.036f,.002f,-.155f),0,1);Feather(new(.036f,.002f,-.155f),0,1);
        Feather(new(-.010f,.002f,-.085f),0,1);Feather(new(.036f,.002f,-.155f),0,1);Feather(new(.010f,.002f,-.085f),0,1);
        var flock=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseCustomData=true,Mesh=wings.Commit(),InstanceCount=birds};
        Vector3 hub=default;float circle=1,way=1;
        for(int i=0;i<birds;i++)
        {
            if(i%9==0){hub=centre+new Vector3(R(-1,1)*reach.X,R(.5f,1)*reach.Y,R(-1,1)*reach.Z);hub.Y+=Max(0,Surface(hub.X,hub.Z).Y);circle=R(3,8);way=R()<.5f?-1:1;}
            flock.SetInstanceTransform(i,new(Basis.Identity,hub+new Vector3(R(-1,1),R(-.8f,.8f),R(-1,1))));
            flock.SetInstanceCustomData(i,new(R(),circle*R(.6f,1.3f)/10,way*.5f+.5f,R()));
        }
        parent.AddChild(new MultiMeshInstance3D{Name="Birds",Multimesh=flock,MaterialOverride=Drifting("res://Art/birds.gdshader",0),
            CustomAabb=new(new(-90,-5,-90),new(180,60,180))});
    }
    // Smoke and birds follow the time of day like everything else in the scene.
    public static float Twilight{set{twilight=value;foreach(var m in drifting)m.SetShaderParameter("twilight",value);}}
    private static float twilight;
    private static readonly Dictionary<string,ShaderMaterial> shared=[];
    private static IEnumerable<ShaderMaterial> drifting=>shared.Values;
    private static ShaderMaterial Drifting(string path,int priority)
    {
        if(!shared.TryGetValue(path,out var m)||!GodotObject.IsInstanceValid(m))
        {
            shared[path]=m=new(){Shader=GD.Load<Shader>(path),RenderPriority=priority};
            m.SetShaderParameter("twilight",twilight);
        }
        return m;
    }
}
