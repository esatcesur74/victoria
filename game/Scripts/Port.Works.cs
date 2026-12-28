using Godot;
using Sim.Core;
using Sim.Data;
using static System.MathF;
using static Victoria.CityMesh;
namespace Victoria;

// The governor's own buildings. Every trade shows what it makes in the yard before the house.
internal sealed partial class Port
{
    private const float PlotSize=2.95f;
    private readonly record struct Holding(Vector2 At,float Yaw,float Size,bool Rural=false);
    private readonly Dictionary<string,Holding> holdings=[];
    private IReadOnlyList<SlotDef>? wanted;
    private Style Local=>Ways switch{Culture.Malaccan=>Style.Malay,Culture.Philippine=>Style.Manila,Culture.Songhay=>Style.Sahel,Culture.Mexican=>Style.Mexican,Culture.Venetian=>Style.Venetian,Culture.Dutch=>Style.Dutch,Culture.Persian=>Style.Persian,Culture.Gujarati=>site==CitySite.Agra?Style.Hindustani:Style.Gujarati,Culture.Cairene=>Style.Cairene,Culture.English=>Style.Tudor,Culture.Lusitan=>Style.Lusitan,Culture.Castilian=>Style.Andalusian,Culture.Parisian=>Style.Parisian,Culture.Chinese=>Style.Ming,Culture.Japanese=>Style.Naniwa,_=>site==CitySite.Izmir?Style.Aegean:Style.Bosphorus};
    private bool OfBrick=>Ways is Culture.Dutch or Culture.English or Culture.Chinese;
    private bool NorthSea=>Ways is Culture.Venetian or Culture.Dutch or Culture.English;

    /// The plots of the governed city, kept free when its streets are filled with houses.
    public void Reserve(IReadOnlyList<SlotDef> slots)=>wanted=slots;
    /// Where the mark of a plot stands, or nothing when the city had no room for it.
    public Vector3? PlotAt(string slot)=>holdings.TryGetValue(slot,out var h)?Surface(h.At.X,h.At.Y)+Vector3.Up*1.15f:null;

    // Called once the squares, streets and monuments stand and before any house is set down.
    private void SetAside()
    {
        if(wanted==null)return;
        foreach(var slot in wanted.OrderBy(s=>s.Type switch{"coast"=>0,"riverside"=>1,"urban"=>2,_=>3}))
        {
            var wish=Plot(slot);
            // A mill or a boathouse without water nearby is still better than none.
            if((Search(wish,1,slot.Type is "coast" or "riverside")??Search(wish,.82f,slot.Type is "coast" or "riverside")??Search(wish,1,false)??Search(wish,.82f,false)) is not Holding found)continue;
            holdings[slot.Id]=found;
            Claim(found.At.X,found.At.Y,found.Yaw,PlotSize*found.Size,PlotSize*found.Size);
            Stamp(mask,found.At,3.0f*found.Size,2);
        }
    }
    private Holding? Search(Vector2 wish,float size,bool shore)
    {
        for(float away=0;away<27;away+=.75f)
        {
            int turns=away==0?1:12+(int)away;
            for(int i=0;i<turns;i++)
            {
                var at=wish+Vector2.FromAngle(i*Tau/turns)*away;
                if(Abs(at.X)>44||at.Y is >24 or <-36)continue;
                // Along the canals of Amsterdam houses follow the ring, elsewhere they look south.
                float along=site==CitySite.Amsterdam?-Atan2(at.X,15-at.Y):0;
                foreach(float turn in new[]{0,.22f,-.22f,.45f,-.45f})
                {
                    if(!Fits(at.X,at.Y,along+turn,PlotSize*size,PlotSize*size,.12f))continue;
                    if(shore&&!Enumerable.Range(0,12).Any(k=>{var near=at+Vector2.FromAngle(k*Tau/12)*3.1f;return GroundAt(near.X,near.Y)<.05f;}))continue;
                    return new(at,along+turn,size);
                }
            }
        }
        return null;
    }

    // The ground just outside the town, nearest first. Works that no longer fit on the plots rise here,
    // and until then it is tilled like the rest of the country.
    private const int EdgeLots=48;
    private Holding[] edge=[];
    private static Holding[] izmirEdge=[];
    /// Whether the outskirts of Izmir are laid out and the works there can be drawn.
    public static bool EdgeKnown=>izmirEdge.Length>0;
    /// Where the n-th work beyond the plots stands, or nothing when it is out of sight.
    public Vector3? EdgeAt(int n)
    {
        var places=site==CitySite.Izmir?izmirEdge:edge;
        return n<places.Length?Surface(places[n].At.X,places[n].At.Y)+Vector3.Up*1.15f:null;
    }
    private void LayEdge(Vector2 centre,Vector2 town,float far,int most=EdgeLots)
    {
        if(wanted==null&&site!=CitySite.Izmir)return;
        var found=edge.ToList();
        const int tries=1400;
        for(int k=0;k<tries&&found.Count<most;k++)
        {
            var at=centre+town*Mathf.Lerp(.95f,far,k/(float)tries)*Vector2.FromAngle(k*2.39996f);
            float yaw=site==CitySite.Amsterdam?-.28f:.30f*Sin(at.X*.9f+at.Y*1.7f);
            if(Steepness(at.X,at.Y,1.4f)>.42f||!Fits(at.X,at.Y,yaw,PlotSize+.5f,PlotSize+.5f,.5f))continue;
            Claim(at.X,at.Y,yaw,PlotSize+.3f,PlotSize+.3f);
            found.Add(new(at,yaw,1,true));
        }
        edge=[..found];
        if(site==CitySite.Izmir)izmirEdge=edge;
    }
    private void Spare(Holding h)
    {
        random=new(HashCode(h.At.X,h.At.Y));
        if(R()<(Ways is Culture.Venetian or Culture.Persian?.6f:.25f)){Grove(h,Ways==Culture.Ottoman&&R()<.6f?Olive:Orchard,false);return;}
        bool north=OfBrick;
        var tint=Pick(north?[new("6d8443"),new("7a8f4b"),new("a9a05a"),new("8a7452")]:[new Color("c9b16c"),new("b9a05e"),new("8d9a4f"),new("a3a35c"),new("94795a")]);
        Tilled(h,tint,!north&&R()<.2f);
    }

    private CityMesh.Part? sketch;
    /// Works out the bodies of everything the governor owns. Touches no scene, so it may run beside the game,
    /// one call at a time for each town; Raise then puts the result on stage.
    public void Sketch(IReadOnlyList<Building> buildings,IReadOnlyList<SlotDef> slots,IReadOnlyList<Great> greats)
    {
        mesh=new();cards.Clear();sward.Clear();
        foreach(var pile in stones)pile.Clear();
        if(site==CitySite.Izmir)edge=izmirEdge;
        bool any=edge.Length>0;
        int outside=0;
        foreach(var b in buildings)
        {
            Holding h;
            if(Sim.Economy.CityWorks.Outside(b))
            {
                // A city with more works than the land around it can show keeps the oldest in sight.
                if(outside==edge.Length)continue;
                h=edge[outside++];
            }
            else if(site==CitySite.Izmir)
            {
                // The first farms and the first quays are part of the scenery.
                if(b.SlotId is "slot_0" or "slot_1" or "slot_5" or "slot_6")continue;
                if(slots.FirstOrDefault(slot=>slot.Id==b.SlotId) is not {} plot)continue;
                h=new(Plot(plot),-.14f,1);
            }
            else if(!holdings.TryGetValue(b.SlotId,out h))continue;
            any=true;
            random=new(HashCode(h.At.X,h.At.Y));
            if(b.ConstructionWeeks>0)Scaffold(h);
            else Work(b.DefId,h);
        }
        foreach(var h in edge.AsSpan(outside))Spare(h);
        DrawGreats(greats);any|=greats.Count>0;
        sketch=any?mesh.Whole():null;
    }
    /// Only the last call's bodies stand; the caller frees the older ones.
    public MeshInstance3D? Raise(Node parent,Material material,Material foliage)
    {
        if(sketch==null)return null;
        var group=new MeshInstance3D{Name="Holdings",Mesh=sketch.Upload(),MaterialOverride=material};
        parent.AddChild(group);sketch=null;
        if(cards.Count>0)FinishNature(group,foliage,material,false);
        return group;
    }

    private void Stand(Holding h)=>mesh.At(Surface(h.At.X,h.At.Y),h.Yaw);
    // A point of the plot in the world. The yard lies towards +v.
    private static Vector2 Spot(Holding h,float u,float v)
    {
        float c=Cos(h.Yaw),s=Sin(h.Yaw);u*=h.Size;v*=h.Size;
        return new(h.At.X+u*c+v*s,h.At.Y-u*s+v*c);
    }

    private void Scaffold(Holding h)
    {
        Stand(h);
        var wall=Ways switch{Culture.Dutch or Culture.Venetian or Culture.English=>new Color("9c5a43"),Culture.Persian=>new("c9ab80"),_=>new("b5a68a")};
        int layer=NorthSea?Brick:Ways==Culture.Persian?Clay:Rubble;
        float w=2.0f*h.Size,d=1.5f*h.Size;
        // Walls rise unevenly, course by course.
        foreach(int q in new[]{-1,1})
        {
            mesh.Box(q*w/2,-.6f,-.1f,.14f,R(1.1f,1.5f),d,wall,layer);
            mesh.Box(0,-.6f,q*d/2-.1f,w,q<0?1.45f:1.0f,.14f,wall.Darkened(.05f),layer);
        }
        foreach(int i in new[]{-1,0,1})foreach(int q in new[]{-1,1})mesh.Beam(new(i*w*.56f,-.3f,q*(d/2+.22f)-.1f),new(i*w*.56f,1.7f,q*(d/2+.22f)-.1f),.055f,Wood);
        foreach(float y in new[]{.62f,1.22f})foreach(int q in new[]{-1,1})
        {
            mesh.Beam(new(-w*.60f,y-.03f,q*(d/2+.22f)-.1f),new(w*.60f,y-.03f,q*(d/2+.22f)-.1f),.045f,Wood);
            mesh.Box(0,y,q*(d/2+.14f)-.1f,w*1.18f,.03f,.20f,Plank);
        }
        mesh.Beam(new(-w*.5f,-.1f,d/2+.35f),new(w*.3f,1.2f,d/2+.30f),.05f,Wood);
        Planks(-.55f,1.12f);Blocks(.55f,1.10f,5);
    }

    private void Work(string trade,Holding h)
    {
        float s=h.Size;
        switch(trade)
        {
            case "wheat_farm":Field(h,new("c9b16c"),false);return;
            case "barley_farm":case "millet_farm":Field(h,new("b9a05e"),false);return;
            case "sesame_farm":case "hemp_farm":Field(h,new("7c8c46"),false);return;
            case "cotton_farm":Field(h,new("a9ad86"),false);return;
            case "tobacco_farm":case "madder_farm":Field(h,new("6f8544"),false);return;
            case "opium_farm":Field(h,new("a87c8a"),false);return;
            case "vineyard":Field(h,new("6f8240"),true);return;
            case "olive_grove_press":Grove(h,Olive);return;
            case "fig_orchard":Grove(h,Orchard);return;
            case "valonia_grove":Grove(h,OakB);return;
            case "warehouse":Warehouse(h.At.X,h.At.Y,h.Yaw,2.6f*s,2.4f*s);return;
            case "bedesten":Vaulted(h,3,2);return;
            case "bathhouse":Vaulted(h,2,2);return;
            case "caravanserai":Court(h);return;
            case "waterworks":Cistern(h);return;
            case "shipyard":Slip(h);return;
            case "saltworks":SaltPans(h);return;
            case "quarry":Stand(h);Blocks(-.6f,-.4f,14);Blocks(.7f,.5f,9);Blocks(-.5f,.95f,5);Hoist(.45f,-.55f);return;
            case "charcoal_burner":Stand(h);Clamp(-.65f,-.45f,.62f);Clamp(.72f,.1f,.48f);LogPile(-.4f,1.0f,1.3f);return;
            case "ropewalk":Shed(h,2.7f,.95f,-.65f);Coils(h);return;
        }
        // The rest is a house at the back of the plot and a yard before it.
        var home=Spot(h,0,-.62f);
        if(h.Rural&&OfBrick)Barn(h);else
        Home(Local,home.X,home.Y,h.Yaw,2.35f*s,1.45f*s,trade is "silk_workshop" or "coffeehouse" or "carpet_weaver"?.7f:.1f);
        Stand(h);
        switch(trade)
        {
            case "water_mill":Wheel(h);SackPile(-.7f,.75f);break;
            case "bakery":Oven(.80f,.62f);SackPile(-.75f,.55f);LogPile(-.1f,1.05f,.7f);break;
            case "bulgur_mill":SackPile(-.7f,.6f);SackPile(.3f,.85f);Millstone(.95f,.7f);break;
            case "raisin_dryer":DryingFloor(new("5a2f3a"));break;
            case "fig_dryer":DryingFloor(new("8a6a3e"));break;
            case "winery":case "molasses_press":CaskRow(-.35f,.72f,5);CaskRow(-.2f,1.05f,4);Press(.95f,.75f);break;
            case "cheesemaker":ShelfRack(new("e0cf96"));CaskRow(.7f,.8f,3);break;
            case "soapworks":Cauldron(.75f,.7f);Bricks(-.6f,.7f,new("d8d0b4"));CaskRow(-.1f,1.08f,3);break;
            case "chandler":Cauldron(-.75f,.7f);ShelfRack(new("ece2c4"));break;
            case "brickworks":Kiln(.72f,.55f,.52f,1.55f);Bricks(-.75f,.55f,new("a8563c"));Bricks(-.15f,.95f,new("a8563c"));break;
            case "potter":Kiln(.78f,.6f,.42f,1.10f);for(int i=0;i<9;i++)Jar(-1.05f+i%5*.27f,.62f+i/5*.33f,R(.9f,1.4f));break;
            case "smith":Forge(new("4a4744"));LogPile(-.7f,1.0f,.7f);break;
            case "coppersmith":Forge(new("b0683e"));break;
            case "powderworks":Millstone(-.8f,.7f);CaskRow(.45f,.75f,5);break;
            case "dyeworks":Lines(h,Cottons);Vats([new("2f4c78"),new("a63a2e"),new("d39a34")]);break;
            case "tannery":Lines(h,[new("8a5a38"),new("a5774c"),new("6b4630")]);Vats([new("5a3d26"),new("6d5236"),new("4b3a2a")]);break;
            case "sailmaker":Lines(h,[new("e6ddc8"),new("d9cbab")]);break;
            case "silk_workshop":Lines(h,[new("b8353a"),new("d8b04a"),new("3f6f5c"),new("e8d9c4")]);break;
            case "carpet_weaver":Lines(h,[new("8c2f28"),new("2f3f66"),new("a4502e")]);break;
            case "cotton_spinner":case "wool_spinner":Lines(h,[new("efe6d2"),new("d9ccb0")]);Bales(-.8f,.95f);break;
            case "weaver":case "aba_weaver":Lines(h,Bolts);Bales(.8f,1.0f);break;
            case "cobbler":ShelfRack(new("6b4630"));break;
            case "lumberyard":LogPile(-.65f,.55f,1.1f);LogPile(-.65f,.98f,1.1f);Planks(.7f,.55f);Planks(.7f,1.0f);break;
            case "apiary":for(int i=0;i<8;i++)Hive(-.95f+i%4*.62f,.55f+i/4*.48f);break;
            case "shepherd":Fold(h);break;
            case "coffeehouse":Terrace(h);break;
            case "fishing_boat":Nets(h);break;
            case "port":Quay(h);break;
            default:CaskRow(-.6f,.75f,4);SackPile(.6f,.75f);break;
        }
    }

    private void Field(Holding h,Color tint,bool vines)
    {
        Tilled(h,tint,vines);
        if(!vines){var rick=Spot(h,1.0f,-1.0f);Rick(rick.X,rick.Y,.42f*h.Size);}
        Stand(h);
        foreach(int q in new[]{-1,1})Fence(q*1.42f*h.Size,-1.42f*h.Size,q*1.42f*h.Size,1.42f*h.Size);
        Fence(-1.42f*h.Size,-1.42f*h.Size,1.42f*h.Size,-1.42f*h.Size);
    }
    // Outside the walls of Amsterdam people work in long low barns, not in tall houses on a canal.
    private void Barn(Holding h)
    {
        var at=Spot(h,0,-.62f);
        mesh.At(Surface(at.X,at.Y),h.Yaw+PI/2);
        const float deep=1.45f,wide=2.45f,eaves=.72f;var s=new Shell(0,0,deep,wide);
        var wall=Pick(DutchBrick);bool thatch=R()<.4f;
        mesh.Box(0,-.6f,0,deep,eaves+.6f,wide,wall,Brick);
        GableRoof(s,eaves,1.15f,.14f,thatch?Pick([new("8f7d55"),new("7c6d4c")]):new Color("9a5a3e"),wall,Brick,true,thatch?Cloth:DarkTile);
        foreach(int side in new[]{0,1})Row(s,side,2,.16f,.2f,.3f,Marble);
        foreach(int side in new[]{2,3})Row(s,side,4,.16f,.2f,.3f,Marble);
        Chimney(0,eaves+.62f,-wide*.32f,wall,.55f);
    }
    private void Tilled(Holding h,Color tint,bool vines)
    {
        // The rows wander like those of the country fields; the drift of the middle is taken back.
        var drift=Wander(h.At)-h.At;const float r=1.36f;
        Vector2 At(float u,float v)=>Spot(h,u*r,v*r)-drift;
        CropField(At(-1,1),At(1,1),At(1,-1),At(-1,-1),tint,vines,vines);
    }
    private void Grove(Holding h,TreeKind kind,bool press=true)
    {
        for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)
        {
            var p=Spot(h,i*.95f+R(-.1f,.1f),j*.95f+R(-.1f,.1f));
            Plant(kind,p.X,p.Y,R(.85f,1.1f));
        }
        if(press){Stand(h);Millstone(.48f,.48f);}
    }
    private void Fence(float x0,float z0,float x1,float z1)
    {
        Vector3 a=new(x0,0,z0),b=new(x1,0,z1);
        foreach(float y in new[]{.14f,.27f})mesh.Beam(a+Vector3.Up*y,b+Vector3.Up*y,.024f,Wood);
        for(int i=0;i<=5;i++){var p=a.Lerp(b,i/5f);mesh.Beam(p+Vector3.Down*.3f,p+Vector3.Up*.34f,.036f,Wood);}
    }

    // Vaulted hall of the cloth merchants, or a bath with its boiler chimney.
    private void Vaulted(Holding h,int across,int deep)
    {
        Stand(h);float w=2.6f*h.Size,d=(across>deep?2.0f:2.4f)*h.Size,tall=across>deep?1.15f:.95f;
        var tone=Ways switch{Culture.Dutch or Culture.English=>new Color("9c5a43"),Culture.Venetian=>new("dcc9a4"),Culture.Persian=>new("c9ab80"),_=>new("bfae90")};
        var s=new Shell(0,0,w,d);
        mesh.Box(0,-.8f,0,w,tall+.8f,d,tone,OfBrick?Brick:Ways==Culture.Persian?Clay:Masonry);
        mesh.Box(0,tall,0,w+.12f,.08f,d+.12f,Marble,Masonry);
        for(int i=0;i<across;i++)for(int j=0;j<deep;j++)
        {
            float r=Min(w/across,d/deep)*.45f;var p=new Vector3(((i+.5f)/across-.5f)*w,tall+.07f,((j+.5f)/deep-.5f)*d);
            if(Ways==Culture.Persian)mesh.Dome(p,r,r*.75f,new("c6a57a"),Clay,16,5);else Cupola(p.X,p.Y,p.Z,r,LeadGrey);
        }
        Arch(s,0,0,-.05f,.52f,.84f,new("4e3827"),.03f,Ashlar);
        foreach(int side in new[]{0,1,2,3})Row(s,side,3,tall*.62f,.15f,.20f,Ashlar,null,side==0?1:.05f);
        foreach(int q in new[]{-1,1})Window(s,0,q*w*.33f,.38f,.18f,.30f,Ashlar);
        if(across==deep){Chimney(-w*.40f,tall+.05f,-d*.40f,tone,.55f);LogPile(0,-d/2-.30f,1.0f);}
        else foreach(int q in new[]{-1,1})Bales(q*.85f,d/2+.25f);
    }
    // Inn around a court, with loads waiting inside.
    private void Court(Holding h)
    {
        Stand(h);float w=2.75f*h.Size,t=.72f*h.Size,tall=1.0f;
        var tone=Ways switch{Culture.Dutch or Culture.English=>new Color("9c5a43"),Culture.Persian=>new("c9ab80"),_=>Pick(StoneTone)};
        int layer=OfBrick?Brick:Ways==Culture.Persian?Clay:Rubble;var roof=OfBrick?DutchRoof[0]:Pick(ClayRoof);
        Shell[] wings=[new(0,w/2-t/2,w,t),new(0,-w/2+t/2,w,t),new(w/2-t/2,0,t,w-2*t),new(-w/2+t/2,0,t,w-2*t)];
        mesh.Box(0,-.5f,0,w-2*t,.53f,w-2*t,new("b5aa95"),Paving);
        for(int i=0;i<4;i++)
        {
            var s=wings[i];mesh.Box(s.X,-.8f,s.Z,s.W,tall+.8f,s.D,tone,layer);
            int inner=i==0?1:i==1?0:i==2?3:2;float span=w-2*t;
            for(int k=0;k<3;k++)Arch(s,inner,((k+.5f)/3-.5f)*span,.04f,.28f,.62f,new("2c231b"),.02f,Ashlar);
            Row(s,i,4,.62f,.13f,.20f,Ashlar);
            if(Ways is Culture.Persian or Culture.Gujarati or Culture.Cairene or Culture.Songhay or Culture.Mexican){mesh.Box(s.X,tall,s.Z,s.W+.05f,.07f,s.D+.05f,tone.Lightened(.08f),layer);for(int k=0;k<3&&i>1;k++)mesh.Dome(new(s.X,tall+.06f,(k-1)*span/3),.22f,.16f,tone.Lightened(.04f),layer,12,4);}
            else GableRoof(i>1?s with{D=s.D+t}:s,tall,.55f,.08f,roof,tone,layer,i>1);
        }
        var gate=new Shell(0,w/2+.03f,.9f,.2f);
        mesh.Box(0,-.7f,w/2+.01f,.9f,2.15f,.24f,Ashlar,Masonry);Arch(gate,0,0,-.05f,.50f,.90f,new("2a2019"),.05f,Marble);
        SackPile(-.2f,.1f);
    }
    private void Cistern(Holding h)
    {
        Stand(h);var stone=new Color("bfae90");
        mesh.Box(0,-.6f,-.1f,2.3f*h.Size,.92f,2.0f*h.Size,stone,Masonry);
        mesh.Box(0,.31f,-.1f,2.42f*h.Size,.07f,2.12f*h.Size,Marble,Masonry);
        mesh.Lathe(new(0,.36f,-.1f),stone,Masonry,8,new(.72f,0),new(.72f,.62f),new(.80f,.64f),new(.80f,.72f));
        mesh.Dome(new(0,1.06f,-.1f),.74f,.52f,Ways==Culture.Persian?new("4f9aa0"):LeadGrey,Ways==Culture.Persian?Faience:Lead,20,6);
        for(int k=0;k<8;k++){float a=Tau*(k+.5f)/8;var v=new Vector3(Cos(a),0,Sin(a))*.68f+new Vector3(0,.42f,-.1f);mesh.Beam(v,v+Vector3.Up*.36f,.13f,Dark);}
        // Fountain wall with its basin.
        mesh.Box(0,-.4f,1.12f*h.Size,1.1f,1.12f,.16f,Ashlar,Masonry);mesh.Box(0,-.3f,1.32f*h.Size,1.1f,.52f,.30f,Marble,Masonry);
        mesh.Box(0,.215f,1.32f*h.Size,.96f,.012f,.20f,new("3d6a6c"),Pool);
    }
    // A small hull in frame on the slip.
    private void Slip(Holding h)
    {
        Stand(h);var oak=new Color("a88455");float len=1.28f*h.Size;
        Vector3 Rib(float u,int side,float v)=>new(side*.44f*Pow(Max(.02f,1-Pow(Abs(u),2.6f)),.6f)*Pow(Sin(v*PI/2),.62f),.24f+.64f*v*v+.16f*Pow(Abs(u),3),u*len);
        mesh.Beam(new(0,.20f,-len),new(0,.20f,len),.09f,oak.Darkened(.2f));
        for(float k=-len;k<=len;k+=.36f)mesh.Box(0,-.3f,k,.26f,.47f,.09f,new("6e5a42"));
        for(int i=0;i<=14;i++)foreach(int q in new[]{-1,1})
        {
            float u=i/7f-1;for(int k=0;k<5;k++)mesh.Beam(Rib(u,q,k/5f),Rib(u,q,(k+1)/5f),.034f,oak);
            if(i==14)break;
            float n=u+1/7f;
            for(int k=0;k<4;k++)if(k<3||i>5){mesh.Face(Rib(u,q,k*.18f),Rib(n,q,k*.18f),Rib(n,q,(k+1)*.18f),Rib(u,q,(k+1)*.18f),oak.Darkened(.05f+.06f*(k%2)));mesh.Face(Rib(n,q,k*.18f),Rib(u,q,k*.18f),Rib(u,q,(k+1)*.18f),Rib(n,q,(k+1)*.18f),oak.Darkened(.18f));}
            mesh.Beam(Rib(u,q,1),Rib(n,q,1),.04f,oak.Darkened(.1f));
        }
        for(float k=-1.0f;k<=1.05f;k+=.66f)foreach(int q in new[]{-1,1}){mesh.Beam(new(q*.72f,-.2f,k),new(q*.68f,1.05f,k),.04f,Wood);mesh.Beam(new(q*.72f,-.1f,k),new(q*.42f,.55f,k),.034f,Wood);}
        Planks(-1.12f,-.2f,true);LogPile(1.05f,1.15f,.55f);
    }
    private void SaltPans(Holding h)
    {
        Stand(h);
        for(int i=0;i<3;i++)for(int j=0;j<2;j++)
        {
            float x=(i-1)*.92f,z=j*.92f-.95f;
            mesh.Box(x,-.4f,z,.90f,.46f,.90f,new("a59880"),Paving);mesh.Box(x,.055f,z,.76f,.012f,.76f,new Color("8fb0ae").Lerp(new("dfe3dc"),R(.1f,.8f)),Pool);
        }
        for(int i=0;i<4;i++)mesh.Lathe(new(-1.0f+i*.66f,-.02f,.98f),new("efece2"),Plaster,12,new(.27f,0),new(.16f,.18f),new(.01f,.34f));
    }
    private void Shed(Holding h,float w,float d,float z)
    {
        Stand(h);var s=new Shell(0,z,w*h.Size,d);
        foreach(int i in new[]{-2,-1,0,1,2})foreach(int q in new[]{-1,1})mesh.Box(i*s.W*.24f,-.4f,z+q*d*.45f,.08f,1.15f,.08f,Wood);
        mesh.Box(0,-.4f,z-d*.45f,s.W,1.12f,.06f,Plank);
        GableRoof(s,.74f,.62f,.12f,NorthSea?Pick(DutchRoof):Pick(ClayRoof),Plank,0,false);
    }
    private void Coils(Holding h)
    {
        // Yarn runs the length of the plot from the wheel to the sledge.
        foreach(float x in new[]{-1.25f,-.42f,.42f,1.25f}){mesh.Beam(new(x*h.Size,-.2f,.35f),new(x*h.Size,.50f,.35f),.04f,Wood);mesh.Beam(new(x*h.Size,.48f,.18f),new(x*h.Size,.48f,.52f),.03f,Wood);}
        foreach(float z in new[]{.22f,.32f,.42f})mesh.Beam(new(-1.25f*h.Size,.50f,z),new(1.25f*h.Size,.50f,z),.016f,new("b09a70"));
        for(int i=0;i<6;i++)for(int k=0;k<2-(i%2);k++)mesh.Ring(new(-1.0f+i*.40f,k*.10f,.95f),.17f,.16f,.10f,new Color("b09a70").Darkened(R(0,.15f)),14,Cloth);
    }

    private void CaskRow(float x,float z,int n)
    {
        for(int i=0;i<n;i++)Cask(x+(i-(n-1)/2f)*.25f,0,z,new Color("7a5a3c").Darkened(R(0,.18f)));
        for(int i=0;i<n-1;i++)if(R()<.6f)Cask(x+(i-(n-2)/2f)*.25f,.28f,z,new Color("86674a").Darkened(R(0,.18f)));
    }
    private void SackPile(float x,float z)
    {
        for(int t=0;t<3;t++)for(int i=0;i<4-t;i++)for(int j=0;j<2;j++)
            mesh.Dome(new(x+(i-(3-t)/2f)*.20f+R(-.02f,.02f),t*.115f-.02f,z+(j-.5f)*.25f),.13f,.17f,new Color("cdbb95").Darkened(R(0,.14f)),Cloth,7,3);
    }
    private void Bales(float x,float z)
    {
        for(int t=0;t<2;t++)for(int i=0;i<3-t;i++)
        {
            float u=x+(i-(2-t)/2f)*.27f;var tone=new Color("d6c9a9").Darkened(R(0,.12f));
            mesh.Box(u,t*.20f,z,.25f,.20f,.36f,tone,Cloth);foreach(int q in new[]{-1,1})mesh.Box(u,t*.20f-.002f,z+q*.09f,.258f,.206f,.018f,tone.Darkened(.35f));
        }
    }
    private void LogPile(float x,float z,float length)
    {
        var keep=mesh.Frame;mesh.Frame=keep*new Transform3D(Basis.Identity,new(x,0,z-.12f));Logs(length);mesh.Frame=keep;
    }
    private void Planks(float x,float z,bool turned=false)
    {
        for(int t=0;t<5;t++)for(int i=0;i<3;i++)
        {
            float u=(i-1)*.125f,l=R(.86f,1.02f);var tone=Pick([new("b08d60"),new("9a7a52"),new("8a6844")]);
            if(turned)mesh.Box(x+u,t*.058f,z,.115f,.046f,l,tone);else mesh.Box(x,t*.058f,z+u,l,.046f,.115f,tone);
        }
    }
    private void Blocks(float x,float z,int n)
    {
        for(int i=0;i<n;i++)
        {
            int tier=i<n*2/3?0:1,k=tier==0?i:i-n*2/3;
            mesh.Box(x+(k%3-1)*.33f+R(-.03f,.03f),tier*.24f-.02f,z+(k/3)*.28f-.14f+R(-.03f,.03f),R(.26f,.31f),.24f,R(.20f,.25f),new Color("c9bfa6").Darkened(R(0,.14f)),Masonry);
        }
    }
    private void Bricks(float x,float z,Color tone)
    {
        for(int t=0;t<6;t++)for(int i=0;i<4-(t>4?1:0);i++)mesh.Box(x+(i-1.5f)*.145f,t*.065f,z,.135f,.058f,.32f,tone.Darkened(R(0,.18f)),Clay);
    }
    private void Hoist(float x,float z)
    {
        var top=new Vector3(x,1.55f,z);
        for(int i=0;i<3;i++){float a=Tau*i/3+.4f;mesh.Beam(new(x+.62f*Cos(a),-.15f,z+.62f*Sin(a)),top,.055f,Wood);}
        mesh.Beam(top,new(x,.48f,z),.016f,new("a8946c"));mesh.Box(x,.22f,z,.30f,.26f,.26f,new("c9bfa6"),Masonry);
    }
    // Turf-covered stack that smoulders into charcoal.
    private void Clamp(float x,float z,float r)
    {
        mesh.Dome(new(x,-.05f,z),r,r*.95f,new("4a3d30"),Rock,16,6);
        for(int i=0;i<9;i++){float a=Tau*i/9;mesh.Beam(new(x+r*1.05f*Cos(a),0,z+r*1.05f*Sin(a)),new(x+r*.80f*Cos(a),r*.42f,z+r*.80f*Sin(a)),.05f,Wood);}
        mesh.Lathe(new(x,r*.86f,z),Dark,0,8,new(r*.16f,0),new(r*.12f,.10f),new(.01f,.09f));
    }
    private void Oven(float x,float z)
    {
        mesh.Box(x,-.4f,z,.86f,.66f,.76f,new("b5a68a"),Rubble);mesh.Dome(new(x,.25f,z),.38f,.34f,new("c99a72"),Clay,14,5);
        Arch(new(x,z,.86f,.76f),0,0,.02f,.26f,.22f,Dark,.02f,new("9a5a40"));Chimney(x+.20f,.42f,z-.22f,new("b5a68a"),.30f);
    }
    private void Kiln(float x,float z,float r,float tall)
    {
        var brick=new Color("a5654a");
        mesh.Lathe(new(x,-.3f,z),brick,Brick,18,new(r,0),new(r,tall*.40f),new(r*.88f,tall*.60f),new(r*.56f,tall*.88f),new(r*.42f,tall*1.10f),new(r*.42f,tall*1.18f),new(r*.32f,tall*1.18f),new(r*.30f,tall*1.05f));
        foreach(float y in new[]{.30f,.52f})mesh.Lathe(new(x,-.3f+tall*y,z),new("5a4a40"),0,18,new(r*1.015f,0),new(r*1.02f,.03f));
        Arch(new(x,z,.1f,2*r*.96f),0,0,-.02f,r*.62f,r*.86f,Dark,.02f,new("8a4c3a"));
    }
    private void Forge(Color metal)
    {
        foreach(int i in new[]{-1,1})mesh.Beam(new(.70f+i*.48f,-.3f,1.12f),new(.70f+i*.48f,.66f,1.12f),.06f,Wood);
        LeanTo(.70f,.66f,1.14f,1.05f,.66f,1.0f,NorthSea?Pick(DutchRoof):new("8a6a4a"),NorthSea?Tile:0);
        mesh.Box(.78f,-.3f,.38f,.56f,.68f,.40f,new("7d6f62"),Rubble);mesh.Box(.78f,.385f,.42f,.34f,.02f,.24f,new("d8622a"));
        // Anvil on its block, with work leaning beside it.
        mesh.Lathe(new(.40f,-.05f,.98f),Wood,0,10,new(.11f,0),new(.10f,.24f));mesh.Box(.40f,.19f,.98f,.26f,.08f,.10f,new("3f4142"),Lead);
        for(int i=0;i<4;i++)mesh.Lathe(new(-.95f+i*.27f,0,.62f),metal.Darkened(R(0,.15f)),Lead,12,new(.10f,0),new(.13f,.10f),new(.11f,.17f),new(.07f,.18f));
    }
    private void Millstone(float x,float z)
    {
        mesh.Lathe(new(x,-.2f,z),new("a89a80"),Masonry,18,new(.40f,0),new(.40f,.40f),new(.34f,.42f),new(.33f,.36f),new(.01f,.36f));
        var keep=mesh.Frame;mesh.Frame=keep*new Transform3D(new Basis(Vector3.Forward,PI/2),new(x+.03f,.36f,z));
        mesh.Lathe(new(-.0f,.02f,0),new("b9ac92"),Masonry,18,new(.01f,0),new(.20f,0),new(.20f,.11f),new(.01f,.11f));mesh.Frame=keep;
        mesh.Beam(new(x,.1f,z),new(x,.78f,z),.05f,Wood);mesh.Beam(new(x-.10f,.38f,z),new(x+.72f,.38f,z),.04f,Wood);
    }
    private void Press(float x,float z)
    {
        foreach(int q in new[]{-1,1})mesh.Box(x+q*.26f,-.2f,z,.09f,1.15f,.12f,Wood);
        mesh.Box(x,.86f,z,.66f,.12f,.15f,Wood);mesh.Lathe(new(x,0,z),new("86674a"),0,14,new(.22f,0),new(.22f,.34f),new(.19f,.34f),new(.19f,.28f),new(.01f,.28f));
        mesh.Lathe(new(x,.36f,z),new("5a4632"),0,8,new(.035f,0),new(.035f,.62f));mesh.Beam(new(x-.34f,.72f,z+.12f),new(x+.34f,.72f,z-.12f),.035f,Wood);
    }
    private void Cauldron(float x,float z)
    {
        mesh.Lathe(new(x,-.2f,z),new("8d7d6a"),Rubble,14,new(.42f,0),new(.40f,.46f),new(.33f,.47f));
        mesh.Lathe(new(x,.22f,z),new("55483e"),Lead,14,new(.31f,0),new(.35f,.10f),new(.32f,.11f),new(.30f,.05f));mesh.Lathe(new(x,.27f,z),new("d8d0b4"),Cloth,14,new(.31f,0),new(.01f,.006f));
        LogPile(x-.05f,z+.55f,.45f);
    }
    private void ShelfRack(Color goods)
    {
        foreach(int i in new[]{-1,0,1})mesh.Beam(new(i*.62f,-.2f,.66f),new(i*.62f,.80f,.66f),.045f,Wood);
        foreach(float y in new[]{.18f,.44f,.70f})
        {
            mesh.Box(0,y,.66f,1.34f,.025f,.26f,Plank);
            for(int i=0;i<9;i++)if(R()<.9f)mesh.Lathe(new(-.56f+i*.14f,y+.025f,.66f+R(-.05f,.05f)),goods.Darkened(R(0,.14f)),Cloth,9,new(.055f,0),new(.06f,.03f),new(.052f,.075f),new(.005f,.08f));
        }
    }
    private void DryingFloor(Color fruit)
    {
        for(int i=0;i<3;i++)for(int j=0;j<2;j++)
        {
            float x=(i-1)*.84f,z=.58f+j*.48f;
            mesh.Box(x,.0f,z,.76f,.06f,.42f,new("c8ae78"),Cloth);mesh.Box(x,.06f,z,.70f,.022f,.36f,fruit.Lightened(R(0,.12f)),Rock);
        }
    }
    private void Vats(Color[] dyes)
    {
        for(int k=0;k<4;k++)
        {
            float x=-.96f+k*.64f;
            mesh.Lathe(new(x,-.1f,1.18f),new("8a5a40"),Clay,14,new(.22f,0),new(.26f,.34f),new(.21f,.34f),new(.20f,.28f));mesh.Lathe(new(x,.19f,1.18f),dyes[k%dyes.Length],Pool,12,new(.205f,0),new(.01f,.002f));
        }
    }
    // Lengths of cloth, hides or canvas on lines across the yard.
    private void Lines(Holding h,Color[] dyes)
    {
        float reach=1.22f*h.Size;
        foreach(float z in new[]{.40f,.80f})
        {
            foreach(int i in new[]{-1,0,1})mesh.Beam(new(i*reach,-.2f,z),new(i*reach,.92f,z),.042f,Wood);
            mesh.Beam(new(-reach,.90f,z),new(reach,.90f,z),.026f,Wood);
            for(int k=0;k<4;k++)
            {
                float u=(k-1.5f)*reach*.49f,drop=R(.46f,.68f),sway=R(-.06f,.06f),w=reach*.21f;var dye=Pick(dyes,.06f);
                mesh.Face(new(u-w,.90f-drop,z+sway),new(u+w,.90f-drop,z+sway),new(u+w,.90f,z),new(u-w,.90f,z),dye,Cloth);
                mesh.Face(new(u+w,.90f-drop,z+sway-.01f),new(u-w,.90f-drop,z+sway-.01f),new(u-w,.90f,z-.01f),new(u+w,.90f,z-.01f),dye.Darkened(.06f),Cloth);
            }
        }
    }
    private void Hive(float x,float z)
    {
        mesh.Box(x,-.2f,z,.30f,.32f,.26f,Wood);
        mesh.Lathe(new(x,.12f,z),new("c8a45c"),Cloth,12,new(.13f,0),new(.145f,.08f),new(.12f,.18f),new(.06f,.25f),new(.005f,.27f));mesh.Box(x,.13f,z+.135f,.05f,.03f,.02f,Dark);
    }
    private void Fold(Holding h)
    {
        float r=1.35f*h.Size;
        Fence(-r,.20f,-r,r);Fence(r,.20f,r,r);Fence(-r,r,r,r);
        for(int i=0;i<9;i++){var p=Spot(h,R(-1.1f,1.1f),R(.35f,1.15f));Sheep(p.X,p.Y);}
        Stand(h);
    }
    private void Terrace(Holding h)
    {
        var keep=mesh.Frame;mesh.Frame=keep*new Transform3D(Basis.Identity,new(0,0,.72f));
        Awning(2.3f*h.Size,1.0f,.82f,1.02f,new("9a3f30"),new("e0d3b4"));mesh.Frame=keep;
        for(int i=0;i<3;i++)
        {
            float x=(i-1)*.74f;mesh.Lathe(new(x,0,.80f),Plank,0,10,new(.05f,0),new(.04f,.20f),new(.17f,.21f),new(.17f,.235f),new(.01f,.236f));
            mesh.Lathe(new(x+.04f,.235f,.80f),new("b0683e"),Lead,8,new(.030f,0),new(.034f,.03f),new(.018f,.07f),new(.022f,.085f));
            foreach(int q in new[]{-1,1})mesh.Box(x,-.05f,.80f+q*.30f,.44f,.18f,.13f,q<0?new("8c2f28"):new("7a5a3c"),q<0?Cloth:0);
        }
    }
    private void Nets(Holding h)
    {
        var net=Spot(h,-.35f,.55f);DryingNets(net,h.Yaw);
        var boat=Spot(h,.72f,1.02f);Skiff(boat,h.Yaw+PI/2+.2f,R()<.4f);
        Stand(h);CaskRow(-.95f,1.12f,2);
    }
    private void Quay(Holding h)
    {
        var goods=Spot(h,-.55f,.85f);Consignment(goods,h.Yaw,random.Next(0,3));
        Stand(h);
        // Slewing crane for the lighters.
        mesh.Lathe(new(.85f,-.3f,.80f),new("a89a80"),Masonry,14,new(.30f,0),new(.30f,.42f),new(.01f,.43f));
        mesh.Beam(new(.85f,.1f,.80f),new(.85f,1.35f,.80f),.09f,Wood);mesh.Beam(new(.70f,.55f,.68f),new(1.25f,1.62f,1.22f),.065f,Wood);mesh.Beam(new(.85f,1.32f,.80f),new(1.22f,1.58f,1.18f),.03f,Wood);
        mesh.Beam(new(1.24f,1.60f,1.21f),new(1.24f,.60f,1.21f),.014f,new("a8946c"));mesh.Box(1.24f,.38f,1.21f,.24f,.22f,.24f,new("9a7f5a"));
    }
    // Undershot wheel at the gable of the mill.
    private void Wheel(Holding h)
    {
        var hub=new Vector3(1.32f*h.Size,.46f,-.55f);const float r=.66f;
        for(int j=0;j<14;j++)
        {
            Vector3 Rim(int i,float x)=>hub+new Vector3(x,r*Sin(Tau*i/14),r*Cos(Tau*i/14));
            foreach(float x in new[]{-.09f,.13f}){mesh.Beam(Rim(j,x),Rim(j+1,x),.055f,Wood);if(j%2==0)mesh.Beam(hub+new Vector3(x,0,0),Rim(j,x),.04f,Wood);}
            var a=Rim(j,.02f);var outward=(a-hub-new Vector3(.02f,0,0)).Normalized();
            mesh.Beam(a-outward*.05f+Vector3.Left*.13f,a-outward*.05f+Vector3.Right*.13f,.07f,Plank);
        }
        mesh.Beam(hub+Vector3.Left*.3f,hub+Vector3.Right*.24f,.08f,Wood);
        mesh.Box(hub.X+.02f,-.32f,-.55f,.34f,.30f,1.5f*h.Size,new("9f927b"),Rubble);mesh.Box(hub.X+.02f,-.015f,-.55f,.24f,.012f,1.46f*h.Size,new("3d6a6c"),Pool);
    }
}
