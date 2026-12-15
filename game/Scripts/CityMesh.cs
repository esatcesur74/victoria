using Godot;
using static System.MathF;

namespace Victoria;

// Batch static geometry. UV2.x chooses a material in the four-tile atlas.
internal sealed class CityMesh
{
    public const int Grass = 1, Tile = 2, Plaster = 3, Masonry = 4, Lamp = 5;
    public const int Crop = 6, Paving = 7, Lead = 8;
    private readonly List<Vector3> positions = [], normals = [];
    private readonly List<Vector2> uv = [], layers = [];
    private readonly List<Color> colors = [];
    private readonly List<int> indices = [];
    private Transform3D frame = Transform3D.Identity;

    public void At(Vector3 origin, float yaw = 0) => frame = new(new Basis(Vector3.Up, yaw), origin);

    private void Vertex(Vector3 p, Vector3 n, Vector2 tex, Color color, int layer)
    {
        positions.Add(frame * p);
        normals.Add(frame.Basis * n);
        colors.Add(color);
        uv.Add(tex);
        layers.Add(new(layer, 0));
    }

    // Face corners follow the right hand rule. Godot uses clockwise front faces.
    public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, int layer = 0)
    {
        var n = (b-a).Cross(d-a).Normalized();
        var side = (b-a).Normalized();
        var up = n.Cross(side);
        var start = positions.Count;
        Vector2 Tex(Vector3 p) => layer is Grass or Crop or Paving ? new(p.X, p.Z) : new((p-a).Dot(side), (p-a).Dot(up));
        Vertex(a,n,Tex(a),color,layer);
        Vertex(b,n,Tex(b),color,layer);
        Vertex(c,n,Tex(c),color,layer);
        Vertex(d,n,Tex(d),color,layer);
        indices.Add(start); indices.Add(start+2); indices.Add(start+1);
        if(c==d) return;
        indices.Add(start); indices.Add(start+3); indices.Add(start+2);
    }

    // The heights are continuous between cells, including the steep headlands.
    public void TerrainCell(float x,float z,float step,Func<float,float,float>? sample=null)
    {
        sample ??= Port.Height;
        int start=positions.Count;
        void Corner(float u,float v)
        {
            var point=new Vector3(u,sample(u,v),v);
            float dx=sample(u-.25f,v)-sample(u+.25f,v);
            float dz=sample(u,v-.25f)-sample(u,v+.25f);
            var normal=new Vector3(dx,.5f,dz).Normalized();
            Vertex(point,normal,new(u,v),Colors.White,Grass);
        }
        Corner(x,z+step);
        Corner(x+step,z+step);
        Corner(x+step,z);
        Corner(x,z);
        indices.Add(start);indices.Add(start+2);indices.Add(start+1);
        indices.Add(start);indices.Add(start+3);indices.Add(start+2);
    }

    public void Box(float x,float y,float z,float width,float height,float depth,Color tint,int layer=0)
    {
        var a=new Vector3(x-width/2,y,z+depth/2);
        var b=a+Vector3.Right*width;
        var c=b+Vector3.Forward*depth;
        var d=a+Vector3.Forward*depth;
        var h=Vector3.Up*height;
        Face(a,b,b+h,a+h,tint,layer);
        Face(b,c,c+h,b+h,tint,layer);
        Face(c,d,d+h,c+h,tint,layer);
        Face(d,a,a+h,d+h,tint,layer);
        Face(a+h,b+h,c+h,d+h,tint,layer);
        Face(d,c,b,a,tint,layer);
    }

    public void Branch(Vector3 center, Vector3 side, Vector3 up, int cell, Color tint)
    {
        var uv0=new Vector2(cell%2,cell/2)*.5f+Vector2.One*.009f;
        // Shade the crown as a volume, independently of the leaf card angle.
        Vector3 Crown(Vector3 p) => new Vector3(p.X, .18f + .66f*p.Y, p.Z).Normalized();
        int start=positions.Count;
        Vertex(center-side-up,Crown(center-side-up),uv0+new Vector2(0,.482f),tint,0);
        Vertex(center+side-up,Crown(center+side-up),uv0+new Vector2(.482f,.482f),tint,0);
        Vertex(center+side+up,Crown(center+side+up),uv0+new Vector2(.482f,0),tint,0);
        Vertex(center-side+up,Crown(center-side+up),uv0,tint,0);
        indices.Add(start);indices.Add(start+2);indices.Add(start+1);
        indices.Add(start);indices.Add(start+3);indices.Add(start+2);
    }

    public void Boulder(float radius,float rise,float stretch,float phase,Color tint)
    {
        const int sides=8;
        Vector3 Corner(int i,bool top)
        {
            float a=Tau*(i%sides)/sides;
            float r=radius*(1+.19f*Sin(a*3+phase)+.13f*Cos(a*2-phase));
            float y=top ? rise*(1+.31f*Cos(a+phase)+.22f*Sin(3*a-phase)) : -.14f;
            if(top)r*=.68f+.17f*Sin(phase-2*a);
            return new(r*Cos(a)+(top?.16f*radius:0),y,-r*Sin(a)*stretch);
        }
        var peak=new Vector3(radius*.13f,rise*1.35f,radius*.19f);
        for(int i=0;i<sides;i++)
        {
            var a=Corner(i,false); var b=Corner(i+1,false);
            var c=Corner(i+1,true); var d=Corner(i,true);
            Face(a,b,c,c,tint,9);
            Face(a,c,d,d,tint,9);
            Face(d,c,peak,peak,tint,9);
        }
    }

    public void Ring(Vector3 p, float bottom, float top, float height, Color tint, int sides=10, int layer=0, float stretch=1)
    {
        Vector3 Offset(int i) => new(Cos(Tau*i/sides),0,-Sin(Tau*i/sides)*stretch);
        var q=p+Vector3.Up*height;
        for(int i=0;i<sides;i++)
        {
            var a=Offset(i); var b=Offset(i+1);
            Face(p+a*bottom,p+b*bottom,q+b*top,q+a*top,tint,layer);
        }
    }

    public void Beam(Vector3 a, Vector3 b, float width, Color color)
    {
        var axis=(b-a).Normalized();
        var x=axis.Cross(Abs(axis.Y)>.95f?Vector3.Right:Vector3.Up).Normalized()*width*.5f;
        var y=axis.Cross(x);
        var offset=x+y;
        for(int i=0;i<4;i++)
        {
            var next=axis.Cross(offset);
            Face(a+offset,a+next,b+next,b+offset,color);
            offset=next;
        }
    }

    public MeshInstance3D Finish(Node parent, Material material, string name)
    {
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=positions.ToArray();
        arrays[(int)Mesh.ArrayType.Normal]=normals.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV]=uv.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV2]=layers.ToArray();
        arrays[(int)Mesh.ArrayType.Color]=colors.ToArray();
        arrays[(int)Mesh.ArrayType.Index]=indices.ToArray();
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        var instance=new MeshInstance3D { Name=name, Mesh=mesh, MaterialOverride=material };
        parent.AddChild(instance);
        return instance;
    }
}
