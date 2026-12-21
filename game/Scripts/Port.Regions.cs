using Godot;
using static System.MathF;
using static Victoria.CityMesh;

namespace Victoria;

internal enum CitySite { Izmir, Venice, Amsterdam, Isfahan, Surat }

internal sealed partial class Port
{
    private CitySite site;
    private readonly List<Rect2> reserved = [];
    private readonly List<(Vector2 a, Vector2 b, float radius)> avenues = [];
    private readonly Color blueTile = new("287a89"), sandstone = new("dcc29a");
    private bool Lagoon => site == CitySite.Venice;
    private bool Dutch => site == CitySite.Amsterdam;
    private bool Persian => site == CitySite.Isfahan;
    private bool Flat => Lagoon || Dutch;
    private static float Grand(float x) => 2 + 6*Sin(x*.104f);
    private static float River(float x) => 13 + .16f*x + 2.2f*Sin(x*.13f);

    // Signed distance to the nearest bank. The same field drives foam and lot placement.
    private float Inland(float x,float z)
    {
        if(Lagoon)
        {
            float edge=Min(21-z+1.9f*Sin(.19f*x),z+32+3*Sin(.24f*x));
            edge+=.53f*Sin(.79f*x)+.28f*Cos(1.36f*x);
            float island=Min(edge,46-Abs(x)+2*Sin(z*.38f));
            float channels=Min(Abs(z-Grand(x))-3.4f,Abs(x+17+.26f*z)-1.53f);
            return Min(island,Min(channels,Abs(x-21-.19f*z)-1.61f));
        }
        if(Dutch)
        {
            float canals=Min(Abs(x+17),Min(Abs(x+2),Abs(x-15)))-2.18f;
            return Min(15+.06f*x-z,Min(canals,Abs(z+10)-1.78f));
        }
        return Persian ? 40 : Abs(z-River(x))-7.7f+.43f*Sin(.68f*x)+.19f*Sin(1.48f*x);
    }

    private float RegionalHeight(float x,float z)
    {
        float baseY=Flat?.76f:1.05f;
        float edge=Max(Abs(x),Abs(z));
        float hills=Mathf.SmoothStep(39,86,edge);
        float folds=Sin(x*.31f+z*.19f)+.57f*Cos(z*.39f-x*.11f)+.19f*Sin(x*1.14f+.31f*z);
        if(Dutch)baseY+=.14f*folds+hills*1.9f*(1+.42f*folds);
        if(!Flat)
        {
            float ridge=edge>37?RangeHeight(x+13,z-7):0;
            hills=Mathf.SmoothStep(39,63,edge);
            if(hills>0){
                // The outer avenue segments climb through low saddles.
                float dx=Abs(x-Mathf.Clamp((z+26)*6/64,-6,0)-Mathf.Clamp((z-11)*7/64,0,7));
                float dz=z-Mathf.Clamp((x+28)*5/57,-5,0)-Mathf.Clamp((x-29)*.1f,0,6);
                float pass=Min(Abs(dx-10),Abs(dx-24));
                pass=Min(pass,Min(Abs(dz+25),Min(Abs(dz+10),Min(Abs(dz-1),Abs(dz-14)))));
                if(!Persian)pass=Min(pass,Max(0,Abs(z-River(x))-8));
                float valley=Mathf.SmoothStep(1.32f,9.8f,pass);
                float distant=Mathf.SmoothStep(57,91,edge);
                ridge=Mathf.Lerp(1.85f+.27f*ridge,ridge,Mathf.Lerp(valley,1,distant));
                ridge+=distant*(4+9*Noise(.027f*x,.035f*z));
            }
            baseY+=.22f*Sin(.23f*x)*Cos(.26f*z)+hills*(Persian?1.16f:.81f)*ridge;
            baseY+=Mathf.SmoothStep(14,35,edge)*(.93f+.45f*folds);
        }
        return Max(-3,Min(baseY,Inland(x,z)*(Flat?2.5f:.61f)));
    }
    private Vector3 Surface(float x,float z) => site==CitySite.Izmir ? Ground(x,z) : new(x,RegionalHeight(x,z),z);
    private void Reserve(float x,float z,float w,float d) => reserved.Add(new(x-w/2,z-d/2,w,d));
    private void Avenue(float radius,params Vector2[] points)
    {
        for(int i=1;i<points.Length;i++) avenues.Add((points[i-1],points[i],radius));
    }
    private bool Available(Vector2 p,float w,float d)
    {
        var box=new Rect2(p-new Vector2(w,d)*.5f,new(w,d));
        if(reserved.Any(r=>r.Intersects(box)) || Inland(p.X,p.Y)<Max(w,d)*.57f+.48f)return false;
        return !avenues.Any(a=>Geometry2D.GetClosestPointToSegment(p,a.a,a.b).DistanceTo(p)<a.radius*.56f+Min(w,d)*.39f);
    }

    private void Landscape(ShaderMaterial land,ShaderMaterial water)
    {
        const int n=1024;
        byte[] depths=new byte[n*n];
        for(int j=0;j<n;j++)
        for(int i=0;i<n;i++)
            depths[j*n+i]=(byte)Math.Clamp(128+8*Inland((i+.5f)*.25f-128,(j+.5f)*.25f-128),0,255);
        using var bay=Image.CreateFromData(n,n,false,Image.Format.R8,depths);
        water.SetShaderParameter("bay",ImageTexture.CreateFromImage(bay));
        water.SetShaderParameter("regional",true);
        var mask=new byte[MaskSize*MaskSize*2];
        foreach(var (a,b,radius) in avenues)
        {
            int steps=(int)(a.DistanceTo(b)*10)+1;
            for(int i=0;i<=steps;i++)Stamp(mask,a.Lerp(b,(float)i/steps),radius,0);
        }
        using var field=Image.CreateFromData(MaskSize,MaskSize,false,Image.Format.Rg8,mask);
        field.GenerateMipmaps();
        land.SetShaderParameter("paths",ImageTexture.CreateFromImage(field));
        land.SetShaderParameter("path_span",(float)MaskSize/SamplesPerUnit);
        land.SetShaderParameter("regional",true);
        land.SetShaderParameter("region_id",(int)site);
        land.SetShaderParameter("city_tint",Persian?new Vector3(1.52f,1.13f,.88f):Dutch?new Vector3(.78f,1,.95f):Vector3.One);
        mesh.At(Vector3.Zero);
        // Stitch subdivided bank edges to the neighbouring unit-sized triangles.
        float BankHeight(float u,float v)
        {
            int a=(int)Round(u),b=(int)Round(v);
            int left=(int)Floor(u),top=(int)Floor(v);
            bool Coarse(int col,int row)=>Abs(Inland(col,row))>=2.1f;
            if(Abs(u-a)<.0001f && (Coarse(a-1,top)||Coarse(a,top)))
                return Mathf.Lerp(RegionalHeight(a,top),RegionalHeight(a,top+1),v-top);
            if(Abs(v-b)<.0001f && (Coarse(left,b-1)||Coarse(left,b)))
                return Mathf.Lerp(RegionalHeight(left,b),RegionalHeight(left+1,b),u-left);
            return RegionalHeight(u,v);
        }
        for(int x=-144;x<144;x++)
        for(int z=-144;z<144;z++)
        {
            float dist=Inland(x,z);
            if(dist< -2)continue;
            if(Abs(dist)<2.1f)
            {
                for(int i=0;i<3;i++)for(int j=0;j<3;j++)
                    mesh.TerrainCell(x+i/3f,z+j/3f,1/3f,BankHeight);
            }
            else mesh.TerrainCell(x,z,1,RegionalHeight);
        }
    }

    private void Crossing(float x,float z,float length,float angle)
    {
        mesh.At(new(x,Flat?.8f:1.1f,z),angle);
        Reserve(x,z,angle==0?2:length,angle==0?length:2);
        foreach(int side in new[]{-1,1})
            Lantern(new Vector3(x,.815f,z)+new Vector3(.816f*side,0,side*length*.49f).Rotated(Vector3.Up,angle),.86f);
        mesh.At(new(x,Flat?.8f:1.1f,z),angle);
        float Deck(float u)=>1.06f*(1-4*u*u/(length*length));
        for(int i=0;i<18;i++)
        {
            float a=length*(i/18f-.5f), b=a+length/18;
            var l=new Vector3(-.84f,Deck(a),a);
            var r=new Vector3(-.84f,Deck(b),b);
            var w=Vector3.Right*1.68f;
            mesh.Face(l,r,r+w,l+w,Stone,Masonry);
            foreach(int sign in new[]{-1,1})
            {
                Vector3 Edge(float u,float h)=>new(.8f*sign,Deck(u)+h,u);
                Vector3 Arch(float u)=>new(.84f*sign,-.85f+1.66f*Sqrt(Max(0,1-4*u*u/(length*length))),u);
                var outward=Vector3.Right*sign*.04f;
                var topA=Edge(a,.046f)+outward;var topB=Edge(b,.046f)+outward;
                mesh.Face(Arch(a),topA,topB,Arch(b),new("a69280"),Masonry);
                var lip=Vector3.Up*.148f;
                mesh.Face(Arch(a)+outward,Arch(a)+lip+outward,Arch(b)+lip+outward,Arch(b)+outward,
                    i%2==0?Stone:new("c5aa89"));
                if(sign>0)mesh.Face(Arch(a),Arch(b),Arch(b)-w,Arch(a)-w,Dark);
                mesh.Beam(Edge(a,.33f),Edge(b,.33f),.072f,Dark);
                mesh.Beam(Edge(a,.05f),Edge(a,.33f),.048f,Dark);
                if(i%3==0)mesh.Box(sign*.8f,Deck(a),a,.114f,.39f,.11f,Stone);
            }
        }
    }

    private void Belfry(float x,float z,float height,bool spire)
    {
        mesh.At(Surface(x,z));
        Reserve(x,z,4,4);
        mesh.Box(0,-.32f,0,2.1f,height,2.1f,new("a75e44"),Plaster);
        TowerFace(height);
        mesh.Box(0,height-.42f,0,2.47f,.35f,2.47f,Stone,Masonry);
        mesh.Box(0,height-.07f,0,1.93f,1.68f,1.93f,Dark);
        for(int i=-2;i<=2;i++)foreach(int sign in new[]{-1,1})
        {
            mesh.Box(i*.52f,height-.08f,sign*1.04f,.17f,1.74f,.19f,Stone);
            mesh.Box(sign*1.04f,height-.08f,i*.52f,.19f,1.74f,.17f,Stone);
        }
        mesh.Box(0,height+1.52f,0,2.56f,.35f,2.56f,Stone);
        mesh.At(Surface(x,z),PI/4);
        mesh.Ring(new(0,height+1.86f,0),1.72f,.09f,spire?4.1f:2.9f,new("42746e"),4);
        mesh.Beam(new(0,height+4.6f,0),new(0,height+(spire?6.7f:5.6f),0),.076f,Colors.Gold);
    }

    private void Facade(float x,float z,float w,float d,float angle)
    {
        mesh.At(Surface(x,z),angle);
        float h=Dutch?R(2.5f,4.1f):R(2.15f,3.45f);
        Color wall=Dutch?new Color("b16c4a").Darkened(R(0,.35f)):Tints[random.Next(Tints.Length)];
        if(Dutch && Sin(x*z)>.62f)wall=new("e3c89e");
        if(Dutch && Cos(x*2+z)>.77f)wall=new("778c88");
        mesh.Box(0,-.55f,0,w,h+.55f,d,wall,Dutch?10:Plaster);
        mesh.Box(0,-.27f,0,w+.04f,.57f,d+.05f,Stone,Masonry);
        mesh.Box(0,h-.16f,0,w+.17f,.15f,d+.21f,Dark);
        Shopfront(x,z,w,d,h,true);
        for(int i=0;i<3;i++)
        {
            mesh.Box(0,h*(i+1)/3-.083f,0,w+.08f,.073f,d+.08f,Stone);
            for(int j=-1;j<=1;j++)
            foreach(int sign in new[]{-1,1})
            {
                float u=w*.298f*j;
                float sill=i*h/3+.18f;
                bool lit=R()<.47f;
                if(i==0 && j==-1 && sign==1)continue;
                bool arch=Lagoon && i>0;
                Window(u,sill,sign*d/2,w*.186f,h*(arch?.148f:.19f),lit,arch);
            }
            foreach(int side in new[]{-1,1})
            for(int j=-1;j<=1;j++)
                mesh.Panel(new(side*(w/2+.018f),i*h/3+.19f,j*d*.31f+side*.19f),Vector3.Forward*side*.38f,h*.18f,Stone,22);
        }
        Entry(-w*.29f,d/2+.05f,.445f,.83f,Sin(x+z)>0?new("5d3930"):new("33544c"));
        if(Cos(x*3+z)>.03f)
        {
            float side=Cos(x)>0?.24f:-.24f;
            mesh.Box(w*side,h,d*.24f,.27f,1.18f,.28f,wall,10);
            if(fires.Count<20 && Sin(x*3-z)>.33f)
                fires.Add(Surface(x,z)+new Vector3(w*side,h+1.3f,d*.24f).Rotated(Vector3.Up,angle));
            mesh.Box(w*side,h+1.16f,d*.24f,.36f,.13f,.35f,Stone);
        }
        if(Lagoon && Sin(x+z)>.015f)Loggia(w,d,h);
        if(Dutch)
        {
            Gable(w,d,h,Sin(x*1.8f+z*.693f),wall);
            foreach(int sign in new[]{-1,1})
            {
                float a=sign*w*.53f;
                if(Sin(x*3+z)>.04f){
                    float u=sign*w*.32f;
                    mesh.Box(u,h+.23f,0,.46f,.49f,.59f,Stone);
                    mesh.Box(u+sign*.235f,h+.38f,0,.041f,.28f,.34f,Dark);
                    mesh.Box(u,h+.72f,0,.58f,.08f,.72f,new("41545b"));
                }
                var front=new Vector3(a,h,d*.49f);var back=new Vector3(a,h,-d*.49f);
                var peak=new Vector3(0,h+1,d*.49f);
                Color roof=Cos(x*2.7f+z)>.05f?new("af7964"):new("77868e");
                if(sign==-1)mesh.Face(back,front,peak,peak+back-front,roof,Tile);
                else mesh.Face(front,back,peak+back-front,peak,roof,Tile);
            }
        }
        else Roof(w+.13f,d+.16f,h);
    }

    private readonly List<(Vector3 center,CityMesh sails)> rotors=[];
    private void Mill(float x,float z)
    {
        Reserve(x,z,6,6);
        mesh.At(Surface(x,z),-.24f);
        mesh.Ring(Vector3.Zero,1.73f,1.02f,4.3f,Stone,12,Masonry);
        mesh.Ring(new(0,4.3f,0),1.38f,0,1.18f,Dark,8);
        for(int j=0;j<16;j++){
            float t=Tau*j/16;
            Vector3 Rim(float r,float h,float angle)=>new(r*Sin(angle),h,r*Cos(angle));
            mesh.Beam(Rim(1.45f,2.47f,t),Rim(1.92f,2.99f,t),.078f,Dark);
            mesh.Beam(Rim(1.92f,2.99f,t),Rim(1.92f,3.43f,t),.056f,Dark);
            mesh.Beam(Rim(1.92f,3.43f,t),Rim(1.92f,3.43f,t+PI/8),.054f,Wood);
            mesh.Face(Rim(1.04f,3,t),Rim(1.92f,3,t),Rim(1.92f,3,t+PI/8),Rim(1.04f,3,t+PI/8),Wood);
        }
        Entry(0,1.74f,.562f,1.13f,Wood);
        Window(0,1.62f,1.47f,.36f,.62f,false,true);
        mesh.Beam(new(0,3.92f,1.05f),new(0,3.92f,2.18f),.174f,Dark);
        var sails=new CityMesh();
        rotors.Add((Surface(x,z)+new Vector3(0,3.92f,2.18f).Rotated(Vector3.Up,-.24f),sails));
        sails.Oval(Vector3.Zero,new(.21f,.21f,.186f),Wood);
        for(int i=0;i<4;i++){
            var axis=Vector3.Up.Rotated(Vector3.Back,i*PI/2);
            var across=axis.Cross(Vector3.Back)*.54f+Vector3.Back*.117f;
            var tip=axis*3.67f;
            sails.Beam(Vector3.Zero,tip,.108f,Wood);
            sails.Beam(axis*.94f+across,tip+across,.04f,Wood);
            for(int j=0;j<9;j++){
                var a=tip-axis*(j*.3f);var b=a-axis*.3f;
                sails.Beam(a,a+across,.036f,Dark);
                sails.Face(a,b,b+across,a+across,j%3==0?new("b19e7a"):new("e1c89f"));
            }
        }
    }

    private void Arcade(float x,float z,int count,float yaw,Color wall,bool domes)
    {
        for(int i=0;i<count;i++)
        {
            float u=(i-(count-1)*.5f)*1.65f;
            float a=x+u*Cos(yaw), b=z-u*Sin(yaw);
            mesh.At(Surface(a,b),yaw);
            mesh.Box(0,-.5f,0,1.68f,2.43f,2.1f,wall,Plaster);
            mesh.Box(0,.1f,1.06f,1.12f,1.31f,.06f,Dark);
            mesh.Box(0,1.65f,1.06f,1.66f,.17f,.12f,domes?blueTile:Stone);
            for(int j=0;j<7;j++)
            {
                float t=j*PI/7;
                Vector3 Rim(float alpha)=>new(.57f*Cos(alpha),1.14f+.52f*Sin(alpha),1.11f);
                mesh.Beam(Rim(t),Rim(t+PI/7),.107f,Stone);
            }
            if(domes){
                Portal(0,.02f,-1.087f,.49f,1.03f);
                mesh.Box(0,1.69f,-1.069f,1.68f,.11f,.13f,blueTile);
            }
            mesh.Box(0,1.92f,0,1.72f,.18f,2.34f,Stone);
            if(domes)Cupola(0,2.08f,0,.71f,sandstone);
            else Roof(1.7f,2.45f,2.13f);
        }
    }

    private void Basin()
    {
        mesh.At(new(0,1.38f,0));
        mesh.Box(0,-.61f,0,2.87f,.56f,18.48f,sandstone,Masonry);
        foreach(int sign in new[]{-1,1}){
            for(int j=-9;j<9;j++){
                mesh.Box(sign*1.304f,-.086f,j+.5f,.22f,.16f,.988f,Stone);
                mesh.Box(sign*1.396f,-.224f,j+.5f,.074f,.128f,.991f,blueTile);
            }
            mesh.Box(0,-.086f,sign*9.11f,2.82f,.16f,.22f,Stone);
        }
        mesh.Face(new(-1.2f,0,9),new(1.2f,0,9),new(1.2f,0,-9),new(-1.2f,0,-9),White,27);
        for(int j=-1;j<=1;j++){
            float z=j*5.45f;
            mesh.Ring(new(0,-.1f,z),.43f,.34f,.19f,Stone,20);
            mesh.Ring(new(0,.09f,z),.34f,.13f,.18f,sandstone,20);
            mesh.Ring(new(0,.27f,z),.13f,.075f,.26f,blueTile,16);
            mesh.Ring(new(0,.53f,z),.11f,.36f,.124f,Stone,24);
            mesh.Ring(new(0,.654f,z),.36f,.36f,.058f,sandstone,24);
            mesh.Ring(new(0,.71f,z),.36f,0,.011f,blueTile,24);
            for(int k=0;k<8;k++){
                Vector3 radial=new(Cos(k*PI/4),0,Sin(k*PI/4));
                Vector3 Jet(float t)=>new Vector3(0,.719f+.43f*t-1.149f*t*t,z)+radial*(.06f+.65f*t);
                for(int s=0;s<12;s++){
                    var a=Jet(s/12f);var b=Jet((s+1)/12f);
                    var width=radial.Cross(Vector3.Up)*.012f;
                    mesh.Face(a-width,a+width,b+width,b-width,White,28);
                }
            }
        }
    }

    private void Square()
    {
        Reserve(0,-3,23,39);
        for(int sign=-1;sign<=1;sign+=2)
        {
            Arcade(sign*8,-3,18,-sign*PI/2,sandstone,true);
            Arcade(sign*5.7f,12,4,PI,sandstone,true);
            mesh.At(Surface(sign*9,0));
            mesh.Box(0,-.57f,0,4.7f,4.2f,5,sandstone,Plaster);
            for(int k=-1;k<=1;k++)Portal(k*1.43f,0,2.525f,.51f,1.93f);
            mesh.Box(0,3.24f,0,4.85f,.15f,5.12f,blueTile);
            mesh.Box(0,3.48f,0,4.98f,.17f,5.25f,Stone);
            Cupola(0,3.64f,0,2.3f,sign==1?new("bb914c"):blueTile);
            for(int i=-5;i<=5;i++)Tree(sign*5.65f,i*2.1f,R(.64f,.88f));
        }
        mesh.At(Surface(0,-17));
        mesh.Box(0,-1,0,9,4.5f,7,sandstone,Masonry);
        mesh.Ring(new(0,3.5f,0),2.79f,2.79f,1.6f,blueTile,24);
        mesh.Dome(new(0,5.1f,0),3.15f,2.92f,blueTile,true);
        mesh.Ring(new(0,9.45f,0),.11f,.018f,.66f,new("cb9e4f"),12);
        mesh.Box(0,0,3.54f,5.4f,5.7f,.86f,blueTile);
        Portal(0,0,3.995f,1.76f,3.1f);
        foreach(int sign in new[]{-1,1}){
            mesh.Box(2.54f*sign,0,4,.093f,5.66f,.12f,sandstone);
            mesh.Box(1.98f*sign,0,4,.064f,3.13f,.13f,sandstone);
            for(int i=0;i<14;i++)
                mesh.Panel(new(sign*2.234f-.17f,.21f+i*.37f,4.04f),Vector3.Right*.34f,.34f,blueTile,26);
        }
        mesh.Box(0,5.65f,3.57f,5.67f,.16f,.99f,sandstone);
        foreach(int sign in new[]{-1,1})
        {
            mesh.Ring(new(sign*3.75f,0,3.11f),.56f,.32f,8.5f,blueTile,12);
            for(int i=0;i<7;i++)mesh.Ring(new(sign*3.75f,1+i,3.11f),.56f-i*.03f,.56f-i*.03f,.11f,sandstone,12);
            Cupola(sign*3.75f,8.48f,3.11f,.52f,Colors.Gold);
        }
        Basin();
        for(int i=-4;i<=4;i++)
        foreach(int sign in new[]{-1,1})
        {
            if(i==0)continue;
            mesh.At(Surface(sign*4.1f,i*2.28f),sign*PI/2);
            mesh.Box(0,0,0,1.51f,.54f,.81f,Wood);
            foreach(int end in new[]{-1,1})
                mesh.Box(end*.7f,0,0,.06f,1.4f,.06f,Wood);
            for(int j=0;j<10;j++){
                float a=j*.17f-.85f,b=a+.17f;
                Vector3 Cloth(float u,float v)=>new(u,1.56f-.32f*Abs(v)-.14f*Cos(1.84f*u),v);
                foreach(int side in new[]{-1,1}){
                    Color trim=i%3==0?new("903920"):i%3==1?new("4c7169"):new("c4924a");
                    mesh.Face(Cloth(a,0),Cloth(b,0),Cloth(b,.73f*side),Cloth(a,.73f*side),j%5==0?trim:new Color("ddbf8e"));
                    mesh.Beam(Cloth(a,.73f*side),Cloth(b,.73f*side),.04f,trim);
                }
            }
            for(int k=-2;k<=2;k++)Wares(k*.26f,.54f,0,k+8+i,.14f);
        }
        Avenue(4,new(-3.8f,-12),new(-3.8f,13));
        Avenue(4,new(3.8f,-12),new(3.8f,13));
    }

    private void RiverFort()
    {
        Reserve(12,-3,15,14);
        for(int i=0;i<4;i++)
        {
            float a=i*PI/2;
            float x=12+5*Sin(a),z=-3+5*Cos(a);
            mesh.At(Surface(x,z),a);
            mesh.Box(0,-1,0,10,4.6f,1.35f,new("be8860"),Masonry);
            for(int j=-7;j<=7;j++)mesh.Box(j*.68f,3.6f,0,.4f,.45f,1.2f,sandstone);
            mesh.Ring(new(5,-1,0),1.95f,1.62f,5.54f,new("b17f5a"),16,Masonry);
            mesh.Ring(new(5,4.52f,0),1.77f,1.77f,.36f,Stone,16);
            Cupola(5,4.88f,0,1.44f,sandstone);
        }
        mesh.At(Surface(12,2));
        mesh.Box(0,0,.69f,2.1f,2.84f,.14f,Dark);
        mesh.Box(0,2.83f,.72f,3,.25f,.83f,Stone);
        for(int i=-4;i<=4;i++)
        {
            float x=i*5.35f-5;
            float z=River(x)-9.05f;
            Wharf(x,R(4.3f,7.8f),z);
            Reserve(x,z-1.42f,4.85f,3.9f);
            if(x<5)House(x,z-1.85f,-.14f,4.12f,2.75f,false,true);
        }
        Mosque(-15,-12);
        Reserve(-15,-12,8,9);
    }

    private void Landmarks()
    {
        if(Lagoon)
        {
            Reserve(5,-10,21,13);
            Avenue(7,new(-3,-7),new(13,-7));
            Arcade(4,-13,10,0,Stone,false);
            Arcade(13,-9,5,-PI/2,Stone,false);
            Belfry(9,-4.6f,9,false);
            LagoonSanctuary();
            Piazza();
            // Preserve the surrounding lots when replacing the five old roof modules.
            for(int k=0;k<5;k++){random.Next(RoofPalette.Length);R();R();R();}
            foreach(float x in new[]{-29f,-5f,13f,32f})Crossing(x,Grand(x),10.4f,0);
            foreach(float z in new[]{-20f,12f})
            {
                Crossing(-17-.26f*z,z,5.43f,PI/2);
                Crossing(21+.19f*z,z,5.37f,PI/2);
            }
            foreach(float x in new[]{-36,-29,-17,-9,1,10,18,31})Wharf(x,4.3f,19.54f+1.9f*Sin(.19f*x));
        }
        else if(Dutch)
        {
            foreach(float x in new[]{-17f,-2f,15f})foreach(float z in new[]{-20f,0f,10f})Crossing(x,z,6.6f,PI/2);
            foreach(float x in new[]{-24f,-9f,8f,26f})Crossing(x,-10,6,0);
            Belfry(5,-5,7,true);
            Reserve(8,-5,8,5);
            House(9,-5,0,5.8f,3.72f,true,true);
            Mill(-29,-17); Mill(-39,-9); Mill(27,-21);
            foreach(float x in new[]{-34,-24,-11,4,11,21,31})Wharf(x,6.8f,14+.06f*x);
        }
        else if(Persian)Square();
        else RiverFort();
    }

    private void Neighbourhoods()
    {
        float width=Flat?2.49f:3.1f, depth=Flat?3.55f:3.89f;
        for(int row=-9;row<=6;row++)
        for(int col=-17;col<=17;col++)
        {
            float x=col*width+R(-.12f,.12f),z=row*depth+R(-.24f,.24f);
            if(Lagoon)z+=.68f*Sin(x*.2f);
            if(!Flat){x+=.6f*Sin(row*.76f);z+=.67f*Cos(col*.68f);}
            if(Abs(x)>43 || z>20 || (site==CitySite.Surat && z>River(x)-10))continue;
            var p=new Vector2(x,z);
            float radius=new Vector2(x/43,(z+5)/33).Length();
            if(radius>1.14f || !Available(p,width-.24f,depth-.68f))continue;
            if(R()<.035f+Max(0,radius-.79f)*(Flat?.65f:1.15f))
            {
                if(!Lagoon || R()<.35f)Tree(x,z,R(.72f,1.31f));
                continue;
            }
            float yaw=Flat?R(-.065f,.065f):R(-.18f,.18f);
            if(Flat)Facade(x,z,width-R(.21f,.43f),depth-R(.79f,1.15f),yaw);
            else if(Persian)
            {
                mesh.At(Surface(x,z),yaw);
                float h=R(1.15f,2.85f);
                Color clay=sandstone.Darkened(R(0,.33f));
                mesh.Box(0,-.51f,0,2.64f,h+.51f,2.69f,clay,Plaster);
                mesh.Box(0,h,0,2.72f,.14f,2.78f,clay);
                for(int j=-1;j<=1;j+=2)
                {
                    mesh.Box(0,h+.11f,j*1.31f,2.71f,.21f,.12f,clay);
                    mesh.Box(j*1.3f,h+.11f,0,.12f,.21f,2.57f,clay);
                }
                Shopfront(x,z,2.64f,2.69f,h,false);
                Entry(0,1.387f,.58f,1.05f,Wood);
                mesh.Box(0,1.15f,1.45f,.98f,.083f,.46f,Wood);
                if(h>1.92f)foreach(int side in new[]{-1,1})
                    mesh.Box(side*1.33f,1.04f,0,.045f,.52f,.37f,Dark);
                if(Sin(x+z)>.81f)Pennant(-.97f,h+.22f,.92f);
                if(Sin(x+z)>.37f)mesh.Box(.78f,h+.08f,-.79f,.69f,.71f,.73f,clay,Plaster);
                for(int i=-1;i<=1;i+=2)Window(i*.86f,.46f,1.35f,.36f,.44f,true,h>1.35f);
                if(R()<.34f)Cupola(0,h+.11f,0,.87f,clay);
            }
            else House(x,z,yaw,2.45f,2.72f,R()<.62f);
            Reserve(x,z,width-.3f,depth-.8f);
        }
        if(Lagoon)return;
        for(int i=0;i<640;i++)
        {
            float x=R(-68,68),z=R(-56,37);
            if(z< -34 && (x< -20 || x>14) || z>26 && !Flat)continue;
            if(Available(new(x,z),1.45f,1.45f) && (!Persian || R()<.51f))Tree(x,z,R(.52f,1.41f));
        }
        for(int i=0;i<28;i++)
        {
            float x=R(-63,63),z=R(-55,-14);
            if(Abs(x)<36 && z> -31)continue;
            for(int j=0;j<22;j++)
            {
                var p=new Vector2(x+R(-5,5),z+R(-3,3));
                if(Available(p,1,1) && !(p.Y< -34 && p.X is >-37 and <34))
                    Tree(p.X,p.Y,R(.47f,1.25f));
            }
        }
    }

    public void BuildRegion(CitySite id,Node parent,ShaderMaterial land,ShaderMaterial water,Material leaf,
        List<MeshInstance3D> visitingBoats)
    {
        site=id;
        Landmarks();
        if(!Lagoon)
        {
            foreach(float x in new[]{-24f,-10f,10f,24f})
                Avenue(1.48f,new(x-6,-90),new(x,-26),new(x,11),new(x+7,75));
            foreach(float z in new[]{-25f,-10f,1f,14f})
                Avenue(1.6f,new(-85,z-5),new(-28,z),new(29,z),new(89,z+6));
        }
        if(Flat)Quays();
        if(Dutch){
            Bazaar(-9,12.3f,-.06f,4);
            Bazaar(6,13.2f,-.06f,4);
            Bazaar(22,14.1f,-.06f,5);
        }
        if(Lagoon){
            Bazaar(-9,17.3f,0,4);
            Bazaar(6,19,0,5);
            Bazaar(28,16.8f,0,4);
        }
        Landscape(land,water);
        Neighbourhoods();
        if(!Flat)
        {
            Cropland(-36,-22,-41,-35,1);
            Cropland(16,34,-44,-36,3);
            Cropland(-42,-31,28,38,2);
            Cropland(-28,-12,28,38,4);
            Cropland(6,22,29,38,0);
        }
        if(!Persian)
        {
            var contacts=new Vector4[12];
            int count=0;
            void Moor(BoatKind kind,float x,float z,float angle,float size)
            {
                var boat=MakeBoat(parent,land,kind);
                visitingBoats.Add(boat);
                boat.Position=new(x,0,z);
                boat.Scale=Vector3.One*size;
                boat.Rotation=new(0,angle,0);
                contacts[count++]=WaterContact(boat,kind);
            }
            if(Lagoon)
            {
                Moor(BoatKind.Fluyt,17,29,.79f,.84f);
                Moor(BoatKind.Lateen,-9,28,1.8f,1);
                Moor(BoatKind.Lighter,1,26,1.18f,.92f);
                Moor(BoatKind.Gondola,-12,Grand(-12),1.42f,.87f);
                Moor(BoatKind.Gondola,4,Grand(4),1.03f,1);
                Moor(BoatKind.Gondola,25,Grand(25),2.05f,.78f);
                Moor(BoatKind.Gondola,19.1f,-10,.17f,.8f);
            }
            else if(Dutch)
            {
                Moor(BoatKind.Fluyt,-14,23,1.03f,.95f);
                Moor(BoatKind.Fluyt,9,27,.36f,.74f);
                Moor(BoatKind.Lateen,-31,22,1.71f,.98f);
                Moor(BoatKind.Lighter,-2,4,.04f,.85f);
                Moor(BoatKind.Lighter,15,-5,.01f,.92f);
                Moor(BoatKind.Lighter,-16,-14,0,.74f);
            }
            else
            {
                Moor(BoatKind.Dhow,-26,River(-26)+2.5f,1.49f,.77f);
                Moor(BoatKind.Lighter,-17,River(-17)-1,1.65f,.84f);
                Moor(BoatKind.Dhow,-4,River(-4)+2,1.14f,1.03f);
                Moor(BoatKind.Lateen,9,River(9)+3,1.23f,.74f);
                Moor(BoatKind.Lighter,19,River(19),.41f,.82f);
                Moor(BoatKind.Dhow,32,River(32),1.93f,.85f);
            }
            water.SetShaderParameter("moorings",contacts);
            water.SetShaderParameter("boat_count",count);
            water.SetShaderParameter("canals",Flat);
        }
        foreach(var (center,sails) in rotors){
            var rotor=sails.Finish(parent,land,"Sails");
            rotor.Position=center;
            rotor.Rotation=new(0,-.24f,center.X);
            rotor.CreateTween().SetLoops().TweenProperty(rotor,"rotation:z",Tau,18+Abs(center.X)*.14f).AsRelative();
        }
        Wildlands();
        StreetLighting();
        LampMap(land,water);
        mesh.Finish(parent,land,id.ToString());
        ApplyDistrictMap(land);
        Traffic(parent,land);
        Smoke(parent);
        leaves.Finish(parent,leaf,"Trees");
    }
}
