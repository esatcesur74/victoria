using Godot;
using static System.MathF;
namespace Victoria;

// The townspeople. Each region has its own dress; a figure is one of a few modelled bodies whose cloth takes
// a colour of its own. Some stand and talk, the rest walk up and down their street.
internal sealed partial class Port
{
    private enum Dress { Robe, Labourer, Porter, Veiled, Burgher, Skirt, Senator, Dhoti, Jama, Sari, Basket, Child }
    private enum Limbs { Still, LeftLeg, RightLeg, LeftArm, RightArm }
    private sealed class Passer
    {
        public required Vector3[] Path;
        public int Slot;
        public float Along,Speed,Side,Size;
        public required MultiMesh Crowd;
    }
    private readonly record struct Soul(Vector3 Place,float Yaw,float Size,Color Cloth,bool Walks,Vector3[]? Path,float From,float Side);
    private readonly Dictionary<Dress,List<Soul>> folk=[];
    private readonly List<Passer> passers=[];
    private readonly Random fate=new(1602);
    private float F(float a=0,float b=1)=>a+(b-a)*fate.NextSingle();

    private static readonly Color Skin=new("b58560",0),Umber=new("8a5a3c",0),Pale=new("d3a583",0),Hair=new("241a14",0),Linen=new("d9cfb8",0),Leather=new("3a271b",0);

    private Dress Attire()
    {
        float r=F();
        return site switch
        {
            CitySite.Venice=>r<.22f?Dress.Senator:r<.48f?Dress.Labourer:r<.60f?Dress.Porter:r<.86f?Dress.Skirt:r<.92f?Dress.Burgher:Dress.Child,
            CitySite.Amsterdam=>r<.36f?Dress.Burgher:r<.52f?Dress.Labourer:r<.62f?Dress.Porter:r<.92f?Dress.Skirt:Dress.Child,
            CitySite.Isfahan=>r<.52f?Dress.Robe:r<.64f?Dress.Labourer:r<.73f?Dress.Porter:r<.92f?Dress.Veiled:Dress.Child,
            CitySite.Surat=>r<.22f?Dress.Jama:r<.50f?Dress.Dhoti:r<.60f?Dress.Porter:r<.68f?Dress.Basket:r<.92f?Dress.Sari:Dress.Child,
            _=>r<.40f?Dress.Robe:r<.60f?Dress.Labourer:r<.72f?Dress.Porter:r<.91f?Dress.Veiled:Dress.Child
        };
    }
    private Color Dye(Dress dress)
    {
        Color[] set=dress switch
        {
            Dress.Senator=>[new("2a2526"),new("5c1f22"),new("33262c"),new("6d2a24"),new("1f2229")],
            Dress.Burgher=>[new("24211f"),new("2d2a2c"),new("3b3128"),new("2b3440"),new("4a3a2c")],
            Dress.Skirt=>site==CitySite.Venice?[new("7a2f2a"),new("8a6a34"),new("3a4a5e"),new("5a4a3a"),new("6d3d4a"),new("44553f")]:[new("33333c"),new("5a3a30"),new("3c4a56"),new("6a4a34"),new("44403a")],
            Dress.Veiled=>site==CitySite.Isfahan?[new("e0d8c6"),new("cfc4ac"),new("5b4f66"),new("3b3f55")]:[new("4a4038"),new("6b3f3a"),new("3f4e58"),new("cdbfa2"),new("55604a")],
            Dress.Sari=>[new("b03a2c"),new("d08a2e"),new("8a2f55"),new("3f7a5c"),new("d9b648"),new("4a5a94"),new("e6dcc6")],
            Dress.Jama or Dress.Dhoti=>[new("e9e2d2"),new("ded3bb"),new("efe9dc"),new("e2cfa4"),new("c9a262"),new("b9c4bf")],
            Dress.Labourer or Dress.Porter or Dress.Basket=>site==CitySite.Surat?[new("e3dac6"),new("cbb48c"),new("b98a58")]:[new("8a7250"),new("5f6d74"),new("76543a"),new("a0906e"),new("596348"),new("7c4334")],
            Dress.Child=>[new("a88a5a"),new("6f7f86"),new("94503c"),new("c8baa0")],
            _=>site==CitySite.Isfahan?[new("39608a"),new("a8683a"),new("7d8a55"),new("8a3f3a"),new("c0a05a"),new("5a7f82"),new("d5c9ae")]:[new("7a3328"),new("34506c"),new("5b4a34"),new("8f7a48"),new("3f5a42"),new("b7a686"),new("6a2f3a"),new("2f4a4e")]
        };
        var c=set[fate.Next(set.Length)];float v=F(-.12f,.12f);
        return v>0?c.Lightened(v):c.Darkened(-v);
    }

    private void Person(float x,float z,float y=0)=>Stand(Surface(x,z)+Vector3.Up*y,F(0,Tau),Attire());
    private void Stand(Vector3 at,float yaw,Dress dress)=>Enrol(dress,new(at,yaw,F(.93f,1.06f)*(dress==Dress.Child?.66f:1),Dye(dress),false,null,0,0));
    private void Enrol(Dress dress,Soul soul)
    {
        if(!folk.TryGetValue(dress,out var list))folk[dress]=list=[];
        list.Add(soul);
    }

    // Somebody on their way along the street, if it stays dry and level for a few houses; otherwise they stand.
    private void Stroll(Vector2[] line,int at,float half)
    {
        int lo=at,hi=at;
        bool Way(int i)=>DryLand(line[i].X,line[i].Y)>.15f;
        float Rise(int a,int b)=>Abs(Surface(line[a].X,line[a].Y).Y-Surface(line[b].X,line[b].Y).Y);
        while(lo>0&&at-lo<34&&Way(lo-1)&&Rise(lo-1,lo)<.32f)lo--;
        while(hi<line.Length-1&&hi-at<34&&Way(hi+1)&&Rise(hi,hi+1)<.32f)hi++;
        float side=F(-half,half)*.72f;
        if(hi-lo<7||F()<.30f)
        {
            var t=(line[Math.Min(at+1,line.Length-1)]-line[Math.Max(at-1,0)]).Normalized().Orthogonal()*side;
            Person(line[at].X+t.X,line[at].Y+t.Y);
            // People rarely stand alone.
            for(int k=0;k<2&&F()<.45f;k++)Person(line[at].X+t.X+F(-.2f,.2f),line[at].Y+t.Y+F(-.2f,.2f));
            return;
        }
        var path=new Vector3[hi-lo+1];
        for(int i=lo;i<=hi;i++)path[i-lo]=Surface(line[i].X,line[i].Y);
        var dress=Attire();
        Enrol(dress,new(path[at-lo],0,F(.93f,1.06f)*(dress==Dress.Child?.66f:1),Dye(dress),true,path,F(0,path.Length-1.01f),Abs(side)+.05f));
    }

    private void FinishFolk(Node parent,ShaderMaterial land)
    {
        if(folk.Count==0)return;
        var cloth=new ShaderMaterial{Shader=GD.Load<Shader>("res://Art/folk.gdshader")};
        foreach(var name in new[]{"skylight","lanterns"})cloth.SetShaderParameter(name,land.GetShaderParameter(name));
        shared[$"folk{site}"]=cloth;cloth.SetShaderParameter("twilight",twilight);
        var group=new Node3D{Name="Folk"};parent.AddChild(group);
        var town=mesh;
        foreach(var (dress,souls) in folk)
        {
            Mesh Body(bool rough)
            {
                mesh=new CityMesh();sketch=rough;
                Figure(dress);
                var body=mesh.Finish(group,cloth,dress.ToString());
                var shape=body.Mesh;
                body.Free();
                return shape;
            }
            var (fine,plain)=(Body(false),Body(true));
            var many=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,UseCustomData=true,Mesh=plain,InstanceCount=souls.Count};
            crowds.Add((many,fine,plain));
            for(int i=0;i<souls.Count;i++)
            {
                var s=souls[i];
                many.SetInstanceTransform(i,new(new Basis(Vector3.Up,s.Yaw).Scaled(Vector3.One*s.Size),s.Place));
                many.SetInstanceColor(i,Colors.White);   // without it the compatibility renderer multiplies by black
                many.SetInstanceCustomData(i,new(s.Cloth.R,s.Cloth.G,s.Cloth.B,F(.02f,.95f)+(s.Walks?1:0)));
                if(s.Path!=null)passers.Add(new(){Path=s.Path,Slot=i,Along=s.From,Speed=F(.52f,.74f)*(fate.Next(2)*2-1),Side=s.Side,Size=s.Size,Crowd=many});
            }
            group.AddChild(new MultiMeshInstance3D{Name=dress.ToString(),Multimesh=many,MaterialOverride=cloth,CustomAabb=new(new(-90,-5,-90),new(180,60,180))});
        }
        mesh=town;sketch=false;folk.Clear();
        Walk(0);
    }

    // From further off a person is a dozen pixels tall, and a figure of a quarter of the faces looks the same.
    private const float Recognise=50;
    private readonly List<(MultiMesh Stand,Mesh Fine,Mesh Plain)> crowds=[];
    private bool sketch,recognised;
    public void Regard(float distance)
    {
        bool close=distance<Recognise;
        if(close==recognised)return;
        recognised=close;
        foreach(var (stand,fine,plain) in crowds)stand.Mesh=close?fine:plain;
    }

    // Moves everyone who is under way. Path points stand half a unit apart, so speed is in points per second.
    public void Walk(float delta)
    {
        foreach(var p in passers)
        {
            p.Along+=p.Speed*delta;
            float end=p.Path.Length-1.001f;
            if(p.Along<=0||p.Along>=end){p.Along=Mathf.Clamp(p.Along,0,end);p.Speed=-p.Speed;}
            int i=(int)p.Along;float t=p.Along-i;
            // Headings turn gradually from one stretch to the next.
            Vector3 Stretch(int k){k=Math.Clamp(k,0,p.Path.Length-2);return p.Path[k+1]-p.Path[k];}
            var heading=(t<.5f?Stretch(i-1).Lerp(Stretch(i),t+.5f):Stretch(i).Lerp(Stretch(i+1),t-.5f))*Sign(p.Speed);
            heading.Y=0;heading=heading.Normalized();
            var place=p.Path[i].Lerp(p.Path[i+1],t)+new Vector3(-heading.Z,0,heading.X)*p.Side;
            p.Crowd.SetInstanceTransform(p.Slot,new(new Basis(Vector3.Up,Atan2(-heading.Z,heading.X)).Scaled(Vector3.One*p.Size),place));
        }
    }

    // A tapering tube through elliptical rings. A is the half width across, B the half depth in the plane of the bend.
    private void Tube(Color tint,int part,int sides,params (Vector3 P,float A,float B)[] rings)
    {
        if(sketch)
        {
            sides=Math.Max(3,(sides+1)/2);
            if(rings.Length>3)rings=[..rings.Where((_,k)=>k%2==0||k==rings.Length-1)];
        }
        Vector3 Heading(int k)=>(rings[Math.Min(k+1,rings.Length-1)].P-rings[Math.Max(k-1,0)].P).Normalized();
        (Vector3 P,Vector3 N) Point(int k,int i)
        {
            var d=Heading(k);var across=d.Cross(Vector3.Up);
            across=across.Length()<.25f?Vector3.Back:across.Normalized();
            across=(across-d*across.Dot(d)).Normalized();var other=d.Cross(across);
            float t=Tau*i/sides;var (p,a,b)=rings[k];
            float taper=k==0?rings[0].A-rings[1].A:k==rings.Length-1?rings[k-1].A-rings[k].A:(rings[k-1].A-rings[k+1].A)*.5f;
            float run=Max(.004f,k==0?rings[0].P.DistanceTo(rings[1].P):rings[k-1].P.DistanceTo(rings[k].P));
            var n=(across*(Cos(t)*b)+other*(Sin(t)*a)).Normalized()+d*Mathf.Clamp(taper/run,-1.5f,1.5f);
            return(p+across*(a*Cos(t))+other*(b*Sin(t)),n.Normalized());
        }
        for(int k=0;k+1<rings.Length;k++)
        for(int i=0;i<sides;i++)
        {
            var (a,na)=Point(k,i);var (b,nb)=Point(k,i+1);var (c,nc)=Point(k+1,i+1);var (d,nd)=Point(k+1,i);
            mesh.Smooth(a,b,c,d,na,nb,nc,nd,new(i/(float)sides,k),new((i+1)/(float)sides,k+1),tint,part);
        }
    }
    private static (Vector3,float,float) At(float y,float width,float depth,float x=0,float z=0)=>(new(x,y,z),width,depth);

    // Alpha 1 marks cloth that takes the colour of its wearer.
    private void Figure(Dress dress)
    {
        var own=new Color(1,1,1,1);var dark=new Color(.62f,.62f,.62f,1);
        bool europe=site is CitySite.Venice or CitySite.Amsterdam;
        var skin=site switch{CitySite.Surat=>Umber,CitySite.Amsterdam or CitySite.Venice=>Pale,_=>Skin};
        var sash=new Color(site==CitySite.Isfahan?"b08a3a":site==CitySite.Surat?"a03a2a":"8a3428",0);

        void Leg(int s,Color hose,Color shoe,float loose=0)
        {
            var part=s<0?(int)Limbs.LeftLeg:(int)Limbs.RightLeg;
            Tube(hose,part,5,At(.030f,.012f+loose*.3f,.013f+loose*.3f,0,s*.024f),At(.075f,.016f+loose,.017f+loose,-.003f,s*.025f),At(.125f,.019f+loose,.021f+loose,.003f,s*.025f),At(.215f,.027f+loose*.5f,.031f+loose*.5f,0,s*.022f));
            Tube(shoe,part,5,(new(-.016f,.012f,s*.025f),.010f,.011f),(new(.012f,.014f,s*.026f),.013f,.013f),(new(.042f,.008f,s*.028f),.008f,.007f),(new(.050f,.010f,s*.028f),.002f,.002f));
        }
        void Arm(int s,Color sleeve,float loose=0,bool raised=false,bool bare=false)
        {
            var part=raised?0:s<0?(int)Limbs.LeftArm:(int)Limbs.RightArm;
            var shoulder=new Vector3(0,.336f,s*.044f);
            var elbow=raised?new Vector3(.030f,.375f,s*.082f):new Vector3(-.008f,.268f,s*.064f);
            var wrist=raised?new Vector3(.016f,.440f,s*.050f):new Vector3(.030f,.218f,s*.058f);
            Tube(sleeve,part,5,(shoulder+Vector3.Up*.010f,.010f,.010f),(shoulder,.019f,.021f),(elbow,.016f+loose,.017f+loose),(wrist,.012f+loose*1.6f,.013f+loose*1.6f));
            if(bare)return;
            var hand=(wrist-elbow).Normalized();
            Tube(skin,part,5,(wrist-hand*.006f,.009f,.009f),(wrist+hand*.012f,.011f,.008f),(wrist+hand*.028f,.005f,.004f));
        }
        void Head(bool beard,Color? hair=null)
        {
            Tube(skin,0,7,At(.350f,.014f,.014f),At(.372f,.013f,.014f,.002f),At(.382f,.019f,.022f,.005f),At(.402f,.023f,.026f,.003f),At(.422f,.022f,.025f,.001f),At(.436f,.012f,.014f),At(.439f,.002f,.002f));
            Tube(skin,0,4,(new(.026f,.405f,0),.004f,.003f),(new(.034f,.395f,0),.005f,.004f),(new(.027f,.391f,0),.003f,.002f));
            if(beard)Tube(Hair,0,6,At(.362f,.008f,.006f,.022f),At(.374f,.016f,.014f,.018f),At(.388f,.021f,.020f,.010f),At(.394f,.019f,.017f,.006f));
            if(hair is Color h)Tube(h,0,8,At(.386f,.021f,.018f,-.010f),At(.404f,.026f,.026f,-.006f),At(.426f,.025f,.027f,-.003f),At(.441f,.013f,.014f),At(.444f,.002f,.002f));
        }
        void Turban(Color cloth,float size=1,Color? cap=null)
        {
            Tube(cloth,0,10,At(.408f,.024f,.027f,-.003f),At(.417f,.034f*size,.037f*size,-.003f),At(.431f,.040f*size,.043f*size,-.004f),At(.446f,.036f*size,.038f*size,-.004f),At(.455f,.018f,.019f,-.004f),At(.457f,.004f,.004f,-.004f));
            Tube(cap??cloth,0,7,At(.448f,.017f,.017f,-.004f),At(.466f,.013f,.013f,-.004f),At(.472f,.003f,.003f,-.004f));
        }
        void Torso(Color coat,float belly=0,float hem=.190f)=>
            Tube(coat,0,8,At(hem,.041f,.034f+belly*.5f),At(.235f,.037f,.029f+belly,belly*.4f),At(.285f,.043f,.032f+belly*.6f,belly*.2f),At(.325f,.047f,.032f),At(.346f,.040f,.026f),At(.358f,.018f,.017f),At(.362f,.010f,.010f));
        void Gown(Color cloth,float hem,float flare)=>
            Tube(cloth,0,10,At(hem,.050f+flare,.046f+flare),At(.105f,.047f+flare*.55f,.041f+flare*.55f),At(.180f,.043f+flare*.12f,.036f+flare*.12f),At(.242f,.036f,.029f));
        void Belt(Color tone,float y=.236f)=>Tube(tone,0,8,At(y-.012f,.040f,.033f),At(y,.042f,.035f),At(y+.012f,.039f,.032f));

        switch(dress)
        {
            case Dress.Robe:
                foreach(int s in new[]{-1,1}){Leg(s,Linen,new("7a2c20",0));Arm(s,own,.006f);}
                Gown(own,.045f,.010f);Torso(own,.004f);Belt(sash);
                // The under-robe shows where the kaftan falls open.
                Tube(Linen,0,5,(new(.036f,.340f,0),.006f,.004f),(new(.037f,.290f,0),.009f,.003f),(new(.036f,.240f,0),.008f,.003f));
                Tube(Linen,0,5,(new(.044f,.215f,0),.006f,.004f),(new(.056f,.110f,0),.013f,.004f),(new(.061f,.050f,0),.018f,.004f));
                Head(true);Turban(new("e4dccb",0),site==CitySite.Isfahan?1.18f:1.08f,new(site==CitySite.Isfahan?"a03a2a":"8a2c22",0));break;
            case Dress.Labourer:
            case Dress.Porter:
                bool south=site==CitySite.Surat;
                foreach(int s in new[]{-1,1}){Leg(s,south?skin:europe?new("4d4538",0):new("7d725c",0),south?skin:Leather,europe?.002f:.007f);Arm(s,south?skin:own,.003f,dress==Dress.Porter);}
                if(!south&&!europe)Tube(new("7d725c",0),0,10,At(.120f,.044f,.036f),At(.165f,.049f,.040f),At(.215f,.040f,.033f));
                if(south)Gown(own,.105f,-.002f);
                Torso(south?skin:own,0,.180f);Belt(south?new("d9cfb8",0):europe?Leather:sash,.225f);
                Head(!europe,europe?Hair:null);
                if(site==CitySite.Amsterdam)Tube(new("5a4a38",0),0,9,At(.418f,.031f,.034f),At(.430f,.032f,.035f),At(.452f,.020f,.022f),At(.458f,.003f,.003f));
                else if(europe)Tube(new("7a2a22",0),0,9,At(.420f,.028f,.031f),At(.436f,.029f,.031f),At(.448f,.015f,.017f,-.010f),At(.451f,.003f,.003f,-.012f));
                else Turban(new(south?"c8963c":"c9bda2",0),.86f);
                if(dress==Dress.Porter)
                {
                    if(south||site==CitySite.Isfahan)Tube(new("b79a68",0),0,8,At(.462f,.020f,.020f),At(.480f,.060f,.052f),At(.515f,.066f,.058f),At(.548f,.040f,.036f),At(.556f,.004f,.004f));
                    else Tube(new("b09468",0),0,8,(new(-.060f,.462f,-.075f),.020f,.020f),(new(-.052f,.468f,-.050f),.042f,.038f),(new(-.048f,.470f,.010f),.047f,.043f),(new(-.052f,.466f,.058f),.040f,.036f),(new(-.058f,.460f,.080f),.014f,.014f));
                }
                break;
            case Dress.Veiled:
                foreach(int s in new[]{-1,1})Tube(Leather,s<0?1:2,5,(new(-.010f,.012f,s*.022f),.010f,.010f),(new(.030f,.012f,s*.024f),.010f,.008f),(new(.046f,.010f,s*.024f),.003f,.003f));
                Gown(own,.018f,.012f);Torso(own);
                Tube(own,0,10,At(.200f,.054f,.044f,-.004f),At(.270f,.056f,.042f,-.002f),At(.330f,.052f,.036f),At(.360f,.034f,.030f,-.002f),At(.395f,.030f,.032f,-.004f),At(.425f,.029f,.031f,-.004f),At(.444f,.016f,.018f,-.003f),At(.448f,.003f,.003f));
                Tube(new("e6dece",0),0,6,At(.352f,.018f,.008f,.026f),At(.378f,.017f,.009f,.024f),At(.396f,.018f,.008f,.025f));
                Tube(skin,0,6,At(.394f,.016f,.007f,.024f),At(.406f,.016f,.007f,.024f),At(.414f,.012f,.004f,.024f));break;
            case Dress.Burgher:
                foreach(int s in new[]{-1,1})
                {
                    Leg(s,new("2b2724",0),Leather);Arm(s,own,.004f);
                    Tube(dark,s<0?1:2,8,At(.112f,.020f,.021f,0,s*.026f),At(.150f,.032f,.033f,0,s*.026f),At(.215f,.028f,.032f,0,s*.020f));
                }
                Torso(own,.007f,.172f);
                // A short cloak over one shoulder, white collar and broad hat.
                Tube(own,0,8,(new(-.036f,.150f,.012f),.052f,.010f),(new(-.036f,.250f,.012f),.052f,.012f),(new(-.026f,.330f,.010f),.050f,.016f),(new(-.008f,.360f,0),.030f,.018f));
                Tube(new("ece7dc",0),0,10,At(.346f,.040f,.036f),At(.360f,.034f,.030f),At(.366f,.018f,.018f));
                Head(true,new("5a3d26",0));
                Tube(new("1d1a18",0),0,12,At(.4215f,.026f,.028f),At(.4205f,.058f,.060f),At(.4260f,.058f,.060f),At(.4290f,.029f,.031f),At(.462f,.023f,.025f),At(.4640f,.003f,.003f));break;
            case Dress.Skirt:
                foreach(int s in new[]{-1,1})Arm(s,own,.003f);
                Tube(own,0,14,At(.012f,.072f,.066f),At(.090f,.064f,.058f),At(.170f,.052f,.046f),At(.215f,.040f,.034f),At(.238f,.032f,.027f));
                Torso(dark,0,.225f);
                Tube(new("ddd5c4",0),0,6,(new(.066f,.045f,0),.030f,.006f),(new(.056f,.120f,0),.028f,.006f),(new(.036f,.215f,0),.020f,.005f));
                Tube(new("ece7dc",0),0,10,At(.338f,.043f,.033f),At(.356f,.030f,.026f),At(.364f,.016f,.016f));
                Head(false,site==CitySite.Venice?new("6b4022",0):null);
                if(site==CitySite.Amsterdam)Tube(new("efeae0",0),0,9,At(.374f,.022f,.014f,-.018f),At(.398f,.028f,.026f,-.008f),At(.424f,.027f,.029f,-.004f),At(.444f,.017f,.018f,-.005f),At(.449f,.003f,.003f));
                else Tube(new("cdbf9e",0),0,8,At(.340f,.038f,.014f,-.020f),At(.392f,.029f,.022f,-.014f),At(.426f,.028f,.027f,-.006f),At(.447f,.013f,.014f),At(.450f,.002f,.002f));
                break;
            case Dress.Senator:
                foreach(int s in new[]{-1,1})Arm(s,own,.012f);
                Gown(own,.012f,.016f);Torso(own,.004f);
                Tube(own,0,8,At(.150f,.046f,.012f,-.034f),At(.260f,.050f,.014f,-.028f),At(.340f,.046f,.018f,-.014f));
                Tube(new("e4ded0",0),0,8,At(.352f,.022f,.020f),At(.363f,.019f,.018f),At(.366f,.012f,.012f));
                Head(true,new("4a3524",0));
                Tube(new("1c1a1b",0),0,10,At(.424f,.028f,.030f),At(.434f,.034f,.036f),At(.446f,.032f,.034f),At(.450f,.004f,.004f));break;
            case Dress.Dhoti:
                foreach(int s in new[]{-1,1}){Leg(s,skin,skin);Arm(s,F()<.5f?own:skin,.003f);}
                Tube(own,0,10,At(.085f,.044f,.036f),At(.135f,.049f,.040f,.004f),At(.190f,.044f,.036f),At(.232f,.037f,.030f));
                Torso(own);Tube(new("b5432e",0),0,8,(new(-.020f,.225f,.040f),.014f,.006f),(new(.030f,.290f,.010f),.016f,.006f),(new(.012f,.352f,-.032f),.016f,.006f));
                Head(true);Turban(new("c84a30",0),.95f);break;
            case Dress.Jama:
                foreach(int s in new[]{-1,1}){Leg(s,Linen,new("8a3020",0));Arm(s,own,.004f);}
                Tube(own,0,14,At(.070f,.074f,.068f),At(.120f,.062f,.056f),At(.185f,.046f,.040f),At(.238f,.034f,.028f));
                Torso(own);Belt(sash);Head(true);Turban(new("d9932e",0),1.02f);break;
            case Dress.Sari:
            case Dress.Basket:
                foreach(int s in new[]{-1,1}){Leg(s,skin,skin);Arm(s,skin,0,dress==Dress.Basket&&s>0);}
                Gown(own,.028f,.004f);Torso(dark);
                Tube(own,0,8,At(.060f,.042f,.008f,-.046f),At(.180f,.044f,.010f,-.036f),At(.300f,.046f,.012f,-.026f),At(.352f,.036f,.018f,-.014f),At(.398f,.029f,.022f,-.012f),At(.428f,.028f,.028f,-.006f),At(.446f,.013f,.014f),At(.449f,.002f,.002f));
                Tube(own,0,6,(new(.018f,.232f,.038f),.020f,.006f),(new(.034f,.288f,.004f),.024f,.006f),(new(.012f,.354f,-.030f),.020f,.006f));
                Tube(new("d9b04a",0),0,8,At(.026f,.056f,.052f),At(.036f,.055f,.051f));
                Head(false,Hair);
                if(dress==Dress.Basket)
                {
                    Tube(new("a07a44",0),0,10,At(.448f,.034f,.034f),At(.456f,.056f,.056f),At(.482f,.066f,.066f),At(.482f,.058f,.058f));
                    for(int i=0;i<6;i++)Tube(new(i%2==0?"d08a2e":"8f9a3a",0),0,5,At(.470f,.018f,.018f,.030f*Cos(i*1.05f),.030f*Sin(i*1.05f)),At(.490f,.020f,.020f,.030f*Cos(i*1.05f),.030f*Sin(i*1.05f)),At(.506f,.004f,.004f,.030f*Cos(i*1.05f),.030f*Sin(i*1.05f)));
                }
                break;
            default:
                foreach(int s in new[]{-1,1}){Leg(s,europe?new("4d4538",0):Linen,Leather,.003f);Arm(s,own,.003f);}
                Gown(own,.090f,.006f);Torso(own);Belt(Leather);Head(false,Hair);
                if(!europe)Tube(new("a03a2a",0),0,8,At(.420f,.028f,.030f),At(.442f,.024f,.026f),At(.450f,.004f,.004f));
                break;
        }
    }
}
