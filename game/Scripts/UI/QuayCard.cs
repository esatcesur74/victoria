using Godot;
using Sim.Core;
using Sim.Economy;

namespace Victoria.UI;

/// The one berth of the new quay: three offers side by side below the harbour they are about.
public partial class QuayCard : Control
{
    public SimState State = null!;
    public Action<string>? Choose;
    public Action? Later;

    private sealed record Offer(string Name, string Who, string Portrait, string Closes, string Button);
    private static readonly Dictionary<string, Offer> Offers = new()
    {
        ["venice"] = new("Venice", "the consul", "konsolos", "The Dutch never get a berth in Izmir.", "Give it to Venice"),
        ["amsterdam"] = new("The Dutch", "a merchant who waits for 1612", "tuccarlar", "Venice never gets a berth. You wait twelve years for the gain.", "Keep it for the Dutch"),
        ["local"] = new("Local owners", "the guild warden", "loncalar", "Neither foreign fleet ever gets a berth.", "Keep it for the city"),
    };
    private static readonly Dictionary<string, string> Places = new() { ["venice"] = "Trade with Venice", ["amsterdam"] = "Trade with Amsterdam", ["istanbul"] = "Trade with Istanbul" };

    public override void _Ready()
    {
        this.FullRect();
        MouseFilter = MouseFilterEnum.Stop;
        // The harbour stays in sight above; the dark rises only where the words stand.
        var gradient = new Gradient { Offsets = [0, .34f, .56f, 1], Colors = [new("0d0805", .1f), new("0d0805", .1f), new("0d0805", .82f), new("0d0805", .94f)] };
        this.Add(new TextureRect { Texture = new GradientTexture2D { Gradient = gradient, FillFrom = new(0, 0), FillTo = new(0, 1), Width = 8, Height = 256 },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = MouseFilterEnum.Ignore }).FullRect();
        var page = this.Frame(.5f);
        page.Add(Ui.Panel()).At(150, 318, 1300, 632);
        var top = page.Add(BuildScreen.Caps("A decision for the whole century")).At(500, 352, 600, 16);
        top.HorizontalAlignment = HorizontalAlignment.Center;
        page.Add(Ui.Text("Who gets the quay?", "AB", 36, Ui.Cream, 1, HorizontalAlignment.Center)).At(400, 368, 800, 48);
        page.Add(new Ornament { Paint = o => o.DrawDiamondRule(new(800, 428), 190, 8, .7f, 10) }).FullRect();
        page.Add(Ui.Text("The new quay has room for one privileged fleet. Three men have come with three offers. Only one of them can stay.", "AI", 17, Ui.Dim, 1, HorizontalAlignment.Center)).At(300, 440, 1000, 24);
        for (var i = 0; i < CityWorks.Paths.Length; i++) Fill(page, 206 + i * 404, CityWorks.Paths[i]);

        var weeks = Math.Max(0, State.Works.Began + CityWorks.QuayCloses - State.Week);
        page.Add(Ui.Image("Icons/warning.png")).At(424, 875, 22, 22);
        page.Add(Ui.Text($"This cannot be undone. The offer ends in {(weeks == 1 ? "1 week" : $"{weeks} weeks")}. If you choose nobody, you lose 3 reputation and the chance.", "FR", 14, Ui.Cream, .9f)).At(456, 877, 760, 20);
        var later = page.Add(new TextItem { Text = "Decide later  ›", NormalFont = "AI", SelectedFont = "AI", NormalSize = 16, SelectedSize = 16,
            NormalColor = Ui.Gold, SelectedColor = Ui.Cream, NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Right }).At(1200, 875, 190, 22);
        later.Pressed += () => Later?.Invoke();
    }

    private void Fill(Control page, float x, QuayPath path)
    {
        var offer = Offers[path.Id];
        var card = BuildScreen.Card(page, new(x, 478, 380, 384), true);
        card.Add(new Medallion { Picture = Ui.Tex($"Portraits/{offer.Portrait}.png"), Ring = Ui.Gold }.At(22, 16, 58, 58));
        card.Add(Ui.Text(offer.Name, "AB", 22, Ui.Cream)).At(96, 18, 270, 30);
        card.Add(Ui.Text(offer.Who, "AI", 15, Ui.Dim)).At(96, 46, 270, 20);
        var y = 84f;
        void Row(string text, string value, bool good)
        {
            card.Add(Ui.Fill(Ui.RuleColor.A(.28f))).At(22, y, 336, 1);
            card.Add(Ui.Text(text, "FR", 14, Ui.Cream, .9f)).At(22, y + 7, 250, 20);
            card.Add(Ui.Text(value, "FS", 16, good ? new Color("b9d19c") : new Color("e58a80"), 1, HorizontalAlignment.Right)).At(258, y + 5, 100, 22);
            y += 33;
        }
        foreach (var (route, factor) in path.Routes)
            Row(Places[route] + (route == "amsterdam" ? ", from 1612" : ""), $"{(factor > 1 ? "+" : "−")}{Math.Abs(factor - 1) * 100:0}%", factor > 1);
        foreach (var (estate, opinion) in path.Opinion)
            Row(Lexicon.Estate(estate, State.Defs), $"{(opinion > 0 ? "+" : "−")}{Math.Abs(opinion)}", opinion > 0);
        y = 258;
        card.Add(new Ornament
        {
            Paint = o =>
            {
                var tone = new Color("7a2028");
                o.DrawPolygon([new(0, 0), new(336, 0), new(336, 56), new(0, 56)], [tone.A(.5f), tone.A(.1f), tone.A(.1f), tone.A(.5f)]);
                o.DrawRect(new Rect2(0, 0, 2, 56), new("c0564f"));
            }
        }).At(22, y, 336, 56);
        card.Add(BuildScreen.Rich($"[color=#ffb9ad][b]Closes for good.[/b][/color] {offer.Closes}", 13, 308, new Color("eed3cb"))).At(36, y + 9, 312, 42);
        var reason = State.Works.QuayBlocker(State, path.Id);
        var go = card.Add(new GoldButton { Text = offer.Button, Disabled = reason is not null, TooltipText = reason ?? "" }).At(22, 326, 336, 42);
        go.Pressed += () => Choose?.Invoke(path.Id);
    }
}
