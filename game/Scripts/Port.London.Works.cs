using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Monuments of London around 1600. In every church the choir lies towards local +x, which the plan turns to the east.
internal sealed partial class Port
{
    private static readonly Color Glass=new("2b3238"),Gilding=new("c39a45");

    private void Battlement(Shell s,float y,float size,Color tint,int layer=Masonry)
    {
        for(int side=0;side<4;side++)
        {
            float len=side<2?s.W:s.D;int n=Math.Max(2,(int)Round(len/(size*1.9f)));
            for(int i=0;i<=n;i++){var p=On(s,side,(i/(float)n-.5f)*(len-size*.5f),y,-size*.22f);mesh.Box(p.X,y,p.Z,side<2?size:size*.44f,size,side<2?size*.44f:size,tint,layer);}
        }
    }
    private void Pinnacle(float x,float y,float z,float r,float h,Color stone)
    {
        mesh.Box(x,y,z,r*2,h*.38f,r*2,stone,Masonry);mesh.Lathe(new(x,y+h*.38f,z),stone.Lightened(.04f),Masonry,4,new(r*1.75f,0),new(r*1.3f,h*.04f),new(.01f,h*.62f));
    }
    // Traceried window: pointed light, mullions and a transom.
    private void Tracery(Shell s,int side,float u,float y,float w,float h,Color stone)
    {
        Ogive(s,side,u,y,w,h,Glass,.022f,stone.Lightened(.06f));
        int n=w>.5f?4:w>.24f?2:1;for(int i=1;i<n;i++)Panel(s,side,u+(i/(float)n-.5f)*w,y,.022f+w*.02f,h*(i*2==n?.94f:.74f),.034f,stone);
        if(n>1){Panel(s,side,u,y+h*.36f,w,.024f,.034f,stone);foreach(int q in new[]{-1,1})Bar(s,side,u+q*w*.48f,y+h*.62f,u,y+h*.86f,.026f,stone,.034f);}
    }
    // Octagonal turret with a leaden ogee cap and a gilded vane.
    private void Turret(float x,float z,float r,float h,Color wall,int layer,bool vane=true,float y=0)
    {
        mesh.Lathe(new(x,y,z),wall,layer,8,new(r,y>0?0:-1.2f),new(r,h*.98f),new(r*1.14f,h),new(r*1.14f,h+r*.28f),new(r*.96f,h+r*.30f));
        for(int k=0;k<3;k++)mesh.Lathe(new(x,y+h*(.28f+.24f*k),z),Caen,Masonry,8,new(r*1.01f,0),new(r*1.06f,.025f),new(r*1.01f,.05f));
        mesh.Lathe(new(x,y+h+r*.26f,z),WeatheredLead,Lead,8,new(r*1.02f,0),new(r*1.06f,r*.36f),new(r*.78f,r*.90f),new(r*.34f,r*1.30f),new(r*.12f,r*1.75f),new(.01f,r*2.2f));
        if(vane){mesh.Beam(new(x,y+h+r*2.3f,z),new(x,y+h+r*4.0f,z),.022f,Gilding);mesh.Box(x+r*.34f,y+h+r*3.3f,z,r*.70f,r*.44f,.012f,Gilding,Lead);}
    }

    private readonly record struct Minster(float Length,float Nave,float Height,float Tower,float Cross,float Aisle);
    // Cathedral or abbey church with aisles, transepts, buttresses and a tower over the crossing.
    private void Cathedral(float x,float z,float yaw,Minster m,Color stone,bool rose,bool pairs)
    {
        mesh.At(Surface(x,z),yaw);
        float l=m.Length,w=m.Nave,h=m.Height,a=m.Aisle,low=h*.56f,c=m.Cross,rise=w*.42f;var lead=WeatheredLead;
        var nave=new Shell(0,0,l,w);var wide=new Shell(0,0,l,w+2*a);
        mesh.Box(0,-1.6f,0,l+.24f,1.76f,w+2*a+.24f,stone.Darkened(.10f),Masonry);
        mesh.Box(0,0,0,l,low,w+2*a,stone,Masonry);mesh.Box(0,low,0,l,h-low,w,stone,Masonry);
        GableRoof(nave,h,.84f,.02f,lead,stone,Masonry,layer:Lead,verge:.0f);
        foreach(int q in new[]{-1,1})
        {
            float zo=q*(w/2+a),zi=q*w/2,y1=low+a*.42f,e=l/2;
            if(q>0)mesh.Face(new(-e,low,zo),new(e,low,zo),new(e,y1,zi),new(-e,y1,zi),lead,Lead);else mesh.Face(new(e,low,zo),new(-e,low,zo),new(-e,y1,zi),new(e,y1,zi),lead,Lead);
        }
        // Transepts, and on a great church a second, shorter pair at the choir.
        float tw=w*.96f,tl=w+2*a+w*1.5f;
        void Arm(float at,float width,float reach)
        {
            var arm=new Shell(at,0,width,reach);mesh.Box(at,-1.6f,0,width+.2f,1.76f,reach+.2f,stone.Darkened(.10f),Masonry);mesh.Box(at,0,0,width,h,reach,stone,Masonry);GableRoof(arm,h,.84f,.02f,lead,stone,Masonry,true,Lead,0);
            foreach(int side in new[]{0,1})
            {
                Tracery(arm,side,0,low*.62f,width*.52f,h*.62f,stone);Arch(arm,side,0,-.02f,width*.26f,low*.48f,new("3f2f22"),.03f,Caen);Panel(arm,side,0,h+.10f,width*.16f,width*.16f,.03f,Glass);
                foreach(int q in new[]{-1,1}){var p=On(arm,side,q*width*.5f,0,0);mesh.Box(p.X,-.6f,p.Z,.22f,.6f+h,.22f,stone.Lightened(.02f),Masonry);Pinnacle(p.X,h,p.Z,.09f,.72f,stone);}
            }
            foreach(int side in new[]{2,3})for(float v=w/2+a+.32f;v<reach/2-.1f;v+=.62f)foreach(int q in new[]{-1,1}){Tracery(arm,side,q*v,low*.30f,.24f,low*.62f,stone);Tracery(arm,side,q*v,low+.10f,.22f,(h-low)*.72f,stone);}
        }
        Arm(c,tw,tl);if(l>8)Arm(c+l*.27f,tw*.62f,tl*.74f);
        // Bays: aisle light, clerestory light, buttress with a pinnacle and a flying arch.
        int bays=(int)Round(l/.72f);float bay=l/bays;
        for(int i=0;i<=bays;i++)
        {
            float u=-l/2+i*bay;bool cross=Abs(u-c)<tw/2+.10f||l>8&&Abs(u-c-l*.27f)<tw*.31f+.10f;
            foreach(int q in new[]{-1,1})
            {
                if(!cross)
                {
                    float zo=q*(w/2+a+.12f);mesh.Box(u,-1.6f,zo,.16f,1.6f+low*.92f,.30f,stone.Lightened(.03f),Masonry);mesh.Box(u,low*.92f,zo-q*.03f,.13f,low*.34f,.20f,stone,Masonry);Pinnacle(u,low*1.24f,zo-q*.03f,.055f,.46f,stone);
                    mesh.Beam(new(u,low*1.20f,zo-q*.05f),new(u,h*.88f,q*w/2),.075f,stone);
                }
                float mid=u+bay/2;if(i==bays||Abs(mid-c)<tw/2+.1f||l>8&&Abs(mid-c-l*.27f)<tw*.31f+.1f)continue;
                int side=q>0?0:1;float at=q>0?mid:-mid;Tracery(wide,side,at,low*.26f,bay*.44f,low*.62f,stone);Tracery(nave,side,at,low+a*.42f+.06f,bay*.42f,h-low-a*.42f-.16f,stone);
            }
        }
        foreach(int side in new[]{0,1}){Ledge(wide,side,0,low-.05f,l,.06f,.05f,stone.Lightened(.05f),Masonry);Ledge(nave,side,0,h-.05f,l,.06f,.05f,stone.Lightened(.05f),Masonry);}
        // East end with a great rose over seven lancets, west front with a broad window over the doors.
        if(rose)
        {
            for(int i=0;i<7;i++)Tracery(nave,2,(i-3)*w*.125f,low*.34f,w*.095f,h*.40f,stone);
            var hub=On(nave,2,0,h*.80f,.03f);const int petals=12;float r=w*.34f;
            for(int i=0;i<petals;i++){float p=Tau*i/petals,q=Tau*(i+1)/petals;Vector3 A(float t,float k,float o)=>hub+new Vector3(o,Sin(t)*r*k,-Cos(t)*r*k);mesh.Face(A(p,1,0),A(q,1,0),A(0,0,0),A(0,0,0),Glass);mesh.Beam(A(p,1.02f,.02f),A(q,1.02f,.02f),.05f,Caen);mesh.Beam(A(p,.16f,.02f),A(p,1,.02f),.026f,Caen);mesh.Beam(A(p,.55f,.02f),A(q,.55f,.02f),.022f,Caen);}
        }
        else Tracery(nave,2,0,low*.40f,w*.62f,h*.86f,stone);
        Tracery(nave,3,0,low*.66f,w*.56f,h*.58f,stone);foreach(int q in new[]{-1,0,1})Arch(wide,3,q*(w*.5f+a*.1f),-.02f,q==0?.40f:.28f,q==0?low*.52f:low*.40f,new("3f2f22"),.04f,Caen);
        foreach(float at in new[]{-l/2,l/2})foreach(int q in new[]{-1,1}){Pinnacle(at,h,q*w/2,.09f,.80f,stone);mesh.Box(at,-.6f,q*w/2,.20f,.6f+h,.20f,stone.Lightened(.02f),Masonry);}
        if(pairs)foreach(int q in new[]{-1,1})
        {
            // Low towers beside the west front.
            var t=new Shell(-l/2+.42f,q*(w/2+a+.10f),.92f,.92f);mesh.Box(t.X,-1.6f,t.Z,.92f,1.6f+h*1.05f,.92f,stone,Masonry);Battlement(t,h*1.05f,.13f,stone);foreach(int side in new[]{0,1,2,3}){Tracery(t,side,0,h*.68f,.24f,h*.28f,stone);Course(t,h*.60f,.05f,.04f,Caen,Masonry);}
        }
        // The tower lost its spire to lightning in 1561 and stands flat topped.
        float s=w*1.02f,top=m.Tower;var tower=new Shell(c,0,s,s);mesh.Box(c,h*.8f,0,s,top-h*.8f,s,stone,Masonry);
        for(int side=0;side<4;side++)
        {
            float free=top-h-rise;for(int k=0;k<2;k++)foreach(float u in new[]{-.27f,0,.27f})Tracery(tower,side,u*s,h+rise*.9f+free*(.04f+.48f*k),s*.17f,free*.40f,stone);
            Ledge(tower,side,0,h+rise*.9f+free*.47f,s+.08f,.06f,.06f,Caen,Masonry);Ledge(tower,side,0,top-.06f,s+.16f,.08f,.09f,Caen,Masonry);
        }
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){mesh.Box(c+i*s/2,h*.8f,j*s/2,.30f,top-h*.8f+.05f,.30f,stone.Lightened(.03f),Masonry);Pinnacle(c+i*s/2,top,j*s/2,.12f,1.05f,stone);}
        Battlement(tower,top,.15f,stone);mesh.Box(c,top-.02f,0,s-.1f,.06f,s-.1f,lead,Lead);
        Stamp(mask,new(x,z),l*.7f,2);
    }

    // One of the hundred parish churches: nave, aisle, chancel and a west tower. Kind: 0 battlements, 1 leaden spire, 2 shingled needle, 3 open lantern.
    private void ParishChurch(float x,float z,float yaw,float k,int kind,Color stone)
    {
        mesh.At(Surface(x,z),yaw);float l=2.5f*k,w=1.05f*k,h=1.05f*k;var nave=new Shell(.25f*k,0,l,w);var roof=R()<.5f?WeatheredLead:Pick(PegTile);int cover=roof==WeatheredLead?Lead:Tile;
        mesh.Box(nave.X,-1.3f,0,l,1.3f+h,w,stone,Rubble);GableRoof(nave,h,.80f,.06f,roof,stone,Rubble,layer:cover);
        var aisle=new Shell(nave.X-.15f*k,w*.78f,l*.78f,w*.56f);mesh.Box(aisle.X,-1.3f,aisle.Z,aisle.W,1.3f+h*.72f,aisle.D,stone,Rubble);GableRoof(aisle,h*.72f,.80f,.05f,roof,stone,Rubble,layer:cover);
        int n=Math.Max(2,(int)(aisle.W/.42f));for(int i=0;i<n;i++)Tracery(aisle,0,((i+.5f)/n-.5f)*aisle.W,h*.20f,.20f*k,h*.42f,Caen);for(int i=0;i<=n;i++)mesh.Box(aisle.X+(i/(float)n-.5f)*aisle.W,-.8f,aisle.Z+aisle.D/2+.06f,.10f,.8f+h*.58f,.14f,stone,Masonry);
        for(int i=0;i<3;i++)Tracery(nave,1,((i+.5f)/3-.5f)*l*.94f,h*.22f,.22f*k,h*.60f,Caen);Tracery(nave,2,0,h*.24f,w*.52f,h*.88f,Caen);Tracery(aisle,2,0,h*.24f,aisle.D*.5f,h*.55f,Caen);
        float t=.78f*k,up=h*(kind==0?2.5f:2.15f);var tower=new Shell(-l/2+.25f*k-t*.30f,0,t,t);mesh.Box(tower.X,-1.3f,0,t,1.3f+up,t,stone,Rubble);Quoins(tower,0,up,Caen);
        foreach(float y in new[]{up*.40f,up*.70f})Course(tower,y,.04f,.04f,Caen,Masonry);for(int side=0;side<4;side++){foreach(int q in new[]{-1,1})Tracery(tower,side,q*t*.19f,up*.74f,.15f*k,up*.18f,Caen);Panel(tower,side,0,up*.50f,.08f,.16f,.02f,Dark);}
        Arch(tower,3,0,-.02f,.26f*k,.50f*k,new("3f2f22"),.03f,Caen);Course(tower,up-.02f,.05f,.06f,Caen,Masonry);Battlement(tower,up+.03f,.10f*k,stone,Rubble);
        float cx=tower.X;
        if(kind==0){Turret(cx-t*.42f,t*.42f,.13f*k,.42f*k,stone,Masonry,true,up);foreach(int q in new[]{-1,1})Pinnacle(cx+t*.44f,up,q*t*.44f,.05f*k,.36f*k,Caen);Pinnacle(cx-t*.44f,up,-t*.44f,.05f*k,.36f*k,Caen);}
        else if(kind==1||kind==2)
        {
            var skin=kind==1?WeatheredLead:new Color("75655a");mesh.Lathe(new(cx,up,0),skin,kind==1?Lead:Cloth,8,new(t*.46f,0),new(t*.40f,.14f*k),new(.012f,(kind==1?1.7f:2.1f)*k));Finial(new(cx,up+(kind==1?1.66f:2.06f)*k,0),.26f*k,false);foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})Pinnacle(cx+i*t*.44f,up,j*t*.44f,.045f*k,.34f*k,Caen);
        }
        else
        {
            // Five lanterns on flying arches, like the crown of Bow church.
            foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){Pinnacle(cx+i*t*.42f,up,j*t*.42f,.07f*k,.50f*k,Caen);mesh.Beam(new(cx+i*t*.40f,up+.18f*k,j*t*.40f),new(cx,up+.56f*k,0),.07f*k,Caen);}
            mesh.Lathe(new(cx,up+.50f*k,0),Caen,Masonry,8,new(.12f*k,0),new(.12f*k,.30f*k),new(.15f*k,.32f*k),new(.01f,.78f*k));
        }
        for(int i=0;i<7;i++)mesh.Box(nave.X+R(-.5f,.5f)*l,-.1f,-w*.5f-R(.2f,.5f)*k,.09f,R(.22f,.34f),.03f,Caen.Darkened(R(0,.2f)));
        Stamp(mask,new(x,z),l*.95f,2);
    }

    // Hall of a guild or a palace: tall traceried lights between buttresses, a steep roof with a louvre for the smoke.
    private void GreatHall(float x,float z,float yaw,float l,float w,float h,Color wall,int layer,Color roof,int cover)
    {
        mesh.At(Surface(x,z),yaw);var s=new Shell(0,0,l,w);mesh.Box(0,-1.3f,0,l,1.3f+h,w,wall,layer);mesh.Box(0,-1.3f,0,l+.08f,1.44f,w+.08f,Caen.Darkened(.08f),Masonry);
        GableRoof(s,h,1.18f,.06f,roof,wall,layer,layer:cover);int n=Math.Max(3,(int)(l/.62f));
        foreach(int side in new[]{0,1}){for(int i=0;i<n;i++)if(side==1||i!=0)Tracery(s,side,((i+.5f)/n-.5f)*l,h*.34f,.30f,h*.56f,Caen);for(int i=0;i<=n;i++){var p=On(s,side,(i/(float)n-.5f)*l,0,.07f);mesh.Box(p.X,-.9f,p.Z,.13f,.9f+h*.92f,.18f,wall.Lightened(.04f),layer);Pinnacle(p.X,h*.90f,p.Z,.05f,.42f,Caen);}}
        foreach(int side in new[]{2,3}){Tracery(s,side,0,h*.38f,w*.50f,h*.92f,Caen);foreach(int q in new[]{-1,1}){var p=On(s,side,q*w*.5f,0,0);Turret(p.X,p.Z,.15f,h*1.22f,wall,layer);}}
        var porch=new Shell(-l*(.5f-.5f/n),w/2+.30f,.74f,.64f);mesh.Box(porch.X,-1,porch.Z,porch.W,1+h*.74f,porch.D,Caen,Masonry);Arch(porch,0,0,-.02f,.40f,h*.46f,new("33271e"),.03f,Caen.Lightened(.1f));Panel(porch,0,0,h*.54f,.30f,h*.12f,.03f,Glass);Battlement(porch,h*.74f,.09f,Caen);
        float top=h+w*.59f;mesh.Lathe(new(0,top-.16f,0),new("6b5a48"),0,6,new(.22f,0),new(.22f,.34f),new(.27f,.36f));mesh.Lathe(new(0,top+.20f,0),WeatheredLead,Lead,6,new(.28f,0),new(.20f,.14f),new(.05f,.40f),new(.01f,.56f));mesh.Beam(new(0,top+.7f,0),new(0,top+1.05f,0),.02f,Gilding);
        Stamp(mask,new(x,z),l*.9f,2);
    }

    // Great house round a court: gabled ranges, octagonal turrets and a gatehouse on the front.
    private void TudorPalace(float x,float z,float yaw,float w,float d,float h,Color wall,int layer,bool castle=false)
    {
        mesh.At(Surface(x,z),yaw);var roof=Pick(PegTile);float t=Min(.95f,Min(w,d)*.30f);int floors=Math.Max(2,(int)Round(h/.72f));
        mesh.Box(0,-1.4f,0,w+.1f,1.52f,d+.1f,Caen.Darkened(.10f),Masonry);mesh.Box(0,.12f,0,w-2*t,.03f,d-2*t,new("a59a84"),Paving);
        foreach(var (s,turned) in new[]{(new Shell(0,d/2-t/2,w,t),false),(new Shell(0,-d/2+t/2,w,t),false),(new Shell(w/2-t/2,0,t,d-2*t),true),(new Shell(-w/2+t/2,0,t,d-2*t),true)})
        {
            mesh.Box(s.X,0,s.Z,s.W,h,s.D,wall,layer);
            if(castle){mesh.Box(s.X,h,s.Z,s.W-.1f,.05f,s.D-.1f,WeatheredLead,Lead);Battlement(s,h,.13f,wall,layer);}
            else GableRoof(s,h,1.05f,.03f,roof,wall,layer,turned,verge:0);
            foreach(int side in turned?new[]{2,3}:new[]{0,1})
            {
                float len=turned?s.D:s.W;int n=Math.Max(1,(int)(len/.72f));
                for(int f=0;f<floors;f++){for(int i=0;i<n;i++)Lights(s,side,((i+.5f)/n-.5f)*len*.94f,f*h/floors+.17f,castle?2:3,.13f,h/floors*.52f,Caen);if(f>0)Ledge(s,side,0,f*h/floors-.02f,len,.045f,.04f,Caen,Masonry);}
                if(!castle)for(int i=0;i<n;i+=2){float u=((i+.5f)/n-.5f)*len*.94f;var p=On(s,side,u,0,-.02f);if(turned)GableRoof(new(p.X,p.Z,.4f,.62f),h,1.05f,.0f,roof,wall,layer,verge:.02f);else GableRoof(new(p.X,p.Z,.62f,.4f),h,1.05f,0,roof,wall,layer,true,verge:.02f);}
            }
        }
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})Turret(i*w/2,j*d/2,castle?.36f:.22f,h*(castle?1.34f:1.22f),wall,layer);
        var gate=new Shell(0,d/2-t/2+.06f,1.05f,t+.30f);mesh.Box(0,-1,gate.Z,gate.W,1+h*1.45f,gate.D,wall.Lightened(.03f),layer);foreach(int side in new[]{0,1}){Arch(gate,side,0,-.02f,.46f,.78f,new("2d231c"),.03f,Caen);Lights(gate,side,0,h*.62f,4,.12f,h*.24f,Caen);Lights(gate,side,0,h*1.02f,4,.12f,h*.22f,Caen);}
        Battlement(gate,h*1.45f,.12f,Caen);foreach(int q in new[]{-1,1})Turret(q*.56f,gate.Z+gate.D/2,.17f,h*1.68f,wall,layer);
        if(!castle)for(int i=0;i<4;i++)Stacks((i-1.5f)*w*.24f,h+.40f,-d/2+t*.5f,3,Pick(TudorBrick),false,.9f);
        Stamp(mask,new(x,z),Max(w,d)*.95f,2);
    }

    // Wooden O of the players: whitewashed frame, thatched ring, a stage under its own roof and a flag on days of play.
    private void Playhouse(float x,float z,float yaw,float r,float h,Color flag,bool thatch=true)
    {
        mesh.At(Surface(x,z),yaw);const int n=16;float inner=r*.60f,ridge=r*.80f;var oak=new Color("53402f");var wash=new Color("e3d8c0");var cover=thatch?new Color("95825a"):new Color("93543c");int skin=thatch?Thatch:Tile;
        Vector3 P(int k,float q,float y){float a=Tau*(k+.5f)/n+PI/2;return new(q*Cos(a),y,-q*Sin(a));}
        mesh.Lathe(new(0,-.8f,0),new("9b8666"),Paving,n,new(r*.98f,0),new(r*.98f,.84f),new(.01f,.845f));
        for(int k=0;k<n;k++)
        {
            mesh.Face(P(k,r,-1.2f),P(k+1,r,-1.2f),P(k+1,r,.14f),P(k,r,.14f),TudorBrick[0],Brick);mesh.Face(P(k,r,.14f),P(k+1,r,.14f),P(k+1,r,h),P(k,r,h),wash,Plaster);
            var out0=P(k,r*1.006f,0);var out1=P(k+1,r*1.006f,0);Vector3 W(float u,float y)=>out0.Lerp(out1,u)+Vector3.Up*y;
            mesh.Beam(W(0,0),W(0,h),.075f,oak);mesh.Beam(W(.5f,.14f),W(.5f,h),.045f,oak);
            for(int f=0;f<=3;f++)mesh.Beam(W(0,.16f+(h-.18f)*f/3),W(1,.16f+(h-.18f)*f/3),.055f,oak);
            foreach(int f in new[]{1,2}){float y=.16f+(h-.18f)*f/3;mesh.Face(W(.14f,y+.16f),W(.36f,y+.16f),W(.36f,y+.40f),W(.14f,y+.40f),Glass);mesh.Beam(W(.62f,y+.02f),W(.94f,y+(h-.18f)/3-.03f),.032f,oak);}
            // Galleries look into the yard.
            mesh.Face(P(k+1,inner,0),P(k,inner,0),P(k,inner,h),P(k+1,inner,h),new("3a2c21"));
            for(int f=0;f<3;f++){float y=(h-.05f)*f/3;mesh.Face(P(k+1,inner*.985f,y),P(k,inner*.985f,y),P(k,inner*.985f,y+.26f),P(k+1,inner*.985f,y+.26f),wash.Darkened(.14f),Plaster);}
            mesh.Beam(P(k,inner*.98f,0),P(k,inner*.98f,h),.05f,oak);
            mesh.Face(P(k,r*1.08f,h-.10f),P(k+1,r*1.08f,h-.10f),P(k+1,ridge,h+r*.24f),P(k,ridge,h+r*.24f),cover,skin);mesh.Face(P(k+1,inner*.93f,h-.06f),P(k,inner*.93f,h-.06f),P(k,ridge,h+r*.24f),P(k+1,ridge,h+r*.24f),cover.Darkened(.07f),skin);
            mesh.Beam(P(k,ridge,h+r*.24f),P(k+1,ridge,h+r*.24f),.09f,cover.Lightened(.08f));mesh.Face(P(k+1,r*1.08f,h-.10f),P(k,r*1.08f,h-.10f),P(k,r,h-.12f),P(k+1,r,h-.12f),oak);
        }
        // Stage, its painted roof on two pillars and the hut from which the trumpet sounds.
        float back=-inner*.55f;mesh.Box(0,0,back+inner*.16f,inner*1.15f,.34f,inner*.92f,new("8a6d4b"));
        foreach(int q in new[]{-1,1})mesh.Lathe(new(q*inner*.42f,.34f,back+inner*.42f),new("a4422f"),0,8,new(.07f,0),new(.05f,.05f),new(.045f,h*.70f),new(.08f,h*.76f));
        var hut=new Shell(0,back+inner*.05f,inner*1.02f,inner*.98f);GableRoof(hut,h*.86f+.34f,.62f,.05f,cover,wash,Plaster,true,skin);mesh.Box(0,h*.84f+.30f,hut.Z,hut.W,.06f,hut.D,new("2f4a78"));
        var loft=new Shell(0,back-inner*.12f,inner*.62f,inner*.56f);mesh.Box(loft.X,h,loft.Z,loft.W,r*.30f+.42f,loft.D,wash,Plaster);for(int side=0;side<4;side++)Frame(loft,side,h+r*.18f,.42f,1,oak);GableRoof(loft,h+r*.30f+.42f,.9f,.07f,cover,wash,Plaster,false,skin);
        Banner(0,h+r*.30f+.42f+loft.D*.4f,loft.Z,1.5f,flag);
        foreach(int q in new[]{-1,1}){float a=q*.42f+PI/2;var s=new Vector3(r*1.08f*Cos(a),0,r*1.08f*Sin(a));mesh.Box(s.X,-.4f,s.Z,.50f,.4f+h*.80f,.50f,wash,Plaster);mesh.Lathe(new(s.X,h*.80f,s.Z),cover,skin,4,new(.42f,0),new(.01f,.34f));}
        for(int i=0;i<34;i++){float a=R(0,Tau),q=inner*.82f*Sqrt(R());var p=mesh.World(new(q*Cos(a),0,Abs(q*Sin(a))));Person(p.X,p.Z,.06f);}
        Stamp(mask,new(x,z),r*2.4f,0);
    }

    // City gate: two towers with rooms between them over the arch, statues in niches and a leaded roof walk.
    private void LondonGate(float x,float z,float yaw,float tall,bool round,Color stone)
    {
        mesh.At(Surface(x,z),yaw);var body=new Shell(0,0,1.5f,1.15f);
        foreach(int q in new[]{-1,1})mesh.Box(q*.56f,-1.2f,0,.38f,1.2f+tall*.42f,1.15f,stone,Masonry);mesh.Box(0,tall*.40f,0,1.5f,tall*.60f,1.15f,stone,Masonry);
        foreach(int side in new[]{0,1})
        {
            for(int k=0;k<8;k++){float u=PI*k/8,v=PI*(k+1)/8,s=side==0?1:-1,r=.37f,y=tall*.40f-r;var f=On(body,side,0,y,.02f);mesh.Face(f+new Vector3(s*r*Cos(u),r*Sin(u),0),f+new Vector3(s*r*Cos(u),r+.06f,0),f+new Vector3(s*r*Cos(v),r+.06f,0),f+new Vector3(s*r*Cos(v),r*Sin(v),0),Caen,Masonry);}
            Lights(body,side,0,tall*.52f,4,.13f,tall*.15f,Caen);Lights(body,side,0,tall*.76f,3,.13f,tall*.12f,Caen);
            foreach(int q in new[]{-1,1}){Arch(body,side,q*.42f,tall*.52f,.16f,tall*.17f,stone.Darkened(.35f),.02f,Caen);var p=On(body,side,q*.42f,tall*.52f,.05f);mesh.Lathe(new(p.X,p.Y,p.Z),Caen,Masonry,6,new(.05f,0),new(.035f,.10f),new(.05f,.16f),new(.02f,.20f),new(.03f,.23f),new(.01f,.27f));}
            Panel(body,side,0,tall*.45f,.26f,.16f,.04f,new("a33c2c"));
        }
        Course(body,tall*.48f,.05f,.05f,Caen,Masonry);Course(body,tall*.72f,.05f,.05f,Caen,Masonry);Battlement(body,tall,.13f,stone);mesh.Box(0,tall,0,1.4f,.04f,1.05f,WeatheredLead,Lead);
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})
            if(round)mesh.Lathe(new(i*.80f,-1.2f,j*.46f),stone.Darkened(.04f),Masonry,12,new(.34f,0),new(.30f,1.6f),new(.29f,1.2f+tall*1.10f),new(.33f,1.24f+tall*1.10f),new(.33f,1.38f+tall*1.10f),new(.01f,1.40f+tall*1.10f));
            else Turret(i*.80f,j*.46f,.24f,tall*1.16f,stone,Masonry);
    }

    // The keep of the Conqueror, limewashed, with a leaden cap on each corner turret.
    private void WhiteTower(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);const float w=3.3f,d=3.0f,h=3.0f;var white=new Color("d2cdc0");var s=new Shell(0,0,w,d);mesh.Box(0,-1.4f,0,w+.24f,1.7f,d+.24f,white.Darkened(.10f),Masonry);mesh.Box(0,0,0,w,h,d,white,Rubble);
        for(int side=0;side<4;side++)
        {
            float len=side<2?w:d;for(int i=0;i<=5;i++){var p=On(s,side,(i/5f-.5f)*len*.80f,0,.04f);mesh.Box(p.X,0,p.Z,.13f,h*.94f,.13f,white.Lightened(.03f),Masonry);}
            for(int f=0;f<3;f++)for(int i=0;i<5;i++)Arch(s,side,((i+.5f)/5-.5f)*len*.80f,.50f+f*.82f,f==0?.12f:.20f,f==0?.28f:.44f,Glass,.025f,Caen);
            foreach(float y in new[]{.36f,1.16f,1.98f})Ledge(s,side,0,y,len,.045f,.04f,Caen,Masonry);
        }
        Battlement(s,h,.17f,white,Rubble);mesh.Box(0,h-.02f,0,w-.2f,.06f,d-.2f,WeatheredLead,Lead);
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})
        {
            float X=i*w/2*.97f,Z=j*d/2*.97f;bool round=i>0&&j<0;var t=new Shell(X,Z,.74f,.74f);
            if(round)mesh.Lathe(new(X,-1.4f,Z),white,Rubble,14,new(.50f,0),new(.46f,1.7f),new(.44f,1.4f+h+.95f));else mesh.Box(X,-1.4f,Z,.74f,1.4f+h+.95f,.74f,white,Rubble);
            for(int side=0;side<4;side++)Arch(t,side,0,h+.28f,.17f,.42f,Glass,round?.06f:.025f,Caen);Battlement(t,h+.95f,.12f,white);
            mesh.Lathe(new(X,h+.98f,Z),WeatheredLead,Lead,round?14:8,new(.40f,0),new(.42f,.16f),new(.34f,.44f),new(.13f,.66f),new(.06f,.80f),new(.01f,.92f));mesh.Beam(new(X,h+1.86f,Z),new(X,h+2.45f,Z),.025f,Gilding);mesh.Box(X+.13f,h+2.18f,Z,.24f,.17f,.012f,Gilding,Lead);
        }
        // The outer stair and the old forebuilding on the south side.
        mesh.Box(-w*.18f,-1,d/2+.36f,.80f,2.35f,.66f,white.Darkened(.05f),Rubble);HipRoof(new(-w*.18f,d/2+.36f,.80f,.66f),1.35f,.8f,.04f,WeatheredLead,Lead);OuterStair(-w*.18f+.72f,d/2+.36f,0,.8f,Caen,Masonry);
        Stamp(mask,new(x,z),5,2);
    }

    // Exchange of the merchants: open walks round a paved court, shops upstairs and a bell tower with a gilded grasshopper.
    private void RoyalExchange(float x,float z,float yaw)
    {
        const float w=4.6f,d=4.2f,t=.92f;var brick=new Color("a5644c");var slate=new Color("5d6063");
        Vector2 At(float u,float v)=>new(x+u*Cos(yaw)+v*Sin(yaw),z-u*Sin(yaw)+v*Cos(yaw));
        void Range(float u,float v,float turn,float len){var p=At(u,v);ArcadeRange(p.X,p.Y,yaw+turn,len,t,2,.80f,brick,Caen,Brick,slate,true);}
        Range(0,d/2-t/2,0,w);Range(0,-d/2+t/2,0,w);Range(w/2-t/2,0,PI/2,d-2*t);Range(-w/2+t/2,0,PI/2,d-2*t);
        mesh.At(Surface(x,z),yaw);mesh.Box(0,-.5f,0,w-2*t,.54f,d-2*t,new("aaa08c"),Paving);
        foreach(int q in new[]{-1,1})for(int i=0;i<5;i++){float u=((i+.5f)/5-.5f)*w*.9f;var s=new Shell(u,q*(d/2-.12f),.36f,.34f);mesh.Box(u,1.55f,s.Z,.36f,.38f,.34f,brick,Brick);Lights(s,q>0?0:1,0,1.66f,2,.11f,.18f,Caen);GableRoof(s,1.93f,1.0f,.03f,slate,brick,Brick,true,Slate);}
        var tower=new Shell(-w*.24f,d/2-t/2,.80f,.80f);mesh.Box(tower.X,0,tower.Z,.80f,3.6f,.80f,brick,Brick);Quoins(tower,0,3.6f,Caen);for(int side=0;side<4;side++){Arch(tower,side,0,2.7f,.34f,.66f,Glass,.025f,Caen);Lights(tower,side,0,1.9f,2,.13f,.34f,Caen);}
        foreach(float y in new[]{1.62f,2.46f,3.55f})Course(tower,y,.07f,.07f,Caen,Masonry);Battlement(tower,3.62f,.10f,Caen);mesh.Lathe(new(tower.X,3.62f,tower.Z),Caen,Masonry,8,new(.26f,0),new(.25f,.50f),new(.31f,.54f));mesh.Lathe(new(tower.X,4.16f,tower.Z),WeatheredLead,Lead,8,new(.30f,0),new(.24f,.22f),new(.07f,.46f),new(.02f,.78f));
        // The badge of Gresham.
        var g=new Vector3(tower.X,5.0f,tower.Z);mesh.Beam(g+new Vector3(-.20f,.02f,0),g+new Vector3(.20f,.10f,0),.085f,Gilding);mesh.Beam(g+new Vector3(-.02f,.08f,0),g+new Vector3(-.16f,.26f,0),.035f,Gilding);mesh.Beam(g+new Vector3(-.16f,.26f,0),g+new Vector3(-.28f,-.02f,0),.03f,Gilding);mesh.Beam(g+new Vector3(.20f,.12f,0),g+new Vector3(.34f,.24f,0),.015f,Gilding);
        for(int i=0;i<46;i++){var p=At(R(-.5f,.5f)*(w-2*t-.3f),R(-.5f,.5f)*(d-2*t-.3f));Person(p.X,p.Y,.04f);}
    }

    // Tiered memorial cross of the first Edward.
    private void QueensCross(float x,float z,float k,bool gilded)
    {
        mesh.At(Surface(x,z),.3f);for(int i=0;i<3;i++)mesh.Lathe(new(0,-.2f,0),Caen.Darkened(.08f),Masonry,6,new((.72f-.14f*i)*k,.2f+.10f*i*k),new((.72f-.14f*i)*k,.2f+.10f*(i+1)*k),new(.01f,.2f+.10f*(i+1)*k));
        float y=.30f*k;foreach(var (r,h) in new[]{(.30f,.66f),(.22f,.56f),(.14f,.46f)})
        {
            mesh.Lathe(new(0,y,0),Caen,Masonry,6,new(r*k,0),new(r*.92f*k,h*k),new(r*1.14f*k,(h+.02f)*k),new(r*1.14f*k,(h+.07f)*k),new(.01f,(h+.09f)*k));
            for(int i=0;i<6;i++){float a=Tau*i/6;Pinnacle(r*1.02f*k*Cos(a),y+h*.72f*k,r*1.02f*k*Sin(a),.026f*k,.34f*k,Caen);float b=Tau*(i+.5f)/6;mesh.Lathe(new(r*.88f*k*Cos(b),y+.10f*k,r*.88f*k*Sin(b)),gilded?Gilding:Caen.Darkened(.2f),gilded?Lead:Masonry,6,new(.045f*k,0),new(.05f*k,.18f*k),new(.02f*k,.28f*k),new(.032f*k,.32f*k),new(.01f,.38f*k));}
            y+=(h+.06f)*k;
        }
        mesh.Beam(new(0,y,0),new(0,y+.52f*k,0),.045f*k,Gilding);mesh.Beam(new(-.13f*k,y+.34f*k,0),new(.13f*k,y+.34f*k,0),.045f*k,Gilding);
    }
    // Water house where the apprentices fill their tankards.
    private void Conduit(float x,float z,float yaw)
    {
        mesh.At(Surface(x,z),yaw);var s=new Shell(0,0,.95f,.72f);mesh.Box(0,-.5f,0,.95f,1.35f,.72f,Caen,Masonry);Battlement(s,.85f,.10f,Caen);mesh.Lathe(new(0,.86f,0),WeatheredLead,Lead,8,new(.22f,0),new(.16f,.18f),new(.02f,.44f));
        foreach(int side in new[]{0,1}){Arch(s,side,0,.06f,.26f,.48f,Glass,.02f,Caen.Lightened(.1f));foreach(int q in new[]{-1,1}){var p=On(s,side,q*.30f,.34f,.05f);mesh.Beam(new(p.X,p.Y,p.Z-.05f),new(p.X,p.Y,p.Z+.05f),.03f,new("8a6a3a"));}}
        for(int i=0;i<7;i++){var p=mesh.World(new(R(-.9f,.9f),0,(R()<.5f?-1:1)*R(.55f,.9f)));Person(p.X,p.Z);}
    }
    // New cloth stretched on tenterhooks to dry in the fields.
    private bool Tenters(float x,float z,float yaw,int rows)
    {
        if(!Fits(x,z,yaw,3.4f,rows*.55f+.2f,.4f))return false;
        Claim(x,z,yaw,3.4f,rows*.55f+.2f);var dye=Pick([new("e4dcc8"),new("a5382c"),new("33507a"),new("ddd3ba"),new("4d6a42"),new("c79a4a")],.04f);
        for(int r=0;r<rows;r++)
        {
            float v=(r-(rows-1)/2f)*.55f;mesh.At(Surface(x+v*Sin(yaw),z+v*Cos(yaw)),yaw);
            for(int i=0;i<=6;i++)mesh.Box((i/6f-.5f)*3.2f,-.3f,0,.05f,.88f,.05f,Wood);foreach(float y in new[]{.16f,.55f})mesh.Beam(new(-1.6f,y,0),new(1.6f,y,0),.04f,Wood);
            var c=dye.Darkened(R(0,.08f));mesh.Face(new(-1.55f,.18f,.035f),new(1.55f,.18f,.035f),new(1.55f,.54f,.035f),new(-1.55f,.54f,.035f),c,Cloth);mesh.Face(new(1.55f,.18f,-.035f),new(-1.55f,.18f,-.035f),new(-1.55f,.54f,-.035f),new(1.55f,.54f,-.035f),c.Darkened(.06f),Cloth);
        }
        return true;
    }

    private static readonly Vector2 BridgeSouth=new(7.75f,12.1f),BridgeNorth=new(10.25f,.5f);
    private const float BridgeDeck=1.02f;
    // The bridge with its street of houses. The nineteen piers of the real one are cut to fifteen so that boats can be seen between them.
    private void LondonBridge()
    {
        var mid=(BridgeSouth+BridgeNorth)/2;var way=BridgeNorth-BridgeSouth;float length=way.Length(),yaw=Atan2(-way.Y,way.X);const float half=1.0f;const int spans=15;float bay=length/spans;
        var stone=new Color("a39a86");var frame=new Vector3(mid.X,0,mid.Y);mesh.At(frame,yaw);
        void Prism(Vector2[] line,float y0,float y1,Color tint,int layer,Color top,int cover)
        {
            var hub=Vector2.Zero;foreach(var p in line)hub+=p/line.Length;
            for(int i=0;i<line.Length;i++){Vector2 a=line[i],b=line[(i+1)%line.Length];mesh.Face(new(a.X,y0,a.Y),new(b.X,y0,b.Y),new(b.X,y1,b.Y),new(a.X,y1,a.Y),tint,layer);mesh.Face(new(a.X,y1,a.Y),new(b.X,y1,b.Y),new(hub.X,y1,hub.Y),new(hub.X,y1,hub.Y),top,cover);}
        }
        for(int i=1;i<spans;i++)
        {
            // Starlings: rubble held by elm piles, shaped like boats, bare at low water.
            float u=-length/2+i*bay,b=.21f,e=half+.40f;
            Vector2[] boat=[new(u-b,e),new(u,e+.52f),new(u+b,e),new(u+b,-e),new(u,-e-.52f),new(u-b,-e)];Prism(boat,-1.4f,.17f,new("5b5040"),0,new("8b8069"),Rubble);
            foreach(int q in new[]{-1,1})for(float v=-e;v<=e;v+=.16f)mesh.Box(u+q*b,-1,v,.05f,1.20f+R(0,.07f),.07f,new Color("4d4335").Lightened(R(0,.10f)));
            float p=.125f;Prism([new(u-p,half),new(u,half+.24f),new(u+p,half),new(u+p,-half),new(u,-half-.24f),new(u-p,-half)],0,BridgeDeck-.16f,stone,Masonry,stone.Lightened(.05f),Masonry);
        }
        for(int i=0;i<spans;i++)
        {
            float u=-length/2+(i+.5f)*bay,r=bay/2-.125f,spring=.42f;
            if(i==4){mesh.Box(u,BridgeDeck-.14f,0,bay,.12f,2*half-.2f,new("6d5a44"));continue;}   // timbers of the old drawbridge
            var s=new Shell(u,0,bay,2*half);
            foreach(int side in new[]{0,1})for(int k=0;k<8;k++)
            {
                float a=PI*k/8,b=PI*(k+1)/8;Vector3 A(float t)=>On(s,side,r*Cos(t),spring+Sin(t)*(BridgeDeck-spring-.20f),0);Vector3 T(float t)=>On(s,side,(k==0&&t==a?bay/2:k==7&&t==b?-bay/2:r*Cos(t)),BridgeDeck,0);
                mesh.Face(A(b),A(a),T(a),T(b),stone.Darkened(R(0,.05f)),Rubble);
                if(side==0)mesh.Face(new(u+r*Cos(b),A(b).Y,half),new(u+r*Cos(a),A(a).Y,half),new(u+r*Cos(a),A(a).Y,-half),new(u+r*Cos(b),A(b).Y,-half),stone.Darkened(.32f),Rubble);
            }
            mesh.Box(u,BridgeDeck-.05f,0,bay+.01f,.05f,2*half,new("978c78"),Paving);foreach(int side in new[]{0,1})Ledge(s,side,0,BridgeDeck-.06f,bay+.01f,.06f,.05f,stone.Lightened(.06f),Masonry);
        }
        // Ramps down to both banks.
        foreach(var (end,q) in new[]{(BridgeSouth,-1),(BridgeNorth,1)})
        {
            var foot=end+way.Normalized()*q*1.9f;float y=GroundAt(foot.X,foot.Y)+.03f,x0=q*length/2,x1=q*(length/2+1.9f);float d=BridgeDeck;
            if(q>0)mesh.Face(new(x0,d,half),new(x1,y,half*.7f),new(x1,y,-half*.7f),new(x0,d,-half),new("978c78"),Paving);else mesh.Face(new(x1,y,half*.7f),new(x0,d,half),new(x0,d,-half),new(x1,y,-half*.7f),new("978c78"),Paving);
            mesh.Box(x0,-1.4f,0,.5f,1.36f+d,2*half+.1f,stone,Masonry);foreach(int s in new[]{-1,1}){Vector3 a=new(x0,d+.2f,s*half),b=new(x1,y+.2f,s*half*.7f),down=Vector3.Down*1.2f;if((s>0)==(q>0))mesh.Face(a+down,b+down,b,a,stone,Rubble);else mesh.Face(b+down,a+down,a,b,stone,Rubble);mesh.Beam(a,b,.09f,stone.Lightened(.05f));}
        }
        var oak=new Color("4c3b2d");
        // A pair of houses with the road between them; its upper rooms may meet over the street.
        void Pair(float x,float w,int floors,bool joined,int seed)
        {
            var fill=Infill[seed%Infill.Length];var tile=PegTile[seed*3%PegTile.Length];var timber=OakFrame[seed%OakFrame.Length];float each=.60f,y=BridgeDeck,road=.34f,reach=half+.30f;int pattern=new[]{2,1,0,3,2}[seed%5];
            foreach(int q in new[]{-1,1})
            {
                for(int f=0;f<floors;f++)
                {
                    float o=reach+f*.05f,i=f==0?road:road-.05f*f,z=q*(o+i)/2;var s=new Shell(x,z,w-.02f,o-i);int outer=q>0?0:1;
                    mesh.Box(x,y+f*each,z,s.W,each,s.D,fill,Plaster);foreach(int side in new[]{0,1,2,3})Frame(s,side,y+f*each,each,side<2?pattern:1,timber);mesh.Box(x,y+f*each-.04f,z,s.W+.03f,.06f,s.D+.03f,timber);
                    if(f>0||seed%2==0)Lights(s,outer,0,y+f*each+.17f,w>.8f?5:3,.115f,.27f,timber,f>0&&(f+seed)%3==0?.13f:0);
                    if(f==0)Panel(s,1-outer,0,y+.12f,s.W*.62f,.30f,.03f,new("2a211a"));else Lights(s,1-outer,0,y+f*each+.18f,3,.115f,.25f,timber);
                }
                // Struts carry the overhang from the piers; closets hang over the stream.
                for(int k=0;k<3;k++){float u=x+(k-1)*w*.38f;mesh.Beam(new(u,y-.62f,q*(half-.02f)),new(u,y-.03f,q*(reach-.03f)),.06f,oak);}
                if(seed%3==q+1){float u=x+w*.24f;mesh.Box(u,y+each*.05f,q*(reach+.12f),.26f,.46f,.26f,new("7d6a55"));LeanTo(u,q*(reach+.12f),.32f,.30f,y+each*.05f+.46f,y+each*.05f+.52f,tile);}
            }
            float top=y+floors*each,o1=reach+(floors-1)*.05f;
            if(joined)
            {
                mesh.Box(x,top-each*1.02f,0,w-.02f,each*1.02f,.8f,fill,Plaster);var bridge=new Shell(x,0,w-.02f,.7f);foreach(int side in new[]{2,3}){Frame(bridge,side,top-each,each,1,timber);Lights(bridge,side,0,top-each+.18f,3,.11f,.25f,timber);}
                var all=new Shell(x,0,w-.02f,2*o1);GableRoof(all,top,1.28f,.05f,tile,fill,Plaster,true,verge:.11f);foreach(int side in new[]{0,1})GableFrame(all,side,top,1.28f,timber,true);
                Stacks(x,top+w*.45f,.35f,3,TudorBrick[seed%5],true,.80f);
            }
            else foreach(int q in new[]{-1,1})
            {
                float i=road-.05f*(floors-1);var s=new Shell(x,q*(o1+i)/2,w-.02f,o1-i);GableRoof(s,top,1.28f,.05f,tile,fill,Plaster,true,verge:.10f);foreach(int side in new[]{0,1})GableFrame(s,side,top,1.28f,timber,side==(q>0?0:1));
                Stacks(x-w*.30f,top+w*.30f,q*(i+.24f),2,TudorBrick[seed%5],true,.72f);
            }
            if(joined)mesh.Box(x,y+.98f,0,w-.02f,.05f,.72f,timber);
        }
        float South(float t)=>-length/2+t;
        // Great Stone Gate at the Southwark end, the heads of traitors over it.
        float gx=South(1.35f);foreach(int q in new[]{-1,1})
        {
            foreach(int e in new[]{-1,1})mesh.Lathe(new(gx+e*.36f,.2f,q*.80f),stone,Masonry,12,new(.36f,0),new(.33f,3.0f),new(.38f,3.06f),new(.38f,3.24f),new(.01f,3.25f));
            mesh.Box(gx,.2f,q*.70f,.95f,2.95f,.72f,stone,Masonry);
        }
        var over=new Shell(gx,0,.98f,1.5f);mesh.Box(gx,BridgeDeck+.95f,0,.98f,1.28f,1.5f,stone,Masonry);Battlement(over,BridgeDeck+2.23f,.13f,stone);foreach(int side in new[]{2,3}){Arch(over,side,0,BridgeDeck-.02f,.66f,1.05f,new("2a221c"),.012f,Caen);Lights(over,side,0,BridgeDeck+1.35f,4,.12f,.34f,Caen);Panel(over,side,0,BridgeDeck+1.83f,.30f,.24f,.03f,new("a33c2c"));}
        for(int i=0;i<13;i++){float a=(i/12f-.5f)*1.7f;var p=new Vector3(gx+(i%3-1)*.30f,BridgeDeck+2.2f,a);var tip=p+new Vector3(R(-.06f,.06f),R(.62f,.86f),R(-.06f,.06f));mesh.Beam(p,tip,.018f,Dark);mesh.Dome(tip,.048f,.085f,new Color("8a6a50").Darkened(R(0,.3f)),Cloth,6,3);}
        Pair(South(.42f),.70f,3,false,3);
        // Nonsuch House, framed in Holland and pegged together here in 1579: four painted storeys, turrets with onion caps.
        {
            float x=South(3.85f),w=1.46f,d=2*half+.95f,each=.68f,y=BridgeDeck;var s=new Shell(x,0,w,d);var cream=new Color("e2d2a6");var red=new Color("9c3f2d");var green=new Color("3f6250");
            foreach(int q in new[]{-1,1}){mesh.Box(x,y,q*(d/2-.55f),w,each*1.25f,1.10f,cream,Plaster);for(int k=0;k<4;k++){float u=x+(k-1.5f)*w*.28f;mesh.Beam(new(u,y-.78f,q*half),new(u,y-.04f,q*(d/2-.04f)),.075f,oak);}}
            mesh.Box(x,y+each*1.2f,0,w,each*2.8f,d,cream,Plaster);
            foreach(int side in new[]{2,3})Arch(s,side,0,y-.02f,.62f,.80f,new("2a221c"),.012f,Gilding);
            for(int f=0;f<4;f++)for(int side=0;side<4;side++)
            {
                float len=side<2?w:d,at=y+f*each;if(side>1&&f==0)continue;int n=side<2?5:9;
                Panel(s,side,0,at,len,.16f,.015f,red);Panel(s,side,0,at+.155f,len,.035f,.03f,Gilding,Lead);Ledge(s,side,0,at+each-.05f,len+.08f,.055f,.06f,Gilding,Lead);
                for(int i=0;i<n;i++)Lights(s,side,((i+.5f)/n-.5f)*len*.96f,at+.21f,2,.10f,.36f,cream.Darkened(.10f));
                for(int i=0;i<=n;i++){float u=(i/(float)n-.5f)*len*.97f;var p=On(s,side,u,at+.16f,.035f);mesh.Beam(p,p+Vector3.Up*(each-.22f),.05f,i%2==0?green:red);}
            }
            float top=y+4*each;foreach(int side in new[]{2,3})for(int i=0;i<3;i++){float u=(i-1)*d*.27f;var p=On(s,side,u,0,-.24f);GableRoof(new(p.X,p.Z,.5f,d*.25f),top,1.0f,.02f,new("5c6a70"),cream,Plaster,layer:Lead,verge:.02f);}
            HipRoof(s,top,.62f,-.08f,new("66737a"),Lead);foreach(int side in new[]{0,1}){var p=On(s,side,0,0,-.25f);var g=new Shell(p.X,p.Z,w*.62f,.5f);GableRoof(g,top,1.15f,.02f,new("5c6a70"),cream,Plaster,true,Lead,.03f);Lights(g,side,0,top+.09f,3,.10f,.22f,red);}
            foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})
            {
                float X=x+i*w/2,Z=j*d/2;mesh.Lathe(new(X,y-.5f,Z),cream,Plaster,8,new(.06f,0),new(.25f,.40f),new(.25f,4*each+1.0f));for(int f=0;f<5;f++)mesh.Lathe(new(X,y+f*each*.98f,Z),f%2==0?Gilding:red,f%2==0?Lead:0,8,new(.255f,0),new(.28f,.03f),new(.255f,.07f));
                for(int f=1;f<5;f++)for(int k=0;k<8;k++){float a=Tau*(k+.5f)/8;var p=new Vector3(X+.236f*Cos(a),y+f*each*.98f-.40f,Z+.236f*Sin(a));mesh.Beam(p,p+Vector3.Up*.26f,.075f,Glass);}
                mesh.Lathe(new(X,top+.48f,Z),new("6f7f86"),Lead,12,new(.30f,0),new(.30f,.04f),new(.22f,.10f),new(.31f,.28f),new(.29f,.42f),new(.14f,.60f),new(.05f,.74f),new(.02f,.96f));mesh.Beam(new(X,top+1.40f,Z),new(X,top+2.05f,Z),.028f,Gilding);mesh.Box(X+.15f,top+1.74f,Z,.28f,.18f,.014f,Gilding,Lead);
            }
        }
        // Homes of haberdashers and glovers, the old chapel of St Thomas among them.
        int house=0;foreach(var (from,w,f,joined) in new[]{(4.95f,.72f,3,true),(5.67f,.66f,4,false),(6.33f,.78f,3,true),(8.15f,.70f,4,true),(8.85f,.74f,3,false),(9.59f,.70f,4,true),(10.29f,.72f,3,true),(11.01f,.70f,3,false)})Pair(South(from+w/2),w,f,joined,house++*2+1);
        {
            float x=South(7.55f);foreach(int q in new[]{-1,1}){var s=new Shell(x,q*(half+.12f),.62f,.86f);mesh.Box(x,-.2f,s.Z,.62f,BridgeDeck+1.75f,.86f,Caen,Masonry);for(int k=0;k<2;k++)Tracery(s,q>0?0:1,(k-.5f)*.28f,BridgeDeck+.15f+0*k,.18f,.75f,Caen);Tracery(s,q>0?0:1,0,.30f,.26f,.52f,Caen);GableRoof(s,BridgeDeck+1.55f,1.1f,.04f,WeatheredLead,Caen,Masonry,true,Lead);foreach(int e in new[]{-1,1})Pinnacle(x+e*.31f,BridgeDeck+1.5f,q*(half+.52f),.05f,.50f,Caen);}
        }
        // Waterworks of Peter Morice: wheels turning in the northern arches under a timber tower.
        foreach(int k in new[]{0,1})
        {
            float x=length/2-(k+1.0f)*bay-.0f+bay*.5f-.0f,z=-half-.95f;var hub=new Vector3(x,.30f,z);var wet=new Color("54483a");
            foreach(float o in new[]{-.17f,.17f})for(int i=0;i<14;i++){Vector3 A(int t,float r)=>hub+new Vector3(o,Sin(Tau*t/14)*r,Cos(Tau*t/14)*r);mesh.Beam(A(i,.80f),A(i+1,.80f),.05f,wet);if(i%2==0)mesh.Beam(hub+Vector3.Right*o,A(i,.80f),.035f,wet);}
            for(int i=0;i<14;i++){float a=Tau*i/14;var p=hub+new Vector3(0,Sin(a),Cos(a))*.74f;mesh.Beam(p-Vector3.Right*.18f,p+Vector3.Right*.18f,.11f,wet.Lightened(.08f));}
            foreach(float o in new[]{-.27f,.27f}){mesh.Box(x+o,-1.2f,z-.75f,.08f,2.5f,.08f,Wood);mesh.Box(x+o,-1.2f,z+.70f,.08f,2.5f,.08f,Wood);mesh.Beam(new(x+o,.30f,z-.8f),new(x+o,.30f,z+.75f),.08f,Wood);}
            LeanTo(x,z,.80f,1.9f,1.28f,1.52f,new("7a6754"),0);
        }
        {
            float x=length/2+.62f,z=-half-.95f;var t=new Shell(x,z,1.0f,1.0f);mesh.Box(x,-1.2f,z,1.0f,4.1f,1.0f,new("85725c"));for(float y=.3f;y<2.9f;y+=.14f)for(int side=0;side<4;side++)Panel(t,side,0,y,1.0f,.018f,.008f,new("5f503f"));for(int side=0;side<4;side++){Panel(t,side,0,1.6f,.24f,.34f,.02f,Dark);Panel(t,side,0,.5f,.24f,.34f,.02f,Dark);}HipRoof(t,2.9f,1.3f,.08f,PegTile[1]);
        }
        // Corn mills at the Southwark end.
        foreach(int q in new[]{-1,1}){float x=South(.9f),z=q*(half+.82f);var s=new Shell(x,z,1.5f,.95f);mesh.Box(x,-1.2f,z,1.5f,2.6f,.95f,new("8a7964"));for(float y=.2f;y<1.35f;y+=.13f)for(int side=0;side<4;side++)Panel(s,side,0,y,side<2?1.5f:.95f,.018f,.008f,new("5f503f"));GableRoof(s,1.4f,1.0f,.07f,PegTile[4],new("8a7964"),0);Lights(s,q>0?0:1,0,.75f,3,.12f,.24f,oak);}
    }

    // The fortress behind its ditch: outer wall, inner wall with round towers, the keep, chapel, stores and lodgings.
    private void TowerOfLondon(Vector2 c)
    {
        var rag=new Color("a29a87");
        Vector2 O(float x,float z)=>c+new Vector2(x,z);
        Curtain([O(-4.3f,4.4f),O(-4.5f,0),O(-4.1f,-4.0f),O(-1.0f,-4.9f),O(2.6f,-4.5f),O(4.5f,-2.4f),O(4.6f,1.4f),O(4.2f,4.4f),O(0,4.6f),O(-4.3f,4.4f)],1.05f,.36f,rag,false,9,.42f,false,.1f,1.2f);
        Curtain([O(-3.1f,3.1f),O(-3.2f,-.6f),O(-2.8f,-2.8f),O(0,-3.5f),O(2.4f,-3.0f),O(3.3f,-1.0f),O(3.2f,3.1f),O(-3.1f,3.1f)],1.65f,.44f,rag.Lightened(.03f),false,5,.50f,false,.1f,1.25f);
        // St Thomas's Tower with the water gate, by which prisoners of state arrive.
        var p=O(-.3f,5.0f);mesh.At(Surface(p.X,p.Y));var s=new Shell(0,0,2.4f,1.0f);mesh.Box(0,-1.6f,0,2.4f,3.3f,1.0f,rag,Rubble);foreach(int side in new[]{0,1}){Arch(s,side,0,-.72f,1.0f,1.05f,new("211c18"),.03f,Caen);foreach(float u in new[]{-.85f,0,.85f})Lights(s,side,u,.82f,3,.12f,.34f,Caen);}
        Battlement(s,1.7f,.14f,rag,Rubble);foreach(int q in new[]{-1,1}){mesh.Lathe(new(q*1.2f,-1.6f,.36f),rag,Rubble,14,new(.46f,0),new(.42f,1.8f),new(.42f,3.7f),new(.47f,3.74f),new(.47f,3.94f),new(.01f,3.95f));}
        for(int k=0;k<7;k++)mesh.Beam(new((k-3)*.13f,-.72f,.54f),new((k-3)*.13f,.12f,.54f),.022f,Dark);
        Claim(p.X,p.Y,0,3.4f,1.2f);
    }
}
