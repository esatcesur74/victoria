using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// The great works of Osaka: Hideyoshi's castle with its black and gold keep on leaning walls of rough stone, the pagoda
// and halls of Shitennoji, temples and shrines with their gates, long timber bridges and the ships of the Inland Sea.
internal sealed partial class Port
{
    private static readonly Color[] MoatStone=[new("8f8b80"),new("9b968a"),new("85827a"),new("a39d8f")];
    private const float BaileyTop=3.45f, WardLevel=1.95f;

    // Dry stone face that leans back and steepens towards the top. The enemy stands on the left hand of a to b.
    private void Ishigaki(Vector2 a,Vector2 b,float foot,float top,float batter,bool parapet=true,params Vector2[] gates)
    {
        var t=(b-a).Normalized();float length=a.DistanceTo(b),yaw=Atan2(-t.Y,t.X);int n=Math.Max(2,(int)Ceiling(length/1.7f));const int rows=4;
        float Out(float k)=>batter*Pow(1-k,1.7f);var m=(a+b)/2;mesh.At(new(m.X,0,m.Y),yaw);var tone=Pick(MoatStone,.03f);
        Vector3 P(int i,int j){float k=j/(float)rows,o=Out(k),x=(i/(float)n-.5f)*length;if(i==0)x-=o;if(i==n)x+=o;return new(x,Mathf.Lerp(foot,top,k),o);}
        for(int i=0;i<n;i++)for(int j=0;j<rows;j++)mesh.Face(P(i,j),P(i+1,j),P(i+1,j+1),P(i,j+1),tone.Darkened(.10f*(1-j/(float)rows)+R(-.02f,.03f)),Rubble);
        // Long dressed blocks laid head and stretcher at the corners.
        foreach(int e in new[]{-1,1})for(int j=0;j<9;j++){float k=(j+.5f)/9,o=Out(k),y=Mathf.Lerp(foot,top,j/9f);if(y<-.35f)continue;float w=j%2==0?.62f:.36f;mesh.Box(e*(length/2+o-w/2+.03f),y,o-.17f,w,(top-foot)/9-.02f,.42f,tone.Lightened(.10f),Masonry);}
        mesh.Box(0,top-.10f,-.12f,length,.11f,.30f,tone.Lightened(.05f),Masonry);if(!parapet)return;
        Plastered(length,0,top,-.14f,t,m,gates);
    }
    // White wall with a skirt of charred boards, loopholes for bows and guns, and a coping of tile.
    private void Plastered(float length,float x0,float y,float z,Vector2 t,Vector2 m,Vector2[] gates)
    {
        int n=Math.Max(1,(int)(length/1.9f));float l=length/n;var tile=Kawara[0];
        for(int i=0;i<n;i++)
        {
            float x=x0+((i+.5f)/n-.5f)*length;var p=m+t*x;if(gates.Any(g=>g.DistanceTo(p)<1.75f))continue;var s=new Shell(x,z,l+.01f,.13f);
            mesh.Box(x,y,z,s.W,.50f,s.D,LimePlaster[0],Plaster);mesh.Box(x,y,z,s.W,.24f,s.D+.03f,CharredBoard);for(int k=0;k<4;k++)foreach(int side in new[]{0,1})Panel(s,side,((k+.5f)/4-.5f)*l,y+.30f,k%2==0?.045f:.085f,k%2==0?.13f:.085f,.010f,new("2c2623"));
            Gabled(s,y+.50f,.08f,.08f,tile,TubeTile,LimePlaster[0],Plaster,false,0);
        }
    }
    private void Dobei(Vector2 a,Vector2 b,float lift=0,params Vector2[] gates)
    {
        var t=(b-a).Normalized();float length=a.DistanceTo(b),yaw=Atan2(-t.Y,t.X);int n=Math.Max(1,(int)(length/3.6f));
        for(int i=0;i<n;i++){var m=a+t*length*((i+.5f)/n);if(Inland(m.X,m.Y)<.1f)continue;mesh.At(Surface(m.X,m.Y)+Vector3.Up*lift,yaw);mesh.Box(0,-.8f,0,length/n+.02f,.86f,.24f,MoatStone[1],Rubble);Plastered(length/n+.02f,0,.05f,0,t,m,gates);}
        for(float s=0;s<=length;s+=.3f){var p=a+t*s;if(!gates.Any(g=>g.DistanceTo(p)<1.2f)&&Inland(p.X,p.Y)>.05f)Claim(p.X,p.Y,yaw,.4f,.55f);}
    }
    // Block of leaning stone under a tower.
    private void StoneFoot(Shell s,float y0,float y1,float batter)
    {
        var tone=Pick(MoatStone,.03f);const int rows=4;float Out(float k)=>batter*Pow(1-k,1.7f);
        for(int side=0;side<4;side++)for(int j=0;j<rows;j++)
        {
            Vector3 P(float c,int r){float k=r/(float)rows,o=Out(k);float u=(side<2?s.W:s.D)/2+o,v=(side<2?s.D:s.W)/2+o;return Rim(s,side,c*u,Mathf.Lerp(y0,y1,k),v);}
            mesh.Face(P(-1,j),P(1,j),P(1,j+1),P(-1,j+1),tone.Darkened(.08f*(1-j/(float)rows)),Rubble);
        }
        for(int j=0;j<8;j++){float k=(j+.5f)/8,o=Out(k),y=Mathf.Lerp(y0,y1,j/8f);foreach(int p in new[]{-1,1})foreach(int q in new[]{-1,1}){bool a=(j+(p==q?0:1))%2==0;float w=a?.62f:.34f,d=a?.34f:.62f;mesh.Box(s.X+p*(s.W/2+o-w/2+.025f),y,s.Z+q*(s.D/2+o-d/2+.025f),w,(y1-y0)/8-.02f,d,tone.Lightened(.11f),Masonry);}}
        mesh.Box(s.X,y1-.02f,s.Z,s.W,.03f,s.D,new("b1a68f"),Paving);
    }
    // Triangular gable riding on a roof.
    private void Gablet(Shell s,int side,float u,float y,float v,float w,float h,float back,Color tile,Color wall,Color trim)
    {
        Vector3 F(float a,float b,float o)=>Rim(s,side,u+a,y+b,v+o);var l=F(-w/2,0,.07f);var r=F(w/2,0,.07f);var a=F(0,h,.07f);var lb=F(-w/2,0,-back);var rb=F(w/2,0,-back);var ab=F(0,h,-back);
        mesh.Face(F(-w/2+.04f,.02f,0),F(w/2-.04f,.02f,0),F(0,h-.03f,0),F(0,h-.03f,0),wall,Plaster);mesh.Face(r,rb,ab,a,tile,TubeTile);mesh.Face(lb,l,a,ab,tile,TubeTile);
        mesh.Beam(l,a,.075f,trim);mesh.Beam(r,a,.075f,trim);mesh.Beam(a+Vector3.Up*.03f,ab+Vector3.Up*.03f,.075f,tile.Lightened(.05f));
        // Pendant and tie carved and gilded.
        float k=h*.30f;mesh.Face(F(-k*.55f,h*.40f,.03f),F(k*.55f,h*.40f,.03f),F(0,h*.80f,.03f),F(0,h*.80f,.03f),GoldLeaf);mesh.Beam(F(-w*.30f,h*.16f,.02f),F(w*.30f,h*.16f,.02f),.035f,trim);
        foreach(int q in new[]{-1,1})mesh.Beam(F(q*w*.5f,0,.085f),F(q*w*.43f,h*.14f,.085f),.085f,GoldLeaf);mesh.Beam(F(0,h-.05f,.085f),F(0,h+.10f,.085f),.09f,GoldLeaf);
    }
    // The round tiles that close the rows at the eave, covered with gold leaf.
    private void GiltEave(Shell s,Vector2 low,float y,float curl)
    {
        for(int side=0;side<4;side++)
        {
            float len=side<2?low.X:low.Y,v=side<2?low.Y:low.X;int n=(int)(len*2/.15f);
            for(int i=0;i<=n;i++){float c=i*2f/n-1,lift=Max(0,(Abs(c)-.66f)/.34f);lift*=lift;var p=Rim(s,side,c*len,y+curl*lift,v+.015f);mesh.Box(p.X,p.Y-.035f,p.Z,.055f,.055f,.055f,GoldLeaf);}
        }
    }
    // One storey of the keep: black lacquered boards, a white band above, windows in pairs and fittings of gold.
    private void KeepStorey(Shell s,float y,float h,int bays,bool gold)
    {
        mesh.Box(s.X,y,s.Z,s.W,h,s.D,CharredBoard.Darkened(.12f));mesh.Box(s.X,y+h*.74f,s.Z,s.W+.015f,h*.26f,s.D+.015f,LimePlaster[2],Plaster);
        for(int side=0;side<4;side++)
        {
            float len=side<2?s.W:s.D;int n=side<2?bays:Math.Max(2,(int)Round(bays*s.D/s.W));
            for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*len;foreach(int q in new[]{-1,1})Pane(s,side,u+q*.115f,y+h*.26f,.17f,h*.40f,.022f,1,new("cbb68a"));Panel(s,side,u,y+h*.68f,.46f,.035f,.026f,GoldLeaf);if(gold)foreach(int q in new[]{-1,1})Panel(s,side,u+q*len/n*.40f,y+h*.30f,.10f,.14f,.020f,GoldLeaf);}
            for(int i=0;i<=n;i++)Panel(s,side,(i/(float)n-.5f)*(len-.05f),y,.05f,h,.016f,new("1f1b1a"));Panel(s,side,0,y+.02f,len,.05f,.020f,new("1f1b1a"));foreach(int q in new[]{-1,1})Panel(s,side,q*(len/2-.05f),y+.01f,.10f,.09f,.024f,GoldLeaf);
        }
    }
    private void Shachi(float x,float y,float z,int way)
    {
        // The fish that calls the rain, tail in the air.
        Vector3[] run=[new(0,0,0),new(-.03f,.12f,0),new(.0f,.24f,0),new(.07f,.34f,0),new(.10f,.44f,0)];float[] wide=[.15f,.14f,.11f,.08f,.05f];
        Vector3 At(Vector3 p)=>new(x+way*p.X,y+p.Y,z);for(int i=0;i<4;i++)mesh.Beam(At(run[i]),At(run[i+1]),wide[i],GoldLeaf);foreach(int q in new[]{-1,1}){mesh.Beam(At(run[4]),At(run[4]+new Vector3(.05f,.12f,0))+Vector3.Back*q*.06f,.035f,GoldLeaf);mesh.Beam(At(run[1]),At(run[1]+new Vector3(-.02f,.02f,0))+Vector3.Back*q*.13f,.035f,GoldLeaf.Darkened(.1f));}
    }
    // The great keep of 1585, five roofs without and more floors within. Drawn at about seven tenths of its height.
    private void Tenshu(float x,float z,float yaw)
    {
        Claim(x,z,yaw,7.4f,6.8f);mesh.At(Surface(x,z),yaw);var tile=new Color("646b70");var black=new Color("211d1c");var under=Wood.Darkened(.35f);const float foot=1.45f;
        StoneFoot(new(0,0,5.3f,4.6f),-.5f,foot,.80f);float y=foot;
        var a=new Shell(0,0,5.0f,4.3f);var b=new Shell(0,0,4.45f,3.75f);var c=new Shell(0,0,3.45f,2.85f);var e=new Shell(0,0,2.95f,2.40f);var f=new Shell(0,0,2.10f,1.66f);
        void Skirt(Shell s,Shell up,float rise,float eave,float curl){var low=new Vector2(s.W/2+eave,s.D/2+eave);Slopes(s,low,new(up.W/2,up.D/2),y,rise,curl,tile,2,.06f,under);GiltEave(s,low,y,curl);y+=rise*.94f;}
        KeepStorey(a,y,.80f,6,false);y+=.80f;float y1=y;Skirt(a,b,.40f,.36f,.10f);foreach(int side in new[]{2,3})Gablet(a,side,0,y1+.05f,a.W/2+.14f,1.5f,.62f,.6f,tile,LimePlaster[2],black);
        KeepStorey(b,y,.64f,5,true);y+=.64f;float y2=y;Skirt(b,c,.72f,.38f,.12f);
        // The second roof is that of a hall in itself, with a gable as wide as the tower above it.
        foreach(int side in new[]{0,1})Gablet(b,side,0,y2+.10f,b.D/2+.06f,2.9f,1.12f,.75f,tile,LimePlaster[2],black);foreach(int side in new[]{2,3})foreach(int q in new[]{-1,1})Gablet(b,side,q*.86f,y2+.08f,b.W/2+.10f,1.15f,.56f,.7f,tile,LimePlaster[2],black);
        KeepStorey(c,y,.62f,4,true);y+=.62f;float y3=y;Skirt(c,e,.34f,.32f,.10f);foreach(int side in new[]{0,1})Gablet(c,side,0,y3+.04f,c.D/2+.12f,1.25f,.52f,.5f,tile,LimePlaster[2],black);
        KeepStorey(e,y,.50f,3,true);y+=.50f;float y4=y;Skirt(e,f,.46f,.32f,.11f);foreach(int side in new[]{2,3})Gablet(e,side,0,y4+.05f,e.W/2+.08f,1.2f,.52f,.6f,tile,LimePlaster[2],black);
        // Top floor: a balcony with a black rail, tigers and cranes of gold on lacquer, screens on every side.
        var deck=new Shell(0,0,f.W+.56f,f.D+.56f);mesh.Box(0,y-.05f,0,deck.W,.07f,deck.D,black);mesh.Box(0,y,0,f.W,.66f,f.D,black);
        for(int side=0;side<4;side++)
        {
            float len=side<2?f.W:f.D,dl=side<2?deck.W:deck.D;Panel(f,side,0,y+.02f,len,.18f,.014f,black.Lightened(.04f));int n=side<2?4:3;for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*len;Panel(f,side,u,y+.20f,len/n*.80f,.28f,.018f,i%3==1?new("ece4cf"):GoldLeaf.Lightened(.06f));Panel(f,side,u,y+.52f,len/n*.70f,.10f,.018f,GoldLeaf);Panel(f,side,u,y+.05f,len/n*.62f,.12f,.020f,GoldLeaf);}
            foreach(float k in new[]{.10f,.20f})mesh.Beam(On(deck,side,-dl/2-.06f,y+k,-.02f),On(deck,side,dl/2+.06f,y+k,-.02f),.03f,black);for(int i=0;i<=6;i++){var p=On(deck,side,(i/6f-.5f)*dl,y,-.02f);mesh.Beam(p,p+Vector3.Up*.24f,.03f,black);mesh.Box(p.X,p.Y+.22f,p.Z,.045f,.045f,.045f,GoldLeaf);}
        }
        y+=.66f;verge=LimePlaster[2];TileRoof(f,y,1.0f,.42f,.17f,tile,1,.07f,under);verge=null;GiltEave(f,new(f.W/2+.42f,f.D/2+.42f),y,.17f);
        foreach(int side in new[]{0,1})Gablet(f,side,0,y+.02f,f.D/2+.26f,1.0f,.36f,.4f,tile,GoldLeaf,black);foreach(int q in new[]{-1,1})Shachi(q*(f.W/2+.05f),y+1.02f,0,-q);
        // Entrance tower at the foot of the keep.
        var g=new Shell(3.35f,.35f,1.5f,2.2f);StoneFoot(new(g.X,g.Z,1.6f,2.3f),-.5f,.55f,.3f);KeepStorey(g,.55f,.62f,2,false);verge=LimePlaster[2];TileRoof(g,1.17f,.62f,.24f,.09f,tile,1,.05f,under);verge=null;
    }
    // Corner turret in white plaster over boards, two or three floors, each a little smaller than the one below.
    private void Yagura(Vector2 at,float yaw,float y,float w,float d,int floors,float foot=0)
    {
        Claim(at.X,at.Y,yaw,w+.5f,d+.5f);mesh.At(new(at.X,y,at.Y),yaw);var tile=Kawara[random.Next(3)];var under=Wood.Darkened(.3f);float h=.60f,b=0;if(foot>0){StoneFoot(new(0,0,w+.10f,d+.10f),-1.2f,foot,.25f);b=foot;}
        for(int k=0;k<floors;k++)
        {
            float cut=k*.42f;var s=new Shell(0,0,w-cut,d-cut);mesh.Box(0,b,0,s.W,h,s.D,LimePlaster[0],Plaster);mesh.Box(0,b,0,s.W+.03f,h*.50f,s.D+.03f,CharredBoard);
            for(int side=0;side<4;side++){float len=side<2?s.W:s.D;int n=Math.Max(1,(int)(len/.62f));for(int i=0;i<n;i++)Pane(s,side,((i+.5f)/n-.5f)*len,b+h*.54f,.22f,.18f,.018f,1,LimePlaster[2]);int m=(int)(len/.2f);for(int i=0;i<=m;i++)Panel(s,side,(i/(float)m-.5f)*len,b,.022f,h*.50f,.022f,CharredBoard.Lightened(.09f));}
            b+=h;if(k==floors-1){verge=LimePlaster[2];TileRoof(s,b,Min(s.W,s.D)*.40f,.24f,.10f,tile,1,.05f,under);verge=null;foreach(int q in new[]{-1,1})if(s.W>s.D)mesh.Box(q*(s.W/2+.0f),b+Min(s.W,s.D)*.40f+.05f,0,.08f,.16f,.08f,tile.Lightened(.08f));}
            else{Slopes(s,new(s.W/2+.24f,s.D/2+.24f),new(s.W/2-.21f,s.D/2-.21f),b,.24f,.08f,tile,2,.045f,under);b+=.23f;h*=.94f;}
        }
    }
    // Gate under a long turret between two piers of stone; the road passes between leaves bound with iron.
    private void CastleGate(Vector2 at,float yaw,float y,float w=4.4f)
    {
        Claim(at.X,at.Y,yaw,w,1.9f);mesh.At(new(at.X,y,at.Y),yaw);const float gap=1.55f,h=1.10f;float p=(w-gap)/2;var wood=new Color("3b2f27");
        foreach(int q in new[]{-1,1}){StoneFoot(new(q*(gap/2+p/2),0,p,1.55f),-1.0f,h,.16f);mesh.Beam(new(q*gap*.46f,-.1f,.35f),new(q*gap*.46f,h,.35f),.17f,wood);mesh.Beam(new(q*gap*.46f,-.1f,-.35f),new(q*gap*.46f,h,-.35f),.15f,wood);}
        mesh.Box(0,h-.20f,.30f,gap,.22f,.26f,wood);foreach(int q in new[]{-1,1}){var leaf=new Shell(q*gap*.42f,-.18f,.07f,.62f);mesh.Box(leaf.X,-.05f,leaf.Z,leaf.W,h-.14f,leaf.D,wood.Lightened(.05f));foreach(int side in new[]{2,3})for(int k=0;k<4;k++)Panel(leaf,side,0,.05f+k*.23f,.60f,.04f,.008f,new("5a5c5e"));}
        var s=new Shell(0,0,w-.30f,1.36f);mesh.Box(0,h,0,s.W,.62f,s.D,LimePlaster[0],Plaster);mesh.Box(0,h,0,s.W+.03f,.28f,s.D+.03f,CharredBoard);for(int side=0;side<4;side++){int n=side<2?5:1;for(int i=0;i<n;i++)Pane(s,side,((i+.5f)/n-.5f)*(side<2?s.W:s.D)*.92f,h+.32f,.26f,.18f,.018f,1,LimePlaster[2]);}
        verge=LimePlaster[2];TileRoof(s,h+.62f,.68f,.26f,.11f,Kawara[0],1,.055f,Wood.Darkened(.3f));verge=null;
    }

    // Five-storeyed tower: broad eaves one over the other on a mast that carries nine rings of bronze.
    private void FiveRoofs(float x,float z,float yaw,float w,Color paint)
    {
        Claim(x,z,yaw,w+1.0f,w+1.0f);mesh.At(Surface(x,z),yaw);var tile=Kawara[2];var under=new Color("d9cdb4").Darkened(.35f);mesh.Box(0,-.6f,0,w+.72f,.78f,w+.72f,new("a8a294"),Masonry);float y=.18f,h=.64f;
        for(int k=0;k<5;k++)
        {
            float b=w*(1-.085f*k);var s=new Shell(0,0,b,b);mesh.Box(0,y,0,b-.06f,h,b-.06f,LimePlaster[2],Plaster);for(int side=0;side<4;side++){for(int i=0;i<4;i++){var p=On(s,side,(i/3f-.5f)*(b-.07f),y,-.03f);mesh.Beam(p,p+Vector3.Up*h,.065f,paint);}Pane(s,side,0,y+.03f,b*.25f,h*.72f,.0f,2,paint);foreach(int q in new[]{-1,1})Pane(s,side,q*b*.32f,y+h*.28f,b*.20f,h*.36f,.0f,1,new("4f7a5a"));}
            for(int j=0;j<2;j++)mesh.Box(0,y+h-.10f+.08f*j,0,b+.14f+.20f*j,.085f,b+.14f+.20f*j,j==0?paint:paint.Lightened(.05f));y+=h+.04f;float up=k<4?w*(1-.085f*(k+1))+.16f:.10f;var low=new Vector2(b/2+.56f,b/2+.56f);
            Slopes(s,low,new(up/2,up/2),y,k<4?.38f:.74f,.15f,tile,2,.05f,under);y+=k<4?.35f:.74f;if(k<4){var g=new Shell(0,0,up+.12f,up+.12f);mesh.Box(0,y-.03f,0,g.W,.05f,g.D,paint);for(int side=0;side<4;side++)mesh.Beam(On(g,side,-g.W/2,y+.12f,0),On(g,side,g.W/2,y+.12f,0),.028f,paint);}h*=.90f;
        }
        var bronze=new Color("5f7a66");mesh.Box(0,y-.06f,0,.24f,.12f,.24f,bronze);mesh.Beam(new(0,y,0),new(0,y+1.75f,0),.04f,bronze);for(int i=0;i<9;i++)mesh.Lathe(new(0,y+.28f+i*.125f,0),bronze,Lead,12,new(.06f,0),new(.155f-.006f*i,.012f),new(.155f-.006f*i,.04f),new(.05f,.05f));mesh.Lathe(new(0,y+1.62f,0),GoldLeaf,Masonry,8,new(.03f,0),new(.075f,.07f),new(.04f,.15f),new(.004f,.24f));
    }
    // Hall of a temple: posts, plaster and plank doors on a stone platform, under a roof as high again as the walls.
    private void Hondo(Shell s,float y,float h,Color paint,bool twice,int form=1)
    {
        mesh.Box(s.X,y-.6f,s.Z,s.W+.62f,.76f,s.D+.62f,new("a49d8d"),Masonry);y+=.16f;var core=new Shell(s.X,s.Z,s.W-.06f,s.D-.06f);mesh.Box(s.X,y,s.Z,core.W,h,core.D,LimePlaster[1],Plaster);var tile=Pick(Kawara,.05f);var under=paint.Darkened(.35f);
        for(int side=0;side<4;side++)
        {
            float len=side<2?s.W:s.D;int n=Math.Max(3,(int)Round(len/.62f));if(n%2==0)n++;for(int i=0;i<=n;i++){var p=On(s,side,(i/(float)n-.5f)*(len-.08f),y,-.03f);mesh.Beam(p,p+Vector3.Up*h,.075f,paint);}
            for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*(len-.08f),b=len/n-.10f;if(side==0)Pane(core,side,u,y+.03f,b,h*.80f,.016f,Abs(i-n/2)<2?1:2,paint);else if(i%2==n/2%2)Pane(core,side,u,y+.03f,b,h*.76f,.016f,2,paint);else Pane(core,side,u,y+h*.36f,b*.8f,h*.36f,.016f,1,paint.Lerp(new("4f7a5a"),.5f));}
            mesh.Beam(On(s,side,-len/2,y+h*.86f,.01f),On(s,side,len/2,y+h*.86f,.01f),.05f,paint);
        }
        for(int j=0;j<2;j++)mesh.Box(s.X,y+h-.05f+.08f*j,s.Z,s.W+.12f+.18f*j,.085f,s.D+.12f+.18f*j,paint.Darkened(.06f*j));float top=y+h+.10f,eave=.52f;verge=LimePlaster[2];
        if(twice){var up=new Shell(s.X,s.Z,s.W*.78f,s.D-s.W*.22f);Slopes(s,new(s.W/2+eave,s.D/2+eave),new(up.W/2,up.D/2),top,.34f,.13f,tile,2,.055f,under);top+=.32f;mesh.Box(s.X,top,s.Z,up.W,.30f,up.D,LimePlaster[1],Plaster);mesh.Box(s.X,top+.20f,s.Z,up.W+.14f,.12f,up.D+.14f,paint);s=up;top+=.31f;}
        TileRoof(s,top,(Min(s.W,s.D)/2+eave)*.92f,eave,.16f,tile,form,.075f,under);verge=null;
    }
    // Two-storeyed gate, or a plain one under a single gabled roof.
    private void TempleGate(float z,float w,Color paint,bool grand)
    {
        var tile=Pick(Kawara,.04f);const float h=.86f;float d=grand?1.0f:.56f;foreach(float x in new[]{-w/2,-w*.18f,w*.18f,w/2})foreach(int q in new[]{-1,1})mesh.Beam(new(x,-.1f,z+q*d*.42f),new(x,h,z+q*d*.42f),.095f,paint);foreach(int q in new[]{-1,1})mesh.Box(q*w*.34f,-.1f,z,w*.30f,h+.05f,.08f,LimePlaster[0],Plaster);
        mesh.Box(0,h-.10f,z,w+.16f,.16f,d+.02f,paint);if(!grand){Gabled(new(0,z,w+.10f,d),h+.06f,.32f,.20f,tile,TubeTile,LimePlaster[0],Plaster,false,.16f);return;}
        var s=new Shell(0,z,w+.10f,d+.06f);mesh.Box(0,h+.06f,z,w+.44f,.06f,d+.42f,paint.Darkened(.1f));mesh.Box(0,h+.12f,z,w*.92f,.46f,d*.86f,LimePlaster[1],Plaster);for(int i=0;i<4;i++)foreach(int q in new[]{-1,1})mesh.Beam(new((i/3f-.5f)*w*.92f,h+.1f,z+q*d*.43f),new((i/3f-.5f)*w*.92f,h+.58f,z+q*d*.43f),.06f,paint);
        var rail=new Shell(0,z,w+.40f,d+.38f);for(int side=0;side<4;side++){float len=side<2?rail.W:rail.D;mesh.Beam(On(rail,side,-len/2,h+.27f,0),On(rail,side,len/2,h+.27f,0),.03f,paint);}verge=LimePlaster[2];TileRoof(s,h+.60f,.74f,.42f,.14f,tile,1,.06f,paint.Darkened(.35f));verge=null;
    }
    // Temple of a town quarter: gate, court, main hall, living rooms and a bell under its own roof.
    private void Tera(float x,float z,float yaw,float w,float d,bool grand=false)
    {
        if(!Fits(x,z,yaw,w,d,.2f)){if(Settle(x,z,yaw,w,d)is not Vector2 p||p.DistanceTo(new(x,z))>7)return;x=p.X;z=p.Y;}
        Claim(x,z,yaw,w+.2f,d+.2f);mesh.At(Surface(x,z),yaw);var paint=Pick(Cedar,.05f);var lime=LimePlaster[random.Next(3)];var tile=Pick(Kawara,.05f);
        mesh.Box(0,-.6f,0,w-.08f,.62f,d-.08f,new Color("bbb09a").Darkened(R(0,.06f)),Paving);foreach(int q in new[]{-1,1}){LotWall(q*(w/2-.05f),-d/2+.05f,q*(w/2-.05f),d/2-.05f,.54f,lime,tile);LotWall(q*w*.16f,d/2-.05f,q*(w/2-.05f),d/2-.05f,.54f,lime,tile);}LotWall(-w/2+.05f,-d/2+.05f,w/2-.05f,-d/2+.05f,.54f,lime,tile);
        TempleGate(d/2-.30f,w*.27f,paint,grand);float a=Min(w*.62f,grand?4.6f:2.7f),b=Min(d*.40f,grand?3.4f:2.1f);Hondo(new(0,-d/2+b/2+.62f,a,b),.02f,grand?.82f:.62f,paint,grand);
        var rooms=new Shell(w/2-.68f,d*.02f,.92f,Min(1.7f,d*.32f));mesh.Box(rooms.X,-.1f,rooms.Z,rooms.W,.62f,rooms.D,lime,Plaster);Screens(rooms,3,.04f,.46f,3,paint);Gabled(rooms,.52f,.36f,.14f,tile,TubeTile,lime,Plaster,true);
        float u=-w/2+.72f,v=d*.20f;mesh.Box(u,-.1f,v,.92f,.28f,.92f,new("9d978a"),Masonry);foreach(int p in new[]{-1,1})foreach(int q in new[]{-1,1})mesh.Beam(new(u+p*.34f,.1f,v+q*.34f),new(u+p*.27f,.88f,v+q*.27f),.07f,paint);mesh.Lathe(new(u,.42f,v),new("4f6a58"),Lead,12,new(.15f,0),new(.155f,.05f),new(.13f,.24f),new(.10f,.33f),new(.01f,.36f));verge=LimePlaster[2];TileRoof(new(u,v,.66f,.66f),.88f,.46f,.24f,.10f,tile,1,.045f,paint.Darkened(.3f));verge=null;
        foreach(var (k,m) in new[]{(-.30f,-.02f),(.18f,.28f),(-.16f,.30f),(.34f,-.36f),(-.38f,-.38f)})if(R()<.8f){var p=mesh.World(new(k*w,0,m*d));Plant(R()<.6f?Pine:R()<.5f?Cypress:Elm,p.X,p.Z,R(1.1f,2.1f));}
    }
    private void Torii(float x,float z,float yaw,float w,Color paint)
    {
        mesh.At(Surface(x,z),yaw);float h=w*.95f;foreach(int q in new[]{-1,1}){mesh.Box(q*w*.44f,-.2f,0,.20f,.30f,.20f,new("8f8b82"),Masonry);mesh.Beam(new(q*w*.45f,0,0),new(q*w*.40f,h,0),.11f,paint);}
        mesh.Beam(new(-w*.50f,h*.76f,0),new(w*.50f,h*.76f,0),.08f,paint);mesh.Box(0,h*.80f,0,.10f,h*.16f,.07f,paint);for(int q=-1;q<2;q+=2){mesh.Beam(new(0,h,0),new(q*w*.44f,h+.02f,0),.12f,paint);mesh.Beam(new(q*w*.44f,h+.02f,0),new(q*w*.66f,h+.09f,0),.12f,paint);mesh.Beam(new(0,h+.10f,0),new(q*w*.44f,h+.12f,0),.09f,CharredBoard);mesh.Beam(new(q*w*.44f,h+.12f,0),new(q*w*.69f,h+.20f,0),.09f,CharredBoard);}
    }
    // Shrine in its grove: a gateway, stone lanterns, a hall for worship and the god's house behind a fence.
    private void Jinja(float x,float z,float yaw,float w,float d,Color paint)
    {
        if(!Fits(x,z,yaw,w,d,.2f)){if(Settle(x,z,yaw,w,d)is not Vector2 p||p.DistanceTo(new(x,z))>7)return;x=p.X;z=p.Y;}
        Claim(x,z,yaw,w+.1f,d+.1f);var g=new Vector2(x+Sin(yaw)*(d/2-.35f),z+Cos(yaw)*(d/2-.35f));Torii(g.X,g.Y,yaw,1.35f,paint);mesh.At(Surface(x,z),yaw);mesh.Box(0,-.6f,0,w*.62f,.615f,d-.4f,new("c3b799"),Paving);var bark=new Color("6a5744");
        void House(Shell s,float y,float h,bool horns){mesh.Box(s.X,y-.4f,s.Z,s.W+.40f,.52f,s.D+.40f,new("9d978a"),Masonry);y+=.12f;mesh.Box(s.X,y,s.Z,s.W,h,s.D,LimePlaster[2],Plaster);for(int side=0;side<4;side++){float len=side<2?s.W:s.D;int n=Math.Max(2,(int)Round(len/.5f));for(int i=0;i<=n;i++){var p=On(s,side,(i/(float)n-.5f)*(len-.04f),y,.0f);mesh.Beam(p,p+Vector3.Up*h,.07f,paint);}if(side==0)for(int i=0;i<n;i++)Pane(s,0,((i+.5f)/n-.5f)*len,y+.02f,len/n*.78f,h*.82f,.014f,1,paint);foreach(float k in new[]{.0f,.92f})mesh.Beam(On(s,side,-len/2,y+h*k+.02f,.02f),On(s,side,len/2,y+h*k+.02f,.02f),.045f,paint);}
            cover=Thatch;verge=LimePlaster[2];TileRoof(s,y+h,(Min(s.W,s.D)/2+.40f)*.95f,.40f,.13f,bark,1,.06f,paint.Darkened(.3f));cover=TubeTile;verge=null;float r=y+h+(Min(s.W,s.D)/2+.40f)*.95f;if(!horns)return;foreach(int e in new[]{-1,1})foreach(int q in new[]{-1,1})mesh.Beam(new(s.X+e*s.W*.42f,r-.10f,s.Z-q*.10f),new(s.X+e*s.W*.42f,r+.42f,s.Z+q*.24f),.045f,GoldLeaf.Darkened(.15f));for(int i=0;i<4;i++)Drum(new(s.X+(i-1.5f)*s.W*.20f,r+.10f,s.Z-.16f),new(s.X+(i-1.5f)*s.W*.20f,r+.10f,s.Z+.16f),.055f,GoldLeaf.Darkened(.1f));}
        House(new(0,-d*.04f,w*.44f,1.05f),.0f,.56f,false);House(new(0,-d*.33f,w*.30f,1.0f),.14f,.56f,true);
        foreach(int q in new[]{-1,1}){for(int i=0;i<3;i++){float v=d*(.14f+.10f*i);mesh.Box(q*.62f,-.1f,v,.13f,.36f,.13f,new("a39d90"),Masonry);mesh.Box(q*.62f,.26f,v,.20f,.15f,.20f,new("b1ab9d"),Masonry);mesh.Box(q*.62f,.41f,v,.27f,.05f,.27f,new("8f8a7f"),Masonry);}mesh.Box(q*w*.30f,-.1f,-d*.22f,.05f,.52f,d*.46f,paint);}mesh.Box(0,-.1f,-d*.45f,w*.60f,.52f,.05f,paint);
        for(int i=0;i<10;i++){float a=R(-.47f,.47f),b=R(-.48f,.40f);if(Abs(a)<.30f&&b>-.42f)continue;var p=mesh.World(new(a*w,0,b*d));Plant(R()<.55f?Cypress:R()<.6f?Oak:Pine,p.X,p.Z,R(1.6f,2.8f));}
    }

    // Timber bridge on rows of piles, humped in the middle for the lighters; bronze caps on the posts of the finer ones.
    private void Soribashi(Vector2 from,Vector2 to,float width,float rise,bool caps)
    {
        bool Rest(ref Vector2 foot,Vector2 outward){for(int i=0;i<16;i++,foot+=outward*.15f)if(Inland(foot.X,foot.Y)>.30f)return true;return false;}
        var way=(to-from).Normalized();if(!Rest(ref from,-way)||!Rest(ref to,way))return;float length=from.DistanceTo(to),yaw=Atan2(-way.Y,way.X);var mid=(from+to)/2;float a0=Surface(from.X,from.Y).Y+.03f,a1=Surface(to.X,to.Y).Y+.03f;mesh.At(new(mid.X,0,mid.Y),yaw);
        var wood=Pick([new Color("8a7458"),new("7c684f"),new("967f61")],.04f);float Deck(float u)=>Mathf.Lerp(a0,a1,u/length+.5f)+rise*(1-4*u*u/(length*length));int n=Math.Max(8,(int)(length/.42f));
        for(int i=0;i<n;i++)
        {
            float a=length*(i/(float)n-.5f),b=a+length/n,da=Deck(a),db=Deck(b);mesh.Face(new(a,da,width/2),new(b,db,width/2),new(b,db,-width/2),new(a,da,-width/2),wood.Lightened(.10f-i%2*.05f));mesh.Face(new(a,da-.13f,-width/2),new(b,db-.13f,-width/2),new(b,db-.13f,width/2),new(a,da-.13f,width/2),wood.Darkened(.4f));
            foreach(int q in new[]{-1,1}){float w=q*width/2;Vector3 p0=new(a,da-.13f,w),p1=new(b,db-.13f,w),p2=new(b,db,w),p3=new(a,da,w);if(q>0)mesh.Face(p0,p1,p2,p3,wood.Darkened(.15f));else mesh.Face(p1,p0,p3,p2,wood.Darkened(.15f));foreach(float k in new[]{.14f,.27f})mesh.Beam(new(a,da+k,w*.96f),new(b,db+k,w*.96f),k>.2f?.045f:.032f,wood.Darkened(.08f));if(i%2==0){mesh.Beam(new(a,da,w*.96f),new(a,da+.31f,w*.96f),.045f,wood.Darkened(.1f));if(caps&&i%4==0)mesh.Lathe(new(a,da+.30f,w*.96f),new("6f8a72"),Lead,7,new(.03f,0),new(.045f,.04f),new(.02f,.07f),new(.035f,.10f),new(.003f,.15f));}}
        }
        int rows=Math.Max(1,(int)Round(length/1.25f)-1);for(int i=1;i<=rows;i++){float u=length*(i/(rows+1f)-.5f),y=Deck(u)-.12f;for(int k=-1;k<2;k++)mesh.Beam(new(u,-1.2f,k*width*.42f),new(u,y,k*width*.40f),.10f,wood.Darkened(.32f));mesh.Beam(new(u,y,-width*.52f),new(u,y,width*.52f),.10f,wood.Darkened(.2f));mesh.Beam(new(u,.18f,-width*.44f),new(u,.18f,width*.44f),.055f,wood.Darkened(.3f));}
        for(float t=-length/2;t<=length/2;t+=.3f)Claim(mid.X+way.X*t,mid.Y+way.Y*t,yaw,.5f,width+.3f,Way);
        for(int i=0;i<length*1.5f;i++){float u=R(-.46f,.46f)*length;Stand(mesh.World(new(u,Deck(u),R(-.36f,.36f)*width)),yaw+(R()<.5f?PI/2:-PI/2)+R(-.3f,.3f));}
    }
    private void SoribashiAlong(Vector2[] bends,float width,float rise,bool caps,float most=11)
    {
        var line=Curve(bends);bool wet=false;Vector2 start=default;
        for(int i=0;i<line.Length;i++){bool now=Inland(line[i].X,line[i].Y)<.25f;if(now&&!wet)start=line[Math.Max(0,i-1)];if(!now&&wet&&start.DistanceTo(line[i])<most)Soribashi(start,line[i],width,rise,caps);wet=now;}
    }

    // River boat with a rockered bottom and a cut-away stern. Loads: 0 rice, 1 timber, 2 passengers, 3 a roofed barge, 4 nets.
    private void RiverBoat(float x,float z,float yaw,int load,float k=1)
    {
        mesh.At(new(x,.02f,z),yaw);var hull=Pick([new("8a6f4d"),new("7a6143"),new("987c58"),new("6b563e")],.06f);const int n=7;
        Vector3 P(int i,float side,float y){float t=i/(float)n*2-1,b=.27f*(t>0?1-.80f*Pow(t,2.6f):1-.22f*t*t);return new Vector3(t*1.40f,y+(y>0?.26f*Pow(Abs(t),2.2f)*(t>0?1:.7f):.08f*t*t),side*b)*k;}
        for(int i=0;i<n;i++){foreach(int q in new[]{-1,1}){Vector3 a=P(i,q*.80f,-.2f),b=P(i+1,q*.80f,-.2f),c=P(i+1,q,.18f),e=P(i,q,.18f);if(q>0)mesh.Face(a,b,c,e,hull);else mesh.Face(b,a,e,c,hull);mesh.Beam(e,c,.045f*k,hull.Lightened(.14f));}mesh.Face(P(i,.88f,.06f),P(i+1,.88f,.06f),P(i+1,-.88f,.06f),P(i,-.88f,.06f),hull.Lightened(.10f));}
        {Vector3 a=P(0,.8f,-.2f),b=P(0,-.8f,-.2f),c=P(0,-1,.18f),d=P(0,1,.18f);mesh.Face(b,a,d,c,hull.Darkened(.1f));}
        if(load==0){Bales(-.35f*k,.06f*k,0,3,2,true);Bales(.02f*k,.06f*k,0,3,2,true);Bales(.38f*k,.06f*k,0,3,1,true);}
        else if(load==1)for(int i=0;i<6;i++)mesh.Beam(new Vector3(-1.0f,.12f+.07f*(i/3),(i%3-1)*.10f)*k,new Vector3(1.0f,.14f+.07f*(i/3),(i%3-1)*.10f)*k,.075f*k,Pick([new("b08d60"),new("a07c50")],.08f));
        else if(load==2)for(int i=0;i<4;i++)Stand(mesh.World(new Vector3(-.5f+i*.30f,.08f,R(-.08f,.08f))*k),yaw+PI/2+R(-.4f,.4f));
        else if(load==3){var s=new Shell(-.12f*k,0,1.10f*k,.40f*k);foreach(int p in new[]{-1,0,1})foreach(int q in new[]{-1,1})mesh.Beam(new(s.X+p*s.W*.46f,.08f*k,q*s.D*.46f),new(s.X+p*s.W*.46f,.56f*k,q*s.D*.46f),.028f,Vermilion.Darkened(.1f));foreach(int side in new[]{0,1})for(int i=0;i<4;i++)Panel(s,side,((i+.5f)/4-.5f)*s.W,.34f*k,s.W/4*.9f,.20f*k,0,i%2==0?new("d8c79a"):new("c9b683"),Cloth);Gabled(s,.55f*k,.14f*k,.08f,new("6a5744"),Thatch,LimePlaster[0],0,false,.10f);}
        else for(int i=0;i<3;i++)mesh.Dome(new Vector3(-.5f+.4f*i,.08f,0)*k,.15f*k,.10f*k,Pick([new("4c5a5e"),new("7a5a3c"),new("5f6a50")],.08f),Cloth,8,2);
        Stand(mesh.World(new Vector3(-1.12f,.18f,.0f)*k),yaw+PI/2);if(load<2){mesh.Beam(new Vector3(-1.0f,.62f,.04f)*k,new Vector3(-1.75f,-.25f,.30f)*k,.03f*k,Khar[0]);}
    }
    // Coaster of the Inland Sea: high stern and hanging rudder, latticed sides that hold in the deck cargo, one broad white sail.
    private void Coaster(float x,float z,float yaw,bool sail,float k=1)
    {
        mesh.At(new(x,0,z),yaw);var hull=Pick([new("7d6446"),new("8d7250"),new("6d563c")],.05f);const int n=9;
        Vector3 P(int i,float side,float y){float t=i/(float)n*2-1,b=.62f*(t>0?1-.86f*Pow(t,2.4f):1-.30f*t*t),up=y>0?.62f*Pow(Abs(t),2.4f)*(t<0?1.15f:.95f):0;return new Vector3(t*2.3f+(y>0?.35f*Pow(Max(0,t),3):0),y+up,side*b)*k;}
        for(int i=0;i<n;i++){foreach(int q in new[]{-1,1}){foreach(var (y0,y1,s0,s1,c) in new[]{(-.4f,.16f,.62f,.95f,hull.Darkened(.18f)),(.16f,.46f,.95f,1f,hull)}){Vector3 a=P(i,q*s0,y0),b=P(i+1,q*s0,y0),d=P(i+1,q*s1,y1),e=P(i,q*s1,y1);if(q>0)mesh.Face(a,b,d,e,c);else mesh.Face(b,a,e,d,c);}mesh.Beam(P(i,q,.46f),P(i+1,q,.46f),.07f*k,hull.Lightened(.14f));mesh.Beam(P(i,q*1.02f,.24f),P(i+1,q*1.02f,.24f),.05f*k,hull.Darkened(.3f));
                // Lattice bulwark amidships.
                if(i is >1 and <6){Vector3 a=P(i,q,.48f),b=P(i+1,q,.48f);for(int j=0;j<4;j++){var p=a.Lerp(b,j/4f);mesh.Beam(p,p+Vector3.Up*.26f*k,.03f*k,hull.Lightened(.2f));}foreach(float h in new[]{.13f,.26f})mesh.Beam(a+Vector3.Up*h*k,b+Vector3.Up*h*k,.035f*k,hull.Lightened(.2f));}}
            mesh.Face(P(i,.96f,.30f),P(i+1,.96f,.30f),P(i+1,-.96f,.30f),P(i,-.96f,.30f),hull.Lightened(.12f));}
        {Vector3 a=P(0,.62f,-.4f),b=P(0,-.62f,-.4f),c=P(0,-1,.46f),d=P(0,1,.46f);mesh.Face(b,a,d,c,hull.Darkened(.12f));}mesh.Box(-2.52f*k,-.55f*k,0,.42f*k,1.35f*k,.06f*k,hull.Darkened(.25f));mesh.Beam(new Vector3(-2.5f,.82f,0)*k,new Vector3(-1.5f,1.06f,0)*k,.07f*k,hull);
        var cabin=new Shell(-1.25f*k,0,.95f*k,.78f*k);mesh.Box(cabin.X,.35f*k,0,cabin.W,.44f*k,cabin.D,hull.Lightened(.06f));Gabled(cabin,.79f*k,.16f*k,.06f,Shingle[1],Slate,hull,0,false,.06f);
        for(int j=0;j<3;j++){if(R()<.55f)Bales((-.35f+j*.42f)*k,.34f*k,0,random.Next(4,6),random.Next(2,4),true);else for(int i=0;i<4;i++)Barrel((-.35f+j*.42f)*k,.34f*k,(i-1.5f)*.22f*k,.11f*k);}
        mesh.Beam(new Vector3(.30f,.1f,0)*k,new Vector3(.30f,3.3f,0)*k,.10f*k,Wood);mesh.Beam(new Vector3(.30f,3.25f,0)*k,new Vector3(2.55f,1.10f,0)*k,.018f*k,Khar[1]);mesh.Beam(new Vector3(.30f,3.25f,0)*k,new Vector3(-2.1f,1.0f,0)*k,.018f*k,Khar[1]);
        if(!sail){mesh.Beam(new Vector3(.36f,1.05f,-1.0f)*k,new Vector3(.36f,1.05f,1.0f)*k,.09f*k,Wood);for(int i=0;i<6;i++)mesh.Dome(new Vector3(.36f,1.07f,(i-2.5f)*.33f)*k,.17f*k,.12f*k,new("e3dac4"),Cloth,7,2);}
        else{mesh.Beam(new Vector3(.42f,3.1f,-1.12f)*k,new Vector3(.42f,3.1f,1.12f)*k,.07f*k,Wood);const int cols=6,rows=5;for(int i=0;i<cols;i++)for(int j=0;j<rows;j++){Vector3 S(float u,float v)=>new Vector3(.44f+.62f*Sin(PI*(.12f+.80f*v))*(1-.35f*u*u),1.0f+2.08f*(1-v),u*1.06f)*k;float a=i*2f/cols-1,b=(i+1)*2f/cols-1,c=j/(float)rows,d=(j+1f)/rows;var tone=new Color("e8dfca").Darkened((i%2)*.05f);if(i==1)tone=new("4a4640");mesh.Face(S(b,d),S(a,d),S(a,c),S(b,c),tone,Cloth);mesh.Face(S(a,d),S(b,d),S(b,c),S(a,c),tone.Darkened(.14f),Cloth);}}
        for(int i=0;i<4;i++)Stand(mesh.World(new Vector3(R(.7f,1.5f),.34f,R(-.2f,.2f))*k),R(0,Tau));
    }
    // Steps and a facing of stone where a street of the merchants meets the water.
    private void StoneQuays(Rect2 area,Func<float,float,bool> where,float top,float deep)
    {
        const float s=.5f;mesh.At(Vector3.Zero);var stone=Pick(MoatStone,.03f);
        for(float z=area.Position.Y;z<area.End.Y;z+=s)for(float x=area.Position.X;x<area.End.X;x+=s)
        {
            if(!where(x,z))continue;float a=Inland(x,z),b=Inland(x+s,z),c=Inland(x+s,z+s),d=Inland(x,z+s);int code=(a>0?1:0)|(b>0?2:0)|(c>0?4:0)|(d>0?8:0);if(code is 0 or 15)continue;
            var cuts=new List<Vector2>();void Edge(float p,float q,Vector2 u,Vector2 v){if(p>0!=q>0)cuts.Add(u.Lerp(v,p/(p-q)));}Edge(a,b,new(x,z),new(x+s,z));Edge(b,c,new(x+s,z),new(x+s,z+s));Edge(c,d,new(x+s,z+s),new(x,z+s));Edge(d,a,new(x,z+s),new(x,z));
            for(int k=0;k+1<cuts.Count;k+=2)
            {
                Vector2 p=cuts[k],q=cuts[k+1],m=(p+q)/2;var inward=new Vector2(Inland(m.X+.2f,m.Y)-Inland(m.X-.2f,m.Y),Inland(m.X,m.Y+.2f)-Inland(m.X,m.Y-.2f)).Normalized();if((q-p).Orthogonal().Dot(inward)<0)(p,q)=(q,p);
                Vector2 G(Vector2 v,float o)=>v+inward*o;Vector3 V(Vector2 v,float h)=>new(v.X,h,v.Y);mesh.Face(V(G(p,-.16f),-.6f),V(G(q,-.16f),-.6f),V(q,top),V(p,top),stone.Darkened(.06f),Rubble);
                mesh.Face(V(p,top),V(q,top),V(G(q,.22f),top),V(G(p,.22f),top),stone.Lightened(.07f),Masonry);mesh.Face(V(G(p,.22f),top-.01f),V(G(q,.22f),top-.01f),V(G(q,deep)+(q-p).Normalized()*deep*.32f,top-.01f),V(G(p,deep)-(q-p).Normalized()*deep*.32f,top-.01f),new("ab9d84"),Paving);
                if(random.Next(9)==0){float yaw=Atan2(-(q-p).Y,(q-p).X);var frame=mesh.Frame;mesh.At(V(m,0),yaw);for(int j=0;j<4;j++)mesh.Box(0,-.5f,-.10f+j*-.0f+(.30f-j*.10f)*(inward.Dot(new Vector2(Sin(yaw),Cos(yaw)))>0?-1:1),.9f,.5f+top*(j+1)/4f,.12f,stone.Lightened(.04f),Masonry);mesh.Frame=frame;}
            }
        }
    }

    // What the governor raises here: a covered market of the guilds, a school of the Confucian teachers, turrets for the wall.
    private void NaniwaMarket()
    {
        const float w=6.9f,d=5.4f;var tile=Pick(Kawara,.04f);var wood=Pick(Cedar,.05f);mesh.Box(0,-.3f,0,w,.31f,d,new("b3a68c"),Paving);
        var hall=new Shell(0,-d/2+.95f,4.6f,1.5f);mesh.Box(0,-.1f,hall.Z,hall.W,.74f,hall.D,LimePlaster[0],Plaster);for(int i=0;i<7;i++)Pane(hall,0,((i+.5f)/7-.5f)*hall.W*.96f,-.02f,.52f,.58f,.014f,i==3?3:1,wood);Noren(0,.58f,hall.Z+hall.D/2+.06f,1.3f,.24f,NorenDye[0],4);
        var up=new Shell(0,hall.Z,4.1f,1.15f);Slopes(hall,new(hall.W/2+.30f,hall.D/2+.30f),new(up.W/2,up.D/2),.64f,.26f,.07f,tile,2,.05f,Wood.Darkened(.3f));mesh.Box(0,.88f,hall.Z,up.W,.52f,up.D,LimePlaster[2],Plaster);foreach(int side in new[]{0,1})Screens(up,side,.92f,.42f,8,wood,.35f);verge=LimePlaster[2];TileRoof(up,1.40f,.66f,.30f,.12f,tile,1,.06f,Wood.Darkened(.3f));verge=null;
        foreach(int q in new[]{-1,1}){var s=new Shell(q*(w/2-.62f),.42f,1.05f,d-1.9f);mesh.Box(s.X,-.1f,s.Z,s.W,.72f,s.D,LimePlaster[1],Plaster);for(int i=0;i<5;i++){float u=((i+.5f)/5-.5f)*s.D;Pane(s,q>0?3:2,u,.10f,s.D/5*.86f,.44f,.014f,3,wood);}Gabled(s,.62f,.36f,.26f,tile,TubeTile,LimePlaster[0],Plaster,true);
            var keep=mesh.Frame;mesh.Frame=keep*new Transform3D(new Basis(Vector3.Up,q>0?-PI/2:PI/2),new(s.X-q*(s.W/2+.30f),0,s.Z));Noren(0,.60f,0,s.D*.9f,.18f,Pick(NorenDye,.04f),10);mesh.Frame=keep;}
        TempleGate(d/2-.30f,1.7f,wood,false);foreach(int q in new[]{-1,1})LotWall(q*1.05f,d/2-.30f,q*(w/2-.05f),d/2-.30f,.50f,LimePlaster[0],tile);
        Bales(-1.5f,.01f,.5f,5,3,true);Bales(-1.5f,.01f,1.2f,4,2,true);Bales(1.4f,.01f,.3f,5,3,true);for(int i=0;i<9;i++)Barrel(R(.8f,2.0f),.01f,R(.9f,1.5f),R(.09f,.13f));
    }
    private void NaniwaSchool(Shell hall)
    {
        var paint=Cedar[2];Hondo(new(0,hall.Z,4.3f,2.3f),.0f,.74f,paint,true);foreach(int q in new[]{-1,1}){Reception(new(q*2.95f,.95f,1.0f,1.6f),0,.44f,1);mesh.Box(q*1.55f,.0f,hall.Z+1.3f,1.5f,.05f,.5f,paint);}mesh.Box(0,-.32f,2.05f,3.0f,.40f,1.0f,MoatStone[1],Masonry);mesh.Box(0,-.32f,2.05f,2.76f,.41f,.76f,new("3f5a50"),Pool);
        foreach(int q in new[]{-1,1}){var p=mesh.World(new(q*1.9f,0,2.2f));Plant(Pine,p.X,p.Z,1.4f);}
    }
    private void NaniwaBastion(float t,float low,float g,float tall,bool done)
    {
        var keep=mesh.Frame;mesh.Frame=keep*new Transform3D(Basis.Identity,new(t,0,0));StoneFoot(new(0,0,1.8f,1.8f),low,g+tall*.72f,.34f);
        if(done){float y=g+tall*.72f;var s=new Shell(0,0,1.62f,1.62f);var tile=Kawara[0];for(int k=0;k<2;k++){mesh.Box(0,y,0,s.W,.58f,s.D,LimePlaster[0],Plaster);mesh.Box(0,y,0,s.W+.03f,.28f,s.D+.03f,CharredBoard);for(int side=0;side<4;side++)foreach(int q in new[]{-1,1})Pane(s,side,q*s.W*.24f,y+.31f,.20f,.17f,.018f,1,LimePlaster[2]);y+=.58f;if(k==0){Slopes(s,new(s.W/2+.24f,s.D/2+.24f),new(s.W/2-.2f,s.D/2-.2f),y,.24f,.08f,tile,2,.045f,Wood.Darkened(.3f));y+=.23f;s=new(0,0,s.W-.4f,s.D-.4f);}else{verge=LimePlaster[2];TileRoof(s,y,.52f,.24f,.10f,tile,1,.05f,Wood.Darkened(.3f));verge=null;}}}
        mesh.Frame=keep;
    }
    private void NaniwaParapet(float x,float y,float l)
    {
        mesh.Box(x,y,.22f,l,.52f,.14f,LimePlaster[0],Plaster);mesh.Box(x,y,.22f,l,.25f,.17f,CharredBoard);foreach(int q in new[]{-1,1})mesh.Box(x+q*l*.25f,y+.32f,.22f,.06f,.10f,.16f,new("2c2623"));Gabled(new(x,.22f,l,.14f),y+.52f,.09f,.09f,Kawara[0],TubeTile,LimePlaster[0],Plaster,false,0);
    }
    private void NaniwaPassage(float t,float low,float g,float tall)
    {
        var keep=mesh.Frame;mesh.Frame=keep*new Transform3D(Basis.Identity,new(t,g,0));const float w=4.2f,gap=1.5f;float h=Max(1.15f,tall*.72f),p=(w-gap)/2;var wood=new Color("3b2f27");foreach(int q in new[]{-1,1}){StoneFoot(new(q*(gap/2+p/2),0,p,1.7f),low-g,h,.18f);mesh.Beam(new(q*gap*.46f,-.1f,.3f),new(q*gap*.46f,h,.3f),.16f,wood);}mesh.Box(0,h-.20f,.28f,gap,.22f,.26f,wood);
        var s=new Shell(0,0,w-.3f,1.4f);mesh.Box(0,h,0,s.W,.62f,s.D,LimePlaster[0],Plaster);mesh.Box(0,h,0,s.W+.03f,.28f,s.D+.03f,CharredBoard);foreach(int side in new[]{0,1})for(int i=0;i<5;i++)Pane(s,side,((i+.5f)/5-.5f)*s.W*.92f,h+.32f,.26f,.18f,.018f,1,LimePlaster[2]);verge=LimePlaster[2];TileRoof(s,h+.62f,.68f,.26f,.11f,Kawara[0],1,.055f,Wood.Darkened(.3f));verge=null;mesh.Frame=keep;
    }
}
