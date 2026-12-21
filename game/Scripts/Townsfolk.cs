using Godot;
using static System.MathF;
namespace Victoria;

internal static class Townsfolk
{
    private static readonly Color[] Fabrics=[new("783a2d"),new("2e5364"),new("b57c36"),new("476352"),
        new("813e44"),new("616274"),new("a48c6b"),new("c0ac84"),new("39413e")];
    private static readonly Color[] Complexions=[new("af7555"),new("ca946a"),new("945c42"),new("d8a47e")];
    private static readonly Color Leather=new("422c24");
    private static readonly Color Linen=new("d3c3a0");
    public static void Body(CityMesh m,int id,bool north,bool porter=false,bool pull=false,bool moving=false)
    {
        Color coat=Fabrics[(id*7+3)%Fabrics.Length],skin=Complexions[id%4];
        Color sash=id%2==0?new("934127"):new("54433a");
        bool longCoat=!porter && !pull && id%3==0;
        float hem=longCoat?.104f:.199f;
        m.Ring(new(0,hem,0),longCoat?.105f:.078f,.056f,.303f-hem,coat,10,0,.82f);
        m.Ring(new(0,hem,0),longCoat?.106f:.079f,longCoat?.102f:.078f,.012f,coat.Lightened(.19f),10,0,.82f);
        m.Ring(new(0,.292f,0),.057f,.078f,.111f,coat,10,0,.71f);
        m.Oval(new(0,.404f,0),new(.087f,.033f,.051f),coat);
        m.Ring(new(0,.285f,0),.063f,.063f,.026f,sash,10,0,.81f);
        m.Ring(new(0,.42f,0),.026f,.027f,.041f,skin,8);
        m.Oval(new(0,.478f,.008f),new(.044f,.058f,.049f),skin);
        m.Oval(new(0,.495f,-.008f),new(.049f,.052f,.046f),Leather);
        if(id%3==1)m.Oval(new(0,.447f,.031f),new(.037f,.032f,.027f),Leather);
        if(north && id%3!=0){
            m.Oval(new(0,.514f,0),new(.091f,.009f,.087f),Leather);
            m.Ring(new(0,.512f,0),.054f,.047f,.052f,Leather);
            m.Ring(new(0,.564f,0),.047f,0,.004f,Leather);
            m.Ring(new(0,.524f,0),.055f,.053f,.011f,coat);
        }else if(id%5!=0){
            var scarf=id%4==0?coat.Lightened(.16f):Linen;
            m.Oval(new(0,.523f,-.006f),new(.063f,.035f,.063f),scarf);
            m.Ring(new(0,.502f,-.005f),.061f,.064f,.013f,scarf.Darkened(.19f),12);
        }
        foreach(int sign in new[]{-1,1}){
            var shoulder=new Vector3(sign*.077f,.4f,0);
            var elbow=new Vector3(sign*.103f,.318f,pull?-.049f:.014f);
            var wrist=new Vector3(sign*(porter?.11f:.082f),porter?.322f:pull?.275f:.271f,
                porter?.114f:pull?-.14f:sign>0 && !moving?.093f:.056f);
            m.Oval(shoulder,new(.034f,.032f,.032f),coat);
            m.Beam(shoulder,elbow,.051f,coat);
            m.Oval(elbow,new(.029f,.029f,.029f),coat);
            m.Beam(elbow,wrist,.041f,coat.Lightened(.045f));
            m.Oval(wrist,new(.021f,.022f,.023f),skin);
            if(!moving){
                float x=sign*.037f;
                m.Ring(new(x,.042f,0),.023f,.036f,.176f,Leather,7);
                m.Oval(new(x,.029f,.019f),new(.026f,.026f,.054f),Leather,7,4);
            }
        }
        if(porter){
            m.Oval(new(0,.351f,.131f),new(.099f,.092f,.084f),new("ae936c"));
            m.Ring(new(0,.422f,.131f),.026f,.044f,.042f,new("927249"),8);
        }
    }
}
