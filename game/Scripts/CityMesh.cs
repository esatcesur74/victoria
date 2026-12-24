using Godot;
using static System.MathF;

namespace Victoria;

// Batch static geometry. UV2.x chooses a scanned surface, UV2.y is the height above the building's base.
internal sealed class CityMesh
{
    public const int Grass = 1, Tile = 2, Plaster = 3, Masonry = 4, Lamp = 5;
    public const int Crop = 6, Paving = 7, Lead = 8, Rock = 9, Brick = 10, Rubble = 11;
    public const int DarkTile = 12, Slate = 13, Cloth = 15, Faience = 16, Clay = 17, Opening = 18, Pool = 19, Thatch = 20, TubeTile = 21;
    private readonly List<Vector3> positions = [], normals = [];
    private readonly List<Vector2> uv = [], layers = [];
    private readonly List<Color> colors = [];
    private readonly List<int> indices = [];
    // Index ranges of rails, glazing bars and mouldings that are thinner than a texel of the shadow map.
    private readonly List<(int From,int To)> fine = [];
    public int Mark=>indices.Count;
    /// What was added since the mark lies flat on a wall and casts no shadow worth drawing.
    public void Flat(int mark){if(mark<indices.Count)Thin(mark);}
    private void Thin(int from)
    {
        if(fine.Count>0&&fine[^1].To==from)fine[^1]=(fine[^1].From,indices.Count);
        else fine.Add((from,indices.Count));
    }
    private Transform3D frame = Transform3D.Identity;
    public Transform3D Frame { get=>frame; set=>frame=value; }

    public void At(Vector3 origin, float yaw = 0) => frame = new(new Basis(Vector3.Up, yaw), origin);
    public Vector3 World(Vector3 p) => frame * p;

    private void Vertex(Vector3 p, Vector3 n, Vector2 tex, Color color, int layer)
    {
        positions.Add(frame * p);
        normals.Add(frame.Basis * n);
        colors.Add(color);
        uv.Add(tex);
        layers.Add(new(layer, p.Y));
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

    public void Blend(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color ca,Color cb,Color cc,Color cd,int layer)
    {
        var n=(b-a).Cross(d-a).Normalized();
        int start=positions.Count;
        Vertex(a,n,new(a.X,a.Z),ca,layer);Vertex(b,n,new(b.X,b.Z),cb,layer);
        Vertex(c,n,new(c.X,c.Z),cc,layer);Vertex(d,n,new(d.X,d.Z),cd,layer);
        indices.Add(start);indices.Add(start+2);indices.Add(start+1);
        indices.Add(start);indices.Add(start+3);indices.Add(start+2);
    }

    // Curved face with its own corner normals, for domes and drums.
    public void Smooth(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 na,Vector3 nb,Vector3 nc,Vector3 nd,Vector2 ta,Vector2 tb,Color color,int layer)
    {
        int start=positions.Count;
        Vertex(a,na,ta,color,layer);
        Vertex(b,nb,new(tb.X,ta.Y),color,layer);
        Vertex(c,nc,tb,color,layer);
        Vertex(d,nd,new(ta.X,tb.Y),color,layer);
        indices.Add(start);indices.Add(start+2);indices.Add(start+1);
        indices.Add(start);indices.Add(start+3);indices.Add(start+2);
    }

    // Surface of revolution. The profile lists radius and height from the base upwards.
    public void Lathe(Vector3 p,Color tint,int layer,int sides,params Vector2[] profile)
    {
        float run=0;
        for(int k=0;k+1<profile.Length;k++)
        {
            Vector2 lo=profile[k],hi=profile[k+1];
            Vector2 Slope(int i)
            {
                // A step wider than about 40 degrees stays a hard edge.
                Vector2 here=(profile[Math.Min(i+1,profile.Length-1)]-profile[Math.Min(i,profile.Length-2)]).Normalized();
                if(i==0||i==profile.Length-1)return here;
                Vector2 before=(profile[i]-profile[i-1]).Normalized();
                return before.Dot(here)<.77f ? (hi-lo).Normalized() : (before+here).Normalized();
            }
            var s0=Slope(k);var s1=Slope(k+1);
            float length=lo.DistanceTo(hi);
            for(int i=0;i<sides;i++)
            {
                float u=Tau*i/sides,v=Tau*(i+1)/sides;
                Vector3 At(float t,Vector2 q)=>p+new Vector3(q.X*Cos(t),q.Y,-q.X*Sin(t));
                Vector3 Normal(float t,Vector2 q)=>new Vector3(q.Y*Cos(t),-q.X,-q.Y*Sin(t)).Normalized();
                float mid=Max(lo.X,hi.X);
                Smooth(At(u,lo),At(v,lo),At(v,hi),At(u,hi),Normal(u,s0),Normal(v,s0),Normal(v,s1),Normal(u,s1),
                    new(u*mid,run),new(v*mid,run+length),tint,layer);
            }
            run+=length;
        }
    }

    public void Dome(Vector3 p,float radius,float rise,Color tint,int layer=Lead,int sides=28,int rings=8)
    {
        var profile=new Vector2[rings+1];
        for(int i=0;i<=rings;i++)
        {
            float a=i*PI/2/rings;
            profile[i]=new(Max(.004f,radius*Cos(a)),rise*Sin(a));
        }
        Lathe(p,tint,layer,sides,profile);
    }

    // Highest surface over each cell of a square map, used to find how much sky every point sees.
    public void Raster(float[] map,int size,float span)
    {
        float scale=size/span;
        for(int t=0;t<indices.Count;t+=3)
        {
            int first=indices[t];
            if(layers[first].X is Grass or Crop)continue;
            Vector3 a=positions[first],b=positions[indices[t+1]],c=positions[indices[t+2]];
            float ax=(a.X+span/2)*scale-.5f,az=(a.Z+span/2)*scale-.5f,bx=(b.X+span/2)*scale-.5f,bz=(b.Z+span/2)*scale-.5f;
            float cx=(c.X+span/2)*scale-.5f,cz=(c.Z+span/2)*scale-.5f;
            float area=(bx-ax)*(cz-az)-(bz-az)*(cx-ax);
            if(Abs(area)<1e-4f)continue;
            int x0=Math.Max(0,(int)Floor(Min(ax,Min(bx,cx)))),x1=Math.Min(size-1,(int)Ceiling(Max(ax,Max(bx,cx))));
            int z0=Math.Max(0,(int)Floor(Min(az,Min(bz,cz)))),z1=Math.Min(size-1,(int)Ceiling(Max(az,Max(bz,cz))));
            for(int z=z0;z<=z1;z++)
            for(int x=x0;x<=x1;x++)
            {
                float u=((bx-x)*(cz-z)-(bz-z)*(cx-x))/area,v=((cx-x)*(az-z)-(cz-z)*(ax-x))/area,w=1-u-v;
                if(u<-.02f||v<-.02f||w<-.02f)continue;
                float y=u*a.Y+v*b.Y+w*c.Y;
                if(y>map[z*size+x])map[z*size+x]=y;
            }
        }
    }

    // Square cells of any size on a shared lattice. Corners are measured once, in parallel, and joined between cells.
    public void Ground(List<(float X,float Z,float Step)> cells,Func<float,float,float> sample)
    {
        var known=new Dictionary<(int,int),int>(cells.Count);
        var points=new List<Vector2>(cells.Count);
        int first=positions.Count;
        int Corner(float x,float z)
        {
            // Twelfths hold both the quarter and the third steps of the shore cells.
            var key=((int)Round(x*12),(int)Round(z*12));
            if(!known.TryGetValue(key,out int at)){known[key]=at=points.Count;points.Add(new(x,z));}
            return first+at;
        }
        indices.EnsureCapacity(indices.Count+6*cells.Count);
        foreach(var (x,z,step) in cells)
        {
            int a=Corner(x,z+step),b=Corner(x+step,z+step),c=Corner(x+step,z),d=Corner(x,z);
            indices.Add(a);indices.Add(c);indices.Add(b);
            indices.Add(a);indices.Add(d);indices.Add(c);
        }
        var found=new (float Y,Vector3 Normal)[points.Count];
        System.Threading.Tasks.Parallel.For(0,(points.Count+255)/256,block=>
        {
            for(int i=block*256;i<Math.Min(points.Count,block*256+256);i++)
            {
                float u=points[i].X,v=points[i].Y;
                float dx=sample(u-.25f,v)-sample(u+.25f,v),dz=sample(u,v-.25f)-sample(u,v+.25f);
                found[i]=(sample(u,v),new Vector3(dx,.5f,dz).Normalized());
            }
        });
        for(int i=0;i<found.Length;i++)
            Vertex(new(points[i].X,found[i].Y,points[i].Y),found[i].Normal,points[i],Colors.White,Grass);
    }

    // Regular grid with shared corners. Cells bordering a skipped one drop a short skirt.
    public void Sheet(float[] level,int n,float step,float reach,Func<float,float,bool> skip)
    {
        int row=n+1;
        var used=new int[row*row];
        Array.Fill(used,-1);
        int Corner(int i,int j)
        {
            int at=j*row+i;
            if(used[at]>=0)return used[at];
            float dx=level[j*row+Math.Max(0,i-1)]-level[j*row+Math.Min(n,i+1)],dz=level[Math.Max(0,j-1)*row+i]-level[Math.Min(n,j+1)*row+i];
            var p=new Vector3(i*step-reach,level[at],j*step-reach);
            Vertex(p,new Vector3(dx,2*step,dz).Normalized(),new(p.X,p.Z),Colors.White,Grass);
            return used[at]=positions.Count-1;
        }
        bool Gone(int i,int j)=>i>=0&&j>=0&&i<n&&j<n&&skip(i*step-reach,j*step-reach);
        void Skirt(int a,int b)
        {
            int c=positions.Count;
            foreach(int k in new[]{a,b}){positions.Add(positions[k]+Vector3.Down*step);normals.Add(normals[k]);colors.Add(Colors.White);uv.Add(uv[k]);layers.Add(layers[k]);}
            indices.Add(a);indices.Add(b);indices.Add(c+1);indices.Add(a);indices.Add(c+1);indices.Add(c);
        }
        for(int j=0;j<n;j++)for(int i=0;i<n;i++)
        {
            if(Gone(i,j))continue;
            int a=Corner(i,j+1),b=Corner(i+1,j+1),c=Corner(i+1,j),d=Corner(i,j);
            indices.Add(a);indices.Add(c);indices.Add(b);
            indices.Add(a);indices.Add(d);indices.Add(c);
            if(Gone(i-1,j))Skirt(d,a);
            if(Gone(i+1,j))Skirt(b,c);
            if(Gone(i,j-1))Skirt(c,d);
            if(Gone(i,j+1))Skirt(a,b);
        }
    }

    public void Box(float x,float y,float z,float width,float height,float depth,Color tint,int layer=0)
    {
        var a=new Vector3(x-width/2,y,z+depth/2);
        var b=a+Vector3.Right*width;
        var c=b+Vector3.Forward*depth;
        var d=a+Vector3.Forward*depth;
        var h=Vector3.Up*height;
        int from=indices.Count;
        Face(a,b,b+h,a+h,tint,layer);
        Face(b,c,c+h,b+h,tint,layer);
        Face(c,d,d+h,c+h,tint,layer);
        Face(d,a,a+h,d+h,tint,layer);
        Face(a+h,b+h,c+h,d+h,tint,layer);
        // The underside of whatever starts below its own ground is never seen.
        if(y>-.3f)Face(d,c,b,a,tint,layer);
        float least=Min(width,Min(height,depth)),most=Max(width,Max(height,depth));
        if(width+height+depth-least-most<Slim)Thin(from);
    }
    private const float Slim=.062f;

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
        int from=indices.Count;
        for(int i=0;i<4;i++)
        {
            var next=axis.Cross(offset);
            Face(a+offset,a+next,b+next,b+offset,color);
            offset=next;
        }
        if(width<Slim)Thin(from);
    }

    // A small mesh of its own, such as a boat or a figure.
    public MeshInstance3D Finish(Node parent, Material material, string name)
    {
        var instance=new MeshInstance3D { Name=name, Mesh=Pick(indices).Upload(), MaterialOverride=material };
        parent.AddChild(instance);
        return instance;
    }

    // A whole city comes in square tiles, so that the renderer can leave out what neither the eye nor the sun sees.
    public static void Finish(Node parent, Material material, string name, IEnumerable<Part> parts)
    {
        MeshInstance3D? root=null;
        foreach(var part in parts)
        {
            var instance=new MeshInstance3D { Mesh=part.Upload(), MaterialOverride=material };
            // Rails and ropes are too thin for the shadow map.
            if(part.Fine)instance.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            if(root==null){root=instance;root.Name=name;parent.AddChild(root);}
            else root.AddChild(instance);
        }
    }

    public Part[] Tiles(float size)
    {
        var tiles=new Dictionary<(float,int,int,bool),List<int>>();
        int range=0;
        for(int i=0;i<indices.Count;i+=3)
        {
            var middle=(positions[indices[i]]+positions[indices[i+1]]+positions[indices[i+2]])/3;
            // Large tiles for the far country, small ones where the houses stand.
            float side=Max(Abs(middle.X),Abs(middle.Z))<96?size:size*5;
            while(range<fine.Count&&fine[range].To<=i)range++;
            var key=(side,(int)Floor(middle.X/side),(int)Floor(middle.Z/side),range<fine.Count&&fine[range].From<=i);
            if(!tiles.TryGetValue(key,out var tile))tiles[key]=tile=[];
            tile.Add(indices[i]);tile.Add(indices[i+1]);tile.Add(indices[i+2]);
        }
        return tiles.AsParallel().AsOrdered().Select(tile=>Pick(tile.Value) with{Fine=tile.Key.Item4}).ToArray();
    }

    // Only the corners in use, numbered in the order they are met, which also suits the vertex cache.
    public Part Whole()=>Pick(indices);
    private Part Pick(List<int> use)
    {
        var place=new Dictionary<int,int>(use.Count);
        var order=new List<int>(use.Count);
        var index=new int[use.Count];
        for(int i=0;i<use.Count;i++)
        {
            if(!place.TryGetValue(use[i],out int at)){place[use[i]]=at=order.Count;order.Add(use[i]);}
            index[i]=at;
        }
        T[] Take<T>(List<T> all){var some=new T[order.Count];for(int i=0;i<some.Length;i++)some[i]=all[order[i]];return some;}
        return new(Take(positions),Take(normals),Take(uv),Take(layers),Take(colors),index);
    }

    public sealed record Part(Vector3[] Positions,Vector3[] Normals,Vector2[] Uv,Vector2[] Layers,Color[] Colors,int[] Index,bool Fine=false)
    {
        public ArrayMesh Upload()
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex]=Positions;
            arrays[(int)Mesh.ArrayType.Normal]=Normals;
            arrays[(int)Mesh.ArrayType.TexUV]=Uv;
            arrays[(int)Mesh.ArrayType.TexUV2]=Layers;
            arrays[(int)Mesh.ArrayType.Color]=Colors;
            arrays[(int)Mesh.ArrayType.Index]=Index;
            var mesh=new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays,null,null,Mesh.ArrayFormat.FlagCompressAttributes);
            return mesh;
        }
    }
}
