using DormHub.Domain.Common;

namespace DormHub.Domain.Services;

/// <summary>
/// Pure domain service that prices utilities.
/// Electricity uses progressive tiers; water is a flat rate per cubic metre.
/// </summary>
public static class BillingCalculator
{
    public const decimal WaterPricePerM3 = 10_000m;

    private static readonly (decimal UpTo, decimal Price)[] ElectricTiers =
    {
        (50m, 2_000m),
        (100m, 2_500m),
        (decimal.MaxValue, 3_000m)
    };

    public static decimal ElectricityAmount(decimal kwh)
    {
        if (kwh < 0) throw new BusinessRuleException("Electric consumption cannot be negative.");

        decimal remaining = kwh, lower = 0m, total = 0m;
        foreach (var (upTo, price) in ElectricTiers)
        {
            if (remaining <= 0) break;
            var tierSize = upTo == decimal.MaxValue ? remaining : upTo - lower;
            var used = Math.Min(remaining, tierSize);
            total += used * price;
            remaining -= used;
            lower = upTo;
        }
        return total;
    }

    public static decimal WaterAmount(decimal m3)
    {
        if (m3 < 0) throw new BusinessRuleException("Water consumption cannot be negative.");
        return m3 * WaterPricePerM3;
    }
}
