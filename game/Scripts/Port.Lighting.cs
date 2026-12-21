using Godot;
using static System.MathF;
namespace Victoria;

internal sealed partial class Port
{
    private readonly List<(Vector3 origin,float radius)> pools=[];
    private void Lantern(Vector3 p,float size=1)
    {
        mesh.At(p);
        Color brass=new("99713a"),iron=new("352f29");
        mesh.Ring(new(0,-.12f,0),.109f,.083f,.27f*size,iron,8);
        mesh.Ring(new(0,.139f*size,0),.061f,.036f,1.13f*size,iron,8);
        mesh.Ring(new(0,1.268f*size,0),.051f,.143f,.084f*size,brass,6);
        mesh.Ring(new(0,1.352f*size,0),.112f,.137f,.268f*size,new("efbd76"),6,CityMesh.Lamp);
        for(int i=0;i<6;i++){
            var radial=new Vector3(Cos(i*PI/3),0,Sin(i*PI/3));
            mesh.Beam(radial*.115f+Vector3.Up*(1.351f*size),radial*.141f+Vector3.Up*(1.62f*size),.019f,iron);
        }
        mesh.Ring(new(0,1.62f*size,0),.185f,.027f,.145f*size,iron,6);
        mesh.Oval(new(0,1.786f*size,0),new(.033f,.052f,.033f),brass,7,4);
        pools.Add((p+Vector3.Up*1.46f*size,2.47f));
    }

    private void StreetLighting()
    {
        if(Lagoon){
            foreach(var (x,z) in new[]{(-3.8f,-4.4f),(4.2f,-4.3f),(7.45f,-3.27f),(10.87f,-9.94f),
                (-8f,18.89f),(4f,20.3f),(8.5f,20.31f),(26f,17.78f)})
                Lantern(Surface(x,z));
        }else if(Persian){
            foreach(int side in new[]{-1,1})
            foreach(float z in new[]{-9.3f,-4.4f,0,4.4f,9.3f})Lantern(Surface(side*1.69f,z),.93f);
        }else if(site==CitySite.Izmir){
            foreach(var (x,z) in new[]{(2.1f,5.1f),(2.7f,10.3f),(13.39f,8.5f),(12.4f,4.45f),(19.4f,.51f),
                (-4.26f,5.49f),(-7.4f,2.41f),(14.76f,.47f),(-12.43f,5.3f)})
                Lantern(Surface(x,z));
        }
    }

    // Project soft pools onto neighbouring masonry and roads in one filtered texture.
    public void LampMap(ShaderMaterial land,ShaderMaterial? water)
    {
        const int side=1024;
        byte[] data=new byte[side*side*2];
        foreach(var (p,radius) in pools){
            var center=new Vector2(p.X,p.Z)*8+Vector2.One*(side*.5f);
            int r=(int)Ceiling(radius*8);
            for(int j=Math.Max(0,(int)center.Y-r);j<=Math.Min(side-1,(int)center.Y+r);j++)
            for(int i=Math.Max(0,(int)center.X-r);i<=Math.Min(side-1,(int)center.X+r);i++){
                float dx=i+.5f-center.X,dy=j+.5f-center.Y;
                float d=(dx*dx+dy*dy)/(r*r);
                if(d>=1)continue;
                byte strength=(byte)(255*(1-d)*(1-d)/(1+2*d));
                int idx=(j*side+i)*2;
                if(strength<=data[idx])continue;
                data[idx]=strength;
                data[idx+1]=(byte)Mathf.Clamp(p.Y*25.5f,0,255);
            }
        }
        using var image=Image.CreateFromData(side,side,false,Image.Format.Rg8,data);
        image.GenerateMipmaps();
        var tex=ImageTexture.CreateFromImage(image);
        land.SetShaderParameter("lamp_map",tex);
        water?.SetShaderParameter("lamp_map",tex);
    }
}
