using Godot;
using static System.MathF;
namespace Victoria;

// Row in the tree atlas, card radius and crown centre relative to the height, and crown spread.
internal sealed record TreeKind(int Row,float Radius,float Middle,float Spread);

internal sealed partial class Port
{
    private static readonly TreeKind Cypress=new(0,.525f,.5f,.11f), Pine=new(1,.583f,.5f,.40f), Poplar=new(2,.525f,.5f,.14f),
        Plane=new(3,.733f,.499f,.60f), Elm=new(4,.525f,.499f,.42f), Olive=new(5,.808f,.496f,.60f), Orchard=new(6,.679f,.496f,.52f),
        Palm=new(7,.525f,.5f,.30f), Slender=new(8,.525f,.497f,.34f), Scrub=new(9,.886f,.490f,.7f), Thicket=new(10,1.231f,.498f,1),
        OakA=new(11,.602f,.498f,.42f), OakB=new(12,.769f,.498f,.52f), Spreading=new(13,.713f,.496f,.58f),
        Oak=new(14,.756f,.498f,.62f), Beech=new(15,.557f,.498f,.44f), Willow=new(16,.626f,.499f,.50f), Mango=new(17,.675f,.498f,.54f),
        Banyan=new(18,1.133f,.498f,.90f), Banana=new(19,.765f,.5f,.62f), Bramble=new(20,1.790f,.497f,1.1f), Bush=new(21,1.144f,.487f,.75f),
        Grass=new(22,2.218f,.5f,1), Hay=new(23,1.797f,.5f,1), Flowers=new(24,2.355f,.5f,1), Reeds=new(25,1.132f,.5f,.6f),
        Fern=new(26,2.429f,.5f,1), Heather=new(27,2.074f,.471f,1);
    // Small growth of a full tree.
    private static readonly TreeKind Hazel=Beech with{Spread=.45f}, Hedgerow=Oak with{Spread=.60f};
    // Rows of the atlas that also exist as models, and where the crown of each has its centre.
    internal const int TreeRows=22;
    private static readonly float[] Centres=[.5f,.5f,.5f,.499f,.499f,.496f,.496f,.5f,.497f,.490f,.498f,.498f,.498f,.496f,.498f,.498f,.499f,.498f,.498f,.5f,.497f,.487f];
    internal static float CrownCentre(int row)=>Centres[row];
    private readonly record struct Planted(float X,float Z,float Height,TreeKind Kind);
    private readonly List<Planted> planted=[];
    private readonly List<(Transform3D Place,Color Look)> cards=[];
    private readonly List<Transform3D>[] stones=[[],[],[],[],[],[]];

    private void Plant(TreeKind kind,float x,float z,float height)
    {
        planted.Add(new(x,z,height,kind));
        cards.Add(Card(kind,x,z,height));
    }
    private (Transform3D,Color) Card(TreeKind kind,float x,float z,float height)
    {
        float radius=kind.Radius*height,middle=kind.Middle*height;
        var foot=Lay(x,z);if(OnDeck(x,z,out float deck))foot.Y=Max(foot.Y,deck);
        return(new Transform3D(new Basis(Vector3.Right*radius,Vector3.Up*middle,Vector3.Back*radius),foot-Vector3.Up*.03f*height),
            new Color(kind.Row,R(),Mathf.Clamp((kind.Row is 9 or 20 or 21?.36f:.44f)+R(-.25f,.25f)+R(-.1f,.1f),0,1),R()*R()*(kind.Row is 9 or 20 or 21?.6f:1)));
    }

    private void Boulder(float x,float y,float z,float size,float flat=1)
    {
        var turn=new Basis(Vector3.Up,R(0,Tau))*new Basis(Vector3.Right,R(-.35f,.35f));
        stones[random.Next(stones.Length)].Add(new(turn*Basis.FromScale(new(size*R(.8f,1.25f),size*flat*R(.8f,1.3f),size)),new(x,y,z)));
    }

    private void FinishNature(Node parent,Material foliage,Material land,bool leads=true)
    {
        // Distant woods skip the shadow pass, the haze hides the difference.
        bool Distant((Transform3D Place,Color Look) c)=>Max(Abs(c.Place.Origin.X),Abs(c.Place.Origin.Z))>126;
        Blocks(cards.Where(c=>!Distant(c)),"Trees",true,32);
        Blocks(cards.Where(Distant),"Woods",false,96);
        Blocks(sward,"Meadow",false,32);
        if(foliage is ShaderMaterial leaves&&cards.Any(c=>!Distant(c)))parent.AddChild(new NearTrees(cards.Where(c=>!Distant(c)),leaves,leads));
        // Plants stand in square blocks like the houses, so that only those in view are drawn.
        void Blocks(IEnumerable<(Transform3D Place,Color Look)> plants,string name,bool shadows,float size)
        {
            foreach(var block in plants.GroupBy(c=>((int)Floor(c.Place.Origin.X/size),(int)Floor(c.Place.Origin.Z/size))))
                Forest(block.ToList(),name+block.Key.Item1+"_"+block.Key.Item2,shadows);
        }
        void Forest(List<(Transform3D Place,Color Look)> plants,string name,bool shadows)
        {
            if(plants.Count==0)return;
            var many=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseCustomData=true,
                Mesh=new QuadMesh{Size=new(2,2)},InstanceCount=plants.Count};
            // One upload replaces two engine calls per plant.
            var buffer=new float[plants.Count*16];
            var reach=new Aabb(plants[0].Place.Origin,Vector3.Zero);
            for(int i=0;i<plants.Count;i++)
            {
                var (place,look)=plants[i];var b=place.Basis;var o=place.Origin;
                ReadOnlySpan<float> row=[b.X.X,b.Y.X,b.Z.X,o.X,b.X.Y,b.Y.Y,b.Z.Y,o.Y,b.X.Z,b.Y.Z,b.Z.Z,o.Z,look.R,look.G,look.B,look.A];
                row.CopyTo(buffer.AsSpan(i*16));
                float tall=2.2f*Max(b.X.X,b.Y.Y);
                reach=reach.Merge(new Aabb(o-new Vector3(tall,tall,tall),new Vector3(2*tall,2.5f*tall,2*tall)));
            }
            many.Buffer=buffer;
            parent.AddChild(new MultiMeshInstance3D{Name=name,Multimesh=many,MaterialOverride=foliage,
                CastShadow=shadows?GeometryInstance3D.ShadowCastingSetting.On:GeometryInstance3D.ShadowCastingSetting.Off,
                CustomAabb=reach});
        }
        if(stones.All(s=>s.Count==0))return;
        // Stones smaller than a barrel make do with fewer faces.
        var shapes=Rocks("rocks");
        var pebbles=Rocks("pebbles");
        for(int k=0;k<stones.Length;k++)
            foreach(var small in new[]{false,true})
                foreach(var (many,box) in Spread(stones[k].Where(s=>s.Basis.X.Length()<.42f==small).ToList(),(small?pebbles:shapes)[k%shapes.Length],3*Parcel,false,2))
                    parent.AddChild(new MultiMeshInstance3D{Name="Rocks"+k,Multimesh=many.Stand,CustomAabb=box,MaterialOverride=land});
        Mesh[] Rocks(string file)
        {
            var set=GD.Load<PackedScene>($"res://Art/City/{file}.glb").Instantiate();
            var found=set.FindChildren("*","MeshInstance3D",true,false).Cast<MeshInstance3D>().Select(m=>(Mesh)RockMesh(m.Mesh)).ToArray();
            set.Free();
            return found;
        }
    }

    private const float Parcel=24;
    // Sorts copies of one mesh into square tiles, each with the box that holds it, and tells which copy came from where.
    private static IEnumerable<((MultiMesh Stand,List<int> From) Many,Aabb Box)> Spread(List<Transform3D> places,Mesh shape,float size,bool data,float margin)
    {
        foreach(var tile in Enumerable.Range(0,places.Count).GroupBy(i=>((int)Floor(places[i].Origin.X/size),(int)Floor(places[i].Origin.Z/size))))
        {
            var from=tile.ToList();
            var stand=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseCustomData=data,Mesh=shape,InstanceCount=from.Count};
            var box=new Aabb(places[from[0]].Origin,Vector3.Zero);
            for(int i=0;i<from.Count;i++)
            {
                stand.SetInstanceTransform(i,places[from[i]]);
                box=box.Expand(places[from[i]].Origin);
            }
            yield return((stand,from),box.Grow(margin));
        }
    }

    // The scans carry baked occlusion in the vertex colour. Add the material code the city shader expects.
    private static ArrayMesh RockMesh(Mesh source)
    {
        var arrays=source.SurfaceGetArrays(0);
        var points=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var codes=new Vector2[points.Length];
        Array.Fill(codes,new Vector2(CityMesh.Rock,1));
        var baked=arrays[(int)Mesh.ArrayType.Color].AsColorArray();
        var colors=new Color[points.Length];
        for(int i=0;i<points.Length;i++)
        {
            float shade=i<baked.Length?baked[i].R:1;
            colors[i]=new Color("9b907c").Darkened(.55f*(1-shade));
        }
        arrays[(int)Mesh.ArrayType.TexUV2]=codes;
        arrays[(int)Mesh.ArrayType.Color]=colors;
        arrays[(int)Mesh.ArrayType.Tangent]=default;
        var mesh=new ImporterMesh();
        mesh.AddSurface(Mesh.PrimitiveType.Triangles,arrays);
        mesh.GenerateLods(60,25,[]);
        return mesh.GetMesh();
    }
}
