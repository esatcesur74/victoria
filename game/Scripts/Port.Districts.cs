using Godot;
using static System.MathF;
using static Victoria.CityMesh;

namespace Victoria;

internal sealed partial class Port
{
    // Tints for old clay, smoke-darkened tiles and lighter limewashed roofs.
    private static readonly Color[] RoofPalette=[
        new("fec0a3"),new("c07b66"),new("9799a4"),new("cca28f"),
        new("fbceb3"),new("afb5b5"),new("e88c6d"),new("cfb6af")
    ];

    private void Cupola(float x,float y,float z,float radius,Color metal)
    {
        mesh.Ring(new(x,y,z),radius,radius,.22f,Stone,16,Masonry);
        for(int k=0;k<6;k++)
        {
            float a=k*PI/12,b=(k+1)*PI/12;
            mesh.Ring(new(x,y+.22f+radius*.86f*Sin(a),z),radius*Cos(a),radius*Cos(b),
                radius*.86f*(Sin(b)-Sin(a)),metal,16,Lead);
        }
        mesh.Ring(new(x,y+.22f+.84f*radius,z),.067f,.007f,.18f,Stone,8);
    }

    private void CoveredBazaar()
    {
        mesh.At(Ground(7,4.47f),-.045f);
        mesh.Box(0,-.45f,0,7.9f,2.21f,3.08f,Stone,Masonry);
        mesh.Box(0,1.71f,0,8.12f,.17f,3.3f,new("898c88"));
        for(int i=-2;i<=2;i++)
        for(int j=-1;j<=1;j+=2)
        {
            float x=i*1.54f;
            Cupola(x,1.87f,.77f*j,.75f,new("70888c"));
            mesh.Box(x,.07f,j*1.54f,1.17f,1.25f,.04f,Dark);
            mesh.Box(x,.43f,j*1.57f,.83f,.57f,.035f,Wood,Lamp);
            mesh.Box(x,.07f,j*1.72f,1.22f,.42f,.36f,Wood);
            mesh.Box(x-.68f,-.15f,j*2.04f,.13f,1.52f,.13f,White,Masonry);
            mesh.Box(x+.68f,-.15f,j*2.04f,.13f,1.52f,.13f,White,Masonry);
            float outer=j*2.22f;
            mesh.Face(new(x-.77f,1.29f,outer),new(x+.77f,1.29f,outer),
                new(x+.77f,1.64f,j*1.51f),new(x-.77f,1.64f,j*1.51f),Stone,Tile);
        }
    }

    private void Bathhouse()
    {
        mesh.At(Ground(-3.61f,-.53f),-.09f);
        mesh.Box(0,-.35f,0,5.7f,1.97f,3.25f,White,Masonry);
        mesh.Box(0,1.56f,0,5.82f,.18f,3.38f,new("8b887c"));
        for(int j=-3;j<4;j++)
        {
            mesh.Box(j*.76f,.45f,-1.625f,.28f,.68f,.056f,Dark);
            mesh.Box(j*.76f,.55f,-1.67f,.16f,.52f,.033f,Wood,Lamp);
        }
        Cupola(-1.23f,1.73f,0,1.52f,new("768992"));
        for(int i=0;i<2;i++)
        foreach(int side in new[]{-1,1})
            Cupola(.93f+1.27f*i,1.73f,side*.76f,.65f,new("879da0"));
        for(int i=-3;i<=3;i++)
        {
            mesh.Box(i*.76f,.87f,1.63f,.28f,.42f,.054f,Dark);
            mesh.Box(i*.76f,.95f,1.68f,.17f,.24f,.034f,Wood,Lamp);
        }
        mesh.Box(-1.22f,0,1.67f,.76f,1.19f,.17f,Dark);
        mesh.Box(-1.22f,1.17f,1.82f,1.09f,.12f,.59f,Wood);
        mesh.Box(2.52f,1.57f,-1.36f,.32f,1.72f,.31f,Stone,Masonry);
        mesh.Box(2.52f,3.27f,-1.36f,.38f,.1f,.38f,Dark);
    }

    // A street of shallow shops, with a continuous colonnade and party walls.
    private void Shops(float x,float z,float angle,int count,float size)
    {
        var along=Vector3.Right.Rotated(Vector3.Up,angle);
        for(int k=0;k<count;k++)
        {
            var p=new Vector3(x,0,z)+along*(k*size);
            var origin=Ground(p.X,p.Z);
            mesh.At(origin,angle);
            float height=R(1.07f,1.5f);
            var col=Tints[random.Next(Tints.Length)];
            mesh.Box(0,-.36f,0,size,height+.36f,1.17f,col,Plaster);
            mesh.Box(0,.03f,.59f,size*.79f,.81f,.09f,Dark);
            mesh.Box(0,.21f,.65f,size*.59f,.48f,.04f,Wood,k%3==0?Lamp:0);
            mesh.Box(0,.07f,.77f,size*.7f,.26f,.33f,Wood);
            mesh.Box(size*.45f,-.13f,1.03f,.081f,1.14f,.09f,Wood);
            mesh.Box(0,.95f,1.05f,size,.083f,.13f,Dark);
            mesh.Face(new(-size/2,.99f,1.18f),new(size/2,.99f,1.18f),
                new(size/2,1.19f,.51f),new(-size/2,1.19f,.51f),col,Tile);
            Roof(size+.03f,1.39f,height);
        }
    }

    private void MerchantCourt()
    {
        mesh.At(Ground(19.54f,5.73f),.028f);
        mesh.Box(0,-.56f,0,7.3f,.66f,3.04f,Stone,Masonry);
        for(int k=-3;k<=3;k++)
        {
            mesh.Box(k,.10f,-.92f,1.03f,1.63f,1.04f,Stone,Masonry);
            mesh.Box(k,.27f,-.38f,.56f,.84f,.07f,Dark);
            mesh.Box(k,.89f,-.29f,.31f,.21f,.09f,Wood,Lamp);
            mesh.Box(k,.16f,1.29f,.13f,1.11f,.13f,White,Plaster);
            mesh.Box(k,1.24f,1.29f,1.02f,.15f,.23f,Stone,Masonry);
        }
        foreach(int side in new[]{-1,1})
        {
            mesh.Box(3.07f*side,.1f,0,1.12f,1.74f,2.78f,White,Plaster);
            mesh.Box(3.07f*side,.43f,1.4f,.52f,.81f,.07f,Dark);
            mesh.Box(3.07f*side,1.66f,0,1.29f,.2f,3,Wood);
            for(int j=-1;j<=1;j++)Cupola(3.07f*side,1.83f,j*.95f,.48f,new("799597"));
        }
        mesh.Face(new(-2.52f,1.35f,1.58f),new(2.52f,1.35f,1.58f),
            new(2.52f,1.60f,.86f),new(-2.52f,1.60f,.86f),Stone,Tile);
        mesh.Box(0,1.63f,-.87f,5.1f,.16f,1.37f,Dark);
        for(int k=-1;k<=1;k++)Cupola(k*1.54f,1.77f,-.87f,.72f,new("74868f"));
        Tree(20.4f,6,.6f);
    }

    private void Districts(ShaderMaterial surface)
    {
        Bathhouse();
        MerchantCourt();
        var sites=new List<Rect2>();
        foreach(var p in Plots)sites.Add(new Rect2(p-Vector2.One*1.56f,Vector2.One*3.12f));
        sites.Add(new(-6.65f,-2.43f,6.1f,3.91f));
        sites.Add(new(14,-6.67f,8.4f,8.42f));
        sites.Add(new(-9.4f,2.27f,34.76f,12.5f));

        bool Free(Vector2 p,Vector2 half)
        {
            var region=new Rect2(p-half,half*2);
            return p.Y+half.Y<Shore(p.X)-1.27f
                && Abs(p.X-Stream(p.Y))>half.X+.85f
                && !sites.Any(site=>region.Intersects(site));
        }

        // A few shared gardens break up the roofline. Use the same centres for the
        // ground material and for the protected gaps in the residential blocks.
        Vector2[] gardens = [
            new(-7.42f,-4.8f), new(-1.81f,-7.3f), new(3.88f,-4.4f), new(9.71f,-1.7f),
            new(-23.8f,.55f), new(-18.3f,-1.4f), new(24.5f,-.45f), new(29.6f,-4.34f)
        ];
        surface.SetShaderParameter("gardens", gardens);
        foreach (var p in gardens)
        {
            sites.Add(new(p-Vector2.One*1.21f,Vector2.One*2.42f));
            foreach (var offset in new Vector2[]{ new(-.52f,-.3f), new(.54f,.51f), new(.49f,-.67f) })
            {
                var tree=p+offset;
                if (!NearRoad(tree,.82f) && Plots.All(t=>t.DistanceTo(tree)>1.85f))
                    Tree(tree.X,tree.Y,offset.X<0 ? 1.13f : R(.56f,.89f));
            }
        }

        void Block(float x,float z,float length,float depth,float yaw,bool tall,bool reverse=false)
        {
            Vector2 axis=Vector2.Right.Rotated(-yaw);
            float offset=0;
            while(length-offset>1.08f)
            {
                float step=Min(length-offset,R(1.95f,2.62f));
                if(length-offset-step<1.06f)step=length-offset;
                var point=new Vector2(x,z)+axis*(offset+step*.5f)+axis.Orthogonal()*R(-.22f,.22f);
                offset+=step;
                float d=depth*R(.91f,1.04f);
                var half=(axis.Abs()*step+axis.Orthogonal().Abs()*d)*.47f;
                if(!Free(point,half) || NearRoad(point,1.14f))continue;
                sites.Add(new(point-half,half*2));
                House(point.X,point.Y,yaw+(reverse?PI:0)+R(-.085f,.085f),
                    Min(2.04f,step-.42f),d*.94f,tall?R()<.69f:R()<.26f);
            }
        }

        // The central quarter faces the hammam and the main market street.
        Block(-10.5f,-.42f,3.7f,2.08f,0,true);
        Block(-10.6f,-3.11f,9.7f,1.79f,.08f,true,true);
        Block(-10.72f,-5.49f,10.42f,1.82f,.08f,true);
        Block(-10.44f,-8.2f,11.8f,1.92f,.02f,false,true);
        Block(2.3f,-.32f,9.05f,2.06f,-.03f,true);
        Block(2.8f,-2.96f,8.6f,1.9f,.02f,true,true);
        Block(3.23f,-5.28f,8.22f,1.84f,.02f,true);
        Block(3.62f,-7.85f,7.65f,2.02f,.04f,true,true);
        Block(-12.81f,5.41f,7.38f,1.89f,PI/2-.08f,true);
        Block(-9.3f,-2.03f,6.35f,1.7f,PI/2-.06f,true);

        // Smaller outlying quarters leave fields open between the town and the ridge.
        Block(-25.5f,-3.23f,8.32f,1.56f,-.17f,false);
        Block(-25.94f,-.85f,8.45f,1.72f,-.17f,true,true);
        Block(-24.68f,1.83f,7.76f,1.64f,-.17f,true);
        Block(-23.74f,4.07f,6.41f,1.48f,-.17f,false);
        Block(23.45f,-6.49f,6.15f,1.89f,-.11f,false);
        Block(23.23f,-3.91f,8.04f,1.91f,-.11f,true,true);
        Block(23.14f,-1.34f,8.66f,1.96f,-.11f,true);
        Block(23.22f,1.27f,6.43f,1.74f,-.11f,false);
        Block(26.43f,10.55f,5.9f,1.92f,.07f,false);
        Block(28.13f,7.96f,5.07f,1.91f,.07f,true,true);
        Block(-9.64f,-13.42f,10.11f,1.38f,-.01f,false);


        Shops(-14.84f,-7.81f,-.04f,5,1.11f);
        Shops(-9.85f,-11.64f,.015f,9,1.05f);
        Shops(4.36f,-11.72f,-.018f,6,1.16f);
        Shops(15.16f,-8.21f,.015f,7,1.13f);
        Shops(13.85f,4.18f,-PI/2,3,1.04f);
        Shops(29.83f,5.9f,PI+.07f,6,1.11f);
        Shops(.27f,-4.86f,PI/2,4,1.12f);
        Shops(-26.7f,7.09f,-.04f,6,1.08f);

        // The outer ring follows the road to the castle, then gives way to gardens.
        Block(-15.6f,-12.24f,4.8f,1.37f,.08f,true);
        Block(13.67f,-12.1f,7.4f,1.53f,-.13f,true);
        Block(21.27f,-11.6f,8.1f,1.36f,-.05f,false);
        Block(2.1f,-14.12f,8f,1.21f,0,false);
        Block(-27.56f,2.9f,5.3f,1.47f,PI/2-.15f,true);
        Block(32.12f,-6.21f,6.1f,1.34f,-PI/2,false,true);
        // Roadside hamlets beyond the market and the stream, clear of the fields.
        Block(-40.1f,-1.16f,7.85f,1.69f,.08f,false);
        Block(-37.6f,3.84f,6.46f,1.82f,.24f,false);
        Block(-34.7f,8.06f,5.1f,1.67f,.16f,false,true);
        Block(34.43f,-6.62f,6.62f,1.67f,-.24f,false);
        Block(36.51f,5.83f,7.63f,1.7f,.19f,false,true);
        for(int j=0;j<380;j++)
        {
            var p=new Vector2(R(-28,34),R(-13,12));
            if(!Free(p,Vector2.One*.35f)||NearRoad(p,1.16f))continue;
            sites.Add(new(p-Vector2.One*.46f,Vector2.One*.92f));
            Tree(p.X,p.Y,R(.52f,1.04f));
        }
    }

    private void CourtyardWalls()
    {
        void Wall(float x,float z,float length,float yaw)
        {
            mesh.At(Ground(x,z),yaw);
            mesh.Box(0,-.22f,0,length,.79f,.14f,Stone,Masonry);
            mesh.Box(0,.55f,0,length+.06f,.078f,.22f,Wood,Tile);
            for(float u=-length*.5f;u<=length*.5f;u+=1.45f)
                mesh.Box(u,-.21f,0,.19f,.92f,.22f,Stone,Masonry);
        }
        Wall(16.1f,.97f,3.45f,-.03f);
        Wall(21.35f,.97f,2.83f,-.03f);
        Wall(14.49f,-2.58f,7.01f,PI/2);
        Wall(21.91f,-2.4f,6.64f,PI/2);
        Wall(18.12f,-6.44f,7.19f,0);
        Wall(-3.48f,8.11f,3.15f,0);
        Wall(-20.57f,-5.1f,4.6f,.16f);
        Wall(-6.5f,-14.46f,6.32f,.05f);
        Wall(8.7f,-15.26f,4.82f,.04f);
        // Shade the two ends of the market and the narrow lane behind the quay.
        Tree(2.56f,4.08f,.9f);
        Tree(11.55f,4.86f,.76f);
        Tree(24.85f,8.67f,.93f);
        Tree(-8.91f,3.23f,.92f);
        foreach(var (x,z) in new[]{(15f,-5.8f),(21.18f,-4.91f),(15f,.27f),(21f,.15f),(-8.92f,7.24f),(-2.38f,7.53f),(12.17f,7.25f)})
            Tree(x,z,R(.64f,.97f));
    }

    private void Groves()
    {
        var clusters=new Vector2[]{
            new(-45,-16),new(-59,5),new(-33,15),new(-34,-41),new(-22,-48),
            new(2,-43),new(40,-33),new(54,-15),new(45,18),new(31,22),
            new(72,13),new(-74,-29),new(63,-51),new(-8,-71),new(-65,-65)
        };
        foreach(var center in clusters)
        {
            var axis=Vector2.Right.Rotated(R(0,PI));
            for(int i=0;i<109;i++)
            {
                var p=center+axis*(R(-8,8)+R(-6,6))+axis.Orthogonal()*(R(-4,4)+R(-3,3));
                if(p.Y>Shore(p.X)-.91f || Abs(p.X)<34 && p.Y>-37 && p.Y<14 ||
                   Abs(p.X-27)<10 && Abs(p.Y+28)<7 || NearRoad(p,1.68f))continue;
                Tree(p.X,p.Y,R(.46f,.98f));
            }
        }
        foreach(var (x,z) in new[]{(-31,-8),(-21,-7),(28,-19),(17,-17),(31,14),(-41,1),(-36,11),(38,-4),(9,-30)})
        {
            for(int i=0;i<26;i++)
            {
                var p=new Vector2(x+R(-3,3),z+R(-2.18f,2.18f));
                if(!NearRoad(p,.83f) && p.Y<Shore(p.X)-.9f && Plots.All(t=>t.DistanceTo(p)>1.8f))
                    Tree(p.X,p.Y,R(.37f,.73f));
            }
        }
        // Cypress rows mark the edges of the orchards.
        for(int j=0;j<20;j++)
        {
            float x=R(-9,12),z=R(-31,-27);
            if(!NearRoad(new(x,z),1.32f))Tree(x,z,R(.38f,.67f));
        }
        for(int j=0;j<310;j++)
        {
            var p=new Vector2(R(-86,86),R(-71,22));
            if(p.Y>Shore(p.X)-1.7f || Abs(p.X)<38 && p.Y>-36 || NearRoad(p,1.32f))continue;
            Tree(p.X,p.Y,R(.46f,.8f));
        }
    }
}
