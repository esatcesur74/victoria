using Godot;
using Sim.Core;
namespace Victoria;

public partial class CityView : Control
{
    public SimState State { get; set; } = null!;
    public string Overlay { get; set; } = "Şehir";
    public Action<string>? Selected { get; set; }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("b9ad88"));
        var horizon = Size.Y * .57f;
        DrawColoredPolygon([new(0,Size.Y*.2f),new(Size.X*.2f,Size.Y*.05f),new(Size.X*.55f,Size.Y*.22f),new(Size.X,Size.Y*.03f),new(Size.X,horizon),new(0,horizon)],new Color("8e9777"));
        DrawColoredPolygon([new(0,horizon),new(Size.X*.3f,Size.Y*.66f),new(Size.X*.64f,Size.Y*.60f),new(Size.X,Size.Y*.78f),new(Size.X,Size.Y),new(0,Size.Y)],new Color("365e65"));
        for (var i=0;i<7;i++) DrawLine(new(0,horizon+i*25+20),new(Size.X,Size.Y*.78f+i*20),new Color(1,1,1,.06f),1,true);
        if (State is null) return;
        foreach(var slot in State.Defs.Slots)
        {
            var pos = new Vector2((float)slot.X*Size.X,(float)slot.Y*Size.Y);
            var b = State.Buildings.FirstOrDefault(b=>b.SlotId==slot.Id);
            var color = b is null ? new Color("978f73") : new Color("6c4934");
            if(b is not null && Overlay=="Mülkiyet") color=b.OwnerId=="state"?new("365a6c"):b.OwnerId=="vakif"?new("60784d"):new("9d7847");
            if(b is not null && Overlay=="Memnuniyet") color=Colors.DarkOliveGreen.Lerp(Colors.IndianRed,1-(float)State.Pops.Average(p=>p.Satisfaction)/100);
            if(b is not null && Overlay=="Millet") color=State.Owners.First(o=>o.Id==b.OwnerId).Millet=="muslim"?new("476950"):new("9a7252");
            if(b is not null && Overlay=="Fiyat") color=b.Profit>=0?new("557849"):new("a65f46");
            var rect=new Rect2(pos-new Vector2(31,18),new Vector2(62,36));
            DrawRect(rect,new Color(0,0,0,.16f));
            DrawRect(new Rect2(rect.Position-new Vector2(0,5),rect.Size),color);
            DrawRect(new Rect2(rect.Position-new Vector2(0,5),rect.Size),new Color("d1bf8e"),false,1);
            var label=b is null?"+":State.Defs.Buildings[b.DefId].Name;
            DrawString(ThemeDB.FallbackFont,pos+new Vector2(-42,31),label,HorizontalAlignment.Left,125,12,new Color("ede3c7"));
        }
        DrawString(ThemeDB.FallbackFont,new(24,Size.Y-28),"İZMİR KÖRFEZİ  ·  1600",HorizontalAlignment.Left,-1,18,new Color("b8c5b9"));
    }
    public override void _GuiInput(InputEvent e)
    {
        if(e is not InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} mouse) return;
        var slot=State.Defs.Slots.MinBy(s=>new Vector2((float)s.X*Size.X,(float)s.Y*Size.Y).DistanceSquaredTo(mouse.Position));
        if(slot is not null) Selected?.Invoke(slot.Id);
    }
}
