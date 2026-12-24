using Godot;
using Sim.Integration;
using Sim.Politics;

namespace Victoria.UI;

/// The schools the city can found once a field holds nothing new. Two for each field, side by side, and only one of them will ever stand.
public sealed partial class CouncilScreen
{
    private static readonly Dictionary<string, string> FieldWords = new() { ["land"] = "the land", ["craft"] = "the crafts", ["sea"] = "roads and sea", ["state"] = "the city" };

    private void SchoolTile(string field, float x, float y, float height)
    {
        var m = State.Masters;
        var stands = Masteries.All.FirstOrDefault(a => a.Field == field && m.Founded.ContainsKey(a.Id));
        var open = Masteries.Learnt(State, field);
        var rank = stands is null ? 0 : m.Rank(stands.Id);
        var busy = stands is not null && m.Now == stands.Id;
        var share = busy && rank < Masteries.Ranks ? (float)Math.Clamp(1 - m.Left(stands!.Id) / Masteries.Cost[rank], 0, 1) : -1;
        var tile = main.Add(new WorkTile { Chosen = study == "school:" + field, Share = share }).At(x, y, 262, height);
        tile.TooltipText = open || stands is not null ? "" : $"When the scholars know everything about {FieldWords[field]}, the city can found a school of its own.";
        tile.Pressed += () => { Sound.Play("slip", -6); study = "school:" + field; Refresh(); };
        tile.Add(new Ornament
        {
            Paint = o => { for (var i = 0; i < Masteries.Ranks; i++) o.DrawDiamond(new(12 + i * 13, 19), 9, i < rank ? Ui.Gold : new Color("6d5d45", open ? .8f : .4f)); }
        }).FullRect();
        tile.Add(Ui.Text(stands is null ? "A school of our own" : Works.Say(stands.Title), "AI", 15, stands is not null ? Ui.Gold : Ui.Cream, open || stands is not null ? 1 : .5f)).At(52, 8, stands is null ? 140 : 204, 22).ClipText = true;
        if (stands is null) tile.Add(Ui.Text(open ? "choose" : "later", "FR", 12, open ? Ui.Gold : Ui.Dim, 1, HorizontalAlignment.Right)).At(192, 11, 62, 16);
    }

    private void FillField(string field)
    {
        var card = BuildScreen.Card(main, new(0, 426, 700, 200), true);
        var m = State.Masters;
        var pair = Masteries.All.Where(a => a.Field == field).ToArray();
        card.Add(new Ornament { Paint = o => o.DrawLine(new(350, 20), new(350, 180), Ui.RuleColor.A(.3f), Ui.Hair) }).FullRect();
        for (var i = 0; i < pair.Length; i++)
        {
            var a = pair[i];
            var x = 22f + i * 346;
            var lost = m.Founded.ContainsKey(Masteries.Other(a.Id).Id);
            var stands = m.Founded.ContainsKey(a.Id);
            var rank = m.Rank(a.Id);
            var light = lost ? .45f : 1;
            card.Add(Ui.Text(Works.Say(a.Title), "AB", 20, stands ? Ui.Gold : Ui.Cream, light)).At(x, 10, 312, 28).ClipText = true;
            card.Add(new Ornament { Paint = o => { for (var r = 0; r < Masteries.Ranks; r++) o.DrawDiamond(new(x + 262 + r * 18, 112), 12, r < rank ? Ui.Gold : new Color("6d5d45", lost ? .3f : .7f)); } }).FullRect();
            var text = BuildScreen.Rich(Works.Say(a.Text), 13, 306, Soft);
            text.Modulate = new(1, 1, 1, light);
            card.Add(text).At(x, 38, 308, 40);
            card.Add(Ui.Text(rank == 0 ? $"Each rank: {Masteries.Effect(a.Id, 1)}" : $"Now: {Masteries.Effect(a.Id, rank)}", "FR", 13, rank > 0 ? Leaf : Ui.Dim, light)).At(x, 82, 308, 18).ClipText = true;
            var pay = rank >= Masteries.Ranks ? $"Earns {Masteries.Earns(a.Id)} akçe a week" : rank > 0 ? $"Costs {a.Weekly * rank} akçe a week" : $"Costs {a.Weekly} a week each. Famous, it earns {Masteries.Earns(a.Id)}";
            if (m.Raised.GetValueOrDefault(a.Id) is > 0 and var more) pay += $", and {more} for its master";
            card.Add(Ui.Text(pay, "FR", 13, Ui.Dim, light)).At(x, 102, 246, 18).ClipText = true;
            if (lost) { card.Add(Ui.Text("It will never be founded here", "AI", 16, Ui.Dim)).At(x, 144, 308, 26); continue; }
            card.Add(EchoChips.Of(State, Echo.Says(State, new("mastery", a.Id)), 22)).At(x, 128, 150, 50);
            if (rank > 0 && (rank < Masteries.Ranks || m.Raised.ContainsKey(a.Id)))
                card.Add(new TextItem { Text = "Send some masters home", NormalFont = "AI", SelectedFont = "AI", NormalSize = 14, SelectedSize = 14, NormalColor = Ui.Gold, NormalAlpha = 1, SelectedColor = Ui.Cream, RuleOnHover = false,
                    TooltipText = $"The school loses a rank. Saves {Math.Max(0, m.Pay(a.Id) - a.Weekly * (rank - 1)) + m.Raised.GetValueOrDefault(a.Id)} akçe a week." }).At(x, 160, 146, 20).Pressed += () => Order?.Invoke(new("mastery", a.Id, Choice: "shrink"));
            var why = m.Blocker(State, a.Id);
            var weeks = Weeks((int)Math.Ceiling(m.Left(a.Id) / Works.Thought(State)));
            card.Add(new GoldButton
            {
                Text = rank >= Masteries.Ranks ? "Famous" : m.Now == a.Id ? weeks : stands ? $"Go on, {weeks}" : $"Found it, {weeks}", Disabled = why is not null,
                TooltipText = why is not null ? Works.Say(why) : stands ? "" : Works.Say($"For good. {Masteries.Other(a.Id).Title} can never be founded afterwards."),
            }).At(x + 150, 138, 158, 42).Pressed += () => Order?.Invoke(new("mastery", a.Id));
        }
    }
}
