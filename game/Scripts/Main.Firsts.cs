using Godot;
using Sim.Core;
using Sim.Integration;
using Sim.Politics;
using Victoria.UI;

namespace Victoria;

/// One thing at a time: pages join the menu when there is something to do on them, and a note at the lower right
/// says what a new page is for, what the last decision changed, and where a sudden sum of money came from.
public partial class Main
{
    private sealed record Note(string Kicker, string Title, string Text, (string Icon, string Text, int Good)[] Lines, Reaction[] Felt, Action? Go);

    private const float NoteWide = 356, NoteSeconds = 14;
    private readonly HashSet<string> opened = [];
    private readonly Queue<Note> notes = new();
    private Control noteCard = null!;
    private double noteTime;
    private double tithed = -1;
    private int titheYear;

    /// The guide can be switched off in the settings; then every page is there from the first day.
    private bool Shown(string page) => opened.Contains(page) || !Preferences.On("guide") || Primer.Open(state, page);

    private void BuildNote()
    {
        noteCard = right.Add(new Control { Visible = false, MouseFilter = MouseFilterEnum.Stop, TooltipText = "Click to put it away" }).At(1228, 600, NoteWide, 200);
        noteCard.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true }) { Sound.Play("slip", -4); PutAway(); } };
    }

    /// A new or a loaded game: what is open already needs no word.
    private void ResetNotes()
    {
        opened.Clear();
        notes.Clear();
        noteCard.Visible = false;
        (tithed, titheYear) = (-1, 0);
        foreach (var lesson in Primer.Lessons) if (Shown(lesson.Page)) opened.Add(lesson.Page);
    }

    /// Called after every refresh.
    private void CheckNotes()
    {
        if (!state.Works.Enabled || front != null) return;
        foreach (var lesson in Primer.Lessons)
        {
            if (opened.Contains(lesson.Page) || !Shown(lesson.Page)) continue;
            opened.Add(lesson.Page);
            if (lesson.Page is "trade" or "estates") continue; // They come together with a page that says enough.
            notes.Enqueue(new("A new page", lesson.Title, lesson.Text, [], [], () => OpenLesson(lesson.Page)));
        }
        Harvest();
        if (!noteCard.Visible && !Covering) NextNote();
    }

    private void OpenLesson(string page)
    {
        if (page.StartsWith("council/")) ShowCouncil(true, page["council/".Length..]);
        else if (page == "council") ShowCouncil(true, "people");
        else Open(page);
    }

    /// The tithe of the harvest is most of the year's money and comes within a few weeks. It is told once it stops coming.
    private void Harvest()
    {
        if (state.CashBook.Years.LastOrDefault() is not { } book) return;
        var now = book.Flows.GetValueOrDefault("tax:tithe");
        if (tithed < 0 || titheYear != book.Number) { (tithed, titheYear) = (now, book.Number); return; }
        var (came, late) = (now - tithed, tithed >= 5_000);
        tithed = now;
        if (came < 5_000 || state.Week >= state.Works.Began + 156) return;
        var spent = Math.Max(1, -book.Flows.Where(f => f.Key is "wages" or "governance").Sum(f => f.Value) / Math.Max(1, state.WeekOfYear));
        notes.Enqueue(new("The treasury", late ? "The tithe of the late harvest is in" : "The tithe of the harvest is in",
            (late ? "Nothing large comes in now until next summer." : "This is most of what the city earns in a year.") + $" Wages and upkeep take about {spent:N0} akçe every week.",
            [("chest", $"+{came:N0} akçe", 1)], [], () => Open("budget")));
    }

    /// What an answer changed at once. What it brings later is written under the answer itself.
    private void Tell(string answer, Reckoning before, Reaction[] felt)
    {
        if (!state.Works.Enabled) return;
        var bracket = answer.EndsWith(')') ? answer.LastIndexOf(" (", StringComparison.Ordinal) : -1;
        var (title, text) = bracket > 0 ? (answer[..bracket], answer[(bracket + 2)..^1]) : (answer, "");
        if (text != "") text = char.ToUpperInvariant(text[0]) + text[1..].TrimEnd('.') + ".";
        static string Signed(double x, string form) => (x > 0 ? "+" : "−") + Math.Abs(x).ToString(form);
        var lines = before.After(state).Select(l => l.Kind switch
        {
            "treasury" => ("chest", $"Treasury {Signed(l.Change, "N0")} akçe, now {l.Now:N0}", Math.Sign(l.Change)),
            "debt" => ("coins", $"Debt {Signed(l.Change, "N0")} akçe, now {l.Now:N0}", -Math.Sign(l.Change)),
            "reputation" => ("laurel", $"Reputation {Signed(l.Change, "0")}, now {l.Now:0}", Math.Sign(l.Change)),
            "currency" => ("scales", $"Value of the akçe {Signed(l.Change * 100, "0")}%", Math.Sign(l.Change)),
            _ => ("globe", $"{Sim.Trade.ForeignMarkets.Get(l.Id).Name} {Signed(l.Change, "0")}, now {l.Now:0}", Math.Sign(l.Change)),
        }).Take(5).ToArray();
        if (lines.Length == 0 && felt.Length == 0 && text == "") text = "Nothing changes today. What comes of it shows in the weeks ahead.";
        // The newest decision comes first; an older note that nobody read makes room for it.
        var note = new Note("You decided", title, text, lines, felt, null);
        if (!Covering) { ShowNote(note); return; }
        // Under a page only the last decision waits to be told; the page itself shows the rest.
        var others = notes.Where(n => n.Kicker != note.Kicker).ToArray();
        notes.Clear();
        notes.Enqueue(note);
        foreach (var other in others) notes.Enqueue(other);
    }

    /// A full page lies over the city.
    private bool Covering => build.Visible || council.Visible || abroad.Visible || family.Visible || map.Visible;

    private void NextNote() { if (notes.TryDequeue(out var next)) ShowNote(next); }

    private void PutAway()
    {
        Motion.Hide(noteCard);
        noteTime = NoteSeconds;
    }

    private void ShowNote(Note note)
    {
        foreach (var child in noteCard.GetChildren()) { noteCard.RemoveChild(child); child.QueueFree(); }
        var sheet = noteCard.Add(Ui.Panel());
        var y = 26f;
        noteCard.Add(BuildScreen.Caps(note.Kicker)).At(30, y, 296, 16);
        y += 20;
        Label Wrapped(string text, string font, int size, Color color, float alpha = 1)
        {
            var label = Ui.Text(text, font, size, color, alpha, HorizontalAlignment.Left, 0, false);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            noteCard.Add(label);
            var tall = Ui.Font(font).GetMultilineStringSize(text, HorizontalAlignment.Left, 296, size).Y + 4;
            label.At(30, y, 296, tall);
            y += tall;
            return label;
        }
        Wrapped(note.Title, "AB", 20, Ui.Cream);
        y += 2;
        if (note.Text != "") { Wrapped(InTown(note.Text), "FR", 14, Ui.Dim); y += 6; }
        foreach (var (icon, text, good) in note.Lines)
        {
            noteCard.Add(Ui.Image($"Icons/{icon}.png")).At(30, y + 1, 18, 18);
            noteCard.Add(Ui.Text(text, "FS", 14, good > 0 ? Ui.Green : good < 0 ? Ui.Red : Ui.Dim)).At(56, y, 272, 20);
            y += 23;
        }
        if (note.Felt.Length > 0) { noteCard.Add(EchoChips.Of(state, note.Felt, 24)).At(30, y + 2, 300, 26); y += 32; }
        if (note.Go is { } go)
        {
            var link = noteCard.Add(new TextItem { Text = "Open it  ›", NormalFont = "AI", SelectedFont = "AI", NormalSize = 16, SelectedSize = 16, NormalColor = Ui.Gold,
                SelectedColor = Ui.Cream, NormalAlpha = 1, RuleOnHover = false, Alignment = HorizontalAlignment.Right }).At(206, y, 120, 22);
            link.Pressed += () => { PutAway(); go(); };
            y += 24;
        }
        var high = y + 24;
        noteCard.Size = new(NoteWide, high);
        sheet.At(0, 0, NoteWide, high);
        noteTime = 0;
        Motion.Show(noteCard, new(1228, 836 - high), new(30, 0));
    }

    /// A note stays while a card or a page lies over the city: the player has not seen it yet.
    private void UpdateNote(double delta)
    {
        if (!noteCard.Visible) return;
        if (promptCard != null || crisis != null || Covering || notes.Count == 0 && state.Paused) return;
        noteTime += delta;
        if (noteTime > NoteSeconds && noteTime - delta <= NoteSeconds) { PutAway(); NextNote(); }
    }
}
