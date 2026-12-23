using Godot;
using Victoria.UI;
using GranaryRelief = Sim.Events.GranaryRelief;

namespace Victoria;

/// The event card: ragged dark sheet, paused ribbon, speaker, painting and box-less options.
public partial class Main
{
    private static readonly string[] Numerals = ["I", "II", "III", "IV", "V", "VI"];

    private string? shownEvent;

    /// Takes an answer to the event and says what it changed.
    private void Choose(string label, int option)
    {
        var before = Sim.Integration.Reckoning.Before(state);
        var moods = state.Estates.ToDictionary(e => e.Key, e => e.Value.Satisfaction);
        Act(new("event_option", Value: option));
        if (state.PendingEvent is null) Tell(label, before, [.. state.Estates.Select(e => new Sim.Politics.Reaction(e.Key, e.Value.Satisfaction - moods.GetValueOrDefault(e.Key, e.Value.Satisfaction))).Where(r => Math.Abs(r.Points) >= .5)]);
    }

    private void ShowCrisis()
    {
        if (crisis is not null) { RemoveChild(crisis); crisis.QueueFree(); crisis = null; }
        if (state.PendingEvent is null) { shownEvent = null; return; }
        var e = state.Defs.Events[state.PendingEvent];
        Lexicon.Events.TryGetValue(e.Id, out var english);

        crisis = new Control { ZIndex = 20, MouseFilter = MouseFilterEnum.Stop };
        AddChild(crisis);
        crisis.FullRect();
        var arriving = shownEvent != state.PendingEvent;
        shownEvent = state.PendingEvent;
        crisis.Add(Ui.Fill(new Color(0.03f, 0.02f, 0.015f, .55f))).FullRect();
        var card = crisis.Frame(.5f).Add(new Control { MouseFilter = MouseFilterEnum.Ignore });
        var sheet = card.Add(Ui.Panel());

        card.Add(Ui.Text(english?.Title ?? e.Title, "AB", 30, Ui.GoldLight, 1, HorizontalAlignment.Center)).At(40, 36, 760, 41);
        card.Add(new Ornament { Paint = o => o.DrawDiamondRule(new(420, 82), 166, 8, .7f, 10) }).At(0, 0, 840, 100);

        var options = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        options.AddThemeConstantOverride("separation", 4);
        var compact = e.Id == "bad_harvest" && GranaryRelief.Available(state) != null;
        var art = compact ? 180f : 250f;
        var shift = 250 - art;
        var slot = card.Add(new Control { ClipContents = true, MouseFilter = MouseFilterEnum.Ignore }).At(44, 108, 200, art);
        slot.Add(new Ornament
        {
            Paint = o =>
            {
                o.DrawPolygon([new(0, 0), new(200, 0), new(200, art), new(0, art)],
                    [new("3d2e1f"), new("3d2e1f"), new("120d0a"), new("120d0a")]);
            }
        }).At(0, 0, 200, art);
        var glow = new Gradient();
        glow.SetColor(0, new Color("a8743c", .55f));
        glow.SetColor(1, new Color("a8743c", 0));
        slot.Add(new TextureRect { Texture = new GradientTexture2D { Gradient = glow, Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new(.5f, .5f), FillTo = new(1, .5f), Width = 128, Height = 128 },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = MouseFilterEnum.Ignore }).At(-40, -10, 280, 260);
        var portrait = $"Characters/{e.Id}.png";
        if (!ResourceLoader.Exists("res://Art/UI/" + portrait)) portrait = "Characters/steward.png";
        var speaker = slot.Add(Ui.Image(portrait, true)).At(0, 0, 200, art);
        speaker.TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        card.Add(Ui.Text(english?.Speaker ?? "The Kethüda", "AB", 19, Ui.Cream, 1, HorizontalAlignment.Center)).At(44, 366 - shift, 200, 26);
        card.Add(Ui.Text(english?.Role ?? "Steward of the City", "AI", 14, Ui.Dim, .75f, HorizontalAlignment.Center)).At(44, 390 - shift, 200, 19);

        card.Add(Ui.Image("Paintings/event.jpg", true)).At(272, 108, 524, art + 6);
        var text = state.PendingEventVariant is null && english != null ? english.Body : Sim.Events.EventEngine.PendingText(state);
        var body = Ui.Text(text, "AR", 16, Ui.Dim, 1, HorizontalAlignment.Left, 0, false);
        body.AutowrapMode = TextServer.AutowrapMode.WordSmart; // before it joins the card, or a long line keeps its full width
        card.Add(body.At(272, 376 - shift, 524, 69));
        card.Add(Ui.Fill(Ui.RuleColor.A(.35f))).At(40, 452 - shift, 760, Ui.Thin);

        for (var i = 0; i < e.Options.Count; i++)
        {
            var chosen = i;
            var label = english != null && i < english.Options.Length ? english.Options[i] : e.Options[i].Label;
            var row = options.Add(new GlowRow { CustomMinimumSize = new(760, 56), Name = $"Option_{i}" });
            var numeral = row.Add(Ui.Text(Numerals[Math.Min(i, Numerals.Length - 1)], "AB", 18, new("a8553f"))).At(16, 8, 30, 24);
            var title = row.Add(Ui.Text(label, "AR", 21, Ui.Dim, .85f)).At(52, 4, 690, 29);
            var chips = row.Add(new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore }).At(52, 32, 690, 18);
            chips.AddThemeConstantOverride("separation", 6);
            foreach (var (name, value, tone) in Lexicon.Effects(e.Options[i], state.Defs))
            {
                chips.Add(new Ornament { CustomMinimumSize = new(9, 16), Paint = o => o.DrawDiamond(new(4, 9), 5, new("8a7048")) });
                chips.Add(Ui.Text(name, "FR", 13, Ui.Dim, .8f, HorizontalAlignment.Left, 0, false));
                chips.Add(Ui.Text(value, "FS", 13, tone > 0 ? Ui.Green : tone < 0 ? Ui.Red : Ui.Dim, 1, HorizontalAlignment.Left, 0, false));
                chips.Add(new Control { CustomMinimumSize = new(10, 0), MouseFilter = MouseFilterEnum.Ignore });
            }
            row.HoverChanged = lit =>
            {
                Ui.Style(title, lit ? "AB" : "AR", 21, lit ? Ui.Cream : Ui.Dim, lit ? 1 : .85f);
                numeral.AddThemeColorOverride("font_color", new Color(lit ? "d9786a" : "a8553f"));
            };
            row.Pressed += () => { Sound.Play("seal", -6); Choose(label, chosen); };
        }
        if (e.Id == "bad_harvest") AddGranaryOptions(options);

        var height = options.GetCombinedMinimumSize().Y;
        var visible = Math.Min(height, 340);
        var scroll = card.Add(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }).At(40, 464 - shift, 776, visible);
        scroll.AddChild(options);
        var cardHeight = 464 - shift + visible + 40;
        var top = Math.Max(96, (Ui.H - cardHeight) / 2 + 10);
        card.At(380, top, 840, cardHeight);
        sheet.At(0, 0, 840, cardHeight);
        if (arriving)
        {
            Sound.Play("bell", -9);
            Motion.Show(card, card.Position, new(0, 34));
        }

        var ribbon = card.Add(new Ornament
        {
            Paint = o =>
            {
                o.DrawPolygon([new(0, 0), new(240, 0), new(240, 38), new(0, 38)], [new("8c262b"), new("8c262b"), new("61171c"), new("61171c")]);
                o.DrawRect(new Rect2(.5f, .5f, 239, 37), Ui.Gold.A(.7f), false, Ui.Hair);
            }
        }).At(300, -18, 240, 38);
        ribbon.Add(Ui.Text("Paused", "AB", 19, new("f6e6c4"), 1, HorizontalAlignment.Center)).At(0, 6, 240, 26);
    }
}
