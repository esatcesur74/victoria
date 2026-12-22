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
        return(new Transform3D(new Basis(Vector3.Right*radius,Vector3.Up*middle,Vector3.Back*radius),Lay(x,z)-Vector3.Up*.03f*height),
            new Color(kind.Row,R(),Mathf.Clamp((kind.Row is 9 or 20 or 21?.36f:.44f)+R(-.25f,.25f)+R(-.1f,.1f),0,1),R()*R()*(kind.Row is 9 or 20 or 21?.6f:1)));
    }

    private void Boulder(float x,float y,float z,float size,float flat=1)
    {
        var turn=new Basis(Vector3.Up,R(0,Tau))*new Basis(Vector3.Right,R(-.35f,.35f));
        stones[random.Next(stones.Length)].Add(new(turn*Basis.FromScale(new(size*R(.8f,1.25f),size*flat*R(.8f,1.3f),size)),new(x,y,z)));
    }

    private void FinishNature(Node parent,Material foliage,Material land,bool leads=true)
    {
        Forest(cards,"Trees",true);
        Forest(sward,"Meadow",false);
        if(cards.Count>0&&foliage is ShaderMaterial leaves)parent.AddChild(new NearTrees(cards,leaves,leads));
        void Forest(List<(Transform3D Place,Color Look)> plants,string name,bool shadows)
        {
            if(plants.Count==0)return;
            var many=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseCustomData=true,
                Mesh=new QuadMesh{Size=new(2,2)},InstanceCount=plants.Count};
            for(int i=0;i<plants.Count;i++)
            {
                many.SetInstanceTransform(i,plants[i].Place);
                many.SetInstanceCustomData(i,plants[i].Look);
            }
            parent.AddChild(new MultiMeshInstance3D{Name=name,Multimesh=many,MaterialOverride=foliage,
                CastShadow=shadows?GeometryInstance3D.ShadowCastingSetting.On:GeometryInstance3D.ShadowCastingSetting.Off,
                CustomAabb=new(new(-150,-10,-150),new(300,80,300))});
        }
        if(stones.All(s=>s.Count==0))return;
        var set=GD.Load<PackedScene>("res://Art/City/rocks.glb").Instantiate();
        var shapes=set.FindChildren("*","MeshInstance3D",true,false).Cast<MeshInstance3D>().Select(m=>RockMesh(m.Mesh)).ToArray();
        set.Free();
        for(int k=0;k<stones.Length;k++)
        {
            if(stones[k].Count==0)continue;
            var many=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=shapes[k%shapes.Length],InstanceCount=stones[k].Count};
            for(int i=0;i<stones[k].Count;i++)many.SetInstanceTransform(i,stones[k][i]);
            parent.AddChild(new MultiMeshInstance3D{Name="Rocks"+k,Multimesh=many,MaterialOverride=land});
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
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        return mesh;
    }
}
