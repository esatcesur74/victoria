namespace Sim.Core;

public sealed class WeekClock
{
    private readonly double period;
    private double elapsed;

    public WeekClock(double secondsPerWeek)
    {
        if (secondsPerWeek is not (1 or 3 or 6))
            throw new ArgumentOutOfRangeException(nameof(secondsPerWeek));
        period = secondsPerWeek;
    }

    public bool Step(double seconds, int speed, bool running)
    {
        if (!running) return false;
        if (speed is not (1 or 2 or 4)) throw new ArgumentOutOfRangeException(nameof(speed));
        if (!double.IsFinite(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        elapsed += seconds * speed;
        if (elapsed < period) return false;
        elapsed -= period;
        return true;
    }

    /// Part of the current week already gone, 0 to 1.
    public double Progress => Math.Min(1, elapsed / period);

    public void Reset() => elapsed = 0;
}
