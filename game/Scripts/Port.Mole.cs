using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Masonry harbour works: moles and platforms in deep water, the customs house, the sea castle and the breakwater.
internal sealed partial class Port
{
    private const float DeckTop=.74f;
    private static readonly Color QuayStone=new("8f8674"), WetStone=new("57544a");

    private void Banner(float x,float y,float z,float h,Color tint)
    {
        mesh.Beam(new(x,y,z),new(x,y+h,z),.035f,Wood);
        float a=y+h*.98f,b=y+h*.70f;
        Vector3 P(float u,float v)=>new(x+u,Mathf.Lerp(b,a,v)-.05f*u,z+.07f*Sin(u*6f)*u*2.2f);
        for(int i=0;i<4;i++)
        {
            float u=.02f+i*.17f,w=u+.17f,n=i==3?.22f:0;
            var c=tint.Darkened(i%2*.09f);
            mesh.Face(P(u,0),P(w,n),P(w,1-n),P(u,1),c,Cloth);mesh.Face(P(w,n),P(u,0),P(u,1),P(w,1-n),c.Darkened(.08f),Cloth);
        }
        // Spanish towns fly the ragged red cross of Burgundy on white.
        if(site is not (CitySite.Manila or CitySite.Seville))return;
        var red=new Color("a3231d");const float half=.055f;const int parts=6;
        foreach(bool rising in new[]{true,false})for(int i=0;i<parts;i++)
        {
            float u0=Mathf.Lerp(.05f,.57f,i/(float)parts),u1=Mathf.Lerp(.05f,.57f,(i+1f)/parts),v0=Mathf.Lerp(.10f,.90f,i/(float)parts),v1=Mathf.Lerp(.10f,.90f,(i+1f)/parts),knot=half*(i%2==0?1.7f:1);
            if(!rising)(v0,v1)=(1-v0,1-v1);
            foreach(int q in new[]{-1,1})
            {
                var off=new Vector3(0,0,q*.012f);Vector3 l0=P(u0,v0-half)+off,r0=P(u1,v1-knot)+off,r1=P(u1,v1+half)+off,l1=P(u0,v0+knot)+off;
                if(q>0)mesh.Face(l0,r0,r1,l1,red,Cloth);else mesh.Face(r0,l0,l1,r1,red.Darkened(.08f),Cloth);
            }
        }
    }

    // A block of masonry standing on the sea bed: battered courses, a darker tide line, a paved top and timber fenders.
    private void Platform(Vector2 centre,float yaw,float w,float d,bool landward,float top=DeckTop)
    {
        decks.Add(new(centre,yaw,w,d,top));
        Claim(centre.X,centre.Y,yaw,w,d,Way);
        mesh.At(new(centre.X,0,centre.Y),yaw);
        mesh.Box(0,-2,0,w+.22f,2.16f,d+.22f,WetStone,Rubble);
        mesh.Box(0,.10f,0,w,top-.24f,d,QuayStone,Masonry);
        mesh.Box(0,top-.16f,0,w+.10f,.13f,d+.10f,QuayStone.Lightened(.10f),Masonry);
        mesh.Box(0,top-.05f,0,w-.22f,.05f,d-.22f,new("857c6c"),Paving);
        void Side(float x0,float z0,float x1,float z1)
        {
            var a=new Vector3(x0,0,z0);var b=new Vector3(x1,0,z1);var outward=(b-a).Normalized().Cross(Vector3.Up)*-.17f;
            int count=Math.Max(2,(int)(a.DistanceTo(b)/.95f));
            for(int i=0;i<=count;i++)
            {
                var p=a.Lerp(b,i/(float)count)-outward;float lean=R(-.02f,.02f);
                mesh.Beam(p+new Vector3(lean,-1.4f,0),p+Vector3.Up*(top+R(-.05f,.12f)),.12f,Wood.Darkened(R(0,.25f)));
                if(i%3==1)mesh.Lathe(a.Lerp(b,i/(float)count)+outward*1.3f+Vector3.Up*(top-.02f),new("4b4742"),0,8,new(.075f,0),new(.055f,.14f),new(.085f,.19f),new(.01f,.21f));
            }
            // Walings tie the fenders together.
            mesh.Beam(a-outward*1.35f+Vector3.Up*.34f,b-outward*1.35f+Vector3.Up*.34f,.07f,Wood);
        }
        Side(-w/2,-d/2,-w/2,d/2);Side(w/2,d/2,w/2,-d/2);Side(-w/2,d/2,w/2,d/2);
        if(!landward)Side(w/2,-d/2,-w/2,-d/2);
    }

    // Stone pier running out from its root. Cargo lies along one side, the other stays clear for the porters.
    private Vector2 Mole(Vector2 root,float yaw,float length,float w,int loads,bool crane,bool shed)
    {
        var ahead=new Vector2(Sin(yaw),Cos(yaw));var abeam=new Vector2(Cos(yaw),-Sin(yaw));
        Platform(root+ahead*length/2,yaw,w,length,true);
        Vector3 On(float u,float v)=>new((root+ahead*v+abeam*u).X,DeckTop,(root+ahead*v+abeam*u).Y);
        for(float v=2;v<length-.4f;v+=3.1f)foreach(int s in new[]{-1,1})
        {
            var p=On(s*(w/2-.20f),v+(s>0?1.5f:0));mesh.At(p,yaw);
            if(((int)(v/3.1f)+s)%2==0){lanterns.Add(new(p.X,p.Z));Lantern(Vector3.Zero,1.05f,true);}
            else Banner(0,0,0,1.55f,s>0?new Color("9c2a26"):new Color("d9c48c"));
            stands.Add(new(p.X,p.Z,.12f));
        }
        if(shed)
        {
            // An open roof keeps the bales dry.
            float l=length*.42f;var c=On(-w*.14f,length*.42f);mesh.At(c,yaw);
            var s=new Shell(0,0,w*.52f,l);
            for(float v=-l/2+.1f;v<=l/2;v+=(l-.2f)/5)foreach(int q in new[]{-1,1})
            {
                mesh.Beam(new(q*w*.25f,0,v),new(q*w*.25f,1.02f,v),.075f,Wood);
                mesh.Beam(new(q*w*.25f,.78f,v),new(q*w*.11f,1.02f,v),.045f,Wood);
            }
            GableRoof(s,1.02f,.46f,.20f,new("9d6448"),Plank,0,true);
            for(float v=-l/2+.7f;v<l/2-.4f;v+=1.25f)
            {
                var p=On(-w*.14f,length*.42f+v);var at=new Vector2(p.X,p.Z);
                stands.Add(new(at.X,at.Y,.62f));Consignment(at,yaw+PI/2,random.Next(0,6) is 3?1:random.Next(0,3));
            }
        }
        for(int i=0,done=0;i<loads*12&&done<loads;i++)
        {
            var p=On(-w*.20f+R(-.1f,.1f),R(1.2f,length-(crane?3.4f:1.2f)));var at=new Vector2(p.X,p.Z);
            if(!Free(at,.60f))continue;
            Consignment(at,yaw+PI/2+R(-.05f,.05f),random.Next(0,6));done++;
        }
        if(crane)
        {
            var p=On(0,length-1.2f);stands.Add(new(p.X,p.Z,.9f));TreadCrane(new(p.X,p.Z),yaw+.5f);
        }
        int n=(int)(length/.5f);var line=new Vector2[n];
        for(int i=0;i<n;i++)line[i]=root+ahead*(i+.6f)*.5f+abeam*w*.20f;
        for(int i=3;i<n-2;i+=2)Stroll(line,i,w*.20f);
        for(int i=0;i<length*.7f;i++){var p=On(R(-.42f,.42f)*w,R(.5f,length-.5f));if(Free(new(p.X,p.Z),.12f))Person(p.X,p.Z);}
        return root+ahead*length;
    }

    // The customs house: an arcaded hall under a lead roof, seen by every ship that comes in.
    private void CustomsHouse(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);
        const float w=7.0f,d=2.5f,h=2.55f;
        var s=new Shell(0,0,w,d);var stone=new Color("ab9d82");var dark=new Color("2e2014");
        mesh.Box(0,-.3f,0,w+.5f,.46f,d+.5f,Ashlar,Masonry);
        mesh.Box(0,0,0,w,h,d,stone,Masonry);
        foreach(float y in new[]{1.30f,h-.05f})mesh.Box(0,y,0,w+.16f,.09f,d+.16f,Marble,Masonry);
        foreach(int side in new[]{0,1})for(int i=-3;i<=3;i++)
        {
            if(i==0)continue;
            Arch(s,side,i*.92f,.16f,.60f,.96f,dark,.02f,Marble);
            Arch(s,side,i*.92f,1.56f,.36f,.66f,new("33241a"),.02f,Marble);
        }
        foreach(int side in new[]{2,3})for(int i=-1;i<=1;i++)
        {
            Arch(s,side,i*.72f,.16f,.50f,.90f,dark,.02f,Marble);Arch(s,side,i*.72f,1.56f,.32f,.62f,new("33241a"),.02f,Marble);
        }
        HipRoof(s,h+.04f,.52f,.20f,LeadGrey,Lead);
        // Gate block with a great arch on both fronts and the dome of the assay hall above it.
        var gate=new Shell(0,0,1.95f,d+.62f);
        mesh.Box(0,0,0,gate.W,h+.62f,gate.D,stone.Lightened(.06f),Masonry);
        mesh.Box(0,h+.60f,0,gate.W+.16f,.10f,gate.D+.16f,Marble,Masonry);
        foreach(int side in new[]{0,1})
        {
            Arch(gate,side,0,.14f,1.16f,1.78f,dark,.03f,Marble);
            Panel(gate,side,0,2.22f,1.20f,.34f,.03f,new("2f5a5c"),Faience);
        }
        foreach(int q in new[]{-1,1})for(int i=0;i<=5;i++)mesh.Box(-gate.W/2+.10f+i*(gate.W-.2f)/5,h+.70f,q*(gate.D/2),.17f,.22f,.10f,Marble,Masonry);
        Cupola(0,h+.68f,0,.92f,LeadGrey);
        foreach(int a in new[]{-1,1})
        {
            // Corner pavilions.
            float u=a*(w/2-.10f);
            mesh.Box(u,0,0,1.10f,h+.42f,d+.36f,stone.Lightened(.03f),Masonry);mesh.Box(u,h+.40f,0,1.22f,.09f,d+.48f,Marble,Masonry);
            var t=new Shell(u,0,1.10f,d+.36f);
            foreach(int side in new[]{0,1}){Arch(t,side,0,.16f,.62f,1.02f,dark,.02f,Marble);Arch(t,side,0,1.56f,.42f,.76f,new("33241a"),.02f,Marble);}
            foreach(int q in new[]{-1,1})Cupola(u,h+.48f,q*.72f,.50f,LeadGrey);
            Banner(u,h+1.15f,0,1.5f,new("9c2a26"));
        }
        Claim(x,z,yaw,w+.6f,d+1.0f);
    }

    // The little sea castle that closed the inner harbour: a low gun bastion around a roofed keep.
    private void SeaCastle(float x,float z,float yaw)
    {
        const float r=2.7f,h=1.75f;
        var stone=new Color("a19274");
        mesh.At(new(x,0,z),yaw);
        mesh.Lathe(new(0,0,0),WetStone,Rubble,28,new(r+.62f,-2),new(r+.40f,.22f),new(r+.05f,.26f));
        mesh.Lathe(new(0,0,0),stone,Rubble,28,new(r+.12f,.2f),new(r,h),new(r+.10f,h+.05f),new(r+.10f,h+.16f),new(r-.34f,h+.17f));
        mesh.Lathe(new(0,0,0),new("a89b80"),Paving,28,new(r-.30f,h-.10f),new(.02f,h-.09f));
        mesh.Lathe(new(0,0,0),stone.Darkened(.06f),Rubble,28,new(r-.34f,h+.16f),new(r-.34f,h-.12f));
        for(int i=0;i<18;i++)
        {
            float a=Tau*i/18;
            mesh.At(new Vector3(x+(r-.12f)*Cos(a),h+.15f,z+(r-.12f)*Sin(a)),-a);
            mesh.Box(0,0,0,.34f,.34f,.52f,stone.Lightened(.03f*(i%3)),Rubble);
            if(i%2==0){mesh.Beam(new(-.55f,.04f,.47f),new(.28f,.06f,.47f),.12f,new("2f2d2b"));mesh.Box(-.45f,-.14f,.47f,.36f,.13f,.22f,Wood);}
        }
        mesh.At(new(x,h-.1f,z),yaw+.4f);
        var keep=new Shell(0,0,1.75f,1.75f);
        mesh.Box(0,0,0,1.75f,2.55f,1.75f,stone.Lightened(.05f),Masonry);mesh.Box(0,2.50f,0,1.92f,.10f,1.92f,Marble,Masonry);
        for(int side=0;side<4;side++){foreach(int q in new[]{-1,1})Arch(keep,side,q*.42f,1.62f,.26f,.52f,Dark,.02f,Marble);Panel(keep,side,0,.80f,.10f,.34f,.02f,Dark);}
        Arch(keep,0,0,0,.52f,.95f,new("3d2c20"),.03f,Marble);
        HipRoof(keep,2.60f,1.05f,.16f,LeadGrey,Lead);
        Banner(0,3.55f,0,1.7f,new("9c2a26"));
    }

    // Armour stones tipped into the sea, highest along the middle, with a beacon at the end.
    private void Breakwater(params Vector2[] bends)
    {
        var line=Curve(bends);
        for(int i=0;i<line.Length;i++)
        {
            var t=(line[Math.Min(i+1,line.Length-1)]-line[Math.Max(i-1,0)]).Normalized();var n=t.Orthogonal();
            for(int k=0;k<11;k++)
            {
                float u=R(-1.35f,1.35f),size=R(.42f,.86f);var p=line[i]+n*u+t*R(-.3f,.3f);
                Boulder(p.X,Mathf.Lerp(.36f,-.55f,Abs(u)/1.35f)+R(-.12f,.10f)-size*.28f,p.Y,size,.82f);
            }
        }
        var end=line[^1];
        mesh.At(new(end.X,0,end.Y));
        mesh.Lathe(Vector3.Zero,QuayStone,Masonry,20,new(1.45f,-2),new(1.30f,.86f),new(1.38f,.90f),new(1.38f,1.0f));
        mesh.Lathe(Vector3.Zero,new("857c6c"),Paving,20,new(1.38f,1.0f),new(.02f,1.01f));
        mesh.Lathe(Vector3.Zero,new("e4dccb"),Plaster,16,new(.62f,1.0f),new(.46f,3.3f),new(.66f,3.46f),new(.66f,3.60f),new(.40f,3.61f));
        mesh.Lathe(Vector3.Zero,Wood,Lamp,8,new(.30f,3.6f),new(.30f,4.05f));
        mesh.Lathe(Vector3.Zero,LeadGrey,Lead,16,new(.50f,4.05f),new(.36f,4.28f),new(.02f,4.62f));
        lanterns.Add(end);
    }

    private void IzmirHarbour()
    {
        // Its own sequence: the streets stay where they were.
        var town=random;random=new(1688);
        // The customs platform, with the great mole beyond it.
        Platform(new(7.4f,15.6f),-.03f,12.6f,6.4f,true);
        CustomsHouse(7.4f,15.7f,-.03f);
        Mole(new(8.9f,18.6f),-.07f,14.5f,2.7f,7,true,true);
        Mole(new(20.6f,13.4f),.10f,12.5f,2.2f,6,true,false);
        var tip=Mole(new(-6.2f,10.4f),-.22f,8.6f,1.9f,3,false,false);
        SeaCastle(tip.X-.45f,tip.Y+2.2f,-.22f);
        Breakwater(new(35.5f,18.8f),new(36.6f,24),new(35.4f,30),new(31.5f,35.5f));
        foreach(var (x,z) in new[]{(1.6f,18.3f),(4.4f,18.4f),(11.6f,18.4f),(13.3f,18.2f),(1.6f,14.6f),(13.4f,14.4f),(6.0f,17.5f),(8.8f,17.5f)})
        {
            stands.Add(new(x,z,.15f));lanterns.Add(new(x,z));mesh.At(new(x,DeckTop,z));Lantern(Vector3.Zero,1.05f,true);
        }
        for(int i=0;i<2;i++)foreach(int q in new[]{-1,1})
        {
            var at=new Vector2(7.4f+q*(2.2f+i*2.6f),17.95f);
            if(Free(at,.6f))Consignment(at,0,random.Next(0,6));
        }
        for(int i=0;i<70;i++){float x=R(1.6f,13.2f),z=R(13.6f,18.5f);if(Free(new(x,z),.12f))Person(x,z);}
        random=town;
    }
}
