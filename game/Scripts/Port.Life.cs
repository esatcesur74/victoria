using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

internal sealed partial class Port
{
    // Coordinate-based choices keep dressing independent of the layout seed.
    private readonly List<(Vector2 position,float radius)> lots=[];
    private void ApplyDistrictMap(ShaderMaterial land)
    {
        var mask=new byte[MaskSize*MaskSize*2];
        foreach(var (p,r) in lots)
        {
            Stamp(mask,p,r+2.3f,0);
            Stamp(mask,p,r+.75f,1);
        }
        foreach(var (center,size) in canopies)Stamp(mask,center,size*1.53f,1);
        using var image=Image.CreateFromData(MaskSize,MaskSize,false,Image.Format.Rg8,mask);
        image.GenerateMipmaps();
        land.SetShaderParameter("districts",ImageTexture.CreateFromImage(image));
    }

    // Finish the vertical canal cuts with a continuous course of stone.
    private void Quays()
    {
        void Wall(Func<float,Vector2> edge,Vector2 inward,int lo,int hi)
        {
            for(int i=lo;i<hi;i++){
                var a=edge(i);var b=edge(i+1);
                if(Inland(a.X,a.Y)<-.05f || Inland(b.X,b.Y)<-.05f)continue;
                var v=b-a;
                var p=(a+b)*.5f;
                float top=RegionalHeight(p.X+inward.X*.48f,p.Y+inward.Y*.48f);
                if(i%2==0)lots.Add((p,.86f));
                mesh.At(new(p.X,0,p.Y),-Atan2(v.Y,v.X));
                mesh.Box(0,-.29f,0,v.Length()+.026f,top+.29f,.32f,new("958675"),Masonry);
                if(!reserved.Any(r=>r.Grow(.3f).HasPoint(p)))
                    mesh.Box(0,top,0,v.Length()-.009f,.087f,.43f,new("b7a789"));
                if(i%3==0 && !reserved.Any(r=>r.Grow(.3f).HasPoint(p))){
                    mesh.Ring(new(0,top+.08f,0),.078f,.078f,.26f,Dark,7);
                    mesh.Ring(new(0,top+.32f,0),.105f,.105f,.051f,Wood,7);
                }
            }
        }
        if(Dutch){
            Wall(x=>new(x,15+.06f*x),Vector2.Up,-40,41);
            foreach(float x in new[]{-17f,-2f,15f})
                foreach(int sign in new[]{-1,1})
                    Wall(z=>new(x+sign*2.18f,z),Vector2.Right*sign,-31,18);
        }
        if(Lagoon){
            foreach(int sign in new[]{-1,1})
                Wall(x=>new(x,Grand(x)+sign*3.4f),Vector2.Down*sign,-41,41);
            Wall(x=>new(x,21+1.9f*Sin(.19f*x)+.53f*Sin(.79f*x)+.28f*Cos(1.36f*x)),Vector2.Up,-40,40);
        }
    }

    private void Wares(float x,float y,float z,int id,float height)
    {
        var p=new Vector3(x,y,z);
        if(id%4==1){
            var clay=id%3==0?new Color("537369"):new Color("b16c3c");
            mesh.Oval(p+Vector3.Up*.105f,new(.088f,.117f,.089f),clay);
            mesh.Ring(p+Vector3.Up*.185f,.041f,.033f,.052f,clay,10);
            mesh.Ring(p+Vector3.Up*.237f,.041f,.041f,.012f,clay.Lightened(.12f),10);
            mesh.Ring(p+Vector3.Up*.238f,.032f,0,.001f,Dark,10);
            foreach(int side in new[]{-1,1})
            for(int i=0;i<6;i++){
                Vector3 Loop(int k)=>p+new Vector3(side*(.048f+.056f*Sin(PI*k/6)),.157f+.053f*Cos(PI*k/6),0);
                mesh.Beam(Loop(i),Loop(i+1),.013f,clay);
            }
            return;
        }
        var straw=new Color("ac804d");
        mesh.Ring(p,.076f,.117f,.089f,straw,12);
        for(int i=0;i<3;i++)mesh.Ring(p+Vector3.Up*(.018f+i*.03f),.089f+i*.013f,.091f+i*.013f,.009f,Wood,12);
        mesh.Ring(p+Vector3.Up*.081f,.113f,0,.001f,Wood,12);
        Color fruit=(id%5) switch {0=>new("c14523"),1=>new("819342"),2=>new("d49126"),3=>new("744260"),_=>new("a57538")};
        for(int i=0;i<10;i++){
            float angle=i*2.39996f,rad=.026f*Sqrt(i);
            mesh.Oval(p+new Vector3(rad*Cos(angle),.106f+height*.26f*(1-i*.1f),rad*Sin(angle)),
                new(.033f,.034f,.033f),fruit.Darkened(.052f*(i%4)),6,4);
        }
    }

    private void Bazaar(float x,float z,float angle,int count)
    {
        Color[] dyes=[new("ad4022"),new("207672"),new("dea43f"),new("4c6481")];
        for(int i=0;i<count;i++)
        {
            var offset=Vector3.Right.Rotated(Vector3.Up,angle)*(i-(count-1)*.5f)*1.74f;
            var p=Surface(x+offset.X,z+offset.Z);
            mesh.At(p,angle);
            Reserve(p.X,p.Z,1.74f,1.57f);
            lots.Add((new(p.X,p.Z),1.42f));
            pools.Add((p+Vector3.Up*1.03f+Vector3.Back.Rotated(Vector3.Up,angle)*.74f,1.72f));
            mesh.Box(.683f,.825f,.56f,.118f,.148f,.117f,Stone,Lamp);
            var dye=dyes[(i+(int)Abs(x))%4];
            foreach(int sign in new[]{-1,1})
            {
                mesh.Box(sign*.69f,-.18f,0,.063f,1.6f,.069f,Wood);
                for(int j=0;j<7;j++){
                    float u=(j-3.5f)*.232f;
                    var c=j%2==0?dye:new Color("f6deb3");
                    for(int k=0;k<5;k++){
                        Vector3 Cloth(float a,float b)=>new(a,1.49f-.33f*b-.093f*Sin(b*PI)-.06f*Cos(PI*a/1.63f),sign*.69f*b);
                        float t=k/5f;
                        mesh.Face(Cloth(u,t),Cloth(u,t+.2f),Cloth(u+.232f,t+.2f),Cloth(u+.232f,t),c);
                        float x0=u+.232f*t,x1=x0+.0464f;
                        var a=Cloth(x0,1);var b=Cloth(x1,1);
                        mesh.Face(a,b,b+Vector3.Down*(.066f+.081f*Sin((t+.2f)*PI)),a+Vector3.Down*(.066f+.081f*Sin(t*PI)),c);
                    }
                }
            }
            mesh.Box(0,-.14f,.32f,1.4f,.58f,.49f,Wood);
            for(int j=-2;j<=2;j++)
                Wares(j*.25f,.441f,.33f,j+2+i,.17f);
            mesh.Ring(new(-.56f,-.09f,-.46f),.19f,.21f,.61f,Wood,9);
            mesh.Ring(new(-.56f,.35f,-.46f),.216f,.216f,.052f,Dark,9);
        }
        var axis=Vector3.Right.Rotated(Vector3.Up,angle)*(.74f*count);
        var center=Surface(x,z)+Vector3.Back.Rotated(Vector3.Up,angle)*1.15f;
        lanes.Add((Surface(center.X-axis.X,center.Z-axis.Z),Surface(center.X+axis.X,center.Z+axis.Z),false));
    }

    private void Shopfront(float x,float z,float w,float d,float h,bool multistorey,bool warehouse=false)
    {
        lots.Add((new(x,z),Max(w,d)*.61f));
        float key=Sin(x*14.1f+z*3.7f), face=d*.5f;
        Color paint=key<-.45f?new("346667"):key<0?new("884735"):key<.54f?new("467361"):new("315064");
        Cornice(w,d,h,key);
        if(warehouse)return;
        if(key>.27f) pools.Add((Surface(x,z)+new Vector3(w*.32f,1.06f,d*.5f+.26f),1.48f));
        if(multistorey)
        {
            for(int floor=1;floor<=2;floor++)
            for(int k=-1;k<=1;k++)
            {
                float sill=h*floor/3+.18f,u=w*.298f*k;
                // Open shutters sit outside the glazing.
                if(!Dutch || key>.36f)
                    foreach(int side in new[]{-1,1})
                        mesh.Box(u+side*w*.117f,sill,face+.052f,.108f,h*.19f,.044f,paint);
            }
            if(Dutch){
                // Hoist over the attic window.
                mesh.Box(0,h+.54f,face+.19f,.094f,.106f,.57f,Wood);
                mesh.Beam(new(0,h+.55f,face+.46f),new(0,h+.23f,face+.46f),.025f,Dark);
            }
        }
        if(key<-.25f && h>1.32f)
        {
            float y=Min(1.14f,h-.12f),span=Min(w*.89f,2.12f);
            for(int j=0;j<7;j++)
            {
                float a=span*(j/7f-.5f),b=a+span/7;
                var cloth=j%2==0?paint:new Color("ffe2a6");
                mesh.Face(new(a,y,face),new(a,y-.21f,face+.55f),new(b,y-.21f,face+.55f),new(b,y,face),cloth);
                mesh.Box((a+b)*.5f,y-.32f,face+.55f,b-a,.113f,.024f,cloth);
            }
            foreach(int side in new[]{-1,1})
                mesh.Beam(new(side*span*.49f,y-.52f,face),new(side*span*.49f,y-.2f,face+.55f),.036f,Wood);
            mesh.Box(.23f,.01f,face+.19f,.57f,.32f,.35f,Wood);
            for(int i=0;i<4;i++)mesh.Ring(new(.04f+i*.123f,.33f,face+.21f),.061f,.047f,.097f,i%2==0?new("e08a24"):new("b14124"),6);
        }
        else if(key>.42f)
        {
            mesh.Box(w*.36f,.01f,face+.14f,.33f,.32f,.27f,new("985537"));
            mesh.Ring(new(w*.36f,.32f,face+.14f),.22f,.095f,.29f,new("608135"),7);
        }
    }

    private readonly List<(Vector3 start, Vector3 end, bool dock)> lanes=[];
    private void Traffic(Node parent,Material mat)
    {
        // Keep carts on uninterrupted road sections, away from canals and landmarks.
        IEnumerable<(Vector2 a,Vector2 b)> routes=site==CitySite.Izmir?roads:avenues.Select(v=>(v.a,v.b));
        foreach(var (a,b) in routes)
        {
            var dir=(b-a).Normalized();
            for(float t=1;t+4<a.DistanceTo(b);t+=6)
            {
                var p=a+dir*t;
                if(Abs(p.X)>35 || Abs(p.Y)>25)continue;
                bool clear=true;
                for(int j=0;j<=5;j++){
                    var q=p+dir*j;
                    if(site==CitySite.Izmir?Shore(q.X)-q.Y<1:Inland(q.X,q.Y)<1 || reserved.Any(r=>r.Grow(.34f).HasPoint(q)))clear=false;
                }
                if(clear)lanes.Add((Surface(p.X,p.Y),Surface(p.X+dir.X*4,p.Y+dir.Y*4),false));
            }
        }
        if(Persian || Lagoon)
            foreach(int s in new[]{-1,1})
                lanes.Add(Persian?(Surface(s*2.6f,-9),Surface(s*2.6f,9),false):(Surface(4,-8+s*.55f),Surface(11,-8+s*.55f),false));
        var crowd=new StreetLife{Northern=Flat,GroundLevel=site==CitySite.Izmir?Height:RegionalHeight};
        parent.AddChild(crowd);
        int n=0;
        foreach(var (a,b,dock) in lanes){
            bool cart=!dock && n%5==1;
            crowd.AddTraveller(mat,a,b,cart,dock,n++);
            if(!cart && !dock)crowd.AddTraveller(mat,a,b,false,false,n++);
        }
    }

    private readonly List<Vector3> fires=[];
    private void Smoke(Node parent)
    {
        var ramp=new Gradient{Colors=[new Color(.64f,.58f,.51f,.28f),new Color(.91f,.88f,.81f,0)]};
        if(fires.Count==0)return;
        var puff=new QuadMesh{Size=new(.83f,.97f),Material=new ShaderMaterial{
            Shader=GD.Load<Shader>("res://Art/hearth.gdshader"),RenderPriority=110}};
        foreach(var chimney in fires)
            parent.AddChild(new CpuParticles3D{Position=chimney,Mesh=puff,Amount=23,Lifetime=3.9,Preprocess=3.9,
                Direction=new(.18f,1,.06f),Spread=15,InitialVelocityMin=.47f,InitialVelocityMax=.81f,
                Gravity=new(.26f,.038f,.03f),ScaleAmountMin=.53f,ScaleAmountMax=1.2f,ColorRamp=ramp,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }

    private void Pennant(float x,float y,float z)
    {
        mesh.Beam(new(x,y,z),new(x,y+1.8f,z),.043f,Dark);
        for(int i=0;i<10;i++){
            Vector3 P(int j,float drop)=>new(x+j*.096f,y+1.77f-drop*(1-j*.062f),z);
            mesh.Face(P(i,0),P(i,.49f),P(i+1,.49f),P(i+1,0),i==2?new("edc575"):new("c83e28"),11+i);
        }
    }
}
