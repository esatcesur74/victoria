using Godot;
using System;
using System.Collections.Generic;
using static Godot.Mathf;
using static Victoria.CityMesh;

namespace Victoria;

// What people leave against their walls: casks, crates, sacks, jars, firewood, benches, ladders, barrows and pots.
internal sealed partial class Port
{
    private readonly Random house=new(1713); // Its own sequence, so the town plan never moves.
    private float H(float a,float b)=>a+(b-a)*house.NextSingle();
    private static readonly Color[] Timbers=[new("8a6a47"),new("7b5c3d"),new("9a7a54"),new("6d5138")];
    private static readonly Color[] Jute=[new("b09a72"),new("a48d66"),new("bda982"),new("97825e")];
    private static readonly Color[] Fired=[new("a8643f"),new("b87850"),new("94573a"),new("bf8f66")],Smoked=[new("7d5c45"),new("8f6e52"),new("5f4a3c"),new("967a5c")];
    private Color Any(Color[] from)=>from[house.Next(from.Length)];

    private void Cask(float x,float z,float size=1,bool lying=false)
    {
        var tint=Any(Timbers);var frame=mesh.Frame;float r=.082f*size,h=.215f*size;
        if(lying)mesh.Frame=frame*new Transform3D(new Basis(Vector3.Right,Pi/2),new(x,r*1.05f,z-h/2));
        var at=lying?Vector3.Zero:new Vector3(x,0,z);
        mesh.Lathe(at,tint,0,10,new(r*.80f,0),new(r,h*.34f),new(r,h*.66f),new(r*.80f,h),new(r*.72f,h),new(r*.70f,h*.94f),new(.004f,h*.94f));
        foreach(float k in new[]{.12f,.36f,.64f,.88f})
        {
            float b=r*(k is .12f or .88f?.905f:1.015f);
            mesh.Lathe(at,new("45413d"),0,10,new(b,h*k-.008f*size),new(b,h*k+.008f*size));
        }
        mesh.Frame=frame;
    }
    private void Crate(float x,float y,float z,float w,float h,float d,float turn)
    {
        var tint=Any(Timbers);
        Onward(mesh.Frame*new Vector3(x,y,z),mesh.Frame.Basis.GetEuler().Y+turn,()=>
        {
            mesh.Box(0,0,0,w,h,d,tint);
            foreach(int q in new[]{-1,1})
            {
                mesh.Box(q*(w/2-.012f),0,0,.028f,h+.006f,d+.014f,tint.Darkened(.16f));
                mesh.Beam(new(-w/2+.02f,h*(q<0?.08f:.92f),d/2+.006f),new(w/2-.02f,h*(q<0?.08f:.92f),d/2+.006f),.020f,tint.Lightened(.06f));
            }
        });
    }
    private void Sack(float x,float y,float z,float size)
    {
        var tint=Any(Jute);
        mesh.Lathe(new(x,y,z),tint,Cloth,9,new(.070f*size,0),new(.092f*size,.040f*size),new(.084f*size,.115f*size),new(.044f*size,.155f*size),new(.022f*size,.162f*size),new(.040f*size,.190f*size),new(.004f,.185f*size));
    }
    private void Jar(float x,float z,float size)=>
        mesh.Lathe(new(x,0,z),Any(Ways==Culture.Songhay?Smoked:Fired),Clay,10,new(.040f*size,0),new(.092f*size,.10f*size),new(.098f*size,.16f*size),new(.060f*size,.235f*size),new(.044f*size,.255f*size),new(.058f*size,.275f*size),new(.040f*size,.270f*size),new(.004f,.20f*size));
    private void Pot(float x,float z,float size,bool bloom)
    {
        mesh.Lathe(new(x,0,z),Any(Ways==Culture.Songhay?Smoked:Fired),Clay,9,new(.042f*size,0),new(.062f*size,.085f*size),new(.068f*size,.10f*size),new(.054f*size,.098f*size));
        var green=new Color("5f7040").Lerp(new Color("76803f"),H(0,1));
        for(int i=0;i<9;i++)
        {
            float a=Tau*i/9+H(-.3f,.3f),lean=H(.03f,.10f)*size,tall=H(.15f,.27f)*size;
            Vector3 foot=new(x,.09f*size,z),tip=new(x+Cos(a)*lean,tall,z+Sin(a)*lean),wide=new Vector3(-Sin(a),0,Cos(a))*.030f*size,mid=(foot+tip)/2+new Vector3(Cos(a),.4f,Sin(a))*.02f*size;
            mesh.Face(foot,mid+wide,tip,mid-wide,green.Lightened(H(-.02f,.10f)),Cloth);
            if(bloom&&i%2==0)mesh.Dome(tip,.018f*size,.020f*size,i%4==0?new("b8483c"):new("d29a86"),Cloth,5,2);
        }
    }
    private void Logs(float length)
    {
        for(int row=0;row<4;row++)for(int i=0;i<(int)(length/.055f);i++)
        {
            if(row==3&&house.NextSingle()<.4f)continue;
            float u=-length/2+.028f+i*.055f+(row%2)*.026f;var tint=Any(Timbers);
            mesh.Beam(new(u,.026f+row*.050f,.0f),new(u+H(-.01f,.01f),.026f+row*.050f,H(.20f,.24f)),H(.042f,.054f),tint);
        }
        foreach(int q in new[]{-1,1})mesh.Beam(new(q*(length/2+.03f),-.05f,.12f),new(q*(length/2+.03f),.27f,.12f),.026f,Timbers[3]);
    }
    private void Bench(float length)
    {
        var tint=Any(Timbers);
        mesh.Box(0,.115f,.075f,length,.022f,.12f,tint);
        foreach(int q in new[]{-1,1})mesh.Box(q*length*.40f,0,.075f,.030f,.115f,.10f,tint.Darkened(.12f));
    }
    private void Ladder()
    {
        var tint=Any(Timbers);float tall=H(.95f,1.30f);
        Vector3 P(float u,float t)=>new(u,tall*t,.34f*(1-t)+.02f);
        foreach(int q in new[]{-1,1})mesh.Beam(P(q*.062f,0),P(q*.055f,1),.018f,tint);
        for(int i=1;i<10;i++)mesh.Beam(P(-.06f,i/10f),P(.06f,i/10f),.013f,tint.Lightened(.05f));
    }
    private void Barrow()
    {
        var tint=Any(Timbers);
        mesh.Box(0,.12f,.20f,.24f,.02f,.36f,tint);
        foreach(int q in new[]{-1,1}){mesh.Box(q*.115f,.14f,.20f,.016f,.075f,.36f,tint.Darkened(.08f));mesh.Beam(new(q*.09f,.13f,.36f),new(q*.09f,.17f,.64f),.020f,tint);}
        mesh.Box(0,.14f,.03f,.24f,.09f,.016f,tint.Darkened(.08f));
        foreach(int q in new[]{-1,1})
        {
            float x=q*.145f;Vector3 hub=new(x,.105f,.16f);
            for(int i=0;i<10;i++){float a=Tau*i/10,b=Tau*(i+1)/10;mesh.Beam(hub+new Vector3(0,Sin(a),Cos(a))*.10f,hub+new Vector3(0,Sin(b),Cos(b))*.10f,.018f,new("5a4632"));if(i%2==0)mesh.Beam(hub,hub+new Vector3(0,Sin(a),Cos(a))*.10f,.012f,tint);}
        }
        for(int i=0;i<3;i++)Sack(H(-.05f,.05f),.14f,.09f+i*.10f,.8f);
    }

    private void Furnish(int count,float reach=46)
    {
        bool north=NorthSea;
        var taken=new List<Vector2>();
        for(int tries=0;tries<count*40&&taken.Count<count;tries++)
        {
            // Thicker towards the middle, where people see it.
            float a=H(0,Tau),r=reach*Pow(house.NextSingle(),.65f),x=r*Cos(a),z=r*Sin(a);
            if(!Cell(x,z,out int at)||plan[at]==Built)continue;
            var wall=Vector2.Zero;int hits=0;
            for(int i=0;i<16;i++)
            {
                float t=Tau*i/16;
                if(Cell(x+.42f*Cos(t),z+.42f*Sin(t),out int near)&&plan[near]==Built){wall+=new Vector2(Cos(t),Sin(t));hits++;}
            }
            // One straight wall, not a gap between two houses.
            if(hits is <3 or >7||wall.Length()<hits*.72f||DryLand(x,z)<.42f||site==CitySite.Cairo&&(Arid(x,z)>.3f&&z<-31||x>33&&Arid(x,z)>.3f))continue;
            var p=new Vector2(x,z);bool crowded=false;
            foreach(var q in taken)if(q.DistanceSquaredTo(p)<.75f){crowded=true;break;}
            foreach(var q in lanterns)if(q.DistanceSquaredTo(p)<.12f){crowded=true;break;}
            if(crowded)continue;
            taken.Add(p);
            var out_=-wall.Normalized();
            mesh.At(Surface(x,z),Atan2(out_.X,out_.Y));
            float kind=house.NextSingle();
            if(Ways is Culture.Songhay or Culture.Mexican)kind=kind<.58f?.1f:kind<.92f?.42f:.92f;   // Jars and sacks; boxes, barrows and flower pots belong elsewhere.
            if(kind<.20f)
            {
                int n=1+house.Next(3);
                if(north||Ways is Culture.Ottoman){for(int i=0;i<n;i++)Cask((i-.5f*(n-1))*.185f,H(-.02f,.05f),H(.9f,1.1f));if(n==3)Cask(.02f,.24f,1,true);}
                else for(int i=0;i<n+1;i++)Jar((i-.5f*n)*.20f,H(-.03f,.06f),H(.8f,1.25f));
            }
            else if(kind<.36f)
            {
                Crate(-.10f,0,.02f,H(.18f,.26f),H(.15f,.20f),H(.17f,.22f),H(-.15f,.15f));Crate(.15f,0,.05f,H(.15f,.20f),H(.11f,.16f),.16f,H(-.4f,.4f));
                if(house.NextSingle()<.5f)Crate(-.09f,.18f,.02f,.16f,.11f,.15f,H(-.5f,.5f));
            }
            else if(kind<.50f)
            {
                int n=2+house.Next(3);
                for(int i=0;i<n;i++)Sack((i-.5f*(n-1))*.155f,0,H(-.02f,.05f),H(.9f,1.1f));
                if(n>2)Sack(.03f,.125f,.02f,.95f);
            }
            else if(kind<.62f)Bench(H(.38f,.55f));
            else if(kind<.74f)Logs(H(.36f,.60f));
            else if(kind<.90f){int n=1+house.Next(3);for(int i=0;i<n;i++)Pot((i-.5f*(n-1))*.19f,H(-.02f,.04f),H(.8f,1.25f),house.NextSingle()<.6f);}
            else if(kind<.95f)Ladder();
            else Barrow();
        }
    }
}
