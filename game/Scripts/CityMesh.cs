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

    // Normalized facade UVs keep the joinery proportionate on houses of different widths.
    // Shared latitude rings with smooth normals for small, curved props.
    public void Oval(Vector3 center,Vector3 radii,Color color,int sides=9,int rows=6)
    {
        int start=positions.Count;
        for(int j=0;j<=rows;j++){
            float lat=PI*(j/(float)rows-.5f);
            for(int i=0;i<=sides;i++){
                float lon=Tau*i/sides;
                Vector3 q=new(Cos(lat)*Cos(lon),Sin(lat),-Cos(lat)*Sin(lon));
                Vertex(center+q*radii,(q/radii).Normalized(),new(i/(float)sides,j/(float)rows),color,0);
                if(i==0 || j==0)continue;
                int c=start+j*(sides+1)+i,a=c-sides-2;
                if(j!=1){indices.Add(a);indices.Add(c);indices.Add(a+1);}
                if(j!=rows){indices.Add(a);indices.Add(c-1);indices.Add(c);}
            }
        }
    }

    public void Panel(Vector3 origin,Vector3 span,float height,Color tint,int material)
    {
        int start=positions.Count;
        var up=Vector3.Up*height;
        var normal=span.Cross(up).Normalized();
        Vertex(origin,normal,new(0,0),tint,material);
        Vertex(origin+span,normal,new(1,0),tint,material);
        Vertex(origin+span+up,normal,new(1,1),tint,material);
        Vertex(origin+up,normal,new(0,1),tint,material);
        indices.Add(start);indices.Add(start+2);indices.Add(start+1);
        indices.Add(start);indices.Add(start+3);indices.Add(start+2);
    }

    // Analytic profile normals give continuous highlights across the dome.
    public void Dome(Vector3 center,float radius,float height,Color tint,bool bulb=false)
    {
        int segments=radius>1?48:24,rows=radius>1?16:9;
        int first=positions.Count;
        for(int j=0;j<=rows;j++){
            float angle=Mathf.Lerp(bulb?-PI/6:0,PI/2,j/(float)rows);
            for(int i=0;i<=segments;i++){
                float t=Tau*i/segments;
                var radial=new Vector3(Cos(t),0,-Sin(t));
                var p=center+radial*(radius*Cos(angle))+Vector3.Up*(height*(Sin(angle)+(bulb?.5f:0)));
                var normal=(radial*(height*Cos(angle))+Vector3.Up*(radius*Sin(angle))).Normalized();
                Vertex(p,normal,new(i/(float)segments,j/(float)rows),tint,bulb?25:24);
                if(i==0 || j==0)continue;
                int c=first+j*(segments+1)+i,a=c-segments-2;
                indices.Add(a);indices.Add(c);indices.Add(a+1);
                if(j<rows){indices.Add(a);indices.Add(c-1);indices.Add(c);}
            }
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
