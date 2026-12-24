using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// The great works of Ming Beijing: brick walls with their gate towers and archery towers, the palace behind its moat,
// the Temple of Heaven with its three roofs of blue, yellow and green, the drum and bell towers, the pagodas.
// The three great halls of the palace burnt in 1597 and rose again by 1627. They are drawn standing, as a choice of the game.
internal sealed partial class Port
{
    private const float RampartH=1.75f, RampartW=1.30f;
    // Red wash over smooth plaster, renewed every few years.
    private const int RedWash=0;
    private static readonly Color MingRampart=new("7d8082");

    // Straight length of the city wall from a to b with the enemy on the left hand; gaps are left for the gates.
    private void MingWall(Vector2 a,Vector2 b,float h,float thick,float buttress,Color tone,params Vector2[] gates)
    {
        var t=(b-a).Normalized();float length=a.DistanceTo(b),yaw=Atan2(-t.Y,t.X);int n=(int)Ceiling(length/2.1f);float step=length/n,run=buttress*.5f;
        for(int i=0;i<n;i++)
        {
            var m=a+t*step*(i+.5f);run+=step;if(gates.Any(g=>g.DistanceTo(m)<2.1f)){run=buttress*.6f;continue;}
            mesh.At(Surface(m.X,m.Y),yaw);float l=step/2+.03f;var c=tone.Darkened(R(-.03f,.05f));const float f=-.9f;
            void Side(float q,float batter){Vector3 A=new(-l,f,q*(thick/2+batter)),B=new(l,f,q*(thick/2+batter)),C=new(l,h,q*thick/2),D=new(-l,h,q*thick/2);if(q>0)mesh.Face(A,B,C,D,c,Brick);else mesh.Face(B,A,D,C,c.Lightened(.02f),Brick);}
            Side(1,.26f);Side(-1,.20f);mesh.Face(new(-l,h,thick/2),new(l,h,thick/2),new(l,h,-thick/2),new(-l,h,-thick/2),new("a39c90"),Paving);
            Parapet(l*2,h,thick/2-.05f,c);mesh.Box(0,h,-thick/2+.04f,2*l,.13f,.08f,c.Lightened(.04f),Brick);
            if(run<buttress)continue;run=0;
            // Bastions stand forward so that the foot of the wall can be swept from the side.
            float w=.62f,o=.62f;Vector3 P(float u,float y,float z)=>new(u,y,z);
            mesh.Face(P(-w-.08f,f,thick/2+o+.24f),P(w+.08f,f,thick/2+o+.24f),P(w,h,thick/2+o),P(-w,h,thick/2+o),c.Lightened(.03f),Brick);
            mesh.Face(P(w+.08f,f,thick/2+o+.24f),P(w+.08f,f,thick/2-.1f),P(w,h,thick/2-.1f),P(w,h,thick/2+o),c,Brick);mesh.Face(P(-w-.08f,f,thick/2-.1f),P(-w-.08f,f,thick/2+o+.24f),P(-w,h,thick/2+o),P(-w,h,thick/2-.1f),c,Brick);
            mesh.Face(P(-w,h+.005f,thick/2+o),P(w,h+.005f,thick/2+o),P(w,h+.005f,thick/2-.1f),P(-w,h+.005f,thick/2-.1f),new("a39c90"),Paving);
            Parapet(2*w,h,thick/2+o-.05f,c);if(R()<.30f){var s=new Shell(0,thick/2+.02f,.72f,.54f);mesh.Box(s.X,h,s.Z,s.W,.34f,s.D,c.Lightened(.06f),Brick);Pitched(s,h+.34f,.22f,.07f,Pick(ClayGrey,.06f),c,false,false);}
        }
        for(float s=0;s<=length;s+=.45f){var p=a+t*s;Claim(p.X,p.Y,yaw,.5f,thick+.8f);}
    }
    private void Parapet(float len,float y,float z,Color c)
    {
        mesh.Box(0,y,z,len,.10f,.09f,c.Lightened(.03f),Brick);int n=Math.Max(2,(int)(len/.27f));for(int i=0;i<n;i++)mesh.Box(((i+.5f)/n-.5f)*len,y+.10f,z,len/n*.64f,.15f,.09f,c.Lightened(.03f),Brick);
    }
    // Tower over a gate: two storeys with a gallery between them and three rows of eaves, on a brick block with one deep arch.
    private void GateTower(Vector2 at,float yaw,float s,bool lesser,Color? glaze=null)
    {
        Claim(at.X,at.Y,yaw,4.6f*s,2.4f);mesh.At(Surface(at.X,at.Y),yaw);var tone=MingRampart.Lightened(.03f);float h=RampartH*(lesser?.92f:1.06f),w=4.5f*s,d=1.95f;var o=new Shell(0,0,w,d);
        mesh.Box(0,-.9f,0,w,h+.9f,d,tone,Brick);mesh.Box(0,-.9f,0,w+.10f,1.05f,d+.10f,tone.Darkened(.08f),Masonry);
        foreach(int side in new[]{0,1}){Panel(o,side,0,-.05f,1.02f,1.22f,.012f,tone.Lightened(.10f),Masonry);Arch(o,side,0,-.05f,.78f,1.05f,new("33231a"),.03f,tone.Lightened(.14f));}
        mesh.Box(0,h,0,w-.02f,.012f,d-.02f,new("a39c90"),Paving);foreach(int q in new[]{-1,1}){mesh.At(Surface(at.X,at.Y),yaw+(q>0?0:PI));Parapet(w,h,d/2-.05f,tone);}mesh.At(Surface(at.X,at.Y),yaw);
        Towered(new(0,0,w*.74f,d*.52f),h,lesser,glaze??Charcoal.Lightened(.10f));
    }
    private void Towered(Shell s,float y,bool lesser,Color tile)
    {
        const float r=.055f;var under=BeamGreen.Darkened(.25f);float h=.62f;
        HallBody(s,y,h,5,Lacquer.Lightened(.06f),true);Frieze(s,y+h,.13f,9);var up=new Shell(s.X,s.Z,s.W-.24f,s.D-.20f);
        if(lesser){TileRoof(s,y+h+.13f,.62f,.24f,.13f,tile,1,r,under);return;}
        Slopes(s,new(s.W/2+.26f,s.D/2+.26f),new(up.W/2,up.D/2),y+h+.13f,.20f,.10f,tile,2,r,under);float y2=y+h+.32f;
        // Gallery on brackets with a red rail.
        mesh.Box(s.X,y2,s.Z,s.W+.06f,.05f,s.D+.06f,BeamGreen);foreach(int side in new[]{0,1,2,3}){float len=side<2?s.W:s.D;for(int k=1;k<3;k++)mesh.Beam(On(s,side,-len/2,y2+.05f+.07f*k,.01f),On(s,side,len/2,y2+.05f+.07f*k,.01f),.025f,Vermilion);}
        HallBody(up,y2+.05f,h*.80f,5,Lacquer.Lightened(.06f),true);Frieze(up,y2+.05f+h*.80f,.12f,9);
        var last=new Shell(s.X,s.Z,up.W-.16f,up.D-.12f);Slopes(up,new(up.W/2+.24f,up.D/2+.24f),new(last.W/2,last.D/2),y2+h*.80f+.17f,.18f,.10f,tile,2,r,under);float y3=y2+h*.80f+.33f;
        mesh.Box(s.X,y3-.06f,s.Z,last.W,.14f,last.D,Lacquer);Frieze(last,y3+.05f,.11f,9);TileRoof(last,y3+.16f,.60f,.24f,.14f,tile,1,r,under);
    }
    // Archery tower: a brick block pierced with rows of loopholes under two rows of eaves.
    private void ArrowTower(Vector2 at,float yaw,float w,float d,float base_,bool lesser=false)
    {
        Claim(at.X,at.Y,yaw,w+.4f,d+.4f);mesh.At(Surface(at.X,at.Y),yaw);var tone=MingRampart.Lightened(.06f);var foot=new Shell(0,0,w+.24f,d+.24f);mesh.Box(0,-.9f,0,foot.W,base_+.9f,foot.D,tone.Darkened(.05f),Brick);
        var s=new Shell(0,0,w,d);float h=lesser?.72f:1.30f;mesh.Box(0,base_,0,w,h,d,tone,Brick);int rows=lesser?2:4;
        foreach(int side in new[]{0,2,3})for(int j=0;j<rows;j++){float len=side==0?w:d;int n=Math.Max(2,(int)(len/.27f));for(int i=0;i<n;i++){float u=((i+.5f)/n-.5f)*len*.92f,y=base_+.12f+j*(h-.16f)/rows;Panel(s,side,u,y-.015f,.13f,.17f,.008f,tone.Lightened(.12f));Panel(s,side,u,y,.09f,.13f,.014f,new("2a2420"));}}
        var tile=Charcoal.Lightened(.10f);var up=new Shell(0,0,w-.14f,d-.10f);Frieze(s,base_+h,.09f,8);Slopes(s,new(w/2+.18f,d/2+.18f),new(up.W/2,up.D/2),base_+h+.09f,.16f,.09f,tile,2,.05f);
        mesh.Box(0,base_+h+.20f,0,up.W,.16f,up.D,tone,Brick);Frieze(up,base_+h+.32f,.08f,8);TileRoof(up,base_+h+.40f,.46f,.17f,.10f,tile,1,.05f);
    }
    // Gate of the inner city with the yard that stands before it, or a plain gate of the outer wall.
    private void Citygate(Vector2 at,float yaw,float s,bool outer)
    {
        var front=new Vector2(Sin(yaw),Cos(yaw));var along=new Vector2(front.Y,-front.X);float far=outer?1.9f:3.1f,half=outer?1.5f:2.1f*s;
        Vector2 P(float u,float v)=>at+along*u+front*v;
        GateTower(at,yaw,outer?.72f*s:s,outer);
        foreach(int q in new[]{-1,1}){Vector2 a=P(q*half,.7f),b=P(q*half,far);Yard(q>0?b:a,q>0?a:b);}
        Yard(P(-half,far),P(-.9f*s,far));Yard(P(.9f*s,far),P(half,far));
        void Yard(Vector2 a,Vector2 b)
        {
            var t=(b-a).Normalized();float l=a.DistanceTo(b)+.5f,h=outer?1.0f:RampartH*.92f;var m=(a+b)/2;float y=Atan2(-t.Y,t.X);mesh.At(Surface(m.X,m.Y),y);mesh.Box(0,-.9f,0,l,h+.9f,.62f,MingRampart,Brick);Parapet(l,h,.27f,MingRampart);Claim(m.X,m.Y,y,l+.2f,1.0f);
        }
        ArrowTower(P(0,far+.05f),yaw,(outer?1.5f:2.9f)*s,outer?.7f:.95f,outer?1.0f:RampartH,outer);
        var o=P(0,far+.05f);mesh.At(Surface(o.X,o.Y),yaw);var g=new Shell(0,0,(outer?1.5f:2.9f)*s+.24f,(outer?.7f:.95f)+.24f);foreach(int side in new[]{0,1})Arch(g,side,0,-.05f,outer?.42f:.62f,outer?.68f:.92f,new("33231a"),.02f,MingRampart.Lightened(.14f));
    }

    // Red wall under a coping of glazed tile.
    private void ScarletWall(Vector2 a,Vector2 b,float h,Color coping,float thick=.18f,bool claim=true)
    {
        var t=(b-a).Normalized();float length=a.DistanceTo(b),yaw=Atan2(-t.Y,t.X);int n=Math.Max(1,(int)(length/2.6f));
        for(int i=0;i<n;i++)
        {
            var m=a+t*length*((i+.5f)/n);if(Inland(m.X,m.Y)<.1f)continue;float l=length/n+.02f;var c=PalaceRed.Darkened(R(-.03f,.06f));
            mesh.At(Surface(m.X,m.Y),yaw);mesh.Box(0,-.7f,0,l,h+.7f,thick,c,RedWash);mesh.Box(0,-.7f,0,l,.86f,thick+.03f,new("8a8680"),Brick);
            float e=thick/2+.07f,y=h;Vector3 A=new(-l/2,y,e),B=new(l/2,y,e),C=new(l/2,y+.13f,0),D=new(-l/2,y+.13f,0);mesh.Face(A,B,C,D,coping,TubeTile);mesh.Face(new(l/2,y,-e),new(-l/2,y,-e),D,C,coping,TubeTile);mesh.Box(0,y-.05f,0,l,.05f,2*e-.02f,coping.Darkened(.35f));mesh.Beam(D,C,.045f,coping.Lightened(.05f));
        }
        if(claim)for(float s=0;s<=length;s+=.3f){var p=a+t*s;if(Inland(p.X,p.Y)>.05f)Claim(p.X,p.Y,yaw,.4f,thick+.36f);}
    }
    // Gate block of red plaster with arched ways, carrying a hall.
    private void PalaceGate(float x,float y,float z,float w,float d,float h,int arches,float hallW,float hallD,bool twice,int form,Color tile)
    {
        var o=new Shell(x,z,w,d);mesh.Box(x,y-.7f,z,w,h+.7f,d,PalaceRed,RedWash);mesh.Box(x,y-.7f,z,w+.07f,.90f,d+.07f,WhiteStone.Darkened(.08f),Masonry);
        for(int i=0;i<arches;i++){float u=(i-(arches-1)/2f)*w*.145f*(5f/Max(5,arches)*1.0f),k=i==(arches-1)/2?1.12f:1;foreach(int side in new[]{0,1})Arch(o,side,u,y-.02f,w*.075f*k,h*.66f*k,new("3a2018"),.03f,WhiteStone);}
        Course(o,y+h-.05f,.06f,.06f,tile);mesh.Box(x,y+h,z,w,.012f,d,new("b3aca0"),Paving);foreach(int side in new[]{0,1,2,3}){float len=side<2?w:d;bool a=side<2;var p=On(o,side,0,y+h,-.04f);mesh.Box(p.X,p.Y,p.Z,a?len:.06f,.13f,a?.06f:len,WhiteStone,Masonry);}
        Hall(new(x,z,hallW,hallD),y+h+.02f,.50f,hallW>3?9:5,form,tile,twice,.065f,null,true);
    }
    // One of the corner towers of the palace, a knot of crossing gables under a gilded knob.
    private void CornerTower(float x,float y,float z)
    {
        var s=new Shell(x,z,1.05f,1.05f);HallBody(s,y,.42f,3,PalaceRed,true);Frieze(s,y+.42f,.11f,5);foreach(var (w,d) in new[]{(1.5f,.62f),(.62f,1.5f)}){var a=new Shell(x,z,w,d);HallBody(a,y,.40f,w>d?4:2,PalaceRed,true);TileRoof(a,y+.50f,.36f,.17f,.10f,Yellow,1,.045f,BeamGreen.Darkened(.25f));}
        var up=new Shell(x,z,.86f,.86f);mesh.Box(x,y+.6f,z,up.W,.42f,up.D,Lacquer);Frieze(up,y+.94f,.10f,4);Slopes(up,new(.70f,.70f),new(.34f,.34f),y+1.04f,.20f,.09f,Yellow,2,.045f);
        foreach(var (w,d) in new[]{(1.02f,.50f),(.50f,1.02f)}){var a=new Shell(x,z,w,d);mesh.Box(x,y+1.16f,z,w,.12f,d,BeamGreen);TileRoof(a,y+1.26f,.34f,.13f,.08f,Yellow,1,.045f);}
        mesh.Lathe(new(x,y+1.56f,z),new("d2a03c"),Masonry,10,new(.10f,0),new(.06f,.08f),new(.11f,.16f),new(.09f,.26f),new(.03f,.34f),new(.004f,.42f));
    }

    private const float HallsX=8.3f, HallsS=-10.2f, HallsN=-31.4f;
    // The Purple Forbidden City. Drawn at about one and a half times its share of the town so that its courts can be read.
    private void ForbiddenCity()
    {
        float y=Measured(0,-20.8f);float midZ=(HallsS+HallsN)/2,deep=HallsS-HallsN;void Here0()=>mesh.At(new(0,y,0),0);Here0();
        // Moat in a stone bed, and the paved ground of the courts.
        const float m=1.25f,gap=.55f;
        void Water(float x,float z,float w,float d){mesh.Box(x,-.5f,z,w+.16f,.535f,d+.16f,WhiteStone.Darkened(.18f),Masonry);mesh.Box(x,-.3f,z,w,.345f,d,new("4c6a5c"),Pool);}
        foreach(int q in new[]{-1,1})Water(q*(HallsX+gap+m/2+.3f),midZ,m,deep+2*(gap+m)+.3f);
        Water(0,HallsN-gap-m/2-.2f,2*(HallsX+gap)+.4f,m);foreach(int q in new[]{-1,1})Water(q*(HallsX+gap+4.6f)/2,HallsS+gap+m/2+.2f,HallsX+gap-4.0f,m);
        mesh.Box(0,-.5f,midZ,2*HallsX,.53f,deep,new("a8a094"),Paving);
        // Walls ten metres high, laid in polished brick.
        const float h=1.30f,t=.62f;var skin=new Color("8f8278");
        void Wall(float x,float z,float w,float d){mesh.Box(x,-.5f,z,w,h+.5f,d,skin,Brick);mesh.Box(x,h,z,w,.012f,d,new("a39c90"),Paving);bool a=w>d;foreach(int q in new[]{-1,1})mesh.Box(x+(a?0:q*(w/2-.04f)),h,z+(a?q*(d/2-.04f):0),a?w:.07f,.14f,a?.07f:d,skin.Lightened(.05f),Brick);}
        foreach(int q in new[]{-1,1}){Wall(q*HallsX,midZ,t,deep+t);Wall(q*(HallsX/2+1.55f),HallsS,HallsX-3.1f,t);}Wall(0,HallsN,2*HallsX,t);
        foreach(int q in new[]{-1,1})foreach(float z in new[]{HallsS,HallsN})CornerTower(q*HallsX,h+.02f,z);
        // Meridian Gate: a main tower and two arms that end in pavilions.
        var red=PalaceRed;
        foreach(int q in new[]{-1,1}){mesh.Box(q*2.85f,-.6f,HallsS+1.5f,.95f,2.25f,3.7f,red,RedWash);mesh.Box(q*2.85f,-.6f,HallsS+1.5f,1.02f,.86f,3.77f,WhiteStone.Darkened(.08f),Masonry);var arm=new Shell(q*2.85f,HallsS+1.35f,.52f,2.2f);HallBody(arm,1.66f,.30f,2,red,true);TileRoof(arm,1.98f,.30f,.13f,.05f,Yellow,1,.045f);
            foreach(float z in new[]{HallsS+.30f,HallsS+2.85f}){var p=new Shell(q*2.85f,z,.80f,.80f);HallBody(p,1.66f,.44f,3,red,true);Frieze(p,2.10f,.10f,4);Slopes(p,new(.60f,.60f),new(.32f,.32f),2.20f,.16f,.08f,Yellow,2,.045f);mesh.Box(p.X,2.32f,z,.64f,.14f,.64f,Lacquer);TileRoof(new(p.X,z,.64f,.64f),2.46f,.50f,.15f,.09f,Yellow,2,.045f);}}
        PalaceGate(0,0,HallsS,5.0f,1.35f,1.66f,3,3.5f,.98f,true,0,Yellow);
        // River of golden water with its five bridges.
        for(int i=0;i<16;i++){float u=(i/15f-.5f)*2*(HallsX-.7f),z=-12.35f+.75f*(u*u)/(HallsX*HallsX);Water(u,z,2*(HallsX-.7f)/15+.02f,.42f);}
        for(int i=-2;i<=2;i++)HumpBridge(i*.95f,-12.32f,1.15f,i==0?.50f:.36f,.20f);
        // Gate of Imperial Supremacy, then the great court.
        void Side(float x,float z,float len,float h_,float w,bool two=false){var s=new Shell(x,z,w,len);HallBody(s,.03f,h_,Math.Max(3,(int)(w/.3f)),red,true);TileRoof(s,.03f+h_,.34f,.16f,.06f,Yellow,1,.045f,BeamGreen.Darkened(.25f));}
        Dais(new(0,-14.3f,4.2f,1.5f),.03f,1,.22f,0,true,.9f);Hall(new(0,-14.35f,3.7f,1.05f),.26f,.56f,9,1,Yellow,true,.065f,null,true);
        foreach(int q in new[]{-1,1}){Hall(new(q*3.4f,-14.45f,1.1f,.60f),.05f,.42f,3,1,Yellow,false,.05f,null,true);mesh.Box(q*5.4f,0,-14.5f,3.0f,.62f,.16f,red,RedWash);mesh.Box(q*5.4f,.62f,-14.5f,3.0f,.07f,.30f,Yellow.Darkened(.1f));
            Side(q*7.15f,-12.3f,2.6f,.44f,.70f);Side(q*6.7f,-16.4f,1.7f,.44f,.68f);var pav=new Shell(q*6.65f,-18.6f,.92f,1.7f);Dais(new(pav.X,pav.Z,1.1f,1.9f),.03f,1,.16f,0,false,0);HallBody(pav,.19f,.44f,3,red,true);Slopes(pav,new(.64f,1.03f),new(.40f,.78f),.63f,.16f,.08f,Yellow,2,.05f);HallBody(new(pav.X,pav.Z,.78f,1.54f),.78f,.36f,3,red,true);Frieze(new(pav.X,pav.Z,.78f,1.54f),1.14f,.10f,6);TileRoof(new(pav.X,pav.Z,.78f,1.54f),1.24f,.46f,.18f,.10f,Yellow,0,.05f);
            Side(q*6.7f,-20.9f,2.3f,.44f,.68f);Side(q*6.7f,-23.6f,2.2f,.44f,.68f);}
        // Three halls on three terraces of white stone.
        Dais(new(0,-19.2f,6.0f,2.9f),.03f,3,.22f,.26f,true,1.2f);Dais(new(0,-21.7f,2.4f,2.6f),.03f,3,.22f,.26f,true,0);Dais(new(0,-23.8f,5.0f,1.9f),.03f,3,.22f,.26f,true,0);
        Hall(new(0,-19.4f,5.1f,2.0f),.70f,.78f,11,0,Yellow,true,.10f,null,true);TileRoofed(new(0,-21.7f,1.35f,1.35f),.70f,.52f);Hall(new(0,-23.9f,3.9f,1.35f),.70f,.62f,9,1,Yellow,true,.08f,null,true);
        void TileRoofed(Shell s,float b,float t_){HallBody(s,b,t_,3,red,true);Frieze(s,b+t_,.14f,6);TileRoof(s,b+t_+.14f,.80f,.24f,.12f,Yellow,2,.06f,BeamGreen.Darkened(.25f));}
        // Living quarters: three halls on the axis and the twelve small palaces on either hand.
        Hall(new(0,-25.7f,1.7f,.52f),.05f,.40f,5,1,Yellow,false,.05f,null,true);foreach(int q in new[]{-1,1}){mesh.Box(q*4.4f,0,-25.7f,7.0f-.05f,.62f,.15f,red,RedWash);mesh.Box(q*4.4f,.62f,-25.7f,6.95f,.07f,.28f,Yellow.Darkened(.1f));}
        Dais(new(0,-28.0f,3.2f,3.1f),.03f,1,.18f,0,true,.7f);Hall(new(0,-27.1f,2.9f,.98f),.22f,.52f,9,0,Yellow,true,.065f,null,true);TileRoofed(new(0,-28.15f,.66f,.66f),.22f,.36f);Hall(new(0,-29.0f,2.8f,.80f),.22f,.46f,9,1,Yellow,true,.06f,null,true);
        foreach(int q in new[]{-1,1})for(int i=0;i<3;i++)for(int j=0;j<3;j++)
        {
            float x=q*(2.75f+i*1.95f),z=-26.75f-j*1.50f;if(i==2&&x*q>HallsX-.9f)continue;mesh.Box(x,0,z+.68f,1.74f,.46f,.07f,red,RedWash);mesh.Box(x,.46f,z+.68f,1.74f,.05f,.15f,Yellow.Darkened(.1f));mesh.Box(x-.89f,0,z,.07f,.46f,1.38f,red,RedWash);mesh.Box(x-.89f,.46f,z,.15f,.05f,1.38f,Yellow.Darkened(.1f));
            var s=new Shell(x,z-.34f,1.30f,.50f);HallBody(s,.04f,.38f,5,red);TileRoof(s,.42f,.36f,.15f,.07f,Yellow,1,.045f,BeamGreen.Darkened(.25f));var f=new Shell(x,z+.36f,1.10f,.36f);HallBody(f,.04f,.32f,5,red);TileRoof(f,.36f,.26f,.12f,.06f,Yellow,1,.04f);
            foreach(int e in new[]{-1,1})Pitched(new(x+e*.66f,z+.04f,.28f,.46f),.30f,.16f,.06f,Yellow,red,true,false);
        }
        // Offices, libraries and stores inside the southern wall and along the sides.
        foreach(int q in new[]{-1,1}){Side(q*5.0f,-11.3f,.62f,.40f,2.2f);foreach(var (u,z) in new[]{(4.7f,-16.0f),(4.7f,-13.3f)}){var s=new Shell(q*(u+.0f),z,1.5f,.52f);if(Abs(u)<4)continue;HallBody(s,.03f,.36f,5,red);TileRoof(s,.40f,.34f,.14f,.07f,z>-14?Jade:Yellow,1,.045f);}}
        // Hills, pines and pavilions of the back garden, and the northern gate.
        foreach(var (x,z) in new[]{(-1.9f,-30.4f),(1.9f,-30.4f)}){var s=new Shell(x,z,.56f,.56f);HallBody(s,.05f,.32f,3,red,true);TileRoof(s,.40f,.46f,.15f,.08f,Yellow,2,.04f);}
        PalaceGate(0,0,HallsN,3.0f,1.05f,1.40f,3,2.2f,.72f,true,0,Yellow);
        for(int i=0;i<34;i++){float x=R(-7.4f,7.4f),z=-30.55f+R(-.35f,.35f);if(Abs(x)<1.3f)continue;Planter(x,y,z,R(.55f,1.0f));}
        foreach(int q in new[]{-1,1})for(int i=0;i<4;i++)Planter(q*(7.2f-.0f*i),y,-10.9f-i*.9f,R(.5f,.8f));
        // Timber from Sichuan and paving stone wait in the outer court for the masons.
        Here0();for(int k=0;k<7;k++){float x=(k%2==0?-1:1)*R(3.6f,5.6f),z=R(-17.6f,-15.4f);for(int i=0;i<4;i++)mesh.Beam(new(x-.45f,.08f+(i/3)*.10f,z+(i%3)*.11f),new(x+.45f,.08f+(i/3)*.10f,z+(i%3)*.11f),.10f,new Color("8a6a48").Darkened(R(0,.15f)));}
        Claim(0,midZ,0,2*(HallsX+gap+m)+.8f,deep+2*(gap+m)+.8f);Stamp(mask,new(0,midZ),12,2);
        void Planter(float x,float b,float z,float hgt){Plant(R()<.7f?Cypress:Pine,x,z,hgt);}
        Here0();
    }
    // Small arched bridge of white stone in the running frame, crossing along z.
    private void HumpBridge(float x,float z,float len,float w,float rise)
    {
        const int n=8;float D(float t)=>.04f+rise*(1-t*t);
        for(int i=0;i<n;i++)
        {
            float a=i/(float)n*2-1,b=(i+1f)/n*2-1;float za=z-a*len/2,zb=z-b*len/2;
            mesh.Face(new(x-w/2,D(a),za),new(x+w/2,D(a),za),new(x+w/2,D(b),zb),new(x-w/2,D(b),zb),WhiteStone,Paving);
            foreach(int q in new[]{-1,1}){float e=x+q*w/2;Vector3 p=new(e,-.05f,za),r=new(e,-.05f,zb),s=new(e,D(b)+.12f,zb),t=new(e,D(a)+.12f,za);if(q>0)mesh.Face(p,r,s,t,WhiteStone.Darkened(.06f),Masonry);else mesh.Face(r,p,t,s,WhiteStone.Darkened(.06f),Masonry);mesh.Beam(t,s,.045f,WhiteStone.Lightened(.05f));mesh.Face(r,p,t,s,WhiteStone.Darkened(.1f),Masonry);}
        }
    }

    // Gate of Heavenly Succession, the river before it and the walled square that runs south between the ministries.
    private void ImperialSquare()
    {
        float y=Measured(0,-20.8f);void At0()=>mesh.At(new(0,y,0),0);At0();
        mesh.Box(0,-.5f,3.4f,15.0f,.53f,4.2f,new("a8a094"),Paving);mesh.Box(0,-.5f,8.4f,3.4f,.53f,6.4f,new("a8a094"),Paving);mesh.Box(0,-.5f,-5.0f,6.4f,.53f,10.2f,new("a8a094"),Paving);
        PalaceGate(0,0,0,6.0f,1.55f,1.36f,5,4.6f,1.12f,true,1,Yellow);PalaceGate(0,0,-4.4f,4.2f,1.20f,1.10f,3,3.2f,.88f,true,1,Yellow);
        mesh.Box(0,-.4f,2.05f,15.0f,.44f,.72f,WhiteStone.Darkened(.18f),Masonry);mesh.Box(0,-.3f,2.05f,15.0f,.35f,.56f,new("4c6a5c"),Pool);for(int i=-3;i<=3;i++)HumpBridge(i*.98f,2.05f,1.35f,i==0?.60f:Abs(i)<3?.44f:.40f,.24f);
        foreach(int q in new[]{-1,1})foreach(float z in new[]{3.1f,-1.5f}){var p=new Vector3(q*2.7f,0,z);mesh.Lathe(p,WhiteStone,Masonry,8,new(.20f,0),new(.20f,.14f),new(.09f,.18f),new(.085f,1.42f),new(.15f,1.46f),new(.15f,1.52f),new(.05f,1.56f),new(.05f,1.70f),new(.01f,1.72f));mesh.Box(p.X,1.18f,p.Z,.46f,.08f,.05f,WhiteStone.Lightened(.04f),Masonry);}
        foreach(int q in new[]{-1,1}){Lion(q*1.75f,3.35f);Lion(q*1.45f,1.10f);}
        // Galleries of a thousand paces.
        foreach(int q in new[]{-1,1}){for(int k=0;k<5;k++){var s=new Shell(q*1.46f,6.05f+k*1.06f,.42f,1.04f);HallBody(s,.03f,.34f,2,PalaceRed,false);TileRoof(s,.37f,.20f,.10f,.02f,Yellow,1,.035f);}}
        var w0=PalaceRed;void W(float x0,float z0,float x1,float z1){At0();bool a=Abs(x1-x0)>Abs(z1-z0);float l=a?Abs(x1-x0):Abs(z1-z0);mesh.Box((x0+x1)/2,-.5f,(z0+z1)/2,a?l:.16f,1.16f,a?.16f:l,w0,RedWash);mesh.Box((x0+x1)/2,.66f,(z0+z1)/2,a?l:.32f,.08f,a?.32f:l,Yellow.Darkened(.08f));}
        foreach(int q in new[]{-1,1}){W(q*1.72f,5.5f,q*7.5f,5.5f);W(q*1.72f,5.5f,q*1.72f,11.6f);W(q*7.5f,4.8f,q*7.5f,5.5f);W(q*7.5f,.2f,q*7.5f,2.2f);W(q*1.72f,11.6f,q*1.05f,11.6f);W(q*3.0f,.2f,q*7.5f,.2f);}
        // Chang'an gates left and right, and the Gate of the Great Ming at the southern end.
        foreach(int q in new[]{-1,1}){mesh.At(new(q*7.5f,y,3.5f),q*PI/2);Triple(2.3f,.62f);}mesh.At(new(0,y,11.6f),0);Triple(2.2f,.66f);At0();
        void Triple(float w,float d){var o=new Shell(0,0,w,d);mesh.Box(0,-.6f,0,w,1.62f,d,PalaceRed,RedWash);mesh.Box(0,-.6f,0,w+.05f,.78f,d+.05f,WhiteStone.Darkened(.08f),Masonry);foreach(int side in new[]{0,1})for(int i=-1;i<=1;i++)Arch(o,side,i*w*.30f,-.04f,w*.17f,.66f,new("3a2018"),.03f,WhiteStone);Frieze(o,1.02f,.12f,6);TileRoof(o,1.14f,.46f,.20f,.10f,Yellow,1,.055f,BeamGreen.Darkened(.25f));}
        Claim(0,3.0f,0,15.4f,5.6f);Claim(0,8.6f,0,4.0f,6.6f);Claim(0,-4.4f,0,6.6f,9.6f);Stamp(mask,new(0,3),6,2);
        // Side halls of the approach to the Meridian Gate.
        foreach(int q in new[]{-1,1})for(int k=0;k<4;k++){var s=new Shell(q*2.85f,-1.75f-k*1.42f,.46f,1.34f);if(k==2)continue;HallBody(s,.03f,.36f,3,PalaceRed,false);TileRoof(s,.40f,.24f,.11f,.03f,Yellow,1,.04f);}
        // The altars of the ancestors on the left hand and of soil and grain on the right.
        ScarletCourt(5.9f,-4.2f,4.4f,7.0f,Yellow);foreach(var (z,w,d,two) in new[]{(-2.3f,2.0f,.62f,false),(-4.4f,3.0f,1.15f,true),(-6.6f,2.4f,.72f,false)}){At0();if(two)Dais(new(5.9f,z,3.3f,1.5f),.03f,3,.09f,.12f,true,.6f);Hall(new(5.9f,z,w,d),two?.30f:.05f,two?.50f:.40f,two?9:5,two?0:1,Yellow,two,.055f,null,true);}
        ScarletCourt(-5.9f,-4.2f,4.4f,7.0f,Yellow);At0();foreach(var (g,k) in new[]{(1.30f,0),(1.12f,1),(.94f,2)})mesh.Box(-5.9f,-.2f,-3.0f,2*g,.30f+.10f*k,2*g,WhiteStone,Masonry);float s0=.45f;foreach(var (u,v,c) in new[]{(1,0,"4d7a6a"),(0,1,"a5452f"),(-1,0,"d8d4c8"),(0,-1,"3a3632")}){var cc=new Color(c);Vector3 a=new(-5.9f,.42f+s0*.2f,-3.0f);var d=new Vector3(u,0,v);var p=new Vector3(-v,0,u);mesh.Face(a+(d-p)*.9f,a+(d+p)*.9f,a,a,cc);mesh.Face(a+(d+p)*.9f,a+(d-p)*.9f,a,a,cc);}mesh.Box(-5.9f,.40f,-3.0f,.70f,.12f,.70f,new("c9a24a"));
        Hall(new(-5.9f,-5.5f,2.4f,.72f),.05f,.42f,5,1,Yellow,false,.055f,null,true);Hall(new(-5.9f,-6.9f,2.4f,.72f),.05f,.42f,5,1,Yellow,false,.055f,null,true);
    }
    private void Lion(float x,float z)
    {
        mesh.Box(x,-.1f,z,.24f,.30f,.30f,WhiteStone,Masonry);mesh.Dome(new(x,.20f,z-.03f),.10f,.22f,WhiteStone.Lightened(.02f),Masonry,8,4);mesh.Dome(new(x,.38f,z+.04f),.085f,.11f,WhiteStone.Lightened(.04f),Masonry,8,4);mesh.Box(x,.18f,z+.10f,.13f,.09f,.08f,WhiteStone,Masonry);
    }
    private void ScarletCourt(float x,float z,float w,float d,Color coping,float h=.60f)
    {
        Claim(x,z,0,w+.4f,d+.4f);Vector2 a=new(x-w/2,z+d/2),b=new(x+w/2,z+d/2),c=new(x+w/2,z-d/2),e=new(x-w/2,z-d/2);
        ScarletWall(a,new(x-.55f,z+d/2),h,coping,.14f,false);ScarletWall(new(x+.55f,z+d/2),b,h,coping,.14f,false);ScarletWall(b,c,h,coping,.14f,false);ScarletWall(c,e,h,coping,.14f,false);ScarletWall(e,a,h,coping,.14f,false);
        mesh.At(Surface(x,z+d/2),0);var g=new Shell(0,0,1.15f,.42f);mesh.Box(0,-.6f,0,g.W,1.36f,g.D,PalaceRed,RedWash);Arch(g,0,0,-.04f,.40f,.60f,new("3a2018"),.02f,WhiteStone);TileRoof(g,.78f,.28f,.13f,.06f,coping,1,.045f);
    }

    // Hall of Prayer for the Harvest as it stood under the Ming: blue tiles above, yellow between, green below.
    private void TempleOfHeaven(float x,float z)
    {
        var at=Surface(x,z);mesh.At(at,0);
        void Terrace3(float r,float each,float cut,bool glazed){for(int k=0;k<3;k++){float g=r+(2-k)*cut,b=k*each;var stone=glazed?new Color("4f7a92"):WhiteStone;mesh.Lathe(new(0,b-(k==0?.7f:0),0),WhiteStone.Darkened(.06f),Masonry,40,new(g,0),new(g,each+(k==0?.7f:0)),new(g+.05f,each+(k==0?.7f:0)),new(g+.05f,each+.05f+(k==0?.7f:0)),new(.01f,each+.05f+(k==0?.7f:0)));int n=(int)(Tau*g/.34f);for(int i=0;i<n;i++){float a=Tau*i/n,b2=Tau*(i+1)/n;var p=new Vector3(g*Cos(a),b+each+.05f,g*Sin(a));if(Abs(Sin(a))>.97f||Abs(Cos(a))>.985f)continue;var q=new Vector3(g*Cos(b2),b+each+.05f,g*Sin(b2));mesh.Beam(p,p+Vector3.Up*.20f,.06f,stone.Lightened(.05f));mesh.Beam(p+Vector3.Up*.12f,q+Vector3.Up*.12f,.075f,stone);}}}
        Terrace3(2.75f,.24f,.52f,false);foreach(float yaw in new[]{0f,PI/2,PI,-PI/2}){mesh.At(at,yaw);Flight(0,2.75f,0,.77f,.72f,1.65f);}mesh.At(at,0);
        const float y=.77f;float[] radii=[1.72f,1.40f,1.08f];float h=0;
        mesh.Lathe(new(0,y,0),Lacquer,Plaster,24,new(1.62f,0),new(1.62f,.80f));for(int i=0;i<12;i++){float a=Tau*(i+.5f)/12;mesh.At(at,a);var s=new Shell(0,0,.80f,3.32f);Pane(s,0,0,y+.03f,.70f,.70f,.015f,1,Vermilion);mesh.At(at,a+Tau/24);mesh.Beam(new(0,y,1.70f),new(0,y+.80f,1.70f),.11f,Vermilion);}mesh.At(at,0);
        h=y+.80f;foreach(var (k,tile) in new[]{(0,Jade.Lightened(.05f)),(1,Yellow),(2,Azure)})
        {
            float r=radii[k];mesh.Lathe(new(0,h,0),k%2==0?BeamGreen:BeamBlue,0,24,new(r,0),new(r+.03f,.12f),new(r+.14f,.24f));for(int i=0;i<24;i++){float a=Tau*i/24;var p=new Vector3((r+.07f)*Cos(a),h+.10f,(r+.07f)*Sin(a));mesh.Box(p.X,p.Y,p.Z,.08f,.12f,.08f,i%2==0?new("cfa545"):BeamBlue.Lightened(.1f));}
            float e=r+.52f,rise=k==2?1.28f:.46f,inner=k==2?.05f:radii[k+1]-.02f;h+=.24f;
            var line=new List<Vector2>();for(int j=0;j<=6;j++){float t=j/6f;line.Add(new(Mathf.Lerp(e,inner,t),rise*(k==2?.55f*t+.45f*t*t:Sag(t))));}
            mesh.Lathe(new(0,h-.05f,0),BeamGreen.Darkened(.3f),0,36,new(r+.10f,.03f),new(e-.01f,.0f),new(e,.05f));mesh.Lathe(new(0,h,0),tile,TubeTile,36,[..line]);h+=rise;
            if(k<2){float n=radii[k+1];mesh.Lathe(new(0,h-.06f,0),Lacquer,Plaster,24,new(n,0),new(n,.22f));h+=.12f;}
        }
        mesh.Lathe(new(0,h-.08f,0),new("d2a03c"),Masonry,14,new(.20f,0),new(.12f,.10f),new(.20f,.20f),new(.24f,.34f),new(.18f,.50f),new(.07f,.60f),new(.06f,.70f),new(.004f,.82f));
    }
    // Vault of Heaven behind its round wall, and the Circular Mound with the blue rails it had before 1749.
    private void RoundAltar(float x,float z)
    {
        var o=Surface(x,z);mesh.At(o,0);for(int k=0;k<3;k++){float r=3.0f-k*.66f,b=k*.26f;mesh.Lathe(new(0,b-(k==0?.7f:0),0),new("7f9aa6"),Faience,40,new(r,0),new(r,.26f+(k==0?.7f:0)),new(.01f,.261f+(k==0?.7f:0)));int n=(int)(Tau*r/.32f);for(int i=0;i<n;i++){float a=Tau*i/n,c=Tau*(i+1)/n;if(Abs(Sin(a))>.965f||Abs(Cos(a))>.965f)continue;Vector3 p=new(r*Cos(a)*.985f,b+.26f,r*Sin(a)*.985f),q=new(r*Cos(c)*.985f,b+.26f,r*Sin(c)*.985f);mesh.Beam(p,p+Vector3.Up*.20f,.055f,Azure.Lightened(.10f));mesh.Beam(p+Vector3.Up*.11f,q+Vector3.Up*.11f,.075f,Azure.Lightened(.18f));}}
        foreach(float yaw in new[]{0f,PI/2,PI,-PI/2}){mesh.At(o,yaw);Flight(0,1.68f,0,.78f,.62f,1.75f);}
        Claim(x,z,0,9.4f,9.4f);ScarletCourt(x,z,8.8f,8.8f,Azure,.42f);
    }
    private void VaultOfHeaven(float x,float z)
    {
        var at=Surface(x,z);mesh.At(at,0);var grey=new Color("8d8b86");
        for(int i=0;i<36;i++){float a=Tau*i/36,b=Tau*(i+1)/36;if(i is >=26 and <=27)continue;Vector3 p=new(2.35f*Cos(a),0,-2.35f*Sin(a)),q=new(2.35f*Cos(b),0,-2.35f*Sin(b));mesh.Face(p+Vector3.Down*.5f,q+Vector3.Down*.5f,q+Vector3.Up*.62f,p+Vector3.Up*.62f,grey,Brick);mesh.Face(q*.95f+Vector3.Down*.5f,p*.95f+Vector3.Down*.5f,p*.95f+Vector3.Up*.62f,q*.95f+Vector3.Up*.62f,grey,Brick);mesh.Face(p*1.03f+Vector3.Up*.60f,q*1.03f+Vector3.Up*.60f,q*.92f+Vector3.Up*.72f,p*.92f+Vector3.Up*.72f,Azure,TubeTile);}
        mesh.Lathe(new(0,-.3f,0),WhiteStone,Masonry,24,new(1.05f,0),new(1.05f,.62f),new(.01f,.63f));mesh.Lathe(new(0,.32f,0),Lacquer,Plaster,20,new(.72f,0),new(.72f,.52f),new(.82f,.66f));for(int i=0;i<8;i++){mesh.At(at,Tau*(i+.5f)/8);Pane(new(0,0,.4f,1.44f),0,0,.34f,.38f,.44f,.01f,1,Vermilion);}mesh.At(at,0);
        mesh.Lathe(new(0,.96f,0),Azure,TubeTile,28,new(1.08f,0),new(.80f,.16f),new(.50f,.38f),new(.24f,.66f),new(.05f,.92f));mesh.Lathe(new(0,1.86f,0),new("d2a03c"),Masonry,10,new(.10f,0),new(.06f,.06f),new(.12f,.16f),new(.08f,.28f),new(.004f,.38f));
        Claim(x,z,0,5.0f,5.0f);
    }

    // Bottle-shaped stupa of the Yuan, whitewashed, with thirteen rings and a bronze parasol hung with bells.
    private void WhiteDagoba(float x,float z)
    {
        Claim(x,z,0,5.4f,5.4f);mesh.At(Surface(x,z),0);var white=new Color("e6e1d6");
        foreach(var (r,h0,h1) in new[]{(2.35f,-.7f,.34f),(1.95f,.34f,.80f),(1.70f,.80f,1.20f)}){mesh.Box(0,h0,0,2*r,h1-h0,2*r*.72f,white.Darkened(.05f),Plaster);mesh.Box(0,h0,0,2*r*.72f,h1-h0,2*r,white.Darkened(.03f),Plaster);foreach(var (w,d) in new[]{(2*r,2*r*.72f),(2*r*.72f,2*r)})Course(new(0,0,w,d),h1-.07f,.06f,.05f,white,Plaster);}
        mesh.Lathe(new(0,1.18f,0),white,Plaster,36,new(1.46f,0),new(1.62f,.10f),new(1.50f,.24f),new(1.40f,.26f),new(1.58f,1.10f),new(1.60f,1.40f),new(1.48f,1.72f),new(1.14f,1.98f),new(.72f,2.10f),new(.01f,2.12f));
        mesh.Box(0,3.28f,0,1.02f,.34f,1.02f,white,Plaster);var rings=new List<Vector2>();for(int i=0;i<13;i++){float r=.50f-i*.024f;rings.Add(new(r,i*.115f));rings.Add(new(r,i*.115f+.075f));rings.Add(new(r-.055f,i*.115f+.085f));}mesh.Lathe(new(0,3.62f,0),white.Darkened(.04f),Plaster,20,[..rings]);
        mesh.Lathe(new(0,5.12f,0),new("6f6a4c"),Lead,24,new(.20f,.02f),new(.72f,0),new(.74f,.07f),new(.30f,.20f),new(.10f,.26f));for(int i=0;i<18;i++){float a=Tau*i/18;mesh.Box(.72f*Cos(a),4.94f,.72f*Sin(a),.045f,.18f,.045f,new("7d774f"));}
        mesh.Lathe(new(0,5.36f,0),new("c9a040"),Masonry,12,new(.10f,0),new(.18f,.10f),new(.14f,.30f),new(.05f,.40f),new(.10f,.50f),new(.004f,.66f));
    }
    // Eight-sided brick tower of the Liao with thirteen close rows of eaves.
    private void TianningPagoda(float x,float z)
    {
        Claim(x,z,0,3.6f,3.6f);var at=Surface(x,z);mesh.At(at,PI/8);var brick=new Color("a89c86");
        mesh.Lathe(new(0,-.7f,0),brick.Darkened(.06f),Brick,8,new(1.62f,0),new(1.62f,1.0f),new(1.46f,1.02f),new(1.46f,1.40f),new(1.60f,1.46f),new(1.60f,1.62f),new(1.24f,1.66f));mesh.Lathe(new(0,.95f,0),brick,Brick,8,new(1.20f,0),new(1.18f,1.05f));
        for(int k=0;k<8;k++){var s=Eighth(at,0,1.19f,k);if(k%2==0)Arch(s,0,0,1.02f,.36f,.72f,new("4b3f34"),.02f,brick.Lightened(.10f));else{Pane(s,0,0,1.20f,.42f,.40f,.014f,1,brick.Darkened(.2f));foreach(int q in new[]{-1,1})Panel(s,0,q*.32f,1.02f,.10f,.66f,.03f,brick.Lightened(.08f),Brick);}}
        mesh.At(at,PI/8);float h=2.0f;for(int i=0;i<13;i++){float r=1.24f-.030f*i-.0016f*i*i,g=.235f-.004f*i;mesh.Lathe(new(0,h,0),i%2==0?brick:brick.Darkened(.04f),Brick,8,new(r*.86f,0),new(r*.90f,g*.36f),new(r+.12f,g*.52f));mesh.Lathe(new(0,h+g*.52f,0),Pick(ClayGrey,.05f),TubeTile,8,new(r+.15f,0),new(r*.84f,g*.48f));h+=g;}
        mesh.Lathe(new(0,h-.04f,0),brick.Lightened(.05f),Brick,8,new(.74f,0),new(.40f,.26f),new(.22f,.34f),new(.34f,.48f),new(.30f,.66f),new(.10f,.76f),new(.13f,.88f),new(.004f,1.10f));
    }
    // The tower whose drums beat the watches, and the tower of the great bell behind it.
    private void DrumTower(float x,float z)
    {
        Claim(x,z,0,4.4f,3.2f);mesh.At(Surface(x,z),0);var o=new Shell(0,0,3.7f,2.4f);mesh.Box(0,-.8f,0,o.W,2.1f,o.D,PalaceRed.Lerp(new("8a8680"),.35f),Plaster);mesh.Box(0,-.8f,0,o.W+.08f,1.0f,o.D+.08f,MingRampart,Brick);
        foreach(int side in new[]{0,1})for(int i=-1;i<=1;i++)Arch(o,side,i*.98f,-.04f,.46f,.80f,new("3a2018"),.03f,WhiteStone);foreach(int side in new[]{2,3})Arch(o,side,0,-.04f,.46f,.80f,new("3a2018"),.03f,WhiteStone);
        mesh.Box(0,1.3f,0,o.W,.012f,o.D,new("a39c90"),Paving);for(int side=0;side<4;side++){bool a=side<2;var p=On(o,side,0,1.3f,-.04f);mesh.Box(p.X,p.Y,p.Z,a?o.W:.06f,.14f,a?.06f:o.D,WhiteStone,Masonry);}
        Towered(new(0,0,3.05f,1.62f),1.31f,false,Charcoal.Lightened(.12f).Lerp(Jade,.25f));
    }
    private void BellTower(float x,float z)
    {
        Claim(x,z,0,3.2f,3.2f);mesh.At(Surface(x,z),0);var o=new Shell(0,0,2.6f,2.6f);mesh.Box(0,-.8f,0,2.6f,2.5f,2.6f,MingRampart,Brick);foreach(int side in new[]{0,1,2,3})Arch(o,side,0,-.04f,.56f,1.05f,new("33231a"),.03f,WhiteStone);mesh.Box(0,1.7f,0,2.6f,.012f,2.6f,new("a39c90"),Paving);
        foreach(int q in new[]{0,1}){mesh.At(Surface(x,z),q*PI/2);foreach(int e in new[]{0,1}){mesh.At(Surface(x,z),q*PI/2+e*PI);Parapet(2.6f,1.7f,1.25f,MingRampart);}}mesh.At(Surface(x,z),0);
        var s=new Shell(0,0,1.62f,1.62f);mesh.Box(0,1.71f,0,1.62f,1.15f,1.62f,MingRampart.Lightened(.10f),Brick);foreach(int side in new[]{0,1,2,3}){Arch(s,side,0,1.74f,.62f,.90f,new("35241b"),.03f,WhiteStone);foreach(int k in new[]{-1,1})Pane(s,side,k*.56f,2.0f,.24f,.36f,.014f,1,WhiteStone);}
        Frieze(s,2.86f,.14f,6);var tile=new Color("3a4440").Lerp(Jade,.35f);Slopes(s,new(1.07f,1.07f),new(.70f,.70f),3.0f,.22f,.11f,tile,2,.05f);mesh.Box(0,3.16f,0,1.40f,.18f,1.40f,Lacquer);Frieze(new(0,0,1.40f,1.40f),3.32f,.12f,6);TileRoof(new(0,0,1.40f,1.40f),3.44f,.74f,.26f,.13f,tile,1,.055f);
    }
    // Platform on the east wall with the bronze instruments of Guo Shoujing's tradition.
    private void Observatory(float x,float z)
    {
        Claim(x,z,0,3.0f,3.0f);mesh.At(Surface(x,z),0);mesh.Box(0,-.8f,0,2.5f,3.2f,2.5f,MingRampart.Lightened(.04f),Brick);mesh.Box(0,2.4f,0,2.5f,.012f,2.5f,new("a39c90"),Paving);for(int q=0;q<4;q++){mesh.At(Surface(x,z),q*PI/2);Parapet(2.5f,2.4f,1.2f,MingRampart.Lightened(.04f));}
        mesh.At(Surface(x,z),0);var bronze=new Color("6d7a5c");foreach(var (u,v,r) in new[]{(-.55f,.35f,.42f),(.55f,-.30f,.36f)}){mesh.Box(u,2.4f,v,.60f,.10f,.60f,WhiteStone,Masonry);foreach(int q in new[]{-1,1})mesh.Beam(new(u+q*.26f,2.5f,v),new(u+q*.20f,2.5f+r,v),.05f,bronze);for(int k=0;k<3;k++)for(int i=0;i<16;i++){float a=Tau*i/16,b=Tau*(i+1)/16;Vector3 P(float t)=>new Vector3(u,2.56f+r,v)+(k==0?new Vector3(Cos(t),Sin(t),0):k==1?new Vector3(0,Sin(t),Cos(t)):new Vector3(Cos(t),.42f*Sin(t),Sin(t)*.9f))*r*(1-.06f*k);mesh.Beam(P(a),P(b),.035f,bronze.Lightened(k*.05f));}}
        mesh.Dome(new(.55f,2.45f,.55f),.24f,.24f,bronze,Lead,14,6);mesh.Dome(new(-.6f,2.45f,-.6f),.20f,.26f,bronze.Darkened(.1f),Lead,14,6);
    }
    // Temple compound: gate, halls one behind the other, side halls and old trees inside a red wall.
    private void Shrine(float x,float z,float w,float d,int halls,Color tile,bool scarlet=true,float yaw=0)
    {
        if(!Fits(x,z,0,w,d,.2f)){if(Settle(x,z,0,w,d)is not Vector2 p||p.DistanceTo(new(x,z))>6)return;x=p.X;z=p.Y;}
        ScarletCourt(x,z,w,d,scarlet?tile:Pick(ClayGrey,.05f));mesh.At(Surface(x,z),0);
        for(int k=0;k<halls;k++)
        {
            float v=Mathf.Lerp(d/2-d*.34f,-d/2+.70f,halls==1?.6f:k/(halls-1f));bool main=k==halls/2;var s=new Shell(0,v,w*(main?.56f:.44f),main?.94f:.66f);
            Dais(new(0,v,s.W+.3f,s.D+.34f),.02f,1,main?.18f:.10f,0,main,w*.14f);Hall(s,main?.21f:.13f,main?.50f:.42f,main?7:5,1,tile,main&&w>5,.055f,scarlet?PalaceRed:Pick(GreyBrick,.04f));
            foreach(int q in new[]{-1,1}){var o=new Shell(q*(w/2-.42f),v+.62f,.50f,Min(1.3f,d*.20f));HallBody(o,.02f,.42f,1,PalaceRed.Lerp(new("8d8b86"),.4f));Lattices(o,q>0?3:2,.04f,.38f,3,Vermilion,false);Pitched(o,.44f,.28f,.10f,scarlet?tile:Pick(ClayGrey,.05f),PalaceRed,true);}
        }
        // Censer before the great hall.
        mesh.Lathe(new(0,.02f,d*.10f),new("5a5648"),Lead,10,new(.13f,0),new(.09f,.08f),new(.15f,.16f),new(.15f,.24f),new(.08f,.28f),new(.05f,.34f),new(.12f,.38f),new(.02f,.48f));
        foreach(int q in new[]{-1,1})for(int k=0;k<3;k++){var p=mesh.World(new(q*w*R(.18f,.30f),0,d*(.34f-.30f*k)));Plant(R()<.55f?Cypress:R()<.6f?Pine:Elm,p.X,p.Z,R(1.3f,2.2f));}
    }
    // Flat-bottomed boat of the tribute fleet with square ends, a mat cabin and a battened sail on a mast that folds down.
    private void GrainBoat(float x,float z,float yaw,bool sail,float k=1)
    {
        mesh.At(new(x,.02f,z),yaw);var hull=Pick([new("6d5138"),new("7c5f42"),new("5d4632")],.05f);const int n=6;
        Vector3 P(int i,float side,float y){float t=i/(float)n*2-1,b=.34f*(1-.18f*t*t);return new Vector3(t*1.55f,y+(y>0?.22f*Pow(Abs(t),2.6f):.06f*t*t),side*b)*k;}
        for(int i=0;i<n;i++){foreach(int q in new[]{-1,1}){Vector3 a=P(i,q*.88f,-.2f),b=P(i+1,q*.88f,-.2f),c=P(i+1,q,.24f),e=P(i,q,.24f);if(q>0)mesh.Face(a,b,c,e,hull);else mesh.Face(b,a,e,c,hull);mesh.Beam(e,c,.05f*k,hull.Lightened(.16f));}mesh.Face(P(i,.9f,.10f),P(i+1,.9f,.10f),P(i+1,-.9f,.10f),P(i,-.9f,.10f),hull.Lightened(.12f));}
        foreach(int e in new[]{0,n}){Vector3 a=P(e,1,-.2f),b=P(e,-1,-.2f),c=P(e,-1,.24f),d=P(e,1,.24f);if(e==n)mesh.Face(a,b,c,d,hull.Darkened(.1f));else mesh.Face(b,a,d,c,hull.Darkened(.1f));}
        var mat=new Color("a8905c").Darkened(R(0,.12f));void Tilt(float u0,float u1){for(int i=0;i<6;i++){float a=PI*i/6,b=PI*(i+1)/6;Vector3 Q(float t,float u)=>new Vector3(u,.20f+.32f*Sin(t),.29f*Cos(t))*k;mesh.Face(Q(a,u0),Q(a,u1),Q(b,u1),Q(b,u0),mat,Thatch);mesh.Face(Q(b,u0),Q(b,u1),Q(a,u1),Q(a,u0),mat.Darkened(.2f),Thatch);}}
        Tilt(-1.15f,-.35f);if(!sail)Tilt(-.25f,.75f);else
        {
            mesh.Beam(new Vector3(.25f,.1f,0)*k,new Vector3(.25f,2.1f,0)*k,.05f*k,Wood);var cloth=new Color("b08a5a").Darkened(R(0,.1f));
            for(int i=0;i<6;i++){float a=.42f+i*.25f,b=a+.25f;Vector3 S(float u,float y)=>new Vector3(.25f+u*(.62f-.03f*(y-.4f)*5),y,.05f+.16f*Abs(u)*Sin(1.2f+y))*k;mesh.Face(S(-.34f,a),S(.90f,a),S(.90f,b),S(-.34f,b),cloth.Darkened(i%2*.06f),Cloth);mesh.Face(S(.90f,a),S(-.34f,a),S(-.34f,b),S(.90f,b),cloth.Darkened(.1f),Cloth);mesh.Beam(S(-.36f,a),S(.93f,a),.022f*k,Wood);}
        }
        for(int i=0;i<4;i++)mesh.Dome(new Vector3(R(.85f,1.25f),.14f,R(-.15f,.15f))*k,.12f*k,.13f*k,new("d6c9a8"),Cloth,7,2);Stand(mesh.World(new Vector3(1.32f,.26f,0)*k),yaw+PI/2);
    }

    // What the governor raises here: a market court, a storeyed library, and walls after the pattern of the capital.
    private void MingMarket()
    {
        const float w=6.9f,d=5.4f;var tile=Pick(ClayGrey,.05f);var brick=Pick(GreyBrick,.04f);
        // Two-storey hall of the guilds at the back, shops with open fronts on the other three sides.
        var hall=new Shell(0,-d/2+.85f,4.4f,1.5f);Dais(new(0,hall.Z,4.9f,1.9f),.02f,1,.16f,0,true,1.4f);HallBody(hall,.18f,.62f,7,Lacquer.Lightened(.05f),true);Frieze(hall,.80f,.13f,12);
        var up=new Shell(0,hall.Z,3.9f,1.15f);Slopes(hall,new(hall.W/2+.26f,hall.D/2+.26f),new(up.W/2,up.D/2),.93f,.24f,.10f,tile,2,.05f,BeamGreen.Darkened(.25f));HallBody(up,1.17f,.52f,7,Lacquer.Lightened(.05f),true,BeamGreen);Frieze(up,1.69f,.12f,12);TileRoof(up,1.81f,.72f,.26f,.13f,tile,1,.06f,BeamGreen.Darkened(.25f));
        foreach(int q in new[]{-1,1})
        {
            var side=new Shell(q*(w/2-.55f),.35f,1.0f,d-1.7f);mesh.Box(side.X,-.1f,side.Z,side.W,.86f,side.D,brick,Brick);Lattices(side,q>0?3:2,.04f,.66f,7,Vermilion,true);Pitched(side,.76f,.44f,.12f,tile.Darkened(R(0,.05f)),brick.Lightened(.03f),true);
            var front=new Shell(q*(w/4+.40f),d/2-.50f,w/2-1.0f,.95f);mesh.Box(front.X,-.1f,front.Z,front.W,.90f,front.D,brick,Brick);Lattices(front,0,.04f,.70f,5,Vermilion,true);Pitched(front,.80f,.44f,.12f,tile.Darkened(R(0,.05f)),brick.Lightened(.03f));
            for(int i=0;i<4;i++){mesh.Lathe(new(front.X+(i-1.5f)*.55f,.52f,front.Z+.66f),new("b02a22"),Cloth,8,new(.02f,0),new(.075f,.05f),new(.075f,.11f),new(.02f,.16f));Pennon(.92f,.55f,Pick([new("b8493a"),new("d9b25c"),new("3f5f7a")]));}
        }
        // Lintel over the entry and the goods laid out in the court.
        var keep=mesh.Frame;mesh.Frame=keep*new Transform3D(Basis.Identity,new(0,0,d/2-.35f));foreach(float p in new[]{-.55f,.55f}){mesh.Beam(new(p,0,0),new(p,1.36f,0),.11f,Vermilion);mesh.Box(p,-.05f,0,.15f,.32f,.42f,WhiteStone,Masonry);}mesh.Box(0,1.02f,0,1.3f,.12f,.10f,BeamGreen);mesh.Box(0,1.14f,0,1.24f,.18f,.06f,BeamBlue);Panel(new(0,0,.6f,.08f),0,0,1.16f,.52f,.14f,.01f,new("d8b45a"));TileRoof(new(0,0,1.3f,.14f),1.36f,.28f,.16f,.07f,Jade,1,.045f,BeamGreen.Darkened(.2f));mesh.Frame=keep;
        for(int i=0;i<10;i++){float x=R(-1.9f,1.9f),z=R(-.6f,1.4f);if(Abs(x)<.35f)continue;mesh.Box(x,.02f,z,R(.30f,.55f),R(.10f,.24f),R(.24f,.36f),Pick([new("8a6a42"),new("a98a58"),new("6f5236")],.05f));if(R()<.7f)mesh.Box(x,.20f,z,.30f,.07f,.22f,Pick([new("9c3a34"),new("3f5f7a"),new("c9a24a"),new("5f7a4a"),new("d8d0bd")],.05f),Cloth);}
    }
    private void MingLibrary(Shell hall)
    {
        // Black tiles stand for water, which keeps fire away from books.
        var black=new Color("33393c");var wall=new Color("8a8f90");var under=BeamGreen.Darkened(.25f);var ground=new Shell(0,hall.Z,4.6f,2.6f);float h=.72f;
        Dais(new(0,hall.Z,5.3f,3.5f),-.02f,2,.12f,.14f,true,1.6f);float y=.22f;HallBody(ground,y,h,7,Lacquer.Lightened(.05f),true,BeamGreen.Lightened(.06f));Frieze(ground,y+h,.15f,14);
        var second=new Shell(0,hall.Z,4.0f,2.05f);Slopes(ground,new(ground.W/2+.34f,ground.D/2+.34f),new(second.W/2,second.D/2),y+h+.15f,.34f,.14f,black,2,.06f,under);float y2=y+h+.47f;
        mesh.Box(0,y2,hall.Z,second.W+.10f,.06f,second.D+.10f,BeamGreen);foreach(int side in new[]{0,1,2,3}){float len=side<2?second.W:second.D;for(int k=1;k<3;k++)mesh.Beam(On(second,side,-len/2,y2+.06f+.08f*k,.03f),On(second,side,len/2,y2+.06f+.08f*k,.03f),.03f,Vermilion);}
        HallBody(second,y2+.06f,h*.92f,7,wall,true,BeamGreen.Lightened(.06f));Frieze(second,y2+.06f+h*.92f,.15f,14);TileRoof(second,y2+.21f+h*.92f,1.10f,.36f,.18f,black,1,.075f,under);
        // Kiosks for the tablets on either hand and a pool with a rail in front.
        foreach(int q in new[]{-1,1}){var s=new Shell(q*3.05f,.95f,.95f,.95f);mesh.Box(s.X,-.4f,s.Z,1.25f,.44f,1.25f,WhiteStone,Masonry);HallBody(s,.04f,.52f,3,Lacquer,true);Frieze(s,.56f,.11f,5);TileRoof(s,.67f,.62f,.20f,.11f,black,2,.05f,under);}
        mesh.Box(0,-.40f,2.05f,3.1f,.12f,1.0f,WhiteStone.Darkened(.06f),Masonry);mesh.Box(0,-.40f,2.05f,2.86f,.14f,.76f,new("2f5a55"),Pool);
        foreach(int q in new[]{-1,1}){mesh.Box(0,-.30f,2.05f+q*.47f,3.1f,.20f,.05f,WhiteStone,Masonry);mesh.Box(q*1.53f,-.30f,2.05f,.05f,.20f,1.0f,WhiteStone,Masonry);}
    }
    private void MingBastion(float t,float low,float g,float tall,bool done)
    {
        var tone=MingRampart.Lightened(.04f);const float w=1.9f;mesh.Box(t,low,0,w+.24f,g+.4f-low,w+.24f,tone.Darkened(.08f),Brick);mesh.Box(t,low,0,w,g+tall+.12f-low,w,tone,Brick);if(!done)return;
        float y=g+tall+.12f;mesh.Box(t,y,0,w-.04f,.012f,w-.04f,new("a39c90"),Paving);var keep=mesh.Frame;for(int k=0;k<4;k++){mesh.Frame=keep*new Transform3D(new Basis(Vector3.Up,k*PI/2),new(t,0,0));Parapet(w,y,w/2-.05f,tone);}mesh.Frame=keep;
        var s=new Shell(t,0,1.15f,1.15f);mesh.Box(t,y,0,s.W,.62f,s.D,tone.Lightened(.04f),Brick);for(int side=0;side<4;side++)foreach(int q in new[]{-1,0,1})Panel(s,side,q*.32f,y+.26f,.12f,.17f,.012f,new("2a2420"));Frieze(s,y+.62f,.10f,5);TileRoof(s,y+.72f,.60f,.22f,.12f,Charcoal.Lightened(.10f),1,.05f,BeamGreen.Darkened(.25f));
    }
    private void MingPassage(float t,float low,float g,float tall)
    {
        var tone=MingRampart.Lightened(.03f);const float w=3.6f,d=1.9f;float up=g+tall+.16f;var o=new Shell(t,0,w,d);mesh.Box(t,low,0,w,up-low,d,tone,Brick);mesh.Box(t,low,0,w+.12f,g+.30f-low,d+.12f,tone.Darkened(.08f),Masonry);
        foreach(int side in new[]{0,1}){Arch(o,side,0,g,1.0f,1.34f,new("33231a"),.03f,WhiteStone);Panel(o,side,0,g+1.52f,.70f,.24f,.03f,new("d8b45a"));}
        mesh.Box(t,up,0,w-.02f,.012f,d-.02f,new("a39c90"),Paving);var keep=mesh.Frame;foreach(int q in new[]{0,1}){mesh.Frame=keep*new Transform3D(new Basis(Vector3.Up,q*PI),new(t,0,0));Parapet(w,up,d/2-.05f,tone);}mesh.Frame=keep;Towered(new(t,0,w*.76f,d*.56f),up,false,Charcoal.Lightened(.10f));
    }
    // Roofed resting place half way along the raised road, open to the carts that pass under it.
    private void MingShelter(float y)
    {
        const float w=3.4f,d=1.9f;var s=new Shell(0,0,w,d);var tile=Charcoal.Lightened(.10f);var under=BeamGreen.Darkened(.25f);const float h=1.02f;
        for(int i=0;i<4;i++)foreach(int q in new[]{-1,1}){float x=(i/3f-.5f)*(w-.16f);mesh.Box(x,y,q*(d/2-.10f),.20f,.12f,.20f,WhiteStone,Masonry);mesh.Beam(new(x,y+.10f,q*(d/2-.10f)),new(x,y+h,q*(d/2-.10f)),.12f,Vermilion);if(i<3)foreach(float k in new[]{.22f,.34f})mesh.Beam(new(x,y+k,q*(d/2-.10f)),new(x+(w-.16f)/3,y+k,q*(d/2-.10f)),.035f,Vermilion);}
        Frieze(s,y+h,.15f,10);var up=new Shell(0,0,w-.9f,d-.62f);Slopes(s,new(w/2+.28f,d/2+.28f),new(up.W/2,up.D/2),y+h+.15f,.36f,.13f,tile,2,.055f,under);
        mesh.Box(0,y+h+.46f,0,up.W,.24f,up.D,Lacquer);Frieze(up,y+h+.62f,.12f,8);TileRoof(up,y+h+.74f,.62f,.26f,.14f,tile,1,.06f,under);
    }
}
