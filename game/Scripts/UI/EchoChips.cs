using Godot;
using Sim.Core;
using Sim.Politics;

namespace Victoria.UI;

/// Who gains and who loses by a decision: a small portrait and a signed figure for every estate it moves.
public partial class EchoChips : HBoxContainer
{
    private static readonly Color Glad = new("b9d19c"), Sour = new("e58a80");

    public static EchoChips Of(SimState state, IEnumerable<Reaction> reactions, float size = 24, bool words = false)
    {
        var row = new EchoChips { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 9);
        foreach (var r in reactions)
        {
            var name = Lexicon.Estate(r.Estate, state.Defs);
            var tone = r.Points > 0 ? Glad : Sour;
            var chip = row.Add(new Control { CustomMinimumSize = new(size + (words ? 128 : 27), size), MouseFilter = MouseFilterEnum.Pass, SizeFlagsVertical = SizeFlags.ShrinkCenter,
                TooltipText = $"{name}: {(r.Points > 0 ? "more" : "less")} content, by {Math.Abs(r.Points):0.#}" });
            chip.Add(new Medallion { Picture = Ui.Tex($"Portraits/{Lexicon.Portrait(r.Estate)}.png"), Ring = tone.Darkened(.2f) }.At(0, 0, size, size));
            chip.Add(Ui.Text((words ? name + "  " : "") + (r.Points > 0 ? "+" : "−") + $"{Math.Abs(r.Points):0.#}", "FS", 13, tone)).At(size + 4, size / 2 - 9, words ? 124 : 26, 18);
        }
        return row;
    }
}
