namespace Sim.Economy;

public static class Production
{
    public static double ShortageFactor(double sell, double buy) => buy <= 0 ? 1 : Math.Clamp(sell / buy / .5, 0, 1);
}
