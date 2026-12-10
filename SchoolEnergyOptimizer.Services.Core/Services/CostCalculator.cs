using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Data.Models.Enums;

namespace SchoolEnergyOptimizer.Services.Core.Services;

/// <summary>
/// Picks the tariff for a reading and works out its cost.
/// Night electricity (22:00–06:00) uses the night tariff when there is one.
/// </summary>
public static class CostCalculator
{
    public const int NightStartsAtHour = 22;

    public const int NightEndsAtHour = 6;

    public static bool IsNight(DateTime timestamp) =>
        timestamp.Hour >= NightStartsAtHour || timestamp.Hour < NightEndsAtHour;

    /// <summary>A tariff applies from <c>ValidFrom</c> to the end of the <c>ValidTo</c> day.</summary>
    public static bool IsValidOn(Tariff tariff, DateTime timestamp) =>
        tariff.ValidFrom <= timestamp
        && (tariff.ValidTo is null || timestamp < tariff.ValidTo.Value.Date.AddDays(1));

    /// <summary>Returns the tariff to use, or null when none is valid at that time.</summary>
    public static Tariff? SelectTariff(IEnumerable<Tariff> tariffs, EnergyType energyType, DateTime timestamp)
    {
        var valid = tariffs
            .Where(t => t.EnergyType == energyType && IsValidOn(t, timestamp))
            .OrderByDescending(t => t.ValidFrom)
            .ToList();

        if (energyType == EnergyType.Electricity && IsNight(timestamp))
        {
            var night = valid.FirstOrDefault(t => t.IsNightTariff);
            if (night is not null)
            {
                return night;
            }
        }

        return valid.FirstOrDefault(t => !t.IsNightTariff);
    }

    public static decimal Calculate(decimal value, decimal pricePerUnit) =>
        Math.Round(value * pricePerUnit, 2, MidpointRounding.AwayFromZero);
}
