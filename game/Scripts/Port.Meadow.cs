using Godot;
using static System.MathF;
namespace Victoria;

// Everything that grows below the trees, and the woods themselves.
internal sealed partial class Port
{
    private readonly List<(Transform3D Place,Color Look)> sward=[];

    private void Tuft(TreeKind kind,float x,float z,float height,float light=.44f,float warm=0)
    {
        var p=Lay(x,z)-Vector3.Up*.05f*height;
        float radius=kind.Radius*height,middle=kind.Middle*height;
        sward.Add((new Transform3D(new Basis(Vector3.Right*radius,Vector3.Up*middle,Vector3.Back*radius),p),
            new Color(kind.Row,R(),Mathf.Clamp(light+R(-.2f,.2f),0,1),Mathf.Clamp(warm+R(0,.3f)*R(),0,1))));
    }

    // Grass, flowers, bracken and brush in drifts that follow the moisture of the ground. dry runs from 0 to 1.
    private void Meadow(float dry,float bloom,float shrubs,Func<Vector2,float> town,float reeds=1)
    {
        const float step=.50f;
        for(float z=-92;z<54;z+=step)
        for(float x=-84;x<84;x+=step)
        {
            float px=x+R(-.45f,.45f),pz=z+R(-.45f,.45f);
            // Thinner towards the far edge, where a tuft is smaller than a pixel.
            float far=new Vector2(px*.9f,pz+8).Length();
            if(R()<Rise(52,92,far)*.62f)continue;
            if(!Cell(px,pz,out int at))continue;
            float land=DryLand(px,pz)+(site==CitySite.Izmir?1:.35f);
            if(land<-.25f||site==CitySite.Izmir&&land<2.2f&&px is >-9.6f and <24.6f)continue;
            byte use=plan[at];
            float drift=Folds(px,pz,9,3),patch=Folds(px+60,pz-20,3.4f,2);
            float urban=town(new(px,pz)),trodden=mask[at*4+2]/255f;
            if(land<.75f)
            {
                if(reeds>0&&use==Open&&urban<.4f&&drift>.44f&&R()<reeds*.85f&&land>-.2f)Tuft(Reeds,px,pz,R(.5f,.95f));
                else if(land>.35f&&use==Open&&R()<.35f)Tuft(Grass,px,pz,R(.18f,.36f));
                continue;
            }
            if(use==Way)continue;
            if(Rainless&&R()<Rise(.12f,.5f,Bare(px,pz))*(site==CitySite.Cairo?.9993f:.996f))continue;
            if(use==Built)
            {
                // Weeds in corners of claimed ground outside the walls only.
                if(urban<.05f&&R()<.05f)Tuft(Grass,px,pz,R(.14f,.24f));
                continue;
            }
            if(R()<urban*.60f||R()<Rise(.22f,.5f,trodden)*.94f)continue;
            float parched=Mathf.Clamp(dry+(drift-.5f)*1.6f+(patch-.5f)*.5f,0,1);
            float thin=Steepness(px,pz);
            if(R()<Rise(.75f,1.4f,thin))continue;
            float k=R();
            float brush=Folds(px-35,pz+52,11,3);
            if(k<shrubs*Rise(.53f,.66f,brush)*Rise(.44f,.62f,patch)*(1-urban*.6f)*(1-Rise(.45f,.9f,thin)*.6f)||k<(urban>.3f?.06f:.012f))
            {
                var kind=R()<.42f?Bush:R()<.55f?Bramble:parched>.5f?Scrub:Hazel;
                float h=(kind==Hazel?R(.6f,1.1f):R(.30f,.70f))*(.75f+.6f*brush)*(R()<.12f?1.6f:1);
                cards.Add(Card(kind,px,pz,h));
                planted.Add(new(px,pz,h*.7f,kind));
                continue;
            }
            // Bare and grazed ground between the drifts.
            if(patch<.47f&&R()<.82f)continue;
            k=R();
            if(k<bloom*Rise(.52f,.66f,Folds(px-90,pz+33,6,2)))Tuft(Flowers,px,pz,R(.20f,.34f));
            else if(R()<Rise(.42f,.74f,parched))Tuft(R()<.16f&&thin>.2f?Heather:Hay,px,pz,R(.16f,.34f)*(.6f+.8f*patch));
            else Tuft(R()<.03f?Fern:Grass,px,pz,R(.16f,.34f)*(.6f+.8f*drift));
        }
        // Forest floor: fern and seedlings under the edge of the trees.
        foreach(var tree in planted.ToArray())
        {
            if(tree.Height<1.1f||R()<.35f||town(new(tree.X,tree.Z))>.2f)continue;
            float a=R(0,Tau),d=tree.Height*tree.Kind.Spread*R(.6f,1.3f);
            float px=tree.X+d*Cos(a),pz=tree.Z+d*Sin(a);
            if(!Cell(px,pz,out int at)||plan[at]!=Open||DryLand(px,pz)<.2f)continue;
            Tuft(R()<.6f?Fern:R()<.5f?Bush:Grass,px,pz,R(.22f,.42f),.34f);
        }
    }

    // A wood with a ragged edge: tall trees inside, younger ones and brush along the margin.
    private void Woodland(Vector2 centre,float radius,float stretch,Func<float,float,TreeKind> pick,float low=1.2f,float high=2.2f)
    {
        float turn=R(0,PI);
        int n=(int)(radius*radius*stretch*7.5f);
        for(int i=0;i<n;i++)
        {
            float a=R(0,Tau),r=Sqrt(R())*1.15f;
            var p=centre+new Vector2(Cos(a)*radius*stretch,Sin(a)*radius).Rotated(turn)*r;
            float edge=r+1.5f*(Folds(p.X,p.Y,8,3)-.5f);
            if(edge>1||Steepness(p.X,p.Y)>1.15f)continue;
            float room=edge>.8f?.34f:.48f;
            if(!Fits(p.X,p.Y,0,room,room,.4f))continue;
            Claim(p.X,p.Y,0,room*1.15f,room*1.15f);
            float h=R(low,high)*(1.12f-.42f*Rise(.55f,1,edge))*(R()<.06f?1.25f:1);
            if(edge>.86f&&R()<.5f)Plant(R()<.5f?Hazel:Scrub,p.X,p.Y,R(.5f,.95f));
            else Plant(pick(R(),Surface(p.X,p.Y).Y),p.X,p.Y,h);
        }
    }

    // Closed high forest: crowns touch, the rim steps down through young trees to scrub.
    // The share is how far the wood reaches at a point, from none at 0 to unbroken at 1.
    private void HighForest(Func<Vector2,float> share,Func<float,float,TreeKind> pick,float low=1.3f,float high=2.4f,float gap=.60f)
    {
        const float reach=126;
        for(float z=-reach;z<(site==CitySite.Izmir?26:56);z+=gap)for(float x=-reach;x<reach;x+=gap)
        {
            var p=new Vector2(x+R(-.42f,.42f)*gap,z+R(-.42f,.42f)*gap);
            float s=share(p);if(s<=0)continue;
            // Positive inside the wood; the fold noise lies mostly between .3 and .7.
            float inside=Folds(p.X+70,p.Y-30,24,4)-.70f+.44f*s;
            if(inside<0||Steepness(p.X,p.Y)>1.25f)continue;
            bool rim=inside<.022f;float room=rim?.30f:.36f;
            if(!Fits(p.X,p.Y,0,room,room,.45f))continue;
            Claim(p.X,p.Y,0,room*1.1f,room*1.1f);
            // Stands of one kind and of different age keep the canopy from looking mown.
            float age=.82f+.36f*Folds(p.X-210,p.Y+130,7,2);
            if(rim&&R()<.55f)Plant(R()<.5f?Hazel:Scrub,p.X,p.Y,R(.5f,1.0f));
            else Plant(pick(Mathf.Clamp(1.9f*Folds(p.X+410,p.Y+55,11,2)-.45f+R(-.24f,.24f),0,.999f),Surface(p.X,p.Y).Y),p.X,p.Y,R(low,high)*age*(rim?.72f:1)*(R()<.05f?1.22f:1));
            // Whole stands lean towards fresh or dark green.
            var (place,look)=cards[^1];look.B=Mathf.Clamp(look.B+.10f+1.5f*(Folds(p.X-77,p.Y-19,9,2)-.5f),0,1);cards[^1]=(place,look);
        }
    }

    // Rows of trees along the wider roads.
    private void Avenues(float gap,Func<float,TreeKind> pick,float low=1.1f,float high=1.8f,float chance=.72f)
    {
        foreach(var (line,half) in streets)
        {
            if(half<.40f)continue;
            float run=0;
            for(int i=1;i<line.Length;i++)
            {
                run+=line[i].DistanceTo(line[i-1]);
                if(run<gap)continue;
                run=0;
                var side=(line[i]-line[i-1]).Normalized().Orthogonal()*(half+.46f);
                foreach(int s in new[]{-1,1})
                {
                    var p=line[i]+side*s+new Vector2(R(-.12f,.12f),R(-.12f,.12f));
                    if(R()>chance||!Fits(p.X,p.Y,0,.26f,.26f,.2f)||Steepness(p.X,p.Y)>.9f)continue;
                    Claim(p.X,p.Y,0,.4f,.4f);Plant(pick(R()),p.X,p.Y,R(low,high));
                }
            }
        }
    }

    // Single trees and thickets spread over open country in clearings and clumps.
    private void Scatter(int tries,Rect2 area,float density,Func<float,float,TreeKind> pick,Func<Vector2,float> town,float low=.8f,float high=1.8f)
    {
        for(int i=0;i<tries;i++)
        {
            var p=area.Position+area.Size*new Vector2(R(),R());
            float cover=Rise(.42f,.70f,Folds(p.X+140,p.Y-90,19,4));
            if(R()>density*(.06f+cover*cover)||town(p)>.15f||!Fits(p.X,p.Y,0,.4f,.4f,.5f)||Steepness(p.X,p.Y)>1.1f)continue;
            Claim(p.X,p.Y,0,.46f,.46f);
            var kind=pick(R(),Surface(p.X,p.Y).Y);
            Plant(kind,p.X,p.Y,kind==Scrub||kind==Bush||kind==Bramble?R(.35f,.8f):R(low,high));
        }
    }

    // The far slopes are clothed too, in clumps that thin out towards the summits.
    private void Mountains(int tries,float treeline,float from,Func<float,float,TreeKind> pick,float density=1)
    {
        for(int i=0;i<tries;i++)
        {
            float x=R(-126,126),z=R(-126,site==CitySite.Izmir?14:50);
            if(-z<from&&Abs(x)<from+18)continue;
            float y=Surface(x,z).Y;
            float cover=Rise(.40f,.64f,Folds(x-300,z+44,15,4))*(1-Rise(treeline*.55f,treeline,y));
            if(R()>cover*density||!Fits(x,z,0,.5f,.5f,.6f)||Steepness(x,z)>1.35f)continue;
            Claim(x,z,0,.6f,.6f);
            Plant(pick(R(),y),x,z,R(1.1f,2.0f));
        }
    }
}
