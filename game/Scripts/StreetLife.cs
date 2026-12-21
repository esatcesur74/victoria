using Godot;
using static System.MathF;
namespace Victoria;

internal partial class StreetLife : Node3D
{
    private record Walker(Node3D Body,Node3D[] Legs,Node3D[] Wheels,Vector3 A,Vector3 B,bool Dock,float Phase,float Speed);
    private readonly List<Walker> people=[];
    public Func<float,float,float>? GroundLevel;
    public bool Northern;
    private float clock;
    public void AddTraveller(Material mat,Vector3 a,Vector3 b,bool cart,bool dock,int index)
    {
        var m=new CityMesh();
        Color wood=new("744123"),cream=new("c7ad84");
        Townsfolk.Body(m,index,Northern,dock,cart,true);
        if(cart)foreach(int s in new[]{-1,1})
            m.Beam(new(s*.086f,.28f,-.15f),new(s*.204f,.22f,-.98f),.042f,wood);
        if(cart){
            m.Box(0,.201f,-.688f,.52f,.11f,.63f,wood);
            m.Box(0,.311f,-.688f,.46f,.22f,.58f,cream);
            foreach(float z in new[]{-.88f,-.51f})m.Box(0,.313f,z,.475f,.237f,.032f,wood);
        }
        var person=m.Finish(this,mat,"Trader");
        Node3D[] legs=new Node3D[2],wheels=cart?new Node3D[2]:[];
        for(int i=0;i<2;i++){
            var leg=new CityMesh();
            leg.Ring(new(0,-.18f,0),.021f,.034f,.194f,new("43312a"),8);
            leg.Oval(new(0,-.184f,.018f),new(.025f,.025f,.048f),new("322622"),7,4);
            legs[i]=leg.Finish(person,mat,"Leg");
            legs[i].Position=new((i-.5f)*.078f,.21f,0);
            if(!cart)continue;
            var wheel=new CityMesh();
            Vector3 Rim(int k)=>Vector3.Up.Rotated(Vector3.Right,k*Tau/12)*.196f;
            for(int j=0;j<12;j++){
                wheel.Beam(Rim(j),Rim(j+1),.033f,wood);
                if(j%2==0)wheel.Beam(Vector3.Zero,Rim(j),.019f,wood);
            }
            wheels[i]=wheel.Finish(person,mat,"Wheel");
            wheels[i].Position=new((i-.5f)*.61f,.21f,-.68f);
        }
        Vector3 offset=dock?Vector3.Zero:(b-a).Normalized().Cross(Vector3.Up)*((index%2==0?1:-1)*.21f);
        people.Add(new(person,legs,wheels,a+offset,b+offset,dock,index*1.73f,cart?.51f:.66f+.06f*(index%4)));
    }

    public override void _Process(double delta)
    {
        clock+=(float)delta;
        foreach(var p in people){
            var v=p.B-p.A;
            float length=v.Length(),travel=clock*p.Speed+p.Phase;
            float distance=length-Abs(travel%(2*length)-length);
            float turn=Mathf.SmoothStep(-.19f,.19f,Sin(travel*PI/length));
            var point=p.A.Lerp(p.B,distance/length);
            if(!p.Dock && GroundLevel!=null)point.Y=GroundLevel(point.X,point.Z)+.015f;
            p.Body.Position=point;
            p.Body.Rotation=new(0,Atan2(v.X,v.Z)+PI*(1-turn),0);
            float step=Sin(travel*13)*.44f;
            p.Legs[0].Rotation=new(step,0,0);
            p.Legs[1].Rotation=new(-step,0,0);
            foreach(var wheel in p.Wheels)wheel.Rotation=new(travel/.196f,0,0);
        }
    }
}
