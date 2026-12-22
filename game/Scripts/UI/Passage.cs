using Godot;

namespace Victoria.UI;

/// Lies between the map and the interface. Clouds gather round the view near the limit of its zoom; travelling
/// rushes towards a point, passes through the colour of the sea and settles on the other view.
public partial class Passage : ColorRect
{
    private readonly ShaderMaterial paint = new();
    private float cloud;
    public bool Travelling { get; private set; }
    /// Told how much of the lower interface may still be seen, 1 at rest and 0 on the way.
    public Action<float>? Dim;

    public Passage()
    {
        paint.Shader = GD.Load<Shader>("res://Art/passage.gdshader");
        Material = paint;
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// 0 is a clear sky, 1 leaves a round opening. Costs nothing while the sky is clear.
    public void Gather(float value)
    {
        value = Mathf.Clamp(value, 0, 1);
        if (Travelling || Mathf.IsEqualApprox(value, cloud)) return;
        Cloud(value);
        Visible = value > .002f;
    }

    private void Cloud(float value)
    {
        cloud = value;
        paint.SetShaderParameter("cloud", value);
    }

    public void Travel(bool outward, Action change, Vector2? towards = null) =>
        Travel(outward, () => { change(); return Task.CompletedTask; }, towards);

    /// The far view may take a while to build; the sea colour stays until it is complete.
    public async void Travel(bool outward, Func<Task> change, Vector2? towards = null)
    {
        if (Travelling) return;
        Travelling = true;
        if (!Motion.On)
        {
            Cloud(0);
            Visible = false;
            await Finish(change);
            Travelling = false;
            return;
        }
        Visible = true;
        MouseFilter = MouseFilterEnum.Stop;
        Sound.Play("travel", -4);
        var way = outward ? 1f : -1f;
        var goal = towards is { } at ? (at / GetViewportRect().Size).Clamp(new Vector2(.2f, .2f), new Vector2(.8f, .8f)) : new Vector2(.5f, .5f);
        paint.SetShaderParameter("centre", goal);
        Amount(0, way);
        var from = cloud;
        var tween = CreateTween();
        // The clouds close first, then the rush begins and tears them open again.
        tween.TweenMethod(Callable.From<float>(Cloud), from, outward ? Mathf.Max(from, .8f) : from, outward && from < .8f ? .30 : .12).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
        if (Dim != null) tween.Parallel().TweenMethod(Callable.From<float>(v => Dim(v)), 1f, 0f, .22);
        tween.TweenMethod(Callable.From<float>(a => Amount(a, way)), 0f, 1f, .44).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
        await ToSignal(tween, Tween.SignalName.Finished);
        await Finish(change);
        Cloud(0);
        Dim?.Invoke(0);
        // The first frame of the other view can be slow; hold the sea colour until it is there.
        tween = CreateTween();
        tween.TweenInterval(.10);
        tween.TweenMethod(Callable.From<float>(a => Amount(a, -way)), 1f, 0f, .85).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        if (Dim != null) tween.Parallel().TweenMethod(Callable.From<float>(v => Dim(v)), 0f, 1f, .5).SetDelay(.3);
        tween.TweenCallback(Callable.From(() =>
        {
            Travelling = Visible = false;
            MouseFilter = MouseFilterEnum.Ignore;
        }));
    }

    private static async Task Finish(Func<Task> change)
    {
        try { await change(); }
        catch (Exception error) { GD.PushError(error.ToString()); }
    }

    /// Holds one moment of the journey, for pictures.
    public void Pose(float clouds, float amount, bool outward)
    {
        Cloud(clouds);
        Amount(amount, outward ? 1 : -1);
        Visible = clouds > 0 || amount > 0;
    }

    private void Amount(float value, float way)
    {
        paint.SetShaderParameter("amount", value);
        paint.SetShaderParameter("way", way);
    }
}
