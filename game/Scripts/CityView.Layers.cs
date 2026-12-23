using Godot;
using Sim.Core;
using Victoria.UI;

namespace Victoria;

// What the layers on the right edge say about each building, in the same words and colours on the map and in the key.
public partial class CityView
{
    private static readonly Color Good=new("9cc276"),Fair=new("dcb45f"),Bad=new("cf6350");
    private const float DotRim=2.5f;

    /// The words and colours of the open layer, only those that stand on the map now.
    public IEnumerable<(string Word,Color Tint)> Shades()
    {
        if(State is null||Overlay=="Şehir")return [];
        var order=new[]{"Good living","Bearable","Poor","Cheap","Usual price","Dear"};
        return State.Buildings.Where(b=>b.ConstructionWeeks==0).Select(Reading).Distinct().OrderBy(k=>k.Word=="Sells no goods"?9:Array.IndexOf(order,k.Word)).ThenBy(k=>k.Word);
    }

    private (string Word,Color Tint) Reading(Building b)
    {
        switch(Overlay)
        {
            case "Millet":
                string millet=State.Owners.First(o=>o.Id==b.OwnerId).Millet;
                return (State.Defs.Millets.TryGetValue(millet,out var people)?Names.Of(people.Name):millet,
                    millet switch{"muslim"=>new("7fb8a4"),"rum"=>new("7fa6d6"),"ermeni"=>new("d98f5c"),"yahudi"=>new("c9b45e"),_=>new("bd8cc4")});
            case "Mülkiyet":
                return State.Owners.First(o=>o.Id==b.OwnerId).Type switch
                {
                    "state"=>("City",new("7fa6d6")),"vakif"=>("Vakıf",new("8fbf86")),_=>("Merchants",new("e0a052"))
                };
            case "Fiyat":
                // The price of what the building makes, against what it usually costs.
                var made=State.Defs.Methods.TryGetValue(b.MethodId,out var method)?method.Outputs.Keys.Where(State.Market.ContainsKey).ToArray():[];
                if(made.Length==0)return ("Sells no goods",new("9a917f"));
                double dear=made.Max(g=>State.Market[g].Price/Math.Max(.01,State.Defs.Goods[g].BasePrice));
                return dear>1.2?("Dear",Bad):dear<.85?("Cheap",Good):("Usual price",Fair);
            default:
                // Those who work in the building, or everybody where no trade is named.
                var jobs=State.Defs.Buildings[b.DefId].Workforce.Keys;
                var hands=State.Pops.Where(p=>jobs.Contains(p.Profession)&&p.Size>0).ToArray();
                if(hands.Length==0)hands=State.Pops.Where(p=>p.Size>0).ToArray();
                double content=hands.Length==0?50:hands.Sum(p=>p.Satisfaction*p.Size)/hands.Sum(p=>p.Size);
                return content>=65?("Good living",Good):content>=45?("Bearable",Fair):("Poor",Bad);
        }
    }

    // A bead with a dark rim and a light on its shoulder, like the seals of the ledger.
    private void Bead(Vector2 at,float radius,Color tint)
    {
        DrawCircle(at+new Vector2(0,1.5f),radius+DotRim+1,new Color(0,0,0,.35f),true,-1,true);
        DrawCircle(at,radius+DotRim,new Color("1a120c"),true,-1,true);
        DrawCircle(at,radius,tint,true,-1,true);
        DrawArc(at,radius-1.6f,Mathf.Pi*1.05f,Mathf.Pi*1.6f,12,new Color(1,1,1,.45f),1.6f,true);
    }

    // Works beyond the plots have no mark of their own; the open layer counts them all the same.
    private void DrawOutskirts()
    {
        if(Overlay=="Şehir")return;
        var port=gallery.Visible?visited:town;
        if(port==null)return;
        int n=0;
        foreach(var b in State.Buildings.Where(Sim.Economy.CityWorks.Outside))
        {
            if(port.EdgeAt(n++) is not Vector3 place)return;
            if(b.ConstructionWeeks>0)continue;
            var lens=gallery.Visible?regionalCamera:camera;
            if(lens.IsPositionBehind(place))continue;
            var at=gallery.Visible?lens.UnprojectPosition(place)*panel.Scale-GlobalPosition:lens.UnprojectPosition(place)-GlobalPosition;
            if(GetRect().HasPoint(at))Bead(at,7,Reading(b).Tint);
        }
    }
}
