using Godot;
using static System.MathF;
namespace Victoria;

internal enum BoatKind { Lateen, Fluyt, Pinnace, Lighter, Dhow, Gondola, Nau, Galleon, Capitana }

internal sealed partial class Port
{
    // Sections run from bow to stern. Each boat has its own beam, sheer and rig.
    public static Node3D MakeBoat(Node parent,Material material,BoatKind kind)
    {
        if(kind==BoatKind.Lateen)return Vessel(parent,material);
        if(kind is BoatKind.Fluyt or BoatKind.Pinnace)return Merchantman(parent,kind);
        if(kind==BoatKind.Nau)return IndiaShip(parent,material);
        if(kind is BoatKind.Galleon or BoatKind.Capitana)return IndiaShip(parent,material,true,kind==BoatKind.Galleon);
        bool cargo=kind==BoatKind.Fluyt, dhow=kind==BoatKind.Dhow, narrow=kind==BoatKind.Gondola;
        float length=cargo?4.1f:dhow?3.36f:narrow?2.32f:2.12f;
        float width=cargo?1.29f:dhow?.95f:narrow?.38f:.79f;
        float deck=cargo?1.05f:dhow?.76f:narrow?.29f:.41f;
        var m=new CityMesh();
        Color hull=narrow?new("26211e"):cargo?new("5a4130"):new("71543c");
        Color trim=cargo?new("9a7c50"):new("937a5a");
        Vector3 Rail(float u,int side,float v)
        {
            float beam=Pow(Max(0,1-u*u),cargo?.47f:.71f);
            if(dhow && u>0)beam=Max(beam,.54f);
            float rise=Pow(Abs(u),3)*(cargo && u>0?.72f:narrow?.51f:.38f);
            return new(side*width*beam*(.56f+.44f*v),-.17f+(deck+rise+.17f)*v,length*u);
        }
        for(int k=0;k<20;k++)
        {
            float a=k*.1f-1,b=(k+1)*.1f-1;
            foreach(int sign in new[]{-1,1})
            {
                for(int j=0;j<3;j++)
                {
                    float lo=j/3f,hi=(j+1)/3f;
                    m.Face(Rail(a,sign,lo),Rail(b,sign,lo),Rail(b,sign,hi),Rail(a,sign,hi),j==2?hull:Dark);
                }
                m.Beam(Rail(a,sign,1),Rail(b,sign,1),.073f,trim);
                if(cargo)m.Beam(Rail(a,sign,.74f),Rail(b,sign,.74f),.048f,trim);
            }
            var down=Vector3.Down*.12f;
            m.Face(Rail(a,-1,1)+down,Rail(a,1,1)+down,Rail(b,1,1)+down,Rail(b,-1,1)+down,hull);
        }
        void Cloth(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color fabric)
        {
            Vector3 Point(float u,float v)=>a.Lerp(b,u).Lerp(d.Lerp(c,u),v)+
                new Vector3(dhow?-.38f:0,.035f,-.34f)*Sin(PI*v)*(.68f+.32f*Sin(PI*u));
            for(int i=0;i<8;i++)
            for(int j=0;j<4;j++)
            {
                float u=j/4f,v=i/8f;
                var tint=j%2==0?fabric:fabric.Darkened(.06f);
                if(dhow && i==0)
                    m.Face(a,Point(u+.25f,.125f),Point(u,.125f),Point(u,.125f),tint,CityMesh.Cloth);
                else m.Face(Point(u,v),Point(u+.25f,v),Point(u+.25f,v+.125f),Point(u,v+.125f),tint,CityMesh.Cloth);
            }
        }
        if(cargo || dhow)
        {
            if(dhow)m.Face(Rail(1,-1,0),Rail(1,1,0),Rail(1,1,1),Rail(1,-1,1),hull);
            m.Box(0,deck-.1f,length*.52f,width*1.35f,.82f,length*.41f,hull);
            m.Box(0,deck+.71f,length*.52f,width*1.45f,.12f,length*.44f,trim);
            m.Beam(new(0,deck,-length*.68f),new(0,deck+.97f,-length*1.31f),.089f,Wood);
            for(int i=0;i<2;i++)
            {
                float z=(i==0?-.35f:.31f)*length,top=(cargo?7.32f:5.84f)-i*.83f;
                var mast=new Vector3(0,top,z);
                m.Beam(new(0,deck-.12f,z),mast,.115f,Dark);
                foreach(int sign in new[]{-1,1})
                    m.Beam(mast, Rail(z/length,sign,1),.021f,Dark);
                if(cargo)
                {
                    for(int j=0;j<2;j++)
                    {
                        float size=j==0?1.98f:1.43f;
                        Vector3 arm=new(size,0,size*.33f);
                        Vector3 axis=mast-Vector3.Up*(j==0?2.3f:.39f);
                        m.Beam(axis-arm*1.13f,axis+arm*1.13f,.078f,Wood);
                        var hem=axis-Vector3.Up*(j==0?2.43f:1.74f);
                        Cloth(axis-arm,axis+arm,hem+arm*.89f,hem-arm*.89f,new("e8d8b4"));
                    }
                }
                else
                {
                    Vector3 a=mast+new Vector3(.13f,.35f,1.64f);
                    Vector3 b=new(-.2f,1.45f,z-2.27f);
                    m.Beam(a,b,.081f,Wood);
                    Cloth(a,a,b,new(.05f,1.48f,z+1.52f),i==0?new("e2d6ba"):new("c9ae85"));
                }
                m.Face(mast,mast-Vector3.Up*.41f,mast+Vector3.Back*1.12f,mast+Vector3.Back*1.12f,new("8a4032"));
            }
            for(int j=-1;j<=1;j++)m.Box(j*.39f,deck+.23f,length*.73f,.21f,.28f,.08f,Dark);
            for(int j=0;j<3;j++)
            {
                float z=j*.53f-.57f;
                m.Box(0,deck-.08f,z,.85f,.37f,.48f,Wood);
                m.Box(0,deck+.25f,z,.89f,.06f,.52f,trim);
            }
        }
        else
        {
            for(int k=-2;k<=2;k++)
                m.Box(0,deck,k*.49f,width*1.58f,.063f,.16f,trim);
            if(narrow)
            {
                m.Box(0,deck+.06f,.11f,.57f,.46f,.94f,Dark);
                m.Beam(new(.09f,.86f,1.17f),new(1.57f,.014f,1.59f),.06f,Wood);
                m.Beam(new(0,.48f,-length),new(0,1.06f,-length-.14f),.083f,Stone);
            }
            else
                for(int k=-1;k<=1;k++)
                {
                    m.Box(0,deck+.04f,k*.7f,1,.55f,.61f,Wood);
                    m.Box(0,deck+.17f,k*.7f,1.04f,.044f,.64f,trim);
                }
        }
        return m.Finish(parent,material,kind.ToString());
    }

    // No two ships were tarred and rigged alike.
    private static int launched;
    private static readonly Color[] Tar=[new("fff6ea"),new("c9a37c"),new("e2c9a4"),new("a98f7c"),new("ffe2b8"),new("d8b48c")];
    private static readonly Color[] Canvas=[new("fff3dc"),new("f0d2a0"),new("ffffff"),new("d9a878"),new("e9dcc0")];

    // Scanned-quality models of seventeenth century ships, with occlusion baked into the vertex colours.
    private static Node3D Merchantman(Node parent,BoatKind kind)
    {
        int turn=launched++;var ship=new Node3D{Name=kind.ToString()};
        var model=GD.Load<PackedScene>($"res://Art/City/{(kind==BoatKind.Fluyt?"dutch_ship_large_01":"ship_pinnace")}.glb").Instantiate<Node3D>();
        // Both bows point along -z once the pinnace is turned round.
        if(kind==BoatKind.Pinnace)model.Rotation=new(0,PI,0);
        foreach(var part in model.FindChildren("*","MeshInstance3D",true,false).Cast<MeshInstance3D>())
            if(part.Mesh.SurfaceGetMaterial(0) is StandardMaterial3D shared)
            {
                var skin=(StandardMaterial3D)shared.Duplicate();part.MaterialOverride=skin;
                skin.VertexColorUseAsAlbedo=true;
                skin.VertexColorIsSrgb=false;
                skin.CullMode=BaseMaterial3D.CullModeEnum.Disabled;
                skin.AlbedoColor=((string)part.Name).Contains("sails")?Canvas[turn*3%Canvas.Length]:Tar[turn*5%Tar.Length];
            }
        ship.AddChild(model);
        parent.AddChild(ship);
        return ship;
    }

    public static Vector4 WaterContact(Node3D ship, BoatKind kind)
    {
        float size=kind switch {BoatKind.Nau or BoatKind.Galleon or BoatKind.Capitana=>3.9f,BoatKind.Fluyt or BoatKind.Pinnace=>4.1f,BoatKind.Dhow=>3.36f,BoatKind.Lateen=>2.66f,_=>2.12f};
        return new(ship.Position.X,ship.Position.Z,ship.Rotation.Y,size*ship.Scale.X);
    }
}
