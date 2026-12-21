using Godot;
using static System.MathF;
namespace Victoria;

internal sealed partial class Port
{
    // Build the masonry silhouette and its coping along a continuous roof profile.
    private void Warehouse(float w,float d,float h,float key,Color plaster)
    {
        float front=d/2;
        Color tile=key<-.36f?new("a49485"):new("c18466");
        // Each bay has a gabled masonry end and its own overhanging tile planes.
        int bays=w>3.3f && key>0?2:1;
        float span=w/bays;
        for(int i=0;i<bays;i++){
            float x=(i+.5f)*span-w*.5f, peak=h+.26f*span+.31f;
            foreach(int s in new[]{-1,1}){
                var summit=new Vector3(x,peak,s*front);
                mesh.Face(new(x-span/2,h,s*front),new(x+span/2,h,s*front),summit,summit,plaster,CityMesh.Plaster);
                var a=new Vector3(x+s*(span/2+.071f),h-.025f,-front-.17f);
                var b=new Vector3(x,peak,-front-.17f);
                var depth=Vector3.Back*(d+.34f);
                if(s>0)mesh.Face(a,b,b+depth,a+depth,tile,CityMesh.Tile);
                else mesh.Face(a,a+depth,b+depth,b,tile,CityMesh.Tile);
                mesh.Beam(a+depth,b+depth,.102f,Wood);
                mesh.Beam(a,a+depth,.085f,Dark);
            }
            mesh.Beam(new(x,peak,-front-.19f),new(x,peak,front+.19f),.096f,Wood);
            Window(x,h+.046f,front,.39f,.36f,false,true);
            foreach(int sign in new[]{-1,1})
                mesh.Beam(new(x+sign*span*.39f,h,front+.05f),new(x,h+.51f,front+.05f),.053f,Wood);
        }
        float width=w*.447f;
        foreach(int sign in new[]{-1,1}){
            float u=sign*width;
            mesh.Ring(new(u,-.23f,front+.62f),.074f,.061f,1.58f,Wood,8);
            mesh.Ring(new(u,-.23f,front+.62f),.116f,.094f,.47f,Stone,8);
            mesh.Beam(new(u,.94f,front+.62f),new(u-sign*.38f,1.31f,front+.62f),.065f,Wood);
            mesh.Beam(new(u,1.326f,front+.73f),new(u,1.63f,front),.083f,Wood);
        }
        mesh.Beam(new(-width,1.31f,front+.62f),new(width,1.31f,front+.62f),.091f,Wood);
        if(key>-.26f){
            var a=new Vector3(-width-.11f,1.69f,front);
            var b=new Vector3(-width-.11f,1.345f,front+.8f);
            var across=Vector3.Right*(2*width+.22f);
            mesh.Face(a,b,b+across,a+across,tile,CityMesh.Tile);
            mesh.Beam(b,b+across,.069f,Dark);
        }
        float arm=width*.57f;
        mesh.Beam(new(arm,h-.08f,front),new(arm,h+.2f,front+1.09f),.089f,Wood);
        mesh.Beam(new(arm,h-.45f,front),new(arm,h+.103f,front+.74f),.066f,Wood);
        mesh.Beam(new(arm,h+.17f,front+.97f),new(arm,.64f,front+.97f),.022f,Dark);
        Cargo(arm,front+.97f,.62f);
        Cargo(-arm,front+.34f,.47f);
    }

    private void TowerFace(float height)
    {
        mesh.Box(0,-.5f,0,2.43f,.93f,2.43f,Stone,CityMesh.Masonry);
        mesh.Box(0,.42f,0,2.51f,.113f,2.51f,Stone);
        foreach(int s in new[]{-1,1}){
            foreach(int t in new[]{-1,1}){
                mesh.Box(s*.984f,.53f,t*.984f,.21f,height-.9f,.21f,new("c59875"),CityMesh.Masonry);
                mesh.Box(s*.99f,height-.74f,t*.99f,.31f,.33f,.31f,Stone);
            }
            for(int i=0;i<3;i++)Window(0,.77f+i*1.14f,s*1.057f,.35f,.64f,false,true);
            var center=new Vector3(0,height-1.47f,s*1.092f);
            Vector3 Dial(int k,float r)=>center+new Vector3(Sin(k*Tau/48),Cos(k*Tau/48),0)*r;
            for(int i=0;i<48;i++){
                var a=Dial(i,.68f);var b=Dial(i+1,.68f);
                mesh.Face(center,a,b,b,new("26353d"));
                mesh.Face(a,b,Dial(i+1,.77f),Dial(i,.77f),new("d3ae62"));
                if(i%4==0){
                    var offset=Vector3.Back*(s*.016f);
                    mesh.Beam(Dial(i,.49f)+offset,Dial(i,.618f)+offset,.043f,Stone);
                }
            }
            var raised=Vector3.Back*(s*.04f);
            mesh.Beam(center+raised,Dial(6,.51f)+raised,.037f,new("e4c276"));
            mesh.Beam(center+raised,Dial(39,.38f)+raised,.061f,new("e4c276"));
        }
    }

    private void Cargo(float x,float z,float h)
    {
        Color oak=new("9e6838");
        if(Sin(x*7+z*3)>.0f){
            var p=new Vector3(x,0,z);
            mesh.Ring(p,.155f,.197f,h*.48f,oak,14);
            mesh.Ring(p+Vector3.Up*h*.48f,.197f,.155f,h*.52f,oak,14);
            mesh.Ring(p+Vector3.Up*h,.155f,0,.003f,Wood,14);
            foreach(float t in new[]{.08f,.47f,.88f}){
                float r=t==.47f?.202f:.171f;
                mesh.Ring(p+Vector3.Up*h*t,r,r,.028f,new("403b33"),14);
            }
        }else{
            mesh.Box(x,0,z,.394f,h,.394f,oak);
            foreach(float s in new[]{-1f,1f}){
                mesh.Box(x+.13f*s,0,z,.034f,h+.012f,.412f,new("c8ae80"));
                mesh.Box(x,.02f+(s+1)*(h-.063f)/2,z,.415f,.036f,.418f,Wood);
            }
            mesh.Beam(new(x-.18f,.038f,z+.204f),new(x+.18f,h-.034f,z+.204f),.038f,Wood);
        }
    }

    private void Gable(float w,float d,float h,float key,Color brick)
    {
        int type=key<-.32f?0:key<.38f?1:2;
        float Rise(float t)
        {
            float u=1-Abs(t);
            return type switch {
                0=>1.06f*u+.035f,
                1=>1.01f*u+.09f+.18f*Sin(PI*u)*Sin(PI*u),
                _=>1.04f*u+.07f+.29f*Exp(-Pow((u-.76f)*6,2))
            };
        }
        Color stone=type==0?new("aa8b70"):new("dac5a0");
        foreach(int end in new[]{-1,1}){
            float z=end*(d*.5f+.015f);
            for(int j=0;j<24;j++){
                float a=j/12f-1,b=(j+1)/12f-1;
                Vector3 l=new(a*w*.52f,h-.035f,z),r=new(b*w*.52f,h-.035f,z);
                var topL=l+Vector3.Up*Rise(a);var topR=r+Vector3.Up*Rise(b);
                var thickness=Vector3.Back*(-end*.107f);
                mesh.Face(l,r,topR,topL,brick,10);
                mesh.Face(topL,topR,topR+thickness,topL+thickness,stone);
                mesh.Face(l+thickness,topL+thickness,topR+thickness,r+thickness,brick,10);
                mesh.Beam(topL,topR,.061f,stone);
            }
            Window(0,h+.096f,z,.322f,.38f,false,type!=0);
            if(type==2)
                foreach(float s in new[]{-1f,1f})
                    mesh.Ring(new(s*w*.123f,h+1.095f,z),.059f,.009f,.22f,stone,8);
        }
        mesh.Beam(new(0,h+1,-d*.5f),new(0,h+1,d*.5f),.09f,stone);
    }

    // Projecting upper room with splayed cheeks, a five-sided floor and hipped cap.
    private void Bay(float w,float d,float h,Color wall)
    {
        float a=Min(.78f,w*.38f),z=d*.5f,baseY=.88f,top=h-.095f;
        Vector3[] edge=[new(-a,baseY,z),new(-a*.67f,baseY,z+.43f),
            new(a*.67f,baseY,z+.43f),new(a,baseY,z)];
        var lift=Vector3.Up*(top-baseY);
        var peak=new Vector3(0,top+.36f,z-.11f);
        for(int j=0;j<3;j++){
            var l=edge[j];var r=edge[j+1];var v=r-l;
            var normal=v.Cross(Vector3.Up).Normalized();
            mesh.Face(l,r,r+lift,l+lift,wall,CityMesh.Plaster);
            mesh.Face(l,r,new(0,baseY,z),new(0,baseY,z),Wood);
            mesh.Beam(l,r,.084f,Wood);
            mesh.Beam(l,l+lift,.054f,Dark);
            mesh.Beam(l+lift,r+lift,.088f,Wood);
            var eaveL=l+lift+(l-new Vector3(0,baseY,z-.3f))*.13f;
            var eaveR=r+lift+(r-new Vector3(0,baseY,z-.3f))*.13f;
            mesh.Face(eaveL,eaveR,peak,peak,new("cd9880"),CityMesh.Tile);
            mesh.Beam(eaveL,eaveR,.055f,Dark);
            mesh.Beam(eaveL,peak,.042f,new("a05c3f"));
            int panes=j==1?3:1;
            for(int i=0;i<panes;i++)
                mesh.Panel(l+v*((i+.105f)/panes)+lift*.16f+normal*.015f,v*(.79f/panes),
                    lift.Y*.71f,new("8b5635"),i==1?21:22);
        }
        foreach(float sign in new[]{-1f,1f})
            mesh.Beam(new(sign*a*.61f,.46f,z),new(sign*a*.61f,.86f,z+.41f),.077f,Wood);
    }

    private void Loggia(float w,float d,float h)
    {
        float deck=h/3+.025f,face=d/2+.407f,span=w*.281f,r=span*.5f;
        Color marble=new("deceb5");
        mesh.Box(0,deck,face-.19f,span*3+.14f,.085f,.52f,marble);
        float spring=deck+h*.195f;
        for(int k=0;k<4;k++){
            float x=(k-1.5f)*span;
            mesh.Ring(new(x,deck+.08f,face),.054f,.043f,spring-deck-.08f,marble,10);
            mesh.Box(x,spring-.05f,face,.139f,.063f,.14f,marble);
            mesh.Beam(new(x,deck-.246f,d/2),new(x,deck,face),.068f,marble);
            if(k==3)continue;
            for(int i=0;i<12;i++){
                Vector3 A(int j,float radius)=>new(x+r+radius*Cos(j*PI/12),spring+radius*Sin(j*PI/12),face);
                var a=A(i,r);var b=A(i+1,r);
                mesh.Face(a,b,A(i+1,r+.057f),A(i,r+.057f),marble);
                mesh.Face(a,a+Vector3.Forward*.088f,b+Vector3.Forward*.088f,b,marble);
            }
            for(int i=1;i<=4;i++)
                mesh.Ring(new(x+i*span/5,deck+.078f,face),.024f,.016f,.23f,marble,6);
        }
        mesh.Box(0,deck+.31f,face,span*3+.08f,.045f,.083f,marble);
        mesh.Box(0,spring+r+.034f,face-.16f,span*3+.16f,.075f,.51f,marble);
    }
    private void Portal(float x,float floor,float z,float radius,float stem)
    {
        float side=Sign(z),spring=floor+stem;
        Color rim=new("c5b387");
        mesh.Box(x,floor,z,radius*2,stem,.026f,new("322c28"));
        mesh.Panel(new(x-side*radius*.81f,floor,z+side*.029f),Vector3.Right*(1.62f*radius*side),
            stem,new("754a32"),23);
        foreach(int s in new[]{-1,1}){
            mesh.Ring(new(x+s*radius,floor,z),radius*.087f,radius*.071f,stem,rim,12);
            mesh.Box(x+s*radius,spring-.06f,z,radius*.25f,.094f,radius*.26f,rim);
        }
        var center=new Vector3(x,spring,z);
        for(int i=0;i<32;i++){
            Vector3 Point(int j,float r)=>center+new Vector3(r*Cos(PI*j/32),r*Sin(PI*j/32),0);
            var a=Point(i,radius);var b=Point(i+1,radius);
            mesh.Face(center,a,b,b,new("2c393c"));
            mesh.Face(a,b,Point(i+1,radius*1.106f),Point(i,radius*1.106f),i%2==0?rim:Stone);
            if(i%4==0)mesh.Beam(center,a,.035f,Wood);
        }
    }

    private void Window(float x,float sill,float z,float width,float height,bool lit,bool arched=false)
    {
        float sign=Sign(z);
        Color frame=Dutch?new("d9c9a7"):Lagoon?new("c7bea3"):new("825437");
        mesh.Panel(new(x-sign*width/2,sill,z+sign*.038f),Vector3.Right*sign*width,height,frame,lit?21:22);
        mesh.Box(x,sill-.035f,z+sign*.043f,width+.076f,.053f,.118f,Stone);
        if(!arched)return;
        float r=width*.5f;
        Vector3 Arc(int k,float radius){
            float a=k*PI/10;
            return new(x+radius*Cos(a),sill+height+radius*Sin(a),z+sign*.052f);
        }
        for(int k=0;k<10;k++){
            var a=Arc(k,r);var b=Arc(k+1,r);
            var middle=new Vector3(x,sill+height,z+sign*.052f);
            mesh.Face(middle,a,b,b,new("344444"));
            mesh.Face(a,Arc(k,r+.055f),Arc(k+1,r+.055f),b,Stone);
            if(k%3==2)mesh.Beam(middle,a,.016f,frame);
        }
    }

    private void Entry(float x,float z,float w,float h,Color paint)
    {
        mesh.Panel(new(x-w/2,0,z),Vector3.Right*w,h,paint,23);
        mesh.Box(x,-.04f,z+.067f,w+.19f,.097f,.26f,Stone,CityMesh.Masonry);
        mesh.Box(x,h,z,w+.16f,.064f,.16f,Stone);
        foreach(int side in new[]{-1,1})
            mesh.Box(x+side*(w/2+.019f),.018f,z-.017f,.058f,h,.091f,Stone);
        mesh.Ring(new(x+w*.26f,h*.44f,z+.02f),.025f,.025f,.044f,new("b08a4b"),7);
    }

    private void Cornice(float w,float d,float h,float seed)
    {
        mesh.Box(0,h-.101f,0,w+.12f,.038f,d+.15f,new("705039"));
        mesh.Box(0,h-.048f,0,w+.18f,.046f,d+.21f,new("c9b292"));
        for(int j=-2;j<=2;j++)
            mesh.Box(j*w*.195f,h-.168f,d/2+.052f,.067f,.092f,.154f,Wood);
        if(seed<.27f)return;
        // A forged bracket and a signboard suspended by two chains.
        float u=w*.38f,y=Min(h-.25f,1.32f);
        mesh.Beam(new(u,y,d/2),new(u,y,d/2+.58f),.034f,Dark);
        mesh.Beam(new(u,y-.25f,d/2),new(u,y,d/2+.38f),.025f,Dark);
        foreach(float v in new[]{.19f,.48f})
            mesh.Beam(new(u,y,d/2+v),new(u,y-.16f,d/2+v),.016f,Dark);
        mesh.Box(u,y-.38f,d/2+.335f,.05f,.23f,.41f,Wood);
        mesh.Box(u,y-.349f,d/2+.335f,.059f,.17f,.35f,new("426161"));
        mesh.Box(u,y-.31f,d/2+.335f,.066f,.093f,.098f,new("ddb278"));
    }
}
