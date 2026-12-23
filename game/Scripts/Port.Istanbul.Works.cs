using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Buildings that only Istanbul has.
internal sealed partial class Port
{
    // The great church, a mosque since 1453: a shallow dome on two half domes, four huge buttresses on each flank and four minarets of three sultans.
    private void HagiaSophia(float x,float z,float yaw,float w)
    {
        mesh.At(Surface(x,z),yaw);
        var wash=new Color("cfa287");var pale=new Color("dcbd9d");var stone=Kufeki;const float p=.25f;
        mesh.Box(0,-3,0,w*1.3f,3.05f,w*1.38f,stone.Darkened(.12f),Rubble);mesh.Box(0,.02f,0,w*1.3f,.05f,w*1.38f,new("b9b09d"),Paving);
        float h1=.36f*w,h2=.60f*w;var hall=new Shell(0,0,w,w*1.04f);
        mesh.Box(0,p-.3f,0,hall.W,h1+.3f,hall.D,wash,Plaster);mesh.Box(0,p+h1,0,hall.W+.08f,.06f,hall.D+.08f,WeatheredLead,Lead);
        for(int side=0;side<4;side++)
        {
            Ledge(hall,side,0,p+h1*.50f,w,.05f,.05f,pale);
            for(int i=0;i<9;i++){float u=((i+.5f)/9-.5f)*w*.94f;Arch(hall,side,u,p+h1*.12f,w*.050f,h1*.30f,Night,.02f,pale);Arch(hall,side,u,p+h1*.60f,w*.050f,h1*.28f,Night,.02f,pale);}
        }
        // Aisle roofs step up to the square under the dome.
        mesh.Box(0,p+h1,0,w*.82f,.05f*w,w*.88f,WeatheredLead.Darkened(.04f),Lead);
        float core=.54f*w;var upper=new Shell(0,0,core,core);mesh.Box(0,p+h1,0,core,h2-h1,core,wash,Plaster);
        foreach(int side in new[]{2,3})
        {
            for(int k=-3;k<=3;k++)Arch(upper,side,k*core*.125f,p+h1+.07f*w,core*.075f,.060f*w,Night,.02f,pale);for(int k=-2;k<=2;k++)Arch(upper,side,k*core*.135f,p+h1+.145f*w,core*.075f,.052f*w,Night,.02f,pale);
            int q=side==2?1:-1;
            // Relieving arch and the pair of tower buttresses on each flank.
            for(int k=0;k<10;k++){float a=PI*k/10,b=PI*(k+1)/10,r=core*.47f;mesh.Beam(new(q*(core/2+.03f),p+h1+.02f*w+r*.92f*Sin(a),-r*Cos(a)),new(q*(core/2+.03f),p+h1+.02f*w+r*.92f*Sin(b),-r*Cos(b)),.045f*w,pale);}
            foreach(int v in new[]{-1,1})
            {
                var t=new Shell(q*.375f*w,v*.245f*w,.25f*w,.088f*w);mesh.Box(t.X,p,t.Z,t.W,h2*.98f,t.D,wash.Darkened(.03f),Plaster);
                GableRoof(t,p+h2*.98f,.5f,.03f,WeatheredLead,wash,Plaster,false,Lead);Window(t,q>0?2:3,0,p+h1+.10f*w,.10f,.22f,pale);
                mesh.Box(q*.535f*w,p-.3f,v*.245f*w,.10f*w,h1*.92f+.3f,.10f*w,wash.Darkened(.06f),Plaster);
            }
        }
        foreach(int q in new[]{-1,1})
        {
            float r=.262f*w;var at=new Vector3(0,p+h1+.03f*w,q*core*.50f);
            mesh.Lathe(at,wash,Plaster,34,new(r*1.03f,-.03f*w),new(r*1.03f,.085f*w),new(r,.095f*w));
            for(int k=0;k<9;k++){float a=PI*(k+.5f)/9;var v=new Vector3(Cos(a),0,q*Sin(a))*(r*1.03f-.015f*w);mesh.Beam(at+v+Vector3.Up*.02f*w,at+v+Vector3.Up*.075f*w,.036f*w,Night);}
            mesh.Dome(at+Vector3.Up*.09f*w,r,.150f*w,WeatheredLead,Lead,34,8);
            foreach(int s in new[]{-1,1}){var e=at+new Vector3(s*.185f*w,-.01f*w,q*.125f*w);mesh.Lathe(e,wash,Plaster,18,new(.115f*w,-.04f*w),new(.115f*w,.05f*w));mesh.Dome(e+Vector3.Up*.05f*w,.115f*w,.085f*w,WeatheredLead,Lead,18,6);}
        }
        // The apse points to the south-east, the porch lies opposite.
        mesh.Lathe(new(0,p-.3f,-.52f*w),wash,Plaster,12,new(.105f*w,0),new(.105f*w,h1*1.02f+.3f),new(.115f*w,h1*1.04f+.3f),new(.01f,h1*1.22f+.3f));
        var narthex=new Shell(0,.575f*w,w*.94f,.12f*w);mesh.Box(0,p-.3f,narthex.Z,narthex.W,h1*.82f+.3f,narthex.D,wash.Lightened(.04f),Plaster);mesh.Box(0,p+h1*.82f,narthex.Z,narthex.W+.07f,.05f,narthex.D+.07f,WeatheredLead,Lead);
        for(int i=-3;i<=3;i++)Arch(narthex,0,i*w*.128f,p,w*.075f,h1*.44f,i==0?new("3a281b"):Night,.02f,pale);
        foreach(int i in new[]{-2,-1,1,2})mesh.Box(i*w*.125f+(i>0?-1:1)*.06f*w,p-.3f,.66f*w,.035f*w,h1*.70f+.3f,.10f*w,wash.Darkened(.05f),Plaster);
        // Forty ribs meet at the crown.
        var drum=new Vector3(0,p+h2,0);float R0=.272f*w;
        mesh.Box(0,p+h2,0,core*.99f,.025f*w,core*.99f,WeatheredLead,Lead);
        DrumDome(drum+Vector3.Up*.02f*w,R0,.075f*w,.165f*w,40,wash.Lightened(.05f),.13f*w,48);
        for(int k=0;k<40;k++)
        {
            float a=Tau*k/40;Vector3 P(float t)=>drum+new Vector3(R0*Cos(t)*Cos(a),.10f*w+.165f*w*Sin(t),R0*Cos(t)*Sin(a));
            for(int i=0;i<4;i++)mesh.Beam(P(i*.33f),P((i+1)*.33f),.016f*w,WeatheredLead.Lightened(.05f));
        }
        Minare(new(-.56f*w,.05f,-.56f*w),1.05f*w,.030f*w,1,new("a8674e"),Brick);Minare(new(.56f*w,.05f,-.56f*w),1.05f*w,.030f*w,1);
        foreach(int q in new[]{-1,1})Minare(new(q*.57f*w,.05f,.62f*w),1.10f*w,.036f*w,1);
        Turbe(.80f*w,-.30f*w,.13f*w);Turbe(.80f*w,.04f*w,.115f*w);Turbe(.82f*w,.34f*w,.10f*w);
        foreach(var (u,v) in new[]{(-.60f,.1f),(-.60f,-.25f),(.62f,.30f),(.62f,-.62f),(-.2f,.80f),(.25f,.80f)}){var c=mesh.World(new(u*w,0,v*w));Plant(R()<.5f?Plane:Cypress,c.X,c.Z,R(1.4f,2.2f));}
        for(int i=0;i<14;i++){var c=mesh.World(new(R(-.5f,.5f)*w,0,R(.72f,.86f)*w));Person(c.X,c.Z,.05f);}
        Stamp(mask,new(x,z),w*.95f,2);
    }

    // ---- The new palace ----
    private const float PalaceX=-23.3f,PointX=-22.2f,PointZ=14.9f;
    private void PalaceGround()
    {
        Shelf(PalaceX,5.6f,0,7.0f,3.4f,.0f,2.2f);Shelf(PalaceX,10.2f,0,8.8f,5.6f,.25f,1.3f);Shelf(PointX,PointZ,0,5.4f,3.7f,-.3f,1.2f);
        Claim(PalaceX,10.2f,0,9.2f,5.6f);Claim(PointX,PointZ,0,5.5f,3.7f);Claim(PalaceX,5.6f,0,3.0f,3.6f,Way);
    }
    private void Palace()
    {
        var stone=Kufeki;var lead=WeatheredLead;var wash=new Color("e6dcc8");
        void Block(float u,float v,float w,float d,float h,bool dome,Color? tint=null,int rows=1)
        {
            var s=new Shell(u,v,w,d);var c=tint??Pick([wash,new("d9cbb0"),stone,new("dcc3a4")],.05f);mesh.Box(u,-.4f,v,w,h+.4f,d,c,rows>1?Plaster:Masonry);Course(s,h-.03f,.05f,.05f,Marble);
            for(int side=0;side<4;side++){float len=side<2?w:d;int n=Math.Max(1,(int)(len/.42f));for(int r=0;r<rows;r++)for(int k=0;k<n;k++)Window(s,side,((k+.5f)/n-.5f)*len*.92f,h*(r+.28f)/rows,.13f,h/rows*.40f,Marble);}
            if(dome){float r=Min(w,d)*.43f;mesh.Box(u,h,v,w*.98f,.04f,d*.98f,lead,Lead);int n=Math.Max(1,(int)Round(Max(w,d)/(2.1f*r)));for(int k=0;k<n;k++){float o=(k-(n-1)/2f)*Max(w,d)/n;Cupola(u+(w>=d?o:0),h,v+(w>=d?0:o),r,lead);}}
            else HipRoof(s,h,R(.42f,.6f),.13f,lead,Lead);
        }
        void Colonnade(float x0,float z0,float x1,float z1,float h)
        {
            var a=new Vector3(x0,0,z0);var b=new Vector3(x1,0,z1);int n=(int)(a.DistanceTo(b)/.55f);
            for(int i=0;i<=n;i++){var p=a.Lerp(b,i/(float)n);mesh.Beam(p,p+Vector3.Up*h,.07f,Marble);if(i<n){var q=a.Lerp(b,(i+.5f)/n);mesh.Box(q.X,h,q.Z,Abs(x1-x0)/n+.10f,.13f,Abs(z1-z0)/n+.10f,stone,Masonry);}}
        }
        // Imperial gate, the arsenal church and the first court.
        float y1=Surface(PalaceX,5.6f).Y;mesh.At(new(PalaceX-.4f,y1,3.55f));
        var g=new Shell(0,0,2.5f,1.0f);mesh.Box(0,-1.2f,0,2.5f,3.2f,1.0f,stone.Lightened(.05f),Masonry);Course(g,1.96f,.09f,.08f,Marble,Masonry);HipRoof(g,2.0f,.45f,.14f,lead,Lead);
        foreach(int s in new[]{0,1}){Arch(g,s,0,-.05f,.86f,1.45f,new("2f251c"),.03f,Marble);foreach(int q in new[]{-1,1}){Arch(g,s,q*.88f,.10f,.34f,.75f,stone.Darkened(.2f),.02f,Marble);Window(g,s,q*.80f,1.35f,.18f,.30f,Marble);}}
        foreach(int q in new[]{-1,1})Minare(new(q*1.35f,0,0),2.9f,.10f,0,stone);
        mesh.At(new(PalaceX+3.0f,Surface(PalaceX+3.0f,6.0f).Y,6.0f),1.45f);
        var irene=new Shell(0,0,1.7f,2.7f);mesh.Box(0,-1.2f,0,1.7f,2.2f,2.7f,new("b98a72"),Brick);GableRoof(irene,1.0f,.3f,.05f,ClayRoof[0],new("b98a72"),Brick,true);mesh.Box(0,1.0f,-.35f,1.25f,.55f,1.25f,new("b98a72"),Brick);DrumDome(new(0,1.55f,-.35f),.60f,.32f,.36f,14,new("b98a72"),0,22);
        for(int k=2;k<4;k++)for(int i=0;i<4;i++)Arch(irene,k,(i-1.5f)*.58f,.25f,.22f,.48f,Night,.02f,Marble);
        // Gate of salutation with its pointed towers, then the court of the council.
        float y2=Surface(PalaceX,10.2f).Y;Revetment(PalaceX,10.2f,0,8.8f,5.6f,stone);Revetment(PointX,PointZ,0,5.4f,3.7f,stone);
        mesh.At(new(PalaceX,y2,10.2f));mesh.Box(0,-.02f,0,8.7f,.06f,5.5f,new("a9a27c"),Paving);mesh.Box(-.2f,.0f,0,.7f,.07f,5.0f,new("c2b7a2"),Paving);
        foreach(int q in new[]{-1,1}){mesh.Box(q*2.9f,-.2f,-2.62f,3.6f,1.35f,.24f,stone,Masonry);for(int i=0;i<9;i++)mesh.Box(q*2.9f+(i-4)*.40f,1.15f,-2.62f,.20f,.18f,.20f,stone,Masonry);}
        var salute=new Shell(0,-2.6f,1.7f,.8f);mesh.Box(0,-.3f,-2.6f,1.7f,2.05f,.8f,stone.Lightened(.05f),Masonry);for(int i=0;i<5;i++)mesh.Box((i-2)*.36f,1.75f,-2.6f,.20f,.20f,.7f,stone,Masonry);
        foreach(int s in new[]{0,1})Arch(salute,s,0,0,.62f,1.10f,new("2f251c"),.03f,Marble);
        foreach(int q in new[]{-1,1}){var t=new Vector3(q*1.18f,-.4f,-2.6f);mesh.Lathe(t,stone.Lightened(.05f),Masonry,8,new(.42f,0),new(.40f,2.75f),new(.48f,2.85f),new(.48f,2.98f));for(int i=0;i<8;i++){float a=Tau*(i+.5f)/8;mesh.Beam(t+new Vector3(Cos(a)*.32f,2.0f,Sin(a)*.32f),t+new Vector3(Cos(a)*.32f,2.4f,Sin(a)*.32f),.12f,Night);}mesh.Lathe(t,lead,Lead,8,new(.52f,2.95f),new(.20f,4.0f),new(.01f,4.6f));Finial(t+Vector3.Up*4.55f,.34f,true);}
        // Kitchens: two rows of domes and tall chimneys along the Marmara side.
        var kitchen=new Shell(-3.45f,.1f,1.75f,4.9f);mesh.Box(kitchen.X,-.4f,kitchen.Z,kitchen.W,1.52f,kitchen.D,stone,Masonry);Course(kitchen,1.09f,.06f,.06f,Marble,Masonry);
        for(int k=0;k<8;k++)foreach(int q in new[]{-1,1})
        {
            float z=kitchen.Z+((k+.5f)/8-.5f)*kitchen.D,x=kitchen.X+q*.43f;
            if(q<0){mesh.Dome(new(x,1.14f,z),.29f,.24f,lead,Lead,14,5);mesh.Lathe(new(x,1.30f,z),stone,Masonry,8,new(.09f,0),new(.075f,.95f),new(.11f,1.0f),new(.02f,1.16f));if(k%2==0)Hearth(.8f,x,2.45f,z);}
            else mesh.Lathe(new(x,1.14f,z),lead,Lead,14,new(.29f,0),new(.16f,.34f),new(.07f,.46f),new(.07f,.62f));
        }
        for(int k=0;k<8;k++){Arch(kitchen,2,-((k+.5f)/8-.5f)*kitchen.D,.05f,.26f,.62f,new("2c251e"),.02f,Marble);Window(kitchen,3,((k+.5f)/8-.5f)*kitchen.D,.5f,.16f,.30f,Marble);}
        Colonnade(-2.35f,-2.2f,-2.35f,2.4f,.82f);
        // The council hall under the tower of justice.
        Block(2.7f,-.5f,2.6f,1.25f,1.0f,true,wash);Colonnade(1.25f,.45f,4.0f,.45f,.85f);LeanTo(2.6f,.42f,3.0f,.85f,.98f,1.15f,lead,Lead);
        var tower=new Shell(3.0f,-1.7f,.95f,.95f);mesh.Box(tower.X,-.4f,tower.Z,.95f,3.6f,.95f,wash,Masonry);mesh.Box(tower.X,3.15f,tower.Z,1.12f,.09f,1.12f,Marble,Masonry);
        for(int s=0;s<4;s++){foreach(int q in new[]{-1,1})Arch(tower,s,q*.21f,2.35f,.24f,.62f,Night,.02f,Marble);Window(tower,s,0,1.45f,.16f,.32f,Marble);}
        HipRoof(new(tower.X,tower.Z,.95f,.95f),3.22f,2.1f,.12f,lead,Lead);Finial(new(tower.X,4.45f,tower.Z),.42f,true);
        // Gate of felicity: a broad dome on slender columns.
        Colonnade(-1.0f,2.05f,1.0f,2.05f,1.15f);mesh.Box(0,1.2f,2.3f,2.5f,.12f,1.3f,lead,Lead);mesh.Dome(new(0,1.30f,2.25f),.60f,.42f,lead,Lead,22,7);Finial(new(0,1.72f,2.25f),.3f,true);
        mesh.Box(0,-.2f,2.78f,8.4f,1.45f,.26f,stone,Masonry);
        // The harem: many small roofs crowded over the Golden Horn, on arched foundations.
        mesh.Box(4.75f,-3.2f,2.95f-.0f,2.5f,3.22f,5.3f,stone.Darkened(.12f),Rubble);var footing=new Shell(4.75f,2.95f,2.5f,5.3f);for(int k=0;k<6;k++)Arch(footing,2,((k+.5f)/6-.5f)*5.1f,-2.4f,.56f,1.7f,stone.Darkened(.34f),.02f,stone);
        var state=random;random=new(1465);
        for(int i=0;i<5;i++)for(int j=0;j<2;j++)
        {
            float w=R(.95f,1.35f),d=R(.9f,1.2f),h=R(1.0f,1.9f)+(j==0?.3f:0);Block(4.55f+j*1.05f-.55f,-.1f+i*1.02f+1.0f,w,d,h,R()<.45f,null,h>1.35f?2:1);
            if(R()<.7f)mesh.Lathe(new(4.55f+j*.9f-.3f,h,.3f+i*1.02f+1.0f),stone,Masonry,8,new(.08f,0),new(.07f,.75f),new(.10f,.8f),new(.02f,.95f));
        }
        // Third court: audience hall, treasury and the pavilions looking over the straits.
        mesh.At(new(PointX,Surface(PointX,PointZ).Y,PointZ));mesh.Box(0,-.02f,0,5.3f,.06f,3.6f,new("a3a077"),Paving);
        Block(-.3f,-1.0f,1.5f,1.1f,.72f,false,wash);Colonnade(-1.35f,-1.85f,.75f,-1.85f,.7f);Colonnade(-1.35f,-.15f,.75f,-.15f,.7f);LeanTo(-.3f,-.17f,2.3f,.5f,.72f,.86f,lead,Lead);
        Block(-2.15f,-.4f,.9f,2.5f,1.05f,true);Block(2.15f,-.2f,.95f,2.2f,1.0f,true);Block(.1f,1.40f,2.0f,.65f,.85f,false,wash);
        foreach(int q in new[]{-1,1})mesh.Box(q*2.65f,-.2f,1.2f,.10f,.42f,1.2f,stone,Masonry);mesh.Box(0,-.2f,1.82f,5.3f,.42f,.10f,stone,Masonry);
        foreach(var (u,v) in new[]{(-1.95f,1.35f),(1.95f,1.35f)}){mesh.Lathe(new(u,-.3f,v),Marble,Masonry,8,new(.62f,0),new(.62f,.38f),new(.01f,.39f));for(int i=0;i<8;i++){float a=Tau*(i+.5f)/8;mesh.Beam(new(u+.55f*Cos(a),.0f,v+.55f*Sin(a)),new(u+.55f*Cos(a),.72f,v+.55f*Sin(a)),.05f,Marble);}mesh.Lathe(new(u,.70f,v),lead,Lead,8,new(.88f,-.05f),new(.45f,.22f),new(.30f,.42f),new(.01f,.62f));Finial(new(u,1.3f,v),.24f,true);}
        random=state;
        foreach(var (u,v,k) in new[]{(-1.2f,-.9f,1),(1.0f,-1.0f,0),(-1.3f,.9f,0),(.9f,1.1f,1),(-.9f,2.0f-.4f,0),(1.5f,.0f,0)})Plant(k>0?Plane:Cypress,PalaceX+u,10.2f+v,k>0?R(1.8f,2.2f):R(2.2f,2.9f));
        foreach(var (u,v) in new[]{(-2.6f,-.6f),(1.2f,-.2f),(-1.6f,.8f),(1.6f,.9f)})Plant(Plane,PalaceX+u,5.6f+v,R(1.7f,2.3f));
        for(int i=0;i<34;i++)Person(PalaceX+R(-2,2.2f),10.2f+R(-2,2),.06f);for(int i=0;i<30;i++)Person(PalaceX+R(-1.4f,1.4f),5.6f+R(-1.6f,1.6f));
        // The outer wall climbs from the harbour over the hill and down to the Marmara.
        Curtain(Curve([new(-13.6f,HornAt(-13.6f)-2.4f),new(-14.4f,8.4f),new(-16.6f,5.4f),new(-19.0f,3.6f),new(-21.9f,3.3f)]),1.55f,.42f,new("b7ab92"),false,6,.50f);
        Curtain(Curve([new(-25.6f,3.4f),new(-28,2.4f),new(-30.4f,.6f)]),1.55f,.42f,new("b7ab92"),false,6,.50f);
        Banner(PalaceX+3.0f,y2+3.9f,8.5f,1.6f,new("9c2a26"));
    }

    // Vaulted shopping streets around two old strong halls under rows of domes.
    private void GreatBazaar(float x,float z,float yaw,float w,float d)
    {
        mesh.At(Surface(x,z),yaw);
        var wall=new Color("b9aa8d");var outer=new Shell(0,0,w,d);
        mesh.Box(0,-2.4f,0,w,3.2f,d,wall,Rubble);Course(outer,.78f,.06f,.06f,Marble,Masonry);
        const int cols=11,rows=7;float cw=w/cols,cd=d/rows;
        bool Strong(int i,int j)=>i is >=3 and <=5&&j is >=2 and <=4||i is >=7 and <=9&&j is >=3 and <=5;
        for(int j=0;j<rows;j++)
        {
            if(j%2==1)continue;
            // Long roofs with a row of lights, broken where a hall stands.
            for(int i=0;i<cols;i++)
            {
                if(Strong(i,j))continue;int e=i;while(e+1<cols&&!Strong(e+1,j))e++;
                float x0=(i/(float)cols-.5f)*w,x1=((e+1f)/cols-.5f)*w;var s=new Shell((x0+x1)/2,((j+.5f)/rows-.5f)*d,x1-x0,cd*1.02f);
                GableRoof(s,.82f,.50f,.03f,WeatheredLead.Darkened(R(0,.07f)),wall,Rubble,false,Lead,.03f);
                for(float u=x0+.35f;u<x1-.2f;u+=.62f)foreach(int q in new[]{-1,1})mesh.Box(u,.98f,s.Z+q*cd*.24f,.18f,.13f,.12f,wall,Plaster);
                i=e;
            }
        }
        for(int j=1;j<rows;j+=2)for(int i=0;i<cols;i++)if(!Strong(i,j))mesh.Dome(new(((i+.5f)/cols-.5f)*w,.80f,((j+.5f)/rows-.5f)*d),Min(cw,cd)*.46f,Min(cw,cd)*.34f,WeatheredLead.Darkened(R(0,.05f)),Lead,14,5);
        foreach(var (i,j,n,m) in new[]{(4,3,5,3),(8,4,4,5)})
        {
            float bw=cw*3.0f,bd=cd*3.0f,cx=((i+.5f)/cols-.5f)*w,cz=((j+.5f)/rows-.5f)*d;var s=new Shell(cx,cz,bw,bd);
            mesh.Box(cx,.5f,cz,bw,1.0f,bd,wall.Lightened(.05f),Masonry);Course(s,1.47f,.06f,.05f,Marble,Masonry);
            for(int a=0;a<n;a++)for(int b=0;b<m;b++)mesh.Dome(new(cx+((a+.5f)/n-.5f)*bw,1.52f,cz+((b+.5f)/m-.5f)*bd),Min(bw/n,bd/m)*.45f,Min(bw/n,bd/m)*.34f,WeatheredLead,Lead,14,5);
        }
        for(int side=0;side<4;side++)
        {
            float len=side<2?w:d;int n=(int)(len/.55f);
            for(int k=0;k<n;k++)Panel(outer,side,((k+.5f)/n-.5f)*len,-.05f,.40f,.50f,.02f,k%3==0?Pick(Shutter):new Color("2b2119"));
            var gate=new Shell(side==2?w/2:side==3?-w/2:0,side==0?d/2:side==1?-d/2:0,1.1f,1.1f);mesh.Box(gate.X,-.8f,gate.Z,side<2?1.1f:.4f,2.1f,side<2?.4f:1.1f,wall.Lightened(.08f),Masonry);
            Arch(outer,side,0,-.05f,.62f,1.02f,new("33261c"),.23f,Marble);
        }
        for(int i=0;i<40;i++){float a=R(0,Tau);var c=mesh.World(new(Cos(a)*(w/2+R(.3f,.7f)),0,Sin(a)*(d/2+R(.3f,.7f))));Person(c.X,c.Z);}
        Stamp(mask,new(x,z),w*.62f,2);
    }

    // The old hippodrome, now the horse square: two obelisks and the bronze serpents, a vizier's palace on its flank.
    private void Racecourse(float x,float z,float yaw)
    {
        for(float u=-1.6f;u<1.7f;u+=.6f)for(float v=-3.2f;v<3.3f;v+=.6f){Stamp(mask,new(x+u,z+v),1.4f,0);Stamp(mask,new(x+u,z+v),1.5f,2);}
        mesh.At(Surface(x,z),yaw);
        mesh.Box(0,-.1f,-.4f,.52f,.36f,.52f,Marble,Masonry);mesh.Box(0,.26f,-.4f,.42f,.30f,.42f,Marble.Darkened(.08f),Masonry);
        mesh.Lathe(new(0,.56f,-.4f),new("b98a78"),Masonry,4,new(.20f,0),new(.145f,2.25f),new(.005f,2.50f));
        mesh.Lathe(new(0,-.1f,1.9f),new("a3957c"),Rubble,4,new(.30f,0),new(.18f,2.6f),new(.01f,2.75f));
        mesh.Lathe(new(0,-.1f,.75f),new("54695c"),0,8,new(.11f,0),new(.09f,.95f));foreach(int i in new[]{0,1,2}){float a=Tau*i/3;mesh.Beam(new(0,.82f,.75f),new(.20f*Cos(a),1.0f,.75f+.20f*Sin(a)),.05f,new("54695c"));}
        // Ibrahim Pasha's palace looks on from its raised loggia.
        var hall=new Shell(2.75f,-.2f,1.5f,4.4f);mesh.Box(hall.X,-1.6f,hall.Z,hall.W,2.7f,hall.D,new("c5b08e"),Rubble);mesh.Box(hall.X,1.1f,hall.Z,hall.W+.10f,.07f,hall.D+.10f,Marble,Masonry);
        for(int k=0;k<8;k++){float u=((k+.5f)/8-.5f)*hall.D;Arch(hall,3,u,.62f,.36f,.44f,new("2f2822"),.02f,Marble);if(k%2==0)Window(hall,3,u,.14f,.15f,.28f,Marble);mesh.Dome(new(hall.X-.38f,1.16f,hall.Z+u),.25f,.18f,WeatheredLead,Lead,12,4);mesh.Dome(new(hall.X+.34f,1.16f,hall.Z+u),.25f,.18f,WeatheredLead,Lead,12,4);}
        for(int i=0;i<52;i++)Person(x+R(-1.7f,1.6f),z+R(-3.2f,3.2f));
        for(int i=0;i<3;i++){mesh.At(Surface(x-1.2f,z-2.4f+i*1.4f),R(-.2f,.2f));Stall(.95f,.72f,R(.46f,.52f),R(.58f,.62f),[new("d8caa8"),new("9c4f3a"),new("e2d8c0"),new("7f8a86")]);}
    }

    private void GalataTower(float x,float z)
    {
        mesh.At(Surface(x,z));var stone=new Color("b8aa8e");var p=Vector3.Down*1.4f;
        mesh.Lathe(p,stone,Rubble,30,new(1.28f,0),new(1.20f,1.7f),new(1.12f,5.9f),new(1.18f,5.95f),new(1.18f,6.05f),new(1.12f,6.08f),new(1.10f,7.3f),new(1.24f,7.42f),new(1.24f,7.55f));
        for(int row=0;row<4;row++)for(int i=0;i<10;i++){float a=Tau*(i+row*.5f)/10,r=1.125f-.012f*row*3;var v=new Vector3(Cos(a),0,Sin(a))*r;mesh.Beam(p+v+Vector3.Up*(2.1f+row*1.05f),p+v+Vector3.Up*(2.42f+row*1.05f),.13f,Night);}
        for(int i=0;i<14;i++){float a=Tau*i/14;var v=new Vector3(Cos(a),0,Sin(a))*1.0f;mesh.Beam(p+v+Vector3.Up*6.32f,p+v+Vector3.Up*6.98f,.24f,Night);}
        mesh.Lathe(p,WeatheredLead.Darkened(.05f),Lead,30,new(1.36f,7.50f),new(.95f,8.35f),new(.40f,9.6f),new(.01f,10.4f));Finial(p+Vector3.Up*10.3f,.5f,true);
        Stamp(mask,new(x,z),2.4f,2);
    }

    // The arsenal at Kasimpasa: a long row of vaulted sheds in which the galleys pass the winter.
    private void Arsenal(List<Action> works)
    {
        const float x0=17.6f,x1=32.6f;
        float Edge(float x){for(float z=HornAt(x)+3;z<44;z+=.2f)if(Inland(x,z)>.2f)return z;return 44;}
        float mid=(x0+x1)/2;
        for(float x=x0;x<x1;x+=1.32f){float z=Edge(x);Claim(x,z+1.6f,0,1.4f,4.6f);}
        works.Add(()=>
        {
            int k=0;
            for(float x=x0;x<x1;x+=1.32f,k++)
            {
                float z=Edge(x);var stone=new Color("b9ab90").Darkened(R(0,.06f));mesh.At(new(x,.05f,z+1.9f));
                foreach(int q in new[]{-1,1})mesh.Box(q*.62f,-1.4f,0,.14f,2.6f,4.2f,stone,Rubble);
                GableRoof(new(0,0,1.32f,4.2f),1.18f,.55f,.02f,Pick(ClayRoof),stone,Rubble,true);mesh.Box(0,-.9f,.6f,1.1f,.95f,3.0f,new("6f6250"),0);
                mesh.Box(0,-.6f,2.05f,1.2f,1.7f,.12f,stone.Darkened(.1f),Rubble);
                var front=new Shell(0,-2.12f,1.32f,.02f);Arch(front,1,0,-.35f,1.02f,1.62f,new("1f1a16"),.02f,Ashlar);
                // The stem of a galley shows in most of them.
                if(k%4!=2){var hull=Pick([new Color("7a3a2a"),new("5b4632"),new("6b5236")],.05f);mesh.Beam(new(0,.02f,-1.2f),new(0,.36f,-2.75f),.30f,hull);mesh.Beam(new(0,.28f,-1.4f),new(0,.42f,-3.05f),.10f,new("b8934c"));}
            }
            Tilt(mid);
        });
        void Tilt(float at)
        {
            for(int i=0;i<26;i++){float x=R(x0-.5f,x1);float z=Edge(x)-R(-.3f,.3f);if(Free(new(x,z),.15f,.05f))Person(x,z);}
        }
    }

    private void OldPalace(float x,float z)
    {
        Claim(x,z,.1f,4.6f,3.2f);mesh.At(Surface(x,z),.1f);var stone=new Color("bfb196");
        foreach(int q in new[]{-1,1}){mesh.Box(q*2.2f,-1.2f,0,.22f,2.3f,3.0f,stone,Rubble);mesh.Box(0,-1.2f,q*1.5f,4.4f,2.3f,.22f,stone,Rubble);}
        foreach(var (u,v,w,d) in new[]{(-1.2f,-.7f,1.3f,.9f),(.4f,-.8f,1.1f,.8f),(1.4f,.2f,.9f,1.2f)}){var s=new Shell(u,v,w,d);mesh.Box(u,-.4f,v,w,1.5f,d,new("e0d3bb"),Plaster);for(int k=0;k<4;k++)Row(s,k,2,.55f,.15f,.34f,Wood,null,0);HipRoof(s,1.1f,.55f,.16f,WeatheredLead,Lead);}
        foreach(var (u,v) in new[]{(-1.5f,.8f),(-.5f,.7f),(.3f,.9f),(-1.7f,.1f),(1.7f,-1.0f)}){var c=mesh.World(new(u,0,v));Plant(R()<.6f?Cypress:Plane,c.X,c.Z,R(1.7f,2.4f));}
        Stamp(mask,new(x,z),3.4f,2);
    }

    // Landing stages, warehouses and boats on both banks, and the maiden's tower on its rock.
    private void IstanbulWaterfront(Func<float,float> galata)
    {
        foreach(float x in new[]{-9.6f,-5.0f,-1.6f,3.2f,8.4f,14.8f,21.5f,27.4f,36.2f,44.0f}){float z=HornAt(x);if(z<33)Wharf(x,R(2.0f,2.9f),z-.55f);}
        foreach(float x in new[]{-.6f,3.6f,8.0f,12.2f})Wharf(x,2.0f,galata(x)-1.7f);
        foreach(var (x,w) in new[]{(-7.4f,2.6f),(-3.2f,3.2f),(1.0f,2.8f),(5.8f,3.0f),(11.4f,2.6f),(17.8f,3.0f)})
        {
            float z=HornAt(x)-1.25f;if(!Fits(x,z,0,w,1.3f,.0f))continue;Claim(x,z,0,w+.1f,1.4f);Warehouse(x,z,0,w,1.3f);
        }
        Quayside(x=>HornAt(x),-12,30,-1,30,4,false,14,6,0,1,2,3,4,5);
        for(int i=0;i<190;i++){float x=R(-12,30),z=HornAt(x)-R(.3f,1.7f);if(Free(new(x,z),.14f,.05f)&&DryLand(x,z)>-.2f)Person(x,z);}
        for(int i=0;i<60;i++){float x=R(-2,15),z=galata(x)+R(.3f,1.3f);if(DryLand(x,z)>-.2f&&Free(new(x,z),.14f,.05f))Person(x,z);}
        // The maiden's tower.
        mesh.At(new(-37.8f,0,43));mesh.Lathe(Vector3.Down*1.6f,WetStone,Rubble,12,new(1.9f,0),new(1.6f,1.95f),new(1.62f,2.1f),new(.01f,2.12f));
        var keep=new Shell(0,0,1.25f,1.25f);mesh.Box(0,.4f,0,1.25f,1.9f,1.25f,new("d8ccb4"),Masonry);for(int s=0;s<4;s++)foreach(int q in new[]{-1,1})Window(keep,s,q*.3f,1.5f,.16f,.34f,Marble);HipRoof(keep,2.3f,.9f,.18f,WeatheredLead,Lead);Banner(0,2.9f,0,1.2f,new("9c2a26"));
        for(int i=0;i<26;i++){float a=R(0,Tau);Boulder(-37.8f+Cos(a)*R(1.6f,2.3f),R(-.25f,.05f),43+Sin(a)*R(1.6f,2.3f),R(.25f,.55f),.7f);}
    }
}
