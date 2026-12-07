namespace Sim.Core;

/// <summary>Portable xorshift64* generator; state is part of the save file.</summary>
public sealed class SimRandom
{
    public ulong State { get; set; }
    public SimRandom() : this(1) { }
    public SimRandom(ulong seed) => State = seed == 0 ? 0x9e3779b97f4a7c15UL : seed;
    public double NextDouble()
    {
        var x = State;
        x ^= x >> 12; x ^= x << 25; x ^= x >> 27;
        State = x;
        return (unchecked(x * 2685821657736338717UL) >> 11) * (1.0 / 9007199254740992.0);
    }
}
