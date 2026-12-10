using SchoolEnergyOptimizer.Data.Models.Entities;
using SchoolEnergyOptimizer.Data.Models.Enums;
using SchoolEnergyOptimizer.Services.Core.Services;

namespace SchoolEnergyOptimizer.Tests;

public class CostCalculatorTests
{
    private static Tariff Tariff(string name, decimal price, bool night = false, EnergyType type = EnergyType.Electricity,
        DateTime? from = null, DateTime? to = null) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        EnergyType = type,
        PricePerUnit = price,
        IsNightTariff = night,
        ValidFrom = from ?? new DateTime(2026, 1, 1),
        ValidTo = to
    };

    [Theory]
    [InlineData(22, true)]
    [InlineData(3, true)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    [InlineData(14, false)]
    [InlineData(21, false)]
    public void IsNight_CoversTenInTheEveningToSixInTheMorning(int hour, bool expected)
    {
        Assert.Equal(expected, CostCalculator.IsNight(new DateTime(2026, 12, 7, hour, 30, 0)));
    }

    [Theory]
    [InlineData("120.5", "0.28", "33.74")]
    [InlineData("10", "0.125", "1.25")]
    [InlineData("0.015", "1", "0.02")]
    [InlineData("0", "0.28", "0")]
    public void Calculate_MultipliesAndRoundsToCents(string value, string price, string expected)
    {
        Assert.Equal(decimal.Parse(expected), CostCalculator.Calculate(decimal.Parse(value), decimal.Parse(price)));
    }

    [Fact]
    public void SelectTariff_UsesTheNightTariff_ForElectricityAtNight()
    {
        var day = Tariff("Дневна", 0.30m);
        var night = Tariff("Нощна", 0.15m, night: true);

        Assert.Same(night, CostCalculator.SelectTariff([day, night], EnergyType.Electricity, new DateTime(2026, 12, 7, 23, 0, 0)));
        Assert.Same(day, CostCalculator.SelectTariff([day, night], EnergyType.Electricity, new DateTime(2026, 12, 7, 10, 0, 0)));
    }

    [Fact]
    public void SelectTariff_FallsBackToTheDayTariff_WhenThereIsNoNightTariff()
    {
        var day = Tariff("Дневна", 0.30m);

        Assert.Same(day, CostCalculator.SelectTariff([day], EnergyType.Electricity, new DateTime(2026, 12, 7, 23, 0, 0)));
    }

    [Fact]
    public void SelectTariff_IgnoresOtherEnergyTypesAndExpiredTariffs()
    {
        var water = Tariff("Вода", 3.10m, type: EnergyType.Water);
        var expired = Tariff("Стара", 0.25m, to: new DateTime(2026, 6, 30));
        var current = Tariff("Нова", 0.28m, from: new DateTime(2026, 7, 1));
        var tariffs = new[] { water, expired, current };

        Assert.Same(current, CostCalculator.SelectTariff(tariffs, EnergyType.Electricity, new DateTime(2026, 12, 7, 10, 0, 0)));
        Assert.Same(expired, CostCalculator.SelectTariff(tariffs, EnergyType.Electricity, new DateTime(2026, 6, 30, 18, 0, 0)));
        Assert.Null(CostCalculator.SelectTariff(tariffs, EnergyType.Heating, new DateTime(2026, 12, 7, 10, 0, 0)));
    }
}
