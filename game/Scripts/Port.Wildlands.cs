using Godot;
using static System.MathF;
namespace Victoria;

internal sealed partial class Port
{
    // Continuous world coordinates keep terrain, prop placement and camera clearance in sync.
    private static float Noise(float x,float z)
    {
        static float Sample(int a,int b)
        {
            unchecked
            {
                uint n=(uint)a*1597334677u+(uint)b*3812015801u;
                n=(n^(n>>16))*2246822519u;
                n=(n^(n>>13))*3266489917u;
                return (n^(n>>16))/4294967296f;
            }
        }
        int i=(int)Floor(x),j=(int)Floor(z);
        float u=x-i,v=z-j;
        u*=u*(3-2*u);v*=v*(3-2*v);
        return Mathf.Lerp(Mathf.Lerp(Sample(i,j),Sample(i+1,j),u),
            Mathf.Lerp(Sample(i,j+1),Sample(i+1,j+1),u),v);
    }

    private static float RangeHeight(float x,float z)
    {
        float u=x+8*Noise(.075f*x,.051f*z),v=z+9*Noise(.044f*z,.066f*x);
        float shoulder=Noise(u*.046f,v*.039f);
        float fold=2*Noise(.068f*u+.027f*v,.056f*v)-1;
        float ridge=1-fold*fold;
        float spur=1-Abs(2*Noise(.17f*u,.19f*v)-1);
        return 1.6f+shoulder*(7+ridge*ridge*6.8f+spur*2.4f)+Noise(.46f*x,.46f*z)*1.22f;
    }

    private readonly List<(Vector2 center,float scale)> canopies=[];
    private void Wildlands()
    {
        // No cosmetic draws from the city's placement RNG.
        var rng=new Random(7229+(int)site);
        float Pick(float a,float b)=>a+(b-a)*rng.NextSingle();
        bool izmir=site==CitySite.Izmir;
        bool Clear(float x,float z,float radius)
        {
            var p=new Vector2(x,z);
            if(izmir)
            {
                if(z>Shore(x)-radius || NearRoad(p,radius+1) || Abs(x-Stream(z))<1.3f)return false;
                if(Abs(x)<34 && z> -38 && z<17 || Abs(x-27)<11 && Abs(z+28)<10)return false;
                if(x< -33 && x> -47 && (z is >-25 and <-11 or >8 and <16))return false;
                return true;
            }
            if(!Flat && ((z is >-46 and <-33 && x is >-38 and <36) ||
                (z is >26 and <40 && x is >-44 and <24)))return false;
            return Available(p,radius*2,radius*2);
        }

        void Shrub(float x,float z,float scale,Color tint)
        {
            leaves.At(Surface(x,z),Pick(0,Tau));
            for(int j=0;j<3;j++)
            {
                var axis=Vector3.Right.Rotated(Vector3.Up,j*PI/3);
                leaves.Branch(Vector3.Up*scale*.38f,axis*scale,
                    (Vector3.Up*.64f+axis.Cross(Vector3.Up)*.42f)*scale,j%2,tint);
            }
        }

        // Overlapping crowns with a darker understory and broken edges.
        for(int i=0;i<(Lagoon?720:Dutch?2300:4700);i++)
        {
            float x=Pick(-71,71),z=Pick(-65,34);
            float grove=Noise(x*.113f+4,z*.102f)+.38f*Noise(z*.38f,x*.4f);
            if(grove<(Persian?.76f:.56f) || !Clear(x,z,.72f))continue;
            var p=Surface(x,z);
            float grade=Max(Abs(Surface(x+.65f,z).Y-p.Y),Abs(Surface(x,z+.65f).Y-p.Y));
            if(grade>.54f || p.Y<.34f)continue;
            float s=Pick(.57f,1.3f)*(Lagoon?.74f:1);
            if(grove<.72f || Pick(0,1)<.23f){
                Shrub(x,z,s*.74f,new("b9cc85"));
                continue;
            }
            bool spire=Noise(x*.15f,z*.13f)>.58f && !Dutch;
            canopies.Add((new(x,z),s));
            float height=s*(spire?3.96f:2.67f);
            mesh.At(p);
            mesh.Ring(new(0,-.32f,0),.12f*s,.053f*s,height*.74f,Wood,5);
            leaves.At(p,Pick(0,Tau));
            var hue=Pick(0,1) switch {
                <.27f=>new Color("a6c894"),<.6f=>new Color("d8edac"),
                <.92f=>new Color("f2e09c"),_=>new Color("eda86b")};
            for(int j=0;j<9;j++){
                var radial=Vector3.Right.Rotated(Vector3.Up,j*2.4f);
                float f=j/8f;
                float width=s*(spire?1.07f-.77f*f:1.12f-.22f*f);
                var center=Vector3.Up*height*(.41f+.54f*f)+radial*width*(spire?.16f:.56f);
                var side=radial.Cross(Vector3.Up)*width;
                leaves.Branch(center,side,Vector3.Up*s*.83f+radial*width*.55f,
                    spire?3:j%3,hue.Darkened(.39f*(1-f)));
                if(j%2==0)leaves.Branch(center,side,radial*width+Vector3.Up*.27f*s,1,hue);
            }
            if(i%3==0)Shrub(x+.21f,z,s*.86f,hue);
        }

        if(izmir){
            for(int i=0;i<225;i++){
                float z=Pick(-40,1);
                float x=Stream(z)+(i%2==0?1:-1)*Pick(.75f,1.22f);
                if(!NearRoad(new(x,z),.96f))Shrub(x,z,Pick(.19f,.5f),new("aabc72"));
            }
            foreach(float x in new[]{-10.52f,-1.98f,2.82f,11.13f}){
                for(float z=-25;z< -14;z+=Pick(.24f,.61f)){
                    if(NearRoad(new(x,z),.85f) || Noise(z*.42f,x)<.24f)continue;
                    Shrub(x+.12f*Sin(z),z,Pick(.24f,.48f),new("aaba67"));
                }
            }
        }
        if(Flat)return;
        // A lighter canopy for the distant slopes, with gaps at ridges and passes.
        if(!izmir){
            for(int i=0;i<5200;i++){
                float x=Pick(-76,76),z=Pick(-91,-48);
                float patch=Noise(.076f*x,.082f*z)+.33f*Noise(x*.24f,z*.24f);
                if(patch<(Persian?.77f:.49f) || !Clear(x,z,1))continue;
                var root=Surface(x,z);
                if(root.Y>Pick(12,23) || Abs(Surface(x+.7f,z).Y-root.Y)>.91f)continue;
                leaves.At(root,Pick(0,Tau));
                float scale=Pick(.61f,1.54f);
                var tint=Pick(0,1)>.45f?new Color("879e85"):new Color("a6ad77");
                for(int j=0;j<4;j++){
                    var side=Vector3.Right.Rotated(Vector3.Up,j*PI*.25f)*scale;
                    leaves.Branch(Vector3.Up*scale,side,Vector3.Up*scale*1.46f,j%2,tint);
                }
            }
        }
        // Fractured outcrops follow the foothills. Smaller talus collects around the base.
        for(int i=0;i<490;i++)
        {
            float x=Pick(-70,70),z=Pick(-67,18);
            if(Max(Abs(x),-z)<39 || !Clear(x,z,1.75f))continue;
            var p=Surface(x,z);
            if(p.Y<2 || Noise(x*.14f,z*.115f)<.45f)continue;
            float r=Pick(.57f,1.68f);
            for(int k=0;k<5;k++){
                float u=x+Pick(-r,r),v=z+Pick(-r,r);
                float size=k==0?r:r*Pick(.16f,.65f);
                if(!Clear(u,v,size) || Abs(Surface(u,v).Y-p.Y)>1.6f)continue;
                mesh.At(Surface(u,v)-Vector3.Up*(size*.49f),Pick(-.36f,.36f));
                mesh.Boulder(size,size*Pick(.66f,1.57f),Pick(.78f,1.42f),i+k,
                    (Persian?new Color("d6ae86"):new Color("b2afa0")).Darkened(Pick(.03f,.26f)));
            }
        }
        // Low wildflowers and tufts leave the centre of roads open.
        for(int i=0;i<1300;i++)
        {
            float x=Pick(-47,47),z=Pick(-37,30);
            if(!Clear(x,z,.38f) || Noise(x*.29f,z*.27f)<.43f)continue;
            for(int k=0;k<6;k++){
                float u=x+Pick(-.6f,.6f),v=z+Pick(-.49f,.49f);
                Shrub(u,v,Pick(.15f,.39f),new("dae58b"));
                if(i%3==0){
                    mesh.At(Surface(u,v));
                    mesh.Ring(new(0,.19f,0),.045f,.064f,.065f,i%2==0?new("ffc34c"):new("f1e6cc"),5);
                }
            }
        }
    }
}
