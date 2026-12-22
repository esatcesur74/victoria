using Sim.Core;

namespace Sim.Trade;

// Analysis of an existing all-in quote, never a second transfer.
// Labour, haulage and brokerage are supplied estimates, not new simulation taxes.
public sealed record DeliveryCost(CityShipment Offer, decimal Materials, decimal Labour,
    decimal Tax, decimal Freight, decimal Brokerage)
{
    public decimal Expenses => Materials + Labour + Tax + Freight + Brokerage;
    public decimal Margin => Offer.Price - Expenses;

    public static DeliveryCost? Estimate(SimState s, string cityId, decimal wagePerUnit,
        decimal freightPerUnitWeek, decimal brokerRate, long budget = long.MaxValue)
    {
        if (wagePerUnit < 0 || freightPerUnitWeek < 0 || brokerRate is < 0 or > 1)
            throw new ArgumentException("Maliyet veya aracı oranı geçersiz.");
        var offer = s.Network.Quote(s, cityId, true, budget);
        if (offer == null) return null;
        var city = s.Cities[cityId];
        // Market price already reflects imported scarcity. Road savings enter only through arrival.
        decimal raw = (decimal)city.Goods[city.Material].Price * (decimal)city.InputPerUnit;
        return new(offer, raw * offer.Quantity, wagePerUnit * offer.Quantity,
            offer.Price * (decimal)city.TurnoverTaxRate(),
            freightPerUnitWeek * offer.Quantity * (offer.Arrival - s.Week),
            offer.Price * brokerRate);
    }
}
