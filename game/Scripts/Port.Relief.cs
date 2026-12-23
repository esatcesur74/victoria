using Godot;
using static System.MathF;
namespace Victoria;

// The lie of the land: knolls, valleys, headlands and the mountains behind each city.
internal sealed partial class Port
{
    private static float Lattice(int x,int z)
    {
        uint h=(uint)x*374761393u+(uint)z*668265263u;
        h=(h^(h>>13))*1274126177u;
        return ((h^(h>>16))&0xffffff)/16777216f;
    }
    private static float Noise(float x,float z)
    {
        float fx=Floor(x),fz=Floor(z),u=x-fx,v=z-fz;
        int i=(int)fx,j=(int)fz;
        u=u*u*u*(u*(u*6-15)+10);v=v*v*v*(v*(v*6-15)+10);
        return Mathf.Lerp(Mathf.Lerp(Lattice(i,j),Lattice(i+1,j),u),Mathf.Lerp(Lattice(i,j+1),Lattice(i+1,j+1),u),v);
    }
    // Four octaves, each turned against the last so that no grid shows. Mean .5.
    private static float Folds(float x,float z,float wave,int octaves=4)
    {
        x/=wave;z/=wave;
        float sum=0,gain=.5f,all=0;
        for(int i=0;i<octaves;i++)
        {
            sum+=gain*Noise(x,z);all+=gain;gain*=.5f;
            (x,z)=(1.62f*x+1.21f*z+13.7f,1.62f*z-1.21f*x+7.1f);
        }
        return sum/all;
    }
    // Sharp crests with eroded flanks between them, 0 in the valleys and 1 on the summits.
    private static float Crests(float x,float z,float wave)
    {
        float bend=Folds(x+31,z-17,wave*1.3f,2)-.5f;
        x=x/wave+bend*.9f;z=z/wave-bend*.7f;
        float sum=0,gain=.54f,weight=1,all=0;
        for(int i=0;i<5;i++)
        {
            float r=1-Abs(2*Noise(x,z)-1);r*=r;
            sum+=r*gain*weight;all+=gain;weight=Mathf.Clamp(r*1.7f,0,1);gain*=.5f;
            (x,z)=(1.58f*x+1.23f*z+5.3f,1.58f*z-1.23f*x+19.1f);
        }
        float crest=sum/all;
        // Where several creases meet the sum would shoot up into a needle.
        return crest<.46f?crest:.46f+.30f*(1-Exp(-(crest-.46f)/.30f));
    }
    private static float Rise(float from,float to,float at)=>Mathf.SmoothStep(from,to,at);
    // Hard beds stand out as walls with grassy ledges between them.
    private static float Ledges(float x,float z,float y,float step,float amount)
    {
        amount*=Rise(.40f,.56f,Folds(x-70,z+15,34,3));
        if(amount<=0||y<=0)return y;
        float shift=1.6f*Folds(x,z,21,3),t=y/step+shift,k=Floor(t);
        return Mathf.Lerp(y,(k+Rise(.52f,.90f,t-k)-shift)*step,amount);
    }
    private static float Knoll(float x,float z,float cx,float cz,float radius,float height)
    {
        float d=((x-cx)*(x-cx)+(z-cz)*(z-cz))/(radius*radius);
        return d>=1?0:height*(1-d)*(1-d)*(1+.45f*(Folds(x,z,7)-.5f));
    }

    // Izmir: the castle hill over the town, knolls among the fields, a river valley and the mountain wall behind.
    // The modelled ground around the town passes into the baked mountains beyond it.
    private static float Beyond(float x,float z)=>Rise(76,122,Max(Abs(x),Abs(z)));
    // Old limestone hills with rounded tops, unlike the sharp peaks of the Alps.
    private static float Worn(float y)=>y<30?y:30+38*(1-Exp(-(y-30)/38));
    public static float Height(float x,float z)
    {
        var country=Country.Of(CitySite.Izmir);
        if(z>150)return Max(-4,Worn(country.Height(x,z)));   // the opposite shore of the gulf
        float y=Foreland(x,z),inland=Shore(x)-z,k=Beyond(x,z);
        return k<=0||inland<0?y:Mathf.Lerp(y,Min(inland*.9f,1.4f+Worn(country.Height(x,z))),k);
    }
    private static float Foreland(float x,float z)
    {
        float inland=Shore(x)-z;
        if(inland<0)return Max(-4,inland*.55f);
        float town=1-Rise(.80f,1.55f,new Vector2((x-4)/36,(z+3)/17).Length());
        float wild=1-town;
        float y=.7f+.028f*inland+.11f*Max(0,-z-7);
        float crown=new Vector2((x-27)*.92f,z+28).Length();
        y+=8.6f*(1-Rise(5.5f,27,crown));
        float open=wild*Rise(2,16,inland)*Rise(4,14,crown);
        y+=(Folds(x,z,23)-.5f)*(1.1f+9.5f*open)+(Folds(x+50,z,7.5f,2)-.5f)*(.25f+1.5f*open);
        y+=open*(Knoll(x,z,-33,-27,15,5.5f)+Knoll(x,z,-58,-25,19,9)+Knoll(x,z,54,-30,19,10)+Knoll(x,z,66,-6,15,6)+Knoll(x,z,-62,4,13,5)+Knoll(x,z,6,-50,15,6)+Knoll(x,z,-88,-4,20,9));
        float back=Max(-z-50,(Abs(x)-70)*.8f-.25f*z-8);
        if(back>0)
        {
            float range=Rise(0,66,back);
            y+=range*(4+36*Crests(x,z,46))+Rise(0,24,back)*3.5f*Crests(x+90,z,15);
        }
        // Broken ledges only, a full flight of steps would line the trees up in rows.
        y=Ledges(x,z,y,3.4f,.75f*open*Rise(3.5f,8,y)*Rise(.52f,.72f,Folds(x-30,z,17,2)));
        float headland=Rise(26,44,Abs(x))*Rise(8,21,z);
        y+=headland*(1.8f+3.9f*Crests(x,z+40,24)+.8f*Sin(x*.37f));
        // The river keeps a gentle fall through a valley of its own.
        float bed=.62f+.024f*inland+.05f*Max(0,-z-18);
        y=Mathf.Lerp(Min(y,bed),y,Rise(1.1f,5+8*Rise(8,40,-z),Abs(x-Stream(Max(z,-200)))));
        float beach=.5f+headland*(.5f+.9f*Folds(x,z,5,2));
        return Max(.02f,Min(inland*beach,y));
    }

    private Country Terrain=>Country.Of(site);
    // Squares and courts cut level into the slope, laid down before the shore is surveyed.
    private readonly record struct Cutting(Vector2 At,float Yaw,float W,float D,float Y,float Bank);
    private readonly List<Cutting> terraces=[];
    private void Shelf(float x,float z,float yaw,float w,float d,float lift=0,float bank=2.6f)=>
        terraces.Add(new(new(x,z),yaw,w,d,Measured(x,z)+lift,bank));
    // Bed of a stream that runs down a slope, above the level of the water plane.
    private sealed record Bed(Vector2[] Line,float Half,float Depth,float Bank)
    {
        private readonly Rect2 around=Line.Aggregate(new Rect2(Line[0],Vector2.Zero),(r,p)=>r.Expand(p)).Grow(Half+Bank);
        public bool Near(Vector2 p)=>around.HasPoint(p);
    }
    private readonly List<Bed> beds=[];
    private static float Off(Vector2[] line,Vector2 p)
    {
        float least=float.MaxValue;
        for(int i=1;i<line.Length;i++)least=Min(least,p.DistanceSquaredTo(Geometry2D.GetClosestPointToSegment(p,line[i-1],line[i])));
        return Sqrt(least);
    }
    private float Measured(float x,float z)
    {
        float inland=Inland(x,z);
        if(inland<.12f)return Max(-3,inland*.6f);
        float wild=Rise(34,62,Max(Abs(x),Abs(z)*1.1f));
        float y=.72f+Max(0,Terrain.Height(x,z))+(Folds(x,z,9,3)-.5f)*(.35f+1.5f*wild*Rise(2,7,inland));
        return Max(-3,Min(Max(.5f,y),inland*(.38f+.32f*Folds(x,z,6,2)+.05f*inland)));
    }
    private float Levelled(float x,float z)
    {
        float y=Measured(x,z);
        if(y<0||Max(Abs(x),Abs(z))>90)return y;
        foreach(var t in terraces)
        {
            float u=x-t.At.X,v=z-t.At.Y,c=Cos(t.Yaw),s=Sin(t.Yaw);
            float out_=new Vector2(Max(0,Abs(u*c-v*s)-t.W/2),Max(0,Abs(u*s+v*c)-t.D/2)).Length();
            if(out_<t.Bank)y=Mathf.Lerp(t.Y,y,Rise(0,t.Bank,out_));
        }
        foreach(var b in beds)
        {
            if(!b.Near(new(x,z)))continue;
            float off=Off(b.Line,new(x,z));
            if(off<b.Half+b.Bank)y=Max(.05f,y-b.Depth*(1-Rise(b.Half,b.Half+b.Bank,off)));
        }
        return y;
    }

    private float RegionalHeight(float x,float z)
    {
        if(Here.Surveyed)return Levelled(x,z);
        float y=Outskirts(x,z),k=Beyond(x,z);
        if(k<=0)return y;
        float inland=Inland(x,z),far=Terrain.Height(x,z);
        if(inland<.12f)return y;
        return Mathf.Lerp(y,site switch
        {
            CitySite.Venice=>Max(.4f+y*(1-Rise(150,215,-z)),far),
            CitySite.Amsterdam=>.34f+Min(far,inland*.35f),
            CitySite.Surat=>Min(1.05f+far*.52f,inland*.55f),
            _=>Min(1.05f+far,inland*.55f)
        },k);
    }
    public float GroundAt(float x,float z)=>Earth(x,z).Y;
    private float Outskirts(float x,float z)
    {
        float inland=Inland(x,z);
        switch(site)
        {
            case CitySite.Venice:
            {
                if(inland<.12f)return -1.2f;
                bool city=new Vector2(x/50,(z+6)/29).Length()<1.02f||z>28;
                if(city)return QuayTop+.10f*Rise(1,4,inland);
                // Salt marsh and garden islands, then the mainland and the Alps.
                float y=.10f+Min(inland*.22f,.10f+.9f*Rise(3,9,inland)*Folds(x,z,8,2));
                float back=-z-84;
                if(back>0)y+=Rise(0,14,inland)*((Folds(x,z,20)-.35f)*4*Rise(0,24,back)+Rise(10,64,back)*(3+34*Crests(x,z,44)));
                return Max(.1f,Ledges(x,z,y,4,.6f*Rise(4,9,y)));
            }
            case CitySite.Amsterdam:
            {
                float far=new Vector2(x,z-15).Length();
                if(far<=40||inland<=-.3f)return inland<.12f?-1.2f:QuayTop;
                float y=.34f+.05f*Sin(x*.3f)*Cos(z*.21f);
                // Dwelling mounds in the polder, heath and dunes beyond it.
                float mounds=Rise(43,50,far)*Rise(.8f,6,inland);
                y+=mounds*1.7f*Rise(.57f,.84f,Folds(x+7,z+61,17,3));
                float back=Max(-z-54,(Abs(x)-66)*.8f);
                if(back>0)y+=Rise(0,20,back)*Rise(1,8,inland)*(1.2f+5*Folds(x,z,18)+5.5f*Crests(x,z,17)*Rise(6,34,back));
                return Mathf.Lerp(-.25f,y,Rise(-.2f,.5f,inland));
            }
            case CitySite.Isfahan:
            {
                float edge=new Vector2(x*.92f,z+4).Length();
                float wild=Rise(40,58,edge),front=1-.72f*Rise(18,48,z);
                float y=1.05f+.12f*Sin(.13f*x)*Cos(.16f*z)+(Folds(x,z,19)-.5f)*(.5f+4.6f*wild*front);
                y+=wild*(Knoll(x,z,-58,-28,16,9)+Knoll(x,z,57,-14,13,8)+Knoll(x,z,14,-52,14,7)+Knoll(x,z,-72,18,12,5));
                float back=Max(edge-56-26*Rise(10,50,z),-z-48);
                if(back>0)y+=Rise(0,58,back)*front*(3+33*Crests(x,z,40))+Rise(0,16,back)*front*3.4f*Crests(x,z+70,12);
                y=Ledges(x,z,y,3.8f,.6f*wild*Rise(3.5f,8,y));
                return Max(-3,Min(Max(.55f,y),inland*(.42f+.35f*Folds(x,z,6,2))));
            }
            default:
            {
                float edge=new Vector2(x*.92f,z+4).Length();
                float wild=Rise(40,58,edge),front=1-.6f*Rise(24,50,z);
                float y=1.05f+.12f*Sin(.13f*x)*Cos(.16f*z)+(Folds(x,z,21)-.5f)*(.5f+5.5f*wild*front);
                y+=wild*(Knoll(x,z,-56,-26,16,5)+Knoll(x,z,52,-36,17,6)+Knoll(x,z,-6,-52,14,5));
                float back=Max(-z-56,(Abs(x)-72)*.8f-.4f*Max(0,z));
                if(back>0)y+=Rise(0,64,back)*(3+13*Crests(x,z,48));
                y=Ledges(x,z,y,3.6f,.8f*wild*Rise(3.5f,8,y));
                // The bed of the reservoir, hidden under its steps at the rim.
                float tank=TankAt.DistanceTo(new(x,z));y=tank<4.6f?.52f:Mathf.Lerp(1.0f,y,Rise(6.4f,9,tank));
                // The tomb garden is levelled.
                y=Mathf.Lerp(1.0f,y,Rise(9.5f,16,Max(Abs(x-TombAt.X),Abs(z-TombAt.Y))));
                return Max(-3,Min(Max(.55f,y),inland*(.34f+.4f*Folds(x,z,6,2))));
            }
        }
    }
    private Vector3 Earth(float x,float z)=>site==CitySite.Izmir?Ground(x,z):new(x,RegionalHeight(x,z),z);
    private readonly record struct Deck(Vector2 Centre,float Yaw,float W,float D,float Top);
    private readonly List<Deck> decks=[];   // Moles and stages that people walk on.
    private bool OnDeck(float x,float z,out float top)
    {
        top=0;
        foreach(var d in decks)
        {
            float u=x-d.Centre.X,v=z-d.Centre.Y,c=Cos(d.Yaw),s=Sin(d.Yaw);
            if(Abs(u*c-v*s)<=d.W/2&&Abs(u*s+v*c)<=d.D/2)top=Max(top,d.Top);
        }
        return top>0;
    }
    // Where people and goods stand: the earth, or the paved top of Izmir's quay wall, which lies above it.
    private Vector3 Surface(float x,float z)
    {
        var at=Earth(x,z);
        if(site==CitySite.Izmir&&x is >-9 and <24.5f&&z-Shore(x) is >-1.32f and <.09f)at.Y=Max(at.Y,.67f);
        if(OnDeck(x,z,out float deck))at.Y=Max(at.Y,deck);
        return at;
    }

    // Height of the drawn ground, whose cells are one unit wide, for whatever has to lie flat on it.
    private Vector3 Lay(float x,float z)
    {
        float i=Floor(x),j=Floor(z),u=x-i,v=z-j;
        float a=Earth(i+1,j).Y,b=Earth(i,j+1).Y;
        float y;
        if(u+v<1){float o=Earth(i,j).Y;y=o+u*(a-o)+v*(b-o);}
        else{float o=Earth(i+1,j+1).Y;y=o+(1-u)*(b-o)+(1-v)*(a-o);}
        return new(x,y,z);
    }

    // Rise over run of the ground at a point.
    private float Steepness(float x,float z,float reach=.6f)
    {
        float dx=Earth(x+reach,z).Y-Earth(x-reach,z).Y,dz=Earth(x,z+reach).Y-Earth(x,z-reach).Y;
        return Sqrt(dx*dx+dz*dz)/(2*reach);
    }

    // Outcrops break through where the ground is steep or the soil is thin.
    private void Crags(int tries,float amount,float reach=96)
    {
        for(int i=0;i<tries;i++)
        {
            float x=R(-reach,reach),z=R(-reach,site==CitySite.Izmir?26:54);
            if(!Fits(x,z,0,.5f,.5f,.6f))continue;
            float steep=Steepness(x,z),thin=Folds(x+200,z,13,3);
            if(R()>amount*(Rise(.38f,.85f,steep)+.75f*Rise(.60f,.76f,thin)))continue;
            float size=R(.35f,.8f)*(1+1.7f*R()*R()*R());
            int n=random.Next(2,7);
            float run=R(0,Tau);
            for(int k=0;k<n;k++)
            {
                float a=run+R(-.5f,.5f)+(k%2)*PI,d=R(0,1.5f)*size,s=size*(k==0?1:R(.18f,.62f));
                float px=x+Cos(a)*d*1.4f,pz=z+Sin(a)*d;
                if(!Cell(px,pz,out int at)||plan[at]==Way||DryLand(px,pz)<.2f)continue;
                Boulder(px,Surface(px,pz).Y-s*.24f,pz,s,.8f);
            }
            Claim(x,z,0,size,size);
        }
    }

    // Field edges and ditches wander instead of following the drawing board.
    private static Vector2 Wander(Vector2 p,float reach=.7f)=>
        p+new Vector2(Folds(p.X+19,p.Y+3,7,2)-.5f,Folds(p.X-41,p.Y+77,7,2)-.5f)*2.6f*reach;
}
