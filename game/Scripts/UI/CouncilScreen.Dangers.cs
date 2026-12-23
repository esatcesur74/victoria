using Godot;
using Sim.Core;
using Sim.Economy;
using Sim.Integration;
using Sim.Politics;

namespace Victoria.UI;

/// What may come from outside: one column for each danger with what the city keeps ready against it,
/// above it the danger that is on its way now, below it what happened before.
public partial class CouncilScreen
{
    private void FillDangers()
    {
        var d = State.Dangers;
        var coming = d.Coming != "";
        var head = BuildScreen.Card(main, new(0, 0, 1080, 104), coming);
        head.Add(BuildScreen.Disc(coming ? Dangers.Of(d.Coming).Icon : "tower", 60, coming)).At(22, 22);
        head.Add(Ui.Text(coming ? Dangers.Of(d.Coming).News : "The horizon is empty", "AB", 25, coming ? Rose : Ui.Cream)).At(104, 14, 500, 34);
        head.Add(BuildScreen.Rich(coming ? d.Text(State) : "Nothing threatens the city this week. What you build up now decides what the next bad year costs.", 15, 690, Soft)).At(104, 50, 700, 46);
        if (coming)
        {
            head.Add(Ui.Text(Weeks(d.Strikes - State.Week), "AB", 28, Ui.Cream, 1, HorizontalAlignment.Right)).At(820, 16, 236, 38);
            head.Add(Ui.Text(d.Answer == "" ? "it waits for your answer" : "your orders are given", "AI", 15, d.Answer == "" ? Rose : Leaf, 1, HorizontalAlignment.Right)).At(820, 56, 236, 22);
        }
        for (var i = 0; i < Dangers.All.Length; i++) DangerColumn(Dangers.All[i], new(i * 273, 120, 261, 338));

        main.Add(BuildScreen.Caps("What came before")).At(4, 474, 300, 16);
        if (d.Past.Count == 0) main.Add(Ui.Text("Nothing yet. No city stays lucky.", "AI", 16, Ui.Dim)).At(4, 498, 600, 24);
        var y = 494f;
        foreach (var p in d.Past.Take(4))
        {
            main.Add(Ui.Image($"Icons/{Dangers.Of(p.Kind).Icon}.png")).At(4, y + 3, 20, 20);
            main.Add(Ui.Text($"{State.StartYear + Math.Max(0, p.Week - 1) / 52}", "AB", 16, p.Harm >= Dangers.Serious ? Rose : p.Harm < Dangers.Light ? Leaf : Ui.Gold)).At(36, y + 1, 54, 24);
            main.Add(Ui.Text(p.Text, "FR", 14, Soft)).At(92, y + 4, 980, 20).ClipText = true;
            y += 34;
        }
    }

    private void DangerColumn(Danger danger, Rect2 at)
    {
        var d = State.Dangers;
        var level = d.Level(danger.Id);
        var card = BuildScreen.Card(main, at, d.Coming == danger.Id);
        card.Add(BuildScreen.Disc(danger.Icon, 44, d.Coming == danger.Id)).At(18, 16);
        card.Add(Ui.Text(danger.Title, "AB", 21, Ui.Cream)).At(74, 14, 180, 28);
        card.Add(Ui.Text(danger.Guard, "AI", 15, Ui.Gold)).At(74, 40, 180, 20);
        card.Add(BuildScreen.Rich(danger.GuardText, 14, 222, Soft)).At(20, 72, 226, 42);
        card.Add(new Ornament
        {
            Paint = o => { for (var i = 0; i < Dangers.MostLevels; i++) o.DrawDiamond(new(32 + i * 26, 128), 15, i < level ? Ui.Gold : new Color("6d5d45", .5f)); }
        }).FullRect();
        card.Add(Ui.Text(level == 0 ? "nothing ready" : level == Dangers.MostLevels ? "all that can be done" : $"{level} of {Dangers.MostLevels}", "FS", 13, level == 0 ? Rose : Leaf, 1, HorizontalAlignment.Right)).At(110, 119, 132, 18);

        // Hunger is met with grain, the others by keeping harm out.
        if (danger.Id == "hunger")
            card.Add(BuildScreen.Rich("Opened and emptied when a harvest fails.", 13, 222, Ui.Dim)).At(20, 146, 226, 40);
        else
        {
            var through = d.Through(State, danger.Id);
            card.Add(new Bar { Share = (float)Math.Clamp(through, 0, 1), Low = through >= .7, Middling = through >= .4 }).At(20, 152, 222, 6);
            card.Add(Ui.Text($"{Math.Min(100, through * 100):0}% of the harm gets through", "FR", 13, through >= .7 ? Rose : through >= .4 ? Ui.Gold : Leaf)).At(20, 162, 226, 18);
        }
        for (var i = 0; i < 2; i++)
        {
            var what = i == 0 ? "more" : "less";
            var why = d.Blocker(State, danger.Id, what);
            var y = 194 + i * 72;
            card.Add(EchoChips.Of(State, why is null || i == 0 ? Echo.Says(State, new("ready", danger.Id, Choice: what)) : [], 20)).At(20, y, 226, 22);
            var text = i == 1 ? "Send them away" : level >= Dangers.MostLevels ? "Nothing more to do" : why is not null && why.StartsWith("First") ? "Needs a study" : $"Prepare, {d.LevelCost(State, danger.Id):N0} akçe";
            var go = card.Add(new GoldButton { Text = text, Disabled = why is not null && !why.StartsWith("First"), TooltipText = why ?? (i == 0 ? $"{Dangers.WeeklyKeep * (level + 1):0} akçe more every week" : "Saves their weekly pay. What it cost is lost") }).At(18, y + 24, 225, 38);
            var needs = i == 0 && why is not null && why.StartsWith("First");
            go.Pressed += () => { if (needs) { Sound.Play("page_1", -8); (tab, study) = (2, danger.Study); Refresh(); } else Order?.Invoke(new("ready", danger.Id, Choice: what)); };
        }
    }
}
