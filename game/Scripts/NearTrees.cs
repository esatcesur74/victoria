using Godot;
namespace Victoria;

// Stands modelled trees in for the pictures of the ones close to the camera. The foliage shader fades between the two
// at the distance set here, which shrinks where the wood is so dense that the budget would run out.
internal sealed partial class NearTrees : Node3D
{
    private const float Reach=50, Margin=3;
    private const int Budget=260;
    private static readonly Mesh?[] Models=new Mesh?[Port.TreeRows];
    private readonly record struct Tree(int Row,Transform3D Place,Color Look);
    private readonly List<Tree> trees=[];
    private readonly MultiMesh?[] stands=new MultiMesh?[Port.TreeRows];
    private readonly ShaderMaterial foliage;
    private readonly bool leads;
    private readonly List<(float Away,int Tree)> close=[];
    private readonly int[] filled=new int[Port.TreeRows];
    private Transform3D seen;

    // Only the trees of the town itself decide how far the models reach; later plantings follow.
    public NearTrees(IEnumerable<(Transform3D Place,Color Look)> cards,ShaderMaterial foliage,bool leads)
    {
        this.foliage=foliage;
        this.leads=leads;
        foreach(var (place,look) in cards)
        {
            int row=(int)MathF.Round(look.R);
            if(row>=Port.TreeRows)continue;
            float height=place.Basis.Y.Length()/Port.CrownCentre(row);
            trees.Add(new(row,new(new Basis(Vector3.Up,look.G*Mathf.Tau).Scaled(Vector3.One*height),place.Origin),new(64+row,look.G,look.B,look.A)));
        }
    }

    public override void _Ready()
    {
        if(Models[0]==null)
        {
            var set=GD.Load<PackedScene>("res://Art/City/trees_near.glb").Instantiate();
            foreach(var model in set.FindChildren("near_*","MeshInstance3D",true,false).Cast<MeshInstance3D>())
                Models[int.Parse(model.Name.ToString().Substring(5,2))]=model.Mesh;
            set.Free();
        }
        foreach(var kind in trees.GroupBy(t=>t.Row))
        {
            var stand=stands[kind.Key]=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,UseCustomData=true,
                Mesh=Models[kind.Key],InstanceCount=Math.Min(Budget,kind.Count()),VisibleInstanceCount=0};
            for(int i=0;i<stand.InstanceCount;i++)stand.SetInstanceColor(i,Colors.White);
            AddChild(new MultiMeshInstance3D{Multimesh=stand,MaterialOverride=foliage,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
                CustomAabb=new(new(-150,-10,-150),new(300,80,300))});
        }
    }

    public override void _Process(double delta)
    {
        if(!IsVisibleInTree()||GetViewport().GetCamera3D() is not {} camera)return;
        var view=camera.GlobalTransform;
        if(seen.Origin.DistanceSquaredTo(view.Origin)<1&&seen.Basis.Z.Dot(view.Basis.Z)>.9995f)return;
        seen=view;
        var ahead=-view.Basis.Z;
        close.Clear();
        for(int i=0;i<trees.Count;i++)
        {
            var to=trees[i].Place.Origin-view.Origin;
            float away=to.Length();
            if(away<Reach+Margin&&(away<9||to.Dot(ahead)>away*.76f))close.Add((away,i));
        }
        close.Sort();
        float range=Reach;
        if(close.Count>Budget)
        {
            range=close[Budget].Away-Margin;
            close.RemoveRange(Budget,close.Count-Budget);
        }
        if(leads)foliage.SetShaderParameter("near_range",range);
        Array.Clear(filled);
        foreach(var (_,i) in close)
        {
            var tree=trees[i];
            int place=filled[tree.Row]++;
            stands[tree.Row]!.SetInstanceTransform(place,tree.Place);
            stands[tree.Row]!.SetInstanceCustomData(place,tree.Look);
        }
        for(int row=0;row<stands.Length;row++)if(stands[row]!=null)stands[row]!.VisibleInstanceCount=filled[row];
    }
}
