using Godot;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// Houses of the capital and of Rumelia: a walled ground floor and light timber storeys that lean out over the street on brackets.
internal sealed partial class Port
{
    private static readonly Color[] Boards=[new("8f7a63"),new("7d6a55"),new("9b866c"),new("a48e72"),new("86705a"),new("6f5f4e")];
    private static readonly Color[] Washed=[new("e4dbc8"),new("dccfb5"),new("d8b98c"),new("cfa06e"),new("a85c45"),new("994f3d"),new("c98f6a"),new("e9e2d3"),new("bfae90"),new("8f9a98")];

    private void TimberHome(int form,float w,float d,float rich)
    {
        bool boards=form is 1 or 4||R()<.30f;var wall=boards?Pick(Boards):Pick(Washed);int layer=boards?0:Plaster;
        var roof=Pick(ClayRoof,.14f);var frame=boards?wall.Darkened(.28f):Wood;var lattice=Pick(Shutter);bool screens=R()<.6f;
        float low=R(.62f,.78f),each=R(.66f,.78f);
        void Boarding(Shell s,float y0,float y1)
        {
            if(!boards)return;
            for(float y=y0+.13f;y<y1-.04f;y+=.15f)for(int side=0;side<4;side++)Panel(s,side,0,y,side<2?s.W:s.D,.022f,.006f,wall.Darkened(.22f));
        }
        void Foot(float x,float z,float a,float b,float h)
        {
            var s=new Shell(x,z,a,b);mesh.Box(x,-1.3f,z,a,1.3f+h,b,R()<.55f?Pick(StoneTone):wall.Darkened(.08f),R()<.7f?Rubble:Plaster);
            Window(s,0,a*.32f,h*.46f,.12f,.16f,Stone);Row(s,2,1,h*.46f,.12f,.16f,Stone,null,.3f);Row(s,3,1,h*.46f,.12f,.16f,Stone,null,.3f);
        }
        void Storey(Shell s,float y,float h,int n)
        {
            mesh.Box(s.X,y,s.Z,s.W,h,s.D,wall,layer);Boarding(s,y,y+h);
            mesh.Box(s.X,y-.05f,s.Z,s.W+.04f,.07f,s.D+.04f,frame);
            foreach(int side in new[]{0,1,2,3})foreach(int q in new[]{-1,1})Panel(s,side,q*((side<2?s.W:s.D)/2-.025f),y,.05f,h,.014f,frame);
            Row(s,0,n,y+h*.24f,.15f,h*.48f,frame,null,.02f);
            // Lattices keep the lower half of the street windows private.
            if(screens)for(int i=0;i<n;i++)Panel(s,0,((i+.5f)/n-.5f)*s.W*.92f,y+h*.24f,.15f,h*.24f,.034f,frame.Lightened(.16f));Row(s,1,Math.Max(1,n-1),y+h*.24f,.15f,h*.46f,frame,null,.2f);
            Row(s,2,Math.Max(1,(int)(s.D/.45f)),y+h*.24f,.15f,h*.46f,frame,null,.2f);Row(s,3,Math.Max(1,(int)(s.D/.45f)),y+h*.24f,.15f,h*.46f,frame,null,.2f);
        }
        // Curved brackets under whatever leans out.
        void Struts(float x0,float x1,float wallZ,float edgeZ,float y){int n=Math.Max(2,(int)((x1-x0)/.42f));for(int i=0;i<=n;i++){float u=Mathf.Lerp(x0+.05f,x1-.05f,i/(float)n);mesh.Beam(new(u,y-.30f,wallZ),new(u,y-.03f,edgeZ-.03f),.05f,frame);}}
        void Door(float u,float z,float h)=>Pane(new(0,0,w,2*z),0,u,-.05f,.30f,h*.82f,.02f,2,lattice);
        int n0=Math.Max(2,(int)(w/.40f));
        switch(form)
        {
            case 0: // One jettied storey under a broad hipped roof.
            {
                float jut=R(.14f,.26f);Foot(0,-.03f,w-.12f,d-.14f,low);var s=new Shell(0,jut/2,w,d-.05f+jut);
                Storey(s,low,each,n0);Struts(-w/2,w/2,d/2-.10f,s.Z+s.D/2,low);Door(-w*.2f,d/2-.10f,low);
                HipRoof(s,low+each,R(.34f,.44f),R(.20f,.30f),roof);Chimney(R(-.3f,.3f)*w,low+each+.24f,-d*.2f,Limewash[0]);break;
            }
            case 1:case 2: // Two storeys with a bay thrust out in the middle.
            {
                Foot(0,-.03f,w-.10f,d-.12f,low);var s=new Shell(0,0,w,d);float top=low+each*2-.05f;
                Storey(s,low,each,n0);Storey(new(0,.04f,w+.05f,d+.10f),low+each,each-.05f,n0);
                float bw=w*R(.40f,.54f),jut=R(.26f,.38f),z=d/2+jut/2;var bay=new Shell(0,z,bw,jut+.1f);
                Storey(bay,low,each,2);Storey(bay with{W=bw+.03f},low+each,each-.05f,2);Struts(-bw/2,bw/2,d/2-.06f,d/2+jut,low);Door(w*.05f,d/2-.09f,low);
                HipRoof(new(0,.04f,w+.05f,d+.10f),top,R(.34f,.42f),R(.18f,.26f),roof);GableRoof(new(0,z-.10f,bw+.03f,jut+.5f),top+.01f,.42f,.12f,roof,wall,layer,true);
                Chimney(-.32f*w,top+.22f,-d*.22f,Limewash[1]);break;
            }
            case 3: // A corner house: one wing reaches forward over the lane.
            {
                Foot(0,-.05f,w-.10f,d-.12f,low);var s=new Shell(0,-.02f,w,d);float side=R()<.5f?-1:1,ww=w*.48f,jut=R(.28f,.42f);
                Storey(s,low,each,n0);var wing=new Shell(side*(w-ww)/2,d/2+jut/2-.05f,ww,jut+.1f);Storey(wing,low,each,2);Struts(wing.X-ww/2,wing.X+ww/2,d/2-.06f,d/2+jut-.02f,low);Door(-side*w*.24f,d/2-.11f,low);
                HipRoof(s,low+each,.40f,.20f,roof);GableRoof(wing with{Z=wing.Z-.2f,D=wing.D+.5f},low+each+.01f,.44f,.14f,roof,wall,layer,true);
                Chimney(-side*w*.3f,low+each+.24f,-d*.2f,Limewash[2]);break;
            }
            case 4: // Low wooden house with a yard gate.
            {
                float h=R(.80f,.95f);var s=new Shell(0,0,w,d);mesh.Box(0,-1.2f,0,w+.03f,1.38f,d+.03f,Pick(StoneTone),Rubble);mesh.Box(0,.1f,0,w,h-.1f,d,wall);Boarding(s,.1f,h);
                Row(s,0,n0,.34f,.15f,.30f,frame,null,.2f);Row(s,1,2,.34f,.14f,.26f,frame,null,.3f);Row(s,2,2,.34f,.14f,.26f,frame,null,.3f);Row(s,3,2,.34f,.14f,.26f,frame,null,.3f);Door(-w*.12f,d/2,.70f);
                if(R()<.5f)HipRoof(s,h,.42f,.18f,roof);else GableRoof(s,h,.46f,.16f,roof,wall,0);Chimney(.3f*w,h+.18f,-d*.15f,Limewash[1],.34f);break;
            }
            case 5: // Mansion: two storeys, a gallery of posts and a projecting hall under a roof of its own.
            {
                float up=low+each,top=up+each;Foot(0,-.03f,w-.08f,d-.10f,low);var s=new Shell(0,0,w,d);Storey(s,low,each,n0+1);Storey(new(0,.05f,w+.08f,d+.14f),up,each,n0+1);
                float bw=w*.42f,jut=.42f;var bay=new Shell(0,d/2+jut/2,bw,jut+.1f);Storey(bay,up,each+.10f,3);Struts(-bw/2,bw/2,d/2+.02f,d/2+jut,up);
                HipRoof(new(0,.05f,w+.08f,d+.14f),top,.40f,.30f,roof);HipRoof(new(0,d/2+jut/2-.16f,bw,jut+.4f),top+.11f,.55f,.18f,roof);
                foreach(int q in new[]{-1,1}){Posts(q*w*.36f,d/2+.02f,w*.18f,2,0,low,.06f,frame,false);Chimney(q*.33f*w,top+.24f,-d*.2f,Limewash[0]);}
                Arch(new(0,0,w,d),0,0,-.05f,.44f,low*.92f,new("3b2a1e"),.03f,Marble);break;
            }
            case 6: // Merchant's house of cut stone and brick, proof against fire.
            {
                var stone=Pick(StoneTone);var s=new Shell(0,0,w,d);float h=low+each;mesh.Box(0,-1.3f,0,w,1.3f+h,d,stone,Rubble);
                for(float y=.2f;y<h-.1f;y+=.40f)for(int k=0;k<4;k++)Panel(s,k,0,y,k<2?w:d,.09f,.010f,new("a0674c"),Brick);
                Quoins(s,-.1f,h,Ashlar);Course(s,h-.05f,.07f,.08f,new("a0674c"),Brick);Row(s,0,n0,low+.16f,.16f,.36f,Marble,lattice,.05f);Row(s,2,2,low+.16f,.15f,.34f,Marble,null,.2f);Row(s,3,2,low+.16f,.15f,.34f,Marble,null,.2f);Row(s,1,2,low+.16f,.15f,.34f,Marble,null,.3f);
                Arch(s,0,-w*.15f,-.05f,.38f,.66f,new("3f2e20"),.03f,Ashlar);HipRoof(s,h,.36f,.10f,roof);Chimney(.3f*w,h+.2f,-.1f*d,stone);break;
            }
            default: // Shops below, a workshop above.
            {
                var s=new Shell(0,0,w,d);mesh.Box(0,-1.3f,0,w-.06f,1.3f+low,d-.10f,Pick(StoneTone),Rubble);int k=Math.Max(2,(int)(w/.62f));
                for(int i=0;i<k;i++)Panel(new(0,0,w-.06f,d-.10f),0,((i+.5f)/k-.5f)*(w-.1f),-.05f,w/k*.76f,low*.72f,.02f,new Color("2b2119").Lightened(R(0,.05f)));
                LeanTo(0,d/2+.22f,w+.04f,.52f,low*.78f,low*.98f,R()<.5f?roof:new Color("7d6a4c"),R()<.5f?Tile:0);
                for(int i=0;i<k;i++)mesh.Box(((i+.5f)/k-.5f)*w,.02f,d/2+.10f,w/k*.66f,.20f,.24f,Pick([new("9c7a4a"),new("a3603f"),new("7d8a4a"),new("c0a468")]),0);
                Storey(new(0,.02f,w,d),low,each*.92f,n0);HipRoof(new(0,.02f,w,d),low+each*.92f,.40f,.18f,roof);Chimney(.3f*w,low+each+.12f,-d*.2f,Limewash[1]);break;
            }
        }
        if(rich>.5f&&R()<.12f)Arbour(w,d);
    }
}
