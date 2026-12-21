using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

internal sealed partial class Port
{
    // A wellhead, a bookseller and two groups of neighbours occupy the sheltered square.
    private void Piazza()
    {
        Vector3 well=Surface(5.7f,-5.67f);
        mesh.At(well);
        var marble=new Color("ccba99");
        mesh.Ring(new(0,-.08f,0),.964f,.964f,.154f,marble,12);
        mesh.Ring(new(0,.074f,0),.87f,0,.006f,marble,12);
        mesh.Ring(new(0,.079f,0),.574f,.433f,.21f,Stone,12);
        mesh.Ring(new(0,.29f,0),.434f,.512f,.389f,marble,12);
        mesh.Ring(new(0,.68f,0),.595f,.595f,.102f,Stone,16);
        for(int k=0;k<16;k++){
            Vector3 Lip(int j,float r,float y)=>new(Cos(j*PI/8)*r,y,Sin(j*PI/8)*r);
            mesh.Face(Lip(k,.59f,.78f),Lip(k+1,.59f,.78f),Lip(k+1,.361f,.78f),Lip(k,.361f,.78f),Stone);
            mesh.Face(Lip(k,.361f,.78f),Lip(k+1,.361f,.78f),Lip(k+1,.361f,.34f),Lip(k,.361f,.34f),Dark);
            var a=new Vector3(.49f*Cos(k*PI/16),.78f+1.1f*Sin(k*PI/16),0);
            var b=new Vector3(.49f*Cos((k+1)*PI/16),.78f+1.1f*Sin((k+1)*PI/16),0);
            mesh.Beam(a,b,.04f,Dark);
        }
        mesh.Ring(new(0,.36f,0),.365f,0,.001f,new("29383c"),16);
        mesh.Beam(new(0,1.88f,0),new(0,.98f,0),.017f,Wood);
        mesh.Ring(new(0,.915f,0),.074f,.103f,.184f,Wood,10);
        mesh.Ring(new(0,1.077f,0),.111f,.111f,.024f,Dark,10);
        foreach(float x in new[]{-2.2f,1.7f,7.23f}){
            float z=Grand(x)-4.51f;
            mesh.At(Surface(x,z),-.49f*Cos(x*.104f));
            for(int i=-1;i<=1;i+=2)mesh.Box(i*.62f,-.1f,0,.097f,.37f,.288f,Dark);
            for(int i=0;i<3;i++)mesh.Box(0,.254f,i*.113f-.113f,1.53f,.053f,.104f,Wood);
            mesh.Box(.92f,.018f,-.07f,.28f,.275f,.303f,new("a26241"));
            foreach(int s in new[]{-1,1})mesh.Oval(new(.92f+s*.075f,.377f,-.07f),new(.161f,.171f,.152f),new("566935"));
        }
        mesh.At(Surface(10.83f,-7.08f),-.98f);
        mesh.Box(0,.4f,0,1.49f,.071f,.659f,Wood);
        for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2)
            mesh.Box(.58f*a,-.05f,.252f*b,.064f,.46f,.064f,Wood);
        for(int j=0;j<6;j++)
            for(int k=0;k<2+(j%3);k++){
                float x=j*.212f-.546f;
                mesh.Box(x,.47f+k*.052f,.036f,.179f,.045f,.253f,new("dbca9d"));
                mesh.Box(x,.513f+k*.052f,.036f,.194f,.011f,.268f,k%2==0?new("7b4026"):new("354c48"));
            }
        int n=0;
        foreach(var (x,z,count) in new[]{(-1.6f,-4.54f,3),(2.51f,-3.87f,4),(6.75f,-6.68f,2),
            (10.26f,-6.53f,3),(5.37f,-2.36f,3),(7.09f,-10.49f,4)}){
            for(int i=0;i<count;i++){
                float angle=Tau*i/count+n*.034f;
                mesh.At(Surface(x+.343f*Sin(angle),z+.343f*Cos(angle)),angle+PI);
                Townsfolk.Body(mesh,n++,true);
            }
        }
        lanes.Add((Surface(-3,-5.61f),Surface(4.1f,-5.61f),false));
        lanes.Add((Surface(3.82f,-9.64f),Surface(3.82f,-2.91f),false));
    }

    private void LagoonSanctuary()
    {
        // Three recessed apses, each with its own archivolts and radial stone joints.
        mesh.At(Surface(0,-9));
        Color ivory=new("eadabc"),rose=new("b17a65"),verdigris=new("608582"),gilt=new("ba8943");
        mesh.Box(0,-.47f,0,7.42f,3.81f,4.58f,new("c9ac8e"),Masonry);
        mesh.Box(0,3.28f,0,7.65f,.22f,4.82f,ivory);
        mesh.Box(0,3.48f,0,7.48f,.11f,4.64f,rose);
        mesh.Ring(new(0,3.55f,0),2.18f,2.08f,.83f,rose,44,Masonry);
        for(int i=0;i<18;i++){
            float t=i*Tau/18;
            mesh.At(Surface(0,-9),t);
            Window(0,3.63f,2.106f,.241f,.406f,false,true);
            mesh.Box(.316f,3.56f,2.085f,.072f,.78f,.12f,ivory);
        }
        mesh.At(Surface(0,-9));
        Cupola(0,4.32f,0,2.13f,verdigris);
        mesh.Ring(new(0,6.3f,0),.214f,.161f,.38f,ivory,12);
        mesh.Dome(new(0,6.68f,0),.21f,.24f,gilt);
        mesh.Beam(new(0,6.86f,0),new(0,7.38f,0),.046f,gilt);
        mesh.Beam(new(-.146f,7.2f,0),new(.146f,7.2f,0),.043f,gilt);
        foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})
            Cupola(2.77f*a,3.58f,1.46f*b,1.02f,new("829790"));

        // Deep front loggia. The light passes through the open spans between columns.
        for(int bay=-2;bay<=2;bay++){
            float x=1.48f*bay;
            float spring=bay==0?1.66f:1.29f;
            Portal(x,.045f,2.322f,.565f,spring-.21f);
            for(int course=0;course<3;course++){
                float back=3.015f+course*.066f;
                for(int k=0;k<18;k++){
                    Vector3 V(int n,float radius,float depth)=>new(x+radius*Cos(n*PI/18),
                        spring+radius*Sin(n*PI/18),depth);
                    float r=.555f+course*.066f;
                    var a=V(k,r,back);var b=V(k+1,r,back);
                    mesh.Face(a,V(k,r+.069f,back),V(k+1,r+.069f,back),b,
                        course==1?rose:k%2==0?ivory:Stone);
                    mesh.Face(a,b,V(k+1,r,course==0?2.32f:back-.068f),V(k,r,course==0?2.32f:back-.068f),Stone,Masonry);
                }
            }
            for(int s=-1;s<=1;s+=2){
                var p=new Vector3(x+.614f*s,0,3.034f);
                mesh.Ring(p,.104f,.092f,spring,ivory,14);
                mesh.Box(p.X,.02f,p.Z,.24f,.17f,.267f,Stone);
                mesh.Ring(p+Vector3.Up*(spring-.17f),.089f,.14f,.13f,gilt,12);
                mesh.Box(p.X,spring-.06f,p.Z,.27f,.074f,.291f,ivory);
            }
            if(bay!=0)Window(x,2.45f,2.307f,.36f,.469f,true,true);
            mesh.Box(x,.0f,2.783f,1.481f,.053f,1.21f,ivory);
            mesh.Box(x,-.11f,3.47f,1.482f,.117f,.24f,Stone);
        }
        mesh.Box(0,2.285f,2.799f,7.68f,.12f,.93f,rose);
        mesh.Box(0,2.427f,2.765f,7.68f,.083f,.957f,ivory);
        for(int i=-21;i<=21;i++){
            mesh.Ring(new(i*.176f,2.51f,3.154f),.044f,.029f,.262f,ivory,8);
            if(i%7==0)mesh.Oval(new(i*.176f,2.85f,3.154f),Vector3.One*.066f,gilt);
        }
        mesh.Box(0,2.75f,3.154f,7.59f,.051f,.1f,ivory);
        // Tracery and coloured panes in the roundel above the porch.
        var hub=new Vector3(0,3.19f,2.411f);
        Vector3 Petal(int j,float radius)=>hub+new Vector3(Cos(Tau*j/48),Sin(Tau*j/48),0)*radius;
        for(int k=0;k<48;k++){
            mesh.Face(hub,Petal(k,.55f),Petal(k+1,.55f),Petal(k+1,.55f),k/4%2==0?new("335661"):new("8c4337"));
            mesh.Face(Petal(k,.55f),Petal(k,.638f),Petal(k+1,.638f),Petal(k+1,.55f),ivory);
            if(k%4==0)mesh.Beam(hub,Petal(k,.55f),.034f,gilt);
        }
        for(int k=0;k<24;k++){
            float a=k*PI/24,b=(k+1)*PI/24;
            Vector3 Rim(float t,float r)=>new(Cos(t)*r,3.19f+Sin(t)*r,2.35f);
            mesh.Face(new(0,3.19f,2.35f),Rim(a,.826f),Rim(b,.826f),Rim(b,.826f),rose);
            mesh.Beam(Rim(a,.84f),Rim(b,.84f),.089f,ivory);
        }
    }

    private void Landing(float width,float length)
    {
        // Through-bolted piles and diagonal bracing, terminating just inside the outer plank.
        float end=length-.235f;
        foreach(int s in new[]{-1,1}){
            float x=s*width*.383f;
            mesh.Box(x,-.27f,end*.5f,.118f,.13f,end+.12f,Wood,29);
            mesh.Ring(new(x,-1.26f,end),.125f,.103f,1.61f,Wood,12,29);
            mesh.Ring(new(x,.35f,end),.106f,0,.008f,Wood,12);
            for(int k=0;k<3;k++)mesh.Ring(new(x,.177f+.032f*k,end),.118f,.118f,.028f,new("c69f67"),12);
            mesh.Beam(new(x,-.82f,end),new(-x,-.18f,end),.081f,Dark);
            mesh.Beam(new(x,-.78f,end),new(x,-.162f,end-.88f),.087f,Wood);
            for(int i=0;i<6;i++){
                float v=end-.315f*i;
                mesh.Beam(new(x,-.26f,v),new(x,-.71f,v+.38f),.055f,Wood);
            }
        }
        if(width>1.34f)
        {
            foreach(int s in new[]{-1,1})
                mesh.Beam(new(.21f*s,-.873f,end+.219f),new(.21f*s,.23f,end+.219f),.041f,Wood);
            for(int j=0;j<6;j++)
                mesh.Beam(new(-.218f,.133f-j*.16f,end+.219f),new(.218f,.133f-j*.16f,end+.219f),.038f,Wood);
        }
    }
}
